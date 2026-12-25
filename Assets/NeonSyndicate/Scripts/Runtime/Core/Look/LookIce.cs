using UnityEngine;
#if NS_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the ice of the Glass family. Hands out the few materials of the ice shader (clear pane, solid ice, lit
    /// crack in four strengths) in the colours every Glass effect shares (BattleFxFamilyRules.IceBody and its
    /// neighbours), so a gauntlet, a pane of a swing and a burst speak one language: an aqua body, a bright cut edge,
    /// never a white board. Without the shader, or without URP, every call answers null and the caller keeps today's glass.
    /// </summary>
    public static class LookIce
    {
        /// <summary>How many strengths the lit crack has (0 resting to 3 about to break).</summary>
        public const int LitSteps = 4;
        /// <summary>Where a lit crack stands in the drawing order: last of the solid things, before the camera keeps its picture of them.</summary>
        public const int LitQueue = 2450;
        /// <summary>How much brighter than a white wall a cut edge and a crack inside are in full day.</summary>
        public const float EdgeGain = 1.85f, CrackGain = 1.7f;

        private static readonly Material[] _lit = new Material[LitSteps];
        private static Material _ice, _pane, _tall;
        private static Shader _shader;
        private static bool _tried;

        /// <summary>Forgets the shader and every material (Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            _shader = null;
            _tried = false;
            _ice = null;
            _pane = null;
            _tall = null;
            for (int i = 0; i < LitSteps; i++) _lit[i] = null;
        }

        /// <summary>True when the ice shader can be used: the new look is on, the game runs on URP and the shader is there.</summary>
        public static bool On
        {
            get
            {
                if (!_tried)
                {
                    _tried = true;
                    _shader = null;
                    if (RenderPath.IsURP)
                    {
                        Shader s = null;
                        try { s = Resources.Load<Shader>("Look/Shaders/LookIce"); } catch (System.Exception) { s = null; }
                        if (s != null && s.isSupported) _shader = s;
                        else Log.Warn("Look shader NeonSyndicate/Look Ice is missing or not supported: Glass keeps the older glass.");
                    }
                }
                return _shader != null;
            }
        }

        /// <summary>Solid ice: gauntlet bodies, crew crystals, arrows, shards. Null without the shader.</summary>
        public static Material Ice
        {
            get
            {
                if (_ice == null && On) _ice = Make("Look ice", 0.60f, 0.90f, 1f, 0f);
                return _ice;
            }
        }

        /// <summary>A clear pane: thinner and more open than solid ice (the petals of the shield, the fans). Null without the shader.</summary>
        public static Material Pane
        {
            get
            {
                if (_pane == null && On) _pane = Make("Look ice pane", 0.44f, 0.80f, 1.25f, 0f);
                return _pane;
            }
        }

        /// <summary>Ice as tall as a man that breaks out of the ground: more open, with a wider web of cracks, so whoever stands behind it is still seen. Null without the shader.</summary>
        public static Material Tall
        {
            get
            {
                if (_tall == null && On)
                {
                    _tall = Make("Look ice tall", 0.40f, 0.90f, 1.2f, 0f);
                    _tall.SetFloat("_Scale", 0.42f);
                    // Bluer than the rest: the warm ground behind it turns aqua into the teal of Storm.
                    _tall.SetColor("_BaseColor", new Color(0.16f, 0.46f, 0.98f, 0.40f));
                    _tall.SetColor("_DeepColor", new Color(0.015f, 0.15f, 0.44f));
                }
                return _tall;
            }
        }

        /// <summary>
        /// A lit crack or a lit crystal: the whole body glows pale cyan. Step 0 rests, 1 is the light every lit Glass part
        /// wears, 2 and 3 are the web of a shield that is about to break. Null without the shader.
        /// </summary>
        public static Material Lit(int step)
        {
            step = Mathf.Clamp(step, 0, LitSteps - 1);
            if (_lit[step] == null && On)
            {
                // Drawn with the solid things: then it is part of the picture the clear ice around it bends and stains, so a
                // crack inside a crystal is really seen inside it. It does not look behind itself.
                Material m = Make("Look ice lit " + step, 0.70f, 1f, LitStrength(step), 1f);
                m.SetFloat("_Seen", 0f);
                m.renderQueue = LitQueue;
                _lit[step] = m;
            }
            return _lit[step];
        }

        /// <summary>How strong the light of a lit crack is at a step: 0.7 resting, then 1.15, 1.6 and 2.05 (times the cyan of the cracks, which is 1.7 itself).</summary>
        public static float LitStrength(int step) { return 0.70f + 0.45f * Mathf.Clamp(step, 0, LitSteps - 1); }

        private static Material Make(string name, float cover, float solid, float glow, float lit)
        {
            Material m = new Material(_shader) { name = name };
            Color body = BattleFxFamilyRules.IceBody, edge = BattleFxFamilyRules.IceEdge, crack = BattleFxFamilyRules.IceCrack;
            m.SetColor("_BaseColor", new Color(body.r, body.g, body.b, cover));
            m.SetColor("_DeepColor", BattleFxFamilyRules.IceDeep);
            m.SetColor("_EdgeColor", new Color(edge.r * EdgeGain, edge.g * EdgeGain, edge.b * EdgeGain, 1f));
            m.SetColor("_GlowColor", new Color(crack.r * CrackGain, crack.g * CrackGain, crack.b * CrackGain, 1f));
            m.SetFloat("_Glow", glow);
            m.SetFloat("_Lit", lit);
            m.SetFloat("_Solid", solid);
            m.SetFloat("_Seen", SeesBehind() ? 1f : 0f);
            m.enableInstancing = true;
            return m;
        }

        /// <summary>True when the camera keeps a picture of everything solid, which the ice bends and stains. It is never switched on from here.</summary>
        private static bool SeesBehind()
        {
#if NS_URP
            UniversalRenderPipelineAsset asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            return asset != null && asset.supportsCameraOpaqueTexture;
#else
            return false;
#endif
        }
    }
}
