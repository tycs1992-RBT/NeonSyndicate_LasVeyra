using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The lightning of the pet Skein: a few thin jagged arcs that roll anew every 0.05 s, a white hot core in a soft
    /// teal halo, a fork at half length and small sparks where it lands. Everything alive is one mesh with one
    /// material (one draw call) and shares 400 triangles. The shapes come from LookPetArcsRules.
    /// </summary>
    public static class LookPetArcs
    {
        private const int Strike = 0;
        private const int Idle = 1;
        private const int Chase = 2;
        private const int MostRuns = 12;
        private const float SparkSeconds = 0.15f;

        /// <summary>One thing that is drawn right now: a strike, the idle arcs between two wing tips, or the arcs that chase a flying bolt.</summary>
        private sealed class Run
        {
            public int Id;
            public int Kind;
            public Transform From;
            public Transform To;
            public Vector3 A;
            public Vector3 B;
            public float Born;
            public float Seconds;
            public float Scale;
            public GameObject Bolt;
            public float Landed;
        }

        private static List<Run> _runs;
        private static Transform _home;
        private static GameObject _go;
        private static MeshRenderer _renderer;
        private static Mesh _mesh;
        private static Material _mat;
        private static Texture2D _tex;
        private static bool _made;
        private static bool _off;
        private static int _nextId;
        private static int _live;
        private static Vector3[] _main;
        private static Vector3[] _fork;
        private static Vector3[] _spark;
        private static float[] _alpha;
        private static List<Vector3> _verts;
        private static List<Color32> _cols;
        private static List<Vector2> _uvs;
        private static List<int> _tris;

        /// <summary>How many triangles the arcs used in the last frame (never more than 400).</summary>
        public static int LiveTriangles { get { return _live; } }

        /// <summary>Forgets everything, so a new play session starts clean.</summary>
        public static void ResetStatics()
        {
            Kill(_go);
            Kill(_mesh);
            Kill(_mat);
            Kill(_tex);
            _go = null;
            _renderer = null;
            _mesh = null;
            _mat = null;
            _tex = null;
            _runs = null;
            _home = null;
            _made = false;
            _off = false;
            _nextId = 0;
            _live = 0;
            _main = null;
            _fork = null;
            _spark = null;
            _alpha = null;
            _verts = null;
            _cols = null;
            _uvs = null;
            _tris = null;
        }

        private static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        /// <summary>A strike from a living thing to a place. When the thing goes away meanwhile, its last place is kept.</summary>
        public static void Play(Transform from, Vector3 to, float seconds)
        {
            if (from == null) return;
            Run r = Add(Strike, from.position, to, seconds, 1f);
            if (r != null) r.From = from;
        }

        /// <summary>A strike between two places.</summary>
        public static void Play(Vector3 from, Vector3 to, float seconds)
        {
            Add(Strike, from, to, seconds, 1f);
        }

        /// <summary>The idle arcs between two wing tips: two thin arcs without fork or sparks. Scale 0.5 halves the width and the kinks.</summary>
        public static void Between(Transform a, Transform b, float seconds, float scale)
        {
            if (a == null || b == null) return;
            Run r = Add(Idle, a.position, b.position, seconds, Mathf.Clamp(scale, 0.1f, 2f));
            if (r == null) return;
            r.From = a;
            r.To = b;
        }

        /// <summary>Where Skein's lightning starts while he stands in the world. Null when he leaves.</summary>
        public static void Home(Transform mouth)
        {
            _home = mouth;
        }

        /// <summary>
        /// True when Skein is out and this bolt starts within 3 m of him: from now on arcs run from him to the bolt
        /// until the bolt is put away, then sparks stay at its last place for a moment.
        /// </summary>
        internal static bool Fly(Transform bolt)
        {
            if (bolt == null || _home == null || _off) return false;
            if ((bolt.position - _home.position).sqrMagnitude > 9f) return false;
            if (_runs != null)
                for (int i = 0; i < _runs.Count; i++)
                    if (_runs[i].Kind == Chase && _runs[i].To == bolt && _runs[i].Landed < 0f) return true;
            Run r = Add(Chase, _home.position, bolt.position, 8f, 1f);
            if (r == null) return false;
            r.From = _home;
            r.To = bolt;
            r.Bolt = bolt.gameObject;
            return true;
        }

        private static Run Add(int kind, Vector3 a, Vector3 b, float seconds, float scale)
        {
            if (!(seconds > 0f) || !Ensure()) return null;
            if (_runs.Count >= MostRuns) _runs.RemoveAt(0);
            Run r = new Run();
            r.Id = ++_nextId;
            r.Kind = kind;
            r.A = a;
            r.B = b;
            r.Born = Time.time;
            r.Seconds = seconds;
            r.Scale = scale;
            r.Landed = -1f;
            _runs.Add(r);
            return r;
        }

        /// <summary>Makes the hidden runner, the mesh, the picture and the material on first use, and again when the scene took them away.</summary>
        private static bool Ensure()
        {
            if (_off) return false;
            if (_go != null) return true;
            try
            {
                if (_made)
                {
                    Transform home = _home;
                    ResetStatics();
                    _home = home;
                }
                _made = true;
                _runs = new List<Run>(MostRuns);
                _main = new Vector3[LookPetArcsRules.MostPoints];
                _fork = new Vector3[LookPetArcsRules.ForkMost];
                _spark = new Vector3[LookPetArcsRules.SparkPoints];
                _alpha = new float[LookPetArcsRules.MostPoints];
                _verts = new List<Vector3>(512);
                _cols = new List<Color32>(512);
                _uvs = new List<Vector2>(512);
                _tris = new List<int>(LookPetArcsRules.MostTriangles * 3);

                _tex = new Texture2D(4, 64, TextureFormat.RGBA32, true);
                _tex.name = "Pet arcs";
                _tex.wrapMode = TextureWrapMode.Clamp;
                _tex.filterMode = FilterMode.Bilinear;
                Color[] px = new Color[4 * 64];
                for (int y = 0; y < 64; y++)
                {
                    Color c = LookPetArcsRules.Profile(Mathf.Abs((y + 0.5f) / 64f * 2f - 1f));
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
                }
                _tex.SetPixels(px);
                _tex.Apply(true, true);

                _mat = BattleFx.LightMat("Pet arcs", new Color(1.6f, 1.6f, 1.6f, 1f), _tex);
                if (_mat == null)
                {
                    Log.Warn("Pet arcs: no light material, Skein's lightning keeps the plain trail.");
                    _off = true;
                    return false;
                }
                // Laid over the picture, not added to it: added light turns plain white against the day sky.
                if (_mat.HasProperty("_SrcBlend")) _mat.SetFloat("_SrcBlend", 5f);
                if (_mat.HasProperty("_DstBlend")) _mat.SetFloat("_DstBlend", 10f);
                if (_mat.HasProperty("_EyeShare")) _mat.SetFloat("_EyeShare", 0.8f);

                _mesh = new Mesh();
                _mesh.name = "Pet arcs";
                _mesh.MarkDynamic();
                _go = new GameObject("Pet arcs");
                _go.transform.position = Vector3.zero;
                MeshFilter mf = _go.AddComponent<MeshFilter>();
                mf.sharedMesh = _mesh;
                _renderer = _go.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = _mat;
                _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
                _renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                _renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                _renderer.enabled = false;
                _go.AddComponent<LookPetArcsRunner>();
                return true;
            }
            catch (System.Exception e)
            {
                _off = true;
                Log.Exception("Pet arcs setup", e);
                return false;
            }
        }

        /// <summary>Once a frame, after everything moved: builds the one mesh while something is alive. One failure switches the arcs off.</summary>
        internal static void Step()
        {
            if (_off || _go == null || _runs == null) return;
            try
            {
                Draw();
            }
            catch (System.Exception e)
            {
                _off = true;
                _live = 0;
                if (_runs != null) _runs.Clear();
                if (_renderer != null) _renderer.enabled = false;
                Log.Exception("Pet arcs", e);
            }
        }

        private static void Draw()
        {
            if (_runs.Count == 0)
            {
                _live = 0;
                if (_renderer.enabled) _renderer.enabled = false;
                return;
            }
            Camera cam = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam : Camera.main;
            float now = Time.time;
            int frame = LookPetArcsRules.Frame(now);
            bool calm = BattleFx.Calm;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            _verts.Clear();
            _cols.Clear();
            _uvs.Clear();
            _tris.Clear();
            for (int i = 0; i < _runs.Count; i++)
            {
                Run r = _runs[i];
                if (r.From != null) r.A = r.From.position;
                if (r.To != null) r.B = r.To.position;
                float age = now - r.Born;
                int seed = unchecked(r.Id * 7919 + frame);
                bool done = age < 0f;
                if (!done && r.Kind == Chase)
                {
                    if (r.Landed < 0f && (r.Bolt == null || !r.Bolt.activeInHierarchy || age > r.Seconds)) r.Landed = now;
                    if (r.Landed < 0f) Arcs(r, seed, calm ? 2 : 5, true, 1f, 1f, eye);
                    else
                    {
                        float since = now - r.Landed;
                        if (since < 0f || since > SparkSeconds) done = true;
                        else if (!calm) Sparks(r, seed, 1f - since / SparkSeconds, eye);
                    }
                }
                else if (!done && r.Kind == Idle)
                {
                    if (r.From == null || r.To == null || age >= r.Seconds) done = true;
                    else Arcs(r, seed, 2, false, 1f, LookPetArcsRules.Fade(age, r.Seconds), eye);
                }
                else if (!done)
                {
                    if (age >= r.Seconds) done = true;
                    else
                    {
                        float grow = Mathf.Min(0.08f, r.Seconds * 0.3f);
                        float reach = grow > 0.0001f ? Mathf.Clamp01(age / grow) : 1f;
                        float life = LookPetArcsRules.Fade(age, r.Seconds);
                        Arcs(r, seed, calm ? 2 : 5, true, reach, life, eye);
                        if (reach >= 1f && !calm) Sparks(r, seed, life, eye);
                    }
                }
                if (done)
                {
                    _runs.RemoveAt(i);
                    i--;
                }
            }
            _live = _tris.Count / 3;
            if (_live == 0 || cam == null)
            {
                if (_renderer.enabled) _renderer.enabled = false;
                return;
            }
            _mesh.Clear();
            _mesh.SetVertices(_verts);
            _mesh.SetColors(_cols);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetTriangles(_tris, 0, false);
            _mesh.bounds = new Bounds(eye, Vector3.one * 4000f);
            if (!_renderer.enabled) _renderer.enabled = true;
        }

        private static int Free { get { return LookPetArcsRules.MostTriangles - _tris.Count / 3; } }

        /// <summary>The arcs of one run, as many as the shared triangles still pay for (the oldest run is served first).</summary>
        private static void Arcs(Run r, int seed, int most, bool forks, float reach, float life, Vector3 eye)
        {
            float len = (r.B - r.A).magnitude;
            int arcs = Mathf.Min(most, LookPetArcsRules.Arcs(len, Free));
            float width = LookPetArcsRules.Halo * r.Scale;
            for (int arc = 0; arc < arcs; arc++)
            {
                int n = LookPetArcsRules.Roll(r.A, r.B, seed, arc, _main, r.Scale);
                if (n < 2) return;
                // The first arc is the strong one; the others are a little thinner and weaker, so it is no even braid.
                float strong = arc == 0 ? 1f : 0.8f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)(n - 1);
                    float ends = 0.5f + 0.5f * Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.1f);
                    _alpha[i] = life * strong * ends * Mathf.Clamp01((reach * 1.12f - t) / 0.12f);
                }
                Ribbon(_main, n, width * (arc == 0 ? 1f : 0.85f), eye);
                if (!forks || arc >= LookPetArcsRules.ForkArcs) continue;
                int fn = LookPetArcsRules.Fork(_main, n, seed + arc * 131, _fork);
                if (fn < 2) continue;
                float root = life * strong * Mathf.Clamp01((reach * 1.12f - 0.5f) / 0.12f);
                for (int k = 0; k < fn; k++) _alpha[k] = root * (1f - k / (float)(fn - 1));
                Ribbon(_fork, fn, width * 0.6f, eye);
            }
        }

        /// <summary>Six to eight tiny arcs round the landing point, new with every roll.</summary>
        private static void Sparks(Run r, int seed, float life, Vector3 eye)
        {
            int count = 6 + (int)(LookPetArcsRules.Rand(seed, 0, 0, 41) * 3f);
            int pays = Free / ((LookPetArcsRules.SparkPoints - 1) * 2);
            if (count > pays) count = pays;
            for (int k = 0; k < count; k++)
            {
                int n = LookPetArcsRules.Spark(r.B, r.A - r.B, seed, k, _spark);
                if (n < 2) return;
                _alpha[0] = life;
                _alpha[1] = life * 0.8f;
                _alpha[2] = 0f;
                Ribbon(_spark, n, LookPetArcsRules.Halo * r.Scale * 0.5f, eye);
            }
        }

        /// <summary>One ribbon of quads turned to the camera. The core and the halo come from the picture across it; the corner colour carries the fade.</summary>
        private static void Ribbon(Vector3[] p, int n, float width, Vector3 eye)
        {
            if ((n - 1) * 2 > Free) return;
            int first = _verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 piece = (i < n - 1 ? p[i + 1] - p[i] : p[i] - p[i - 1]).normalized;
                Vector3 along = (p[i < n - 1 ? i + 1 : i] - p[i > 0 ? i - 1 : i]).normalized;
                Vector3 side = Vector3.Cross(along, eye - p[i]);
                float m = side.magnitude;
                if (m < 0.00001f)
                {
                    side = Vector3.Cross(along, Vector3.up);
                    m = side.magnitude;
                    if (m < 0.00001f) { side = Vector3.right; m = 1f; }
                }
                // At a sharp kink the ribbon would pinch: it is widened there, but never by more than two thirds.
                float corner = Mathf.Max(0.6f, Mathf.Abs(Vector3.Dot(along, piece)));
                side *= width * 0.5f / (m * corner);
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(_alpha[i]) * 255f);
                Color32 c = new Color32(255, 255, 255, a);
                _verts.Add(p[i] - side);
                _verts.Add(p[i] + side);
                _cols.Add(c);
                _cols.Add(c);
                _uvs.Add(new Vector2(0.5f, 0f));
                _uvs.Add(new Vector2(0.5f, 1f));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int q = first + i * 2;
                _tris.Add(q);
                _tris.Add(q + 1);
                _tris.Add(q + 2);
                _tris.Add(q + 1);
                _tris.Add(q + 3);
                _tris.Add(q + 2);
            }
        }
    }

    /// <summary>The hidden runner of the pet arcs: it only asks for the mesh once a frame, after everything moved.</summary>
    public sealed class LookPetArcsRunner : MonoBehaviour
    {
        private void LateUpdate()
        {
            LookPetArcs.Step();
        }
    }
}
