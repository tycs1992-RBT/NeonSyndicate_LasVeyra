using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The music of the ending and the credits, worked out as numbers: slow soft chords, a low note under them and a few plucked
    /// notes with an echo. Warm for the law of Mercy, dark for the law of Power. It loops without a seam. Pure maths, made for
    /// a worker thread.
    /// </summary>
    public static class StoryEndingMusic
    {
        /// <summary>Seconds one chord stands.</summary>
        public const float ChordSeconds = 4f;
        /// <summary>Chords before the piece starts again.</summary>
        public const int Chords = 16;

        // Three notes for each chord and the low note, as distances in half tones from the home note.
        private static readonly int[][] Warm =
        {
            new[] { 0, 4, 7, -12 }, new[] { -1, 2, 7, -5 }, new[] { 0, 4, 9, -15 }, new[] { 0, 5, 9, -7 },
            new[] { 0, 4, 7, -12 }, new[] { 2, 7, 11, -5 }, new[] { 2, 5, 9, -10 }, new[] { -1, 2, 7, -5 },
            new[] { 0, 4, 9, -15 }, new[] { 0, 5, 9, -7 }, new[] { 0, 4, 7, -8 }, new[] { -1, 2, 7, -5 },
            new[] { 0, 5, 9, -7 }, new[] { -1, 2, 7, -5 }, new[] { 0, 4, 7, -12 }, new[] { 0, 4, 7, -12 }
        };

        private static readonly int[][] Dark =
        {
            new[] { 0, 3, 7, -12 }, new[] { 0, 3, 8, -16 }, new[] { 0, 5, 8, -7 }, new[] { -1, 2, 7, -5 },
            new[] { 0, 3, 7, -12 }, new[] { -2, 3, 7, -9 }, new[] { 0, 3, 8, -16 }, new[] { -1, 2, 7, -5 },
            new[] { 0, 5, 8, -7 }, new[] { 0, 3, 7, -12 }, new[] { 0, 3, 8, -4 }, new[] { -1, 2, 7, -5 },
            new[] { 0, 3, 8, -16 }, new[] { -1, 2, 5, -5 }, new[] { 0, 3, 7, -12 }, new[] { 0, 3, 7, -12 }
        };

        /// <summary>The whole piece as samples from -1 to 1, one channel.</summary>
        public static float[] Render(bool power, int rate)
        {
            int total = (int)(ChordSeconds * Chords * rate), chord = (int)(ChordSeconds * rate);
            float[] mix = new float[total];
            float[] pluck = new float[total];
            int[][] song = power ? Dark : Warm;
            double home = power ? 146.83 : 196.0;
            uint seed = power ? 911u : 77u;
            for (int c = 0; c < Chords; c++)
            {
                for (int n = 0; n < 4; n++)
                {
                    double hz = home * Math.Pow(2.0, song[c][n] / 12.0);
                    float loud = n == 3 ? 0.30f : 0.15f;
                    Pad(mix, c * chord, (int)((ChordSeconds + 1.6f) * rate), hz * 0.9985, loud, rate);
                    Pad(mix, c * chord, (int)((ChordSeconds + 1.6f) * rate), hz * 1.0015, loud, rate);
                }
                // Plucked notes from the chord, an octave higher: one on each second, some left out.
                for (int b = 0; b < 4; b++)
                {
                    seed = seed * 1664525u + 1013904223u;
                    uint roll = (seed >> 16) % 100u;
                    if (roll < (power ? 45u : 22u) && b > 0) continue;
                    int note = song[c][(int)((seed >> 8) % 3u)] + 12 + (roll > 84u ? 12 : 0);
                    Pluck(pluck, c * chord + b * rate, home * Math.Pow(2.0, note / 12.0), power ? 0.16f : 0.22f, rate);
                }
            }
            // Two echoes give the plucked notes a room; everything wraps round, so the loop has no seam.
            int e1 = (int)(0.38f * rate), e2 = (int)(0.76f * rate);
            float peak = 0.001f;
            for (int i = 0; i < total; i++)
            {
                mix[i] += pluck[i] + 0.42f * pluck[(i - e1 + total) % total] + 0.2f * pluck[(i - e2 + total) % total];
                float a = Math.Abs(mix[i]);
                if (a > peak) peak = a;
            }
            float gain = 0.8f / peak;
            for (int i = 0; i < total; i++) mix[i] *= gain;
            return mix;
        }

        private static void Pad(float[] into, int start, int length, double hz, float loud, int rate)
        {
            float rise = 1.3f * rate, fall = 1.7f * rate;
            double step = hz * 2.0 * Math.PI / rate;
            for (int i = 0; i < length; i++)
            {
                float env = Math.Min(1f, Math.Min(i / rise, (length - i) / fall));
                env = env * env * (3f - 2f * env);
                double p = i * step;
                double v = Math.Sin(p) + 0.28 * Math.Sin(p * 2.0) + 0.1 * Math.Sin(p * 3.0);
                into[(start + i) % into.Length] += (float)(v * env * loud);
            }
        }

        private static void Pluck(float[] into, int start, double hz, float loud, int rate)
        {
            int length = (int)(2.6f * rate);
            double step = hz * 2.0 * Math.PI / rate;
            for (int i = 0; i < length; i++)
            {
                double t = i / (double)rate, p = i * step;
                double v = Math.Sin(p) * Math.Exp(-t * 2.1) + 0.45 * Math.Sin(p * 2.0) * Math.Exp(-t * 4.0) + 0.2 * Math.Sin(p * 4.0) * Math.Exp(-t * 8.0);
                float edge = Math.Min(1f, i / (0.004f * rate)) * Math.Min(1f, (length - i) / (0.2f * rate));
                into[(start + i) % into.Length] += (float)(v * edge * loud);
            }
        }
    }
}
