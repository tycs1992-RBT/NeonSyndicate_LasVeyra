using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, things that give light: powered crystal in guns and gadgets, coals, and the flames, smoke and dust of
    /// every effect. All return null (or do nothing) when the look is off, so the caller keeps its old material.
    /// </summary>
    public static partial class LookMats
    {
        private const string FlameShaderName = "NeonSyndicate/Look Flame";
        private static Dictionary<string, Material> _glows;
        private static Shader _flame;

        private static void ResetGlow()
        {
            _glows = null;
            _flame = null;
        }

        private static bool Known(string key, out Material m)
        {
            if (_glows == null) _glows = new Dictionary<string, Material>();
            return _glows.TryGetValue(key, out m) && m != null;
        }

        /// <summary>
        /// Gives a grown crystal its look after dark (LookCrystal.shader: _NightDark, _NightGlow, _NightLook): dark stone
        /// with a burning heart, facets told apart, a thin rim and light that dies toward the tip. Ember gets a crust with
        /// glowing seams, Storm thin flickering threads. "veil" and unknown styles are left alone; by day nothing changes.
        /// Returns the same material (null stays null), so a maker can wrap its result.
        /// </summary>
        public static Material NightFamily(Material m, string style)
        {
            if (m == null || style == "veil") return m;
            NightFamilyLook look = LookNightRules.Family(Family(style));
            if (look.Dark <= 0f) return m;
            m.SetFloat("_NightDark", look.Dark);
            m.SetFloat("_NightGlow", look.Glow);
            m.SetVector("_NightLook", look.Look);
            return m;
        }

        /// <summary>Cut crystal with power in it, for the lit parts of guns and gadgets. Its light still follows "_EmissionColor".</summary>
        public static Material GearGlow(Color c, float intensity)
        {
            if (!On) return null;
            string key = "gear " + ColorUtility.ToHtmlStringRGB(c) + " " + Mathf.RoundToInt(intensity * 100f);
            Material m;
            if (Known(key, out m)) return m;
            Color body = Color.Lerp(c, Color.white, 0.08f) * 0.72f, deep = new Color(c.r * c.r * 0.32f, c.g * c.g * 0.32f, c.b * c.b * 0.32f);
            m = Crystal("Look " + key, body, deep, c.linear * (intensity * 0.85f), 0.10f);
            if (m == null) return null;
            m.SetFloat("_Scale", 0.075f);
            _glows[key] = m;
            return m;
        }

        /// <summary>Coals: a dark crust with fire in its cracks, breathing slowly.</summary>
        public static Material Coals(Color fire, float intensity)
        {
            if (!On) return null;
            string key = "coals " + ColorUtility.ToHtmlStringRGB(fire) + " " + Mathf.RoundToInt(intensity * 100f);
            Material m;
            if (Known(key, out m)) return m;
            LookRow row = new LookRow { Map = "RockDry", Tile = 0.7f, Desat = 1f, Bump = 1.6f, Smooth = 0.25f, Grime = 0.2f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            m = Make("Look " + key, row, TintTo(row, new Color(0.10f, 0.085f, 0.08f)));
            if (m == null) return null;
            m.SetFloat("_Night", 2f);
            m.SetColor("_EmissionColor", fire.linear * intensity);
            _glows[key] = m;
            return m;
        }

        /// <summary>Gives a particle system the rolling flame (hot) or the lit smoke and dust.</summary>
        public static void Burn(ParticleSystem system, bool hot, Color tint, float soft)
        {
            if (!On || system == null) return;
            if (_flame == null) _flame = LoadShader("LookFlame", FlameShaderName);
            if (_flame == null) return;
            string key = (hot ? "flame " : "smoke ") + ColorUtility.ToHtmlStringRGBA(tint) + " " + Mathf.RoundToInt(soft * 100f);
            Material m;
            if (!Known(key, out m))
            {
                m = new Material(_flame) { name = "Look " + key };
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_Hot", hot ? 1f : 0f);
                m.SetFloat("_Soft", soft);
                _glows[key] = m;
            }
            ParticleSystemRenderer r = system.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX
            });
        }
    }
}
