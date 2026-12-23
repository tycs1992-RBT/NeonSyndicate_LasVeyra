using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The colours and surfaces of the Heartshard keeps. Stone, trim, flagstones and banner cloth are the Citadel kit's
    /// procedural surfaces, cloned and tinted per keep (its family's stone, its syndicate's banner colour); crystal and
    /// light surfaces are the game's shared emissive and marker materials. A claimed keep's banners fly Malik's colour.
    /// Every cloned material and the kit belong to this object and are destroyed with it.
    /// </summary>
    public sealed class KeepLook : IDisposable
    {
        /// <summary>Malik's colour on a claimed keep (the same cyan an owned stronghold shows).</summary>
        public static readonly Color Malik = UIKit.Cyan;

        private readonly StrongholdAssets _assets = new StrongholdAssets();
        private readonly CitadelKit03A2 _kit = new CitadelKit03A2();
        private readonly List<Material> _owned = new List<Material>();

        public CitadelKit03A2 Kit { get { return _kit; } }

        /// <summary>The glow of a family's crystal.</summary>
        public static Color Glow(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.46f, 0.14f);
                case WarFamily.Storm: return new Color(0.55f, 0.83f, 1f);
                case WarFamily.Void: return new Color(0.68f, 0.34f, 1f);
                default: return new Color(0.62f, 0.96f, 0.95f);
            }
        }

        private static Color StoneTint(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.36f, 0.29f, 0.26f);
                case WarFamily.Storm: return new Color(0.43f, 0.47f, 0.55f);
                case WarFamily.Void: return new Color(0.31f, 0.28f, 0.36f);
                default: return new Color(0.6f, 0.65f, 0.68f);
            }
        }

        private static Color TrimTint(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.66f, 0.38f, 0.21f);
                case WarFamily.Storm: return new Color(0.74f, 0.78f, 0.86f);
                case WarFamily.Void: return new Color(0.62f, 0.5f, 0.3f);
                default: return new Color(0.82f, 0.88f, 0.92f);
            }
        }

        /// <summary>The Citadel style whose textures suit a family (its colours are replaced by the family's).</summary>
        private static int Style(WarFamily f)
        {
            return f == WarFamily.Ember ? 3 : (f == WarFamily.Void ? 0 : 2);
        }

        /// <summary>A keep's tinted copy of a Citadel surface role (stone, trim, cloth, gilt).</summary>
        public Material Surface(WarFamily family, string role, Color tint, string label)
        {
            // Look Revamp: the keep's stone, trim and banners are scans in the family's colour.
            Material look = LookMats.BankTo(label.EndsWith(" flagstones", System.StringComparison.Ordinal) ? "c_floor" : "c_" + role, tint);
            if (look != null)
            {
                look.name = "Crystal War CW1 / " + label;
                _owned.Add(look);
                return look;
            }
            Material source = _kit.Surface(Style(family), role, _assets);
            Material m = new Material(source) { name = "Crystal War CW1 / " + label, enableInstancing = true };
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            _owned.Add(m);
            return m;
        }

        public Material Stone(WarFamily f, string label) { return Surface(f, "stone", StoneTint(f), label + " stone"); }
        public Material Trim(WarFamily f, string label) { return Surface(f, "trim", TrimTint(f), label + " trim"); }
        public Material Floor(WarFamily f, string label) { return Surface(f, "stone", StoneTint(f) * 0.72f + new Color(0f, 0f, 0f, 0.28f), label + " flagstones"); }
        public Material Cloth(WarFamily f, Color colour, string label) { return Surface(f, "cloth", colour, label + " banners"); }

        /// <summary>Glowing crystal (opaque, emissive), shared by colour.</summary>
        public static Material Crystal(WarFamily f, float strength)
        {
            // Look Revamp: Heartshards and pylons are the family's own crystal (glowing cracks, clouds, depth); small gems and signs stay plain light.
            if (strength > 1.5f || !LookKit.On) return Mats.Emissive(Glow(f), strength);
            Material look;
            if (!Crystals.TryGetValue(f, out look) || look == null)
            {
                // Its own copy: these shapes are made by code and carry none of the baked shades the Blender parts have.
                look = LookMats.FamilyCrystal(f.ToString().ToLowerInvariant());
                if (look == null) return Mats.Emissive(Glow(f), strength);
                look.SetFloat("_Scale", 1.4f);
                look.enableInstancing = true;
                Crystals[f] = look;
            }
            return look;
        }

        private static readonly Dictionary<WarFamily, Material> Crystals = new Dictionary<WarFamily, Material>();

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics() { Crystals.Clear(); }

        /// <summary>A see-through glowing surface (the ward dome, the ring, beams, the beacon), shared by colour.</summary>
        public static Material Veil(Color c, float alpha)
        {
            return Mats.Marker(new Color(c.r, c.g, c.b, alpha));
        }

        public void Dispose()
        {
            foreach (Material m in _owned) if (m != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(m); else UnityEngine.Object.DestroyImmediate(m); }
            _owned.Clear();
            _kit.Dispose();
            _assets.Dispose();
        }
    }
}
