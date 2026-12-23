using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A small second order filter for the voices (low pass, high pass, band pass).</summary>
    public struct VoiceBiquad
    {
        private float _b0, _b1, _b2, _a1, _a2, _z1, _z2;

        private void Set(double b0, double b1, double b2, double a0, double a1, double a2)
        {
            _b0 = (float)(b0 / a0); _b1 = (float)(b1 / a0); _b2 = (float)(b2 / a0); _a1 = (float)(a1 / a0); _a2 = (float)(a2 / a0);
        }

        /// <summary>Lets everything below hz pass.</summary>
        public void Low(double hz, double q, int rate)
        {
            double w = 2.0 * Math.PI * hz / rate, c = Math.Cos(w), a = Math.Sin(w) / (2.0 * q);
            Set((1.0 - c) * 0.5, 1.0 - c, (1.0 - c) * 0.5, 1.0 + a, -2.0 * c, 1.0 - a);
        }

        /// <summary>Lets everything above hz pass.</summary>
        public void High(double hz, double q, int rate)
        {
            double w = 2.0 * Math.PI * hz / rate, c = Math.Cos(w), a = Math.Sin(w) / (2.0 * q);
            Set((1.0 + c) * 0.5, -(1.0 + c), (1.0 + c) * 0.5, 1.0 + a, -2.0 * c, 1.0 - a);
        }

        /// <summary>Lets a band around hz pass, wide hertz broad.</summary>
        public void Band(double hz, double wide, int rate)
        {
            hz = Math.Min(hz, rate * 0.45);
            double w = 2.0 * Math.PI * hz / rate, a = Math.Sin(w) / (2.0 * Math.Max(0.35, hz / Math.Max(100.0, wide)));
            Set(a, 0.0, -a, 1.0 + a, -2.0 * Math.Cos(w), 1.0 - a);
        }

        /// <summary>Lifts (or, with a negative gain, lowers) a region around hz by so many decibels.</summary>
        public void Bell(double hz, double q, double gain, int rate)
        {
            double w = 2.0 * Math.PI * hz / rate, g = Math.Pow(10.0, gain / 40.0), a = Math.Sin(w) / (2.0 * q), c = Math.Cos(w);
            Set(1.0 + a * g, -2.0 * c, 1.0 - a * g, 1.0 + a / g, -2.0 * c, 1.0 - a / g);
        }

        /// <summary>One sample through the filter.</summary>
        public float Run(float x)
        {
            float y = _b0 * x + _z1;
            _z1 = _b1 * x - _a1 * y + _z2;
            _z2 = _b2 * x - _a2 * y;
            return y;
        }
    }

    /// <summary>What happens to a voice after the mouth: tone, a little room, the narrow band of a radio, the echo of spirits, loudness.</summary>
    public static class VoiceEffects
    {
        private const int Rate = AudioSynth.Rate;

        /// <summary>Seconds before the first word: the click of a radio.</summary>
        public static float Head(VoiceWay way) { return way == VoiceWay.Radio ? 0.07f : way == VoiceWay.Phone || way == VoiceWay.Record ? 0.04f : 0f; }

        /// <summary>Seconds after the last word: room, hiss or echo.</summary>
        public static float Tail(VoiceWay way) { return way == VoiceWay.Eerie ? 0.75f : way == VoiceWay.Plain ? 0.07f : 0.1f; }

        /// <summary>A warm tone: a little chest, and as much air above 2 kHz as five resonances alone leave out.</summary>
        public static void Tone(float[] b, int n, float bright)
        {
            VoiceBiquad chest = new VoiceBiquad(), clear = new VoiceBiquad(), top = new VoiceBiquad();
            chest.Bell(210.0, 0.8, 1.5, Rate);
            clear.Bell(3300.0, 0.5, 3.5 + 5.0 * bright, Rate);
            top.Low(6000.0 + 2500.0 * bright, 0.6, Rate);
            for (int i = 0; i < n; i++) b[i] = top.Run(clear.Run(chest.Run(b[i])));
        }

        /// <summary>Adds the second voice of a spirit, a moment later.</summary>
        public static void Twin(float[] b, float[] twin, int n)
        {
            float a = Loud(b, n), t = Loud(twin, n);
            if (t <= 1e-6f) return;
            float g = 0.62f * a / t;
            int d = (int)(0.031f * Rate);
            for (int i = n - 1; i >= d; i--) b[i] = b[i] * 0.86f + twin[i - d] * g;
            for (int i = Mathf.Min(d, n) - 1; i >= 0; i--) b[i] *= 0.86f;
        }

        /// <summary>Fades to nothing between two samples.</summary>
        public static void FadeOut(float[] b, int n, int from, int to)
        {
            to = Mathf.Max(from + 1, to);
            for (int i = Mathf.Max(0, from); i < n; i++) b[i] *= 1f - Mathf.SmoothStep(0f, 1f, (i - from) / (float)(to - from));
        }

        /// <summary>Loudness of the spoken parts: silence between words does not count.</summary>
        public static float Loud(float[] b, int n)
        {
            int w = Rate / 50, windows = n / w;
            double best = 0.0;
            for (int k = 0; k < windows; k++) best = Math.Max(best, Power(b, k * w, w));
            double sum = 0.0;
            int c = 0;
            for (int k = 0; k < windows; k++)
            {
                double p = Power(b, k * w, w);
                if (p < best * 0.004) continue;
                sum += p;
                c++;
            }
            return c == 0 ? 0f : (float)Math.Sqrt(sum / c);
        }

        private static double Power(float[] b, int at, int n)
        {
            double s = 0.0;
            for (int i = at; i < at + n; i++) s += b[i] * (double)b[i];
            return s / n;
        }

        /// <summary>Brings the spoken parts to a loudness.</summary>
        public static void Level(float[] b, int n, float loud)
        {
            float l = Loud(b, n);
            if (l < 1e-6f) return;
            float g = loud / l;
            for (int i = 0; i < n; i++) b[i] *= g;
        }

        /// <summary>Sends the voice to the ear on its way. Returns the new length, never more than room.</summary>
        public static int Send(VoiceWay way, float[] b, int start, int end, int room, int seed)
        {
            int total = Mathf.Min(room, end + (int)(Tail(way) * Rate));
            if (way == VoiceWay.Plain) Room(b, total);
            else if (way == VoiceWay.Eerie)
            {
                Echo(b, total);
                FadeOut(b, total, end + (total - end) / 4, total);
            }
            else Narrow(b, way, start, end, total, seed);
            return total;
        }

        // Three early walls, very quiet: a dry voice sounds like a machine.
        private static void Room(float[] b, int n)
        {
            int d1 = (int)(0.0127f * Rate), d2 = (int)(0.0231f * Rate), d3 = (int)(0.0409f * Rate);
            float dull = 0f;
            for (int i = n - 1; i >= 0; i--)
            {
                float wet = (i >= d1 ? b[i - d1] * 0.17f : 0f) + (i >= d2 ? b[i - d2] * 0.12f : 0f) + (i >= d3 ? b[i - d3] * 0.09f : 0f);
                dull += 0.5f * (wet - dull);
                b[i] += dull;
            }
        }

        private static void Echo(float[] b, int n)
        {
            int d1 = (int)(0.17f * Rate), d2 = (int)(0.263f * Rate);
            float dull = 0f;
            for (int i = 0; i < n; i++)
            {
                // Each round comes back darker.
                float back = (i >= d1 ? b[i - d1] * 0.3f : 0f) + (i >= d2 ? b[i - d2] * 0.26f : 0f);
                dull += 0.3f * (back - dull);
                b[i] += dull;
            }
        }

        private static void Narrow(float[] b, VoiceWay way, int start, int end, int n, int seed)
        {
            bool radio = way == VoiceWay.Radio, old = way == VoiceWay.Record;
            VoiceChance chance = new VoiceChance(seed ^ 77);
            double low = radio ? 470.0 : old ? 400.0 : 430.0, high = radio ? 2700.0 : old ? 2600.0 : 2900.0;
            VoiceBiquad h1 = new VoiceBiquad(), h2 = new VoiceBiquad(), h3 = new VoiceBiquad(), l1 = new VoiceBiquad(), l2 = new VoiceBiquad(), l3 = new VoiceBiquad(), pre = new VoiceBiquad();
            h1.High(low, 0.52, Rate); h2.High(low, 0.71, Rate); h3.High(low, 1.93, Rate);
            l1.Low(high, 0.52, Rate); l2.Low(high, 0.71, Rate); l3.Low(high, 1.93, Rate);
            pre.High(350.0, 0.7, Rate);
            float drive = radio ? 5f : old ? 3f : 2f, bed = radio ? 0.01f : old ? 0.012f : 0.005f, env = 0f;
            int click = (int)(0.012f * Rate), endClick = Mathf.Min(n - (int)(0.012f * Rate), end + (int)(0.015f * Rate)), hiss = (int)(0.055f * Rate);
            for (int i = 0; i < n; i++)
            {
                float x = (float)Math.Tanh(pre.Run(b[i]) * drive) / drive * 1.5f, white = chance.Next();
                env += (Math.Abs(b[i]) > env ? 0.02f : 0.0004f) * (Math.Abs(b[i]) - env);
                float edge = Mathf.Clamp01(i / (0.01f * Rate)) * Mathf.Clamp01((n - i) / (0.02f * Rate));
                x += white * bed * edge * (0.7f + Mathf.Min(1f, env * 6f));
                // The key goes down, and is let go with a short hiss.
                if (i >= click && i < click + 60) x += (radio ? 0.16f : 0.07f) * white * (1f - (i - click) / 60f);
                if (radio && i >= end && i < end + hiss) x += 0.07f * white * (1f - (i - end) / (float)hiss);
                if (i >= endClick && i < endClick + 50) x += (radio ? 0.14f : 0.06f) * white * (1f - (i - endClick) / 50f);
                b[i] = l3.Run(l2.Run(l1.Run(h3.Run(h2.Run(h1.Run(x))))));
            }
        }

        /// <summary>Last step: loudness, no hard peaks, no step at the start or the end.</summary>
        public static void Finish(float[] b, int n, float gain)
        {
            Level(b, n, 0.105f * gain);
            int edge = (int)(0.004f * Rate), last = (int)(0.02f * Rate);
            for (int i = 0; i < n; i++)
            {
                float x = b[i], a = Math.Abs(x);
                if (a > 0.55f) x = Math.Sign(x) * (0.55f + 0.3f * (float)Math.Tanh((a - 0.55f) / 0.3f));
                if (i < edge) x *= i / (float)edge;
                if (n - i < last) x *= (n - i - 1) / (float)last;
                b[i] = x;
            }
        }
    }
}
