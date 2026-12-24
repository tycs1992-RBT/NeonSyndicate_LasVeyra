using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How one crystal family looks after dark.</summary>
    public struct NightFamilyLook
    {
        /// <summary>How far the body turns into dark stone at night (0 keeps the day body, 1 is all dark).</summary>
        public float Dark;
        /// <summary>Extra gain on the thin lit rim.</summary>
        public float Glow;
        /// <summary>x crust with glowing seams, y bright threads, z gain on the heart, w how much the light dies toward the tip.</summary>
        public Vector4 Look;
        /// <summary>The colour of the light a crystal of this family lays on the ground at its foot.</summary>
        public Vector3 Pool;
    }

    /// <summary>
    /// The numbers of the night look, with no engine calls so they can be tested: what each crystal family does after dark,
    /// the cool fill the moon lays on everything, which crystals near the eye get a pool of light and how the pools fade.
    /// </summary>
    public static class LookNightRules
    {
        /// <summary>Pools the shaders take (LookCommon.hlsl, _LookPool).</summary>
        public const int MostPools = 8;
        /// <summary>Fires whose soot the shaders take (LookCommon.hlsl, _LookSoot).</summary>
        public const int MostFires = 4;
        /// <summary>No pool is drawn for a crystal further from the eye than this, in metres.</summary>
        public const float PoolSight = 75f;
        /// <summary>A crystal lower than this lays no pool: its light would be a dot.</summary>
        public const float SmallestGlow = 0.8f;
        /// <summary>Squares of the grid the crystals are kept in, in metres.</summary>
        public const float GridCell = 40f;

        /// <summary>
        /// The moon's cool fill at full night, in the linear light of the shaders. The sky light of a clear night is
        /// (0.020, 0.024, 0.036), which leaves paving at about a fiftieth of its day value: joints and faces drown.
        /// This adds about one and a half times that again, from the side of the moon, so shapes keep a lit and a dark side.
        /// </summary>
        public static readonly Vector3 MoonFill = new Vector3(0.028f, 0.037f, 0.060f);
        /// <summary>How much of the moon's fill also draws a thin cool rim on what stands against it (people, pillars).</summary>
        public const float MoonRim = 1f;

        /// <summary>The moon's fill for a night factor (0 day, 1 night) and how sheltered the eye is (1 under a roof).</summary>
        public static Vector4 Moon(float night, float inside)
        {
            float k = Mathf.Clamp01((night - 0.25f) / 0.6f) * (1f - Mathf.Clamp01(inside));
            k = k * k * (3f - 2f * k);
            return new Vector4(MoonFill.x * k, MoonFill.y * k, MoonFill.z * k, MoonRim * k);
        }

        /// <summary>
        /// Where the fill comes from: the moon while it is up, else a high point on its side of the sky, so the fill
        /// never comes from below the ground.
        /// </summary>
        public static Vector3 MoonFrom(Vector3 toMoon)
        {
            Vector3 d = new Vector3(toMoon.x, Mathf.Max(toMoon.y, 0.35f), toMoon.z);
            float l = d.magnitude;
            return l < 1e-4f ? Vector3.up : d / l;
        }

        /// <summary>The night look of a family ("ember", "storm", "void", "glass"; anything else is left as by day).</summary>
        public static NightFamilyLook Family(string family)
        {
            switch (family)
            {
                // A crust that has cooled to dark red, with the molten heart showing in its seams.
                case "ember": return new NightFamilyLook { Dark = 0.95f, Glow = 0.5f, Look = new Vector4(1f, 0f, 1.0f, 0.85f), Pool = new Vector3(2.60f, 0.52f, 0.07f) };
                // Stays teal; thin bright threads wander through it and flicker slowly.
                case "storm": return new NightFamilyLook { Dark = 0.95f, Glow = 0.5f, Look = new Vector4(0f, 1.8f, 0.6f, 0.70f), Pool = new Vector3(0.12f, 1.50f, 1.65f) };
                // Clear ice with dark depths and a pale blue heart, never plain white.
                case "glass": return new NightFamilyLook { Dark = 0.92f, Glow = 0.5f, Look = new Vector4(0f, 0f, 2.2f, 0.80f), Pool = new Vector3(0.42f, 1.08f, 1.70f) };
                // Dark stone with a burning violet heart.
                case "void": return new NightFamilyLook { Dark = 1f, Glow = 0.5f, Look = new Vector4(0f, 0f, 2.4f, 0.85f), Pool = new Vector3(0.85f, 0.18f, 2.30f) };
                default: return new NightFamilyLook { Dark = 0f, Glow = 0f, Look = new Vector4(0f, 0f, 1f, 0f), Pool = Vector3.zero };
            }
        }

        /// <summary>The index of a family for the pool table (0 ember, 1 storm, 2 void, 3 glass, the order of WarFamily).</summary>
        public static int FamilyIndex(string family)
        {
            switch (family)
            {
                case "ember": return 0;
                case "storm": return 1;
                case "glass": return 3;
                default: return 2;
            }
        }

        /// <summary>The family name for an index of the pool table.</summary>
        public static string FamilyName(int index)
        {
            switch (index)
            {
                case 0: return "ember";
                case 1: return "storm";
                case 3: return "glass";
                default: return "void";
            }
        }

        /// <summary>True for the kit parts that are grown crystals and so glow at night.</summary>
        public static bool Glows(string part)
        {
            return part != null && (part.StartsWith("cluster_", System.StringComparison.Ordinal) || part.StartsWith("solo_", System.StringComparison.Ordinal)
                                    || part.StartsWith("wild_sprout_", System.StringComparison.Ordinal));
        }

        /// <summary>How far the light of a crystal of a height reaches over the ground, in metres.</summary>
        public static float PoolReach(float height)
        {
            return Mathf.Clamp(height * 1.5f, 1.2f, 14f);
        }

        /// <summary>
        /// How strong a pool is drawn (0 to 1) for its distance from the eye. cut is the distance of the nearest crystal
        /// that got no pool: pools fade out toward it, so the ninth crystal walking into reach never makes a pool pop.
        /// </summary>
        public static float PoolFade(float distance, float cut)
        {
            cut = Mathf.Min(cut, PoolSight);
            if (cut <= 0.01f) return 0f;
            float k = Mathf.Clamp01((cut - distance) / (cut * 0.3f));
            return k * k * (3f - 2f * k);
        }

        /// <summary>
        /// Picks the nearest crystals to the eye. spots: xyz foot, w reach. Fills picks (indices into spots, nearest first,
        /// at most `most`) and returns the distance of the nearest one left out (PoolSight when none was left out).
        /// A crystal counts as nearer by its reach, so a big one far off wins over a sprout at the same distance.
        /// </summary>
        public static float Pick(Vector3 eye, IList<Vector4> spots, IList<int> candidates, int most, List<int> picks, List<float> distances)
        {
            picks.Clear();
            distances.Clear();
            float cut = PoolSight;
            int n = candidates != null ? candidates.Count : spots.Count;
            for (int c = 0; c < n; c++)
            {
                int i = candidates != null ? candidates[c] : c;
                Vector4 s = spots[i];
                float dx = s.x - eye.x, dy = s.y - eye.y, dz = s.z - eye.z;
                float d = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy + dz * dz) - s.w);
                if (d >= cut) continue;
                int at = picks.Count;
                while (at > 0 && distances[at - 1] > d) at--;
                picks.Insert(at, i);
                distances.Insert(at, d);
                if (picks.Count > most)
                {
                    cut = distances[most];
                    picks.RemoveAt(most);
                    distances.RemoveAt(most);
                }
            }
            return cut;
        }

        /// <summary>The key of the grid square a point lies in.</summary>
        public static long Key(float x, float z)
        {
            return ((long)Mathf.FloorToInt(x / GridCell) << 32) ^ (uint)Mathf.FloorToInt(z / GridCell);
        }

        /// <summary>How far the soot of a fire reaches up a wall and over the ground, for the size of the fire in metres.</summary>
        public static float SootReach(float size)
        {
            return Mathf.Clamp(size * 2.2f, 0.8f, 5f);
        }
    }
}
