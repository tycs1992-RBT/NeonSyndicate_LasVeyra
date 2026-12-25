using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One jet of the great fountain: where the water leaves the spout, which way it goes and how long it falls.</summary>
    public struct CourtJet
    {
        public Vector3 From, Out;
        /// <summary>Metres a second away from the fountain, seconds until it meets the water below, half its width at the spout.</summary>
        public float Speed, Time, Half;

        /// <summary>Where the water is after some seconds.</summary>
        public Vector3 At(float seconds) { return From + Out * (Speed * seconds) + Vector3.down * (CourtRules.Pull * seconds * seconds); }
    }

    /// <summary>
    /// The stone things of the squares, gardens and streets (benches, tables, planters, the great fountain, the ring of the ball
    /// game) and the cacti of the desert: which part stands on a spot, how large, and where the water of the fountain falls.
    /// Pure numbers; the parts are those of tools/look/blender/kit_court.py, change both together.
    /// </summary>
    public static class CourtRules
    {
        /// <summary>Style names begin with these: "court_rose" is building stone, "cactus_ember" a cactus with blossoms of a family.</summary>
        public const string Style = "court_", Desert = "cactus_";

        public const string Bench = "court_bench", OldBench = "court_bench_old", Table = "court_table", Planter = "court_planter", Font = "court_font", Ring = "court_ring";

        /// <summary>The cacti and how tall each was modelled, without its blossoms.</summary>
        public static readonly string[] Cacti = { "cactus_1", "cactus_2", "cactus_3", "cactus_4", "cactus_5" };
        public static readonly float[] CactusHigh = { 5.0f, 5.5f, 3.4f, 4.0f, 3.3f };

        /// <summary>The radius of the basin wall of the fountain, the height of its water and how far that reaches (to the sides, not the corners).</summary>
        public const float Basin = 4.36f, Pool = 0.55f, PoolReach = 3.86f;

        /// <summary>The two bowls: the height of the water in them and its radius.</summary>
        public static readonly Vector2[] Bowls = { new Vector2(2.60f, 1.69f), new Vector2(4.02f, 0.905f) };

        /// <summary>Half of what the earth pulls in a second, twice.</summary>
        public const float Pull = 4.9f;

        /// <summary>The crystal family that goes with a building stone.</summary>
        public static string Family(string stone)
        {
            switch (stone)
            {
                case "rose": return "ember";
                case "pale": case "room": return "glass";
                case "dark": return "void";
                default: return "storm";
            }
        }

        /// <summary>The height a cactus always had on its spot (its collision keeps it).</summary>
        public static float CactusHeight(int seed) { return 2.5f + (Mathf.Abs(seed) % 30) / 10f; }

        /// <summary>The cactus of a spot: the tall kinds where it is tall, young, piped and dead ones where it is low.</summary>
        public static int Cactus(int seed, out float size)
        {
            float h = CactusHeight(seed);
            int roll = Mathf.Abs(seed / 31) % 10, kind;
            if (h > 4.5f) kind = roll < 5 ? 1 : roll < 9 ? 0 : 3;
            else if (h > 3.5f) kind = roll < 4 ? 0 : roll < 8 ? 3 : roll < 9 ? 4 : 2;
            else kind = roll < 5 ? 2 : roll < 7 ? 4 : 3;
            size = h / CactusHigh[kind];
            return kind;
        }

        /// <summary>True where a bench is broken and crystal grows through it: one in seven, one in three where the city lies in ruins.</summary>
        public static bool Broken(int seed, string stone) { return Mathf.Abs(seed / 7) % (stone == "dark" ? 3 : 7) == 0; }

        /// <summary>All jets of the fountain: eight from the great bowl into the basin, four from the small one into the great one.</summary>
        public static CourtJet[] Jets()
        {
            CourtJet[] all = new CourtJet[12];
            for (int i = 0; i < 12; i++)
            {
                bool low = i < 8;
                float reach = low ? 1.90f : 1.02f, scale = reach / 1.9f * 0.5f + 0.5f;
                float turn = low ? (i + 0.5f) * Mathf.PI / 4f : (i - 8 + 0.5f) * Mathf.PI / 2f, top = low ? 2.62f : 4.02f, bed = low ? Pool : Bowls[0].x;
                Vector3 d = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Vector3 from = d * (reach - 0.10f + 0.35f * scale) + Vector3.up * (top - 0.085f * scale);
                all[i] = new CourtJet { From = from, Out = d, Speed = low ? 0.62f : 0.42f, Time = Mathf.Sqrt((from.y - bed) / Pull), Half = 0.055f * scale };
            }
            return all;
        }
    }
}
