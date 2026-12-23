using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of a pet in a fight, synthesized like every sound in the game (no audio files): the leap, the bite, one
    /// strike per crystal heart (fire, lightning, pull, frost), the warden's slam, the Link Strike, the strike of Malik and
    /// the pet together, a heart being set and the link meter filling up. Clips are made once at boot; one-shots play from a
    /// small pool of 3D sources at the player's sound effects volume.
    /// </summary>
    public static class PetSounds
    {
        /// <summary>Every clip.</summary>
        public enum Clip { Leap, Bite, StrikeEmber, StrikeStorm, StrikeVoid, StrikeGlass, Slam, Link, Together, HeartSet, LinkFull, Count }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>True once the clips and the pool exist.</summary>
        public static bool Ready { get { return _clips != null && _pool != null; } }

        /// <summary>Forgets the clips and the pool.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>The strike of a heart.</summary>
        public static Clip StrikeOf(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return Clip.StrikeEmber;
                case WarFamily.Storm: return Clip.StrikeStorm;
                case WarFamily.Void: return Clip.StrikeVoid;
                default: return Clip.StrikeGlass;
            }
        }

        /// <summary>Builds every clip and the source pool under parent (once, when the bonds start).</summary>
        public static void Init(Transform parent)
        {
            if (Ready) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = Make((Clip)i);
                AudioClip c = AudioClip.Create("Pet " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                c.SetData(data, 0);
                clips[i] = c;
            }
            AudioSource[] pool = new AudioSource[6];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Pet Sound " + i);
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
        public static void Play(Clip c, Vector3 pos, float volume, float pitch) { Start(c, pos, volume, pitch, 1f); }

        /// <summary>A one-shot in the ear (menus, the heart wheel).</summary>
        public static void Play2D(Clip c, float volume, float pitch) { Start(c, Vector3.zero, volume, pitch, 0f); }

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
            s.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            s.spatialBlend = blend;
            s.minDistance = 4f;
            s.maxDistance = 60f;
            s.Play();
        }

        // ================================================================== recipes (pure float maths, tested offline)

        /// <summary>The samples of one clip: a sharp start, a body, a tail and a crystal ring where it fits.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Leap:
                    b = AudioSynth.Buf(0.55f);
                    AudioSynth.Noise(b, 0f, 0.42f, 0.5f, 0.12f, 0.14f, 1900f, 260f, 811, 0.2f);
                    AudioSynth.Tone(b, 0f, 0.20f, 620f, 980f, 0.22f, 0.01f, 0.08f, AudioSynth.Wave.Triangle, 26f, 40f);
                    AudioSynth.Tone(b, 0.02f, 0.10f, 120f, 70f, 0.4f, 0.002f, 0.04f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Bite:
                    b = AudioSynth.Buf(0.34f);
                    AudioSynth.Noise(b, 0f, 0.025f, 1f, 0f, 0.008f, 0f, 1800f, 812, 0f);
                    AudioSynth.Noise(b, 0.03f, 0.07f, 0.7f, 0f, 0.03f, 1500f, 220f, 813, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.16f, 210f, 80f, 0.75f, 0.001f, 0.06f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.6f);
                    break;
                case Clip.StrikeEmber:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.9f, 0.85f, 0.004f, 0.28f, 1500f, 90f, 821, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.5f, 150f, 52f, 0.7f, 0.002f, 0.18f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, 0.12f + i * 0.11f, 0.03f, 0.34f, 0f, 0.012f, 0f, 2600f, 830 + i, 0f);
                    Ring(b, 1174f, 0.10f, 0.35f);
                    break;
                case Clip.StrikeStorm:
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Noise(b, 0f, 0.05f, 1f, 0f, 0.016f, 0f, 2400f, 841, 0f);
                    AudioSynth.Tone(b, 0f, 0.34f, 1500f, 180f, 0.42f, 0.001f, 0.10f, AudioSynth.Wave.Saw, 58f, 160f);
                    for (int i = 0; i < 5; i++) AudioSynth.Noise(b, 0.07f + i * 0.075f, 0.035f, 0.5f - i * 0.07f, 0f, 0.012f, 0f, 3200f, 850 + i, 0f);
                    AudioSynth.Tone(b, 0f, 0.3f, 96f, 48f, 0.5f, 0.002f, 0.1f, AudioSynth.Wave.Sine);
                    Ring(b, 1760f, 0.12f, 0.3f);
                    AudioSynth.Echo(b, 0.09f, 0.28f, 2);
                    break;
                case Clip.StrikeVoid:
                    b = AudioSynth.Buf(1.2f);
                    AudioSynth.Tone(b, 0f, 1.0f, 46f, 92f, 0.85f, 0.12f, 0.3f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.9f, 49f, 97f, 0.5f, 0.12f, 0.3f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.4f, 0.45f, 0.3f, 0.05f, 900f, 120f, 861, 0.5f);
                    AudioSynth.Tone(b, 0.38f, 0.4f, 160f, 40f, 0.7f, 0.002f, 0.14f, AudioSynth.Wave.Triangle);
                    Ring(b, 987f, 0.11f, 0.5f);
                    AudioSynth.LowPass(b, 4200f);
                    break;
                case Clip.StrikeGlass:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.9f, 0f, 0.01f, 0f, 3000f, 871, 0f);
                    for (int i = 0; i < 7; i++) AudioSynth.Tone(b, i * 0.035f, 0.55f, 1568f + (i * 419) % 1900, 1540f + (i * 419) % 1900, 0.2f, 0.001f, 0.13f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.2f, 240f, 90f, 0.5f, 0.001f, 0.07f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.05f, 0.7f, 0.12f, 0.1f, 0.3f, 6500f, 2600f, 872, 0f);
                    AudioSynth.Echo(b, 0.12f, 0.3f, 2);
                    break;
                case Clip.Slam:
                    b = AudioSynth.Buf(1.0f);
                    AudioSynth.Tone(b, 0f, 0.7f, 92f, 34f, 1f, 0.001f, 0.22f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.35f, 0.8f, 0f, 0.09f, 1300f, 60f, 881, 0.4f);
                    AudioSynth.Noise(b, 0.10f, 0.7f, 0.25f, 0.02f, 0.22f, 700f, 100f, 882, 0.5f);
                    AudioSynth.Drive(b, 1.5f);
                    break;
                case Clip.Link:
                    b = AudioSynth.Buf(1.5f);
                    AudioSynth.Tone(b, 0f, 0.6f, 128f, 44f, 0.85f, 0.001f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.4f, 0.7f, 0f, 0.1f, 2600f, 90f, 891, 0.2f);
                    AudioSynth.Tone(b, 0.02f, 0.9f, 784f, 784f, 0.26f, 0.002f, 0.3f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.08f, 1.0f, 1175f, 1175f, 0.24f, 0.002f, 0.32f, AudioSynth.Wave.Triangle);
                    Ring(b, 2349f, 0.14f, 0.45f);
                    AudioSynth.Echo(b, 0.14f, 0.3f, 3);
                    break;
                case Clip.Together:
                    b = AudioSynth.Buf(2.8f);
                    AudioSynth.Noise(b, 0f, 0.22f, 0.5f, 0.18f, 0.02f, 5200f, 600f, 901, 0f);
                    AudioSynth.Tone(b, 0.20f, 2.0f, 74f, 27f, 1f, 0.002f, 0.6f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.20f, 1.5f, 0.9f, 0f, 0.36f, 1500f, 40f, 902, 0.5f);
                    for (int i = 0; i < 10; i++) AudioSynth.Tone(b, 0.24f + i * 0.09f, 0.8f, 880f * (1f + (i % 5) * 0.25f), 870f * (1f + (i % 5) * 0.25f), 0.13f, 0.002f, 0.22f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.3f);
                    AudioSynth.Echo(b, 0.23f, 0.34f, 3);
                    break;
                case Clip.HeartSet:
                    b = AudioSynth.Buf(1.3f);
                    AudioSynth.Tone(b, 0f, 0.8f, 659f, 659f, 0.3f, 0.004f, 0.25f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.09f, 0.9f, 988f, 988f, 0.3f, 0.004f, 0.28f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.18f, 1.0f, 1319f, 1319f, 0.28f, 0.004f, 0.32f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.25f, 98f, 65f, 0.4f, 0.003f, 0.09f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.13f, 0.3f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(1.2f);
                    for (int i = 0; i < 4; i++) AudioSynth.Tone(b, i * 0.07f, 0.7f, 784f * Mathf.Pow(2f, i * 5f / 12f), 784f * Mathf.Pow(2f, i * 5f / 12f), 0.24f, 0.003f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.11f, 0.35f, 3);
                    break;
            }
            AudioSynth.Normalize(b, c == Clip.Together || c == Clip.Slam ? 0.95f : 0.85f);
            return b;
        }

        /// <summary>A crystal ringing over the hit: three thin partials that fade on their own.</summary>
        private static void Ring(float[] b, float hz, float amp, float seconds)
        {
            AudioSynth.Tone(b, 0.01f, seconds * 2.2f, hz, hz, amp, 0.002f, seconds, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, 0.02f, seconds * 1.8f, hz * 1.506f, hz * 1.506f, amp * 0.6f, 0.002f, seconds * 0.7f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, 0.03f, seconds * 1.4f, hz * 2.244f, hz * 2.244f, amp * 0.4f, 0.002f, seconds * 0.5f, AudioSynth.Wave.Sine);
        }
    }
}
