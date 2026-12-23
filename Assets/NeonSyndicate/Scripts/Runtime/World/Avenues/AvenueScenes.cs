using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The recipes: every kind of scene is written down once, in its own space with the front looking at the street, and the
    /// seed varies which tree, which statue and how much. Pure data. A style of "stone" or "rock" takes the stone of the place.
    /// </summary>
    public static class AvenueScenes
    {
        /// <summary>Scenes for open ground, for the edge of a street, and for the last narrow gaps.</summary>
        public static readonly AvenueKind[]
            Wide = { AvenueKind.FallenTower, AvenueKind.BrokenArch, AvenueKind.ColumnRuin, AvenueKind.StatueBed, AvenueKind.MasonYard },
            Street = { AvenueKind.Market, AvenueKind.Waiting, AvenueKind.StatueBed, AvenueKind.Prayer, AvenueKind.Cart, AvenueKind.Well, AvenueKind.TreeRing, AvenueKind.BannerGate, AvenueKind.StoreYard, AvenueKind.MasonYard, AvenueKind.CrystalBreak, AvenueKind.ColumnRuin, AvenueKind.BrokenArch, AvenueKind.FallenTower },
            Small = { AvenueKind.TreeRing, AvenueKind.CrystalBreak, AvenueKind.TowerRubble, AvenueKind.Cart };

        private const string Stone = "stone", Rock = "rock";

        /// <summary>Collects the pieces of one scene.</summary>
        private sealed class Maker
        {
            public readonly AvenueScene S = new AvenueScene();
            public GRand R;

            /// <summary>A kit part standing on the ground.</summary>
            public void K(string part, string style, float x, float z, float yaw, Vector3 scale, float room, float y = 0f, float pitch = 0f, float roll = 0f, bool main = false)
            {
                Vector3 at = new Vector3(x, y, z);
                S.Pieces.Add(new AvenuePiece { Part = part, Style = style, At = at, Spot = at, Scale = scale, Yaw = yaw, Pitch = pitch, Roll = roll, Room = room, Main = main });
            }

            public void K(string part, string style, float x, float z, float yaw, float scale, float room) { K(part, style, x, z, yaw, Vector3.one * scale, room); }

            /// <summary>A kit part that lies on the ground: its foot at one end, the middle of its ground given apart.</summary>
            public void Lying(string part, string style, Vector3 foot, float yaw, float pitch, float roll, Vector3 scale, Vector3 middle, float room, bool main = false)
            {
                S.Pieces.Add(new AvenuePiece { Part = part, Style = style, At = foot, Spot = middle, Scale = scale, Yaw = yaw, Pitch = pitch, Roll = roll, Room = room, Main = main });
            }

            /// <summary>An own piece.</summary>
            public void P(AvenueProp prop, float x, float z, float yaw, float room, int look = 0, float size = 1f, float y = 0f, bool main = false)
            {
                Vector3 at = new Vector3(x, y, z);
                S.Pieces.Add(new AvenuePiece { Prop = prop, Style = "", At = at, Spot = new Vector3(x, 0f, z), Scale = Vector3.one * size, Yaw = yaw, Room = room, Look = look, Main = main });
            }

            public void Lamp(float x, float y, float z, int tone) { S.Lamps.Add(new AvenueLamp { At = new Vector3(x, y, z), Tone = tone }); }

            public void Seat(float x, float z, float yaw, LookJob job, LookTool tool = LookTool.None, float height = 0.47f)
            {
                S.Seats.Add(new AvenueSeat { At = new Vector3(x, 0f, z), Yaw = yaw, Job = job, Tool = tool, Height = height });
            }

            /// <summary>A tall street lamp with its light.</summary>
            public void Street(float x, float z, float yaw) { P(AvenueProp.Lamp, x, z, yaw, 0.35f); Lamp(x, 3.15f, z, 0); }

            /// <summary>A crystal lamp on a stone foot with its light.</summary>
            public void Crystal(float x, float z) { int tone = 1 + R.Range(0, 2); P(AvenueProp.CrystalLamp, x, z, R.Range(0f, 90f), 0.4f, tone); Lamp(x, 1.75f, z, tone); }

            /// <summary>A tree in a ring of stones.</summary>
            public void Tree(float x, float z, float size, float ring, bool main = false)
            {
                P(AvenueProp.StoneRing, x, z, R.Range(0f, 60f), ring + 0.35f, R.Range(0, 2), ring);
                int n = R.Range(0, 5);
                if (n == 4) K("jacaranda", "", x, z, R.Range(0f, 360f), Vector3.one * (size * 0.62f), 2.3f, 0f, 0f, 0f, main);
                else K("tree_" + (1 + n % 3), "", x, z, R.Range(0f, 360f), Vector3.one * (size * R.Range(0.9f, 1.12f)), 2.3f, 0f, 0f, 0f, main);
            }

            public void Fern(float x, float z) { K(R.Chance(0.5f) ? "fern_1" : "fern_2", "", x, z, R.Range(0f, 360f), R.Range(1.1f, 1.5f), 0.45f); }
            public void Tuft(float x, float z) { K(R.Chance(0.5f) ? "tuft_1" : "tuft_2", "", x, z, R.Range(0f, 360f), R.Range(0.9f, 1.3f), 0.5f); }
            public void Bush(float x, float z, float size = 0.85f) { K(R.Chance(0.5f) ? "bush_1" : "bush_2", "", x, z, R.Range(0f, 360f), size * R.Range(0.85f, 1.15f), 0.8f); }
            public void Boulder(float x, float z, float size, float flat = 0.8f)
            {
                K("rock_" + R.Range(1, 9), Rock, x, z, R.Range(0f, 360f), new Vector3(size, size * flat, size * R.Range(0.8f, 1.1f)), size * 0.5f, -0.05f);
            }
        }

        /// <summary>One scene in its own space: the middle at zero, the street in front (forward).</summary>
        public static AvenueScene Make(AvenueKind kind, int seed)
        {
            Maker m = new Maker { R = new GRand(seed) };
            m.S.Kind = kind;
            m.S.Seed = seed;
            switch (kind)
            {
                case AvenueKind.Market: Market(m); break;
                case AvenueKind.MasonYard: MasonYard(m); break;
                case AvenueKind.Prayer: Prayer(m); break;
                case AvenueKind.StatueBed: StatueBed(m); break;
                case AvenueKind.FallenTower: FallenTower(m); break;
                case AvenueKind.Waiting: Waiting(m); break;
                case AvenueKind.Cart: Cart(m); break;
                case AvenueKind.Well: Well(m); break;
                case AvenueKind.BrokenArch: BrokenArch(m); break;
                case AvenueKind.ColumnRuin: ColumnRuin(m); break;
                case AvenueKind.CrystalBreak: CrystalBreak(m); break;
                case AvenueKind.TowerRubble: TowerRubble(m); break;
                case AvenueKind.TreeRing: TreeRing(m); break;
                case AvenueKind.StoreYard: StoreYard(m); break;
                case AvenueKind.BannerGate: BannerGate(m); break;
            }
            Measure(m.S);
            return m.S;
        }

        /// <summary>Works out how far the pieces reach.</summary>
        internal static void Measure(AvenueScene s)
        {
            s.Radius = s.Front = 0f;
            for (int i = 0; i < s.Pieces.Count; i++)
            {
                Vector3 p = s.Pieces[i].Spot;
                s.Radius = Mathf.Max(s.Radius, Mathf.Sqrt(p.x * p.x + p.z * p.z) + s.Pieces[i].Room);
                s.Front = Mathf.Max(s.Front, p.z + s.Pieces[i].Room);
            }
        }

        // ------------------------------------------------------------------ the recipes

        /// <summary>A stall under a striped cloth, stores behind it, a lamp for the evening.</summary>
        private static void Market(Maker m)
        {
            m.P(AvenueProp.Stall, 0f, -0.3f, 0f, 1.9f, m.R.Range(0, 3), 1f, 0f, true);
            m.P(AvenueProp.Crates, -2.7f, -0.7f, m.R.Range(-14f, 14f), 0.9f, m.R.Range(0, 2));
            m.P(AvenueProp.Barrels, 2.6f, -0.6f, m.R.Range(0f, 360f), 0.8f);
            m.P(AvenueProp.Sacks, -2.4f, 0.9f, m.R.Range(0f, 360f), 0.7f);
            m.P(AvenueProp.Bench, 2.7f, 1.2f, -20f, 0.9f);
            m.Street(3.3f, 2.3f, 200f);
            m.Bush(-3.3f, -2.1f);
            m.Tuft(1.6f, -2.0f);
            m.P(AvenueProp.Puddle, 0.4f, 2.3f, m.R.Range(0f, 360f), 0.9f, m.R.Range(0, 4), 0.8f);
            m.Lamp(0f, 1.95f, -0.2f, 0);
            m.Seat(0.3f, -1.06f, 0f, LookJob.Talk);
        }

        /// <summary>A stonemason at work: cut blocks, a half finished pillar, a hoist with a stone on its rope.</summary>
        private static void MasonYard(Maker m)
        {
            m.P(AvenueProp.Trestle, 0.3f, 0.5f, m.R.Range(-10f, 10f), 1.1f, 0, 1f, 0f, true);
            m.P(AvenueProp.Blocks, -2.5f, -0.9f, 68f, 1.1f, 0);
            m.P(AvenueProp.Blocks, 0.3f, -2.3f, 4f, 1.2f, 1);
            m.P(AvenueProp.Hoist, 2.7f, -1.3f, m.R.Range(0f, 60f), 1.2f);
            m.K("arch_leg", Stone, -2.3f, 1.6f, m.R.Range(-6f, 6f), new Vector3(0.78f, 1.7f + m.R.Value() * 0.8f, 0.78f), 0.65f);
            m.K("merlon", Stone, 2.5f, 1.4f, 24f, 0.8f, 0.65f);
            m.K("pebbles_1", Rock, 0.7f, 1.75f, 40f, 1.5f, 0.6f);
            m.K("pebbles_2", Rock, -0.9f, -0.5f, 130f, 1.4f, 0.6f);
            m.Tuft(-3.6f, 0.4f);
            m.P(AvenueProp.Lamp, -3.4f, 2.0f, 120f, 0.35f);
            m.Lamp(-3.4f, 3.15f, 2.0f, 0);
            m.Seat(0.3f, -0.45f, 0f, LookJob.Repair, LookTool.Wrench);
        }

        /// <summary>A small shrine with candles between crystals, a low bench to kneel on.</summary>
        private static void Prayer(Maker m)
        {
            m.P(AvenueProp.Shrine, 0f, -1.4f, 0f, 1.0f, m.R.Range(0, 2), 1f, 0f, true);
            m.P(AvenueProp.Candles, -1.35f, -0.75f, 0f, 0.4f, 0);
            m.P(AvenueProp.Candles, 1.3f, -0.8f, 90f, 0.4f, 1);
            m.P(AvenueProp.Bench, 0f, 1.0f, 0f, 0.8f, 1);
            m.K("cluster_" + m.R.Range(1, 4), "violet", -2.2f, -1.8f, m.R.Range(0f, 360f), new Vector3(1.15f, 1.5f, 1.15f), 0.65f, -0.05f);
            m.K("cluster_" + m.R.Range(4, 6), "teal", 2.2f, -1.9f, m.R.Range(0f, 360f), new Vector3(1f, 1.15f, 1f), 0.6f, -0.05f);
            m.Fern(-1.5f, 0.35f);
            m.Fern(1.6f, 0.2f);
            m.Bush(0.1f, -2.9f);
            m.Bush(-1.4f, -2.8f, 0.7f);
            m.Lamp(0f, 1.25f, -0.7f, 0);
            m.Seat(0f, 0.25f, 180f, LookJob.SitGround);
        }

        /// <summary>A flower bed with a statue in the middle and two benches.</summary>
        private static void StatueBed(Maker m)
        {
            m.P(AvenueProp.FlowerBed, 0f, 0f, m.R.Range(0f, 20f), 2.45f, 0, 2.2f, 0f, true);
            m.P(AvenueProp.Statue, 0f, 0f, 0f, 0.7f, m.R.Range(0, 3), 1f, 0.12f, true);
            string[] flowers = { "periwinkle_1", "celandine_1", "shrub_2", "periwinkle_1", "fern_1", "celandine_1", "shrub_1" };
            float turn = m.R.Range(0f, 50f);
            for (int i = 0; i < flowers.Length; i++)
            {
                float a = (turn + i * 51.4f) * Mathf.Deg2Rad, r = m.R.Range(1.25f, 1.7f);
                m.K(flowers[i], "", Mathf.Sin(a) * r, Mathf.Cos(a) * r, m.R.Range(0f, 360f), Vector3.one * m.R.Range(1.2f, 1.6f), 0.4f, 0.2f);
            }
            m.P(AvenueProp.Bench, -3.3f, 0.2f, 90f, 0.95f, 1);
            m.P(AvenueProp.Bench, 3.3f, 0.2f, -90f, 0.95f, 1);
            m.Street(2.7f, 2.6f, 225f);
            m.Seat(-3.3f, 0.2f, 90f, LookJob.Sit);
        }

        /// <summary>The top of a tower that fell long ago. Crystals camp in its shade.</summary>
        private static void FallenTower(Maker m)
        {
            float s = m.R.Range(2.7f, 3.3f);
            m.Lying("spire_top", Stone, new Vector3(-s * 0.95f, s * 0.36f, -0.9f), m.R.Range(-5f, 5f), 0f, -84f, new Vector3(s, s, s), new Vector3(0.1f, 0f, -0.9f), s * 1.12f, true);
            m.K("cluster_1", "violet", -1.5f, -3.3f, m.R.Range(0f, 360f), new Vector3(2.0f, 2.7f, 2.0f), 1.1f, -0.1f);
            m.K("cluster_3", "violet", 2.1f, -3.0f, m.R.Range(0f, 360f), new Vector3(1.5f, 1.9f, 1.5f), 0.8f, -0.08f);
            m.K("cluster_5", "teal", 1.6f, 1.5f, m.R.Range(0f, 360f), new Vector3(1.0f, 1.2f, 1.0f), 0.55f, -0.05f);
            m.Boulder(-s * 1.15f - 0.5f, 0.7f, 1.7f);
            m.Boulder(-0.4f, 1.75f, 1.1f);
            m.Boulder(3.9f, 0.6f, 0.9f);
            m.K("merlon", Stone, 0.4f, 2.6f, 30f, Vector3.one * 0.85f, 0.65f, -0.12f, 18f, 24f);
            m.Tuft(-2.0f, 1.6f);
            m.Tuft(2.8f, 2.0f);
            m.Fern(-3.2f, -2.4f);
            m.Lamp(0f, 0.9f, -2.9f, 1);
        }

        /// <summary>A place to wait: two benches at a low wall, lamps, a tree behind.</summary>
        private static void Waiting(Maker m)
        {
            m.P(AvenueProp.Bench, -1.25f, 0.35f, 0f, 1.0f, 0, 1f, 0f, true);
            m.P(AvenueProp.Bench, 1.25f, 0.35f, 0f, 1.0f, 0);
            m.P(AvenueProp.Wall, -1.35f, -0.75f, 0f, 1.2f, 0);
            m.P(AvenueProp.Wall, 1.35f, -0.75f, 0f, 1.2f, 1);
            m.Street(-2.9f, 0.4f, 90f);
            m.Crystal(2.9f, 0.4f);
            m.Tree(0f, -3.1f, 0.95f, 1.15f);
            m.Bush(-2.2f, -1.7f, 0.75f);
            m.Bush(2.2f, -1.7f, 0.75f);
            m.P(AvenueProp.Puddle, 1.2f, 1.7f, m.R.Range(0f, 360f), 0.8f, m.R.Range(0, 4), 0.75f);
            m.Seat(-1.25f, 0.35f, 0f, LookJob.Sit);
            m.Seat(1.55f, 0.35f, 0f, LookJob.Sit);
        }

        /// <summary>A handcart with goods, set down for a moment.</summary>
        private static void Cart(Maker m)
        {
            m.P(AvenueProp.Cart, 0f, -0.3f, 72f + m.R.Range(-14f, 14f), 1.6f, m.R.Range(0, 2), 1f, 0f, true);
            m.P(AvenueProp.Barrels, -2.2f, -0.8f, m.R.Range(0f, 360f), 0.8f);
            m.P(AvenueProp.Crates, 1.9f, -1.4f, m.R.Range(-20f, 20f), 0.9f, 1);
            m.P(AvenueProp.Sacks, -1.6f, 1.0f, m.R.Range(0f, 360f), 0.7f);
            m.P(AvenueProp.Sign, 2.4f, 1.0f, m.R.Range(-20f, 20f), 0.35f, m.R.Range(0, 2));
            m.Tuft(2.7f, -0.3f);
            m.Bush(-0.2f, -2.4f, 0.8f);
            m.K("pebbles_2", Rock, 0.9f, 1.4f, 20f, 1.4f, 0.6f);
        }

        /// <summary>A roofed well with worn slabs round it.</summary>
        private static void Well(Maker m)
        {
            m.P(AvenueProp.Slabs, 0f, -0.2f, m.R.Range(0f, 40f), 2.0f, 0, 1.9f);
            m.P(AvenueProp.Well, 0f, -0.2f, m.R.Range(-12f, 12f), 1.1f, 0, 1f, 0f, true);
            m.P(AvenueProp.Puddle, 1.25f, 0.75f, m.R.Range(0f, 360f), 0.6f, m.R.Range(0, 4), 0.55f, 0.03f);
            m.P(AvenueProp.Bench, -2.7f, -0.3f, 90f, 0.9f, 1);
            m.Boulder(2.6f, -1.2f, 1.1f);
            m.Fern(1.5f, -1.9f);
            m.Fern(-1.4f, -2.0f);
            m.Bush(0.3f, -2.7f);
            m.Street(-2.3f, 1.8f, 135f);
            m.Seat(1.5f, -0.2f, -90f, LookJob.Stand);
        }

        /// <summary>One bay of an old hall that still stands, ivy on its legs.</summary>
        private static void BrokenArch(Maker m)
        {
            float wide = m.R.Range(2.7f, 3.2f), leg = 0.75f, high = m.R.Range(2.7f, 3.3f), x = (wide + leg) * 0.5f;
            m.K("arch_leg", Stone, -x, -0.6f, 0f, new Vector3(leg * 1.45f, high, 1.15f), 0.75f, 0f, 0f, 0f, true);
            m.K("arch_leg", Stone, x, -0.6f, 0f, new Vector3(leg * 1.45f, high, 1.15f), 0.75f, 0f, 0f, 0f, true);
            m.K("arch_mid", Stone, 0f, -1.1f, 0f, new Vector3(wide * 0.5f, wide * 0.62f, 1.0f), 0.6f, high - 0.06f, 0f, 0f, true);
            m.K("ivywall_1", "", -x, 0.0f, 180f, new Vector3(0.75f, 1.15f, 0.9f), 0.5f, 0.35f);
            m.K("ivyhang_1", "", 0.5f, 0.0f, 180f, new Vector3(1.0f, 0.9f, 0.9f), 0.5f, high + wide * 0.60f);
            m.K("ivywall_2", "", x, 0.0f, 184f, new Vector3(0.7f, 1.2f, 0.9f), 0.5f, 0.35f);
            // The next bay is gone: one short stump and what fell from it.
            m.K("arch_leg", Stone, x + wide + leg, -0.6f, 4f, new Vector3(leg * 1.45f, 0.95f, 1.15f), 0.75f);
            m.Boulder(x + 1.5f, 0.2f, 1.2f);
            m.Boulder(x + 2.4f, -1.7f, 0.9f);
            m.Tuft(-x - 1.1f, 0.5f);
            m.Bush(-x - 1.2f, -1.4f);
            m.Fern(x + 0.9f, 1.0f);
            m.K("pebbles_1", Rock, 0.3f, 0.6f, 70f, 1.6f, 0.6f);
            Shift(m.S, -1.6f, 0.3f);
        }

        /// <summary>Three columns of a lost gallery: one whole, one short, one on the ground.</summary>
        private static void ColumnRuin(Maker m)
        {
            float s = m.R.Range(0.62f, 0.74f);
            m.K("cluster_column", Stone, -2.5f, -1.3f, m.R.Range(0f, 45f), new Vector3(s, s, s), 0.75f, 0f, 0f, 0f, true);
            m.K("cluster_column", Stone, 2.5f, -1.6f, m.R.Range(0f, 45f), new Vector3(s, s, s), 0.75f, -7.16f * s * 0.52f, m.R.Range(-3f, 3f), m.R.Range(-3f, 3f));
            float low = s * 0.86f;
            m.Lying("cluster_column", Stone, new Vector3(-7.16f * low * 0.5f + 0.4f, 0.55f * low, 0.9f), m.R.Range(-14f, 14f), 0f, -89f, new Vector3(low, low, low), new Vector3(0.4f, 0f, 0.9f), 2.1f);
            m.P(AvenueProp.Drum, 0.1f, -2.5f, m.R.Range(0f, 40f), 0.7f, 0);
            m.K("ivywall_1", "", -2.5f, -0.75f, 180f, new Vector3(0.55f, 1.1f, 0.9f), 0.5f, 0.3f);
            m.Boulder(3.3f, 0.1f, 1.0f);
            m.Boulder(-1.2f, -1.0f, 0.7f);
            m.Tuft(-3.6f, -0.4f);
            m.Tuft(1.2f, -1.5f);
            m.Fern(-1.2f, 2.0f);
            m.Bush(1.6f, -3.0f, 0.8f);
        }

        /// <summary>Crystal that breaks up through the paving.</summary>
        private static void CrystalBreak(Maker m)
        {
            bool teal = m.R.Chance(0.35f);
            string tone = teal ? "teal" : "violet";
            int first = teal ? 4 : 1, n = teal ? 2 : 3;
            m.P(AvenueProp.Slabs, 0f, 0f, m.R.Range(0f, 40f), 1.9f, 1, 1.8f);
            m.K("cluster_" + (first + m.R.Range(0, n)), tone, 0f, -0.2f, m.R.Range(0f, 360f), new Vector3(1.9f, 2.5f, 1.9f), 1.0f, -0.1f, 0f, 0f, true);
            m.K("cluster_" + (first + m.R.Range(0, n)), tone, 1.35f, 0.5f, m.R.Range(0f, 360f), new Vector3(1.1f, 1.3f, 1.1f), 0.6f, -0.06f, m.R.Range(6f, 14f), -10f);
            m.K("cluster_" + (first + m.R.Range(0, n)), tone, -1.3f, 0.35f, m.R.Range(0f, 360f), new Vector3(0.95f, 1.0f, 0.95f), 0.5f, -0.05f, 8f, 12f);
            m.K("pebbles_1", Rock, 0.5f, 1.45f, 15f, 1.5f, 0.6f);
            m.K("pebbles_2", Rock, -1.1f, -1.4f, 95f, 1.6f, 0.6f);
            m.Boulder(1.6f, -1.2f, 0.75f);
            m.Tuft(-1.9f, -0.6f);
            m.Lamp(0f, 1.0f, 0.7f, teal ? 2 : 1);
        }

        /// <summary>What a tower has dropped at its foot over the years.</summary>
        private static void TowerRubble(Maker m)
        {
            m.K("rock_" + m.R.Range(1, 9), Rock, 0f, -0.6f, m.R.Range(0f, 360f), new Vector3(1.9f, 1.25f, 1.6f), 0.95f, -0.1f, 0f, 0f, true);
            m.Boulder(-1.35f, 0.1f, 1.2f);
            m.Boulder(1.3f, 0.25f, 1.0f, 0.9f);
            m.K("merlon", Stone, 0.35f, 0.85f, 35f, Vector3.one * 0.75f, 0.6f, -0.1f, 24f, 14f);
            m.Lying("arch_leg", Stone, new Vector3(-1.5f, 0.28f, 1.35f), 12f, 0f, -86f, new Vector3(0.62f, 1.8f, 0.62f), new Vector3(-0.6f, 0f, 1.3f), 0.95f);
            m.K("merlon", Stone, -0.9f, -1.4f, 80f, Vector3.one * 0.6f, 0.5f, -0.1f, -20f, 30f);
            m.K("pebbles_1", Rock, 1.0f, 1.55f, 10f, 1.7f, 0.65f);
            m.Tuft(1.9f, -0.7f);
            m.Fern(-2.0f, -0.8f);
        }

        /// <summary>A big tree in its stone ring with benches round it.</summary>
        private static void TreeRing(Maker m)
        {
            m.Tree(0f, -0.2f, 1.18f, 1.35f, true);
            m.Fern(0.62f, 0.4f);
            m.K("periwinkle_1", "", -0.65f, 0.35f, 50f, 1.4f, 0.4f);
            m.P(AvenueProp.Bench, 0f, 2.35f, 0f, 0.95f, 1);
            m.P(AvenueProp.Bench, -2.35f, -0.4f, -90f, 0.95f, 1);
            if (m.R.Chance(0.6f)) m.P(AvenueProp.Bench, 2.35f, -0.4f, 90f, 0.95f, 1); else m.Bush(2.2f, -0.9f);
            m.Crystal(2.1f, 1.9f);
            m.Tuft(-1.7f, -1.9f);
            m.Seat(0.2f, 2.35f, 0f, LookJob.Sit);
        }

        /// <summary>Stores of a street trader behind a corner of low wall.</summary>
        private static void StoreYard(Maker m)
        {
            m.P(AvenueProp.Crates, -0.9f, -0.5f, m.R.Range(-8f, 8f), 0.95f, 0, 1.1f, 0f, true);
            m.P(AvenueProp.Crates, 1.0f, -0.7f, m.R.Range(-14f, 14f), 0.95f, 2, 1.1f);
            m.P(AvenueProp.Barrels, 2.4f, 0.3f, m.R.Range(0f, 360f), 0.8f);
            m.P(AvenueProp.Barrels, -2.5f, 0.2f, m.R.Range(0f, 360f), 0.8f);
            m.P(AvenueProp.Sacks, 0.2f, 0.85f, m.R.Range(0f, 360f), 0.7f);
            m.P(AvenueProp.Wall, -1.35f, -1.9f, 0f, 1.2f, 1);
            m.P(AvenueProp.Wall, 1.35f, -1.9f, 0f, 1.2f, 0);
            m.P(AvenueProp.Lamp, -3.1f, 1.4f, 90f, 0.35f);
            m.Lamp(-3.1f, 3.15f, 1.4f, 0);
            m.Bush(3.1f, -1.5f);
            m.Tuft(-3.0f, -1.3f);
            m.Seat(1.4f, 1.5f, 0f, LookJob.Sweep, LookTool.Broom);
        }

        /// <summary>Two old piers with banners between them and hedges at their feet.</summary>
        private static void BannerGate(Maker m)
        {
            float high = m.R.Range(2.2f, 2.8f);
            int cloth = m.R.Range(0, 3);
            m.K("hall_pier", Stone, -1.9f, -0.2f, 0f, new Vector3(0.72f, high, 0.62f), 0.65f, 0f, 0f, 0f, true);
            m.K("hall_pier", Stone, 1.9f, -0.2f, 0f, new Vector3(0.72f, high, 0.62f), 0.65f);
            m.P(AvenueProp.Banner, -3.1f, 0.1f, 0f, 0.4f, cloth);
            m.P(AvenueProp.Banner, 3.1f, 0.1f, 0f, 0.4f, cloth);
            m.P(AvenueProp.CrystalLamp, -1.9f, -0.2f, 20f, 0.4f, 3, 1f, high);
            m.P(AvenueProp.CrystalLamp, 1.9f, -0.2f, 50f, 0.4f, 3, 1f, high);
            m.P(AvenueProp.Statue, 0f, -1.1f, 0f, 0.7f, m.R.Range(0, 3), 0.9f);
            m.Bush(-3.0f, -1.2f, 0.75f);
            m.Bush(3.0f, -1.2f, 0.75f);
            m.Fern(-1.0f, -0.4f);
            m.Fern(1.0f, -0.5f);
            m.Lamp(-1.9f, high + 0.5f, 0.3f, 1);
            m.Lamp(1.9f, high + 0.5f, 0.3f, 1);
        }

        private static void Shift(AvenueScene s, float x, float z)
        {
            Vector3 d = new Vector3(x, 0f, z);
            for (int i = 0; i < s.Pieces.Count; i++) { AvenuePiece p = s.Pieces[i]; p.At += d; p.Spot += d; s.Pieces[i] = p; }
            for (int i = 0; i < s.Lamps.Count; i++) { AvenueLamp l = s.Lamps[i]; l.At += d; s.Lamps[i] = l; }
            for (int i = 0; i < s.Seats.Count; i++) { AvenueSeat p = s.Seats[i]; p.At += d; s.Seats[i] = p; }
        }

        // ------------------------------------------------------------------ rows

        /// <summary>How many different spots a row knows.</summary>
        public const int RowSpots = 8;

        /// <summary>One spot of a row along a street, at zero and facing the street.</summary>
        public static AvenueScene Spot(int what, int seed)
        {
            Maker m = new Maker { R = new GRand(seed) };
            m.S.Kind = AvenueKind.Row;
            m.S.Seed = seed;
            switch (what)
            {
                case 0: m.Tree(0f, 0f, 0.86f, 1.0f, true); break;
                case 1: m.Street(0f, 0f, 0f); break;
                case 2:
                    m.P(AvenueProp.Wall, 0f, 0f, 0f, 1.25f, m.R.Range(0, 2), 1f, 0f, true);
                    m.Bush(-0.65f, -0.75f, 0.7f);
                    m.Bush(0.7f, -0.8f, 0.75f);
                    break;
                case 3: m.P(AvenueProp.Bench, 0f, 0f, 0f, 0.95f, m.R.Range(0, 2), 1f, 0f, true); m.Tuft(1.15f, -0.3f); break;
                case 4: m.Crystal(0f, 0f); break;
                case 5: m.P(AvenueProp.Banner, 0f, 0f, 0f, 0.45f, m.R.Range(0, 3), 1f, 0f, true); break;
                case 6: m.P(AvenueProp.Drum, 0f, 0f, m.R.Range(0f, 40f), 0.7f, 1, 1f, 0f, true); m.Fern(0.85f, -0.3f); break;
                default: m.P(AvenueProp.Statue, 0f, 0f, 0f, 0.7f, m.R.Range(0, 3), 0.85f, 0f, true); m.Fern(-0.9f, -0.2f); break;
            }
            Measure(m.S);
            return m.S;
        }
    }
}
