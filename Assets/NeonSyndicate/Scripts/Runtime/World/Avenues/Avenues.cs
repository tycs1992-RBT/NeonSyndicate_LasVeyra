using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Dresses the ground beside the streets with small scenes and rows. The plan and all shapes are made on worker threads
    /// once the city stands; the main thread only checks the ground, hands the kit parts to the batched renderer and switches
    /// on one square after another. Afterwards nothing runs but a slow look at which squares and lamps are near.
    /// </summary>
    public sealed partial class Avenues : MonoBehaviour
    {
        /// <summary>The running system, or null.</summary>
        public static Avenues Instance;

        /// <summary>Starts clean (called by GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Instance = null;
            AvenueLook.ResetStatics();
        }

        /// <summary>The size of a square, how far its own pieces are drawn, and how far they throw shadows.</summary>
        private const float Square = 80f, Reach = 190f, ShadowReach = 75f;
        /// <summary>The most main thread time in one frame while the scenes are set up (seconds).</summary>
        private const float Slice = 0.002f;

        private enum Step { Waiting, Planning, Checking, Raising, Done }
        private enum State { Fresh, Filling, Baking, Ready }

        private sealed class Built { public MeshBuilder Shapes; public AvenueSolids Solids; }

        private sealed class Chunk
        {
            public Vector3 Middle;
            public readonly List<AvenueScene> Scenes = new List<AvenueScene>();
            public State State;
            public Task<Built> Fill;
            public Task Bake;
            public Mesh Solid;
            public GameObject Root;
            public MeshRenderer Show;
            public bool Shadow;
        }

        private CityLayout _layout;
        private Step _step;
        private Task<AvenuePlan> _task;
        private AvenuePlan _plan;
        private readonly List<Chunk> _chunks = new List<Chunk>();
        private readonly Dictionary<string, AvenueSolids.Coarse> _coarse = new Dictionary<string, AvenueSolids.Coarse>(System.StringComparer.Ordinal);
        private readonly List<int> _keep = new List<int>();
        private readonly List<string> _parts = new List<string>();
        private readonly AvenueBirds _birds = new AvenueBirds();
        private int _next, _dropped, _lost, _copies, _solidFaces, _faces;
        private float _began, _planned, _ready, _main, _worst, _look;

        /// <summary>The finished plan, or null while it is being made.</summary>
        public AvenuePlan Plan { get { return _plan; } }

        /// <summary>Starts the system (called once by the boot; it waits for the finished city by itself).</summary>
        public void Init(CityLayout layout)
        {
            Instance = this;
            _layout = layout;
            _began = Time.realtimeSinceStartup;
        }

        private void Update()
        {
            if (_layout == null || !LookMats.On || !LookKit.On) return;
            float t0 = Time.realtimeSinceStartup;
            switch (_step)
            {
                case Step.Waiting: Begin(); break;
                case Step.Planning: Take(); break;
                case Step.Checking: Check(t0); break;
                case Step.Raising: Raise(t0); break;
            }
            if (_step >= Step.Checking) Near();
            if (_step == Step.Done) { Life(); _birds.Tick(_plan, transform); return; }
            float used = Time.realtimeSinceStartup - t0;
            _main += used;
            _worst = Mathf.Max(_worst, used);
        }

        /// <summary>Waits until everything stands, then plans on a worker thread.</summary>
        private void Begin()
        {
            if (Game.State == GameState.Loading || Game.Player == null || Game.Hud == null) return;
            CityLayout layout = _layout;
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            List<WildsLayout.Reserved> places = Places();
            _task = Task.Run(() => AvenueRules.Plan(layout, wilds, places));
            _step = Step.Planning;
        }

        /// <summary>Every prompt, quest place, fort and light that exists now keeps its ground, wherever it comes from.</summary>
        private static List<WildsLayout.Reserved> Places()
        {
            List<WildsLayout.Reserved> list = new List<WildsLayout.Reserved>();
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it == null || it.InVehicle || it.GetComponentInParent<NpcController>() != null || it.GetComponentInParent<Vehicle>() != null) continue;
                Vector3 p = it.transform.position;
                if (p.y > -4f && p.y < 40f) list.Add(new WildsLayout.Reserved(p, AvenueGround.DoorRoom + Mathf.Min(2f, it.Radius * 0.5f)));
            }
            Vector3 core;
            if (Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core)) list.Add(new WildsLayout.Reserved(core, StrongholdPlacement.PlotHalf + 46f));
            WorldObjects.Reserve(list);
            return list;
        }

        private void Take()
        {
            if (!_task.IsCompleted) return;
            if (_task.IsFaulted) { Log.Exception("Avenues plan", _task.Exception); enabled = false; return; }
            _plan = _task.Result;
            _plan.Ground = null; // only the planner needs it
            _planned = Time.realtimeSinceStartup;
            foreach (AvenueScene s in _plan.Scenes)
                for (int i = 0; i < s.Pieces.Count; i++) if (s.Pieces[i].Part != null && !_parts.Contains(s.Pieces[i].Part)) _parts.Add(s.Pieces[i].Part);
            _next = 0;
            _step = Step.Checking;
        }

        // ------------------------------------------------------------------ the ground, scene by scene

        private void Check(float t0)
        {
            // The kit parts are read one by one first, so no later step has to wait for a file.
            while (_parts.Count > 0)
            {
                string part = _parts[_parts.Count - 1];
                _parts.RemoveAt(_parts.Count - 1);
                if (LookKit.Get(part) != null) Shape(part);
                if (Time.realtimeSinceStartup - t0 > Slice) return;
            }
            while (_next < _plan.Scenes.Count)
            {
                AvenueScene s = _plan.Scenes[_next++];
                if (Stand(s)) Sort(s); else _dropped++;
                if (Time.realtimeSinceStartup - t0 > Slice) return;
            }
            Vector3 home = _layout.RealmCourt04OB;
            _chunks.Sort((a, b) => MathUtil.FlatSqrDistance(a.Middle, home).CompareTo(MathUtil.FlatSqrDistance(b.Middle, home)));
            Choose();
            _next = 0;
            _step = Step.Raising;
        }

        /// <summary>Puts each piece on the real ground and leaves out what would stand in something the plan does not know.</summary>
        private bool Stand(AvenueScene s)
        {
            _keep.Clear();
            // City ground lies at 0, paved ground at 0.15. Anything higher there is a thing the plan does not know.
            float base_ = float.MinValue, most = s.Ring == 2 ? 1.6f : 0.4f;
            for (int i = 0; i < s.Pieces.Count; i++)
            {
                AvenuePiece p = s.Pieces[i];
                RaycastHit hit;
                bool good = Physics.Raycast(new Vector3(p.Spot.x, 11f, p.Spot.z), Vector3.down, out hit, 16f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.93f && hit.point.y > -0.7f && hit.point.y < most;
                if (good && AvenueSolids.Hard(p))
                {
                    float r = Mathf.Min(1.4f, p.Room * 0.8f);
                    good = !Physics.CheckSphere(hit.point + Vector3.up * (r + 0.4f), r, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                }
                if (!good)
                {
                    if (p.Main && s.Kind != AvenueKind.Row) return false;
                    _lost++;
                    continue;
                }
                // What rests on other pieces (an arch on its legs, a crystal on a pier) takes the ground of the main piece.
                p.At.y += p.At.y > 0.6f && base_ > float.MinValue ? base_ : hit.point.y;
                s.Pieces[i] = p;
                _keep.Add(i);
                if (base_ == float.MinValue || p.Main) base_ = hit.point.y;
            }
            if (_keep.Count == 0 || (s.Kind != AvenueKind.Row && _keep.Count * 2 < s.Pieces.Count)) return false;
            if (_keep.Count < s.Pieces.Count)
            {
                for (int i = 0; i < _keep.Count; i++) s.Pieces[i] = s.Pieces[_keep[i]];
                s.Pieces.RemoveRange(_keep.Count, s.Pieces.Count - _keep.Count);
            }
            s.At.y = base_;
            for (int i = s.Lamps.Count - 1; i >= 0; i--)
            {
                AvenueLamp l = s.Lamps[i];
                bool held = false;
                for (int k = 0; k < s.Pieces.Count && !held; k++) held = MathUtil.FlatSqrDistance(s.Pieces[k].Spot, l.At) < 4f;
                if (!held) { s.Lamps.RemoveAt(i); continue; }
                l.At.y += base_;
                s.Lamps[i] = l;
            }
            return true;
        }

        private void Sort(AvenueScene s)
        {
            Vector3 middle = new Vector3((Mathf.Floor(s.At.x / Square) + 0.5f) * Square, 0f, (Mathf.Floor(s.At.z / Square) + 0.5f) * Square);
            Chunk c = null;
            for (int i = 0; i < _chunks.Count && c == null; i++) if (_chunks[i].Middle == middle) c = _chunks[i];
            if (c == null) { c = new Chunk { Middle = middle }; _chunks.Add(c); }
            c.Scenes.Add(s);
            s.Standing = true;
        }

        // ------------------------------------------------------------------ the squares

        /// <summary>Works on a few squares at once: shapes on a worker thread, meshes here, collision baked on a worker thread.</summary>
        private void Raise(float t0)
        {
            int busy = 0;
            while (_next < _chunks.Count && _chunks[_next].State == State.Ready) _next++;
            for (int i = _next; i < _chunks.Count && busy < 6; i++)
            {
                Chunk c = _chunks[i];
                if (c.State == State.Ready) continue;
                busy++;
                if (c.State == State.Fresh) Fill(c);
                else if (c.State == State.Filling && c.Fill.IsCompleted) Make(c);
                else if (c.State == State.Baking && (c.Bake == null || c.Bake.IsCompleted)) Finish(c);
                if (Time.realtimeSinceStartup - t0 > Slice) return;
            }
            if (busy > 0) return;
            _step = Step.Done;
            _ready = Time.realtimeSinceStartup;
            _coarse.Clear();
            Log.Info("[LOOK] " + Report());
        }

        private void Fill(Chunk c)
        {
            foreach (AvenueScene s in c.Scenes)
                for (int i = 0; i < s.Pieces.Count; i++)
                {
                    AvenuePiece p = s.Pieces[i];
                    if (p.Part == null) continue;
                    Shape(p.Part);
                    // The book of the solids is closed by now, so the renderer only draws them; their collision comes from here.
                    if (LookField.Add(p.Part, p.Style, p.Frame)) _copies++;
                }
            List<AvenueScene> scenes = c.Scenes;
            Dictionary<string, AvenueSolids.Coarse> coarse = new Dictionary<string, AvenueSolids.Coarse>(_coarse, System.StringComparer.Ordinal);
            c.Fill = Task.Run(() =>
            {
                Built b = new Built { Shapes = new MeshBuilder(AvenueMeshes.Surfaces), Solids = new AvenueSolids() };
                foreach (AvenueScene s in scenes)
                    for (int i = 0; i < s.Pieces.Count; i++)
                    {
                        AvenuePiece p = s.Pieces[i];
                        AvenueSolids.Coarse shape = null;
                        if (p.Part != null) coarse.TryGetValue(p.Part, out shape);
                        else AvenueMeshes.Add(b.Shapes, p);
                        // People sit on the benches of a lively scene; a solid bench would push them off.
                        if (s.Lively && p.Prop == AvenueProp.Bench) continue;
                        b.Solids.Add(p, shape);
                    }
                return b;
            });
            c.State = State.Filling;
        }

        private void Shape(string part)
        {
            if (_coarse.ContainsKey(part) || !LookSolidRules.UsesMesh(part)) return;
            LookPart p = LookKit.Get(part);
            AvenueSolids.Coarse s = null;
            if (p != null)
            {
                Mesh mesh = p.Levels[Mathf.Min(2, p.Levels.Length - 1)];
                s = new AvenueSolids.Coarse { Points = mesh.vertices, Faces = mesh.triangles, High = p.Bounds.size.y };
            }
            _coarse[part] = s;
        }

        private void Make(Chunk c)
        {
            if (c.Fill.IsFaulted) { Log.Exception("Avenues square", c.Fill.Exception); c.State = State.Ready; return; }
            Built b = c.Fill.Result;
            c.Fill = null;
            c.Root = new GameObject("Avenue square");
            c.Root.transform.SetParent(transform, false);
            c.Root.layer = Layers.World;
            c.Show = AvenueLook.Draw(b.Shapes, c.Root.transform, ref _faces);
            if (c.Show != null) c.Show.enabled = false;
            if (b.Solids.Faces.Count > 0)
            {
                Mesh mesh = new Mesh { name = "Avenue solid" };
                if (b.Solids.Points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(b.Solids.Points);
                mesh.SetTriangles(b.Solids.Faces, 0);
                _solidFaces += b.Solids.Faces.Count / 3;
                c.Solid = OwnedMeshes.Track(c.Root, mesh);
                int id = mesh.GetInstanceID();
                c.Bake = Task.Run(() => Physics.BakeMesh(id, false));
            }
            c.State = State.Baking;
        }

        private static void Finish(Chunk c)
        {
            if (c.Solid != null) c.Root.AddComponent<MeshCollider>().sharedMesh = c.Solid;
            c.Bake = null;
            c.State = State.Ready;
        }

        // ------------------------------------------------------------------ what is near

        private void Near()
        {
            Lamps();
            if (Time.unscaledTime < _look) return;
            _look = Time.unscaledTime + 0.3f;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            float q = Settings.Graphics == GraphicsPreset.Low ? 0.6f : Settings.Graphics == GraphicsPreset.Medium ? 0.8f : 1f;
            bool high = eye.y > 400f || eye.y < -30f;
            for (int i = 0; i < _chunks.Count; i++)
            {
                Chunk c = _chunks[i];
                if (c.Show == null) continue;
                float x = Mathf.Max(0f, Mathf.Abs(eye.x - c.Middle.x) - Square * 0.5f), z = Mathf.Max(0f, Mathf.Abs(eye.z - c.Middle.z) - Square * 0.5f), d = x * x + z * z + eye.y * eye.y;
                bool show = !high && d < Reach * Reach * q * q, shadow = d < ShadowReach * ShadowReach * q * q;
                if (c.Show.enabled != show) c.Show.enabled = show;
                if (c.Shadow == shadow) continue;
                c.Shadow = shadow;
                c.Show.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Pick(eye, high);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ for the debug page

        /// <summary>What stands, in one line: scenes and rows per ring, copies, triangles, times.</summary>
        public static string Report()
        {
            Avenues a = Instance;
            if (a == null) return "Avenues: not started";
            if (a._plan == null) return "Avenues: " + (!LookMats.On || !LookKit.On ? "off, the look needs Medium graphics or higher" : a.enabled ? "planning" : "the plan failed, see the log");
            int[] scenes = new int[3], rows = new int[3];
            foreach (Chunk c in a._chunks) foreach (AvenueScene s in c.Scenes) { if (s.Kind == AvenueKind.Row) rows[s.Ring]++; else scenes[s.Ring]++; }
            return "Avenues: " + scenes[0] + " scenes near home, " + scenes[1] + " in the core, " + scenes[2] + " in the ring, " + (rows[0] + rows[1] + rows[2]) + " rows, " + a._dropped + " left out, " + a._lost + " pieces left out, "
                + a._copies + " copies, " + a._faces + " own triangles, " + a._solidFaces + " solid triangles in " + a._chunks.Count + " squares, plan " + Mathf.RoundToInt((a._planned - a._began) * 1000f) + " ms after boot (worker), main thread "
                + Mathf.RoundToInt(a._main * 1000f) + " ms in slices, longest " + Mathf.RoundToInt(a._worst * 1000f) + " ms, " + (a._step == Step.Done ? "ready after " + (a._ready - a._began).ToString("0.0") + " s" : "still building");
        }

        /// <summary>Puts the player in front of scene i and looks at it (0 is the nearest to the home court). False while nothing stands.</summary>
        public static bool Go(int i) { return Go(i, AvenueKind.Row); }

        /// <summary>The same for one kind only: Go(AvenueKind.Market) shows the market nearest to home, Go(AvenueKind.Market, 1) the next.</summary>
        public static bool Go(AvenueKind kind, int i = 0) { return Go(i, kind); }

        private static bool Go(int i, AvenueKind kind)
        {
            Avenues a = Instance;
            if (a == null || a._step < Step.Raising || Game.Player == null) return false;
            List<AvenueScene> all = new List<AvenueScene>();
            foreach (Chunk c in a._chunks) foreach (AvenueScene s in c.Scenes) if (s.Kind != AvenueKind.Row && (kind == AvenueKind.Row || s.Kind == kind)) all.Add(s);
            if (all.Count == 0) return false;
            Vector3 home = a._layout.RealmCourt04OB;
            all.Sort((x, y) => MathUtil.FlatSqrDistance(x.At, home).CompareTo(MathUtil.FlatSqrDistance(y.At, home)));
            AvenueScene to = all[((i % all.Count) + all.Count) % all.Count];
            Vector3 at = to.At + MathUtil.DirFromYaw(to.Yaw) * (to.Front + 5f), g;
            if (LookPeople.Ground(at, 8f, out g)) at = g;
            Game.Player.Teleport(at + Vector3.up * 0.2f, to.Yaw + 180f);
            Log.Info("[LOOK] scene " + i + " of " + all.Count + ": " + to.Kind + " at " + to.At.ToString("F0") + (to.Lively ? ", with people" : ""));
            return true;
        }
    }
}
