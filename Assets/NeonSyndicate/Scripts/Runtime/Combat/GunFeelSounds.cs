using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of handling a gun, made like every sound in the game (no audio files): the three beats of the reload
    /// (open, fresh crystal, close), the perfect and the missed press, and one quiet mechanical layer per maker under each
    /// shot, so the makers can be told apart by ear. Clips are made once and play from a small pool.
    /// </summary>
    public static class GunFeelSounds
    {
        /// <summary>The clips; the shot layers follow the order of the makers.</summary>
        public enum Clip
        {
            Open, Crystal, Close, Perfect, Miss, ShotSaltglass, ShotBrassjaw, ShotVeyra, ShotCinderline, ShotDunehold, ShotOddwire, Count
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
                AudioClip c = AudioClip.Create("Gun feel " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                c.SetData(data, 0);
                clips[i] = c;
            }
            AudioSource[] pool = new AudioSource[6];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Gun Feel Sound " + i);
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
                if (o != null && !o.isPlaying) { s = o; _next = (_next + i + 1) % _pool.Length; break; }
            }
            if (s == null) { s = _pool[_next]; _next = (_next + 1) % _pool.Length; }
            if (s == null) return;
            s.transform.position = pos;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = Mathf.Clamp(pitch, 0.4f, 2f);
            s.spatialBlend = 1f;
            s.minDistance = 4f;
            s.maxDistance = 45f;
            s.Play();
        }

        /// <summary>
        /// The mechanical layer of one shot: every maker has its own, deeper for a heavy gun, and Oddwire's changes pitch
        /// along its loop. Guns without a maker have none.
        /// </summary>
        public static void Shot(int maker, Vector3 pos, float kick, int shot)
        {
            if (maker < 0 || maker >= GunFeelRules.NoMaker) return;
            float pitch = Mathf.Lerp(1.12f, 0.78f, Mathf.Clamp01(kick / 3.2f));
            if (maker == (int)LootMaker.Oddwire) pitch *= 0.8f + 0.3f * GunFeelRules.PatternUp(maker, shot);
            else if (maker == (int)LootMaker.Cinderline) pitch *= 1f + 0.02f * Mathf.Min(shot, 10);
            Play((Clip)((int)Clip.ShotSaltglass + maker), pos, 0.34f, pitch);
        }

        // ================================================================== recipes (pure float maths)

        /// <summary>One clip as numbers.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Open:
                    // A latch, a slide going back and the hiss of heat leaving.
                    b = AudioSynth.Buf(0.42f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.7f, 0.001f, 0.01f, 5200f, 900f, 501, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.07f, 420f, 180f, 0.45f, 0.001f, 0.03f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, 0.05f, 0.05f, 0.4f, 0.004f, 0.02f, 3400f, 600f, 502, 0.5f);
                    AudioSynth.Noise(b, 0.07f, 0.33f, 0.28f, 0.02f, 0.13f, 9000f, 2600f, 503, 0.2f);
                    break;
                case Clip.Crystal:
                    // The fresh crystal: glass sliding into metal, a spark, a clear ring.
                    b = AudioSynth.Buf(0.75f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.35f, 0.01f, 0.02f, 7000f, 1800f, 511, 0.5f);
                    AudioSynth.Tone(b, 0.04f, 0.06f, 260f, 120f, 0.6f, 0.001f, 0.03f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, 0.045f, 0.06f, 0.5f, 0.001f, 0.02f, 0f, 4200f, 512, 0f);
                    AudioSynth.Tone(b, 0.05f, 0.65f, 1568f, 1568f, 0.26f, 0.002f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.05f, 0.5f, 2794f, 2790f, 0.14f, 0.002f, 0.13f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.06f, 0.4f, 4186f, 4180f, 0.07f, 0.002f, 0.08f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Close:
                    // The slide runs home and locks.
                    b = AudioSynth.Buf(0.3f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.3f, 0.01f, 0.02f, 3000f, 500f, 521, 0.5f);
                    AudioSynth.Noise(b, 0.05f, 0.03f, 0.9f, 0.001f, 0.01f, 4600f, 500f, 522, 0.4f);
                    AudioSynth.Tone(b, 0.05f, 0.12f, 190f, 88f, 0.8f, 0.001f, 0.045f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.055f, 0.05f, 900f, 620f, 0.22f, 0.001f, 0.015f, AudioSynth.Wave.Square);
                    break;
                case Clip.Perfect:
                    // Everything at once, then a bright rising chord.
                    b = AudioSynth.Buf(0.95f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.8f, 0.001f, 0.01f, 5000f, 500f, 531, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.14f, 170f, 74f, 0.7f, 0.001f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.02f, 0.7f, 1046f, 1046f, 0.24f, 0.003f, 0.22f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.07f, 0.7f, 1568f, 1568f, 0.22f, 0.003f, 0.22f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.12f, 0.75f, 2093f, 2093f, 0.2f, 0.003f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.12f, 0.5f, 3136f, 3140f, 0.08f, 0.003f, 0.14f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Miss:
                    // A jam: a dull knock and a falling buzz.
                    b = AudioSynth.Buf(0.34f);
                    AudioSynth.Tone(b, 0f, 0.12f, 150f, 70f, 0.8f, 0.001f, 0.05f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, 0f, 0.04f, 0.5f, 0.001f, 0.015f, 2200f, 300f, 541, 0.5f);
                    AudioSynth.Tone(b, 0.05f, 0.22f, 220f, 130f, 0.2f, 0.004f, 0.09f, AudioSynth.Wave.Square);
                    AudioSynth.LowPass(b, 2600f);
                    break;
                case Clip.ShotSaltglass:
                    // A thin glass tick.
                    b = AudioSynth.Buf(0.2f);
                    AudioSynth.Tone(b, 0f, 0.18f, 3520f, 3500f, 0.4f, 0.001f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.012f, 0.4f, 0.0005f, 0.004f, 0f, 5000f, 551, 0f);
                    break;
                case Clip.ShotBrassjaw:
                    // A piston: a deep thump and a chain.
                    b = AudioSynth.Buf(0.34f);
                    AudioSynth.Tone(b, 0f, 0.26f, 96f, 44f, 1f, 0.002f, 0.09f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.09f, 0.05f, 0.35f, 0.002f, 0.02f, 2600f, 700f, 561, 0.6f);
                    AudioSynth.Noise(b, 0.16f, 0.04f, 0.22f, 0.002f, 0.015f, 2300f, 700f, 562, 0.6f);
                    break;
                case Clip.ShotVeyra:
                    // A soft shiver of crystal.
                    b = AudioSynth.Buf(0.36f);
                    AudioSynth.Tone(b, 0f, 0.34f, 1318f, 1310f, 0.3f, 0.004f, 0.11f, AudioSynth.Wave.Sine, 15f, 26f);
                    AudioSynth.Tone(b, 0f, 0.26f, 1975f, 1970f, 0.14f, 0.004f, 0.08f, AudioSynth.Wave.Sine, 15f, 34f);
                    break;
                case Clip.ShotCinderline:
                    // A ratchet snapping forward.
                    b = AudioSynth.Buf(0.16f);
                    for (int i = 0; i < 3; i++) AudioSynth.Noise(b, i * 0.026f, 0.014f, 0.6f - i * 0.12f, 0.0005f, 0.005f, 6500f, 1500f, 571 + i, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.05f, 620f, 300f, 0.3f, 0.001f, 0.02f, AudioSynth.Wave.Square);
                    break;
                case Clip.ShotDunehold:
                    // A heavy bolt in sand.
                    b = AudioSynth.Buf(0.28f);
                    AudioSynth.Tone(b, 0f, 0.16f, 150f, 80f, 0.8f, 0.001f, 0.06f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, 0.03f, 0.2f, 0.3f, 0.01f, 0.07f, 1500f, 250f, 581, 0.3f);
                    AudioSynth.LowPass(b, 2400f);
                    break;
                default:
                    // Oddwire: a loose spring.
                    b = AudioSynth.Buf(0.3f);
                    AudioSynth.Tone(b, 0f, 0.26f, 520f, 760f, 0.4f, 0.001f, 0.08f, AudioSynth.Wave.Triangle, 23f, 60f);
                    AudioSynth.Noise(b, 0f, 0.02f, 0.35f, 0.001f, 0.008f, 4000f, 900f, 591, 0.4f);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }
    }
}
