using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The materials of a guardian's dress. Crystal is the grown crystal of his family, darkened the way the gates of the
    /// ring wear it: Ember dark red glass with fire in its cracks, Void black stone with violet cracks, Glass a clear deep
    /// blue, Storm a dark teal, each with a light at its heart and no white lamp anywhere.
    /// </summary>
    public sealed partial class GuardianLook
    {
        private const int Ice = 4, SealFirst = 5, Crystals = 9;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), HeartColorId = Shader.PropertyToID("_HeartColor"), HotColorId = Shader.PropertyToID("_HotColor"), HeartId = Shader.PropertyToID("_Heart");
        private static readonly string[] Stones = { "ember", "storm", "void", "glass" };
        private static readonly WarFamily[] StoneOf = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        /// <summary>His own crystal: 0 to 3 by family on the body, 4 the ice of the Rime Warden, 5 to 8 by family for the prison.</summary>
        private readonly Material[] _crystal = new Material[Crystals];
        private bool _warned;

        /// <summary>A saturated light on a dark body, about twice a white wall, so it keeps its colour against a day sky.</summary>
        private static Material Lamp(WarFamily f)
        {
            Color c;
            switch (f)
            {
                case WarFamily.Ember: c = new Color(1f, 0.30f, 0.04f); break;
                case WarFamily.Storm: c = new Color(0.06f, 0.85f, 0.78f); break;
                case WarFamily.Void: c = new Color(0.55f, 0.14f, 1f); break;
                default: c = new Color(0.38f, 0.74f, 1f); break;
            }
            return Mats.Emissive(c, 2f);
        }

        /// <summary>
        /// The dark clear crystal of a family (ice: the Rime Warden's own blue). prison is the deeper, slowly pulsing kind
        /// of the seal. Null when the look pack has no crystal: the caller falls back.
        /// </summary>
        private Material Crystal(WarFamily f, bool ice, bool prison)
        {
            int at = prison ? SealFirst + ((int)f & 3) : ice ? Ice : (int)f & 3;
            if (_crystal[at] != null) return _crystal[at];
            string style = ice ? "glass" : MarkFusionRules.StyleOf(f);
            Material from = LookMats.FamilyCrystal(style);
            if (from == null)
            {
                if (!_warned) Log.Warn("Guardian look: no family crystal (look pack off or shader missing), plain lit crystal instead");
                _warned = true;
                return null;
            }
            Material m = new Material(from);
            m.name = "Guardian crystal " + style + (prison ? " prison" : "");
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            Color body, light, hot;
            float cracks;
            switch (ice ? WarFamily.Glass : f)
            {
                case WarFamily.Ember:
                    body = new Color(0.15f, 0.022f, 0.005f); light = new Color(0.62f, 0.085f, 0.008f); hot = new Color(1.9f, 0.50f, 0.06f); cracks = 1.25f;
                    if (m.HasProperty("_Hue")) m.SetFloat("_Hue", 0.9f);
                    break;
                case WarFamily.Storm:
                    body = new Color(0.035f, 0.26f, 0.28f); light = new Color(0.02f, 0.34f, 0.38f); hot = new Color(0.06f, 0.70f, 0.78f); cracks = 0.8f;
                    if (m.HasProperty("_Frost")) m.SetFloat("_Frost", 0.12f);
                    break;
                case WarFamily.Void:
                    body = new Color(0.030f, 0.018f, 0.052f); light = new Color(0.14f, 0.024f, 0.48f); hot = new Color(0.60f, 0.15f, 1.4f); cracks = 1.3f;
                    if (m.HasProperty("_NightDark")) m.SetFloat("_NightDark", 1f);
                    break;
                default:
                    body = new Color(0.10f, 0.27f, 0.38f); light = new Color(0.05f, 0.32f, 0.50f); hot = new Color(0.16f, 0.62f, 0.80f); cracks = 0.55f;
                    break;
            }
            if (prison) body *= 0.7f;
            // Tall clear shards let the pale day sky through and looked like chalk: the prison holds its colour to the tips.
            if (m.HasProperty("_Deep")) m.SetFloat("_Deep", prison ? 2.6f : 0.8f);
            if (prison && m.HasProperty("_Hue")) m.SetFloat("_Hue", 0.92f);
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, new Color(body.r, body.g, body.b, 1f));
            if (m.HasProperty(HeartColorId))
            {
                m.SetColor(HeartColorId, new Color(light.r, light.g, light.b, 1f));
                m.SetColor(HotColorId, new Color(hot.r, hot.g, hot.b, 1f));
                // Height and reach of the light in the part's own measure; a prison shard is lit along its whole length.
                m.SetVector(HeartId, prison ? new Vector4(1.1f, 1.7f, cracks, 0.6f) : new Vector4(0.10f, 0.55f, cracks, 0.5f));
            }
            _crystal[at] = m;
            if (prison) { _sealMat = m; _sealLight = light; _sealHot = hot; }
            return m;
        }

        private Material[] Skin(int part, WarFamily f, bool gone)
        {
            int fi = (int)f & 3;
            Material[][] set = gone ? _out[part] : _lit[part];
            Material[] m = set[fi];
            string[] slots = _slots[part];
            if (m != null || slots == null) return m;
            m = new Material[slots.Length];
            string style = MarkFusionRules.StyleOf(f);
            bool rime = _place == (int)PlaceId.Rime, pale = _place == (int)PlaceId.Choir || _place == (int)PlaceId.Well;
            for (int i = 0; i < m.Length; i++)
            {
                Material one = null;
                int stone = System.Array.IndexOf(Stones, slots[i]);
                if (stone >= 0) one = !gone && StoneOf[stone] == f ? Lamp(f) : BattleFx.Stone(StoneOf[stone]);
                else switch (slots[i])
                {
                    case "lamp": case "gem": case "heart": one = gone ? BattleFx.Stone(f) : Lamp(f); break;
                    case "crystal":
                        one = gone ? BattleFx.Stone(f) : Crystal(f, rime, false);
                        if (one == null) one = LookKit.Surface(_name[part], "crystal", rime ? "ice" : style);
                        break;
                    case "rock": one = LookKit.Surface(_name[part], "rock", rime ? "ice" : style); break;
                    case "stone": one = LookKit.Surface(_name[part], "stone", pale ? "pale" : "dark"); break;
                    case "gild": case "brass": one = LookKit.Surface(_name[part], _place == (int)PlaceId.Tide ? "iron" : "gild", style); break;
                    default: one = LookKit.Surface(_name[part], "iron", style); break;
                }
                m[i] = one != null ? one : Mats.Emissive(BattleFx.Tint(f), 1f);
            }
            set[fi] = m;
            return m;
        }
    }
}
