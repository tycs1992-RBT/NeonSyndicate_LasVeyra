using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Small steady chance for the voices: the same seed gives the same row of numbers everywhere.</summary>
    public struct VoiceChance
    {
        private uint _s;

        /// <summary>Starts a row.</summary>
        public VoiceChance(int seed)
        {
            _s = (uint)seed * 2654435761u + 0x9E3779B9u;
            if (_s == 0) _s = 1;
            for (int i = 0; i < 4; i++) Next();
        }

        /// <summary>The next number, -1 to 1.</summary>
        public float Next()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return (_s & 0xFFFFFF) / 8388608f - 1f;
        }
    }

    /// <summary>
    /// How the mouth moves during one line, 200 pictures a second: pitch, voice, air, hiss and the three vowel colours.
    /// Melody: every phrase sinks a little, stressed syllables lift, a full stop falls, a comma stays up, a question rises.
    /// VoiceSynth turns it into sound. Pure numbers, no engine calls.
    /// </summary>
    public sealed class VoiceScore
    {
        /// <summary>Samples per picture.</summary>
        public const int Step = 110;
        /// <summary>Room for the longest line.</summary>
        public const int Most = 1500;
        /// <summary>Seconds per picture.</summary>
        public const float Frame = Step / (float)AudioSynth.Rate;

        /// <summary>Pictures in use.</summary>
        public int Frames;
        /// <summary>True when the line was longer than its time and stops early.</summary>
        public bool Cut;
        /// <summary>Seconds of the last sound.</summary>
        public float End;
        /// <summary>Pitch in hertz.</summary>
        public readonly float[] Pitch = new float[Most];
        /// <summary>Strength of the voice, of the air through the throat and of the hiss at the teeth.</summary>
        public readonly float[] Voice = new float[Most], Air = new float[Most], Hiss = new float[Most];
        /// <summary>Middle and width of the hiss in hertz.</summary>
        public readonly float[] HissHz = new float[Most], HissWide = new float[Most];
        /// <summary>The three vowel colours in hertz for a grown man, and how much goes through the nose.</summary>
        public readonly float[] F1 = new float[Most], F2 = new float[Most], F3 = new float[Most], Nose = new float[Most];

        private readonly float[] _tmp = new float[Most];
        private float _pitchAt, _pitchWas;

        // Vowel colours in the order of VoiceVowel, a little closer to the middle than clear speech: a murmur.
        private static readonly float[] V1 = { 680f, 480f, 325f, 480f, 345f, 500f };
        private static readonly float[] V2 = { 1190f, 1830f, 2120f, 900f, 1010f, 1420f };
        private static readonly float[] V3 = { 2480f, 2540f, 2820f, 2430f, 2300f, 2480f };

        /// <summary>Writes one line for a voice, at most limit seconds long.</summary>
        public void Write(VoiceProfile v, List<VoiceSyllable> line, bool level, float limit)
        {
            Clear();
            VoiceChance chance = new VoiceChance(v.Seed ^ line.Count * 7919);
            float speed = Mathf.Max(0.3f, v.Speed) * (level ? 0.88f : 1f), range = v.Range * (level ? 0.35f : 1f);
            speed *= VoiceRules.Hurry(VoiceRules.Natural(line) / speed, limit);
            float t = 0.012f, lift = 0f;
            _pitchAt = 0f;
            _pitchWas = 0.5f * range;
            int from = 0, to = -1;
            VoicePause ends = VoicePause.Stop;
            for (int i = 0; i < line.Count; i++)
            {
                if (t >= limit - 0.05f) { Cut = true; break; }
                VoiceSyllable s = line[i];
                if (i > to)
                {
                    // A new phrase: how long is it, and how does its sentence end?
                    from = i;
                    for (to = i; to < line.Count - 1 && line[to].After == VoicePause.None; to++) { }
                    int e = to;
                    while (e < line.Count - 1 && line[e].After <= VoicePause.Comma) e++;
                    ends = line[e].After;
                    lift = (from > 0 && line[from - 1].After == VoicePause.Comma ? -0.6f : 0.2f) + 0.4f * chance.Next();
                    if (ends == VoicePause.Exclaim) lift += 1.1f;
                }
                float hasty = ends == VoicePause.Exclaim ? 1.08f : ends == VoicePause.Trail ? 0.93f : 1f;
                float k = (1f + 0.09f * chance.Next()) / (speed * hasty);
                float loud = (0.62f + 0.38f * s.Stress) * (ends == VoicePause.Exclaim ? 1.16f : ends == VoicePause.Trail ? 0.9f : 1f) * (1f + 0.08f * chance.Next());
                bool fresh = i == from;
                t = Touch(s.First, t, k, loud, fresh);
                t = Touch(s.Second, t, k * 0.8f, loud, false);
                float long1 = VoiceRules.Vowel(s) * k, v0 = t;
                bool puff = Puffs(s.First) || Puffs(s.Second);
                HoldVowel(s, v0, long1, loud, puff, fresh && s.First == VoiceTouch.None, chance.Next() * 0.03f);
                Melody(s, v0, long1, range, lift, to > from ? (i - from) / (float)(to - from) : 0.5f, ends, chance.Next());
                t = v0 + long1;
                t = Touch(s.Last, t, k * 0.8f, loud * 0.85f, false);
                End = t;
                if (i + 1 < line.Count) t += VoiceRules.Silence(s.After) * k;
            }
            Frames = Mathf.Clamp(Mathf.CeilToInt((End + 0.05f) / Frame), 1, Most);
            Anchor(Frames * Frame, _pitchWas);
            Finish(v);
        }

        private void Clear()
        {
            Frames = 0;
            Cut = false;
            End = 0f;
            Array.Clear(Voice, 0, Most);
            Array.Clear(Air, 0, Most);
            Array.Clear(Hiss, 0, Most);
            Array.Clear(Nose, 0, Most);
            for (int i = 0; i < Most; i++) { F1[i] = V1[5]; F2[i] = V2[5]; F3[i] = V3[5]; HissHz[i] = 3000f; HissWide[i] = 2000f; Pitch[i] = 0f; }
        }

        private static int At(float t) { return Mathf.Clamp(Mathf.RoundToInt(t / Frame), 0, Most - 1); }

        // ------------------------------------------------------------------ mouth

        private static bool Puffs(VoiceTouch t) { return t == VoiceTouch.P || t == VoiceTouch.T || t == VoiceTouch.K; }

        private void Hold(float from, float to, float f1, float f2, float f3, float voice, float nose)
        {
            for (int i = At(from), e = At(to); i < e; i++) { F1[i] = f1; F2[i] = f2; F3[i] = f3; Voice[i] = voice; Nose[i] = nose; }
        }

        private void Blow(float from, float to, float strength, float hz, float wide)
        {
            int a = At(from), e = Mathf.Max(a + 1, At(to));
            for (int i = a; i < e && i < Most; i++) { Hiss[i] = strength; HissHz[i] = hz; HissWide[i] = wide; }
            // The colour of the hiss stands before and after, or smoothing would let it slide.
            for (int i = Mathf.Max(0, a - 3); i < a; i++) { HissHz[i] = hz; HissWide[i] = wide; }
            for (int i = e; i < Mathf.Min(Most, e + 3); i++) { HissHz[i] = hz; HissWide[i] = wide; }
        }

        // One consonant, soft as behind a scarf. Returns the time it ends.
        private float Touch(VoiceTouch c, float t, float k, float loud, bool fresh)
        {
            if (c == VoiceTouch.None) return t;
            float e = t + VoiceRules.Touch(c) * k;
            switch (c)
            {
                case VoiceTouch.M: Hold(t, e, 260f, 1050f, 2250f, 0.5f * loud, 1f); break;
                case VoiceTouch.N: Hold(t, e, 275f, 1520f, 2500f, 0.5f * loud, 1f); break;
                case VoiceTouch.L: Hold(t, e, 370f, 1220f, 2600f, 0.66f * loud, 0f); break;
                case VoiceTouch.R: Hold(t, e, 420f, 1240f, 1800f, 0.68f * loud, 0f); break;
                case VoiceTouch.W: Hold(t, e, 330f, 760f, 2250f, 0.62f * loud, 0f); break;
                case VoiceTouch.Y: Hold(t, e, 300f, 2020f, 2750f, 0.62f * loud, 0f); break;
                case VoiceTouch.B: Hold(t, e, 240f, 860f, 2250f, (fresh ? 0.06f : 0.2f) * loud, 0.4f); Blow(e - 0.009f, e, 0.05f, 900f, 1100f); break;
                case VoiceTouch.D: Hold(t, e, 250f, 1680f, 2560f, (fresh ? 0.06f : 0.24f) * loud, 0.4f); Blow(e - 0.009f, e, 0.055f, 3000f, 2400f); break;
                case VoiceTouch.G: Hold(t, e, 250f, 1850f, 2350f, (fresh ? 0.06f : 0.2f) * loud, 0.4f); Blow(e - 0.011f, e, 0.055f, 1800f, 1200f); break;
                case VoiceTouch.P: Hold(t, e, 320f, 880f, 2250f, 0f, 0f); Blow(e - 0.012f, e, 0.07f, 1000f, 1300f); break;
                case VoiceTouch.T: Hold(t, e, 330f, 1680f, 2560f, 0f, 0f); Blow(e - 0.013f, e, 0.085f, 3300f, 2600f); break;
                case VoiceTouch.K: Hold(t, e, 330f, 1820f, 2350f, 0f, 0f); Blow(e - 0.015f, e, 0.08f, 1900f, 1300f); break;
                case VoiceTouch.S: Hold(t, e, 340f, 1600f, 2520f, 0f, 0f); Blow(t + 0.006f, e - 0.008f, 0.085f, 5000f, 2800f); break;
                case VoiceTouch.Sh: Hold(t, e, 330f, 1780f, 2480f, 0f, 0f); Blow(t + 0.006f, e - 0.008f, 0.085f, 2700f, 1500f); break;
                case VoiceTouch.F: Hold(t, e, 340f, 1150f, 2300f, 0f, 0f); Blow(t + 0.004f, e - 0.006f, 0.035f, 3400f, 4000f); break;
                case VoiceTouch.V: Hold(t, e, 320f, 1200f, 2350f, 0.42f * loud, 0f); Blow(t, e, 0.012f, 3200f, 3600f); break;
                case VoiceTouch.Z: Hold(t, e, 320f, 1620f, 2520f, 0.36f * loud, 0f); Blow(t, e, 0.03f, 4700f, 2600f); break;
                case VoiceTouch.H:
                    Hold(t, e, 500f, 1420f, 2480f, 0.12f * loud, 0f);
                    for (int i = At(t), n = At(e); i < n; i++) Air[i] = 0.3f;
                    break;
            }
            return e;
        }

        private void HoldVowel(VoiceSyllable s, float t, float seconds, float loud, bool puff, bool bare, float drift)
        {
            int a = At(t), e = Mathf.Max(a + 1, At(t + seconds)), x = (int)s.From, y = (int)s.To;
            // Unstressed vowels hang near the lazy middle.
            float lazy = Mathf.Lerp(0.55f, 0.08f, s.Stress);
            bool closing = s.After != VoicePause.None && s.After != VoicePause.Comma;
            for (int i = a; i < e && i < Most; i++)
            {
                float u = (i - a) / (float)(e - a), slide = Mathf.SmoothStep(0f, 1f, (u - 0.2f) / 0.7f);
                F1[i] = Mathf.Lerp(Mathf.Lerp(V1[x], V1[y], slide), V1[5], lazy) * (1f + drift);
                F2[i] = Mathf.Lerp(Mathf.Lerp(V2[x], V2[y], slide), V2[5], lazy) * (1f - drift);
                F3[i] = Mathf.Lerp(Mathf.Lerp(V3[x], V3[y], slide), V3[5], lazy);
                float g = loud * (1f - 0.12f * u);
                if (closing)
                {
                    // The last vowel before a stop breathes out.
                    float o = Mathf.SmoothStep(0f, 1f, (u - 0.45f) / 0.55f);
                    g *= 1f - 0.72f * o;
                    Air[i] = 0.055f * o;
                }
                Voice[i] = g;
            }
            // A phrase that begins with a vowel begins gently.
            for (int i = a, n = Mathf.Min(e, a + 7); bare && i < n && i < Most; i++) { Voice[i] *= (i - a + 1) * 0.125f; Air[i] = 0.05f; }
            if (!puff) return;
            for (int i = a, n = Mathf.Min(e, a + 5); i < n && i < Most; i++) { Air[i] = 0.2f; Voice[i] *= (i - a) * 0.2f; }
        }

        // ------------------------------------------------------------------ melody, in half tones above the middle pitch

        private void Anchor(float t, float tones)
        {
            int a = At(_pitchAt), e = At(t);
            for (int i = a; i <= e && i < Most; i++) Pitch[i] = Mathf.Lerp(_pitchWas, tones, e > a ? (i - a) / (float)(e - a) : 1f);
            _pitchAt = t;
            _pitchWas = tones;
        }

        private void Melody(VoiceSyllable s, float t, float seconds, float range, float lift, float along, VoicePause ends, float wander)
        {
            bool asks = ends == VoicePause.Question;
            float at = lift + (asks ? 0.6f - 1.3f * along : 1.5f - 2.9f * along) + 0.45f * wander;
            float up = 3.5f * Mathf.Clamp01((s.Stress - 0.25f) / 0.75f) * (ends == VoicePause.Exclaim ? 1.3f : 1f);
            float mid = t + seconds * 0.42f, end = t + seconds;
            switch (s.After)
            {
                case VoicePause.None:
                    Anchor(t, range * (at + up * 0.35f));
                    Anchor(mid, range * (at + up));
                    Anchor(end, range * (at + up * 0.35f));
                    break;
                case VoicePause.Comma:
                    Anchor(t, range * (at + up * 0.3f));
                    Anchor(mid, range * (at + up * 0.6f));
                    Anchor(end, range * (at + up * 0.4f + 1.2f));
                    break;
                case VoicePause.Question:
                    Anchor(t, range * (at - 0.6f));
                    Anchor(mid, range * (at + 0.9f));
                    Anchor(end, range * (at + 4.6f));
                    break;
                case VoicePause.Trail:
                    Anchor(t, range * (at + up * 0.3f));
                    Anchor(end, range * (at - 0.8f));
                    break;
                default:
                    Anchor(t, range * (at + up * 0.45f));
                    Anchor(t + seconds * 0.3f, range * (at + up * 0.6f));
                    Anchor(end, range * (at - 2.4f) - 0.5f);
                    break;
            }
        }

        // ------------------------------------------------------------------ soft edges

        private void Finish(VoiceProfile v)
        {
            Smooth(F1, 4, 2); Smooth(F2, 4, 2); Smooth(F3, 4, 2);
            Smooth(Voice, 1, 2); Smooth(Nose, 1, 2); Smooth(Air, 1, 2); Smooth(Hiss, 1, 1);
            Smooth(Pitch, 5, 2);
            float a = (v.Seed & 255) * 0.0246f;
            for (int i = 0; i < Frames; i++)
            {
                // Nobody holds a tone perfectly still.
                float t = i * Frame;
                float drift = 0.16f * Mathf.Sin(t * 8.4f + a) + 0.08f * Mathf.Sin(t * 26f + a * 2f) + 0.05f * Mathf.Sin(t * 45f + a * 3f);
                Pitch[i] = v.Pitch * Mathf.Pow(2f, Mathf.Clamp(Pitch[i] + drift, -7f, 8f) / 12f);
            }
        }

        private void Smooth(float[] b, int radius, int times)
        {
            int n = Frames;
            for (int p = 0; p < times; p++)
            {
                float sum = 0f;
                for (int i = -radius; i <= radius; i++) sum += b[Mathf.Clamp(i, 0, n - 1)];
                for (int i = 0; i < n; i++)
                {
                    _tmp[i] = sum / (radius * 2 + 1);
                    sum += b[Mathf.Min(n - 1, i + radius + 1)] - b[Mathf.Max(0, i - radius)];
                }
                Array.Copy(_tmp, b, n);
            }
        }
    }
}
