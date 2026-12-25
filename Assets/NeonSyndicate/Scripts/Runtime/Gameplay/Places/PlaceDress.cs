using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Lays the hall dressing of a hidden place over its halls: one kit part (place_NAME_halls, made by
    /// tools/look/blender/place_dress.py) in the place's own frame, with at most six surfaces. It has no colliders and no
    /// real lights; its light is painted and laid over the picture. When the part or a material is missing the halls stay
    /// as they are and one warning is written.
    /// </summary>
    public static class PlaceDress
    {
        private static readonly Dictionary<string, Material[]> Made = new Dictionary<string, Material[]>();
        private static readonly List<Material> Owned = new List<Material>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Forgets the materials and the warnings (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            for (int i = 0; i < Owned.Count; i++)
            {
                if (Owned[i] == null) continue;
                if (Application.isPlaying) Object.Destroy(Owned[i]); else Object.DestroyImmediate(Owned[i]);
            }
            Owned.Clear();
            Made.Clear();
            Warned.Clear();
        }

        /// <summary>Adds the dressing of a place ("kiln", "choir", "tide", "rime") under the root of that place. Null when it could not be made.</summary>
        public static GameObject Add(Transform parent, string place)
        {
            try { return Build(parent, place); }
            catch (System.Exception e)
            {
                WarnOnce(place, "Hall dressing of " + place + " failed, the halls stay bare: " + e.Message);
                return null;
            }
        }

        private static GameObject Build(Transform parent, string place)
        {
            if (parent == null || !PlaceDressRules.Known(place)) return null;
            string name = PlaceDressRules.PartName(place);
            LookPart part = LookKit.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null || part.Slots == null || part.Slots.Length == 0)
            {
                WarnOnce(place, "Kit part " + name + " is missing, the halls of " + place + " stay bare.");
                return null;
            }
            if (part.Slots[0].Length > PlaceDressRules.MostSurfaces)
            {
                WarnOnce(place, "Kit part " + name + " has more than " + PlaceDressRules.MostSurfaces + " surfaces, it is left out.");
                return null;
            }
            Material[] near = Materials(place, part.Slots[0]);
            if (near == null)
            {
                WarnOnce(place, "A material for the hall dressing of " + place + " is missing, the halls stay bare.");
                return null;
            }
            GameObject root = new GameObject("Hall dressing " + place);
            root.transform.SetParent(parent, false);
            GameObject fine = Shapes.MeshObject(name, part.Levels[0], near, root.transform, false);
            Quiet(fine);
            bool far = part.Levels.Length > 1 && part.Levels[1] != null && part.Slots.Length > 1;
            Material[] farMats = far ? Materials(place, part.Slots[1]) : null;
            if (farMats == null) return root;
            GameObject coarse = Shapes.MeshObject(name + " far", part.Levels[1], farMats, root.transform, false);
            Quiet(coarse);
            LODGroup group = root.AddComponent<LODGroup>();
            LOD[] levels = new LOD[2];
            levels[0] = new LOD(0.35f, new Renderer[] { fine.GetComponent<MeshRenderer>() });
            levels[1] = new LOD(0.02f, new Renderer[] { coarse.GetComponent<MeshRenderer>() });
            group.SetLODs(levels);
            group.RecalculateBounds();
            return root;
        }

        /// <summary>The dressing never stands in the way and throws no shadow: any collider a helper added is taken off.</summary>
        private static void Quiet(GameObject go)
        {
            if (go == null) return;
            Collider[] solid = go.GetComponents<Collider>();
            for (int i = 0; i < solid.Length; i++) Object.Destroy(solid[i]);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r == null) return;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Material[] Materials(string place, string[] slots)
        {
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                mats[i] = MaterialOf(place, slots[i]);
                if (mats[i] == null) return null;
            }
            return mats;
        }

        internal static Material MaterialOf(string place, string slot)
        {
            string key = place + "/" + slot;
            Material[] have;
            if (Made.TryGetValue(key, out have) && have != null && have.Length == 1 && have[0] != null) return have[0];
            Material m = slot == "crystal" ? LookMats.FamilyCrystal(PlaceDressRules.Family(place)) : slot == "light" ? Light(place) : Solid(place, slot);
            if (m != null) Made[key] = new Material[] { m };
            return m;
        }

        private static Material Solid(string place, string slot)
        {
            float[] t = PlaceDressRules.Tint(place, slot);
            Color tint = new Color(t[0], t[1], t[2], 1f);
            float metal = PlaceDressRules.Metal(place, slot);
            bool dark = slot == "dark";
            LookRow row = new LookRow
            {
                Map = dark ? "RockDry" : "StoneTrim", Tile = dark ? 1.4f : 1.8f, Desat = dark ? 1f : 0.5f, Bump = 1.1f,
                Smooth = dark || metal > 0.5f ? 1f : 0.7f, SmoothAdd = metal > 0.5f ? 0.12f : 0f, Metal = metal,
                Grime = 0.3f, Moss = 0f, Dust = place == "tide" ? 0.3f : 0.1f, Snow = 0f, Wet = 0f
            };
            Material m = LookMats.Make("Hall dressing " + place + " " + slot, row, LookMats.TintTo(row, tint));
            if (m == null) m = Mats.Solid(tint, metal > 0.5f ? 0.6f : 0.2f);
            if (m == null) return null;
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            m.enableInstancing = true;
            Owned.Add(m);
            return m;
        }

        /// <summary>Painted light: its colour and strength lie in the corners of the mesh, laid over the picture, seen from both sides.</summary>
        private static Material Light(string place)
        {
            float gain = PlaceDressRules.LightGain(place);
            Material m = BattleFx.LightMat("Hall dressing " + place + " light", new Color(gain, gain, gain, 1f), Texture2D.whiteTexture);
            if (m == null) return null;
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", PlaceDressRules.EyeShare(place));
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_Deepen")) m.SetFloat("_Deepen", PlaceDressRules.Deepen);
            if (m.HasProperty("_Pane")) m.SetFloat("_Pane", PlaceDressRules.Pane(place));
            Owned.Add(m);
            return m;
        }

        private static void WarnOnce(string key, string text)
        {
            if (Warned.Add(key)) Log.Warn(text);
        }
    }
}
