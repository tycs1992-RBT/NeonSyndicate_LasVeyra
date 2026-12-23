using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the gun traits, made like every sound in the game (no audio files): lightning that jumps, a crystal that
    /// bursts, one that sticks in a wall, the nova, a cooling kill, a rested gun, a gift and a verdict. Clips are made once
    /// and play from a small pool.
    /// </summary>
    public static class GunTraitSounds
    {
        /// <summary>The clips.</summary>
        public enum Clip
        {
            /// <summary>Lightning jumps.</summary>
            Zap,
            /// <summary>A crystal bursts.</summary>
            Burst,
            /// <summary>A shard sticks in a wall or jumps off it.</summary>
            Stick,
            /// <summary>The ring of an overheating gun.</summary>
            Nova,
            /// <summary>A kill cools the gun.</summary>
            Cool,
            /// <summary>The gun is rested, or a critical adds up.</summary>
            Ready,
            /// <summary>A gift: a wish, faster feet, full spin.</summary>
            Boon,
            /// <summary>An enemy falls at once.</summary>
            Verdict,
            /// <summary>How many there are.</summary>
            Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>True once the clips and the sources exist.</summary>
        public static bool Ready { get { return _clips != null && _pool != null; } }

        /// <summary>Forgets clips and sources (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>Builds every clip and the source pool under parent (once).</summary>
        public static void Init(Transform parent)
        {
            if (Ready) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = Make((Clip)i);
                AudioClip c = AudioClip.Create("Gun trait " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                c.SetData(data, 0);
                clips[i] = c;
            }
            AudioSource[] pool = new AudioSource[8];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Gun Trait Sound " + i);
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

        /// <summary>A one-shot at a point in the world.</summary>
        public static void Play(Clip c, Vector3 pos, float volume, float pitch)
        {
            if (!Ready || c >= Clip.Count) return;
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
            s.pitch = Mathf.Clamp(pitch, 0.4f, 2f);
            s.spatialBlend = 1f;
            s.minDistance = 4f;
            s.maxDistance = 50f;
            s.Play();
        }

        // ================================================================== recipes (pure float maths)

        /// <summary>One clip as numbers.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Zap:
                    // A crack, a buzzing arc and a few loose sparks.
                    b = AudioSynth.Buf(0.34f);
                    AudioSynth.Noise(b, 0f, 0.02f, 0.9f, 0.0005f, 0.007f, 9000f, 2400f, 701, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.2f, 1900f, 420f, 0.34f, 0.001f, 0.06f, AudioSynth.Wave.Square, 160f, 90f);
                    AudioSynth.Noise(b, 0.03f, 0.2f, 0.32f, 0.004f, 0.07f, 8000f, 3000f, 702, 0.4f);
                    for (int i = 0; i < 3; i++) AudioSynth.Noise(b, 0.09f + i * 0.05f, 0.012f, 0.4f - i * 0.1f, 0.0005f, 0.004f, 9500f, 4000f, 703 + i, 0.3f);
                    break;
                case Clip.Burst:
                    // Glass that breaks outward over a small thump.
                    b = AudioSynth.Buf(0.42f);
                    AudioSynth.Tone(b, 0f, 0.12f, 210f, 78f, 0.75f, 0.001f, 0.045f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.75f, 0.0005f, 0.018f, 8000f, 1800f, 711, 0.3f);
                    AudioSynth.Tone(b, 0.01f, 0.26f, 2637f, 2600f, 0.2f, 0.001f, 0.07f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.02f, 0.3f, 3729f, 3680f, 0.13f, 0.001f, 0.08f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.05f, 0.28f, 0.16f, 0.01f, 0.09f, 10000f, 5000f, 712, 0.3f);
                    break;
                case Clip.Stick:
                    // A hard tick and a thin ring.
                    b = AudioSynth.Buf(0.24f);
                    AudioSynth.Noise(b, 0f, 0.014f, 0.9f, 0.0005f, 0.004f, 6500f, 1200f, 721, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.05f, 700f, 320f, 0.4f, 0.0005f, 0.016f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.004f, 0.2f, 3136f, 3120f, 0.3f, 0.001f, 0.055f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Nova:
                    // Air is drawn in, then a deep blow and a shower of glass.
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Tone(b, 0f, 0.55f, 120f, 36f, 1f, 0.004f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.3f, 0.6f, 0.002f, 0.09f, 3200f, 260f, 731, 0.3f);
                    AudioSynth.Tone(b, 0.02f, 0.8f, 523f, 515f, 0.2f, 0.004f, 0.26f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.03f, 0.85f, 1568f, 1550f, 0.16f, 0.004f, 0.28f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.05f, 0.8f, 2349f, 2330f, 0.1f, 0.004f, 0.24f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, 0.12f + i * 0.085f, 0.03f, 0.26f - i * 0.03f, 0.001f, 0.012f, 10000f, 4200f, 732 + i, 0.3f);
                    break;
                case Clip.Cool:
                    // A short breath of cold and two falling drops of glass.
                    b = AudioSynth.Buf(0.6f);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.42f, 0.03f, 0.16f, 9000f, 3200f, 741, 0.2f);
                    AudioSynth.Tone(b, 0.02f, 0.3f, 2093f, 2080f, 0.26f, 0.002f, 0.09f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.12f, 0.4f, 1568f, 1555f, 0.24f, 0.002f, 0.12f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Ready:
                    // One clean bell that opens upward.
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Tone(b, 0f, 0.42f, 1318f, 1320f, 0.4f, 0.003f, 0.12f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.05f, 0.42f, 1975f, 1980f, 0.32f, 0.003f, 0.12f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.05f, 0.24f, 3951f, 3955f, 0.1f, 0.002f, 0.06f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Boon:
                    // Three quick steps up on a soft bed of air.
                    b = AudioSynth.Buf(0.8f);
                    AudioSynth.Noise(b, 0f, 0.45f, 0.22f, 0.06f, 0.14f, 5000f, 900f, 751, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.5f, 784f, 786f, 0.3f, 0.003f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.08f, 0.5f, 1046f, 1048f, 0.3f, 0.003f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.16f, 0.6f, 1568f, 1570f, 0.3f, 0.003f, 0.18f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.16f, 0.4f, 3136f, 3138f, 0.08f, 0.003f, 0.1f, AudioSynth.Wave.Sine);
                    break;
                default:
                    // Verdict: a heavy hammer on brass.
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Tone(b, 0f, 0.3f, 130f, 52f, 1f, 0.001f, 0.1f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.7f, 0.0005f, 0.01f, 5000f, 700f, 761, 0.4f);
                    AudioSynth.Tone(b, 0.004f, 0.8f, 392f, 390f, 0.3f, 0.002f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.004f, 0.7f, 1081f, 1078f, 0.2f, 0.002f, 0.18f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.004f, 0.5f, 2117f, 2110f, 0.12f, 0.002f, 0.12f, AudioSynth.Wave.Sine);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }
    }
}
