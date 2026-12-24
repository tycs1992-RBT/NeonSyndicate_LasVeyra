using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The sky sights of F4: drifting crystal (24 large shards and broken arches in three slow rings high round the map
    /// middle, joined into three meshes from the Blender kit part "sky_shard" and drawn with the crystal material, so
    /// the sun of the hour lights them and the haze of the air takes them) and the master value of the ribbons of
    /// light in the sky shader (the global _LookSkySights). No shadow, no collider, no light. Where the pieces float is
    /// decided by the pure SkyDriftRules. Low quality and the setting "Sky sights" off show neither. In rain the pieces
    /// rise out of sight (SkyDriftRules.RainRise) and the ribbons are hidden by the ceiling in the shader.
    /// </summary>
    public sealed class LookSkyDrift : MonoBehaviour
    {
        /// <summary>The kit part with the six shapes (its levels are the shapes, not levels of detail).</summary>
        public const string PartName = "sky_shard";

        private static readonly int SightsId = Shader.PropertyToID("_LookSkySights");
        private static LookSkyDrift _instance;
        private static bool _wanted = true;

        private readonly Transform[] _rings = new Transform[SkyDriftRules.Rings];
        private readonly float[] _turn = new float[SkyDriftRules.Rings];
        private float _shown, _clock;
        private bool _ringsOn = true;

        /// <summary>The live drift, or null before Build.</summary>
        public static LookSkyDrift Instance { get { return _instance; } }

        /// <summary>True while the sights are asked for (the setting) and the quality allows them.</summary>
        public static bool Showing { get { return _wanted && Settings.Graphics >= GraphicsPreset.Medium; } }

        /// <summary>Triangles and draw calls of the drifting crystal as built (0 when the kit part is missing).</summary>
        public static int Triangles { get; private set; }

        /// <summary>Clears the statics and switches the ribbons off (hub: CrystalArtStatics).</summary>
        public static void ResetStatics()
        {
            _instance = null;
            _wanted = true;
            Triangles = 0;
            Shader.SetGlobalVector(SightsId, Vector4.zero);
        }

        /// <summary>Builds the sky sights once under the given parent; safe to call again.</summary>
        public static LookSkyDrift Build(Transform systems)
        {
            if (_instance != null) return _instance;
            GameObject go = new GameObject("Sky drift");
            if (systems != null) go.transform.SetParent(systems, false);
            go.transform.position = Vector3.zero;
            _instance = go.AddComponent<LookSkyDrift>();
            try { _instance.Raise(); }
            catch (System.Exception e) { Log.Exception("Sky drift", e); }
            return _instance;
        }

        /// <summary>Shows or hides the new sky sights (ribbons and drifting crystal). The rain sky stays either way.</summary>
        public static void Show(bool on)
        {
            _wanted = on;
            if (_instance == null) Shader.SetGlobalVector(SightsId, Vector4.zero);
        }

        /// <summary>
        /// Debug: jumps to one state of the sky to look at it: 0 noon clear, 1 dusk, 2 night at 22:00, 3 rain at 15:00,
        /// 4 sights off, 5 sights on.
        /// </summary>
        public static void Peek(int state)
        {
            if (state == 4) { Show(false); return; }
            if (state == 5) { Show(true); return; }
            if (Game.Atmo == null) return;
            Game.Atmo.SetTime(state == 1 ? 19.7f : state == 2 ? 22f : state == 3 ? 15f : 12f);
            Game.Atmo.SetWeather(state == 3 ? Weather.Rain : Weather.Clear, true);
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The crystal of one ring: pale quartz far out, teal in the middle, violet near and high.</summary>
        private static Material RingMaterial(int ring)
        {
            Material m;
            if (ring == 0) m = LookMats.Crystal("Look sky crystal pale", C(0.62f, 0.78f, 0.88f), C(0.10f, 0.22f, 0.34f), C(0.25f, 1.10f, 1.50f), 0.18f);
            else if (ring == 1) m = LookMats.Crystal("Look sky crystal teal", C(0.30f, 0.78f, 0.76f), C(0.04f, 0.26f, 0.30f), C(0.15f, 1.30f, 1.20f), 0.30f);
            else m = LookMats.Crystal("Look sky crystal violet", C(0.46f, 0.30f, 0.80f), C(0.10f, 0.04f, 0.24f), C(0.75f, 0.35f, 1.70f), 0.12f);
            if (m == null) return null;
            // Growth bands and inner faces at the size of a thing a hundred metres long.
            m.SetFloat("_Scale", 14f);
            m.SetFloat("_Kit", 1f);
            // Bright inner light, so rims and tips still read against the night sky and the ribbons (by day it is a quarter).
            m.SetFloat("_NightGlow", 1.4f);
            return m;
        }

        /// <summary>Joins the pieces of each ring into one mesh. Without the kit part only the ribbons are driven.</summary>
        private void Raise()
        {
            if (!LookKit.On) return;
            LookPart part = LookKit.Get(PartName);
            if (part == null || part.Levels == null || part.Levels.Length < SkyDriftRules.Shapes)
            {
                Log.Warn("Sky drift: kit part " + PartName + " is missing or short; the sky keeps its ribbons only.");
                return;
            }
            Vector3[][] shapeV = new Vector3[SkyDriftRules.Shapes][];
            Vector3[][] shapeN = new Vector3[SkyDriftRules.Shapes][];
            Color32[][] shapeC = new Color32[SkyDriftRules.Shapes][];
            int[][] shapeT = new int[SkyDriftRules.Shapes][];
            for (int k = 0; k < SkyDriftRules.Shapes; k++)
            {
                Mesh src = part.Levels[k];
                shapeV[k] = src.vertices;
                shapeN[k] = src.normals;
                shapeC[k] = src.colors32;
                shapeT[k] = src.triangles;
                if (shapeN[k].Length != shapeV[k].Length || shapeC[k].Length != shapeV[k].Length)
                {
                    Log.Warn("Sky drift: shape " + k + " of " + PartName + " has no normals or colours.");
                    return;
                }
            }
            float reach = SkyDriftRules.Reach(Settings.ViewDistance);
            int total = 0;
            for (int r = 0; r < SkyDriftRules.Rings; r++)
            {
                Material mat = RingMaterial(r);
                if (mat == null) continue;
                List<Vector3> v = new List<Vector3>();
                List<Vector3> n = new List<Vector3>();
                List<Color32> c = new List<Color32>();
                List<int> t = new List<int>();
                for (int i = 0; i < SkyDriftRules.Count; i++)
                {
                    SkyShard s = SkyDriftRules.Get(i, reach);
                    if (s.Ring != r) continue;
                    Vector3 at = SkyDriftRules.Position(s, 0f), ax, ay, az;
                    SkyDriftRules.Axes(s, out ax, out ay, out az);
                    float size = s.Length / SkyDriftRules.ShapeLength;
                    int first = v.Count, k = s.Shape;
                    for (int j = 0; j < shapeV[k].Length; j++)
                    {
                        Vector3 p = shapeV[k][j] * size, q = shapeN[k][j];
                        v.Add(at + ax * p.x + ay * p.y + az * p.z);
                        n.Add(ax * q.x + ay * q.y + az * q.z);
                        c.Add(shapeC[k][j]);
                    }
                    for (int j = 0; j < shapeT[k].Length; j++) t.Add(first + shapeT[k][j]);
                }
                Mesh mesh = new Mesh { name = "Sky drift ring " + r, hideFlags = HideFlags.HideAndDontSave };
                mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetColors(c);
                mesh.SetTriangles(t, 0, false);
                // The ring is always somewhere in the sky: one wide box, so it is never culled while it turns.
                mesh.bounds = new Bounds(new Vector3(0f, 425f, 0f), new Vector3(2200f, 700f, 2200f));
                mesh.UploadMeshData(true);
                GameObject go = new GameObject("Sky drift ring " + r);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                _rings[r] = go.transform;
                total += t.Count / 3;
            }
            Triangles = total;
            Log.Info("Sky drift: " + SkyDriftRules.Count + " pieces, " + total + " triangles, " + SkyDriftRules.Rings + " draw calls, reach " + reach.ToString("0.0"));
        }

        private void Update()
        {
            bool on = Showing;
            float rain = Game.Atmo != null ? Game.Atmo.RainAmount : 0f;
            bool rings = on && rain < SkyDriftRules.RainGone;
            // Unscaled, so the switch in the pause menu is seen at once; the clock itself stands still in a pause.
            _shown = Mathf.MoveTowards(_shown, on ? 1f : 0f, Time.unscaledDeltaTime / 1.5f);
            _clock += Time.deltaTime;
            Shader.SetGlobalVector(SightsId, new Vector4(_shown, _clock, 0f, 0f));
            if (rings != _ringsOn)
            {
                _ringsOn = rings;
                for (int r = 0; r < _rings.Length; r++) if (_rings[r] != null) _rings[r].gameObject.SetActive(rings);
            }
            if (!rings) return;
            float camY = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam.transform.position.y : 0f;
            transform.position = new Vector3(0f, SkyDriftRules.Lift(camY) + SkyDriftRules.RainRise(rain), 0f);
            for (int r = 0; r < _rings.Length; r++)
            {
                if (_rings[r] == null) continue;
                _turn[r] = Mathf.Repeat(_turn[r] + SkyDriftRules.TurnRate(r) * Time.deltaTime, 360f);
                _rings[r].localRotation = Quaternion.AngleAxis(_turn[r], Vector3.up);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                Shader.SetGlobalVector(SightsId, Vector4.zero);
            }
            for (int r = 0; r < _rings.Length; r++)
            {
                if (_rings[r] == null) continue;
                MeshFilter mf = _rings[r].GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
                MeshRenderer mr = _rings[r].GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null) Destroy(mr.sharedMaterial);
            }
        }
    }
}
