using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the drawn rain (LookRain) needs to know from the weather, and the flicker it gives back to the sky.</summary>
    public sealed partial class Atmosphere
    {
        /// <summary>How much of the weather is a storm now, 0 to 1 (0 in the Veil and underground).</summary>
        public float StormAmount { get { return Weight(Weather.Storm, Current, Target, WeatherBlend) * _dry * (1f - _under); } }

        /// <summary>1 deep under the streets, where no weather reaches.</summary>
        public float UnderAmount { get { return _under; } }

        /// <summary>Keeps the clouds lit at least this bright for this frame (a strike flickers instead of fading once).</summary>
        public void HoldFlash(float light)
        {
            if (light > _lightning) _lightning = Mathf.Clamp01(light);
        }

        /// <summary>Lets the next lightning of a storm come at once.</summary>
        public void StrikeNow() { _nextLightning = 0f; }
    }
}
