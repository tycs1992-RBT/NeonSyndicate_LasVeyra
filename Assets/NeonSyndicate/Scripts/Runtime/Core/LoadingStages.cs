using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>How one loading picture is seen: the eye, the air and what drifts in its light.</summary>
    public struct StageShot
    {
        public Vector3 Eye;
        public float Pitch, Yaw, Fov, Far;
        public Color Fog, Ambient, Back;
        public float Density;
        /// <summary>The point lights grow this many times for the bright picture (the breath of the light).</summary>
        public float Swell;
        public StageMotes Motes;
        public Color MoteColor;
        /// <summary>Where the subject sits on the screen (shares of width and height): the motes gather there.</summary>
        public Vector2 Light;

        /// <summary>Adds what drifts in the light and where on the picture the light is.</summary>
        public StageShot With(StageMotes motes, float r, float g, float b, float lightX, float lightY)
        {
            Motes = motes;
            MoteColor = new Color(r, g, b);
            Light = new Vector2(lightX, lightY);
            return this;
        }
    }

    /// <summary>
    /// The five loading pictures, one per start: the crystal hall, the Dawnneedle over the roofs at dawn, a crystal gauntlet
    /// on an anvil in forge light, Glint asleep on a crystal, and a breach tear in a ruined arch at night. Each is a small
    /// stage built from kit parts far above the city, photographed twice (calm and bright) and taken away again, so it
    /// costs nothing while the world is built. The two stills are then laid over each other by the clock: light breathes,
    /// the eye drifts, motes rise. Every number of a stage stands in one call per line in LoadingStages.(Name).cs; the
    /// proof renders (tools/look/blender/stages_show.py) read those same lines.
    /// </summary>
    public static partial class LoadingStages
    {
        /// <summary>The number of pictures.</summary>
        public const int Count = LoadingStageRules.Count;

        /// <summary>A stage chosen by hand (0 to 4) instead of by the day; -1 follows the day of the year.</summary>
        public static int DebugIndex = -1;

        /// <summary>What the last picture cost: milliseconds to build and photograph, triangles, lights.</summary>
        public static float LastMs;
        public static int LastTriangles, LastLights;

        private static readonly int EyeId = Shader.PropertyToID("_LookEye");
        private static readonly List<UnityEngine.Object> Made = new List<UnityEngine.Object>();
        private static readonly List<KeyValuePair<Transform, Vector3>> Breaths = new List<KeyValuePair<Transform, Vector3>>();
        private static readonly Dictionary<string, Material> Own = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static Texture2D _disc, _dot;
        private static Mesh _card;

        /// <summary>Forgets everything (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            DebugIndex = -1;
            LastMs = 0f;
            LastTriangles = 0;
            LastLights = 0;
            Clear();
            Release();
            ResetViewer();
        }

        /// <summary>Today's stage: the day of the year decides, a debug index wins.</summary>
        public static int Today()
        {
            return LoadingStageRules.Pick(DateTime.Now.DayOfYear, DebugIndex);
        }

        /// <summary>The eye and air of a stage.</summary>
        public static StageShot View(int index)
        {
            switch (index)
            {
                case 0: return Shot(-1.2f, 2.0f, -13f, -4f, -6f, 44f, 120f, 0.085f, 0.060f, 0.140f, 0.017f, 0.115f, 0.110f, 0.170f, 0.045f, 0.032f, 0.080f, 1.9f).With(StageMotes.Dust, 0.80f, 0.62f, 1f, 0.61f, 0.50f); // Hall
                case 1: return Shot(0f, 21f, -60f, -6f, 0f, 38f, 900f, 0.56f, 0.38f, 0.46f, 0.0022f, 0.20f, 0.19f, 0.30f, 0.10f, 0.11f, 0.26f, 1.5f).With(StageMotes.Sparks, 1f, 0.90f, 0.74f, 0.62f, 0.42f); // Needle
                case 2: return Shot(0.20f, 1.36f, -2.0f, 5f, -1.5f, 32f, 60f, 0.10f, 0.045f, 0.030f, 0.035f, 0.060f, 0.052f, 0.075f, 0.030f, 0.016f, 0.014f, 1.7f).With(StageMotes.Embers, 1f, 0.55f, 0.18f, 0.42f, 0.50f); // Forge
                case 3: return Shot(-0.28f, 1.12f, -2.45f, 11f, 1.4f, 30f, 60f, 0.030f, 0.055f, 0.110f, 0.075f, 0.050f, 0.060f, 0.095f, 0.012f, 0.022f, 0.050f, 1.5f).With(StageMotes.Dust, 0.66f, 0.90f, 1f, 0.60f, 0.47f); // Glint
                default: return Shot(-3.2f, 2.2f, -24f, -8f, -2.5f, 42f, 220f, 0.050f, 0.030f, 0.100f, 0.012f, 0.060f, 0.065f, 0.120f, 0.020f, 0.018f, 0.050f, 1.6f).With(StageMotes.Inward, 0.86f, 0.52f, 1f, 0.63f, 0.50f); // Breach
            }
        }

        /// <summary>
        /// Builds a stage under root: parts, lights and light cards. False when one of the parts it cannot do without is
        /// missing (nothing is built then, and the caller keeps the plain hall).
        /// </summary>
        public static bool Build(int index, Transform root)
        {
            if (root == null || !LookKit.On) return false;
            index = Mathf.Clamp(index, 0, Count - 1);
            string[] need = Needs(index);
            for (int i = 0; i < need.Length; i++)
                if (LookKit.Get(need[i]) == null) return false;
            switch (index)
            {
                case 0: Hall(root); break;
                case 1: Needle(root); break;
                case 2: Forge(root); break;
                case 3: Glint(root); break;
                default: Breach(root); break;
            }
            return true;
        }

        private static string[] Needs(int index)
        {
            switch (index)
            {
                case 0: return new[] { "portal_bay", "cluster_9" };
                case 1: return new[] { "landmark_dawnneedle", "open_roof", "flying_buttress" };
                case 2: return new[] { "stage_gauntlet", "prop_anvil", "forge_bay" };
                case 3: return new[] { "stage_glint", "stage_bed" };
                default: return new[] { "stage_tear", "portal_bay" };
            }
        }

        /// <summary>The bright moment of a built stage: its point lights swell and whatever breathes takes its breath.</summary>
        public static void Swell(int index, Transform root)
        {
            if (root == null) return;
            float swell = View(Mathf.Clamp(index, 0, Count - 1)).Swell;
            Light[] all = root.GetComponentsInChildren<Light>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].type == LightType.Point) all[i].intensity *= swell;
            for (int i = 0; i < Breaths.Count; i++)
                if (Breaths[i].Key != null) Breaths[i].Key.localScale = Vector3.Scale(Breaths[i].Key.localScale, Breaths[i].Value);
        }

        /// <summary>
        /// Builds the stage 6000 m above the city, takes the calm and the bright picture and removes every part of it again.
        /// False (and no pictures) when the stage cannot be built; fog, ambient light and the eye's opening are put back
        /// exactly as they were either way.
        /// </summary>
        public static bool Paint(int index, out RenderTexture calm, out RenderTexture bright)
        {
            calm = null;
            bright = null;
            index = Mathf.Clamp(index, 0, Count - 1);
            float began = Time.realtimeSinceStartup;
            bool fog = RenderSettings.fog;
            FogMode mode = RenderSettings.fogMode;
            Color fogColor = RenderSettings.fogColor, ambient = RenderSettings.ambientLight;
            float density = RenderSettings.fogDensity, eyeOpen = Shader.GetGlobalFloat(EyeId);
            AmbientMode ambientMode = RenderSettings.ambientMode;
            GameObject stage = new GameObject("Loading stage " + index);
            stage.transform.position = new Vector3(0f, 6000f, 0f);
            bool ok = false;
            try
            {
                if (Build(index, stage.transform))
                {
                    StageShot shot = View(index);
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogColor = shot.Fog;
                    RenderSettings.fogDensity = shot.Density;
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.ambientLight = shot.Ambient;
                    // The picture has no tone curve and no night eye: lights and glows are set for an eye of 1.
                    Shader.SetGlobalFloat(EyeId, 1f);
                    GameObject eye = new GameObject("Loading eye");
                    eye.transform.SetParent(stage.transform, false);
                    eye.transform.localPosition = shot.Eye;
                    eye.transform.localRotation = Quaternion.Euler(shot.Pitch, shot.Yaw, 0f);
                    Camera cam = eye.AddComponent<Camera>();
                    cam.enabled = false;
                    cam.fieldOfView = shot.Fov;
                    cam.nearClipPlane = 0.3f;
                    cam.farClipPlane = shot.Far;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(shot.Back.r, shot.Back.g, shot.Back.b, 1f);
                    cam.aspect = 16f / 9f;
                    Count3(stage.transform);
                    calm = Photo(cam);
                    Swell(index, stage.transform);
                    bright = Photo(cam);
                    ok = true;
                }
            }
            catch (Exception e)
            {
                Log.Warn("Loading stage " + index + ": " + e.Message);
                Drop(ref calm);
                Drop(ref bright);
                ok = false;
            }
            finally
            {
                RenderSettings.fog = fog;
                RenderSettings.fogMode = mode;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = density;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientLight = ambient;
                Shader.SetGlobalFloat(EyeId, eyeOpen);
                UnityEngine.Object.DestroyImmediate(stage);
                Clear();
            }
            LastMs = (Time.realtimeSinceStartup - began) * 1000f;
            if (ok) Log.Info("[LOAD] loading stage " + index + ": " + LastMs.ToString("0") + " ms, " + LastTriangles + " triangles, " + LastLights + " lights");
            return ok;
        }

        /// <summary>Releases a picture made by Paint.</summary>
        public static void Drop(ref RenderTexture picture)
        {
            if (picture == null) return;
            picture.Release();
            UnityEngine.Object.Destroy(picture);
            picture = null;
        }

        /// <summary>Destroys what a stage made for itself (materials, the light card) and forgets who breathes.</summary>
        private static void Clear()
        {
            for (int i = 0; i < Made.Count; i++)
                if (Made[i] != null) UnityEngine.Object.DestroyImmediate(Made[i]);
            Made.Clear();
            Own.Clear();
            Breaths.Clear();
            _disc = null;
            _card = null;
        }

        /// <summary>Gives back the small picture of a mote (call when the last loading picture has gone).</summary>
        public static void Release()
        {
            if (_dot != null) UnityEngine.Object.Destroy(_dot);
            _dot = null;
        }

        private static void Count3(Transform root)
        {
            int indices = 0;
            MeshFilter[] all = root.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < all.Length; i++)
            {
                Mesh m = all[i].sharedMesh;
                if (m == null) continue;
                for (int s = 0; s < m.subMeshCount; s++) indices += (int)m.GetIndexCount(s);
            }
            LastTriangles = indices / 3;
            LastLights = root.GetComponentsInChildren<Light>().Length;
        }

        private static RenderTexture Photo(Camera cam)
        {
            RenderTexture rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { name = "Loading picture", antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            return rt;
        }

        // ------------------------------------------------------------------ the words a stage is written in

        private static StageShot Shot(float x, float y, float z, float pitch, float yaw, float fov, float far, float fogR, float fogG, float fogB, float density, float ambR, float ambG, float ambB, float backR, float backG, float backB, float swell)
        {
            return new StageShot
            {
                Eye = new Vector3(x, y, z), Pitch = pitch, Yaw = yaw, Fov = fov, Far = far, Fog = new Color(fogR, fogG, fogB), Density = density,
                Ambient = new Color(ambR, ambG, ambB), Back = new Color(backR, backG, backB), Swell = swell
            };
        }

        /// <summary>A kit part standing upright: name, style, level of detail, place, turn in degrees, one size.</summary>
        private static Transform P(Transform t, string name, string style, int level, float x, float y, float z, float yaw, float size)
        {
            return Put(t, name, style, level, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(size, size, size));
        }

        /// <summary>A kit part standing upright with a size of its own along each axis.</summary>
        private static Transform P3(Transform t, string name, string style, int level, float x, float y, float z, float yaw, float sx, float sy, float sz)
        {
            return Put(t, name, style, level, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(sx, sy, sz));
        }

        /// <summary>A kit part that leans: pitch, yaw and roll in degrees.</summary>
        private static Transform T(Transform t, string name, string style, int level, float x, float y, float z, float pitch, float yaw, float roll, float size)
        {
            return Put(t, name, style, level, new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), new Vector3(size, size, size));
        }

        /// <summary>A leaning kit part that breathes: in the bright picture it has grown by bx, by, bz.</summary>
        private static Transform B(Transform t, string name, string style, int level, float x, float y, float z, float pitch, float yaw, float roll, float size, float bx, float by, float bz)
        {
            Transform part = T(t, name, style, level, x, y, z, pitch, yaw, roll, size);
            if (part != null) Breaths.Add(new KeyValuePair<Transform, Vector3>(part, new Vector3(bx, by, bz)));
            return part;
        }

        private static Transform Put(Transform t, string name, string style, int level, Vector3 at, Quaternion turn, Vector3 scale)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0) return null;
            level = Mathf.Clamp(level, 0, part.Levels.Length - 1);
            GameObject go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = part.Levels[level];
            string[] slots = part.Slots[level];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = Skin(name, slots[i], style);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go.transform;
        }

        /// <summary>The sun or moon of a stage: where it points (pitch down, yaw), colour, strength, with or without shadows.</summary>
        private static void Sun(Transform t, float pitch, float yaw, float r, float g, float b, float strength, bool shadows)
        {
            Light l = NewLight(t, LightType.Directional, Vector3.zero, new Color(r, g, b), strength);
            l.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        /// <summary>A point light: place, colour, strength, reach in metres.</summary>
        private static void Lamp(Transform t, float x, float y, float z, float r, float g, float b, float strength, float range)
        {
            Light l = NewLight(t, LightType.Point, new Vector3(x, y, z), new Color(r, g, b), strength);
            l.range = range;
        }

        private static Light NewLight(Transform t, LightType type, Vector3 at, Color c, float strength)
        {
            GameObject go = new GameObject("Lamp");
            go.transform.SetParent(t, false);
            go.transform.localPosition = at;
            Light l = go.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = strength;
            return l;
        }

        /// <summary>
        /// Light in the air behind the subject: a soft round card that looks at the eye, laid over the picture (never
        /// added to it, so it keeps its colour instead of burning white). Place of its middle, width, height, colour, strength.
        /// </summary>
        private static void Glow(Transform t, float x, float y, float z, float w, float h, float r, float g, float b, float a)
        {
            if (_disc == null) { _disc = Disc(); Made.Add(_disc); }
            if (_card == null) { _card = Card(); Made.Add(_card); }
            Material m = Mats.SpriteMat("Stage glow", new Color(r, g, b, a), _disc);
            if (m == null) return;
            m.renderQueue = (int)RenderQueue.Transparent;
            Made.Add(m);
            GameObject go = new GameObject("Glow");
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, h, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _card;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>Flat ground: surface slot and style, middle, and its size in tens of metres along x and z.</summary>
        private static void Floor(Transform t, string slot, string style, float x, float y, float z, float sx, float sz)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Collider c = go.GetComponent<Collider>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(sx, 1f, sz);
            Material m = LookKit.Surface("portal_bay", slot, style);
            if (m != null) go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        // ------------------------------------------------------------------ surfaces

        /// <summary>The material of one surface of a part: the kit's own where it has one, the stage's for the rest.</summary>
        private static Material Skin(string part, string slot, string style)
        {
            switch (slot)
            {
                case "steel": case "dark": case "lid": return LookKit.Surface(part, "iron", style);
                case "brass": return LookKit.Surface(part, "gild", style);
                case "coals": return LookMats.Coals(new Color(1f, 0.42f, 0.10f), 2.6f) ?? LookKit.Surface(part, "iron", style);
                case "glass": case "signal": return LookKit.Surface(part, "glow", style);
                case "hot": return Stone("hot", C(0.62f, 0.095f, 0.020f), C(0.20f, 0.018f, 0.006f), C(1.0f, 0.26f, 0.04f), 0.05f, 0.075f);
                case "pearl": return Stone("pearl", C(0.62f, 0.66f, 0.72f), C(0.22f, 0.26f, 0.36f), C(0.020f, 0.035f, 0.050f), 0.80f, 0.075f);
                case "membrane": return Stone("wing", C(0.66f, 0.50f, 0.56f), C(0.30f, 0.16f, 0.22f), C(0.030f, 0.015f, 0.020f), 0.90f, 0.075f);
                case "heart": return Stone("heart", C(0.50f, 0.82f, 0.92f), C(0.08f, 0.30f, 0.42f), C(0.20f, 0.62f, 0.80f), 0.25f, 0.075f);
                case "rift": return Stone("rift", C(0.30f, 0.05f, 0.45f), C(0.10f, 0.01f, 0.20f), C(0.80f, 0.16f, 1.0f), 0f, 0.45f);
                case "riftcore": return Stone("rift core", C(0.90f, 0.60f, 1f), C(0.60f, 0.30f, 0.90f), C(1.0f, 0.72f, 1.0f), 0f, 0.45f);
                case "crystal":
                    if (style == "amethyst") return Stone("amethyst", C(0.30f, 0.15f, 0.50f), C(0.06f, 0.02f, 0.14f), C(0.20f, 0.06f, 0.42f), 0.12f, 0.45f);
                    if (style == "dawn") return Stone("dawn quartz", C(0.80f, 0.84f, 0.96f), C(0.30f, 0.34f, 0.52f), C(0.30f, 0.26f, 0.34f), 0.35f, 6f);
                    return LookKit.Surface(part, slot, style);
                default: return LookKit.Surface(part, slot, style);
            }
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>A crystal of the stage's own (body, deep colour, inner light, cloudiness, band size), made once per stage.</summary>
        private static Material Stone(string name, Color body, Color deep, Color glow, float cloudy, float scale)
        {
            Material m;
            if (Own.TryGetValue(name, out m) && m != null) return m;
            m = LookMats.Crystal("Stage " + name, body, deep, glow, cloudy);
            if (m == null) return LookKit.Surface("stage", "crystal", "violet");
            m.SetFloat("_Scale", scale);
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            // The tear and the wing skin are thin sheets: both sides are drawn.
            if (m.HasProperty("_Cull") && (name == "rift" || name == "rift core" || name == "wing")) m.SetFloat("_Cull", 0f);
            Own[name] = m;
            Made.Add(m);
            return m;
        }

        /// <summary>A soft round light that fades to nothing at its rim.</summary>
        private static Texture2D Disc()
        {
            const int n = 96;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            Color[] c = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, d = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    c[y * n + x] = new Color(1f, 1f, 1f, Mathf.Pow(d, 1.6f));
                }
            tex.SetPixels(c);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>A card one metre square that looks along -z, towards the eye of the stage.</summary>
        private static Mesh Card()
        {
            Mesh m = new Mesh { name = "Stage card", hideFlags = HideFlags.HideAndDontSave };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.triangles = new[] { 0, 3, 2, 0, 2, 1 };
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ on the screen

        /// <summary>
        /// Draws a painted stage over the whole screen (UIKit scaled space, w by h): the calm picture, the bright one over
        /// it by the breath of the clock, the slow drift of the eye, and the motes in its light.
        /// </summary>
        public static void Draw(int index, Texture calm, Texture bright, float clock, float w, float h, float alpha)
        {
            if (calm == null || alpha <= 0f) return;
            StageShot shot = View(Mathf.Clamp(index, 0, Count - 1));
            float dx, dy, grow;
            LoadingStageRules.Drift(clock, out dx, out dy, out grow);
            float pw = Mathf.Max(w, h * 16f / 9f) * grow, ph = pw * 9f / 16f;
            Rect r = new Rect((w - pw) * 0.5f + dx * pw, (h - ph) * 0.5f + dy * ph, pw, ph);
            UIKit.Tex(r, calm, new Color(1f, 1f, 1f, alpha));
            if (bright != null) UIKit.Tex(r, bright, new Color(1f, 1f, 1f, alpha * LoadingStageRules.Breath(clock)));
            if (_dot == null) _dot = Dot();
            for (int i = 0; i < LoadingStageRules.Motes; i++)
            {
                float x, y, size, show;
                LoadingStageRules.Mote(shot.Motes, i, clock, shot.Light.x, shot.Light.y, out x, out y, out size, out show);
                if (show <= 0.01f) continue;
                float s = size * h * 2f, px = r.x + x * pw, py = r.y + y * ph;
                Color c = shot.MoteColor;
                c.a = alpha * 0.60f * show;
                UIKit.Tex(new Rect(px - s, py - s, s * 2f, s * 2f), _dot, c);
            }
        }

        private static Texture2D Dot()
        {
            const int n = 48;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            Color[] c = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, d = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    c[y * n + x] = new Color(1f, 1f, 1f, d * d * (0.55f + 0.45f * d));
                }
            tex.SetPixels(c);
            tex.Apply(false, true);
            return tex;
        }
    }
}
