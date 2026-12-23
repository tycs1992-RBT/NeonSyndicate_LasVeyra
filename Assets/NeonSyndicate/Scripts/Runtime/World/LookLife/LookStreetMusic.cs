using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Quiet music of the street, synthesized once on a worker thread: a club behind a door (only the low parts come through),
    /// a plucked street song and a slow court tune. Every loop closes on itself, so it can run for ever.
    /// </summary>
    public static class LookStreetMusic
    {
        public enum Tune { Club, Street, Court, Count }

        private static Task<float[][]> _work;
        private static AudioClip[] _clips;

        public static void ResetStatics()
        {
            _work = null;
            _clips = null;
        }

        /// <summary>The clip of a tune, or null while it is still being computed.</summary>
        public static AudioClip Clip(Tune tune)
        {
            if (_clips != null) return _clips[(int)tune];
            if (_work == null)
            {
                _work = Task.Run(() => new[] { Club(), Plucked(1.0f, 132f, StreetNotes, StreetBass, 0.9965f), Plucked(0.5f, 84f, CourtNotes, CourtBass, 0.9982f) });
                return null;
            }
            if (!_work.IsCompleted) return null;
            if (_work.IsFaulted) { Log.Warn("Street music: " + _work.Exception.InnerException); _clips = new AudioClip[(int)Tune.Count]; return null; }
            float[][] data = _work.Result;
            _clips = new AudioClip[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                _clips[i] = AudioClip.Create("Street " + (Tune)i, data[i].Length, 1, AudioSynth.Rate, false);
                _clips[i].SetData(data[i], 0);
            }
            return _clips[(int)tune];
        }

        /// <summary>Starts a tune at a place once its clip is there; returns null until then.</summary>
        public static AudioSource Play(Tune tune, Transform parent, Vector3 world, float near, float far)
        {
            AudioClip clip = Clip(tune);
            if (clip == null || parent == null) return null;
            GameObject go = new GameObject("Music " + tune);
            go.transform.SetParent(parent, false);
            go.transform.position = world;
            AudioSource s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = near;
            s.maxDistance = far;
            s.volume = 0f;
            s.Play();
            return s;
        }

        // ------------------------------------------------------------------ the notes (half tones above the root, -99 is a rest)

        private static readonly int[] StreetNotes =
        {
            12, -99, 15, 17, 19, -99, 17, 15, 12, -99, 10, 12, 15, -99, 12, -99,
            10, -99, 12, 14, 17, -99, 14, 12, 10, -99, 7, 10, 12, -99, -99, -99,
            8, -99, 12, 15, 20, -99, 19, 15, 17, -99, 15, 12, 15, -99, 12, -99,
            7, -99, 11, 14, 17, 19, 17, 14, 12, -99, 7, -99, 12, -99, -99, -99
        };
        private static readonly int[] StreetBass = { 0, 7, -2, 5, -4, 3, -5, 0 };
        private static readonly int[] CourtNotes =
        {
            12, -99, -99, 14, 17, -99, 19, -99, 21, -99, -99, 19, 17, -99, -99, -99,
            14, -99, -99, 17, 19, -99, 14, -99, 12, -99, -99, -99, 9, -99, -99, -99,
            10, -99, -99, 14, 17, -99, 22, -99, 21, -99, 17, -99, 19, -99, -99, -99,
            16, -99, -99, 12, 14, -99, 16, -99, 12, -99, -99, -99, -99, -99, -99, -99
        };
        private static readonly int[] CourtBass = { 0, 5, 2, 9, -2, 5, 0, 0 };

        private static float Hz(int half) { return 146.83f * Mathf.Pow(2f, half / 12f); }

        /// <summary>A plucked string instrument with a low string under it. Notes ring over the end into the beginning.</summary>
        private static float[] Plucked(float level, float tempo, int[] notes, int[] bass, float ring)
        {
            int rate = AudioSynth.Rate, step = Mathf.RoundToInt(rate * 60f / tempo / 2f), length = step * notes.Length;
            float[] mix = new float[length];
            uint seed = 77;
            for (int i = 0; i < notes.Length; i++)
            {
                if (notes[i] > -50) String(mix, i * step + (int)(Next(ref seed) * 260f), Hz(notes[i]), 0.42f * (0.8f + 0.3f * Next(ref seed)), ring, ref seed);
                if (i % 8 == 0) String(mix, i * step, Hz(bass[(i / 8) % bass.Length]) * 0.5f, 0.40f, ring + 0.0008f, ref seed);
                if (i % 8 == 4) String(mix, i * step, Hz(bass[(i / 8) % bass.Length] + 7) * 0.5f, 0.24f, ring, ref seed);
            }
            // The street answers: a few short echoes, also across the end of the loop.
            float[] wet = new float[length];
            int[] delays = { 1301, 2311, 3593, 5077 };
            for (int d = 0; d < delays.Length; d++)
                for (int i = 0; i < length; i++) wet[(i + delays[d]) % length] += mix[i] * (0.20f - d * 0.04f);
            for (int i = 0; i < length; i++) mix[i] += wet[i];
            return Level(mix, 0.55f + 0.1f * level);
        }

        private static void String(float[] mix, int start, float hz, float gain, float ring, ref uint seed)
        {
            int rate = AudioSynth.Rate, n = Mathf.Max(8, Mathf.RoundToInt(rate / hz)), length = Mathf.Min(mix.Length, rate * 2);
            float[] line = new float[n];
            float soft = 0f;
            for (int i = 0; i < n; i++)
            {
                soft += (Next(ref seed) * 2f - 1f - soft) * 0.55f;
                line[i] = soft;
            }
            int at = 0;
            for (int i = 0; i < length; i++)
            {
                int next = at + 1 == n ? 0 : at + 1;
                float v = line[at];
                line[at] = (line[at] * 0.52f + line[next] * 0.48f) * ring;
                at = next;
                float fade = i > length - 2000 ? (length - i) / 2000f : 1f;
                mix[(start + i) % mix.Length] += v * gain * fade;
            }
        }

        /// <summary>A club behind a heavy door: drum, bass and a soft chord with everything bright taken away.</summary>
        private static float[] Club()
        {
            int rate = AudioSynth.Rate, beat = Mathf.RoundToInt(rate * 60f / 122f), length = beat * 32;
            float[] mix = new float[length];
            int[] roots = { -7, -7, -11, -9, -7, -7, -4, -2 };
            uint seed = 9;
            for (int b = 0; b < 32; b++)
            {
                // The drum: a fast falling tone with a soft knock.
                double phase = 0;
                for (int i = 0; i < beat; i++)
                {
                    float t = i / (float)rate, env = Mathf.Exp(-t * 11f);
                    phase += (46f + 95f * Mathf.Exp(-t * 34f)) / rate;
                    mix[b * beat + i] += Mathf.Sin((float)(phase - System.Math.Floor(phase)) * 6.28318f) * env * 0.95f + (Next(ref seed) - 0.5f) * Mathf.Exp(-t * 90f) * 0.25f;
                }
                // The bass answers between the beats.
                float hz = Hz(roots[b / 4]) * 0.5f;
                for (int k = 0; k < 2; k++)
                {
                    int from = b * beat + beat / 2 + k * beat / 4, len = beat / 4 - 40;
                    float w = 0f;
                    for (int i = 0; i < len; i++)
                    {
                        w += hz * (k == 1 && b % 4 == 3 ? 2f : 1f) / rate;
                        float saw = (w - Mathf.Floor(w)) * 2f - 1f, env = Mathf.Min(1f, i / 120f) * Mathf.Min(1f, (len - i) / 300f);
                        mix[(from + i) % length] += saw * env * 0.34f;
                    }
                }
                // The chord swells against the drum.
                int[] chord = { 0, 3, 7, 10 };
                for (int c = 0; c < chord.Length; c++)
                {
                    float f = Hz(roots[b / 4] + 12 + chord[c]);
                    for (int i = 0; i < beat; i++)
                    {
                        float t = (b * beat + i) / (float)rate, swell = Mathf.Pow(i / (float)beat, 0.7f);
                        mix[b * beat + i] += Mathf.Sin(Mathf.Repeat(t * f, 1f) * 6.28318f) * swell * 0.055f;
                    }
                }
            }
            // The door: two gentle low passes, run twice round so the loop has no seam.
            float a1 = 0f, a2 = 0f;
            const float cut = 0.075f;
            for (int turn = 0; turn < 2; turn++)
                for (int i = 0; i < length; i++)
                {
                    a1 += (mix[i] - a1) * cut;
                    a2 += (a1 - a2) * (cut * 1.6f);
                    if (turn == 1) mix[i] = a2 + mix[i] * 0.035f;
                }
            return Level(mix, 0.8f);
        }

        private static float[] Level(float[] mix, float peak)
        {
            float top = 0.0001f;
            for (int i = 0; i < mix.Length; i++) top = Mathf.Max(top, Mathf.Abs(mix[i]));
            for (int i = 0; i < mix.Length; i++)
            {
                float v = mix[i] / top * 1.25f;
                mix[i] = v / (1f + Mathf.Abs(v) * 0.25f) * peak;
            }
            return mix;
        }

        private static float Next(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return (s & 0xffffff) / 16777216f;
        }

        /// <summary>For the tests: the samples of a tune without any Unity object.</summary>
        public static float[] Samples(Tune tune)
        {
            return tune == Tune.Club ? Club() : tune == Tune.Street ? Plucked(1f, 132f, StreetNotes, StreetBass, 0.9965f) : Plucked(0.5f, 84f, CourtNotes, CourtBass, 0.9982f);
        }
    }
}
