using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The list pages of the phone: contacts and what they do, jobs on the map, the kept rides and the messages. A page is a
    /// list of rows (a name, a small line, something to do) that scrolls with the selection; arrows, D-pad and mouse work.
    /// </summary>
    public sealed partial class Phone
    {
        private sealed class Row
        {
            public string Label;
            public string Small;
            public System.Action Do;
        }

        private static readonly Color Grey = new Color(0.72f, 0.76f, 0.82f);
        private readonly List<Row> _rows = new List<Row>();
        private int _rowsFrame = -1;
        private int _first;
        private string _asked = "";
        private float _askedUntil;

        private void Start()
        {
            if (GetComponent<PhoneNews>() == null) gameObject.AddComponent<PhoneNews>();
            if (GetComponent<HiredHelpers>() == null) gameObject.AddComponent<HiredHelpers>();
            if (GetComponent<PhotoMode>() == null) gameObject.AddComponent<PhotoMode>();
            WorldSystems.Register(new WaitLifetime(this));
        }

        /// <summary>The waiting times of the contacts belong to one playthrough: a new game or a load starts without them.</summary>
        private sealed class WaitLifetime : IWorldSystem
        {
            private readonly Phone _phone;
            public WaitLifetime(Phone phone) { _phone = phone; }
            public void ResetAll() { _phone._ready.Clear(); }
            public void Capture(SaveData d) { }
            public void Restore(SaveData d) { _phone._ready.Clear(); }
        }

        /// <summary>Opens the phone at the list of kept rides (the posts at the garage doors use this).</summary>
        public void OpenRides()
        {
            if (!Game.IsPlaying || Game.Player == null || Game.Player.IsDead || (Game.Menus != null && Game.Menus.IsOpen)) return;
            if (!IsOpen) Open();
            GoPage(App.Rides);
        }

        private void GoPage(App page)
        {
            if (_app == App.Messages && page != App.Messages) MarkRead();
            _app = page;
            _sel = 0;
            _first = 0;
            _rowsFrame = -1;
            _asked = "";
            _messageTime = 0f;
        }

        /// <summary>The page behind a button of the home screen (2, Bring my bike, never comes here).</summary>
        private static App HomePage(int i)
        {
            switch (i)
            {
                case 0: return App.Contacts;
                case 1: return App.Jobs;
                case 3: return App.Camera;
                case 4: return App.Rides;
                default: return App.Messages;
            }
        }

        private void PageBack()
        {
            App from = _app;
            GoPage(from == App.Ride ? App.Rides : from == App.Contact ? App.Contacts : from == App.Taxi ? App.Contact : App.Home);
        }

        /// <summary>Called when the phone closes: messages that were on screen count as read.</summary>
        private void PageClosed()
        {
            if (_app == App.Messages) MarkRead();
            _messageTime = 0f;
        }

        private static string HomeLabel(int i)
        {
            string name = HomeApps[i];
            int n = i == 5 && Game.Garage != null ? PhoneRules.Unread(Game.Garage.Data.Notes) : 0;
            return n > 0 ? name + "  (" + n + " new)" : name;
        }

        private string PageTitle()
        {
            switch (_app)
            {
                case App.Home: return "VEYRA OS";
                case App.Rides: return "MY RIDES  " + (Game.Garage != null ? Game.Garage.Rides.Count : 0) + "/" + RideRules.Places;
                case App.Ride:
                {
                    RideRecord r = Game.Garage != null ? Game.Garage.FindRide(_rideUid) : null;
                    return r != null ? r.Model.ToUpperInvariant() : "MY RIDES";
                }
                case App.Contact: return _contact.ToUpperInvariant();
                case App.Taxi: return "WHERE TO?";
                default: return _app.ToString().ToUpperInvariant();
            }
        }

        private void AddRow(string label, string small, System.Action what)
        {
            _rows.Add(new Row { Label = label, Small = small ?? "", Do = what });
        }

        private List<Row> Rows()
        {
            if (_rowsFrame == Time.frameCount) return _rows;
            _rowsFrame = Time.frameCount;
            _rows.Clear();
            switch (_app)
            {
                case App.Contacts: ContactListRows(); break;
                case App.Contact: ContactRows(); break;
                case App.Taxi: TaxiRows(); break;
                case App.Jobs: JobRows(); break;
                case App.Rides: RideRows(); break;
                case App.Ride: OneRideRows(); break;
                case App.Messages: MessageRows(); break;
                case App.Camera: CameraRows(); break;
            }
            if (_rows.Count > 0) _sel = Mathf.Clamp(_sel, 0, _rows.Count - 1);
            return _rows;
        }

        private void PressRow(int i)
        {
            List<Row> rows = Rows();
            if (i < 0 || i >= rows.Count || rows[i].Do == null || _callCooldown > 0f) return;
            _callCooldown = 0.2f;
            System.Action what = rows[i].Do;
            _rowsFrame = -1;
            what();
        }

        /// <summary>Shows a short answer at the top of the page for a few seconds.</summary>
        private void Tell(string line)
        {
            _message = line;
            _messageTime = 6f;
        }

        /// <summary>True when the same button was pressed a moment ago (selling asks twice).</summary>
        private bool Sure(string what)
        {
            if (_asked == what && Time.unscaledTime < _askedUntil) { _asked = ""; return true; }
            _asked = what;
            _askedUntil = Time.unscaledTime + 5f;
            return false;
        }

        private bool Asking(string what) { return _asked == what && Time.unscaledTime < _askedUntil; }

        // ------------------------------------------------------------------ jobs

        private readonly List<Activities.Spot> _spots = new List<Activities.Spot>();

        private void JobRows()
        {
            MissionDef next = Game.Missions != null && Game.Missions.Active == null && Game.Root != null && !Game.Root.FreeRoam ? Game.Missions.NextStory : null;
            if (next != null && next.StartPosition != null)
                AddRow("Story: " + next.Title, next.Contact + " waits for you. Show on map.", () => ShowOnMap(next.StartPosition(), next.Title));
            _spots.Clear();
            if (Game.Activities != null) Game.Activities.Spots(Game.PlayerPosition, _spots);
            foreach (Activities.Spot s in _spots)
            {
                Activities.Spot spot = s;
                AddRow(spot.Title, spot.Small + ", " + Meters(spot.At) + ". Show on map.", () => ShowOnMap(spot.At, spot.Title));
            }
            Vector3 door;
            string name;
            if (GarageDoors.Nearest(Game.PlayerPosition, out door, out name))
                AddRow("Garage: " + name, "Keep rides here, " + Meters(door) + ". Show on map.", () => ShowOnMap(door, name));
            if (_rows.Count == 0) AddRow("Nothing open", "New jobs come with the story.", null);
        }

        private static string Meters(Vector3 at)
        {
            float m = MathUtil.FlatDistance(at, Game.PlayerPosition);
            return m < 1000f ? Mathf.RoundToInt(m / 10f) * 10 + " m" : (m / 1000f).ToString("0.0") + " km";
        }

        private void ShowOnMap(Vector3 at, string name)
        {
            if (Game.Gps == null) return;
            Game.Gps.SetWaypoint(at);
            if (Game.Hud != null) Game.Hud.Notify("Marked on your map: " + name + ".", 4f);
            Close();
        }

        // ------------------------------------------------------------------ camera

        private void CameraRows()
        {
            AddRow("Photo mode", "Time stops. Fly the camera, pick a light, take the picture.", () =>
            {
                PhotoMode m = GetComponent<PhotoMode>();
                Close();
                if ((m == null || !m.Open()) && Game.Hud != null) Game.Hud.Notify("No photo mode right now.", 3f);
            });
            AddRow("Quick photo", "Takes the picture as it is now. F12 works any time.", TakePhoto);
        }

        // ------------------------------------------------------------------ messages

        private void MessageRows()
        {
            List<PhoneNote> notes = Game.Garage != null ? Game.Garage.Data.Notes : null;
            if (notes != null)
                foreach (PhoneNote n in notes)
                {
                    PhoneNote note = n;
                    System.Action what = null;
                    if (note.HasSpot) what = () => ShowOnMap(new Vector3(note.X, 0f, note.Z), note.Who);
                    AddRow((note.Read ? "" : "* ") + note.Who + "   " + MathUtil.Clock(note.Hour), note.Text + (note.HasSpot ? " (Show on map)" : ""), what);
                }
            if (_rows.Count == 0) AddRow("No messages yet", "People write when something new is waiting for you.", null);
        }

        private static void MarkRead()
        {
            if (Game.Garage != null) foreach (PhoneNote n in Game.Garage.Data.Notes) n.Read = true;
        }

        // ------------------------------------------------------------------ drawing

        private void DrawPage(float x, float y, float pw, float ph, Event e)
        {
            List<Row> rows = Rows();
            float top = y + 90f;
            if (_app == App.Jobs)
            {
                string s = Game.Activities != null ? Game.Activities.Summary() : "";
                UIKit.Text(new Rect(x + 18f, top, pw - 36f, 252f), s, 14, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, false, true);
                top += 258f;
            }
            if (_messageTime > 0f && !string.IsNullOrEmpty(_message))
            {
                UIKit.Text(new Rect(x + 18f, top, pw - 36f, 44f), _message, 16, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Normal, false, true);
                top += 48f;
            }
            float h = _app == App.Messages ? 104f : 62f;
            int fit = Mathf.Max(1, Mathf.FloorToInt((y + ph - 50f - top) / (h + 4f)));
            if (_sel < _first) _first = _sel;
            if (_sel >= _first + fit) _first = _sel - fit + 1;
            _first = Mathf.Clamp(_first, 0, Mathf.Max(0, rows.Count - fit));
            int press = -1;
            int last = Mathf.Min(rows.Count, _first + fit);
            for (int i = _first; i < last; i++)
            {
                if (RowItem(new Rect(x + 16f, top, pw - 32f, h), rows[i], i == _sel, e)) press = i;
                top += h + 4f;
            }
            Footer(x, y, pw, ph, rows.Count > fit ? "   " + (_first + 1) + " to " + last + " of " + rows.Count : "");
            if (e.type == EventType.ScrollWheel && rows.Count > 0)
            {
                _sel = Mathf.Clamp(_sel + (e.delta.y > 0f ? 1 : -1), 0, rows.Count - 1);
                e.Use();
            }
            if (press < 0) return;
            _sel = press;
            Activate(press);
        }

        private static bool RowItem(Rect r, Row row, bool selected, Event e)
        {
            bool hover = r.Contains(e.mousePosition);
            UIKit.Rect(r, selected ? new Color(0.3f, 0.95f, 1f, 0.9f) : (hover ? new Color(1f, 1f, 1f, 0.15f) : new Color(1f, 1f, 1f, 0.06f)));
            Color main = selected ? Color.black : (row.Do != null ? Color.white : Grey);
            UIKit.Text(new Rect(r.x + 12f, r.y + 4f, r.width - 20f, 24f), row.Label, 19, main, TextAnchor.UpperLeft, FontStyle.Bold, false);
            UIKit.Text(new Rect(r.x + 12f, r.y + 27f, r.width - 20f, r.height - 29f), row.Small, 14, selected ? new Color(0.05f, 0.1f, 0.14f) : Grey, TextAnchor.UpperLeft, FontStyle.Normal, false, true);
            if (e.type != EventType.MouseDown || e.button != 0 || !hover) return false;
            e.Use();
            return true;
        }

        private static void Footer(float x, float y, float pw, float ph, string more)
        {
            bool pad = Pad.Connected && Pad.LastUsed;
            string s = pad ? "D-pad and " + Pad.Tag(PadButton.South) + ".  " + Pad.Tag(PadButton.East) + ": back." : "Arrows and Enter, or click.  Backspace: back.";
            UIKit.Text(new Rect(x + 12f, y + ph - 40f, pw - 24f, 34f), s + more, 14, new Color(0.7f, 0.7f, 0.7f), TextAnchor.UpperCenter, FontStyle.Normal, false, true);
        }
    }
}
