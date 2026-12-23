using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The far sounds of the town and the wilds.</summary>
    public enum TownSound { BellLow, BellHigh, Pass1, Pass2, Pass3, Horn1, Horn2, RoofWind, Insects }

    /// <summary>
    /// The rules of the far background and how it is made, free of the engine: the cathedral bell counts the hours, cars pass
    /// somewhere far off (often by day, seldom at night), gusts grow with height and insects sing in the wilds on dry
    /// nights. Tested by LookTownTests.
    /// </summary>
    public static class LookTownRules
    {
        /// <summary>Seconds of the two loops.</summary>
        public const float LoopSeconds = 8f;
        /// <summary>Seconds between two strokes of the bell.</summary>
        public const float StrokeGap = 2.6f;

        /// <summary>
        /// Strokes of the bell when the clock (0 to 24, wraps) went over a full hour between two looks: one for an ordinary
        /// hour, four at six, twelve, eighteen and midnight. 0 when no hour was full, or when the clock was set by hand.
        /// </summary>
        public static int Strokes(float before, float now)
        {
            float moved = now - before;
            if (moved < -12f) moved += 24f;
            if (moved <= 0f || moved > 0.5f) return 0;
            int hour = Mathf.FloorToInt(before) + 1;
            float past = now < before ? now + 24f : now;
            if (past < hour) return 0;
            return hour % 6 == 0 ? 4 : 1;
        }

        /// <summary>How loud the bell is at a distance in metres: near it fills the square, across the town it is only a hint.</summary>
        public static float Bell(float distance) { return Mathf.Lerp(0.5f, 0.09f, Mathf.Sqrt(Mathf.Clamp01(distance / 1500f))); }

        /// <summary>Seconds until the next far car: short at rush hour, long at night. roll is 0 to 1.</summary>
        public static float NextPass(float hour, float roll)
        {
            float busy = Mathf.Max(Hill(hour, 8f, 2.5f), Hill(hour, 18f, 3f));
            float day = hour > 6f && hour < 23f ? 1f : 0f;
            return Mathf.Lerp(34f, Mathf.Lerp(17f, 8f, busy), day) * (0.65f + 0.7f * Mathf.Clamp01(roll));
        }

        /// <summary>One in how many far sounds is a horn. Nobody honks at night.</summary>
        public static bool IsHorn(float hour, float roll) { return hour > 7f && hour < 22f && roll < 0.16f; }

        private static float Hill(float hour, float at, float wide) { return Mathf.Clamp01(1f - Mathf.Abs(hour - at) / wide); }

        /// <summary>Gusts by height above the street in metres: nothing below a second floor, strong on a tower.</summary>
        public static float RoofWind(float height, bool sheltered)
        {
            if (sheltered) return 0f;
            float t = Mathf.InverseLerp(9f, 95f, height);
            return 0.36f * Mathf.Sqrt(t);
        }

        /// <summary>Insects: only in the wilds, only at night, not in snow and not in rain.</summary>
        public static float Insects(bool wild, bool snow, float night, float rain)
        {
            if (!wild || snow) return 0f;
            return 0.13f * Mathf.InverseLerp(0.45f, 0.9f, night) * (1f - Mathf.Clamp01(rain * 2.5f));
        }

        // ------------------------------------------------------------------ how they are made

        /// <summary>The finished sound. The two loops end where they start.</summary>
        public static float[] Make(TownSound s)
        {
            float[] b;
            switch (s)
            {
                case TownSound.BellLow: return Bell(98f, 7f, 41);
                case TownSound.BellHigh: return Bell(146.8f, 5.5f, 42);
                case TownSound.Pass1: return Pass(5.6f, 210f, 420f, 170f, 51);
                case TownSound.Pass2: return Pass(7f, 160f, 330f, 140f, 52);
                case TownSound.Pass3: return Pass(4.6f, 260f, 560f, 200f, 53);
                case TownSound.Horn1: return Horn(311f, 392f, 0.42f, 61);
                case TownSound.Horn2: return Horn(233f, 277f, 0.75f, 62);
                case TownSound.RoofWind: return Wind();
                default: return Night();
            }
        }

        // A great bell far away: the strike is gone, the hum and its slow beating stay.
        private static float[] Bell(float hz, float seconds, int seed)
        {
            float[] b = AudioSynth.Buf(seconds);
            float[] ratio = { 1f, 1.004f, 2f, 2.007f, 2.39f, 3.01f, 4.02f, 5.4f };
            float[] level = { 0.34f, 0.3f, 0.36f, 0.26f, 0.32f, 0.17f, 0.12f, 0.04f };
            float[] ring = { 1.5f, 1.4f, 1.05f, 0.95f, 0.75f, 0.5f, 0.34f, 0.16f };
            float[] hzs = new float[ratio.Length];
            for (int i = 0; i < ratio.Length; i++)
            {
                hzs[i] = hz * ratio[i];
                ring[i] *= seconds / 7f;
            }
            // Fixed tuning on purpose: a bell always sounds the same.
            for (int i = 0; i < hzs.Length; i++) Partial(b, hzs[i], level[i], ring[i]);
            AudioSynth.Echo(b, 0.43f, 0.22f, 2);
            AudioSynth.LowPass(b, 900f);
            return LookFoley.Finish(b, 0.8f);
        }

        private static void Partial(float[] b, float hz, float amp, float ring)
        {
            double p = 0, step = hz / AudioSynth.Rate * System.Math.PI * 2.0;
            for (int i = 0; i < b.Length; i++, p += step)
            {
                float t = i / (float)AudioSynth.Rate;
                b[i] += (float)System.Math.Sin(p) * amp * Mathf.Exp(-t / ring) * Mathf.Clamp01(t / 0.012f);
            }
        }

        // A car on a road far away: a dark band of noise that comes and goes, a hum under it.
        private static float[] Pass(float seconds, float f0, float f1, float f2, int seed)
        {
            float[] b = AudioSynth.Buf(seconds + 0.3f);
            LookFoley.Sweep(b, 0f, seconds, f0, f1, f2, 1.1f, 1f, seed);
            LookFoley.Sweep(b, seconds * 0.12f, seconds * 0.8f, f0 * 2.4f, f1 * 2.6f, f2 * 2.2f, 1.5f, 0.3f, seed + 9);
            AudioSynth.LowPass(b, 1100f);
            return LookFoley.Finish(b, 0.6f);
        }

        private static float[] Horn(float a, float c, float seconds, int seed)
        {
            float[] b = AudioSynth.Buf(2.6f);
            AudioSynth.Tone(b, 0f, seconds, a, a, 0.4f, 0.02f, 9f, AudioSynth.Wave.Saw);
            AudioSynth.Tone(b, 0f, seconds, c, c, 0.34f, 0.02f, 9f, AudioSynth.Wave.Saw);
            AudioSynth.LowPass(b, 800f);
            AudioSynth.Echo(b, 0.29f, 0.36f, 4);
            AudioSynth.LowPass(b, 1000f);
            return LookFoley.Finish(b, 0.6f);
        }

        // Gusts round the edges of a roof: two slow swells in eight seconds and a thin whistle in the strongest moment.
        private static float[] Wind()
        {
            int n = (int)(LoopSeconds * AudioSynth.Rate);
            float[] b = Seamless(n, 71, t => 190f + 230f * Gust(t), 0.8f);
            float[] w = Seamless(n, 72, t => 760f + 210f * Gust(t), 0.12f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, g = Gust(t);
                b[i] = b[i] * (0.35f + 0.65f * g) + w[i] * 0.3f * g * g;
            }
            return Level(b, 0.7f);
        }

        private static float Gust(float t)
        {
            float a = 0.5f + 0.5f * Mathf.Sin((t + 0.1f) * Mathf.PI * 2f), c = 0.5f + 0.5f * Mathf.Sin((t * 3f + 0.4f) * Mathf.PI * 2f);
            return Mathf.Clamp01(a * 0.7f + c * 0.3f);
        }

        // Noise through a moving band. A second of run-up before the start equals the last second, so the loop has no seam.
        private static float[] Seamless(int n, int seed, System.Func<float, float> hz, float width)
        {
            float[] b = new float[n];
            float low = 0f, band = 0f;
            for (int k = -AudioSynth.Rate; k < n; k++)
            {
                int i = k < 0 ? k + n : k;
                float g = 2f * Mathf.Sin(Mathf.PI * hz(i / (float)n) / AudioSynth.Rate);
                float high = LookMusicVoices.Noise((uint)seed, i) - low - width * band;
                band += g * high;
                low += g * band;
                if (k >= 0) b[k] = band;
            }
            return b;
        }

        // Three singers at three pitches, each with its own rhythm that fits the loop a whole number of times.
        private static float[] Night()
        {
            int n = (int)(LoopSeconds * AudioSynth.Rate);
            float[] b = new float[n];
            Singer(b, 3480f, 12, 3, 0.03f, 0.052f, 0.5f, 0.02f);
            Singer(b, 4260f, 7, 5, 0.018f, 0.034f, 0.32f, 0.31f);
            Singer(b, 2790f, 5, 2, 0.05f, 0.085f, 0.24f, 0.57f);
            // A thin steady shimmer far off.
            float[] far = Seamless(n, 73, t => 4700f, 0.1f);
            for (int i = 0; i < n; i++) b[i] += far[i] * 0.02f * (0.7f + 0.3f * Mathf.Sin(i / (float)n * Mathf.PI * 2f * 88f));
            return Level(b, 0.6f);
        }

        private static void Singer(float[] b, float hz, int calls, int pulses, float length, float gap, float amp, float offset)
        {
            for (int c = 0; c < calls; c++)
            {
                float start = (c + offset) * LoopSeconds / calls;
                float strength = amp * (0.6f + 0.4f * MathUtil.Hash01((int)hz, c));
                for (int p = 0; p < pulses; p++)
                {
                    int s0 = (int)((start + p * gap) * AudioSynth.Rate), n = (int)(length * AudioSynth.Rate);
                    for (int i = 0; i < n; i++)
                    {
                        float e = Mathf.Sin(Mathf.PI * i / n);
                        b[(s0 + i) % b.Length] += Mathf.Sin(i * hz / AudioSynth.Rate * Mathf.PI * 2f) * e * e * strength;
                    }
                }
            }
        }

        // For loops: takes the middle out and sets the peak, without touching the ends.
        private static float[] Level(float[] b, float peak)
        {
            double sum = 0;
            foreach (float v in b) sum += v;
            float middle = (float)(sum / b.Length);
            for (int i = 0; i < b.Length; i++) b[i] -= middle;
            AudioSynth.Normalize(b, peak);
            return b;
        }
    }
}
