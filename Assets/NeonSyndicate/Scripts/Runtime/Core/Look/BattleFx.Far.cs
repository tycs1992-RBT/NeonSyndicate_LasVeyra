using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The body of a far move: a solid crystal thing of its family that one sees from behind the hero, shards that trail
    /// it, and a crown of crystal where it lands. It only draws: damage, reach, timing and collision stay with the move.
    /// All objects are kept and used again; the numbers live in FarBodyRules.
    /// </summary>
    public static partial class BattleFx
    {
        private const int FarSlots = 12, BiteSlots = 6;
        private const float FarStale = 0.25f;
        private static FarBody[] _far;
        private static FarBite[] _bites;
        private static readonly Material[] _farMat = new Material[8];
        private static bool _farWarned;
        private static int _farNext, _biteNext;

        private static void ResetFar()
        {
            _far = null;
            _bites = null;
            for (int i = 0; i < _farMat.Length; i++) _farMat[i] = null;
            _farWarned = false;
            _farNext = 0;
            _biteNext = 0;
        }

        private sealed class FarBody
        {
            public Transform Root;
            public readonly Transform[] Twin = new Transform[2];
            public readonly MeshFilter[] Mesh = new MeshFilter[4];
            public readonly MeshRenderer[] View = new MeshRenderer[4];
            public object Key;
            public bool On, Shot;
            public int Form = -1;
            public Vector3 From, To, At, Way, Start;
            public float Age, Seconds, Trail, Stamp, Turn;
        }

        private sealed class FarBite
        {
            public Transform Root;
            public readonly MeshFilter[] Mesh = new MeshFilter[2];
            public readonly MeshRenderer[] View = new MeshRenderer[2];
            public bool On;
            public float Age;
        }

        /// <summary>The crystal of a far body in the exact colours of FarBodyRules; the stone of the gauntlets where that shader is missing.</summary>
        private static Material FarMat(WarFamily f, bool edge)
        {
            int i = ((int)f & 3) * 2 + (edge ? 1 : 0);
            if (_farMat[i] != null) return _farMat[i];
            Color body = FarBodyRules.Tone(f, edge), glow = FarBodyRules.Glow(f, edge);
            Material m = null;
            try { m = LookMats.Crystal("Far " + f + (edge ? " edge" : " body"), body, new Color(body.r * 0.3f, body.g * 0.3f, body.b * 0.3f), glow, 0f); }
            catch (System.Exception) { m = null; }
            if (m != null)
            {
                bool bright = FarBodyRules.Bright(f, edge);
                m.SetFloat("_Scale", 0.075f);
                m.SetColor("_HeartColor", new Color(glow.r * (bright ? 1.4f : 3f), glow.g * (bright ? 1.4f : 3f), glow.b * (bright ? 1.4f : 3f), 1f));
                m.SetColor("_HotColor", new Color(glow.r * (bright ? 1.8f : 4f), glow.g * (bright ? 1.8f : 4f), glow.b * (bright ? 1.8f : 4f), 1f));
                m.SetVector("_Heart", new Vector4(0.30f, 0.30f, 0.60f, bright ? 1f : 0.6f));
            }
            else
            {
                m = FarBodyRules.Bright(f, edge) && f != WarFamily.Glass ? (Lit(f) ?? Stone(f)) : (Stone(f) ?? Lit(f));
                if (!_farWarned)
                {
                    _farWarned = true;
                    Log.Warn("The crystal shader is missing: the bodies of the far moves keep the stone of the gauntlets.");
                }
            }
            _farMat[i] = m;
            return m;
        }

        private static Mesh FarBuild(float[] d, bool edge, int seed)
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            for (int i = 0; i + FarBodyRules.Stride <= d.Length; i += FarBodyRules.Stride)
            {
                if ((d[i] > 0.5f) != edge) continue;
                Spire(p, n, c, t, new Vector3(d[i + 1], d[i + 2], d[i + 3]), new Vector3(d[i + 4], d[i + 5], d[i + 6]), d[i + 7], d[i + 8], d[i + 9], Mathf.Max(3, (int)d[i + 10]), seed + i);
            }
            Mesh mesh = Bake(p, n, t);
            mesh.SetColors(c);
            return mesh;
        }

        private static Mesh FarMesh(int form, bool edge)
        {
            return Kept("far body " + form + (edge ? " edge" : " core"), () => FarBuild(FarBodyRules.Parts(form), edge, 3 + form * 17));
        }

        private static Mesh FarCrown(WarFamily f, bool edge)
        {
            return Kept("far crown " + f + (edge ? " edge" : " core"), () => FarBuild(FarBodyRules.Crown(f), edge, 5 + (int)f * 29));
        }

        private static FarBody FarFind(object key)
        {
            if (key == null || _far == null) return null;
            for (int i = 0; i < _far.Length; i++) if (_far[i] != null && _far[i].On && ReferenceEquals(_far[i].Key, key)) return _far[i];
            return null;
        }

        private static FarBody FarTake(int form, object key)
        {
            Transform root = Root;
            if (root == null) return null;
            if (_far == null) _far = new FarBody[FarSlots];
            FarBody b = null;
            for (int i = 0; i < _far.Length && b == null; i++)
            {
                if (_far[i] == null) _far[i] = new FarBody();
                if (!_far[i].On) b = _far[i];
            }
            if (b == null)
            {
                // All are in the air: the oldest gives way, nothing new is made.
                b = _far[_farNext];
                _farNext = (_farNext + 1) % _far.Length;
            }
            if (b.Root == null)
            {
                GameObject go = new GameObject("Far body");
                go.transform.SetParent(root, false);
                b.Root = go.transform;
                b.Form = -1;
                for (int k = 0; k < 2; k++)
                {
                    GameObject twin = new GameObject("Far twin");
                    twin.transform.SetParent(b.Root, false);
                    b.Twin[k] = twin.transform;
                    for (int e = 0; e < 2; e++)
                    {
                        b.View[k * 2 + e] = Part(e == 0 ? "Far core" : "Far edge", b.Twin[k], null, null);
                        b.Mesh[k * 2 + e] = b.View[k * 2 + e].GetComponent<MeshFilter>();
                    }
                }
            }
            if (b.Form != form)
            {
                WarFamily f = FarBodyRules.Family(form);
                int twins = FarBodyRules.Twins(form);
                for (int k = 0; k < 2; k++)
                {
                    b.Twin[k].gameObject.SetActive(k < twins);
                    b.Twin[k].localPosition = twins > 1 ? new Vector3(k == 0 ? -FarBodyRules.TwinOff : FarBodyRules.TwinOff, 0f, 0f) : Vector3.zero;
                    for (int e = 0; e < 2; e++)
                    {
                        Mesh mesh = FarMesh(form, e == 1);
                        Material mat = FarMat(f, e == 1);
                        b.Mesh[k * 2 + e].sharedMesh = mesh;
                        b.View[k * 2 + e].sharedMaterial = mat;
                        b.View[k * 2 + e].enabled = mesh != null && mat != null && mesh.vertexCount > 0;
                    }
                }
                b.Form = form;
            }
            b.Key = key;
            b.On = true;
            b.Age = 0f;
            b.Trail = 0f;
            b.Turn = MathUtil.Hash01(form, _farNext + 7) * 360f;
            b.Stamp = Time.time;
            b.Root.gameObject.SetActive(true);
            return b;
        }

        private static void FarOff(FarBody b)
        {
            b.On = false;
            b.Key = null;
            if (b.Root != null) b.Root.gameObject.SetActive(false);
        }

        /// <summary>
        /// A far move that is too fast to see (the cannon, the whip): its body flies from the hand to the end by itself in
        /// at least FarBodyRules.MinSeconds and bites there. Pass 0 seconds for that floor.
        /// </summary>
        public static void FarShot(int form, Vector3 from, Vector3 to, float seconds)
        {
            form = Mathf.Clamp(form, 0, FarBodyRules.Forms - 1);
            if ((to - from).sqrMagnitude < 0.01f) return;
            FarBody b = FarTake(form, null);
            if (b == null) return;
            b.Shot = true;
            b.From = from;
            b.To = to;
            b.Start = from;
            b.At = from;
            b.Way = to - from;
            b.Seconds = FarBodyRules.ShotSeconds(seconds);
            FarPlace(b, 0f);
        }

        /// <summary>
        /// A thing in flight that the move itself steers (arrow, spear, fans, disc): call this every frame with where it is.
        /// The key is any object that stays the same for this one flight. When the calls stop the body bites where it was.
        /// </summary>
        public static void FarFollow(object key, int form, Vector3 at, Vector3 way)
        {
            if (key == null) return;
            form = Mathf.Clamp(form, 0, FarBodyRules.Forms - 1);
            FarBody b = FarFind(key);
            if (b == null || b.Form != form)
            {
                if (b != null) FarOff(b);
                b = FarTake(form, key);
                if (b == null) return;
                b.Shot = false;
                b.Start = at;
                b.From = at;
                b.To = at;
                b.Way = way.sqrMagnitude > 1e-6f ? way : Vector3.forward;
            }
            else
            {
                Vector3 step = at - b.At;
                if (step.sqrMagnitude > 0.0004f) b.Way = step;
            }
            b.At = at;
            b.Stamp = Time.time;
            FarPlace(b, 0f);
        }

        /// <summary>The followed thing has landed: its body bites here and goes back to the pool.</summary>
        public static void FarLand(object key)
        {
            FarBody b = FarFind(key);
            if (b == null) return;
            FarBiteAt(b.Form, b.At, -b.Way);
            FarOff(b);
        }

        private static void FarPlace(FarBody b, float dt)
        {
            Vector3 way = b.Way.sqrMagnitude > 1e-6f ? b.Way.normalized : Vector3.forward;
            float grow = FarBodyRules.Grow((b.At - b.Start).magnitude);
            Quaternion face = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up);
            if (FarBodyRules.Stretches(b.Form))
            {
                // The lash grows out of the fist to its end and stays as wide as an arm.
                float reach = (b.To - b.From).magnitude, share = Mathf.Clamp01(b.Age / Mathf.Max(0.01f, b.Seconds * 0.6f));
                b.Root.SetPositionAndRotation(b.From, face);
                b.Root.localScale = new Vector3(FarBodyRules.LashWide, FarBodyRules.LashWide, Mathf.Max(0.02f, reach / FarBodyRules.Length(b.Form) * share));
            }
            else
            {
                b.Root.SetPositionAndRotation(b.At, face);
                b.Root.localScale = Vector3.one * grow;
            }
            int axis = FarBodyRules.SpinAxis(b.Form);
            b.Turn = Mathf.Repeat(b.Turn + dt * FarBodyRules.SpinSpeed(b.Form) * (Calm ? 0.35f : 1f), 360f);
            float tilt = FarBodyRules.Tilt(b.Form);
            for (int k = 0; k < 2; k++)
            {
                if (b.Twin[k] == null) continue;
                float turn = k == 0 ? b.Turn : -b.Turn;
                b.Twin[k].localRotation = axis == 2 ? Quaternion.Euler(tilt, 0f, k == 0 ? 14f : -14f) * Quaternion.Euler(0f, turn, 0f) : axis == 1 ? Quaternion.Euler(0f, 0f, turn) : Quaternion.identity;
            }
        }

        private static void FarBiteAt(int form, Vector3 at, Vector3 normal)
        {
            Transform root = Root;
            if (root == null) return;
            WarFamily f = FarBodyRules.Family(form);
            if (normal.sqrMagnitude < 1e-6f) normal = Vector3.up;
            normal.Normalize();
            if (_bites == null) _bites = new FarBite[BiteSlots];
            FarBite b = _bites[_biteNext];
            if (b == null) { b = new FarBite(); _bites[_biteNext] = b; }
            _biteNext = (_biteNext + 1) % _bites.Length;
            if (b.Root == null)
            {
                GameObject go = new GameObject("Far bite");
                go.transform.SetParent(root, false);
                b.Root = go.transform;
                for (int e = 0; e < 2; e++)
                {
                    b.View[e] = Part(e == 0 ? "Far bite core" : "Far bite edge", b.Root, null, null);
                    b.Mesh[e] = b.View[e].GetComponent<MeshFilter>();
                }
            }
            for (int e = 0; e < 2; e++)
            {
                Mesh mesh = FarCrown(f, e == 1);
                Material mat = FarMat(f, e == 1);
                b.Mesh[e].sharedMesh = mesh;
                b.View[e].sharedMaterial = mat;
                b.View[e].enabled = mesh != null && mat != null && mesh.vertexCount > 0;
            }
            b.Root.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, MathUtil.Hash01(form, _biteNext) * 360f, 0f));
            b.Root.localScale = Vector3.zero;
            b.Root.gameObject.SetActive(true);
            b.On = true;
            b.Age = 0f;
            // Violet shards for Void where there was brown dust, a handful for the others.
            Shards(f, at, normal, 5f, 0.9f, 0.22f, 0.45f, Calm ? 4 : f == WarFamily.Void ? 12 : 8);
        }

        private static void StepFar(float dt)
        {
            if (_far != null)
            {
                float gap = FarBodyRules.TrailLife / (Calm ? FarBodyRules.TrailShardsCalm : FarBodyRules.TrailShards);
                for (int i = 0; i < _far.Length; i++)
                {
                    FarBody b = _far[i];
                    if (b == null || !b.On) continue;
                    if (b.Root == null) { b.On = false; continue; }
                    b.Age += dt;
                    if (b.Shot)
                    {
                        float s = b.Age / Mathf.Max(0.01f, b.Seconds);
                        b.At = FarBodyRules.Stretches(b.Form) ? b.To : Vector3.Lerp(b.From, b.To, Mathf.Clamp01(s));
                        if (s >= 1f)
                        {
                            FarBiteAt(b.Form, b.To, b.From - b.To);
                            FarOff(b);
                            continue;
                        }
                    }
                    else if (Time.time - b.Stamp > FarStale)
                    {
                        FarBiteAt(b.Form, b.At, -b.Way);
                        FarOff(b);
                        continue;
                    }
                    FarPlace(b, dt);
                    b.Trail += dt;
                    int most = 3;
                    while (b.Trail >= gap && most-- > 0)
                    {
                        b.Trail -= gap;
                        Vector3 way = b.Way.sqrMagnitude > 1e-6f ? b.Way.normalized : Vector3.forward;
                        float grow = FarBodyRules.Grow((b.At - b.Start).magnitude);
                        Vector3 at = FarBodyRules.Stretches(b.Form) ? Vector3.Lerp(b.From, b.To, MathUtil.Hash01(i, (int)(b.Age * 997f))) : b.At - way * (0.35f * grow);
                        Shards(FarBodyRules.Family(b.Form), at, -way, 1.5f, 0.7f, FarBodyRules.TrailShard * grow, FarBodyRules.TrailLife, 1);
                    }
                    if (b.Trail > gap) b.Trail = 0f;
                }
            }
            if (_bites == null) return;
            for (int i = 0; i < _bites.Length; i++)
            {
                FarBite b = _bites[i];
                if (b == null || !b.On) continue;
                if (b.Root == null) { b.On = false; continue; }
                b.Age += dt;
                if (b.Age >= FarBodyRules.BiteSeconds)
                {
                    b.On = false;
                    b.Root.gameObject.SetActive(false);
                    continue;
                }
                b.Root.localScale = Vector3.one * FarBodyRules.BiteSize(b.Age, Calm);
            }
        }

        /// <summary>For a look in play: all twelve bodies fly abreast from in front of the camera, slowly, and bite at 16 m.</summary>
        public static void FarShowAll()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 ahead = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, ahead);
            Vector3 feet = cam.transform.position + ahead * FarBodyRules.CamBack - Vector3.up * (FarBodyRules.CamUp - FarBodyRules.FlightHigh);
            for (int form = 0; form < FarBodyRules.Forms; form++)
            {
                Vector3 side = right * ((form - 5.5f) * 2.4f);
                FarShot(form, feet + ahead * 3f + side, feet + ahead * 16f + side, 2.2f);
            }
        }
    }
}
