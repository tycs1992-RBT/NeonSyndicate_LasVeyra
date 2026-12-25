using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sculpted guns. tools/look/blender/kit_guns.py models every maker's eight kinds of gun, four stocks and an ammo
    /// organ as kit parts, exactly in the measures of the frame, so hands, holsters and shots fit as before. Here they
    /// become one mesh with one material again: a long or a wide mouth is drawn out of the plain one, stock, organ, sight
    /// and accessory are hung on where the skin really is, and rarity grows its crystals out of that skin. When a file is
    /// missing the plain shapes of the other partial files stay.
    /// </summary>
    public static partial class LootGunModels
    {
        /// <summary>The makers' names in the file names, in the order of LootMaker.</summary>
        private static readonly string[] MakerFile = { "saltglass", "brassjaw", "veyra", "cinderline", "dunehold", "oddwire" };

        /// <summary>The front piece of a maker's mouth that keeps its shape when the barrel is long: prongs, jaw, spines, horn (metres on a full size gun).</summary>
        private static readonly float[] RigidMouth = { 0.10f, 0.135f, 0.02f, 0.11f, 0.12f, 0.03f };

        /// <summary>Where a sight finds room on the back of the gun (share of the body, 0 rear to 1 front).</summary>
        private static readonly float[] SightRoom = { 0.90f, 0.85f, 0.80f, 0.50f, 0.95f, 0.90f };

        private const int SurfWrap = 18, SurfPearl = 19, SurfPod = 20, SurfFlesh = 21;

        /// <summary>A part number from here on tells the shader that the piece is sculpted: its colour holds shade and wear.</summary>
        public const int CarvedPart = 10;

        /// <summary>One gun as plain lists while it is put together.</summary>
        public sealed class Skin
        {
            public readonly List<Vector3> Points = new List<Vector3>(9000), Normals = new List<Vector3>(9000);
            /// <summary>Surface, part (plus 10 when sculpted), phase of a loose piece (above 0 circles, below 0 hovers), height of the axis.</summary>
            public readonly List<Vector4> Uv = new List<Vector4>(9000);
            /// <summary>Shade, wear (128 plain, above an edge, below a groove), a number for each piece.</summary>
            public readonly List<Color32> Shade = new List<Color32>(9000);
            public readonly List<int> Triangles = new List<int>(30000);
            public Vector3 Muzzle, Foregrip;
            /// <summary>So many corners belong to the body itself (the first ones); the rest hangs on it.</summary>
            public int Own;

            public Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh { name = name };
                if (Points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(Points);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uv);
                mesh.SetColors(Shade);
                mesh.SetTriangles(Triangles, 0, false);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>The kit file of a gun's body.</summary>
        public static string CarvedFile(LootGun g)
        {
            string kind;
            if (LootGenerator.IsRocket(g)) kind = "pod";
            else
            {
                switch (g.Archetype)
                {
                    case LootArchetype.Pistol: kind = "pistol"; break;
                    case LootArchetype.HandCannon: kind = "cannon"; break;
                    case LootArchetype.Smg: kind = "smg"; break;
                    case LootArchetype.AssaultRifle: kind = "rifle"; break;
                    case LootArchetype.Shotgun: kind = "shotgun"; break;
                    case LootArchetype.Sniper: kind = "sniper"; break;
                    case LootArchetype.Launcher: kind = "launcher"; break;
                    default: kind = "caster"; break;
                }
            }
            return "gun_" + MakerFile[(int)g.Maker] + "_" + kind;
        }

        /// <summary>The surface of LookGun.shader behind a slot of a gun file, and its part number. 0 when the slot is unknown.</summary>
        public static int SlotSurface(string slot, LootMaker maker, out int part)
        {
            part = 0;
            switch (slot)
            {
                case "bone": return 1;
                case "cord": return 2;
                case "brass": return maker == LootMaker.Oddwire ? 9 : 3;
                case "shell": return 5;
                case "horn": return 6;
                case "stone": return 7;
                case "copper": return 8;
                case "amber": return SurfAmber;
                case "bulb": return SurfBulb;
                case "shard": return SurfShard;
                case "shardl": part = 2; return SurfShard;
                case "rare": return 13;
                case "heart":
                case "ember":
                case "lens": return 14;
                case "hot": return 15;
                case "skin": return SurfFin;
                case "iron": return SurfIron;
                case "wrap": return SurfWrap;
                case "pearl": return SurfPearl;
                case "pod": return SurfPod;
                case "flesh": return SurfFlesh;
                case "metal": return SurfaceOf(maker, 1, 0f);
                default: return 0;
            }
        }

        private static Built BuildCarved(LootGun g)
        {
            Skin near = BuildCarvedData(g, 0);
            if (near == null) return null;
            string name = "Loot Gun " + LootGenerator.MakerShort[(int)g.Maker] + " " + g.Archetype + " carved";
            return new Built { Mesh = near.ToMesh(name), Source = g.Clone(), Muzzle = near.Muzzle, Foregrip = near.Foregrip, TwoHanded = IsTwoHanded(g) };
        }

        /// <summary>The gun in few faces. Made when somebody first carries it a few metres away, so drawing a gun stays quick.</summary>
        private static Mesh FarOf(Built b)
        {
            if (b.Far != null || b.Source == null) return b.Far;
            Skin far = BuildCarvedData(b.Source, 1);
            b.Source = null;
            if (far == null) return null;
            b.Far = far.ToMesh(b.Mesh.name + " far");
            // The hands read the butt from the bounds, whichever of the two is worn at that moment.
            b.Far.bounds = b.Mesh.bounds;
            return b.Far;
        }

        /// <summary>A sculpted gun put together at one level of detail (0 near, 1 a few metres away), or null when its body has no file.</summary>
        public static Skin BuildCarvedData(LootGun g, int level)
        {
            string file = CarvedFile(g);
            if (LookKit.Get(file) == null) return null;
            MeshBuilder b = new MeshBuilder(5);
            Unpaint();
            Frame f = MakeFrame(g, b);
            int m = (int)f.Mk;
            string maker = "gun_" + MakerFile[m];
            Skin s = new Skin { Muzzle = f.Muzzle, Foregrip = f.Foregrip };
            Hang(s, file, level, f, Matrix4x4.identity);
            s.Own = s.Points.Count;
            DrawOut(s, f);
            if (f.HasStock)
            {
                // Modelled on the rear of a rifle (z -0.06), 0.21 m long.
                float k = f.SLen / 0.21f;
                Hang(s, maker + "_stock" + Mathf.Clamp(f.StockVariant, 0, 3), level, f, Matrix4x4.TRS(new Vector3(0f, 0f, f.Z0 + 0.06f * k), Quaternion.identity, new Vector3(1f, 1f, k)));
            }
            Organ(s, f, maker + "_mag", level);
            if (f.Sight > 0)
            {
                float z = f.Rocket ? f.SightZ : f.Z0 + f.Len * SightRoom[m], big = f.Sight >= 3 && f.A == LootArchetype.Sniper ? 1.3f : 1f;
                Hang(s, "gun_sight" + Mathf.Min(f.Sight, 3), level, f, Matrix4x4.TRS(new Vector3(0f, SkinAt(s, z, 0.012f, 0.010f, true, f.Top) - 0.002f, z), Quaternion.identity, new Vector3(big, big, big)));
            }
            if (!f.Rocket) HangAccessory(s, f, level);
            Crystals(s, f, b, level);
            Pour(s, b, f);
            Unpaint();
            return s;
        }

        /// <summary>Hangs a kit part on the gun: every slot becomes its surface.</summary>
        private static void Hang(Skin s, string file, int level, Frame f, Matrix4x4 at)
        {
            LookPart p = LookKit.Get(file);
            if (p == null) return;
            level = Mathf.Min(level, p.Levels.Length - 1);
            List<Vector2> loose = new List<Vector2>(4096);
            for (int i = 0; i < p.Slots[level].Length; i++)
            {
                int part, surface = SlotSurface(p.Slots[level][i], f.Mk, out part);
                loose.Clear();
                if (!LookJoin.Read(p.Levels[level], i, at, s.Points, s.Normals, s.Shade, loose, s.Triangles)) continue;
                for (int v = 0; v < loose.Count; v++)
                    s.Uv.Add(new Vector4(surface, part + CarvedPart, loose[v].x, loose[v].y > 0f ? loose[v].y : f.Cy));
            }
        }

        /// <summary>Pours the pieces that are still made in code (loose splinters) into the gun.</summary>
        private static void Pour(Skin s, MeshBuilder b, Frame f)
        {
            int from = s.Points.Count;
            for (int i = 0; i < b.Vertices.Count; i++)
            {
                s.Points.Add(b.Vertices[i]);
                s.Normals.Add(b.Normals[i]);
                s.Uv.Add(Vector4.zero);
                s.Shade.Add(new Color32(255, 128, (byte)(i * 37 & 255), 255));
            }
            for (int sub = 0; sub < 5; sub++)
            {
                IReadOnlyList<int> t = b.Triangles(sub);
                for (int i = 0; i < t.Count; i++)
                {
                    Vector2 uv = b.UVs[t[i]];
                    s.Uv[from + t[i]] = new Vector4(SurfaceOf(f.Mk, sub, uv.x), sub, uv.y >= 1f ? 0.001f + (uv.y - 1f) : 0f, f.Cy);
                    s.Triangles.Add(from + t[i]);
                }
            }
        }

        // ------------------------------------------------------------------ the mouth

        /// <summary>A long barrel is the plain one drawn out between body and mouth piece; a wide one swells from the body on.</summary>
        private static void DrawOut(Skin s, Frame f)
        {
            if (f.Rocket) return;
            float plain = PlainBarrel(f), grow = f.BLen - plain, end = f.Z1 + plain;
            float zb = end - Mathf.Min(RigidMouth[(int)f.Mk] * Scale(f), 0.75f * plain), za = Mathf.Min(f.Z1, zb - 0.03f), wide = f.Barrel == 3 ? 1.22f : 1f;
            if (grow < 0.001f && wide < 1.001f) return;
            for (int i = 0; i < s.Own; i++)
            {
                Vector3 p = s.Points[i];
                float k = Mathf.Lerp(1f, wide, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(f.Z1 - 0.02f, f.Z1 + 0.05f, p.z)));
                p.x *= k;
                p.y = f.BarrelY + (p.y - f.BarrelY) * k;
                p.z = Drawn(p.z, za, zb, grow);
                s.Points[i] = p;
            }
        }

        /// <summary>The length of the barrel the body was modelled with.</summary>
        private static float PlainBarrel(Frame f)
        {
            if (f.Barrel != 1) return f.BLen;
            float extra = f.A == LootArchetype.CrystalCaster ? 0.02f : 0f;
            return (f.BLen - extra) / 1.4f + extra;
        }

        /// <summary>Where a point at z goes when everything between za and zb is drawn out by grow metres.</summary>
        public static float Drawn(float z, float za, float zb, float grow)
        {
            return z <= za ? z : (z >= zb ? z + grow : za + (z - za) * ((zb - za + grow) / (zb - za)));
        }

        // ------------------------------------------------------------------ what hangs on it

        /// <summary>How high (or low) the body's skin reaches at z beside the middle plane.</summary>
        private static float SkinAt(Skin s, float z, float half, float side, bool top, float fallback)
        {
            float best = top ? float.MinValue : float.MaxValue;
            for (int i = 0; i < s.Own; i++)
            {
                Vector3 p = s.Points[i];
                if (Mathf.Abs(p.z - z) > half || Mathf.Abs(p.x) > side || s.Uv[i].z > 0f) continue;
                best = top ? Mathf.Max(best, p.y) : Mathf.Min(best, p.y);
            }
            return best == float.MinValue || best == float.MaxValue ? fallback : best;
        }

        /// <summary>How far the skin reaches from the axis of the barrel at z.</summary>
        private static float Round(Skin s, Frame f, float z, float fallback)
        {
            float best = 0f;
            for (int i = 0; i < s.Own; i++)
            {
                Vector3 p = s.Points[i];
                if (Mathf.Abs(p.z - z) > 0.012f || s.Uv[i].z > 0f) continue;
                best = Mathf.Max(best, new Vector2(p.x, p.y - f.BarrelY).magnitude);
            }
            return best > 0.002f ? best : fallback;
        }

        /// <summary>The ammo organ under the body: bigger ones for the bigger magazines, two small ones for the double.</summary>
        private static void Organ(Skin s, Frame f, string file, int level)
        {
            float size = f.AmmoScale * (f.Mag == 1 ? 1.16f : f.Mag == 3 ? 1.32f : f.Mag == 2 ? 0.80f : 1f);
            float z = f.Small ? f.Z0 + f.Len * 0.62f : f.AmmoZ;
            int organs = f.Mag == 2 ? 2 : 1;
            for (int i = 0; i < organs; i++)
            {
                float at = organs == 1 ? z : z + (i - 0.5f) * 0.062f * size;
                float y = SkinAt(s, at, 0.014f, 0.012f, false, f.Cy - f.H * 0.5f);
                Hang(s, file, level, f, Matrix4x4.TRS(new Vector3(0f, y + 0.007f * size, at), Quaternion.identity, new Vector3(size, size, size)));
            }
        }

        /// <summary>A lamp under the mouth, a crown of claws round it, or three rings of light.</summary>
        private static void HangAccessory(Skin s, Frame f, int level)
        {
            int sides = level == 0 ? 8 : 4, round = level == 0 ? 24 : 12;
            float end = f.Z1 + f.BLen;
            if (f.Acc == 1)
            {
                float z = f.BLen >= 0.1f ? f.Z1 + f.BLen * 0.62f : f.Z1 - 0.045f;
                Hang(s, "gun_lamp", level, f, Matrix4x4.TRS(new Vector3(0f, SkinAt(s, z, 0.010f, 0.012f, false, f.BarrelY) + 0.003f, z), Quaternion.identity, Vector3.one));
            }
            else if (f.Acc == 2)
            {
                float z = end - Mathf.Min(0.035f, f.BLen * 0.4f), r = Mathf.Max(0.014f, Round(s, f, z, f.BR * 1.6f));
                int metal = SurfaceOf(f.Mk, 1, 0f);
                Hoop(s, f, z, r, 0.0030f, sides, round, metal);
                for (int k = 0; k < 3; k++)
                {
                    float a = (90f + k * 120f) * Mathf.Deg2Rad;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), c = new Vector3(0f, f.BarrelY, 0f);
                    Vector3 p0 = c + d * r + Vector3.forward * (z - 0.008f), p1 = c + d * (r * 1.35f + 0.004f) + Vector3.forward * (end + 0.012f), p2 = c + d * (r * 0.5f) + Vector3.forward * (end + 0.05f);
                    int n = level == 0 ? 9 : 4;
                    Vector3[] path = new Vector3[n];
                    float[] thick = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (n - 1f), u = 1f - t;
                        path[i] = p0 * (u * u) + p1 * (2f * u * t) + p2 * (t * t);
                        thick[i] = Mathf.Lerp(0.0046f, 0.0003f, Mathf.Pow(t, 1.4f));
                    }
                    Rod(s, path, thick, sides, false, metal, f.Cy);
                }
            }
            else if (f.Acc == 3)
            {
                float z0 = f.Z1 + Mathf.Min(0.02f, f.BLen * 0.25f), step = Mathf.Min(0.03f, f.BLen * 0.3f);
                for (int k = 0; k < 3; k++) Hoop(s, f, z0 + k * step, Round(s, f, z0 + k * step, f.BR * 1.9f) + 0.007f - 0.001f * k, 0.0021f, sides, round, 14);
            }
        }

        /// <summary>A ring round the axis of the barrel.</summary>
        private static void Hoop(Skin s, Frame f, float z, float radius, float thick, int sides, int round, int surface)
        {
            Vector3[] path = new Vector3[round];
            float[] r = new float[round];
            for (int i = 0; i < round; i++)
            {
                float a = i * Mathf.PI * 2f / round;
                path[i] = new Vector3(Mathf.Cos(a) * radius, f.BarrelY + Mathf.Sin(a) * radius, z);
                r[i] = thick;
            }
            Rod(s, path, r, sides, true, surface, f.Cy);
        }

        /// <summary>A bent round rod with soft normals along a path; closed makes a ring of it.</summary>
        private static void Rod(Skin s, Vector3[] path, float[] thick, int sides, bool closed, int surface, float axis)
        {
            int n = path.Length, from = s.Points.Count;
            Vector3 up = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = path[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)], b = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)], t = Nrm(b - a);
                if (i == 0) up = Mathf.Abs(t.z) < 0.9f ? Vector3.forward : Vector3.right;
                Vector3 side = Nrm(Vector3.Cross(up, t));
                up = Nrm(Vector3.Cross(t, side));
                for (int k = 0; k < sides; k++)
                {
                    float q = k * Mathf.PI * 2f / sides;
                    Vector3 d = side * Mathf.Cos(q) + up * Mathf.Sin(q);
                    s.Points.Add(path[i] + d * thick[i]);
                    s.Normals.Add(d);
                    s.Uv.Add(new Vector4(surface, CarvedPart, 0f, axis));
                    s.Shade.Add(new Color32(255, 150, 128, 255));
                }
            }
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                int a = from + i * sides, b = from + (i + 1) % n * sides;
                for (int k = 0; k < sides; k++)
                {
                    int k1 = (k + 1) % sides;
                    Turned(s, a + k, a + k1, b + k1);
                    Turned(s, a + k, b + k1, b + k);
                }
            }
        }

        /// <summary>A triangle that looks the way its corners' normals point.</summary>
        private static void Turned(Skin s, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(s.Points[b] - s.Points[a], s.Points[c] - s.Points[a]);
            bool good = Vector3.Dot(n, s.Normals[a] + s.Normals[b] + s.Normals[c]) >= 0f;
            s.Triangles.Add(a);
            s.Triangles.Add(good ? b : c);
            s.Triangles.Add(good ? c : b);
        }

        // ------------------------------------------------------------------ rarity

        /// <summary>
        /// What rarity grows (as on the rarity sheet): a Rare one bush of crystal and a splinter that floats beside it, an
        /// Epic more splinters, a Legendary bushes above and below, a Mythic everything; a named gun one bush more. They
        /// break out of the skin itself and stay clear of both hands.
        /// </summary>
        private static void Crystals(Skin s, Frame f, MeshBuilder b, int level)
        {
            int step = (int)f.G.Rarity;
            int bushes = step < 2 ? 0 : (step == 2 ? 1 : (step == 3 ? 3 : (step == 4 ? 6 : 8))), loose = step < 2 ? 0 : (step == 2 ? 1 : (step == 3 ? 4 : (step == 4 ? 5 : 8)));
            if (f.G.IsUnique) bushes++;
            float size = Scale(f);
            for (int i = 0; i < bushes; i++)
            {
                float u = (i * 0.618034f + 0.21f) % 1f, v = (i * 0.754878f + 0.4f) % 1f;
                bool below = step >= 4 && i % 3 == 2;
                float angle = (below ? -1f : 1f) * Mathf.Lerp(28f, 74f, v), z = f.Z0 + f.Len * (below ? Mathf.Lerp(0.50f, 0.95f, u) : Mathf.Lerp(0.08f, 0.95f, u));
                if (i % 2 == 1) angle = 180f - angle;
                if (below && Mathf.Abs(z - f.Foregrip.z) < 0.055f) continue;
                Bush(s, f, z, angle * Mathf.Deg2Rad, (0.026f + 0.007f * step) * Mathf.Lerp(0.75f, 1.15f, u) * size, 1 + i % 2, level);
            }
            for (int i = 0; i < loose; i++)
            {
                float a = (i * 137.5f + 20f) * Mathf.Deg2Rad, rad = (0.078f + 0.018f * (i % 3)) * size, len = (0.015f + 0.005f * (i % 4)) * size;
                Vector3 p = new Vector3(Mathf.Cos(a) * rad, f.Cy + Mathf.Sin(a) * rad, f.Z0 + f.Len * (0.25f + 0.11f * i));
                Vector3 d = Nrm(new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f + 0.4f, 0.7f));
                Paint(0, i / 8f);
                Shard(b, 3, p - d * len, p + d * len, len * 0.26f, 5, 0.4f, 45f);
            }
            Unpaint();
        }

        /// <summary>One bush of crystal on the skin at z, on the side the angle points to.</summary>
        private static void Bush(Skin s, Frame f, float z, float angle, float size, int which, int level)
        {
            Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f), axis = new Vector3(0f, f.Cy, 0f);
            int best = -1;
            float far = 0f;
            for (int i = 0; i < s.Own; i++)
            {
                Vector3 p = s.Points[i] - axis;
                int surface = Mathf.RoundToInt(s.Uv[i].x);
                if (Mathf.Abs(p.z - z) > 0.014f || s.Uv[i].z > 0f || surface == SurfFin || surface == SurfBulb || (surface >= 13 && surface <= 15)) continue;
                p.z = 0f;
                float along = Vector3.Dot(p, d);
                if (along <= far || (p - d * along).sqrMagnitude > 0.012f * 0.012f) continue;
                far = along;
                best = i;
            }
            if (best < 0) return;
            Vector3 up = Nrm(d + s.Normals[best] * 0.5f + new Vector3(0f, 0.15f, -0.30f)), side = Nrm(Vector3.Cross(up, Vector3.forward)), front = Vector3.Cross(side, up);
            Matrix4x4 m = Matrix4x4.identity;
            m.SetColumn(0, side * size);
            m.SetColumn(1, up * size);
            m.SetColumn(2, front * size);
            Vector3 at = s.Points[best] - up * (size * 0.06f);
            m.SetColumn(3, new Vector4(at.x, at.y, at.z, 1f));
            Hang(s, "gun_growth" + which, level, f, m);
        }
    }
}
