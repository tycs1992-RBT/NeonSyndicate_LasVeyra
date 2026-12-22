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
                case "chrome": return Rgb(0.74f, 0.75f, 0.77f);
                case "leather": return Rgb(0.27f, 0.165f, 0.105f);
                case "dark": return Rgb(0.105f, 0.105f, 0.112f);
                case "rubber": return Rgb(0.085f, 0.085f, 0.09f);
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
                case "chrome": r.Bump = 0.06f; r.Metal = 1f; r.Smooth = 0.35f; r.SmoothAdd = 0.60f; break;
                case "paint": r.Map = "MetalPainted"; r.Tile = 1.3f; r.Bump = 0.07f; r.Metal = 0.18f; r.Smooth = 0.22f; r.SmoothAdd = 0.64f; break;
                case "leather": r.Map = "Leather"; r.Desat = 0.6f; r.Tile = 0.45f; r.Bump = 0.9f; r.Smooth = 0.8f; break;
                case "rubber": r.Map = "Leather"; r.Tile = 0.3f; r.Bump = 0.5f; r.Smooth = 0.45f; break;
                case "dark": r.Bump = 0.35f; r.Metal = 0.55f; r.Smooth = 0.8f; break;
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
