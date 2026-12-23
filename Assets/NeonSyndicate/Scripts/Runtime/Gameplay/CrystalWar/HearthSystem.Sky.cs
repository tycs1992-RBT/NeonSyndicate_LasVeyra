using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The sky of a Shatter Night. The colour goes through the Rift weight of the shared grade (PostGrade), so both render
    /// paths show it, and the sun, the moon, the fog and the ambient light lean to violet. The atmosphere writes its own
    /// values anew every frame, so nothing has to be put back. The yard stays bright enough to read every attacker.
    /// </summary>
    public sealed partial class HearthSystem
    {
        private float _sky;
        private bool _graded;

        private void LateUpdate()
        {
            bool on = _book.Stage == NightStage.Running && _fight != null;
            if (Game.IsPlaying) _sky = Mathf.MoveTowards(_sky, on ? 1f : 0f, Time.deltaTime * (on ? 0.35f : 0.25f));
            if (_sky <= 0f && !_graded) return;
            // An open rift writes the weight just before this runs; without one the last value is this system's own.
            float others = RiftTear.OpenRifts.Count > 0 ? PostGrade.Rift : 0f;
            float beat = Calm ? 0f : 0.05f * Mathf.Sin(Time.time * 0.9f);
            PostGrade.Rift = Mathf.Max(Mathf.Min(others, _sky > 0f ? 0.7f : 1f), _sky * (0.42f + beat));
            _graded = _sky > 0f;
            if (_sky <= 0f) return;
            Atmosphere sky = Game.Atmo;
            if (sky == null) return;
            float k = Mathf.SmoothStep(0f, 1f, _sky);
            if (RenderSettings.fog) RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.20f, 0.09f, 0.29f), 0.72f * k);
            if (sky.Sun != null) sky.Sun.intensity *= Mathf.Lerp(1f, 0.38f, k);
            if (sky.Moon != null)
            {
                sky.Moon.color = Color.Lerp(sky.Moon.color, new Color(0.74f, 0.52f, 1f), 0.75f * k);
                sky.Moon.intensity *= Mathf.Lerp(1f, 1.35f, k);
            }
            if (RenderSettings.ambientMode == AmbientMode.Custom)
            {
                SphericalHarmonicsL2 sh = RenderSettings.ambientProbe;
                sh.AddAmbientLight(new Color(0.055f, 0.025f, 0.085f) * k);
                RenderSettings.ambientProbe = sh;
                return;
            }
            Color violet = new Color(0.26f, 0.16f, 0.38f);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, violet, 0.55f * k);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, violet * 0.8f, 0.55f * k);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, violet * 0.55f, 0.55f * k);
        }
    }
}
