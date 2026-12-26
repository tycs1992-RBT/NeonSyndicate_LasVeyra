using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The voices of a swarm, synthesized like every sound in the game. Each kind has one small voice (the Cinder Mite
    /// cracks, the Spark Hound snaps, the Grasp thumps, the Glass Eye chimes), a chain zaps higher with every jump, and a
    /// wave that pours is one low swell. Six voices at most sound at once; clips are made when first needed.
    /// </summary>
    public static class SwarmSounds
    {
        /// <summary>Every clip. Each exists once for every kind (the kind number is the family number).</summary>
        public enum Clip { Pop, Hit, Bite, Spawn, Zap, Roar, Count }

        private const int Kinds = SwarmMesh.Kinds, Voices = 6;

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static AudioSource _wide;
        private static int _next;

        /// <summary>Forgets clips and voices (they went with the scene). Called from SwarmFx.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _wide = null;
            _next = 0;
        }

        private static bool Ready()
        {
            if (_pool != null && _pool[0] != null && _wide != null) return true;
            Transform parent = BattleFx.Root;
            if (parent == null) return false;
            _clips = new AudioClip[(int)Clip.Count * Kinds];
            AudioSource[] pool = new AudioSource[Voices];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = Voice("Swarm voice " + i, parent);
                pool[i].spatialBlend = 1f;
                pool[i].minDistance = 3f;
                pool[i].maxDistance = 55f;
            }
            _wide = Voice("Swarm roar", parent);
            _wide.spatialBlend = 0f;
            _pool = pool;
            return true;
        }

        private static AudioSource Voice(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.dopplerLevel = 0f;
            return s;
        }

        /// <summary>How many clips there are, and one of them made now: FirstUse asks for them while the game loads.</summary>
        internal const int All = (int)Clip.Count * Kinds;

        internal static void Prepare(int i) { if (Ready()) Get((Clip)(i / Kinds), i % Kinds); }

        private static AudioClip Get(Clip c, int kind)
        {
            int i = (int)c * Kinds + (kind & 3);
            if (_clips[i] == null)
            {
                _clips[i] = RecordedSounds.ClipOrMade("Swarm " + c + " " + (SwarmKind)(kind & 3), () => Make(c, kind & 3));
            }
            return _clips[i];
        }

        /// <summary>Plays a clip in the voice of a kind at a point in the world.</summary>
        public static void Play(Clip c, int kind, Vector3 at, float volume, float pitch)
        {
            if (c == Clip.Count || c == Clip.Roar || !Ready()) return;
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
            s.clip = Get(c, kind);
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch <= 0f ? 1f : pitch;
            RecordedSounds.Dress(s);
            s.Play();
        }

        /// <summary>The swell of a wave that pours, everywhere at once, a tone higher with each wave.</summary>
        public static void Roar(int wave, WarFamily f)
        {
            if (!Ready() || _wide == null) return;
            _wide.clip = Get(Clip.Roar, (int)f);
            _wide.volume = 0.85f * Settings.SfxVolume;
            _wide.pitch = SwarmFeelRules.RoarPitch(wave);
            RecordedSounds.Dress(_wide);
            _wide.Play();
        }

        /// <summary>The recipe of a clip in the voice of a kind (plain maths).</summary>
        public static float[] Make(Clip c, int kind)
        {
            float[] b;
            int k = kind & 3;
            switch (c)
            {
                case Clip.Pop:
                    b = AudioSynth.Buf(0.34f);
                    if (k == 0) { AudioSynth.Noise(b, 0f, 0.20f, 0.55f, 0.002f, 0.05f, 4200f, 500f, 911); AudioSynth.Tone(b, 0f, 0.16f, 190f, 70f, 0.40f, 0.002f, 0.06f, AudioSynth.Wave.Sine); }
                    else if (k == 1) { AudioSynth.Noise(b, 0f, 0.09f, 0.50f, 0.001f, 0.025f, 8000f, 1800f, 912); AudioSynth.Tone(b, 0f, 0.11f, 950f, 300f, 0.22f, 0.001f, 0.035f, AudioSynth.Wave.Square); }
                    else if (k == 2) { AudioSynth.Tone(b, 0f, 0.30f, 115f, 40f, 0.70f, 0.004f, 0.10f, AudioSynth.Wave.Sine); AudioSynth.Noise(b, 0f, 0.16f, 0.25f, 0.004f, 0.05f, 600f, 0f, 913, 0.6f); }
                    else
                    {
                        AudioSynth.Tone(b, 0f, 0.32f, 1900f, 1880f, 0.30f, 0.001f, 0.09f, AudioSynth.Wave.Sine);
                        AudioSynth.Tone(b, 0.01f, 0.30f, 2850f, 2830f, 0.20f, 0.001f, 0.07f, AudioSynth.Wave.Sine);
                        AudioSynth.Tone(b, 0.02f, 0.26f, 3620f, 3600f, 0.12f, 0.001f, 0.05f, AudioSynth.Wave.Sine);
                        AudioSynth.Noise(b, 0f, 0.05f, 0.30f, 0.001f, 0.015f, 0f, 3000f, 914);
                    }
                    break;
                case Clip.Hit:
                    b = AudioSynth.Buf(0.12f);
                    AudioSynth.Noise(b, 0f, 0.06f, 0.45f, 0.001f, 0.018f, k == 2 ? 1200f : 6000f, k == 2 ? 0f : 900f, 921 + k);
                    AudioSynth.Tone(b, 0f, 0.10f, k == 0 ? 320f : k == 1 ? 1200f : k == 2 ? 140f : 2400f, k == 0 ? 180f : k == 1 ? 700f : k == 2 ? 80f : 2300f, 0.28f, 0.001f, 0.03f, k == 1 ? AudioSynth.Wave.Square : AudioSynth.Wave.Sine);
                    break;
                case Clip.Bite:
                    b = AudioSynth.Buf(0.20f);
                    if (k == 0) { AudioSynth.Noise(b, 0f, 0.03f, 0.5f, 0.001f, 0.010f, 7000f, 1500f, 931); AudioSynth.Noise(b, 0.07f, 0.04f, 0.6f, 0.001f, 0.012f, 6000f, 1200f, 932); }
                    else if (k == 1) { AudioSynth.Tone(b, 0f, 0.13f, 230f, 140f, 0.40f, 0.004f, 0.05f, AudioSynth.Wave.Saw); AudioSynth.Noise(b, 0.08f, 0.04f, 0.5f, 0.001f, 0.012f, 7000f, 2000f, 933); }
                    else if (k == 2) { AudioSynth.Tone(b, 0f, 0.18f, 95f, 58f, 0.65f, 0.006f, 0.07f, AudioSynth.Wave.Sine); AudioSynth.Noise(b, 0.02f, 0.08f, 0.25f, 0.004f, 0.03f, 900f, 0f, 934, 0.5f); }
                    else { AudioSynth.Tone(b, 0f, 0.18f, 1500f, 1720f, 0.35f, 0.002f, 0.06f, AudioSynth.Wave.Sine); AudioSynth.Tone(b, 0f, 0.14f, 3010f, 3400f, 0.12f, 0.002f, 0.04f, AudioSynth.Wave.Sine); }
                    break;
                case Clip.Spawn:
                    b = AudioSynth.Buf(0.36f);
                    AudioSynth.Noise(b, 0f, 0.32f, 0.30f, 0.14f, 0.10f, 1300f, 200f, 941 + k, 0.4f);
                    AudioSynth.Tone(b, 0f, 0.30f, k == 2 ? 90f : 210f, k == 2 ? 180f : 430f, 0.25f, 0.12f, 0.10f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Zap:
                    b = AudioSynth.Buf(0.16f);
                    if (k == 0) { AudioSynth.Tone(b, 0f, 0.13f, 320f, 640f, 0.35f, 0.003f, 0.04f, AudioSynth.Wave.Saw); AudioSynth.Noise(b, 0f, 0.10f, 0.35f, 0.002f, 0.03f, 4500f, 700f, 951); }
                    else if (k == 1) { AudioSynth.Tone(b, 0f, 0.12f, 1500f, 520f, 0.30f, 0.001f, 0.035f, AudioSynth.Wave.Square); AudioSynth.Noise(b, 0f, 0.07f, 0.40f, 0.001f, 0.02f, 9000f, 2500f, 952); }
                    else if (k == 2) { AudioSynth.Tone(b, 0f, 0.15f, 170f, 60f, 0.65f, 0.003f, 0.05f, AudioSynth.Wave.Sine); AudioSynth.Tone(b, 0f, 0.10f, 700f, 350f, 0.12f, 0.002f, 0.03f, AudioSynth.Wave.Triangle); }
                    else { AudioSynth.Tone(b, 0f, 0.15f, 2500f, 1850f, 0.34f, 0.001f, 0.05f, AudioSynth.Wave.Sine); AudioSynth.Tone(b, 0f, 0.12f, 3750f, 2800f, 0.14f, 0.001f, 0.04f, AudioSynth.Wave.Sine); }
                    break;
                case Clip.Roar:
                    b = AudioSynth.Buf(2.6f);
                    AudioSynth.Noise(b, 0f, 2.5f, 0.55f, 1.5f, 0.45f, 420f, 30f, 961 + k, 0.8f);
                    AudioSynth.Tone(b, 0f, 2.5f, 46f, 63f, 0.50f, 1.4f, 0.50f, AudioSynth.Wave.Sine, 5f, 0.02f);
                    AudioSynth.Tone(b, 0f, 2.5f, 69f, 94f, 0.30f, 1.5f, 0.45f, AudioSynth.Wave.Triangle, 7f, 0.03f);
                    AudioSynth.Tone(b, 0.6f, 1.8f, k == 0 ? 138f : k == 1 ? 184f : k == 2 ? 92f : 207f, k == 0 ? 189f : k == 1 ? 250f : k == 2 ? 126f : 282f, 0.10f, 0.9f, 0.4f, k == 1 ? AudioSynth.Wave.Saw : AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 1400f);
                    break;
                default:
                    b = AudioSynth.Buf(0.05f);
                    break;
            }
            AudioSynth.Normalize(b, c == Clip.Roar ? 0.9f : 0.8f);
            return b;
        }
    }
}
