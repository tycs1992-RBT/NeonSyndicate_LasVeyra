using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Fable F4 wayside: draws the small street things as things of the crystal kingdom, from the kit parts "way_*"
    /// (tools/look/blender/kit_wayside.py). Nothing here is solid and nothing here is a light: the callers keep their
    /// colliders, their breaking and their prompts. One renderer per thing and distance, materials shared by slot, so a
    /// street full of them is drawn in a handful of instanced batches. When the look is off or a part is missing the
    /// callers draw what they always drew.
    /// </summary>
    public static partial class LookWayside
    {
        /// <summary>The owner's switch for this pass (the old shapes come back when it is off before the world is built).</summary>
        public static bool Enabled = true;

        private static readonly Dictionary<string, Material> Surfaces = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Material[]> Sets = new Dictionary<string, Material[]>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static GameObject _row;

        /// <summary>True when the wayside things are drawn the new way.</summary>
        public static bool On { get { return Enabled && LookKit.On; } }

        /// <summary>Called through the reset hub, so Enter Play Mode without domain reload starts clean.</summary>
        public static void ResetStatics()
        {
            Enabled = true;
            Surfaces.Clear();
            Sets.Clear();
            Missing.Clear();
            _row = null;
        }

        /// <summary>
        /// The body of a breakable street thing under its root (the root keeps its collider, trigger and BreakableProp).
        /// False when the caller has to draw the old shapes.
        /// </summary>
        public static bool Body(Transform root, PropSpot spot)
        {
            if (!On || root == null) return false;
            string kind = LookWaysideRules.Kind(spot.Kind);
            if (kind == null) return false;
            return Stand(root, LookWaysideRules.Part(kind, spot.Variant), LookWaysideRules.Tone(spot.Variant), spot.Pos, Layers.Debris) != null;
        }

        /// <summary>One thing under a parent: the full shape close by, the thin one further away, gone when it is a speck.</summary>
        private static Transform Stand(Transform parent, string part, int tone, Vector3 world, int layer)
        {
            LookPart kit = LookKit.Get(part);
            if (kit == null || kit.Levels == null || kit.Levels.Length == 0 || kit.Levels[0] == null) { Warn(part); return null; }
            string style = LookWaysideRules.Style(LandmarkRules.FamilyAt(world.x, world.z));
            Material[] nearSet = Set(part, kit, 0, tone, style);
            if (nearSet == null) { Warn(part); return null; }
            GameObject go = new GameObject("Look " + part);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            Renderer near = Draw(go.transform, kit, 0, nearSet, layer, true);
            Material[] farSet = kit.Levels.Length > 1 && kit.Levels[1] != null ? Set(part, kit, 1, tone, style) : null;
            LODGroup group = go.AddComponent<LODGroup>();
            if (farSet != null)
            {
                Renderer far = Draw(go.transform, kit, 1, farSet, layer, false);
                group.SetLODs(new[] { new LOD(0.055f, new[] { near }), new LOD(0.006f, new[] { far }) });
            }
            else group.SetLODs(new[] { new LOD(0.006f, new[] { near }) });
            group.RecalculateBounds();
            return go.transform;
        }

        private static Renderer Draw(Transform parent, LookPart kit, int level, Material[] set, int layer, bool shadows)
        {
            GameObject go = Shapes.MeshObject(level == 0 ? "Near" : "Far", kit.Levels[level], set, parent, shadows);
            go.layer = layer;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>The materials of a part at a distance, one per slot, shared by every thing of the same tone and family.</summary>
        private static Material[] Set(string part, LookPart kit, int level, int tone, string style)
        {
            string key = part + "/" + level + "/" + tone + "/" + style;
            Material[] set;
            if (Sets.TryGetValue(key, out set) && set != null && set.Length > 0 && set[0] != null) return set;
            string[] slots = kit.Slots[level];
            set = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                set[i] = Surface(part, slots[i], tone, style);
                if (set[i] == null) return null;
            }
            Sets[key] = set;
            return set;
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The surface of a slot: pale or rose stone, light or dark oak, black iron, brass, the land's crystal, light of a fixed colour.</summary>
        private static Material Surface(string part, string slot, int tone, string style)
        {
            switch (slot)
            {
                case "stone": return LookKit.Surface(part, "stone", tone == 0 ? "pale" : "rose");
                case "iron": return LookKit.Surface(part, "iron", "pale");
                case "gild": return LookKit.Surface(part, "gild", "pale");
                case "crystal": return LookKit.Surface(part, "crystal", style);
                case "wood": return Own("wood" + tone, new LookRow { Map = "WoodPlanks", Tile = 1.4f, Tint = tone == 0 ? C(0.78f, 0.66f, 0.54f) : C(0.44f, 0.36f, 0.31f), Smooth = 0.75f, Grime = 0.55f, Moss = 0.2f });
                case "paper": return Own("paper", new LookRow { Map = "MarbleFloor", Tile = 0.9f, Desat = 0.6f, Tint = C(0.90f, 0.82f, 0.64f), Bump = 0.4f, Smooth = 0.3f, Grime = 0.45f, Moss = 0f, Wet = 0.2f });
                case "wax": return Own("wax", new LookRow { Map = "MarbleFloor", Tile = 0.6f, Desat = 1f, Tint = C(0.62f, 0.07f, 0.06f), Bump = 0.3f, Smooth = 1f, SmoothAdd = 0.1f, Grime = 0.2f, Moss = 0f, Dust = 0.3f });
                case "cloth": return Own("cloth " + style, new LookRow { Map = "RockDry", Tile = 0.5f, Desat = 1f, Tint = Cloth(style), Bump = 0.5f, Smooth = 0.15f, Grime = 0.4f, Moss = 0f, Wet = 0.3f });
                case "lamp_blue": return Light(slot, C(0.15f, 0.50f, 1f));
                case "lamp_amber": return Light(slot, C(1f, 0.55f, 0.14f));
                case "lamp_violet": return Light(slot, C(0.55f, 0.25f, 1f));
                case "sig0": return Mats.SignalLamp(0, true);
                case "sig1": return Mats.SignalLamp(1, false);
                case "sig2": return Mats.SignalLamp(2, false);
                default: return LookKit.Surface(part, "iron", "pale");
            }
        }

        /// <summary>The deep colour of a family for awnings and bunting: cloth, not light.</summary>
        private static Color Cloth(string style)
        {
            switch (style)
            {
                case "ember": return C(0.56f, 0.17f, 0.10f);
                case "storm": return C(0.12f, 0.42f, 0.40f);
                case "void": return C(0.30f, 0.17f, 0.46f);
                default: return C(0.20f, 0.33f, 0.52f);
            }
        }

        private static Material Own(string key, LookRow row)
        {
            Material m;
            if (Surfaces.TryGetValue(key, out m) && m != null) return m;
            m = LookMats.Make("Look wayside " + key, row);
            if (m != null)
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                m.enableInstancing = true;
            }
            Surfaces[key] = m;
            return m;
        }

        /// <summary>Light with a shape: a cut stone that glows by its material, never a lamp of the engine.</summary>
        private static Material Light(string key, Color c)
        {
            Material m;
            if (Surfaces.TryGetValue(key, out m) && m != null) return m;
            m = LookMats.GearGlow(c, 1.9f);
            if (m != null) m.enableInstancing = true;
            Surfaces[key] = m;
            return m;
        }

        private static void Warn(string part)
        {
            if (Missing.Add(part)) Log.Warn("Wayside part or surface missing, the old shape is drawn: " + part);
        }
    }
}
