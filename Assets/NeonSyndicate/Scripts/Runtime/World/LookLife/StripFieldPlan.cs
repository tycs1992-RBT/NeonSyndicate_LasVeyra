using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>What one piece of the Strip field is. The order is fixed: tables below are read by this number.</summary>
    public enum StripKind { Way, Lamp, Arch, RuinArch, RuinWall, RuinStair, EmberSmall, EmberMid, EmberBig, GlassSmall, GlassMid, GlassBig }

    /// <summary>One placed piece: where it stands (world x and z), its turn in degrees about the up axis, its size, how far along the way it lies (0 road, 1 Emberbloom) and the block it is joined into.</summary>
    public struct StripPiece
    {
        public StripKind Kind;
        public float X, Z, Yaw, Scale, Along;
        public int Block;
    }

    /// <summary>A solid shape of a part in its own space, in metres. Shape 0 is a box (size Sx, Sy, Sz), 2 an upright capsule (radius Sx, height Sy), 3 a stair wedge (width Sx, rise Sy, run Sz from its low edge at Z).</summary>
    public struct StripSolid
    {
        public int Shape;
        public float X, Y, Z, Sx, Sy, Sz;
    }

    /// <summary>The finished plan of the field between the road and the Emberbloom.</summary>
    public sealed class StripField
    {
        public readonly List<StripPiece> Pieces = new List<StripPiece>();
        /// <summary>The middle line of the way, one point a metre (x, z pairs).</summary>
        public readonly List<float> WayX = new List<float>(), WayZ = new List<float>();
        public float StartX, StartZ, BloomX, BloomZ, RingRadius, Length;
        public int Blocks, Clusters;
    }

    /// <summary>
    /// Plans the Strip field: a lit way of inlaid stone from the road to the Emberbloom and a ring round it, lamps and low
    /// arches along it, three ruins beside it, and growths of Ember and Glass crystal in clusters that get larger and
    /// denser towards the Emberbloom. Pure and seeded: the same numbers always give the same field. It asks one question
    /// of the world, "is this spot with this much room taken?", and never places anything where the answer is yes.
    /// </summary>
    public static class StripFieldPlan
    {
        public const float WayWidth = 4f, SlabLength = 5f, LongestWay = 240f, BlockSize = 80f;
        /// <summary>Metres between two lamps along the way, and how far beside the middle line they stand.</summary>
        public const float LampApart = 24f, LampSide = 3.3f;
        /// <summary>The ring of stone lies this far outside the room of the Emberbloom.</summary>
        public const float RingOut = 8f;
        /// <summary>Cluster middles keep this far apart, so there are gaps to walk and ride through.</summary>
        public const float ClusterApart = 11f;
        /// <summary>Growths reach at most this far from the way.</summary>
        public const float Reach = 46f;
        /// <summary>Anything taller than this gets a solid shape.</summary>
        public const float SolidFrom = 1.2f;

        private static readonly string[] Parts = { "strip_way", "strip_lamp", "strip_arch", "strip_ruin_arch", "strip_ruin_wall", "strip_ruin_stair", "strip_ember_s", "strip_ember_m", "strip_ember_l", "strip_glass_s", "strip_glass_m", "strip_glass_l" };
        private static readonly float[] Rooms = { 2.2f, 0.8f, 1.2f, 6.5f, 6.5f, 6.5f, 0.7f, 1.5f, 4.2f, 0.7f, 1.5f, 4.2f };
        private static readonly float[] Heights = { 0.06f, 3.4f, 4.6f, 6.5f, 3.0f, 2.4f, 0.9f, 3.4f, 11f, 0.9f, 3.4f, 11f };
        private static readonly StripSolid[] None = new StripSolid[0];

        /// <summary>The kit part of a kind.</summary>
        public static string Part(StripKind kind) { return Parts[(int)kind]; }

        /// <summary>The room a piece of this kind keeps to everything else, in metres at size 1.</summary>
        public static float Room(StripKind kind) { return Rooms[(int)kind]; }

        /// <summary>The height of a kind in metres at size 1.</summary>
        public static float Height(StripKind kind) { return Heights[(int)kind]; }

        /// <summary>True for the crystal growths.</summary>
        public static bool Growth(StripKind kind) { return kind >= StripKind.EmberSmall; }

        /// <summary>True for Ember growths, false for Glass ones.</summary>
        public static bool Ember(StripKind kind) { return kind >= StripKind.EmberSmall && kind <= StripKind.EmberBig; }

        private static StripSolid S(int shape, float x, float y, float z, float sx, float sy, float sz)
        {
            StripSolid s = new StripSolid();
            s.Shape = shape; s.X = x; s.Y = y; s.Z = z; s.Sx = sx; s.Sy = sy; s.Sz = sz;
            return s;
        }

        /// <summary>The solid shapes of a kind, in the part's own space. Empty for everything a player may walk over or through (the way, small growths).</summary>
        public static StripSolid[] Solids(StripKind kind)
        {
            if (Height(kind) <= SolidFrom) return None;
            switch (kind)
            {
                case StripKind.Lamp: return new[] { S(0, 0f, 1.3f, 0f, 0.5f, 2.6f, 0.5f) };
                case StripKind.Arch: return new[] { S(0, -3f, 2f, 0f, 0.9f, 4f, 0.9f), S(0, 3f, 2f, 0f, 0.9f, 4f, 0.9f) };
                case StripKind.RuinArch: return new[] { S(0, -2.6f, 2.5f, 0f, 1.2f, 5f, 1.2f), S(0, 2.6f, 1.25f, 0f, 1.2f, 2.5f, 1.2f) };
                case StripKind.RuinWall: return new[] { S(0, -1f, 1.3f, 0f, 5f, 2.6f, 0.8f), S(0, 2.5f, 0.6f, 0f, 2f, 1.2f, 0.8f) };
                case StripKind.RuinStair: return new[] { S(3, 0f, 0f, -2f, 2.4f, 2.1f, 3.6f), S(0, 0f, 1.05f, 2.6f, 2.4f, 2.1f, 2f) };
                case StripKind.EmberMid: case StripKind.GlassMid: return new[] { S(2, 0f, 1.5f, 0f, 0.9f, 3f, 0f) };
                case StripKind.EmberBig: case StripKind.GlassBig: return new[] { S(2, 0f, 4.8f, 0f, 2.6f, 9.6f, 0f) };
                default: return None;
            }
        }

        /// <summary>A small seeded random source that gives the same numbers on every machine.</summary>
        private sealed class Rnd
        {
            private uint _s;
            public Rnd(int seed) { _s = (uint)seed * 2654435761u + 0x9E3779B9u; if (_s == 0u) _s = 1u; Next(); Next(); }
            public float Next()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return (_s & 0xFFFFFFu) / 16777216f;
            }
            public float Range(float a, float b) { return a + (b - a) * Next(); }
        }

        private struct Spot { public float X, Z, R; }

        private static float Sin(float a) { return (float)Math.Sin(a); }
        private static float Cos(float a) { return (float)Math.Cos(a); }
        private static float Sqrt(float a) { return (float)Math.Sqrt(a); }
        private const float Pi = 3.14159265f, Deg = 57.29578f;

        /// <summary>
        /// Builds the plan. road: where the way leaves the road. bloom: the foot of the Emberbloom. bloomRoom: the room
        /// the landmark keeps (its rock foot). blocked(x, z, room): true when a road, a door, a quest place, a lot or
        /// anything else already there is closer than room to this spot.
        /// </summary>
        public static StripField Build(int seed, float roadX, float roadZ, float bloomX, float bloomZ, float bloomRoom, Func<float, float, float, bool> blocked)
        {
            StripField f = new StripField();
            Rnd r = new Rnd(seed);
            if (blocked == null) blocked = delegate (float x, float z, float room) { return false; };
            float dx = bloomX - roadX, dz = bloomZ - roadZ, dist = Sqrt(dx * dx + dz * dz);
            f.BloomX = bloomX; f.BloomZ = bloomZ; f.RingRadius = bloomRoom + RingOut;
            if (dist < 1f) { dx = 0f; dz = 1f; dist = 1f; }
            dx /= dist; dz /= dist;
            float far = Math.Min(dist, LongestWay);
            f.StartX = bloomX - dx * far; f.StartZ = bloomZ - dz * far;
            float length = Math.Max(0f, far - f.RingRadius), nx = dz, nz = -dx;
            f.Length = length;
            f.Blocks = Math.Max(1, (int)((length + f.RingRadius * 2f + Reach) / BlockSize) + 1);
            float amp = Math.Min(9f, length * 0.07f) * (r.Next() < 0.5f ? -1f : 1f);

            // The middle line, one point a metre: a soft double bend that meets road and ring straight on.
            int n = Math.Max(2, (int)Math.Ceiling(length) + 1);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1), off = amp * Sin(2f * Pi * u) * Sin(Pi * u);
                f.WayX.Add(f.StartX + dx * length * u + nx * off);
                f.WayZ.Add(f.StartZ + dz * length * u + nz * off);
            }
            List<Spot> taken = new List<Spot>();

            // Slabs of inlaid stone along the way.
            if (length >= SlabLength)
            {
                int slabs = (int)(length / SlabLength);
                for (int k = 0; k < slabs; k++)
                {
                    int i = Math.Min(n - 2, (int)((k + 0.5f) * SlabLength / length * (n - 1)));
                    float x = (f.WayX[i] + f.WayX[i + 1]) * 0.5f, z = (f.WayZ[i] + f.WayZ[i + 1]) * 0.5f;
                    if (blocked(x, z, Room(StripKind.Way))) continue;
                    Add(f, StripKind.Way, x, z, Deg * (float)Math.Atan2(f.WayX[i + 1] - f.WayX[i], f.WayZ[i + 1] - f.WayZ[i]), 1f, dx, dz);
                }
            }
            // The ring round the Emberbloom.
            int ring = Math.Max(6, (int)(2f * Pi * f.RingRadius / (SlabLength + 0.15f)));
            for (int k = 0; k < ring; k++)
            {
                float a = k * 2f * Pi / ring, x = bloomX + Sin(a) * f.RingRadius, z = bloomZ + Cos(a) * f.RingRadius;
                if (blocked(x, z, Room(StripKind.Way))) continue;
                Add(f, StripKind.Way, x, z, Deg * a + 90f, 1f, dx, dz);
            }

            // Lamps on alternating sides, every fourth station a low arch over the way.
            int station = 0;
            for (float at = 10f; at < length - 4f; at += LampApart + r.Range(-2f, 2f), station++)
            {
                int i = Math.Min(n - 2, (int)(at / Math.Max(length, 1f) * (n - 1)));
                float tx = f.WayX[i + 1] - f.WayX[i], tz = f.WayZ[i + 1] - f.WayZ[i], tl = Math.Max(1e-4f, Sqrt(tx * tx + tz * tz));
                tx /= tl; tz /= tl;
                float yaw = Deg * (float)Math.Atan2(tx, tz);
                if (station % 4 == 2)
                {
                    if (blocked(f.WayX[i], f.WayZ[i], 4f)) continue;
                    Add(f, StripKind.Arch, f.WayX[i], f.WayZ[i], yaw, 1f, dx, dz);
                    for (int s = -1; s <= 1; s += 2) Take(taken, f.WayX[i] + tz * 3f * s, f.WayZ[i] - tx * 3f * s, Room(StripKind.Arch));
                    continue;
                }
                float side = station % 2 == 0 ? 1f : -1f, x = f.WayX[i] + tz * LampSide * side, z = f.WayZ[i] - tx * LampSide * side;
                if (blocked(x, z, Room(StripKind.Lamp))) continue;
                Add(f, StripKind.Lamp, x, z, yaw + (side > 0f ? 0f : 180f), 1f, dx, dz);
                Take(taken, x, z, Room(StripKind.Lamp));
            }
            for (int k = 0; k < 6; k++)
            {
                float a = (k + 0.5f) * Pi / 3f, rr = f.RingRadius + LampSide, x = bloomX + Sin(a) * rr, z = bloomZ + Cos(a) * rr;
                if (blocked(x, z, Room(StripKind.Lamp)) || WayGap(f, x, z) < 2.6f || !Clear(taken, x, z, Room(StripKind.Lamp))) continue;
                Add(f, StripKind.Lamp, x, z, Deg * a + 180f, 1f, dx, dz);
                Take(taken, x, z, Room(StripKind.Lamp));
            }

            // Three ruins beside the way: places to stop.
            StripKind[] ruins = { StripKind.RuinWall, StripKind.RuinArch, StripKind.RuinStair };
            float first = r.Next() < 0.5f ? -1f : 1f;
            for (int k = 0; k < ruins.Length && length > 40f; k++)
            {
                for (int tries = 0; tries < 16; tries++)
                {
                    float u = 0.22f + 0.28f * k + r.Range(-0.07f, 0.07f), side = (k % 2 == 0 ? first : -first) * (tries >= 8 ? -1f : 1f), lat = r.Range(13f, 21f);
                    int i = Math.Min(n - 1, (int)(u * (n - 1)));
                    float x = f.WayX[i] + nx * lat * side, z = f.WayZ[i] + nz * lat * side, room = Room(ruins[k]);
                    if (!Free(f, taken, blocked, x, z, room, 9f)) continue;
                    // The ruin looks at the way, a little askew.
                    Add(f, ruins[k], x, z, Deg * (float)Math.Atan2(-nx * side, -nz * side) + r.Range(-25f, 25f), 1f, dx, dz);
                    Take(taken, x, z, room);
                    break;
                }
            }

            // Crystal growths in clusters: more of them, and larger ones, the nearer the Emberbloom.
            List<Spot> middles = new List<Spot>();
            int want = 22 + (int)(length / 5f);
            for (int tries = 0; tries < want * 20 && f.Clusters < want; tries++)
            {
                float x, z;
                if (r.Next() < 0.32f)
                {
                    float a = r.Range(0f, 2f * Pi), rr = f.RingRadius + 5f + r.Next() * r.Next() * 38f;
                    x = bloomX + Sin(a) * rr; z = bloomZ + Cos(a) * rr;
                }
                else
                {
                    float u = (float)Math.Pow(r.Next(), 0.5), lat = (6.5f + r.Next() * r.Next() * (Reach - 8f)) * (r.Next() < 0.5f ? -1f : 1f);
                    int i = Math.Min(n - 1, (int)(u * (n - 1)));
                    x = f.WayX[i] + nx * lat; z = f.WayZ[i] + nz * lat;
                }
                float bx = x - bloomX, bz = z - bloomZ, toBloom = Sqrt(bx * bx + bz * bz);
                float close = Math.Max(0f, Math.Min(1f, 1f - (toBloom - f.RingRadius) / Math.Max(40f, length)));
                bool apart = true;
                for (int m = 0; m < middles.Count && apart; m++)
                {
                    float ex = middles[m].X - x, ez = middles[m].Z - z;
                    apart = ex * ex + ez * ez >= ClusterApart * ClusterApart;
                }
                if (!apart) continue;
                bool ember = r.Next() < 0.56f;
                float pick = r.Next();
                int size = pick < (close - 0.30f) * 1.1f ? 2 : pick < 0.34f + close * 0.6f ? 1 : 0;
                StripKind main = (ember ? StripKind.EmberSmall : StripKind.GlassSmall) + size;
                float scale = r.Range(0.85f, 1.05f) * (0.85f + 0.30f * close), room = Room(main) * scale;
                if (!Free(f, taken, blocked, x, z, room, WayWidth * 0.5f + 1.2f + room)) continue;
                Add(f, main, x, z, r.Range(0f, 360f), scale, dx, dz);
                Take(taken, x, z, room);
                Spot mid = new Spot(); mid.X = x; mid.Z = z; mid.R = room; middles.Add(mid);
                f.Clusters++;
                int around = 3 + (int)(r.Next() * (3f + 6f * close));
                for (int k = 0; k < around; k++)
                {
                    StripKind kind = (ember ? StripKind.EmberSmall : StripKind.GlassSmall) + (size >= 1 && r.Next() < (size == 2 ? 0.45f : 0.2f) ? 1 : 0);
                    float s2 = r.Range(0.7f, 1.3f), room2 = Room(kind) * s2, a = r.Range(0f, 2f * Pi), d = room + room2 + 0.3f + r.Next() * r.Next() * 5f;
                    float px = x + Sin(a) * d, pz = z + Cos(a) * d;
                    if (!Free(f, taken, blocked, px, pz, room2, WayWidth * 0.5f + 1.2f + room2)) continue;
                    Add(f, kind, px, pz, r.Range(0f, 360f), s2, dx, dz);
                    Take(taken, px, pz, room2);
                }
            }
            return f;
        }

        private static void Take(List<Spot> taken, float x, float z, float room)
        {
            Spot s = new Spot(); s.X = x; s.Z = z; s.R = room; taken.Add(s);
        }

        private static bool Free(StripField f, List<Spot> taken, Func<float, float, float, bool> blocked, float x, float z, float room, float wayRoom)
        {
            float bx = x - f.BloomX, bz = z - f.BloomZ, toBloom = Sqrt(bx * bx + bz * bz);
            if (toBloom < f.RingRadius + WayWidth * 0.5f + 0.8f + room) return false;
            if (WayGap(f, x, z) < wayRoom) return false;
            return Clear(taken, x, z, room) && !blocked(x, z, room);
        }

        private static bool Clear(List<Spot> taken, float x, float z, float room)
        {
            for (int i = 0; i < taken.Count; i++)
            {
                float ex = taken[i].X - x, ez = taken[i].Z - z, need = taken[i].R + room + 0.15f;
                if (ex * ex + ez * ez < need * need) return false;
            }
            return true;
        }

        /// <summary>The distance from a spot to the middle line of the way.</summary>
        public static float WayGap(StripField f, float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i < f.WayX.Count; i++)
            {
                float ex = f.WayX[i] - x, ez = f.WayZ[i] - z, d = ex * ex + ez * ez;
                if (d < best) best = d;
            }
            return Sqrt(best);
        }

        private static void Add(StripField f, StripKind kind, float x, float z, float yaw, float scale, float dx, float dz)
        {
            StripPiece p = new StripPiece();
            p.Kind = kind; p.X = x; p.Z = z; p.Yaw = yaw; p.Scale = scale;
            float along = (x - f.StartX) * dx + (z - f.StartZ) * dz;
            p.Along = f.Length > 1f ? Math.Max(0f, Math.Min(1f, along / f.Length)) : 1f;
            p.Block = Math.Max(0, Math.Min(f.Blocks - 1, (int)(along / BlockSize)));
            f.Pieces.Add(p);
        }
    }
}
