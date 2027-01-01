using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace DudeForge
{
    public sealed class HookSession : IDisposable
    {
        // Supported build and verified call-site context
        public const string ExpectedHash = "817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d";
        public const int Magic = 0x46445544, CallRva = 0x1311f9d, GenerateRva = 0x809850, ReleaseRva = 0xccc90;
        private static readonly byte[] Original =
        {
            0xe8, 0xae, 0x78, 0x4f, 0xff
        };
        // Context includes the five byte call and the adjacent argument setup/result check.
        private static readonly byte[] Context =
        {
            0x41, 0xb9, 0x02, 0, 0, 0, 0x4c, 0x8d, 0x44, 0x24, 0x30, 0x48, 0x8b, 0xd6, 0x48, 0x8b,
            0xcf, 0xe8, 0xae, 0x78, 0x4f, 0xff, 0x48, 0x8d, 0x4d, 0xa0, 0x48, 0x3b, 0xc1, 0x74, 0x1a
        };
        // Session state and public status
        private IntPtr handle = IntPtr.Zero;
        private long image, site, cave, control;
        private Process proc;
        private byte[] installedCall;
        private bool disposed;
        public string FilePath { get; private set; }

        public string Hash { get; private set; }

        public int Pid
        {
            get
            {
                return proc.Id;
            }
        }

        public bool Alive
        {
            get
            {
                try
                {
                    return !disposed && !proc.HasExited;
                }
                catch
                {
                    return false;
                }
            }
        }

        public bool ResumedExisting { get; private set; }

        // Windows process-memory bindings
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadProcessMemory(IntPtr p, IntPtr address, byte[] buffer, UIntPtr size, out UIntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteProcessMemory(IntPtr p, IntPtr address, byte[] buffer, UIntPtr size, out UIntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr address, UIntPtr size, uint type, uint protection);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool VirtualFreeEx(IntPtr p, IntPtr address, UIntPtr size, uint type);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool VirtualProtectEx(IntPtr p, IntPtr address, UIntPtr size, uint protect, out uint old);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool FlushInstructionCache(IntPtr p, IntPtr addr, UIntPtr length);
        [DllImport("ntdll.dll")]
        static extern int NtSuspendProcess(IntPtr process);
        [DllImport("ntdll.dll")]
        static extern int NtResumeProcess(IntPtr process);
        // Memory helpers and native hook byte templates
        static UIntPtr Size(int n)
        {
            return new UIntPtr((uint)n);
        }

        static Exception Win(string what)
        {
            return new InvalidOperationException(what + " (Windows error " + Marshal.GetLastWin32Error() + ").");
        }

        static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }

        static byte[] Slice(byte[] a, int start, int count)
        {
            byte[] b = new byte[count];
            Buffer.BlockCopy(a, start, b, 0, count);
            return b;
        }

        byte[] Read(long addr, int n)
        {
            byte[] b = new byte[n];
            UIntPtr got;
            if (!ReadProcessMemory(handle, new IntPtr(addr), b, Size(n), out got) || got.ToUInt64() != (ulong)n)
                throw Win("Read process memory failed");
            return b;
        }

        void Write(long addr, byte[] b)
        {
            UIntPtr got;
            if (!WriteProcessMemory(handle, new IntPtr(addr), b, Size(b.Length), out got)
                || got.ToUInt64() != (ulong)b.Length)
                throw Win("Write process memory failed");
        }

        static byte[] Call(long from, long target)
        {
            long delta = target - (from + 5);
            if (delta < int.MinValue || delta > int.MaxValue)
                throw new InvalidOperationException("Hook is too far from recruit call.");
            byte[] b = new byte[5];
            b[0] = 0xe8;
            Buffer.BlockCopy(BitConverter.GetBytes((int)delta), 0, b, 1, 4);
            return b;
        }

        static void Put64(byte[] b, int o, long v)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(v), 0, b, o, 8);
        }

        static byte[] MakeCode(byte[] template, long remote, long module)
        {
            if (template.Length != 336 || BitConverter.ToUInt64(template, 0x138) != 0x1111111111111111UL
                || BitConverter.ToUInt64(template, 0x140) != 0x2222222222222222UL || BitConverter.ToUInt64(template, 0x148) != 0x4444444444444444UL)
                throw new InvalidOperationException("Hook template is missing or invalid.");
            byte[] b = (byte[])template.Clone();
            Put64(b, 0x138, remote + 4096);
            Put64(b, 0x140, module + GenerateRva);
            Put64(b, 0x148, module + ReleaseRva);
            return b;
        }

        // Verified instruction replacement and rollback
        private void ChangeCall(byte[] expected, byte[] replacement)
        {
            int status = NtSuspendProcess(handle);
            if (status != 0)
                throw new InvalidOperationException("Could not safely pause game for patch (NTSTATUS 0x" + status.ToString("X8") + ").");
            try
            {
                if (!Same(Read(site, 5), expected))
                    throw new InvalidOperationException("Recruit call changed unexpectedly; no write made.");
                uint old, temp;
                if (!VirtualProtectEx(handle, new IntPtr(site), Size(5), 0x40, out old))
                    throw Win("Could not protect recruit call");
                try
                {
                    try
                    {
                        Write(site, replacement);
                        if (!FlushInstructionCache(handle, new IntPtr(site), Size(5)))
                            throw Win("Instruction cache flush failed");
                        if (!Same(Read(site, 5), replacement))
                            throw new InvalidOperationException("Patch readback mismatch.");
                    }
                    catch
                    {
                        // Restore the verified pre-write bytes if anything fails mid-patch.
                        Write(site, expected);
                        FlushInstructionCache(handle, new IntPtr(site), Size(5));
                        throw;
                    }
                }
                finally
                {
                    VirtualProtectEx(handle, new IntPtr(site), Size(5), old, out temp);
                }
            }
            finally
            {
                NtResumeProcess(handle);
            }
        }

        // Reserve nearby memory
        private long Allocate()
        {
            // Reserve two pages at a 64 KiB allocation boundary near the game image.
            long start = (image + 0x03000000L + 65535) & ~65535L;
            for (long a = start; a < start + 0x50000000L; a += 65536)
            {
                if (a - site > int.MaxValue)
                    break;
                IntPtr result = VirtualAllocEx(handle, new IntPtr(a), Size(8192), 0x3000, 0x04);
                if (result != IntPtr.Zero)
                {
                    if (result.ToInt64() == a)
                        return a;
                    VirtualFreeEx(handle, result, UIntPtr.Zero, 0x8000);
                }
            }
            throw new InvalidOperationException("Could not reserve nearby game memory. Restart the game and try again.");
        }

        // Validate build, recover or attach
        public static HookSession Attach(byte[] template)
        {
            Process[] ps = Process.GetProcessesByName("HowManyDudes");
            if (ps.Length != 1)
                throw new InvalidOperationException(ps.Length == 0 ? "Launch How Many Dudes? first." : "Close duplicate game instances first.");
            HookSession s = new HookSession();
            s.proc = ps[0];
            try
            {
                s.FilePath = s.proc.MainModule.FileName;
                s.image = s.proc.MainModule.BaseAddress.ToInt64();
                s.site = s.image + CallRva;
                using (FileStream fs = File.OpenRead(s.FilePath))
                    using (SHA256 sha = SHA256.Create())
                        s.Hash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (s.Hash != ExpectedHash)
                    throw new InvalidOperationException("Unsupported game build. No changes made. Send this SHA-256: " + s.Hash);
                s.handle = OpenProcess(0x0800 | 0x0400 | 0x0008 | 0x0010 | 0x0020, false, s.proc.Id);
                if (s.handle == IntPtr.Zero)
                    throw Win("Could not open game process");
                byte[] full = s.Read(s.site - 17, Context.Length);
                if (!Same(Slice(full, 0, 17), Slice(Context, 0, 17)) || !Same(Slice(full, 22, 9), Slice(Context, 22, 9)))
                    throw new InvalidOperationException("Recruit code context differs. No changes made.");
                byte[] current = Slice(full, 17, 5);
                if (!Same(current, Original))
                {
                    if (current[0] != 0xe8)
                        throw new InvalidOperationException("Unknown existing modification. Restart the game.");
                    long target = s.site + 5 + BitConverter.ToInt32(current, 1);
                    try
                    {
                        byte[] actual = s.Read(target, template.Length);
                        if (!Same(actual, MakeCode(template, target, s.image))
                            || BitConverter.ToInt32(s.Read(target + 4096, 4), 0) != Magic)
                            throw new InvalidOperationException();
                    }
                    catch
                    {
                        throw new InvalidOperationException("Unknown existing recruit hook. Restart the game.");
                    }
                    s.cave = target;
                    s.control = target + 4096;
                    s.installedCall = current;
                    s.ResumedExisting = true;
                    s.SetConfig(1);
                    return s;
                }
                s.cave = s.Allocate();
                s.control = s.cave + 4096;
                byte[] code = MakeCode(template, s.cave, s.image);
                byte[] state = new byte[32];
                Buffer.BlockCopy(BitConverter.GetBytes(Magic), 0, state, 0, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(1), 0, state, 4, 4);
                byte[] seed = new byte[4];
                using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                    rng.GetBytes(seed);
                if (BitConverter.ToUInt32(seed, 0) == 0)
                    seed[0] = 1;
                Buffer.BlockCopy(seed, 0, state, 8, 4);
                s.Write(s.cave, code);
                s.Write(s.control, state);
                uint old;
                if (!VirtualProtectEx(s.handle, new IntPtr(s.cave), Size(4096), 0x20, out old))
                    throw Win("Could not make hook executable");
                if (!FlushInstructionCache(s.handle, new IntPtr(s.cave), Size(code.Length)))
                    throw Win("Could not flush hook instructions");
                s.installedCall = Call(s.site, s.cave);
                // From now on don't free the cave: a thread may enter it after resume.
                s.ChangeCall(Original, s.installedCall);
                return s;
            }
            catch
            {
                s.Dispose();
                throw;
            }
        }

        // Live configuration and session counters
        public void SetConfig(uint config)
        {
            if (!Alive)
                throw new InvalidOperationException("Game closed.");
            if (BitConverter.ToInt32(Read(control, 4), 0) != Magic)
                throw new InvalidOperationException("Hook control marker does not match.");
            if (!Same(Read(site, 5), installedCall))
                throw new InvalidOperationException("Recruit hook changed. Restart the game.");
            Write(control + 4, BitConverter.GetBytes(config));
        }

        public uint[] Status()
        {
            byte[] b = Read(control, 24);
            if (BitConverter.ToInt32(b, 0) != Magic)
                throw new InvalidOperationException("Hook control marker missing.");
            return new uint[]
            {
                BitConverter.ToUInt32(b, 4), BitConverter.ToUInt32(b, 12), BitConverter.ToUInt32(b, 16),
                BitConverter.ToUInt32(b, 20)
            };
        }

        // Restore original call and release handles
        public void Detach()
        {
            if (Alive)
            {
                SetConfig(1);
                ChangeCall(installedCall, Original);
            }
            Dispose();
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            if (handle != IntPtr.Zero)
            {
                CloseHandle(handle);
                handle = IntPtr.Zero;
            }
            if (proc != null)
                proc.Dispose();
        }

    }

}
