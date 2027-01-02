using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DudeForge
{
    public sealed class CombatSession : IDisposable
    {
        // Supported game build and hook locations
        public const string ExpectedHash = "817e0b069e197083a624a6f4998d0ee15c1c0b8f43a304eef125ca17e668578d";
        public const int Magic = 0x46444351, CopyRva = 0xccf90, TeamIdRva = 0x2679878, GetterRva = 0xd2110;
        static readonly int[] Sites =
        {
            0x14a8b7a, 0x14a9567, 0x14ab7c5, 0x14a895c, 0x14a8d2f, 0x14ab96b, 0x14a86b8, 0x14a9052,
            0x14a9237, 0x14a935d, 0x14a9462, 0x14a966c, 0x14a9876, 0x14a997b, 0x14a9a80, 0x14a9b85,
            0x14a9c8a, 0x14a9ec7, 0x14aa1b3, 0x14aa369, 0x14aa5c0, 0x14aaae9, 0x14aad62, 0x14ab023,
            0x14ab2fc, 0x14ab5dd, 0x14ac6b4, 0x14ad1e1, 0x14ad56b, 0x14ad6eb, 0x126c1e7, 0x111158a,
            0x14a8e11
        };
        static readonly int[] Operations =
        {
            0, 1, 0, 0, 2, 0, 0, 3,
            1, 3, 3, 2, 3, 2, 3, 3,
            3, 2, 2, 3, 0, 0, 2, 0,
            0, 3, 0, 0, 5, 3, 6, 5,
            0
        };
        static readonly int[] AlternateCopy =
        {
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 1, 1, 1, 1, 2, 2,
            0
        };
        static readonly int[] FactorCaps =
        {
            10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 2, 10, 10, 10, 10, 10,
            10
        };
        public static readonly string[] Names =
        {
            "Attack power",
            "Toughness",
            "Attack timer speed",
            "Healing received",
            "DPS speed calculation",
            "Attack speed (displayed)",
            "Run speed",
            "Piercing",
            "Cleave damage multiplier",
            "Crit avoidance",
            "Taunt resistance",
            "Miss chance",
            "Throw resistance",
            "Healing resistance",
            "Evasion",
            "Deflection",
            "Block chance",
            "Damage vulnerability",
            "Crit vulnerability",
            "Crit chance",
            "Crit damage",
            "Cleave",
            "Crit exposure (crittable)",
            "Regeneration",
            "Lifesteal",
            "Stun resistance",
            "Size",
            "Thrown cooldown",
            "Throw targets",
            "Throw chance",
            "Knockout rounds",
            "Max HP (Dude stat template)",
            "DPS ability scaling (extra)",
        };
        static readonly byte[][] Contexts =
        {
            // Attack power
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0x2e, 0xa2, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x49, 0x8b, 0xce, 0xe8, 0x11, 0x44, 0xc2, 0xfe, 0x45, 0x33, 0xf6, 0x44, 0x89, 0x74, 0x24, 0x30, 0x8b },
            // Toughness
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x2f, 0xee, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x24, 0x3a, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Attack timer speed
            new byte[] { 0x5c, 0x24, 0x30, 0x49, 0x8b, 0xcf, 0xe8, 0xe1, 0x9e, 0x18, 0x00, 0x48, 0x8b, 0xd7, 0x48, 0x8b, 0xce, 0xe8, 0xc6, 0x17, 0xc2, 0xfe, 0x90, 0x0f, 0xba, 0xe3, 0x11, 0x73, 0x23, 0x0f, 0xba },
            // Healing received
            new byte[] { 0xd7, 0x48, 0x8d, 0x4d, 0x10, 0xe8, 0x4b, 0xa4, 0xc2, 0xfe, 0x48, 0x8d, 0x55, 0x10, 0x49, 0x8b, 0xce, 0xe8, 0x2f, 0x46, 0xc2, 0xfe, 0x33, 0xdb, 0x89, 0x5c, 0x24, 0x30, 0x8b, 0x4d, 0x1c },
            // DPS speed calculation
            new byte[] { 0xe8, 0xad, 0x9d, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x48, 0x8d, 0x8d, 0xe8, 0x01, 0x00, 0x00, 0xe8, 0x5c, 0x42, 0xc2, 0xfe, 0x44, 0x89, 0x74, 0x24, 0x30, 0x8b, 0x4c, 0x24, 0x54 },
            // Attack speed (displayed)
            new byte[] { 0x8d, 0x4c, 0x24, 0x58, 0xe8, 0x3d, 0x74, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x58, 0x49, 0x8b, 0xce, 0xe8, 0x20, 0x16, 0xc2, 0xfe, 0x44, 0x89, 0x6c, 0x24, 0x78, 0x8b, 0x4c, 0x24, 0x64 },
            // Run speed
            new byte[] { 0xd3, 0x48, 0x8d, 0x4d, 0x10, 0xe8, 0xef, 0xa6, 0xc2, 0xfe, 0x48, 0x8d, 0x55, 0x10, 0x49, 0x8b, 0xce, 0xe8, 0xd3, 0x48, 0xc2, 0xfe, 0x33, 0xff, 0x89, 0x7c, 0x24, 0x30, 0x8b, 0x4d, 0x1c },
            // Piercing
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0xc6, 0x41, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x49, 0x8b, 0xce, 0xe8, 0x39, 0x3f, 0xc2, 0xfe, 0x45, 0x33, 0xf6, 0x44, 0x89, 0x74, 0x24, 0x30, 0x8b },
            // Cleave damage multiplier
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0x81, 0x96, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x48, 0x8b, 0xcf, 0xe8, 0x54, 0x3d, 0xc2, 0xfe, 0x44, 0x89, 0x74, 0x24, 0x30, 0x8b, 0x4c, 0x24, 0x54 },
            // Crit avoidance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x39, 0xf0, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x2e, 0x3c, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Taunt resistance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x34, 0xef, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x29, 0x3b, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Miss chance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x2a, 0xed, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x1f, 0x39, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Throw resistance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x20, 0xeb, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x15, 0x37, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Healing resistance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x1b, 0xea, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x10, 0x36, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Evasion
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x16, 0xe9, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x0b, 0x35, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Deflection
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x11, 0xe8, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x06, 0x34, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Block chance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x0c, 0xe7, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x01, 0x33, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Damage vulnerability
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0x51, 0x33, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x49, 0x8b, 0xce, 0xe8, 0xc4, 0x30, 0xc2, 0xfe, 0x33, 0xdb, 0x89, 0x5c, 0x24, 0x30, 0x8b, 0x4c, 0x24 },
            // Crit vulnerability
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0x65, 0x30, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x49, 0x8b, 0xce, 0xe8, 0xd8, 0x2d, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Crit chance
            new byte[] { 0x49, 0x8b, 0xd4, 0x49, 0x8b, 0xcf, 0xe8, 0x2d, 0xe0, 0x18, 0x00, 0x48, 0x8b, 0xd0, 0x48, 0x8b, 0xcb, 0xe8, 0x22, 0x2c, 0xc2, 0xfe, 0x90, 0x8b, 0x4c, 0x24, 0x54, 0x83, 0xe1, 0x1f, 0xb8 },
            // Crit damage
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0x58, 0x2c, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x49, 0x8b, 0xce, 0xe8, 0xcb, 0x29, 0xc2, 0xfe, 0xc7, 0x44, 0x24, 0x30, 0x00, 0x00, 0x00, 0x20, 0x8b },
            // Cleave
            new byte[] { 0x8d, 0x4c, 0x24, 0x58, 0xe8, 0x2f, 0x27, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x58, 0x49, 0x8b, 0xce, 0xe8, 0xa2, 0x24, 0xc2, 0xfe, 0x33, 0xff, 0x89, 0x7c, 0x24, 0x78, 0x8b, 0x4c, 0x24 },
            // Crit exposure (crittable)
            new byte[] { 0x8d, 0x4c, 0x24, 0x58, 0xe8, 0xb6, 0x24, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x58, 0x49, 0x8b, 0xce, 0xe8, 0x29, 0x22, 0xc2, 0xfe, 0x33, 0xff, 0x89, 0x7c, 0x24, 0x78, 0x8b, 0x4c, 0x24 },
            // Regeneration
            new byte[] { 0x8d, 0x4c, 0x24, 0x58, 0xe8, 0xf5, 0x21, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x58, 0x49, 0x8b, 0xce, 0xe8, 0x68, 0x1f, 0xc2, 0xfe, 0x33, 0xff, 0x89, 0x7c, 0x24, 0x78, 0x8b, 0x4c, 0x24 },
            // Lifesteal
            new byte[] { 0x8d, 0x4c, 0x24, 0x58, 0xe8, 0x1c, 0x1f, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x58, 0x49, 0x8b, 0xce, 0xe8, 0x8f, 0x1c, 0xc2, 0xfe, 0x33, 0xff, 0x89, 0x7c, 0x24, 0x78, 0x8b, 0x4c, 0x24 },
            // Stun resistance
            new byte[] { 0x8d, 0x4c, 0x24, 0x58, 0xe8, 0x3b, 0x1c, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x58, 0x49, 0x8b, 0xce, 0xe8, 0xae, 0x19, 0xc2, 0xfe, 0x33, 0xff, 0x89, 0x7c, 0x24, 0x78, 0x8b, 0x4c, 0x24 },
            // Size
            new byte[] { 0x08, 0x49, 0x8b, 0xce, 0xe8, 0xe4, 0x05, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x40, 0x49, 0x8b, 0xce, 0xe8, 0x07, 0x07, 0xc2, 0xfe, 0x8b, 0xcf, 0xe8, 0x30, 0x8f, 0x18, 0x00, 0xc7, 0x45 },
            // Thrown cooldown
            new byte[] { 0x08, 0x48, 0x8b, 0xcb, 0xe8, 0xb7, 0xfa, 0xc1, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x70, 0x48, 0x8b, 0xcb, 0xe8, 0xda, 0xfb, 0xc1, 0xfe, 0x8b, 0xcf, 0xe8, 0x03, 0x84, 0x18, 0x00, 0xc7, 0x45 },
            // Throw targets
            new byte[] { 0x08, 0x48, 0x8b, 0xcb, 0xe8, 0x2d, 0xf7, 0xc1, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x70, 0x48, 0x8b, 0xcb, 0xe8, 0x50, 0xf8, 0xc1, 0xfe, 0x8b, 0xcf, 0xe8, 0x79, 0x80, 0x18, 0x00, 0xc7, 0x45 },
            // Throw chance
            new byte[] { 0x08, 0x48, 0x8b, 0xcb, 0xe8, 0xad, 0xf5, 0xc1, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x70, 0x48, 0x8b, 0xcb, 0xe8, 0xd0, 0xf6, 0xc1, 0xfe, 0x44, 0x89, 0xad, 0x90, 0x00, 0x00, 0x00, 0x8b, 0x4c },
            // Roster-only dude_knock_out: final rounded-duration local copy.
            new byte[] { 0x48, 0x8d, 0x4d, 0xf0, 0xe8, 0xb1, 0x0a, 0xe6, 0xfe, 0x48, 0x8d, 0x55, 0xd0, 0x48, 0x8d, 0x4d, 0xf0, 0xe8, 0xd4, 0x0b, 0xe6, 0xfe, 0x83, 0xe7, 0xfb, 0x89, 0x7c, 0x24, 0x40, 0x8b, 0x4d },
            // Dude stat template: final ceil(hpmax) copy before hpmax write.
            new byte[] { 0xe8, 0x12, 0xb7, 0xfb, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x40, 0x48, 0x8d, 0x8d, 0x80, 0x00, 0x00, 0x00, 0xe8, 0x31, 0xb8, 0xfb, 0xfe, 0x4c, 0x8d, 0x8d, 0x80, 0x00, 0x00, 0x00, 0x41, 0xb8 },
            // Final dps_realtime write, after damage and attack-speed calculation.
            new byte[] { 0x8d, 0x4c, 0x24, 0x48, 0xe8, 0xc7, 0x9c, 0xc2, 0xfe, 0x48, 0x8d, 0x54, 0x24, 0x48, 0x48, 0x8b, 0xcf, 0xe8, 0x7a, 0x41, 0xc2, 0xfe, 0x44, 0x89, 0x74, 0x24, 0x30, 0x8b, 0x4c, 0x24, 0x54 },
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
            int o = template.Length - 56;
            if (o < 0 || template.Length > 4096 ||
                BitConverter.ToUInt64(template, o) != 0x1111111111111111UL ||
                BitConverter.ToUInt64(template, o+8) != 0x2222222222222222UL ||
                BitConverter.ToUInt64(template, o+16) != 0x3333333333333333UL ||
                BitConverter.ToUInt64(template, o+24) != 0x4444444444444444UL ||
                BitConverter.ToUInt32(template, o+32) != 0x55555555u ||
                BitConverter.ToUInt32(template, o+36) != 0x66666666u ||
                BitConverter.ToUInt32(template, o+40) != 0x77777777u ||
                BitConverter.ToUInt32(template, o+44) != 0x88888888u ||
                BitConverter.ToUInt32(template, o+48) != 0x99999999u ||
                BitConverter.ToUInt32(template, o+52) != 0xaaaaaaaau)
                throw new InvalidOperationException("Combat hook template missing or invalid.");
            byte[] b = (byte[])template.Clone();
            Put64(b, o, remote + 4096);
            Put64(b, o+8, module + (AlternateCopy[index] != 0 ? 0xccdc0 : CopyRva));
            Put64(b, o+16, module + TeamIdRva);
            Put64(b, o+24, module + GetterRva);
            Buffer.BlockCopy(BitConverter.GetBytes(4), 0, b, o+32, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(Operations[index]), 0, b, o+36, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(8), 0, b, o+40, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(AlternateCopy[index]), 0, b, o+44, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(FactorCaps[index]), 0, b, o+48, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(0), 0, b, o+52, 4);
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
        public static CombatSession Attach(byte[] template, int index, HookSession verified)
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
                if (verified == null || !verified.Alive || s.proc.Id != verified.Pid ||
                    !String.Equals(s.FilePath, verified.FilePath, StringComparison.OrdinalIgnoreCase) ||
                    verified.Hash != ExpectedHash)
                    throw new InvalidOperationException("Combat attachment needs the same verified game process.");
                s.Hash = verified.Hash;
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
            if (config < 1 || config > 10)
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
