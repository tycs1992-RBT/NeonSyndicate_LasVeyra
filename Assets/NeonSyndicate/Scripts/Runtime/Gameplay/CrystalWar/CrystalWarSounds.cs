using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Crystal War's sounds, synthesized like every sound in the game (no audio files): the Heartshard hum per family
    /// with its crystal ring, the siphon chime, the alarm, pylon hits and breaks, the dome shattering, the siphon filling,
    /// Claim and Shatter, and the three Strain signatures (so each Strain is heard, not only seen). Clips are made once;
    /// one-shots play from a small pool of 3D sources at the player's sound effects volume.
    /// </summary>
    public static class CrystalWarSounds
    {
        public enum Clip
        {
            HumEmber, HumStorm, HumVoid, HumGlass, Chime, Alarm, PylonHit, PylonBreak, DomeShatter, SiphonDone, Claim, Shatter,
            Chainflare, Overclock, HorizonPull, HorizonBoom, Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        public static bool Ready { get { return _clips != null && _pool != null; } }

        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>The looping hum of a family's Heartshard.</summary>
        public static Clip HumFor(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return Clip.HumEmber;
                case WarFamily.Storm: return Clip.HumStorm;
                case WarFamily.Void: return Clip.HumVoid;
                default: return Clip.HumGlass;
            }
        }

        /// <summary>Builds every clip and the source pool under parent (once, from the war's boot step).</summary>
        public static void Init(Transform parent)
        {
            if (Ready) return;
            AudioClip[] clips = new AudioClip[(int)Clip.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = Make((Clip)i);
                AudioClip c = AudioClip.Create("Crystal War " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                c.SetData(data, 0);
                clips[i] = c;
            }
            AudioSource[] pool = new AudioSource[6];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Crystal War Sound " + i);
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

        public static AudioClip Get(Clip c)
        {
            return Ready ? _clips[(int)c] : null;
        }

        /// <summary>A one-shot at a point in the world.</summary>
        public static void Play(Clip c, Vector3 pos, float volume, float pitch, float maxDistance)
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
            s.transform.position = pos;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.spatialBlend = 1f;
            s.minDistance = 4f;
            s.maxDistance = maxDistance;
            s.Play();
        }

        // ================================================================== recipes (pure float maths)

        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.HumEmber:
                    b = AudioSynth.Buf(4f);
                    AudioSynth.Tone(b, 0f, 4f, 82f, 82f, 0.32f, 0.3f, 0f, AudioSynth.Wave.Saw, 0.25f, 0.6f);
                    AudioSynth.Tone(b, 0f, 4f, 123f, 123f, 0.12f, 0.3f, 0f, AudioSynth.Wave.Triangle, 0.4f, 0.8f);
                    AudioSynth.Noise(b, 0f, 4f, 0.08f, 0.2f, 0f, 2400f, 600f, 71, 0.3f);
                    Ring(b, 1318f, 0.06f);
                    AudioSynth.LowPass(b, 3800f);
                    return Loop(b);
                case Clip.HumStorm:
                    b = AudioSynth.Buf(4f);
                    AudioSynth.Tone(b, 0f, 4f, 110f, 110f, 0.22f, 0.3f, 0f, AudioSynth.Wave.Square, 0.5f, 0.5f);
                    AudioSynth.Tone(b, 0f, 4f, 220f, 220f, 0.1f, 0.3f, 0f, AudioSynth.Wave.Sine, 3.2f, 2.5f);
                    for (int i = 0; i < 7; i++) AudioSynth.Noise(b, 0.3f + i * 0.53f, 0.05f, 0.24f, 0.001f, 0.02f, 0f, 3000f, 300 + i, 0f);
                    Ring(b, 1760f, 0.06f);
                    AudioSynth.LowPass(b, 6000f);
                    return Loop(b);
                case Clip.HumVoid:
                    b = AudioSynth.Buf(4f);
                    AudioSynth.Tone(b, 0f, 4f, 55f, 55f, 0.4f, 0.4f, 0f, AudioSynth.Wave.Sine, 0f, 0f);
                    AudioSynth.Tone(b, 0f, 4f, 57.5f, 57.5f, 0.3f, 0.4f, 0f, AudioSynth.Wave.Sine, 0f, 0f);
                    AudioSynth.Tone(b, 0f, 4f, 165f, 160f, 0.08f, 0.5f, 0f, AudioSynth.Wave.Triangle, 0.2f, 1f);
                    Ring(b, 987f, 0.05f);
                    AudioSynth.LowPass(b, 2200f);
                    return Loop(b);
                case Clip.HumGlass:
                    b = AudioSynth.Buf(4f);
                    AudioSynth.Tone(b, 0f, 4f, 98f, 98f, 0.25f, 0.3f, 0f, AudioSynth.Wave.Triangle, 0.3f, 0.4f);
                    Ring(b, 2093f, 0.07f);
                    AudioSynth.LowPass(b, 7000f);
                    return Loop(b);
                case Clip.Chime:
                    b = AudioSynth.Buf(1.2f);
                    AudioSynth.Tone(b, 0f, 1.2f, 1568f, 1568f, 0.4f, 0.002f, 0.35f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.04f, 1.1f, 2349f, 2349f, 0.25f, 0.002f, 0.28f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.11f, 0.3f, 3);
                    break;
                case Clip.Alarm:
                    b = AudioSynth.Buf(2.4f);
                    for (int i = 0; i < 3; i++)
                    {
                        AudioSynth.Tone(b, i * 0.75f, 0.32f, 330f, 330f, 0.5f, 0.01f, 0f, AudioSynth.Wave.Square);
                        AudioSynth.Tone(b, i * 0.75f + 0.34f, 0.32f, 440f, 440f, 0.5f, 0.01f, 0f, AudioSynth.Wave.Square);
                    }
                    AudioSynth.LowPass(b, 1800f);
                    AudioSynth.Echo(b, 0.18f, 0.25f, 2);
                    break;
                case Clip.PylonHit:
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Noise(b, 0f, 0.08f, 0.6f, 0f, 0.03f, 0f, 2500f, 9, 0f);
                    AudioSynth.Tone(b, 0f, 0.4f, 2637f, 2400f, 0.3f, 0.001f, 0.12f, AudioSynth.Wave.Sine);
                    break;
                case Clip.PylonBreak:
                    b = AudioSynth.Buf(2.2f);
                    AudioSynth.Noise(b, 0f, 0.6f, 0.9f, 0f, 0.18f, 0f, 1200f, 13, 0f);
                    AudioSynth.Tone(b, 0f, 0.8f, 180f, 50f, 0.6f, 0.002f, 0.3f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 9; i++) AudioSynth.Tone(b, 0.05f + i * 0.13f, 0.5f, 1800f + i * 230f, 1700f + i * 230f, 0.18f, 0.001f, 0.12f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.15f, 0.3f, 3);
                    break;
                case Clip.DomeShatter:
                    b = AudioSynth.Buf(3.5f);
                    AudioSynth.Noise(b, 0f, 1.4f, 0.9f, 0f, 0.5f, 0f, 900f, 17, 0f);
                    AudioSynth.Tone(b, 0f, 2.5f, 70f, 30f, 0.8f, 0.003f, 0.9f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 16; i++) AudioSynth.Tone(b, 0.1f + i * 0.11f, 0.6f, 1400f + (i * 397) % 2200, 1300f + (i * 397) % 2200, 0.14f, 0.001f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.21f, 0.35f, 4);
                    break;
                case Clip.SiphonDone:
                    b = AudioSynth.Buf(2.4f);
                    float[] notes = { 523f, 659f, 784f, 1047f, 1319f };
                    for (int i = 0; i < notes.Length; i++) AudioSynth.Tone(b, i * 0.12f, 1.6f, notes[i], notes[i], 0.3f, 0.005f, 0.6f, AudioSynth.Wave.Sine, 5f, 0.4f);
                    Ring(b, 2637f, 0.08f);
                    AudioSynth.Echo(b, 0.17f, 0.3f, 3);
                    break;
                case Clip.Claim:
                    b = AudioSynth.Buf(2.6f);
                    foreach (float f in new[] { 392f, 494f, 587f, 784f }) AudioSynth.Tone(b, 0f, 2.4f, f, f, 0.22f, 0.04f, 0.9f, AudioSynth.Wave.Triangle);
                    AudioSynth.Echo(b, 0.2f, 0.3f, 3);
                    break;
                case Clip.Shatter:
                    b = AudioSynth.Buf(3f);
                    AudioSynth.Noise(b, 0f, 0.9f, 1f, 0f, 0.35f, 0f, 700f, 23, 0f);
                    AudioSynth.Tone(b, 0f, 2.4f, 60f, 24f, 0.9f, 0.002f, 0.8f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.4f);
                    AudioSynth.Echo(b, 0.24f, 0.32f, 4);
                    break;
                case Clip.Chainflare:
                    b = AudioSynth.Buf(1.2f);
                    AudioSynth.Noise(b, 0f, 0.9f, 0.7f, 0.05f, 0.3f, 3200f, 400f, 29, 0.2f);
                    AudioSynth.Tone(b, 0f, 0.7f, 220f, 660f, 0.4f, 0.01f, 0.25f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, 0.25f, 0.7f, 330f, 990f, 0.3f, 0.01f, 0.2f, AudioSynth.Wave.Saw);
                    AudioSynth.LowPass(b, 5000f);
                    break;
                case Clip.Overclock:
                    b = AudioSynth.Buf(1.4f);
                    AudioSynth.Tone(b, 0f, 0.9f, 600f, 2400f, 0.35f, 0.02f, 0f, AudioSynth.Wave.Square, 18f, 30f);
                    AudioSynth.Noise(b, 0.9f, 0.08f, 0.8f, 0f, 0.03f, 0f, 2000f, 31, 0f);
                    AudioSynth.Tone(b, 0.9f, 0.4f, 1760f, 1760f, 0.3f, 0.001f, 0.15f, AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 8000f);
                    break;
                case Clip.HorizonPull:
                    b = AudioSynth.Buf(3f);
                    AudioSynth.Tone(b, 0f, 3f, 120f, 38f, 0.6f, 0.2f, 0f, AudioSynth.Wave.Sine, 0.8f, 3f);
                    AudioSynth.Noise(b, 0f, 3f, 0.25f, 0.6f, 0f, 900f, 80f, 37, 0.6f);
                    break;
                case Clip.HorizonBoom:
                    b = AudioSynth.Buf(2.5f);
                    AudioSynth.Tone(b, 0f, 2f, 90f, 28f, 1f, 0.002f, 0.7f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 1f, 0.8f, 0f, 0.4f, 1400f, 0f, 41, 0.4f);
                    AudioSynth.Drive(b, 1.5f);
                    AudioSynth.Echo(b, 0.23f, 0.3f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(0.1f);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }

        /// <summary>A slow crystal ring over a hum: a high sine that swells and fades twice in the loop.</summary>
        private static void Ring(float[] b, float hz, float amp)
        {
            float seconds = b.Length / (float)AudioSynth.Rate;
            AudioSynth.Tone(b, 0f, seconds * 0.5f, hz, hz, amp, seconds * 0.2f, seconds * 0.2f, AudioSynth.Wave.Sine, 4.5f, 3f);
            AudioSynth.Tone(b, seconds * 0.5f, seconds * 0.5f, hz * 1.5f, hz * 1.5f, amp * 0.7f, seconds * 0.2f, seconds * 0.2f, AudioSynth.Wave.Sine, 3.5f, 3f);
        }

        private static float[] Loop(float[] b)
        {
            AudioSynth.Normalize(b, 0.7f);
            return AudioSynth.Looped(b, 0.3f);
        }
    }
}
