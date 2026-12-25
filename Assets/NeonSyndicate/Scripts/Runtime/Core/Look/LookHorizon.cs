using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How far the camera sees. Ordinary things end where they always did (Settings.ViewDistance, deep in the haze). The ridge,
    /// the far ranges and the towers of the city are drawn beyond that, so every view has a horizon.
    /// </summary>
    public static class LookHorizon
    {
        private static readonly float[] Ends = new float[32];
        private static readonly int View = Shader.PropertyToID("_LookView");
        private static Camera _cam;
        private static float _end = -1f;

        public static void ResetStatics() { _cam = null; _end = -1f; }

        /// <summary>Called by the player's camera every frame; does nothing unless the graphics setting changed.</summary>
        public static void Set(Camera cam)
        {
            float view = Settings.ViewDistance;
            bool wide = LookKit.On && LookKit.Has(MountRules.Alps[0]);
            float far = wide ? MountRules.Horizon(view) : view, end = wide ? view : 0f;
            if (!Mathf.Approximately(cam.farClipPlane, far)) cam.farClipPlane = far;
            if (cam == _cam && Mathf.Approximately(end, _end)) return;
            _cam = cam;
            _end = end;
            for (int i = 0; i < Ends.Length; i++) Ends[i] = i == Layers.Horizon ? 0f : end;
            Shader.SetGlobalVector(View, new Vector4(wide ? view : 0f, wide ? far : 0f, 0f, 0f));
            cam.layerCullSpherical = wide;
            cam.layerCullDistances = Ends;
        }
    }
}
