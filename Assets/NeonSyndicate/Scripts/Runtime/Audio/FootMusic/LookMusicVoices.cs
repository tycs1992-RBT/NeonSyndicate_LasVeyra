using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The instruments of the music on foot.</summary>
    public enum FootVoice { Pad, ChoirLow, ChoirMid, ChoirHigh, Strings, Bow, Lead, Pluck, Bell, Drum, Tick }

    /// <summary>
    /// One note as the synthesizer sees it. Every sample of a note depends only on its place in the note, so a piece can be
    /// made in slices of any size and a loop can run over its own end without a seam.
    /// </summary>
    public struct FootNote
    {
        public FootVoice Voice;
        /// <summary>First sample and number of samples.</summary>
        public int Start, Length;
        public float Hz, Amp;
        /// <summary>Samples to swell in and to fade out (sustained voices).</summary>
        public int Attack, Release;
        /// <summary>Share that goes into the hall.</summary>
        public float Send;
        /// <summary>Ring of plucked notes, bells and drums in seconds.</summary>
        public float Ring;
        public uint Seed;
    }

    /// <summary>
    /// Makes the sound of single notes: soft pads and a far choir from wave tables, low strings with a slow vibrato, a glass
    /// voice, plucked crystal, bells, a deep drum and a small tick. Plain maths, so it runs on a worker thread and offline.
    /// </summary>
    public static class LookMusicVoices
    {
        private const int Bits = 11;
        private const int Size = 1 << Bits;
        private const int Shift = 32 - Bits;
        private const float FracScale = 1f / (1 << Shift);
        private const uint FracMask = (1u << Shift) - 1u;

        private static readonly float[][] Tables = MakeTables();

        private static float[][] MakeTables()
        {
            float[][] t = new float[(int)FootVoice.Pluck][];
            // Soft strings machine: harmonics that fall off quickly, the even ones a little weaker.
            t[(int)FootVoice.Pad] = Table(14, h => Mathf.Pow(h, -1.75f) * (h % 2 == 0 ? 0.75f : 1f));
            t[(int)FootVoice.ChoirLow] = Table(22, h => Vowel(h * 150f) / Mathf.Pow(h, 0.35f));
            t[(int)FootVoice.ChoirMid] = Table(18, h => Vowel(h * 230f) / Mathf.Pow(h, 0.35f));
            t[(int)FootVoice.ChoirHigh] = Table(12, h => Vowel(h * 380f) / Mathf.Pow(h, 0.35f));
            t[(int)FootVoice.Strings] = Table(20, h => Mathf.Pow(h, -1.15f) / (1f + Mathf.Pow(h / 7f, 4f)));
            t[(int)FootVoice.Bow] = Table(22, h => Mathf.Pow(h, -0.85f) / (1f + Mathf.Pow(h / 11f, 4f)));
            t[(int)FootVoice.Lead] = Table(6, h => h == 1 ? 1f : (h == 2 ? 0.2f : (h == 3 ? 0.11f : 0.035f)));
            return t;
        }

        /// <summary>The shape of a dark "oh": two humps where a mouth rings and a little air above.</summary>
        private static float Vowel(float hz)
        {
            float a = (hz - 420f) / 170f, b = (hz - 850f) / 240f, c = (hz - 2500f) / 420f;
            return Mathf.Exp(-a * a) + 0.55f * Mathf.Exp(-b * b) + 0.07f * Mathf.Exp(-c * c) + 0.02f;
        }

        private static float[] Table(int harmonics, Func<int, float> level)
        {
            float[] t = new float[Size + 1];
            for (int h = 1; h <= harmonics; h++)
            {
                float a = level(h);
                // Different starting points keep the tone from being one sharp spike.
                double p = h * h * 0.37;
                for (int i = 0; i < Size; i++) t[i] += a * (float)Math.Sin(2.0 * Math.PI * (h * i / (double)Size) + p);
            }
            double sum = 0;
            for (int i = 0; i < Size; i++) sum += t[i] * t[i];
            // Every table has the same power as a full sine wave.
            float g = 0.7071f / Mathf.Sqrt((float)(sum / Size) + 1e-9f);
            for (int i = 0; i < Size; i++) t[i] *= g;
            t[Size] = t[0];
            return t;
        }

        private static readonly float[] Sine = Table(1, h => 1f);

        private static uint Inc(float hz) { return (uint)(hz / AudioSynth.Rate * 4294967296.0); }

        /// <summary>The choir table that suits a pitch.</summary>
        public static FootVoice Choir(float hz) { return hz < 185f ? FootVoice.ChoirLow : (hz < 300f ? FootVoice.ChoirMid : FootVoice.ChoirHigh); }

        /// <summary>
        /// Adds the part of a note that starts at sample "from" of the note into dry and hall, beginning at index "at",
        /// for at most count samples.
        /// </summary>
        public static void Add(ref FootNote n, int from, float[] dry, float[] hall, int at, int count)
        {
            if (from < 0) { at -= from; count += from; from = 0; }
            count = Mathf.Min(count, n.Length - from);
            if (count <= 0 || n.Amp <= 0f) return;
            switch (n.Voice)
            {
                case FootVoice.Pluck: Partials(ref n, PluckRatio, PluckLevel, PluckRing, from, dry, hall, at, count); break;
                case FootVoice.Bell: Partials(ref n, BellRatio, BellLevel, BellRing, from, dry, hall, at, count); break;
                case FootVoice.Drum: Drum(ref n, from, dry, hall, at, count); break;
                case FootVoice.Tick: Tick(ref n, from, dry, hall, at, count); break;
                default: Sustain(ref n, from, dry, hall, at, count); break;
            }
        }

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        private static void Sustain(ref FootNote n, int from, float[] dry, float[] hall, int at, int count)
        {
            float[] t = Tables[(int)n.Voice];
            bool bowed = n.Voice == FootVoice.Strings || n.Voice == FootVoice.Lead || n.Voice == FootVoice.Bow;
            // Two players slightly apart, wider for pads than for a solo voice.
            float spread = n.Voice == FootVoice.Lead ? 0.0009f : (bowed ? 0.0016f : 0.0026f);
            uint i1 = Inc(n.Hz * (1f - spread)), i2 = Inc(n.Hz * (1f + spread));
            uint p1 = unchecked(n.Seed * 2654435761u + (uint)from * i1), p2 = unchecked(n.Seed * 1597334677u + (uint)from * i2);
            // Slow vibrato as a push of the phase; pads breathe in loudness instead.
            float vibHz = n.Voice == FootVoice.Lead ? 4.6f : 5.1f;
            float vibDepth = bowed ? n.Hz * 0.0042f / vibHz * (Size / (2f * Mathf.PI)) : 0f;
            uint vi = Inc(vibHz), vp = unchecked(n.Seed * 961748927u + (uint)from * vi);
            uint bi = Inc(0.17f + (n.Seed % 7u) * 0.02f), bp = unchecked(n.Seed * 22801763u + (uint)from * bi);
            float g1 = n.Amp * 0.6f, g2 = n.Amp * 0.5f, send = n.Send;
            const int Step = 32;
            for (int done = 0; done < count; done += Step)
            {
                int m = Mathf.Min(Step, count - done);
                int s = from + done;
                float e0 = Shape(ref n, s), e1 = Shape(ref n, s + m);
                float push = 0f, push1 = 0f;
                if (vibDepth > 0f)
                {
                    // The vibrato starts after the note has settled.
                    float later = Mathf.Clamp01((s - n.Attack) / (0.5f * AudioSynth.Rate));
                    push = Sine[(int)(vp >> Shift)] * 1.4142f * vibDepth * later;
                    vp = unchecked(vp + vi * (uint)m);
                    push1 = Sine[(int)(vp >> Shift)] * 1.4142f * vibDepth * Mathf.Clamp01((s + m - n.Attack) / (0.5f * AudioSynth.Rate));
                }
                else
                {
                    float b0 = 0.86f + 0.2f * Sine[(int)(bp >> Shift)];
                    bp = unchecked(bp + bi * (uint)m);
                    e0 *= b0;
                    e1 *= 0.86f + 0.2f * Sine[(int)(bp >> Shift)];
                }
                float de = (e1 - e0) / m, e = e0, du = (push1 - push) / m, u = push + Size;
                int o = at + done;
                for (int i = 0; i < m; i++, o++)
                {
                    int whole = (int)u;
                    float part = u - whole;
                    float f1 = (p1 & FracMask) * FracScale + part, f2 = (p2 & FracMask) * FracScale + part;
                    int a1 = (int)(p1 >> Shift) + whole, a2 = (int)(p2 >> Shift) + whole;
                    if (f1 >= 1f) { f1 -= 1f; a1++; }
                    if (f2 >= 1f) { f2 -= 1f; a2++; }
                    a1 &= Size - 1;
                    a2 &= Size - 1;
                    float v = ((t[a1] + (t[a1 + 1] - t[a1]) * f1) * g1 + (t[a2] + (t[a2 + 1] - t[a2]) * f2) * g2) * e;
                    dry[o] += v;
                    hall[o] += v * send;
                    p1 = unchecked(p1 + i1);
                    p2 = unchecked(p2 + i2);
                    e += de;
                    u += du;
                }
            }
        }

        private static float Shape(ref FootNote n, int s)
        {
            float a = n.Attack > 0 ? Smooth(s / (float)n.Attack) : 1f;
            float r = n.Release > 0 ? Smooth((n.Length - s) / (float)n.Release) : 1f;
            return a * r;
        }

        private static readonly float[] PluckRatio = { 1f, 2.003f, 3.01f, 4.18f, 5.43f };
        private static readonly float[] PluckLevel = { 1f, 0.42f, 0.2f, 0.12f, 0.06f };
        private static readonly float[] PluckRing = { 1f, 0.6f, 0.36f, 0.2f, 0.12f };
        private static readonly float[] BellRatio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.67f, 3.01f, 4.2f };
        private static readonly float[] BellLevel = { 0.5f, 0.8f, 0.5f, 0.28f, 0.6f, 0.22f, 0.16f, 0.1f };
        private static readonly float[] BellRing = { 1f, 0.7f, 0.5f, 0.42f, 0.34f, 0.22f, 0.17f, 0.1f };

        private static void Partials(ref FootNote n, float[] ratio, float[] level, float[] ring, int from, float[] dry, float[] hall, int at, int count)
        {
            float send = n.Send;
            for (int k = 0; k < ratio.Length; k++)
            {
                float hz = n.Hz * ratio[k];
                if (hz > 9000f) continue;
                float tau = n.Ring * ring[k] * AudioSynth.Rate;
                float g = n.Amp * level[k] * 1.4142f * Mathf.Exp(-from / tau), d = Mathf.Exp(-1f / tau);
                uint inc = Inc(hz), p = unchecked((uint)from * inc);
                int attack = n.Voice == FootVoice.Bell ? 90 : 50;
                int fade = n.Length - 700;
                for (int i = 0; i < count; i++)
                {
                    if (g < 1e-5f) break;
                    int a = (int)(p >> Shift);
                    float v = (Sine[a] + (Sine[a + 1] - Sine[a]) * ((p & FracMask) * FracScale)) * g;
                    int s = from + i;
                    if (s < attack) v *= s / (float)attack;
                    if (s > fade) v *= (n.Length - s) / 700f;
                    dry[at + i] += v;
                    hall[at + i] += v * send;
                    p = unchecked(p + inc);
                    g *= d;
                }
            }
        }

        // A skin drum: the pitch falls onto its note while a soft knock marks the start.
        private static void Drum(ref FootNote n, int from, float[] dry, float[] hall, int at, int count)
        {
            float tau = n.Ring * AudioSynth.Rate, bend = 0.028f * AudioSynth.Rate;
            float d = Mathf.Exp(-1f / tau), db = Mathf.Exp(-1f / bend), g = n.Amp * Mathf.Exp(-from / tau), e = Mathf.Exp(-from / bend);
            float w = 2f * Mathf.PI * n.Hz / AudioSynth.Rate;
            for (int i = 0; i < count; i++)
            {
                int s = from + i;
                float phase = w * (s + 1.6f * bend * (1f - e));
                float v = Mathf.Sin(phase) * g;
                if (s < 500) v += (Noise(n.Seed, s) + Noise(n.Seed, s + 1) + Noise(n.Seed, s + 2)) * 0.09f * n.Amp * (1f - s / 500f);
                if (s < 40) v *= s / 40f;
                int left = n.Length - s;
                if (left < 400) v *= left / 400f;
                dry[at + i] += v;
                hall[at + i] += v * n.Send;
                g *= d;
                e *= db;
            }
        }

        // A small dry tick of bright noise (differences of neighbours keep only the top).
        private static void Tick(ref FootNote n, int from, float[] dry, float[] hall, int at, int count)
        {
            float tau = n.Ring * AudioSynth.Rate, d = Mathf.Exp(-1f / tau), g = n.Amp * Mathf.Exp(-from / tau);
            for (int i = 0; i < count; i++)
            {
                int s = from + i;
                float v = (Noise(n.Seed, s) - Noise(n.Seed, s + 1)) * 0.5f * g;
                if (s < 12) v *= s / 12f;
                int left = n.Length - s;
                if (left < 100) v *= left / 100f;
                dry[at + i] += v;
                hall[at + i] += v * n.Send;
                g *= d;
            }
        }

        /// <summary>The same random value for the same seed and place, -1 to 1.</summary>
        public static float Noise(uint seed, int i)
        {
            uint h = unchecked(seed * 374761393u + (uint)i * 668265263u);
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 8388608f - 1f;
        }
    }

    /// <summary>
    /// The hall around the music: eight damped echoes side by side and three that smear them. It remembers its sound between
    /// slices. Also takes out any constant offset and rounds the loudest moments off, so nothing can clip.
    /// </summary>
    public sealed class FootHall
    {
        private static readonly int[] Combs = { 887, 953, 1021, 1093, 1163, 1237, 1303, 1381 };
        private static readonly int[] Passes = { 277, 211, 113 };
        private readonly float[][] _comb = new float[Combs.Length][];
        private readonly float[][] _pass = new float[Passes.Length][];
        private readonly int[] _ci = new int[Combs.Length];
        private readonly int[] _pi = new int[Passes.Length];
        private readonly float[] _low = new float[Combs.Length];
        private readonly float[] _back = new float[Combs.Length];
        private float _x1, _y1;

        /// <summary>A hall that rings for this many seconds.</summary>
        public FootHall(float seconds)
        {
            for (int i = 0; i < Combs.Length; i++)
            {
                _comb[i] = new float[Combs[i]];
                _back[i] = Mathf.Pow(10f, -3f * (Combs[i] / (float)AudioSynth.Rate) / Mathf.Max(0.3f, seconds));
            }
            for (int i = 0; i < Passes.Length; i++) _pass[i] = new float[Passes[i]];
        }

        /// <summary>The highest value the end stage lets through.</summary>
        public const float Ceiling = 0.95f;

        /// <summary>Rounds a value off softly above 0.7; it never reaches the ceiling.</summary>
        public static float Round(float x)
        {
            float a = x < 0f ? -x : x;
            if (a <= 0.7f) return x;
            float t = (a - 0.7f) / (Ceiling - 0.7f);
            a = 0.7f + (Ceiling - 0.7f) * t / (1f + t);
            return x < 0f ? -a : a;
        }

        /// <summary>Adds the hall to the dry sound and writes the finished samples into output (output may be the dry buffer).</summary>
        public void Run(float[] dry, float[] send, float[] output, int count, float gain)
        {
            for (int k = 0; k < Combs.Length; k++)
            {
                float[] c = _comb[k];
                int at = _ci[k], len = c.Length;
                float low = _low[k], back = _back[k];
                // The echoes gather in the part of the send buffer they have already read.
                for (int i = 0; i < count; i++)
                {
                    float o = c[at];
                    low += (o - low) * 0.72f;
                    c[at] = send[i] * 0.16f + low * back + 1e-20f;
                    if (++at == len) at = 0;
                    dry[i] += o;
                }
                _ci[k] = at;
                _low[k] = low;
            }
            float x1 = _x1, y1 = _y1;
            for (int i = 0; i < count; i++)
            {
                float x = dry[i];
                // Everything slower than about 12 swings a second is offset, not music.
                float y = x - x1 + 0.9965f * y1;
                x1 = x;
                y1 = y + 1e-20f;
                output[i] = Round(y * gain);
            }
            _x1 = x1;
            _y1 = y1;
        }

        /// <summary>Smears a send buffer before it goes into the hall, so single plucks do not come back as single echoes.</summary>
        public void Smear(float[] send, int count)
        {
            for (int k = 0; k < Passes.Length; k++)
            {
                float[] p = _pass[k];
                int at = _pi[k], len = p.Length;
                for (int i = 0; i < count; i++)
                {
                    float o = p[at], v = send[i] + o * 0.62f;
                    p[at] = v + 1e-20f;
                    send[i] = o - v * 0.62f;
                    if (++at == len) at = 0;
                }
                _pi[k] = at;
            }
        }
    }
}
