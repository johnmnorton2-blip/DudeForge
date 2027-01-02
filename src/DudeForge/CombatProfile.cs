using System;

namespace DudeForge
{
    // Independent controls are expressed as positive effectiveness multipliers.
    // Zero means inherit the master (except extra DPS, which defaults to 1x).
    // The attack-speed paths share one override so timing, display and DPS
    // calculation remain consistent.
    public sealed class CombatProfile
    {
        public const int PathCount = 33;
        public const int ExtraDps = 32;
        public static readonly int[] StatIds =
        {
            0, 2, 32, 21, 8, 19, 20, 7, 11,
            31, 1, 16, 14, 15, 9, 22, 18, 17,
            24, 23, 3, 13, 30,
            6, 25, 10, 29, 28, 12, 27, 26
        };
        readonly int[] overrides = new int[PathCount];

        public static int StatForPath(int path)
        {
            return path == 4 || path == 5 ? 2 : path;
        }

        public static int Cap(int stat)
        {
            return stat == 26 ? 2 : 10;
        }

        public int GetOverride(int stat)
        {
            return overrides[StatForPath(stat)];
        }

        public void SetOverride(int stat, int value)
        {
            stat = StatForPath(stat);
            overrides[stat] = Math.Max(0, Math.Min(Cap(stat), value));
        }

        public int Effective(int path, int master)
        {
            int stat = StatForPath(path);
            int value = overrides[stat];
            if (value == 0)
                value = stat == ExtraDps ? 1 : master;
            return Math.Max(1, Math.Min(Cap(stat), value));
        }

        public uint Config(int path, int master, bool enabled)
        {
            return enabled ? (uint)Effective(path, master) : 1u;
        }

        public int CustomCount()
        {
            int count = 0;
            foreach (int stat in StatIds)
                if (GetOverride(stat) != 0)
                    count++;
            return count;
        }

        public int ActivePathCount(int master, bool enabled)
        {
            int count = 0;
            for (int path = 0; path < PathCount; path++)
                if (Config(path, master, enabled) > 1)
                    count++;
            return count;
        }

        public void Reset()
        {
            Array.Clear(overrides, 0, overrides.Length);
        }
    }
}
