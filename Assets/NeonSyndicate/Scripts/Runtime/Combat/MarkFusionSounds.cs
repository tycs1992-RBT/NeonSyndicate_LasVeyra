using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sound of each fusion, synthesized like every sound in the game: a hard hit, a body and a long tail, always with
    /// the ring of a crystal in it, so each fusion is known by ear. The two that take time have two parts (the pull and the
    /// blast of Cinder Vortex, the hum and the crack of Railpull, the closing and the breaking of Crystal Prison). The
    /// samples are made on a worker thread after the start, so nothing stutters; one-shots play from a small pool at the
    /// player's sound effects volume.
    /// </summary>
    public static class MarkFusionSounds
    {
        /// <summary>Every sound of the fusions.</summary>
        public enum Clip
        {
            /// <summary>Burning lightning jumping on.</summary>
            PlasmaArc,
            /// <summary>Glass and armour flying apart.</summary>
            Shatterburst,
            /// <summary>The fire sucking everything in.</summary>
            VortexPull,
            /// <summary>The vortex blowing up.</summary>
            VortexBlast,
            /// <summary>The rail charging.</summary>
            RailPull,
            /// <summary>The bolt down the rail.</summary>
            RailBolt,
            /// <summary>Frost snapping shut around people.</summary>
            FlashFreeze,
            /// <summary>The crystal growing around someone.</summary>
            PrisonClose,
            /// <summary>The crystal breaking.</summary>
            PrisonShatter,
            /// <summary>A burst with its own echo.</summary>
            Overtone,
            /// <summary>A new fusion was found.</summary>
            Found,
            /// <summary>How many there are.</summary>
            Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next, _made;
        private static Task<float[]> _making;

        /// <summary>Starts clean when Play mode begins without a domain reload.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = _made = 0;
            _making = null;
        }

        /// <summary>Makes one more clip. True once everything is ready.</summary>
        public static bool Warm(Transform parent)
        {
            if (_pool == null)
            {
                _clips = new AudioClip[(int)Clip.Count];
                _pool = new AudioSource[5];
                for (int i = 0; i < _pool.Length; i++)
                {
                    GameObject go = new GameObject("Fusion sound " + i);
                    go.transform.SetParent(parent, false);
                    AudioSource s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.rolloffMode = AudioRolloffMode.Logarithmic;
                    s.dopplerLevel = 0f;
                    _pool[i] = s;
                }
            }
            if (_made >= (int)Clip.Count) return true;
            if (_clips[_made] != null)
            {
                _made++;
                return false;
            }
            if (_making == null)
            {
                Clip next = (Clip)_made;
                if (RecordedSounds.Has("Fusion " + next)) { Load(next); return false; }
                _making = Task.Run(() => Make(next));
                return false;
            }
            if (!_making.IsCompleted) return false;
            // A worker that failed leaves the clip to the first Play, which makes it right there.
            if (_making.Status == TaskStatus.RanToCompletion) Keep((Clip)_made, _making.Result);
            _making = null;
            _made++;
            return false;
        }

        private static AudioClip Load(Clip c)
        {
            return _clips[(int)c] != null ? _clips[(int)c] : Keep(c, null);
        }

        private static AudioClip Keep(Clip c, float[] data)
        {
            AudioClip clip = RecordedSounds.ClipOrMade("Fusion " + c, () => data ?? Make(c));
            _clips[(int)c] = clip;
            return clip;
        }

        /// <summary>Plays a sound at a place in the world.</summary>
        public static void Play(Clip c, Vector3 at, float volume, float pitch)
        {
            Play(c, at, volume, pitch, 1f);
        }

        /// <summary>Plays a sound that belongs to the screen (the discovery chime).</summary>
        public static void PlayFlat(Clip c, float volume)
        {
            Play(c, Game.PlayerPosition, volume, 1f, 0f);
        }

        private static void Play(Clip c, Vector3 at, float volume, float pitch, float blend)
        {
            if (_pool == null) return;
            AudioSource s = null;
            for (int i = 0; i < _pool.Length && s == null; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o != null && !o.isPlaying) s = o;
            }
            if (s == null) s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            if (s == null) return;
            s.transform.position = at;
            s.clip = Load(c);
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.spatialBlend = blend;
            s.minDistance = 6f;
            s.maxDistance = 120f;
            RecordedSounds.Dress(s);
            s.Play();
        }

        // ------------------------------------------------------------------ recipes (plain maths)

        /// <summary>The samples of one sound.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.PlasmaArc:
                    b = AudioSynth.Buf(2.2f);
                    // Three cracks in a row (one per jump) over a burning buzz.
                    for (int i = 0; i < 4; i++)
                    {
                        float at = i == 0 ? 0f : 0.03f + i * 0.07f, loud = i == 0 ? 1f : 0.75f - i * 0.1f;
                        AudioSynth.Noise(b, at, 0.09f, 0.95f * loud, 0f, 0.022f, 0f, 1800f, 500 + i, 0f);
                        AudioSynth.Tone(b, at, 0.16f, 2600f - i * 260f, 260f, 0.42f * loud, 0.0005f, 0.045f, AudioSynth.Wave.Saw);
                    }
                    AudioSynth.Tone(b, 0f, 0.5f, 170f, 52f, 0.85f, 0.001f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.02f, 0.85f, 118f, 96f, 0.26f, 0.01f, 0.26f, AudioSynth.Wave.Square, 31f, 16f);
                    AudioSynth.Noise(b, 0.05f, 1.5f, 0.34f, 0.03f, 0.42f, 2600f, 240f, 510, 0.35f);
                    Sparkle(b, 0.12f, 9, 0.075f, 2300f, 1500f, 0.075f, 511);
                    AudioSynth.Drive(b, 1.5f);
                    AudioSynth.LowPass(b, 9500f);
                    Bell(b, 0.03f, 1318f, 0.13f, 0.5f);
                    AudioSynth.Echo(b, 0.13f, 0.26f, 3);
                    Front(b, 0.14f, 0.62f);
                    break;
                case Clip.Shatterburst:
                    b = AudioSynth.Buf(2.5f);
                    AudioSynth.Noise(b, 0f, 0.05f, 1f, 0f, 0.012f, 0f, 1200f, 520, 0f);
                    AudioSynth.Tone(b, 0f, 0.7f, 150f, 38f, 1f, 0.001f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.6f, 0.75f, 0f, 0.15f, 1700f, 90f, 521, 0.4f);
                    // The plates: two short metal bars.
                    Metal(b, 0.015f, 412f, 0.24f, 0.24f);
                    Metal(b, 0.06f, 655f, 0.17f, 0.2f);
                    // The splinters: many small bells that fall in pitch and thin out.
                    Sparkle(b, 0.03f, 26, 0.045f, 2100f, 3100f, 0.11f, 522);
                    AudioSynth.Noise(b, 0.04f, 1.1f, 0.3f, 0.005f, 0.3f, 0f, 4200f, 523, 0f);
                    AudioSynth.Drive(b, 1.35f);
                    Bell(b, 0.02f, 1568f, 0.12f, 0.6f);
                    AudioSynth.Echo(b, 0.17f, 0.24f, 3);
                    Front(b, 0.12f, 0.6f);
                    break;
                case Clip.VortexPull:
                    b = AudioSynth.Buf(2.1f);
                    AudioSynth.Noise(b, 0f, 0.1f, 0.6f, 0f, 0.03f, 1500f, 120f, 530, 0.2f);
                    // The fire turns: the roar swells and beats faster and faster until the blast.
                    for (int i = 0; i < 15; i++)
                    {
                        float k = i / 14f, at = 1.5f * (1f - (1f - k) * (1f - k * 0.35f));
                        AudioSynth.Noise(b, at, 0.24f, 0.26f + 0.42f * k, 0.07f, 0.09f, 900f + 1500f * k, 130f, 531 + i, 0.45f);
                    }
                    AudioSynth.Tone(b, 0f, 1.6f, 44f, 128f, 0.55f, 0.25f, 0f, AudioSynth.Wave.Sine, 5f, 4f);
                    AudioSynth.Tone(b, 0f, 1.6f, 66f, 196f, 0.2f, 0.35f, 0f, AudioSynth.Wave.Saw, 7f, 5f);
                    AudioSynth.LowPass(b, 5200f);
                    Swell(b, 0.1f, 1.45f, 740f, 1480f, 0.08f);
                    break;
                case Clip.VortexBlast:
                    b = AudioSynth.Buf(3f);
                    AudioSynth.Noise(b, 0f, 0.06f, 1f, 0f, 0.016f, 0f, 700f, 550, 0f);
                    AudioSynth.Tone(b, 0f, 1.5f, 122f, 27f, 1.1f, 0.001f, 0.42f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 1.7f, 0.9f, 0.004f, 0.4f, 1300f, 60f, 551, 0.5f);
                    AudioSynth.Noise(b, 0.05f, 2.2f, 0.32f, 0.05f, 0.6f, 3400f, 500f, 552, 0.25f);
                    AudioSynth.Drive(b, 1.8f);
                    Sparkle(b, 0.12f, 12, 0.09f, 1150f, 900f, 0.06f, 553);
                    Bell(b, 0.03f, 587f, 0.15f, 0.9f);
                    AudioSynth.Echo(b, 0.21f, 0.28f, 3);
                    Front(b, 0.13f, 0.55f);
                    break;
                case Clip.RailPull:
                    b = AudioSynth.Buf(1f);
                    AudioSynth.Tone(b, 0f, 0.62f, 58f, 210f, 0.6f, 0.05f, 0f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.6f, 232f, 1390f, 0.26f, 0.08f, 0f, AudioSynth.Wave.Saw, 24f, 9f);
                    AudioSynth.Tone(b, 0f, 0.6f, 348f, 2090f, 0.12f, 0.12f, 0f, AudioSynth.Wave.Square, 24f, 9f);
                    // Rings closing along the line, quicker and quicker.
                    for (int i = 0; i < 8; i++) AudioSynth.Noise(b, 0.56f * (1f - Mathf.Pow(1f - i / 8f, 1.7f)), 0.05f, 0.3f + i * 0.05f, 0f, 0.013f, 0f, 1500f, 560 + i, 0f);
                    AudioSynth.LowPass(b, 6200f);
                    Swell(b, 0.05f, 0.6f, 1175f, 2350f, 0.09f);
                    break;
                case Clip.RailBolt:
                    b = AudioSynth.Buf(2.6f);
                    AudioSynth.Noise(b, 0f, 0.035f, 1.2f, 0f, 0.008f, 0f, 2200f, 570, 0f);
                    AudioSynth.Tone(b, 0f, 0.22f, 4800f, 210f, 0.6f, 0.0004f, 0.05f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, 0f, 0.95f, 196f, 34f, 1.05f, 0.001f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.01f, 0.5f, 0.7f, 0f, 0.12f, 3800f, 200f, 571, 0.2f);
                    AudioSynth.Noise(b, 0.1f, 2.2f, 0.26f, 0.05f, 0.65f, 900f, 60f, 572, 0.6f);
                    AudioSynth.Drive(b, 1.7f);
                    Bell(b, 0.01f, 1175f, 0.18f, 0.8f);
                    Sparkle(b, 0.08f, 8, 0.06f, 3000f, 900f, 0.06f, 573);
                    AudioSynth.Echo(b, 0.24f, 0.32f, 4);
                    Front(b, 0.10f, 0.5f);
                    break;
                case Clip.FlashFreeze:
                    b = AudioSynth.Buf(2.4f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.9f, 0f, 0.008f, 0f, 3000f, 580, 0f);
                    AudioSynth.Tone(b, 0f, 0.35f, 320f, 88f, 0.6f, 0.001f, 0.09f, AudioSynth.Wave.Triangle);
                    // Ice growing: a rising hiss with small cracks, once more for every enemy it reaches.
                    AudioSynth.Noise(b, 0f, 0.7f, 0.42f, 0.18f, 0.2f, 0f, 3600f, 581, 0f);
                    for (int i = 0; i < 4; i++)
                    {
                        float at = 0.03f + 0.11f * i;
                        AudioSynth.Noise(b, at, 0.07f, 0.62f - 0.07f * i, 0f, 0.016f, 7000f, 900f, 582 + i, 0f);
                        Bell(b, at, 1760f + 294f * i, 0.17f, 0.55f);
                    }
                    Sparkle(b, 0.2f, 20, 0.055f, 3300f, 2400f, 0.05f, 590);
                    AudioSynth.Echo(b, 0.12f, 0.34f, 4);
                    break;
                case Clip.PrisonClose:
                    b = AudioSynth.Buf(3f);
                    // Eight crystals grow one after the other, then the ring closes with a deep knock.
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.028f * i;
                        AudioSynth.Noise(b, at, 0.05f, 0.4f, 0f, 0.012f, 6000f, 700f, 600 + i, 0f);
                        AudioSynth.Tone(b, at, 0.3f, 480f + 130f * i, 720f + 150f * i, 0.13f, 0.002f, 0.09f, AudioSynth.Wave.Triangle);
                    }
                    AudioSynth.Noise(b, 0.24f, 0.05f, 0.9f, 0f, 0.012f, 0f, 500f, 610, 0f);
                    AudioSynth.Tone(b, 0.24f, 0.8f, 110f, 41f, 0.9f, 0.001f, 0.22f, AudioSynth.Wave.Sine);
                    Bell(b, 0.24f, 988f, 0.24f, 1.3f);
                    Bell(b, 0.26f, 1482f, 0.15f, 1.1f);
                    // The hollow hum of someone floating inside.
                    AudioSynth.Tone(b, 0.3f, 2.6f, 123f, 123f, 0.2f, 0.4f, 0.9f, AudioSynth.Wave.Sine, 3f, 1.2f);
                    AudioSynth.Tone(b, 0.3f, 2.6f, 185f, 184f, 0.12f, 0.5f, 0.9f, AudioSynth.Wave.Sine, 2.2f, 1.5f);
                    AudioSynth.Echo(b, 0.19f, 0.3f, 3);
                    break;
                case Clip.PrisonShatter:
                    b = AudioSynth.Buf(3.2f);
                    AudioSynth.Noise(b, 0f, 0.04f, 1.2f, 0f, 0.01f, 0f, 1600f, 620, 0f);
                    AudioSynth.Tone(b, 0f, 1.2f, 135f, 29f, 1.1f, 0.001f, 0.32f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.9f, 0.8f, 0f, 0.2f, 0f, 1500f, 621, 0f);
                    AudioSynth.Noise(b, 0.02f, 1.1f, 0.5f, 0f, 0.3f, 900f, 70f, 622, 0.5f);
                    AudioSynth.Drive(b, 1.5f);
                    Sparkle(b, 0.02f, 40, 0.042f, 1500f, 3600f, 0.12f, 623);
                    Bell(b, 0.01f, 740f, 0.2f, 1.1f);
                    Bell(b, 0.02f, 1110f, 0.14f, 0.9f);
                    AudioSynth.Echo(b, 0.22f, 0.32f, 4);
                    Front(b, 0.12f, 0.55f);
                    break;
                case Clip.Overtone:
                    b = AudioSynth.Buf(2f);
                    // The same burst twice: once near, once an octave higher and further off.
                    for (int i = 0; i < 2; i++)
                    {
                        float at = 0.13f * i, loud = i == 0 ? 1f : 0.62f, up = i == 0 ? 1f : 2f;
                        AudioSynth.Noise(b, at, 0.06f, 0.85f * loud, 0f, 0.016f, 0f, 1100f, 640 + i, 0f);
                        AudioSynth.Tone(b, at, 0.6f, 176f * up, 62f * up, 0.8f * loud, 0.001f, 0.17f, AudioSynth.Wave.Sine);
                        AudioSynth.Noise(b, at, 0.6f, 0.4f * loud, 0f, 0.14f, 2600f, 200f, 642 + i, 0.2f);
                        Bell(b, at, 1047f * up, 0.24f * loud, 0.9f);
                    }
                    Sparkle(b, 0.16f, 10, 0.06f, 2600f, 1400f, 0.06f, 645);
                    AudioSynth.Echo(b, 0.18f, 0.3f, 3);
                    Front(b, 0.16f, 0.7f);
                    break;
                case Clip.Found:
                    b = AudioSynth.Buf(2.2f);
                    Bell(b, 0f, 784f, 0.3f, 0.8f);
                    Bell(b, 0.09f, 1175f, 0.3f, 0.9f);
                    Bell(b, 0.18f, 1568f, 0.34f, 1.2f);
                    Sparkle(b, 0.2f, 12, 0.07f, 3100f, 1500f, 0.05f, 650);
                    AudioSynth.Echo(b, 0.16f, 0.3f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(0.1f);
                    break;
            }
            AudioSynth.Normalize(b, 0.92f);
            return b;
        }

        /// <summary>Keeps the first blow the loudest: what comes later sinks to a floor.</summary>
        private static void Front(float[] b, float hold, float floor)
        {
            for (int i = 0; i < b.Length; i++) b[i] *= floor + (1f - floor) * Mathf.Exp(-i / (hold * AudioSynth.Rate));
        }

        /// <summary>One struck crystal: a root with the uneven overtones of glass.</summary>
        private static void Bell(float[] b, float at, float hz, float amp, float ring)
        {
            AudioSynth.Tone(b, at, ring * 2.2f, hz, hz * 0.998f, amp, 0.001f, ring * 0.5f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, ring * 1.5f, hz * 2.76f, hz * 2.75f, amp * 0.45f, 0.001f, ring * 0.26f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, ring, hz * 5.4f, hz * 5.38f, amp * 0.2f, 0.001f, ring * 0.13f, AudioSynth.Wave.Sine);
        }

        /// <summary>One struck steel plate.</summary>
        private static void Metal(float[] b, float at, float hz, float amp, float ring)
        {
            AudioSynth.Tone(b, at, ring * 3f, hz, hz * 0.99f, amp, 0.0005f, ring, AudioSynth.Wave.Triangle);
            AudioSynth.Tone(b, at, ring * 2f, hz * 2.32f, hz * 2.3f, amp * 0.6f, 0.0005f, ring * 0.6f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, ring * 2f, hz * 4.25f, hz * 4.2f, amp * 0.35f, 0.0005f, ring * 0.4f, AudioSynth.Wave.Sine);
        }

        /// <summary>Small bells scattered over time, thinning out.</summary>
        private static void Sparkle(float[] b, float at, int count, float gap, float low, float span, float amp, int seed)
        {
            System.Random r = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float k = i / (float)count, hz = low + (float)r.NextDouble() * span * (1f - 0.35f * k);
                AudioSynth.Tone(b, at + gap * i * (0.7f + 0.6f * (float)r.NextDouble()), 0.28f, hz, hz * 0.985f, amp * (1f - 0.75f * k), 0.0006f, 0.06f, AudioSynth.Wave.Sine);
            }
        }

        /// <summary>A crystal ring that rises toward the end.</summary>
        private static void Swell(float[] b, float at, float dur, float from, float to, float amp)
        {
            AudioSynth.Tone(b, at, dur, from, to, amp, dur * 0.8f, 0f, AudioSynth.Wave.Sine, 6f, 5f);
            AudioSynth.Tone(b, at, dur, from * 1.5f, to * 1.5f, amp * 0.6f, dur * 0.9f, 0f, AudioSynth.Wave.Sine, 6.5f, 6f);
        }
    }
}
