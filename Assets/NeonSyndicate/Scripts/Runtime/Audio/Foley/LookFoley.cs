using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Building blocks for the sounds of bodies and things (steps, blows): a moving band of noise, a falling thud, a set of
    /// ringing modes, a scatter of grains and the first reflections of a room. Plain maths, no engine calls.
    /// </summary>
    public static class LookFoley
    {
        private const int Rate = AudioSynth.Rate;

        /// <summary>Noise through a band whose middle glides from f0 over f1 to f2: the air around something that moves.</summary>
        public static void Sweep(float[] b, float start, float dur, float f0, float f1, float f2, float width, float amp, int seed)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float low = 0f, band = 0f, q = Mathf.Clamp(width, 0.15f, 1.9f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = t < 0.5f ? Mathf.Lerp(f0, f1, t * 2f) : Mathf.Lerp(f1, f2, t * 2f - 1f);
                float g = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(f, Rate * 0.22f) / Rate);
                float high = LookMusicVoices.Noise((uint)seed, i) - low - q * band;
                band += g * high;
                low += g * band;
                float e = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f));
                int at = s0 + i;
                if (at >= 0 && at < b.Length) b[at] += band * e * e * amp;
            }
        }

        /// <summary>A deep hit whose pitch falls from f0 to f1.</summary>
        public static void Thud(float[] b, float start, float ring, float f0, float f1, float amp)
        {
            int s0 = (int)(start * Rate), n = (int)(ring * 5f * Rate);
            double p = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                p += (f1 + (f0 - f1) * Math.Exp(-t / (ring * 0.45f))) / Rate;
                int at = s0 + i;
                if (at < 0 || at >= b.Length) continue;
                float e = Mathf.Exp(-t / ring) * Mathf.Clamp01(i / 22f) * Mathf.Clamp01((n - i) / 120f);
                b[at] += (float)Math.Sin(p * Math.PI * 2.0) * e * amp;
            }
        }

        /// <summary>Something that rings: every mode has its own pitch, level and length. Each variation is tuned a little apart.</summary>
        public static void Modes(float[] b, float start, float[] hz, float[] level, float[] ring, float amp, int seed)
        {
            for (int k = 0; k < hz.Length; k++)
            {
                float f = hz[k] * (1f + 0.035f * (MathUtil.Hash01(seed, k * 3 + 1) - 0.5f));
                if (f > Rate * 0.45f) continue;
                float a = level[k] * amp * (0.8f + 0.4f * MathUtil.Hash01(seed, k * 3 + 2)), r = ring[k];
                int s0 = (int)(start * Rate), n = (int)(r * 6f * Rate);
                float d = Mathf.Exp(-1f / (r * Rate)), e = a;
                double p = 0, step = f / Rate * Math.PI * 2.0;
                for (int i = 0; i < n; i++, p += step, e *= d)
                {
                    int at = s0 + i;
                    if (at < 0) continue;
                    if (at >= b.Length) break;
                    b[at] += (float)Math.Sin(p) * e * Mathf.Clamp01(i / 10f);
                }
            }
        }

        /// <summary>Many tiny knocks one after the other: gravel, frost, splinters, drops.</summary>
        public static void Grains(float[] b, float start, float spread, int count, float lpHz, float hpHz, float amp, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float t = start + spread * (i + MathUtil.Hash01(seed, i * 2)) / count;
                float a = amp * (0.35f + 0.65f * MathUtil.Hash01(seed, i * 2 + 1)) * (1f - 0.6f * i / count);
                AudioSynth.Noise(b, t, 0.014f, a, 0.0004f, 0.0035f, lpHz, hpHz, seed * 31 + i);
            }
        }

        /// <summary>The first few reflections of a room, soft and dark.</summary>
        public static void Room(float[] b, float gain)
        {
            int[] taps = { 383, 617, 941, 1399 };
            float[] copy = (float[])b.Clone();
            AudioSynth.LowPass(copy, 2200f);
            for (int k = 0; k < taps.Length; k++)
                for (int i = taps[k]; i < b.Length; i++) b[i] += copy[i - taps[k]] * gain * (1f - 0.2f * k);
        }

        /// <summary>
        /// Takes out the offset, cuts the silence behind the sound, lets its last moments fade and brings the peak to a level.
        /// </summary>
        public static float[] Finish(float[] b, float peak)
        {
            float x1 = 0f, y1 = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float y = b[i] - x1 + 0.995f * y1;
                x1 = b[i];
                y1 = y;
                b[i] = y;
            }
            float top = 0f;
            foreach (float v in b) top = Mathf.Max(top, Mathf.Abs(v));
            int last = b.Length - 1;
            while (last > 0 && Mathf.Abs(b[last]) < top * 0.002f) last--;
            if (last + 250 < b.Length) Array.Resize(ref b, last + 250);
            int fade = Mathf.Min(b.Length / 4, 500);
            for (int i = 0; i < fade; i++) b[b.Length - 1 - i] *= i / (float)fade;
            AudioSynth.Normalize(b, peak);
            return b;
        }
    }
}
