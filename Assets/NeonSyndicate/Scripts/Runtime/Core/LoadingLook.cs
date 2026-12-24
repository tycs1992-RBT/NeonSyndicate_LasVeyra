using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The picture a player sees while Las Veyra is being built: one of the five stages of LoadingStages (by the day), or,
    /// when a part of it is missing, a gothic hall with a great crystal, made once from the
    /// game's own building parts in the first moment of the start, then drawn as a still with breathing light, drifting
    /// motes, a gold bar and one useful hint at a time. When something goes wrong the plain page of GameRoot shows instead.
    /// It also measures how long each part of the start takes (one line in the log).
    /// </summary>
    public sealed class LoadingLook : MonoBehaviour
    {
        private const float FadeOut = 0.9f;

        private RenderTexture _calm, _bright;
        private bool _tried, _done;
        /// <summary>Which of the five stages was painted; -1 while the plain hall (or nothing) shows.</summary>
        private int _stage = -1;
        private float _clock, _endAt = -1f;
        private string _status = "";
        private float _statusAt;
        private readonly List<KeyValuePair<string, float>> _took = new List<KeyValuePair<string, float>>();
        private Texture2D _shade, _dot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!Application.isPlaying) return;
            GameObject go = new GameObject("Loading picture");
            DontDestroyOnLoad(go);
            go.AddComponent<LoadingLook>();
        }

        private void Update()
        {
            _clock += Mathf.Min(Time.unscaledDeltaTime, 0.12f);
            GameRoot root = Game.Root;
            if (root == null) return;
            if (!_tried)
            {
                _tried = true;
                try
                {
                    // Today's stage; when a part of it is missing, the plain hall as before.
                    _stage = LoadingStages.Today();
                    if (!LoadingStages.Paint(_stage, out _calm, out _bright)) { _stage = -1; Paint(); }
                }
                catch (Exception e) { Log.Warn("Loading picture: " + e.Message); _stage = -1; Drop(); }
            }
            Measure(root);
            if (!root.Booting && _endAt < 0f)
            {
                _endAt = _clock;
                Report();
            }
            if (_endAt >= 0f && _clock > _endAt + FadeOut && !_done)
            {
                _done = true;
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            Drop();
            if (_shade != null) Destroy(_shade);
            if (_dot != null) Destroy(_dot);
            LoadingStages.Release();
        }

        private void Drop()
        {
            if (_calm != null) { _calm.Release(); Destroy(_calm); _calm = null; }
            if (_bright != null) { _bright.Release(); Destroy(_bright); _bright = null; }
        }

        // ------------------------------------------------------------------ how long it takes

        private void Measure(GameRoot root)
        {
            string now = root.LoadStatus ?? "";
            int cut = now.IndexOf(" (", StringComparison.Ordinal);
            if (cut > 0) now = now.Substring(0, cut);
            if (now == _status) return;
            float t = Time.realtimeSinceStartup;
            if (_status.Length > 0) _took.Add(new KeyValuePair<string, float>(_status, t - _statusAt));
            _status = now;
            _statusAt = t;
        }

        private void Report()
        {
            StringBuilder sb = new StringBuilder("[LOAD] seconds per part of the start:");
            for (int i = 0; i < _took.Count; i++)
                if (_took[i].Value >= 0.3f) sb.Append(' ').Append(_took[i].Key).Append(' ').Append(_took[i].Value.ToString("0.0")).Append(';');
            Log.Info(sb.ToString());
        }

        // ------------------------------------------------------------------ the picture

        /// <summary>Builds the hall far above the city, takes two pictures of it (calm and bright) and removes it again.</summary>
        private void Paint()
        {
            if (!LookKit.On || LookKit.Get("portal_bay") == null || LookKit.Get("cluster_5") == null) return;
            bool fog = RenderSettings.fog;
            FogMode mode = RenderSettings.fogMode;
            Color fogColor = RenderSettings.fogColor, ambient = RenderSettings.ambientLight;
            float density = RenderSettings.fogDensity;
            AmbientMode ambientMode = RenderSettings.ambientMode;
            GameObject stage = new GameObject("Loading stage");
            stage.transform.position = new Vector3(0f, 6000f, 0f);
            try
            {
                Transform t = stage.transform;
                // The hall: three doorways one behind the other, with vaults between them.
                for (int i = 0; i < 4; i++) Part(t, "portal_bay", "dark", new Vector3(0f, 0f, i * 9f), 0f, Vector3.one);
                for (int i = 0; i < 3; i++) Part(t, "ribbed_vault", "dark", new Vector3(0f, 0f, 4.5f + i * 9f), 0f, new Vector3(1f, 1f, 1.8f));
                Floor(t);
                // The great crystal, and one small crystal for each family at the doorposts.
                Part(t, "cluster_5", "violet", new Vector3(0f, 0f, 12f), 24f, Vector3.one * 7.2f);
                Part(t, "cluster_3", "violet", new Vector3(-2.7f, 0f, 9.4f), 80f, Vector3.one * 2.3f);
                Part(t, "cluster_7", "violet", new Vector3(2.9f, 0f, 9.8f), 200f, Vector3.one * 2.6f);
                Part(t, "cluster_1", "ember", new Vector3(-7.0f, 0f, -3.6f), 20f, Vector3.one * 2.9f);
                Part(t, "cluster_2", "storm", new Vector3(-9.6f, 0f, -1.6f), 140f, Vector3.one * 3.8f);
                Part(t, "cluster_9", "glass", new Vector3(7.1f, 0f, -3.4f), 200f, Vector3.one * 2.8f);
                Part(t, "cluster_7", "void", new Vector3(9.7f, 0f, -1.8f), 60f, Vector3.one * 3.9f);
                Light moon = Lamp(t, LightType.Directional, Vector3.zero, new Color(0.62f, 0.70f, 1f), 0.75f, 0f);
                moon.transform.rotation = Quaternion.Euler(38f, 28f, 0f);
                moon.shadows = LightShadows.Soft;
                Lamp(t, LightType.Point, new Vector3(0f, 4.4f, 8.2f), new Color(0.66f, 0.40f, 1f), 46f, 19f);
                Lamp(t, LightType.Point, new Vector3(0f, 6f, 30f), new Color(1f, 0.70f, 0.42f), 90f, 30f);
                Lamp(t, LightType.Point, new Vector3(-7.6f, 2.2f, -5.2f), new Color(1f, 0.52f, 0.20f), 9f, 9f);
                Lamp(t, LightType.Point, new Vector3(7.8f, 2.2f, -5.2f), new Color(0.50f, 0.84f, 1f), 9f, 9f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.085f, 0.060f, 0.140f);
                RenderSettings.fogDensity = 0.019f;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.115f, 0.110f, 0.170f);
                GameObject eye = new GameObject("Loading eye");
                eye.transform.SetParent(t, false);
                eye.transform.localPosition = new Vector3(0f, 2.0f, -19.5f);
                eye.transform.localRotation = Quaternion.Euler(-6.5f, 0f, 0f);
                Camera cam = eye.AddComponent<Camera>();
                cam.enabled = false;
                cam.fieldOfView = 44f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 90f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.045f, 0.032f, 0.080f, 1f);
                cam.aspect = 16f / 9f;
                _calm = Shoot(cam);
                // The bright one: the crystals and the light behind them swell.
                Light[] all = stage.GetComponentsInChildren<Light>();
                for (int i = 0; i < all.Length; i++) if (all[i].type == LightType.Point) all[i].intensity *= 1.9f;
                _bright = Shoot(cam);
            }
            finally
            {
                RenderSettings.fog = fog;
                RenderSettings.fogMode = mode;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = density;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientLight = ambient;
                DestroyImmediate(stage);
            }
        }

        private static RenderTexture Shoot(Camera cam)
        {
            RenderTexture rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { name = "Loading picture", antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            return rt;
        }

        private static Light Lamp(Transform t, LightType type, Vector3 at, Color c, float strength, float range)
        {
            GameObject go = new GameObject("Lamp");
            go.transform.SetParent(t, false);
            go.transform.localPosition = at;
            Light l = go.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = strength;
            if (range > 0f) l.range = range;
            return l;
        }

        private static void Part(Transform t, string name, string style, Vector3 at, float yaw, Vector3 scale)
        {
            LookPart part = LookKit.Get(name);
            if (part == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(t, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = part.Levels[0];
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = LookKit.Surface(name, slots[i], style);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        private static void Floor(Transform t)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Collider c = go.GetComponent<Collider>();
            if (c != null) DestroyImmediate(c);
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(0f, 0f, 14f);
            go.transform.localScale = new Vector3(6f, 1f, 8f);
            Material m = LookKit.Surface("portal_bay", "stone", "dark");
            if (m != null) go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            // Set for every event: Unity sorts by the depth of the event before this one.
            GUI.depth = -120;
            GameRoot root = Game.Root;
            if (root == null || Event.current.type != EventType.Repaint) return;
            if (root.LoadTrouble) return;
            float alpha = _endAt < 0f ? 1f : 1f - Mathf.Clamp01((_clock - _endAt) / FadeOut);
            if (alpha <= 0f) return;
            UIKit.BeginScaled();
            float w = UIKit.Width, h = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, w, h), new Color(0.020f, 0.015f, 0.035f, alpha));
            if (_calm != null && _stage >= 0)
            {
                // One of the five stages: its own drift, breath and motes.
                LoadingStages.Draw(_stage, _calm, _bright, _clock, w, h, alpha);
            }
            else if (_calm != null)
            {
                // A very slow walk toward the crystal, and light that breathes.
                float near = 1.02f + 0.0011f * Mathf.Min(_clock, 90f), pw = Mathf.Max(w, h * 16f / 9f) * near, ph = pw * 9f / 16f;
                Rect r = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
                UIKit.Tex(r, _calm, new Color(1f, 1f, 1f, alpha));
                if (_bright != null) UIKit.Tex(r, _bright, new Color(1f, 1f, 1f, alpha * (0.35f + 0.35f * Mathf.Sin(_clock * 0.9f))));
            }
            // Dark edges above and below keep the words readable.
            if (_shade == null) _shade = Shade();
            if (_dot == null) _dot = Dot();
            // A stage keeps its sky: the upper edge is lighter and shorter there, the foot a little darker for the hint.
            bool staged = _stage >= 0;
            GUI.color = new Color(0f, 0f, 0f, (staged ? 0.82f : 0.80f) * alpha);
            GUI.DrawTexture(new Rect(0f, h * 0.56f, w, h * 0.44f), _shade);
            GUI.color = new Color(0f, 0f, 0f, (staged ? 0.62f : 0.80f) * alpha);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, w, h * (staged ? 0.34f : 0.40f)), _shade, new Rect(0f, 1f, 1f, -1f));
            GUI.color = Color.white;
            if (!staged) Motes(w, h, alpha);
            UIHead.GameTitle(w, h * 0.085f, alpha);
            Bar(root, _dot, w, h, alpha);
            Tip(w, h, alpha);
        }

        private static void Bar(GameRoot root, Texture2D dot, float w, float h, float alpha)
        {
            Rect bar = new Rect(w * 0.24f, h * 0.895f, w * 0.52f, 6f);
            float p = Mathf.Clamp01(root.LoadProgress);
            UIKit.Rect(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), new Color(0f, 0f, 0f, 0.55f * alpha));
            UIKit.Rect(bar, new Color(1f, 0.9f, 0.7f, 0.12f * alpha));
            UIKit.Rect(new Rect(bar.x, bar.y, bar.width * p, bar.height), new Color(0.93f, 0.72f, 0.36f, alpha));
            // A small lit crystal rides at the end of the bar.
            Matrix4x4 old = GUI.matrix;
            Vector2 at = new Vector2(bar.x + bar.width * p, bar.y + bar.height * 0.5f);
            UIKit.Tex(new Rect(at.x - 26f, at.y - 26f, 52f, 52f), dot, new Color(0.70f, 0.45f, 1f, 0.55f * alpha));
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, 45f), Vector3.one);
            UIKit.Rect(new Rect(-8f, -8f, 16f, 16f), new Color(0.98f, 0.93f, 1f, alpha));
            UIKit.Rect(new Rect(-5.5f, -5.5f, 11f, 11f), new Color(0.62f, 0.36f, 1f, alpha));
            GUI.matrix = old;
            string status = root.LoadStatus ?? "";
            UIKit.Text(new Rect(bar.x, bar.yMax + 12f, bar.width * 0.8f, 30f), status, 20, new Color(0.86f, 0.82f, 0.92f, 0.9f * alpha), TextAnchor.UpperLeft);
            UIKit.Text(new Rect(bar.x + bar.width * 0.6f, bar.yMax + 12f, bar.width * 0.4f, 30f), Mathf.RoundToInt(p * 100f) + "%", 20, new Color(0.93f, 0.78f, 0.50f, alpha), TextAnchor.UpperRight);
        }

        private void Tip(float w, float h, float alpha)
        {
            int i = LoadingTips.At(DateTime.Now.DayOfYear, _clock);
            float a = alpha * LoadingTips.Fade(_clock);
            UIKit.Text(new Rect(w * 0.15f, h * 0.765f, w * 0.7f, 34f), LoadingTips.Heads[i], 25, new Color(0.95f, 0.76f, 0.42f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(w * 0.18f, h * 0.765f + 36f, w * 0.64f, 62f), LoadingTips.Texts[i], 23, new Color(0.94f, 0.93f, 0.97f, a), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
        }

        private void Motes(float w, float h, float alpha)
        {
            for (int i = 0; i < 26; i++)
            {
                float seed = i * 0.6180340f % 1f, speed = 0.010f + 0.014f * (i * 0.377f % 1f), life = (_clock * speed + seed) % 1f;
                float x = w * (0.28f + 0.44f * (i * 0.7548777f % 1f)) + Mathf.Sin(_clock * 0.35f + i * 1.7f) * 26f, y = h * (0.80f - 0.55f * life), size = 7f + 9f * (i * 0.569f % 1f);
                UIKit.Tex(new Rect(x - size, y - size, size * 2f, size * 2f), _dot, new Color(0.80f, 0.62f, 1f, alpha * 0.55f * Mathf.Sin(life * Mathf.PI)));
            }
        }

        /// <summary>A soft round light.</summary>
        private static Texture2D Dot()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            Color[] c = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, d = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    c[y * n + x] = new Color(1f, 1f, 1f, d * d * (0.55f + 0.45f * d));
                }
            t.SetPixels(c);
            t.Apply(false, true);
            return t;
        }

        /// <summary>Clear at the top, dark at the foot.</summary>
        private static Texture2D Shade()
        {
            Texture2D t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 64; y++)
            {
                float v = 1f - y / 63f;
                t.SetPixel(0, y, new Color(1f, 1f, 1f, v * v * (3f - 2f * v)));
            }
            t.Apply(false, true);
            return t;
        }
    }
}
