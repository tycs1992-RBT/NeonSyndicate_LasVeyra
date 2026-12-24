using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The rules of a hit star, engine free (tested offline): how many crystal splinters stand out of the wound, how big
    /// they are for a light, a heavy and a charged blow, when a splinter breaks, and its three colours (dark body, lit
    /// face, hot edge). A player must feel the three strengths with the sound off, so size and number both step up.
    /// </summary>
    public static class BattleFxHitRules
    {
        /// <summary>The most splinters of hits alive at once (a horde lands thirty hits a second). Later hits keep their core and sparks.</summary>
        public const int SpikeCap = 60;
        /// <summary>Seconds a splinter takes to shoot out of the wound.</summary>
        public const float Grow = 0.045f;
        /// <summary>Seconds the bright core lives.</summary>
        public const float CoreSeconds = 0.07f;
        /// <summary>The share of a splinter that stays in the wound as a stub when its point breaks off.</summary>
        public const float Stub = 0.45f;

        /// <summary>The strength of a blow as a step: 0 light, 1 heavy, 2 charged.</summary>
        public static int Tier(float power)
        {
            return power >= 1.3f ? 2 : power >= 0.75f ? 1 : 0;
        }

        /// <summary>How big everything of a hit is for a step: light 0.62, heavy 1, charged 1.45.</summary>
        public static float Size(int tier)
        {
            return tier >= 2 ? 1.45f : tier == 1 ? 1f : 0.62f;
        }

        /// <summary>How many splinters stand out of the wound. Reduced effects: about half, never fewer than two.</summary>
        public static int Splinters(WarFamily f, int tier, bool calm)
        {
            int t = Mathf.Clamp(tier, 0, 2), n;
            switch (f)
            {
                case WarFamily.Ember: n = t == 0 ? 3 : t == 1 ? 5 : 8; break;
                case WarFamily.Storm: n = t == 0 ? 2 : t == 1 ? 3 : 5; break;
                case WarFamily.Void: n = t == 0 ? 3 : t == 1 ? 5 : 7; break;
                default: n = t == 0 ? 3 : t == 1 ? 4 : 6; break;
            }
            return calm ? Mathf.Max(2, (n + 1) / 2) : n;
        }

        /// <summary>How many sparks fly on and fall.</summary>
        public static int Sparks(int tier, bool calm)
        {
            int n = tier >= 2 ? 12 : tier == 1 ? 8 : 4;
            return calm ? n / 2 : n;
        }

        /// <summary>How many of the wanted splinters may still be made when so many are alive already.</summary>
        public static int Allowed(int want, int alive)
        {
            return Mathf.Clamp(SpikeCap - alive, 0, Mathf.Max(0, want));
        }

        /// <summary>
        /// The length of a splinter in metres at size 1 (roll 0 to 1). Ember short and thick, Storm long thin spikes, Void
        /// short slabs, Glass long blades of which the first is the longest.
        /// </summary>
        public static float Length(WarFamily f, int index, float roll)
        {
            roll = Mathf.Clamp01(roll);
            switch (f)
            {
                case WarFamily.Ember: return 0.34f + 0.22f * roll;
                case WarFamily.Storm: return 0.50f + 0.32f * roll;
                case WarFamily.Void: return 0.26f + 0.18f * roll;
                default: return index == 0 ? 0.70f + 0.20f * roll : 0.36f + 0.26f * roll;
            }
        }

        /// <summary>Half the width of a splinter at its root as a share of its length: slag is thick, a blade of Glass thin.</summary>
        public static float Thick(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 0.17f;
                case WarFamily.Storm: return 0.075f;
                case WarFamily.Void: return 0.24f;
                default: return 0.085f;
            }
        }

        /// <summary>Seconds a splinter stands before its point breaks off (roll 0 to 1).</summary>
        public static float Stand(WarFamily f, float roll)
        {
            float first = f == WarFamily.Storm ? 0.07f : f == WarFamily.Void ? 0.08f : f == WarFamily.Glass ? 0.12f : 0.10f;
            return first + 0.07f * Mathf.Clamp01(roll);
        }

        /// <summary>How far a splinter is out of the wound (0 to 1) at an age: fast out, a little over, then still.</summary>
        public static float Out(float age)
        {
            if (age <= 0f) return 0f;
            float k = Mathf.Clamp01(age / Grow);
            float over = age < Grow * 2.5f ? 0.12f * Mathf.Sin(Mathf.Clamp01((age - Grow) / (Grow * 1.5f)) * Mathf.PI) : 0f;
            return k * (2f - k) + (age > Grow ? over : 0f);
        }

        /// <summary>The dark saturated body of a splinter (the face in shade).</summary>
        public static Color Body(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.26f, 0.03f, 0.01f);
                case WarFamily.Storm: return new Color(0.01f, 0.17f, 0.19f);
                case WarFamily.Void: return new Color(0.03f, 0.01f, 0.07f);
                default: return new Color(0.015f, 0.17f, 0.30f);
            }
        }

        /// <summary>The lit face of a splinter: the colour of the family, saturated, never white.</summary>
        public static Color Lit(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.95f, 0.26f, 0.03f);
                case WarFamily.Storm: return new Color(0.05f, 0.72f, 0.68f);
                case WarFamily.Void: return new Color(0.34f, 0.10f, 0.72f);
                default: return new Color(0.16f, 0.66f, 0.92f);
            }
        }

        /// <summary>The hot edge and the core: laid over the picture at about twice a white wall it must still read as the family.</summary>
        public static Color Edge(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.30f, 0.04f);
                case WarFamily.Storm: return new Color(0.18f, 1f, 0.90f);
                case WarFamily.Void: return new Color(0.50f, 0.16f, 1f);
                default: return new Color(0.20f, 0.78f, 1f);
            }
        }

        /// <summary>How far a colour is from grey (0 grey, 1 one channel empty): a paper white star has none.</summary>
        public static float Saturation(Color c)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            return max <= 0.0001f ? 0f : (max - min) / max;
        }

        /// <summary>
        /// Corner k (0, 1, 2) of the three sided root of a splinter, on the unit circle across its axis, turned by roll.
        /// </summary>
        public static Vector2 Corner(int k, float roll)
        {
            float a = roll + k * 2.0943951f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>How bright a face is (0 shade to 1 lit) from its outward normal and the way to the light.</summary>
        public static float Shade(Vector3 normal, Vector3 toLight)
        {
            float d = Vector3.Dot(normal.normalized, toLight.normalized) * 0.5f + 0.5f;
            return d * d;
        }

        /// <summary>The widest a cable of light may be in metres, its three strands and their dark lines together.</summary>
        public const float CableWidth = 0.2f;
        /// <summary>How many strands a cable is braided of, and the width of the light and of the dark line under one strand.</summary>
        public const int CableStrands = 3;
        /// <summary>The width of the light of one strand and of the dark line under it, in metres.</summary>
        public const float CableLight = 0.022f, CableDark = 0.05f;

        /// <summary>
        /// Where strand s of a cable lies across its line at a share u of its length (0 the fist, 1 the far end): the
        /// strands wind around each other about once every 1.4 m and turn with time; the braid closes at both ends.
        /// The offset plus half the dark line never passes half of CableWidth.
        /// </summary>
        public static Vector2 CableOffset(float u, int s, float length, float age)
        {
            u = Mathf.Clamp01(u);
            float r = (CableWidth - CableDark) * 0.5f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)));
            float a = s * 6.2831853f / CableStrands + u * Mathf.Max(0.5f, length) * 4.5f - age * 26f;
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        /// <summary>How dark the inside of a ghost of a Slip is (0 clear, 1 black): a dark crystal body, so it reads by day.</summary>
        public const float GhostInside = 0.62f;

        /// <summary>Seconds the hard ring of a parry takes to open.</summary>
        public const float ParryRingSeconds = 0.2f;

        /// <summary>
        /// How high the star of a parry stands: where the weapons met when that is 1.2 to 1.4 m over the floor, and
        /// otherwise the nearest height in that band. Never at the knees, never on the ground.
        /// </summary>
        public static float ParryHeight(float floorY, float pointY)
        {
            return Mathf.Clamp(pointY, floorY + 1.2f, floorY + 1.4f);
        }

        /// <summary>How far before his chest the star of a parry stands, from the level distance to the attacker: halfway, at least 0.35 m and at most 0.7 m.</summary>
        public static float ParryReach(float distance)
        {
            return Mathf.Clamp(distance * 0.5f, 0.35f, 0.7f);
        }

        /// <summary>The radius of the ring of a parry at size 1 over its life (0 to 1): it opens fast and slows, from 0.12 m to 0.62 m.</summary>
        public static float ParryRing(float life)
        {
            float k = Mathf.Clamp01(life);
            return Mathf.Lerp(0.12f, 0.62f, 1f - (1f - k) * (1f - k));
        }

        /// <summary>How much the body of a splinter is dimmed when the eye of the picture opens at night (1 by day, 3.5 at full night).</summary>
        public static float NightBody(float eye)
        {
            return Mathf.Pow(Mathf.Max(1f, eye), -0.45f);
        }
    }
}
