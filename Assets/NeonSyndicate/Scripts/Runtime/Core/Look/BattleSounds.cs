using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of a crystal fight, synthesized like every sound in the game. Every family has its own voice: Ember
    /// crackles and burns, Storm snaps and thunders, Void is a deep thump that swallows the sound around it, Glass rings
    /// clean and chimes. The clips are made a few each frame after the first call, or at the moment one is first needed.
    /// </summary>
    public static partial class BattleSounds
    {
        /// <summary>Every clip. Each exists once for every family.</summary>
        public enum Clip
        {
            Tell, TellBig, Bolt, Beam, Zone, WardUp, WardHit, WardBreak, Guard, Parry, Catch, Slip, ClashStart, ClashWin, ClashLose, Shatter, Count,
            // Sprint F1, after Count so that every older number stays (recipes in Audio/BattleSounds.Family.cs and
            // BattleSounds.Moments.cs). Swing, Hit, HitBig, Charge, Special and Break are the six family sounds in their first variation.
            Swing, Hit, HitBig, Turn, Loaded, Hush, Charge, Special, Break, Drink, ParryRing, Grind, GrindBreak
        }

        /// <summary>How many places the clip table has for each family: every value of <see cref="Clip"/> (the place of Count stays empty).</summary>
        private const int ClipSlots = (int)Clip.GrindBreak + 1;

        private const int Families = 4, Sources = 14;

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static int _next, _warm = -1;

        /// <summary>Forgets clips and sources (they went with the scene). Called from BattleFx.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _next = 0;
            _warm = -1;
            _humAgain = 0f;
            ResetFamily();
        }

        /// <summary>Starts making every clip, two each frame, so that no fight has to wait for one.</summary>
        public static void Warm()
        {
            if (!Ready()) return;
            if (_warm < 0) _warm = 0;
        }

        /// <summary>Called once a frame by the battle effects: makes the next clips while warming up.</summary>
        internal static void Step()
        {
            if (_clips == null) return;
            StepFamily();
            if (_warm < 0) return;
            for (int made = 0; made < 2 && _warm < _clips.Length; _warm++)
            {
                if (_clips[_warm] != null || _warm / Families == (int)Clip.Count) continue;
                Get((Clip)(_warm / Families), (WarFamily)(_warm % Families));
                made++;
            }
            if (_warm >= _clips.Length) _warm = -1;
        }

        private static bool Ready()
        {
            if (_pool != null && _pool[0] != null) return true;
            Transform parent = BattleFx.Root;
            if (parent == null) return false;
            _clips = new AudioClip[ClipSlots * Families];
            AudioSource[] pool = new AudioSource[Sources];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Battle sound " + i);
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
            return true;
        }

        private static AudioClip Get(Clip c, WarFamily f)
        {
            int i = (int)c * Families + ((int)f & 3);
            if (_clips[i] == null)
            {
                FamilySound what;
                if (IsFamilyClip(c, out what))
                {
                    _clips[i] = FamilyClip(what, f, 0);
                    return _clips[i];
                }
                _clips[i] = RecordedSounds.ClipOrMade("Battle " + c + " " + f, () => Make(c, f));
            }
            return _clips[i];
        }

        private static float _humAgain;

        /// <summary>Plays a clip in the voice of a family at a point in the world.</summary>
        public static void Play(Clip c, WarFamily f, Vector3 at, float volume, float pitch)
        {
            if (c == Clip.Count || (int)c < 0 || (int)c >= ClipSlots || !Ready()) return;
            if (_warm < 0 && _clips[0] == null) _warm = 0;
            // The hum of a caught attack comes every second while he holds it: without a recording only now and then.
            if (c == Clip.Loaded && volume < 0.5f && !RecordedSounds.IsRecorded(Get(c, f)))
            {
                if (Time.unscaledTime < _humAgain) return;
                _humAgain = Time.unscaledTime + SoundCalmRules.HumGap;
            }
            Emit(Get(c, f), at, volume, pitch);
        }

        /// <summary>Gives a clip to a free voice of the pool, or to the oldest one when all are busy.</summary>
        private static void Emit(AudioClip clip, Vector3 at, float volume, float pitch)
        {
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
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch <= 0f ? 1f : pitch;
            RecordedSounds.Dress(s);
            s.Play();
        }

        // ------------------------------------------------------------------ the recipes (plain maths)

        /// <summary>The recipe of a clip in the voice of a family.</summary>
        public static float[] Make(Clip c, WarFamily f)
        {
            if (c > Clip.Count) return MakeMore(c, f);
            float[] b;
            switch (c)
            {
                case Clip.Tell:
                    b = AudioSynth.Buf(0.62f);
                    Swell(b, f, 0f, 0.50f, 0.65f);
                    Strike(b, f, 0.50f, 0.22f);
                    AudioSynth.LowPass(b, 3800f);
                    break;
                case Clip.TellBig:
                    b = AudioSynth.Buf(1.15f);
                    Swell(b, f, 0f, 0.95f, 1f);
                    AudioSynth.Tone(b, 0f, 0.95f, 55f, 82f, 0.30f, 0.5f, 0.05f, AudioSynth.Wave.Sine);
                    Strike(b, f, 0.95f, 0.35f);
                    AudioSynth.LowPass(b, 3400f);
                    break;
                case Clip.Bolt:
                    b = AudioSynth.Buf(0.55f);
                    AudioSynth.Noise(b, 0f, 0.22f, 0.40f, 0.02f, 0.08f, 5000f, 700f, 311, 0.2f);
                    Strike(b, f, 0f, 0.6f);
                    break;
                case Clip.Beam:
                    b = AudioSynth.Buf(1.3f);
                    Drone(b, f, 0f, 1.3f, 0.8f);
                    break;
                case Clip.Zone:
                    b = AudioSynth.Buf(1.5f);
                    Strike(b, f, 0f, 0.8f);
                    Rubble(b, f, 0.04f, 0.8f);
                    Drone(b, f, 0.15f, 1.2f, 0.3f);
                    break;
                case Clip.WardUp:
                    b = AudioSynth.Buf(0.85f);
                    Swell(b, f, 0f, 0.26f, 0.5f);
                    Strike(b, f, 0.26f, 0.5f);
                    Ring(b, 0.27f, Note(f, 0), 0.20f);
                    AudioSynth.Echo(b, 0.09f, 0.22f, 2);
                    break;
                case Clip.WardHit:
                    b = AudioSynth.Buf(0.50f);
                    AudioSynth.Tone(b, 0f, 0.14f, 240f, 130f, 0.50f, 0.001f, 0.04f, AudioSynth.Wave.Sine);
                    Strike(b, f, 0f, 0.5f);
                    Ring(b, 0.004f, Note(f, 1), 0.14f);
                    break;
                case Clip.WardBreak:
                    b = AudioSynth.Buf(1.3f);
                    Strike(b, f, 0f, 1f);
                    Rubble(b, f, 0.03f, 1f);
                    AudioSynth.Tone(b, 0.02f, 0.5f, Note(f, 0) * 0.5f, Note(f, 0) * 0.2f, 0.25f, 0.002f, 0.16f, AudioSynth.Wave.Triangle);
                    break;
                case Clip.Guard:
                    b = AudioSynth.Buf(0.60f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.8f, 0.0005f, 0.009f, 0f, 1600f, 321, 0f);
                    AudioSynth.Tone(b, 0f, 0.16f, 210f, 110f, 0.55f, 0.001f, 0.05f, AudioSynth.Wave.Sine);
                    Rubble(b, f, 0.01f, 0.5f);
                    break;
                case Clip.Parry:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.035f, 0.95f, 0.0005f, 0.009f, 0f, 1400f, 331, 0f);
                    Ring(b, 0f, 1568f, 0.34f);
                    Ring(b, 0.045f, 2349f, 0.20f);
                    Strike(b, f, 0f, 0.5f);
                    AudioSynth.Echo(b, 0.10f, 0.28f, 3);
                    break;
                case Clip.Catch:
                    b = AudioSynth.Buf(0.75f);
                    Swell(b, f, 0f, 0.20f, 0.5f);
                    AudioSynth.Noise(b, 0f, 0.20f, 0.35f, 0.16f, 0.02f, 4200f, 500f, 341, 0.3f);
                    Ring(b, 0.20f, Note(f, 0), 0.22f);
                    Ring(b, 0.27f, Note(f, 1), 0.16f);
                    Strike(b, f, 0.20f, 0.3f);
                    break;
                case Clip.Slip:
                    b = AudioSynth.Buf(0.60f);
                    AudioSynth.Noise(b, 0f, 0.36f, 0.60f, 0.06f, 0.12f, 6500f, 1100f, 351, 0f);
                    AudioSynth.Tone(b, 0f, 0.30f, 880f, 440f, 0.10f, 0.03f, 0.10f, AudioSynth.Wave.Sine);
                    Ring(b, 0.10f, Note(f, 1) * 1.5f, 0.05f);
                    break;
                case Clip.ClashStart:
                    b = AudioSynth.Buf(1.3f);
                    Strike(b, f, 0f, 1f);
                    Drone(b, f, 0.05f, 1.2f, 0.6f);
                    AudioSynth.Tone(b, 0.02f, 1.1f, 62f, 58f, 0.35f, 0.02f, 0.35f, AudioSynth.Wave.Triangle, 7f, 0.04f);
                    break;
                case Clip.ClashWin:
                    b = AudioSynth.Buf(1.4f);
                    Strike(b, f, 0f, 1f);
                    Rubble(b, f, 0.04f, 0.7f);
                    Ring(b, 0.03f, Note(f, 0), 0.22f);
                    Ring(b, 0.13f, Note(f, 0) * 1.26f, 0.20f);
                    Ring(b, 0.23f, Note(f, 0) * 1.5f, 0.22f);
                    AudioSynth.Echo(b, 0.12f, 0.25f, 2);
                    break;
                case Clip.ClashLose:
                    b = AudioSynth.Buf(1.1f);
                    Strike(b, f, 0f, 0.9f);
                    AudioSynth.Tone(b, 0.02f, 0.7f, 300f, 70f, 0.40f, 0.004f, 0.22f, AudioSynth.Wave.Saw);
                    AudioSynth.Noise(b, 0.02f, 0.8f, 0.35f, 0.004f, 0.25f, 1200f, 80f, 361, 0.7f);
                    AudioSynth.LowPass(b, 2600f);
                    break;
                default:
                    // Shatter: crystal creeps over the body for 0.35 s, holds for a blink, and breaks at 0.47 s.
                    b = AudioSynth.Buf(1.7f);
                    for (int i = 0; i < 14; i++)
                    {
                        float at = 0.34f * Mathf.Sqrt(i / 14f);
                        AudioSynth.Noise(b, at, 0.02f, 0.30f + 0.02f * i, 0.0005f, 0.007f, 0f, 1800f + i * 240f, 370 + i, 0f);
                    }
                    Swell(b, f, 0f, 0.36f, 0.4f);
                    Strike(b, f, 0.47f, 1f);
                    Rubble(b, f, 0.49f, 1f);
                    for (int i = 0; i < 10; i++) AudioSynth.Tone(b, 0.50f + i * 0.045f, 0.14f, 1700f + (i * 733 % 2300), 1700f + (i * 733 % 2300), 0.17f - i * 0.012f, 0.0005f, 0.03f, AudioSynth.Wave.Sine);
                    break;
            }
            // Void swallows sound: nothing bright is left of it.
            if (f == WarFamily.Void) AudioSynth.LowPass(b, 1500f);
            AudioSynth.Normalize(b, 0.9f);
            return b;
        }

        /// <summary>The two notes a family rings in: low and warm for Ember, a tense fourth for Storm, deep for Void, high and pure for Glass.</summary>
        private static float Note(WarFamily f, int which)
        {
            switch (f)
            {
                case WarFamily.Ember: return which == 0 ? 587f : 784f;
                case WarFamily.Storm: return which == 0 ? 1175f : 1568f;
                case WarFamily.Void: return which == 0 ? 196f : 233f;
                default: return which == 0 ? 2093f : 3136f;
            }
        }

        /// <summary>The moment something of this family lands.</summary>
        private static void Strike(float[] b, WarFamily f, float at, float power)
        {
            switch (f)
            {
                case WarFamily.Ember:
                    AudioSynth.Noise(b, at, 0.06f, 0.90f * power, 0.0005f, 0.018f, 3600f, 250f, 401, 0.2f);
                    AudioSynth.Tone(b, at, 0.34f, 150f, 55f, 0.60f * power, 0.001f, 0.11f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, at + 0.02f, 0.50f, 0.40f * power, 0.01f, 0.16f, 1300f, 110f, 402, 0.7f);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, at + 0.05f + i * 0.055f, 0.02f, 0.34f * power, 0.001f, 0.006f, 0f, 2000f, 410 + i, 0f);
                    break;
                case WarFamily.Storm:
                    AudioSynth.Noise(b, at, 0.04f, 0.95f * power, 0.0005f, 0.010f, 0f, 1700f, 421, 0f);
                    AudioSynth.Tone(b, at, 0.18f, 1900f, 240f, 0.40f * power, 0.001f, 0.05f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, at + 0.01f, 0.70f, 78f, 36f, 0.60f * power, 0.003f, 0.24f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, at + 0.03f, 0.85f, 0.45f * power, 0.01f, 0.30f, 800f, 60f, 422, 0.7f);
                    break;
                case WarFamily.Void:
                    // A short breath drawn in before the thump, then the thump, then nothing.
                    if (at >= 0.12f) AudioSynth.Noise(b, at - 0.12f, 0.12f, 0.35f * power, 0.11f, 0.004f, 900f, 60f, 431, 0.8f);
                    AudioSynth.Tone(b, at, 0.80f, 96f, 27f, 1.0f * power, 0.002f, 0.28f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, at, 0.30f, 48f, 40f, 0.50f * power, 0.004f, 0.10f, AudioSynth.Wave.Triangle);
                    AudioSynth.Noise(b, at, 0.10f, 0.40f * power, 0.001f, 0.03f, 600f, 50f, 432, 0.8f);
                    break;
                default:
                    AudioSynth.Noise(b, at, 0.025f, 0.50f * power, 0.0005f, 0.007f, 0f, 2800f, 441, 0f);
                    Ring(b, at, 2093f, 0.32f * power);
                    Ring(b, at + 0.05f, 3136f, 0.20f * power);
                    break;
            }
        }

        /// <summary>The voice of a family rising towards the moment it lands: this is what a sign sounds like.</summary>
        private static void Swell(float[] b, WarFamily f, float at, float seconds, float power)
        {
            switch (f)
            {
                case WarFamily.Ember:
                    AudioSynth.Noise(b, at, seconds, 0.50f * power, seconds * 0.92f, 0.03f, 1500f, 120f, 451, 0.7f);
                    AudioSynth.Tone(b, at, seconds, 98f, 196f, 0.30f * power, seconds * 0.9f, 0.03f, AudioSynth.Wave.Saw);
                    for (int i = 0; i < 9; i++) AudioSynth.Noise(b, at + seconds * Mathf.Sqrt(i / 9f), 0.02f, (0.16f + 0.03f * i) * power, 0.001f, 0.006f, 0f, 1900f, 460 + i, 0f);
                    break;
                case WarFamily.Storm:
                    AudioSynth.Tone(b, at, seconds, 330f, 1320f, 0.24f * power, seconds * 0.9f, 0.03f, AudioSynth.Wave.Sine, 17f, 0.012f);
                    AudioSynth.Tone(b, at, seconds, 82f, 330f, 0.22f * power, seconds * 0.9f, 0.03f, AudioSynth.Wave.Saw, 11f, 0.02f);
                    for (int i = 0; i < 10; i++) AudioSynth.Noise(b, at + seconds * Mathf.Sqrt(i / 10f), 0.02f, (0.14f + 0.025f * i) * power, 0.0005f, 0.006f, 0f, 2600f, 470 + i, 0f);
                    break;
                case WarFamily.Void:
                    AudioSynth.Tone(b, at, seconds, 120f, 44f, 0.60f * power, seconds * 0.95f, 0.01f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, at, seconds, 0.40f * power, seconds * 0.97f, 0.006f, 700f, 50f, 481, 0.8f);
                    break;
                default:
                    AudioSynth.Tone(b, at, seconds, 1047f, 1568f, 0.14f * power, seconds * 0.9f, 0.03f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 4; i++) Ring(b, at + seconds * i / 4f, 1047f * Mathf.Pow(1.189f, i), (0.07f + 0.03f * i) * power);
                    break;
            }
        }

        /// <summary>A steady voice: a beam that burns, a field that stays, two forces that grind.</summary>
        private static void Drone(float[] b, WarFamily f, float at, float seconds, float power)
        {
            switch (f)
            {
                case WarFamily.Ember:
                    AudioSynth.Noise(b, at, seconds, 0.55f * power, 0.04f, 0.10f, 1400f, 110f, 491, 0.7f);
                    AudioSynth.Tone(b, at, seconds, 110f, 104f, 0.22f * power, 0.04f, 0.10f, AudioSynth.Wave.Saw, 9f, 0.02f);
                    for (int i = 0; i < 12; i++) AudioSynth.Noise(b, at + seconds * (i * 0.618f % 1f) * 0.9f, 0.02f, 0.30f * power, 0.001f, 0.006f, 0f, 2100f, 500 + i, 0f);
                    break;
                case WarFamily.Storm:
                    AudioSynth.Tone(b, at, seconds, 330f, 334f, 0.28f * power, 0.03f, 0.10f, AudioSynth.Wave.Saw, 13f, 0.018f);
                    AudioSynth.Tone(b, at, seconds, 1320f, 1330f, 0.10f * power, 0.03f, 0.10f, AudioSynth.Wave.Sine, 19f, 0.01f);
                    for (int i = 0; i < 14; i++) AudioSynth.Noise(b, at + seconds * (i * 0.618f % 1f) * 0.9f, 0.025f, 0.34f * power, 0.0005f, 0.008f, 0f, 2800f, 520 + i, 0f);
                    break;
                case WarFamily.Void:
                    AudioSynth.Tone(b, at, seconds, 52f, 49f, 0.70f * power, 0.05f, 0.12f, AudioSynth.Wave.Sine, 3f, 0.03f);
                    AudioSynth.Tone(b, at, seconds, 104f, 98f, 0.25f * power, 0.05f, 0.12f, AudioSynth.Wave.Triangle, 5f, 0.02f);
                    AudioSynth.Noise(b, at, seconds, 0.25f * power, 0.08f, 0.12f, 500f, 40f, 541, 0.8f);
                    break;
                default:
                    AudioSynth.Tone(b, at, seconds, 2093f, 2093f, 0.10f * power, 0.04f, 0.12f, AudioSynth.Wave.Sine, 6f, 0.004f);
                    AudioSynth.Tone(b, at, seconds, 1568f, 1568f, 0.10f * power, 0.04f, 0.12f, AudioSynth.Wave.Sine, 5f, 0.004f);
                    AudioSynth.Noise(b, at, seconds, 0.12f * power, 0.05f, 0.12f, 0f, 4200f, 551, 0f);
                    break;
            }
        }

        /// <summary>Pieces coming loose and falling: crackle, short arcs, heavy stones, a rain of small bells.</summary>
        private static void Rubble(float[] b, WarFamily f, float at, float power)
        {
            switch (f)
            {
                case WarFamily.Ember:
                    for (int i = 0; i < 10; i++) AudioSynth.Noise(b, at + i * 0.05f, 0.025f, (0.42f - i * 0.03f) * power, 0.001f, 0.008f, 3000f, 900f, 560 + i, 0.2f);
                    AudioSynth.Noise(b, at, 0.6f, 0.30f * power, 0.01f, 0.20f, 1100f, 100f, 571, 0.7f);
                    break;
                case WarFamily.Storm:
                    for (int i = 0; i < 7; i++)
                    {
                        AudioSynth.Noise(b, at + i * 0.07f, 0.02f, (0.45f - i * 0.05f) * power, 0.0005f, 0.006f, 0f, 2400f, 580 + i, 0f);
                        AudioSynth.Tone(b, at + i * 0.07f, 0.05f, 1500f - i * 120f, 500f, (0.16f - i * 0.015f) * power, 0.0005f, 0.015f, AudioSynth.Wave.Saw);
                    }
                    break;
                case WarFamily.Void:
                    for (int i = 0; i < 4; i++) AudioSynth.Tone(b, at + 0.06f + i * 0.13f, 0.16f, 70f - i * 6f, 34f, (0.45f - i * 0.08f) * power, 0.002f, 0.05f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, at, 0.5f, 0.25f * power, 0.005f, 0.16f, 500f, 50f, 591, 0.8f);
                    break;
                default:
                    for (int i = 0; i < 14; i++) AudioSynth.Tone(b, at + i * 0.036f, 0.16f, 1900f + (i * 733 % 2600), 1900f + (i * 733 % 2600), (0.24f - i * 0.012f) * power, 0.0005f, 0.035f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, at + 0.03f, 0.6f, 0.20f * power, 0.002f, 0.18f, 0f, 3400f, 601, 0f);
                    break;
            }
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
