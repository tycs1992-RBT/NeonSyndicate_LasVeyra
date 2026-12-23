using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of taming, synthesized like every sound in the game: it kneels (a low breath and a dull crystal hum), it
    /// takes a crystal (one step higher with every beat), a miss (a small crack), it is tame (a warm chord that rings out),
    /// it runs off. Clips are made once; one-shots play from a small pool at the player's sound effects volume.
    /// </summary>
    public static class TamingSounds
    {
        /// <summary>Every clip.</summary>
        public enum Clip { Kneel, Feed, Miss, Tame, Off, Count }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>Forgets the clips and the pool.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>Builds the clips and the pool under parent (once).</summary>
        public static void Init(Transform parent)
        {
            if (_clips != null && _pool != null) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = Make((Clip)i);
                AudioClip c = AudioClip.Create("Taming " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                c.SetData(data, 0);
                clips[i] = c;
            }
            AudioSource[] pool = new AudioSource[3];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Taming Sound " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                s.spatialBlend = 0.8f;
                s.minDistance = 4f;
                s.maxDistance = 50f;
                pool[i] = s;
            }
            _clips = clips;
            _pool = pool;
        }

        /// <summary>A one-shot at a point in the world.</summary>
        public static void Play(Clip c, Vector3 pos, float volume, float pitch)
        {
            if (_clips == null || _pool == null) return;
            AudioSource s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            if (s == null) return;
            s.transform.position = pos;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            s.Play();
        }

        /// <summary>The samples of one clip (pure float maths, tested offline).</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Kneel:
                    b = AudioSynth.Buf(1.6f);
                    AudioSynth.Noise(b, 0f, 0.9f, 0.4f, 0.2f, 0.25f, 900f, 180f, 1201, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.9f, 170f, 98f, 0.4f, 0.05f, 0.3f, AudioSynth.Wave.Triangle, 5f, 6f);
                    AudioSynth.Tone(b, 0.25f, 1.2f, 370f, 370f, 0.22f, 0.12f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.32f, 1.1f, 555f, 552f, 0.14f, 0.12f, 0.36f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.17f, 0.3f, 2);
                    break;
                case Clip.Feed:
                    b = AudioSynth.Buf(1.3f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.6f, 0f, 0.01f, 0f, 2800f, 1211, 0f);
                    AudioSynth.Tone(b, 0f, 0.22f, 130f, 88f, 0.5f, 0.002f, 0.08f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.8f, 587f, 587f, 0.3f, 0.004f, 0.24f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.06f, 0.9f, 880f, 880f, 0.28f, 0.004f, 0.28f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.12f, 0.9f, 1760f, 1756f, 0.12f, 0.004f, 0.3f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.12f, 0.3f, 2);
                    break;
                case Clip.Miss:
                    b = AudioSynth.Buf(0.6f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.9f, 0f, 0.014f, 0f, 1700f, 1221, 0f);
                    AudioSynth.Noise(b, 0.06f, 0.09f, 0.4f, 0f, 0.03f, 0f, 2400f, 1222, 0f);
                    AudioSynth.Tone(b, 0f, 0.35f, 311f, 233f, 0.45f, 0.002f, 0.12f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0f, 0.2f, 104f, 70f, 0.5f, 0.002f, 0.07f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Tame:
                    b = AudioSynth.Buf(3.2f);
                    AudioSynth.Tone(b, 0f, 0.7f, 82f, 55f, 0.8f, 0.003f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.35f, 0.01f, 0.14f, 5200f, 900f, 1231, 0f);
                    for (int i = 0; i < 5; i++)
                    {
                        // A major chord that opens upward: root, third, fifth, octave, tenth.
                        float hz = 293.7f * (i == 0 ? 1f : (i == 1 ? 1.26f : (i == 2 ? 1.498f : (i == 3 ? 2f : 2.52f))));
                        AudioSynth.Tone(b, i * 0.09f, 2.2f, hz, hz, 0.26f, 0.006f, 0.7f, AudioSynth.Wave.Triangle);
                        AudioSynth.Tone(b, i * 0.09f, 1.8f, hz * 2.003f, hz * 2.003f, 0.10f, 0.006f, 0.5f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Echo(b, 0.21f, 0.34f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(0.8f);
                    AudioSynth.Tone(b, 0f, 0.22f, 720f, 380f, 0.4f, 0.004f, 0.08f, AudioSynth.Wave.Saw, 30f, 60f);
                    for (int i = 0; i < 5; i++) AudioSynth.Noise(b, 0.16f + i * 0.10f, 0.05f, 0.5f - i * 0.07f, 0f, 0.018f, 1200f, 160f, 1241 + i, 0.3f);
                    AudioSynth.LowPass(b, 5200f);
                    break;
            }
            AudioSynth.Normalize(b, c == Clip.Tame ? 0.92f : 0.82f);
            return b;
        }
    }
}
