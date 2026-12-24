using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the later Strains, synthesized like every sound in the game: a glass ping that passes a hit on,
    /// a shard that leaves the ward and one that lands, the Roc's second strike, a decoy that stands up and bursts, and the
    /// tide. Each has a sharp start, a body, a tail and a crystal ring. One-shots play from a small pool of 3D sources.
    /// The clips of the battle Strains (StrainSounds.Battle.cs) are made when their Strain first sits in a socket.
    /// </summary>
    public static partial class StrainSounds
    {
        /// <summary>Every sound of the later Strains.</summary>
        public enum Clip
        {
            Mirror, FlareThrow, FlareHit, TwinRoc, DecoyRise, DecoyBurst, Tide, CoreRise,
            RingRise, KilnBurst, Current, SplitThrow, SplitHit, StoneFall, Toll, GlassBurst, Kin, Count
        }

        /// <summary>The first clip that belongs to a Strain of the battle.</summary>
        public const Clip FirstOfBattle = Clip.RingRise;

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>True once the clips are made and can be played.</summary>
        public static bool Ready { get { return _clips != null && _pool != null; } }

        /// <summary>Forgets the clips and sources (Enter Play Mode without a domain reload).</summary>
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
            for (int i = 0; i < (int)FirstOfBattle; i++) clips[i] = Build((Clip)i);
            AudioSource[] pool = new AudioSource[5];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Strain Sound " + i);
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

        private static AudioClip Build(Clip c)
        {
            float[] data = Make(c);
            AudioClip clip = AudioClip.Create("Strain " + c, data.Length, 1, AudioSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Makes a clip before it is needed, so nothing is built in the middle of a fight.</summary>
        public static void Warm(Clip c)
        {
            if (Ready && _clips[(int)c] == null) _clips[(int)c] = Build(c);
        }

        /// <summary>A one-shot at a point in the world.</summary>
        public static void Play(Clip c, Vector3 at, float volume, float pitch, float maxDistance)
        {
            if (!Ready) return;
            AudioSource s = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o != null && !o.isPlaying) { s = o; _next = (_next + i + 1) % _pool.Length; break; }
            }
            if (s == null) { s = _pool[_next]; _next = (_next + 1) % _pool.Length; }
            if (s == null) return;
            Warm(c);
            s.transform.position = at;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.spatialBlend = 1f;
            s.minDistance = 4f;
            s.maxDistance = maxDistance;
            s.Play();
        }

        /// <summary>One clip as plain numbers (pure float maths, tested offline).</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Mirror:
                    b = AudioSynth.Buf(0.7f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.5f, 0f, 0.012f, 0f, 4200f, 211, 0f);
                    AudioSynth.Tone(b, 0f, 0.6f, 2217f, 2160f, 0.4f, 0.001f, 0.14f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.045f, 0.55f, 3322f, 3300f, 0.28f, 0.001f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.25f, 740f, 690f, 0.18f, 0.002f, 0.08f, AudioSynth.Wave.Triangle);
                    AudioSynth.Echo(b, 0.07f, 0.3f, 2);
                    break;
                case Clip.FlareThrow:
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.8f, 0f, 0.02f, 0f, 1800f, 223, 0f);
                    AudioSynth.Tone(b, 0f, 0.4f, 300f, 1100f, 0.45f, 0.004f, 0.16f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0.02f, 0.7f, 0.5f, 0.02f, 0.22f, 4200f, 500f, 227, 0.3f);
                    AudioSynth.Tone(b, 0.03f, 0.7f, 1568f, 1568f, 0.16f, 0.002f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 6500f);
                    break;
                case Clip.FlareHit:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.1f, 1f, 0f, 0.035f, 0f, 700f, 229, 0f);
                    AudioSynth.Tone(b, 0f, 0.5f, 150f, 55f, 0.7f, 0.002f, 0.18f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.04f, 0.9f, 0.5f, 0.01f, 0.3f, 2800f, 200f, 233, 0.4f);
                    AudioSynth.Tone(b, 0.02f, 0.8f, 1318f, 1300f, 0.2f, 0.001f, 0.25f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.2f);
                    break;
                case Clip.TwinRoc:
                    b = AudioSynth.Buf(2.6f);
                    // The wings close, then the bolt cracks and rolls away.
                    AudioSynth.Noise(b, 0f, 0.35f, 0.5f, 0.2f, 0.1f, 1600f, 200f, 239, 0.4f);
                    AudioSynth.Noise(b, 0.3f, 0.12f, 1f, 0f, 0.04f, 0f, 1500f, 241, 0f);
                    AudioSynth.Tone(b, 0.3f, 0.5f, 2400f, 300f, 0.35f, 0.001f, 0.12f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, 0.31f, 1.6f, 78f, 32f, 0.9f, 0.003f, 0.5f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.36f, 2f, 0.45f, 0.02f, 0.6f, 900f, 60f, 251, 0.6f);
                    AudioSynth.Tone(b, 0.34f, 1.6f, 1760f, 1740f, 0.14f, 0.002f, 0.5f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.19f, 0.32f, 3);
                    break;
                case Clip.DecoyRise:
                    b = AudioSynth.Buf(1.3f);
                    AudioSynth.Noise(b, 0f, 0.04f, 0.4f, 0f, 0.02f, 0f, 2600f, 257, 0f);
                    AudioSynth.Tone(b, 0f, 1.1f, 196f, 294f, 0.4f, 0.08f, 0.35f, AudioSynth.Wave.Triangle, 6f, 5f);
                    AudioSynth.Tone(b, 0.05f, 1.1f, 988f, 1480f, 0.2f, 0.05f, 0.35f, AudioSynth.Wave.Sine, 7f, 12f);
                    AudioSynth.Echo(b, 0.09f, 0.4f, 3);
                    break;
                case Clip.DecoyBurst:
                    b = AudioSynth.Buf(1.9f);
                    AudioSynth.Noise(b, 0f, 0.14f, 0.9f, 0f, 0.05f, 0f, 900f, 263, 0f);
                    AudioSynth.Tone(b, 0f, 1.2f, 120f, 34f, 0.9f, 0.002f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.05f, 1.2f, 0.4f, 0.02f, 0.4f, 1300f, 90f, 269, 0.5f);
                    for (int i = 0; i < 6; i++) AudioSynth.Tone(b, 0.06f + i * 0.07f, 0.5f, 1244f + i * 311f, 1200f + i * 311f, 0.12f, 0.001f, 0.14f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.16f, 0.3f, 3);
                    break;
                case Clip.Tide:
                    b = AudioSynth.Buf(2.2f);
                    AudioSynth.Noise(b, 0f, 1.6f, 0.5f, 0.25f, 0.5f, 1500f, 180f, 271, 0.5f);
                    foreach (float f in new[] { 523f, 659f, 988f }) AudioSynth.Tone(b, 0.06f, 1.9f, f, f, 0.2f, 0.05f, 0.6f, AudioSynth.Wave.Sine, 4f, 2f);
                    AudioSynth.Tone(b, 0.3f, 1.6f, 1976f, 1976f, 0.12f, 0.01f, 0.5f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.18f, 0.3f, 3);
                    break;
                case Clip.CoreRise:
                    b = AudioSynth.Buf(3f);
                    AudioSynth.Tone(b, 0f, 2.6f, 65f, 98f, 0.6f, 0.05f, 0.9f, AudioSynth.Wave.Sine);
                    float[] steps = { 392f, 523f, 659f, 784f, 1047f, 1568f };
                    for (int i = 0; i < steps.Length; i++) AudioSynth.Tone(b, i * 0.1f, 1.9f, steps[i], steps[i], 0.24f, 0.006f, 0.7f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0.6f, 2.2f, 2637f, 2637f, 0.12f, 0.02f, 0.7f, AudioSynth.Wave.Sine, 5f, 4f);
                    AudioSynth.Echo(b, 0.17f, 0.32f, 4);
                    break;
                default:
                    b = MakeBattle(c);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }
    }
}
