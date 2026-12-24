using System;

namespace NeonSyndicate
{
    /// <summary>What drifts in the light of a loading picture.</summary>
    public enum StageMotes { Dust, Embers, Sparks, Inward }

    /// <summary>
    /// The plain rules of the loading pictures: which of the five shows today, how the picture drifts and breathes, and
    /// where each mote is at a given moment. Everything is a function of the clock, so it looks the same at five frames
    /// per second as at sixty. Pure, no engine calls.
    /// </summary>
    public static class LoadingStageRules
    {
        /// <summary>The hall, the Dawnneedle, the gauntlet on the anvil, Glint asleep, the breach.</summary>
        public const int Count = 5;

        /// <summary>The picture is drawn this much larger than the screen, so the drift never shows an edge.</summary>
        public const float Room = 0.035f;

        /// <summary>Seconds of one breath of the light.</summary>
        public const float BreathSeconds = 6.5f;

        /// <summary>Motes drawn over a picture.</summary>
        public const int Motes = 30;

        /// <summary>The stage of a day of the year; a debug index from 0 to Count - 1 wins.</summary>
        public static int Pick(int dayOfYear, int debug)
        {
            if (debug >= 0) return debug % Count;
            return (dayOfYear % Count + Count) % Count;
        }

        /// <summary>
        /// The slow drift of the eye as a shift of the picture, in shares of its width and height (never beyond Room / 2),
        /// and a growth that creeps in over a minute and a half. At a field of view of 44 degrees this is about 1.5 degrees.
        /// </summary>
        public static void Drift(float clock, out float x, out float y, out float grow)
        {
            float t = Math.Max(0f, clock);
            x = (float)Math.Sin(t * 0.085f) * Room * 0.42f;
            y = (float)Math.Sin(t * 0.061f + 1.3f) * Room * 0.20f;
            grow = 1f + Room + 0.0009f * Math.Min(t, 90f);
        }

        /// <summary>0 to 1: how far the bright picture lies over the calm one. In slowly, out more slowly, like a sleeper.</summary>
        public static float Breath(float clock)
        {
            float t = Math.Max(0f, clock) % BreathSeconds / BreathSeconds;
            float up = t < 0.42f ? t / 0.42f : 1f - (t - 0.42f) / 0.58f;
            return up * up * (3f - 2f * up);
        }

        private static float Hash(int i, float k)
        {
            float v = (i + 1) * k;
            return v - (float)Math.Floor(v);
        }

        /// <summary>
        /// Where mote i is now: x and y in shares of the screen (0 to 1, y down), its size in screen heights and how
        /// strongly it shows (0 to 1). cx, cy is the light it belongs to (the subject of the stage).
        /// </summary>
        public static void Mote(StageMotes kind, int i, float clock, float cx, float cy, out float x, out float y, out float size, out float show)
        {
            float t = Math.Max(0f, clock), a = Hash(i, 0.6180340f), b = Hash(i, 0.7548777f), c = Hash(i, 0.5698403f), d = Hash(i, 0.3819660f);
            float speed, life;
            switch (kind)
            {
                case StageMotes.Embers:
                    // Sparks off a fire: up fast, swaying, dying young.
                    speed = 0.05f + 0.07f * c;
                    life = (t * speed + a) % 1f;
                    x = cx + (b - 0.5f) * 0.34f + (float)Math.Sin(t * (0.5f + d) + i * 1.7f) * 0.012f + (b - 0.5f) * 0.10f * life;
                    y = cy + 0.20f - life * (0.46f + 0.2f * d);
                    size = 0.0030f + 0.0045f * c;
                    show = (float)Math.Sin(life * Math.PI) * (1f - 0.5f * life);
                    break;
                case StageMotes.Sparks:
                    // Cold glints in clear air: they hardly move, they wink.
                    speed = 0.008f + 0.008f * c;
                    life = (t * speed + a) % 1f;
                    x = cx + (b - 0.5f) * 0.62f + (float)Math.Sin(t * 0.21f + i * 2.1f) * 0.006f;
                    y = cy + 0.22f - 0.50f * d - life * 0.05f;
                    size = 0.0028f + 0.0040f * c;
                    float wink = (float)Math.Sin(t * (0.6f + 0.9f * d) + i * 2.4f);
                    show = (float)Math.Sin(life * Math.PI) * (wink > 0f ? wink : 0f);
                    break;
                case StageMotes.Inward:
                    // Splinters of light pulled into a wound in the air.
                    speed = 0.035f + 0.04f * c;
                    life = (t * speed + a) % 1f;
                    float turn = b * 6.2831853f + life * 0.9f, far = (1f - life) * (0.10f + 0.30f * d);
                    x = cx + (float)Math.Cos(turn) * far * 0.5625f;
                    y = cy + (float)Math.Sin(turn) * far;
                    size = 0.0030f + 0.0050f * c * (1f - life);
                    show = (float)Math.Sin(Math.Min(1f, life * 1.6f) * Math.PI * 0.5f) * (1f - life * life);
                    break;
                default:
                    // Dust in a shaft of light: a slow rise.
                    speed = 0.010f + 0.014f * c;
                    life = (t * speed + a) % 1f;
                    x = cx + (b - 0.5f) * 0.44f + (float)Math.Sin(t * 0.35f + i * 1.7f) * 0.014f;
                    y = cy + 0.26f - 0.50f * life;
                    size = 0.0050f + 0.0070f * c;
                    show = (float)Math.Sin(life * Math.PI);
                    break;
            }
        }
    }
}
