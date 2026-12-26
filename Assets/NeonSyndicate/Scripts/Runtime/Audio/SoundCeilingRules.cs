using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The soft ceiling over everything that is heard, without the engine. In a big fight so many sounds meet that their sum
    /// went over full scale and crackled. Now the sum is looked at before it leaves: too loud, and the whole mix goes down in
    /// time for its loudest moment and comes back slowly. What is quieter than the ceiling is not touched at all.
    /// </summary>
    public static class SoundCeilingRules
    {
        /// <summary>The loudest the mix gets (one decibel under full scale).</summary>
        public const float Top = 0.89f;
        /// <summary>A blow that comes in the very first samples of a block is bent towards this and never reaches full scale.</summary>
        public const float Most = 0.985f;
        /// <summary>After a loud moment this many seconds pass until about two thirds of the loudness are back.</summary>
        public const float Back = 0.35f;
        /// <summary>The mix never goes down in fewer steps than this, or the turning down itself would click.</summary>
        public const int SoftSteps = 48;

        /// <summary>
        /// Goes over one block of the mix. share is what the block before ended with, 1 = nothing is held back; the answer is
        /// what the next block starts with. Broken numbers become silence.
        /// </summary>
        public static float Run(float[] data, int channels, int rate, float share)
        {
            if (data == null || data.Length == 0 || channels < 1 || rate < 1) return share;
            float peak = 0f;
            int at = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float v = data[i] < 0f ? -data[i] : data[i];
                if (!(v < 1000f))
                {
                    data[i] = 0f;
                    continue;
                }
                if (v <= peak) continue;
                peak = v;
                at = i;
            }
            float need = peak > Top ? Top / peak : 1f;
            if (need >= 1f && share >= 0.9995f) return 1f;
            int frames = data.Length / channels;
            bool down = need < share;
            int ramp = Math.Min(frames, Math.Max(SoftSteps, at / channels));
            float back = 1f / (Back * rate), g = share;
            for (int f = 0; f < frames; f++)
            {
                if (down) g = f >= ramp ? need : share + (need - share) * f / ramp;
                else g = Math.Min(need, g + (1f - g) * back);
                for (int c = 0; c < channels; c++)
                {
                    int i = f * channels + c;
                    data[i] = Bend(data[i] * g);
                }
            }
            return g;
        }

        /// <summary>What is still over the ceiling (a blow in the first samples of a block) is bent instead of cut off.</summary>
        public static float Bend(float v)
        {
            float a = v < 0f ? -v : v;
            if (a <= Top) return v;
            float b = Top + (Most - Top) * (float)Math.Tanh((a - Top) / (Most - Top));
            return v < 0f ? -b : b;
        }
    }
}
