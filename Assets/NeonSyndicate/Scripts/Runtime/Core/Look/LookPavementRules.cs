using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One busy street between two crossings: its two ends, half the width of the road and how far each crossing reaches.</summary>
    public struct StreetRun { public float Ax, Az, Bx, Bz, Half, EndA, EndB; }

    /// <summary>A circle nothing may stand in: a door, a stop, a place of a quest, a thing that is there already.</summary>
    public struct StreetClear { public float X, Z, R; }

    /// <summary>One thing on the pavement. Kind is an index into LookPavementRules.Parts; Yaw (degrees) looks from the street to the wall.</summary>
    public struct StreetThing { public int Kind; public float X, Z, Yaw; }

    /// <summary>Two to four things that stand together. Along: metres from the first end of the run. Side: 1 left, -1 right.</summary>
    public struct StreetGroup { public int Run, Side, First, Count; public float Along; }

    /// <summary>Everything the planner decided, and how many groups found no free place.</summary>
    public sealed class StreetPlan
    {
        public readonly List<StreetGroup> Groups = new List<StreetGroup>();
        public readonly List<StreetThing> Things = new List<StreetThing>();
        public int Refused;
    }

    /// <summary>
    /// Pure planner of the street life (maker streets2): along every busy street a group of two to four things every 35
    /// to 50 metres, on alternating sides, with their backs to the wall, never near a crossing or inside a circle that
    /// must stay clear, and always with 1.6 m of free pavement beside them. At most 260 groups in the whole city.
    /// </summary>
    public static class LookPavementRules
    {
        /// <summary>The start of the style of a street thing ("street_ember"); LookPlate.Surface turns it into materials.</summary>
        public const string Style = "street_";
        public const int MostGroups = 260;
        /// <summary>The pavement between kerb and lot line (CityLayout.SidewalkWidth) and the gap between a thing's back and the wall.</summary>
        public const float Pavement = 4f, BackGap = 0.15f;
        /// <summary>The free way that must stay beside every thing.</summary>
        public const float FreeWay = 1.6f;
        public const float StepLow = 35f, StepHigh = 50f;
        /// <summary>How far a group keeps from where a crossing ends.</summary>
        public const float EndClear = 9f;
        private const float Gap = 0.55f;

        /// <summary>The part files: trough, stall, banner, bench round a lamp, hand cart, wall fountain, candle shrine, crates.</summary>
        public static readonly string[] Parts = { "street_trough", "street_stall", "street_banner", "street_bench", "street_cart", "street_fountain", "street_shrine", "street_crates" };
        /// <summary>Metres along the street, metres from front to back, and from the part's own middle to its back.</summary>
        public static readonly float[] Along = { 2.0f, 2.64f, 1.72f, 2.12f, 3.32f, 1.6f, 1.2f, 1.68f };
        public static readonly float[] Depth = { 0.72f, 1.77f, 0.68f, 2.12f, 1.14f, 1.2f, 0.64f, 1.26f };
        public static readonly float[] Back = { 0.31f, 0.68f, 0.34f, 1.06f, 0.57f, 0.48f, 0.5f, 0.47f };
        /// <summary>The large things: a group holds one of them at most.</summary>
        private static readonly bool[] Large = { false, true, false, true, true, false, false, false };
        /// <summary>Things with crystal or candle light that the night pass should know.</summary>
        public static readonly bool[] Glows = { true, true, false, true, false, true, true, false };

        /// <summary>The free pavement left beside a thing of a kind.</summary>
        public static float Free(int kind) { return Pavement - BackGap - Depth[kind]; }

        /// <summary>True for the streets of the city proper: no highway, no country road, no outland.</summary>
        public static bool Busy(RoadKind kind, District district)
        {
            if (kind != RoadKind.Street && kind != RoadKind.Avenue && kind != RoadKind.Boulevard) return false;
            return district == District.LasVeyraCore || district == District.GlassHeights || district == District.MirageStrip
                   || district == District.OldSilver || district == District.BrassProjects || district == District.SunkenRow;
        }

        /// <summary>A steady number from three, the same on every machine.</summary>
        public static uint Hash(int a, int b, int c)
        {
            uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u + 974711u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        private static float Unit(uint h) { return (h & 0xffff) / 65535f; }

        /// <summary>Plans the whole city. runs: the busy streets; clear: what must stay free; seed: the city's seed.</summary>
        public static StreetPlan Plan(IList<StreetRun> runs, IList<StreetClear> clear, int seed, int most = MostGroups)
        {
            StreetPlan plan = new StreetPlan();
            if (runs == null) return plan;
            List<StreetThing> group = new List<StreetThing>(4);
            for (int r = 0; r < runs.Count; r++)
            {
                StreetRun run = runs[r];
                float dx = run.Bx - run.Ax, dz = run.Bz - run.Az, length = Mathf.Sqrt(dx * dx + dz * dz);
                float from = run.EndA + EndClear, to = length - run.EndB - EndClear;
                if (length < 1f || to - from < 8f) continue;
                uint h = Hash(seed, r, 0);
                float s = from + 4f + Unit(h) * 10f;
                int side = (h & 0x10000) == 0 ? 1 : -1;
                for (int g = 0; s < to; g++)
                {
                    int count = 2 + (int)(Hash(seed, r, 100 + g) % 3u);
                    bool stands = false;
                    for (int attempt = 0; attempt < 3 && !stands; attempt++)
                        stands = Group(run, length, from, to, s + attempt * 4f, side, count, Hash(seed, r, 300 + g), clear, group);
                    if (stands)
                    {
                        plan.Groups.Add(new StreetGroup { Run = r, Side = side, First = plan.Things.Count, Count = group.Count, Along = s });
                        plan.Things.AddRange(group);
                    }
                    else plan.Refused++;
                    s += StepLow + Unit(Hash(seed, r, 200 + g)) * (StepHigh - StepLow);
                    side = -side;
                }
            }
            if (most >= 0 && plan.Groups.Count > most) Thin(plan, most);
            return plan;
        }

        /// <summary>Lays one group with its middle at a place along the run; false when any of its things would stand where it must not.</summary>
        private static bool Group(StreetRun run, float length, float from, float to, float middle, int side, int count, uint pick, IList<StreetClear> clear, List<StreetThing> into)
        {
            into.Clear();
            int[] kinds = new int[count];
            bool large = false;
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                int k = (int)((pick >> (i * 5)) % (uint)Parts.Length);
                for (int tries = 0; tries < Parts.Length && (Has(kinds, i, k) || (large && Large[k])); tries++) k = (k + 1) % Parts.Length;
                kinds[i] = k;
                large |= Large[k];
                total += Along[k] + (i > 0 ? Gap : 0f);
            }
            if (middle - total * 0.5f < from || middle + total * 0.5f > to) return false;
            float ux = (run.Bx - run.Ax) / length, uz = (run.Bz - run.Az) / length, nx = -uz * side, nz = ux * side;
            float yaw = Mathf.Atan2(nx, nz) * Mathf.Rad2Deg, at = middle - total * 0.5f;
            for (int i = 0; i < count; i++)
            {
                int k = kinds[i];
                float along = at + Along[k] * 0.5f, lot = run.Half + Pavement - BackGap;
                float bodyX = run.Ax + ux * along + nx * (lot - Depth[k] * 0.5f), bodyZ = run.Az + uz * along + nz * (lot - Depth[k] * 0.5f);
                float reach = Mathf.Max(Along[k], Depth[k]) * 0.5f;
                for (int c = 0; clear != null && c < clear.Count; c++)
                {
                    float ex = clear[c].X - bodyX, ez = clear[c].Z - bodyZ, far = clear[c].R + reach;
                    if (ex * ex + ez * ez < far * far) return false;
                }
                into.Add(new StreetThing { Kind = k, X = run.Ax + ux * along + nx * (lot - Back[k]), Z = run.Az + uz * along + nz * (lot - Back[k]), Yaw = yaw });
                at += Along[k] + Gap;
            }
            return true;
        }

        private static bool Has(int[] kinds, int n, int k)
        {
            for (int i = 0; i < n; i++) if (kinds[i] == k) return true;
            return false;
        }

        /// <summary>Keeps an even share of the groups when the city has more than it may show.</summary>
        private static void Thin(StreetPlan plan, int most)
        {
            List<StreetGroup> groups = new List<StreetGroup>(most);
            List<StreetThing> things = new List<StreetThing>(most * 4);
            int total = plan.Groups.Count;
            for (int i = 0; i < total; i++)
            {
                if ((long)(i + 1) * most / total == (long)i * most / total) continue;
                StreetGroup g = plan.Groups[i];
                int first = things.Count;
                for (int j = 0; j < g.Count; j++) things.Add(plan.Things[g.First + j]);
                g.First = first;
                groups.Add(g);
            }
            plan.Groups.Clear(); plan.Groups.AddRange(groups);
            plan.Things.Clear(); plan.Things.AddRange(things);
        }
    }
}
