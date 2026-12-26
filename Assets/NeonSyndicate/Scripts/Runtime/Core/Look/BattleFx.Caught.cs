using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A glowing ball of a family: white heart, the full colour round it, a dark edge, light that crackles out of it. It sits in
    /// his raised palm while he holds a caught bolt, flies at the head of the bolt he throws back, and burns in the chest of an
    /// enemy whose plate he broke. Place it every frame, Off when it is over.
    /// </summary>
    public sealed class CaughtLook
    {
        internal GameObject Go;
        internal Transform Body, Heart, ArcA, ArcB;
        /// <summary>The broad band of light behind a ball that flies; the others have none.</summary>
        internal TrailRenderer Tail;
        internal WarFamily Family;
        internal float NextPulse, NextArc, NextLight, Size = 1f;

        /// <summary>Where it is now.</summary>
        public Vector3 At { get; private set; }

        /// <summary>Puts it at a point: held is the seconds since it began, tremble 0 to 1 how near it is to falling apart.</summary>
        public void Place(Vector3 at, float held, float tremble)
        {
            if (Go == null) return;
            At = at;
            BattleFx.StepCaught(this, at, held, tremble);
        }

        /// <summary>Puts it out.</summary>
        public void Off() { if (Go != null) Go.SetActive(false); }
    }

    public static partial class BattleFx
    {
        /// <summary>One ball for each hand and family, and those that fly or burn in a chest, all made when they are first needed.</summary>
        private static readonly CaughtLook[] _palmLooks = new CaughtLook[2 * Families];
        private static readonly List<CaughtLook> _looseLooks = new List<CaughtLook>(8);
        private static readonly Material[] _caughtHalo = new Material[Families];
        private static Material _ballMat;

        private static void ResetCaught()
        {
            for (int i = 0; i < _palmLooks.Length; i++) _palmLooks[i] = null;
            for (int i = 0; i < _caughtHalo.Length; i++) _caughtHalo[i] = null;
            _looseLooks.Clear();
            _ballMat = null;
        }

        /// <summary>White paint for shapes that bring their colour in every corner, laid over the picture so that a colour stays a colour by day.</summary>
        private static Material BallMat
        {
            get
            {
                if (_ballMat == null) _ballMat = PowerFx.Laid(LightMat("Caught ball", Color.white, null));
                return _ballMat;
            }
        }

        /// <summary>The colour of a family in the strengths of ReadSignShapes.Paint: 0 dark, 1 full, 2 light, 3 hot.</summary>
        private static Color Shade(WarFamily f, int strength, float times, float alpha)
        {
            Color c = ReadSignShapes.Paint(BattleFxFamilyRules.SignLight(f), BattleFxFamilyRules.SignHot(f), f, strength) * times;
            return new Color(c.r, c.g, c.b, alpha);
        }

        /// <summary>The soft light round the ball, laid over the picture: a glow that adds itself burned out to white in the pictures of the night.</summary>
        private static Material CaughtHalo(WarFamily f)
        {
            if (f == WarFamily.Glass) return Flare();
            int i = (int)f & 3;
            if (_caughtHalo[i] == null) _caughtHalo[i] = PowerFx.Laid(LightMat("Caught glow " + f, Shade(f, 1, 1.35f, 1f), Tex.SoftDot()));
            return _caughtHalo[i];
        }

        /// <summary>The ball in the right (0) or left (1) palm.</summary>
        internal static CaughtLook Caught(WarFamily f, int hand)
        {
            if (Root == null) return null;
            int i = (hand & 1) * Families + ((int)f & 3);
            if (_palmLooks[i] == null || _palmLooks[i].Go == null) _palmLooks[i] = MakeBall(f);
            return Burns(_palmLooks[i], 1f);
        }

        /// <summary>A ball that belongs to no hand: at the head of a thrown bolt, or in a chest. Size 1 is the one in his palm.</summary>
        internal static CaughtLook Ball(WarFamily f, float size)
        {
            if (Root == null) return null;
            for (int i = 0; i < _looseLooks.Count; i++)
                if (_looseLooks[i].Go != null && !_looseLooks[i].Go.activeSelf && _looseLooks[i].Family == f) return Burns(_looseLooks[i], size);
            CaughtLook c = MakeBall(f);
            _looseLooks.Add(c);
            return Burns(c, size);
        }

        /// <summary>The ball at the head of the bolt he throws back. It draws a broad band behind it that keeps its colour by day and by night.</summary>
        internal static CaughtLook Thrown(WarFamily mine, float size, Vector3 from)
        {
            CaughtLook c = Ball(mine, size);
            if (c == null) return null;
            if (c.Tail == null)
            {
                GameObject go = new GameObject("Tail");
                go.transform.SetParent(c.Go.transform, false);
                TrailRenderer t = go.AddComponent<TrailRenderer>();
                t.sharedMaterial = BallMat;
                t.time = 0.30f;
                t.minVertexDistance = 0.15f;
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.receiveShadows = false;
                t.numCapVertices = 0;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.3f, 0.6f), new Keyframe(1f, 0f));
                t.startColor = Shade(mine, 2, 1.2f, 1f);
                t.endColor = Shade(mine, 1, 1.2f, 0.15f);
                c.Tail = t;
            }
            c.Go.transform.position = from;
            c.Tail.widthMultiplier = CatchThrowRules.Ball * 0.95f * size * (Calm ? 0.7f : 1f);
            c.Tail.Clear();
            c.Tail.emitting = true;
            return c;
        }

        private static CaughtLook Burns(CaughtLook c, float size)
        {
            if (c.Tail != null) c.Tail.emitting = false;
            c.NextPulse = c.NextArc = c.NextLight = 0f;
            c.Size = size;
            c.Go.SetActive(true);
            return c;
        }

        private static CaughtLook MakeBall(WarFamily f)
        {
            CaughtLook c = new CaughtLook { Family = f, Go = new GameObject("Ball " + f) };
            Transform t = c.Go.transform;
            t.SetParent(_root, false);
            Layer(t, "Glow", Square(), CaughtHalo(f), 0).localScale = Vector3.one * (f == WarFamily.Glass ? 2.3f : 2.1f);
            c.Body = Layer(t, "Ball", BallMesh(f), BallMat, 1);
            c.ArcA = Layer(t, "Crackle", ArcMesh(f, 0), BallMat, 2);
            c.ArcB = Layer(t, "Crackle", ArcMesh(f, 1), BallMat, 2);
            c.Heart = Layer(t, "Heart", HeartMesh(f), BallMat, 3);
            return c;
        }

        /// <summary>One flat layer of the ball, a hair before the one below it.</summary>
        private static Transform Layer(Transform parent, string name, Mesh mesh, Material mat, int order)
        {
            MeshRenderer r = Part(name, parent, mesh, mat);
            r.sortingOrder = order;
            r.transform.localPosition = new Vector3(0f, 0f, -0.02f * order);
            return r.transform;
        }

        /// <summary>The body, one metre across: rings of colour from white to a dark edge, cut into facets so that it is crystal light and not a lamp.</summary>
        private static Mesh BallMesh(WarFamily f)
        {
            return Kept("ball " + f, () =>
            {
                const int around = 26;
                float[] r = { 0f, 0.10f, 0.21f, 0.37f, 0.485f, 0.52f };
                Color[] c = { new Color(0.85f, 0.85f, 0.85f, 1f), Shade(f, 3, 1f, 1f), Shade(f, 2, 1.15f, 1f), Shade(f, 1, 1.25f, 1f), Shade(f, 1, 0.45f, 1f), Shade(f, 1, 0.30f, 0f) };
                List<Vector3> p = new List<Vector3>();
                List<Color> k = new List<Color>();
                List<int> t = new List<int>();
                for (int ring = 0; ring + 1 < r.Length; ring++)
                    for (int s = 0; s < around; s++)
                    {
                        float facet = ring == 0 ? 1f : 0.80f + 0.42f * Hash(s + 7 * ring, 11 + (int)f);
                        FaceOn(p, k, t, BallPoint(r[ring], s, around, f), BallPoint(r[ring + 1], s, around, f), BallPoint(r[ring + 1], s + 1, around, f), BallPoint(r[ring], s + 1, around, f),
                            Times(c[ring], facet), Times(c[ring + 1], facet), Times(c[ring + 1], facet), Times(c[ring], facet));
                    }
                return Painted(p, k, t);
            });
        }

        private static Color Times(Color c, float by) { return new Color(c.r * by, c.g * by, c.b * by, c.a); }

        private static Vector3 BallPoint(float r, int s, int around, WarFamily f)
        {
            float a = (s % around) * Mathf.PI * 2f / around, wave = 1f + 0.05f * Mathf.Sin(a * 5f + (int)f) + 0.03f * Mathf.Sin(a * 9f);
            return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r * wave);
        }

        /// <summary>The white heart: a star that turns against the ball.</summary>
        private static Mesh HeartMesh(WarFamily f)
        {
            return Kept("ball heart " + f, () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<Color> k = new List<Color>();
                List<int> t = new List<int>();
                Color white = new Color(1.1f, 1.1f, 1.1f, 1f), tip = Shade(f, 3, 1.2f, 0f);
                for (int s = 0; s < 9; s++)
                {
                    float a = s * Mathf.PI * 2f / 9f, half = Mathf.PI / 9f, far = 0.22f + 0.13f * Hash(s, 3);
                    Vector3 l = new Vector3(Mathf.Cos(a - half), Mathf.Sin(a - half), 0f) * 0.12f, m = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * far, r = new Vector3(Mathf.Cos(a + half), Mathf.Sin(a + half), 0f) * 0.12f;
                    FaceOn(p, k, t, Vector3.zero, l, m, r, white, white, tip, white);
                }
                return Painted(p, k, t);
            });
        }

        /// <summary>Light that breaks out of the ball: jagged lines from its heart past its edge, and two that run round it.</summary>
        private static Mesh ArcMesh(WarFamily f, int turn)
        {
            return Kept("ball arcs " + f + turn, () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<Color> k = new List<Color>();
                List<int> t = new List<int>();
                Color root = Color.Lerp(Color.white, Shade(f, 3, 1.1f, 1f), 0.45f), tip = Shade(f, 2, 1.3f, 0.9f);
                for (int b = 0; b < 5; b++)
                {
                    float a = (b + 0.5f * turn + 0.5f * Hash(b, 21 + turn)) * Mathf.PI * 2f / 5f, reach = 0.66f + 0.34f * Hash(b, 5 + turn);
                    Vector3 last = Vector3.zero;
                    for (int s = 0; s <= 5; s++)
                    {
                        float u = s / 5f, off = (Hash(b * 7 + s, 31 + turn) - 0.5f) * (s == 0 ? 0.1f : 0.75f), r = Mathf.Lerp(0.20f, reach, u);
                        // Every second one bends round the ball instead of leaving it.
                        float at = a + off + (b % 2 == 1 ? u * 1.5f : 0f);
                        if (b % 2 == 1) r = Mathf.Lerp(0.42f, 0.60f, u);
                        Vector3 now = new Vector3(Mathf.Cos(at), Mathf.Sin(at), 0f) * r;
                        if (s > 0)
                        {
                            Vector3 side = Vector3.Cross((now - last).normalized, Vector3.forward);
                            float w0 = Mathf.Lerp(0.034f, 0.008f, (s - 1) / 5f), w1 = Mathf.Lerp(0.034f, 0.008f, u);
                            Color c0 = Color.Lerp(root, tip, (s - 1) / 5f), c1 = Color.Lerp(root, tip, u);
                            FaceOn(p, k, t, last - side * w0, now - side * w1, now + side * w1, last + side * w0, c0, c1, c1, c0);
                        }
                        last = now;
                    }
                }
                return Painted(p, k, t);
            });
        }

        /// <summary>Four corners with their colours, seen from both sides (the paint does not cull).</summary>
        private static void FaceOn(List<Vector3> p, List<Color> k, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = p.Count;
            p.Add(a); p.Add(b); p.Add(c); p.Add(d);
            k.Add(ca); k.Add(cb); k.Add(cc); k.Add(cd);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        private static Mesh Painted(List<Vector3> p, List<Color> k, List<int> t)
        {
            Mesh m = new Mesh();
            m.SetVertices(p);
            m.SetColors(k);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        internal static void StepCaught(CaughtLook c, Vector3 at, float held, float tremble)
        {
            float shake = tremble * 0.025f, grow = Mathf.Clamp01(held / 0.16f);
            float size = CatchThrowRules.Ball * c.Size * (Calm ? 0.85f : 1f) * (1f + 0.05f * Mathf.Sin(held * 17f) + 0.09f * tremble * Mathf.Sin(held * 64f));
            // It swells past its size in the first blink, then stands.
            if (grow < 1f) size *= Mathf.Lerp(0.35f, 1f, grow) + 0.45f * Mathf.Sin(grow * Mathf.PI);
            Transform t = c.Go.transform;
            Camera cam = Camera.main;
            t.SetPositionAndRotation(at + new Vector3(Mathf.Sin(held * 61f), Mathf.Sin(held * 73f), Mathf.Sin(held * 53f)) * shake, cam != null ? cam.transform.rotation : Quaternion.identity);
            t.localScale = Vector3.one * size;
            c.Body.localRotation = Quaternion.Euler(0f, 0f, held * 75f);
            c.Heart.localRotation = Quaternion.Euler(0f, 0f, held * -210f);
            c.Heart.localScale = Vector3.one * (1.05f + 0.20f * Mathf.Sin(held * 23f));
            float now = Time.time;
            if (now >= c.NextArc)
            {
                // It crackles: the lines of light jump to another place.
                c.NextArc = now + (Calm ? 0.12f : 0.055f);
                c.ArcA.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
                c.ArcB.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
                c.ArcA.localScale = Vector3.one * Random.Range(0.85f, 1.30f + 0.4f * tremble);
                c.ArcB.localScale = Vector3.one * Random.Range(0.80f, 1.15f + 0.4f * tremble);
            }
            if (now >= c.NextLight)
            {
                c.NextLight = now + 0.2f;
                Glint(at, c.Family, 2.2f, 3.6f, 0.24f);
                Motes(c.Family, at, Vector3.up, 0.9f, 1.2f, 0.035f, 0.4f, 1);
            }
            // Rings only when it is about to fall apart: then he has to throw it now.
            if (tremble <= 0f || now < c.NextPulse) return;
            c.NextPulse = now + 0.18f;
            Ring(c.Family, at, cam != null ? cam.transform.forward : Vector3.up, 0.24f * c.Size, 0.46f * c.Size, 0.04f, 0.26f, false);
        }

        /// <summary>The bolt stops in his palm: the air folds in round it.</summary>
        internal static void CaughtBegins(WarFamily f, Vector3 palm, Vector3 from)
        {
            if (Root == null) return;
            Vector3 way = from - palm;
            way = way.sqrMagnitude < 1e-4f ? Vector3.forward : way.normalized;
            Ring(f, palm + way * 0.1f, way, 0.75f, 0.20f, 0.07f, 0.20f, false);
            Shards(f, palm, way, 4.5f, 0.75f, 0.075f, 0.4f, Calm ? 4 : 8);
            Glint(palm + way * 0.2f, f, 3f, 5f, 0.2f);
        }

        /// <summary>It leaves his palm in his own colour.</summary>
        internal static void CaughtLeaves(WarFamily mine, Vector3 at, Vector3 way)
        {
            if (Root == null) return;
            // Small: the hand only lets go. What one should look at is the bolt on its way.
            Ring(mine, at + way * 0.1f, way, 0.14f, 0.50f, 0.07f, 0.18f, false);
            Shards(mine, at, way, 11f, 0.35f, 0.10f, 0.35f, Calm ? 5 : 10);
            Glint(at, mine, 1.7f, 3.5f, 0.12f);
        }

        /// <summary>The thrown bolt lands: a burst about four metres wide in his own colour.</summary>
        internal static void ThrownLands(WarFamily mine, Vector3 at, Vector3 way)
        {
            if (Root == null) return;
            Impact(at, -way, mine, 2.4f);
            Ring(mine, at, -way, 0.25f, 2.0f, 0.17f, 0.34f, false);
            Shards(mine, at, Vector3.up * 0.5f - way, 8f, 0.9f, 0.18f, 0.65f, Calm ? 7 : 14);
            Motes(mine, at, -way, 8f, 1f, 0.10f, 0.4f, Calm ? 7 : 14);
        }

        /// <summary>It falls apart in the hand, without harm.</summary>
        internal static void CaughtBursts(WarFamily f, Vector3 at)
        {
            if (Root == null) return;
            Shards(f, at, Vector3.up, 2.2f, 1f, 0.07f, 0.55f, Calm ? 5 : 10);
            Ring(f, at, Vector3.up, 0.15f, 0.65f, 0.06f, 0.24f, false);
        }
    }
}
