using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds around a shot, synthesized like every sound in the game: a short sound per hit marker, the glass tick of a
    /// burnt out chip, the clank of a plate chunk, one extra layer per gun maker (Brassjaw thumps, Cinderline crackles,
    /// Saltglass pings, Dunehold hisses, Oddwire wobbles, Veyra shimmers like a choir) and the tail of a shot: long and
    /// rolling outdoors, short and tight under a roof. Clips are made once, one-shots play from a small pool of sources at
    /// the player's effects volume.
    /// </summary>
    public static class LookGunSounds
    {
        /// <summary>Every clip of the bank. The marker sounds follow the order of HitMarkKind.</summary>
        public enum Clip
        {
            MarkHit, MarkCrit, MarkWeak, MarkArmor, MarkBreak, MarkShield, MarkKill, MarkBurst, ChipTick, PlateClank,
            Saltglass, Brassjaw, Veyra, Cinderline, Dunehold, Oddwire, TailOut, TailIn, Count
        }

        private static AudioClip[] _clips;
        private static AudioSource[] _pool;
        private static float[] _last;
        private static int _next;
        private static float _pitch = 1f;
        private static int _pitchFrame = -1;
        private static float _roofAt;
        private static bool _roof;

        /// <summary>True once the clips and sources exist.</summary>
        public static bool Ready { get { return _clips != null && _pool != null && _pool.Length > 0 && _pool[0] != null; } }

        /// <summary>Forgets clips and sources (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _clips = null;
            _pool = null;
            _last = null;
            _next = 0;
            _pitch = 1f;
            _pitchFrame = -1;
            _roofAt = 0f;
            _roof = false;
        }

        /// <summary>Builds every clip once and the source pool under parent.</summary>
        public static void Init(Transform parent)
        {
            if (Ready) return;
            if (_clips == null)
            {
                AudioClip[] clips = new AudioClip[(int)Clip.Count];
                for (int i = 0; i < clips.Length; i++)
                {
                    float[] data = Make((Clip)i);
                    AudioClip c = AudioClip.Create("Gun " + (Clip)i, data.Length, 1, AudioSynth.Rate, false);
                    c.SetData(data, 0);
                    clips[i] = c;
                }
                _clips = clips;
            }
            AudioSource[] pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("Gun Sound " + i);
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                pool[i] = s;
            }
            _pool = pool;
            _last = new float[(int)Clip.Count];
            for (int i = 0; i < _last.Length; i++) _last[i] = -9f;
        }

        // ------------------------------------------------------------------ what plays when

        /// <summary>The sound of a hit marker.</summary>
        public static void Mark(HitMarkKind kind, float scale)
        {
            if (kind == HitMarkKind.None) return;
            float v;
            switch (kind)
            {
                case HitMarkKind.Hit: v = 0.20f; break;
                case HitMarkKind.Armor: v = 0.30f; break;
                case HitMarkKind.Shield: v = 0.26f; break;
                case HitMarkKind.Kill: v = 0.46f; break;
                case HitMarkKind.BurstKill: v = 0.55f; break;
                default: v = 0.36f; break;
            }
            Play((Clip)((int)kind - 1), Vector3.zero, v * scale, Random.Range(0.97f, 1.04f), 0f, 60f, 0.045f);
        }

        /// <summary>
        /// The layers over a shot: the maker's own sound, the tail, and the maker's pitch for the crystal shot sound that
        /// plays right after this call (CrystalSounds asks TakePitch).
        /// </summary>
        public static void Shot(WeaponDef d, CrystalBehavior b, bool charged, Vector3 at, bool player)
        {
            if (d == null || !Ready) return;
            LootGun gun = d.Loot;
            if (gun != null)
            {
                _pitch = LookGunRules.MakerPitch(gun.Maker);
                _pitchFrame = Time.frameCount;
                Play(LayerOf(gun.Maker), at, player ? 0.34f : 0.22f, Random.Range(0.96f, 1.05f), 0.7f, 70f, b == CrystalBehavior.PrismThread ? 0.5f : 0.07f);
            }
            bool roof = player ? UnderRoof(at) : false;
            float v = LookGunRules.TailVolume(b, charged) * (player ? 1f : 0.6f);
            Play(roof ? Clip.TailIn : Clip.TailOut, at, roof ? v * 1.2f : v, Random.Range(0.94f, 1.06f), roof ? 0.4f : 0.6f, roof ? 40f : 260f, 0.12f);
        }

        /// <summary>The maker's pitch for the shot of this very frame, once; 1 at any other time.</summary>
        public static float TakePitch()
        {
            float p = _pitchFrame == Time.frameCount ? _pitch : 1f;
            _pitchFrame = -1;
            return p;
        }

        /// <summary>The clip a maker adds to its shots.</summary>
        public static Clip LayerOf(LootMaker m)
        {
            switch (m)
            {
                case LootMaker.Saltglass: return Clip.Saltglass;
                case LootMaker.Brassjaw: return Clip.Brassjaw;
                case LootMaker.Veyra: return Clip.Veyra;
                case LootMaker.Cinderline: return Clip.Cinderline;
                case LootMaker.Dunehold: return Clip.Dunehold;
                default: return Clip.Oddwire;
            }
        }

        /// <summary>True when something is close overhead; looked up at most twice a second.</summary>
        private static bool UnderRoof(Vector3 at)
        {
            float now = Time.unscaledTime;
            if (now < _roofAt) return _roof;
            _roofAt = now + 0.5f;
            _roof = Physics.Raycast(at + Vector3.up * 0.3f, Vector3.up, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            return _roof;
        }

        /// <summary>A one-shot: spatial 0 plays it at the ear, 1 fully at the place.</summary>
        public static void Play(Clip c, Vector3 at, float volume, float pitch, float spatial, float maxDistance, float minGap)
        {
            if (!Ready) return;
            float now = Time.unscaledTime;
            int ci = (int)c;
            if (now - _last[ci] < minGap) return;
            _last[ci] = now;
            AudioSource s = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                AudioSource o = _pool[(_next + i) % _pool.Length];
                if (o == null || o.isPlaying) continue;
                s = o;
                _next = (_next + i + 1) % _pool.Length;
                break;
            }
            if (s == null)
            {
                s = _pool[_next];
                _next = (_next + 1) % _pool.Length;
            }
            if (s == null) return;
            s.transform.position = at;
            s.clip = _clips[ci];
            s.volume = Mathf.Clamp01(volume) * Settings.SfxVolume;
            s.pitch = pitch * (Time.timeScale < 0.7f && Time.timeScale > 0f && spatial > 0f ? 0.78f : 1f);
            s.spatialBlend = spatial;
            s.minDistance = 4f;
            s.maxDistance = maxDistance;
            s.Play();
        }

        // ------------------------------------------------------------------ recipes (plain maths)

        /// <summary>The samples of one clip.</summary>
        public static float[] Make(Clip c)
        {
            const AudioSynth.Wave sine = AudioSynth.Wave.Sine;
            float[] b;
            switch (c)
            {
                case Clip.MarkHit:
                    b = AudioSynth.Buf(0.07f);
                    AudioSynth.Noise(b, 0f, 0.012f, 0.6f, 0f, 0.005f, 0f, 2600f, 3);
                    AudioSynth.Tone(b, 0f, 0.05f, 2300f, 1700f, 0.6f, 0.0005f, 0.014f, sine);
                    break;
                case Clip.MarkCrit:
                    b = AudioSynth.Buf(0.22f);
                    AudioSynth.Noise(b, 0f, 0.014f, 0.5f, 0f, 0.006f, 0f, 3000f, 5);
                    AudioSynth.Tone(b, 0f, 0.2f, 1760f, 1760f, 0.55f, 0.0008f, 0.05f, sine);
                    AudioSynth.Tone(b, 0.03f, 0.18f, 2637f, 2637f, 0.45f, 0.0008f, 0.045f, sine);
                    break;
                case Clip.MarkWeak:
                    b = AudioSynth.Buf(0.2f);
                    AudioSynth.Noise(b, 0f, 0.01f, 0.5f, 0f, 0.004f, 0f, 4200f, 7);
                    AudioSynth.Tone(b, 0f, 0.18f, 3136f, 3136f, 0.6f, 0.0004f, 0.036f, sine);
                    AudioSynth.Tone(b, 0f, 0.14f, 4699f, 4699f, 0.32f, 0.0004f, 0.026f, sine);
                    AudioSynth.Tone(b, 0f, 0.05f, 880f, 700f, 0.3f, 0.0008f, 0.014f, sine);
                    break;
                case Clip.MarkArmor:
                    b = AudioSynth.Buf(0.16f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.6f, 0f, 0.01f, 1800f, 0f, 9);
                    AudioSynth.Tone(b, 0f, 0.13f, 430f, 350f, 0.6f, 0.001f, 0.03f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0f, 0.1f, 1130f, 1090f, 0.22f, 0.001f, 0.022f, sine);
                    break;
                case Clip.MarkBreak:
                    b = AudioSynth.Buf(0.42f);
                    AudioSynth.Noise(b, 0f, 0.09f, 0.8f, 0f, 0.03f, 5200f, 500f, 11);
                    AudioSynth.Tone(b, 0f, 0.14f, 300f, 160f, 0.5f, 0.001f, 0.04f, AudioSynth.Wave.Triangle);
                    for (int i = 0; i < 6; i++) AudioSynth.Tone(b, 0.02f + i * 0.045f, 0.12f, 3300f - i * 310f, 3200f - i * 310f, 0.26f, 0.0005f, 0.03f, sine);
                    break;
                case Clip.MarkShield:
                    b = AudioSynth.Buf(0.14f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.5f, 0.001f, 0.016f, 700f, 0f, 13);
                    AudioSynth.Tone(b, 0f, 0.11f, 215f, 165f, 0.7f, 0.001f, 0.03f, sine);
                    break;
                case Clip.MarkKill:
                    b = AudioSynth.Buf(0.55f);
                    Shatter(b, 9, 0.22f, 17);
                    AudioSynth.Tone(b, 0f, 0.16f, 150f, 58f, 0.7f, 0.001f, 0.05f, sine);
                    break;
                case Clip.MarkBurst:
                    b = AudioSynth.Buf(0.95f);
                    Shatter(b, 15, 0.38f, 23);
                    AudioSynth.Tone(b, 0f, 0.3f, 120f, 40f, 0.9f, 0.001f, 0.09f, sine);
                    foreach (float f in new[] { 784f, 988f, 1175f, 1568f }) AudioSynth.Tone(b, 0.03f, 0.8f, f, f, 0.16f, 0.004f, 0.22f, sine);
                    AudioSynth.Echo(b, 0.09f, 0.3f, 3);
                    break;
                case Clip.ChipTick:
                    b = AudioSynth.Buf(0.09f);
                    AudioSynth.Tone(b, 0f, 0.07f, 4200f, 4150f, 0.5f, 0.0003f, 0.014f, sine);
                    AudioSynth.Tone(b, 0f, 0.05f, 6100f, 6000f, 0.3f, 0.0003f, 0.009f, sine);
                    AudioSynth.Noise(b, 0f, 0.004f, 0.3f, 0f, 0.002f, 0f, 4000f, 29);
                    break;
                case Clip.PlateClank:
                    b = AudioSynth.Buf(0.24f);
                    AudioSynth.Noise(b, 0f, 0.03f, 0.5f, 0f, 0.01f, 3500f, 200f, 31);
                    AudioSynth.Tone(b, 0f, 0.2f, 520f, 500f, 0.45f, 0.0008f, 0.05f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0f, 0.2f, 1390f, 1370f, 0.3f, 0.0008f, 0.045f, sine);
                    AudioSynth.Tone(b, 0f, 0.14f, 2210f, 2190f, 0.16f, 0.0008f, 0.03f, sine);
                    break;
                case Clip.Saltglass:
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Tone(b, 0f, 0.48f, 2349f, 2349f, 0.5f, 0.0008f, 0.11f, sine);
                    AudioSynth.Tone(b, 0f, 0.4f, 3520f, 3520f, 0.26f, 0.0008f, 0.08f, sine);
                    AudioSynth.Tone(b, 0f, 0.3f, 5274f, 5274f, 0.1f, 0.0008f, 0.05f, sine);
                    break;
                case Clip.Brassjaw:
                    b = AudioSynth.Buf(0.42f);
                    AudioSynth.Tone(b, 0f, 0.4f, 112f, 42f, 0.95f, 0.001f, 0.12f, sine);
                    AudioSynth.Noise(b, 0f, 0.1f, 0.5f, 0f, 0.03f, 420f, 0f, 37);
                    AudioSynth.Tone(b, 0f, 0.09f, 640f, 420f, 0.18f, 0.0008f, 0.02f, AudioSynth.Wave.Triangle);
                    AudioSynth.Drive(b, 1.3f);
                    break;
                case Clip.Veyra:
                    b = AudioSynth.Buf(0.75f);
                    foreach (float f in new[] { 880f, 1108.7f, 1318.5f, 1760f }) AudioSynth.Tone(b, 0f, 0.72f, f, f * 1.004f, 0.24f, 0.018f, 0.2f, sine, 6.2f, 5f);
                    AudioSynth.Noise(b, 0f, 0.4f, 0.05f, 0.02f, 0.14f, 0f, 3800f, 41);
                    AudioSynth.Echo(b, 0.07f, 0.28f, 3);
                    break;
                case Clip.Cinderline:
                    b = AudioSynth.Buf(0.3f);
                    for (int i = 0; i < 9; i++) AudioSynth.Noise(b, 0.006f + i * 0.021f + 0.007f * ((i * 5) % 3), 0.016f, 0.7f - i * 0.055f, 0f, 0.004f, 0f, 1900f, 43 + i);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.4f, 0f, 0.014f, 5200f, 900f, 59);
                    break;
                case Clip.Dunehold:
                    b = AudioSynth.Buf(0.42f);
                    AudioSynth.Noise(b, 0f, 0.4f, 0.55f, 0.008f, 0.11f, 6800f, 1700f, 61);
                    AudioSynth.Noise(b, 0f, 0.1f, 0.35f, 0.001f, 0.03f, 900f, 0f, 67);
                    break;
                case Clip.Oddwire:
                    b = AudioSynth.Buf(0.36f);
                    AudioSynth.Tone(b, 0f, 0.34f, 300f, 210f, 0.45f, 0.002f, 0.1f, AudioSynth.Wave.Square, 23f, 46f);
                    AudioSynth.Tone(b, 0f, 0.3f, 905f, 640f, 0.28f, 0.002f, 0.08f, sine, 31f, 90f);
                    AudioSynth.LowPass(b, 2600f);
                    break;
                case Clip.TailOut:
                    b = AudioSynth.Buf(1.7f);
                    AudioSynth.Noise(b, 0.06f, 1.2f, 0.6f, 0.03f, 0.3f, 900f, 90f, 71);
                    AudioSynth.Tone(b, 0.05f, 0.7f, 82f, 46f, 0.3f, 0.02f, 0.2f, sine);
                    AudioSynth.Echo(b, 0.21f, 0.42f, 4);
                    AudioSynth.LowPass(b, 1500f);
                    break;
                default:
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Noise(b, 0.012f, 0.26f, 0.6f, 0.002f, 0.06f, 2600f, 180f, 73);
                    AudioSynth.Echo(b, 0.043f, 0.5f, 5);
                    AudioSynth.LowPass(b, 3200f);
                    break;
            }
            AudioSynth.Normalize(b, 0.82f);
            Fade(b);
            return b;
        }

        /// <summary>Glass bursting: a bright crash and many small pings.</summary>
        private static void Shatter(float[] b, int pings, float spread, int seed)
        {
            AudioSynth.Noise(b, 0f, 0.1f, 0.7f, 0f, 0.026f, 0f, 1500f, seed);
            for (int i = 0; i < pings; i++)
            {
                float f = 1900f + (i * 787 + seed * 131) % 3100;
                AudioSynth.Tone(b, spread * i / pings, 0.16f, f, f * 0.985f, 0.3f, 0.0005f, 0.035f, AudioSynth.Wave.Sine);
            }
        }

        /// <summary>Ends a clip in silence, so it never clicks.</summary>
        private static void Fade(float[] b)
        {
            int n = Mathf.Min(b.Length, AudioSynth.Rate / 120);
            for (int i = 0; i < n; i++) b[b.Length - 1 - i] *= (float)i / n;
        }
    }
}
