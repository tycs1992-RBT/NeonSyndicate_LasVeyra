using System;

namespace NeonSyndicate
{
    /// <summary>
    /// Every clip the hidden places, the world objects, the guardians, the Artifacts and the Reliquary can ask for.
    /// The first block exists once for each of the six places, the second once for each of the four families, then
    /// one group of five kinds of matter, one tone for each of the twelve Artifacts and one chord for each set of them.
    /// </summary>
    public enum PlaceClip
    {
        // Once for each place (index 0 to 5).
        Pull, Room, Rest,
        StormTakes, Gate, WheelSolved, Wakes, Falls, Rise, WheelRight, WheelWrong, BreachRoom, Shrine, Done, StormWarn,
        // Once for each family (index 0 to 3).
        ObjOpen, ObjRefuse, ObjDig, ObjDig2, ObjDigLast, ObjBreak, ObjBreak2, ObjBreak3, ObjRead, ObjLink,
        Casket, WindUp, Stagger, FallDim, FallKneel, FallLight, WaveDown, KindEnd,
        // Stone, metal, ice, fire, chest (index 0 to 4).
        Matter,
        // One for each Artifact (index 0 to 11).
        RelicTone,
        // One for each set of Artifacts (index = a bit for each, 1 to 4095).
        RelicChord,
        Count
    }

    /// <summary>
    /// The sounds of the hidden places as plain sample maths: no engine, float arrays out. It speaks the language of
    /// the four family voices of the battle sounds (Ember crackles and breathes, Storm snaps and hums, Void folds in
    /// and pulls, Glass rings) and keeps everything in one scale, so that a bed, a beat, an object and the chord of
    /// the Reliquary never fight each other. This file holds the tools; the recipes are in the other parts.
    /// </summary>
    public static partial class PlaceSynth
    {
        /// <summary>Samples each second, the same as every other sound of the game.</summary>
        public const int Rate = 22050;

        /// <summary>How many places, families, kinds of matter and Artifacts there are.</summary>
        public const int Places = 6, Families = 4, Matters = 5, Relics = 12;

        /// <summary>The shapes of a tone.</summary>
        public enum Wave { Sine, Square, Saw, Triangle }

        /// <summary>The family whose voice a place speaks: Kiln Ember, Choir Glass, Tide Void, Cage Storm, Rime Ember, Well all four (given as Ember).</summary>
        private static readonly int[] PlaceFamilyTable = { 0, 3, 2, 1, 0, 0 };

        /// <summary>The steps of the scale in half tones above G: G, A, B, D, E. No two of them are a half tone or a tritone apart.</summary>
        private static readonly int[] Scale = { 0, 2, 4, 7, 9 };

        /// <summary>The family of a place (0 Ember, 1 Storm, 2 Void, 3 Glass).</summary>
        public static int PlaceFamily(int place) { return PlaceFamilyTable[((place % Places) + Places) % Places]; }

        /// <summary>How many of each clip there are: 6, 4, 5, 12 or 4096.</summary>
        public static int Indices(PlaceClip c)
        {
            if (c < PlaceClip.ObjOpen) return Places;
            if (c < PlaceClip.Matter) return Families;
            if (c == PlaceClip.Matter) return Matters;
            if (c == PlaceClip.RelicTone) return Relics;
            return 1 << Relics;
        }

        /// <summary>True for the clips that go round without an end.</summary>
        public static bool IsLoop(PlaceClip c) { return c == PlaceClip.Pull || c == PlaceClip.Room || c == PlaceClip.Rest || c == PlaceClip.RelicChord; }

        /// <summary>The pitch of step number n of the scale, counted from the G below middle C (196 Hz): 0 G, 1 A, 2 B, 3 D, 4 E, 5 the next G.</summary>
        public static float Step(int n)
        {
            int octave = (int)Math.Floor(n / 5.0), at = n - octave * 5;
            return (float)(196.0 * Math.Pow(2.0, (Scale[at] + 12 * octave) / 12.0));
        }

        // ------------------------------------------------------------------ plain tools (the same maths as AudioSynth)

        internal static float[] Buf(float seconds) { return new float[Math.Max(1, (int)(seconds * Rate))]; }

