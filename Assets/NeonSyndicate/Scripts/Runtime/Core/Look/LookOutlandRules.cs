using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The six crowns a low flat box of the outer lands can wear.</summary>
    public enum OutCrown { Steep = 0, Broken = 1, Crystal = 2, Bell = 3, Lantern = 4, Turf = 5 }

    /// <summary>The footprint of a building and the height of the top of its walls.</summary>
    public struct OutRect
    {
        public float X0, Z0, X1, Z1, Top;
        public OutRect(float x0, float z0, float x1, float z1, float top) { X0 = Mathf.Min(x0, x1); Z0 = Mathf.Min(z0, z1); X1 = Mathf.Max(x0, x1); Z1 = Mathf.Max(z0, z1); Top = top; }
        public float Width { get { return X1 - X0; } }
        public float Depth { get { return Z1 - Z0; } }
        public float MidX { get { return (X0 + X1) * 0.5f; } }
        public float MidZ { get { return (Z0 + Z1) * 0.5f; } }
    }

    /// <summary>One kit part set into the world: where, turned how far about the up axis, how big, which crystal (0 the land's, 1 violet, 2 clear).</summary>
    public struct OutPiece
    {
        public string Part;
        public float X, Y, Z, Yaw, Sx, Sy, Sz;
        public int Tone;
        /// <summary>True when the piece puts something solid on ground that was free before.</summary>
        public bool Ground;
    }

    /// <summary>One simple solid of a part, in the part's own space: 0 a box, 1 a roof (Sy its height over a span of ten), 2 an upright capsule (Sx radius, Sy height), 3 a ramp that climbs along z.</summary>
    public struct OutSolid
    {
        public int Shape;
        public float X, Y, Z, Sx, Sy, Sz;
        public OutSolid(int shape, float x, float y, float z, float sx, float sy, float sz) { Shape = shape; X = x; Y = y; Z = z; Sx = sx; Sy = sy; Sz = sz; }
    }

    /// <summary>
    /// Where the roofs, towers, ruins and crowns of the outer lands stand (Fable F4, maker outland). Plain numbers only, so
    /// the whole layout is tested without the engine. The parts come from tools/look/blender/kit_outland.py.
    /// </summary>
    public static class LookOutlandRules
    {
        /// <summary>Height of a roof against its span: the same three numbers stand in kit_outland.py.</summary>
        public const float Steep = 0.45f, Low = 0.16f, Turf = 0.15f;
        /// <summary>A box counts as low up to this wall height.</summary>
        public const float LowWall = 4.5f;
        /// <summary>Nothing new and solid stands on the ground this close to the middle of a site.</summary>
        public const float Clear = 20f;
        /// <summary>Two boxes closer than this are neighbours and never wear the same crown.</summary>
        public const float Neighbour = 30f;

        public static readonly string[] Parts =
        {
            "out_roof", "out_roof_low", "out_roof_broken", "out_turf", "out_chimney", "out_gallery", "out_tower", "out_board", "out_quartz",
            "out_flags", "out_gable", "out_lancet", "out_arch", "out_stair", "out_drum", "out_ivy", "out_bell", "out_lantern"
        };

        /// <summary>True for a building that gets a crown: flat on top and its walls no higher than a low box.</summary>
        public static bool Crownable(float height, bool flatRoof) { return flatRoof && height > 0.5f && height <= LowWall + 0.001f; }

        /// <summary>How high a part stands above its own foot at scale one.</summary>
        public static float Tall(string part)
        {
            switch (part)
            {
                case "out_roof": case "out_roof_broken": case "out_roof_step": return Steep * 10f;
                case "out_roof_tall": return 6.2f;
                case "out_roof_low": return Low * 10f;
                case "out_turf": return Turf * 10f;
                case "out_tower": return 14.9f;
                case "out_quartz": return 9.6f;
                case "out_gable": return 8f;
                case "out_lancet": return 6.9f;
                case "out_arch": return 8.1f;
                case "out_stair": return 4.3f;
                case "out_bell": return 4.7f;
                case "out_lantern": return 4.6f;
                case "out_chimney": return 3.1f;
                case "out_gallery": return 4.36f;
                default: return 0.4f;
            }
        }

        private static readonly OutSolid[] None = new OutSolid[0];
        private static readonly Dictionary<string, OutSolid[]> SolidTable = new Dictionary<string, OutSolid[]>
        {
            { "out_roof", new[] { new OutSolid(1, 0f, 0f, 0f, 10f, Steep * 10f, 10f) } },
            { "out_roof_step", new[] { new OutSolid(1, 0f, 0f, 0f, 10f, Steep * 10f, 10f) } },
            { "out_roof_tall", new[] { new OutSolid(1, 0f, 0f, 0f, 10f, 6.2f, 10f) } },
            { "out_roof_broken", new[] { new OutSolid(1, 0f, 0f, 0f, 10f, Steep * 10f, 10f) } },
            { "out_roof_low", new[] { new OutSolid(1, 0f, 0f, 0f, 10f, Low * 10f, 10f) } },
            { "out_turf", new[] { new OutSolid(1, 0f, 0f, 0f, 10f, Turf * 10f, 10f) } },
            { "out_tower", new[] { new OutSolid(2, 0f, 6.6f, 0f, 2.6f, 14f, 2.6f) } },
            { "out_quartz", new[] { new OutSolid(0, 0f, 3.6f, 0f, 2.4f, 7.2f, 2.4f) } },
            { "out_chimney", new[] { new OutSolid(0, 0f, 0.6f, 0f, 1.2f, 3.4f, 0.9f) } },
            { "out_gable", new[] { new OutSolid(0, 0f, 0.7f, 0f, 14f, 1.4f, 1.1f), new OutSolid(0, -3.6f, 3.2f, 0f, 2.8f, 3.6f, 1.1f), new OutSolid(0, 4.6f, 2.9f, 0f, 4.8f, 3f, 1.1f),
                new OutSolid(0, 0f, 6.7f, 0f, 3.2f, 1.8f, 1.1f), new OutSolid(0, 6.6f, 2.5f, 0f, 1.3f, 5f, 1.5f) } },
            { "out_lancet", new[] { new OutSolid(0, 0f, 0.4f, 0f, 13f, 0.8f, 1f), new OutSolid(0, -5.72f, 3.25f, 0f, 1.55f, 4.9f, 1f), new OutSolid(0, -2f, 3.25f, 0f, 2.1f, 4.9f, 1f),
                new OutSolid(0, 2f, 3.25f, 0f, 2.1f, 4.9f, 1f), new OutSolid(0, 5.72f, 2.05f, 0f, 1.55f, 2.5f, 1f), new OutSolid(0, -1.5f, 6f, 0f, 10f, 1.4f, 1f) } },
            { "out_arch", new[] { new OutSolid(0, -2.6f, 2.1f, 0f, 1.1f, 4.2f, 1.1f), new OutSolid(0, 2.6f, 2.1f, 0f, 1.1f, 4.2f, 1.1f), new OutSolid(0, 0f, 6.1f, 0f, 6.3f, 3.4f, 0.95f),
                new OutSolid(0, 3.95f, 1.5f, 0f, 1.6f, 3f, 0.9f) } },
            { "out_stair", new[] { new OutSolid(3, 0f, 0f, 0f, 2.2f, 3.96f, 6f), new OutSolid(0, 0f, 1.98f, 6.6f, 2.2f, 3.96f, 1.2f) } },
            { "out_drum", new[] { new OutSolid(0, 0f, 0.78f, 0f, 1.2f, 1.56f, 1.2f), new OutSolid(0, 2.15f, 0.56f, 0.47f, 1.2f, 1.1f, 1.1f), new OutSolid(0, -0.5f, 0.5f, 2.35f, 1f, 1f, 1f),
                new OutSolid(0, 1.9f, 0.5f, 2.7f, 1f, 1f, 1f) } },
            { "out_bell", new[] { new OutSolid(0, 0f, 1.9f, 0f, 2.6f, 3.8f, 0.6f) } },
        };

        /// <summary>The simple solids of a part. The gallery, board, flagstones, ivy and lantern have none.</summary>
        public static OutSolid[] Solids(string part)
        {
            OutSolid[] s;
            return part != null && SolidTable.TryGetValue(part, out s) ? s : None;
        }

        public static OutPiece Piece(string part, float x, float y, float z, float yaw, float scale, int tone = 0, bool ground = false)
        {
            return new OutPiece { Part = part, X = x, Y = y, Z = z, Yaw = yaw, Sx = scale, Sy = scale, Sz = scale, Tone = tone, Ground = ground };
        }

        /// <summary>
        /// Roofs over a footprint. A narrow house gets one ridge along its length; a wide one a row of cross gables of at most
        /// fourteen metres each. Span and height always scale together, so the pitch never changes. Returns how many were added.
        /// </summary>
        public static int Roofs(OutRect r, string part, List<OutPiece> into)
        {
            float w = r.Width, d = r.Depth;
            bool alongX = w >= d;
            float longSide = Mathf.Max(w, d), shortSide = Mathf.Min(w, d);
            if (shortSide <= 13f)
            {
                into.Add(new OutPiece { Part = part, X = r.MidX, Y = r.Top, Z = r.MidZ, Yaw = alongX ? 0f : 90f, Sx = longSide / 10f, Sy = shortSide / 10f, Sz = shortSide / 10f });
                return 1;
            }
            int n = Mathf.Max(1, Mathf.CeilToInt(longSide / 14f - 0.001f));
            float span = longSide / n;
            for (int i = 0; i < n; i++)
            {
                float at = (i + 0.5f) * span;
                into.Add(new OutPiece { Part = part, X = alongX ? r.X0 + at : r.MidX, Y = r.Top, Z = alongX ? r.MidZ : r.Z0 + at, Yaw = alongX ? 90f : 0f, Sx = shortSide / 10f, Sy = span / 10f, Sz = span / 10f });
            }
            return n;
        }

        private static int Hash(int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h & 0x7fffffffu);
            }
        }

        /// <summary>One crown per box, picked by its seed, moved on until no box nearer than Neighbour wears the same.</summary>
        public static OutCrown[] Crowns(IList<float> x, IList<float> z, IList<int> seed, float near = Neighbour)
        {
            int n = x.Count;
            OutCrown[] kinds = new OutCrown[n];
            for (int i = 0; i < n; i++)
            {
                int k = Hash(seed[i]) % 6;
                for (int tries = 0; tries < 6; tries++)
                {
                    bool taken = false;
                    for (int j = 0; j < i && !taken; j++)
                    {
                        float dx = x[j] - x[i], dz = z[j] - z[i];
                        taken = (int)kinds[j] == k && dx * dx + dz * dz < near * near;
                    }
                    if (!taken) break;
                    k = (k + 1) % 6;
                }
                kinds[i] = (OutCrown)k;
            }
            return kinds;
        }

        /// <summary>The pieces of one crown, fitted to the box.</summary>
        public static void Crown(OutRect r, OutCrown kind, int seed, List<OutPiece> into)
        {
            float shortSide = Mathf.Min(r.Width, r.Depth), longSide = Mathf.Max(r.Width, r.Depth);
            bool alongX = r.Width >= r.Depth;
            float ax = alongX ? 1f : 0f, az = alongX ? 0f : 1f;
            switch (kind)
            {
                case OutCrown.Steep: Roofs(r, "out_roof", into); break;
                case OutCrown.Broken: Roofs(r, "out_roof_broken", into); break;
                case OutCrown.Turf: Roofs(r, "out_turf", into); break;
                case OutCrown.Crystal:
                {
                    Roofs(r, "out_roof_low", into);
                    float s = Mathf.Clamp(shortSide * 0.11f, 0.3f, 0.7f);
                    float off = longSide * (Hash(seed + 7) % 2 == 0 ? 0.2f : -0.2f);
                    into.Add(Piece("out_quartz", r.MidX + ax * off, r.Top - 0.1f, r.MidZ + az * off, Hash(seed) % 360, s));
                    break;
                }
                case OutCrown.Bell:
                {
                    Roofs(r, "out_roof_low", into);
                    float s = Mathf.Clamp(shortSide / 5.5f, 0.6f, 1.2f);
                    float end = (longSide * 0.5f - 0.45f * s) * (Hash(seed + 3) % 2 == 0 ? 1f : -1f);
                    into.Add(Piece("out_bell", r.MidX + ax * end, r.Top, r.MidZ + az * end, alongX ? 90f : 0f, s));
                    break;
                }
                default:
                {
                    Roofs(r, "out_roof_low", into);
                    float s = Mathf.Clamp(shortSide / 6f, 0.7f, 1.1f);
                    bool east = Hash(seed + 5) % 2 == 0, north = Hash(seed + 9) % 2 == 0;
                    into.Add(Piece("out_lantern", east ? r.X1 - 0.5f : r.X0 + 0.5f, r.Top, north ? r.Z1 - 0.5f : r.Z0 + 0.5f, (east ? 90f : 270f) + (north ? -45f : 45f) * (east ? 1f : -1f), s));
                    break;
                }
            }
        }

        /// <summary>
        /// The wayhouse: cross gables and chimneys over the main wing, a gallery along the face that looks at the yard, the
        /// lantern tower at its free corner with the board beside it, a broken roof and the quartz growth at the far end of
        /// the side wing, flagstones in the yard.
        /// </summary>
        public static void Wayhouse(OutRect main, OutRect side, float midX, float midZ, List<OutPiece> into)
        {
            float nx, nz, fx, fz, tx, tz, length;
            if (midX < main.X0) { nx = -1f; nz = 0f; fx = main.X0; fz = main.Z0; tx = 0f; tz = 1f; length = main.Depth; }
            else if (midX > main.X1) { nx = 1f; nz = 0f; fx = main.X1; fz = main.Z0; tx = 0f; tz = 1f; length = main.Depth; }
            else if (midZ < main.Z0) { nx = 0f; nz = -1f; fx = main.X0; fz = main.Z0; tx = 1f; tz = 0f; length = main.Width; }
            else { nx = 0f; nz = 1f; fx = main.X0; fz = main.Z1; tx = 1f; tz = 0f; length = main.Width; }
            float a = 0f, b = length;
            float s0 = (side.X0 - fx) * tx + (side.Z0 - fz) * tz, s1 = (side.X1 - fx) * tx + (side.Z1 - fz) * tz;
            float sa = Mathf.Min(s0, s1), sb = Mathf.Max(s0, s1);
            bool towerAtEnd = (sa + sb) * 0.5f < length * 0.5f;
            if ((side.MidX - fx) * nx + (side.MidZ - fz) * nz > 0f && sb > 0f && sa < length)
            {
                if (towerAtEnd) a = Mathf.Max(a, sb); else b = Mathf.Min(b, sa);
            }

            int first = into.Count;
            Roofs(main, "out_roof", into);
            int mainRoofs = into.Count - first;
            float ridge = main.Top + into[first].Sz * 10f * Steep;
            int sideFirst = into.Count;
            Roofs(side, "out_roof", into);
            int far = sideFirst;
            for (int i = sideFirst; i < into.Count; i++)
            {
                ridge = Mathf.Max(ridge, side.Top + into[i].Sz * 10f * Steep);
                if (Sq(into[i].X - main.MidX, into[i].Z - main.MidZ) > Sq(into[far].X - main.MidX, into[far].Z - main.MidZ)) far = i;
            }
            OutPiece broken = into[far]; broken.Part = "out_roof_broken"; into[far] = broken;
            float sideRise = broken.Sz * 10f * Steep;

            for (int i = 0; i < mainRoofs; i += 2)
            {
                OutPiece roof = into[first + i];
                float rad = roof.Yaw * Mathf.Deg2Rad;
                float along = Mathf.Abs(Mathf.Cos(rad) * nx - Mathf.Sin(rad) * nz) > 0.5f ? roof.Sx * 10f * 0.22f : 0f;
                into.Add(Piece("out_chimney", roof.X - nx * along, roof.Y + roof.Sz * 10f * Steep - 0.3f, roof.Z - nz * along, roof.Yaw, 1.2f));
            }

            float ts = Mathf.Clamp((ridge + 7f) / 14f, 1f, 1.7f);
            float g = Mathf.Clamp((main.Top - 0.15f) / 4.5f, 0.6f, 1f);
            float face = Mathf.Atan2(nx, nz) * Mathf.Rad2Deg;
            float ga = towerAtEnd ? a + 0.4f : a + 3.3f * ts, gb = towerAtEnd ? b - 3.3f * ts : b - 0.4f;
            int bays = Mathf.Max(0, Mathf.FloorToInt((gb - ga) / (4f * g)));
            float start = (ga + gb) * 0.5f - bays * 2f * g;
            for (int i = 0; i < bays; i++)
            {
                float c = start + (i + 0.5f) * 4f * g;
                into.Add(Piece("out_gallery", fx + tx * c, 0.15f, fz + tz * c, face, g));
            }

            float corner = towerAtEnd ? b : a, dir = towerAtEnd ? 1f : -1f;
            float towerX = fx + tx * corner, towerZ = fz + tz * corner;
            into.Add(Piece("out_tower", towerX, 0f, towerZ, 0f, ts, 0, true));
            into.Add(Piece("out_board", towerX + tx * dir * 2.5f * ts, 4.9f * ts, towerZ + tz * dir * 2.5f * ts, Mathf.Atan2(tx * dir, tz * dir) * Mathf.Rad2Deg, 1.4f));

            bool sideAlongX = side.Width >= side.Depth;
            float q = Mathf.Clamp((side.Top + sideRise + 2.2f) / 9.6f, 1f, 1.6f);
            float qx = sideAlongX ? (main.MidX > side.MidX ? side.X0 + 3.5f : side.X1 - 3.5f) : side.MidX;
            float qz = sideAlongX ? side.MidZ : (main.MidZ > side.MidZ ? side.Z0 + 3.5f : side.Z1 - 3.5f);
            into.Add(Piece("out_quartz", qx, 0f, qz, 20f, q));

            int rows = Mathf.Max(1, Mathf.FloorToInt((b - a) / 12f));
            float rowStart = (a + b) * 0.5f - rows * 6f;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < 3; j++)
                {
                    float c = rowStart + (i + 0.5f) * 12f, o = 3.4f * g + 6f + j * 12f;
                    into.Add(Piece("out_flags", fx + tx * c + nx * o, 0.03f, fz + tz * c + nz * o, ((i + j) % 4) * 90f, 1f));
                }
        }

        /// <summary>
        /// The manor ruins: the gable with the empty rose window on the north wall, the wall of three window holes on the
        /// west wall, violet and clear quartz through two walls, ivy, and outside the fighting ground two arches, the stair
        /// to nothing and the fallen drums. hall: the ruined hall of ManorRules stands there, so only what lies on the free
        /// ground is needed.
        /// </summary>
        public static void Manor(OutRect north, OutRect west, OutRect east, float midX, float midZ, List<OutPiece> into, bool hall = false)
        {
            if (hall)
            {
                into.Add(Piece("out_stair", east.X1 + 1.6f, 0f, east.Z0 - 9f, 0f, 1f, 0, true));
                into.Add(Piece("out_drum", midX - 17.5f, 0f, midZ - 23f, 30f, 1f, 0, true));
                into.Add(Piece("out_drum", midX + 17f, 0f, midZ - 17f, 200f, 1f, 0, true));
                into.Add(Piece("out_flags", midX, 0.03f, midZ + 7f, 0f, 0.8f, 1));
                into.Add(Piece("out_flags", midX - 7f, 0.03f, midZ - 5f, 90f, 0.8f, 2));
                into.Add(Piece("out_flags", midX + 8f, 0.03f, midZ - 3f, 180f, 0.8f, 1));
                return;
            }
            float gs = Mathf.Clamp((12f - north.Top) / 8f, 0.5f, 1f);
            into.Add(Piece("out_gable", north.MidX, north.Top, north.Z0 + 0.56f * gs, 180f, gs));
            float ls = Mathf.Clamp((10.5f - west.Top) / 6.9f, 0.5f, 1f);
            into.Add(Piece("out_lancet", west.X1 - 0.52f * ls, west.Top, west.Z0 + west.Depth * 0.55f, 90f, ls));
            into.Add(Piece("out_lancet", north.X1 - 7f, north.Top, north.Z0 + 0.5f, 0f, 0.6f));
            into.Add(Piece("out_lancet", east.X0 + 0.52f, east.Top, east.Z0 + east.Depth * 0.6f, 270f, Mathf.Clamp((10.4f - east.Top) / 6.9f, 0.5f, 1f)));
            into.Add(Piece("out_quartz", north.X0 + 2.6f, 0f, north.MidZ, 75f, 1.15f, 1));
            into.Add(Piece("out_quartz", east.MidX, 0f, east.Z0 + 3f, 200f, 0.82f, 2));
            into.Add(Piece("out_ivy", north.X1 - 8f, north.Top + 0.2f, north.Z0 - 0.02f, 180f, Mathf.Min(1.2f, north.Top / 5f)));
            into.Add(Piece("out_ivy", north.X0 + 13f, north.Top + 0.2f, north.Z0 - 0.02f, 180f, Mathf.Min(0.9f, north.Top / 5f)));
            into.Add(Piece("out_ivy", east.X0 - 0.02f, east.Top + 0.15f, east.Z0 + 14f, 270f, Mathf.Min(1f, east.Top / 4.9f)));
            into.Add(Piece("out_ivy", west.X1 + 0.02f, west.Top + 0.2f, west.Z0 + 8f, 90f, Mathf.Min(1f, west.Top / 5f)));
            into.Add(Piece("out_arch", midX - 8f, 0f, midZ - 24.5f, 180f, 1f, 0, true));
            into.Add(Piece("out_arch", midX + 8.5f, 0f, midZ - 25.5f, 0f, 0.92f, 0, true));
            into.Add(Piece("out_stair", east.X1 + 1.6f, 0f, east.Z0 - 9f, 0f, 1f, 0, true));
            into.Add(Piece("out_drum", midX - 16f, 0f, midZ - 22f, 30f, 1f, 0, true));
            into.Add(Piece("out_drum", midX + 17f, 0f, midZ - 17f, 200f, 1f, 0, true));
            into.Add(Piece("out_flags", midX, 0.03f, midZ + 7f, 0f, 0.8f, 1));
            into.Add(Piece("out_flags", midX - 7f, 0.03f, midZ - 5f, 90f, 0.8f, 2));
            into.Add(Piece("out_flags", midX + 8f, 0.03f, midZ - 3f, 180f, 0.8f, 1));
        }

        private static float Sq(float x, float z) { return x * x + z * z; }

        /// <summary>A point of a piece's own space in the world (the game turns clockwise about the up axis seen from above).</summary>
        public static Vector3 World(OutPiece p, float x, float y, float z)
        {
            float rad = p.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            x *= p.Sx; y *= p.Sy; z *= p.Sz;
            return new Vector3(p.X + x * c + z * s, p.Y + y, p.Z - x * s + z * c);
        }

        /// <summary>How near the new solids on free ground come to a middle, measured on the ground. Large when there are none.</summary>
        public static float Clearance(IList<OutPiece> pieces, float midX, float midZ)
        {
            float best = float.MaxValue;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (!pieces[i].Ground) continue;
                OutSolid[] solids = Solids(pieces[i].Part);
                for (int k = 0; k < solids.Length; k++)
                {
                    OutSolid o = solids[k];
                    float cz = o.Shape == 3 ? o.Z + o.Sz * 0.5f : o.Z;
                    Vector3 at = World(pieces[i], o.X, o.Y, cz);
                    float reach = o.Shape == 2 ? o.Sx * pieces[i].Sx : 0.5f * Mathf.Sqrt(Sq(o.Sx * pieces[i].Sx, o.Sz * pieces[i].Sz));
                    best = Mathf.Min(best, Mathf.Sqrt(Sq(at.x - midX, at.z - midZ)) - reach);
                }
            }
            return best;
        }

        /// <summary>The highest point of a set of pieces.</summary>
        public static float Outline(IList<OutPiece> pieces)
        {
            float top = 0f;
            for (int i = 0; i < pieces.Count; i++) top = Mathf.Max(top, pieces[i].Y + Tall(pieces[i].Part) * pieces[i].Sy);
            return top;
        }
    }
}
