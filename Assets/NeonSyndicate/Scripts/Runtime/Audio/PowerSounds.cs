using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The voices of the crystal powers, synthesized like every sound in the game: a fast and a heavy cast for each family
    /// (Ember a rising flame, Storm a crackle, Void a breath inward, Glass clean splinters) and the hits of the newer
    /// powers. Each is a transient, a body and a tail with a crystal ring on top. Clips are made once; they play from a
    /// small pool of sources at the player's effect volume.
    /// </summary>
    public static class PowerSounds
    {
        /// <summary>The sounds. The first eight are the casts, fast and heavy for each family in the order of WarFamily.</summary>
        public enum Clip
        {
            EmberFast, EmberHeavy, StormFast, StormHeavy, VoidFast, VoidHeavy, GlassFast, GlassHeavy,
            CinderHit, DashRing, DartHit, NeedleHit, Blade, Count
        }

        private const int Voices = 10;
        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>True when the clips and the sources are there.</summary>
        public static bool Ready { get { return _clips != null && _pool != null && _pool[0] != null; } }

        /// <summary>Forgets the clips and sources (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>Builds every clip and the sources under parent, once. Abilities asks for it too, so a missing boot step only costs a short wait at the first cast.</summary>
        public static void Init(Transform parent)
        {
            if (Ready || parent == null) return;
            if (_clips == null)
            {
                AudioClip[] clips = new AudioClip[(int)Clip.Count];
                for (int i = 0; i < clips.Length; i++)
                {
                    float[] data = Make((Clip)i);
                    AudioClip c = AudioClip.Create("Crystal power " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                    c.SetData(data, 0);
                    clips[i] = c;
                }
                _clips = clips;
            }
            AudioSource[] pool = new AudioSource[Voices];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Crystal power sound " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                s.minDistance = 5f;
                s.maxDistance = 120f;
                pool[i] = s;
            }
            _pool = pool;
        }

        /// <summary>The cast sound of a family.</summary>
        public static Clip CastClip(WarFamily f, bool heavy)
        {
            return (Clip)((int)f * 2 + (heavy ? 1 : 0));
        }

        /// <summary>Plays the family's cast sound at Malik (not placed in the world, so it is always clear).</summary>
        public static void Cast(WarFamily f, bool heavy, float volume)
        {
            Play(CastClip(f, heavy), Vector3.zero, volume, Random.Range(0.97f, 1.04f), false);
        }

        /// <summary>Plays a hit at a point in the world.</summary>
        public static void At(Clip c, Vector3 pos, float volume, float pitch)
        {
            Play(c, pos, volume, pitch, true);
        }

        private static void Play(Clip c, Vector3 pos, float volume, float pitch, bool placed)
        {
            if (!Ready) return;
            AudioSource s = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o == null || o.isPlaying) continue;
                s = o;
                _next = (_next + i + 1) % _pool.Length;
                break;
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
            s.spatialBlend = placed ? 1f : 0f;
            s.Play();
        }

        // ================================================================== recipes (plain float maths)

        /// <summary>The samples of a sound.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.EmberFast:
                    b = AudioSynth.Buf(0.7f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.7f, 0.001f, 0.015f, 0f, 1800f, 11);
                    AudioSynth.Noise(b, 0.01f, 0.5f, 0.55f, 0.03f, 0.16f, 1500f, 120f, 12, 0.5f);
                    AudioSynth.Tone(b, 0f, 0.35f, 130f, 330f, 0.35f, 0.02f, 0.13f, AudioSynth.Wave.Saw);
                    AudioSynth.LowPass(b, 4200f);
                    Ring(b, 0.02f, 1318f, 0.16f, 0.22f);
                    break;
                case Clip.EmberHeavy:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.9f, 0.6f, 0.25f, 0.25f, 1100f, 90f, 21, 0.6f);
                    AudioSynth.Tone(b, 0f, 0.8f, 62f, 165f, 0.5f, 0.12f, 0.3f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, 0.05f, 0.7f, 93f, 247f, 0.25f, 0.15f, 0.28f, AudioSynth.Wave.Triangle);
                    AudioSynth.LowPass(b, 2600f);
                    Ring(b, 0.05f, 988f, 0.2f, 0.4f);
                    break;
                case Clip.StormFast:
                    b = AudioSynth.Buf(0.6f);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, i * 0.022f, 0.03f, 0.75f - i * 0.08f, 0.0005f, 0.010f, 0f, 2600f, 31 + i);
                    AudioSynth.Tone(b, 0f, 0.28f, 940f, 150f, 0.4f, 0.001f, 0.09f, AudioSynth.Wave.Square);
                    AudioSynth.Tone(b, 0f, 0.4f, 120f, 70f, 0.4f, 0.002f, 0.13f, AudioSynth.Wave.Saw);
                    AudioSynth.LowPass(b, 7000f);
                    Ring(b, 0.01f, 1760f, 0.14f, 0.2f);
                    AudioSynth.Echo(b, 0.07f, 0.28f, 3);
                    break;
                case Clip.StormHeavy:
                    b = AudioSynth.Buf(1.3f);
                    for (int i = 0; i < 12; i++) AudioSynth.Noise(b, i * 0.05f + (i % 3) * 0.013f, 0.05f, 0.55f, 0.0005f, 0.016f, 0f, 1900f, 51 + i);
                    AudioSynth.Noise(b, 0.05f, 1f, 0.6f, 0.02f, 0.32f, 420f, 40f, 71, 0.8f);
                    AudioSynth.Tone(b, 0f, 0.9f, 82f, 41f, 0.5f, 0.01f, 0.3f, AudioSynth.Wave.Saw);
                    AudioSynth.LowPass(b, 5200f);
                    Ring(b, 0.03f, 1480f, 0.15f, 0.4f);
                    break;
                case Clip.VoidFast:
                    b = AudioSynth.Buf(0.6f);
                    AudioSynth.Noise(b, 0f, 0.16f, 0.42f, 0.13f, 0.02f, 1500f, 260f, 81, 0.3f);
                    AudioSynth.Tone(b, 0.10f, 0.34f, 420f, 74f, 0.6f, 0.004f, 0.11f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.10f, 0.34f, 212f, 55f, 0.3f, 0.004f, 0.12f, AudioSynth.Wave.Triangle);
                    AudioSynth.LowPass(b, 3000f);
                    Ring(b, 0.12f, 740f, 0.14f, 0.24f);
                    break;
                case Clip.VoidHeavy:
                    b = AudioSynth.Buf(1.4f);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.45f, 0.42f, 0.04f, 900f, 90f, 91, 0.5f);
                    AudioSynth.Tone(b, 0.1f, 1.2f, 110f, 32f, 0.7f, 0.2f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.1f, 1.2f, 113f, 34f, 0.5f, 0.2f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 1500f);
                    Ring(b, 0.4f, 587f, 0.16f, 0.45f);
                    break;
                case Clip.GlassFast:
                    b = AudioSynth.Buf(0.6f);
                    for (int i = 0; i < 5; i++) AudioSynth.Tone(b, i * 0.020f, 0.32f, 2093f + i * 331f, 2093f + i * 331f, 0.24f, 0.001f, 0.07f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.09f, 0.5f, 0.001f, 0.025f, 0f, 4200f, 101);
                    AudioSynth.Tone(b, 0f, 0.14f, 520f, 1240f, 0.2f, 0.004f, 0.05f, AudioSynth.Wave.Triangle);
                    AudioSynth.Echo(b, 0.06f, 0.22f, 2);
                    break;
                case Clip.GlassHeavy:
                    b = AudioSynth.Buf(1.3f);
                    AudioSynth.Noise(b, 0f, 0.12f, 0.6f, 0.001f, 0.03f, 900f, 90f, 111, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.5f, 146f, 110f, 0.45f, 0.003f, 0.16f, AudioSynth.Wave.Triangle);
                    for (int i = 0; i < 9; i++) AudioSynth.Tone(b, 0.03f + i * 0.045f, 0.6f, 1175f + i * 196f, 1175f + i * 196f, 0.17f, 0.001f, 0.15f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.05f, 0.5f, 0.2f, 0.01f, 0.18f, 0f, 5200f, 112);
                    AudioSynth.Echo(b, 0.11f, 0.25f, 3);
                    break;
                case Clip.CinderHit:
                    b = AudioSynth.Buf(1.8f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.9f, 0.0005f, 0.02f, 0f, 900f, 121);
                    AudioSynth.Tone(b, 0f, 0.7f, 120f, 30f, 0.95f, 0.002f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 1.6f, 0.6f, 0.004f, 0.42f, 900f, 50f, 122, 0.7f);
                    AudioSynth.Drive(b, 1.8f);
                    AudioSynth.LowPass(b, 5200f);
                    Ring(b, 0.03f, 880f, 0.16f, 0.5f);
                    break;
                case Clip.DashRing:
                    b = AudioSynth.Buf(0.8f);
                    AudioSynth.Noise(b, 0f, 0.06f, 0.8f, 0.0005f, 0.018f, 0f, 1500f, 131);
                    AudioSynth.Tone(b, 0f, 0.4f, 210f, 48f, 0.7f, 0.002f, 0.14f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 5; i++) AudioSynth.Noise(b, 0.06f + i * 0.055f, 0.03f, 0.35f, 0.0005f, 0.012f, 0f, 3000f, 132 + i);
                    AudioSynth.LowPass(b, 6500f);
                    Ring(b, 0.01f, 1568f, 0.12f, 0.25f);
                    break;
                case Clip.DartHit:
                    b = AudioSynth.Buf(0.4f);
                    AudioSynth.Tone(b, 0f, 0.22f, 330f, 62f, 0.8f, 0.001f, 0.06f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.08f, 0.35f, 0.001f, 0.02f, 1600f, 200f, 141, 0.3f);
                    AudioSynth.LowPass(b, 3200f);
                    Ring(b, 0.005f, 831f, 0.12f, 0.15f);
                    break;
                case Clip.NeedleHit:
                    b = AudioSynth.Buf(0.35f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.6f, 0.0005f, 0.008f, 0f, 5000f, 151);
                    AudioSynth.Tone(b, 0f, 0.3f, 3136f, 3136f, 0.35f, 0.0005f, 0.07f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.25f, 4435f, 4435f, 0.2f, 0.0005f, 0.05f, AudioSynth.Wave.Sine);
                    break;
                default:
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.55f, 0.0005f, 0.014f, 0f, 1500f, 161);
                    AudioSynth.Tone(b, 0f, 0.18f, 190f, 90f, 0.5f, 0.001f, 0.05f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.004f, 0.4f, 1865f, 1865f, 0.3f, 0.0005f, 0.10f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.008f, 0.35f, 2794f, 2794f, 0.2f, 0.0005f, 0.08f, AudioSynth.Wave.Sine);
                    break;
            }
            // The last 30 ms fade out, so no sound ends with a click.
            int tail = Mathf.Min(b.Length, (int)(0.03f * AudioSynth.Rate));
            for (int i = 0; i < tail; i++) b[b.Length - 1 - i] *= i / (float)tail;
            AudioSynth.Normalize(b, 0.85f);
            return b;
        }

        /// <summary>The struck crystal in every power: a root, a fifth and an octave that fade at their own pace.</summary>
        private static void Ring(float[] b, float start, float hz, float amp, float decay)
        {
            AudioSynth.Tone(b, start, decay * 3f, hz, hz, amp, 0.001f, decay, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, start, decay * 2.4f, hz * 1.498f, hz * 1.498f, amp * 0.6f, 0.001f, decay * 0.75f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, start, decay * 1.8f, hz * 2.756f, hz * 2.756f, amp * 0.35f, 0.001f, decay * 0.5f, AudioSynth.Wave.Sine);
        }
    }
}
