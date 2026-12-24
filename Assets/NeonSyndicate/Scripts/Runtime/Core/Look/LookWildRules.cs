using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a small thing of the empty lands is.</summary>
    public enum WildDetailKind { Sprout, Clay, Track, Tuft, Pebbles, ColumnFallen, ColumnStump, Hand, Head }

    /// <summary>One small thing of the empty lands: what, where, turned how and how large.</summary>
    public struct WildDetail
    {
        public WildDetailKind Kind;
        /// <summary>Which of the shapes of its kind (0 or 1).</summary>
        public int Variant;
        public WarFamily Family;
        public WildBiome Biome;
        /// <summary>On the flat ground (y 0); the builder lifts it to the ground it finds.</summary>
        public Vector3 Position;
        /// <summary>Degrees round the upright axis.</summary>
        public float Yaw;
        /// <summary>Sprouts: height in metres. Everything else: a factor on the part as modelled.</summary>
        public float Scale;
    }

    /// <summary>
    /// Fills the empty lands (the Steppe, the Barrens, the Redspire flats and the dunes) with small things worth turning the
    /// head for, with no engine calls so it can be tested. The land is cut into squares of 48 m; every square that has room
    /// gets one sight (a grove of crystal sprouts in the land's family, a pan of cracked clay, an animal trail, or what is
    /// left of the old kingdom: fallen columns, a stone hand, a stone head) and a few single small things between.
    /// The same seed always gives the same land.
    /// </summary>
    public static class LookWildRules
    {
        /// <summary>The side of a square that holds one sight, in metres.</summary>
        public const float SightCell = 48f;
        /// <summary>The side of a square that may hold one single small thing, in metres (a third of SightCell).</summary>
        public const float SmallCell = 16f;
        /// <summary>The room a sight needs round its middle, in metres.</summary>
        public const float SightRoom = 7f;
        /// <summary>The room a single small thing needs.</summary>
        public const float SmallRoom = 1.5f;
        /// <summary>Things taller than this stop a body and so get a box (about knee height), in metres.</summary>
        public const float Knee = 0.5f;

        /// <summary>True for the lands that get small things (the snow of the Rimewood has its own cover).</summary>
        public static bool Land(WildBiome b) { return b != WildBiome.FrostTaiga; }

        /// <summary>How many squares lie along one side of the map.</summary>
        public static int Cells { get { return Mathf.CeilToInt(2f * WildsLayout.Outer / SightCell); } }

        /// <summary>The corner of a square with the lowest x and z.</summary>
        public static Vector3 Corner(int cx, int cz) { return new Vector3(-WildsLayout.Outer + cx * SightCell, 0f, -WildsLayout.Outer + cz * SightCell); }

        // ------------------------------------------------------------------ repeatable numbers

        /// <summary>A small repeatable source of numbers (xorshift), so a square never depends on its neighbours.</summary>
        public struct Dice
        {
            private uint _s;
            public Dice(int a, int b, int seed)
            {
                unchecked
                {
                    _s = (uint)(a * 374761393 + b * 668265263 + seed * 1442695041) ^ 0x9E3779B9u;
                    _s = (_s ^ (_s >> 15)) * 2246822519u;
                    _s ^= _s >> 13;
                    if (_s == 0u) _s = 1u;
                }
            }
            /// <summary>A number in [0, 1).</summary>
            public float Next()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return (_s & 0xffffff) / 16777216f;
            }
            public float Range(float a, float b) { return a + (b - a) * Next(); }
            public int Int(int n) { return Mathf.Min(n - 1, (int)(Next() * n)); }
        }

        // ------------------------------------------------------------------ the plan of one square

        /// <summary>
        /// Plans one square. freeSight: may a sight with SightRoom stand at this point; freeSmall: may one small thing.
        /// Returns the middle of the sight in `sight` (y below zero when the square got none).
        /// </summary>
        public static void Plan(int cx, int cz, int seed, Predicate<Vector3> freeSight, Predicate<Vector3> freeSmall, List<WildDetail> into, out Vector3 sight)
        {
            Dice d = new Dice(cx, cz, seed);
            Vector3 corner = Corner(cx, cz);
            sight = new Vector3(0f, -1f, 0f);
            WildBiome biome = WildBiome.ScrubSteppe;
            for (int tries = 0; tries < 4; tries++)
            {
                Vector3 p = corner + new Vector3(d.Range(0.18f, 0.82f) * SightCell, 0f, d.Range(0.18f, 0.82f) * SightCell);
                if (!WildsLayout.InWilds(p.x, p.z)) continue;
                biome = WildsLayout.BiomeAt(p.x, p.z);
                if (!Land(biome) || (freeSight != null && !freeSight(p))) continue;
                sight = p;
                break;
            }
            if (sight.y >= 0f) Sight(ref d, sight, biome, LandmarkRules.FamilyAt(sight.x, sight.z), into);

            for (int i = 0; i < 9; i++)
            {
                float chance = d.Next(), kind = d.Next(), jx = d.Range(0.1f, 0.9f), jz = d.Range(0.1f, 0.9f), yaw = d.Range(0f, 360f), size = d.Next();
                Vector3 p = corner + new Vector3((i % 3 + jx) * SmallCell, 0f, (i / 3 + jz) * SmallCell);
                if (chance > 0.42f || !WildsLayout.InWilds(p.x, p.z)) continue;
                WildBiome b = WildsLayout.BiomeAt(p.x, p.z);
                if (!Land(b)) continue;
                if (sight.y >= 0f && MathUtil.FlatDistance(p, sight) < SightRoom + 3f) continue;
                if (freeSmall != null && !freeSmall(p)) continue;
                WarFamily family = LandmarkRules.FamilyAt(p.x, p.z);
                if (b == WildBiome.DuneSea) { if (kind < 0.5f) Add(into, WildDetailKind.Track, 0, family, b, p, yaw, 1f); continue; }
                if (kind < 0.42f)
                {
                    Add(into, WildDetailKind.Sprout, 0, family, b, p, yaw, Mathf.Lerp(0.22f, 0.62f, size * size));
                    if (size > 0.55f) Add(into, WildDetailKind.Sprout, 0, family, b, p + Turn(yaw, 0.45f + size * 0.3f), yaw + 140f, 0.2f + size * 0.15f);
                }
                else if (kind < 0.68f) Add(into, WildDetailKind.Clay, size > 0.5f ? 1 : 0, family, b, p, yaw, Mathf.Lerp(0.8f, 1.5f, size));
                else if (kind < 0.80f) Add(into, WildDetailKind.Track, 0, family, b, p, yaw, 1f);
                else Add(into, WildDetailKind.Pebbles, size > 0.5f ? 1 : 0, family, b, p, yaw, Mathf.Lerp(0.8f, 1.4f, size));
            }
        }

        /// <summary>What kind of sight a land gets for a number in [0, 1): 0 ruin, 1 grove of sprouts, 2 clay pan, 3 animal trail.</summary>
        public static int SightKind(WildBiome biome, float roll)
        {
            switch (biome)
            {
                case WildBiome.CrystalBarrens: return roll < 0.14f ? 0 : roll < 0.62f ? 1 : roll < 0.86f ? 2 : 3;
                case WildBiome.HoodooBadlands: return roll < 0.18f ? 0 : roll < 0.48f ? 1 : roll < 0.85f ? 2 : 3;
                case WildBiome.DuneSea: return roll < 0.30f ? 0 : roll < 0.52f ? 1 : 3;
                default: return roll < 0.18f ? 0 : roll < 0.50f ? 1 : roll < 0.72f ? 2 : 3;
            }
        }

        private static void Sight(ref Dice d, Vector3 at, WildBiome biome, WarFamily family, List<WildDetail> into)
        {
            float yaw = d.Range(0f, 360f);
            switch (SightKind(biome, d.Next()))
            {
                case 0: Ruin(ref d, at, yaw, biome, family, into); break;
                case 1: Grove(ref d, at, biome, family, into, d.Range(2.2f, 4.2f), 5 + d.Int(5)); break;
                case 2:
                {
                    int plates = 4 + d.Int(4);
                    for (int i = 0; i < plates; i++)
                        Add(into, WildDetailKind.Clay, d.Int(2), family, biome, at + Turn(d.Range(0f, 360f), Mathf.Sqrt(d.Next()) * 4.6f), d.Range(0f, 360f), d.Range(1.0f, 1.9f));
                    Ring(ref d, at, 3.5f, 6f, 2 + d.Int(3), WildDetailKind.Tuft, biome, family, into, 0.9f, 1.4f);
                    Ring(ref d, at, 0.5f, 3.5f, d.Int(3), WildDetailKind.Sprout, biome, family, into, 0.2f, 0.5f);
                    // One crystal has broken through the middle of the pan, tall enough to be seen from the next sight.
                    Add(into, WildDetailKind.Sprout, 0, family, biome, at + Turn(d.Range(0f, 360f), d.Range(0f, 1.2f)), d.Range(0f, 360f), d.Range(1.1f, 2.0f));
                    break;
                }
                default:
                {
                    // A trail: prints in a slow bend, ending where the animal stopped to graze.
                    int prints = 4 + d.Int(4);
                    float bend = d.Range(-9f, 9f), heading = yaw;
                    Vector3 p = at - Turn(heading, prints * 1.6f);
                    for (int i = 0; i < prints; i++)
                    {
                        Add(into, WildDetailKind.Track, 0, family, biome, p, heading - 90f, 1f);
                        heading += bend;
                        p += Turn(heading, 3.3f);
                    }
                    if (biome != WildBiome.DuneSea) Ring(ref d, p, 0.3f, 2.2f, 3 + d.Int(3), WildDetailKind.Tuft, biome, family, into, 0.9f, 1.5f);
                    Add(into, WildDetailKind.Sprout, 0, family, biome, p + Turn(heading - 50f, 1.9f), d.Range(0f, 360f), d.Range(0.9f, 1.7f));
                    Add(into, WildDetailKind.Pebbles, d.Int(2), family, biome, p + Turn(heading + 60f, 1.5f), d.Range(0f, 360f), 1.2f);
                    break;
                }
            }
        }

        private static void Ruin(ref Dice d, Vector3 at, float yaw, WildBiome biome, WarFamily family, List<WildDetail> into)
        {
            float roll = d.Next(), scale = d.Range(0.9f, 1.25f);
            if (roll < 0.35f)
            {
                // What is left of a colonnade: stumps in a row, one column fallen across it.
                int stumps = 2 + d.Int(2);
                for (int i = 0; i < stumps; i++)
                    Add(into, WildDetailKind.ColumnStump, 0, family, biome, at + Turn(yaw, (i - (stumps - 1) * 0.5f) * 4.6f) + Turn(yaw + 90f, d.Range(-0.3f, 0.3f)), yaw + d.Range(-12f, 12f) + (d.Next() < 0.5f ? 180f : 0f), scale * d.Range(0.85f, 1.1f));
                Add(into, WildDetailKind.ColumnFallen, 0, family, biome, at + Turn(yaw + 90f, 3.4f), yaw + d.Range(50f, 75f), scale);
            }
            else if (roll < 0.60f) Add(into, WildDetailKind.ColumnFallen, 0, family, biome, at, yaw, scale * 1.1f);
            else if (roll < 0.82f) Add(into, WildDetailKind.Hand, 0, family, biome, at, yaw, scale * d.Range(1.0f, 1.5f));
            else Add(into, WildDetailKind.Head, 0, family, biome, at, yaw, scale * d.Range(1.0f, 1.4f));
            // Crystal has begun to grow at the foot of the stone, and dry grass holds on in its lee.
            if (biome != WildBiome.DuneSea) Ring(ref d, at, 1.6f, 4.5f, 2 + d.Int(3), WildDetailKind.Tuft, biome, family, into, 0.9f, 1.4f);
            Ring(ref d, at, 1.4f, 4.2f, 2 + d.Int(3), WildDetailKind.Sprout, biome, family, into, 0.3f, 0.85f);
        }

        private static void Grove(ref Dice d, Vector3 at, WildBiome biome, WarFamily family, List<WildDetail> into, float tall, int around)
        {
            Add(into, WildDetailKind.Sprout, 0, family, biome, at, d.Range(0f, 360f), tall);
            // Two or three lesser ones crowd its foot, so the grove has a shape from every side.
            int lesser = 2 + d.Int(2);
            for (int i = 0; i < lesser; i++)
                Add(into, WildDetailKind.Sprout, 0, family, biome, at + Turn(d.Range(0f, 360f), d.Range(0.7f, 1.7f)), d.Range(0f, 360f), tall * d.Range(0.42f, 0.72f));
            for (int i = 0; i < around; i++)
            {
                // Near the tall one they stand close and high, further out they thin and shrink.
                float far = 1.4f + Mathf.Pow(d.Next(), 1.5f) * 4.2f;
                Add(into, WildDetailKind.Sprout, 0, family, biome, at + Turn(d.Range(0f, 360f), far), d.Range(0f, 360f), tall * Mathf.Lerp(0.34f, 0.09f, far / 5.6f) * d.Range(0.8f, 1.2f));
            }
            if (d.Next() < 0.6f) Add(into, WildDetailKind.Clay, d.Int(2), family, biome, at + Turn(d.Range(0f, 360f), 1.2f), d.Range(0f, 360f), d.Range(1.3f, 1.9f));
        }

        private static void Ring(ref Dice d, Vector3 at, float near, float far, int count, WildDetailKind kind, WildBiome biome, WarFamily family, List<WildDetail> into, float small, float large)
        {
            for (int i = 0; i < count; i++)
                Add(into, kind, d.Int(2), family, biome, at + Turn(d.Range(0f, 360f), d.Range(near, far)), d.Range(0f, 360f), d.Range(small, large));
        }

        private static void Add(List<WildDetail> into, WildDetailKind kind, int variant, WarFamily family, WildBiome biome, Vector3 p, float yaw, float scale)
        {
            into.Add(new WildDetail { Kind = kind, Variant = variant, Family = family, Biome = biome, Position = new Vector3(p.x, 0f, p.z), Yaw = Mathf.Repeat(yaw, 360f), Scale = scale });
        }

        /// <summary>A step of a length in a compass direction (degrees, 0 is north, +z).</summary>
        public static Vector3 Turn(float degrees, float length)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r) * length, 0f, Mathf.Cos(r) * length);
        }

        // ------------------------------------------------------------------ parts, styles, solids

        /// <summary>The kit part of a detail.</summary>
        public static string Part(WildDetail d)
        {
            switch (d.Kind)
            {
                case WildDetailKind.Sprout: return "wild_sprout_" + ((int)d.Family + 1);
                case WildDetailKind.Clay: return d.Variant == 0 ? "wild_clay_1" : "wild_clay_2";
                case WildDetailKind.Track: return "wild_track_1";
                case WildDetailKind.Tuft: return d.Variant == 0 ? "tuft_1" : "tuft_2";
                case WildDetailKind.Pebbles: return d.Variant == 0 ? "pebbles_1" : "pebbles_2";
                case WildDetailKind.ColumnFallen: return "wild_column_1";
                case WildDetailKind.ColumnStump: return "wild_column_2";
                case WildDetailKind.Hand: return "wild_hand_1";
                default: return "wild_head_1";
            }
        }

        /// <summary>The style its materials are made in: the family for crystal, the colour of the land for stone, clay and pebbles.</summary>
        public static string Style(WildDetail d)
        {
            switch (d.Kind)
            {
                case WildDetailKind.Sprout: return Family(d.Family);
                case WildDetailKind.Tuft: return "";
                case WildDetailKind.Track: return "pale";
                case WildDetailKind.Clay: case WildDetailKind.Pebbles: return d.Biome == WildBiome.HoodooBadlands ? "red" : "pale";
                default: return d.Biome == WildBiome.HoodooBadlands ? "rose" : d.Biome == WildBiome.CrystalBarrens ? "dark" : "pale";
            }
        }

        /// <summary>The style name of a family.</summary>
        public static string Family(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "ember";
                case WarFamily.Storm: return "storm";
                case WarFamily.Glass: return "glass";
                default: return "void";
            }
        }

        /// <summary>The three numbers a part is scaled by (sprouts are one unit tall, so their scale is their height).</summary>
        public static Vector3 Size(WildDetail d)
        {
            if (d.Kind == WildDetailKind.Clay) return new Vector3(d.Scale, 1f, d.Scale);
            if (d.Kind == WildDetailKind.Track) return new Vector3(d.Scale, 1f, d.Scale);
            return Vector3.one * d.Scale;
        }

        /// <summary>How deep a part is sunk so its foot never floats on a slope, in metres.</summary>
        public static float Sink(WildDetail d)
        {
            switch (d.Kind)
            {
                case WildDetailKind.Sprout: return 0.03f * d.Scale;
                case WildDetailKind.Clay: case WildDetailKind.Track: return -0.006f;
                default: return 0f;
            }
        }

        private static readonly Bounds[] None = new Bounds[0];
        private static readonly Bounds[] FallenBoxes =
        {
            new Bounds(new Vector3(-0.77f, 0.3f, 0.02f), new Vector3(2.9f, 0.6f, 0.9f)), new Bounds(new Vector3(1.5f, 0.3f, 0.56f), new Vector3(1.2f, 0.6f, 1.0f)),
            new Bounds(new Vector3(2.55f, 0.25f, -0.55f), new Vector3(1.1f, 0.5f, 1.1f))
        };
        private static readonly Bounds[] StumpBoxes =
        {
            new Bounds(new Vector3(0.05f, 1.05f, -0.02f), new Vector3(0.95f, 2.1f, 0.95f)), new Bounds(new Vector3(0f, 0.14f, 0f), new Vector3(1.34f, 0.3f, 1.34f)),
            new Bounds(new Vector3(1.25f, 0.3f, 0.42f), new Vector3(0.9f, 0.6f, 0.9f))
        };
        private static readonly Bounds[] HandBoxes = { new Bounds(new Vector3(0.15f, 0.75f, 0f), new Vector3(1.1f, 1.6f, 0.7f)) };
        private static readonly Bounds[] HeadBoxes = { new Bounds(new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 1.2f, 1.6f)) };
        private static readonly Bounds[] SproutBoxes = { new Bounds(new Vector3(0f, 0.4f, 0f), new Vector3(0.36f, 0.8f, 0.36f)) };

        /// <summary>
        /// The boxes that stop a body, in the part's own space before scaling. Empty for everything that stays under knee
        /// height (clay, tracks, tufts, pebbles and small sprouts), which is walked over.
        /// </summary>
        public static Bounds[] Boxes(WildDetail d)
        {
            switch (d.Kind)
            {
                case WildDetailKind.ColumnFallen: return FallenBoxes;
                case WildDetailKind.ColumnStump: return StumpBoxes;
                case WildDetailKind.Hand: return HandBoxes;
                case WildDetailKind.Head: return HeadBoxes;
                case WildDetailKind.Sprout: return d.Scale > Knee ? SproutBoxes : None;
                default: return None;
            }
        }
    }
}
