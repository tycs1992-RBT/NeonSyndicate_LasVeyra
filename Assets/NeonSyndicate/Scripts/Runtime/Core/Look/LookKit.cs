using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>One building part, rock, crystal or plant made in Blender, with its levels of detail.</summary>
    public sealed class LookPart
    {
        public string Name;
        public Mesh[] Levels;
        /// <summary>The surface slot of each submesh, per level: stone, slate, wood, iron, crystal, glow, leaf, rock, bark.</summary>
        public string[][] Slots;
        /// <summary>The bounds of the finest level, in the part's own space.</summary>
        public Bounds Bounds;
    }

    /// <summary>
    /// The Blender kit of the Look Revamp (Resources/Look/Kit, made by tools/look/blender): loads a part by name and gives
    /// each of its surfaces a scanned material in the style of the place it stands in. A missing part returns null, so the
    /// older look stays where it is.
    /// </summary>
    public static class LookKit
    {
        private static readonly Dictionary<string, LookPart> Parts = new Dictionary<string, LookPart>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        public static void ResetStatics()
        {
            Parts.Clear();
            Materials.Clear();
            Pictures.Clear();
        }

        /// <summary>True when the kit can be drawn at all (Medium and up on URP).</summary>
        public static bool On { get { return LookMats.On && SystemInfo.supportsInstancing; } }

        public static bool Has(string name) { return On && Get(name) != null; }

        /// <summary>The part, or null when it is missing or broken (reported once).</summary>
        public static LookPart Get(string name)
        {
            LookPart part;
            if (Parts.TryGetValue(name, out part)) return part;
            TextAsset asset = Resources.Load<TextAsset>("Look/Kit/" + name);
            if (asset == null) Log.Warn("Look part missing: " + name);
            else
            {
                try { part = Read(name, asset.bytes); }
                catch (Exception e) { Log.Exception("Look part " + name, e); part = null; }
                Resources.UnloadAsset(asset);
            }
            Parts[name] = part;
            return part;
        }

        /// <summary>
        /// The LKM1 file: levels, each with its vertex count, named index ranges, packed vertices (position, normal, colour,
        /// uv: 24 bytes) and 32 bit indices. Vertex colour is baked shade, edge wear, a number per stone and wind weight.
        /// </summary>
        private static LookPart Read(string name, byte[] data)
        {
            if (data.Length < 16 || data[0] != 'L' || data[1] != 'K' || data[2] != 'M' || data[3] != '1') throw new FormatException("not a kit file");
            int at = 4, levels = BitConverter.ToInt32(data, at);
            at += 4;
            LookPart part = new LookPart { Name = name, Levels = new Mesh[levels], Slots = new string[levels][] };
            VertexAttributeDescriptor[] layout =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2)
            };
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds;
            for (int l = 0; l < levels; l++)
            {
                int vertices = BitConverter.ToInt32(data, at), slots = BitConverter.ToInt32(data, at + 4), total = 0;
                at += 8;
                List<string> names = new List<string>();
                List<SubMeshDescriptor> subs = new List<SubMeshDescriptor>();
                for (int s = 0; s < slots; s++)
                {
                    int length = BitConverter.ToInt32(data, at);
                    string slot = Encoding.ASCII.GetString(data, at + 4, length);
                    at += 4 + length;
                    int first = BitConverter.ToInt32(data, at), count = BitConverter.ToInt32(data, at + 4);
                    at += 8;
                    total += count;
                    if (count == 0) continue;
                    names.Add(slot);
                    subs.Add(new SubMeshDescriptor(first, count));
                }
                Mesh mesh = new Mesh { name = "Look " + name + " " + l };
                mesh.SetVertexBufferParams(vertices, layout);
                mesh.SetVertexBufferData(data, at, 0, vertices * 24, 0, quiet);
                Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
                for (int v = 0; v < vertices; v++)
                {
                    Vector3 p = new Vector3(BitConverter.ToSingle(data, at + v * 24), BitConverter.ToSingle(data, at + v * 24 + 4), BitConverter.ToSingle(data, at + v * 24 + 8));
                    lo = Vector3.Min(lo, p);
                    hi = Vector3.Max(hi, p);
                }
                at += vertices * 24;
                mesh.SetIndexBufferParams(total, IndexFormat.UInt32);
                mesh.SetIndexBufferData(data, at, 0, total * 4, quiet);
                at += total * 4;
                Bounds bounds = new Bounds((lo + hi) * 0.5f, hi - lo);
                mesh.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++)
                {
                    SubMeshDescriptor d = subs[s];
                    d.bounds = bounds;
                    d.vertexCount = vertices;
                    mesh.SetSubMesh(s, d, quiet);
                }
                mesh.bounds = bounds;
                if (l == 0) part.Bounds = bounds;
                part.Levels[l] = mesh;
                part.Slots[l] = names.ToArray();
            }
            return part;
        }

        // ------------------------------------------------------------------ materials

        /// <summary>The material of a slot of a part in a style, for example stone in pale, rock in red, crystal in teal.</summary>
        public static Material Surface(string part, string slot, string style)
        {
            if (slot == "crystal" && part.StartsWith("crown_", StringComparison.Ordinal))
            {
                Material crown = LookFarLights.CrownSkin(style);
                if (crown != null) return crown;
            }
            if (slot == "crystal" && part.StartsWith("vein", StringComparison.Ordinal))
            {
                Material vein = LookFarLights.VeinSkin(style);
                if (vein != null) return vein;
            }
            string key = slot == "leaf" ? "leaf/" + Plant(part) : slot == "bark" ? "bark/" + (part.StartsWith("palm", StringComparison.Ordinal) ? "palm" : part.StartsWith("dead", StringComparison.Ordinal) || part.StartsWith(CourtRules.Desert, StringComparison.Ordinal) ? "dead" : "tree") : slot + "/" + style;
            Material m;
            if (Materials.TryGetValue(key, out m) && m != null) return m;
            m = slot == "leaf" ? LeafOf(Plant(part)) : Solid(slot, key.Substring(key.IndexOf('/') + 1));
            if (m == null) m = LookMats.Make("Look kit " + key, StoneRow("grey"));
            if (m != null)
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                m.enableInstancing = true;
            }
            Materials[key] = m;
            return m;
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        private static LookRow StoneRow(string style)
        {
            LookRow r = new LookRow { Map = "StoneTrim", Tile = 1.7f, Desat = 0.68f, Tint = C(0.93f, 0.93f, 0.94f), Bump = 1.25f, Smooth = 0.7f, Grime = 0.75f, Moss = 0.85f, Macro = 1.1f, Map2 = "RockDry", Tile2 = 1.9f, Tint2 = C(0.72f, 0.72f, 0.72f), BlendSize = 5f, BlendBias = -0.12f };
            switch (style)
            {
                case "pale": r.Desat = 0.35f; r.Tint = C(0.98f, 0.96f, 0.94f); r.Tint2 = C(0.86f, 0.84f, 0.80f); r.Moss = 0.6f; break;
                case "dark": r.Desat = 0.75f; r.Tint = C(0.60f, 0.62f, 0.67f); r.Tint2 = C(0.50f, 0.52f, 0.56f); break;
                case "rose": r.Desat = 0.35f; r.Tint = C(0.86f, 0.74f, 0.70f); r.Tint2 = C(0.72f, 0.64f, 0.60f); r.Moss = 0.7f; break;
                case "room": r.Moss = 0f; r.Dust = 0f; r.Snow = 0f; r.Wet = 0f; r.Grime = 0.45f; break;
            }
            return r;
        }

        private static LookRow RockRow(string style)
        {
            LookRow r = new LookRow { Map = "RockCliff", Tile = 3.6f, Desat = 0.55f, Tint = C(0.98f, 0.98f, 1.0f), Bump = 1.4f, Smooth = 0.6f, Grime = 0.25f, Moss = 0.95f, Dust = 0.7f, Map2 = "RockMossy", Tile2 = 2.6f, Tint2 = C(1.05f, 1.05f, 1.0f), BlendSize = 6f, BlendBias = -0.05f };
            r.Strata = style == "cut" ? 0f : 1f;
                r.Vary = r.Strata > 0f;
                switch (style)
            {
                case "red": r.Desat = 0.05f; r.Tint = C(1.05f, 0.80f, 0.66f); r.Moss = 0.1f; r.Dust = 1f; r.Map2 = "RockDry"; r.Tint2 = C(0.86f, 0.62f, 0.50f); r.BlendBias = -0.16f; r.Tile = 4.6f; break;
                case "pale": r.Desat = 0.4f; r.Tint = C(1.25f, 1.15f, 1.05f); r.Moss = 0.25f; r.Dust = 0.9f; r.Map2 = "RockDry"; r.Tint2 = C(0.95f, 0.88f, 0.80f); break;
                case "dark": r.Desat = 0.85f; r.Tint = C(0.62f, 0.64f, 0.68f); r.Moss = 0.7f; r.Smooth = 0.9f; r.Tint2 = C(0.66f, 0.68f, 0.68f); break;
                case "frost": r.Desat = 0.8f; r.Tint = C(0.80f, 0.84f, 0.92f); r.Moss = 0.2f; r.Snow = 1.25f; r.Map2 = null; break;
                case "peak": r.Desat = 0.7f; r.Tint = C(0.86f, 0.88f, 0.94f); r.Moss = 0.3f; r.Map2 = null; break;
                // The broken dark rock that crystals grow from.
                case "ember": case "storm": case "void": case "glass": case "teal": case "violet": case "veil": case "quartz": case "ice":
                    r.Desat = 0.80f; r.Tint = style == "glass" || style == "ice" ? C(0.66f, 0.70f, 0.76f) : C(0.60f, 0.57f, 0.55f); r.Tint2 = C(0.56f, 0.55f, 0.55f); r.Tile = 1.9f; r.Tile2 = 1.7f; r.Moss = 0.35f; r.Dust = 0.45f; r.Strata = 0f; r.Vary = false; break;
                case "cut": r.Map = "RockDry"; r.Map2 = null; r.Desat = 0.4f; r.Tint = C(0.86f, 0.85f, 0.82f); break;
            }
            return r;
        }

        private static Material Solid(string slot, string style)
        {
            Material m;
            // Name plates and street life ("plate_ember", "street_storm"): LookPlate knows their slots.
            if (style.StartsWith(LookPlateRules.Style, StringComparison.Ordinal) || style.StartsWith(LookPavementRules.Style, StringComparison.Ordinal))
            {
                m = LookPlate.Surface(slot, style);
                if (m != null) return m;
            }
            // The viaduct of the Strip ("via_storm"): the stone of the towers beside it and crystal of the family.
            if (style.StartsWith(ViaductRules.Style, StringComparison.Ordinal))
                return slot == "crystal" ? Surface("strip_lamp", "crystal", style.Substring(ViaductRules.Style.Length)) : Surface("sign_mid", slot, "rose");
            // The ruined hall of the Crystal Manor ("manor_glass"): pale stone and crystal of the family.
            if (style.StartsWith(ManorRules.Style, StringComparison.Ordinal))
                return slot == "crystal" ? Surface("strip_lamp", "crystal", style.Substring(ManorRules.Style.Length)) : Surface("sign_mid", slot, "pale");
            // The carved things of the squares ("court_rose"): the building stone of the place and crystal of the family that goes with it.
            if (style.StartsWith(CourtRules.Style, StringComparison.Ordinal))
            {
                string stone = style.Substring(CourtRules.Style.Length);
                if (slot == "crystal") return Surface("strip_lamp", "crystal", CourtRules.Family(stone));
                if (slot == "stone") return Surface("sign_mid", "stone", stone);
            }
            // The cacti ("cactus_ember"): desert stones at the foot, blossoms of the family.
            if (style.StartsWith(CourtRules.Desert, StringComparison.Ordinal))
            {
                if (slot == "crystal") return Surface("strip_lamp", "crystal", style.Substring(CourtRules.Desert.Length));
                if (slot == "stone") return Surface("rock_1", "rock", "pale");
            }
            // Fable F4 name boards ("carve_ember"): the oak is carved pale stone, the iron is brass, the lamps are grown crystal of the family.
            if (style.StartsWith(LookSign.CarveStyle, StringComparison.Ordinal))
            {
                if (slot == "wood") return Surface("sign_mid", "stone", "pale");
                if (slot == "iron") return Surface("sign_mid", "gild", "pale");
                if (slot == "lamp") return LookMats.FamilyCrystal(style.Substring(LookSign.CarveStyle.Length));
            }
            switch (slot)
            {
                case "stone": return LookMats.Make("Look kit stone " + style, StoneRow(style));
                case "slate": return LookMats.Make("Look kit slate " + style, new LookRow { Map = "RockDry", Tile = 1.1f, Desat = 0.8f, Tint = style == "pale" ? C(0.56f, 0.43f, 0.37f) : C(0.44f, 0.47f, 0.53f), Bump = 0.9f, Smooth = 1f, SmoothAdd = 0.05f, Grime = 0.6f, Moss = 0.32f, Wet = 1f });
                case "wood": return LookMats.Make("Look kit wood", new LookRow { Map = "WoodPlanks", Tile = 1.4f, Tint = C(0.80f, 0.74f, 0.68f), Smooth = 0.75f, Grime = 0.5f, Moss = 0.25f });
                case "iron": return LookMats.Make("Look kit iron", new LookRow { Map = "MetalPlate2", Tile = 1.1f, Desat = 1f, Tint = C(0.80f, 0.80f, 0.82f), Metal = 0.8f, Smooth = 0.9f, SmoothAdd = 0.04f, Grime = 0.5f, Moss = 0.05f, Snow = 0.4f });
                case "rock":
                    if (LookMounts.IsSkin(style)) return LookMounts.Skin(style);
                    m = LookMats.Make("Look kit rock " + style, RockRow(style));
                    if (m != null && style == "peak") m.SetFloat("_SnowLine", 62f);
                    return m;
                case "crystal": return LookMats.NightFamily(LookMats.FamilyCrystal(style), style);
                case "gild": return LookMats.Make("Look kit gild", new LookRow { Map = "MetalPlate2", Tile = 0.7f, Desat = 1f, Tint = C(0.86f, 0.60f, 0.26f), Metal = 0.85f, Smooth = 0.9f, SmoothAdd = 0.05f, Grime = 0.6f });
                case "lamp": return LookMats.GearGlow(LookSign.Lamp(style), 1.9f);
                case "bark":
                    if (style == "palm") return LookMats.Make("Look kit palm trunk", new LookRow { Map = "BarkPalm", Tile = 1.2f, Tint = C(0.80f, 0.76f, 0.70f), Bump = 1.4f, Smooth = 0.4f, Grime = 0.2f, Moss = 0.35f });
                    if (style == "dead") return LookMats.Make("Look kit dead wood", new LookRow { Map = "Bark", Tile = 1.0f, Desat = 0.45f, Tint = C(0.98f, 0.90f, 0.82f), Bump = 1.2f, Smooth = 0.3f, Grime = 0.2f, Moss = 0.7f });
                    return LookMats.Make("Look kit bark", new LookRow { Map = "Bark", Tile = 0.9f, Tint = C(0.90f, 0.87f, 0.84f), Bump = 1.6f, Smooth = 0.4f, Grime = 0.2f, Moss = 1.0f });
                case "soil": return LookMats.Make("Look kit soil", new LookRow { Map = "Soil", Tile = 0.9f, Desat = 0.2f, Tint = C(0.70f, 0.64f, 0.60f), Bump = 1.5f, Smooth = 0.4f, Grime = 0.2f, Moss = 0.9f });
                case "skin":
                    // Cactus: a tight waxy skin, paler along the ribs where it is worn (the shader takes that from the corners).
                    LookRow skin = new LookRow { Map = "Leather", Tile = 0.55f, Desat = 0.55f, Bump = 0.7f, Smooth = 0.9f, SmoothAdd = 0.04f, Grime = 0.40f, Moss = 0f, Dust = 0.75f, Macro = 1.6f, Snow = 0.5f };
                    return LookMats.Make("Look kit cactus skin", skin, LookMats.TintTo(skin, C(0.29f, 0.335f, 0.235f)));
                case "spine":
                    LookRow thorn = new LookRow { Map = "Plaster", Tile = 0.4f, Bump = 0.2f, Smooth = 0.8f, Grime = 0f, Moss = 0f, Dust = 0f };
                    return LookMats.Make("Look kit cactus spine", thorn, LookMats.TintTo(thorn, C(0.72f, 0.62f, 0.44f)));
                case "glow":
                    // Leaded glass: dark and glossy by day, lamplight behind it after dusk.
                    m = LookMats.Make("Look kit window glass", new LookRow { Map = "MarbleFloor", Tile = 2.3f, Desat = 1f, Tint = C(0.13f, 0.16f, 0.17f), Bump = 0.5f, Smooth = 1.1f, SmoothAdd = 0.22f, Grime = 0.35f, Moss = 0f, Dust = 0.2f, Snow = 0f, Wet = 0.3f });
                    if (m != null) { m.SetColor("_EmissionColor", new Color(1.9f, 1.02f, 0.40f)); m.SetFloat("_Night", 1f); }
                    return m;
                default: return null;
            }
        }

        // ------------------------------------------------------------------ leaves

        private static string Plant(string part)
        {
            if (part.StartsWith("fern", StringComparison.Ordinal)) return "Fern";
            if (part.StartsWith("weed", StringComparison.Ordinal)) return "Weed";
            if (part.StartsWith("celandine", StringComparison.Ordinal)) return "Celandine";
            if (part.StartsWith("nettle", StringComparison.Ordinal)) return "Nettle";
            if (part.StartsWith("periwinkle", StringComparison.Ordinal)) return "Periwinkle";
            if (part.StartsWith("shrub_1", StringComparison.Ordinal)) return "ShrubA";
            if (part.StartsWith("shrub_2", StringComparison.Ordinal)) return "ShrubB";
            if (part.StartsWith("grass", StringComparison.Ordinal)) return "grass";
            if (part.StartsWith("meadow", StringComparison.Ordinal)) return "meadow";
            if (part.StartsWith("tuft", StringComparison.Ordinal)) return "tuft";
            if (part.StartsWith("reeds", StringComparison.Ordinal)) return "reeds";
            if (part.StartsWith("palm", StringComparison.Ordinal)) return "palm";
            if (part.StartsWith("pine", StringComparison.Ordinal)) return "pine";
            if (part.StartsWith("ivy", StringComparison.Ordinal)) return "ivy";
            return "tree";
        }

        private static Texture2D Picture(string name)
        {
            Texture2D t;
            if (Pictures.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Look/Plants/" + name);
            if (t == null) Log.Warn("Look leaf picture missing: " + name);
            Pictures[name] = t;
            return t;
        }

        /// <summary>False when the leaf pictures are not installed, so trees keep their older shape instead of turning into cards.</summary>
        public static bool HasLeaves { get { return Picture("Sprays_A") != null; } }

        private static Material LeafOf(string plant)
        {
            Material m;
            switch (plant)
            {
                case "grass": m = LookMats.Leaf("Look lawn", C(0.22f, 0.36f, 0.115f), C(0.46f, 0.74f, 0.18f), 0.22f); Dry(m, C(0.50f, 0.46f, 0.24f), 0.20f, 0.50f); return m;
                case "meadow": m = LookMats.Leaf("Look meadow", C(0.33f, 0.40f, 0.15f), C(0.66f, 0.78f, 0.24f), 0.2f); Dry(m, C(0.60f, 0.52f, 0.29f), 0.45f, 0.8f); return m;
                case "tuft": m = LookMats.Leaf("Look dry tuft", C(0.50f, 0.46f, 0.25f), C(0.75f, 0.65f, 0.30f), 0.2f); Dry(m, C(0.66f, 0.55f, 0.33f), 0.65f, 0.8f); return m;
                case "reeds": m = LookMats.Leaf("Look reeds", C(0.34f, 0.40f, 0.18f), C(0.62f, 0.70f, 0.26f), 0.25f); Dry(m, C(0.58f, 0.48f, 0.27f), 0.45f, 0.8f); return m;
                case "palm": m = LookMats.Leaf("Look palm frond", C(0.27f, 0.36f, 0.14f), C(0.60f, 0.72f, 0.24f), 0.35f); Dry(m, C(0.50f, 0.44f, 0.22f), 0.15f, 0.5f); return m;
                case "tree": return Cut("Look tree sprays", "Sprays", C(0.74f, 0.86f, 0.62f), C(0.56f, 0.78f, 0.22f), 0.3f, 0.7f);
                case "pine": return Cut("Look pine sprays", "Sprays", C(0.92f, 0.98f, 0.92f), C(0.30f, 0.44f, 0.20f), 0.2f, 0.25f);
                case "ivy": return Cut("Look ivy", "Sprays", C(0.66f, 0.74f, 0.80f), C(0.42f, 0.62f, 0.22f), 0.38f, 0.35f);
                default: return Cut("Look plant " + plant, plant, C(0.92f, 0.96f, 0.88f), C(0.52f, 0.70f, 0.24f), 0.28f, 0.4f);
            }
        }

        private static Material Cut(string name, string picture, Color tint, Color through, float smooth, float wind)
        {
            Texture2D c = Picture(picture + "_A");
            Material m = LookMats.Leaf(name, tint, through, smooth, c, Picture(picture + "_N"));
            if (m != null) m.SetFloat("_Wind", wind);
            return m;
        }

        private static void Dry(Material m, Color dry, float share, float wind)
        {
            if (m == null) return;
            m.SetColor("_DryColor", dry);
            m.SetFloat("_Dry", share);
            m.SetFloat("_Wind", wind);
        }
    }
}
