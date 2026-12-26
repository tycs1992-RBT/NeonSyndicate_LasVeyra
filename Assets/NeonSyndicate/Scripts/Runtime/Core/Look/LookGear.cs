using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One level of a Blender part as plain arrays, for things that move (armour, hover cars, bikes).</summary>
    public sealed class GearPart
    {
        public Vector3[] Points, Normals;
        public Vector2[] Uv;
        public Color32[] Shade;
        public string[] Slots;
        public int[][] Faces;
    }

    /// <summary>
    /// Look Revamp: Blender parts for things that move. LookKit varies its stones by where they stand in the world, which
    /// would swim over a moving car, so here shade and edge wear are baked into the vertex colours and nothing else depends
    /// on the place.
    /// </summary>
    public static class LookGear
    {
        private static readonly Dictionary<string, GearPart> Parts = new Dictionary<string, GearPart>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> Worns = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>(StringComparer.Ordinal);

        public static void ResetStatics()
        {
            Parts.Clear();
            Worns.Clear();
            Meshes.Clear();
            LookVehicle.ResetStatics();
        }

        /// <summary>True when the part exists and the scanned surfaces are in use.</summary>
        public static bool Has(string name) { return LookMats.On && Get(name, 0) != null; }

        /// <summary>A level of a part (the last one it has when it has fewer), or null.</summary>
        public static GearPart Get(string name, int level)
        {
            string key = name + "/" + level;
            GearPart part;
            if (Parts.TryGetValue(key, out part)) return part;
            TextAsset asset = Resources.Load<TextAsset>("Look/Kit/" + name);
            if (asset != null)
            {
                try { part = Read(asset.bytes, level); }
                catch (Exception e) { Log.Exception("Look gear " + name, e); }
                Resources.UnloadAsset(asset);
            }
            Parts[key] = part;
            return part;
        }

        /// <summary>Reads one level of an LKM1 file (see LookKit.Read for the format).</summary>
        private static GearPart Read(byte[] data, int level)
        {
            if (data.Length < 16 || data[0] != 'L' || data[1] != 'K' || data[2] != 'M' || data[3] != '1') throw new FormatException("not a kit file");
            int at = 8, levels = BitConverter.ToInt32(data, 4);
            level = Mathf.Min(level, levels - 1);
            for (int l = 0; l < levels; l++)
            {
                int n = BitConverter.ToInt32(data, at), slots = BitConverter.ToInt32(data, at + 4), total = 0;
                at += 8;
                string[] names = new string[slots];
                int[] first = new int[slots], count = new int[slots];
                for (int s = 0; s < slots; s++)
                {
                    int length = BitConverter.ToInt32(data, at);
                    names[s] = Encoding.ASCII.GetString(data, at + 4, length);
                    at += 4 + length;
                    first[s] = BitConverter.ToInt32(data, at);
                    count[s] = BitConverter.ToInt32(data, at + 4);
                    at += 8;
                    total += count[s];
                }
                if (l < level)
                {
                    at += n * 24 + total * 4;
                    continue;
                }
                GearPart part = new GearPart { Points = new Vector3[n], Normals = new Vector3[n], Uv = new Vector2[n], Shade = new Color32[n], Slots = names, Faces = new int[slots][] };
                for (int v = 0; v < n; v++, at += 24)
                {
                    part.Points[v] = new Vector3(BitConverter.ToSingle(data, at), BitConverter.ToSingle(data, at + 4), BitConverter.ToSingle(data, at + 8));
                    part.Normals[v] = new Vector3((sbyte)data[at + 12], (sbyte)data[at + 13], (sbyte)data[at + 14]).normalized;
                    float shade = 0.26f + 0.74f * data[at + 16] / 255f, wear = Mathf.Clamp01((data[at + 17] / 255f - 0.5f) * 2.4f);
                    byte c = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade * Mathf.Lerp(0.84f, 1f, wear)) * 255f);
                    part.Shade[v] = new Color32(c, c, c, 255);
                    part.Uv[v] = new Vector2(Mathf.HalfToFloat(BitConverter.ToUInt16(data, at + 20)), Mathf.HalfToFloat(BitConverter.ToUInt16(data, at + 22)));
                }
                for (int s = 0; s < slots; s++)
                {
                    int[] t = new int[count[s]];
                    for (int i = 0; i < t.Length; i++) t[i] = BitConverter.ToInt32(data, at + (first[s] + i) * 4);
                    part.Faces[s] = t;
                }
                return part;
            }
            return null;
        }

        /// <summary>The part as a mesh of its own, shared by everyone who wears it.</summary>
        public static Mesh Solid(string name, int level)
        {
            string key = name + "/" + level;
            Mesh m;
            if (Meshes.TryGetValue(key, out m) && m != null) return m;
            GearPart p = Get(name, level);
            m = new Mesh { name = "Look gear " + key };
            m.SetVertices(p.Points);
            m.SetNormals(p.Normals);
            m.SetUVs(0, p.Uv);
            m.SetColors(p.Shade);
            m.subMeshCount = p.Faces.Length;
            for (int i = 0; i < p.Faces.Length; i++) m.SetTriangles(p.Faces[i], i, false);
            m.RecalculateBounds();
            m.RecalculateTangents();
            Meshes[key] = m;
            return m;
        }

        /// <summary>Hangs a part on something that moves: the full shape close by, the thin one beyond about eight metres.</summary>
        public static void Wear(GameObject root, string part, Vector3 scale, Color steel, Material glow)
        {
            LOD[] lods = new LOD[2];
            for (int l = 0; l < 2; l++)
            {
                GearPart p = Get(part, l);
                Material[] mats = new Material[p.Slots.Length];
                for (int s = 0; s < mats.Length; s++)
                    mats[s] = p.Slots[s] == "glow" ? glow : Worn(p.Slots[s], p.Slots[s] == "steel" ? steel : Usual(p.Slots[s]));
                GameObject go = Shapes.MeshObject(root.name + " Look " + l, Solid(part, l), mats, root.transform, true);
                go.layer = root.layer;
                go.transform.localScale = scale;
                lods[l] = new LOD(l == 0 ? 0.03f : 0.0025f, new Renderer[] { go.GetComponent<MeshRenderer>() });
            }
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        // ------------------------------------------------------------------ worn surfaces

        private static Color Rgb(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The usual colour of a slot when nobody asks for another one.</summary>
        public static Color Usual(string slot)
        {
            switch (slot)
            {
                case "steel": return Rgb(0.44f, 0.45f, 0.47f);
                case "brass": return Rgb(0.60f, 0.45f, 0.22f);
                case "chrome": return Rgb(0.70f, 0.53f, 0.26f); // Run 3: bright trim is polished brass, not chrome
                case "leather": return Rgb(0.27f, 0.165f, 0.105f);
                case "dark": return Rgb(0.105f, 0.105f, 0.112f);
                case "rubber": return Rgb(0.085f, 0.085f, 0.09f);
                case "canvas": return Rgb(0.33f, 0.355f, 0.33f);
                default: return Rgb(0.5f, 0.5f, 0.5f);
            }
        }

        private static LookRow RowOf(string slot)
        {
            LookRow r = new LookRow { Map = "MetalPlate2", Tile = 0.9f, Desat = 1f, Macro = 0f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0.35f, Puddle = 0f };
            switch (slot)
            {
                case "steel": r.Tile = 0.5f; r.Bump = 0.55f; r.Metal = 0.85f; r.Smooth = 0.9f; r.SmoothAdd = 0.08f; break;
                case "brass": r.Map = "MetalPlate"; r.Tile = 0.5f; r.Bump = 0.4f; r.Metal = 0.9f; r.Smooth = 0.9f; r.SmoothAdd = 0.12f; break;
                case "gild": r.Tile = 0.42f; r.Bump = 0.45f; r.Metal = 0.92f; r.Smooth = 0.9f; r.SmoothAdd = 0.10f; break;
                case "chrome": r.Bump = 0.06f; r.Metal = 1f; r.Smooth = 0.35f; r.SmoothAdd = 0.60f; break;
                case "paint": r.Map = "MetalPainted"; r.Tile = 1.3f; r.Bump = 0.07f; r.Metal = 0.18f; r.Smooth = 0.22f; r.SmoothAdd = 0.64f; break;
                case "leather": r.Map = "Leather"; r.Desat = 0.6f; r.Tile = 0.45f; r.Bump = 0.9f; r.Smooth = 0.8f; break;
                case "rubber": r.Map = "Leather"; r.Tile = 0.3f; r.Bump = 0.5f; r.Smooth = 0.45f; break;
                case "canvas": r.Map = "Linen"; r.Desat = 0.8f; r.Tile = 0.35f; r.Bump = 0.9f; r.Smooth = 0.25f; r.Metal = 0f; break;
                case "dark": r.Bump = 0.35f; r.Metal = 0.55f; r.Smooth = 0.8f; break;
                // Hammered armour: bright enough that plates, lips and rivets show their shape by day.
                case "forged": r.Tile = 0.26f; r.Bump = 1.0f; r.Metal = 0.92f; r.Smooth = 0.52f; r.SmoothAdd = 0.10f; break;
            }
            return r;
        }

        /// <summary>A worn surface of a slot whose average colour is the target: scanned scratches, baked shade, nothing that swims.</summary>
        public static Material Worn(string slot, Color target)
        {
            if (!LookMats.On) return null;
            string key = slot + " " + ColorUtility.ToHtmlStringRGB(target);
            Material m;
            if (Worns.TryGetValue(key, out m) && m != null) return m;
            LookRow r = RowOf(slot);
            m = LookMats.Make("Look worn " + key, r, LookMats.TintTo(r, target));
            m.SetFloat("_VColor", 1f);
            Worns[key] = m;
            return m;
        }

        /// <summary>Lacquer rather than plastic: the paint colours of the traffic, a little deeper and less loud.</summary>
        public static Color Lacquer(Color c)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            return Color.HSVToRGB(h, s * 0.72f, Mathf.Lerp(0.09f, 0.78f, v));
        }

        /// <summary>
        /// A gun maker's own surface (Look/Shaders/LookGun): part 0 body, 1 metal, 2 accent. The seams carry the rarity's colour, stronger
        /// with every step up. Null when the look is off or the maker keeps its crystal.
        /// </summary>
        public static Material Maker(LootMaker maker, int part, Color rarity, int step)
        {
            if (!LookMats.On) return null;
            int style;
            Color c;
            switch (maker)
            {
                case LootMaker.Saltglass: style = part == 0 ? 1 : 2; c = part == 0 ? Rgb(0.80f, 0.75f, 0.62f) : Rgb(0.60f, 0.52f, 0.38f); break;
                case LootMaker.Brassjaw: style = part == 2 ? 4 : 3; c = part == 0 ? Rgb(0.62f, 0.45f, 0.20f) : Rgb(0.40f, 0.29f, 0.14f); break;
                case LootMaker.Cinderline: if (part == 2) return null; style = part == 0 ? 5 : 6; c = Rgb(0.03f, 0.03f, 0.03f); break;
                case LootMaker.Dunehold: style = part == 1 ? 9 : 7; c = part == 0 ? Rgb(0.56f, 0.44f, 0.29f) : part == 1 ? Rgb(0.44f, 0.34f, 0.18f) : Rgb(0.42f, 0.33f, 0.22f); break;
                case LootMaker.Oddwire: style = part == 0 ? 8 : 9; c = part == 0 ? Rgb(0.72f, 0.36f, 0.20f) : part == 1 ? Rgb(0.55f, 0.40f, 0.18f) : Rgb(0.20f, 0.19f, 0.19f); break;
                default: return null;
            }
            string key = "maker " + (int)maker + " " + part + " " + step;
            Material m;
            if (Worns.TryGetValue(key, out m) && m != null) return m;
            Shader shader = Resources.Load<Shader>("Look/Shaders/LookGun");
            if (shader == null || !shader.isSupported) return null;
            m = new Material(shader) { name = "Look " + key, enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetColor("_SeamColor", rarity.linear * (step * 0.42f));
            m.SetFloat("_Style", style);
            Worns[key] = m;
            return m;
        }

        /// <summary>The crystals a gun of high rarity grows (none below Rare): small cut shards on its shoulders, clear of the sights.</summary>
        public static void Grow(GameObject gun, Mesh body, string key, int step, Material glow)
        {
            if (!LookMats.On || gun == null || body == null || glow == null || step < 2 || !body.isReadable) return;
            string name = "shards " + key + " " + step;
            Mesh mesh;
            if (!Meshes.TryGetValue(name, out mesh) || mesh == null)
            {
                Vector3[] v = body.vertices, n = body.normals;
                Bounds box = body.bounds;
                List<int> spots = new List<int>();
                for (int i = 0; i < v.Length; i++)
                {
                    float along = (v[i].z - box.min.z) / Mathf.Max(0.01f, box.size.z);
                    if (n[i].y > 0.25f && Mathf.Abs(n[i].x) > 0.25f && along > 0.22f && along < 0.68f && Mathf.Abs(v[i].x) > box.extents.x * 0.35f) spots.Add(i);
                }
                if (spots.Count == 0) return;
                List<Vector3> p = new List<Vector3>(), q = new List<Vector3>();
                List<int> t = new List<int>();
                int count = step == 2 ? 2 : step * 3 - 3;
                for (int i = 0; i < count; i++)
                {
                    int at = spots[(int)((i * 0.618034f + 0.21f) % 1f * spots.Count) % spots.Count];
                    float size = Mathf.Lerp(0.55f, 1f, (i * 0.7548777f + 0.4f) % 1f) * (0.012f + 0.0045f * step);
                    Shard(p, q, t, v[at] - n[at] * 0.002f, (n[at] + new Vector3(0f, 0.55f, -0.75f + 0.3f * (i % 3))).normalized, size * 0.24f, size, i * 1.3f);
                }
                mesh = new Mesh { name = "Look " + name };
                mesh.SetVertices(p);
                mesh.SetNormals(q);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                Meshes[name] = mesh;
            }
            GameObject go = new GameObject("Rarity crystals");
            go.layer = gun.layer;
            go.transform.SetParent(gun.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = glow;
        }

        /// <summary>One six-sided shard with a slanted tip, every face flat.</summary>
        internal static void Shard(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 root, Vector3 up, float r, float h, float turn)
        {
            Vector3 a = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(up, a), tip = root + up * h + a * r * 0.35f;
            for (int i = 0; i < 6; i++)
            {
                float u = turn + i * Mathf.PI / 3f, w = u + Mathf.PI / 3f;
                Vector3 x = (a * Mathf.Cos(u) + b * Mathf.Sin(u)) * r, y = (a * Mathf.Cos(w) + b * Mathf.Sin(w)) * r;
                Vector3 x1 = root + x * 1.12f + up * h * (0.62f + 0.07f * Mathf.Sin(u * 2f)), y1 = root + y * 1.12f + up * h * (0.62f + 0.07f * Mathf.Sin(w * 2f));
                Face(p, n, t, root + x, x1, y1, root);
                Face(p, n, t, root + x, y1, root + y, root);
                Face(p, n, t, x1, tip, y1, root);
            }
        }

        private static void Face(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 m = Vector3.Cross(b - a, c - a).normalized;
            bool turned = Vector3.Dot(m, (a + b + c) / 3f - inside) < 0f;
            int o = p.Count;
            p.Add(a); p.Add(turned ? c : b); p.Add(turned ? b : c);
            for (int i = 0; i < 3; i++) { n.Add(turned ? -m : m); t.Add(o + i); }
        }

        /// <summary>
        /// Gun furniture in place of flat plastic: pale bodies become brushed steel, browns oiled leather and wood, dark ones
        /// blued iron, and true metals old brass or steel. Null when the scanned surfaces are off.
        /// </summary>
        public static Material Gun(Color c, bool metal)
        {
            if (!LookMats.On) return null;
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            if (metal) return s > 0.25f && h < 0.2f ? Worn("brass", Color.HSVToRGB(h, s * 0.85f, v * 0.80f)) : Worn("steel", new Color(0.50f, 0.51f, 0.53f));
            if (v < 0.2f) return Worn("dark", new Color(0.12f, 0.12f, 0.135f));
            if (s > 0.3f && h > 0.02f && h < 0.15f) return Worn("leather", Color.HSVToRGB(h, Mathf.Min(0.65f, s), Mathf.Min(0.42f, v * 0.55f)));
            if (s > 0.3f) return Worn("paint", Color.HSVToRGB(h, s * 0.7f, v * 0.62f));
            return Worn("steel", Color.HSVToRGB(h, s, Mathf.Clamp(v * 0.50f, 0.16f, 0.40f)));
        }

        /// <summary>The shared library's vehicle families: car paint in any colour, chrome, rubber and seat leather. Null for others.</summary>
        public static Material ForKey(string key)
        {
            Color c;
            if (key.StartsWith("paint_", StringComparison.Ordinal))
                return ColorUtility.TryParseHtmlString("#" + key.Substring(6), out c) ? Worn("paint", Lacquer(c)) : null;
            switch (key)
            {
                case "chrome": return Worn("chrome", Usual("chrome"));
                case "rubber": return Worn("rubber", Usual("rubber"));
                case "carinterior": return Worn("leather", Usual("leather"));
                default: return null;
            }
        }
    }
}
