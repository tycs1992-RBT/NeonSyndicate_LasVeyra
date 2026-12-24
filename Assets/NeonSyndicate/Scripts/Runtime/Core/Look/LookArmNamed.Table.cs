using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One head of a named gauntlet: its file, where it hangs and when it grows (the same idea as ArmPiece).</summary>
    public struct NamedHead
    {
        /// <summary>File name in Resources/Look/Kit.</summary>
        public string Part;
        /// <summary>What it hangs on.</summary>
        public ArmBone Bone;
        /// <summary>The point there it grows out of (metres on a body of normal size).</summary>
        public Vector3 At;
        /// <summary>Start and end of its growth inside the growth of the whole arm.</summary>
        public float From, To;
        /// <summary>Shoots out along the arm first instead of swelling evenly.</summary>
        public bool Long;
    }

    /// <summary>How the crystal of a named gauntlet lives: the one slow thing that moves on it.</summary>
    public enum NamedLife
    {
        /// <summary>Small lights leave it and drift up.</summary>
        Rise,
        /// <summary>Small pieces leave it and sink.</summary>
        Sink,
        /// <summary>Dark specks are drawn into it and vanish.</summary>
        Eat,
        /// <summary>Thin arcs crawl between its points.</summary>
        Arc,
        /// <summary>Lines grow from point to point, then fade and grow again.</summary>
        Grow,
        /// <summary>One light wanders from point to point.</summary>
        Wander
    }

    /// <summary>
    /// Look Revamp, sprint F2: the tables of the twelve named gauntlets (which file replaces which parts of the form, where the
    /// crystal lives, how long the light of each rule stays). Plain numbers and no engine calls, so the tests can read them.
    /// The points are the tables of tools/look/blender/kit_named.py in the axes of the game's bones (see LookArmRules).
    /// </summary>
    public static class LookArmNamedRules
    {
        /// <summary>How many named gauntlets there are: one for each form.</summary>
        public const int Count = 12;
        /// <summary>The distance between two of them in the row of Show(at, 12).</summary>
        public const float ShowStep = 1.4f;
        /// <summary>The longest a flash of a rule may last.</summary>
        public const float Flash = 0.35f;
        /// <summary>The ring of the rarity: where it sits on the forearm (from the elbow), how thick it is.</summary>
        public const float RingAlong = 0.250f, RingThick = 0.0042f;
        /// <summary>How big the second fan of the Mirage Wings is beside the first.</summary>
        public const float TwinSize = 0.82f;

        private static readonly NamedHead[][] HeadTable =
        {
            new[] { H("named_0", ArmBone.Forearm, 0.078f, -0.19296f, 0f, 0.24f, 0.86f, true) },
            new[] { H("named_1", ArmBone.Forearm, 0f, -0.1876f, 0f, 0.24f, 0.90f, false) },
            new[] { H("named_2", ArmBone.Hand, 0f, -0.062f, 0f, 0.26f, 0.86f, false) },
            new[] { H("named_3", ArmBone.Forearm, 0f, -0.1474f, 0f, 0.20f, 0.80f, false), H("named_3_pane", ArmBone.Stand, 0f, 0f, 0f, 0f, 0.80f, false) },
            new[] { H("named_4", ArmBone.Hand, 0.030f, -0.085f, 0f, 0.30f, 1f, true) },
            new[] { H("named_5", ArmBone.Hand, 0f, 0.013f, 0f, 0.40f, 0.80f, false) },
            new[] { H("named_6", ArmBone.Hand, 0f, -0.300f, 0f, 0.66f, 1f, false) },
            new[] { H("named_7", ArmBone.Forearm, 0.080f, -0.205f, 0f, 0.55f, 1f, false) },
            new[] { H("named_8", ArmBone.Forearm, 0.100f, -0.700f, 0f, 0.24f, 0.54f, false) },
            new[] { H("named_9", ArmBone.Hand, 0f, -0.062f, 0f, 0.50f, 1f, true) },
            new[] { H("named_10", ArmBone.Hand, 0f, -0.062f, 0f, 0.30f, 0.76f, false) },
            new[] { H("named_11", ArmBone.Hand, 0f, -0.062f, 0f, 0.48f, 1f, true) }
        };

        private static readonly string[][] HideTable =
        {
            new[] { "arm_ember_blade", "arm_ember_shards" },
            new[] { "arm_storm_crown_b", "arm_storm_prongs", "arm_storm_ring" },
            new[] { "arm_void_fist", "arm_void_stones" },
            new[] { "arm_glass_kite", "arm_glass_core", "arm_glass_petal_0", "arm_glass_petal_1", "arm_glass_petal_2", "arm_glass_petal_3", "arm_glass_petal_4", "arm_glass_petal_5" },
            new[] { "arm_claws_talons", "arm_claws_spikes" },
            new[] { "arm_whip_cage", "arm_whip_ring" },
            new[] { "arm_scythe_blade", "arm_scythe_stones" },
            new[] { "arm_bow_limb_a", "arm_bow_limb_b", "arm_bow_heart" },
            new[] { "arm_maul_head", "arm_maul_crown" },
            new[] { "arm_spear_shaft", "arm_spear_ring" },
            new[] { "arm_hook_fist", "arm_hook_spool" },
            new[] { "arm_fans_front_a", "arm_fans_front_b" }
        };

        private static readonly string[][] SlotTable =
        {
            new[] { "n_iron", "ember", "n_dawn" }, new[] { "n_cloud", "n_bronze", "spark" }, new[] { "void", "voidlit", "n_iron" }, new[] { "n_milk", "n_iron", "crack" },
            new[] { "hot", "n_coal", "n_iron" }, new[] { "n_wire", "spark", "n_bronze" }, new[] { "voidlit", "void", "n_iron" }, new[] { "ice", "crack", "n_bone" },
            new[] { "n_stone", "hot", "n_iron" }, new[] { "n_copper", "spark", "storm" }, new[] { "n_iron", "void", "voidlit" }, new[] { "n_mirror", "n_gilt", "n_eye" }
        };

        private static readonly NamedLife[] LifeTable =
        {
            NamedLife.Rise, NamedLife.Arc, NamedLife.Rise, NamedLife.Grow, NamedLife.Grow, NamedLife.Wander,
            NamedLife.Eat, NamedLife.Sink, NamedLife.Rise, NamedLife.Arc, NamedLife.Sink, NamedLife.Wander
        };

        /// <summary>The points where the crystal lives, in the axes of the head (for Grow: pairs, from and to).</summary>
        private static readonly Vector3[][] LiveTable =
        {
            new[] { V(0.0712f, 0.0330f, 0.0000f), V(0.1025f, -0.1270f, 0.0000f), V(0.1063f, -0.2870f, 0.0000f), V(0.1001f, -0.4470f, 0.0000f), V(0.0878f, -0.5870f, 0.0000f), V(0.0552f, -0.7070f, 0.0000f) },
            new[] { V(0.0820f, -0.0324f, 0.0319f), V(0.0667f, -0.1124f, -0.0728f), V(0.1055f, -0.2324f, -0.0137f), V(0.0484f, -0.1524f, 0.0886f), V(-0.0284f, -0.0624f, 0.0917f), V(-0.0822f, -0.2124f, 0.0652f), V(-0.0252f, -0.1124f, -0.0954f), V(0.0258f, -0.2524f, -0.1047f) },
            new[] { V(0.1000f, 0.0300f, 0.0500f), V(0.1000f, -0.0700f, -0.0400f), V(0.1000f, -0.1500f, 0.0300f), V(0.0200f, -0.0800f, 0.0920f), V(-0.0100f, -0.0800f, -0.0920f), V(0.0900f, -0.2500f, 0.0000f) },
            new[] { V(0.0824f, 0.3600f, -0.1767f), V(0.1973f, 0.3600f, -0.1155f), V(0.0824f, 0.1000f, -0.1767f), V(0.2484f, 0.0200f, -0.0831f), V(0.0824f, -0.1600f, -0.1767f), V(0.2400f, -0.2600f, -0.0887f), V(0.0824f, 0.1000f, -0.1767f), V(-0.0960f, 0.0200f, -0.2437f), V(0.0824f, -0.1600f, -0.1767f), V(-0.0863f, -0.2600f, -0.2408f), V(0.0824f, -0.3400f, -0.1767f), V(0.0824f, -0.5200f, -0.1767f) },
            new[] { V(0.0000f, -0.0000f, -0.0460f), V(0.0242f, -0.2581f, -0.2012f), V(0.0000f, -0.0000f, -0.0230f), V(0.0242f, -0.3011f, -0.1006f), V(0.0000f, -0.0000f, 0.0000f), V(0.0243f, -0.3256f, 0.0000f), V(0.0000f, -0.0000f, 0.0230f), V(0.0242f, -0.2980f, 0.1006f), V(0.0000f, -0.0000f, 0.0460f), V(0.0242f, -0.2519f, 0.2012f) },
            new[] { V(0.0514f, -0.0266f, 0.0636f), V(0.0757f, -0.0570f, -0.0127f), V(0.0243f, -0.0875f, -0.0668f), V(-0.0418f, -0.1179f, -0.0488f), V(-0.0552f, -0.1484f, 0.0108f), V(-0.0149f, -0.1789f, 0.0447f), V(0.0251f, -0.2093f, 0.0278f), V(0.0274f, -0.2398f, -0.0062f) },
            new[] { V(0.0594f, -0.0807f, -0.2348f), V(0.2417f, -0.1835f, -0.2065f), V(0.4018f, -0.2560f, -0.0893f), V(0.5061f, -0.2830f, 0.0924f), V(0.5330f, -0.2587f, 0.3005f), V(0.4767f, -0.1884f, 0.4915f), V(0.3491f, -0.0867f, 0.6256f), V(0.1768f, 0.0252f, 0.6746f) },
            new[] { V(0.0040f, -0.1030f, 0.2750f), V(0.0000f, -0.0110f, 0.5320f), V(0.0060f, -0.0570f, 0.8180f), V(0.0040f, -0.1030f, -0.2750f), V(0.0000f, -0.0110f, -0.5320f), V(0.0060f, -0.0570f, -0.8180f) },
            new[] { V(0.2450f, 0.0360f, 0.0000f), V(0.0500f, -0.1300f, 0.0000f), V(0.0000f, -0.1300f, 0.0400f), V(0.0000f, -0.1300f, -0.0400f) },
            new[] { V(0.0000f, -1.0000f, -0.0810f), V(0.0000f, -0.6400f, 0.0000f), V(0.0000f, -1.1500f, 0.0000f), V(0.0000f, -0.6400f, 0.0000f), V(0.0000f, -1.0000f, 0.0810f), V(0.0000f, -0.8500f, 0.0000f) },
            new[] { V(0.0000f, -0.0400f, 0.1500f), V(0.0000f, -0.0400f, -0.1500f), V(0.0600f, -0.0300f, 0.1460f), V(0.0600f, -0.0300f, -0.1460f), V(0.1050f, -0.0900f, 0.0000f) },
            new[] { V(0.0754f, -0.1336f, -0.3627f), V(0.2110f, -0.2088f, -0.3013f), V(0.3235f, -0.2593f, -0.1747f), V(0.3881f, -0.2725f, 0.0000f), V(0.3479f, -0.2202f, 0.1747f), V(0.2532f, -0.1413f, 0.3013f), V(0.1262f, -0.0524f, 0.3627f) }
        };

        /// <summary>The rules that leave something standing for the time the caller gives; all others are a flash.</summary>
        private static readonly float[] Standing = { 0f, 0f, 2f, 0f, 0f, 0f, 0f, 3f, 4f, 0f, 0f, 1.5f };
        private static readonly float[] FlashOf = { 0.35f, 0.24f, 0f, 0.35f, 0.30f, 0.30f, 0.35f, 0f, 0f, 0.28f, 0.35f, 0f };

        /// <summary>The loose end the chain of a named whip or hook carries in place of the usual one, or null.</summary>
        public static string LooseEnd(int named) { return named == 5 ? "named_5_tip" : named == 10 ? "named_10_head" : null; }

        /// <summary>True for a number of a named gauntlet (0 to 11).</summary>
        public static bool Valid(int named) { return named >= 0 && named < Count; }

        /// <summary>The heads of a named one (one, or two for the Pale Aegis: the kite on the arm and the pane he guards behind).</summary>
        public static NamedHead[] Heads(int named) { return HeadTable[Mathf.Clamp(named, 0, Count - 1)]; }

        /// <summary>The parts of the ordinary form a named one takes the place of. Its roots and its bracer stay.</summary>
        public static string[] Hidden(int named) { return HideTable[Mathf.Clamp(named, 0, Count - 1)]; }

        /// <summary>The surfaces a named one is made of (never more than three).</summary>
        public static string[] Slots(int named) { return SlotTable[Mathf.Clamp(named, 0, Count - 1)]; }

        /// <summary>How its crystal lives.</summary>
        public static NamedLife Life(int named) { return LifeTable[Mathf.Clamp(named, 0, Count - 1)]; }

        /// <summary>The points its life plays on.</summary>
        public static Vector3[] LivePoints(int named) { return LiveTable[Mathf.Clamp(named, 0, Count - 1)]; }

        /// <summary>True when the light of the rule stands for a while (the well, the wall of ice, the lava pool, the mirror fans).</summary>
        public static bool Stands(int named) { return Valid(named) && Standing[named] > 0f; }

        /// <summary>
        /// How long the light of a rule is seen: a flash never longer than 0.35 s, a standing thing as long as the caller
        /// says (its usual time when he gives none), and never longer than 12 s.
        /// </summary>
        public static float RuleSeconds(int named, float seconds)
        {
            if (!Valid(named)) return 0f;
            if (Standing[named] <= 0f) return Mathf.Min(Flash, FlashOf[named]);
            return Mathf.Clamp(seconds > 0.01f ? seconds : Standing[named], 0.3f, 12f);
        }

        /// <summary>Where number i of count stands in a row around a point: side by side along x, ShowStep apart.</summary>
        public static Vector3 ShowOffset(int i, int count) { return new Vector3((i - (count - 1) * 0.5f) * ShowStep, 0f, 0f); }

        /// <summary>The size of a head at a growth of the arm (0 folded, 1 out).</summary>
        public static Vector3 Size(NamedHead h, float growth)
        {
            float t = Mathf.Clamp01((growth - h.From) / Mathf.Max(0.01f, h.To - h.From));
            if (t <= 0f) return Vector3.zero;
            float u = t - 1f, g = 1f + 2.2f * u * u * u + 1.2f * u * u;
            float wide = h.Long ? Mathf.Clamp01(0.35f + g * 0.65f) : g;
            return new Vector3(wide, g, wide);
        }

        /// <summary>A number from 0 to 1 that depends only on two whole numbers.</summary>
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

        /// <summary>A clear colour of the rainbow for a share of the circle (0 red, a third green, two thirds blue).</summary>
        public static Color Rainbow(float share, float alpha)
        {
            float h = (share - Mathf.Floor(share)) * 6f, x = 1f - Mathf.Abs(h % 2f - 1f);
            Color c = h < 1f ? new Color(1f, x, 0f) : h < 2f ? new Color(x, 1f, 0f) : h < 3f ? new Color(0f, 1f, x) : h < 4f ? new Color(0f, x, 1f) : h < 5f ? new Color(x, 0f, 1f) : new Color(1f, 0f, x);
            c.a = alpha;
            return c;
        }

        private static NamedHead H(string part, ArmBone bone, float x, float y, float z, float from, float to, bool isLong)
        {
            return new NamedHead { Part = part, Bone = bone, At = new Vector3(x, y, z), From = from, To = to, Long = isLong };
        }

        private static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    }

    /// <summary>
    /// The drawing table of the named gauntlets: plain coloured triangles in two heaps, one that is laid over the picture as
    /// light and one that covers (the black of the Void, soot, deep ice). It knows nothing of the engine, so the same
    /// drawing can be made into a mesh in the game and into a picture outside it.
    /// </summary>
    public sealed class NamedPen
    {
        /// <summary>The corners (four for each piece) and their colours, light and dark.</summary>
        public readonly Vector3[] Lv, Dv;
        public readonly Color[] Lc, Dc;
        /// <summary>How many corners are written, and how many pieces were left out because the table was full.</summary>
        public int Ln, Dn, Dropped;
        /// <summary>Where the picture is seen from: thin lines turn their flat side to it.</summary>
        public Vector3 Eye, Right = Vector3.right, Up = Vector3.up;
        /// <summary>How bright light is written (2 by day, less when the eye is open at night). Dark is never changed.</summary>
        public float Gain = 1f;

        /// <summary>A table for so many light and dark pieces.</summary>
        public NamedPen(int lightQuads, int darkQuads)
        {
            Lv = new Vector3[lightQuads * 4]; Lc = new Color[lightQuads * 4];
            Dv = new Vector3[darkQuads * 4]; Dc = new Color[darkQuads * 4];
        }

        /// <summary>Empties the table for a new picture.</summary>
        public void Begin(Vector3 eye, Vector3 right, Vector3 up)
        {
            Ln = 0; Dn = 0;
            Eye = eye; Right = right; Up = up;
        }

        /// <summary>One piece with four corners.</summary>
        public void Quad(bool dark, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            if (dark)
            {
                if (Dn + 4 > Dv.Length) { Dropped++; return; }
                Dv[Dn] = a; Dv[Dn + 1] = b; Dv[Dn + 2] = c; Dv[Dn + 3] = d;
                Dc[Dn] = ca; Dc[Dn + 1] = cb; Dc[Dn + 2] = cc; Dc[Dn + 3] = cd;
                Dn += 4;
                return;
            }
            if (Ln + 4 > Lv.Length) { Dropped++; return; }
            Lv[Ln] = a; Lv[Ln + 1] = b; Lv[Ln + 2] = c; Lv[Ln + 3] = d;
            Lc[Ln] = Lit(ca); Lc[Ln + 1] = Lit(cb); Lc[Ln + 2] = Lit(cc); Lc[Ln + 3] = Lit(cd);
            Ln += 4;
        }

        private Color Lit(Color c) { return new Color(c.r * Gain, c.g * Gain, c.b * Gain, c.a); }

        /// <summary>One piece with three corners.</summary>
        public void Tri(bool dark, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc) { Quad(dark, a, b, c, c, ca, cb, cc, cc); }

        /// <summary>A hard thin line that turns its flat side to the eye.</summary>
        public void Line(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(b - a, Eye - (a + b) * 0.5f);
            float m = side.magnitude;
            if (m < 1e-7f) return;
            side /= m;
            Quad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb);
        }

        /// <summary>A hard thin line that lies flat on the floor.</summary>
        public void Flat(bool dark, Vector3 a, Vector3 b, float wa, float wb, Color ca, Color cb)
        {
            Vector3 side = Vector3.Cross(Vector3.up, b - a);
            float m = side.magnitude;
            if (m < 1e-7f) return;
            side /= m;
            Quad(dark, a - side * (wa * 0.5f), a + side * (wa * 0.5f), b + side * (wb * 0.5f), b - side * (wb * 0.5f), ca, ca, cb, cb);
        }

        /// <summary>A small cut stone of light that faces the eye: a square on its corner.</summary>
        public void Dot(bool dark, Vector3 p, float r, Color c)
        {
            Quad(dark, p + Up * r, p + Right * (r * 0.7f), p - Up * r, p - Right * (r * 0.7f), c, c, c, c);
        }

        /// <summary>A jagged line from a to b in so many pieces: each joint is pushed aside by up to wild.</summary>
        public void Bolt(bool dark, Vector3 a, Vector3 b, float width, float wild, int seed, int pieces, Color ca, Color cb)
        {
            Vector3 along = b - a, s1 = Vector3.Cross(along, Eye - a);
            float m = s1.magnitude;
            if (m < 1e-7f) return;
            s1 /= m;
            Vector3 s2 = Vector3.Cross(along, s1).normalized, last = a;
            Color cl = ca;
            for (int i = 1; i <= pieces; i++)
            {
                float f = i / (float)pieces, lean = i == pieces ? 0f : wild * Mathf.Sin(f * 3.1416f + 0.4f);
                Vector3 p = a + along * f + s1 * (LookArmNamedRules.Signed(seed, i) * lean) + s2 * (LookArmNamedRules.Signed(seed + 77, i) * lean);
                Color c = Color.Lerp(ca, cb, f);
                Line(dark, last, p, width, i == pieces ? width * 0.35f : width, cl, c);
                last = p;
                cl = c;
            }
        }
    }
}
