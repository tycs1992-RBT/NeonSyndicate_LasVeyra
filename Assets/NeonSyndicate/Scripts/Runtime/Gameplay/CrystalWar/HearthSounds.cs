using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The home base's sounds, synthesized like every sound in the game: the ward bell that announces a night, the horn
    /// that opens it, the pulse of a new wave, hits on the ward and the gate, the spit that is lobbed over the walls, a
    /// module rising, the ward falling, the ward holding, and the waygate. Clips are made once; one-shots play from a
    /// small pool of 3D sources at the player's sound effects volume.
    /// </summary>
    public static class HearthSounds
    {
        /// <summary>Every sound of the home base.</summary>
        public enum Clip
        {
            Bell, Horn, Wave, WardHit, GateHit, GateBreak, TurretDown, SpitThrow, SpitLand, Rise, WardFall, Held, Waygate, Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>Forgets the clips and the pool (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        /// <summary>Builds the source pool under parent (once). The clips follow one at a time (Warm), so nothing stutters.</summary>
        public static void Init(Transform parent)
        {
            if (_clips == null) _clips = new AudioClip[(int)Clip.Count];
            if (_pool != null && _pool[0] != null) return;
            AudioSource[] pool = new AudioSource[7];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Home sound " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                s.spatialBlend = 1f;
                s.minDistance = 5f;
                pool[i] = s;
            }
            _pool = pool;
        }

        /// <summary>Makes one clip that is still missing. Called twice a second until all are there.</summary>
        public static void Warm()
        {
            for (int i = 0; _clips != null && i < _clips.Length; i++)
            {
                if (_clips[i] != null) continue;
                Build(i);
                return;
            }
        }

        private static void Build(int i)
        {
            float[] data = Make((Clip)i);
            AudioClip c = AudioClip.Create("Home " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
            c.SetData(data, 0);
            _clips[i] = c;
        }

        /// <summary>A one-shot at a point in the world.</summary>
        public static void Play(Clip c, Vector3 at, float volume, float pitch = 1f, float reach = 90f)
        {
            if (_clips == null || _pool == null || (int)c < 0 || (int)c >= _clips.Length) return;
            if (_clips[(int)c] == null) Build((int)c);
            AudioSource s = null;
            for (int i = 0; i < _pool.Length && s == null; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o != null && !o.isPlaying) { s = o; _next = (_next + i + 1) % _pool.Length; }
            }
            if (s == null) { s = _pool[_next]; _next = (_next + 1) % _pool.Length; }
            if (s == null) return;
            s.transform.position = at;
            s.clip = _clips[(int)c];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch;
            s.maxDistance = reach;
            s.Play();
        }

        // ================================================================== recipes (pure float maths)

        /// <summary>One clip's samples: a sharp start, a body, a tail, and the crystal ring every sound at home shares.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Bell:
                    // A great glass bell, struck twice.
                    b = AudioSynth.Buf(5f);
                    for (int hit = 0; hit < 2; hit++)
                    {
                        float at = hit * 1.5f;
                        AudioSynth.Noise(b, at, 0.05f, 0.4f, 0f, 0.015f, 0f, 1800f, 11 + hit, 0f);
                        AudioSynth.Tone(b, at, 3.2f, 196f, 195f, 0.5f, 0.003f, 1.1f, AudioSynth.Wave.Sine);
                        AudioSynth.Tone(b, at, 2.6f, 392.6f, 391f, 0.3f, 0.002f, 0.8f, AudioSynth.Wave.Sine, 4.2f, 0.0025f);
                        AudioSynth.Tone(b, at, 2f, 541f, 540f, 0.2f, 0.002f, 0.5f, AudioSynth.Wave.Sine);
                        AudioSynth.Tone(b, at, 1.6f, 1057f, 1055f, 0.12f, 0.001f, 0.35f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Echo(b, 0.31f, 0.28f, 3);
                    break;
                case Clip.Horn:
                    // The horn of the night: two low voices that lean on each other, then a high shiver.
                    b = AudioSynth.Buf(4.4f);
                    AudioSynth.Tone(b, 0f, 3.4f, 73f, 98f, 0.5f, 0.5f, 2.2f, AudioSynth.Wave.Saw, 3.4f, 0.006f);
                    AudioSynth.Tone(b, 0.1f, 3.3f, 110f, 146f, 0.35f, 0.6f, 2f, AudioSynth.Wave.Saw, 3.1f, 0.008f);
                    AudioSynth.Tone(b, 0f, 3.6f, 49f, 49f, 0.5f, 0.3f, 2f, AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 900f);
                    AudioSynth.Tone(b, 1.4f, 2.2f, 1568f, 1661f, 0.05f, 0.7f, 0.8f, AudioSynth.Wave.Sine, 6f, 0.012f);
                    AudioSynth.Echo(b, 0.36f, 0.32f, 3);
                    break;
                case Clip.Wave:
                    b = AudioSynth.Buf(2.2f);
                    for (int i = 0; i < 3; i++)
                    {
                        AudioSynth.Tone(b, i * 0.34f, 0.6f, 96f, 44f, 0.8f, 0.003f, 0.2f, AudioSynth.Wave.Sine);
                        AudioSynth.Noise(b, i * 0.34f, 0.1f, 0.3f, 0f, 0.03f, 700f, 0f, 21 + i, 0.3f);
                    }
                    AudioSynth.Tone(b, 0.7f, 1.2f, 1319f, 1245f, 0.1f, 0.01f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.2f, 0.25f, 3);
                    break;
                case Clip.WardHit:
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.5f, 0f, 0.015f, 0f, 2600f, 31, 0f);
                    AudioSynth.Tone(b, 0f, 0.8f, 740f, 698f, 0.4f, 0.001f, 0.2f, AudioSynth.Wave.Sine, 7f, 0.01f);
                    AudioSynth.Tone(b, 0f, 0.6f, 1865f, 1760f, 0.2f, 0.001f, 0.12f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.4f, 110f, 80f, 0.35f, 0.002f, 0.12f, AudioSynth.Wave.Sine);
                    break;
                case Clip.GateHit:
                    b = AudioSynth.Buf(0.8f);
                    AudioSynth.Noise(b, 0f, 0.16f, 0.9f, 0f, 0.05f, 5000f, 300f, 41, 0.1f);
                    AudioSynth.Tone(b, 0f, 0.4f, 140f, 60f, 0.7f, 0.001f, 0.12f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 4; i++) AudioSynth.Tone(b, 0.03f + i * 0.05f, 0.25f, 2100f + i * 390f, 2000f + i * 390f, 0.12f, 0.001f, 0.06f, AudioSynth.Wave.Sine);
                    break;
                case Clip.GateBreak:
                    b = AudioSynth.Buf(3f);
                    AudioSynth.Noise(b, 0f, 1.1f, 1f, 0f, 0.35f, 0f, 500f, 51, 0.1f);
                    AudioSynth.Tone(b, 0f, 1.6f, 90f, 34f, 0.9f, 0.002f, 0.5f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 14; i++) AudioSynth.Tone(b, 0.06f + i * 0.08f, 0.5f, 1500f + (i * 521) % 2300, 1420f + (i * 521) % 2300, 0.13f, 0.001f, 0.13f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.3f);
                    AudioSynth.Echo(b, 0.17f, 0.28f, 3);
                    break;
                case Clip.TurretDown:
                    b = AudioSynth.Buf(1.6f);
                    AudioSynth.Tone(b, 0f, 1.1f, 660f, 82f, 0.4f, 0.002f, 0.5f, AudioSynth.Wave.Square, 14f, 0.05f);
                    AudioSynth.Noise(b, 0f, 0.4f, 0.6f, 0f, 0.12f, 4000f, 300f, 61, 0f);
                    AudioSynth.LowPass(b, 3400f);
                    AudioSynth.Tone(b, 0.1f, 0.6f, 1244f, 988f, 0.12f, 0.001f, 0.2f, AudioSynth.Wave.Sine);
                    break;
                case Clip.SpitThrow:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.18f, 0.7f, 0.01f, 0.06f, 1400f, 120f, 71, 0.5f);
                    AudioSynth.Tone(b, 0.02f, 0.9f, 320f, 880f, 0.3f, 0.02f, 0.35f, AudioSynth.Wave.Triangle, 9f, 0.02f);
                    break;
                case Clip.SpitLand:
                    b = AudioSynth.Buf(1.5f);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.9f, 0f, 0.14f, 0f, 700f, 81, 0f);
                    AudioSynth.Tone(b, 0f, 0.7f, 130f, 45f, 0.8f, 0.002f, 0.2f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 7; i++) AudioSynth.Tone(b, 0.04f + i * 0.06f, 0.35f, 1700f + (i * 433) % 1900, 1600f + (i * 433) % 1900, 0.13f, 0.001f, 0.09f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Rise:
                    b = AudioSynth.Buf(3f);
                    AudioSynth.Noise(b, 0f, 1.1f, 0.3f, 0.3f, 0.5f, 900f, 60f, 91, 0.5f);
                    AudioSynth.Tone(b, 0f, 1.2f, 98f, 196f, 0.4f, 0.1f, 0f, AudioSynth.Wave.Triangle);
                    float[] steps = { 392f, 494f, 587f, 784f, 988f };
                    for (int i = 0; i < steps.Length; i++) AudioSynth.Tone(b, 0.35f + i * 0.13f, 1.4f, steps[i], steps[i], 0.24f, 0.004f, 0.45f, AudioSynth.Wave.Sine, 5f, 0.003f);
                    AudioSynth.Tone(b, 1f, 1.8f, 2349f, 2349f, 0.08f, 0.02f, 0.6f, AudioSynth.Wave.Sine, 6f, 0.004f);
                    AudioSynth.Echo(b, 0.19f, 0.3f, 3);
                    break;
                case Clip.WardFall:
                    b = AudioSynth.Buf(4f);
                    AudioSynth.Noise(b, 0f, 1.8f, 0.9f, 0f, 0.6f, 0f, 600f, 101, 0.1f);
                    AudioSynth.Tone(b, 0f, 3f, 62f, 26f, 1f, 0.003f, 1f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.1f, 2.4f, 415f, 138f, 0.25f, 0.02f, 0.9f, AudioSynth.Wave.Triangle, 4f, 0.02f);
                    for (int i = 0; i < 18; i++) AudioSynth.Tone(b, 0.1f + i * 0.12f, 0.6f, 1200f + (i * 397) % 2400, 1100f + (i * 397) % 2400, 0.12f, 0.001f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.24f, 0.33f, 4);
                    break;
                case Clip.Held:
                    // The ward holds: a bright chord that opens upward.
                    b = AudioSynth.Buf(4.2f);
                    float[] chord = { 196f, 294f, 392f, 494f, 587f, 784f };
                    for (int i = 0; i < chord.Length; i++) AudioSynth.Tone(b, i * 0.09f, 3.4f, chord[i], chord[i], 0.2f, 0.02f, 1.3f, i < 3 ? AudioSynth.Wave.Triangle : AudioSynth.Wave.Sine, 4.6f, 0.0025f);
                    for (int i = 0; i < 5; i++) AudioSynth.Tone(b, 0.7f + i * 0.14f, 1.1f, 1568f + i * 196f, 1568f + i * 196f, 0.08f, 0.002f, 0.3f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.23f, 0.3f, 3);
                    break;
                case Clip.Waygate:
                    b = AudioSynth.Buf(2.2f);
                    AudioSynth.Noise(b, 0f, 1.4f, 0.4f, 0.4f, 0.4f, 2600f, 200f, 111, 0.2f);
                    AudioSynth.Tone(b, 0f, 1.3f, 147f, 587f, 0.4f, 0.2f, 0f, AudioSynth.Wave.Sine, 8f, 0.02f);
                    AudioSynth.Tone(b, 1.1f, 1f, 1175f, 1175f, 0.25f, 0.002f, 0.35f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 1.1f, 0.6f, 98f, 60f, 0.5f, 0.002f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.16f, 0.28f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(0.1f);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }
    }
}
