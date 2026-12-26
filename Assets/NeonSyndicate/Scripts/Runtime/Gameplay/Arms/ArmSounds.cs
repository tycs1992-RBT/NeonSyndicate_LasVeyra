using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the arm weapons, synthesized like every sound in the game: crystal growing out of the bracer, the burning
    /// cut, thunder with its charge, the heavy fist, and the ice of the shield. Every hit has a sharp start, a body and a tail.
    /// </summary>
    public static class ArmSounds
    {
        /// <summary>Every clip.</summary>
        public enum Clip
        {
            Grow, Fold, Slash, SlashHeavy, Burn, Charge, Bolt, BigBolt, Lunge, Punch, Slam, Wall, ShieldUp, ShieldHit, Reflect, Throw, Shatter, Catch, Denied, Tick, Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static AudioSource _charge;
        private static int _next;

        /// <summary>True once the clips are made.</summary>
        public static bool Ready { get { return _clips != null && _pool != null; } }

        /// <summary>Forgets clips and sources (they went with the scene).</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _charge = null;
            _next = 0;
        }

        /// <summary>Makes every clip and the pool of sources under a parent, once.</summary>
        public static void Init(Transform parent)
        {
            if (Ready) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                Clip id = (Clip)i;
                clips[i] = RecordedSounds.ClipOrMade("Arm " + id, () => Make(id));
            }
            AudioSource[] pool = new AudioSource[10];
            for (int i = 0; i < pool.Length; i++) pool[i] = Source(parent, "Arm Sound " + i);
            _charge = Source(parent, "Arm Charge");
            _clips = clips;
            _pool = pool;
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
            s.minDistance = 4f;
            return s;
        }

        /// <summary>Plays a clip at a point in the world.</summary>
        public static void Play(Clip c, Vector3 at, float volume, float pitch = 1f, float far = 60f)
        {
            if (!Ready) return;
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
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.maxDistance = far;
            RecordedSounds.Dress(s);
            s.Play();
        }

        /// <summary>One sound of a form: two clips at their own pitch, played together.</summary>
        public struct FormSound
        {
            public Clip A, B;
            public float PitchA, PitchB;
        }

        private static FormSound S(Clip a, float pa, Clip b, float pb) { return new FormSound { A = a, B = b, PitchA = pa, PitchB = pb }; }

        /// <summary>Four sounds for each of the twelve forms (light hit, big hit, far move, special), mixed from the clips above.</summary>
        private static readonly FormSound[] Forms =
        {
            S(Clip.Slash, 1.05f, Clip.Count, 1f), S(Clip.SlashHeavy, 0.95f, Clip.Count, 1f), S(Clip.SlashHeavy, 1f, Clip.Count, 1f), S(Clip.Burn, 1.1f, Clip.SlashHeavy, 0.85f),
            S(Clip.Bolt, 1.35f, Clip.Count, 1f), S(Clip.BigBolt, 1.25f, Clip.Count, 1f), S(Clip.Bolt, 1.06f, Clip.Count, 1f), S(Clip.BigBolt, 1.18f, Clip.Count, 1f),
            S(Clip.Lunge, 1.18f, Clip.Count, 1f), S(Clip.Punch, 0.9f, Clip.Count, 1f), S(Clip.Lunge, 1f, Clip.Count, 1f), S(Clip.Slam, 1f, Clip.Count, 1f),
            S(Clip.Throw, 1.22f, Clip.Count, 1f), S(Clip.Reflect, 0.95f, Clip.Count, 1f), S(Clip.Throw, 1f, Clip.Count, 1f), S(Clip.Shatter, 1.12f, Clip.Count, 1f),
            S(Clip.Slash, 1.5f, Clip.Tick, 0.9f), S(Clip.Slash, 1.3f, Clip.Burn, 1.4f), S(Clip.Lunge, 1.5f, Clip.Slash, 1.4f), S(Clip.Burn, 1.3f, Clip.SlashHeavy, 1.2f),
            S(Clip.Bolt, 1.7f, Clip.Throw, 1.5f), S(Clip.Bolt, 1.2f, Clip.SlashHeavy, 1.3f), S(Clip.Throw, 1.3f, Clip.Bolt, 1.5f), S(Clip.BigBolt, 1.4f, Clip.Reflect, 1.3f),
            S(Clip.SlashHeavy, 1.25f, Clip.Lunge, 0.9f), S(Clip.SlashHeavy, 0.8f, Clip.Punch, 0.75f), S(Clip.Lunge, 0.8f, Clip.SlashHeavy, 0.9f), S(Clip.Slam, 1.15f, Clip.SlashHeavy, 0.7f),
            S(Clip.Throw, 1.6f, Clip.ShieldHit, 1.4f), S(Clip.Reflect, 1.2f, Clip.Throw, 0.9f), S(Clip.Throw, 1.9f, Clip.Tick, 1.2f), S(Clip.Shatter, 1.3f, Clip.Throw, 0.8f),
            S(Clip.SlashHeavy, 0.7f, Clip.Punch, 1.1f), S(Clip.Slam, 0.9f, Clip.Burn, 0.8f), S(Clip.Slam, 0.8f, Clip.Burn, 0.9f), S(Clip.Slam, 0.7f, Clip.Wall, 0.8f),
            S(Clip.Bolt, 1.5f, Clip.Slash, 1.3f), S(Clip.BigBolt, 1.35f, Clip.Slash, 0.9f), S(Clip.Throw, 0.8f, Clip.Bolt, 1.25f), S(Clip.BigBolt, 0.9f, Clip.Wall, 1.2f),
            S(Clip.Lunge, 1.3f, Clip.ShieldHit, 0.6f), S(Clip.Punch, 1.05f, Clip.Wall, 1f), S(Clip.Throw, 0.6f, Clip.Wall, 1.3f), S(Clip.Slam, 1.05f, Clip.Wall, 0.7f),
            S(Clip.Throw, 1.45f, Clip.Catch, 1.3f), S(Clip.Reflect, 1.15f, Clip.Slash, 1.4f), S(Clip.Throw, 1.2f, Clip.Catch, 0.9f), S(Clip.Reflect, 0.85f, Clip.ShieldUp, 1.2f)
        };

        /// <summary>The recipe of a form's sound: what is 0 for a light hit, 1 for a big hit, 2 for the far move, 3 for the special.</summary>
        public static FormSound Recipe(ArmKind k, int what)
        {
            return Forms[Mathf.Clamp((int)k, 0, GauntletRules.Forms - 1) * 4 + Mathf.Clamp(what, 0, 3)];
        }

        /// <summary>Plays a sound of a form (see Recipe).</summary>
        public static void Form(ArmKind k, int what, Vector3 at, float volume)
        {
            FormSound s = Recipe(k, what);
            float wobble = what == 0 ? Random.Range(0.96f, 1.06f) : 1f;
            Play(s.A, at, volume, s.PitchA * wobble, what >= 2 ? 90f : 60f);
            if (s.B != Clip.Count) Play(s.B, at, volume * 0.6f, s.PitchB * wobble, 60f);
        }

        /// <summary>The rising hum while the cannon charges; it follows the arm until it is stopped.</summary>
        public static void Charging(bool on, Vector3 at)
        {
            if (!Ready || _charge == null) return;
            _charge.transform.position = at;
            if (on == _charge.isPlaying) return;
            if (!on) { _charge.Stop(); return; }
            _charge.clip = _clips[(int)Clip.Charge];
            _charge.volume = 0.55f * Settings.SfxVolume * RecordedSounds.LevelOf(_charge.clip);
            _charge.maxDistance = 40f;
            _charge.Play();
        }

        /// <summary>The recipe of a clip (plain maths).</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Grow:
                    b = AudioSynth.Buf(0.55f);
                    for (int i = 0; i < 9; i++) AudioSynth.Noise(b, i * 0.028f, 0.035f, 0.55f - i * 0.03f, 0.001f, 0.012f, 7000f, 900f + i * 260f, 700 + i, 0f);
                    AudioSynth.Tone(b, 0f, 0.30f, 180f, 640f, 0.22f, 0.01f, 0.12f, AudioSynth.Wave.Triangle);
                    Ring(b, 0.20f, 1760f, 0.16f);
                    break;
                case Clip.Fold:
                    b = AudioSynth.Buf(0.45f);
                    for (int i = 0; i < 7; i++) AudioSynth.Noise(b, i * 0.036f, 0.03f, 0.35f - i * 0.03f, 0.001f, 0.010f, 5200f, 2400f - i * 240f, 730 + i, 0f);
                    AudioSynth.Tone(b, 0f, 0.32f, 520f, 170f, 0.16f, 0.01f, 0.12f, AudioSynth.Wave.Triangle);
                    break;
                case Clip.Slash:
                    b = AudioSynth.Buf(0.50f);
                    AudioSynth.Noise(b, 0f, 0.26f, 0.75f, 0.045f, 0.07f, 5200f, 500f, 41, 0.2f);
                    AudioSynth.Noise(b, 0.05f, 0.40f, 0.35f, 0.03f, 0.13f, 1500f, 120f, 42, 0.6f);
                    AudioSynth.Tone(b, 0.04f, 0.18f, 420f, 170f, 0.20f, 0.02f, 0.06f, AudioSynth.Wave.Saw);
                    Ring(b, 0.07f, 1318f, 0.10f);
                    break;
                case Clip.SlashHeavy:
                    b = AudioSynth.Buf(0.85f);
                    AudioSynth.Noise(b, 0f, 0.34f, 0.85f, 0.08f, 0.09f, 4200f, 300f, 43, 0.3f);
                    AudioSynth.Tone(b, 0.10f, 0.45f, 150f, 48f, 0.62f, 0.004f, 0.15f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.10f, 0.65f, 0.50f, 0.004f, 0.20f, 1900f, 90f, 44, 0.7f);
                    Ring(b, 0.11f, 1046f, 0.12f);
                    AudioSynth.Drive(b, 1.6f);
                    break;
                case Clip.Burn:
                    b = AudioSynth.Buf(0.80f);
                    AudioSynth.Noise(b, 0f, 0.75f, 0.60f, 0.05f, 0.24f, 1300f, 110f, 45, 0.7f);
                    for (int i = 0; i < 8; i++) AudioSynth.Noise(b, 0.05f + i * 0.07f, 0.02f, 0.40f, 0.001f, 0.006f, 0f, 2200f, 460 + i, 0f);
                    break;
                case Clip.Charge:
                    b = AudioSynth.Buf(5f);
                    AudioSynth.Tone(b, 0f, 1.2f, 90f, 330f, 0.30f, 0.05f, 0f, AudioSynth.Wave.Saw, 11f, 0.02f);
                    AudioSynth.Tone(b, 0f, 1.2f, 360f, 1320f, 0.14f, 0.10f, 0f, AudioSynth.Wave.Sine, 17f, 0.012f);
                    AudioSynth.Tone(b, 1.2f, 3.8f, 330f, 334f, 0.30f, 0.01f, 0f, AudioSynth.Wave.Saw, 13f, 0.018f);
                    AudioSynth.Tone(b, 1.2f, 3.8f, 1320f, 1330f, 0.12f, 0.01f, 0f, AudioSynth.Wave.Sine, 19f, 0.01f);
                    for (int i = 0; i < 26; i++) AudioSynth.Noise(b, 0.15f + i * (i < 8 ? 0.13f : 0.18f), 0.03f, 0.16f + 0.012f * Mathf.Min(i, 10), 0.001f, 0.010f, 0f, 3200f, 500 + i, 0f);
                    AudioSynth.LowPass(b, 5200f);
                    break;
                case Clip.Bolt:
                    b = AudioSynth.Buf(0.55f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.95f, 0.0005f, 0.012f, 0f, 1500f, 51, 0f);
                    AudioSynth.Tone(b, 0f, 0.20f, 1900f, 240f, 0.45f, 0.001f, 0.05f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0.02f, 0.42f, 0.32f, 0.002f, 0.11f, 4200f, 400f, 52, 0.2f);
                    Ring(b, 0.02f, 1976f, 0.10f);
                    break;
                case Clip.BigBolt:
                    b = AudioSynth.Buf(1.9f);
                    AudioSynth.Noise(b, 0f, 0.09f, 1f, 0.0005f, 0.022f, 0f, 900f, 53, 0f);
                    AudioSynth.Tone(b, 0f, 0.30f, 1500f, 120f, 0.55f, 0.001f, 0.09f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, 0.01f, 0.80f, 78f, 36f, 0.80f, 0.003f, 0.26f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.04f, 1.7f, 0.55f, 0.01f, 0.45f, 900f, 60f, 54, 0.7f);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, 0.10f + i * 0.09f, 0.03f, 0.42f - i * 0.05f, 0.0005f, 0.009f, 0f, 2600f, 560 + i, 0f);
                    AudioSynth.Drive(b, 1.8f);
                    break;
                case Clip.Lunge:
                    b = AudioSynth.Buf(0.50f);
                    AudioSynth.Noise(b, 0f, 0.42f, 0.65f, 0.09f, 0.11f, 1700f, 90f, 61, 0.5f);
                    AudioSynth.Tone(b, 0f, 0.36f, 52f, 118f, 0.55f, 0.06f, 0.10f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Punch:
                    b = AudioSynth.Buf(0.95f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.95f, 0.0005f, 0.014f, 3800f, 300f, 62, 0f);
                    AudioSynth.Tone(b, 0f, 0.55f, 128f, 34f, 0.95f, 0.001f, 0.17f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.01f, 0.40f, 0.42f, 0.002f, 0.10f, 1100f, 80f, 63, 0.7f);
                    AudioSynth.Tone(b, 0.03f, 0.80f, 61f, 57f, 0.28f, 0.02f, 0.30f, AudioSynth.Wave.Triangle);
                    Ring(b, 0.03f, 784f, 0.09f);
                    AudioSynth.Drive(b, 2f);
                    break;
                case Clip.Slam:
                    b = AudioSynth.Buf(1.6f);
                    AudioSynth.Noise(b, 0f, 0.07f, 1f, 0.0005f, 0.02f, 2600f, 120f, 64, 0.2f);
                    AudioSynth.Tone(b, 0f, 0.95f, 96f, 27f, 1f, 0.001f, 0.30f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.03f, 1.1f, 0.50f, 0.005f, 0.30f, 700f, 50f, 65, 0.8f);
                    AudioSynth.Tone(b, 0.10f, 1.2f, 330f, 82f, 0.16f, 0.25f, 0.35f, AudioSynth.Wave.Sine, 5f, 0.05f);
                    AudioSynth.Drive(b, 2f);
                    break;
                case Clip.Wall:
                    b = AudioSynth.Buf(0.80f);
                    AudioSynth.Noise(b, 0f, 0.06f, 0.95f, 0.0005f, 0.018f, 3000f, 200f, 66, 0.1f);
                    AudioSynth.Tone(b, 0f, 0.35f, 104f, 44f, 0.80f, 0.001f, 0.11f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, 0.08f + i * 0.07f, 0.04f, 0.26f - i * 0.03f, 0.001f, 0.014f, 2400f, 500f, 670 + i, 0.2f);
                    break;
                case Clip.ShieldUp:
                    b = AudioSynth.Buf(0.90f);
                    for (int i = 0; i < 7; i++) AudioSynth.Noise(b, i * 0.030f, 0.03f, 0.40f, 0.0005f, 0.010f, 0f, 2600f + i * 300f, 710 + i, 0f);
                    AudioSynth.Tone(b, 0.02f, 0.26f, 300f, 880f, 0.18f, 0.02f, 0.10f, AudioSynth.Wave.Triangle);
                    Ring(b, 0.19f, 2093f, 0.24f);
                    AudioSynth.Echo(b, 0.09f, 0.25f, 2);
                    break;
                case Clip.ShieldHit:
                    b = AudioSynth.Buf(0.50f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.80f, 0.0005f, 0.009f, 0f, 1800f, 72, 0f);
                    AudioSynth.Tone(b, 0f, 0.14f, 240f, 130f, 0.50f, 0.001f, 0.04f, AudioSynth.Wave.Sine);
                    Ring(b, 0.004f, 2637f, 0.20f);
                    break;
                case Clip.Reflect:
                    b = AudioSynth.Buf(1.2f);
                    AudioSynth.Noise(b, 0f, 0.04f, 0.95f, 0.0005f, 0.010f, 0f, 1400f, 73, 0f);
                    AudioSynth.Tone(b, 0f, 0.20f, 190f, 90f, 0.60f, 0.001f, 0.06f, AudioSynth.Wave.Sine);
                    Ring(b, 0f, 1568f, 0.36f);
                    Ring(b, 0.05f, 3136f, 0.20f);
                    AudioSynth.Echo(b, 0.10f, 0.30f, 3);
                    break;
                case Clip.Throw:
                    b = AudioSynth.Buf(0.70f);
                    AudioSynth.Noise(b, 0f, 0.55f, 0.45f, 0.05f, 0.18f, 6000f, 1200f, 74, 0f);
                    AudioSynth.Tone(b, 0f, 0.62f, 620f, 940f, 0.22f, 0.02f, 0.22f, AudioSynth.Wave.Sine, 24f, 0.05f);
                    Ring(b, 0.01f, 2093f, 0.12f);
                    break;
                case Clip.Shatter:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.08f, 0.95f, 0.0005f, 0.022f, 0f, 1500f, 75, 0f);
                    for (int i = 0; i < 16; i++) AudioSynth.Tone(b, 0.01f + i * 0.036f, 0.16f, 1900f + (i * 733 % 2600), 1900f + (i * 733 % 2600), 0.26f - i * 0.012f, 0.0005f, 0.035f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.04f, 0.70f, 0.25f, 0.002f, 0.18f, 0f, 3400f, 76, 0f);
                    break;
                case Clip.Catch:
                    b = AudioSynth.Buf(0.50f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.55f, 0.0005f, 0.009f, 5000f, 900f, 77, 0f);
                    Ring(b, 0f, 1760f, 0.20f);
                    Ring(b, 0.06f, 2637f, 0.16f);
                    break;
                case Clip.Denied:
                    b = AudioSynth.Buf(0.22f);
                    AudioSynth.Tone(b, 0f, 0.09f, 196f, 180f, 0.40f, 0.002f, 0.03f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.09f, 0.12f, 147f, 138f, 0.40f, 0.002f, 0.04f, AudioSynth.Wave.Triangle);
                    break;
                default:
                    b = AudioSynth.Buf(0.10f);
                    AudioSynth.Tone(b, 0f, 0.07f, 1480f, 1480f, 0.35f, 0.0005f, 0.018f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.012f, 0.30f, 0.0005f, 0.003f, 0f, 3000f, 79, 0f);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }

        /// <summary>The ring of struck crystal: three partials that are not quite in tune.</summary>
        private static void Ring(float[] b, float at, float hz, float loud)
        {
            AudioSynth.Tone(b, at, 0.60f, hz, hz, loud, 0.0008f, 0.17f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, 0.42f, hz * 1.506f, hz * 1.506f, loud * 0.55f, 0.0008f, 0.11f, AudioSynth.Wave.Sine);
            AudioSynth.Tone(b, at, 0.26f, hz * 2.74f, hz * 2.74f, loud * 0.30f, 0.0008f, 0.06f, AudioSynth.Wave.Sine);
        }
    }
}
