using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of the fist moves' pictures, as plain maths: how big a punch is drawn, how the ground wave runs, how many
    /// crystals stand in a ring, which colours a family lays beside its light. Nothing here touches the scene.
    /// </summary>
    public static class HandFistRules
    {
        /// <summary>The length of the echo fist of a light punch, how far of the reach it flies, and how long the wave of a pound runs.</summary>
        public const float PunchFist = 0.78f, PunchFly = 0.6f, WaveSeconds = 0.25f, CrystalHold = 0.6f, ChargedFist = 1.8f, CrowdWide = 1.6f;

        /// <summary>How much bigger a punch is drawn: 1 for a light hit (power 0.5), 2 for the end of the chain (power 1).</summary>
        public static float PunchScale(float power) { return 1f + Mathf.Clamp01((power - 0.5f) / 0.5f); }

        /// <summary>How big the burst at the front of a punch is: it has to read from the camera behind him, five metres away.</summary>
        public static float BurstScale(float power) { return 1.1f + 0.55f * PunchScale(power); }

        /// <summary>The pieces of a wave that are left out, and how much of a glass blade is missing at both its ends: a closed ring is an enemy's warning, so his own waves are always open.</summary>
        public const float BladeGap = 0.13f;
        public static bool Gap(WarFamily f, int piece) { return f == WarFamily.Void ? piece % 5 >= 3 : f == WarFamily.Storm ? piece % 7 >= 5 : f == WarFamily.Ember && piece % 5 == 4; }

        /// <summary>
        /// How high a crystal of a ground blast may stand in this direction: low where the player looks, so the enemies behind it
        /// stay in sight, full at the sides and behind.
        /// </summary>
        public static float Sight(Vector3 dir, Vector3 view)
        {
            dir.y = 0f;
            view.y = 0f;
            if (dir.sqrMagnitude < 1e-4f || view.sqrMagnitude < 1e-4f) return 1f;
            float along = Vector3.Dot(dir.normalized, view.normalized);
            return along <= 0f ? 1f : Mathf.Lerp(1f, 0.42f, along * along);
        }

        /// <summary>Half the amount with reduced effects, never less than one.</summary>
        public static int Count(int full, bool calm) { return calm ? Mathf.Max(1, (full + 1) / 2) : full; }

        /// <summary>How much wider a move is drawn in a crowd.</summary>
        public static float Wide(bool crowd) { return crowd ? CrowdWide : 1f; }

        /// <summary>The radius of a ground wave at share t of its life: fast at first, it arrives and stays.</summary>
        public static float Wave(float from, float to, float t)
        {
            t = Mathf.Clamp01(t);
            return from + (to - from) * (1f - (1f - t) * (1f - t));
        }

        /// <summary>When the wave of a pound reaches a ring at this radius (seconds after the hit).</summary>
        public static float Reach(float ring, float radius) { return WaveSeconds * Mathf.Clamp01(ring / Mathf.Max(0.1f, radius)); }

        /// <summary>How many crystals stand in the ring of a pound. Glass makes a crown of many thin blades, Void few slabs.</summary>
        public static int Ring(WarFamily f, float radius, bool calm)
        {
            int n = f == WarFamily.Glass ? 14 : f == WarFamily.Void ? 7 : f == WarFamily.Storm ? 9 : 10;
            if (radius > 6.5f) n += 4;
            return Count(n, calm);
        }

        /// <summary>How much bigger the echo fist of a family is: the dark one needs the room to be seen before a dark enemy.</summary>
        public static float FistOf(WarFamily f) { return f == WarFamily.Void ? 1.4f : 1f; }

        /// <summary>How high the crystals of a pound stand: as high as a man, a little different each.</summary>
        public static float Tall(WarFamily f, float chance)
        {
            float tall = f == WarFamily.Glass ? 2.05f : f == WarFamily.Void ? 1.55f : 1.8f;
            return tall * (0.85f + 0.3f * Mathf.Clamp01(chance));
        }

        /// <summary>How bright a piece is at share t of its life: the hit is one hard frame, then a fast fall.</summary>
        public static float Fall(float t)
        {
            t = Mathf.Clamp01(t);
            return (1f - t) * (1f - t);
        }

        /// <summary>The dark body a family lays beside its light, so it reads against bright stone.</summary>
        public static Color Body(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.085f, 0.03f, 0.018f, 1f);
                case WarFamily.Storm: return new Color(0.015f, 0.085f, 0.095f, 1f);
                case WarFamily.Void: return new Color(0.012f, 0.008f, 0.022f, 1f);
                default: return new Color(0.04f, 0.11f, 0.21f, 1f);
            }
        }

        /// <summary>
        /// The saturated light of a family (deep lava orange, teal, deep purple, clear ice blue). The drawing table doubles it
        /// (it blooms), so every value here is chosen to keep its hue when doubled: nothing turns white.
        /// </summary>
        public static Color Light(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.17f, 0.018f, 1f);
                case WarFamily.Storm: return new Color(0.08f, 0.60f, 0.42f, 1f);
                case WarFamily.Void: return new Color(0.32f, 0.10f, 0.75f, 1f);
                default: return new Color(0.10f, 0.32f, 0.80f, 1f);
            }
        }

        /// <summary>The hottest edge of a family. Never plain white, also when doubled: its weakest colour stays under a half.</summary>
        public static Color Edge(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.30f, 0.045f, 1f);
                case WarFamily.Storm: return new Color(0.35f, 1f, 0.85f, 1f);
                case WarFamily.Void: return new Color(0.52f, 0.34f, 1f, 1f);
                default: return new Color(0.30f, 0.45f, 1f, 1f);
            }
        }

        /// <summary>
        /// How much of a thing that stands on the ground may be shown this far (in metres, flat) from the camera: nothing
        /// within 2.2 m, half size up to 3.6 m, all of it beyond. A pound around him must not fill the camera behind him.
        /// </summary>
        public static float NearCamera(float metres) { return metres < 2.2f ? 0f : metres < 3.6f ? 0.5f : 1f; }

        /// <summary>From Rare up a second spark in the rarity colour; Legendary and Mythic one extra ring of small shards.</summary>
        public static bool Rim(int rarity) { return rarity >= 2; }

        /// <summary>True for Legendary and Mythic.</summary>
        public static bool ShardRing(int rarity) { return rarity >= 4; }
    }
}
