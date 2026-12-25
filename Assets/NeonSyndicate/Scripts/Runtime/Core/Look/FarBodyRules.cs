using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain numbers of the bodies that the twelve far moves throw: their crystal parts, sizes, times and colours.
    /// A far move seen from behind the hero shows its cross cut, not its length, so every body is wide across the flight
    /// and grows a little with its distance. Nothing here touches damage, reach or timing.
    /// </summary>
    public static class FarBodyRules
    {
        public const int Forms = 12;
        /// <summary>Numbers of one crystal part: edge flag, foot (3), way (3), tall, wide, deep, sides.</summary>
        public const int Stride = 11;
        /// <summary>A body is drawn at least this long on its way, however fast the move itself is.</summary>
        public const float MinSeconds = 0.18f;
        public const float TrailLife = 0.4f, TrailShard = 0.30f;
        public const int TrailShards = 9, TrailShardsCalm = 6;
        public const float BiteWide = 1.5f, BiteSeconds = 0.5f;
        public const int MostTriangles = 4000;

        /// <summary>The camera of the size table: behind and above the hero, in metres, degrees and pixels.</summary>
        public const float CamBack = 4.2f, CamUp = 1.9f, CamFov = 60f, ScreenHigh = 1080f, FlightHigh = 1.2f;

        /// <summary>Void: a near black body with a deep violet edge, never pink.</summary>
        public static readonly Color VoidBody = new Color(0.05f, 0f, 0.10f), VoidEdge = new Color(0.35f, 0.10f, 0.70f);
        /// <summary>Ember: a saturated lava orange on dark stone.</summary>
        public static readonly Color EmberArc = new Color(1f, 0.35f, 0.05f), EmberDark = new Color(0.05f, 0.012f, 0.008f);
        /// <summary>The wide fill of an Ember arc (a quarter of the old 0.5) and the width of its bright rim in metres.</summary>
        public const float EmberFill = 0.125f, EmberRim = 0.4f;
        /// <summary>The share of its colour the world keeps in the slow moment of a Slip (it kept 0.35: the drain is halved).</summary>
        public const float SlipKeep = 0.675f;

        /// <summary>The share of a blade of this length that the bright rim of an Ember arc covers.</summary>
        public static float RimShare(float blade)
        {
            if (blade <= 0.01f) return 0.45f;
            return Mathf.Clamp(EmberRim / blade, 0.07f, 0.45f);
        }

        /// <summary>The family of a form: Ember, Storm, Void, Glass in turn.</summary>
        public static WarFamily Family(int form) { return (WarFamily)(form & 3); }

        /// <summary>The colour of a part. Glass wears its blue on the body and a dark edge, the others a dark body and a bright edge.</summary>
        public static Color Tone(WarFamily f, bool edge)
        {
            switch (f)
            {
                case WarFamily.Ember: return edge ? EmberArc : EmberDark;
                case WarFamily.Storm: return edge ? new Color(0.05f, 0.80f, 0.74f) : new Color(0.01f, 0.06f, 0.07f);
                case WarFamily.Void: return edge ? VoidEdge : VoidBody;
                default: return edge ? new Color(0.03f, 0.09f, 0.24f) : new Color(0.17f, 0.58f, 0.92f);
            }
        }

        /// <summary>True for the part of a family that carries its light.</summary>
        public static bool Bright(WarFamily f, bool edge) { return f == WarFamily.Glass ? !edge : edge; }

        /// <summary>The light a part gives off by itself: strong on the bright part, a faint breath of the family on the dark one.</summary>
        public static Color Glow(WarFamily f, bool edge)
        {
            Color c = Tone(f, Bright(f, edge) ? edge : !edge);
            // Void gives less: a violet that is pushed too hard turns lilac and then pink.
            float k = !Bright(f, edge) ? 0.10f : f == WarFamily.Void ? 0.8f : 1.1f;
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        /// <summary>The body grows with its way from the hero, so it stays a thing on the screen at twenty metres.</summary>
        public static float Grow(float fromHero)
        {
            return Mathf.Clamp((Mathf.Max(0f, fromHero) + CamBack) / 9f, 1f, 1.6f);
        }

        /// <summary>How many pixels a size in metres takes on the screen, that far in front of the hero.</summary>
        public static float Pixels(float metres, float fromHero)
        {
            float back = fromHero + CamBack, up = CamUp - FlightHigh;
            float far = Mathf.Sqrt(back * back + up * up);
            return metres * (ScreenHigh * 0.5f / Mathf.Tan(CamFov * 0.5f * Mathf.Deg2Rad)) / far;
        }

        /// <summary>The seconds a body that flies by itself is on its way.</summary>
        public static float ShotSeconds(float asked) { return Mathf.Max(MinSeconds, asked); }

        /// <summary>The size of a bite over its life: it snaps up, stands, and sinks away.</summary>
        public static float BiteSize(float age, bool calm)
        {
            if (age <= 0f || age >= BiteSeconds) return 0f;
            float top = calm ? 1f : 1.15f;
            if (age < 0.06f) return age / 0.06f * top;
            if (age < 0.12f) return Mathf.Lerp(top, 1f, (age - 0.06f) / 0.06f);
            if (age < 0.30f) return 1f;
            return 1f - (age - 0.30f) / (BiteSeconds - 0.30f);
        }

        /// <summary>The smallest size across the flight in metres, before it grows.</summary>
        public static float Thick(int form) { return form == 8 ? 0.70f : form == 2 ? 0.50f : 0.36f; }

        /// <summary>The size along the flight in metres (the whip is as long as its reach).</summary>
        public static float Length(int form) { return LengthOf[Mathf.Clamp(form, 0, Forms - 1)]; }

        /// <summary>The whip is stretched from the fist to its end instead of flying.</summary>
        public static bool Stretches(int form) { return form == 5; }

        /// <summary>0 it does not turn, 1 it rolls about its flight, 2 it spins like a wheel.</summary>
        public static int SpinAxis(int form) { return form == 3 || form == 11 ? 2 : form == 7 || form == 9 ? 1 : 0; }

        /// <summary>Degrees a second.</summary>
        public static float SpinSpeed(int form) { return form == 3 ? 1100f : form == 11 ? 800f : form == 7 || form == 9 ? 300f : 0f; }

        /// <summary>The wheel of the shield leans its face back to the eye, the fans stand almost upright in the wind.</summary>
        public static float Tilt(int form) { return form == 3 ? -25f : form == 11 ? -70f : 0f; }

        /// <summary>The fans fly as a pair, half this far apart to each side.</summary>
        public static int Twins(int form) { return form == 11 ? 2 : 1; }
        public const float TwinOff = 0.55f;
        /// <summary>The lash is not grown by its distance: it is this much wider than its parts all along.</summary>
        public const float LashWide = 1.5f;

        private static readonly float[] LengthOf = { 1.5f, 2.6f, 1.2f, 1.5f, 1.4f, 4.3f, 1.2f, 1.6f, 1.2f, 2.2f, 1.25f, 1.24f };

        /// <summary>The crystal parts of a body, Stride numbers each. The flight is along z, up is y.</summary>
        public static float[] Parts(int form) { return Table[Mathf.Clamp(form, 0, Forms - 1)]; }

        /// <summary>The triangles of a list of parts (six for every side of a part), for all its twins.</summary>
        public static int Triangles(float[] parts, int twins)
        {
            int n = 0;
            for (int i = 0; i + Stride <= parts.Length; i += Stride) n += (int)parts[i + 10] * 6;
            return n * Mathf.Max(1, twins);
        }

        private static readonly float[][] Table =
        {
            // form 0
            new float[] { 1,-0.05f,0,-0.5f,0.05f,0,1,1.5f,0.34f,0.20f,5, 0,-0.1f,0,-0.2f,-1,0.1f,0.5f,0.85f,0.2f,0.18f,5, 0,0.1f,0,-0.2f,1,0.1f,0.5f,0.85f,0.2f,0.18f,5, 1,-0.3f,0.05f,-0.1f,-1,0.25f,0.9f,0.7f,0.09f,0.09f,4, 1,0.3f,0.05f,-0.1f,1,0.25f,0.9f,0.7f,0.09f,0.09f,4, 1,0,0.1f,-0.3f,0,0.3f,1,1.0f,0.1f,0.1f,4 },
            // form 1
            new float[] { 0,0,0,-1.2f,0.2f,0.06f,1,0.95f,0.2f,0.2f,4, 0,0.17f,0.05f,-0.4f,-0.3f,-0.08f,1,0.95f,0.2f,0.2f,4, 0,-0.08f,0,0.4f,0.12f,0.03f,1,0.9f,0.18f,0.18f,4, 1,0.17f,0.05f,-0.4f,1,0.35f,0.7f,0.8f,0.07f,0.07f,4, 1,-0.08f,0,0.4f,-1,-0.2f,0.7f,0.8f,0.07f,0.07f,4, 1,0,0,-1.1f,-0.8f,0.6f,0.8f,0.7f,0.06f,0.06f,4, 1,0.05f,0,-0.8f,0.7f,-0.5f,0.9f,0.6f,0.06f,0.06f,4, 1,0,0,1.1f,0,0,1,0.6f,0.1f,0.1f,4 },
            // form 2
            new float[] { 0,0,0,-0.6f,0,0,1,1.2f,0.34f,0.30f,5, 0,0.62f,0,-0.5f,-0.35f,0,1,1.0f,0.1f,0.2f,5, 0,-0.62f,0,-0.5f,0.35f,0,1,1.0f,0.1f,0.2f,5, 1,0,0.42f,-0.5f,0,-0.3f,1,0.9f,0.10f,0.06f,4, 1,0,-0.42f,-0.5f,0,0.3f,1,0.9f,0.10f,0.06f,4, 1,0.66f,0.05f,-0.45f,-0.3f,0,1,0.8f,0.05f,0.1f,4, 1,-0.66f,0.05f,-0.45f,0.3f,0,1,0.8f,0.05f,0.1f,4 },
            // form 3
            new float[] { 0,0,-0.2f,0,0.02f,1,0,0.4f,0.3f,0.3f,6, 0,0,0,0,0.966f,0.04f,0.259f,0.75f,0.17f,0.15f,5, 0,0,0,0,0.259f,0.04f,0.966f,0.75f,0.17f,0.15f,5, 0,0,0,0,-0.707f,0.04f,0.707f,0.75f,0.17f,0.15f,5, 0,0,0,0,-0.966f,0.04f,-0.259f,0.75f,0.17f,0.15f,5, 0,0,0,0,-0.259f,0.04f,-0.966f,0.75f,0.17f,0.15f,5, 0,0,0,0,0.707f,0.04f,-0.707f,0.75f,0.17f,0.15f,5, 1,0,0,0,0.707f,0.04f,0.707f,0.5f,0.1f,0.19f,4, 1,0,0,0,-0.259f,0.04f,0.966f,0.5f,0.1f,0.19f,4, 1,0,0,0,-0.966f,0.04f,0.259f,0.5f,0.1f,0.19f,4, 1,0,0,0,-0.707f,0.04f,-0.707f,0.5f,0.1f,0.19f,4, 1,0,0,0,0.259f,0.04f,-0.966f,0.5f,0.1f,0.19f,4, 1,0,0,0,0.966f,0.04f,-0.259f,0.5f,0.1f,0.19f,4 },
            // form 4
            new float[] { 1,-0.5f,0,-0.6f,-0.12f,-0.1f,1,1.3f,0.14f,0.2f,5, 1,0,0.05f,-0.6f,0,-0.1f,1,1.4f,0.14f,0.2f,5, 1,0.5f,0,-0.6f,0.12f,-0.1f,1,1.3f,0.14f,0.2f,5, 0,-0.6f,0,-0.5f,1,0.05f,0.05f,1.2f,0.16f,0.16f,5, 0,-0.5f,0.12f,-0.5f,-0.12f,-0.15f,1,0.7f,0.09f,0.1f,4, 0,0,0.17f,-0.5f,0,-0.15f,1,0.75f,0.09f,0.1f,4, 0,0.5f,0.12f,-0.5f,0.12f,-0.15f,1,0.7f,0.09f,0.1f,4 },
            // form 5
            new float[] { 0,0,0,0,0.06f,0.03f,1,1.1f,0.15f,0.15f,5, 0,0.06f,0.03f,1,-0.1f,-0.05f,1,1.1f,0.15f,0.15f,5, 0,-0.04f,-0.02f,2,0.08f,0.05f,1,1.1f,0.15f,0.15f,5, 0,0.04f,0.03f,3,-0.04f,-0.03f,1,1.0f,0.15f,0.15f,5, 1,0,0,0.5f,1,0.5f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,1.0f,-1,0.4f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,1.5f,0.9f,-0.5f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,2.0f,-1,-0.4f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,2.5f,1,0.5f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,3.0f,-1,0.5f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,3.5f,0.8f,-0.6f,0.15f,0.5f,0.06f,0.06f,4, 1,0,0,3.8f,0,0,1,0.5f,0.1f,0.1f,4 },
            // form 6
            new float[] { 0,-1.015f,-0.386f,-0.038f,0.5f,0.693f,0.1f,0.66f,0.2f,0.2f,5, 0,-0.773f,0.02f,0.076f,0.866f,0.4f,0.1f,0.66f,0.2f,0.2f,5, 0,-0.328f,0.26f,0.117f,1,0,0.1f,0.66f,0.2f,0.2f,5, 0,0.177f,0.296f,0.076f,0.866f,-0.4f,0.1f,0.66f,0.2f,0.2f,5, 0,0.631f,0.146f,-0.038f,0.5f,-0.693f,0.1f,0.66f,0.2f,0.2f,5, 1,-0.823f,-0.12f,0,-0.866f,0.5f,0.3f,0.5f,0.08f,0.08f,4, 1,-0.475f,0.158f,0.11f,-0.5f,0.866f,0.3f,0.5f,0.08f,0.08f,4, 1,0,0.26f,0.15f,0,1,0.3f,0.5f,0.08f,0.08f,4, 1,0.475f,0.158f,0.11f,0.5f,0.866f,0.3f,0.5f,0.08f,0.08f,4, 1,0.823f,-0.12f,0,0.866f,0.5f,0.3f,0.5f,0.08f,0.08f,4 },
            // form 7
            new float[] { 0,0,0,-0.8f,0,0,1,1.6f,0.2f,0.18f,6, 0,0,0,0.1f,0.75f,0,1,1.1f,0.1f,0.14f,5, 0,0,0,0.1f,-0.75f,0,1,1.1f,0.1f,0.14f,5, 0,0,0,0.1f,0,0.6f,1,0.8f,0.12f,0.08f,5, 1,0,0,-0.4f,0.7f,0.35f,-1,0.6f,0.06f,0.12f,4, 1,0,0,-0.4f,-0.7f,0.35f,-1,0.6f,0.06f,0.12f,4, 1,0,0,-0.4f,0,-0.6f,-1,0.5f,0.1f,0.06f,4, 1,0,-0.12f,-0.7f,0,-0.04f,1,1.3f,0.05f,0.08f,4 },
            // form 8
            new float[] { 0,0,0,-0.6f,0,0,1,1.2f,0.48f,0.42f,5, 0,-0.1f,0,-0.2f,-1,0.1f,0.3f,0.75f,0.2f,0.2f,5, 0,0.1f,0,-0.2f,1,0.1f,0.3f,0.75f,0.2f,0.2f,5, 1,0.3f,0.28f,-0.4f,0.15f,0.2f,1,0.95f,0.2f,0.16f,4, 1,-0.3f,0.28f,-0.4f,-0.15f,0.2f,1,0.95f,0.2f,0.16f,4, 1,0.3f,-0.28f,-0.4f,0.15f,-0.2f,1,0.95f,0.2f,0.16f,4, 1,-0.3f,-0.28f,-0.4f,-0.15f,-0.2f,1,0.95f,0.2f,0.16f,4 },
            // form 9
            new float[] { 0,0,0,-1.1f,0,0,1,2.2f,0.16f,0.18f,4, 0,-0.62f,0,0.2f,1,0.04f,0.04f,1.24f,0.13f,0.13f,4, 1,0,0,0.5f,0.4f,0,1,0.8f,0.08f,0.1f,4, 1,0,0,0.5f,-0.4f,0,1,0.8f,0.08f,0.1f,4, 1,0.5f,0,0.2f,0.8f,0.5f,1,0.5f,0.05f,0.05f,4, 1,-0.5f,0,0.2f,-0.8f,0.5f,1,0.5f,0.05f,0.05f,4, 1,0,0.1f,-0.9f,0,0.45f,1,0.9f,0.05f,0.1f,4, 1,0,-0.1f,-0.9f,0,-0.45f,1,0.9f,0.05f,0.1f,4 },
            // form 10
            new float[] { 0,0,0,-0.65f,0,0,1,1.0f,0.2f,0.2f,5, 0,0,0,0.2f,0.9f,0,0.45f,0.75f,0.16f,0.18f,5, 0,0.62f,0,0.5f,0.25f,0,-1,0.6f,0.13f,0.17f,5, 0,0,0,0.2f,-0.9f,0,0.45f,0.75f,0.16f,0.18f,5, 0,-0.62f,0,0.5f,-0.25f,0,-1,0.6f,0.13f,0.17f,5, 1,0,0.15f,-0.6f,0,0.6f,1,0.8f,0.07f,0.1f,4, 1,0.7f,0.02f,0.45f,0.2f,0.1f,-1,0.45f,0.05f,0.07f,4, 1,-0.7f,0.02f,0.45f,-0.2f,0.1f,-1,0.45f,0.05f,0.07f,4, 1,0,0,0.2f,0,0,1,0.5f,0.08f,0.08f,4 },
            // form 11
            new float[] { 0,0,0,0,0.940f,0.05f,0.342f,0.62f,0.13f,0.15f,5, 0,0,0,0,0.574f,0.05f,0.819f,0.62f,0.13f,0.15f,5, 0,0,0,0,0.02f,0.05f,1,0.62f,0.13f,0.15f,5, 0,0,0,0,-0.574f,0.05f,0.819f,0.62f,0.13f,0.15f,5, 0,0,0,0,-0.940f,0.05f,0.342f,0.62f,0.13f,0.15f,5, 1,0,-0.2f,0,0.02f,1,0,0.4f,0.12f,0.12f,5, 1,0,0,0,-0.574f,0.05f,-0.819f,0.3f,0.08f,0.17f,4, 1,0,0,0,0.02f,0.05f,-1,0.3f,0.08f,0.17f,4, 1,0,0,0,0.574f,0.05f,-0.819f,0.3f,0.08f,0.17f,4 },
        };

        /// <summary>The crown that stands where a body lands, in the shape language of its family, about BiteWide across. Up is y.</summary>
        public static float[] Crown(WarFamily f)
        {
            int dark, lit;
            float r0, lean0, tall0, wide0, deep0, r1, lean1, tall1, wide1, deep1;
            switch (f)
            {
                // Rough plates that lean out, with cinder spikes between them.
                case WarFamily.Ember: dark = 6; r0 = 0.30f; lean0 = 0.8f; tall0 = 0.75f; wide0 = 0.24f; deep0 = 0.10f; lit = 6; r1 = 0.18f; lean1 = 0.4f; tall1 = 0.55f; wide1 = 0.10f; deep1 = 0.08f; break;
                // A few dark stems and many thin forks.
                case WarFamily.Storm: dark = 5; r0 = 0.22f; lean0 = 0.5f; tall0 = 0.80f; wide0 = 0.09f; deep0 = 0.09f; lit = 8; r1 = 0.20f; lean1 = 0.8f; tall1 = 0.85f; wide1 = 0.04f; deep1 = 0.04f; break;
                // Slabs that fold inwards over the hit.
                case WarFamily.Void: dark = 6; r0 = 0.72f; lean0 = -0.5f; tall0 = 0.85f; wide0 = 0.20f; deep0 = 0.09f; lit = 6; r1 = 0.55f; lean1 = -0.6f; tall1 = 0.60f; wide1 = 0.06f; deep1 = 0.05f; break;
                // A fan of thin clear blades.
                default: dark = 4; r0 = 0.30f; lean0 = 0.7f; tall0 = 0.45f; wide0 = 0.08f; deep0 = 0.04f; lit = 8; r1 = 0.20f; lean1 = 1.0f; tall1 = 0.80f; wide1 = 0.14f; deep1 = 0.035f; break;
            }
            // Glass wears its light on the body parts (edge flag 0), the others on the edge parts.
            bool swap = f == WarFamily.Glass;
            float[] d = new float[(dark + lit) * Stride];
            for (int k = 0; k < dark + lit; k++)
            {
                bool first = k < dark;
                int n = first ? dark : lit, j = first ? k : k - dark, o = k * Stride;
                float a = (j + (first ? 0.37f : 0.81f)) * Mathf.PI * 2f / n, r = first ? r0 : r1, lean = first ? lean0 : lean1;
                // Every second one is shorter, so the crown has no even rim.
                float tall = (first ? tall0 : tall1) * ((j & 1) == 0 ? 1f : 0.72f);
                d[o] = (first != swap) ? 0f : 1f;
                d[o + 1] = Mathf.Cos(a) * r; d[o + 2] = 0f; d[o + 3] = Mathf.Sin(a) * r;
                d[o + 4] = Mathf.Cos(a) * lean; d[o + 5] = 1f; d[o + 6] = Mathf.Sin(a) * lean;
                d[o + 7] = tall; d[o + 8] = first ? wide0 : wide1; d[o + 9] = first ? deep0 : deep1; d[o + 10] = first ? 5f : 4f;
            }
            return d;
        }
    }
}
