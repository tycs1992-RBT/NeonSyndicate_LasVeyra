using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The named gauntlets, part two: the one runner that looks after every dressed arm once a frame, and the two shared
    /// meshes (light laid over the picture, and dark) that carry the living crystal of every named one and the light of
    /// every rule. Two draw calls for all of it, fixed tables, nothing allocated while it runs.
    /// </summary>
    public static partial class LookArmNamed
    {
        private struct Fx
        {
            public bool Live;
            public int Named, Seed;
            public Vector3 At, Way;
            public float Size, Seconds, Born;
        }

        private const int LightQuads = 2600, DarkQuads = 1300;
        private static readonly int EyeId = Shader.PropertyToID("_LookEye");
        private static readonly Fx[] Pool = new Fx[16];
        private static readonly Vector3[] Scratch = new Vector3[16];
        private static GameObject _root;
        private static Mesh _lightMesh, _darkMesh;
        private static NamedPen _pen;
        private static int[] _lightIdx, _darkIdx;
        private static int _fxSeed, _lastLight, _lastDark;

        private static void ResetDraw()
        {
            for (int i = 0; i < Pool.Length; i++) Pool[i] = new Fx();
            _root = null; _lightMesh = null; _darkMesh = null; _pen = null; _lightIdx = null; _darkIdx = null;
            _fxSeed = 0; _lastLight = 0; _lastDark = 0;
        }

        /// <summary>
        /// Shows the light of the rule of a named gauntlet: at is where it starts (the hand for a flash, the floor for the
        /// wall of ice and the lava pool, the middle of the well), way its direction, size its reach in metres. A flash
        /// lasts at most 0.35 s whatever seconds says; the well, the wall, the pool and the mirror fans stand for seconds.
        /// </summary>
        public static void Rule(int named, Vector3 at, Vector3 way, float size, float seconds)
        {
            float life = LookArmNamedRules.RuleSeconds(named, seconds);
            if (life <= 0f) return;
            int slot = 0;
            float oldest = float.MaxValue;
            for (int i = 0; i < Pool.Length; i++)
            {
                if (!Pool[i].Live) { slot = i; break; }
                if (Pool[i].Born < oldest) { oldest = Pool[i].Born; slot = i; }
            }
            _fxSeed++;
            Pool[slot] = new Fx { Live = true, Named = named, Seed = _fxSeed * 7919, At = at, Way = way, Size = size, Seconds = life, Born = Time.time };
            Runner();
        }

        /// <summary>Makes the runner and the two meshes when they are not there (again after a new scene).</summary>
        private static void Runner()
        {
            if (_root != null) return;
            _root = new GameObject("Look named");
            _root.AddComponent<LookArmNamedRunner>();
            _pen = new NamedPen(LightQuads, DarkQuads);
            _lightIdx = Indices(LightQuads);
            _darkIdx = Indices(DarkQuads);
            Material light = BattleFx.LightMat("Named light", Color.white, null), dark = Mats.SpriteMat("Named dark", Color.white, null);
            if (light.HasProperty("_DstBlend")) light.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (light.HasProperty("_Cull")) light.SetFloat("_Cull", 0f);
            if (dark.HasProperty("_Cull")) dark.SetFloat("_Cull", 0f);
            _darkMesh = Sheet("Named dark", dark, 0);
            _lightMesh = Sheet("Named light", light, 1);
            _lastLight = 0; _lastDark = 0;
        }

        private static Mesh Sheet(string name, Material mat, int order)
        {
            Mesh m = new Mesh { name = name };
            m.MarkDynamic();
            GameObject go = Shapes.MeshObject(name, m, new[] { mat }, _root.transform, false);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sortingOrder = order;
            r.receiveShadows = false;
            return m;
        }

        private static int[] Indices(int quads)
        {
            int[] t = new int[quads * 6];
            for (int q = 0; q < quads; q++)
            {
                t[q * 6] = q * 4; t[q * 6 + 1] = q * 4 + 1; t[q * 6 + 2] = q * 4 + 2;
                t[q * 6 + 3] = q * 4; t[q * 6 + 4] = q * 4 + 2; t[q * 6 + 5] = q * 4 + 3;
            }
            return t;
        }

        /// <summary>One frame: every dressed arm, every show piece, every rule that is still alight.</summary>
        internal static void Step()
        {
            if (_pen == null || _lightMesh == null || _darkMesh == null) return;
            Camera cam = Camera.main;
            Transform ct = cam != null ? cam.transform : null;
            Vector3 eye = ct != null ? ct.position : Vector3.zero;
            _pen.Begin(eye, ct != null ? ct.right : Vector3.right, ct != null ? ct.up : Vector3.up);
            // At night the eye opens up to 3.5 times: painted light goes down with it (share 0.7) so it never burns out.
            _pen.Gain = 2f * Mathf.Pow(Mathf.Max(1f, Shader.GetGlobalFloat(EyeId)), -0.7f);
            for (int i = Wearers.Count - 1; i >= 0; i--)
            {
                Wearer w = Wearers[i];
                if (w.IsShow)
                {
                    if (w.Show == null) { Wearers.RemoveAt(i); continue; }
                    if (w.R.Sign < 0) { Hide(w.R, null); w.R.Sign = 0; }
                    Pose(w.R, 1f, 1f, 0f);
                    continue;
                }
                if (w.Arms == null)
                {
                    Strip(w.R);
                    Strip(w.L);
                    Wearers.RemoveAt(i);
                    continue;
                }
                Side(w, w.R);
                Side(w, w.L);
            }
            float now = Time.time;
            for (int i = 0; i < Pool.Length; i++)
            {
                if (!Pool[i].Live) continue;
                float age = now - Pool[i].Born;
                if (age < 0f || age > Pool[i].Seconds) { Pool[i].Live = false; continue; }
                LookArmNamedFx.Rule(_pen, Pool[i].Named, Pool[i].At, Pool[i].Way, Pool[i].Size, age, Pool[i].Seconds, Pool[i].Seed);
            }
            Upload(_lightMesh, _pen.Lv, _pen.Lc, _pen.Ln, _lightIdx, eye, ref _lastLight);
            Upload(_darkMesh, _pen.Dv, _pen.Dc, _pen.Dn, _darkIdx, eye, ref _lastDark);
        }

        private static void Upload(Mesh m, Vector3[] v, Color[] c, int n, int[] idx, Vector3 eye, ref int last)
        {
            if (n == 0 && last == 0) return;
            last = n;
            m.Clear(true);
            if (n == 0) return;
            m.SetVertices(v, 0, n);
            m.SetColors(c, 0, n);
            m.SetTriangles(idx, 0, n / 4 * 6, 0, false);
            m.bounds = new Bounds(eye, new Vector3(4000f, 4000f, 4000f));
        }

        /// <summary>Draws the living crystal of a head that is out.</summary>
        private static void Alive(Transform head, int named, float scale)
        {
            Vector3[] pts = LookArmNamedRules.LivePoints(named);
            int n = Mathf.Min(pts.Length, Scratch.Length);
            for (int i = 0; i < n; i++) Scratch[i] = head.TransformPoint(pts[i]);
            LookArmNamedFx.Live(_pen, named, Scratch, n, Time.time, scale);
        }
    }

    /// <summary>The one object that moves the named gauntlets along, once a frame, after the arms themselves were posed.</summary>
    [DefaultExecutionOrder(2110)]
    public sealed class LookArmNamedRunner : MonoBehaviour
    {
        private void LateUpdate() { LookArmNamed.Step(); }
    }
}
