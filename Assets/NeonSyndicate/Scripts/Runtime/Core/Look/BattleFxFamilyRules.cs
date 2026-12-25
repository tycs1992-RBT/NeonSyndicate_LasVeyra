using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain rules behind the four languages of light: how long a swing ribbon lives, how the light of each family
    /// grows and dies, its colours, how many pieces a hit throws, and the shapes that stay on the ground after a hero move
    /// (cracks, a branch burn, a dent, a frost patch; never a ring, a line or a cone). No engine calls.
    /// </summary>
    public static class BattleFxFamilyRules
    {
        /// <summary>A swing ribbon outlives its hit window by this long.</summary>
        public const float SwingTail = 0.12f;
        /// <summary>A pane of Glass hangs this long behind the weapon before it breaks.</summary>
        public const float PaneHang = 0.15f;
        /// <summary>The Void darkens this long before its rim lights and before its thump.</summary>
        public const float VoidHush = 0.1f;
        /// <summary>Void crystal emits this share of its day light at full night.</summary>
        public const float VoidNight = 0.6f;
        /// <summary>No light of these effects reaches further than this from the hero's weapon.</summary>
        public const float BodyReach = 0.35f;
        /// <summary>The most segments one ground trace has.</summary>
        public const int TraceSegments = 24;

        /// <summary>
        /// How far from the elbow the cutting end of the ribbon sits, for a form whose tip is this far out: a stiff form to
        /// its tip (at most 1.7 m), a whip or a chain that hangs only 1 m, never nearer than a hand past the fist.
        /// </summary>
        public static float WeaponTip(float formTip, float armLength, bool stiff)
        {
            return Mathf.Max(armLength + 0.12f, Mathf.Min(formTip, stiff ? 1.7f : 1f));
        }

        /// <summary>Where the inner end of the ribbon sits: about the middle of the weapon, never behind the wrist and never closer than 18 cm to the tip.</summary>
        public static float WeaponMid(float tip, float armLength)
        {
            return Mathf.Max(armLength * 0.7f, Mathf.Min(tip - 0.18f, Mathf.Max(armLength * 0.85f, tip * 0.45f)));
        }

        /// <summary>How long a swing lives in all: its hit window and the tail.</summary>
        public static float SwingLife(float window) { return Mathf.Max(0.02f, window) + SwingTail; }

        /// <summary>How long one slice of the ribbon stays behind the weapon.</summary>
        public static float RibbonSeconds(WarFamily f, float power)
        {
            float k = 0.85f + 0.15f * Mathf.Clamp(power, 0.5f, 1.6f);
            switch (f)
            {
                case WarFamily.Ember: return 0.14f * k;
                case WarFamily.Storm: return 0.08f * k;
                case WarFamily.Void: return 0.16f * k;
                default: return PaneHang;
            }
        }

        /// <summary>How long a ground trace stays: cracks cool in 2.5 s, a branch burn flickers 1.5 s, stones and their dent 2.4 s, frost 2 s.</summary>
        public static float TraceSeconds(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 2.5f;
                case WarFamily.Storm: return 1.5f;
                case WarFamily.Void: return 2.4f;
                default: return 2f;
            }
        }

        /// <summary>
        /// How bright the light of a family is this long after it began (0 to 1). Ember swells for 0.12 s and dies over
        /// 0.6 s, Storm is on at once, flickers three times and is gone in 0.15 s, Void stays dark for 0.1 s and then shows
        /// its rim, Glass is one glint.
        /// </summary>
        public static float Bright(WarFamily f, float age, bool calm)
        {
            if (age < 0f) return 0f;
            switch (f)
            {
                case WarFamily.Ember:
                    return age < 0.12f ? 0.35f + 0.65f * (age / 0.12f) : Mathf.Clamp01(1f - (age - 0.12f) / 0.6f);
                case WarFamily.Storm:
                    if (age >= 0.15f) return 0f;
                    if (calm) return 1f - age / 0.15f;
                    return ((int)(age / 0.025f) & 1) == 0 ? 1f : 0.3f;
                case WarFamily.Void:
                    if (age < VoidHush) return 0f;
                    return Mathf.Clamp01(1f - (age - VoidHush) / 0.45f);
                default:
                    return age < 0.04f ? age / 0.04f : Mathf.Clamp01(1f - (age - 0.04f) / 0.3f);
            }
        }

        /// <summary>How much of its day light Void crystal shows: all of it by day, 0.6 of it at full night.</summary>
        public static float VoidShare(float night) { return Mathf.Lerp(1f, VoidNight, Mathf.Clamp01(night)); }

        /// <summary>How many pieces a burst throws: more for a stronger blow, half with reduced effects, at least one.</summary>
        public static int Count(int full, float power, bool calm)
        {
            float n = full * Mathf.Clamp(power, 0.4f, 1.6f);
            if (calm) n *= 0.5f;
            return Mathf.Max(1, Mathf.RoundToInt(n));
        }

        /// <summary>The deep colour of a family: the body of its ribbon and the end of its sparks.</summary>
        public static Color Deep(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.85f, 0.07f, 0.02f);
                case WarFamily.Storm: return new Color(0.10f, 0.80f, 0.74f);
                case WarFamily.Void: return new Color(0.34f, 0.10f, 0.78f);
                default: return new Color(0.55f, 0.80f, 1f);
            }
        }

        /// <summary>
        /// The light of a sign on the ground: the edge line and the lit pattern. Deeper than the clear light of the family,
        /// because a sign is laid over the picture at about twice a white wall and a paler colour comes out cream or white.
        /// </summary>
        public static Color SignLight(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.20f, 0.03f);
                case WarFamily.Storm: return new Color(0.06f, 0.86f, 0.80f);
                case WarFamily.Void: return new Color(0.50f, 0.13f, 1f);
                default: return new Color(0.30f, 0.72f, 1f);
            }
        }

        /// <summary>The hottest light of a sign: the core of a crack or a thread, and the edge when it snaps. Never plain white.</summary>
        public static Color SignHot(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.55f, 0.12f);
                case WarFamily.Storm: return new Color(0.70f, 1f, 0.96f);
                case WarFamily.Void: return new Color(0.72f, 0.42f, 1f);
                default: return new Color(0.92f, 0.97f, 1f);
            }
        }

        /// <summary>How many splinters the hit star of Glass has: three with reduced effects, four for a light blow, five for a heavy one.</summary>
        public static int GlassSplinters(float power, bool calm)
        {
            return calm ? 3 : power >= 0.9f ? 5 : 4;
        }

        /// <summary>The length of one splinter of the Glass hit star in metres at size 1 (roll 0 to 1): one is long, the rest are short and uneven.</summary>
        public static float GlassSplinterLength(bool longest, float roll)
        {
            roll = Mathf.Clamp01(roll);
            return longest ? 0.56f + 0.14f * roll : 0.22f + 0.2f * roll;
        }

        /// <summary>The core colour of a family: the cutting edge and the first blink of a spark. Never yellow.</summary>
        public static Color Core(WarFamily f)
        {
            switch (f)
            {
                // Saturated: laid over the picture at twice a white wall a pale core comes out plain white by day.
                case WarFamily.Ember: return new Color(1f, 0.40f, 0.06f);
                case WarFamily.Storm: return new Color(0.26f, 1f, 0.92f);
                case WarFamily.Void: return new Color(0.58f, 0.24f, 1f);
                default: return IceEdge;
            }
        }

        /// <summary>The colour of a spark of a family over its life (0 new to 1 gone), without its fading.</summary>
        public static Color Spark(WarFamily f, float life)
        {
            return Color.Lerp(Core(f), Deep(f), Mathf.Clamp01(life * 1.4f));
        }

        /// <summary>The rainbow on the edge of a pane of Glass: a pale colour that walks through the spectrum from pane to pane.</summary>
        public static Color Rainbow(int pane)
        {
            float h = (pane & 0x7fffffff) * 2.1f;
            return new Color(0.80f + 0.20f * Mathf.Sin(h), 0.80f + 0.20f * Mathf.Sin(h + 2.09f), 0.80f + 0.20f * Mathf.Sin(h + 4.19f));
        }

        // ------------------------------------------------------------------ the ice of Glass

        /// <summary>The ice blue body of everything Glass: a pane, a splinter, the middle of a burst. As blue as aqua goes, so it is never the teal of Storm.</summary>
        public static readonly Color IceBody = new Color(0.13f, 0.565f, 0.86f);
        /// <summary>The deep teal seen flat on through thick ice, and the dark line beside a bright edge.</summary>
        public static readonly Color IceDeep = new Color(0.015f, 0.21f, 0.345f);
        /// <summary>The bright cut edge. Saturated, so twice the light of a white wall still reads as cyan and not as white.</summary>
        public static readonly Color IceEdge = new Color(0.38f, 0.86f, 1f);
        /// <summary>The pale cyan of the cracks inside.</summary>
        public static readonly Color IceCrack = new Color(0.32f, 0.84f, 1f);

        /// <summary>
        /// The colour of a Glass effect that is laid over the picture: share 0 is the deep body, 0.5 the aqua body, 1 the
        /// cut edge. Never white and never milk: red stays under half of the brightest channel.
        /// </summary>
        public static Color IceTone(float share, float alpha)
        {
            share = Mathf.Clamp01(share);
            Color c = share < 0.5f ? Color.Lerp(IceDeep, IceBody, share * 2f) : Color.Lerp(IceBody, IceEdge, share * 2f - 1f);
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>
        /// The prism split on the cut edge of a pane: a saturated cold colour that walks from pane to pane, sea green, cyan,
        /// blue, violet. Never red, orange or yellow, and never pale (the old rainbow was pale and summed up to white).
        /// </summary>
        public static Color IcePrism(int pane)
        {
            float k = 0.5f + 0.5f * Mathf.Sin((pane & 0x7fffffff) * 2.1f);
            if (k < 0.34f) return Color.Lerp(new Color(0.16f, 1f, 0.62f), new Color(0.20f, 0.95f, 1f), k / 0.34f);
            if (k < 0.67f) return Color.Lerp(new Color(0.20f, 0.95f, 1f), new Color(0.22f, 0.50f, 1f), (k - 0.34f) / 0.33f);
            return Color.Lerp(new Color(0.22f, 0.50f, 1f), new Color(0.62f, 0.38f, 1f), (k - 0.67f) / 0.33f);
        }

        /// <summary>
        /// How much of what stands behind the middle of a pane is covered this long after it was set down: 0.32 at once,
        /// 0.16 after 0.1 s (a sheet you see through), then it thins out to 0.04 when the pane breaks. Never a filled board.
        /// </summary>
        public static float PaneCover(float age)
        {
            if (age <= 0f) return 0.32f;
            if (age < 0.1f) return Mathf.Lerp(0.32f, 0.16f, age / 0.1f);
            return Mathf.Lerp(0.16f, 0.04f, Mathf.Clamp01((age - 0.1f) / Mathf.Max(0.01f, PaneHang - 0.1f)));
        }

        /// <summary>How bright the cut edge of a pane still is this long after it was set down: full, 0.75 after 0.1 s, 0.3 when it breaks.</summary>
        public static float PaneEdge(float age)
        {
            if (age <= 0f) return 1f;
            if (age < 0.1f) return Mathf.Lerp(1f, 0.75f, age / 0.1f);
            return Mathf.Lerp(0.75f, 0.3f, Mathf.Clamp01((age - 0.1f) / Mathf.Max(0.01f, PaneHang - 0.1f)));
        }

        /// <summary>
        /// How much of the lines inside a pane is drawn when the eye meets it at this angle (facing 1 flat on, 0 edge on).
        /// Seen edge on all its lines would pile up into one thick bar, so they go and only the cut edge stays.
        /// </summary>
        public static float PaneInside(float facing) { return Mathf.Clamp01((Mathf.Abs(facing) - 0.08f) / 0.30f); }

        /// <summary>The hue of a colour in degrees (0 red, 60 yellow, 120 green, 180 teal, 240 blue, 300 violet).</summary>
        public static float Hue(Color c)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), d = max - min;
            if (d < 1e-5f) return 0f;
            float h = max == c.r ? (c.g - c.b) / d : max == c.g ? 2f + (c.b - c.r) / d : 4f + (c.r - c.g) / d;
            h *= 60f;
            return h < 0f ? h + 360f : h;
        }

        /// <summary>A steady number from 0 to 1 for two whole numbers: the same in the game and in every test.</summary>
        public static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + 0x9E3779B9u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>The same from -1 to 1.</summary>
        public static float Signed(int a, int b) { return Hash(a, b) * 2f - 1f; }

        /// <summary>How far point i of n on a jagged line stands off its straight path (-1 to 1); both ends stay on it.</summary>
        public static float Jag(int seed, int i, int n)
        {
            if (i <= 0 || i >= n) return 0f;
            return Signed(seed, i * 31 + 7);
        }

        /// <summary>How far the torn inner edge of the Ember ribbon has burnt towards the cutting edge (0 whole to 1 gone) for a slice of this age share.</summary>
        public static float Tear(float ageShare, int slice)
        {
            float t = Mathf.Clamp01((ageShare - 0.4f) / 0.6f);
            return Mathf.Clamp01(t * (0.45f + 0.75f * Hash(slice, 91)));
        }

        /// <summary>
        /// The marks a hero move leaves on the ground, as straight pieces in the flat of the floor: x across, y along the
        /// move, in metres, around the point that was hit. Ember: one torn crack along the move with side cracks. Storm: a
        /// branch burn that forks away from the point. Void: short wedges around a dent. Glass: uneven slivers with barbs.
        /// W is the width of each piece. The answer is how many pieces were written (at most TraceSegments).
        /// </summary>
        public static int Trace(WarFamily f, int seed, float size, Vector2[] a, Vector2[] b, float[] w)
        {
            int cap = Mathf.Min(TraceSegments, Mathf.Min(a.Length, Mathf.Min(b.Length, w.Length))), n = 0;
            size = Mathf.Max(0.2f, size);
            switch (f)
            {
                case WarFamily.Ember:
                {
                    // One crack from a little behind the point to well ahead of it, thick in the middle.
                    Vector2 at = new Vector2(0f, -0.45f * size);
                    const int main = 9;
                    for (int i = 0; i < main && n < cap; i++)
                    {
                        float y = Mathf.Lerp(-0.45f, 1.05f, (i + 1) / (float)main) * size;
                        Vector2 to = new Vector2(Signed(seed, i) * 0.13f * size * (i == main - 1 ? 0.3f : 1f), y);
                        a[n] = at; b[n] = to; w[n] = size * 0.050f * (1f - 0.75f * Mathf.Abs((i + 0.5f) / main - 0.4f));
                        n++;
                        if (i % 2 == 1 && n + 1 < cap)
                        {
                            float side = (i & 2) == 0 ? 1f : -1f;
                            Vector2 k = to + new Vector2(side * (0.13f + 0.10f * Hash(seed, 40 + i)) * size, (0.15f + 0.12f * Hash(seed, 50 + i)) * size);
                            Vector2 e = k + new Vector2(side * (0.06f + 0.08f * Hash(seed, 60 + i)) * size, (0.10f + 0.10f * Hash(seed, 70 + i)) * size);
                            a[n] = to; b[n] = k; w[n] = size * 0.028f; n++;
                            a[n] = k; b[n] = e; w[n] = size * 0.014f; n++;
                        }
                        at = to;
                    }
                    break;
                }
                case WarFamily.Storm:
                {
                    // Three branches that leave the point at uneven angles, each forks on its way.
                    for (int k = 0; k < 3; k++)
                    {
                        float angle = (-52f + 50f * k + 22f * Signed(seed, k)) * Mathf.Deg2Rad;
                        Vector2 at = Vector2.zero;
                        for (int i = 0; i < 4 && n < cap; i++)
                        {
                            angle += 0.55f * Signed(seed, 10 + k * 8 + i);
                            float len = size * (0.30f - 0.035f * i) * (0.8f + 0.4f * Hash(seed, 20 + k * 8 + i));
                            Vector2 to = at + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * len;
                            a[n] = at; b[n] = to; w[n] = size * (0.028f - 0.005f * i); n++;
                            if (i >= 1 && n < cap)
                            {
                                float fork = angle + ((i + k) % 2 == 0 ? 0.9f : -0.9f) + 0.3f * Signed(seed, 30 + k * 8 + i);
                                a[n] = to; b[n] = to + new Vector2(Mathf.Sin(fork), Mathf.Cos(fork)) * (len * 0.75f); w[n] = size * 0.011f; n++;
                            }
                            at = to;
                        }
                    }
                    break;
                }
                case WarFamily.Void:
                {
                    // Five short heavy wedges that point away from an uneven dent.
                    for (int k = 0; k < 5 && n < cap; k++)
                    {
                        float angle = (k * 72f + 40f * Signed(seed, k)) * Mathf.Deg2Rad, r0 = size * (0.22f + 0.08f * Hash(seed, 10 + k)), r1 = r0 + size * (0.22f + 0.30f * Hash(seed, 20 + k));
                        Vector2 d = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle) * 1.35f);
                        a[n] = d * r0; b[n] = d * r1 + new Vector2(d.y, -d.x) * (0.08f * size * Signed(seed, 30 + k)); w[n] = size * 0.055f; n++;
                    }
                    break;
                }
                default:
                {
                    // Seven slivers of uneven length, longest along the move, each with two barbs like a frost feather.
                    for (int k = 0; k < 7 && n + 2 < cap; k++)
                    {
                        float angle = (k * 51.4f + 26f * Signed(seed, k)) * Mathf.Deg2Rad;
                        Vector2 d = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                        float len = size * (0.38f + 0.42f * Hash(seed, 10 + k)) * (0.65f + 0.75f * Mathf.Abs(d.y));
                        Vector2 tip = d * len, side = new Vector2(d.y, -d.x);
                        a[n] = d * (0.06f * size); b[n] = tip; w[n] = size * 0.016f; n++;
                        Vector2 p1 = d * (len * 0.45f), p2 = d * (len * 0.70f);
                        a[n] = p1; b[n] = p1 + (d * 0.6f + side * 0.8f) * (len * 0.22f); w[n] = size * 0.008f; n++;
                        a[n] = p2; b[n] = p2 + (d * 0.6f - side * 0.8f) * (len * 0.16f); w[n] = size * 0.008f; n++;
                    }
                    break;
                }
            }
            return n;
        }

        /// <summary>
        /// How much of a trace runs around its middle instead of away from it (0 to 1): the share of its length that lies
        /// across the line to the middle, far from it. A ring scores near 1; cracks, burns and slivers stay low.
        /// </summary>
        public static float Roundness(Vector2[] a, Vector2[] b, int n)
        {
            float around = 0f, all = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = b[i] - a[i], mid = (a[i] + b[i]) * 0.5f;
                float len = d.magnitude;
                if (len < 1e-5f || mid.magnitude < 1e-5f) continue;
                float far = mid.magnitude;
                all += len * far;
                around += len * far * Mathf.Abs(Vector2.Dot(d / len, new Vector2(mid.y, -mid.x).normalized));
            }
            return all > 0f ? around / all : 0f;
        }

        /// <summary>Corner i of n of the uneven dent the Void leaves, or of the frost patch of Glass (jagged), around the middle.</summary>
        public static Vector2 Patch(WarFamily f, int seed, float size, int i, int n)
        {
            float angle = (i + 0.35f * Signed(seed, 100 + i)) * Mathf.PI * 2f / Mathf.Max(3, n);
            float r = f == WarFamily.Glass ? ((i & 1) == 0 ? 0.50f + 0.22f * Hash(seed, 120 + i) : 0.20f + 0.08f * Hash(seed, 140 + i)) : 0.24f + 0.12f * Hash(seed, 120 + i);
            return new Vector2(Mathf.Sin(angle) * r * size, Mathf.Cos(angle) * r * size * (f == WarFamily.Glass ? 1.45f : 1.3f));
        }

        /// <summary>
        /// How hot a piece of an Ember crack still is (1 white hot to 0 black): the whole crack cools over its life and its
        /// far ends go first.
        /// </summary>
        public static float Heat(float lifeShare, float farShare)
        {
            return Mathf.Clamp01(1.15f - lifeShare * 1.35f - Mathf.Clamp01(farShare) * 0.35f * lifeShare);
        }

        /// <summary>How high a stone of the Void floats this long after the move: up in a quarter second, held, dropped at 1.2 s.</summary>
        public static float Float(float age, float height)
        {
            if (age < 0.25f) { float u = age / 0.25f; return height * u * (2f - u); }
            if (age < 1.2f) return height * (1f + 0.06f * Mathf.Sin((age - 0.25f) * 5f));
            float fall = age - 1.2f;
            return Mathf.Max(0f, height - 4.9f * fall * fall * 2f);
        }
    }
}
