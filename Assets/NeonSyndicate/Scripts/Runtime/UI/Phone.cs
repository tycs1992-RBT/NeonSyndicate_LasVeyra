using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Malik's phone (P): call contacts (Jax delivers cars, Officer Valez makes warrants disappear, Iris sends
    /// contracts), check side jobs, have a courier bring your hover bike, and take photos. Arrow keys, the D-pad or the
    /// mouse navigate; Backspace, B/Circle or P closes.
    /// </summary>
    public sealed partial class Phone : MonoBehaviour
    {
        private enum App { Home, Contacts, Jobs, Camera, Rides, Ride, Contact, Taxi, Messages }

        public bool IsOpen { get; private set; }
        private App _app = App.Home;
        private int _sel;
        private float _anim;
        private string _message;
        private float _messageTime;
        private float _callCooldown;
        /// <summary>The home screen, in order (Activate maps the index: 2 is Bring my bike).</summary>
        private static readonly string[] HomeApps = { "Contacts", "Jobs", "Bring my bike", "Camera", "My rides", "Messages" };

        private void Say(string who, string line)
        {
            if (Game.Hud != null) Game.Hud.Subtitle(who, line, 5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneRing, 0.3f, 1.3f);
            Close();
        }

        /// <summary>Bring my bike: the courier drops your personal chassis (04E garage; before the prologue your last bike or a courier bike) 20 to 40 m away (TrafficManager.BringPlayerBike).</summary>
        private void BringBike()
        {
            string line = Game.Traffic != null ? Game.Traffic.BringPlayerBike() : "No courier in this city.";
            Say("Bike courier", line);
        }

        // ------------------------------------------------------------------ input

        private void Update()
        {
            _callCooldown -= Time.unscaledDeltaTime;
            _messageTime -= Time.unscaledDeltaTime;
            _anim = Mathf.MoveTowards(_anim, IsOpen ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (!Game.IsPlaying && !IsOpen) return;
            bool back = IsOpen && (GInput.Down(KeyCode.Backspace) || Pad.Down(PadButton.East));
            if (Act.Phone || (back && _app == App.Home))
            {
                if (IsOpen)
                {
                    // The release of B must not become a dodge once gameplay has the pad again.
                    if (back) Pad.Consume(PadButton.East);
                    Close();
                }
                else if (Game.IsPlaying && (Game.Hud == null || !Game.Hud.WheelOpen) && (Game.Menus == null || !Game.Menus.IsOpen) && Game.Player != null && !Game.Player.IsDead) Open();
                return;
            }
            if (!IsOpen) return;
            if (!Game.IsPlaying || Game.Player == null || Game.Player.IsDead) { Close(); return; }
            int count = ItemCount();
            int nav = GInput.NavDirection();
            if (nav == 1) _sel = (_sel - 1 + count) % Mathf.Max(1, count);
            if (nav == 2) _sel = (_sel + 1) % Mathf.Max(1, count);
            if (GInput.UiConfirm) Activate(_sel);
            if (back && _app != App.Home) PageBack();
        }

        private int ItemCount()
        {
            switch (_app)
            {
                case App.Home: return HomeApps.Length;
                default: return Rows().Count;
            }
        }

        private void Open()
        {
            IsOpen = true;
            _app = App.Home;
            _sel = 0;
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneOpen, 0.6f);
            if (Game.Player != null) Game.Player.Anim.Phone = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            PageClosed();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            if (Game.IsPlaying) GInput.SetCursorLocked(true);
            if (Game.Player != null) Game.Player.Anim.Phone = false;
        }

        private void Activate(int i)
        {
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.5f);
            switch (_app)
            {
                case App.Home:
                    if (i == 2)
                    {
                        BringBike();
                        break;
                    }
                    GoPage(HomePage(i));
                    break;
                default:
                    PressRow(i);
                    break;
            }
        }

        public static void TakePhoto()
        {
            try
            {
                string dir = System.IO.Path.Combine(Application.persistentDataPath, "Photos");
                System.IO.Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, "LasVeyra_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                ScreenCapture.CaptureScreenshot(file);
                if (Game.Hud != null) Game.Hud.Notify("Photo saved to " + file, 4f);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.8f, 0.6f);
            }
            catch (System.Exception e)
            {
                Log.Exception("Photo", e);
            }
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            if (_anim <= 0.01f) return;
            GUI.depth = 5;
            UIKit.BeginScaled();
            float W = UIKit.Width, H = UIKit.Height;
            float pw = 360f, ph = 620f;
            float x = W - pw - 60f;
            float y = H - ph * _anim - 20f;
            Rect body = new Rect(x, y, pw, ph);
            UIKit.Rect(new Rect(x - 10f, y - 10f, pw + 20f, ph + 20f), new Color(0.05f, 0.05f, 0.06f, 0.98f));
            UIKit.Rect(body, new Color(0.08f, 0.1f, 0.16f, 1f));
            UIKit.Text(new Rect(x + 16f, y + 10f, pw - 32f, 24f), Game.Atmo != null ? Game.Atmo.ClockText : "", 18, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, false);
            UIKit.Text(new Rect(x + 16f, y + 10f, pw - 32f, 24f), "LVNet  ||||", 18, Color.white, TextAnchor.UpperRight, FontStyle.Bold, false);
            string title = PageTitle();
            UIKit.Text(new Rect(x, y + 44f, pw, 40f), title, title.Length > 16 ? 22 : 30, UIKit.Cyan, TextAnchor.UpperCenter, FontStyle.Bold, false);
            float iy = y + 100f;
            Event e = Event.current;
            switch (_app)
            {
                case App.Home:
                {
                    string[] apps = HomeApps;
                    for (int i = 0; i < apps.Length; i++)
                    {
                        if (Item(new Rect(x + 20f, iy, pw - 40f, 64f), HomeLabel(i), i == _sel, e)) Activate(i);
                        iy += 74f;
                    }
                    Footer(x, y, pw, ph, "");
                    break;
                }
                default:
                    DrawPage(x, y, pw, ph, e);
                    break;
            }
        }

        private static bool Item(Rect r, string label, bool selected, Event e)
        {
            bool hover = r.Contains(e.mousePosition);
            UIKit.Rect(r, selected ? new Color(0.3f, 0.95f, 1f, 0.9f) : (hover ? new Color(1f, 1f, 1f, 0.15f) : new Color(1f, 1f, 1f, 0.06f)));
            UIKit.Text(new Rect(r.x + 16f, r.y, r.width - 32f, r.height), label, 22, selected ? Color.black : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                e.Use();
                return true;
            }
            return false;
        }
    }
}
