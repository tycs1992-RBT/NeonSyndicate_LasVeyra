using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Look Revamp materials for guidance light (quest beams, rings, wards, halos) and for lettering in the world.</summary>
    public static partial class LookMats
    {
        private const string MarkerShaderName = "NeonSyndicate/Look Marker", TextShaderName = "NeonSyndicate/Look Text";
        private static Shader _marker, _text;
        private static readonly Dictionary<Font, Material> Texts = new Dictionary<Font, Material>();

        private static void ResetSigns()
        {
            _marker = null;
            _text = null;
            Texts.Clear();
            _canal = null;
            _grave = null;
            _masonry = null;
        }

        /// <summary>Soft light of one colour, or null when the look is off.</summary>
        public static Material Marker(string name, Color c)
        {
            if (!On) return null;
            if (_marker == null) _marker = LoadShader("LookMarker", MarkerShaderName);
            if (_marker == null) return null;
            LookWorld.Ensure();
            Material m = new Material(_marker);
            m.name = name;
            m.SetColor("_BaseColor", c);
            return m;
        }

        /// <summary>The lettering of a world sign: hidden behind walls and never mirrored. The font's own material when the look is off.</summary>
        public static Material Text(Font font)
        {
            if (font == null) return null;
            if (!RenderPath.IsURP) return font.material;
            Material m;
            if (Texts.TryGetValue(font, out m) && m != null) return m;
            if (_text == null) _text = LoadShader("LookText", TextShaderName);
            if (_text == null || font.material == null) return font.material;
            m = new Material(_text);
            m.name = "Look sign text";
            m.mainTexture = font.material.mainTexture;
            Texts[font] = m;
            return m;
        }

        /// <summary>The weathered masonry of the canal and its quays, or null when the look is off.</summary>
        public static Material Canal()
        {
            if (!On) return null;
            if (_canal == null) _canal = Make("Look canal stone", new LookRow { Map = "StoneOld", Tile = 4.2f, Desat = 0.55f, Tint = C(0.84f, 0.84f, 0.82f), Bump = 1.2f, Smooth = 0.8f, Grime = 1f, Moss = 1.0f, Wet = 1f, Map2 = "StoneRough", Tile2 = 3.1f, Tint2 = C(0.72f, 0.72f, 0.70f), BlendSize = 14f });
            return _canal;
        }

        private static Material _canal;
        private static Material _grave;

        /// <summary>The pale weathered stone of the burial ground, or null when the look is off.</summary>
        public static Material Grave()
        {
            if (!On) return null;
            if (_grave == null)
            {
                LookRow row = new LookRow { Map = "StoneRough", Tile = 1.7f, Desat = 0.55f, Tint = C(1f, 1f, 1f), Bump = 1.1f, Smooth = 0.7f, Grime = 0.45f, Moss = 0.7f };
                _grave = Make("Look grave stone", row, TintTo(row, C(0.64f, 0.625f, 0.59f)));
            }
            return _grave;
        }

        private static Material _masonry;

        /// <summary>The dressed stone of a garden wall in the sun, or null when the look is off.</summary>
        public static Material Masonry()
        {
            if (!On) return null;
            if (_masonry == null)
            {
                LookRow row = new LookRow { Map = "StoneAshlar", Tile = 2.4f, Desat = 0.35f, Tint = C(1f, 1f, 1f), Bump = 1.1f, Smooth = 0.8f, Grime = 0.5f, Moss = 0.35f };
                _masonry = Make("Look garden masonry", row, TintTo(row, C(0.60f, 0.565f, 0.49f)));
            }
            return _masonry;
        }
    }
}
