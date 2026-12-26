using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Draws every kit part of the city, the wilds and the ground cover: thousands of copies of a few meshes, sorted into
    /// cells, each copy with the level of detail its distance deserves. Copies behind the camera that still throw a shadow
    /// into view are drawn as shadows only. LookSolid makes the parts without an owner solid.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed partial class LookField : MonoBehaviour
    {
        /// <summary>How far each level reaches, in metres from the surface of a copy, and where it stops being drawn.</summary>
        public struct Reach
        {
            public float Near, Mid, Low, Cull, Shadow;
            /// <summary>Copies nearer than this are left to a finer part (the wide grass patches).</summary>
            public float From;
            public Reach(float near, float mid, float low, float cull, float shadow) { From = 0f; Near = near; Mid = mid; Low = low; Cull = cull; Shadow = shadow; }
        }

        internal sealed class Batch
        {
            public Matrix4x4[] M = new Matrix4x4[16];
            public int N;
            public Vector3 Lo, Hi;

            public void Clear() { N = 0; Lo = Vector3.one * 1e9f; Hi = -Lo; }

            public void Add(ref Item item)
            {
                if (N == M.Length) System.Array.Resize(ref M, N * 2);
                M[N++] = item.M;
                float r = item.R;
                Vector3 c = item.C;
                if (c.x - r < Lo.x) Lo.x = c.x - r;
                if (c.y - r < Lo.y) Lo.y = c.y - r;
                if (c.z - r < Lo.z) Lo.z = c.z - r;
                if (c.x + r > Hi.x) Hi.x = c.x + r;
                if (c.y + r > Hi.y) Hi.y = c.y + r;
                if (c.z + r > Hi.z) Hi.z = c.z + r;
            }
        }

        /// <summary>One part in one style.</summary>
        public sealed class Kind
        {
            internal LookPart Part;
            internal Material[][] Materials;
            internal Reach Far;
            /// <summary>What is drawn, and what the next sorting fills (LookField.Sorting swaps them).</summary>
            internal Batch[] Seen, Cast, Shade, SeenNext, CastNext, ShadeNext;
            internal int Levels, Layer;
        }

        internal struct Item
        {
            public Kind K;
            public Matrix4x4 M;
            public Vector3 C;
            public float R;
            /// <summary>Distances are measured against this: a boulder twice the size keeps its detail twice as far.</summary>
            public float S;
        }

        /// <summary>An object some cells belong to. A few hundred of them own eight thousand cells, so the engine is asked once for each owner and not once for each cell.</summary>
        internal sealed class Holder
        {
            internal Transform T;
            internal bool Here, Gone;
        }

        /// <summary>A square of ground with everything that stands on it; an owner switches the whole cell on and off.</summary>
        public sealed class Cell
        {
            internal Item[] Items = new Item[8];
            internal int N;
            internal Vector3 Lo = Vector3.one * 1e9f, Hi = Vector3.one * -1e9f;
            internal float Far;
            internal Holder Of;

            public int Count { get { return N; } }

            /// <summary>Adds one copy of a part.</summary>
            public void Add(Kind kind, Matrix4x4 m)
            {
                if (kind == null) return;
                Item item = new Item { K = kind, M = m };
                Bounds b = kind.Part.Bounds;
                item.C = m.MultiplyPoint3x4(b.center);
                float sx = ((Vector3)m.GetColumn(0)).magnitude, sy = ((Vector3)m.GetColumn(1)).magnitude, sz = ((Vector3)m.GetColumn(2)).magnitude;
                item.R = new Vector3(b.extents.x * sx, b.extents.y * sy, b.extents.z * sz).magnitude;
                item.S = 1f;
                if (kind.Far.Cull < 0f) item.S = Mathf.Clamp(item.R, 0.25f, 260f);
                if (N == Items.Length) System.Array.Resize(ref Items, N * 2);
                Items[N++] = item;
                Vector3 r = Vector3.one * item.R;
                Lo = Vector3.Min(Lo, item.C - r);
                Hi = Vector3.Max(Hi, item.C + r);
                Far = Mathf.Max(Far, Mathf.Abs(kind.Far.Cull) * item.S + item.R);
            }
        }

        private const float CellSize = 32f;
        private const int Most = 454;
        private static LookField _instance;
        private readonly Dictionary<string, Kind> _kinds = new Dictionary<string, Kind>(System.StringComparer.Ordinal);
        private readonly List<Kind> _all = new List<Kind>();
        private readonly Dictionary<long, Cell> _grid = new Dictionary<long, Cell>();
        private readonly Dictionary<Transform, Dictionary<long, Cell>> _owned = new Dictionary<Transform, Dictionary<long, Cell>>();
        private readonly Dictionary<Transform, Holder> _holderOf = new Dictionary<Transform, Holder>();
        private readonly List<Holder> _holders = new List<Holder>();
        private readonly List<Cell> _cells = new List<Cell>();
        private Vector3 _eye, _look;
        private float _fov, _next, _shadow;
        private bool _dirty = true;
        private int _copies;

        /// <summary>What the last frame drew, for the picture tool and the debug page.</summary>
        public static int LastCopies, LastDraws;
        public static long LastTriangles;

        public static void ResetStatics() { _instance = null; LastCopies = LastDraws = 0; LastTriangles = 0; }

        public static LookField Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying) _instance = new GameObject("Look field").AddComponent<LookField>();
                return _instance;
            }
        }

        public int Copies { get { return _copies; } }

        /// <summary>The kind for a part in a style, or null when the part is not installed.</summary>
        public Kind Of(string part, string style)
        {
            string key = part + "/" + style;
            Kind k;
            if (_kinds.TryGetValue(key, out k)) return k;
            LookPart p = LookKit.Get(part);
            if (p != null)
            {
                k = new Kind { Part = p, Levels = p.Levels.Length, Far = ReachOf(part), Layer = part.StartsWith(MountRules.Style, System.StringComparison.Ordinal) ? Layers.Horizon : Layers.World };
                k.Materials = new Material[k.Levels][];
                k.Seen = Batches(k.Levels);
                k.Cast = Batches(k.Levels);
                k.Shade = Batches(k.Levels);
                k.SeenNext = Batches(k.Levels);
                k.CastNext = Batches(k.Levels);
                k.ShadeNext = Batches(k.Levels);
                for (int l = 0; l < k.Levels; l++)
                {
                    k.Materials[l] = new Material[p.Slots[l].Length];
                    for (int s = 0; s < p.Slots[l].Length; s++) k.Materials[l][s] = LookKit.Surface(part, p.Slots[l][s], style);
                }
                _all.Add(k);
            }
            _kinds[key] = k;
            return k;
        }

        /// <summary>Places one copy. With an owner the copy shows only while that object is active, and leaves with it.</summary>
        public static bool Add(string part, string style, Matrix4x4 m, Transform owner = null)
        {
            LookField f = Instance;
            Kind k = f == null || !LookKit.On ? null : f.Of(part, style);
            if (k == null) return false;
            Vector3 c = m.MultiplyPoint3x4(k.Part.Bounds.center);
            long key = ((long)Mathf.FloorToInt(c.x / CellSize) << 32) ^ (uint)Mathf.FloorToInt(c.z / CellSize);
            Dictionary<long, Cell> grid = f._grid;
            if (owner != null && !f._owned.TryGetValue(owner, out grid)) { grid = new Dictionary<long, Cell>(); f._owned.Add(owner, grid); }
            Cell cell;
            if (!grid.TryGetValue(key, out cell))
            {
                cell = new Cell { Of = f.HolderOf(owner) };
                grid.Add(key, cell);
                f._cells.Add(cell);
            }
            cell.Add(k, m);
            if (owner == null) LookSolid.Note(part, m);
            if (LookNightRules.Glows(part)) LookNight.Note(m, style);
            LookFarLights.NotePart(part, m, owner);
            f._copies++;
            f._dirty = true;
            return true;
        }

        private Holder HolderOf(Transform owner)
        {
            if (owner == null) return null;
            Holder h;
            if (_holderOf.TryGetValue(owner, out h)) return h;
            h = new Holder { T = owner, Here = owner.gameObject.activeInHierarchy };
            _holderOf.Add(owner, h);
            _holders.Add(h);
            return h;
        }

        /// <summary>Shows a cell built elsewhere (the ground cover makes its own, a few per frame).</summary>
        public void Show(Cell cell) { _cells.Add(cell); _copies += cell.N; _dirty = true; }

        public void Hide(Cell cell) { if (_cells.Remove(cell)) { _copies -= cell.N; _dirty = true; } }

        /// <summary>A negative cull means the distances scale with the size of the copy.</summary>
        private static Reach ReachOf(string part)
        {
            int cut = part.IndexOf('_');
            switch (cut > 0 ? part.Substring(0, cut) : part)
            {
                case "rock": case "pebbles": return new Reach(5f, 16f, 1000f, -120f, 60f);
                case "outcrop": case "cliff": return new Reach(5f, 16f, 1000f, -130f, 60f);
                // Mountains are measured against 260 m: carved finely to some 360 m, coarsely beyond 1200, and never out of sight.
                case "mount": return new Reach(1.4f, 4.6f, 1000f, -120f, 30f);
                // The viaduct of the Strip: every stone near, its arches to the end of the picture.
                case "via": return new Reach(26f, 110f, 1000f, 1500f, 160f);
                case "manor": return new Reach(30f, 130f, 1000f, 1500f, 220f);
                // The things of the squares: benches vanish where they are a few points high, the great fountain never does.
                case "court": return part == CourtRules.Font ? new Reach(17f, 60f, 1000f, 1000f, 120f) : part == CourtRules.Ring ? new Reach(14f, 45f, 1000f, 420f, 70f) : new Reach(12f, 34f, 1000f, 240f, 45f);
                case "cactus": return new Reach(14f, 44f, 1000f, 800f, 80f);
                case "hoodoo": case "rockarch": case "butte": return new Reach(2.2f, 8f, 1000f, -150f, 30f);
                case "cluster": case "solo": return new Reach(4f, 14f, 1000f, -130f, 40f);
                case "tree": case "island": case "jacaranda": return new Reach(20f, 72f, 210f, 900f, 130f);
                case "pine": case "palm": return new Reach(20f, 55f, 150f, 1000f, 130f);
                case "dead": return new Reach(16f, 50f, 1000f, 420f, 90f);
                case "bush": return new Reach(11f, 38f, 1000f, 170f, 45f);
                case "spire": return new Reach(1.2f, 5f, 1000f, -120f, 9f);
                case "crown": return new Reach(6f, 20f, 1000f, -260f, 26f);
                case "vein": case "veintip": return new Reach(4f, 1000f, 1000f, -260f, 0f);
                case "merlon": return new Reach(9f, 27f, 1000f, 190f, 45f);
                case "ivywall": case "ivyhang": return new Reach(10f, 32f, 1000f, 190f, 30f);
                case "fern": case "weed": case "celandine": case "nettle": case "periwinkle": case "shrub": return new Reach(5f, 14f, 1000f, 46f, 9f);
                case "grass": case "meadow": return new Reach(6f, 17f, 1000f, 44f, 0f);
                case "grassfar": return new Reach(0f, 42f, 1000f, 84f, 0f) { From = 20f };
                // The small things of the empty lands: ruins are seen from far, sprouts from a walk away, flat clay and tracks only near.
                // The open land (LookLand2): big parts hold their far level to 420 m, the two grounds are near things.
                case "land2": return part == "land2_gravel" || part == "land2_splinter" ? new Reach(14f, 40f, 1000f, 130f, 0f) : new Reach(24f, 75f, 1000f, 420f, 90f);
                // The snow land (LookSnow2): big parts hold their far level to 420 m, drifts to 300 m and throw no shadow.
                case "snow2": return part.StartsWith("snow2_drift", System.StringComparison.Ordinal) ? new Reach(18f, 55f, 1000f, 300f, 0f) : new Reach(24f, 75f, 1000f, 420f, 90f);
                case "wild":
                    if (part.StartsWith("wild_clay", System.StringComparison.Ordinal) || part.StartsWith("wild_track", System.StringComparison.Ordinal)) return new Reach(12f, 1000f, 1000f, 80f, 0f);
                    if (part.StartsWith("wild_sprout", System.StringComparison.Ordinal)) return new Reach(9f, 1000f, 1000f, -150f, 14f);
                    return new Reach(14f, 42f, 1000f, 280f, 55f);
                case "tuft": case "reeds": return new Reach(8f, 24f, 1000f, 95f, 16f);
                case "kerb": return new Reach(7f, 20f, 1000f, 80f, 0f);
                case "sign": return new Reach(10f, 1000f, 1000f, -150f, 40f);
                case "cornice": case "plinth": case "quoin": return new Reach(9f, 27f, 1000f, 170f, 40f);
                case "hall": return part == "hall_pier" ? new Reach(9f, 28f, 1000f, 260f, 60f) : new Reach(11f, 34f, 1000f, 320f, 45f);
                case "rail": return new Reach(8f, 24f, 1000f, 130f, 35f);
                case "arch": case "cluster_column": case "gable": case "gallery": case "processional": return new Reach(12f, 38f, 1000f, 520f, 110f);
                default: return new Reach(15f, 48f, 1000f, 1500f, 200f);
            }
        }

        private void OnDestroy() { if (_instance == this) _instance = null; }

        private void Draw()
        {
            LastCopies = LastDraws = 0;
            LastTriangles = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                Kind k = _all[i];
                for (int l = 0; l < k.Levels; l++)
                {
                    Draw(k, l, k.Cast[l], ShadowCastingMode.On);
                    Draw(k, l, k.Seen[l], ShadowCastingMode.Off);
                    Draw(k, l, k.Shade[l], ShadowCastingMode.ShadowsOnly);
                }
            }
        }

        private static void Draw(Kind k, int level, Batch b, ShadowCastingMode shadows)
        {
            if (b.N == 0) return;
            Mesh mesh = k.Part.Levels[level];
            Bounds bounds = new Bounds((b.Lo + b.Hi) * 0.5f, b.Hi - b.Lo);
            for (int s = 0; s < k.Materials[level].Length; s++)
            {
                Material m = k.Materials[level][s];
                if (m == null) continue;
                RenderParams rp = new RenderParams(m)
                {
                    layer = k.Layer,
                    worldBounds = bounds,
                    shadowCastingMode = shadows,
                    receiveShadows = true,
                    lightProbeUsage = LightProbeUsage.Off,
                    motionVectorMode = MotionVectorGenerationMode.Camera
                };
                for (int start = 0; start < b.N; start += Most)
                {
                    int n = Mathf.Min(Most, b.N - start);
                    Graphics.RenderMeshInstanced(rp, mesh, s, b.M, n, start);
                    LastDraws++;
                    LastTriangles += (long)n * mesh.GetIndexCount(s) / 3;
                }
            }
            LastCopies += b.N;
        }
    }
}
