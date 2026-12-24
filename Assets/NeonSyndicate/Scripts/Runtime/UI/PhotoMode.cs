using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The photo mode of the phone camera: time stops, the camera flies freely within 12 m of Malik (never through walls),
    /// zooms, and four light looks can be put on him. Pictures go to the same folder as the plain camera's. The keys are
    /// shown on screen and are never in the picture.
    /// </summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        private const float Reach = 12f;
        private const float Skin = 0.22f;
        private static readonly string[] Looks = { "As it is", "Warm evening", "Cold moon", "Neon street", "Crystal glow" };
        private bool _open, _still, _close, _hints, _hudWas;
        private int _openFrame, _quietUntil, _look, _taken;
        private float _yaw, _pitch, _fov;
        private Vector3 _pos;
        private Light _a, _b;

        /// <summary>True while the photo mode has the screen.</summary>
        public bool IsOpen { get { return _open; } }

        /// <summary>Starts at the place of the game camera. False in menus, scenes and when nobody plays.</summary>
        public bool Open()
        {
            PlayerCamera cam = Game.Cam;
            if (_open || cam == null || cam.Cam == null || Game.Player == null || Game.Player.IsDead || Game.State != GameState.Playing || cam.InCinematic) return false;
            if ((Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen)) return false;
            Transform t = cam.Cam.transform;
            Vector3 chest = Game.Player.ChestPosition;
            Vector3 away = t.position - chest;
            if (away.sqrMagnitude < 0.8f) away = -cam.FlatForward * 2.5f + Vector3.up * 0.5f;
            _pos = Sweep(chest, chest + Vector3.ClampMagnitude(away, Reach - 0.5f));
            Vector3 look = chest - _pos;
            if (look.sqrMagnitude < 0.01f) look = cam.FlatForward;
            Vector3 e = Quaternion.LookRotation(look.normalized, Vector3.up).eulerAngles;
            _yaw = e.y;
            _pitch = Mathf.DeltaAngle(0f, e.x);
            _fov = Mathf.Clamp(cam.Cam.fieldOfView, 25f, 70f);
            _open = true;
            _still = false;
            _close = false;
            _hints = true;
            _look = 0;
            _taken = 0;
            _openFrame = Time.frameCount;
            _hudWas = Game.Hud != null && Game.Hud.Hidden;
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(true);
            // The camera shows Malik himself (not the first person hands) for two frames before time stops.
            cam.SetCinematic(_pos, chest, _fov);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneOpen, 0.5f);
            return true;
        }

        private void Update()
        {
            if (!_open) return;
            if (Game.State == GameState.Title || Game.State == GameState.Loading || Game.Player == null || Game.Cam == null)
            {
                Silent();
                return;
            }
            if (!_still)
            {
                if (Time.frameCount < _openFrame + 2) return;
                _still = true;
                GameTime.SetPaused(true);
                Game.State = GameState.Paused;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Turn(dt);
            Fly(dt);
            float zoom = -GInput.Scroll * 5f;
            if (Pad.Held(PadButton.DUp) || GInput.Held(KeyCode.UpArrow)) zoom -= 28f * dt;
            if (Pad.Held(PadButton.DDown) || GInput.Held(KeyCode.DownArrow)) zoom += 28f * dt;
            _fov = Mathf.Clamp(_fov + zoom, 14f, 80f);
            if (Pad.Down(PadButton.DRight) || GInput.Down(KeyCode.RightArrow)) SetLook(_look + 1);
            if (Pad.Down(PadButton.DLeft) || GInput.Down(KeyCode.LeftArrow)) SetLook(_look + Looks.Length - 1);
            if (Pad.Down(PadButton.North) || GInput.Down(KeyCode.Tab)) _hints = !_hints;
            if (GInput.UiConfirm || GInput.MouseDown(0))
            {
                _quietUntil = Time.frameCount + 1;
                _taken++;
                Phone.TakePhoto();
            }
            if (!Act.Pause && !GInput.UiBack) return;
            Pad.Consume(PadButton.East);
            _close = true;
        }

        private void Turn(float dt)
        {
            Vector2 raw = GInput.RawMouseDelta;
            float slow = Mathf.Clamp(_fov / 55f, 0.3f, 1f);
            float x = raw.x * Settings.MouseSensitivity, y = raw.y * Settings.MouseSensitivity * (Settings.InvertY ? -1f : 1f);
            Vector2 stick = Pad.RightStick;
            if (stick.sqrMagnitude > 0.0001f)
            {
                Vector2 c = Pad.Curve(stick, 1.7f);
                x += c.x * Settings.PadLookSpeed * 0.7f * dt;
                y += c.y * Settings.PadLookSpeed * 0.5f * dt * (Settings.PadInvertY ? -1f : 1f);
            }
            _yaw += x * slow;
            _pitch = Mathf.Clamp(_pitch - y * slow, -85f, 85f);
        }

        private void Fly(float dt)
        {
            Vector3 m = new Vector3(Pad.LeftStick.x, Pad.RightTrigger - Pad.LeftTrigger, Pad.LeftStick.y);
            if (GInput.Held(Keys.Forward)) m.z += 1f;
            if (GInput.Held(Keys.Back)) m.z -= 1f;
            if (GInput.Held(Keys.Right)) m.x += 1f;
            if (GInput.Held(Keys.Left)) m.x -= 1f;
            if (GInput.Held(Keys.Jump)) m.y += 1f;
            if (GInput.Held(Keys.Crouch)) m.y -= 1f;
            if (m.sqrMagnitude < 0.0025f) return;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 step = (rot * new Vector3(m.x, 0f, m.z) + Vector3.up * m.y) * (GInput.Held(Keys.Sprint) ? 6f : 2.6f) * dt;
            Vector3 chest = Game.Player.ChestPosition;
            Vector3 want = chest + Vector3.ClampMagnitude(_pos + step - chest, Reach);
            // Not inside Malik himself.
            Vector3 off = want - chest;
            if (off.sqrMagnitude < 0.25f) want = chest + (off.sqrMagnitude > 0.0001f ? off.normalized : Vector3.back) * 0.5f;
            _pos = Sweep(_pos, want);
        }

        /// <summary>Moves a small ball from one point toward another and stops, or slides, at the first wall.</summary>
        private static Vector3 Sweep(Vector3 from, Vector3 to)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3 d = to - from;
                float len = d.magnitude;
                if (len < 0.0005f) return from;
                RaycastHit hit;
                if (!Physics.SphereCast(from, Skin, d / len, out hit, len + 0.03f, Layers.CameraMask, QueryTriggerInteraction.Ignore)) return to;
                Vector3 at = from + d / len * Mathf.Max(0f, hit.distance - 0.03f);
                Vector3 rest = to - at;
                to = at + (rest - hit.normal * Vector3.Dot(rest, hit.normal));
                from = at;
            }
            return from;
        }

        private void LateUpdate()
        {
            if (!_open) return;
            if (_close) { Close(); return; }
            if (!_still || Game.Cam == null || Game.Cam.Cam == null) return;
            if (Game.Hud != null) Game.Hud.Hidden = true;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Game.Cam.PlacePhoto(_pos, rot, _fov, Game.Player != null ? Game.Player.ChestPosition : _pos + rot * Vector3.forward * 3f);
            PlaceLights();
        }

        // ------------------------------------------------------------------ light looks

        private void SetLook(int i)
        {
            _look = i % Looks.Length;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.4f, 1.2f);
            if (_a == null) { _a = NewLight("Photo light A"); _b = NewLight("Photo light B"); }
            _a.enabled = _b.enabled = _look > 0;
        }

        private Light NewLight(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.range = 8f;
            l.enabled = false;
            return l;
        }

        private void PlaceLights()
        {
            if (_look == 0 || _a == null) return;
            Vector3 chest = Game.Player.ChestPosition;
            Vector3 toCam = MathUtil.Flat(_pos - chest);
            toCam = toCam.sqrMagnitude > 0.01f ? toCam.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(toCam, Vector3.up);
            switch (_look)
            {
                case 1:
                    Put(_a, chest + toCam * 1.6f - right * 1.8f + Vector3.up * 1.1f, new Color(1f, 0.72f, 0.42f), 2.6f);
                    Put(_b, chest - toCam * 1.8f + right * 1.6f + Vector3.up * 0.8f, new Color(1f, 0.45f, 0.25f), 1.4f);
                    break;
                case 2:
                    Put(_a, chest - toCam * 2f + right * 0.9f + Vector3.up * 1.8f, new Color(0.5f, 0.7f, 1f), 3.2f);
                    Put(_b, chest + toCam * 2.4f + right * 1.6f + Vector3.up * 0.4f, new Color(0.35f, 0.45f, 0.75f), 0.8f);
                    break;
                case 3:
                    Put(_a, chest + toCam * 1.1f - right * 2f + Vector3.up * 0.5f, new Color(1f, 0.2f, 0.65f), 2.6f);
                    Put(_b, chest + toCam * 1.1f + right * 2f + Vector3.up * 0.7f, new Color(0.15f, 0.85f, 1f), 2.6f);
                    break;
                default:
                    Put(_a, chest + toCam * 1.2f - Vector3.up * 0.9f, new Color(0.62f, 0.35f, 1f), 2.4f);
                    Put(_b, chest - toCam * 1.6f + Vector3.up * 1.6f, new Color(0.4f, 1f, 0.9f), 1.8f);
                    break;
            }
        }

        private static void Put(Light l, Vector3 at, Color c, float strength)
        {
            l.transform.position = at;
            l.color = c;
            l.intensity = strength;
        }

        // ------------------------------------------------------------------ leaving

        private void Close()
        {
            bool paused = _still;
            Silent();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            if (paused) GameTime.SetPaused(false);
            if (paused && Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
        }

        /// <summary>Gives back the camera, the screen and the lights without touching time or input.</summary>
        private void Silent()
        {
            _open = false;
            _still = false;
            _close = false;
            if (_a != null) _a.enabled = false;
            if (_b != null) _b.enabled = false;
            if (Game.Hud != null) Game.Hud.Hidden = _hudWas;
            if (Game.Cam != null) Game.Cam.ClearCinematic();
        }

        // ------------------------------------------------------------------ the keys on screen

        private void OnGUI()
        {
            if (!_open || !_hints || Time.frameCount <= _quietUntil) return;
            try { Draw(); }
            catch (Exception e)
            {
                Log.Exception("Photo mode", e);
                _close = true;
            }
        }

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float w = UIKit.Width, h = UIKit.Height;
            bool pad = Pad.Connected && Pad.LastUsed;
            string keys = pad
                ? "Left stick: move    " + Pad.Tag(PadButton.RT) + " " + Pad.Tag(PadButton.LT) + ": up, down    Right stick: look    D-pad up, down: zoom    D-pad left, right: light"
                : "W A S D: move    Space, Ctrl: up, down    Shift: faster    Mouse: look    Wheel: zoom    Left, right arrow: light";
            string more = pad
                ? Pad.Tag(PadButton.South) + ": take the picture    " + Pad.Tag(PadButton.North) + ": hide this text    " + Pad.Tag(PadButton.East) + ": back to the game"
                : "Enter or click: take the picture    Tab: hide this text    Backspace: back to the game";
            UIKit.Rect(new Rect(0f, h - 104f, w, 104f), new Color(0f, 0f, 0f, 0.5f));
            UIKit.Text(new Rect(30f, h - 96f, w - 60f, 28f), "Light: " + Looks[_look] + (_taken > 0 ? "      Pictures taken: " + _taken : ""), 20, UIKit.Cyan, TextAnchor.UpperCenter, FontStyle.Bold);
            UIKit.Text(new Rect(30f, h - 66f, w - 60f, 26f), keys, 18, Color.white, TextAnchor.UpperCenter);
            UIKit.Text(new Rect(30f, h - 38f, w - 60f, 26f), more, 18, Color.white, TextAnchor.UpperCenter);
        }

        /// <summary>Play mode check: opens the photo mode with a light look (0 to 4).</summary>
        public static string DebugOpen(int look)
        {
            if (Game.Phone == null) return "No slate.";
            Game.Phone.Close();
            PhotoMode m = Game.Phone.GetComponent<PhotoMode>();
            if (m == null || !m.Open()) return "Not now.";
            m.SetLook(Mathf.Clamp(look, 0, Looks.Length - 1));
            return "Photo mode: " + Looks[m._look];
        }
    }
}
