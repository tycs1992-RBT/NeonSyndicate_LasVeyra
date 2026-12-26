using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The colour grade as plain numbers, shared by every render path (the Built-in NeonPost pass and the URP volume
    /// stack), so both pipelines always produce the same picture. World systems set the mood weights (Inner World,
    /// Frostline cold, rift pulses) and Compute folds them into one set of grade values each frame.
    /// The grade is one cinematic look rather than a filter: ACES tone mapping with a fixed pre-exposure, slightly
    /// lifted blacks, controlled contrast, gentle saturation and a split tone (cool shadows, warm highlights) that the
    /// Frostline, the Veil and open rifts bend without replacing. The bloom threshold and the eye adaptation limits
    /// live here too, so neither pipeline carries its own copy of those numbers.
    /// </summary>
    public static class PostGrade
    {
        /// <summary>0 in the Outer City, 1 fully inside the Inner World (the Veil shift blends between them).</summary>
        public static float InnerWorld;
        /// <summary>0 in the desert and city, 1 deep in the Frostline (cool, slightly desaturated light).</summary>
        public static float Frost;
        /// <summary>0..1 pulse while standing near an open rift (violet fringing and a heavier vignette).</summary>
        public static float Rift;
        /// <summary>
        /// 0 above ground, 1 when the camera is underground (set by the post pass from WorldBounds): interiors get a
        /// little more eye adaptation headroom so a night cellar never crushes to black.
        /// </summary>
        public static float Underground;
        /// <summary>0 outdoors, 1 under a roof: the eye opens up further in a dim room (Look Revamp).</summary>
        public static float Indoors;
        /// <summary>
        /// 0 as always, 1 in the slow moment of a Slip: the world keeps only SlipSaturation of its colour (set by BattleFx on
        /// real time, eased in and out there). Both render paths read it through Compute.
        /// </summary>
        public static float Slip;
        /// <summary>The share of its colour the world keeps at Slip 1.</summary>
        public const float SlipSaturation = 0.675f;
        /// <summary>
        /// 0 as always, 1 while a pet stands in the field as its ancient sire: the light of the world sinks back, most by day, so
        /// that the crystal shines before it (set by BondSystem, eased in and out there).
        /// </summary>
        public static float Hush;
        /// <summary>The share of its light the picture keeps at Hush 1, by day and by night.</summary>
        public const float HushDay = 0.56f, HushNight = 0.88f;

        /// <summary>
        /// Linear scene colour is multiplied by this before the ACES curve. The fitted ACES curve (RRT and ODT) puts
        /// middle grey (0.18) at a dark 0.10 display linear; one stop of pre-exposure lifts it to the 0.27 the game
        /// was graded around, so the switch from the older luminance-only fit changed the tone of highlights and
        /// saturated colours (which now roll off and desaturate like film) but not the overall brightness.
        /// </summary>
        public const float AcesPreExposure = 2f;

        public static void ResetStatics()
        {
            InnerWorld = 0f;
            Frost = 0f;
            Rift = 0f;
            Underground = 0f;
            Indoors = 0f;
            Slip = 0f;
            Hush = 0f;
        }

        public struct Values
        {
            public float BloomIntensity;
            /// <summary>Linear scene brightness (before exposure) where bloom starts; the soft knee is half of it.</summary>
            public float BloomThreshold;
            public Color BloomTint;
            public float Exposure;
            public float Saturation;
            public float Contrast;
            public Color Lift;
            public Color Gain;
            /// <summary>Split tone, shadow side: added over the dark half of the tone range (cool by default).</summary>
            public Color ShadowTint;
            /// <summary>Split tone, highlight side: added over the bright half of the tone range (warm by default).</summary>
            public Color HighlightTint;
            public float Vignette;
            public float Chromatic;
            public float Grain;
            /// <summary>Eye adaptation target: log2 of the scene average the exposure steers toward.</summary>
            public float AdaptKey;
            /// <summary>Eye adaptation limits in EV (darkening at most AdaptMinEv, brightening at most AdaptMaxEv) and its strength 0..1.</summary>
            public float AdaptMinEv;
            public float AdaptMaxEv;
            public float AdaptStrength;
        }

        /// <summary>night: 0 day, 1 night (Atmosphere.NightFactor). quality: the graphics preset.</summary>
        public static Values Compute(float night, GraphicsPreset quality)
        {
            Values v;
            night = Mathf.Clamp01(night);
            float inner = Mathf.Clamp01(InnerWorld), frost = Mathf.Clamp01(Frost) * (1f - inner), rift = Mathf.Clamp01(Rift);
            float under = Mathf.Clamp01(Underground);
            bool chromatic = Settings.ChromaticAberration && quality >= GraphicsPreset.Medium;
            // Outer world (the Gothic Heart), H8S realism: grounded and moody by day (restrained colour, a lower
            // exposure that keeps sunlit stone out of the curve's shoulder, cool charcoal shadows under warm bronze
            // highlights), deep blue air and amber lanterns by night. Before H8S: exposure 0.98 and 1.1, saturation
            // 1.06 and 1.1, contrast 1.04 and 1.07, key 0.2 and 0.085, vignette 0.14 and 0.2, darkest adaptation -1.2.
            v.BloomIntensity = Mathf.Lerp(0.08f, 0.18f, night) * (quality == GraphicsPreset.Low ? 0.8f : 1f);
            // Only true emissives bloom (crystals, lanterns, abilities), never sunlit stone.
            v.BloomThreshold = Mathf.Lerp(1.1f, 0.95f, night);
            v.BloomTint = Color.Lerp(new Color(1f, 0.95f, 0.88f), new Color(0.95f, 0.9f, 1.05f), night);
            v.Exposure = Mathf.Lerp(0.84f, 1.0f, night) * Mathf.Pow(2f, Settings.Brightness);
            v.Saturation = Mathf.Lerp(1.03f, 0.98f, night);
            v.Contrast = Mathf.Lerp(1.15f, 1.1f, night);
            // Lifted blacks: the darkest tones sit a touch above pure black, in the palette's cool charcoal.
            v.Lift = Color.Lerp(new Color(0.0062f, 0.0068f, 0.0078f), new Color(0.008f, 0.011f, 0.022f), night);
            v.Gain = Color.Lerp(new Color(1.01f, 1f, 0.975f), new Color(1f, 0.99f, 1.03f), night);
            // Split tone: cool slate shadows, warm highlights; amber lantern highlights by night. Look Revamp keeps only a
            // hint of it by day: the full split turned dark cloth navy and the haze pink.
            v.ShadowTint = Color.Lerp(new Color(-0.003f, 0.000f, 0.005f), new Color(-0.004f, 0.002f, 0.012f), night);
            v.HighlightTint = Color.Lerp(new Color(0.006f, 0.005f, -0.006f), new Color(0.008f, 0.005f, 0f), night);
            v.Vignette = Mathf.Lerp(0.2f, 0.22f, night);
            v.Chromatic = chromatic ? 0.003f : 0f;
            v.Grain = Settings.FilmGrain ? Mathf.Lerp(0.012f, 0.02f, night) : 0f;
            // Night aims lower than day so it still feels like night, just readable. Partial strength keeps a dark
            // alley darker than a lit plaza instead of flattening everything to the same brightness. The darkest
            // adaptation reaches a little further so pale open ground no longer washes out (still about one stop).
            v.AdaptKey = Mathf.Log(Mathf.Lerp(0.15f, 0.075f, night), 2f);
            v.AdaptMinEv = -1.5f;
            v.AdaptMaxEv = Mathf.Max(Mathf.Lerp(0.6f, 2.4f, night), 2.4f * Mathf.Clamp01(Indoors)) + 0.6f * under;
            v.AdaptStrength = 0.75f;

            // Frostline: cooler gain, a touch less saturation, softer bloom on the snow.
            if (frost > 0f)
            {
                v.Gain = Color.Lerp(v.Gain, new Color(0.95f, 1f, 1.07f), frost);
                // Below the new day saturation, so the snow still reads a touch paler than the city (0.94 before H8S).
                v.Saturation = Mathf.Lerp(v.Saturation, 0.86f, frost);
                v.Lift = Color.Lerp(v.Lift, new Color(0.008f, 0.011f, 0.018f), frost);
                v.HighlightTint = Color.Lerp(v.HighlightTint, new Color(0f, 0.006f, 0.016f), frost);
                v.BloomIntensity *= Mathf.Lerp(1f, 0.85f, frost);
            }

            // Inner World: violet shadows, crimson highlights, harder contrast, lens fringing.
            if (inner > 0f)
            {
                // Supernatural but never a neon wash (1.22 before H8S).
                v.Saturation = Mathf.Lerp(v.Saturation, 0.96f, inner);
                v.Contrast = Mathf.Lerp(v.Contrast, 1.08f, inner);
                v.Lift = Color.Lerp(v.Lift, new Color(0.014f, 0.004f, 0.022f), inner);
                v.Gain = Color.Lerp(v.Gain, new Color(1.03f, 0.96f, 1.04f), inner);
                v.ShadowTint = Color.Lerp(v.ShadowTint, new Color(0.006f, 0f, 0.016f), inner);
                v.HighlightTint = Color.Lerp(v.HighlightTint, new Color(0.014f, -0.002f, 0.006f), inner);
                v.BloomIntensity *= Mathf.Lerp(1f, 1.25f, inner);
                v.BloomThreshold = Mathf.Lerp(v.BloomThreshold, 0.8f, inner);
                v.BloomTint = Color.Lerp(v.BloomTint, new Color(1.05f, 0.75f, 1.1f), inner);
                v.Vignette = Mathf.Lerp(v.Vignette, 0.3f, inner);
                if (chromatic) v.Chromatic = Mathf.Max(v.Chromatic, 0.012f * inner);
            }

            if (rift > 0f)
            {
                if (chromatic) v.Chromatic = Mathf.Max(v.Chromatic, 0.018f * rift);
                v.Vignette = Mathf.Max(v.Vignette, Mathf.Lerp(v.Vignette, 0.36f, rift));
                v.ShadowTint = Color.Lerp(v.ShadowTint, new Color(0.01f, 0f, 0.028f), rift * 0.6f);
            }
            // A Slip takes the colour out of the world last of all, whatever mood it is in.
            float slip = Mathf.Clamp01(Slip);
            if (slip > 0f) v.Saturation = Mathf.Lerp(v.Saturation, v.Saturation * SlipSaturation, slip);
            // Dusk falls round an ancient sire: less light, darker corners.
            float hush = Mathf.Clamp01(Hush);
            if (hush > 0f)
            {
                v.Exposure *= Mathf.Lerp(1f, Mathf.Lerp(HushDay, HushNight, night), hush);
                v.Vignette = Mathf.Lerp(v.Vignette, Mathf.Max(v.Vignette, 0.32f), hush);
            }
            return v;
        }

        // ------------------------------------------------------------------ the tone curve, in managed code

        /// <summary>
        /// The fitted ACES curve (RRT and ODT, sRGB in and out) the Built-in composite pass runs, in managed code
        /// for tests and offline fits. Takes linear scene colour already multiplied by exposure and AcesPreExposure
        /// and returns display linear colour 0..1.
        /// </summary>
        public static Vector3 AcesFitted(Vector3 c)
        {
            // sRGB to AP1 (with the RRT saturation step folded in), as in the reference fit.
            float r = 0.59719f * c.x + 0.35458f * c.y + 0.04823f * c.z;
            float g = 0.076f * c.x + 0.90834f * c.y + 0.01566f * c.z;
            float b = 0.0284f * c.x + 0.13383f * c.y + 0.83777f * c.z;
            r = RrtAndOdtFit(r);
            g = RrtAndOdtFit(g);
            b = RrtAndOdtFit(b);
            // AP1 to sRGB (with the ODT saturation step folded in).
            float x = 1.60475f * r - 0.53108f * g - 0.07367f * b;
            float y = -0.10208f * r + 1.10813f * g - 0.00605f * b;
            float z = -0.00327f * r - 0.07276f * g + 1.07602f * b;
            return new Vector3(Mathf.Clamp01(x), Mathf.Clamp01(y), Mathf.Clamp01(z));
        }

        /// <summary>The grey axis of AcesFitted (the matrices keep neutral colours neutral).</summary>
        public static float AcesFittedGrey(float v)
        {
            return Mathf.Clamp01(RrtAndOdtFit(v));
        }

        private static float RrtAndOdtFit(float v)
        {
            v = Mathf.Max(v, 0f);
            float a = v * (v + 0.0245786f) - 0.000090537f;
            float b = v * (0.983729f * v + 0.432951f) + 0.238081f;
            return a / b;
        }
    }
}
