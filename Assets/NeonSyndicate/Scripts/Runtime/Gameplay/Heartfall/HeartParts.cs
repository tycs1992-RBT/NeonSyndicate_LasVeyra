using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The made pieces of the battle (Resources/Look/Kit/heart_*.bytes) with their materials, as objects of the scene.</summary>
    internal static class HeartParts
    {
        /// <summary>The warm white gold of the Heart.</summary>
        internal static readonly Color Gold = new Color(1f, 0.76f, 0.38f), White = new Color(1f, 0.92f, 0.72f);

        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor");
        private static MaterialPropertyBlock _block;

        internal static void ResetStatics()
        {
            foreach (KeyValuePair<string, Material> kv in Made) if (kv.Value != null) Object.Destroy(kv.Value);
            Made.Clear();
            _block = null;
        }

        /// <summary>A piece under a parent. Light: the colour of its lamp slots. A plain block when the made piece is not on this PC.</summary>
        internal static GameObject Make(string name, Transform parent, string style, Color light, bool shadows)
        {
            LookPart p = LookKit.Get(name);
            GameObject go;
            if (p == null || p.Levels == null || p.Levels.Length == 0)
            {
                go = Shapes.Box(name, parent, Vector3.up, new Vector3(1f, 2f, 1f), Mats.Emissive(light, 0.6f), false);
                return go;
            }
            string[] slots = p.Slots[0];
            Material[] m = new Material[slots.Length];
            for (int i = 0; i < m.Length; i++) m[i] = Skin(name, slots[i], style, light);
            go = Shapes.MeshObject(name, p.Levels[0], m, parent, shadows);
            return go;
        }

        private static Material Skin(string part, string slot, string style, Color light)
        {
            if (slot == "lamp")
            {
                string key = "lamp/" + ColorUtility.ToHtmlStringRGB(light);
                Material lamp;
                if (Made.TryGetValue(key, out lamp) && lamp != null) return lamp;
                lamp = new Material(Mats.Emissive(light, 1.6f)) { name = "Heart " + key };
                Made[key] = lamp;
                return lamp;
            }
            if (slot == "crystal")
            {
                string key = "crystal/" + style;
                Material c;
                if (Made.TryGetValue(key, out c) && c != null) return c;
                c = style == "heart"
                    ? LookMats.Crystal("Heart shard", new Color(0.20f, 0.11f, 0.32f), new Color(0.05f, 0.02f, 0.10f), new Color(0.95f, 0.62f, 0.28f) * 0.22f, 0.4f)
                    : LookKit.Surface(part, slot, style);
                if (c == null) c = Mats.Emissive(light, 0.5f);
                Made[key] = c;
                return c;
            }
            Material s = LookKit.Surface(part, slot, style == "heart" ? "dark" : "pale");
            return s != null ? s : Mats.Emissive(new Color(0.25f, 0.22f, 0.2f), 0.1f);
        }

        /// <summary>How bright the lamps of a piece burn (1 is the made light).</summary>
        internal static void Glow(Renderer r, Color light, float power)
        {
            if (r == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            Material[] all = r.sharedMaterials;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || !all[i].name.StartsWith("Heart lamp", System.StringComparison.Ordinal)) continue;
                r.GetPropertyBlock(_block, i);
                _block.SetColor(Emission, light * power);
                _block.SetColor(Base, Color.Lerp(new Color(0.05f, 0.05f, 0.06f), light, Mathf.Clamp01(power)));
                r.SetPropertyBlock(_block, i);
            }
        }
    }
}
