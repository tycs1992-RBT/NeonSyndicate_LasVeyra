using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The second half of the plan: spots with nothing in sight, the widest empty places, and the rows.</summary>
    public static partial class AvenueRules
    {
        /// <summary>The raster on which the main streets are checked.</summary>
        public const float CheckStep = 14f;

        /// <summary>Every open point beside a main street of the core, nearest to home first.</summary>
        public static List<Vector3> CheckPoints(CityLayout L, List<AvenueStreet> streets)
        {
            List<Vector3> list = new List<Vector3>();
            Vector3 at;
            for (float x = -CityLayout.CoreHalf + CheckStep * 0.5f; x < CityLayout.CoreHalf; x += CheckStep)
                for (float z = -CityLayout.CoreHalf + CheckStep * 0.5f; z < CityLayout.CoreHalf; z += CheckStep)
                {
                    Vector3 p = new Vector3(x, 0f, z);
                    if (ToStreet(streets, p, true, out at) > Beside || L.IsInsideBuilding(p, 0.5f)) continue;
                    if (L.OpenGardenR2.Width > 1f && L.OpenGardenR2.Inset(8f).Contains(p)) continue;
                    list.Add(p);
                }
            Vector3 home = L.RealmCourt04OB;
            list.Sort((a, b) => { float d = MathUtil.FlatSqrDistance(a, home) - MathUtil.FlatSqrDistance(b, home); return d < 0f ? -1 : d > 0f ? 1 : a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z); });
            return list;
        }

        /// <summary>Wherever a point beside a main street has nothing near, something is set as close as the ground allows.</summary>
        private static void Sights(Work w)
        {
            List<Vector3> points = CheckPoints(w.L, w.P.Streets);
            w.P.Points = points.Count;
            const float want = Sight - 2.5f;
            for (int i = 0; i < points.Count; i++)
            {
                if (w.P.Nearest(points[i]) <= want) { w.P.Covered++; continue; }
                Vector3 street;
                ToStreet(w.P.Streets, points[i], true, out street);
                if (Near(w, points[i], street, want)) w.P.Covered++;
                else w.P.NoRoom++;
            }
        }

        private static bool Near(Work w, Vector3 point, Vector3 street, float reach)
        {
            // First a real scene, then a small one, last a pair of row spots for the narrow places.
            for (int size = 0; size < 3; size++)
            {
                if (size < 2 && w.P.Copies > SceneCopies - 60) continue;
                AvenueScene[] s = new AvenueScene[2];
                for (int i = 0; i < s.Length; i++)
                    s[i] = size == 0 ? AvenueScenes.Make(Next(w, AvenueScenes.Street), w.R.Range(1, 1 << 24))
                        : size == 1 ? AvenueScenes.Make(AvenueScenes.Small[w.R.Range(0, AvenueScenes.Small.Length)], w.R.Range(1, 1 << 24)) : Pair(w.P.Copies > SceneCopies ? 0 : w.R.Range(0, 3), w.R.Range(1, 1 << 24));
                float turn = w.R.Range(0f, 360f);
                for (float r = 0f; r < reach - 1f; r += 6f)
                {
                    int around = r < 1f ? 1 : Mathf.Min(16, 5 + Mathf.RoundToInt(r * 0.3f));
                    for (int k = 0; k < around; k++)
                    {
                        float a = (turn + k * 360f / around) * Mathf.Deg2Rad;
                        Vector3 at = point + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                        Vector3 to = MathUtil.Flat(street - at);
                        float yaw = to.sqrMagnitude > 1f ? MathUtil.YawOf(to) : turn;
                        for (int i = 0; i < s.Length; i++)
                        {
                            if (!Fits(w.G, s[i], at, yaw)) continue;
                            Put(w, s[i], at, yaw);
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>Two row spots side by side, for a place too narrow for a scene.</summary>
        private static AvenueScene Pair(int what, int seed)
        {
            AvenueScene s = AvenueScenes.Spot(what == 0 ? 3 : what == 1 ? 0 : 6, seed), b = AvenueScenes.Spot(what == 0 ? 1 : 4, seed + 5);
            Vector3 d = new Vector3(what == 1 ? 1.9f : 1.75f, 0f, 0.2f);
            for (int i = 0; i < b.Pieces.Count; i++) { AvenuePiece p = b.Pieces[i]; p.At += d; p.Spot += d; s.Pieces.Add(p); }
            for (int i = 0; i < b.Lamps.Count; i++) { AvenueLamp l = b.Lamps[i]; l.At += d; s.Lamps.Add(l); }
            AvenueScenes.Measure(s);
            return s;
        }

        // ------------------------------------------------------------------ the feet of the towers

        /// <summary>Heaps of fallen stone against the walls of the highest houses, spread over the core.</summary>
        private static void Feet(Work w, int most)
        {
            List<Building> high = new List<Building>();
            foreach (Block b in w.L.Blocks) foreach (Lot lot in b.Lots) foreach (Building h in lot.Buildings) if (h.Height > 20f) high.Add(h);
            high.Sort((a, b) => { float x = MathUtil.FlatSqrDistance(Middle(a), w.Home), y = MathUtil.FlatSqrDistance(Middle(b), w.Home); return x != y ? x.CompareTo(y) : Middle(a).x.CompareTo(Middle(b).x); });
            List<Vector3> set = new List<Vector3>();
            for (int i = 0; i < high.Count && set.Count < most; i++)
            {
                RectF f = high[i].Footprint;
                Vector3 mid = Middle(high[i]);
                bool near = false;
                float apart = MathUtil.FlatDistance(mid, w.Home) < HomeReach ? 60f : 110f;
                for (int k = 0; k < set.Count && !near; k++) near = MathUtil.FlatDistance(set[k], mid) < apart;
                if (near) continue;
                AvenueScene s = AvenueScenes.Make(AvenueKind.TowerRubble, w.R.Range(1, 1 << 24));
                int first = w.R.Range(0, 4);
                for (int k = 0; k < 36; k++)
                {
                    // Four walls, nine places on each.
                    int wall = (first + k) % 4;
                    float along = ((k / 4 * 4 + first) % 9 - 4) * 0.1f, yaw = wall * 90f;
                    Vector3 n = MathUtil.DirFromYaw(yaw), t = new Vector3(n.z, 0f, -n.x);
                    float half = Mathf.Abs(n.x) > 0.5f ? f.Width * 0.5f : f.Depth * 0.5f, wide = Mathf.Abs(n.x) > 0.5f ? f.Depth : f.Width;
                    Vector3 at = mid + n * (half + 2.95f) + t * (wide * along);
                    if (!Fits(w.G, s, at, yaw)) continue;
                    Put(w, s, at, yaw);
                    set.Add(at);
                    break;
                }
            }
        }

        private static Vector3 Middle(Building b) { return new Vector3((b.Footprint.X0 + b.Footprint.X1) * 0.5f, 0f, (b.Footprint.Z0 + b.Footprint.Z1) * 0.5f); }

        // ------------------------------------------------------------------ the widest empty places

        /// <summary>An empty circle of the core: nothing stands inside it.</summary>
        public struct Hole
        {
            /// <summary>The middle, and the distance from there to the nearest thing.</summary>
            public Vector3 At;
            /// <summary>The distance in metres.</summary>
            public float Radius;
        }

        private const float HoleStep = 10f;
        private const int HoleSize = 160;

        /// <summary>For each raster point of the core the distance to the nearest thing (house, prop, rock, tree); inside a house 0.</summary>
        public static float[] Emptiness(CityLayout L, AvenuePlan plan)
        {
            float[] field = new float[HoleSize * HoleSize];
            for (int i = 0; i < field.Length; i++) field[i] = 90f;
            foreach (Block b in L.Blocks) foreach (Lot lot in b.Lots) foreach (Building h in lot.Buildings) Stamp(field, h.Footprint);
            foreach (PropSpot p in L.Props) Stamp(field, p.Pos, 0.5f);
            foreach (WildScenery04OC p in L.WildScenery04OC) Stamp(field, p.Position, Mathf.Max(p.Size.x, p.Size.z) * 0.5f);
            foreach (RealmRock04OB p in L.Landscape04OB) Stamp(field, p.Position, Mathf.Max(p.Size.x, p.Size.z) * 0.5f);
            if (plan != null) foreach (AvenueScene s in plan.Scenes) for (int i = 0; i < s.Pieces.Count; i++) Stamp(field, s.Pieces[i].Spot, s.Pieces[i].Room);
            return field;
        }

        private static Vector3 PointOf(int i, int j) { return new Vector3((i + 0.5f) * HoleStep - CityLayout.CoreHalf, 0f, (j + 0.5f) * HoleStep - CityLayout.CoreHalf); }

        private static void Stamp(float[] field, Vector3 p, float radius) { Stamp(field, new RectF(p.x - radius * 0.7f, p.z - radius * 0.7f, p.x + radius * 0.7f, p.z + radius * 0.7f)); }

        private static void Stamp(float[] field, RectF r)
        {
            const float far = 90f;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((r.X0 - far + CityLayout.CoreHalf) / HoleStep)), i1 = Mathf.Min(HoleSize - 1, Mathf.CeilToInt((r.X1 + far + CityLayout.CoreHalf) / HoleStep));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((r.Z0 - far + CityLayout.CoreHalf) / HoleStep)), j1 = Mathf.Min(HoleSize - 1, Mathf.CeilToInt((r.Z1 + far + CityLayout.CoreHalf) / HoleStep));
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    float x = (i + 0.5f) * HoleStep - CityLayout.CoreHalf, z = (j + 0.5f) * HoleStep - CityLayout.CoreHalf;
                    float dx = Mathf.Max(0f, Mathf.Max(r.X0 - x, x - r.X1)), dz = Mathf.Max(0f, Mathf.Max(r.Z0 - z, z - r.Z1));
                    float d = dx * dx + dz * dz;
                    int k = i * HoleSize + j;
                    if (d < field[k] * field[k]) field[k] = Mathf.Sqrt(d);
                }
        }

        /// <summary>The largest empty circles of the core that do not overlap, largest first.</summary>
        public static List<Hole> Holes(CityLayout L, AvenuePlan plan, int count)
        {
            float[] field = Emptiness(L, plan);
            List<Hole> list = new List<Hole>();
            while (list.Count < count)
            {
                int best = -1;
                for (int k = 0; k < field.Length; k++) if (field[k] > 0f && (best < 0 || field[k] > field[best])) best = k;
                if (best < 0) break;
                Hole h = new Hole { At = PointOf(best / HoleSize, best % HoleSize), Radius = field[best] };
                list.Add(h);
                for (int k = 0; k < field.Length; k++)
                    if (field[k] > 0f && MathUtil.FlatDistance(PointOf(k / HoleSize, k % HoleSize), h.At) < h.Radius + field[k] * 0.6f) field[k] = 0f;
            }
            return list;
        }

        /// <summary>Sets big scenes into the widest empty places of the core, one after another.</summary>
        private static void Gaps(Work w, int most)
        {
            float[] field = Emptiness(w.L, w.P);
            for (int n = 0; n < most * 2 && w.P.Copies < SceneCopies; n++)
            {
                int best = -1;
                for (int k = 0; k < field.Length; k++) if (field[k] > 26f && (best < 0 || field[k] > field[best])) best = k;
                if (best < 0) return;
                Vector3 at = PointOf(best / HoleSize, best % HoleSize), street;
                ToStreet(w.P.Streets, at, false, out street);
                float before = field[best];
                if (Wide(w, at, street, before * 0.45f)) { AvenueScene s = w.P.Scenes[w.P.Scenes.Count - 1]; for (int i = 0; i < s.Pieces.Count; i++) Stamp(field, s.Pieces[i].Spot, s.Pieces[i].Room); if (field[best] >= before) field[best] = 0f; }
                else
                    for (int k = 0; k < field.Length; k++) if (field[k] > 0f && MathUtil.FlatDistance(PointOf(k / HoleSize, k % HoleSize), at) < before * 0.35f) field[k] = 0f;
            }
        }

        private static bool Wide(Work w, Vector3 middle, Vector3 street, float reach)
        {
            for (int tries = 0; tries < 3; tries++)
            {
                AvenueScene s = AvenueScenes.Make(tries < 2 ? Next(w, AvenueScenes.Wide) : AvenueKind.TreeRing, w.R.Range(1, 1 << 24));
                for (float r = 0f; r <= reach; r += 5f)
                    for (int k = 0; k < (r < 1f ? 1 : 8); k++)
                    {
                        float a = (k * 45f + r * 9f) * Mathf.Deg2Rad;
                        Vector3 at = middle + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r, to = MathUtil.Flat(street - at);
                        float yaw = to.sqrMagnitude > 1f ? MathUtil.YawOf(to) : 0f;
                        if (!Fits(w.G, s, at, yaw)) continue;
                        Put(w, s, at, yaw);
                        return true;
                    }
            }
            return false;
        }

        // ------------------------------------------------------------------ rows

        /// <summary>What alternates along a street.</summary>
        private static readonly int[][] Patterns = { new[] { 0, 1, 0, 4 }, new[] { 2, 0, 1, 2 }, new[] { 0, 5, 0, 1 }, new[] { 6, 0, 3, 1 }, new[] { 2, 4, 0, 3 }, new[] { 0, 1, 7, 0 } };

        /// <summary>Lines of trees, lamps, hedges, banners and old columns along both edges, near home first, until the budget is used.</summary>
        private static void Rows(Work w)
        {
            List<int> order = new List<int>();
            for (int i = 0; i < w.P.Streets.Count; i++) order.Add(i);
            order.Sort((a, b) => w.P.Streets[a].Home != w.P.Streets[b].Home ? w.P.Streets[a].Home.CompareTo(w.P.Streets[b].Home) : a.CompareTo(b));
            foreach (int id in order)
            {
                AvenueStreet street = w.P.Streets[id];
                float edge = street.Half + (street.Paved ? AvenueGround.PathRoom : AvenueGround.RoadRoom) + 0.1f;
                int[] pattern = Patterns[(id * 5 + w.L.Seed) % Patterns.Length];
                for (int i = 1; i < street.Points.Count; i++)
                {
                    Vector3 a = street.Points[i - 1], b = street.Points[i];
                    float len = MathUtil.FlatDistance(a, b);
                    if (len < 8f) continue;
                    Vector3 along = (b - a) / len, side = new Vector3(along.z, 0f, -along.x);
                    for (int k = -1; k <= 1; k += 2) Row(w, a, along, side * k, len, edge, pattern);
                }
            }
        }

        private static void Row(Work w, Vector3 a, Vector3 along, Vector3 outward, float len, float edge, int[] pattern)
        {
            AvenueScene row = null;
            int n = 0;
            float yaw = MathUtil.YawOf(-outward);
            for (float t = 5f; t < len - 3f; n++)
            {
                Vector3 road = a + along * t;
                int ring = RingOf(road, w.Home);
                float step = ring == 0 ? 12f : ring == 1 ? 17f : 34f;
                bool full = w.P.Copies >= MostCopies - 3;
                if (full) step *= 2.2f;
                t += step;
                if (Mathf.Max(Mathf.Abs(road.x), Mathf.Abs(road.z)) > AvenueGround.Reach) continue;
                AvenueScene spot = AvenueScenes.Spot(pattern[n % pattern.Length], w.R.Range(1, 1 << 24));
                if (full) spot = AvenueScenes.Spot(n % 3 == 0 ? 5 : n % 3 == 1 ? 1 : 4, w.R.Range(1, 1 << 24));
                Vector3 at = road + outward * (edge + spot.Front);
                if (!Fits(w.G, spot, at, yaw)) { at += outward * 2.2f; if (!Fits(w.G, spot, at, yaw)) { row = null; continue; } }
                Set(spot, at, yaw);
                for (int i = 0; i < spot.Pieces.Count; i++) w.G.Circle(spot.Pieces[i].Spot, spot.Pieces[i].Room, 1.1f, AvenueWhy.Scene);
                w.P.Copies += spot.Copies;
                w.P.Anchors.Add(at);
                if (row == null || row.Pieces.Count > 7)
                {
                    row = spot;
                    row.Ring = RingOf(at, w.Home);
                    w.P.Scenes.Add(row);
                    continue;
                }
                row.Pieces.AddRange(spot.Pieces);
                row.Lamps.AddRange(spot.Lamps);
                row.Radius = Mathf.Max(row.Radius, MathUtil.FlatDistance(row.At, at) + 2f);
            }
        }
    }
}
