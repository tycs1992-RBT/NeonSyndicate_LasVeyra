using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The held line itself. Each of the two lines (ours and the rival's) owns two meshes whose corners are written again
    /// every frame into kept arrays: one of light (a wide halo, a glow, a twisted crystal core with bright and dim faces,
    /// the glow of the knots and of both ends, the streak on the ground) and one dark sheath behind it that keeps the
    /// colour full against a bright day. Five solid crystal knots slide toward the beast.
    /// </summary>
    public static partial class BondLineFx
    {
        private const int Pts = 29, Per = 17, Knots = 5, Fans = Knots + 2, FanPer = 9, FloorPts = 5;
        private const float CoreHalf = 0.034f, GlowHalf = 0.20f, HaloHalf = 0.52f, DarkHalf = 0.15f, StreakHalf = 0.55f;

        private sealed class Held
        {
            public GameObject Go;
            public Mesh Light, Dark;
            public readonly Vector3[] LV = new Vector3[Pts * Per + Fans * FanPer], DV = new Vector3[Pts * 3];
            public readonly Color32[] LC = new Color32[Pts * Per + Fans * FanPer], DC = new Color32[Pts * 3];
            public readonly Transform[] Knot = new Transform[Knots];
            public readonly MeshRenderer[] KnotR = new MeshRenderer[Knots];
            public readonly float[] Floor = new float[FloorPts];
            public readonly bool[] HasFloor = new bool[FloorPts];
            public int LastFrame = -10;
            public bool Shown;
            public Vector3 Palm, Heart, PrevPalm, PrevHeart, Bend;
            public float Phase, MoteIn, ShardIn, Clock;
        }

        private static readonly Held[] _held = new Held[6];
        private static readonly float[] FaceLight = { 1f, 0.42f, 0.78f, 0.30f };

        private static Color32 C32(Color c, float a)
        {
            return new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), (byte)(Mathf.Clamp01(a) * 255f));
        }

        private static float Rnd(int i)
        {
            float s = Mathf.Sin(i * 12.9898f + 4.137f) * 43758.547f;
            return s - Mathf.Floor(s);
        }

        private static void Strip3(List<int> t, int a, int b)
        {
            for (int k = 0; k < 2; k++)
            {
                t.Add(a + k); t.Add(b + k); t.Add(a + k + 1);
                t.Add(a + k + 1); t.Add(b + k); t.Add(b + k + 1);
            }
        }

        private static Held Make(int slot)
        {
            Transform root = BattleFx.Root;
            if (root == null) return null;
            Held h = new Held();
            h.Go = new GameObject(slot == 0 ? "Bond line" : slot == 1 ? "Bond line of the rival" : "Bond line of an ally " + slot);
            h.Go.transform.SetParent(root, false);
            List<int> lt = new List<int>(), dt = new List<int>();
            for (int i = 0; i < Pts - 1; i++)
            {
                int a = i * Per, b = (i + 1) * Per;
                Strip3(lt, a, b);
                Strip3(lt, a + 3, b + 3);
                for (int j = 0; j < 4; j++)
                {
                    int q = a + 6 + j * 2, r = b + 6 + j * 2;
                    lt.Add(q); lt.Add(r); lt.Add(q + 1);
                    lt.Add(q + 1); lt.Add(r); lt.Add(r + 1);
                }
                Strip3(lt, a + 14, b + 14);
                Strip3(dt, i * 3, (i + 1) * 3);
            }
            for (int f = 0; f < Fans; f++)
            {
                int o = Pts * Per + f * FanPer;
                for (int k = 0; k < 8; k++) { lt.Add(o); lt.Add(o + 1 + k); lt.Add(o + 1 + (k + 1) % 8); }
            }
            h.Light = new Mesh { name = "Bond line light" };
            h.Light.MarkDynamic();
            h.Light.SetVertices(h.LV);
            h.Light.SetColors(h.LC);
            h.Light.SetTriangles(lt, 0);
            h.Dark = new Mesh { name = "Bond line sheath" };
            h.Dark.MarkDynamic();
            h.Dark.SetVertices(h.DV);
            h.Dark.SetColors(h.DC);
            h.Dark.SetTriangles(dt, 0);
            MeshRenderer dark = BattleFx.Part("Sheath", h.Go.transform, h.Dark, BattleFx.DarkMat);
            dark.sortingOrder = -1;
            BattleFx.Part("Light", h.Go.transform, h.Light, BattleFx.LineMat);
            for (int k = 0; k < Knots; k++)
            {
                h.KnotR[k] = BattleFx.Part("Knot " + k, h.Go.transform, BigShapes.Block(), BigMats.Lit(WarFamily.Glass));
                h.Knot[k] = h.KnotR[k].transform;
            }
            return h;
        }

        /// <summary>
        /// One frame of a held line from his palm to the heart stone of the beast. Call it every frame while the line is
        /// held; a line that was not drawn for a frame is gone. grown01 is how much of it has grown from the palm,
        /// strain01 how near it is to breaking (thinner, flickers, trembles), rival the white line with the red core.
        /// </summary>
        public static void Draw(Vector3 palm, Vector3 heart, WarFamily hand, WarFamily heartOf, float grown01, float strain01, bool rival) { Draw(rival ? 1 : 0, palm, heart, hand, heartOf, grown01, strain01); }

        /// <summary>The same for the line in a slot of its own: 0 his own, 1 the rival's, 2 to 4 the Echoes', 5 the one between two fighters.</summary>
        internal static void Draw(int slot, Vector3 palm, Vector3 heart, WarFamily hand, WarFamily heartOf, float grown01, float strain01)
        {
            bool rival = slot == 1;
            Held h = _held[slot];
            if (h == null || h.Go == null) { h = Make(slot); _held[slot] = h; }
            if (h == null) return;
            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f), len = (heart - palm).magnitude;
            if (len < 0.05f) { Hide(h); return; }
            int frame = Time.frameCount;
            // A fresh line, or both ends swapped in one frame by a trade: nothing of the old one is carried over.
            bool fresh = h.LastFrame < frame - 1 || (palm - h.Palm).sqrMagnitude > 2.5f || (heart - h.Heart).sqrMagnitude > 2.5f;
            if (h.LastFrame != frame)
            {
                h.PrevPalm = fresh ? palm : h.Palm;
                h.PrevHeart = fresh ? heart : h.Heart;
                // The middle hangs back a little behind the ends that pull it: a blade of light under tension.
                Vector3 moved = ((palm - h.PrevPalm) + (heart - h.PrevHeart)) * 0.5f;
                h.Bend = fresh ? Vector3.zero : Vector3.ClampMagnitude(h.Bend * Mathf.Exp(-9f * dt) - moved * 0.75f, len * 0.045f);
                h.Clock += dt;
                h.Phase += dt * (rival ? 0.42f : 0.24f);
            }
            h.Palm = palm;
            h.Heart = heart;
            h.LastFrame = frame;
            if (!h.Shown) { h.Go.SetActive(true); h.Shown = true; }
            h.Go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            float grown = Mathf.Clamp01(grown01), strain = Mathf.Clamp01(strain01), time = h.Clock;
            Vector3 eye = BondFxShapes.Eye(), way = (heart - palm) / len, flatSide = BondFxShapes.Aside(way);
            Color tintA = rival ? new Color(1f, 0.96f, 0.94f) : BattleFx.Tint(hand), tintB = rival ? new Color(1f, 0.96f, 0.94f) : BattleFx.Tint(heartOf);
            Color hotA = rival ? new Color(1f, 0.10f, 0.05f) : BattleFx.Hot(hand), hotB = rival ? new Color(1f, 0.10f, 0.05f) : BattleFx.Hot(heartOf);
            Color deepA = rival ? new Color(0.45f, 0.02f, 0.02f) : tintA * 0.30f, deepB = rival ? new Color(0.45f, 0.02f, 0.02f) : tintB * 0.30f;
            int tick = Mathf.FloorToInt(time * 30f);
            float thin = 1f - 0.5f * strain, flick = 1f - 0.55f * strain * Rnd(tick + slot * 17), shake = 0.07f * strain + (rival ? 0.018f : 0f);
            float calm = BattleFx.Calm ? 0.8f : 1f, bow = len * 0.014f, pulse = 0.92f + 0.08f * Mathf.Sin(time * 7f);

            for (int k = 0; k < FloorPts; k++)
            {
                Vector3 at = Vector3.Lerp(palm, heart, k / (float)(FloorPts - 1)), n;
                Vector3 g = BattleFx.Ground(at, out n);
                h.HasFloor[k] = g.y < at.y - 0.05f;
                h.Floor[k] = g.y;
            }

            for (int i = 0; i < Pts; i++)
            {
                float u = i / (float)(Pts - 1), arc = 4f * u * (1f - u), blend = Mathf.SmoothStep(0f, 1f, (u - 0.3f) / 0.4f);
                Vector3 p = palm + (heart - palm) * u + (Vector3.up * bow + h.Bend) * arc;
                p += (Vector3.up * Mathf.Sin(u * 9.4f + time * 9f) + flatSide * Mathf.Cos(u * 7.1f - time * 7f)) * (0.010f * arc);
                if (shake > 0f) p += (Vector3.up * (Rnd(i * 7 + tick) - 0.5f) + flatSide * (Rnd(i * 11 + tick + 3) - 0.5f)) * (2f * shake * arc);
                Vector3 look = eye - p;
                Vector3 side = Vector3.Cross(way, look);
                side = side.sqrMagnitude < 1e-6f ? flatSide : side.normalized;
                Vector3 norm = Vector3.Cross(side, way);
                // What is not grown yet is not there; the ends are pointed; strained, pieces of it go out.
                float on = u <= grown + 0.001f ? 1f : 0f, tip = Mathf.Clamp01(u / 0.05f) * Mathf.Clamp01((1f - u) / 0.05f);
                if (strain > 0.55f && Rnd(i * 3 + tick / 2) < (strain - 0.55f) * 0.9f) on *= 0.12f;
                float knot = 0f;
                for (int k = 0; k < Knots; k++)
                {
                    float d = u - Mathf.Repeat(k / (float)Knots + h.Phase, 1f);
                    knot += Mathf.Exp(-d * d * 900f);
                }
                // The rival's line has teeth: every other place its glow is broader.
                float wide = thin * (0.6f + 0.4f * tip) * (1f + 0.7f * knot) * (rival && (i & 1) == 1 ? 1.45f : 1f);
                float a = on * flick * calm;
                Color tint = Color.Lerp(tintA, tintB, blend), hot = Color.Lerp(hotA, hotB, blend), deep = Color.Lerp(deepA, deepB, blend);
                int o = i * Per;
                Color32 none = C32(tint, 0f);
                h.LV[o] = p - side * (HaloHalf * wide); h.LV[o + 1] = p; h.LV[o + 2] = p + side * (HaloHalf * wide);
                h.LC[o] = none; h.LC[o + 1] = C32(tint, 0.20f * a * pulse * tip); h.LC[o + 2] = none;
                h.LV[o + 3] = p - side * (GlowHalf * wide); h.LV[o + 4] = p; h.LV[o + 5] = p + side * (GlowHalf * wide);
                h.LC[o + 3] = none; h.LC[o + 4] = C32(tint, 0.85f * a * tip); h.LC[o + 5] = none;
                // The core: a flat diamond that twists along the line, each face with its own brightness.
                float twist = u * len * 2.6f - time * 3.2f, rx = CoreHalf * 1.7f * thin * (1f + 0.9f * knot) * (0.35f + 0.65f * tip), ry = CoreHalf * 0.75f * thin;
                Vector3 ax = side * Mathf.Cos(twist) + norm * Mathf.Sin(twist), ay = norm * Mathf.Cos(twist) - side * Mathf.Sin(twist);
                for (int j = 0; j < 4; j++)
                {
                    Vector3 c0 = p + Corner(ax, ay, rx, ry, j), c1 = p + Corner(ax, ay, rx, ry, j + 1);
                    Color32 fc = C32(hot, a * FaceLight[j]);
                    h.LV[o + 6 + j * 2] = c0; h.LV[o + 7 + j * 2] = c1;
                    h.LC[o + 6 + j * 2] = fc; h.LC[o + 7 + j * 2] = fc;
                }
                // The light on the ground under it: a soft streak that swells where a knot passes.
                float fu = u * (FloorPts - 1);
                int f0 = Mathf.Min(FloorPts - 2, (int)fu);
                float floor = Mathf.Lerp(h.Floor[f0], h.Floor[f0 + 1], fu - f0), high = p.y - floor;
                float ga = h.HasFloor[f0] && h.HasFloor[f0 + 1] ? Mathf.Clamp01(1f - high / 4f) * 0.34f * a * tip * (0.7f + 0.6f * knot) : 0f;
                Vector3 g = new Vector3(p.x, floor + 0.05f, p.z), gs = new Vector3(flatSide.x, 0f, flatSide.z) * (StreakHalf * (0.8f + 0.5f * knot + 0.25f * Rnd(i * 5)));
                h.LV[o + 14] = g - gs; h.LV[o + 15] = g; h.LV[o + 16] = g + gs;
                h.LC[o + 14] = none; h.LC[o + 15] = C32(tint, ga); h.LC[o + 16] = none;
                // The sheath behind the light.
                int d3 = i * 3;
                h.DV[d3] = p - side * (DarkHalf * wide); h.DV[d3 + 1] = p; h.DV[d3 + 2] = p + side * (DarkHalf * wide);
                h.DC[d3] = C32(deep, 0f); h.DC[d3 + 1] = C32(deep, 0.60f * on * tip); h.DC[d3 + 2] = C32(deep, 0f);
            }

            // The knots: solid crystal that slides toward the beast, each in a glow of its own.
            Material matA = BigMats.Lit(rival ? WarFamily.Glass : hand), matB = BigMats.Lit(rival ? WarFamily.Glass : heartOf);
            for (int k = 0; k < Knots; k++)
            {
                float u = Mathf.Repeat(k / (float)Knots + h.Phase, 1f), arc = 4f * u * (1f - u);
                Vector3 p = palm + (heart - palm) * u + (Vector3.up * bow + h.Bend) * arc;
                float size = u <= grown ? Mathf.Clamp01(u / 0.07f) * Mathf.Clamp01((1f - u) / 0.07f) * (1f - 0.45f * strain) : 0f;
                Transform kt = h.Knot[k];
                if (kt != null)
                {
                    Material want = u < 0.5f ? matA : matB;
                    if (want != null && h.KnotR[k].sharedMaterial != want) h.KnotR[k].sharedMaterial = want;
                    kt.SetPositionAndRotation(p, BigKit.Along(way) * Quaternion.AngleAxis(time * 220f + k * 70f, Vector3.up));
                    kt.localScale = new Vector3(0.20f, 0.40f, 0.20f) * size;
                }
                Color kc = rival ? hotA : Color.Lerp(tintA, tintB, Mathf.SmoothStep(0f, 1f, (u - 0.3f) / 0.4f));
                Fan(h, k, p, eye, 0.30f * size, kc, 0.75f * flick * calm);
            }
            // Both ends burn: his palm, and the heart stone (or the head of the line while it grows).
            Vector3 head = grown >= 0.999f ? heart : palm + (heart - palm) * grown + (Vector3.up * bow) * (4f * grown * (1f - grown));
            Fan(h, Knots, palm, eye, 0.34f * pulse * thin, hotA, 0.9f * flick * calm);
            Fan(h, Knots + 1, head, eye, (grown >= 0.999f ? 0.46f : 0.60f) * pulse * thin, hotB, (grown > 0.01f ? 0.95f : 0f) * flick * calm);

            h.Light.SetVertices(h.LV);
            h.Light.SetColors(h.LC);
            h.Dark.SetVertices(h.DV);
            h.Dark.SetColors(h.DC);
            Bounds b = new Bounds((palm + heart) * 0.5f, new Vector3(Mathf.Abs(heart.x - palm.x) + 3f, Mathf.Abs(heart.y - palm.y) + 6f, Mathf.Abs(heart.z - palm.z) + 3f));
            h.Light.bounds = b;
            h.Dark.bounds = b;

            // Small splinters and motes fall from it.
            WarFamily fall = rival ? WarFamily.Glass : (Random.value < 0.5f ? hand : heartOf);
            h.MoteIn -= dt;
            if (h.MoteIn <= 0f && grown > 0.1f)
            {
                h.MoteIn = 0.06f + 0.05f * Random.value;
                float u = Random.value * grown;
                BattleFx.Motes(fall, palm + (heart - palm) * u + Vector3.up * (bow * 4f * u * (1f - u)), Vector3.down, 0.9f, 0.5f, 0.05f, 0.8f, 1);
            }
            h.ShardIn -= dt;
            if (h.ShardIn <= 0f && grown > 0.1f)
            {
                h.ShardIn = (rival ? 0.22f : 0.34f) * (1f - 0.5f * strain);
                float u = Random.value * grown;
                BattleFx.Shards(fall, palm + (heart - palm) * u, Vector3.down, 1.4f, 0.6f, 0.045f + 0.03f * strain, 0.8f, 1);
            }
        }

        private static Vector3 Corner(Vector3 ax, Vector3 ay, float rx, float ry, int j)
        {
            switch (j & 3)
            {
                case 0: return ax * rx;
                case 1: return ay * ry;
                case 2: return ax * -rx;
                default: return ay * -ry;
            }
        }

        private static void Fan(Held h, int index, Vector3 at, Vector3 eye, float radius, Color c, float strength)
        {
            int o = Pts * Per + index * FanPer;
            Vector3 look = eye - at;
            look = look.sqrMagnitude < 1e-6f ? Vector3.back : look.normalized;
            Vector3 x = BondFxShapes.Aside(look), y = Vector3.Cross(look, x);
            h.LV[o] = at;
            h.LC[o] = C32(c, strength);
            Color32 none = C32(c, 0f);
            for (int k = 0; k < 8; k++)
            {
                // Eight rays, long and short in turn: a small star, no round blob.
                float a = k * 0.7854f, r = radius * ((k & 1) == 0 ? 1f : 0.55f);
                h.LV[o + 1 + k] = at + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r;
                h.LC[o + 1 + k] = none;
            }
        }

        private static void Hide(Held h)
        {
            if (h == null || !h.Shown) return;
            h.Shown = false;
            if (h.Go != null) h.Go.SetActive(false);
        }

        /// <summary>Which way the nearest held line moved at a place during the last frame (zero when no line is near or it jumped).</summary>
        private static Vector3 MovedAt(Vector3 at)
        {
            Vector3 best = Vector3.zero;
            float near = 4f;
            for (int s = 0; s < _held.Length; s++)
            {
                Held h = _held[s];
                if (h == null || h.LastFrame < Time.frameCount - 2) continue;
                Vector3 ab = h.Heart - h.Palm;
                float u = Mathf.Clamp01(Vector3.Dot(at - h.Palm, ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                float d = (h.Palm + ab * u - at).sqrMagnitude;
                if (d >= near) continue;
                near = d;
                best = Vector3.Lerp(h.Palm - h.PrevPalm, h.Heart - h.PrevHeart, u);
            }
            return best;
        }

        private static void ResetHeld()
        {
            for (int s = 0; s < _held.Length; s++)
            {
                Held h = _held[s];
                if (h == null) continue;
                if (h.Go != null) Object.Destroy(h.Go);
                if (h.Light != null) Object.Destroy(h.Light);
                if (h.Dark != null) Object.Destroy(h.Dark);
                _held[s] = null;
            }
        }
    }
}
