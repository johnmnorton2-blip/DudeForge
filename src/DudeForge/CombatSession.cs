using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace DudeForge
{
    public sealed class CombatSession : IDisposable
    {
        // Supported game build and hook locations
        public const string ExpectedHash = "817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d";
        public const int Magic = 0x46444350, CopyRva = 0xccf90, TeamIdRva = 0x2679878, GetterRva = 0xd2110;
        static readonly int[] Sites =
        {
            0x14a8b7a, 0x14a9567, 0x14ab7c5, 0x14a895c, 0x14a8d2f
        };
        static readonly int[] Operations =
        {
            0, 1, 0, 0, 2
        };
        public static readonly string[] Names =
        {
            "Damage",
            "Durability",
            "Attack speed",
            "Healing received",
            "DPS speed calculation"
        };
        static readonly byte[][] Contexts =
        {
            new byte[]
            {
                0x8d, 0x4c, 0x24, 0x48, 0xe8, 0x2e, 0xa2, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48,
                0x49, 0x8b, 0xce, 0xe8, 0x11, 0x44, 0xc2, 0xfe, 0x45, 0x33, 0xf6, 0x44, 0x89, 0x74,
                0x24, 0x30, 0x8b
            },
            new byte[]
            {
                0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x2f, 0xee, 0x18, 0x00, 0x48, 0x8b, 0xd0,
                0x48, 0x8b, 0xcb, 0xe8, 0x24, 0x3a, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83,
                0xe1, 0x1f, 0xb8
            },
            new byte[]
            {
                0x5c, 0x24, 0x30, 0x49, 0x8b, 0xcf, 0xe8, 0xe1, 0x9e, 0x18, 0x00, 0x48, 0x8b, 0xd7,
                0x48, 0x8b, 0xce, 0xe8, 0xc6, 0x17, 0xc2, 0xfe, 0x90, 0x0f, 0xba, 0xe3, 0x11, 0x73,
                0x23, 0x0f, 0xba
            },
            new byte[]
            {
                0xd7, 0x48, 0x8d, 0x4d, 0x10, 0xe8, 0x4b, 0xa4, 0xc2, 0xfe, 0x48, 0x8d, 0x55, 0x10,
                0x49, 0x8b, 0xce, 0xe8, 0x2f, 0x46, 0xc2, 0xfe, 0x33, 0xdb, 0x89, 0x5c, 0x24, 0x30,
                0x8b, 0x4d, 0x1c
            },
            new byte[]
            {
                0xe8, 0xad, 0x9d, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x48, 0x8d, 0x8d, 0xe8,
                0x01, 0x00, 0x00, 0xe8, 0x5c, 0x42, 0xc2, 0xfe, 0x44, 0x89, 0x74, 0x24, 0x30, 0x8b,
                0x4c, 0x24, 0x54
            }
        };
        private byte[] Original, Context;
        private int index;
        // Session state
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
        // Memory and native template helpers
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
                throw new InvalidOperationException("Hook is too far from combat stat call.");
            byte[] b = new byte[5];
            b[0] = 0xe8;
            Buffer.BlockCopy(BitConverter.GetBytes((int)delta), 0, b, 1, 4);
            return b;
        }

        static void Put64(byte[] b, int o, long v)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(v), 0, b, o, 8);
        }

        byte[] MakeCode(byte[] template, long remote, long module)
        {
            if (template.Length != 420 || BitConverter.ToUInt64(template, 376) != 0x1111111111111111UL
                || BitConverter.ToUInt64(template, 384) != 0x2222222222222222UL || BitConverter.ToUInt64(template, 392) != 0x3333333333333333UL
                || BitConverter.ToUInt64(template, 400) != 0x4444444444444444UL || BitConverter.ToUInt32(template, 408) != 0x55555555u
                || BitConverter.ToUInt32(template, 412) != 0x66666666u || BitConverter.ToUInt32(template, 416) != 0x77777777u)
                throw new InvalidOperationException("Combat hook template missing or invalid.");
            byte[] b = (byte[])template.Clone();
            Put64(b, 376, remote + 4096);
            Put64(b, 384, module + CopyRva);
            Put64(b, 392, module + TeamIdRva);
            Put64(b, 400, module + GetterRva);
            Buffer.BlockCopy(BitConverter.GetBytes(4), 0, b, 408, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(Operations[index]), 0, b, 412, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(8), 0, b, 416, 4);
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
                    throw new InvalidOperationException("Combat stat call changed unexpectedly; no write made.");
                uint old, temp;
                if (!VirtualProtectEx(handle, new IntPtr(site), Size(5), 0x40, out old))
                    throw Win("Could not protect combat stat call");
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

        // Validate and attach to the game
        public static CombatSession Attach(byte[] template, int index)
        {
            if (index < 0 || index >= Sites.Length)
                throw new ArgumentOutOfRangeException("index");
            Process[] ps = Process.GetProcessesByName("HowManyDudes");
            if (ps.Length != 1)
                throw new InvalidOperationException(ps.Length == 0 ? "Launch How Many Dudes? first." : "Close duplicate game instances first.");
            CombatSession s = new CombatSession();
            s.proc = ps[0];
            s.index = index;
            s.Context = Contexts[index];
            s.Original = Slice(s.Context, 17, 5);
            try
            {
                s.FilePath = s.proc.MainModule.FileName;
                s.image = s.proc.MainModule.BaseAddress.ToInt64();
                s.site = s.image + Sites[index];
                using (FileStream fs = File.OpenRead(s.FilePath))
                    using (SHA256 sha = SHA256.Create())
                        s.Hash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (s.Hash != ExpectedHash)
                    throw new InvalidOperationException("Unsupported game build. No changes made. Send this SHA-256: " + s.Hash);
                s.handle = OpenProcess(0x0800 | 0x0400 | 0x0008 | 0x0010 | 0x0020, false, s.proc.Id);
                if (s.handle == IntPtr.Zero)
                    throw Win("Could not open game process");
                byte[] full = s.Read(s.site - 17, s.Context.Length);
                if (!Same(Slice(full, 0, 17), Slice(s.Context, 0, 17)) || !Same(Slice(full, 22, 9), Slice(s.Context, 22, 9)))
                    throw new InvalidOperationException("Combat stat code context differs. No changes made.");
                byte[] current = Slice(full, 17, 5);
                if (!Same(current, s.Original))
                {
                    if (current[0] != 0xe8)
                        throw new InvalidOperationException("Unknown existing modification. Restart the game.");
                    long target = s.site + 5 + BitConverter.ToInt32(current, 1);
                    try
                    {
                        byte[] actual = s.Read(target, template.Length);
                        if (!Same(actual, s.MakeCode(template, target, s.image))
                            || BitConverter.ToInt32(s.Read(target + 4096, 4), 0) != Magic)
                            throw new InvalidOperationException();
                    }
                    catch
                    {
                        throw new InvalidOperationException("Unknown existing combat hook. Restart the game.");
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
                byte[] code = s.MakeCode(template, s.cave, s.image);
                byte[] state = new byte[32];
                Buffer.BlockCopy(BitConverter.GetBytes(Magic), 0, state, 0, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(1), 0, state, 4, 4);
                s.Write(s.cave, code);
                s.Write(s.control, state);
                uint old;
                if (!VirtualProtectEx(s.handle, new IntPtr(s.cave), Size(4096), 0x20, out old))
                    throw Win("Could not make hook executable");
                if (!FlushInstructionCache(s.handle, new IntPtr(s.cave), Size(code.Length)))
                    throw Win("Could not flush hook instructions");
                s.installedCall = Call(s.site, s.cave);
                // From now on don't free the cave: a thread may enter it after resume.
                s.ChangeCall(s.Original, s.installedCall);
                return s;
            }
            catch
            {
                s.Dispose();
                throw;
            }
        }

        // Live multiplier settings and status
        public void SetConfig(uint config)
        {
            if (config < 1 || config > 1000)
                throw new ArgumentOutOfRangeException("config");
            if (!Alive)
                throw new InvalidOperationException("Game closed.");
            if (BitConverter.ToInt32(Read(control, 4), 0) != Magic)
                throw new InvalidOperationException("Hook control marker does not match.");
            if (!Same(Read(site, 5), installedCall))
                throw new InvalidOperationException("Combat hook changed. Restart the game.");
            Write(control + 4, BitConverter.GetBytes(config));
        }

        public uint Status()
        {
            byte[] b = Read(control, 12);
            if (BitConverter.ToInt32(b, 0) != Magic)
                throw new InvalidOperationException("Combat hook control marker missing.");
            return BitConverter.ToUInt32(b, 8);
        }

        // Restore and release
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
