using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of a breach, synthesized: a low torn chord that loops and climbs a step each wave, one rising roar when
    /// a wave pours out, the drop into silence and the blow when it splits for the boss, the fold, and the chest that
    /// springs open. Five clips in all. They are computed on a worker thread and handed to the engine one a frame, so no
    /// frame waits for them; a sound asked for before it is ready is simply not heard.
    /// </summary>
    public static class BreachSounds
    {
        /// <summary>Every clip of a breach.</summary>
        public enum Clip { Loop, Roar, Drop, Fold, Chest, Count }

        /// <summary>The blow of the boss moment comes this long after the drop begins: the silence before it.</summary>
        public const float DropSilence = 0.6f;

        private const int Sources = 3;

        private static Task<float[][]> _work;
        private static float[][] _data;
        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _made, _next;

        /// <summary>Forgets clips and sources (they went with the scene). Called from BreachLook.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _work = null;
            _data = null;
            _clips = null;
            _pool = null;
            _made = 0;
            _next = 0;
        }

        /// <summary>Starts computing the clips away from the game's own thread. Safe to call often.</summary>
        public static void Warm()
        {
            if (_work != null || _data != null || _clips != null) return;
            _work = Task.Run(() =>
            {
                float[][] all = new float[(int)Clip.Count][];
                for (int i = 0; i < all.Length; i++) if (!RecordedSounds.Has("Breach " + (Clip)i)) all[i] = Make((Clip)i);
                return all;
            });
        }

        /// <summary>Called once a frame by the breach runner: turns one finished recipe into a clip.</summary>
        internal static void Step()
        {
            if (_work != null && _work.IsCompleted)
            {
                if (_work.IsFaulted) Log.Exception("Breach sounds", _work.Exception);
                else _data = _work.Result;
                _work = null;
            }
            if (_data == null || _made >= (int)Clip.Count) return;
            if (_clips == null) _clips = new AudioClip[(int)Clip.Count];
            float[] d = _data[_made];
            Clip id = (Clip)_made;
            _clips[_made] = RecordedSounds.ClipOrMade("Breach " + id, () => d ?? Make(id));
            _made++;
            if (_made >= (int)Clip.Count) _data = null;
        }

        /// <summary>The clip, or null while it is still being made.</summary>
        public static AudioClip Get(Clip c)
        {
            if (_clips == null || c == Clip.Count) { Warm(); return null; }
            return _clips[(int)c];
        }

        /// <summary>The voice of a family as a pitch: Ember plain, Storm a tone higher, Void deep, Glass high.</summary>
        public static float Voice(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 1f;
                case WarFamily.Storm: return 1.122f;
                case WarFamily.Void: return 0.794f;
                default: return 1.335f;
            }
        }

        /// <summary>Plays one of the short clips at a point in the world, in the voice of a family.</summary>
        public static void Play(Clip c, WarFamily f, Vector3 at, float volume)
        {
            AudioClip clip = Get(c);
            Transform parent = BreachLook.Root;
            if (clip == null || parent == null || c == Clip.Loop) return;
            if (_pool == null || _pool[0] == null)
            {
                _pool = new AudioSource[Sources];
                for (int i = 0; i < Sources; i++)
                {
                    GameObject go = new GameObject("Breach sound " + i);
                    go.transform.SetParent(parent, false);
                    _pool[i] = Source(go, false);
                }
            }
            AudioSource s = _pool[_next];
            _next = (_next + 1) % Sources;
            if (s == null) return;
            s.transform.position = at;
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = Voice(f);
            RecordedSounds.Dress(s);
            s.Play();
        }

        /// <summary>Sets a source up the way every breach sound is heard: in the world, from 8 m full to 75 m gone.</summary>
        internal static AudioSource Source(GameObject go, bool loop)
        {
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 1f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 8f;
            s.maxDistance = 75f;
            s.volume = 0f;
            return s;
        }

        // ------------------------------------------------------------------ the recipes (plain maths)

        /// <summary>The recipe of a clip.</summary>
        public static float[] Make(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.Loop:
                    // A root, a fifth above it and a note that does not fit, all slightly out of tune, with cloth tearing.
                    b = AudioSynth.Buf(4.4f);
                    AudioSynth.Tone(b, 0f, 4.4f, 55f, 55f, 0.50f, 0.05f, 0f, AudioSynth.Wave.Saw, 0.23f, 0.012f);
                    AudioSynth.Tone(b, 0f, 4.4f, 55.6f, 55.6f, 0.35f, 0.05f, 0f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0f, 4.4f, 82.4f, 82.4f, 0.30f, 0.05f, 0f, AudioSynth.Wave.Saw, 0.31f, 0.010f);
                    AudioSynth.Tone(b, 0f, 4.4f, 116.5f, 117.3f, 0.20f, 0.05f, 0f, AudioSynth.Wave.Triangle, 0.17f, 0.02f);
                    AudioSynth.Tone(b, 0f, 4.4f, 27.5f, 27.5f, 0.45f, 0.05f, 0f, AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 620f);
                    AudioSynth.Noise(b, 0f, 4.4f, 0.10f, 0.05f, 0f, 900f, 200f, 811, 0.5f);
                    for (int i = 0; i < 22; i++)
                    {
                        float at = 4.3f * (i * 0.618f % 1f);
                        AudioSynth.Noise(b, at, 0.05f, 0.16f + 0.05f * (i % 3), 0.002f, 0.012f, 2600f, 500f, 820 + i, 0.2f);
                    }
                    b = AudioSynth.Looped(b, 0.4f);
                    AudioSynth.Normalize(b, 0.8f);
                    break;
                case Clip.Roar:
                    b = AudioSynth.Buf(1.9f);
                    AudioSynth.Noise(b, 0f, 1.45f, 0.75f, 1.3f, 0.05f, 1500f, 90f, 831, 0.7f);
                    AudioSynth.Noise(b, 0.5f, 0.95f, 0.35f, 0.85f, 0.04f, 4200f, 900f, 832, 0f);
                    AudioSynth.Tone(b, 0f, 1.45f, 62f, 196f, 0.45f, 1.3f, 0.04f, AudioSynth.Wave.Saw, 9f, 0.03f);
                    AudioSynth.Tone(b, 0f, 1.45f, 93f, 294f, 0.25f, 1.3f, 0.04f, AudioSynth.Wave.Saw, 7f, 0.03f);
                    AudioSynth.Tone(b, 1.4f, 0.5f, 120f, 40f, 0.7f, 0.002f, 0.14f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 1.4f, 0.5f, 0.5f, 0.002f, 0.12f, 2400f, 120f, 833, 0.4f);
                    AudioSynth.Drive(b, 1.4f);
                    AudioSynth.Normalize(b, 0.9f);
                    break;
                case Clip.Drop:
                    // Everything is sucked away, nothing for a held breath, then the blow.
                    b = AudioSynth.Buf(2.6f);
                    AudioSynth.Tone(b, DropSilence, 1.6f, 118f, 26f, 1.0f, 0.002f, 0.42f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, DropSilence, 0.7f, 59f, 44f, 0.6f, 0.004f, 0.25f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, DropSilence, 0.09f, 0.95f, 0.0005f, 0.02f, 0f, 900f, 842, 0f);
                    AudioSynth.Noise(b, DropSilence + 0.02f, 1.7f, 0.6f, 0.01f, 0.45f, 1400f, 70f, 843, 0.7f);
                    for (int i = 0; i < 12; i++)
                    {
                        float hz = 1300f + (i * 733 % 2400);
                        AudioSynth.Tone(b, DropSilence + 0.05f + i * 0.05f, 0.2f, hz, hz, 0.16f - i * 0.01f, 0.0005f, 0.045f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Echo(b, 0.17f, 0.22f, 2);
                    // The suck comes last, so no echo of it falls into the silence.
                    AudioSynth.Tone(b, 0f, 0.16f, 420f, 38f, 0.5f, 0.004f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 0.16f, 0.3f, 0.002f, 0.04f, 1800f, 200f, 841, 0.6f);
                    AudioSynth.Drive(b, 1.5f);
                    AudioSynth.Normalize(b, 0.95f);
                    break;
                case Clip.Fold:
                    b = AudioSynth.Buf(2.1f);
                    AudioSynth.Tone(b, 0f, 1.6f, 392f, 49f, 0.45f, 0.03f, 0.9f, AudioSynth.Wave.Saw, 6f, 0.02f);
                    AudioSynth.Tone(b, 0f, 1.6f, 196f, 36f, 0.5f, 0.03f, 1.1f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, 1.6f, 0.4f, 0.05f, 0.7f, 2400f, 150f, 851, 0.5f);
                    AudioSynth.LowPass(b, 2400f);
                    for (int i = 0; i < 5; i++)
                    {
                        float hz = 523f * Mathf.Pow(1.335f, i);
                        AudioSynth.Tone(b, 1.5f + i * 0.045f, 0.5f, hz, hz, 0.22f, 0.001f, 0.13f, AudioSynth.Wave.Sine);
                        AudioSynth.Tone(b, 1.5f + i * 0.045f, 0.3f, hz * 1.506f, hz * 1.506f, 0.10f, 0.001f, 0.08f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Tone(b, 1.5f, 0.3f, 130f, 50f, 0.6f, 0.001f, 0.09f, AudioSynth.Wave.Sine);
                    AudioSynth.Normalize(b, 0.9f);
                    break;
                default:
                    // The chest: the blades crack apart, then four notes climb with the beam.
                    b = AudioSynth.Buf(1.8f);
                    for (int i = 0; i < 7; i++) AudioSynth.Noise(b, i * 0.022f, 0.03f, 0.7f - i * 0.06f, 0.0005f, 0.009f, 0f, 1500f + i * 300f, 861 + i, 0f);
                    AudioSynth.Tone(b, 0f, 0.2f, 180f, 70f, 0.5f, 0.001f, 0.06f, AudioSynth.Wave.Sine);
                    float[] notes = { 784f, 1175f, 1568f, 2349f };
                    for (int i = 0; i < notes.Length; i++)
                    {
                        AudioSynth.Tone(b, 0.16f + i * 0.09f, 0.9f, notes[i], notes[i], 0.26f, 0.001f, 0.24f, AudioSynth.Wave.Sine);
                        AudioSynth.Tone(b, 0.16f + i * 0.09f, 0.5f, notes[i] * 1.506f, notes[i] * 1.506f, 0.10f, 0.001f, 0.12f, AudioSynth.Wave.Sine);
                    }
                    AudioSynth.Noise(b, 0.16f, 1.2f, 0.12f, 0.2f, 0.5f, 0f, 3600f, 871, 0f);
                    AudioSynth.Echo(b, 0.13f, 0.25f, 2);
                    AudioSynth.Normalize(b, 0.9f);
                    break;
            }
            return b;
        }
    }
}
