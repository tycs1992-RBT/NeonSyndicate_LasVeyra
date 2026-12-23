using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: every lamp, fire, crystal and muzzle light in the game was tuned for the older light, which fades slowly
    /// with distance. The newer one fades like real light, so the same numbers barely reach the wall. While a frame is being
    /// drawn, this lifts each point and spot light to reach about as far as it used to, and puts the number back afterwards,
    /// so the code that makes lamps flicker or pulse never notices.
    /// </summary>
    public static class LookLamps
    {
        private static Light[] _all = new Light[0];
        private static readonly List<Light> Lifted = new List<Light>(64);
        private static readonly List<float> Before = new List<float>(64);
        private static float _nextLook;
        private static bool _on;

        public static void ResetStatics()
        {
            if (_on)
            {
                RenderPipelineManager.beginContextRendering -= Lift;
                RenderPipelineManager.endContextRendering -= Restore;
            }
            _on = false;
            _all = new Light[0];
            Lifted.Clear();
            Before.Clear();
            _nextLook = 0f;
        }

        /// <summary>Starts lifting lamps; called when the world look is ready.</summary>
        public static void Begin()
        {
            if (_on || !LookMats.On) return;
            _on = true;
            RenderPipelineManager.beginContextRendering += Lift;
            RenderPipelineManager.endContextRendering += Restore;
        }

        /// <summary>How much stronger a lamp has to be to reach as far as before (pure).</summary>
        public static float Factor(float intensity, float range)
        {
            return Mathf.Clamp(0.024f * range * range, 1f, 6f) * Mathf.Clamp(Mathf.Pow(Mathf.Max(0.01f, intensity), 0.6f), 0.8f, 2f);
        }

        private static void Lift(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (!Application.isPlaying) return;
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + 0.4f;
                _all = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            }
            if (Lifted.Count > 0) Restore(context, cameras); // a frame that was cut short must not leave lamps lifted twice
            for (int i = 0; i < _all.Length; i++)
            {
                Light l = _all[i];
                if (l == null || !l.enabled || (l.type != LightType.Point && l.type != LightType.Spot)) continue;
                float was = l.intensity;
                if (was <= 0.001f) continue;
                Lifted.Add(l);
                Before.Add(was);
                l.intensity = was * Factor(was, l.range);
            }
        }

        private static void Restore(ScriptableRenderContext context, List<Camera> cameras)
        {
            for (int i = 0; i < Lifted.Count; i++) if (Lifted[i] != null) Lifted[i].intensity = Before[i];
            Lifted.Clear();
            Before.Clear();
        }
    }
}
