using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The sounds of the hands themselves: what a fist, a palm, a clap or a grab sounds like before the family speaks.</summary>
    public enum HandSound
    {
        /// <summary>A light punch of the chain: a knuckle crack.</summary>
        Knuckle,
        /// <summary>The end of the chain: a heavy fist.</summary>
        Fist,
        /// <summary>The charged fist gathers: it rises until it is full.</summary>
        Gather,
        /// <summary>The charged fist lets go: a boom and a wave that runs away.</summary>
        Shock,
        /// <summary>The ground pound lands.</summary>
        Pound,
        /// <summary>The uppercut lifts them.</summary>
        Rise,
        /// <summary>The slam drives them into the ground.</summary>
        Slam,
        /// <summary>The dash punch: air torn open.</summary>
        Dash,
        /// <summary>An open palm strikes: a flat slap.</summary>
        Slap,
        /// <summary>One shard leaves a fingertip.</summary>
        Shard,
        /// <summary>The small clap.</summary>
        ClapSmall,
        /// <summary>The great clap: a thunderclap with a long tail.</summary>
        ClapGreat,
        /// <summary>The beam of both palms opens.</summary>
        BeamStart,
        /// <summary>The beam holds (one second that loops without a seam).</summary>
        BeamLoop,
        /// <summary>The beam ends.</summary>
        BeamEnd,
        /// <summary>The giant hand closes.</summary>
        Grab,
        /// <summary>The giant hand crushes.</summary>
        Crush,
        /// <summary>The giant hand throws.</summary>
        Fling
    }

    /// <summary>
    /// The hand sounds, as plain sample maths, in the voice of the four families: Ember adds coal and a low roar, Storm a
    /// snap and a tearing buzz, Void swallows everything bright and drops a stone into a well, Glass rings and scatters
    /// splinters. Every clip holds the hand (crack, slap, clap), the family and a low thump by its size. Clips are made the
    /// first time they are asked for and kept; playing uses a small pool of its own under the battle effects.
    /// </summary>
    public static class HandSounds
    {
        /// <summary>How many hand sounds and families there are.</summary>
        public const int Kinds = 18, Families = 4;

        private const int Sources = 10;

        private static readonly float[] Length =
        {
            0.13f, 0.30f, 0.90f, 0.75f, 0.95f, 0.50f, 0.85f, 0.40f, 0.16f,
            0.14f, 0.36f, 1.05f, 0.50f, 1.00f, 0.60f, 0.50f, 0.60f, 0.50f
        };

        /// <summary>How loud each kind is made, in decibels as the ear weighs it (BattleSounds.Loudness).</summary>
        private static readonly float[] Level =
        {
            -24f, -21f, -25f, -19.5f, -19f, -21.5f, -19f, -23f, -23f,
            -27f, -21.5f, -18.5f, -22f, -25f, -22f, -22f, -20.5f, -21.5f
        };

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static BattleVoiceGate _gate;
        private static int _next, _plays;

        /// <summary>Forgets clips and sources (they went with the scene). Called from HandFx.ResetStatics through the fists.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _gate = null;
            _next = 0;
            _plays = 0;
        }

        /// <summary>The length of a hand sound in seconds.</summary>
        public static float Seconds(HandSound s) { return Length[Mathf.Clamp((int)s, 0, Kinds - 1)]; }

        /// <summary>The level a hand sound is made at, in decibels as the ear weighs it.</summary>
        public static float LevelOf(HandSound s) { return Level[Mathf.Clamp((int)s, 0, Kinds - 1)]; }

        // ------------------------------------------------------------------ playing

        /// <summary>
        /// Plays a hand sound in the voice of a family at a point in the world, with a small change of pitch each time.
        /// Refuses when three of this kind started in the last 60 ms, so sixty shards do not make sixty voices.
        /// </summary>
        public static void Play(HandSound s, WarFamily f, Vector3 at, float volume)
        {
            if (!Ready()) return;
            int kind = Mathf.Clamp((int)s, 0, Kinds - 1), busy = 0;
            for (int i = 0; i < _pool.Length; i++)
                if (_pool[i] != null && _pool[i].isPlaying) busy++;
            if (_gate == null) _gate = new BattleVoiceGate(Kinds);
            if (!_gate.Allow(kind, Time.unscaledTime, Mathf.Min(busy, BattleVoiceGate.Total - 1))) return;
            AudioClip clip = Clip((HandSound)kind, f);
            if (clip == null) return;
            AudioSource src = null;
            for (int i = 0; i < _pool.Length && src == null; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o != null && !o.isPlaying) src = o;
            }
            if (src == null) src = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            if (src == null) return;
            _plays++;
            src.transform.position = at;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            src.pitch = kind == (int)HandSound.BeamLoop ? 1f : 0.95f + 0.10f * BattleSounds.Jit(_plays, kind);
            if (kind == (int)HandSound.BeamLoop) RecordedSounds.Weigh(src);
            else if (!RecordedSounds.Dress(src)) return;
            src.Play();
        }

        /// <summary>The clip of a hand sound in a family, for somebody who loops it on a source of his own (the beam). Null without the engine's sound.</summary>
        public static AudioClip Clip(HandSound s, WarFamily f)
        {
            if (_clips == null) _clips = new AudioClip[Kinds * Families];
            int i = Mathf.Clamp((int)s, 0, Kinds - 1) * Families + ((int)f & 3);
            if (_clips[i] == null)
            {
                _clips[i] = RecordedSounds.ClipOrMade("Hand " + s + " " + f, () => Make(s, f));
            }
            return _clips[i];
        }

        private static bool Ready()
        {
            if (_pool != null && _pool[0] != null) return true;
            Transform parent = BattleFx.Root;
            if (parent == null) return false;
            AudioSource[] pool = new AudioSource[Sources];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Hand sound " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                s.spatialBlend = 1f;
                s.minDistance = 4f;
                s.maxDistance = 60f;
                pool[i] = s;
            }
            _pool = pool;
            _clips = null;
            return true;
        }

        // ------------------------------------------------------------------ the recipes (plain maths, tested offline)

        /// <summary>The samples of a hand sound in a family: starts and ends at zero, never peaks above 0.92.</summary>
        public static float[] Make(HandSound s, WarFamily f)
        {
            int kind = Mathf.Clamp((int)s, 0, Kinds - 1), fam = (int)f & 3, seed = 9100 + kind * 40 + fam * 7;
            float seconds = Length[kind];
            float[] b = AudioSynth.Buf(seconds);
            // Ember sits lowest, Glass highest.
            float p = fam == 0 ? 0.86f : fam == 1 ? 1.12f : fam == 2 ? 0.74f : 1.30f;
            Hand((HandSound)kind, b, p, seed);
            Voice((HandSound)kind, fam, b, seconds, p, seed + 500);
            if (fam == 2) AudioSynth.LowPass(b, 2000f);
            if (kind == (int)HandSound.BeamLoop)
            {
                float[] loop = AudioSynth.Looped(b, 0.12f);
                Finish(loop, Level[kind], 0f, 0f);
                return loop;
            }
            Finish(b, Level[kind], 0.0004f, kind == (int)HandSound.Knuckle || kind == (int)HandSound.Shard ? 0.004f : 0.008f);
            return b;
        }

        /// <summary>The hand alone: bone, skin and air, and the thump its size asks for.</summary>
        private static void Hand(HandSound s, float[] b, float p, int seed)
        {
            switch (s)
            {
                case HandSound.Knuckle:
                    AudioSynth.Noise(b, 0f, 0.030f, 1.0f, 0.0006f, 0.007f, 5200f, 900f, seed);
                    AudioSynth.Tone(b, 0f, 0.09f, 210f * p, 92f * p, 0.55f, 0.002f, 0.028f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.004f, 0.06f, 0.35f, 0.002f, 0.018f, 1800f, 220f, seed + 1, 0.5f);
                    break;
                case HandSound.Fist:
                    AudioSynth.Noise(b, 0f, 0.040f, 1.0f, 0.0006f, 0.009f, 4600f, 600f, seed);
                    AudioSynth.Tone(b, 0f, 0.24f, 160f * p, 48f * p, 0.80f, 0.003f, 0.075f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.006f, 0.20f, 0.45f, 0.004f, 0.06f, 1300f, 120f, seed + 1, 0.7f);
                    break;
                case HandSound.Gather:
                    AudioSynth.Tone(b, 0f, 0.90f, 70f * p, 250f * p, 0.30f, 0.80f, 0.03f, AudioSynth.Wave.Triangle, 9f, 0.02f);
                    AudioSynth.Noise(b, 0f, 0.90f, 0.35f, 0.84f, 0.02f, 2400f, 500f, seed, 0.4f);
                    for (int i = 0; i < 9; i++)
                    {
                        // Chips that fly into the fist: ticks that come closer together.
                        float at = 0.84f * Mathf.Sqrt((i + BattleSounds.Jit(seed, i)) / 9f);
                        AudioSynth.Noise(b, at, 0.014f, 0.16f + 0.03f * i, 0.0005f, 0.004f, 0f, 2200f, seed + 20 + i);
                    }
                    break;
                case HandSound.Shock:
                    AudioSynth.Noise(b, 0f, 0.05f, 1.0f, 0.0006f, 0.012f, 4200f, 400f, seed);
                    AudioSynth.Tone(b, 0f, 0.55f, 120f * p, 34f * p, 0.90f, 0.004f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.03f, 0.70f, 0.55f, 0.05f, 0.22f, 900f, 70f, seed + 1, 0.8f);
                    break;
                case HandSound.Pound:
                case HandSound.Slam:
                    AudioSynth.Noise(b, 0f, 0.06f, 1.0f, 0.0006f, 0.014f, 3600f, 300f, seed);
                    AudioSynth.Tone(b, 0f, 0.70f, (s == HandSound.Slam ? 105f : 92f) * p, 28f * p, 1.0f, 0.004f, 0.20f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.01f, 0.40f, 58f * p, 40f * p, 0.30f, 0.01f, 0.14f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0.04f, 0.80f, 0.50f, 0.04f, 0.26f, 700f, 60f, seed + 1, 0.9f);
                    for (int i = 0; i < 6; i++)
                    {
                        // Rubble that comes down again.
                        float at = 0.22f + 0.50f * (i + BattleSounds.Jit(seed + 3, i)) / 6f;
                        AudioSynth.Noise(b, at, 0.05f, 0.30f - 0.03f * i, 0.001f, 0.014f, 2200f, 350f, seed + 30 + i, 0.3f);
                    }
                    break;
                case HandSound.Rise:
                    AudioSynth.Noise(b, 0f, 0.035f, 0.9f, 0.0006f, 0.008f, 4400f, 700f, seed);
                    AudioSynth.Tone(b, 0f, 0.42f, 80f * p, 300f * p, 0.50f, 0.03f, 0.16f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.02f, 0.45f, 0.40f, 0.10f, 0.14f, 2600f, 500f, seed + 1, 0.3f);
                    break;
                case HandSound.Dash:
                    AudioSynth.Noise(b, 0f, 0.38f, 0.80f, 0.05f, 0.10f, 3000f, 500f, seed, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.30f, 320f * p, 110f * p, 0.30f, 0.01f, 0.10f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0.20f, 0.05f, 0.9f, 0.0008f, 0.012f, 4200f, 500f, seed + 1);
                    AudioSynth.Tone(b, 0.20f, 0.18f, 150f * p, 50f * p, 0.70f, 0.003f, 0.06f, AudioSynth.Wave.Sine);
                    break;
                case HandSound.Slap:
                    AudioSynth.Noise(b, 0f, 0.045f, 1.0f, 0.0005f, 0.010f, 6500f, 1300f, seed);
                    AudioSynth.Noise(b, 0.002f, 0.10f, 0.45f, 0.002f, 0.030f, 2400f, 500f, seed + 1, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.10f, 260f * p, 150f * p, 0.25f, 0.002f, 0.030f, AudioSynth.Wave.Sine);
                    break;
                case HandSound.Shard:
                    AudioSynth.Noise(b, 0f, 0.05f, 0.8f, 0.0006f, 0.010f, 7000f, 2200f, seed);
                    AudioSynth.Tone(b, 0f, 0.12f, 1500f * p, 900f * p, 0.25f, 0.001f, 0.030f, AudioSynth.Wave.Sine);
                    break;
                case HandSound.ClapSmall:
                    AudioSynth.Noise(b, 0f, 0.05f, 1.0f, 0.0005f, 0.011f, 6000f, 1000f, seed);
                    AudioSynth.Noise(b, 0.012f, 0.05f, 0.6f, 0.0005f, 0.012f, 4200f, 800f, seed + 1);
                    AudioSynth.Tone(b, 0f, 0.26f, 170f * p, 70f * p, 0.50f, 0.003f, 0.07f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.02f, 0.30f, 0.30f, 0.01f, 0.09f, 1800f, 300f, seed + 2, 0.5f);
                    break;
                case HandSound.ClapGreat:
                    AudioSynth.Noise(b, 0f, 0.07f, 1.0f, 0.0005f, 0.016f, 6000f, 700f, seed);
                    AudioSynth.Noise(b, 0.015f, 0.07f, 0.7f, 0.0005f, 0.016f, 3800f, 500f, seed + 1);
                    AudioSynth.Tone(b, 0f, 0.80f, 110f * p, 30f * p, 1.0f, 0.004f, 0.22f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.04f, 1.00f, 0.60f, 0.03f, 0.34f, 800f, 50f, seed + 2, 0.9f);
                    AudioSynth.Echo(b, 0.11f, 0.32f, 3);
                    break;
                case HandSound.BeamStart:
                    AudioSynth.Noise(b, 0f, 0.04f, 0.9f, 0.0006f, 0.010f, 5200f, 900f, seed);
                    AudioSynth.Tone(b, 0f, 0.48f, 90f * p, 220f * p, 0.50f, 0.20f, 0.20f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0.02f, 0.48f, 0.45f, 0.25f, 0.20f, 2600f, 300f, seed + 1, 0.4f);
                    break;
                case HandSound.BeamLoop:
                    AudioSynth.Tone(b, 0f, 1.0f, 110f * p, 110f * p, 0.40f, 0.01f, 0f, AudioSynth.Wave.Saw, 7f, 0.03f);
                    AudioSynth.Tone(b, 0f, 1.0f, 221f * p, 221f * p, 0.18f, 0.01f, 0f, AudioSynth.Wave.Triangle, 11f, 0.02f);
                    AudioSynth.Noise(b, 0f, 1.0f, 0.40f, 0.01f, 0f, 2200f, 260f, seed, 0.5f);
                    break;
                case HandSound.BeamEnd:
                    AudioSynth.Tone(b, 0f, 0.50f, 220f * p, 50f * p, 0.50f, 0.005f, 0.16f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0f, 0.55f, 0.50f, 0.005f, 0.16f, 2200f, 200f, seed, 0.5f);
                    AudioSynth.Tone(b, 0f, 0.30f, 95f * p, 40f * p, 0.50f, 0.004f, 0.09f, AudioSynth.Wave.Sine);
                    break;
                case HandSound.Grab:
                    AudioSynth.Noise(b, 0f, 0.30f, 0.50f, 0.22f, 0.04f, 1800f, 200f, seed, 0.6f);
                    AudioSynth.Noise(b, 0.27f, 0.05f, 1.0f, 0.0006f, 0.012f, 4000f, 500f, seed + 1);
                    AudioSynth.Tone(b, 0.27f, 0.22f, 130f * p, 50f * p, 0.80f, 0.003f, 0.07f, AudioSynth.Wave.Sine);
                    break;
                case HandSound.Crush:
                    AudioSynth.Tone(b, 0f, 0.55f, 70f * p, 44f * p, 0.60f, 0.05f, 0.25f, AudioSynth.Wave.Saw);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.03f + 0.46f * (i + BattleSounds.Jit(seed, i)) / 8f;
                        AudioSynth.Noise(b, at, 0.035f, 0.55f + 0.05f * i, 0.0006f, 0.009f, 3800f, 600f, seed + 10 + i);
                    }
                    AudioSynth.Noise(b, 0f, 0.58f, 0.30f, 0.30f, 0.12f, 900f, 90f, seed + 1, 0.8f);
                    break;
                default:
                    AudioSynth.Noise(b, 0f, 0.42f, 0.75f, 0.10f, 0.12f, 2800f, 400f, seed, 0.3f);
                    AudioSynth.Tone(b, 0f, 0.36f, 110f * p, 320f * p, 0.35f, 0.10f, 0.12f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.10f, 0.04f, 0.8f, 0.0006f, 0.010f, 5000f, 900f, seed + 1);
                    break;
            }
        }

        /// <summary>What the family adds on top of the hand. Weight grows with the length of the sound.</summary>
        private static void Voice(HandSound s, int fam, float[] b, float seconds, float p, int seed)
        {
            float w = Mathf.Clamp(0.25f + seconds * 0.5f, 0.3f, 0.7f), tail = Mathf.Max(0.05f, seconds - 0.03f);
            bool rises = s == HandSound.Gather || s == HandSound.BeamStart;
            bool holds = s == HandSound.BeamLoop;
            float start = rises ? tail * 0.45f : 0.008f, span = rises ? tail * 0.5f : tail;
            switch (fam)
            {
                case 0:
                {
                    // Coal: a low roar and crackle that lingers.
                    AudioSynth.Noise(b, start, span, w * 0.8f, rises ? span * 0.9f : 0.02f, holds ? 0f : span * 0.35f, 1100f, 90f, seed, 0.8f);
                    int grains = Mathf.Clamp((int)(seconds * 14f), 2, 12);
                    for (int i = 0; i < grains; i++)
                    {
                        float at = start + span * 0.9f * (i + BattleSounds.Jit(seed, i)) / grains;
                        AudioSynth.Noise(b, at, 0.016f, w * (0.55f - 0.02f * i), 0.0005f, 0.005f, 0f, 1400f + 900f * BattleSounds.Jit(seed + 1, i), seed + 20 + i);
                    }
                    break;
                }
                case 1:
                {
                    // A whip: the snap first, then tight tearing, gone at once.
                    AudioSynth.Noise(b, rises ? start : 0f, Mathf.Min(span, 0.03f), w * 1.3f, 0.0004f, 0.006f, 0f, 3200f, seed);
                    float buzz = holds ? span : Mathf.Min(span, 0.22f);
                    AudioSynth.Tone(b, start, buzz, 96f * p, 88f * p, w * 0.45f, 0.002f, holds ? 0f : buzz * 0.4f, AudioSynth.Wave.Square, 53f, 0.25f);
                    AudioSynth.Noise(b, start, buzz, w * 0.5f, 0.002f, holds ? 0f : buzz * 0.35f, 6000f, 2400f, seed + 1);
                    break;
                }
                case 2:
                {
                    // A breath drawn in, then a stone into a well.
                    float breath = holds ? 0f : Mathf.Min(0.12f, seconds * 0.3f);
                    if (breath > 0.03f && !rises) AudioSynth.Noise(b, 0f, breath, w * 0.5f, breath * 0.95f, 0.004f, 900f, 120f, seed, 0.9f);
                    AudioSynth.Tone(b, start, span, 74f * p, (rises ? 120f : 30f) * p, w * 1.1f, rises ? span * 0.8f : 0.01f, holds ? 0f : span * 0.4f, AudioSynth.Wave.Sine, 3f, 0.04f);
                    AudioSynth.Noise(b, start, span, w * 0.4f, 0.03f, holds ? 0f : span * 0.4f, 500f, 50f, seed + 1, 1f);
                    break;
                }
                default:
                {
                    // A clear rim that rings, and splinters.
                    float ring = holds ? span : Mathf.Min(span, 0.5f);
                    AudioSynth.Tone(b, start, ring, 2350f * p * 0.77f, 2330f * p * 0.77f, w * 0.40f, 0.001f, holds ? 0f : ring * 0.30f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, start, ring * 0.8f, 3620f * p * 0.77f, 3600f * p * 0.77f, w * 0.20f, 0.001f, holds ? 0f : ring * 0.22f, AudioSynth.Wave.Sine);
                    int chips = Mathf.Clamp((int)(seconds * 10f), 1, 8);
                    for (int i = 0; i < chips; i++)
                    {
                        float at = start + span * 0.8f * (i + BattleSounds.Jit(seed, i)) / chips, hz = 2800f + 2600f * BattleSounds.Jit(seed + 1, i);
                        AudioSynth.Tone(b, at, 0.05f, hz, hz * 0.98f, w * 0.22f, 0.0006f, 0.014f, AudioSynth.Wave.Sine);
                    }
                    break;
                }
            }
        }

        /// <summary>The last step: no click at either end, as loud as its kind asks, never above 0.92.</summary>
        private static void Finish(float[] b, float levelDb, float fadeIn, float fadeOut)
        {
            int head = fadeIn <= 0f ? 0 : Mathf.Min(b.Length / 2, Mathf.Max(2, (int)(fadeIn * AudioSynth.Rate)));
            int tail = fadeOut <= 0f ? 0 : Mathf.Min(b.Length / 2, Mathf.Max(2, (int)(fadeOut * AudioSynth.Rate)));
            for (int i = 0; i < head; i++) b[i] *= i / (float)head;
            for (int i = 0; i < tail; i++) b[b.Length - 1 - i] *= i / (float)tail;
            float peak = 0f;
            for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
            if (peak < 1e-6f) return;
            float gain = Mathf.Pow(10f, (levelDb - BattleSounds.Loudness(b)) / 20f);
            if (peak * gain > 0.92f) gain = 0.92f / peak;
            for (int i = 0; i < b.Length; i++) b[i] *= gain;
        }
    }
}
