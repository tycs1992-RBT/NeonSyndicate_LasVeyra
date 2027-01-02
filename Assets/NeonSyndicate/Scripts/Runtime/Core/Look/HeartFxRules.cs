using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Every size, brightness and time of the Heartfall effects in one table, and the few curves they share. Plain maths,
    /// no engine calls. Tune the look here from pictures: each number says what it changes.
    /// </summary>
    public static class HeartFxRules
    {
        // ------------------------------------------------------------------ colours (0..1)
        /// <summary>The white gold of the strings, the lances and the heart beam (255, 230, 170).</summary>
        public static readonly Color WhiteGold = new Color(1f, 0.90f, 0.67f);
        /// <summary>The pale gold of an anchor and its song (255, 225, 160).</summary>
        public static readonly Color PaleGold = new Color(1f, 0.88f, 0.63f);
        /// <summary>The burning gold of the heart in the last phase (255, 190, 90).</summary>
        public static readonly Color HeartGold = new Color(1f, 0.745f, 0.35f);
        /// <summary>The violet of the heart and of the wound in the sky (190, 120, 255).</summary>
        public static readonly Color HeartViolet = new Color(0.745f, 0.47f, 1f);
        /// <summary>The cold cyan of the flood (90, 220, 230).</summary>
        public static readonly Color FloodCyan = new Color(0.35f, 0.86f, 0.90f);
        /// <summary>Dust and thrown earth.</summary>
        public static readonly Color Dust = new Color(0.62f, 0.52f, 0.40f);
        /// <summary>The green of the beads that heal along a thread.</summary>
        public static readonly Color HealGreen = new Color(0.45f, 1f, 0.55f);

        // ------------------------------------------------------------------ act 1
        /// <summary>Length of the tear in the sky, metres.</summary>
        public const float TearLength = 1500f;
        /// <summary>Width of the violet wound that stays, metres (the white line of the opening is a third of it).</summary>
        public const float TearWidth = 46f;
        /// <summary>The tear never hangs lower than this over the point given, metres.</summary>
        public const float TearMinHeight = 160f;
        /// <summary>Brightness of the wound that stays (0..1).</summary>
        public const float TearGlow = 0.75f;
        /// <summary>Length of the falling shard, metres.</summary>
        public const float ShardSize = 16f;
        /// <summary>Length of its tail of light, metres, and of the smoke behind it.</summary>
        public const float ShardTail = 90f, ShardSmoke = 170f;
        /// <summary>Height of the shock wall, metres, and the share of the ring that is dust (the rest is light).</summary>
        public const float WallHeight = 34f, WallDust = 0.95f;
        /// <summary>How clear the skin of the dome is (0 unseen, 1 solid light).</summary>
        public const float DomeAlpha = 0.5f;
        /// <summary>Seconds a petal of the dome needs to fall outward.</summary>
        public const float PetalFall = 1.6f;
        /// <summary>Size of a seal's knot of light, metres.</summary>
        public const float SealSize = 1.6f;

        // ------------------------------------------------------------------ act 2
        /// <summary>Width of the line that runs from a mouth to its anchor, metres.</summary>
        public const float WaveLineWidth = 0.7f;
        /// <summary>Seconds the whole wave line stays after it arrived.</summary>
        public const float WaveLineStay = 1.6f;
        /// <summary>Seconds the disc of the song needs to reach its radius, and the height of its rim of light.</summary>
        public const float SongRun = 0.7f, SongRim = 2.2f;

        // ------------------------------------------------------------------ act 3
        /// <summary>Width of a Warden thread at no power and at full power, metres.</summary>
        public const float ThreadThin = 0.028f, ThreadWide = 0.13f;
        /// <summary>Size of the knot in the middle of a thread, metres.</summary>
        public const float KnotSize = 0.30f;

        // ------------------------------------------------------------------ act 4
        /// <summary>Depth of the flood at level 1, metres.</summary>
        public const float FloodDepth = 1.2f;
        /// <summary>Brightness of the flood's surface, of its wave arms and of its foam (0..1).</summary>
        public const float FloodSurface = 0.30f, FloodWaves = 0.50f, FloodFoam = 0.65f;
        /// <summary>Brightness of the glow that warns of the flood (0..1).</summary>
        public const float FloodWarn = 0.32f;
        /// <summary>Power of the one light the flood throws from below (a point light 6 m up: it falls off with the square of the way).</summary>
        public const float FloodLight = 90f;
        /// <summary>Brightness of a wind column at full power (0..1).</summary>
        public const float WindGlow = 0.55f;
        /// <summary>Width of a string's core and of its halo, metres.</summary>
        public const float StringCore = 0.12f, StringHalo = 0.42f;
        /// <summary>How far a strained string shakes sideways, metres.</summary>
        public const float StringShake = 0.28f;
        /// <summary>Seconds a cut string needs to whip away.</summary>
        public const float StringWhip = 0.5f;
        /// <summary>Width of the thin line that warns of a beam or a lance, metres.</summary>
        public const float WarnLine = 0.09f;
        /// <summary>Power of the light that rides on a firing beam.</summary>
        public const float BeamLight = 24f;
        /// <summary>Seconds a burnt track of the beam glows.</summary>
        public const float BeamTrack = 2.6f;
        /// <summary>Seconds a lance of light stands after it struck.</summary>
        public const float LanceStand = 0.14f;
        /// <summary>Height a rain shard falls from, metres, and its size.</summary>
        public const float RainFrom = 45f, RainShard = 4.5f;
        /// <summary>Seconds the ring of a stomp needs to reach its radius.</summary>
        public const float StompRun = 0.35f;
        /// <summary>Radius of the slam that ends a Recall, metres.</summary>
        public const float RecallSlam = 14f;

        // ------------------------------------------------------------------ close calls
        /// <summary>Radius of the ring round a fighter on the ground, metres.</summary>
        public const float DownRing = 1.5f;
        /// <summary>Strength of the gold edge of a Rally (0..1).</summary>
        public const float RallyEdge = 0.34f;

        // ------------------------------------------------------------------ sky and light
        /// <summary>Radius and height of the turning cloud wall, metres.</summary>
        public const float CloudRadius = 260f, CloudHeight = 230f;
        /// <summary>Height of the key light over the centre and its reach, metres.</summary>
        public const float KeyHeight = 26f, KeyRange = 150f;
        /// <summary>How steeply the fill light falls (0 flat, 1 at 45 degrees). It is a sun without shadows that shines from the centre's side
        /// toward the fighter, the same everywhere, so a body reads at 30 m in the darkest act and enemies get a rim.</summary>
        public const float FillSteep = 0.9f;

        /// <summary>
        /// Where a ring stands that runs from one radius to another, at share u (0..1) of its time. The pooled pieces ease out
        /// (fast first, then slower), so ask here for the radius of ShockWall, Stomp, Recall and the song when timing a hit.
        /// </summary>
        public static float RingRadius(float from, float to, float u)
        {
            u = Mathf.Clamp01(u);
            float e = 1f - (1f - u) * (1f - u);
            return from + (to - from) * e;
        }

        /// <summary>The height of the flood's surface over the ground at a level (0..1), metres.</summary>
        public static float FloodHeight(float level) { return FloodDepth * Mathf.Clamp01(level); }

        /// <summary>The angle of a falling petal in degrees at share u (0..1) of its fall: slow, then fast.</summary>
        public static float PetalAngle(float u)
        {
            u = Mathf.Clamp01(u);
            return 130f * u * u;
        }

        /// <summary>Rises in the first share, holds, falls in the last share: for anything that fades in and out.</summary>
        public static float InOut(float u, float rise, float fall)
        {
            if (u <= 0f || u >= 1f) return 0f;
            if (u < rise) return u / Mathf.Max(0.0001f, rise);
            if (u > 1f - fall) return (1f - u) / Mathf.Max(0.0001f, fall);
            return 1f;
        }

        /// <summary>A heartbeat (two close beats, then rest) from 0 to 1 for a time in beats.</summary>
        public static float Beat(float beats)
        {
            float u = beats - Mathf.Floor(beats);
            float a = Mathf.Exp(-u * 9f), b = u > 0.28f ? Mathf.Exp(-(u - 0.28f) * 9f) * 0.7f : 0f;
            return Mathf.Clamp01(a + b);
        }

        /// <summary>The hours of the day of an act of the sky (1 to 6).</summary>
        public static float ActHours(int act)
        {
            switch (act)
            {
                case 1: return 17.4f;   // late gold afternoon, low warm sun
                case 2: return 18.4f;   // the sun behind the cloud wall
                case 3: return 18.8f;   // clear dusk in the eye: the last light stands over a low wall
                case 4: return 20.6f;   // black storm
                case 5: return 21.6f;   // the strings are the light
                default: return 21.9f;  // torn burning sky
            }
        }

        /// <summary>Colour of the key light at the centre for an act (the shard, the flood, the strings, the heart).</summary>
        public static Color ActKey(int act)
        {
            switch (act)
            {
                case 1: return new Color(1f, 0.77f, 0.50f);
                case 2: return new Color(0.80f, 0.80f, 0.90f);
                case 3: return new Color(0.78f, 0.70f, 0.88f);
                case 4: return new Color(0.58f, 0.76f, 0.88f);
                case 5: return WhiteGold;
                default: return HeartGold;
            }
        }

        /// <summary>Power of the key light for an act (a point light 26 m up: about power / 1600 arrives 30 m out).</summary>
        public static float ActKeyPower(int act)
        {
            switch (act)
            {
                case 1: return 0f;
                case 2: return 190f;
                case 3: return 170f;
                case 4: return 270f;
                case 5: return 290f;
                default: return 380f;
            }
        }

        /// <summary>Colour of the fill light over the fighter for an act.</summary>
        public static Color ActFill(int act)
        {
            switch (act)
            {
                case 1: return new Color(1f, 0.85f, 0.68f);
                case 2: return new Color(0.60f, 0.68f, 0.80f);
                case 3: return new Color(0.72f, 0.66f, 0.84f);
                case 4: return new Color(0.55f, 0.72f, 0.82f);
                case 5: return new Color(0.80f, 0.76f, 0.70f);
                default: return new Color(0.92f, 0.70f, 0.78f);
            }
        }

        /// <summary>Power of the fill light for an act (the day sun is about 1): the darker the act, the more fill.</summary>
        public static float ActFillPower(int act)
        {
            switch (act)
            {
                case 1: return 0f;
                case 2: return 0.4f;
                case 3: return 0.45f;
                case 4: return 0.5f;
                case 5: return 0.55f;
                default: return 0.5f;
            }
        }

        /// <summary>How much of the cloud wall stands in an act (0..1).</summary>
        public static float ActWall(int act)
        {
            switch (act)
            {
                case 1: return 0f;
                case 2: return 1f;
                case 3: return 0.85f;
                case 4: return 1f;
                case 5: return 0.7f;
                default: return 0.45f;
            }
        }

        /// <summary>How high the cloud wall stands in an act, as a share of CloudHeight: low round the open eye of act 3, closed over the Titan.</summary>
        public static float ActWallHigh(int act) { return act == 3 ? 0.4f : act == 4 ? 1.15f : act >= 6 ? 0.65f : 1f; }

        /// <summary>Sheet lightning in the wall: flashes a second in an act.</summary>
        public static float ActLightning(int act) { return act == 2 ? 0.17f : act == 4 ? 0.2f : act == 6 ? 0.1f : 0f; }

        /// <summary>How wide the wound in the sky stands in an act, as a share of TearWidth (act 6 tears it open).</summary>
        public static float ActWound(int act) { return act >= 6 ? 4.5f : act == 1 ? 1.8f : 1.3f; }

        /// <summary>Ash and sparks that rise round the fighter in an act (bursts a second).</summary>
        public static float ActAsh(int act) { return act == 3 ? 1.2f : act >= 6 ? 4f : 0f; }
    }
}
