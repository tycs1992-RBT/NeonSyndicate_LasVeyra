using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal conduits of the city: channels of liquid light beside the kerb, floor roses where big ways meet and risers
    /// on house fronts. Built once from ConduitPlan as one mesh per square of 160 m with one shared material. Nothing here
    /// has a collider, a light or an Update: the shader moves the pulses with the game's own clock, and one slow loop only
    /// switches far squares off.
    /// </summary>
    public static class LookConduits
    {
        private const string ShaderFile = "Look/Shaders/LookConduit", ShaderName = "NeonSyndicate/Look Conduit";
        /// <summary>A square is drawn while its nearest edge is closer than this, and until it is this far away again.</summary>
        public const float DrawNear = 380f, DrawFar = 410f;

        private static GameObject _root;
        private static Material _material;
        private static ConduitLayout _plan;
        private static bool _show = true;
        private static readonly List<Mesh> _meshes = new List<Mesh>();

        /// <summary>The plan the conduits were built from (null before Build).</summary>
        public static ConduitLayout Plan { get { return _plan; } }
        /// <summary>Squares, triangles and build time of the last Build, for the builder's numbers.</summary>
        public static int Squares { get; private set; }
        public static int TrianglesBuilt { get; private set; }
        public static float BuildSeconds { get; private set; }
        /// <summary>Set to false before Build to leave the risers out (the channels and roses stay).</summary>
        public static bool Risers = true;
        /// <summary>Set to false before Build to leave out the roses that lie in the middle of a road crossing (those on paved ways stay).</summary>
        public static bool CrossingRoses = true;
        /// <summary>Places the conduits keep away from (other makers' hidden places); set before Build, may stay null.</summary>
        public static IList<WildsLayout.Reserved> Reserved;

        /// <summary>Starts clean (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Clear();
            _plan = null;
            _show = true;
            Risers = true;
            CrossingRoses = true;
            Reserved = null;
            Squares = 0;
            TrianglesBuilt = 0;
            BuildSeconds = 0f;
        }

        private static void Clear()
        {
            if (_root != null) Object.Destroy(_root);
            _root = null;
            for (int i = 0; i < _meshes.Count; i++) if (_meshes[i] != null) Object.Destroy(_meshes[i]);
            _meshes.Clear();
            if (_material != null) Object.Destroy(_material);
            _material = null;
        }

        /// <summary>Builds the conduits of a finished city. Safe to call again: the old ones are taken away first.</summary>
        public static void Build(CityLayout layout)
        {
            float from = Time.realtimeSinceStartup;
            Clear();
            if (layout == null) return;
            // The conduits belong to the look revamp: on the older look (or without URP) the city stays as it was.
            if (!LookMats.On)
            {
                Log.Info("[LOOK] Conduits are not built: the look revamp surfaces are off.");
                return;
            }
            Shader shader = Resources.Load<Shader>(ShaderFile);
            if (shader == null) shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                Log.Warn("Conduit shader is missing or not supported; the city stays without conduits.");
                return;
            }
            List<WildsLayout.Reserved> keep = new List<WildsLayout.Reserved>();
            if (Reserved != null) keep.AddRange(Reserved);
            // Ground openings (stairs and portals down to the Underheart) are never inlaid over.
            foreach (WorldAperture hole in WorldApertures.All)
                keep.Add(new WildsLayout.Reserved(hole.Rect.Center(0f), Mathf.Max(hole.Rect.Width, hole.Rect.Depth) * 0.75f + 1.5f));
            _plan = ConduitPlan.Plan(layout, keep);
            if (!Risers) _plan.Risers.Clear();
            if (!CrossingRoses) _plan.Roses.RemoveAll(rose => rose.Road);
            List<ConduitMesh> shapes = ConduitShapes.Build(_plan);
            _material = new Material(shader) { name = "Look conduit" };
            _root = new GameObject("Conduits");
            ConduitSquares squares = _root.AddComponent<ConduitSquares>();
            int triangles = 0;
            foreach (ConduitMesh shape in shapes)
            {
                if (shape.Triangles.Count == 0) continue;
                Mesh mesh = new Mesh { name = "Conduit square" };
                if (shape.Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(shape.Vertices);
                mesh.SetNormals(shape.Normals);
                mesh.SetUVs(0, shape.Uv);
                mesh.SetUVs(1, shape.Flow);
                mesh.SetColors(shape.Colors);
                mesh.SetTriangles(shape.Triangles, 0, true);
                mesh.UploadMeshData(true);
                _meshes.Add(mesh);
                GameObject go = new GameObject("Conduit square");
                go.transform.SetParent(_root.transform, false);
                go.transform.position = shape.Origin;
                go.layer = Layers.World;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer show = go.AddComponent<MeshRenderer>();
                show.sharedMaterial = _material;
                show.shadowCastingMode = ShadowCastingMode.Off;
                show.receiveShadows = false;
                show.lightProbeUsage = LightProbeUsage.Off;
                show.reflectionProbeUsage = ReflectionProbeUsage.Off;
                show.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                show.allowOcclusionWhenDynamic = false;
                show.enabled = false;
                squares.Add(show);
                triangles += shape.Triangles.Count / 3;
            }
            Squares = squares.Count;
            TrianglesBuilt = triangles;
            _root.SetActive(_show);
            BuildSeconds = Time.realtimeSinceStartup - from;
            Log.Info("[LOOK] Conduits: " + _plan.Runs.Count + " channel pieces (" + _plan.Length.ToString("0") + " m), " + _plan.Roses.Count + " floor roses, " + _plan.Risers.Count +
                " risers, " + triangles + " triangles in " + Squares + " squares, built in " + BuildSeconds.ToString("0.000") + " s.");
        }

        /// <summary>Shows or hides all conduits (a setting, the Veil, a picture without them).</summary>
        public static void Show(bool on)
        {
            _show = on;
            if (_root != null) _root.SetActive(on);
        }

        /// <summary>The material, so the builder can tune numbers in the running game (null before Build).</summary>
        public static Material Look { get { return _material; } }

        /// <summary>One of the three best places to look at (0 rose, 1 long channel, 2 riser): where to stand and what to face.</summary>
        public static bool Sight(int index, out Vector3 stand, out Vector3 look, out string name)
        {
            stand = Vector3.zero;
            look = Vector3.forward;
            name = "";
            if (_plan == null || index < 0 || index >= _plan.Sights.Count) return false;
            stand = _plan.Sights[index].Stand;
            look = _plan.Sights[index].Look;
            name = _plan.Sights[index].Name;
            return true;
        }

        /// <summary>Debug: puts the player at one of the three best places, facing it, and says where that is.</summary>
        public static string Go(int index)
        {
            Vector3 stand, look;
            string name;
            if (!Sight(index, out stand, out look, out name)) return "No such conduit place (build first; places are 0, 1 and 2).";
            if (Game.Player != null) Game.Player.Teleport(stand + Vector3.up * 0.3f, MathUtil.YawOf(MathUtil.Flat(look - stand)));
            return name + " at " + stand.ToString("0.0") + ", looking at " + look.ToString("0.0");
        }

        /// <summary>Debug: one line with the numbers of the built conduits and how many squares are drawn now.</summary>
        public static string Report()
        {
            if (_plan == null) return "Conduits are not built.";
            ConduitSquares squares = _root != null ? _root.GetComponent<ConduitSquares>() : null;
            return _plan.Runs.Count + " pieces, " + _plan.Length.ToString("0") + " m, " + _plan.Roses.Count + " roses, " + _plan.Risers.Count + " risers, " + TrianglesBuilt + " triangles, " +
                (squares != null ? squares.Drawn : 0) + " of " + Squares + " squares drawn (" + (squares != null ? squares.DrawnTriangles : 0) + " triangles), built in " + BuildSeconds.ToString("0.000") + " s";
        }
    }

    /// <summary>Switches the squares of the conduits on and off by their distance to the camera, four times a second.</summary>
    public sealed class ConduitSquares : MonoBehaviour
    {
        private readonly List<MeshRenderer> _squares = new List<MeshRenderer>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<Bounds> _bounds = new List<Bounds>();
        private readonly WaitForSeconds _wait = new WaitForSeconds(0.25f);

        public int Count { get { return _squares.Count; } }
        /// <summary>Squares and triangles switched on now (the camera's own view cuts more away).</summary>
        public int Drawn { get; private set; }
        public int DrawnTriangles { get; private set; }

        public void Add(MeshRenderer square)
        {
            _squares.Add(square);
            MeshFilter filter = square.GetComponent<MeshFilter>();
            bool has = filter != null && filter.sharedMesh != null;
            _triangles.Add(has ? (int)(filter.sharedMesh.GetIndexCount(0) / 3) : 0);
            // Kept by hand: a renderer that is switched off need not know its own bounds.
            Bounds b = has ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            b.center += square.transform.position;
            _bounds.Add(b);
        }

        private void OnEnable() { StartCoroutine(Watch()); }

        private IEnumerator Watch()
        {
            while (true)
            {
                Vector3 eye;
                if (Eye(out eye))
                {
                    int drawn = 0, triangles = 0;
                    for (int i = 0; i < _squares.Count; i++)
                    {
                        MeshRenderer square = _squares[i];
                        if (square == null) continue;
                        float limit = square.enabled ? LookConduits.DrawFar : LookConduits.DrawNear;
                        bool on = _bounds[i].SqrDistance(eye) < limit * limit;
                        if (square.enabled != on) square.enabled = on;
                        if (on) { drawn++; triangles += _triangles[i]; }
                    }
                    Drawn = drawn;
                    DrawnTriangles = triangles;
                }
                yield return _wait;
            }
        }

        private static bool Eye(out Vector3 eye)
        {
            if (Game.Cam != null) { eye = Game.Cam.transform.position; return true; }
            Camera main = Camera.main;
            eye = main != null ? main.transform.position : Vector3.zero;
            return main != null;
        }
    }
}
