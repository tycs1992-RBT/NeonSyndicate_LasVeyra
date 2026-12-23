using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Murmurs a line: a throat that opens and closes (with tiny irregularities and breath), a mouth of five resonances whose
    /// first three glide from vowel to vowel, and soft consonants. The same voice and line always give the same samples.
    /// One instance owns its buffers and is used by one thread at a time. Pure numbers, no engine calls.
    /// </summary>
    public sealed class VoiceSynth
    {
        /// <summary>Samples per second.</summary>
        public const int Rate = AudioSynth.Rate;
        /// <summary>Room for the longest line with its echo.</summary>
        public const int Most = (int)((VoiceRules.LongSpeech + VoiceRules.FadeSeconds + 0.1f) * Rate);

        /// <summary>The finished sound; only the first Count samples count.</summary>
        public readonly float[] Samples = new float[Most];
        /// <summary>Length of the finished sound in samples.</summary>
        public int Count { get; private set; }
        /// <summary>Set to true from another thread to give up the line in work (Render then returns 0).</summary>
        public volatile bool Stop;

        private readonly List<VoiceSyllable> _line = new List<VoiceSyllable>(96);
        private readonly VoiceScore _score = new VoiceScore();
        private float[] _twin;

        /// <summary>Seconds of the finished sound.</summary>
        public float Seconds { get { return Count / (float)Rate; } }

        /// <summary>
        /// Makes the sound of a line that is shown for so many seconds. Returns the number of samples: 0 when there is nothing
        /// to say or no time to say it.
        /// </summary>
        public int Render(VoiceProfile v, string line, float shownSeconds)
        {
            Count = 0;
            float limit = VoiceRules.Limit(shownSeconds);
            if (limit <= 0f) return 0;
            VoiceRules.Read(line, _line);
            if (_line.Count == 0) return 0;
            float head = VoiceEffects.Head(v.Way), tail = Mathf.Min(VoiceEffects.Tail(v.Way), limit * 0.35f);
            float speech = limit - head - tail;
            bool level = VoiceRules.Level(line);
            if (v.Way == VoiceWay.Eerie) { v.Speed *= 0.93f; v.Range *= 0.85f; }
            _score.Write(v, _line, level, speech);
            int start = (int)(head * Rate), room = Mathf.Min(Most, (int)(limit * Rate));
            Array.Clear(Samples, 0, Most);
            int spoken = Mathf.Min(room - start, _score.Frames * VoiceScore.Step);
            Speak(v, Samples, start, spoken);
            int end = start + spoken;
            if (v.Way == VoiceWay.Eerie)
            {
                // The second voice: deeper, bigger, mostly breath.
                if (_twin == null) _twin = new float[Most];
                Array.Clear(_twin, 0, Most);
                VoiceProfile w = v;
                w.Pitch *= v.Pitch > 140f ? 0.5f : 0.667f;
                w.Throat *= 0.87f;
                w.Breath = Mathf.Min(1f, v.Breath + 0.35f);
                w.Seed ^= 0x5bd1e995;
                Repitch(w.Pitch / v.Pitch);
                Speak(w, _twin, start, spoken);
                VoiceEffects.Twin(Samples, _twin, room);
            }
            if (Stop) return 0;
            VoiceEffects.Tone(Samples, end, v.Bright);
            float fade = _score.Cut ? Mathf.Min(VoiceRules.LongSpeech, head + speech - 0.75f) : VoiceRules.LongSpeech;
            VoiceEffects.FadeOut(Samples, end, (int)(fade * Rate), start + (int)(speech * Rate));
            VoiceEffects.Level(Samples, end, 0.105f);
            Count = VoiceEffects.Send(v.Way, Samples, start, end, room, v.Seed);
            VoiceEffects.Finish(Samples, Count, v.Gain * (Shouts() ? 1.12f : 1f));
            return Count;
        }

        /// <summary>A copy of the finished sound (tests and files).</summary>
        public float[] Copy()
        {
            float[] b = new float[Count];
            Array.Copy(Samples, b, Count);
            return b;
        }

        private bool Shouts()
        {
            int n = 0, all = 0;
            for (int i = 0; i < _line.Count; i++)
            {
                if (_line[i].After >= VoicePause.Trail) all++;
                if (_line[i].After == VoicePause.Exclaim) n++;
            }
            return n * 2 > all;
        }

        private void Repitch(float factor)
        {
            for (int i = 0; i < _score.Frames; i++) _score.Pitch[i] *= factor;
        }

        // ------------------------------------------------------------------ throat and mouth

        /// <summary>One resonance of the mouth: a ringing filter whose tuning slides during a picture.</summary>
        private struct Ring
        {
            public float A, B, C, Da, Db, Dc, Y1, Y2;

            public void Aim(float hz, float wide, bool now)
            {
                float r = Mathf.Exp(-Mathf.PI * wide / Rate);
                float c = -r * r, b = 2f * r * Mathf.Cos(2f * Mathf.PI * Mathf.Min(hz, Rate * 0.47f) / Rate), a = 1f - b - c;
                if (now) { A = a; B = b; C = c; Da = Db = Dc = 0f; return; }
                Da = (a - A) / VoiceScore.Step;
                Db = (b - B) / VoiceScore.Step;
                Dc = (c - C) / VoiceScore.Step;
            }

            public float Run(float x)
            {
                A += Da; B += Db; C += Dc;
                float y = A * x + B * Y1 + C * Y2;
                Y2 = Y1;
                Y1 = y;
                return y;
            }
        }

        private void Speak(VoiceProfile v, float[] b, int start, int count)
        {
            VoiceScore k = _score;
            VoiceChance chance = new VoiceChance(v.Seed * 31 + _line.Count);
            Ring r1 = new Ring(), r2 = new Ring(), r3 = new Ring(), r4 = new Ring(), r5 = new Ring();
            VoiceBiquad hiss = new VoiceBiquad();
            float throat = Mathf.Clamp(v.Throat, 0.75f, 1.45f);
            float open = Mathf.Clamp(0.56f + 0.2f * v.Breath - 0.08f * v.Rough, 0.45f, 0.78f);
            // How softly the throat closes: this makes a voice dark or bright.
            float soft = 1f - Mathf.Exp(-2f * Mathf.PI * (1800f + 4200f * v.Bright) * Mathf.Lerp(1f, 1.35f, (v.Pitch - 90f) / 170f) / Rate);
            float jitter = 0.0035f + 0.012f * v.Rough, shimmer = 0.02f + 0.1f * v.Rough, growl = 0.24f * v.Rough;
            float phase = 0.9f, wobble = 1f, strength = 1f, dark = 0f, hp = 0f, hpIn = 0f, noiseLow = 0f;
            float air0 = 0.007f + 0.036f * v.Breath;
            bool odd = false;
            float pitch = k.Pitch[0], voice = 0f, air = 0f, blow = 0f;
            int n = 0;
            for (int f = 0; f < k.Frames && n < count && !Stop; f++)
            {
                float f1 = k.F1[f] * throat, f2 = k.F2[f] * throat, f3 = k.F3[f] * throat, nose = k.Nose[f];
                // The lowest colour never drops below the tone itself, or a high voice would boom.
                f1 = Mathf.Max(f1, k.Pitch[f] * 1.08f);
                bool now = f == 0;
                r1.Aim(f1, 68f + 0.03f * f1 + 60f * v.Breath + 60f * nose, now);
                r2.Aim(f2, 80f + 0.022f * f2 + 50f * v.Breath + 220f * nose, now);
                r3.Aim(f3, 120f + 0.022f * f3 + 70f * v.Breath + 200f * nose, now);
                r4.Aim(3450f * throat, 270f + 200f * nose, now);
                r5.Aim(4400f * throat, 420f, now);
                if (k.Hiss[f] > 0.0004f) hiss.Band(k.HissHz[f], k.HissWide[f], Rate);
                float dPitch = (k.Pitch[f] - pitch) / VoiceScore.Step, dVoice = (k.Voice[f] - voice) / VoiceScore.Step;
                float dAir = (k.Air[f] - air) / VoiceScore.Step, dBlow = (k.Hiss[f] - blow) / VoiceScore.Step;
                for (int s = 0; s < VoiceScore.Step && n < count; s++, n++)
                {
                    pitch += dPitch; voice += dVoice; air += dAir; blow += dBlow;
                    float step = pitch * wobble / Rate;
                    phase += step;
                    if (phase >= 1f)
                    {
                        phase -= 1f;
                        odd = !odd;
                        wobble = 1f + jitter * chance.Next() + (odd ? 0.05f : -0.05f) * growl;
                        strength = 1f + shimmer * chance.Next() - (odd ? growl : 0f);
                    }
                    float x = phase / open, g = x < 1f ? x * (2f - 3f * x) : 0f;
                    // The sudden close, rounded so that it does not ring at wrong pitches.
                    float u = (phase - open) / step;
                    if (u >= 0f && u < 1f) g -= 0.5f * (1f - u) * (1f - u);
                    else if (u < 0f && u > -1f) g += 0.5f * (1f + u) * (1f + u);
                    dark += soft * (g * strength - dark);
                    float white = chance.Next();
                    noiseLow += 0.25f * (white - noiseLow);
                    float breath = (white - noiseLow) * (air0 * voice + 0.16f * air) * (x < 1f ? 1f : 0.45f);
                    float y = r5.Run(r4.Run(r3.Run(r2.Run(r1.Run(dark * voice + breath)))));
                    if (blow > 0.0002f) y += hiss.Run(white) * blow;
                    // No standing pressure, only sound.
                    float o = y - hpIn + 0.982f * hp;
                    hpIn = y;
                    hp = o;
                    b[start + n] = o;
                }
            }
        }
    }
}
