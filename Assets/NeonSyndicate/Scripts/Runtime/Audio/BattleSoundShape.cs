using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a clip is like in numbers, so that the four family voices can be told apart by measuring and not only by
    /// words: where its weight lies in the spectrum, how fast it comes, how long it dies, how much of it is noise.
    /// Plain maths, used by the tests and by the offline picture tool; the game itself never calls it.
    /// </summary>
    public struct BattleSoundShape
    {
        /// <summary>Length in seconds.</summary>
        public float Seconds;
        /// <summary>The highest sample, 0 to 1.</summary>
        public float Peak;
        /// <summary>Loudness for the ear in decibels below full scale (<see cref="BattleSounds.Loudness"/>).</summary>
        public float Loud;
        /// <summary>The centre of weight of the spectrum in Hz.</summary>
        public float Centre;
        /// <summary>Seconds from the start of the clip until it is at nine tenths of its loudest.</summary>
        public float Attack;
        /// <summary>Seconds from the loudest moment until it stays under one tenth of it.</summary>
        public float Decay;
        /// <summary>The share of the energy that is noise, 0 to 1 (only when the parts were given).</summary>
        public float Noise;

        /// <summary>Measures a clip. Tone and noise are its two parts (may be null: then the noise share is 0).</summary>
        public static BattleSoundShape Of(float[] d, float[] tone, float[] noise)
        {
            BattleSoundShape s = new BattleSoundShape();
            s.Seconds = d.Length / (float)AudioSynth.Rate;
            s.Loud = BattleSounds.Loudness(d);

            // The outline: the highest sample of every 2 ms, read every half millisecond.
            int block = AudioSynth.Rate / 500, hop = Mathf.Max(1, AudioSynth.Rate / 2000), steps = Mathf.Max(1, (d.Length - block) / hop + 1);
            float[] env = new float[steps];
            float top = 0f;
            int topAt = 0;
            for (int k = 0; k < steps; k++)
            {
                float m = 0f;
                for (int i = k * hop; i < k * hop + block && i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
                env[k] = m;
                if (m > top) { top = m; topAt = k; }
            }
            s.Peak = top;
            int first = 0, last = topAt;
            while (first < steps - 1 && env[first] < 0.9f * top) first++;
            for (int k = topAt; k < steps; k++)
                if (env[k] >= 0.1f * top) last = k;
            s.Attack = first * hop / (float)AudioSynth.Rate;
            s.Decay = (last - topAt) * hop / (float)AudioSynth.Rate;

            // The spectrum: frames of 1024 samples under a bell window, their power added up.
            const int size = 1024;
            float[] re = new float[size], im = new float[size];
            double[] power = new double[size / 2];
            for (int start = 0; start < d.Length; start += size / 2)
            {
                for (int i = 0; i < size; i++)
                {
                    float w = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * i / (size - 1));
                    re[i] = start + i < d.Length ? d[start + i] * w : 0f;
                    im[i] = 0f;
                }
                Fourier(re, im);
                for (int i = 1; i < size / 2; i++) power[i] += re[i] * (double)re[i] + im[i] * (double)im[i];
            }
            double sum = 1e-12, weighted = 0.0;
            for (int i = 1; i < size / 2; i++)
            {
                sum += power[i];
                weighted += power[i] * i * AudioSynth.Rate / size;
            }
            s.Centre = (float)(weighted / sum);

            if (tone != null && noise != null)
            {
                double et = 1e-12, en = 0.0;
                for (int i = 0; i < tone.Length; i++) et += tone[i] * (double)tone[i];
                for (int i = 0; i < noise.Length; i++) en += noise[i] * (double)noise[i];
                s.Noise = (float)(en / (et + en));
            }
            return s;
        }

        /// <summary>The spectrum of a frame, in place (the length must be a power of two).</summary>
        public static void Fourier(float[] re, float[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    float tr = re[i]; re[i] = re[j]; re[j] = tr;
                    float ti = im[i]; im[i] = im[j]; im[j] = ti;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                float angle = -2f * Mathf.PI / len, wr = Mathf.Cos(angle), wi = Mathf.Sin(angle);
                for (int i = 0; i < n; i += len)
                {
                    float cr = 1f, ci = 0f;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = i + k + len / 2;
                        float xr = re[b] * cr - im[b] * ci, xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        float nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = nr;
                    }
                }
            }
        }

        /// <summary>
        /// In how many of the four characters two clips differ clearly: the centre by a factor of 1.4, the attack by a
        /// factor of 2 and at least 3 ms, the decay by a factor of 1.5 and at least 20 ms, the noise share by 0.25.
        /// </summary>
        public static int Differences(BattleSoundShape a, BattleSoundShape b)
        {
            int count = 0;
            if (Mathf.Max(a.Centre, b.Centre) >= 1.4f * Mathf.Min(a.Centre, b.Centre)) count++;
            if (Mathf.Max(a.Attack, b.Attack) >= 2f * Mathf.Min(a.Attack, b.Attack) && Mathf.Abs(a.Attack - b.Attack) >= 0.003f) count++;
            if (Mathf.Max(a.Decay, b.Decay) >= 1.5f * Mathf.Min(a.Decay, b.Decay) && Mathf.Abs(a.Decay - b.Decay) >= 0.02f) count++;
            if (Mathf.Abs(a.Noise - b.Noise) >= 0.25f) count++;
            return count;
        }
    }
}
