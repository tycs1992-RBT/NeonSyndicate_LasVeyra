using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three aeries: islands of rock and crystal that hang over the land since the days of the Veyari. Each holds the nest of
    /// a first sire and one gift that stays with every pet of his. Names, places and numbers, without the engine; the islands
    /// themselves are in BondSystem.Aeries.cs, their shapes in tools/look/blender/kit_aerie.py.
    /// </summary>
    public static class AerieRules
    {
        public const int Count = 3;

        /// <summary>The bits of all three gifts.</summary>
        public const int All = 7;

        /// <summary>
        /// The height of the ground in the middle of an island. No road, tower or landmark reaches it, and the search for the
        /// ground that starts 120 m over a point on the land passes under it.
        /// </summary>
        public const float High = 132f;

        /// <summary>From the middle to the rim, and the rock that hangs below, in metres.</summary>
        public const float Wide = 21f, Deep = 33f;

        /// <summary>The gift: how long it takes, when the heart of the nest reaches the pet, and how far off he may stand.</summary>
        public const float Seconds = 4.4f, Reaches = 2.3f, Near = 15f;

        private static readonly string[] Names = { "Windrest", "Cinderperch", "Crown of Dusk" };
        private static readonly string[] Parts = { "aerie_wings", "aerie_claws", "aerie_crown" };
        private static readonly string[] Rocks = { "", "red", "dark" };
        private static readonly WarFamily[] Families = { WarFamily.Storm, WarFamily.Ember, WarFamily.Void };
        private static readonly string[] Gifts = { "LONG WING", "DEEP BREATH", "ONE HEART" };
        private static readonly string[] Texts =
        {
            "Every pet carries you a sixth faster, on the ground and in the air.",
            "Bite, breath and dive of the pet you ride strike a third harder, and so does what leaps out of you as one.",
            "In a fight you two stay one half as long again."
        };

        /// <summary>The middle of each island and the way its open side looks (the first one hangs where he looks when he leaves home).</summary>
        private static readonly Vector3[] Places = { new Vector3(-392f, High, 268f), new Vector3(262f, High, 962f), new Vector3(930f, High, -690f) };
        private static readonly float[] Yaws = { 304f, 15f, 127f };

        private static int Limit(int i) { return Mathf.Clamp(i, 0, Count - 1); }

        public static string Name(int i) { return Names[Limit(i)]; }
        public static string Part(int i) { return Parts[Limit(i)]; }
        public static string Rock(int i) { return Rocks[Limit(i)]; }
        public static WarFamily Family(int i) { return Families[Limit(i)]; }
        public static string Gift(int i) { return Gifts[Limit(i)]; }
        public static string Text(int i) { return Texts[Limit(i)]; }
        public static Vector3 Place(int i) { return Places[Limit(i)]; }

        /// <summary>The open side of an island looks towards the middle of the city, so that he comes in from there.</summary>
        public static float Yaw(int i) { return Yaws[Limit(i)]; }

        // ------------------------------------------------------------------ what he has (one bit for each)

        public static bool Has(int gifts, int i) { return i >= 0 && i < Count && (gifts & (1 << i)) != 0; }

        public static int With(int gifts, int i) { return i >= 0 && i < Count ? gifts | (1 << i) : gifts; }

        public static int Number(int gifts)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if (Has(gifts, i)) n++;
            return n;
        }

        /// <summary>LONG WING: how much faster a pet carries him.</summary>
        public static float Pace(int gifts) { return Has(gifts, 0) ? 1.16f : 1f; }

        /// <summary>DEEP BREATH: how much harder a pet strikes that carries him or lives in him.</summary>
        public static float Might(int gifts) { return Has(gifts, 1) ? 1.33f : 1f; }

        /// <summary>ONE HEART: how much longer they stay one in a fight.</summary>
        public static float Lasts(int gifts) { return Has(gifts, 2) ? 1.5f : 1f; }

        /// <summary>The line of the page: which gifts he has and what is left to find.</summary>
        public static string Line(int gifts)
        {
            int n = Number(gifts);
            if (n == 0) return "Three aeries hang in the sky (N on the map). Fly up: each nest has a gift for all your pets.";
            string s = "Aeries " + n + " of " + Count + ":";
            for (int i = 0; i < Count; i++) if (Has(gifts, i)) s += " " + Gifts[i] + ".";
            return s;
        }
    }
}
