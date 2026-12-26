using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal of the big pet effects. The crystal of the gauntlets is made for pieces of 7 cm; on a tooth of three
    /// metres it reads as coloured paper. These are kept copies with bands a metre wide, a clear skin, a stronger inner
    /// light and a burning heart with glowing cracks. One plain and one lit copy for each family.
    /// </summary>
    internal static class BigMats
    {
        private static readonly Material[] _stone = new Material[4], _lit = new Material[4], _fire = new Material[2];

        /// <summary>Destroys the copies.</summary>
        internal static void ResetStatics()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_stone[i] != null) Object.Destroy(_stone[i]);
                if (_lit[i] != null) Object.Destroy(_lit[i]);
                _stone[i] = null;
                _lit[i] = null;
            }
            for (int i = 0; i < 2; i++)
            {
                if (_fire[i] != null) Object.Destroy(_fire[i]);
                _fire[i] = null;
            }
        }

        /// <summary>The solid big crystal of a family (black with violet cracks for Void).</summary>
        internal static Material Stone(WarFamily f) { return Get(_stone, f, false); }

        /// <summary>The lit big crystal of a family: molten, charged, violet, bright ice.</summary>
        internal static Material Lit(WarFamily f) { return Get(_lit, f, true); }

        /// <summary>
        /// Light with the body of fire for strips: a torn rim, a deep edge, a hot heart. The plain kind lies over the picture,
        /// so an orange stays an orange on bright stone; the glowing kind is added to it (the core of a beam).
        /// </summary>
        internal static Material Fire(bool glow)
        {
            int i = glow ? 1 : 0;
            if (_fire[i] != null) return _fire[i];
            Material m = BattleFx.LightMat(glow ? "Big fire glow" : "Big fire", Color.white, null);
            if (m == null || !m.HasProperty("_Flame")) return BattleFx.LineMat;
            m.SetFloat("_Flame", 1f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            float gain = glow ? 1.5f : 1.7f;
            m.color = new Color(gain, gain, gain, 1f);
            if (!glow && m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _fire[i] = m;
            return m;
        }

        private static Material Get(Material[] set, WarFamily f, bool lit)
        {
            int i = (int)f & 3;
            if (set[i] != null) return set[i];
            Material from = lit ? BattleFx.Lit(f) : BattleFx.Stone(f);
            if (from == null) from = lit ? BattleFx.Stone(f) : BattleFx.Lit(f);
            if (from == null) return null;
            Material m = new Material(from) { name = (lit ? "Big lit crystal " : "Big crystal ") + f };
            Color tint = BattleFx.Tint(f), hot = BattleFx.Hot(f);
            bool dark = f == WarFamily.Void && !lit;
            if (m.HasProperty("_Scale")) m.SetFloat("_Scale", 1.0f);
            if (m.HasProperty("_Frost")) m.SetFloat("_Frost", Mathf.Min(m.GetFloat("_Frost"), 0.04f));
            if (m.HasProperty("_EmissionColor"))
            {
                Color e = m.GetColor("_EmissionColor");
                float k = lit ? 2.2f : 1.6f, add = dark ? 0.10f : lit ? 0.9f : 0.4f;
                m.SetColor("_EmissionColor", new Color(e.r * k + tint.r * add, e.g * k + tint.g * add, e.b * k + tint.b * add, 1f));
            }
            if (m.HasProperty("_HeartColor"))
            {
                Color h = m.GetColor("_HeartColor");
                if (h.a < 0.02f || h.maxColorComponent < 0.05f) h = tint * 1.6f;
                float k = dark ? 1.3f : lit ? 2.0f : 1.6f;
                m.SetColor("_HeartColor", new Color(h.r * k, h.g * k, h.b * k, 1f));
            }
            if (m.HasProperty("_HotColor"))
            {
                Color h = m.GetColor("_HotColor");
                if (h.maxColorComponent < 0.05f) h = hot * 2.4f;
                m.SetColor("_HotColor", new Color(h.r * 1.4f, h.g * 1.4f, h.b * 1.4f, 1f));
            }
            // Many pieces lie in one drawn mesh: the heart is taken from the way one looks into a face, not from an origin.
            if (m.HasProperty("_Joined")) m.SetFloat("_Joined", 1f);
            if (m.HasProperty("_Heart")) m.SetVector("_Heart", new Vector4(0f, 0.5f, lit ? 1.0f : 0.7f, 1f));
            m.enableInstancing = true;
            set[i] = m;
            return m;
        }
    }
}
