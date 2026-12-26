using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The voices of the five horde bosses, synthesized like every sound in the game: the climb out of the tear, the call
    /// to the swarm, a swarmer eaten, a swarmer thrown, the change at half health, the turn of The Tear Itself, the body
    /// going to crystal and the tear taking the pieces. Each exists once in the voice of every crystal family. Four voices
    /// at most sound at once; clips are made when first needed.
    /// </summary>
    public static class HordeBossSounds
    {
        public enum Clip { Enter, Call, Eat, Throw, Half, Turn, Crystal, Swallow, Count }

        private const int Families = 4, Voices = 4;

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next;

        /// <summary>Forgets clips and voices (they went with the scene). Called from HordeBoss.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
        }

        private static bool Ready()
        {
            if (_pool != null && _pool[0] != null) return true;
            Transform parent = BattleFx.Root;
            if (parent == null) return false;
            _clips = new AudioClip[(int)Clip.Count * Families];
            AudioSource[] pool = new AudioSource[Voices];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Horde boss voice " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                s.spatialBlend = 0.8f;
                s.minDistance = 8f;
                s.maxDistance = 120f;
                pool[i] = s;
            }
            _pool = pool;
            return true;
        }

        /// <summary>How many clips there are, and one of them made now: FirstUse asks for them while the game loads.</summary>
        internal const int All = (int)Clip.Count * Families;

        internal static void Prepare(int i) { if (Ready()) Get((Clip)(i / Families), i % Families); }

        private static AudioClip Get(Clip c, int family)
        {
            int i = (int)c * Families + (family & 3);
            if (_clips[i] == null)
            {
                _clips[i] = RecordedSounds.ClipOrMade("Horde boss " + c + " " + (WarFamily)(family & 3), () => Make(c, family & 3));
            }
            return _clips[i];
        }

        /// <summary>Plays a clip in the voice of a family at a point in the world.</summary>
        public static void Play(Clip c, WarFamily f, Vector3 at, float volume, float pitch)
        {
            if (c == Clip.Count || !Ready()) return;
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
            s.clip = Get(c, (int)f);
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch <= 0f ? 1f : pitch;
            RecordedSounds.Dress(s);
            s.Play();
        }

        /// <summary>The ground tone of a family: Ember low and rough, Storm high and hard, Void lowest, Glass a bell.</summary>
        private static float Root(int k) { return k == 0 ? 82f : k == 1 ? 147f : k == 2 ? 55f : 220f; }

        private static AudioSynth.Wave Voice(int k) { return k == 0 ? AudioSynth.Wave.Saw : k == 1 ? AudioSynth.Wave.Square : AudioSynth.Wave.Sine; }

        /// <summary>The recipe of a clip in the voice of a family (plain maths).</summary>
        public static float[] Make(Clip c, int family)
        {
            int k = family & 3;
            float r = Root(k);
            AudioSynth.Wave w = Voice(k);
            float[] b;
            switch (c)
            {
                case Clip.Enter:
                    // A long climb: a low swell that rises a fifth, stone grinding under it, one hard strike at the end.
                    b = AudioSynth.Buf(1.8f);
                    AudioSynth.Tone(b, 0f, 1.5f, r * 0.5f, r * 0.75f, 0.55f, 0.5f, 0.4f, AudioSynth.Wave.Sine, 5f, 0.02f);
                    AudioSynth.Tone(b, 0.2f, 1.3f, r, r * 1.5f, 0.28f, 0.6f, 0.3f, w);
                    AudioSynth.Noise(b, 0f, 1.4f, 0.30f, 0.6f, 0.4f, 700f, 60f, 4101 + k, 0.6f);
                    AudioSynth.Noise(b, 1.35f, 0.3f, 0.7f, 0.002f, 0.09f, 3500f, 200f, 4105 + k);
                    AudioSynth.Tone(b, 1.35f, 0.4f, r * 1.5f, r * 0.5f, 0.6f, 0.002f, 0.14f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Call:
                    // Two notes, the second a fourth up: come to me.
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Tone(b, 0f, 0.35f, r * 2f, r * 2f, 0.45f, 0.03f, 0.12f, w, 7f, 0.015f);
                    AudioSynth.Tone(b, 0.3f, 0.55f, r * 2.67f, r * 2.6f, 0.5f, 0.03f, 0.2f, w, 7f, 0.02f);
                    AudioSynth.Noise(b, 0f, 0.8f, 0.14f, 0.1f, 0.3f, 2400f, 400f, 4111 + k, 0.3f);
                    break;
                case Clip.Eat:
                    // A wet snap and a swallow that falls.
                    b = AudioSynth.Buf(0.42f);
                    AudioSynth.Noise(b, 0f, 0.07f, 0.7f, 0.001f, 0.02f, 5000f, 700f, 4121 + k);
                    AudioSynth.Tone(b, 0.04f, 0.34f, r * 3f, r * 0.9f, 0.5f, 0.01f, 0.12f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.06f, 0.3f, 0.2f, 0.02f, 0.1f, 900f, 100f, 4125 + k, 0.5f);
                    break;
                case Clip.Throw:
                    // A short heave and a whistle that rises away.
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Tone(b, 0f, 0.16f, r * 1.2f, r * 0.8f, 0.55f, 0.004f, 0.06f, w);
                    AudioSynth.Noise(b, 0.05f, 0.42f, 0.35f, 0.03f, 0.18f, 5200f, 1500f, 4131 + k, 0.2f);
                    AudioSynth.Tone(b, 0.06f, 0.4f, r * 5f, r * 9f, 0.16f, 0.02f, 0.16f, AudioSynth.Wave.Sine);
                    break;
                case Clip.Half:
                    // Something inside gives way: a crack, then the ground tone an octave lower and louder than before.
                    b = AudioSynth.Buf(1.5f);
                    AudioSynth.Noise(b, 0f, 0.14f, 0.9f, 0.001f, 0.04f, 7000f, 300f, 4141 + k);
                    AudioSynth.Tone(b, 0.05f, 1.4f, r, r * 0.5f, 0.6f, 0.02f, 0.5f, w, 9f, 0.03f);
                    AudioSynth.Tone(b, 0.05f, 1.2f, r * 3f, r * 2f, 0.22f, 0.02f, 0.4f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.1f, 1.2f, 0.25f, 0.05f, 0.5f, 1200f, 80f, 4145 + k, 0.5f);
                    break;
                case Clip.Turn:
                    // The crystal of The Tear Itself turns: a glass sweep into the new ground tone.
                    b = AudioSynth.Buf(0.8f);
                    AudioSynth.Tone(b, 0f, 0.4f, r * 8f, r * 4f, 0.3f, 0.01f, 0.15f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.25f, 0.5f, r * 2f, r * 2f, 0.5f, 0.05f, 0.2f, w);
                    AudioSynth.Noise(b, 0f, 0.3f, 0.2f, 0.05f, 0.1f, 9000f, 3000f, 4151 + k);
                    break;
                case Clip.Crystal:
                    // The body goes to crystal from the feet up: many small cracks running upward, then silence.
                    b = AudioSynth.Buf(1.0f);
                    for (int i = 0; i < 12; i++)
                    {
                        float at = i * 0.06f;
                        AudioSynth.Noise(b, at, 0.03f, 0.35f + i * 0.03f, 0.001f, 0.01f, 9000f, 2500f, 4161 + k * 16 + i);
                        AudioSynth.Tone(b, at, 0.08f, 1200f + i * 210f, 1100f + i * 210f, 0.12f, 0.001f, 0.03f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Tone(b, 0f, 0.8f, r * 2f, r * 4f, 0.25f, 0.3f, 0.1f, AudioSynth.Wave.Sine);
                    break;
                default:
                    // The tear takes the pieces: everything falls inward and down, and one deep knock closes it.
                    b = AudioSynth.Buf(1.6f);
                    AudioSynth.Noise(b, 0f, 1.1f, 0.5f, 0.5f, 0.15f, 3000f, 150f, 4171 + k, 0.4f);
                    AudioSynth.Tone(b, 0f, 1.1f, r * 4f, r * 0.5f, 0.4f, 0.3f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 1.1f, 0.45f, 70f, 34f, 0.9f, 0.003f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 1.1f, 0.2f, 0.4f, 0.002f, 0.06f, 500f, 0f, 4175 + k, 0.6f);
                    break;
            }
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }
    }
}
