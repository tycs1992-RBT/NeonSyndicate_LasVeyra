using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the outer lands, made from oscillators and noise like every sound in the game: crystal notes, a wrong
    /// note, a closing chord, a ring of light, the waystone, digging, a chest, and a crackling fire. Clips are made once and
    /// one-shots share a small pool of 3D sources.
    /// </summary>
    public static class OutlandSounds
    {
        /// <summary>Every sound of the outer lands.</summary>
        public enum Clip { Note, Wrong, Chord, Pass, Go, Fail, Charge, Dig, Open, Song, Fire, Count }

        private static float[][] _data;
        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        public static bool Ready { get { return _clips != null && _pool != null && _pool[0] != null; } }

        /// <summary>Forgets the clips and the sources.</summary>
        public static void ResetStatics()
        {
            _data = null;
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>Works the sounds out (engine-free, on a worker thread).</summary>
        public static void Compose()
        {
            float[][] data = new float[(int)Clip.Count][];
            for (int i = 0; i < data.Length; i++) if (!RecordedSounds.Has("Outland " + (Clip)i)) data[i] = Make((Clip)i);
            _data = data;
        }

        /// <summary>Makes the clips and the sources under parent, once the sounds are worked out.</summary>
        public static void Init(Transform parent)
        {
            if (Ready || _data == null) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                Clip id = (Clip)i;
                float[] made = _data[i];
                clips[i] = RecordedSounds.ClipOrMade("Outland " + id, () => made ?? Make(id));
            }
            AudioSource[] pool = new AudioSource[7];
            for (int i = 0; i < pool.Length; i++) pool[i] = Source(parent, "Outland sound " + i);
            _clips = clips;
            _pool = pool;
            _data = null;
        }

        private static AudioSource Source(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.dopplerLevel = 0f;
            s.spatialBlend = 1f;
            return s;
        }

        /// <summary>Plays a sound at a point of the world.</summary>
        public static void Play(Clip c, Vector3 at, float volume = 0.7f, float pitch = 1f, float far = 90f)
        {
            if (!Ready) return;
            AudioSource s = _pool[_next];
            for (int i = 0; i < _pool.Length; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o == null || o.isPlaying) continue;
                s = o;
                _next = (_next + i) % _pool.Length;
                break;
            }
            _next = (_next + 1) % _pool.Length;
            if (s == null) return;
            s.transform.position = at;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.minDistance = 5f;
            s.maxDistance = far;
            if (RecordedSounds.Dress(s)) s.Play();
        }

        /// <summary>A looping source for a fire. The caller sets its volume and destroys it with its parent.</summary>
        public static AudioSource Fire(Transform parent, Vector3 local)
        {
            if (!Ready) return null;
            AudioSource s = Source(parent, "Fire sound");
            s.transform.localPosition = local;
            s.clip = _clips[(int)Clip.Fire];
            s.loop = true;
            s.volume = 0.5f * Settings.SfxVolume * RecordedSounds.Settle(s);
            s.minDistance = 2.5f;
            s.maxDistance = 38f;
            RecordedSounds.Fit(s);
            s.time = Random.value * Mathf.Min(2f, s.clip.length * 0.9f);
            s.Play();
            return s;
        }

        // ------------------------------------------------------------------ recipes

        /// <summary>A struck crystal: a hard tick, a clear body and partials that die one after the other.</summary>
        private static void Bell(float[] b, float at, float hz, float amp, float tail)
        {
            AudioSynth.Noise(b, at, 0.03f, amp * 0.35f, 0.001f, 0.008f, 9000f, 2500f, 17);
            AudioSynth.Tone(b, at, tail, hz, hz, amp, 0.002f, tail * 0.34f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, tail * 0.8f, hz * 2.01f, hz * 2.01f, amp * 0.42f, 0.002f, tail * 0.2f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, tail * 0.6f, hz * 2.76f, hz * 2.76f, amp * 0.24f, 0.002f, tail * 0.13f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, tail * 0.4f, hz * 5.4f, hz * 5.4f, amp * 0.12f, 0.001f, tail * 0.06f, AudioSynth.Wave.Sine);
        }

        /// <summary>The samples of one sound.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Note:
                    b = AudioSynth.Buf(1.9f);
                    Bell(b, 0f, 523.25f, 0.7f, 1.8f);
                    AudioSynth.Tone(b, 0f, 0.5f, 130.8f, 130.8f, 0.2f, 0.004f, 0.14f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Wrong:
                    b = AudioSynth.Buf(0.8f);
                    AudioSynth.Tone(b, 0f, 0.6f, 196f, 174f, 0.4f, 0.004f, 0.2f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0f, 0.6f, 208f, 181f, 0.4f, 0.004f, 0.2f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, 0.02f, 0.35f, 0.3f, 0.002f, 0.07f, 7000f, 2600f, 5);
                    break;
                case Clip.Chord:
                    b = AudioSynth.Buf(3.4f);
                    for (int i = 0; i < 6; i++) Bell(b, i * 0.11f, 392f * Step(i), 0.32f, 2.6f);
                    AudioSynth.Tone(b, 0f, 2.6f, 98f, 98f, 0.3f, 0.02f, 0.8f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.17f, 0.3f, 3);
                    break;
                case Clip.Pass:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.45f, 0.4f, 0.09f, 0.12f, 3800f, 500f, 29);
                    Bell(b, 0.05f, 659.3f, 0.5f, 1f);
                    break;
                case Clip.Go:
                    b = AudioSynth.Buf(1.4f);
                    AudioSynth.Tone(b, 0f, 0.7f, 196f, 392f, 0.4f, 0.02f, 0.4f, AudioSynth.Wave.Triangle, 6f, 4f);
                    Bell(b, 0.42f, 784f, 0.45f, 0.95f);
                    break;
                case Clip.Fail:
                    b = AudioSynth.Buf(1.5f);
                    AudioSynth.Tone(b, 0f, 1.3f, 330f, 165f, 0.45f, 0.01f, 0.45f, AudioSynth.Wave.Triangle, 5f, 3f);
                    AudioSynth.Tone(b, 0.1f, 1.2f, 247f, 123f, 0.3f, 0.01f, 0.45f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Charge:
                    b = AudioSynth.Buf(2.2f);
                    AudioSynth.Tone(b, 0f, 1.6f, 65f, 49f, 0.7f, 0.004f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.35f, 0.003f, 0.1f, 1500f, 80f, 41, 0.5f);
                    Bell(b, 0.06f, 440f, 0.42f, 2f);
                    AudioSynth.Drive(b, 1.3f);
                    break;
                case Clip.Dig:
                    b = AudioSynth.Buf(1f);
                    for (int i = 0; i < 3; i++) AudioSynth.Noise(b, i * 0.24f, 0.24f, 0.7f, 0.012f, 0.06f, 2100f + i * 300f, 160f, 60 + i, 0.4f);
                    break;
                case Clip.Open:
                    b = AudioSynth.Buf(2.2f);
                    AudioSynth.Tone(b, 0f, 0.4f, 92f, 150f, 0.24f, 0.03f, 0.2f, AudioSynth.Wave.Saw, 17f, 9f);
                    AudioSynth.Noise(b, 0.36f, 0.12f, 0.5f, 0.002f, 0.03f, 1800f, 120f, 77, 0.4f);
                    for (int i = 0; i < 4; i++) Bell(b, 0.42f + i * 0.09f, 523.25f * Step(i), 0.28f, 1.5f);
                    break;
                case Clip.Song:
                    b = AudioSynth.Buf(1.6f);
                    AudioSynth.Tone(b, 0f, 1.1f, 880f, 880f, 0.5f, 0.03f, 0.3f, AudioSynth.Wave.Sine, 5.5f, 9f);
                    AudioSynth.Tone(b, 0f, 1f, 1760f, 1760f, 0.2f, 0.02f, 0.2f, AudioSynth.Wave.Sine, 5.5f, 14f);
                    AudioSynth.Echo(b, 0.13f, 0.32f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(4.2f);
                    AudioSynth.Noise(b, 0f, 4.2f, 0.16f, 0.2f, 0f, 620f, 60f, 3, 0.7f);
                    for (int i = 0; i < 34; i++)
                        AudioSynth.Noise(b, MathUtil.Hash01(i, 11) * 4f, 0.05f, 0.18f + 0.5f * MathUtil.Hash01(i, 5) * MathUtil.Hash01(i, 6), 0.0008f, 0.004f + 0.012f * MathUtil.Hash01(i, 8), 6500f, 900f, 100 + i);
                    AudioSynth.Normalize(b, 0.7f);
                    return AudioSynth.Looped(b, 0.3f);
            }
            AudioSynth.Normalize(b, 0.85f);
            return b;
        }

        private static float Step(int i) { return OutlandRules.ChimePitch(i); }
    }
}
