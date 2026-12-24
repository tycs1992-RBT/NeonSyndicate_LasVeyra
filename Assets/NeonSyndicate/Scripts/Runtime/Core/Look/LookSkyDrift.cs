using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The sky sights of F4: the crystal islands (five meshes from the Blender kit part "sky_isle": two large islands,
    /// each with its ring of stones and a small island riding along, and three middle ones; rock roots, fat crystals
    /// growing up, icicles hanging down) and the master value of the ribbons of light in the sky shader (the global
    /// _LookSkySights). The islands are drawn with the landmark crystal shader, so the sun of the hour lights them,
    /// the haze of the air takes the far ones, and at night the bodies are dark with light only in the roots and
    /// cracks; that light is divided by the open eye here. No shadow, no collider, no light. Where they float is
    /// decided by the pure SkyDriftRules. Low quality and the setting "Sky sights" off show neither. In rain the
    /// islands rise out of sight (SkyDriftRules.RainRise) and the ribbons are hidden by the ceiling in the shader.
    /// </summary>
    public sealed class LookSkyDrift : MonoBehaviour
    {
        /// <summary>The kit part with the four island shapes (its levels are the shapes, not levels of detail).</summary>
        public const string PartName = "sky_isle";

        private static readonly int SightsId = Shader.PropertyToID("_LookSkySights");
        private static readonly int EyeId = Shader.PropertyToID("_LookEye");
        private static readonly int GlowId = Shader.PropertyToID("_GlowColor");
        private static LookSkyDrift _instance;
        private static bool _wanted = true;

        private readonly Transform[] _isles = new Transform[SkyDriftRules.Count];
        private readonly Material[] _mats = new Material[SkyDriftRules.Count];
        private readonly Color[] _glow = new Color[SkyDriftRules.Count];
        private float _shown, _clock, _eye = -1f;
        private bool _islesOn = true, _ownLight;

        /// <summary>The live drift, or null before Build.</summary>
        public static LookSkyDrift Instance { get { return _instance; } }

        /// <summary>True while the sights are asked for (the setting) and the quality allows them.</summary>
        public static bool Showing { get { return _wanted && Settings.Graphics >= GraphicsPreset.Medium; } }

        /// <summary>Triangles of the islands as built (0 when the kit part is missing); one draw call an island.</summary>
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

        /// <summary>Shows or hides the new sky sights (ribbons and islands). The rain sky stays either way.</summary>
        public static void Show(bool on)
        {
            _wanted = on;
            if (_instance == null) Shader.SetGlobalVector(SightsId, Vector4.zero);
        }

        /// <summary>
        /// Debug: jumps to one state of the sky to look at it: 0 noon clear, 1 dusk at 18:36, 2 night at 22:00,
        /// 3 rain at 15:00, 4 sights off, 5 sights on.
        /// </summary>
        public static void Peek(int state)
        {
            if (state == 4) { Show(false); return; }
            if (state == 5) { Show(true); return; }
            if (Game.Atmo == null) return;
            Game.Atmo.SetTime(state == 1 ? 18.6f : state == 2 ? 22f : state == 3 ? 15f : 12f);
            Game.Atmo.SetWeather(state == 3 ? Weather.Rain : Weather.Clear, true);
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The light in the roots and cracks of a family at night, before the open eye divides it.</summary>
        private static Color GlowOf(int family)
        {
            return family == 0 ? C(0.62f, 0.22f, 1.0f) : family == 1 ? C(0.12f, 0.85f, 0.90f) : C(1.0f, 0.45f, 0.08f);
        }

        /// <summary>
        /// The crystal of one island: one family of colour, but deep, so by day the body is much darker than the sky.
        /// The landmark shader holds the night light in the clefts round the core, which is set at the root here.
        /// Without that shader the older crystal material stands in.
        /// </summary>
        private Material IsleMaterial(SkyIsle s)
        {
            Color body = s.Family == 0 ? C(0.13f, 0.055f, 0.34f) : s.Family == 1 ? C(0.028f, 0.21f, 0.25f) : C(0.40f, 0.12f, 0.028f);
            Color deep = s.Family == 0 ? C(0.022f, 0.008f, 0.07f) : s.Family == 1 ? C(0.006f, 0.045f, 0.08f) : C(0.08f, 0.015f, 0.008f);
            Color rim = s.Family == 0 ? C(0.85f, 0.55f, 1.0f) : s.Family == 1 ? C(0.55f, 1.0f, 0.95f) : C(1.0f, 0.72f, 0.30f);
            Shader shader = LookMats.On ? LookMats.LoadShader("LookLandmark", "NeonSyndicate/Look Landmark") : null;
            if (shader == null)
            {
                Material old = LookMats.Crystal("Look sky isle", body, deep, GlowOf(s.Family), 0.12f);
                if (old != null) { old.SetFloat("_Scale", 14f); old.SetFloat("_Kit", 1f); }
                return old;
            }
            LookWorld.Ensure();
            _ownLight = true;
            Material m = new Material(shader);
            m.name = "Look sky isle";
            m.SetColor("_BaseColor", body);
            m.SetColor("_DeepColor", deep);
            m.SetColor(GlowId, GlowOf(s.Family));
            m.SetColor("_RimColor", rim);
            // No crust: the rock of the root is modelled, as crystal of the darkest tone.
            m.SetColor("_CrustColor", C(0.085f, 0.08f, 0.12f));
            m.SetFloat("_Crust", 0.5f);
            // The core sits just over the root plane and reaches a little way up and down: light in the seams of the
            // root, none in the tall crystals. The inner fractures show, it hardly breathes.
            m.SetVector("_Heart", new Vector4(SkyDriftRules.RootShare(s.Shape) + 0.03f, 0.20f, 1f, 0.3f));
            m.SetFloat("_Smoothness", 0.62f);
            m.SetFloat("_DayGlow", 0.06f);
            m.SetFloat("_Kit", 1f);
            return m;
        }

        /// <summary>Hangs the islands in the sky. Without the kit part only the ribbons are driven.</summary>
        private void Raise()
        {
            if (!LookKit.On) return;
            LookPart part = LookKit.Get(PartName);
            if (part == null || part.Levels == null || part.Levels.Length < SkyDriftRules.Shapes)
            {
                Log.Warn("Sky drift: kit part " + PartName + " is missing or short; the sky keeps its ribbons only.");
                return;
            }
            int total = 0, made = 0;
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyIsle s = SkyDriftRules.Get(i);
                Mesh mesh = part.Levels[s.Shape];
                Material mat = IsleMaterial(s);
                if (mesh == null || mat == null) continue;
                GameObject go = new GameObject("Sky isle " + i);
                go.transform.SetParent(transform, false);
                // The kit shape is one unit tall with its lowest point at 0: the size is its scale.
                go.transform.localScale = new Vector3(s.Size, s.Size, s.Size);
                go.transform.localRotation = Quaternion.AngleAxis(s.Yaw, Vector3.up);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                _isles[i] = go.transform;
                _mats[i] = mat;
                _glow[i] = GlowOf(s.Family);
                total += (int)(mesh.GetIndexCount(0) / 3);
                made++;
            }
            Triangles = total;
            Place(0f, 0f, 0f, 0f);
            Log.Info("Sky drift: " + (made + SkyDriftRules.Riders) + " islands, " + total + " triangles, " + made + " draw calls");
        }

        /// <summary>Puts every island where the rules say for this camera and this moment.</summary>
        private void Place(float camX, float camY, float camZ, float rain)
        {
            float view = Settings.ViewDistance;
            Vector3 centre = SkyDriftRules.Centre(camX, camZ);
            centre.y = SkyDriftRules.Lift(camY) + SkyDriftRules.RainRise(rain);
            for (int i = 0; i < _isles.Length; i++)
            {
                if (_isles[i] == null) continue;
                SkyIsle s = SkyDriftRules.Get(i);
                _isles[i].position = centre + SkyDriftRules.Position(s, view, _clock) - new Vector3(0f, SkyDriftRules.RootHeight(s), 0f);
            }
        }

        private void LateUpdate()
        {
            bool on = Showing;
            float rain = Game.Atmo != null ? Game.Atmo.RainAmount : 0f;
            bool isles = on && rain < SkyDriftRules.RainGone;
            // Unscaled, so the switch in the pause menu is seen at once; the clock itself stands still in a pause.
            _shown = Mathf.MoveTowards(_shown, on ? 1f : 0f, Time.unscaledDeltaTime / 1.5f);
            _clock += Time.deltaTime;
            Shader.SetGlobalVector(SightsId, new Vector4(_shown, _clock, 0f, 0f));
            if (isles != _islesOn)
            {
                _islesOn = isles;
                for (int i = 0; i < _isles.Length; i++) if (_isles[i] != null) _isles[i].gameObject.SetActive(isles);
            }
            if (!isles) return;
            Vector3 cam = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam.transform.position : Vector3.zero;
            Place(cam.x, cam.y, cam.z, rain);
            if (!_ownLight) return;
            // The islands' own light is divided by the open eye, so the roots glow at night and never flare.
            float eye = Shader.GetGlobalFloat(EyeId);
            if (Mathf.Abs(eye - _eye) < 0.01f) return;
            _eye = eye;
            float keep = SkyDriftRules.EyeDim(eye);
            for (int i = 0; i < _mats.Length; i++) if (_mats[i] != null) _mats[i].SetColor(GlowId, _glow[i] * keep);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                Shader.SetGlobalVector(SightsId, Vector4.zero);
            }
            // The meshes belong to the kit; only the materials were made here.
            for (int i = 0; i < _mats.Length; i++) if (_mats[i] != null) Destroy(_mats[i]);
        }
    }
}
