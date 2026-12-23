using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a foot can land on.</summary>
    public enum StepGround { Paving, Metal, Wood, Grass, Sand, Snow, Wet, Crystal, Inside }

    /// <summary>How the foot lands.</summary>
    public enum StepGait { Walk, Run, Land }

    /// <summary>The small sounds that go with steps.</summary>
    public enum StepExtra { Cloth, Gear, Claw, Paw, Plate, Heavy }

    /// <summary>
    /// The rules of footsteps and their recipes, free of the engine: which ground is under a foot, when the foot touches it,
    /// how loud and how deep a step is by speed and weight, and how every one of them is made. Tested by LookStepTests.
    /// </summary>
    public static class LookStepRules
    {
        /// <summary>Different versions of every step, so two in a row are never the same.</summary>
        public const int Variations = 5;
        /// <summary>Versions of the small sounds.</summary>
        public const int ExtraVariations = 4;
        /// <summary>From this speed (metres a second) a step is a running step.</summary>
        public const float RunSpeed = 2.8f;
        /// <summary>The loudest a step of his own may be. Blows and shots start at twice that.</summary>
        public const float Loudest = 0.42f;

        /// <summary>
        /// The ground under a foot. Inside and the material of what he stands on come first, then the kind of land; rain makes
        /// a street wet, the Veil turns stone to crystal.
        /// </summary>
        public static StepGround GroundOf(ImpactSurface surface, GroundKind land, bool onLand, bool inside, float rain, bool veil)
        {
            switch (surface)
            {
                case ImpactSurface.Metal: return rain > 0.35f && !inside ? StepGround.Wet : StepGround.Metal;
                case ImpactSurface.Wood: return StepGround.Wood;
                case ImpactSurface.Crystal:
                case ImpactSurface.Glass: return StepGround.Crystal;
            }
            if (inside) return StepGround.Inside;
            if (onLand)
            {
                switch (land)
                {
                    case GroundKind.Snow: return StepGround.Snow;
                    case GroundKind.Sand: return StepGround.Sand;
                    case GroundKind.Grass: return StepGround.Grass;
                    case GroundKind.Water: return StepGround.Wet;
                }
            }
            if (surface == ImpactSurface.Dirt) return StepGround.Sand;
            if (rain > 0.25f) return StepGround.Wet;
            return veil ? StepGround.Crystal : StepGround.Paving;
        }

        /// <summary>True when a walk cycle (0 to 1, wraps) went over the mark between two frames: the moment a heel lands.</summary>
        public static bool Lands(float before, float now, float mark)
        {
            float moved = now - before;
            if (moved < -0.5f) moved += 1f;
            if (moved <= 0f || moved > 0.5f) return false;
            float to = mark - before;
            if (to < 0f) to += 1f;
            return to > 0f && to <= moved;
        }

        /// <summary>Walking or running step.</summary>
        public static StepGait Gait(float speed) { return speed < RunSpeed ? StepGait.Walk : StepGait.Run; }

        /// <summary>How loud a step is. Weight 1 is a grown person.</summary>
        public static float Volume(float speed, bool crouched, float weight)
        {
            float v = speed < RunSpeed ? Mathf.Lerp(0.13f, 0.2f, speed / RunSpeed) : Mathf.Lerp(0.26f, 0.38f, (speed - RunSpeed) / 5f);
            if (crouched) v *= 0.4f;
            return Mathf.Min(Loudest, v * Mathf.Lerp(1f, 1.25f, Mathf.InverseLerp(1f, 2.5f, weight)) * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.4f, 1f, weight)));
        }

        /// <summary>How loud he comes down, from the volume the game asks for (0.28 a hop, 0.6 a long fall).</summary>
        public static float Landing(float asked) { return Mathf.Clamp(asked * 0.62f, 0.14f, 0.38f); }

        /// <summary>Heavier bodies step deeper; roll (0 to 1) moves every step a little.</summary>
        public static float Pitch(float weight, float roll)
        {
            return Mathf.Clamp(Mathf.Pow(Mathf.Max(0.2f, weight), -0.22f), 0.68f, 1.3f) * (0.94f + 0.12f * Mathf.Clamp01(roll));
        }

        /// <summary>How far away a step can be heard, in metres.</summary>
        public static float Reach(float speed, float weight) { return (speed < RunSpeed ? 13f : 20f) * Mathf.Clamp(weight, 0.7f, 1.8f); }

        /// <summary>Cloth at a run; nothing below a jog.</summary>
        public static float Cloth(float speed, bool crouched) { return crouched ? 0f : 0.11f * Mathf.InverseLerp(3f, 7f, speed); }

        /// <summary>Another version than the last one.</summary>
        public static int Pick(int last, int count, float roll)
        {
            if (count <= 1) return 0;
            if (last < 0 || last >= count) return Mathf.Min(count - 1, (int)(Mathf.Clamp01(roll) * count));
            int i = Mathf.Min(count - 2, (int)(Mathf.Clamp01(roll) * (count - 1)));
            return i >= last ? i + 1 : i;
        }

        // ------------------------------------------------------------------ how they are made

        /// <summary>One step: the heel, then the toe, on the given ground.</summary>
        public static float[] Make(StepGround g, StepGait gait, int variation)
        {
            int seed = 7100 + (int)g * 100 + (int)gait * 30 + variation;
            float r = MathUtil.Hash01(seed, 1), r2 = MathUtil.Hash01(seed, 2);
            bool land = gait == StepGait.Land, run = gait == StepGait.Run;
            float[] b = AudioSynth.Buf(land ? 0.6f : (g == StepGround.Metal || g == StepGround.Crystal ? 0.42f : 0.32f));
            float gap = land ? 0.022f + 0.012f * r : (run ? 0.036f + 0.012f * r : 0.082f + 0.022f * r);
            // The body behind the foot.
            LookFoley.Thud(b, 0.001f, land ? 0.044f + 0.022f * r : (run ? 0.026f : 0.018f), land ? 80f + 26f * r2 : 118f + 14f * r2, land ? 38f + 14f * r : 62f, (land ? 1f : (run ? 0.62f : 0.4f)) * Body(g));
            Contact(b, g, 0f, 1f, false, seed);
            Contact(b, g, gap, land ? 0.8f : (run ? 0.62f : 0.5f + 0.12f * r2), true, seed + 7);
            if (land) LookFoley.Grains(b, 0.06f, 0.24f, g == StepGround.Inside || g == StepGround.Wood ? 5 : 11, 4200f, 700f, 0.22f, seed + 11);
            if (g == StepGround.Inside) LookFoley.Room(b, 0.2f);
            return LookFoley.Finish(b, (land ? 0.8f : (run ? 0.66f : 0.55f)) * Trim(g));
        }

        // Soft ground swallows the low knock.
        private static float Body(StepGround g)
        {
            switch (g)
            {
                case StepGround.Grass: return 0.6f;
                case StepGround.Sand: return 0.7f;
                case StepGround.Snow: return 0.8f;
                case StepGround.Wood: return 1.25f;
                case StepGround.Crystal: return 0.7f;
                default: return 1f;
            }
        }

        // Rustling grounds are as loud as a click at a lower peak.
        private static float Trim(StepGround g)
        {
            switch (g)
            {
                case StepGround.Grass: return 0.62f;
                case StepGround.Sand: return 0.6f;
                case StepGround.Snow: return 0.72f;
                case StepGround.Wet: return 0.85f;
                case StepGround.Metal: return 0.85f;
                default: return 1f;
            }
        }

        private static void Contact(float[] b, StepGround g, float t, float a, bool toe, int seed)
        {
            float r = MathUtil.Hash01(seed, 5);
            switch (g)
            {
                case StepGround.Metal:
                    AudioSynth.Noise(b, t, 0.05f, 0.8f * a, 0.0006f, 0.008f, 4200f, 300f, seed);
                    LookFoley.Modes(b, t, new[] { 236f, 418f, 731f, 1190f, 1840f }, new[] { 0.3f, 0.26f, 0.2f, 0.12f, 0.07f }, new[] { 0.07f, 0.06f, 0.045f, 0.03f, 0.02f }, a * (toe ? 0.6f : 1f), seed);
                    break;
                case StepGround.Wood:
                    AudioSynth.Noise(b, t, 0.05f, 0.75f * a, 0.0008f, 0.009f, 1900f, 140f, seed);
                    LookFoley.Modes(b, t, new[] { 128f, 214f, 372f }, new[] { 0.5f, 0.34f, 0.14f }, new[] { 0.042f, 0.032f, 0.02f }, a, seed);
                    if (toe && r > 0.6f) LookFoley.Sweep(b, t + 0.03f, 0.08f, 420f, 560f, 480f, 0.2f, 0.1f, seed + 1);
                    break;
                case StepGround.Grass:
                    AudioSynth.Noise(b, t, 0.13f, 0.5f * a, 0.009f, 0.03f, 3000f, 500f, seed);
                    LookFoley.Grains(b, t + 0.004f, 0.09f, 8, 5200f, 1500f, 0.4f * a, seed + 2);
                    break;
                case StepGround.Sand:
                    AudioSynth.Noise(b, t, 0.16f, 0.85f * a, 0.012f, 0.04f, 2100f, 260f, seed);
                    LookFoley.Grains(b, t + 0.012f, 0.08f, 7, 3600f, 900f, 0.32f * a, seed + 2);
                    break;
                case StepGround.Snow:
                    AudioSynth.Noise(b, t, 0.12f, 0.5f * a, 0.006f, 0.045f, 480f, 60f, seed, 0.6f);
                    LookFoley.Grains(b, t + 0.006f, 0.1f, toe ? 7 : 11, 5400f, 1300f, 0.62f * a, seed + 2);
                    break;
                case StepGround.Wet:
                    AudioSynth.Noise(b, t, 0.05f, 0.7f * a, 0.0008f, 0.009f, 3200f, 220f, seed);
                    AudioSynth.Noise(b, t + 0.004f, 0.16f, 0.36f * a, 0.008f, 0.034f, 6500f, 1300f, seed + 1);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = t + 0.03f + 0.045f * i + 0.02f * MathUtil.Hash01(seed, 20 + i), f = 760f + 620f * MathUtil.Hash01(seed, 30 + i);
                        AudioSynth.Tone(b, at, 0.035f, f, f * 1.7f, 0.1f * a, 0.002f, 0.008f, AudioSynth.Wave.Sine);
                    }
                    break;
                case StepGround.Crystal:
                    AudioSynth.Noise(b, t, 0.03f, 0.55f * a, 0.0005f, 0.006f, 7000f, 700f, seed);
                    LookFoley.Modes(b, t, new[] { 1284f, 1973f, 2890f, 4120f }, new[] { 0.2f, 0.15f, 0.1f, 0.05f }, new[] { 0.075f, 0.055f, 0.04f, 0.025f }, a * (toe ? 0.7f : 1f), seed);
                    if (toe) LookFoley.Grains(b, t + 0.01f, 0.08f, 4, 7500f, 2600f, 0.22f * a, seed + 2);
                    break;
                case StepGround.Inside:
                    AudioSynth.Noise(b, t, 0.05f, 0.85f * a, 0.001f, 0.01f, toe ? 1300f : 1800f, 130f, seed);
                    break;
                default:
                    AudioSynth.Noise(b, t, 0.05f, 0.95f * a, 0.0006f, toe ? 0.012f : 0.0085f, toe ? 2500f : 3300f, 220f, seed);
                    LookFoley.Grains(b, t + 0.01f, 0.05f, 4, 5200f, 1500f, 0.2f * a, seed + 2);
                    break;
            }
        }

        /// <summary>Cloth, gear, claws, paws, armour plates and the thump of something heavy.</summary>
        public static float[] MakeExtra(StepExtra e, int variation)
        {
            int seed = 8800 + (int)e * 50 + variation;
            float r = MathUtil.Hash01(seed, 1);
            float[] b;
            switch (e)
            {
                case StepExtra.Cloth:
                    b = AudioSynth.Buf(0.24f);
                    LookFoley.Sweep(b, 0f, 0.13f + 0.05f * r, 900f, 1700f + 500f * r, 1000f, 1.5f, 0.6f, seed);
                    LookFoley.Sweep(b, 0.07f, 0.12f, 1500f, 2300f, 1300f, 1.6f, 0.3f, seed + 1);
                    return LookFoley.Finish(b, 0.45f);
                case StepExtra.Gear:
                    b = AudioSynth.Buf(0.22f);
                    LookFoley.Modes(b, 0.004f, new[] { 1720f, 2640f, 3910f }, new[] { 0.3f, 0.24f, 0.14f }, new[] { 0.022f, 0.016f, 0.011f }, 1f, seed);
                    LookFoley.Modes(b, 0.05f + 0.03f * r, new[] { 1480f, 2310f, 3400f }, new[] { 0.2f, 0.16f, 0.1f }, new[] { 0.018f, 0.014f, 0.01f }, 1f, seed + 1);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.25f, 0.002f, 0.012f, 2600f, 400f, seed + 2);
                    return LookFoley.Finish(b, 0.4f);
                case StepExtra.Claw:
                    b = AudioSynth.Buf(0.16f);
                    for (int i = 0; i < 3; i++)
                    {
                        float t = 0.002f + i * (0.009f + 0.008f * MathUtil.Hash01(seed, 40 + i));
                        LookFoley.Modes(b, t, new[] { 1950f, 3150f, 4700f }, new[] { 0.3f, 0.26f, 0.18f }, new[] { 0.006f, 0.005f, 0.004f }, 1f - 0.22f * i, seed + i);
                    }
                    AudioSynth.Noise(b, 0f, 0.04f, 0.2f, 0.001f, 0.007f, 1500f, 180f, seed + 5);
                    return LookFoley.Finish(b, 0.4f);
                case StepExtra.Paw:
                    b = AudioSynth.Buf(0.16f);
                    AudioSynth.Noise(b, 0f, 0.09f, 0.6f, 0.004f, 0.02f, 900f, 90f, seed);
                    LookFoley.Thud(b, 0f, 0.018f, 130f, 80f, 0.5f);
                    return LookFoley.Finish(b, 0.4f);
                case StepExtra.Plate:
                    b = AudioSynth.Buf(0.34f);
                    LookFoley.Modes(b, 0f, new[] { 640f, 1130f, 1790f, 2680f }, new[] { 0.36f, 0.3f, 0.2f, 0.12f }, new[] { 0.05f, 0.036f, 0.025f, 0.016f }, 1f, seed);
                    LookFoley.Modes(b, 0.045f + 0.03f * r, new[] { 720f, 1250f, 2040f }, new[] { 0.24f, 0.2f, 0.12f }, new[] { 0.04f, 0.03f, 0.02f }, 0.8f, seed + 1);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.4f, 0.0008f, 0.009f, 3600f, 500f, seed + 2);
                    return LookFoley.Finish(b, 0.5f);
                default:
                    b = AudioSynth.Buf(0.5f);
                    LookFoley.Thud(b, 0f, 0.08f, 84f + 10f * r, 38f, 1f);
                    AudioSynth.Noise(b, 0f, 0.16f, 0.5f, 0.002f, 0.035f, 700f, 40f, seed);
                    LookFoley.Grains(b, 0.05f, 0.2f, 7, 2600f, 400f, 0.2f, seed + 1);
                    return LookFoley.Finish(b, 0.75f);
            }
        }
    }
}
