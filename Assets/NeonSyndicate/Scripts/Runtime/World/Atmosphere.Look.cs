using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp light for the URP path, the last step of Apply. The older code mixes the sky, street and ground colours
    /// for every hour, weather and zone; this part turns that mix into real light: an ambient probe that is brighter
    /// towards the sky, warm on the sun's side and lit from below by the ground, softer and less blue shade, a warm hazy
    /// horizon, low mist and sunbeams. Nothing here changes the clock, the weather or gameplay.
    /// </summary>
    public sealed partial class Atmosphere
    {
        private static readonly int IdLookAir = Shader.PropertyToID("_LookAir");
        private static readonly int IdLookMist = Shader.PropertyToID("_LookMist");
        private static readonly int IdLookShaft = Shader.PropertyToID("_LookShaft");
        private static readonly int IdLookDusk = Shader.PropertyToID("_LookDusk");
        private static readonly Color LookDayHaze = new Color(0.60f, 0.70f, 0.80f), LookDuskHaze = new Color(0.86f, 0.62f, 0.46f);

        /// <summary>The ambient light from above, the side and below that the last frame used (scene radiance, for debug pages).</summary>
        public Color LookAmbientSky { get; private set; }
        public Color LookAmbientSide { get; private set; }
        public Color LookAmbientGround { get; private set; }

        /// <summary>
        /// The mixed ambient colours were tuned as picture values. By day they already are radiances and are used as they
        /// are; at night, in the Veil and underground they were eye values, so those are decoded.
        /// </summary>
        public static Color LookRadiance(Color c, float asIs)
        {
            Color dark = new Color(Mathf.Pow(Mathf.Max(0f, c.r), 2.2f), Mathf.Pow(Mathf.Max(0f, c.g), 2.2f), Mathf.Pow(Mathf.Max(0f, c.b), 2.2f), 1f);
            Color v = Color.Lerp(dark, c, Mathf.Clamp01(asIs));
            v.a = 1f;
            return v;
        }

        /// <summary>Pulls a colour towards its own grey by an amount from 0 to 1, keeping the brightness.</summary>
        public static Color LookSoften(Color c, float amount, Color white)
        {
            float l = SkyMath.Luminance(c);
            Color g = new Color(l * white.r, l * white.g, l * white.b, 1f);
            return Color.Lerp(c, g, Mathf.Clamp01(amount));
        }

        /// <summary>
        /// A high sun is nearly white; gold belongs to the morning and the evening. Without this it was golden hour all day and
        /// every meadow, stone and face at noon was orange. Keeps the brightness.
        /// </summary>
        public static Color LookNoonSun(Color sun, float height, float amount)
        {
            float share = NoonCalm * Mathf.Clamp01((height - 0.25f) / 0.45f) * Mathf.Clamp01(amount);
            if (share <= 0f) return sun;
            Color c = sun.linear;
            float l = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            Color calm = Color.Lerp(c, new Color(1.08f * l, 0.985f * l, 0.86f * l, 1f), share);
            calm.a = 1f;
            Color back = calm.gamma;
            back.a = sun.a;
            return back;
        }

        private const float NoonCalm = 0.45f, LowCalm = 0.72f;

        /// <summary>
        /// The last sun is gold and rose, never blood red: the measured colour of a sun on the horizon has no green or blue
        /// left, and under it the whole world turned one flat red. A sun higher than 0.32 stays as it is. Keeps the brightness.
        /// </summary>
        public static Color LookLowSun(Color sun, float height, float amount)
        {
            float share = LowCalm * Mathf.Clamp01(1f - (height - 0.02f) / 0.30f) * Mathf.Clamp01(amount);
            if (share <= 0f) return sun;
            Color c = sun.linear;
            float l = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            Color soft = Color.Lerp(new Color(1.42f, 0.84f, 0.70f), new Color(1.30f, 0.94f, 0.58f), Mathf.Clamp01(height / 0.2f)) * l;
            Color mixed = Color.Lerp(c, soft, share);
            mixed.a = 1f;
            Color back = mixed.gamma;
            back.a = sun.a;
            return back;
        }

        /// <summary>
        /// How strongly the rim of the sky still burns where the sun went down (or where it will rise): 0 by day and in the
        /// night, 1 shortly after sunset. It lasts a little over an hour of the game's clock, so dusk is a time of its own.
        /// </summary>
        public static float LookAfterglow(float hours)
        {
            float e = Mathf.Sin((hours / 24f * 360f - 90f) * Mathf.Deg2Rad);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.30f, -0.09f, e)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.16f, e)));
        }

        private void ApplyLookLight(float day, float cloud, float fog, float sand, float frost, float inner, float rain)
        {
            if (!RenderPath.IsURP) return;
            float open = (1f - Mathf.Clamp01(inner)) * (1f - Mathf.Clamp01(_under));
            float clear = (1f - Mathf.Clamp01(cloud)) * (1f - Mathf.Clamp01(fog)) * (1f - Mathf.Clamp01(sand));
            float low = Mathf.Clamp01(1f - Mathf.Abs(SunElevation - 4f) / 14f) * open * (1f - 0.8f * cloud);
            float asIs = Mathf.Clamp01(day) * open;
            float glow = LookAfterglow(Hours) * open * (1f - 0.85f * Mathf.Clamp01(cloud)) * (1f - Mathf.Clamp01(fog)) * (1f - Mathf.Clamp01(sand));

            // ---- haze: a pale, slightly green grey by day, amber when the sun is low
            Color air = RenderSettings.fogColor;
            float mix = 0.72f * day * open * (1f - 0.75f * sand) * (1f - 0.6f * frost);
            // Rain air is darker than the sky: far towers stand in it as shapes and are not washed out to white.
            air = Color.Lerp(air, LookDayHaze * (Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(cloud + rain * 0.5f)) * Mathf.Lerp(1f, 0.80f, Mathf.Clamp01(rain))), mix);
            air = Color.Lerp(air, LookDuskHaze * Mathf.Lerp(0.55f, 1f, day), low * 0.55f);
            // The city's glow keeps night haze visible without a purple wash.
            float dark = (1f - day) * open;
            air = Color.Lerp(air, new Color(0.105f, 0.115f, 0.155f), dark * 0.65f);
            // Far things melt into the rose of the dusk, not into grey.
            if (glow > 0f) air = (air.linear + new Color(0.040f, 0.018f, 0.026f) * glow).gamma;
            air.a = 1f;
            RenderSettings.fogColor = air;
            // Clear days are clear: distance fades late, and only the far clip plane still sets a floor.
            RenderSettings.fogDensity = Mathf.Max(RenderSettings.fogDensity * Mathf.Lerp(1f, 0.42f, day * clear * open), 1.55f / Mathf.Max(100f, Settings.ViewDistance));
            if (Sun != null)
            {
                Sun.intensity *= Mathf.Lerp(1f, 1.16f, day * open * clear);
                Sun.color = LookNoonSun(LookLowSun(Sun.color, SunDir.y, open), SunDir.y, day * open);
            }

            // ---- ambient probe
            Color sky = LookRadiance(RenderSettings.ambientSkyColor, asIs), side = LookRadiance(RenderSettings.ambientEquatorColor, asIs), ground = LookRadiance(RenderSettings.ambientGroundColor, asIs);
            Color white = new Color(0.985f, 1.0f, 1.01f);
            sky = LookSoften(sky, 0.58f * day * open, white);
            side = LookSoften(side, 0.70f * day * open, new Color(1.02f, 1.0f, 0.96f));
            ground = LookSoften(ground, 0.25f * day * open, new Color(1.06f, 1.0f, 0.90f));
            // Moonlit streets are cool and quiet; only lamps are warm.
            sky = LookSoften(sky, 0.35f * dark, new Color(0.90f, 0.98f, 1.12f));
            side = LookSoften(side, 0.72f * dark, new Color(0.80f, 0.95f, 1.22f));
            ground = LookSoften(ground, 0.75f * dark, new Color(0.86f, 0.97f, 1.14f));
            if (Moon != null && Moon.enabled)
            {
                Moon.color = Color.Lerp(Moon.color, new Color(0.66f, 0.79f, 1f), open);
                Moon.intensity *= Mathf.Lerp(1f, 1.35f, open);
            }
            // The Veil: bruised violet air, not a flood of one colour, so stone still reads as stone.
            float veil = Mathf.Clamp01(inner);
            if (veil > 0f)
            {
                sky = Color.Lerp(sky, new Color(0.150f, 0.105f, 0.205f), veil);
                side = Color.Lerp(side, new Color(0.150f, 0.088f, 0.150f), veil);
                ground = Color.Lerp(ground, new Color(0.060f, 0.040f, 0.066f), veil);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(0.250f, 0.150f, 0.300f), veil);
                if (Sun != null)
                {
                    Sun.color = Color.Lerp(Sun.color, new Color(1f, 0.66f, 0.62f), veil);
                    Sun.intensity *= Mathf.Lerp(1f, 1.25f, veil);
                }
            }
            // Open shade by day: the sky and the sunlit ground fill it, so faces and doorways stay readable.
            float room = Mathf.Lerp(1f, 0.42f, _interiorShelter * open) * Mathf.Lerp(1f, 1.30f, day * open);
            sky *= room; side *= room; ground *= room;
            // Never pitch black: a little moon and lamp light reaches everywhere outdoors.
            Color floor = new Color(0.020f, 0.024f, 0.036f) * open;
            sky += floor * (1f - day); side += floor * (1f - day); ground += floor * (0.5f * (1f - day));
            // The burning rim of the sky lights the first hour of the night a little, in rose.
            Color rose = new Color(0.022f, 0.012f, 0.018f) * (glow * room);
            sky += rose; side += rose * 0.8f; ground += rose * 0.3f;
            LookAmbientSky = sky; LookAmbientSide = side; LookAmbientGround = ground;
            SphericalHarmonicsL2 sh = new SphericalHarmonicsL2();
            sh.Clear();
            Color sunCol = Sun != null && Sun.enabled ? Sun.color.linear * Sun.intensity : Color.black;
            Vector3 flat = new Vector3(SunDir.x, 0f, SunDir.z);
            if (flat.sqrMagnitude > 1e-4f) flat.Normalize();
            // Sunlit air and sunlit walls light the shade from the sun's side.
            float warm = 0.085f * day * open * (1f - 0.7f * cloud) * room;
            for (int c = 0; c < 3; c++)
            {
                float mid = (sky[c] + side[c] * 2f + ground[c]) * 0.25f, up = (sky[c] - ground[c]) * 0.42f;
                sh[c, 0] = mid + sunCol[c] * warm * 0.5f;
                sh[c, 1] = up;
                sh[c, 2] = sunCol[c] * warm * flat.z;
                sh[c, 3] = sunCol[c] * warm * flat.x;
            }
            if (RenderSettings.ambientMode != AmbientMode.Custom) RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.ambientProbe = sh;

            // ---- sun: full shadows now that the shade has its own light, softer under cloud
            if (Sun != null) Sun.shadowStrength = Mathf.Lerp(1f, 0.72f, cloud) * Mathf.Lerp(1f, 0.9f, inner);
            if (Moon != null) Moon.shadowStrength = 0.9f;

            // ---- air for the Look shaders, the sky and the beams
            Color toSun = Color.Lerp(new Color(1.20f, 1.10f, 0.93f), new Color(1.45f, 1.06f, 0.78f), low);
            Shader.SetGlobalVector(IdLookAir, new Vector4(toSun.r, toSun.g, toSun.b, Mathf.Clamp01(day + low) * open * (1f - 0.8f * cloud)));
            float mist = (0.0004f * day * (1f - 0.5f * cloud) + 0.0020f * low + 0.0013f * (1f - day) + 0.0018f * rain + 0.0040f * fog) * open * (1f - 0.8f * _interiorShelter) * (1f - 0.7f * sand);
            Shader.SetGlobalVector(IdLookMist, new Vector4(mist, 0.055f, 0f, 0f));
            float beams = (0.62f * clear * day + 0.50f * low) * open * (1f - 0.35f * _interiorShelter);
            // A low sun fills the air with gold, but the ground before the eye must stay readable.
            Shader.SetGlobalVector(IdLookShaft, new Vector4(0.0030f + 0.0022f * low, 0.018f, beams, 95f));
            Shader.SetGlobalVector(IdLookDusk, new Vector4(glow, 0f, 0f, 0f));
        }
    }
}
