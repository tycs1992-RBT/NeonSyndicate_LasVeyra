using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One row of the look table: which scanned surface a material family uses and how the world wears it down.
    /// </summary>
    public sealed class LookRow
    {
        public string Map = "StoneAshlar", Map2;
        public Color Tint = Color.white, Tint2 = Color.white;
        public float Tile = 2f, Tile2 = 2f, Bump = 1f, Desat, Smooth = 0.8f, SmoothAdd, Metal;
        public float Macro = 1f, Grime = 0.5f, Moss = 0.5f, Dust = 1f, Snow = 1f, Wet = 0.7f, Puddle; public float Strata;
        /// <summary>Wind ripples (0 to 1) and the share of the ground that dried to cracked plates (1.4 is all of it), on bare flat ground.</summary>
        public float Ripple, Cracked;
        public float BlendSize = 18f, BlendBias, BlendGreen;
        public bool MetalMap, Vary, Uv;
        public Vector2 UvScale = Vector2.one;
    }

    /// <summary>
    /// The Look Revamp material library. Every shared material family of the game (Mats and the art banks) asks here first:
    /// from Medium up on the Universal Render Pipeline it gets a scanned stone, brick, metal, road or earth surface on the
    /// NeonSyndicate/Look Surface shader, projected in metres, so all streets change together and no geometry is touched.
    /// </summary>
    public static partial class LookMats
    {
        public const string SurfaceShaderName = "NeonSyndicate/Look Surface";
        private static Shader _surface;
        private static bool _tried;
        private static Dictionary<string, LookRow> _rows;
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        public static void ResetStatics()
        {
            _surface = null;
            _goods = null;
            ResetGlow();
            ResetFight();
            _tried = false;
            _rows = null;
            Textures.Clear();
            LookWorld.ResetStatics();
            ResetPartStatics();
            ResetSigns();
            LookKit.ResetStatics();
            LookField.ResetStatics();
            LookSolid.ResetStatics();
            LookHorizon.ResetStatics();
            LookWardrobe.ResetStatics();
            LookFaces.ResetStatics();
            LookGear.ResetStatics();
            LookPower.ResetStatics();
            LookFlesh.ResetStatics();
            LookRift.ResetStatics();
            BreachLook.ResetStatics();
        }

        /// <summary>True when the scanned surfaces are in use (Medium and up on URP, with the shader available).</summary>
        public static bool On
        {
            get
            {
                if (!RenderPath.IsURP || !Mats.PbrEnabled) return false;
                if (!_tried)
                {
                    _tried = true;
                    _surface = LoadShader("LookSurface", SurfaceShaderName);
                }
                return _surface != null;
            }
        }

        internal static Shader LoadShader(string file, string name)
        {
            Shader s = Resources.Load<Shader>("Look/Shaders/" + file);
            if (s == null) s = Shader.Find(name);
            if (s == null || !s.isSupported)
            {
                Log.Warn("Look shader " + name + " is missing or not supported.");
                return null;
            }
            return s;
        }

        /// <summary>A scanned map by surface name and kind (C colour, N normal, M mask), or null.</summary>
        public static Texture2D Map(string surface, string kind)
        {
            string key = surface + "_" + kind;
            Texture2D t;
            if (Textures.TryGetValue(key, out t) && t != null) return t;
            t = Resources.Load<Texture2D>("Look/Surfaces/" + key);
            if (t == null) Log.Warn("Look surface missing: " + key);
            Textures[key] = t;
            return t;
        }

        /// <summary>The look material for a family key of the shared library, or null when that family keeps its own material.</summary>
        public static Material For(string key)
        {
            if (!On) return null;
            LookRow row;
            if (_rows == null) _rows = BuildRows();
            if (_rows.TryGetValue(key, out row)) return Make("Look " + key, row);
            Material gear = LookGear.ForKey(key);
            return gear != null ? gear : Special(key);
        }

        /// <summary>The row of a key, for the art banks that tint or adjust it (null when unknown).</summary>
        public static LookRow Row(string key)
        {
            if (_rows == null) _rows = BuildRows();
            LookRow row;
            return _rows.TryGetValue(key, out row) ? row : null;
        }

        /// <summary>Older code asks each material for a colour, a normal and a packed map and refuses its art without them.</summary>
        internal static Material Whole(Material m)
        {
            Fill(m, "_BaseMap", Texture2D.whiteTexture);
            Fill(m, "_BumpMap", Texture2D.normalTexture);
            Fill(m, "_MetallicGlossMap", m.HasProperty("_MaskMap") && m.GetTexture("_MaskMap") != null ? m.GetTexture("_MaskMap") : Texture2D.whiteTexture);
            return m;
        }

        private static void Fill(Material m, string map, Texture with)
        {
            if (m.HasProperty(map) && m.GetTexture(map) == null) m.SetTexture(map, with);
        }

        /// <summary>Builds a material from a row. tint multiplies the row's own tint.</summary>
        public static Material Make(string name, LookRow r, Color? tint = null)
        {
            if (!On || r == null) return null;
            LookWorld.Ensure();
            Material m = new Material(_surface);
            m.name = name;
            m.SetTexture("_BaseMap", Map(r.Map, "C"));
            m.SetTexture("_BumpMap", Map(r.Map, "N"));
            m.SetTexture("_MaskMap", Map(r.Map, "M"));
            Color c = tint.HasValue ? r.Tint * tint.Value : r.Tint;
            c.a = 1f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Tile", r.Tile);
            m.SetFloat("_BumpScale", r.Bump);
            // Weathered stone is grey first and warm second.
            m.SetFloat("_Desat", r.Map.StartsWith("Stone", StringComparison.Ordinal) ? Mathf.Lerp(r.Desat, 1f, 0.42f) : r.Desat);
            m.SetFloat("_Smoothness", r.Smooth);
            m.SetFloat("_SmoothAdd", r.SmoothAdd);
            m.SetFloat("_Metallic", r.Metal);
            m.SetFloat("_MetalMap", r.MetalMap ? 1f : 0f);
            m.SetFloat("_Macro", r.Macro);
            m.SetFloat("_Grime", r.Grime);
            m.SetFloat("_Moss", r.Moss);
            m.SetFloat("_Dust", r.Dust);
            m.SetFloat("_Snow", r.Snow);
            m.SetFloat("_Wet", r.Wet);
            m.SetFloat("_Puddle", r.Puddle); m.SetFloat("_Strata", r.Strata);
            m.SetFloat("_Ripple", r.Ripple);
            m.SetFloat("_Cracked", r.Cracked);
            if (r.Uv)
            {
                m.SetFloat("_UseUv", 1f);
                m.SetVector("_UvScale", new Vector4(r.UvScale.x, r.UvScale.y, 0f, 0f));
            }
            if (r.Vary)
            {
                m.SetFloat("_Vary", 1f);
            }
            if (!string.IsNullOrEmpty(r.Map2))
            {
                m.SetTexture("_BaseMap2", Map(r.Map2, "C"));
                m.SetTexture("_BumpMap2", Map(r.Map2, "N"));
                m.SetTexture("_MaskMap2", Map(r.Map2, "M"));
                m.SetColor("_BaseColor2", r.Tint2);
                m.SetFloat("_Tile2", r.Tile2);
                m.SetFloat("_BlendSize", r.BlendSize);
                m.SetFloat("_BlendBias", r.BlendBias);
                m.SetFloat("_BlendGreen", r.BlendGreen);
                m.SetFloat("_Blend", 1f);
            }
            m.enableInstancing = true;
            return Whole(m);
        }

        private static Color G(float v) { return new Color(v, v, v); }
        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The look table: family key of Mats (and the art banks' own keys) to scanned surface.</summary>
        private static Dictionary<string, LookRow> BuildRows()
        {
            Dictionary<string, LookRow> t = new Dictionary<string, LookRow>(StringComparer.Ordinal);
            // Roads and pavements.
            // F4: no asphalt is left. Yards, pads and the roads the stone road shader does not take are worn setts (roads themselves: LookRoadStone).
            t["asphalt"] = new LookRow { Map = "Cobbles", Tile = 2.6f, Tint = C(1.06f, 1.02f, 0.95f), Smooth = 0.7f, Bump = 1.2f, Vary = true, Grime = 0.3f, Moss = 0.3f, Wet = 1f, Puddle = 0.8f, Macro = 0.9f };
            t["highway"] = new LookRow { Map = "Cobbles", Tile = 3.4f, Tint = C(1.12f, 1.07f, 0.98f), Smooth = 0.7f, Bump = 1.1f, Vary = true, Grime = 0.25f, Moss = 0.15f, Wet = 1f, Puddle = 0.7f, Macro = 0.8f };
            t["lanewhite"] = new LookRow { Map = "MetalPlate2", Tile = 1.4f, Desat = 1f, Tint = C(2.5f, 1.85f, 0.95f), Metal = 0.9f, Smooth = 0.95f, SmoothAdd = 0.06f, Grime = 0.45f, Moss = 0.05f, Wet = 1f, Puddle = 0.3f }; // F4: every line left on the ground (bays, courts, runway) is a worn brass strip
            t["laneyellow_paint"] = new LookRow { Map = "Asphalt", Tile = 2.6f, Desat = 1f, Tint = C(2.1f, 1.45f, 0.3f), Smooth = 0.8f, Grime = 0.55f, Moss = 0f, Wet = 1f, Puddle = 0.5f };
            t["sidewalk"] = new LookRow { Map = "PavingLarge", Tile = 3.4f, Tint = C(0.80f, 0.80f, 0.82f), Smooth = 0.85f, Bump = 1.2f, Grime = 0.22f, Moss = 0.45f, Wet = 1f, Puddle = 0.75f };
            t["curb"] = new LookRow { Map = "StoneTrim", Tile = 1.6f, Desat = 0.55f, Tint = C(0.80f, 0.80f, 0.84f), Grime = 0.7f, Moss = 0.6f, Wet = 1f };
            // Walls and roofs.
            t["concrete"] = new LookRow { Map = "ConcreteWorn", Tile = 3.2f, Tint = C(1.42f, 1.42f, 1.42f), Smooth = 0.6f, Grime = 0.75f, Moss = 0.35f };
            t["trim"] = new LookRow { Map = "StoneTrim", Tile = 1.8f, Desat = 0.6f, Tint = C(0.60f, 0.60f, 0.65f), Grime = 0.7f, Moss = 0.4f };
            t["roof"] = new LookRow { Map = "RoofGravel", Tile = 3f, Tint = C(0.95f, 0.95f, 0.95f), Vary = true, Grime = 0.6f, Moss = 0.7f, Wet = 1f, Puddle = 0.6f };
            t["rooftile"] = new LookRow { Map = "RoofSlate", Tile = 3.2f, Tint = C(0.86f, 0.88f, 0.95f), Smooth = 1f, Bump = 1.3f, Grime = 0.6f, Moss = 0.9f, Wet = 1f };
            // Ground.
            t["grass"] = new LookRow { Map = "Grass", Tile = 2.2f, Tint = C(0.52f, 0.70f, 0.36f), Smooth = 0.4f, Vary = true, Grime = 0.1f, Moss = 0.35f, Wet = 0.6f, Map2 = "ForestFloor", Tile2 = 3.1f, Tint2 = C(0.72f, 0.68f, 0.60f), BlendSize = 9f, BlendBias = -0.16f };
            t["dirt"] = new LookRow { Map = "Dirt", Tile = 2.2f, Tint = C(0.95f, 0.92f, 0.88f), Smooth = 0.45f, Vary = true, Grime = 0.2f, Moss = 0.25f, Wet = 1f, Puddle = 0.6f, Map2 = "ForestFloor", Tile2 = 3.1f, BlendSize = 12f, BlendBias = -0.05f };
            t["sand"] = new LookRow { Map = "SandGravel", Tile = 2.6f, Tint = C(0.86f, 0.88f, 0.86f), Desat = 0.25f, Smooth = 0.4f, Vary = true, Bump = 1.2f, Grime = 0.05f, Moss = 0.55f, Dust = 0.2f, Wet = 0.9f, Puddle = 0.45f, Map2 = "Grass", Tile2 = 2.4f, Tint2 = C(0.54f, 0.72f, 0.38f), BlendSize = 14f, BlendBias = 0f, BlendGreen = 1f, Ripple = 0.7f, Cracked = 0.16f };
            t["rock"] = new LookRow { Map = "RockCliff", Tile = 4.2f, Vary = true, Strata = 1f, Desat = 0.45f, Tint = C(0.98f, 0.98f, 1.02f), Bump = 1.5f, Smooth = 0.6f, Grime = 0.25f, Moss = 0.9f, Dust = 0.8f };
            // Metal, wood and small things.
            t["metal"] = new LookRow { Map = "MetalPlate2", Tile = 2.2f, Desat = 1f, Tint = G(1.75f), Metal = 0.75f, Smooth = 0.9f, SmoothAdd = 0.05f, Grime = 0.5f, Moss = 0.05f };
            t["darkmetal"] = new LookRow { Map = "MetalPlate2", Tile = 1.8f, Desat = 1f, Tint = G(0.62f), Metal = 0.7f, Smooth = 0.9f, SmoothAdd = 0.05f, Grime = 0.45f, Moss = 0.05f };
            t["corrugated"] = new LookRow { Map = "MetalCorrugated", Tile = 2.7f, Tint = G(1.25f), Metal = 0.65f, Smooth = 0.9f, Bump = 1.4f, Grime = 0.7f, Moss = 0.1f };
            t["fence"] = new LookRow { Map = "MetalPlate2", Tile = 1.2f, Desat = 1f, Tint = G(1.8f), Metal = 0.8f, Smooth = 0.9f, Grime = 0.4f, Moss = 0f, Snow = 0f };
            t["wood"] = new LookRow { Map = "WoodPlanks", Tile = 1.8f, Tint = C(0.92f, 0.88f, 0.82f), Smooth = 0.75f, Grime = 0.4f, Moss = 0.35f };
            t["palmtrunk"] = new LookRow { Map = "Bark", Tile = 1.4f, Tint = C(0.86f, 0.84f, 0.80f), Bump = 1.5f, Smooth = 0.4f, Grime = 0.2f, Moss = 0.8f };
            AddBankRows(t);
            return t;
        }
    }
}
