using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Arranges a written piece into notes: the calm piece (three times the sixteen bars, every time dressed differently),
    /// the alert loop, the fight loop and the short closing chord. The seed decides who plays the melody when, which harp
    /// notes sound and small changes, so the same place does not sound the same twice. Plain maths, no engine calls.
    /// </summary>
    public static class LookMusicPiece
    {
        /// <summary>Seconds the last chord rings on after the third time through.</summary>
        public const float TailSeconds = 7f;
        /// <summary>Seconds of the closing chord.</summary>
        public const float EndSeconds = 7f;

        // Who has the melody in each of the six halves: 0 nobody, 1 crystal harp, 2 glass voice, 3 both.
        private static readonly int[][] Plans =
        {
            new[] { 1, 0, 2, 3, 0, 1 },
            new[] { 0, 1, 1, 2, 2, 0 },
            new[] { 2, 1, 0, 3, 1, 0 },
            new[] { 1, 2, 0, 1, 3, 0 }
        };

        // How much of each instrument the six halves carry.
        private static readonly float[] PadArc = { 0.9f, 1f, 0.9f, 0.85f, 1f, 0.9f };
        private static readonly float[] ChoirArc = { 0.25f, 0.6f, 0.45f, 1f, 0.8f, 0.5f };
        private static readonly float[] StringArc = { 0.35f, 0.8f, 0.75f, 1f, 0.5f, 0.6f };
        private static readonly float[] HarpArc = { 0.45f, 0.85f, 0.65f, 1f, 0.4f, 0.55f };
        private static readonly float[] PulseArc = { 0f, 0.65f, 1f, 1f, 0.6f, 0.35f };

        private static readonly int[][] HarpShapes =
        {
            new[] { 0, 1, 2, 3, 2, 1, 2, 3 }, new[] { 0, 2, 1, 3, 2, 3, 1, 2 }, new[] { 3, 2, 1, 0, 1, 2, 3, 2 }, new[] { 0, 1, 3, 2, 0, 2, 3, 1 }
        };

        /// <summary>Samples of one beat.</summary>
        public static int BeatSamples(FootScore s) { return Mathf.RoundToInt(AudioSynth.Rate * 60f / s.Bpm); }

        /// <summary>Samples of the sixteen bars (alert and fight loops are exactly this long).</summary>
        public static int LoopSamples(FootScore s) { return BeatSamples(s) * s.LoopBeats; }

        /// <summary>Samples of the calm piece with its last ring.</summary>
        public static int CalmSamples(FootScore s) { return LoopSamples(s) * FootScore.Cycles + (int)(TailSeconds * AudioSynth.Rate); }

        /// <summary>Samples of the closing chord.</summary>
        public static int EndSamples { get { return (int)(EndSeconds * AudioSynth.Rate); } }

        /// <summary>True when somebody plays the melody in this half (0 to 5) for this seed.</summary>
        public static int MelodyIn(int seed, int half) { return Plans[((seed % Plans.Length) + Plans.Length) % Plans.Length][half]; }

        private static float Rnd(int seed, int a, int b) { return MathUtil.Hash01(seed * 131 + a, b * 977 + 13); }

        private static int Sec(float s) { return (int)(s * AudioSynth.Rate); }

        private static void Hold(List<FootNote> to, FootVoice v, float note, int start, int length, float amp, float attack, float release, float send, int seed)
        {
            if (amp <= 0.0005f) return;
            float hz = LookMusicRules.Hz(note);
            int rel = Sec(release);
            to.Add(new FootNote
            {
                Voice = v == FootVoice.ChoirLow ? LookMusicVoices.Choir(hz) : v, Hz = hz, Amp = amp, Start = start, Length = length + rel,
                Attack = Mathf.Min(Sec(attack), Mathf.Max(1, length)), Release = rel, Send = send, Seed = (uint)seed
            });
        }

        private static void Strike(List<FootNote> to, FootVoice v, float note, int start, float amp, float ring, float seconds, float send, int seed)
        {
            if (amp <= 0.0005f) return;
            to.Add(new FootNote { Voice = v, Hz = LookMusicRules.Hz(note), Amp = amp, Start = start, Length = Sec(seconds), Ring = ring, Send = send, Seed = (uint)seed });
        }

        private static void Pluck(List<FootNote> to, float note, int start, float amp, float send, int seed)
        {
            // High strings ring shorter than low ones.
            float ring = 1.05f * Mathf.Pow(2f, (72f - note) / 30f);
            Strike(to, FootVoice.Pluck, note, start, amp, ring, Mathf.Min(3.4f, ring * 3.2f), send, seed);
        }

        // ------------------------------------------------------------------ calm

        /// <summary>All notes of the calm piece in order of their start.</summary>
        public static List<FootNote> Calm(FootScore s, int seed)
        {
            List<FootNote> n = new List<FootNote>(2600);
            int beat = BeatSamples(s), bar = beat * s.Beats;
            int[][] voices = LookMusicRules.Voices(s, 48, 63);
            for (int c = 0; c < FootScore.Cycles; c++)
                for (int b = 0; b < FootScore.Bars; b++)
                {
                    int half = c * 2 + (b >= FootScore.Bars / 2 ? 1 : 0);
                    int at = (c * FootScore.Bars + b) * bar;
                    int id = seed * 7 + c * FootScore.Bars + b;
                    // The first bars arrive slowly, the last ones thin out.
                    float arrive = c == 0 ? Mathf.Clamp01(0.45f + b * 0.12f) : 1f;
                    float leave = c == FootScore.Cycles - 1 ? Mathf.Clamp01((FootScore.Bars - b) / 5f + 0.35f) : 1f;
                    float swell = arrive * leave;
                    bool held = b % 2 == 1 && s.Chords[b].Text == s.Chords[b - 1].Text;
                    if (!held)
                    {
                        int bars = b % 2 == 0 && s.Chords[(b + 1) % FootScore.Bars].Text == s.Chords[b].Text ? 2 : 1;
                        Chord(n, s, voices[b], at, bars * bar, swell, half, id);
                        LowStrings(n, s, voices[b], b, at, bars * bar, swell * StringArc[half], id);
                    }
                    Harp(n, s, voices[b], half, at, beat, swell, id, seed);
                    Pulse(n, s, b, at, beat, PulseArc[half] * swell, id);
                    if (s.Bell > 0f && b % 8 == 0 && half != 0)
                        Strike(n, FootVoice.Bell, s.Key % 12 + 60 + (s.Mood == FootMood.Frostline ? 12 : 0), at, 0.05f * s.Bell * swell, 2.6f, 6f, 1f, id);
                }
            for (int half = 0; half < FootScore.Cycles * 2; half++) Melody(n, s, half, MelodyIn(seed, half), beat, seed);
            Ending(n, s, voices[0], FootScore.Cycles * FootScore.Bars * bar, seed);
            n.Sort((x, y) => x.Start != y.Start ? x.Start.CompareTo(y.Start) : x.Hz.CompareTo(y.Hz));
            return n;
        }

        private static void Chord(List<FootNote> n, FootScore s, int[] v, int at, int length, float swell, int half, int id)
        {
            for (int k = 0; k < v.Length; k++)
            {
                // The voices come in one after the other, the lowest first.
                int late = Sec(0.06f * k);
                float level = 1f - 0.12f * k;
                Hold(n, FootVoice.Pad, v[k], at + late, length - late, 0.085f * s.Pad * PadArc[half] * swell * level, 1.5f, 2.2f, 0.75f, id * 5 + k);
                if (k < 3) Hold(n, FootVoice.ChoirLow, v[k] + (k == 0 ? 0 : (k == 2 ? 12 : 0)), at + late, length - late, 0.075f * s.Choir * ChoirArc[half] * swell * level, 1.9f, 2.4f, 1.1f, id * 5 + k + 90);
            }
        }

        private static void LowStrings(List<FootNote> n, FootScore s, int[] v, int b, int at, int length, float level, int id)
        {
            int bass = LookMusicRules.Bass(s.Chords[b], s.Key);
            Hold(n, FootVoice.Strings, bass, at, length, 0.16f * s.Strings * level, 0.7f, 1.1f, 0.35f, id + 400);
            Hold(n, FootVoice.Strings, bass + 12, at, length, 0.07f * s.Strings * level, 0.9f, 1.1f, 0.5f, id + 500);
            // A tenor line: the inner voice of the chord, late and quiet.
            if (level > 0.6f) Hold(n, FootVoice.Strings, v[1], at + length / 4, length - length / 4, 0.045f * s.Strings * level, 1.2f, 1.2f, 0.8f, id + 600);
        }

        private static void Harp(List<FootNote> n, FootScore s, int[] v, int half, int at, int beat, float swell, int id, int seed)
        {
            int[] shape = HarpShapes[(int)(Rnd(seed, id, 3) * 3.999f)];
            int steps = s.Beats * 2;
            bool melody = MelodyIn(seed, half) == 1 || MelodyIn(seed, half) == 3;
            for (int i = 0; i < steps; i++)
            {
                float chance = s.HarpFlow * (0.45f + 0.75f * HarpArc[half]) * (i % 2 == 0 ? 1.15f : 0.85f);
                if (Rnd(seed, id * 17 + i, 5) > chance) continue;
                int tone = v[shape[i % shape.Length] % v.Length] + (Rnd(seed, id * 17 + i, 7) < 0.2f ? 24 : 12);
                float amp = 0.062f * s.Harp * HarpArc[half] * swell * (0.55f + 0.45f * Rnd(seed, id * 17 + i, 9)) * (i == 0 ? 1.15f : 1f) * (melody ? 0.6f : 1f);
                int late = Sec(0.018f * Rnd(seed, id * 17 + i, 11));
                Pluck(n, tone, at + i * beat / 2 + late, amp, 0.7f, id + i);
            }
        }

        private static void Pulse(List<FootNote> n, FootScore s, int b, int at, int beat, float level, int id)
        {
            float a = s.Pulse * level;
            if (a <= 0.01f) return;
            int bass = LookMusicRules.Bass(s.Chords[b], s.Key);
            if (s.Mood == FootMood.StripNight)
            {
                // A slow walk in eighths under the chords.
                int[] walk = { 0, -1, 0, 0, -1, 7, 0, -1 };
                for (int i = 0; i < 8; i++)
                    if (walk[i] >= 0) Hold(n, FootVoice.Strings, bass + 12 + walk[i], at + i * beat / 2, beat / 4, 0.12f * a * (i == 0 ? 1.2f : 0.85f), 0.012f, 0.16f, 0.15f, id + i);
                Strike(n, FootVoice.Drum, 33f, at, 0.17f * a, 0.12f, 0.5f, 0.1f, id);
                Strike(n, FootVoice.Drum, 33f, at + beat * 5 / 2, 0.11f * a, 0.12f, 0.5f, 0.1f, id + 1);
                Strike(n, FootVoice.Tick, 60f, at + beat, 0.05f * a, 0.03f, 0.15f, 0.6f, id + 2);
                Strike(n, FootVoice.Tick, 60f, at + 3 * beat, 0.06f * a, 0.035f, 0.18f, 0.6f, id + 3);
                return;
            }
            // A slow heart: two soft beats at the start of the bar.
            Strike(n, FootVoice.Drum, 31f, at, 0.2f * a, 0.14f, 0.6f, 0.2f, id);
            Strike(n, FootVoice.Drum, 30f, at + beat / 2, 0.12f * a, 0.12f, 0.5f, 0.2f, id + 1);
            if (s.Mood == FootMood.CityNight) Hold(n, FootVoice.Strings, bass + 12, at + 2 * beat, beat / 3, 0.07f * a, 0.03f, 0.3f, 0.3f, id + 2);
        }

        private static void Melody(List<FootNote> n, FootScore s, int half, int who, int beat, int seed)
        {
            if (who == 0) return;
            ScoreNote[] m = half % 2 == 0 ? s.MelodyA : s.MelodyB;
            int at0 = half * FootScore.Bars / 2 * s.Beats * beat;
            for (int i = 0; i < m.Length; i++)
            {
                int id = seed * 41 + half * 64 + i;
                // Now and then a short note stays away; the first note of a line never does.
                if (i > 0 && m[i].Length <= 1f && Rnd(seed, id, 21) < 0.13f) continue;
                int at = at0 + (int)(m[i].Beat * beat) + Sec(0.022f * Rnd(seed, id, 23));
                float shape = 0.82f + 0.18f * Mathf.Sin(m[i].Beat / (s.Beats * 8f) * Mathf.PI);
                float loud = shape * (0.9f + 0.1f * Rnd(seed, id, 25));
                int note = s.Key + 24 + s.MelodyShift + m[i].Pitch;
                if (who == 1 || who == 3)
                {
                    float amp = 0.15f * (0.55f + 0.45f * s.Harp) * loud * (who == 3 ? 0.6f : 1f);
                    Pluck(n, note, at, amp, 0.8f, id);
                    // Long notes answer themselves an octave below.
                    if (m[i].Length >= 2f && Rnd(seed, id, 27) < 0.45f) Pluck(n, note - 12, at + beat, amp * 0.42f, 0.9f, id + 1);
                }
                if (who == 2 || who == 3)
                {
                    int length = (int)(m[i].Length * beat * 0.96f);
                    Hold(n, FootVoice.Lead, note - 12, at, length, 0.105f * s.Lead * loud, 0.13f, 0.32f, 0.85f, id + 2);
                }
            }
        }

        private static void Ending(List<FootNote> n, FootScore s, int[] v, int at, int seed)
        {
            int length = Sec(1.4f);
            for (int k = 0; k < v.Length; k++)
            {
                Hold(n, FootVoice.Pad, v[k], at, length, 0.07f * s.Pad, 0.8f, 4.6f, 0.8f, seed + k);
                Pluck(n, v[k] + 12, at + Sec(0.11f * k), 0.06f * s.Harp, 0.9f, seed + 10 + k);
            }
            Hold(n, FootVoice.Strings, LookMusicRules.Bass(s.Chords[0], s.Key), at, length, 0.12f * s.Strings, 0.6f, 4.2f, 0.4f, seed + 30);
        }

        // ------------------------------------------------------------------ alert and fight

        /// <summary>The alert loop: a low pulse, a quiet heart, trembling high strings. Fits under the calm piece.</summary>
        public static List<FootNote> Alert(FootScore s, int seed)
        {
            List<FootNote> n = new List<FootNote>(1400);
            int beat = BeatSamples(s), bar = beat * s.Beats;
            int[][] voices = LookMusicRules.Voices(s, 48, 63);
            for (int b = 0; b < FootScore.Bars; b++)
            {
                int at = b * bar, id = seed + b * 97;
                int bass = LookMusicRules.Bass(s.Chords[b], s.Key);
                for (int i = 0; i < s.Beats * 2; i++)
                    Hold(n, FootVoice.Strings, bass + 12, at + i * beat / 2, beat / 5, 0.115f * (i == 0 ? 1.25f : (i % 2 == 0 ? 0.9f : 0.65f)), 0.012f, 0.13f, 0.2f, id + i);
                Strike(n, FootVoice.Drum, 31f, at, 0.26f, 0.13f, 0.6f, 0.2f, id);
                Strike(n, FootVoice.Drum, 30f, at + beat / 2, 0.15f, 0.11f, 0.5f, 0.2f, id + 1);
                if (s.Beats >= 4) Strike(n, FootVoice.Drum, 31f, at + 5 * beat / 2, 0.13f, 0.1f, 0.5f, 0.2f, id + 2);
                for (int i = 0; i < s.Beats; i++) Strike(n, FootVoice.Tick, 60f, at + i * beat + beat / 2, 0.035f, 0.02f, 0.1f, 0.5f, id + 3 + i);
                // Trembling strings that swell over two bars.
                for (int i = 0; i < s.Beats * 4; i++)
                {
                    float grow = ((b % 2) * s.Beats * 4 + i + 1) / (s.Beats * 8f);
                    float a = 0.012f + 0.028f * grow * grow;
                    Hold(n, FootVoice.Bow, voices[b][2] + 12, at + i * beat / 4, beat / 8, a, 0.02f, 0.07f, 0.8f, id + 20 + i);
                    Hold(n, FootVoice.Bow, voices[b][3] + 12, at + i * beat / 4 + beat / 8, beat / 8, a * 0.8f, 0.02f, 0.07f, 0.8f, id + 60 + i);
                }
            }
            return n;
        }

        private static readonly string[] BigDrum = { "x.....x.x.....o.", "x..o..x...x.o...", "x.....x.x..o..o.", "x..x..x.x.x.xoxo" };
        private static readonly string[] BigDrum3 = { "x.....x...o.", "x..o..x.x...", "x.....x..o..", "x..x..x.xoxo" };
        private static readonly int[] Drive = { 0, 0, 7, 0, 12, 0, 7, 12 };

        /// <summary>The fight loop: drums, driving low strings, swells and the second melody in octaves, on the same chords.</summary>
        public static List<FootNote> Fight(FootScore s, int seed)
        {
            List<FootNote> n = new List<FootNote>(1800);
            int beat = BeatSamples(s), bar = beat * s.Beats, steps = s.Beats * 4;
            int[][] voices = LookMusicRules.Voices(s, 48, 63);
            for (int b = 0; b < FootScore.Bars; b++)
            {
                int at = b * bar, id = seed + b * 131;
                int bass = LookMusicRules.Bass(s.Chords[b], s.Key);
                string drums = (s.Beats == 3 ? BigDrum3 : BigDrum)[b % 4];
                bool minor = s.Chords[b].Has(s.Chords[b].Root + 3);
                for (int i = 0; i < steps; i++)
                {
                    int t = at + i * beat / 4;
                    char d = drums[i % drums.Length];
                    if (d == 'x') Strike(n, FootVoice.Drum, i == 0 ? 31.5f : 33.5f, t, i == 0 ? 0.5f : 0.38f, 0.16f, 0.7f, 0.25f, id + i);
                    if (d == 'o') Strike(n, FootVoice.Drum, 42f, t, 0.24f, 0.11f, 0.5f, 0.3f, id + i);
                    if (i % 4 == 2) Strike(n, FootVoice.Tick, 60f, t, 0.13f, 0.028f, 0.14f, 0.4f, id + i);
                    else if (i % 2 == 1) Strike(n, FootVoice.Tick, 60f, t, 0.045f, 0.014f, 0.08f, 0.3f, id + i);
                    // The drive: roots, fifths and octaves in sixteenths, a third at the turn of every second bar.
                    int step = Drive[i % 8];
                    if (b % 2 == 1 && i >= steps - 2) step = minor ? 3 : 4;
                    if (step == 7 && !s.Chords[b].Has(s.Chords[b].Bass + 7)) step = 0;
                    if (step != 0 && step != 12 && step != 7 && !s.Chords[b].Has(s.Chords[b].Bass + step)) step = 12;
                    float accent = i % 4 == 0 ? 1f : (i % 2 == 0 ? 0.72f : 0.55f);
                    Hold(n, FootVoice.Bow, bass + 12 + step, t, beat / 10, 0.15f * accent, 0.008f, 0.085f, 0.18f, id + 40 + i);
                    Hold(n, FootVoice.Bow, bass + 24 + step, t, beat / 10, 0.05f * accent, 0.008f, 0.07f, 0.3f, id + 80 + i);
                }
                Hold(n, FootVoice.Strings, bass, at, bar, 0.14f, 0.05f, 0.3f, 0.2f, id + 120);
                // A dark swell that leans into the next bar.
                if (b % 2 == 1)
                    for (int k = 0; k < 3; k++) Hold(n, FootVoice.Bow, voices[b][k], at, bar - beat / 4, 0.062f, bar * 0.8f / AudioSynth.Rate, 0.16f, 0.6f, id + 124 + k);
            }
            // The second melody, played hard, over the second half.
            int half = FootScore.Bars / 2 * bar;
            foreach (ScoreNote m in s.MelodyB)
            {
                int t = half + (int)(m.Beat * beat), length = (int)(m.Length * beat * 0.8f);
                Hold(n, FootVoice.Bow, s.Key + 12 + s.MelodyShift + m.Pitch, t, length, 0.085f, 0.03f, 0.2f, 0.6f, seed + 900 + (int)(m.Beat * 4f));
                Hold(n, FootVoice.Bow, s.Key + 24 + s.MelodyShift + m.Pitch, t, length, 0.04f, 0.04f, 0.2f, 0.7f, seed + 960 + (int)(m.Beat * 4f));
            }
            return n;
        }

        /// <summary>The closing chord when the last enemy is down: one low beat, the home chord opening upwards, a bell.</summary>
        public static List<FootNote> End(FootScore s, int seed)
        {
            List<FootNote> n = new List<FootNote>(32);
            int[] v = LookMusicRules.Voice(s.Chords[0], s.Key, null, 50, 62);
            Strike(n, FootVoice.Drum, 31f, 0, 0.42f, 0.24f, 1f, 0.5f, seed);
            int bass = LookMusicRules.Bass(s.Chords[0], s.Key), length = Sec(1.1f);
            Hold(n, FootVoice.Strings, bass, 0, length, 0.17f, 0.05f, 4.4f, 0.4f, seed + 1);
            Hold(n, FootVoice.Strings, bass + 12, 0, length, 0.1f, 0.08f, 4.2f, 0.5f, seed + 2);
            for (int k = 0; k < v.Length; k++)
            {
                Hold(n, FootVoice.Pad, v[k], Sec(0.03f * k), length, 0.075f, 0.25f, 4.4f, 0.8f, seed + 3 + k);
                Pluck(n, v[k] + 12, Sec(0.05f + 0.085f * k), 0.105f, 0.9f, seed + 10 + k);
            }
            Pluck(n, v[0] + 24, Sec(0.05f + 0.085f * v.Length), 0.1f, 0.9f, seed + 20);
            Strike(n, FootVoice.Bell, s.Key % 12 + 60, 0, 0.055f, 2f, 5f, 1f, seed + 21);
            return n;
        }
    }

    /// <summary>The four recordings of a piece.</summary>
    public enum FootPart { Calm, Alert, Fight, End }

    /// <summary>
    /// Makes one part of a piece slice by slice, so no long work list is ever needed: ask for the next slice until Done
    /// reaches Total. Loops first run a few unheard seconds of their own end, so the hall already rings when they start and
    /// the seam cannot be heard. Used on a worker thread; one slice at a time.
    /// </summary>
    public sealed class FootRender
    {
        /// <summary>Samples of one slice (about one and a half seconds).</summary>
        public const int Slice = 32768;

        public readonly FootPart Part;
        public readonly FootScore Score;
        /// <summary>Samples of the whole part.</summary>
        public readonly int Total;
        /// <summary>Samples made so far.</summary>
        public int Done { get; private set; }
        public bool Finished { get { return Done >= Total; } }

        private readonly bool _loop;
        private readonly float _gain;
        private readonly List<FootNote> _notes;
        private readonly FootHall _hall;
        private readonly float[] _dry = new float[Slice];
        private readonly float[] _send = new float[Slice];
        private int _at;

        public FootRender(FootMood mood, FootPart part, int seed)
        {
            Part = part;
            Score = LookMusicBook.Of(mood);
            _loop = part == FootPart.Alert || part == FootPart.Fight;
            _hall = new FootHall(part == FootPart.Fight ? Mathf.Min(1.8f, Score.Hall) : Score.Hall);
            switch (part)
            {
                case FootPart.Calm: _notes = LookMusicPiece.Calm(Score, seed); Total = LookMusicPiece.CalmSamples(Score); _gain = Score.CalmGain; break;
                case FootPart.Alert: _notes = LookMusicPiece.Alert(Score, seed); Total = LookMusicPiece.LoopSamples(Score); _gain = Score.AlertGain; break;
                case FootPart.Fight: _notes = LookMusicPiece.Fight(Score, seed); Total = LookMusicPiece.LoopSamples(Score); _gain = Score.FightGain; break;
                default: _notes = LookMusicPiece.End(Score, seed); Total = LookMusicPiece.EndSamples; _gain = Score.EndGain; break;
            }
            if (_loop) _at = -4 * Slice;
            else _notes.Sort((x, y) => x.Start.CompareTo(y.Start));
        }

        /// <summary>
        /// Fills the slice with the next samples. Past the end a loop goes on with its own beginning (which is what a clip
        /// that wraps around needs) and the other parts are silent.
        /// </summary>
        public void Next(float[] slice)
        {
            while (_at < 0) Make(_dry);
            Make(slice);
            if (!_loop) Fade(slice);
            Done += Slice;
        }

        private void Make(float[] to)
        {
            System.Array.Clear(_dry, 0, Slice);
            System.Array.Clear(_send, 0, Slice);
            int from = _at, end = _at + Slice;
            for (int i = 0; i < _notes.Count; i++)
            {
                FootNote n = _notes[i];
                if (!_loop)
                {
                    if (n.Start >= end) break;
                    Put(ref n, n.Start, from, end);
                    continue;
                }
                // The same note one loop earlier and one loop later, for whatever hangs over the edges.
                for (int k = -1; k <= 1; k++) Put(ref n, n.Start + k * Total, from, end);
            }
            _hall.Smear(_send, Slice);
            _hall.Run(_dry, _send, to, Slice, _gain);
            _at = end;
        }

        private void Put(ref FootNote n, int start, int from, int end)
        {
            if (start >= end || start + n.Length <= from) return;
            int into = from - start;
            LookMusicVoices.Add(ref n, into, _dry, _send, 0, Slice);
        }

        // The first and last moments of a part that does not loop go to true silence.
        private void Fade(float[] slice)
        {
            int start = Done, fade = AudioSynth.Rate / 2;
            for (int i = 0; i < Slice; i++)
            {
                int left = Total - 1 - (start + i);
                if (left < 0) slice[i] = 0f;
                else if (left < fade) slice[i] *= left / (float)fade;
            }
        }
    }
}
