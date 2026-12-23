using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Decides where the small scenes and rows beside the streets stand: along every street and paved way, where nothing is in
    /// sight, and in the widest empty places. Pure maths on the finished city: the same city and seed always give the same plan.
    /// </summary>
    public static partial class AvenueRules
    {
        /// <summary>How far a street reaches to both sides, and how near something must be there.</summary>
        public const float Beside = 60f, Sight = 45f;
        /// <summary>The most copies of kit parts, and how many of them the scenes may use before the rows come.</summary>
        public const int MostCopies = 2440, SceneCopies = 1900, RingCopies = 190;
        /// <summary>Inside this distance from the home court it is densest; the city core ends at CityLayout.CoreHalf.</summary>
        public const float HomeReach = 240f;

        private sealed class Work
        {
            public CityLayout L;
            public AvenueGround G;
            public readonly AvenuePlan P = new AvenuePlan();
            public GRand R;
            public Vector3 Home;
            public AvenueKind Last = AvenueKind.Row, Before = AvenueKind.Row;
        }

        private struct Candidate { public Vector3 Road, Out, Along; public AvenueStreet Street; public float Home, T; }

        /// <summary>Plans the whole city. The wilds and the extra reserved places may be null.</summary>
        public static AvenuePlan Plan(CityLayout L, WildsPlan wilds, IList<WildsLayout.Reserved> extra)
        {
            Work w = new Work { L = L, R = new GRand(L.Seed * 131 + 29), Home = L.RealmCourt04OB };
            w.G = w.P.Ground = AvenueGround.Of(L, wilds, extra);
            w.P.Streets = Streets(L);
            Feet(w, 26);
            Along(w, 0, 900);
            Along(w, 1, 1400);
            Sights(w);
            Gaps(w, 46);
            Along(w, 2, w.P.Copies + RingCopies);
            Rows(w);
            for (int i = 0; i < w.P.Scenes.Count; i++) { w.P.Scenes[i].Index = i; w.P.Props += w.P.Scenes[i].Pieces.Count - w.P.Scenes[i].Copies; }
            return w.P;
        }

        /// <summary>0 near home, 1 in the core, 2 outside.</summary>
        public static int RingOf(Vector3 p, Vector3 home)
        {
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > CityLayout.CoreHalf) return 2;
            return MathUtil.FlatDistance(p, home) < HomeReach ? 0 : 1;
        }

        // ------------------------------------------------------------------ the streets

        /// <summary>All roads and paved ways up to the ring, the garden paths left out.</summary>
        public static List<AvenueStreet> Streets(CityLayout L)
        {
            List<AvenueStreet> list = new List<AvenueStreet>();
            Vector3 home = L.RealmCourt04OB;
            foreach (RoadEdge e in L.Edges)
            {
                AvenueStreet s = new AvenueStreet { Name = e.Name, Half = e.Width * 0.5f, Main = e.Kind != RoadKind.Highway };
                s.Points.Add(MathUtil.Flat(L.Nodes[e.A].Pos));
                s.Points.Add(MathUtil.Flat(L.Nodes[e.B].Pos));
                list.Add(s);
            }
            HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
            {
                if (r.Points.Count < 2 || r.Id.StartsWith(OpenGroundR2.PathId, StringComparison.Ordinal) || !known.Add(r.Id)) continue;
                AvenueStreet s = new AvenueStreet { Name = r.Id, Half = r.Width * 0.5f, Paved = true, Main = r.Width >= 5f };
                foreach (Vector3 p in r.Points) s.Points.Add(MathUtil.Flat(p));
                list.Add(s);
            }
            foreach (AvenueStreet s in list)
            {
                s.Home = float.MaxValue;
                for (int i = 1; i < s.Points.Count; i++) s.Home = Mathf.Min(s.Home, CityLayout.SegmentDistance04OC(home, s.Points[i - 1], s.Points[i]));
            }
            return list;
        }

        /// <summary>The distance from a point to the middle of the nearest main street, and the point there.</summary>
        public static float ToStreet(List<AvenueStreet> streets, Vector3 p, bool mainOnly, out Vector3 at)
        {
            float best = float.MaxValue;
            at = p;
            for (int s = 0; s < streets.Count; s++)
            {
                if (mainOnly && !streets[s].Main) continue;
                List<Vector3> pts = streets[s].Points;
                for (int i = 1; i < pts.Count; i++)
                {
                    float ax = pts[i].x - pts[i - 1].x, az = pts[i].z - pts[i - 1].z, len = ax * ax + az * az;
                    float t = len > 0.0001f ? Mathf.Clamp01(((p.x - pts[i - 1].x) * ax + (p.z - pts[i - 1].z) * az) / len) : 0f;
                    float x = pts[i - 1].x + ax * t, z = pts[i - 1].z + az * t, d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z);
                    if (d >= best) continue;
                    best = d;
                    at = new Vector3(x, 0f, z);
                }
            }
            return Mathf.Sqrt(best);
        }

        private static float Gap(float home, bool outside) { return outside ? 74f : home < HomeReach ? 29f : home < 520f ? 40f : 52f; }

        // ------------------------------------------------------------------ scenes along the streets

        /// <summary>Walks along every street in one ring (near home, core, outside) and sets scenes on both sides.</summary>
        private static void Along(Work w, int ring, int copies)
        {
            List<Candidate> all = new List<Candidate>();
            for (int s = 0; s < w.P.Streets.Count; s++)
            {
                AvenueStreet street = w.P.Streets[s];
                float carry = 9f + (s * 7) % 11;
                for (int i = 1; i < street.Points.Count; i++)
                {
                    Vector3 a = street.Points[i - 1], b = street.Points[i];
                    float len = MathUtil.FlatDistance(a, b);
                    if (len < 1f) continue;
                    Vector3 along = (b - a) / len, side = new Vector3(along.z, 0f, -along.x);
                    int n = 0;
                    for (float t = carry; t < len; n++)
                    {
                        Vector3 p = a + along * t;
                        float home = MathUtil.FlatDistance(p, w.Home);
                        int here = RingOf(p, w.Home);
                        if (here == ring && Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < AvenueGround.Reach)
                            for (int k = -1; k <= 1; k += 2) all.Add(new Candidate { Road = p, Along = along, Out = side * k, Street = street, Home = home, T = t });
                        t += Gap(home, here == 2) * (street.Paved ? 0.9f : 1f);
                    }
                    carry = Mathf.Max(4f, carry * 0.5f);
                }
            }
            all.Sort((x, y) => x.Home != y.Home ? x.Home.CompareTo(y.Home) : x.T != y.T ? x.T.CompareTo(y.T) : x.Out.x != y.Out.x ? x.Out.x.CompareTo(y.Out.x) : x.Out.z.CompareTo(y.Out.z));
            for (int i = 0; i < all.Count && w.P.Copies < copies; i++) AtSide(w, all[i]);
        }

        private static readonly float[] Back = { 0f, 1.5f, 3.5f, 6f, 9f, 13f, 18f, 24f }, Shift = { 0f, 4f, -4f, 8f, -8f };

        /// <summary>One scene at the side of a street, as near to it as the ground allows.</summary>
        private static void AtSide(Work w, Candidate c)
        {
            float apart = Gap(c.Home, RingOf(c.Road, w.Home) == 2) * 0.78f, edge = c.Street.Half + (c.Street.Paved ? AvenueGround.PathRoom : AvenueGround.RoadRoom);
            if (NearScene(w, c.Road + c.Out * (edge + 5f), apart * 0.8f)) return;
            float yaw = MathUtil.YawOf(-c.Out) + w.R.Range(-7f, 7f);
            for (int tries = 0; tries < 5; tries++)
            {
                AvenueKind kind = tries < 4 ? Next(w, AvenueScenes.Street) : AvenueScenes.Small[w.R.Range(0, AvenueScenes.Small.Length)];
                AvenueScene s = AvenueScenes.Make(kind, w.R.Range(1, 1 << 24));
                for (int b = 0; b < Back.Length; b++)
                    for (int k = 0; k < Shift.Length; k++)
                    {
                        Vector3 at = c.Road + c.Out * (edge + 0.1f + s.Front + Back[b]) + c.Along * Shift[k];
                        if (!Fits(w.G, s, at, yaw) || NearScene(w, at, apart)) continue;
                        Put(w, s, at, yaw);
                        return;
                    }
            }
        }

        /// <summary>The next kind from a list, never the same twice in a row.</summary>
        private static AvenueKind Next(Work w, AvenueKind[] from)
        {
            AvenueKind k = from[w.R.Range(0, from.Length)];
            for (int i = 0; i < 4 && (k == w.Last || k == w.Before); i++) k = from[w.R.Range(0, from.Length)];
            return k;
        }

        private static bool NearScene(Work w, Vector3 at, float apart)
        {
            List<AvenueScene> all = w.P.Scenes;
            float d2 = apart * apart;
            for (int i = 0; i < all.Count; i++) if (all[i].Kind != AvenueKind.Row && MathUtil.FlatSqrDistance(all[i].At, at) < d2) return true;
            return false;
        }

        /// <summary>True when every piece of a scene has its ground at a place.</summary>
        public static bool Fits(AvenueGround g, AvenueScene s, Vector3 at, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            for (int i = 0; i < s.Pieces.Count; i++)
            {
                AvenuePiece p = s.Pieces[i];
                if (!g.Free(at.x + p.Spot.x * cos + p.Spot.z * sin, at.z - p.Spot.x * sin + p.Spot.z * cos, p.Room)) return false;
            }
            return true;
        }

        /// <summary>Sets a scene down: its pieces move to the world, its stone becomes the stone of the place.</summary>
        private static void Put(Work w, AvenueScene s, Vector3 at, float yaw)
        {
            w.Before = w.Last;
            w.Last = s.Kind;
            Set(s, at, yaw);
            s.Ring = RingOf(at, w.Home);
            w.P.Scenes.Add(s);
            w.P.Copies += s.Copies;
            w.P.Anchors.Add(s.At);
            for (int i = 0; i < s.Pieces.Count; i++) w.G.Circle(s.Pieces[i].Spot, s.Pieces[i].Room, 1.1f, AvenueWhy.Scene);
        }

        /// <summary>Moves a scene from its own space to a place in the world.</summary>
        public static void Set(AvenueScene s, Vector3 at, float yaw)
        {
            Quaternion q = QMath.AY(yaw);
            string stone = LookBuild.Stone(at), rock = LookBuild.Rock(at);
            for (int i = 0; i < s.Pieces.Count; i++)
            {
                AvenuePiece p = s.Pieces[i];
                p.At = at + q * p.At;
                p.Spot = at + q * p.Spot;
                p.Yaw += yaw;
                if (p.Style == "stone") p.Style = stone; else if (p.Style == "rock") p.Style = rock;
                s.Pieces[i] = p;
            }
            for (int i = 0; i < s.Lamps.Count; i++) { AvenueLamp l = s.Lamps[i]; l.At = at + q * l.At; s.Lamps[i] = l; }
            for (int i = 0; i < s.Seats.Count; i++) { AvenueSeat p = s.Seats[i]; p.At = at + q * p.At; p.Yaw += yaw; s.Seats[i] = p; }
            s.At = at;
            s.Yaw = yaw;
        }
    }
}
