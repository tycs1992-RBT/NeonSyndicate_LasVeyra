using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The title picture: while the title page shows, the camera stands still in the real city at dusk and looks from the
    /// home court towards the Dawnneedle, turning very slowly (2 degrees from end to end), with a slab of crystal, a
    /// pair of gauntlets and small crystals close to the eye in the lower left. Hold(true) starts it, Hold(false) ends it
    /// and gives camera, clock and weather back as they were. It also ends by itself when the game leaves the title.
    /// DrawName draws the game's name as cut crystal letters.
    /// </summary>
    [DefaultExecutionOrder(20000)]
    public sealed class TitleStage : MonoBehaviour
    {
        /// <summary>Where the eye stands (the brief of the sprint: by the home court) and the hour it holds.</summary>
        private static readonly Vector3 Eye = new Vector3(9f, 3f, -20f);
        private const float Dusk = 19.3f, Fov = 46f;
        private const float FrontAhead = 1.45f, FrontAside = 0.52f, FrontBelow = 0.40f;

        private static TitleStage _live;
        private static bool _debug;
        private static readonly int EyeId = Shader.PropertyToID("_LookEye");

        private float _clock, _hours, _blend;
        private Vector3 _flat = Vector3.forward;
        private float _aspect;
        private bool _frozen, _hadAtmo;
        private Weather _current, _target;
        private Vector3 _look;
        private Light _lamp;

        /// <summary>True while the title picture holds the camera.</summary>
        public static bool Active { get { return _live != null; } }

        /// <summary>Forgets everything (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            if (_live != null) Destroy(_live.gameObject);
            _live = null;
            _debug = false;
        }

        /// <summary>
        /// Starts (true) or ends (false) the title picture. Starting twice does nothing, so the title page may call it
        /// every frame. It only starts on the title page and when camera and city are there; otherwise the flyover stays.
        /// </summary>
        public static void Hold(bool on)
        {
            if (!on) { _debug = false; Release(); return; }
            if (_live != null) return;
            if (!_debug && Game.State != GameState.Title) return;
            if (Game.Cam == null || Game.Cam.Cam == null) return;
            try
            {
                GameObject go = new GameObject("Title stage");
                _live = go.AddComponent<TitleStage>();
                _live.Begin();
            }
            catch (System.Exception e)
            {
                Log.Warn("Title stage: " + e.Message);
                Release();
            }
        }

        /// <summary>The same for a look from the debug menu: it also holds outside the title page until switched off.</summary>
        public static void DebugHold(bool on)
        {
            _debug = on;
            if (on) Hold(true);
            else Release();
        }

        private static void Release()
        {
            if (_live == null) return;
            TitleStage was = _live;
            _live = null;
            was.End();
            Destroy(was.gameObject);
        }

        private void Begin()
        {
            // The Dawnneedle when the landmarks stand; north over the court otherwise.
            Vector3 needle = LookLandmarks.Ready ? LookLandmarks.At(0) : Vector3.zero;
            Vector3 flat = new Vector3(needle.x - Eye.x, 0f, needle.z - Eye.z);
            if (flat.sqrMagnitude < 100f) flat = new Vector3(0f, 0f, 1f);
            flat.Normalize();
            _look = (flat + new Vector3(0f, 0.16f, 0f)).normalized;
            Atmosphere atmo = Game.Atmo;
            _hadAtmo = atmo != null;
            if (atmo != null)
            {
                _hours = atmo.Hours;
                _frozen = atmo.Frozen;
                _current = atmo.Current;
                _target = atmo.Target;
                _blend = atmo.WeatherBlend;
                atmo.SetTime(Dusk);
                atmo.Frozen = true;
                atmo.SetWeather(Weather.Clear, true);
            }
            Front(flat);
            Aim();
        }

        /// <summary>
        /// Gives everything back. A value somebody else has changed in the meantime (a loaded save sets its own hour
        /// and weather) is left alone: only what still stands as the title set it goes back to what it was before.
        /// </summary>
        private void End()
        {
            Atmosphere atmo = Game.Atmo;
            if (_hadAtmo && atmo != null)
            {
                bool ours = atmo.Frozen && Mathf.Abs(atmo.Hours - Dusk) < 0.001f;
                if (ours) atmo.SetTime(_hours);
                if (atmo.Frozen) atmo.Frozen = _frozen;
                if (ours && atmo.Current == Weather.Clear && atmo.Target == Weather.Clear)
                {
                    atmo.Current = _current;
                    atmo.Target = _target;
                    atmo.WeatherBlend = _blend;
                }
            }
            if (Game.Cam != null) Game.Cam.ClearCinematic();
        }

        private void Update()
        {
            _clock += Mathf.Min(Time.unscaledDeltaTime, 0.12f);
            if (_live != this) { Destroy(gameObject); return; }
            if (!_debug && Game.State != GameState.Title) Release();
        }

        private void LateUpdate()
        {
            if (_live == this) Aim();
        }

        private void OnDestroy()
        {
            // Destroyed from outside (a scene change): still give everything back.
            if (_live == this) { _live = null; End(); }
        }

        /// <summary>Puts the camera on its place, a little turned by the clock. Also when the game is paused.</summary>
        private void Aim()
        {
            PlayerCamera cam = Game.Cam;
            if (cam == null || cam.Cam == null) return;
            float yaw, pitch;
            TitleLetters.Sway(_clock, out yaw, out pitch);
            Vector3 dir = Quaternion.AngleAxis(yaw, Vector3.up) * _look;
            dir.y += Mathf.Tan(pitch * Mathf.Deg2Rad);
            dir.Normalize();
            cam.SetCinematic(Eye, Eye + dir * 100f, Fov);
            Transform t = cam.Cam.transform;
            t.position = Eye;
            t.rotation = Quaternion.LookRotation(dir, Vector3.up);
            cam.Cam.fieldOfView = Fov;
            Side(cam.Cam.aspect);
            // The lamp over the gauntlets goes down as the eye opens to the night (the share of a lit body).
            if (_lamp != null) _lamp.intensity = 1.6f * Mathf.Lerp(1f, 1f / Mathf.Max(1f, Shader.GetGlobalFloat(EyeId)), 0.45f);
        }

        /// <summary>Keeps the near front in the right part of the picture whatever the shape of the window is.</summary>
        private void Side(float aspect)
        {
            if (Mathf.Abs(aspect - _aspect) < 0.005f) return;
            _aspect = aspect;
            float half = FrontAhead * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Mathf.Clamp(aspect, 1.2f, 2.4f);
            transform.position = Eye + _flat * FrontAhead + Vector3.Cross(Vector3.up, _flat) * (half * FrontAside) - Vector3.up * FrontBelow;
        }

        /// <summary>
        /// The near front, large in the right part of the picture beside the menu: a slab of crystal with a pair of gauntlets and small
        /// crystals on it. Children of this object, so they go when the title picture goes. A missing part is left out.
        /// </summary>
        private void Front(Vector3 flat)
        {
            if (!LookKit.On) return;
            Transform root = transform;
            _flat = flat;
            root.rotation = Quaternion.LookRotation(flat, Vector3.up);
            Side(Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam.aspect : 1.78f);
            Put(root, "stage_bed", "violet", new Vector3(0f, 0f, 0f), new Vector3(0f, 25f, 0f), 0.85f);
            Put(root, "stage_gauntlet", "violet", new Vector3(-0.16f, 0f, -0.10f), new Vector3(-4f, 12f, 9f), 0.95f);
            Put(root, "stage_gauntlet", "violet", new Vector3(0.24f, 0f, 0.02f), new Vector3(-4f, -16f, -9f), 0.95f).localScale = new Vector3(-0.95f, 0.95f, 0.95f);
            Put(root, "cluster_1", "violet", new Vector3(-0.62f, 0f, 0.30f), new Vector3(0f, 40f, 0f), 0.62f);
            Put(root, "cluster_3", "storm", new Vector3(0.66f, 0f, 0.42f), new Vector3(0f, 150f, 0f), 0.44f);
            GameObject go = new GameObject("Title lamp");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0.05f, 0.75f, -0.55f);
            _lamp = go.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.color = new Color(0.72f, 0.50f, 1f);
            _lamp.range = 2.4f;
            _lamp.intensity = 1.6f;
            _lamp.shadows = LightShadows.None;
        }

        private static Transform Put(Transform root, string name, string style, Vector3 at, Vector3 turn, float size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(turn);
            go.transform.localScale = new Vector3(size, size, size);
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0) return go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = part.Levels[0];
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = Skin(name, slots[i], style);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go.transform;
        }

        /// <summary>Kit surfaces only (they are shared and stay): the gem is ember crystal, bands are gilded iron.</summary>
        private static Material Skin(string part, string slot, string style)
        {
            switch (slot)
            {
                case "hot": return LookKit.Surface(part, "crystal", "ember");
                case "steel": case "dark": return LookKit.Surface(part, "iron", style);
                case "brass": return LookKit.Surface(part, "gild", style);
                default: return LookKit.Surface(part, slot, style);
            }
        }

        // ------------------------------------------------------------------ the name

        /// <summary>
        /// The game's name as cut crystal letters (UIKit scaled space, top edge at y), the place under it between two
        /// gold lines. Stands where UIHead.GameTitle stood, so the menu under it keeps its place.
        /// </summary>
        public static void DrawName(float width, float y, float alpha)
        {
            if (alpha <= 0f || Event.current == null || Event.current.type != EventType.Repaint) return;
            float clock = Time.unscaledTime;
            const float high = 104f, gap = 1.15f, small = 30f, smallGap = 2.6f;
            float w1 = TitleLetters.LineWidth(TitleLetters.Name, high, gap), w2 = TitleLetters.LineWidth(TitleLetters.Place, small, smallGap);
            // Four passes, so no letter lies over the light of its neighbour: shadow, dark edge, body, lit facet.
            for (int pass = 0; pass < 4; pass++) Line(TitleLetters.Name, (width - w1) * 0.5f, y + 8f, high, gap, 15f, pass, clock, alpha, false);
            for (int pass = 0; pass < 4; pass++) Line(TitleLetters.Place, (width - w2) * 0.5f, y + 138f, small, smallGap, 5f, pass, clock, alpha, true);
            Color line = new Color(0.86f, 0.68f, 0.38f, 0.75f * alpha);
            UIKit.Rect(new Rect(width * 0.5f - w2 * 0.5f - 244f, y + 152f, 210f, 2f), line);
            UIKit.Rect(new Rect(width * 0.5f + w2 * 0.5f + 34f, y + 152f, 210f, 2f), line);
        }

        private static void Line(string text, float x, float y, float high, float gap, float thick, int pass, float clock, float alpha, bool pale)
        {
            float unit = high / TitleLetters.Rows;
            for (int i = 0; i < text.Length; i++)
            {
                float[] s = TitleLetters.Strokes(text[i]);
                for (int k = 0; k + 3 < s.Length; k += 4)
                    Stroke(new Vector2(x + s[k] * unit, y + s[k + 1] * unit), new Vector2(x + s[k + 2] * unit, y + s[k + 3] * unit), thick, pass, clock, alpha, pale);
                x += (TitleLetters.Wide(text[i]) + gap) * unit;
            }
        }

        /// <summary>One stroke as a cut crystal bar with pointed ends: pass 0 shadow, 1 dark edge, 2 body, 3 lit facet.</summary>
        private static void Stroke(Vector2 a, Vector2 b, float thick, int pass, float clock, float alpha, bool pale)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, lit = TitleLetters.Facet(d.x, d.y);
            // A slow glint wanders through the letters from left to right.
            float glint = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 0.45f - (a.x + b.x) * 0.0022f)), 6f);
            Color body = pale ? new Color(0.62f, 0.52f, 0.90f) : Color.Lerp(new Color(0.30f, 0.15f, 0.62f), new Color(0.62f, 0.40f, 0.98f), lit);
            Color facet = Color.Lerp(pale ? new Color(0.90f, 0.86f, 1f) : new Color(0.80f, 0.68f, 1f), Color.white, glint * 0.8f);
            Matrix4x4 old = GUI.matrix;
            Vector2 at = pass == 0 ? a + new Vector2(3f, 5f) : a;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);
            float h = thick * 0.5f;
            switch (pass)
            {
                case 0: Bar(-h, len + h, thick + 4f, new Color(0f, 0f, 0f, 0.55f * alpha)); break;
                case 1: Bar(-h - 2.5f, len + h + 2.5f, thick + 5f, new Color(0.10f, 0.04f, 0.22f, alpha)); break;
                case 2: Bar(-h, len + h, thick, new Color(body.r, body.g, body.b, alpha)); break;
                default:
                    // The upper half of the bar is the facet that catches the light; a thin bright line is its edge.
                    UIKit.Rect(new Rect(0f, -h, len, h * 0.9f), new Color(facet.r, facet.g, facet.b, (0.30f + 0.45f * lit) * alpha));
                    UIKit.Rect(new Rect(0f, -h * 0.12f, len, Mathf.Max(1.5f, thick * 0.10f)), new Color(1f, 0.96f, 1f, (0.35f + 0.5f * glint) * alpha));
                    break;
            }
            GUI.matrix = old;
        }

        /// <summary>A bar along x from x0 to x1 with a point (a square on its corner) at each end, in the turned space of a stroke.</summary>
        private static void Bar(float x0, float x1, float thick, Color c)
        {
            float h = thick * 0.5f;
            UIKit.Rect(new Rect(x0 + h, -h, Mathf.Max(0f, x1 - x0 - thick), thick), c);
            Matrix4x4 m = GUI.matrix;
            float side = thick * 0.7071f;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(x0 + h, 0f, 0f), Quaternion.Euler(0f, 0f, 45f), Vector3.one);
            UIKit.Rect(new Rect(-side * 0.5f, -side * 0.5f, side, side), c);
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(x1 - h, 0f, 0f), Quaternion.Euler(0f, 0f, 45f), Vector3.one);
            UIKit.Rect(new Rect(-side * 0.5f, -side * 0.5f, side, side), c);
            GUI.matrix = m;
        }
    }
}
