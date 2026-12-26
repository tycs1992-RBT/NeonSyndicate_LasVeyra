using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How the one small living thing of a named pair of gauntlets moves.</summary>
    public enum NamedGloveLife
    {
        /// <summary>Swings a few degrees to both sides round an axis.</summary>
        Sway,
        /// <summary>Turns round an axis all the time.</summary>
        Spin,
        /// <summary>Travels along a short way, small at both ends, and starts again.</summary>
        Rise,
        /// <summary>Swells and shrinks.</summary>
        Pulse,
        /// <summary>Shows only for a blink now and then.</summary>
        Blink
    }

    /// <summary>The look of one named pair: its parts, its own metal, its two crystals and its living thing.</summary>
    public sealed class NamedGloveRow
    {
        /// <summary>What it shows, in a few words (for the report and the tests).</summary>
        public string Crest;
        /// <summary>The worn surface its metal is made of (a slot of LookGear.Worn: its roughness and pattern) and its tint.</summary>
        public string MetalKind;
        public Color Metal;
        /// <summary>The first crystal: body, depth and inner light, and how cloudy it is.</summary>
        public Color Body, Deep, Glow;
        public float Cloudy;
        /// <summary>The second crystal: the light of the crest.</summary>
        public Color Light;
        /// <summary>The dark body beside the light.</summary>
        public Color Dark;
        /// <summary>The living thing: how it moves, where it turns (forearm bone of the RIGHT arm, metres on a body the parts were made for).</summary>
        public NamedGloveLife Life;
        public Vector3 Pivot;
        /// <summary>The axis it turns round, or the way it travels (Rise), in the bone's axes of the right arm.</summary>
        public Vector3 Axis;
        /// <summary>Degrees (Sway), share of its size (Pulse) or share of the time it shows (Blink).</summary>
        public float Amount;
        /// <summary>Seconds for one swing, turn, journey or pulse; for Blink the length of one blink.</summary>
        public float Period;
        /// <summary>How far its crests stand off the skin, in metres (the REACH lines of tools/look/blender/hand_named.py).</summary>
        public float Reach;
        /// <summary>Triangles of the cuff crest, the hand crest and the living thing together (the TRIS lines).</summary>
        public int Triangles;
    }

    /// <summary>
    /// Look Revamp, run 5: the looks of the twelve named pairs of gauntlets at rest. Each sits on the gauntlet of its
    /// family (named 0, 4, 8 Ember, 1, 5, 9 Storm, 2, 6, 10 Void, 3, 7, 11 Glass) and adds a crest on the cuff that shows
    /// its outline to a camera behind him, a crest round the heart stone on the back of the hand, its own metal, two
    /// crystal colours inside the family's range, and one small living thing. Plain numbers, no engine calls. The parts
    /// are made by tools/look/blender/hand_named.py; the arm points along -y, +x is the back of the right hand, +z the thumb.
    /// </summary>
    public static class LookGloveNamedRules
    {
        /// <summary>How many named pairs there are: one for each form.</summary>
        public const int Count = 12;
        /// <summary>Nothing of a crest may stand further off the arm than this, and one gauntlet may not add more triangles.</summary>
        public const float MaxOut = 0.09f;
        public const int MaxTriangles = 4500;
        /// <summary>Two named pairs of one family must differ at least this much in metal or first crystal (colour distance, 0 to 1.7).</summary>
        public const float Apart = 0.18f;

        private static readonly NamedGloveRow[] Rows =
        {
            Row("a flat sun disc cut in two halves with light in the gap", "gild", C(0.86f, 0.60f, 0.24f), C(1f, 0.50f, 0.10f), C(0.55f, 0.12f, 0.02f), C(1.9f, 0.75f, 0.12f), 0.05f, C(1f, 0.80f, 0.36f), C(0.20f, 0.07f, 0.03f),
                NamedGloveLife.Sway, V(0.0625f, -0.2278f), Vector3.forward, 13f, 5f, 0.084f, 2288),
            Row("a flat cloud cap of five round lobes over the elbow, one bolt hanging from it", "forged", C(0.18f, 0.24f, 0.32f), C(0.07f, 0.20f, 0.26f), C(0.008f, 0.03f, 0.045f), C(0.05f, 0.36f, 0.46f), 0.45f, C(0.30f, 0.90f, 1f), C(0.03f, 0.05f, 0.07f),
                NamedGloveLife.Blink, V(0.0570f, -0.2198f), Vector3.forward, 0.30f, 0.22f, 0.086f, 856),
            Row("a square black anvil block with its horn pointing back, one violet seam", "forged", C(0.085f, 0.07f, 0.11f), C(0.034f, 0.022f, 0.058f), C(0.006f, 0.004f, 0.012f), C(0.14f, 0.045f, 0.28f), 0f, C(0.62f, 0.20f, 1f), C(0.012f, 0.01f, 0.016f),
                NamedGloveLife.Rise, V(0.0780f, -0.1340f), new Vector3(0.010f, 0f, 0f), 1f, 3.2f, 0.079f, 292),
            Row("a tall pale kite shield standing off the forearm and one pane that folds", "paint", C(0.80f, 0.88f, 0.97f), C(0.72f, 0.84f, 0.92f), C(0.16f, 0.34f, 0.50f), C(0.10f, 0.25f, 0.35f), 0.85f, C(0.55f, 0.86f, 1f), C(0.20f, 0.30f, 0.42f),
                NamedGloveLife.Sway, V(0.0690f, -0.2198f), Vector3.down, 32f, 6f, 0.077f, 1123),
            Row("the head of the coal beast with its jaw open, and three claws over the knuckles", "forged", C(0.32f, 0.30f, 0.28f), C(0.16f, 0.02f, 0.012f), C(0.03f, 0.004f, 0.004f), C(0.80f, 0.10f, 0.02f), 0.04f, C(1f, 0.26f, 0.03f), C(0.012f, 0.011f, 0.011f),
                NamedGloveLife.Pulse, V(0.1100f, -0.1810f), Vector3.forward, 0.28f, 2.6f, 0.086f, 1196),
            Row("three wires braided along the ridge, bright knots, one big ring of wire standing over the wrist with a bead on top", "steel", C(0.10f, 0.42f, 0.28f), C(0.08f, 0.66f, 0.46f), C(0.01f, 0.20f, 0.14f), C(0.06f, 0.55f, 0.36f), 0.30f, C(0.50f, 1f, 0.72f), C(0.03f, 0.10f, 0.08f),
                NamedGloveLife.Rise, V(0.0740f, -0.1554f), new Vector3(-0.015f, -0.104f, 0f), 1f, 2.8f, 0.083f, 2006),
            Row("a comb of six tall thin teeth along the whole outer side, swept to the elbow", "steel", C(0.30f, 0.08f, 0.30f), C(0.40f, 0.16f, 0.78f), C(0.08f, 0.02f, 0.20f), C(0.72f, 0.22f, 1.65f), 0.05f, C(0.98f, 0.36f, 0.88f), C(0.006f, 0.004f, 0.012f),
                NamedGloveLife.Spin, V(0.0938f, -0.2223f), Vector3.forward, 1f, 7f, 0.084f, 1763),
            Row("a straight wall of five ice teeth of different height", "forged", C(0.22f, 0.38f, 0.66f), C(0.22f, 0.62f, 1f), C(0.02f, 0.14f, 0.42f), C(0.10f, 0.40f, 0.85f), 0.10f, C(0.72f, 0.93f, 1f), C(0.05f, 0.09f, 0.18f),
                NamedGloveLife.Spin, V(0.0810f, -0.2198f), Vector3.forward, 1f, 9f, 0.090f, 2754),
            Row("a tall lantern over the elbow with fire in its window and a ring to carry it, a stone heart", "brass", C(0.46f, 0.22f, 0.12f), C(0.85f, 0.16f, 0.03f), C(0.20f, 0.018f, 0.006f), C(1.25f, 0.30f, 0.045f), 0.05f, C(1f, 0.92f, 0.58f), C(0.07f, 0.04f, 0.03f),
                NamedGloveLife.Pulse, V(0.0820f, -0.1086f), Vector3.forward, 0.22f, 1.7f, 0.086f, 990),
            Row("three upright copper rods with ball heads and nine separate dark rings", "brass", C(0.66f, 0.42f, 0.16f), C(0.10f, 0.78f, 0.62f), C(0.02f, 0.26f, 0.22f), C(0.08f, 0.60f, 0.50f), 0.20f, C(0.50f, 0.92f, 1f), C(0.05f, 0.05f, 0.06f),
                NamedGloveLife.Blink, V(0.1035f, -0.1394f), Vector3.forward, 0.35f, 0.18f, 0.086f, 986),
            Row("a chain wound three times round the cuff and an anchor at the elbow", "brass", C(0.24f, 0.48f, 0.40f), C(0.20f, 0.12f, 0.62f), C(0.03f, 0.015f, 0.16f), C(0.30f, 0.10f, 0.95f), 0.05f, C(0.46f, 0.34f, 1f), C(0.02f, 0.02f, 0.05f),
                NamedGloveLife.Sway, V(0.0670f, -0.1647f), Vector3.forward, 16f, 3.4f, 0.085f, 2311),
            Row("a spread wing of six glass feathers with an eye in every one", "chrome", C(0.74f, 0.62f, 0.82f), C(0.38f, 0.42f, 1f), C(0.05f, 0.08f, 0.40f), C(0.20f, 0.30f, 1.2f), 0.10f, C(0.55f, 0.95f, 1f), C(0.05f, 0.08f, 0.40f),
                NamedGloveLife.Sway, V(0.0650f, -0.2445f), Vector3.forward, 7f, 4.5f, 0.085f, 3054)
        };

        /// <summary>
        /// The plate metal of a named pair: dark forged steel, darker than its old paint and half as coloured.
        /// Three pairs that share a crest outline with another (5, 6 and 8) wear a metal of their own instead: old brass,
        /// pale bone steel and burnt copper; Cinder Kin (4) has ash grey fins on a near black body. The four pale pairs
        /// (0, 3, 7, 11) are a quarter darker again, so their worn edges and crystals stand out of the plates.
        /// </summary>
        public static Color DarkSteel(int named, Color paint)
        {
            if (named == 4) return new Color(0.40f, 0.39f, 0.38f, 1f);
            if (named == 5) return new Color(0.26f, 0.20f, 0.08f, 1f);
            if (named == 6) return new Color(0.30f, 0.29f, 0.26f, 1f);
            if (named == 8) return new Color(0.24f, 0.10f, 0.05f, 1f);
            float grey = (paint.r + paint.g + paint.b) / 3f;
            if (named == 0 || named == 3 || named == 7 || named == 11) { paint *= 0.75f; grey *= 0.75f; }
            return new Color((paint.r + grey) * 0.5f * DarkShare, (paint.g + grey) * 0.5f * DarkShare, (paint.b + grey) * 0.5f * DarkShare, 1f);
        }

        /// <summary>How bright the dark steel of a named pair is, as a share of its old paint.</summary>
        public const float DarkShare = 0.85f;

        private static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }
        private static Vector3 V(float x, float y) { return new Vector3(x, y, 0f); }

        private static NamedGloveRow Row(string crest, string kind, Color metal, Color body, Color deep, Color glow, float cloudy, Color light, Color dark,
            NamedGloveLife life, Vector3 pivot, Vector3 axis, float amount, float period, float reach, int triangles)
        {
            return new NamedGloveRow { Crest = crest, MetalKind = kind, Metal = metal, Body = body, Deep = deep, Glow = glow, Cloudy = cloudy, Light = light, Dark = dark,
                Life = life, Pivot = pivot, Axis = axis, Amount = amount, Period = period, Reach = reach, Triangles = triangles };
        }

        /// <summary>True for the number of a named pair (0 to 11).</summary>
        public static bool Valid(int named) { return named >= 0 && named < Count; }

        /// <summary>The row of a named pair, or null.</summary>
        public static NamedGloveRow Of(int named) { return Valid(named) ? Rows[named] : null; }

        /// <summary>The family of a named pair: 0 Ember, 1 Storm, 2 Void, 3 Glass.</summary>
        public static int Family(int named) { return ((named % 4) + 4) % 4; }

        /// <summary>File of the crest on the cuff (forearm bone, origin at the elbow).</summary>
        public static string Cuff(int named) { return "glove_named_" + named + "_cuff"; }
        /// <summary>File of the crest on the back of the hand (hand bone, origin at the wrist).</summary>
        public static string Hand(int named) { return "glove_named_" + named + "_hand"; }
        /// <summary>File of the living thing (forearm bone, built round its pivot).</summary>
        public static string Live(int named) { return "glove_named_" + named + "_live"; }

        /// <summary>The slots of the part files: own metal, first crystal, second crystal (light), dark body.</summary>
        public const string SlotMetal = "nm", SlotCrystal = "na", SlotLight = "nb", SlotDark = "nk";

        /// <summary>
        /// Where the living thing is at a time: a step from its pivot (metres), a turn round the row's axis (degrees), its
        /// size and whether it shows. Calm (reduced effects) halves the amount: half the swing, half the swell, half as
        /// many blinks, and turns and journeys take twice as long.
        /// </summary>
        public static void LivePose(int named, float time, bool calm, out Vector3 step, out float turn, out float size, out bool shown)
        {
            step = Vector3.zero; turn = 0f; size = 1f; shown = true;
            NamedGloveRow r = Of(named);
            if (r == null || r.Period <= 0f) { shown = false; return; }
            float amount = calm ? r.Amount * 0.5f : r.Amount, period = r.Period;
            float t = Mathf.Max(0f, time) / period;
            switch (r.Life)
            {
                case NamedGloveLife.Sway: turn = amount * Mathf.Sin(t * 6.2832f); break;
                case NamedGloveLife.Spin: turn = Mathf.Repeat(t * (calm ? 0.5f : 1f), 1f) * 360f; break;
                case NamedGloveLife.Rise:
                    float f = Mathf.Repeat(t * (calm ? 0.5f : 1f), 1f);
                    step = r.Axis * f;
                    size = Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(f * Mathf.PI)));
                    shown = size > 0.05f;
                    break;
                case NamedGloveLife.Pulse: size = 1f + amount * Mathf.Sin(t * 6.2832f); break;
                case NamedGloveLife.Blink:
                    int beat = Mathf.FloorToInt(t);
                    uint h;
                    unchecked { h = (uint)beat * 747796405u + (uint)named * 2891336453u + 12345u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; }
                    shown = (h & 1023u) < amount * 1024f;
                    break;
            }
        }

        /// <summary>How far the pair can stand off the skin with its living thing on its way.</summary>
        public static float Out(int named)
        {
            NamedGloveRow r = Of(named);
            if (r == null) return 0f;
            return r.Reach + (r.Life == NamedGloveLife.Rise ? Mathf.Max(0f, r.Axis.x) : 0f);
        }

        /// <summary>How different two colours are (0 the same).</summary>
        public static float Distance(Color a, Color b)
        {
            float r = a.r - b.r, g = a.g - b.g, bl = a.b - b.b;
            return Mathf.Sqrt(r * r + g * g + bl * bl);
        }
    }
}
