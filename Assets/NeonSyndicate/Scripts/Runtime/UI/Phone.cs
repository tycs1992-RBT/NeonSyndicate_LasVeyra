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
        private static readonly string[] HomeApps = { "Voices", "Work", "Bring my bike", "Picture glass", "My rides", "Letters" };

        private void Say(string who, string line)
        {
            if (Game.Hud != null) Game.Hud.Subtitle(who, line, 5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneRing, 0.3f, 1.3f);
            Close();
        }

        /// <summary>Bring my bike: the courier drops your personal chassis (04E garage; before the prologue your last bike or a courier bike) 20 to 40 m away (TrafficManager.BringPlayerBike).</summary>
        private void BringBike()
        {
            string line = Game.Traffic != null ? Game.Traffic.BringPlayerBike() : "No runner in this city.";
            Say("Bike runner", line);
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
                if (Game.Hud != null) Game.Hud.Notify("Picture saved to " + file, 4f);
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
            // Run 3: the speaking slate. A slab of dark stone holds a pane of dark glass with a lit crystal edge; three
            // small gold crystals at the top show that it hears the city (in place of signal bars).
            CrystalUi.Slab(new Rect(x - 10f, y - 10f, pw + 20f, ph + 20f), new Color(0.10f, 0.10f, 0.13f), 0.98f);
            CrystalUi.Panel(body, CrystalUi.Pale, 1f, 0.94f);
            UIKit.Text(new Rect(x + 20f, y + 12f, pw - 40f, 24f), Game.Atmo != null ? Game.Atmo.ClockText : "", 18, CrystalUi.Soft, TextAnchor.UpperLeft, FontStyle.Bold, false);
            for (int g = 0; g < 3; g++) CrystalUi.Gem(new Rect(x + pw - 34f - g * 17f, y + 12f, 12f, 19f), CrystalUi.Gold, 1f);
            string title = PageTitle();
            UIKit.Text(new Rect(x, y + 44f, pw, 40f), title, title.Length > 16 ? 22 : 30, CrystalUi.Gold, TextAnchor.UpperCenter, FontStyle.Bold, false);
            CrystalUi.Edge(new Rect(x + 40f, y + 88f, pw - 80f, 2f), CrystalUi.Gold, 0.5f);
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

        /// <summary>One line of the slate: a pane of glass, lit gold when it is chosen and pale under the pointer.</summary>
        private static void RowGlass(Rect r, bool selected, bool hover)
        {
            if (selected) CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.5f), new Color(CrystalUi.Gold.r, CrystalUi.Gold.g, CrystalUi.Gold.b, 1f));
            else CrystalUi.Plate(r, new Color(0f, 0f, 0f, hover ? 0.4f : 0.3f), new Color(CrystalUi.Pale.r, CrystalUi.Pale.g, CrystalUi.Pale.b, hover ? 0.6f : 0.22f));
        }

        private static bool Item(Rect r, string label, bool selected, Event e)
        {
            bool hover = r.Contains(e.mousePosition);
            RowGlass(r, selected, hover);
            UIKit.Text(new Rect(r.x + 16f, r.y, r.width - 32f, r.height), label, 22, selected ? Color.white : CrystalUi.Soft, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                e.Use();
                return true;
            }
            return false;
        }
    }
}
