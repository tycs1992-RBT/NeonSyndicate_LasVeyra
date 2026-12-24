using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the boss show, synthesized like every sound in the game: the roar of an entrance, the hit under a name
    /// card, the ground breaking when a phase begins, a strike of crystal, the deep last blow and the bright reward. Clips are
    /// made once; they play from a small pool of sources at the player's sound effects volume.
    /// </summary>
    public static class BossShowSounds
    {
        /// <summary>The sounds.</summary>
        public enum Clip
        {
            /// <summary>A long, deep call.</summary>
            Roar,
            /// <summary>One low hit under a name card.</summary>
            Card,
            /// <summary>The ground cracks and crystals ring: a new phase.</summary>
            Break,
            /// <summary>Crystals shoot out of the ground.</summary>
            Strike,
            /// <summary>The last blow: the world drops away, then glass.</summary>
            LastBlow,
            /// <summary>The reward falls.</summary>
            Reward,
            /// <summary>How many there are.</summary>
            Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>True once the clips exist.</summary>
        public static bool Ready { get { return _clips != null && _pool != null; } }

        /// <summary>Forgets the clips and sources.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>Makes every clip and the sources under parent.</summary>
        public static void Init(Transform parent)
        {
            if (Ready) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = Make((Clip)i);
                AudioClip c = AudioClip.Create("Boss Show " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                c.SetData(data, 0);
                clips[i] = c;
            }
            AudioSource[] pool = new AudioSource[6];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Boss Show Sound " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                pool[i] = s;
            }
            _clips = clips;
            _pool = pool;
        }

        /// <summary>Plays a sound at a place in the world.</summary>
        public static void Play(Clip c, Vector3 pos, float volume, float pitch)
        {
            Start(c, pos, volume, pitch, 1f);
        }

        /// <summary>Plays a sound that belongs to the screen (a card), not to a place.</summary>
        public static void PlayFlat(Clip c, float volume, float pitch)
        {
            Start(c, Vector3.zero, volume, pitch, 0f);
        }

        private static void Start(Clip c, Vector3 pos, float volume, float pitch, float blend)
        {
            if (!Ready) return;
            AudioSource s = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o != null && !o.isPlaying)
                {
                    s = o;
                    _next = (_next + i + 1) % _pool.Length;
                    break;
                }
            }
            if (s == null)
            {
                s = _pool[_next];
                _next = (_next + 1) % _pool.Length;
            }
            if (s == null) return;
            s.transform.position = pos;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.spatialBlend = blend;
            s.minDistance = 7f;
            s.maxDistance = 260f;
            s.Play();
        }

        // ================================================================== recipes

        /// <summary>The samples of a sound (engine-free).</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Roar:
                    // Throat: two rough low voices that fall, breath over them, a crystal ring behind.
                    b = AudioSynth.Buf(2.6f);
                    AudioSynth.Tone(b, 0f, 2.1f, 96f, 52f, 0.55f, 0.12f, 0.9f, AudioSynth.Wave.Saw, 21f, 9f);
                    AudioSynth.Tone(b, 0.04f, 2f, 71f, 40f, 0.5f, 0.16f, 0.9f, AudioSynth.Wave.Square, 17f, 7f);
                    AudioSynth.Noise(b, 0f, 1.9f, 0.4f, 0.15f, 0.7f, 1500f, 180f, 41, 0.3f);
                    AudioSynth.Tone(b, 0f, 1.6f, 44f, 30f, 0.6f, 0.05f, 0.7f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 2.2f);
                    AudioSynth.LowPass(b, 1900f);
                    AudioSynth.Tone(b, 0.25f, 1.9f, 1244f, 1180f, 0.05f, 0.3f, 0.7f, AudioSynth.Wave.Sine, 5f, 6f);
                    AudioSynth.Echo(b, 0.27f, 0.32f, 3);
                    break;
                case Clip.Card:
                    b = AudioSynth.Buf(1.7f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.5f, 0f, 0.02f, 3000f, 200f, 43, 0f);
                    AudioSynth.Tone(b, 0f, 1.3f, 98f, 41f, 0.9f, 0.002f, 0.45f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.01f, 1.3f, 196f, 194f, 0.16f, 0.004f, 0.5f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.03f, 1.4f, 1568f, 1560f, 0.07f, 0.004f, 0.5f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.19f, 0.25f, 2);
                    break;
                case Clip.Break:
                    b = AudioSynth.Buf(2.3f);
                    AudioSynth.Noise(b, 0f, 0.09f, 1f, 0f, 0.03f, 0f, 900f, 47, 0f);
                    AudioSynth.Noise(b, 0.02f, 1.2f, 0.7f, 0.01f, 0.35f, 900f, 60f, 48, 0.4f);
                    AudioSynth.Tone(b, 0f, 1.5f, 74f, 32f, 0.9f, 0.003f, 0.5f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.5f);
                    for (int i = 0; i < 9; i++)
                        AudioSynth.Tone(b, 0.06f + i * 0.07f, 0.7f, 1150f + (i * 431) % 1500, 1100f + (i * 431) % 1500, 0.09f, 0.001f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.17f, 0.3f, 3);
                    break;
                case Clip.Strike:
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.9f, 0f, 0.015f, 0f, 1600f, 53, 0f);
                    AudioSynth.Noise(b, 0.01f, 0.3f, 0.5f, 0f, 0.09f, 1400f, 120f, 54, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.5f, 150f, 58f, 0.7f, 0.001f, 0.14f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.01f, 0.7f, 1980f, 1930f, 0.14f, 0.001f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.03f, 0.6f, 2790f, 2720f, 0.08f, 0.001f, 0.15f, AudioSynth.Wave.Sine);
                    break;
                case Clip.LastBlow:
                    // A hard crack, then a fall far below, and a second later the glass comes down.
                    b = AudioSynth.Buf(4.2f);
                    AudioSynth.Noise(b, 0f, 0.07f, 1f, 0f, 0.02f, 0f, 700f, 59, 0f);
                    AudioSynth.Tone(b, 0f, 2.6f, 88f, 23f, 1f, 0.002f, 1f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.02f, 1.8f, 131f, 34f, 0.35f, 0.004f, 0.6f, AudioSynth.Wave.Saw);
                    AudioSynth.LowPass(b, 900f);
                    AudioSynth.Drive(b, 1.6f);
                    AudioSynth.Noise(b, 0.82f, 1f, 0.45f, 0.004f, 0.3f, 0f, 1500f, 60, 0f);
                    for (int i = 0; i < 18; i++)
                        AudioSynth.Tone(b, 0.84f + i * 0.075f, 0.8f, 1300f + (i * 389) % 2300, 1240f + (i * 389) % 2300, 0.1f, 0.001f, 0.22f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.23f, 0.34f, 4);
                    break;
                default:
                    b = AudioSynth.Buf(2.2f);
                    float[] notes = { 392f, 587f, 784f, 1175f };
                    for (int i = 0; i < notes.Length; i++)
                    {
                        AudioSynth.Tone(b, i * 0.09f, 1.5f, notes[i], notes[i], 0.26f, 0.004f, 0.5f, AudioSynth.Wave.Triangle);
                        AudioSynth.Tone(b, i * 0.09f, 1.3f, notes[i] * 2f, notes[i] * 2f, 0.1f, 0.003f, 0.35f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Echo(b, 0.16f, 0.28f, 3);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }
    }
}