        /// <summary>A number from 0 to 1 that depends only on a seed and an index.</summary>
        internal static float Jit(int seed, int i)
        {
            unchecked
            {
                uint h = (uint)seed * 73856093u ^ (uint)i * 19349663u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; h *= 0x27d4eb2du; h ^= h >> 13;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }

        private static float Env(float t, float dur, float attack, float decay)
        {
            if (t < 0f || t > dur) return 0f;
            float a = attack > 0f ? Clamp01(t / attack) : 1f;
            float d = decay > 0f && t >= attack ? (float)Math.Exp(-(t - attack) / decay) : 1f;
            return a * d * Clamp01((dur - t) / 0.01f);
        }

        private static int Slot(float[] b, int idx, bool wrap)
        {
            if (!wrap) return idx >= 0 && idx < b.Length ? idx : -1;
            int m = idx % b.Length;
            return m < 0 ? m + b.Length : m;
        }

        /// <summary>Adds filtered noise. A filter of 0 Hz is off. Colour 0 is white, 1 brown. With wrap it runs over the end to the start.</summary>
        internal static void Noise(float[] b, float start, float dur, float amp, float attack, float decay, float lpHz, float hpHz, int seed, float color = 0f, bool wrap = false)
        {
            uint r = unchecked((uint)seed * 2654435761u + 1u);
            float lpA = lpHz > 0f ? 1f - (float)Math.Exp(-2.0 * Math.PI * lpHz / Rate) : 1f;
            float hpA = hpHz > 0f ? 1f - (float)Math.Exp(-2.0 * Math.PI * hpHz / Rate) : 0f;
            float lp = 0f, low = 0f, brown = 0f;
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                r ^= r << 13; r ^= r >> 17; r ^= r << 5;
                float x = (r & 0xFFFFFF) / 8388608f - 1f;
                if (color > 0f)
                {
                    brown = brown * 0.985f + x * 0.12f;
                    x += (brown * 4f - x) * color;
                }
                lp += lpA * (x - lp);
                float y = lp;
                if (hpA > 0f)
                {
                    low += hpA * (y - low);
                    y -= low;
                }
                int idx = Slot(b, s0 + i, wrap);
                if (idx >= 0) b[idx] += y * amp * Env(i / (float)Rate, dur, attack, decay);
            }
        }

