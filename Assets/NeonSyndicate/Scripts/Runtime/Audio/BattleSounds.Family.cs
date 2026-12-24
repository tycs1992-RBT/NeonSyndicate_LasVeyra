using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The six sounds every crystal family has of its own: one of them is enough to know the family with closed eyes.</summary>
    public enum FamilySound
    {
        /// <summary>The arm moves through the air.</summary>
        Swing,
        /// <summary>A light hit lands (0.12 to 0.25 s).</summary>
        Light,
        /// <summary>A heavy hit lands (0.35 to 0.6 s).</summary>
        Heavy,
        /// <summary>A held blow gathers: it rises until it is let go.</summary>
        Charge,
        /// <summary>The special of the off hand, or a burst.</summary>
        Special,
        /// <summary>A body of crystal breaks (0.5 to 0.9 s).</summary>
        Shatter
    }

    /// <summary>
    /// The voices of the four families, as plain sample maths. Ember is coal: a soft front, a low roar and crackle that
    /// lingers. Storm is a whip: the snap comes first, then tight tearing and a hiss, and it is gone at once. Void draws a
    /// breath, is silent, and then a stone falls into a well. Glass is a clear rim that rings, with a scatter of splinters.
    /// Every sound is built from a tone part and a noise part, so that the share of noise can be measured exactly.
    /// </summary>
    public static partial class BattleSounds
    {
        /// <summary>How many family sounds there are, and how many variations of each (by seed and pitch).</summary>
        public const int FamilyKinds = 6, Variants = 3;

        private static readonly float[] FamilyLength =
        {
            // Ember, Storm, Void, Glass
            0.30f, 0.20f, 0.32f, 0.28f, // Swing
            0.22f, 0.14f, 0.25f, 0.25f, // Light
            0.55f, 0.38f, 0.60f, 0.58f, // Heavy
            0.85f, 0.80f, 0.85f, 0.85f, // Charge
            0.80f, 0.60f, 0.90f, 0.80f, // Special
            0.80f, 0.55f, 0.90f, 0.85f  // Shatter
        };

        /// <summary>How loud each kind is made, in decibels as the ear weighs it (see <see cref="Loudness"/>): the same for all four families.</summary>
        private static readonly float[] FamilyLevel = { -27f, -23f, -20.5f, -24f, -20.5f, -20.5f };

        /// <summary>The length of a family sound in seconds.</summary>
        public static float FamilySeconds(FamilySound what, WarFamily f)
        {
            return FamilyLength[Mathf.Clamp((int)what, 0, FamilyKinds - 1) * Families + ((int)f & 3)];
        }

        /// <summary>The recipe of a family sound. Variation 0, 1 or 2 changes the seed of every grain and the pitch a little.</summary>
        public static float[] MakeFamily(FamilySound what, WarFamily f, int variant)
        {
            float[] tone, noise;
            return MakeFamily(what, f, variant, out tone, out noise);
        }

        /// <summary>The same, and hands out the tone part and the noise part (before the last gain) for measuring.</summary>
        public static float[] MakeFamily(FamilySound what, WarFamily f, int variant, out float[] tone, out float[] noise)
        {
            int kind = Mathf.Clamp((int)what, 0, FamilyKinds - 1), fam = (int)f & 3, v = ((variant % Variants) + Variants) % Variants;
            float seconds = FamilyLength[kind * Families + fam];
            tone = AudioSynth.Buf(seconds);
            noise = AudioSynth.Buf(seconds);
            float p = v == 0 ? 1f : v == 1 ? 0.94f : 1.07f;
            int s = 7000 + kind * 400 + fam * 100 + v * 37;
            switch (fam)
            {
                case 0: EmberVoice((FamilySound)kind, tone, noise, p, s); break;
                case 1: StormVoice((FamilySound)kind, tone, noise, p, s); break;
                case 2:
                    VoidVoice((FamilySound)kind, tone, noise, p, s);
                    // Void swallows sound: nothing bright is left of it.
                    AudioSynth.LowPass(tone, 1800f);
                    AudioSynth.LowPass(noise, 1800f);
                    break;
                default: GlassVoice((FamilySound)kind, tone, noise, p, s); break;
            }
            float[] b = new float[tone.Length];
            for (int i = 0; i < b.Length; i++) b[i] = tone[i] + noise[i];
            Finish(b, FamilyLevel[kind], 0.0004f, 0.006f);
            return b;
        }

        // ------------------------------------------------------------------ Ember: coal, crackle, a low roar

        private static void EmberVoice(FamilySound what, float[] t, float[] n, float p, int s)
        {
            switch (what)
            {
                case FamilySound.Swing:
                    AudioSynth.Noise(n, 0f, 0.30f, 0.55f, 0.11f, 0.07f, 1700f * p, 260f, s, 0.5f);
                    AudioSynth.Noise(n, 0.03f, 0.25f, 0.25f, 0.10f, 0.05f, 700f * p, 90f, s + 1, 0.8f);
                    AudioSynth.Tone(t, 0f, 0.28f, 62f * p, 104f * p, 0.16f, 0.12f, 0.07f, AudioSynth.Wave.Saw);
                    Crackle(n, 0.05f, 0.22f, 5, 0.26f, s + 10);
                    break;
                case FamilySound.Light:
                    AudioSynth.Noise(n, 0f, 0.07f, 0.90f, 0.012f, 0.022f, 2600f * p, 220f, s, 0.3f);
                    AudioSynth.Tone(t, 0f, 0.16f, 170f * p, 62f * p, 0.30f, 0.014f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(n, 0.01f, 0.20f, 0.38f, 0.02f, 0.06f, 1100f * p, 110f, s + 1, 0.7f);
                    Crackle(n, 0.04f, 0.15f, 4, 0.30f, s + 10);
                    break;
                case FamilySound.Heavy:
                    AudioSynth.Noise(n, 0f, 0.10f, 1.0f, 0.02f, 0.035f, 2400f * p, 180f, s, 0.3f);
                    AudioSynth.Tone(t, 0f, 0.42f, 135f * p, 44f * p, 0.40f, 0.022f, 0.13f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0f, 0.30f, 68f * p, 52f * p, 0.13f, 0.03f, 0.10f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(n, 0.015f, 0.52f, 0.50f, 0.03f, 0.17f, 1300f * p, 100f, s + 1, 0.7f);
                    Crackle(n, 0.06f, 0.42f, 9, 0.32f, s + 10);
                    break;
                case FamilySound.Charge:
                    AudioSynth.Noise(n, 0f, 0.85f, 0.55f, 0.80f, 0.02f, 1500f * p, 110f, s, 0.7f);
                    AudioSynth.Noise(n, 0.30f, 0.55f, 0.30f, 0.51f, 0.02f, 2600f * p, 400f, s + 1, 0.3f);
                    AudioSynth.Tone(t, 0f, 0.85f, 55f * p, 150f * p, 0.30f, 0.78f, 0.02f, AudioSynth.Wave.Saw);
                    for (int i = 0; i < 11; i++)
                    {
                        float at = 0.80f * Mathf.Sqrt((i + Jit(s, i)) / 11f);
                        AudioSynth.Noise(n, at, 0.016f, 0.10f + 0.025f * i, 0.0006f, 0.005f, 0f, 1500f + 900f * Jit(s + 1, i), s + 20 + i, 0f);
                    }
                    break;
                case FamilySound.Special:
                    AudioSynth.Noise(n, 0f, 0.12f, 1.0f, 0.018f, 0.04f, 3000f * p, 200f, s, 0.2f);
                    AudioSynth.Tone(t, 0f, 0.60f, 120f * p, 38f * p, 0.40f, 0.02f, 0.20f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0f, 0.50f, 80f * p, 160f * p, 0.13f, 0.15f, 0.12f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(n, 0.02f, 0.76f, 0.60f, 0.05f, 0.24f, 1500f * p, 100f, s + 1, 0.7f);
                    AudioSynth.Noise(n, 0.08f, 0.50f, 0.25f, 0.12f, 0.14f, 3200f * p, 700f, s + 2, 0.2f);
                    Crackle(n, 0.07f, 0.66f, 12, 0.32f, s + 10);
                    break;
                default:
                    // Hot stone cracks, lumps of coal fall, the embers hiss out.
                    AudioSynth.Noise(n, 0f, 0.06f, 1.0f, 0.012f, 0.016f, 3400f * p, 300f, s, 0.2f);
                    AudioSynth.Tone(t, 0f, 0.45f, 125f * p, 40f * p, 0.30f, 0.016f, 0.14f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 7; i++)
                    {
                        float at = 0.07f + 0.50f * (i + Jit(s, i)) / 7f, loud = 0.30f - 0.03f * i;
                        AudioSynth.Tone(t, at, 0.07f, (240f + 260f * Jit(s + 1, i)) * p, 90f * p, loud * 0.5f, 0.002f, 0.02f, AudioSynth.Wave.Sine);
                        AudioSynth.Noise(n, at, 0.04f, loud * 1.4f, 0.001f, 0.011f, 2400f, 400f, s + 20 + i, 0.2f);
                    }
                    AudioSynth.Noise(n, 0.03f, 0.75f, 0.34f, 0.03f, 0.22f, 1700f * p, 450f, s + 1, 0.4f);
                    Crackle(n, 0.10f, 0.60f, 10, 0.24f, s + 40);
                    break;
            }
        }

        /// <summary>Coal that spits: short dry grains at uneven moments, each a little quieter than the last.</summary>
        private static void Crackle(float[] n, float start, float span, int count, float loud, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float at = start + span * (i + Jit(seed, i)) / count;
                float amp = loud * (0.6f + 0.4f * Jit(seed + 1, i)) * (1f - 0.5f * i / count);
                AudioSynth.Noise(n, at, 0.008f + 0.010f * Jit(seed + 2, i), amp, 0.0006f, 0.003f + 0.003f * Jit(seed + 3, i), 0f, 1400f + 1200f * Jit(seed + 4, i), seed + 10 + i, 0f);
            }
        }

        // ------------------------------------------------------------------ Storm: a whip crack, tight tearing, ozone hiss

        private static void StormVoice(FamilySound what, float[] t, float[] n, float p, int s)
        {
            switch (what)
            {
                case FamilySound.Swing:
                    Snap(n, 0f, 0.90f, s);
                    Tear(n, 0.003f, 0.17f, 0.36f, 150f * p, 260f * p, 1600f, 0.03f, 0.05f, s + 1);
                    AudioSynth.Tone(t, 0f, 0.16f, 1900f * p, 3300f * p, 0.12f, 0.02f, 0.05f, AudioSynth.Wave.Saw, 70f, 0.05f);
                    AudioSynth.Noise(n, 0.01f, 0.19f, 0.18f, 0.04f, 0.06f, 0f, 5200f, s + 2, 0f);
                    break;
                case FamilySound.Light:
                    Snap(n, 0f, 1.0f, s);
                    // One flicker after the crack, never at the same moment twice.
                    Snap(n, 0.032f + 0.03f * Jit(s, 0), 0.50f, s + 3);
                    Tear(n, 0.004f, 0.10f, 0.50f, 120f * p, 120f * p, 1500f, 0.001f, 0.03f, s + 1);
                    AudioSynth.Tone(t, 0f, 0.07f, 2900f * p, 1300f * p, 0.24f, 0.0006f, 0.02f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(n, 0.005f, 0.13f, 0.20f, 0.002f, 0.04f, 0f, 5000f, s + 2, 0f);
                    break;
                case FamilySound.Heavy:
                    Snap(n, 0f, 1.0f, s);
                    Snap(n, 0.034f, 0.60f, s + 3);
                    Tear(n, 0.004f, 0.07f, 0.60f, 84f * p, 70f * p, 1400f, 0.001f, 0.022f, s + 1);
                    AudioSynth.Tone(t, 0f, 0.16f, 3300f * p, 800f * p, 0.22f, 0.0006f, 0.045f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(t, 0f, 0.12f, 170f * p, 70f * p, 0.30f, 0.001f, 0.035f, AudioSynth.Wave.Sine);
                    // It flickers three times and is gone within 0.15 s; only a thin hiss is left.
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.06f + 0.042f * i + 0.008f * Jit(s, i);
                        Snap(n, at, 0.55f - 0.12f * i, s + 8 + i);
                        Tear(n, at, 0.025f, 0.60f - 0.12f * i, 210f * p, 210f * p, 2200f, 0.001f, 0.010f, s + 5 + i);
                    }
                    AudioSynth.Noise(n, 0.01f, 0.36f, 0.12f, 0.003f, 0.07f, 0f, 5000f, s + 2, 0f);
                    break;
                case FamilySound.Charge:
                    // On in one frame: the level stays, the tearing gets faster and the whine climbs.
                    Snap(n, 0f, 1.0f, s);
                    Tear(n, 0.004f, 0.79f, 0.34f, 28f * p, 230f * p, 1500f, 0.002f, 0f, s + 1);
                    AudioSynth.Tone(t, 0f, 0.80f, 500f * p, 3400f * p, 0.13f, 0.003f, 0f, AudioSynth.Wave.Saw, 45f, 0.06f);
                    AudioSynth.Noise(n, 0f, 0.80f, 0.10f, 0.003f, 0f, 0f, 5200f, s + 2, 0f);
                    break;
                case FamilySound.Special:
                    Snap(n, 0f, 1.0f, s);
                    Snap(n, 0.028f, 0.70f, s + 3);
                    Snap(n, 0.070f, 0.50f, s + 4);
                    Tear(n, 0.004f, 0.10f, 0.60f, 95f * p, 60f * p, 1300f, 0.001f, 0.03f, s + 1);
                    AudioSynth.Tone(t, 0f, 0.26f, 3600f * p, 600f * p, 0.22f, 0.0006f, 0.06f, AudioSynth.Wave.Saw, 90f, 0.08f);
                    AudioSynth.Tone(t, 0f, 0.14f, 190f * p, 60f * p, 0.32f, 0.001f, 0.04f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.11f + 0.055f * i + 0.01f * Jit(s, i);
                        Snap(n, at, 0.60f - 0.12f * i, s + 8 + i);
                        Tear(n, at, 0.03f, 0.65f - 0.12f * i, 230f * p, 230f * p, 2200f, 0.001f, 0.012f, s + 5 + i);
                    }
                    AudioSynth.Noise(n, 0.01f, 0.58f, 0.13f, 0.003f, 0.10f, 0f, 5000f, s + 2, 0f);
                    break;
                default:
                    // The needles snap outward one after the other, each with a short arc.
                    Snap(n, 0f, 1.0f, s);
                    AudioSynth.Tone(t, 0f, 0.10f, 2600f * p, 900f * p, 0.22f, 0.0006f, 0.03f, AudioSynth.Wave.Saw);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.02f + 0.30f * (i + Jit(s, i)) / 8f;
                        Snap(n, at, 0.60f - 0.05f * i, s + 10 + i);
                        AudioSynth.Tone(t, at, 0.025f, (1400f + 1400f * Jit(s + 1, i)) * p, 500f * p, 0.20f - 0.015f * i, 0.0005f, 0.008f, AudioSynth.Wave.Saw);
                    }
                    Tear(n, 0.004f, 0.30f, 0.35f, 140f * p, 90f * p, 1800f, 0.001f, 0.09f, s + 1);
                    AudioSynth.Noise(n, 0.02f, 0.51f, 0.22f, 0.003f, 0.14f, 0f, 5000f, s + 2, 0f);
                    break;
            }
        }

        /// <summary>The dry snap of a whip: three thousandths of a second of bright noise.</summary>
        private static void Snap(float[] n, float at, float loud, int seed)
        {
            AudioSynth.Noise(n, at, 0.012f, loud, 0.0004f, 0.0028f, 0f, 1900f, seed, 0f);
        }

        /// <summary>
        /// Electric tearing: bright noise chopped into short bursts, many each second. The rate runs from hz0 to hz1.
        /// A decay of 0 holds the level until the end.
        /// </summary>
        private static void Tear(float[] n, float start, float dur, float amp, float hz0, float hz1, float hpHz, float attack, float decay, int seed)
        {
            int s0 = (int)(start * AudioSynth.Rate), count = (int)(dur * AudioSynth.Rate);
            float hpA = 1f - Mathf.Exp(-2f * Mathf.PI * hpHz / AudioSynth.Rate), low = 0f, phase = 0f;
            uint r = unchecked((uint)seed * 2654435761u + 1u);
            for (int i = 0; i < count; i++)
            {
                int idx = s0 + i;
                r ^= r << 13; r ^= r >> 17; r ^= r << 5;
                float x = (r & 0xFFFFFF) / 8388608f - 1f;
                low += hpA * (x - low);
                float y = x - low;
                float k = count > 1 ? i / (float)(count - 1) : 0f, time = i / (float)AudioSynth.Rate;
                phase += Mathf.Lerp(hz0, hz1, k) / AudioSynth.Rate;
                phase -= Mathf.Floor(phase);
                float gate = phase < 0.3f ? 1f : 0.06f;
                float env = attack > 0f ? Mathf.Clamp01(time / attack) : 1f;
                if (decay > 0f && time > attack) env *= Mathf.Exp(-(time - attack) / decay);
                env *= Mathf.Clamp01((dur - time) / 0.005f);
                if (idx >= 0 && idx < n.Length) n[idx] += y * gate * env * amp;
            }
        }

        // ------------------------------------------------------------------ Void: a breath in, silence, a stone in a well

        private static void VoidVoice(FamilySound what, float[] t, float[] n, float p, int s)
        {
            switch (what)
            {
                case FamilySound.Swing:
                    Breath(n, 0f, 0.22f, 0.50f, p, s);
                    AudioSynth.Tone(t, 0f, 0.22f, 58f * p, 112f * p, 0.50f, 0.20f, 0.004f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0f, 0.22f, 174f * p, 330f * p, 0.22f, 0.20f, 0.004f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.245f, 0.07f, 150f * p, 60f * p, 0.40f, 0.002f, 0.02f, AudioSynth.Wave.Sine);
                    break;
                case FamilySound.Light:
                    Breath(n, 0f, 0.07f, 0.34f, p, s);
                    AudioSynth.Tone(t, 0f, 0.07f, 60f * p, 95f * p, 0.12f, 0.065f, 0.003f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.085f, 0.16f, 165f * p, 46f * p, 0.55f, 0.002f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.085f, 0.12f, 88f * p, 60f * p, 0.25f, 0.003f, 0.04f, AudioSynth.Wave.Triangle);
                    Stone(t, n, 0.085f, 350f * p, 0.90f, s + 1);
                    Stone(t, n, 0.165f, 300f * p, 0.22f, s + 2);
                    break;
                case FamilySound.Heavy:
                    Breath(n, 0f, 0.08f, 0.40f, p, s);
                    AudioSynth.Tone(t, 0f, 0.08f, 55f * p, 100f * p, 0.16f, 0.075f, 0.003f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.10f, 0.48f, 150f * p, 30f * p, 0.45f, 0.002f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.10f, 0.30f, 75f * p, 48f * p, 0.28f, 0.004f, 0.10f, AudioSynth.Wave.Triangle);
                    Stone(t, n, 0.10f, 330f * p, 0.95f, s + 1);
                    Stone(t, n, 0.26f, 280f * p, 0.50f, s + 2);
                    Stone(t, n, 0.42f, 240f * p, 0.28f, s + 3);
                    AudioSynth.Noise(n, 0.10f, 0.40f, 0.20f, 0.003f, 0.12f, 450f, 50f, s + 4, 0.8f);
                    break;
                case FamilySound.Charge:
                    // The breath grows and the note sinks; it ends cut off, and that silence comes before the blow.
                    Breath(n, 0f, 0.84f, 0.50f, p, s);
                    AudioSynth.Tone(t, 0f, 0.84f, 96f * p, 42f * p, 0.70f, 0.80f, 0.004f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0f, 0.84f, 290f * p, 180f * p, 0.42f, 0.80f, 0.004f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0f, 0.84f, 48f * p, 48f * p, 0.30f, 0.80f, 0.004f, AudioSynth.Wave.Triangle, 5f, 0.03f);
                    break;
                case FamilySound.Special:
                    Breath(n, 0f, 0.30f, 0.45f, p, s);
                    AudioSynth.Tone(t, 0f, 0.30f, 50f * p, 120f * p, 0.30f, 0.28f, 0.004f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.38f, 0.50f, 135f * p, 26f * p, 0.45f, 0.002f, 0.18f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0.38f, 0.30f, 70f * p, 44f * p, 0.30f, 0.004f, 0.10f, AudioSynth.Wave.Triangle);
                    Stone(t, n, 0.38f, 340f * p, 0.95f, s + 1);
                    Stone(t, n, 0.52f, 290f * p, 0.50f, s + 2);
                    Stone(t, n, 0.66f, 250f * p, 0.28f, s + 3);
                    Stone(t, n, 0.78f, 215f * p, 0.14f, s + 4);
                    AudioSynth.Noise(n, 0.38f, 0.45f, 0.22f, 0.003f, 0.14f, 450f, 50f, s + 5, 0.8f);
                    break;
                default:
                    // The body shrinks with a breath, then falls straight down as blocks; the last one lands deep in the well.
                    Breath(n, 0f, 0.08f, 0.30f, p, s);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.095f + 0.60f * (i + 0.6f * Jit(s, i)) / 6f;
                        AudioSynth.Tone(t, at, 0.14f, (120f + 70f * Jit(s + 1, i)) * p, 50f * p, 0.40f - 0.05f * i, 0.002f, 0.04f, AudioSynth.Wave.Sine);
                        Stone(t, n, at, (270f + 150f * Jit(s + 2, i)) * p, 0.85f - 0.10f * i, s + 10 + i);
                    }
                    AudioSynth.Tone(t, 0.72f, 0.17f, 72f * p, 34f * p, 0.40f, 0.004f, 0.06f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(n, 0.095f, 0.60f, 0.20f, 0.004f, 0.20f, 500f, 50f, s + 9, 0.8f);
                    break;
            }
        }

        /// <summary>Air drawn in: dark noise that grows and is cut off.</summary>
        private static void Breath(float[] n, float at, float dur, float loud, float p, int seed)
        {
            AudioSynth.Noise(n, at, dur, loud, dur * 0.94f, 0.004f, 800f * p, 70f, seed, 0.8f);
        }

        /// <summary>A stone knocks against the wall of a well: a short hollow note, the ring of the shaft and a dull touch.</summary>
        private static void Stone(float[] t, float[] n, float at, float hz, float loud, int seed)
        {
            AudioSynth.Tone(t, at, 0.11f, hz, hz * 0.72f, loud, 0.0015f, 0.028f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(t, at, 0.06f, hz * 2.3f, hz * 1.9f, loud * 0.35f, 0.001f, 0.012f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(t, at, 0.14f, hz * 1.5f, hz * 1.32f, loud * 0.40f, 0.002f, 0.04f, AudioSynth.Wave.Sine);
            AudioSynth.Noise(n, at, 0.03f, loud * 0.5f, 0.001f, 0.008f, 900f, 120f, seed, 0.5f);
        }

        // ------------------------------------------------------------------ Glass: clear rims, ice, a scatter of splinters

        private static void GlassVoice(FamilySound what, float[] t, float[] n, float p, int s)
        {
            switch (what)
            {
                case FamilySound.Swing:
                    AudioSynth.Tone(t, 0f, 0.26f, 2500f * p, 4300f * p, 0.30f, 0.07f, 0.06f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(t, 0f, 0.26f, 3760f * p, 6450f * p, 0.12f, 0.07f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(n, 0f, 0.26f, 0.05f, 0.08f, 0.06f, 0f, 6000f, s, 0f);
                    Splinter(t, 0.17f, 5600f * p, 0.25f);
                    Splinter(t, 0.20f, 7000f * p, 0.15f);
                    break;
                case FamilySound.Light:
                    Tick(n, 0f, 0.50f, s);
                    Rim(t, 0f, 2637f * p, 0.50f, 0.05f);
                    Rim(t, 0.018f, 3951f * p, 0.30f, 0.04f);
                    for (int i = 0; i < 3; i++) Splinter(t, 0.04f + 0.10f * (i + Jit(s, i)) / 3f, (4200f + 3200f * Jit(s + 1, i)) * p, 0.22f - 0.04f * i);
                    break;
                case FamilySound.Heavy:
                    Tick(n, 0f, 0.50f, s);
                    Tick(n, 0.012f, 0.30f, s + 1);
                    AudioSynth.Tone(t, 0f, 0.20f, 523f * p, 515f * p, 0.20f, 0.001f, 0.05f, AudioSynth.Wave.Sine);
                    Rim(t, 0f, 1568f * p, 0.45f, 0.11f);
                    Rim(t, 0.010f, 2093f * p, 0.40f, 0.10f);
                    Rim(t, 0.030f, 3136f * p, 0.28f, 0.08f);
                    for (int i = 0; i < 8; i++) Splinter(t, 0.08f + 0.36f * (i + Jit(s, i)) / 8f, (3600f + 3800f * Jit(s + 1, i)) * p, 0.30f - 0.025f * i);
                    AudioSynth.Noise(n, 0.02f, 0.30f, 0.04f, 0.002f, 0.08f, 0f, 5500f, s + 2, 0f);
                    break;
                case FamilySound.Charge:
                    // Rims struck one after the other, each a step higher and louder, and one glint at the top.
                    AudioSynth.Tone(t, 0f, 0.70f, 1568f * p, 3136f * p, 0.22f, 0.66f, 0.04f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 6; i++) Rim(t, 0.68f * i / 6f, 1047f * p * Mathf.Pow(1.189f, i), 0.08f + 0.05f * i, 0.05f);
                    Rim(t, 0.70f, 3136f * p, 0.50f, 0.03f);
                    AudioSynth.Noise(n, 0f, 0.70f, 0.04f, 0.66f, 0.03f, 0f, 6000f, s, 0f);
                    break;
                case FamilySound.Special:
                    // One glint runs along the edge, then the pane bursts into a chord and a rain of splinters.
                    AudioSynth.Tone(t, 0f, 0.12f, 1800f * p, 5400f * p, 0.26f, 0.10f, 0.01f, AudioSynth.Wave.Sine);
                    Tick(n, 0.12f, 0.50f, s);
                    Rim(t, 0.12f, 1568f * p, 0.45f, 0.10f);
                    Rim(t, 0.13f, 2349f * p, 0.40f, 0.09f);
                    Rim(t, 0.15f, 3136f * p, 0.30f, 0.08f);
                    for (int i = 0; i < 10; i++) Splinter(t, 0.19f + 0.50f * (i + Jit(s, i)) / 10f, (3600f + 3800f * Jit(s + 1, i)) * p, 0.24f - 0.017f * i);
                    break;
                default:
                    // Ice cracks three times in a blink, panes clink as they tip over, splinters tinkle down.
                    Tick(n, 0f, 0.60f, s);
                    Tick(n, 0.009f, 0.45f, s + 1);
                    Tick(n, 0.021f, 0.30f, s + 2);
                    Rim(t, 0f, 1397f * p, 0.40f, 0.06f);
                    Rim(t, 0.005f, 2093f * p, 0.35f, 0.05f);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.03f + 0.45f * (i + Jit(s, i)) / 6f, hz = (900f + 800f * Jit(s + 1, i)) * p;
                        AudioSynth.Tone(t, at, 0.09f, hz, hz, 0.30f - 0.03f * i, 0.0006f, 0.02f, AudioSynth.Wave.Sine);
                        Tick(n, at, 0.20f, s + 10 + i);
                    }
                    for (int i = 0; i < 16; i++)
                        Splinter(t, 0.02f + 0.68f * Mathf.Pow((i + Jit(s + 2, i)) / 16f, 1.3f), (2800f + 5200f * Jit(s + 3, i)) * p, 0.30f - 0.014f * i);
                    AudioSynth.Noise(n, 0.01f, 0.50f, 0.05f, 0.002f, 0.15f, 0f, 5000f, s + 5, 0f);
                    break;
            }
        }

        /// <summary>The rim of a glass, struck: three clear partials that are not in tune, the high ones die first.</summary>
        private static void Rim(float[] t, float at, float hz, float loud, float ring)
        {
            AudioSynth.Tone(t, at, ring * 4.5f, hz, hz, loud, 0.0008f, ring, AudioSynth.Wave.Sine);
            AudioSynth.Tone(t, at, ring * 3.2f, hz * 2.32f, hz * 2.32f, loud * 0.50f, 0.0008f, ring * 0.6f, AudioSynth.Wave.Sine);
            if (hz * 4.25f < 9800f) AudioSynth.Tone(t, at, ring * 2f, hz * 4.25f, hz * 4.25f, loud * 0.25f, 0.0006f, ring * 0.35f, AudioSynth.Wave.Sine);
        }

        /// <summary>One splinter touches the floor: a very short, very high note.</summary>
        private static void Splinter(float[] t, float at, float hz, float loud)
        {
            AudioSynth.Tone(t, at, 0.06f, hz, hz * 1.01f, Mathf.Max(0.02f, loud), 0.0005f, 0.012f, AudioSynth.Wave.Sine);
        }

        /// <summary>The tick of a crack in ice.</summary>
        private static void Tick(float[] n, float at, float loud, int seed)
        {
            AudioSynth.Noise(n, at, 0.006f, loud, 0.0003f, 0.0015f, 0f, 3500f, seed, 0f);
        }

        // ------------------------------------------------------------------ shared maths

        /// <summary>A number from 0 to 1 that depends only on a seed and an index: the place and pitch of a grain.</summary>
        internal static float Jit(int seed, int i)
        {
            unchecked
            {
                uint h = (uint)seed * 73856093u ^ (uint)i * 19349663u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; h *= 0x27d4eb2du; h ^= h >> 13;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>
        /// How loud a clip is for the ear, in decibels below full scale: the loudest tenth of a second, after two gentle
        /// high passes at 300 Hz that stand for the ear hearing deep notes far more weakly than high ones.
        /// </summary>
        public static float Loudness(float[] b)
        {
            int window = AudioSynth.Rate / 10;
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * 300f / AudioSynth.Rate), low1 = 0f, low2 = 0f;
            double sum = 0.0, best = 0.0;
            float[] ring = new float[window];
            for (int i = 0; i < b.Length; i++)
            {
                low1 += a * (b[i] - low1);
                float y = b[i] - low1;
                low2 += a * (y - low2);
                y -= low2;
                float sq = y * y;
                int slot = i % window;
                sum += sq - ring[slot];
                ring[slot] = sq;
                if (sum > best) best = sum;
            }
            return 10f * Mathf.Log10((float)(best / window) + 1e-12f);
        }

        /// <summary>
        /// The last step of every new recipe: the clip starts and ends at zero (no click), is as loud as its kind asks,
        /// and never peaks above 0.92.
        /// </summary>
        private static void Finish(float[] b, float levelDb, float fadeIn, float fadeOut)
        {
            int head = Mathf.Min(b.Length / 2, Mathf.Max(2, (int)(fadeIn * AudioSynth.Rate))), tail = Mathf.Min(b.Length / 2, Mathf.Max(2, (int)(fadeOut * AudioSynth.Rate)));
            for (int i = 0; i < head; i++) b[i] *= i / (float)head;
            for (int i = 0; i < tail; i++) b[b.Length - 1 - i] *= i / (float)tail;
            float peak = 0f;
            for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
            if (peak < 1e-6f) return;
            float gain = Mathf.Pow(10f, (levelDb - Loudness(b)) / 20f);
            if (peak * gain > 0.92f) gain = 0.92f / peak;
            for (int i = 0; i < b.Length; i++) b[i] *= gain;
        }
    }
}
