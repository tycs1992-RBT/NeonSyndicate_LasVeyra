using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain rules of the crystal light of his hands: how long it grows, holds and breaks, which pieces of an old arm
    /// weapon make the weapon of light, and how a shape is split into the pieces that fly apart. Free of the engine.
    /// </summary>
    public static class HandLightRules
    {
        /// <summary>An echo hand comes out of his hand in this time, the weapon of a style is poured out in this one, both break in the last.</summary>
        public const float ThrowGrow = 0.05f, FlashGrow = 0.06f, BreakSeconds = 0.25f;
        /// <summary>The fewest and the most pieces a shape breaks into, and how many bodies a part needs to count as made of pieces already.</summary>
        public const int FewPieces = 30, MostPieces = 60, OwnBodies = 12;
        /// <summary>How much longer a thrown hand is along its way.</summary>
        public const float Stretch = 1.22f;
        /// <summary>A thrown hand shorter than this is drawn with the second level of its part (a third of the triangles).</summary>
        public const float SmallHand = 0.9f;
        /// <summary>The rarity from which the rim takes the rarity colour (Rare).</summary>
        public const int RimFrom = 2;

        /// <summary>How far something has been poured out, 0 to 1, at an age.</summary>
        public static float Grown(float age, float growSeconds)
        {
            if (growSeconds <= 0f) return 1f;
            float t = Mathf.Clamp01(age / growSeconds);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>How far something has broken, 0 to 1, this long after its end. Reduced effects break in half the time.</summary>
        public static float Broken(float sinceEnd, bool calm)
        {
            if (sinceEnd <= 0f) return 0f;
            return Mathf.Clamp01(sinceEnd / (calm ? BreakSeconds * 0.5f : BreakSeconds));
        }

        /// <summary>The size of a thrown hand at an age: small in the hand, full after ThrowGrow.</summary>
        public static float ThrownSize(float age) { return Mathf.Lerp(0.18f, 1f, Grown(age, ThrowGrow)); }

        /// <summary>
        /// How much bigger the weapon of light is than the weapon that once sat on the arm. It weighs nothing and lives a blink,
        /// so it may be great: small claws and fans grow most, the long whip and hook least. The shield keeps its size.
        /// </summary>
        public static float FlashSize(ArmKind style)
        {
            switch (style)
            {
                case ArmKind.Ember: return 1.7f;
                case ArmKind.Storm: return 1.9f;
                case ArmKind.Void: return 1.6f;
                case ArmKind.EmberClaws: return 2.4f;
                case ArmKind.StormWhip: return 1.35f;
                case ArmKind.VoidScythe: return 1.65f;
                case ArmKind.GlassBow: return 1.6f;
                case ArmKind.EmberMaul: return 1.55f;
                case ArmKind.StormSpear: return 1.65f;
                case ArmKind.VoidHook: return 1.25f;
                case ArmKind.GlassFans: return 2.1f;
                default: return 1f;
            }
        }

        /// <summary>
        /// True for a piece of an old arm weapon that belongs to the weapon of light. Roots, grips, bracers, coils and spools
        /// stayed on the arm; they are gone with the gloves.
        /// </summary>
        public static bool InFlash(ArmPiece p)
        {
            string n = p.Part ?? "";
            if (n.EndsWith("_roots") || n.EndsWith("_grip") || n.EndsWith("_spool") || n.EndsWith("_coil") || n.EndsWith("_kite") || n.EndsWith("_cracks")) return false;
            if (n.EndsWith("_spikes") && p.Bone == ArmBone.Forearm) return false;
            return p.Bone != ArmBone.UpperArm;
        }

        /// <summary>The kit part of an echo hand, and the old arm part that stands in for it until the hands are there.</summary>
        public static string HandPart(HandShape s, out string instead)
        {
            switch (s)
            {
                // A pointing hand of light is a spear hand: the fingers together and first.
                case HandShape.Palm: case HandShape.Knife: case HandShape.Point: instead = "arm_glass_core"; return "hand_palm";
                case HandShape.Spread: instead = "arm_fans_loose"; return "hand_spread";
                case HandShape.Claw: case HandShape.Cup: instead = "arm_claws_talons"; return "hand_claw";
                case HandShape.Grip: instead = "arm_void_fist"; return "hand_grip";
                default: instead = "arm_void_fist"; return "hand_fist";
            }
        }

        /// <summary>True when the palm of the shape looks along its facing (every open or half open hand); a fist looks along its knuckles.</summary>
        public static bool PalmFirst(HandShape s) { return s != HandShape.Fist && s != HandShape.Relaxed; }

        /// <summary>
        /// The point of an echo hand that is put where it is thrown or led, in the axes of its part (x thumb, y back of the hand,
        /// z fingers, 1 long from the wrist): the middle of an open palm, the hollow of a claw and of a grip, the wrist of a fist.
        /// </summary>
        public static Vector3 Middle(HandShape s)
        {
            if (!PalmFirst(s)) return Vector3.zero;
            if (s == HandShape.Grip) return new Vector3(0.02f, -0.28f, 0.45f);
            if (s == HandShape.Claw || s == HandShape.Cup) return new Vector3(0.02f, -0.20f, 0.42f);
            return new Vector3(0.02f, 0f, 0.45f);
        }

        // ------------------------------------------------------------------ the arm of light (run 5)

        /// <summary>The length of his own fist in metres: every big hand starts at this size.</summary>
        public const float FistSize = 0.11f;
        /// <summary>A hand that flies off stays on its cord this long; a hand shorter than CordHand has none, and none is tied farther from his fist than CordReach.</summary>
        public const float CordSeconds = 0.2f, CordHand = 0.3f, CordReach = 2.2f;
        /// <summary>A led hand has left his fist for its own place when it is shown this far.</summary>
        public const float OutShare = 0.55f;
        /// <summary>The arm of light has this many pieces (bands and rows of broken plates) and at most this many plates round each.</summary>
        public const int ArmFew = 6, ArmMost = 10, ArmSides = 6;
        /// <summary>Half the width of the wrist of a big hand and of his own cuff, as a share of the hand's length and in metres; CuffUp is how far above his wrist, on the cuff, the arm of light starts.</summary>
        public const float CuffUp = 0.07f;
        public const float WristWide = 0.2f, CuffWide = 0.058f;
        /// <summary>Half the width of an enemy that must stay in sight, and how far a hand must have left his fist before it is moved out of the way.</summary>
        public const float FoeHalf = 0.35f, AsideFrom = 0.6f;

        /// <summary>The share of its full size at which a hand of this length (metres) starts: the size of his fist.</summary>
        public static float StartShare(float size) { return Mathf.Clamp(FistSize / Mathf.Max(size, 0.01f), 0.01f, 1f); }

        /// <summary>The size of a thrown hand of this length at an age: his fist at first, full after ThrowGrow.</summary>
        public static float ThrownSize(float age, float size) { return Mathf.Lerp(StartShare(size), 1f, Grown(age, ThrowGrow)); }

        /// <summary>The size of a led hand of this length that is shown so far (0 to 1).</summary>
        public static float LedSize(float shown, float size) { return Mathf.Lerp(StartShare(size), 1f, Mathf.Clamp01(shown)); }

        /// <summary>How far a led hand has left his fist for the place it is led to, 0 in the fist, 1 there.</summary>
        public static float Out(float shown)
        {
            float t = Mathf.Clamp01(shown / OutShare);
            return t * t * (3f - 2f * t);
        }

        /// <summary>True when a thrown hand of this length that starts this far from his fist hangs on a cord of light.</summary>
        public static bool Corded(float size, float fromFist) { return size >= CordHand && fromFist <= CordReach; }

        /// <summary>How far the cord of a thrown hand has snapped, 0 to 1: after CordSeconds, or when the hand ends before that.</summary>
        public static float CordBroken(float age, float seconds, bool calm) { return Broken(age - Mathf.Min(CordSeconds, seconds), calm); }

        /// <summary>How many pieces an arm of light of this length has: 6 to 10.</summary>
        public static int ArmPieces(float length) { return Mathf.Clamp(Mathf.RoundToInt(ArmFew + length * 1.6f), ArmFew, ArmMost); }

        /// <summary>
        /// Where along the arm a piece lies, for its place in the row (0 to 1): the pieces stand close together at his cuff
        /// and further apart at the big hand, so no gap opens where the light leaves his own arm.
        /// </summary>
        public static float ArmPlace(float row)
        {
            float t = Mathf.Clamp01(row);
            return t * (0.4f + 0.6f * t);
        }

        /// <summary>Half the width of the arm of light at a share of its way from his cuff (0) to the wrist of the big hand (1).</summary>
        public static float ArmWide(float t, float cuff, float wrist)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Lerp(cuff, wrist, t * (0.4f + 0.6f * t));
        }

        /// <summary>
        /// A point of the arm of light: it leaves his cuff along his forearm and arrives at the wrist of the big hand along
        /// its fingers, so it bends like an arm and never cuts a corner through his body.
        /// </summary>
        public static Vector3 ArmPoint(Vector3 cuff, Vector3 forearm, Vector3 wrist, Vector3 fingers, float t)
        {
            float reach = (wrist - cuff).magnitude / 3f, u = 1f - t;
            Vector3 b = cuff + forearm * reach, c = wrist - fingers * reach;
            return cuff * (u * u * u) + b * (3f * u * u * t) + c * (3f * u * t * t) + wrist * (t * t * t);
        }

        /// <summary>The way the arm of light runs at a share of its length (not of length 1).</summary>
        public static Vector3 ArmWay(Vector3 cuff, Vector3 forearm, Vector3 wrist, Vector3 fingers, float t)
        {
            float reach = (wrist - cuff).magnitude / 3f, u = 1f - t;
            Vector3 b = cuff + forearm * reach, c = wrist - fingers * reach;
            return (b - cuff) * (3f * u * u) + (c - b) * (6f * u * t) + (wrist - c) * (3f * t * t);
        }

        /// <summary>
        /// The shape language of a family for the rows of broken plates of the arm: x how many plates round the arm, y how
        /// wide they open at their far end (above 1 flares out, below 1 folds inwards), z how much of its width a plate keeps
        /// at its far end (0.1 a spike, 1 a slab), w how much of the ring a plate fills (the rest is a dark gap).
        /// Every family is a closed sleeve of slabs now (no loose splinters at the join): Ember five rough broad plates,
        /// Storm four that flare a little, Void four that fold inwards, Glass six narrow ones.
        /// </summary>
        public static Vector4 ArmPlates(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Vector4(5f, 1.08f, 0.92f, 0.94f);
                case WarFamily.Storm: return new Vector4(4f, 1.12f, 0.8f, 0.92f);
                case WarFamily.Void: return new Vector4(4f, 0.94f, 1f, 0.94f);
                default: return new Vector4(6f, 1.06f, 0.85f, 0.92f);
            }
        }

        /// <summary>
        /// How a hand of light (its middle at a place, this wide) must move so that it does not hide the enemy from the eye:
        /// zero when it does not stand in front of him. A hand that reaches him may touch him, so the push ends there.
        /// </summary>
        public static Vector3 Aside(Vector3 eye, Vector3 foe, Vector3 at, float radius)
        {
            Vector3 line = foe - eye;
            float far = line.magnitude;
            if (far < 0.5f) return Vector3.zero;
            Vector3 dir = line / far;
            float along = Vector3.Dot(at - eye, dir);
            if (along <= 0.1f || along >= far - radius) return Vector3.zero;
            Vector3 off = at - eye - dir * along;
            float clear = radius + FoeHalf * along / far, d = off.magnitude;
            if (d >= clear) return Vector3.zero;
            // Straight in front of him it goes to the left of the picture: the camera stands a little to the right.
            Vector3 side = d > 0.02f ? off / d : -Vector3.Cross(Vector3.up, dir).normalized;
            return side * ((clear - d) * Mathf.Clamp01(far - radius - along));
        }

        /// <summary>
        /// How dense the glint round a fist is at a place (u and v from -1 to 1): a small hard heart, four long thin rays
        /// and four short ones between them, nothing at the rim and little between the rays.
        /// </summary>
        public static float Glint(float u, float v)
        {
            float d = Mathf.Sqrt(u * u + v * v);
            if (d >= 1f) return 0f;
            float heart = Mathf.Clamp01(1f - d / 0.16f);
            float long4 = Ray(u, v, d, 1f), a = 0.70710678f;
            float short4 = Ray((u + v) * a, (v - u) * a, d, 0.55f);
            float haze = 0.16f * (1f - d) * (1f - d);
            return Mathf.Clamp01(heart * heart + Mathf.Max(long4, short4 * 0.8f) + haze);
        }

        private static float Ray(float u, float v, float d, float length)
        {
            float across = Mathf.Min(Mathf.Abs(u), Mathf.Abs(v)), thin = 0.012f + 0.05f * Mathf.Max(0f, 1f - d / length);
            float along = Mathf.Clamp01(1f - d / length);
            return Mathf.Clamp01(1f - across / thin) * along;
        }

        /// <summary>How many pieces a shape of so many triangles breaks into.</summary>
        public static int PieceCount(int triangles) { return Mathf.Clamp(triangles / 40, Mathf.Min(FewPieces, Mathf.Max(1, triangles)), MostPieces); }

        /// <summary>
        /// Gives every triangle the number of its piece. Bodies that share no point are pieces already (the echo hands are
        /// made so); a shape of fewer than OwnBodies bodies is split by the nearest of evenly spread seeds. Returns how
        /// many pieces there are. Points are the corners, three for each triangle in tris.
        /// </summary>
        public static int Split(Vector3[] points, int[] tris, int seed, int[] pieceOfTri)
        {
            int count = tris.Length / 3;
            if (count == 0) return 0;
            int[] weld = Weld(points);
            int[] root = new int[points.Length];
            for (int i = 0; i < root.Length; i++) root[i] = i;
            for (int t = 0; t < count; t++)
            {
                int a = Find(root, weld[tris[t * 3]]);
                root[Find(root, weld[tris[t * 3 + 1]])] = a;
                root[Find(root, weld[tris[t * 3 + 2]])] = a;
            }
            Dictionary<int, int> bodies = new Dictionary<int, int>();
            for (int t = 0; t < count; t++)
            {
                int r = Find(root, weld[tris[t * 3]]), n;
                if (!bodies.TryGetValue(r, out n)) { n = bodies.Count; bodies[r] = n; }
                pieceOfTri[t] = n;
            }
            if (bodies.Count >= OwnBodies) return bodies.Count;
            int pieces = PieceCount(count);
            Vector3[] seeds = new Vector3[pieces];
            for (int s = 0; s < pieces; s++)
            {
                int t = (int)(((long)s * count + (seed & 1023)) / pieces) % count;
                seeds[s] = Middle(points, tris, t);
            }
            for (int t = 0; t < count; t++)
            {
                Vector3 m = Middle(points, tris, t);
                float best = float.MaxValue;
                for (int s = 0; s < pieces; s++)
                {
                    float d = (seeds[s] - m).sqrMagnitude;
                    if (d < best) { best = d; pieceOfTri[t] = s; }
                }
            }
            return pieces;
        }

        /// <summary>
        /// Marks the sharp edges: the border of the shape, the border between two pieces and every fold of more than about
        /// 25 degrees. Edge k of a triangle lies opposite its corner k. The shader draws only these as cut edges.
        /// </summary>
        public static bool[] SharpEdges(Vector3[] points, int[] tris, int[] pieceOfTri)
        {
            int count = tris.Length / 3;
            int[] weld = Weld(points);
            bool[] sharp = new bool[count * 3];
            Vector3[] normal = new Vector3[count];
            Dictionary<long, int> seen = new Dictionary<long, int>();
            for (int t = 0; t < count; t++)
            {
                Vector3 a = points[tris[t * 3]], b = points[tris[t * 3 + 1]], c = points[tris[t * 3 + 2]];
                normal[t] = Vector3.Cross(b - a, c - a).normalized;
                for (int k = 0; k < 3; k++)
                {
                    sharp[t * 3 + k] = true;
                    int p = weld[tris[t * 3 + (k + 1) % 3]], q = weld[tris[t * 3 + (k + 2) % 3]];
                    long key = p < q ? ((long)p << 32) | (uint)q : ((long)q << 32) | (uint)p;
                    int other;
                    if (!seen.TryGetValue(key, out other)) { seen[key] = t * 3 + k; continue; }
                    int ot = other / 3;
                    if (pieceOfTri[ot] == pieceOfTri[t] && Vector3.Dot(normal[ot], normal[t]) > 0.906f)
                    {
                        sharp[other] = false;
                        sharp[t * 3 + k] = false;
                    }
                }
            }
            return sharp;
        }

        private static Vector3 Middle(Vector3[] points, int[] tris, int t)
        {
            return (points[tris[t * 3]] + points[tris[t * 3 + 1]] + points[tris[t * 3 + 2]]) / 3f;
        }

        private static int Find(int[] root, int i)
        {
            while (root[i] != i) { root[i] = root[root[i]]; i = root[i]; }
            return i;
        }

        /// <summary>For every point the first point that lies in the same place (a tenth of a millimetre).</summary>
        private static int[] Weld(Vector3[] points)
        {
            int[] weld = new int[points.Length];
            Dictionary<long, int> at = new Dictionary<long, int>(points.Length);
            for (int i = 0; i < points.Length; i++)
            {
                long x = (long)Mathf.Round(points[i].x * 10000f) & 0x1FFFFF, y = (long)Mathf.Round(points[i].y * 10000f) & 0x1FFFFF, z = (long)Mathf.Round(points[i].z * 10000f) & 0x1FFFFF;
                long key = x | (y << 21) | (z << 42);
                int first;
                if (!at.TryGetValue(key, out first)) { first = i; at[key] = i; }
                weld[i] = first;
            }
            return weld;
        }
    }
}