        /// <summary>Adds a tone that glides from f0 to f1.</summary>
        internal static void Tone(float[] b, float start, float dur, float f0, float f1, float amp, float attack, float decay, Wave wave, float vibratoHz = 0f, float vibratoDepth = 0f, bool wrap = false)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = n > 1 ? i / (float)(n - 1) : 0f;
                double f = f0 + (f1 - f0) * k;
                if (vibratoHz > 0f) f *= 1.0 + Math.Sin(t * vibratoHz * Math.PI * 2.0) * vibratoDepth;
                phase += f / Rate;
                float p = (float)(phase - Math.Floor(phase)), v;
                switch (wave)
                {
                    case Wave.Square: v = p < 0.5f ? 1f : -1f; break;
                    case Wave.Saw: v = p * 2f - 1f; break;
                    case Wave.Triangle: v = p < 0.5f ? p * 4f - 1f : 3f - p * 4f; break;
                    default: v = (float)Math.Sin(p * Math.PI * 2.0); break;
                }
                int idx = Slot(b, s0 + i, wrap);
                if (idx >= 0) b[idx] += v * amp * Env(t, dur, attack, decay);
            }
        }

        /// <summary>A gentle low pass over the whole buffer. With wrap the filter has already heard the end when it starts.</summary>
        internal static void LowPass(float[] b, float hz, bool wrap = false)
        {
            float a = 1f - (float)Math.Exp(-2.0 * Math.PI * hz / Rate), y = 0f;
            if (wrap)
                for (int i = Math.Max(0, b.Length - 4096); i < b.Length; i++) y += a * (b[i] - y);
            for (int i = 0; i < b.Length; i++)
            {
                y += a * (b[i] - y);
                b[i] = y;
            }
        }

        /// <summary>A low pass whose edge glides from hz0 at the start of the span to hz1 at its end.</summary>
        internal static void Sweep(float[] b, float start, float dur, float hz0, float hz1)
        {
            int s0 = Math.Max(0, (int)(start * Rate)), s1 = Math.Min(b.Length, (int)((start + dur) * Rate));
            float y = 0f;
            double ratio = Math.Log(hz1 / hz0);
            for (int i = s0; i < s1; i++)
            {
                double hz = hz0 * Math.Exp(ratio * (i - s0) / Math.Max(1, s1 - s0 - 1));
                float a = 1f - (float)Math.Exp(-2.0 * Math.PI * hz / Rate);
                y += a * (b[i] - y);
                b[i] = y;
            }
        }

        /// <summary>Adds the buffer to itself a little later, a few times: a small room.</summary>
        internal static void Echo(float[] b, float delay, float gain, int taps)
        {
            int d = (int)(delay * Rate);
            if (d <= 0) return;
            for (int t = 0; t < taps; t++)
                for (int i = b.Length - 1; i >= d; i--) b[i] += b[i - d] * gain;
        }

        /// <summary>
        /// A hall: four echoes that feed themselves and two that smear, the classic recipe. Wet is the share of the hall,
        /// seconds how long it takes to die. With wrap the hall has already heard the whole loop once, so a loop stays a loop.
        /// </summary>
        internal static void Hall(float[] b, float wet, float seconds, bool wrap = false)
        {
            int[] comb = { 557, 593, 641, 677 }, pass = { 113, 277 };
            float[][] line = new float[comb.Length][];
            float[] gain = new float[comb.Length], damp = new float[comb.Length];
            int[] at = new int[comb.Length];
            for (int c = 0; c < comb.Length; c++)
            {
                line[c] = new float[comb[c]];
                gain[c] = (float)Math.Pow(10.0, -3.0 * comb[c] / (Rate * (double)seconds));
            }
            float[][] smear = { new float[pass[0]], new float[pass[1]] };
            int[] sat = new int[2];
            float[] dry = wrap ? (float[])b.Clone() : b;
            for (int round = wrap ? 0 : 1; round < 2; round++)
            {
                for (int i = 0; i < b.Length; i++)
                {
                    float x = dry[i], sum = 0f;
                    for (int c = 0; c < comb.Length; c++)
                    {
                        float y = line[c][at[c]];
                        damp[c] += 0.45f * (y - damp[c]);
                        line[c][at[c]] = x + damp[c] * gain[c];
                        at[c] = (at[c] + 1) % comb[c];
                        sum += y;
                    }
                    sum *= 0.25f;
                    for (int p = 0; p < 2; p++)
                    {
                        float held = smear[p][sat[p]], put = sum + held * 0.5f;
                        smear[p][sat[p]] = put;
                        sat[p] = (sat[p] + 1) % pass[p];
                        sum = held - put * 0.5f;
                    }
                    if (round == 1) b[i] = x * (1f - wet * 0.4f) + sum * wet;
                }
            }
        }

        /// <summary>Makes the span quieter towards its end and louder again after it: the held breath before a great moment.</summary>
        internal static void Hush(float[] b, float from, float to, float floor)
        {
            int s0 = (int)(from * Rate), s1 = Math.Min(b.Length, (int)(to * Rate));
            for (int i = Math.Max(0, s0); i < s1; i++)
            {
                float k = (i - s0) / (float)Math.Max(1, s1 - s0);
                b[i] *= 1f - (1f - floor) * k * k;
            }
        }

        // ------------------------------------------------------------------ tools for loops

        /// <summary>
        /// A tone that is held for the whole loop and fits into it exactly (its pitch is moved by less than a
        /// sixteenth of a Hz so that a whole number of waves fills the loop). Overtones 1 to harmonics, each weaker by
        /// its number to the power of tilt. The loudness follows env, which is asked with the place in the loop from 0 to 1.
        /// </summary>
        internal static void Sing(float[] b, double hz, double amp, int harmonics, double tilt, Func<double, double> env)
        {
            int n = b.Length;
            double waves = Math.Max(1.0, Math.Round(hz * n / Rate));
            for (int h = 1; h <= harmonics; h++)
            {
                if (waves * h * Rate / n > Rate * 0.45) break;
                double step = 2.0 * Math.PI * waves * h / n, a = amp / Math.Pow(h, tilt), phase = h * 1.7;
                for (int i = 0; i < n; i++) b[i] += (float)(Math.Sin(step * i + phase) * a * (env == null ? 1.0 : env(i / (double)n)));
            }
        }

        /// <summary>Noise that goes round: the end runs into the start without a seam. About as loud as 1.</summary>
        internal static float[] Ring(int length, float lpHz, float hpHz, int seed, float color)
        {
            float[] o = new float[length];
            uint r = unchecked((uint)seed * 2654435761u + 1u);
            for (int i = 0; i < length; i++)
            {
                r ^= r << 13; r ^= r >> 17; r ^= r << 5;
                o[i] = (r & 0xFFFFFF) / 8388608f - 1f;
            }
            float lpA = lpHz > 0f ? 1f - (float)Math.Exp(-2.0 * Math.PI * lpHz / Rate) : 1f;
            float hpA = hpHz > 0f ? 1f - (float)Math.Exp(-2.0 * Math.PI * hpHz / Rate) : 0f;
            float lp = 0f, low = 0f, brown = 0f;
            float[] w = (float[])o.Clone();
            int lead = Math.Min(length, 8192);
            for (int k = -lead; k < length; k++)
            {
                float x = w[k < 0 ? k + length : k];
                if (color > 0f)
                {
                    brown = brown * 0.985f + x * 0.12f;
                    x += (brown * 4f - x) * color;
                }
                lp += lpA * (x - lp);
                float y = lp;
                if (hpA > 0f)
                {
                    low += hpA * (y - low);
                    y -= low;
                }
                if (k >= 0) o[k] = y;
            }
            return o;
        }

        /// <summary>Adds a ring of noise to a loop, as loud as env says at each place of the loop.</summary>
        internal static void Air(float[] b, float lpHz, float hpHz, int seed, float color, double amp, Func<double, double> env)
        {
            float[] n = Ring(b.Length, lpHz, hpHz, seed, color);
            // Every ring is brought to the same strength first (a quarter), so the amounts of a recipe can be compared.
            double level = 0.25 / Math.Max(1e-6, Math.Pow(10.0, Rms(n) / 20.0));
            for (int i = 0; i < b.Length; i++) b[i] += (float)(n[i] * level * amp * (env == null ? 1.0 : env(i / (double)b.Length)));
        }

        /// <summary>Noise that whistles at one pitch, going round like <see cref="Ring"/>: wind in a crack.</summary>
        internal static void Whistle(float[] b, double hz, double q, int seed, double amp, Func<double, double> env)
        {
            int n = b.Length;
            float[] w = Ring(n, 0f, 0f, seed, 0f);
            double w0 = 2.0 * Math.PI * hz / Rate, alpha = Math.Sin(w0) / (2.0 * q), a0 = 1.0 + alpha;
            double b0 = alpha / a0, a1 = -2.0 * Math.Cos(w0) / a0, a2 = (1.0 - alpha) / a0;
            double x1 = 0.0, x2 = 0.0, y1 = 0.0, y2 = 0.0;
            float[] o = new float[n];
            for (int k = -Math.Min(n, 8192); k < n; k++)
            {
                double x = w[k < 0 ? k + n : k], y = b0 * x - b0 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                if (k >= 0) o[k] = (float)y;
            }
            double level = 0.25 / Math.Max(1e-6, Math.Pow(10.0, Rms(o) / 20.0));
            for (int k = 0; k < n; k++) b[k] += (float)(o[k] * level * amp * (env == null ? 1.0 : env(k / (double)n)));
        }

        /// <summary>A slow rise and fall: 1 at the top, 1 minus depth at the bottom, this many times in a loop.</summary>
        internal static Func<double, double> Lfo(double cycles, double depth, double phase)
        {
            return x => 1.0 - depth * (0.5 + 0.5 * Math.Cos(2.0 * Math.PI * (cycles * x + phase)));
        }

        /// <summary>Two shapes of loudness at once: one times the other.</summary>
        internal static Func<double, double> Both(Func<double, double> a, Func<double, double> b) { return x => a(x) * b(x); }

        /// <summary>One swell in a loop: 1 at centre, rising over up before it and falling over down after it (all as shares of the loop), 0 elsewhere.</summary>
        internal static double Bump(double x, double centre, double up, double down)
        {
            double d = x - centre;
            d -= Math.Floor(d + 0.5);
            if (d < 0.0) return d > -up ? 0.5 + 0.5 * Math.Cos(Math.PI * d / up) : 0.0;
            return d < down ? 0.5 + 0.5 * Math.Cos(Math.PI * d / down) : 0.0;
        }

        // ------------------------------------------------------------------ the grains of the four families

        /// <summary>Ember: coal that spits, short dry grains at uneven moments.</summary>
        internal static void Crackle(float[] n, float start, float span, int count, float loud, int seed, bool wrap = false)
        {
            for (int i = 0; i < count; i++)
            {
                float at = start + span * (i + Jit(seed, i)) / count;
                float amp = loud * (0.6f + 0.4f * Jit(seed + 1, i)) * (1f - 0.5f * i / count);
                Noise(n, at, 0.008f + 0.010f * Jit(seed + 2, i), amp, 0.0006f, 0.003f + 0.003f * Jit(seed + 3, i), 0f, 1400f + 1200f * Jit(seed + 4, i), seed + 10 + i, 0f, wrap);
            }
        }

        /// <summary>Storm: the dry snap of a whip.</summary>
        internal static void Snap(float[] n, float at, float loud, int seed, bool wrap = false)
        {
            Noise(n, at, 0.012f, loud, 0.0004f, 0.0028f, 0f, 1900f, seed, 0f, wrap);
        }

        /// <summary>Storm: electric tearing, bright noise chopped into short bursts whose rate runs from hz0 to hz1. A decay of 0 holds the level.</summary>
        internal static void Tear(float[] n, float start, float dur, float amp, float hz0, float hz1, float hpHz, float attack, float decay, int seed, bool wrap = false)
        {
            int s0 = (int)(start * Rate), count = (int)(dur * Rate);
            float hpA = 1f - (float)Math.Exp(-2.0 * Math.PI * hpHz / Rate), low = 0f, phase = 0f;
            uint r = unchecked((uint)seed * 2654435761u + 1u);
            for (int i = 0; i < count; i++)
            {
                r ^= r << 13; r ^= r >> 17; r ^= r << 5;
                float x = (r & 0xFFFFFF) / 8388608f - 1f;
                low += hpA * (x - low);
                float y = x - low, k = count > 1 ? i / (float)(count - 1) : 0f, time = i / (float)Rate;
                phase += (hz0 + (hz1 - hz0) * k) / Rate;
                phase -= (float)Math.Floor(phase);
                float gate = phase < 0.3f ? 1f : 0.06f;
                float env = attack > 0f ? Clamp01(time / attack) : 1f;
                if (decay > 0f && time > attack) env *= (float)Math.Exp(-(time - attack) / decay);
                env *= Clamp01((dur - time) / 0.005f);
                int idx = Slot(n, s0 + i, wrap);
                if (idx >= 0) n[idx] += y * gate * env * amp;
            }
        }

        /// <summary>Void: air drawn in, dark noise that grows and is cut off.</summary>
        internal static void Breath(float[] n, float at, float dur, float loud, int seed, bool wrap = false)
        {
            Noise(n, at, dur, loud, dur * 0.94f, 0.004f, 800f, 70f, seed, 0.8f, wrap);
        }

        /// <summary>Void: a stone knocks against the wall of a well.</summary>
        internal static void Stone(float[] b, float at, float hz, float loud, int seed, bool wrap = false)
        {
            Tone(b, at, 0.11f, hz, hz * 0.72f, loud, 0.0015f, 0.028f, Wave.Sine, 0f, 0f, wrap);
            Tone(b, at, 0.06f, hz * 2.3f, hz * 1.9f, loud * 0.35f, 0.001f, 0.012f, Wave.Sine, 0f, 0f, wrap);
            Tone(b, at, 0.14f, hz * 1.5f, hz * 1.32f, loud * 0.40f, 0.002f, 0.04f, Wave.Sine, 0f, 0f, wrap);
            Noise(b, at, 0.03f, loud * 0.5f, 0.001f, 0.008f, 900f, 120f, seed, 0.5f, wrap);
        }

        /// <summary>Glass: the rim of a glass, struck. Three clear partials that are not in tune, the high ones die first.</summary>
        internal static void Rim(float[] b, float at, float hz, float loud, float ring, bool wrap = false)
        {
            Tone(b, at, ring * 4.5f, hz, hz, loud, 0.0008f, ring, Wave.Sine, 0f, 0f, wrap);
            if (hz * 2.32f < 9800f) Tone(b, at, ring * 3.2f, hz * 2.32f, hz * 2.32f, loud * 0.50f, 0.0008f, ring * 0.6f, Wave.Sine, 0f, 0f, wrap);
            if (hz * 4.25f < 9800f) Tone(b, at, ring * 2f, hz * 4.25f, hz * 4.25f, loud * 0.25f, 0.0006f, ring * 0.35f, Wave.Sine, 0f, 0f, wrap);
        }

        /// <summary>Glass: one splinter touches the floor.</summary>
        internal static void Splinter(float[] b, float at, float hz, float loud, bool wrap = false)
        {
            Tone(b, at, 0.06f, hz, hz * 1.01f, Math.Max(0.02f, loud), 0.0005f, 0.012f, Wave.Sine, 0f, 0f, wrap);
        }

        /// <summary>Glass: the tick of a crack in ice.</summary>
        internal static void Tick(float[] n, float at, float loud, int seed, bool wrap = false)
        {
            Noise(n, at, 0.006f, loud, 0.0003f, 0.0015f, 0f, 3500f, seed, 0f, wrap);
        }

        /// <summary>A bell: hum, strike note, the small third that makes it a bell, and the bright partials that die first.</summary>
        internal static void Bell(float[] b, float at, float hz, float loud, float ring, bool wrap = false)
        {
            float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.74f, 3.76f, 5.1f }, part = { 0.28f, 1f, 0.38f, 0.22f, 0.46f, 0.20f, 0.11f, 0.05f };
            for (int i = 0; i < ratio.Length; i++)
            {
                float f = hz * ratio[i];
                if (f > Rate * 0.45f) break;
                float live = ring / (float)Math.Pow(Math.Max(0.5f, ratio[i]), 0.85);
                Tone(b, at, live * 5f, f, f * (i == 1 ? 0.9985f : 1f), loud * part[i], 0.002f, live, Wave.Sine, 0f, 0f, wrap);
            }
        }

        /// <summary>
        /// One note in the voice of a family: Ember warm with a spit of coal, Storm a snap and a short buzzing string, Void a
        /// hollow note that sags an octave lower, Glass a struck rim two octaves higher.
        /// </summary>
        internal static void Voice(float[] b, int family, float at, float hz, float loud, float seconds, int seed, bool wrap = false)
        {
            switch (family & 3)
            {
                case 0:
                    Tone(b, at, seconds, hz, hz, loud, 0.012f, seconds * 0.30f, Wave.Triangle, 0f, 0f, wrap);
                    Tone(b, at, seconds * 0.7f, hz * 2f, hz * 2f, loud * 0.22f, 0.008f, seconds * 0.16f, Wave.Sine, 0f, 0f, wrap);
                    Tone(b, at, seconds * 0.5f, hz * 0.5f, hz * 0.5f, loud * 0.30f, 0.02f, seconds * 0.2f, Wave.Sine, 0f, 0f, wrap);
                    Crackle(b, at, Math.Min(0.12f, seconds * 0.4f), 3, loud * 0.45f, seed, wrap);
                    break;
                case 1:
                    Snap(b, at, loud * 1.1f, seed, wrap);
                    Tone(b, at, seconds * 0.6f, hz * 2f, hz * 2f, loud * 0.30f, 0.001f, seconds * 0.13f, Wave.Saw, 55f, 0.012f, wrap);
                    Tone(b, at, seconds * 0.8f, hz, hz, loud * 0.50f, 0.002f, seconds * 0.2f, Wave.Triangle, 0f, 0f, wrap);
                    Noise(b, at + 0.004f, Math.Min(0.09f, seconds * 0.4f), loud * 0.14f, 0.002f, 0.03f, 0f, 5000f, seed + 1, 0f, wrap);
                    break;
                case 2:
                    Tone(b, at, seconds, hz * 0.5f, hz * 0.47f, loud * 1.1f, 0.004f, seconds * 0.3f, Wave.Sine, 0f, 0f, wrap);
                    Tone(b, at, seconds * 0.8f, hz, hz * 0.94f, loud * 0.35f, 0.004f, seconds * 0.2f, Wave.Sine, 0f, 0f, wrap);
                    Stone(b, at, hz * 0.75f, loud * 0.5f, seed, wrap);
                    break;
                default:
                    Rim(b, at, hz * 4f, loud * 0.55f, Math.Max(0.03f, seconds * 0.16f), wrap);
                    Tone(b, at, seconds, hz * 2f, hz * 2f, loud * 0.32f, 0.001f, seconds * 0.24f, Wave.Sine, 0f, 0f, wrap);
                    Tick(b, at, loud * 0.4f, seed, wrap);
                    break;
            }
        }

        /// <summary>The small sign of a family, a tenth of a second: a spit of coal, a snap, a breath drawn in, a rim.</summary>
        internal static void Sign(float[] b, int family, float at, float loud, int seed)
        {
            switch (family & 3)
            {
                case 0:
                    Noise(b, at, 0.14f, loud * 0.9f, 0.03f, 0.04f, 1500f, 200f, seed, 0.5f);
                    Crackle(b, at + 0.02f, 0.14f, 4, loud, seed + 1);
                    break;
                case 1:
                    Snap(b, at, loud * 1.3f, seed);
                    Tear(b, at + 0.004f, 0.07f, loud * 0.8f, 150f, 210f, 1600f, 0.001f, 0.025f, seed + 1);
                    Tone(b, at, 0.05f, 2350f, 1200f, loud * 0.5f, 0.0006f, 0.015f, Wave.Saw);
                    break;
                case 2:
                    Breath(b, at, 0.16f, loud * 1.4f, seed);
                    Tone(b, at, 0.16f, 70f, 120f, loud * 1.2f, 0.15f, 0.004f, Wave.Sine);
                    break;
                default:
                    Rim(b, at, 2093f, loud, 0.045f);
                    Splinter(b, at + 0.05f, 5200f, loud * 0.5f);
                    break;
            }
        }

        // ------------------------------------------------------------------ measuring and the last step

        /// <summary>The highest sample.</summary>
        public static float Peak(float[] b)
        {
            float m = 0f;
            for (int i = 0; i < b.Length; i++) m = Math.Max(m, Math.Abs(b[i]));
            return m;
        }

        /// <summary>The mean power of the whole clip in decibels below full scale.</summary>
        public static float Rms(float[] b)
        {
            double sum = 0.0;
            for (int i = 0; i < b.Length; i++) sum += b[i] * (double)b[i];
            return (float)(10.0 * Math.Log10(sum / Math.Max(1, b.Length) + 1e-12));
        }

        /// <summary>
        /// How loud a clip is for the ear, in decibels below full scale: the loudest tenth of a second after two gentle
        /// high passes at 300 Hz. The very same measure as BattleSounds.Loudness, so the two can be compared.
        /// </summary>
        public static float Loudness(float[] b)
        {
            int window = Rate / 10;
            float a = 1f - (float)Math.Exp(-2.0 * Math.PI * 300.0 / Rate), low1 = 0f, low2 = 0f;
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
            return (float)(10.0 * Math.Log10(best / window + 1e-12));
        }

        /// <summary>The loudest tenth of a second of a clip as it is, deep notes counted in full, in decibels below full scale.</summary>
        public static float PlainLoudness(float[] b)
        {
            int window = Rate / 10;
            double sum = 0.0, best = 0.0;
            for (int i = 0; i < b.Length; i++)
            {
                sum += b[i] * (double)b[i];
                if (i >= window) sum -= b[i - window] * (double)b[i - window];
                if (sum > best) best = sum;
            }
            return (float)(10.0 * Math.Log10(best / window + 1e-12));
        }

        /// <summary>How far the unweighed loudness of a short clip may stand above its level for the ear, in decibels.</summary>
        public const float DeepRoom = 8f;

        /// <summary>The step from the last sample of a loop back to its first.</summary>
        public static float SeamJump(float[] b) { return b.Length < 2 ? 0f : Math.Abs(b[0] - b[b.Length - 1]); }

        /// <summary>The largest step between two neighbouring samples anywhere in the clip.</summary>
        public static float LargestStep(float[] b)
        {
            float m = 0f;
            for (int i = 1; i < b.Length; i++) m = Math.Max(m, Math.Abs(b[i] - b[i - 1]));
            return m;
        }

        /// <summary>The share of the power of a clip that lies between two pitches (a plain measure, slow, for tests and the lab).</summary>
        public static float BandShare(float[] b, float fromHz, float toHz)
        {
            const int size = 4096;
            double inside = 0.0, all = 1e-12;
            double[] re = new double[size], im = new double[size];
            for (int start = 0; start + size <= b.Length; start += size * 4)
            {
                for (int i = 0; i < size; i++)
                {
                    re[i] = b[start + i] * (0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / (size - 1)));
                    im[i] = 0.0;
                }
                Fourier(re, im);
                for (int i = 1; i < size / 2; i++)
                {
                    double p = re[i] * re[i] + im[i] * im[i], hz = i * (double)Rate / size;
                    all += p;
                    if (hz >= fromHz && hz <= toHz) inside += p;
                }
            }
            return (float)(inside / all);
        }

        /// <summary>The spectrum of a frame, in place (the length must be a power of two).</summary>
        public static void Fourier(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double tr = re[i]; re[i] = re[j]; re[j] = tr;
                    double ti = im[i]; im[i] = im[j]; im[j] = ti;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = -2.0 * Math.PI / len, wr = Math.Cos(angle), wi = Math.Sin(angle);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1.0, ci = 0.0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, c = i + k + len / 2;
                        double xr = re[c] * cr - im[c] * ci, xi = re[c] * ci + im[c] * cr;
                        re[c] = re[a] - xr; im[c] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        double nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = nr;
                    }
                }
            }
        }

        /// <summary>
        /// The last step of a short clip: it starts and ends at zero, is as loud for the ear as asked (never louder than
        /// the heavy blows of the battle sounds, which stand at minus 20.5) and never peaks above 0.9.
        /// </summary>
        internal static void Finish(float[] b, float levelDb, float fadeIn, float fadeOut)
        {
            int head = Math.Min(b.Length / 2, Math.Max(2, (int)(fadeIn * Rate))), tail = Math.Min(b.Length / 2, Math.Max(2, (int)(fadeOut * Rate)));
            for (int i = 0; i < head; i++) b[i] *= i / (float)head;
            for (int i = 0; i < tail; i++) b[b.Length - 1 - i] *= i / (float)tail;
            float peak = Peak(b);
            if (peak < 1e-6f) return;
            float level = Math.Min(levelDb, LoudestDb);
            float gain = (float)Math.Pow(10.0, (level - Loudness(b)) / 20.0);
            // The ear forgives deep notes, a loudspeaker does not: unweighed, the loudest tenth of a second stays within 8 dB of the level.
            float plain = (float)Math.Pow(10.0, (level + DeepRoom - PlainLoudness(b)) / 20.0);
            if (plain < gain) gain = plain;
            if (peak * gain > 0.9f) gain = 0.9f / peak;
            for (int i = 0; i < b.Length; i++) b[i] *= gain;
        }

        /// <summary>The last step of a loop: its mean power is set, and it never peaks above 0.7. Nothing is faded: the loop is whole.</summary>
        internal static void FinishLoop(float[] b, float rmsDb)
        {
            float peak = Peak(b);
            if (peak < 1e-6f) return;
            float gain = (float)Math.Pow(10.0, (rmsDb - Rms(b)) / 20.0);
            if (peak * gain > 0.7f) gain = 0.7f / peak;
            for (int i = 0; i < b.Length; i++) b[i] *= gain;
        }

        /// <summary>No clip of the places is louder for the ear than this: one decibel under the heavy blows of a fight.</summary>
        public const float LoudestDb = -21.5f;

        // ------------------------------------------------------------------ the catalogue

        /// <summary>Makes a clip. Safe to call from any thread: nothing is shared.</summary>
        public static float[] Make(PlaceClip c, int index)
        {
            int n = Indices(c);
            index = ((index % n) + n) % n;
            if (c <= PlaceClip.Rest) return MakeBed(c, index);
            if (c < PlaceClip.ObjOpen) return MakeBeat(c, index);
            if (c < PlaceClip.Casket) return MakeObject(c, index);
            if (c < PlaceClip.Matter) return MakeGuardian(c, index);
            if (c == PlaceClip.Matter) return MakeMatter(index);
            if (c == PlaceClip.RelicTone) return MakeRelicTone(index);
            return MakeRelicChord(index);
        }

        /// <summary>The length of a clip in seconds, without making it.</summary>
        public static float Seconds(PlaceClip c, int index)
        {
            switch (c)
            {
                case PlaceClip.Pull: return PullLength[index % Places];
                case PlaceClip.Room: return RoomLength[index % Places];
                case PlaceClip.Rest: return RestLength[index % Places];
                case PlaceClip.StormTakes: return 1.5f;
                case PlaceClip.Gate: return 2.0f;
                case PlaceClip.WheelSolved: return 2.6f;
                case PlaceClip.Wakes: return 2.6f;
                case PlaceClip.Falls: return 2.0f;
                case PlaceClip.Rise: return RiseAt + 2.6f;
                case PlaceClip.WheelRight: return 0.6f;
                case PlaceClip.WheelWrong: return 0.45f;
                case PlaceClip.BreachRoom: return 2.4f;
                case PlaceClip.Shrine: return 2.2f;
                case PlaceClip.Done: return 4.6f;
                case PlaceClip.StormWarn: return 1.0f;
                case PlaceClip.ObjOpen: return 1.0f;
                case PlaceClip.ObjRefuse: return 0.42f;
                case PlaceClip.ObjDig: case PlaceClip.ObjDig2: return 0.32f;
                case PlaceClip.ObjDigLast: return 0.7f;
                case PlaceClip.ObjBreak: case PlaceClip.ObjBreak2: case PlaceClip.ObjBreak3: return 0.55f;
                case PlaceClip.ObjRead: return 1.5f;
                case PlaceClip.ObjLink: return 1.0f;
                case PlaceClip.Casket: return 1.2f;
                case PlaceClip.WindUp: return WindUpSeconds;
                case PlaceClip.Stagger: return 0.55f;
                case PlaceClip.FallDim: return 0.95f;
                case PlaceClip.FallKneel: return 0.85f;
                case PlaceClip.FallLight: return 2.5f;
                case PlaceClip.WaveDown: return 0.8f;
                case PlaceClip.KindEnd: return 1.4f;
                case PlaceClip.Matter: return 0.85f;
                case PlaceClip.RelicTone: return 2.6f;
                default: return ChordLength;
            }
        }

        /// <summary>The Artifact is out of the stone this long after its sound began: the bloom falls on this moment.</summary>
        public const float RiseAt = 3.0f;

        /// <summary>The great attack of a guardian winds up for this long at pitch 1; played faster it ends sooner, always at its loudest.</summary>
        public const float WindUpSeconds = 0.9f;

        /// <summary>
        /// The most memory the clips can take at once, counted at four bytes a sample: one untaken place with its beds
        /// and beats, the bed of rest it changes to, the guardian sounds of all four families (the Well Warden turns),
        /// every object sound, two chords of the Reliquary while one fades into the other, and one tone.
        /// </summary>
        public static long WorstBytes()
        {
            double place = 0.0, family = 0.0;
            for (int p = 0; p < Places; p++)
            {
                double s = 0.0;
                for (PlaceClip c = PlaceClip.Pull; c < PlaceClip.ObjOpen; c++) s += Seconds(c, p);
                place = Math.Max(place, s);
            }
            for (PlaceClip c = PlaceClip.ObjOpen; c < PlaceClip.Matter; c++) family += Seconds(c, 0);
            double all = place + family * Families + Seconds(PlaceClip.Matter, 0) * Matters + Seconds(PlaceClip.RelicTone, 0) + 2.0 * ChordLength;
            return (long)(all * Rate * 4.0);
        }
    }
}
