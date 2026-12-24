using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    // For testing the hidden places: F2 "Places", and one line of C# each. Everything answers in words; the console lines
    // start with [PLACE].
    public sealed partial class PlaceSystem
    {
        private const string NotReady = "The hidden places are not running (are you in the game?).";
        private static readonly string[] BeatNames = { "gate", "way in", "wheel", "breach", "keeper", "shrine", "done" };
        private int _debugPlace;
        private Vector2 _debugScroll;

        /// <summary>Stands him on the open ground 60 m before the gate of a place.</summary>
        public static string DebugGo(PlaceId id)
        {
            Place a = Of(id);
            if (a == null || Game.Player == null) return NotReady;
            Instance.EndFight("a debug jump");
            Instance.SetBack(Outdoors(a.Site, 60f), a.Site.Yaw, false, 0f);
            return Say("On the way to " + a.Site.Name + ", gate at " + a.Site.Origin.ToString("0") + ".");
        }

        /// <summary>
        /// Jumps to a beat of a place: 0 gate, 1 way in, 2 wheel, 3 breach, 4 keeper, 5 shrine, 6 done. The place is built anew
        /// with the marks of that beat, so it can be played from there again and again.
        /// </summary>
        public static string DebugBeat(PlaceId id, int beat)
        {
            Place a = Of(id);
            if (a == null || Game.Player == null) return NotReady;
            beat = Mathf.Clamp(beat, 0, PlaceRules.Beats - 1);
            PlaceSystem s = Instance;
            s.EndFight("a debug jump");
            s.TakeDown(a);
            Book.PlaceState[a.Index] = PlaceRules.BitsFor(beat);
            a.Site.Done = beat == 6;
            PlaceStorm.Set(a.Site, !a.Site.Done, true);
            if (WorldObjects.Instance != null) WorldObjects.Instance.ForgetPlace(id, beat > 2);
            s.Dress(a);
            s._mustLeave = false;
            s._again = Time.time + 1.5f;
            s._move = new Move { At = a.Site.Origin + Vector3.up * 1.2f, Yaw = a.Site.Yaw, Wait = a, Put = true, Beat = beat };
            if (Game.Hud != null) Game.Hud.FadeTo(1f, 0f);
            return Say(a.Site.Name + ": " + BeatNames[beat] + ".");
        }

        /// <summary>The spot of a beat in a place that stands.</summary>
        private static Vector3 BeatSpot(Place a, int beat)
        {
            PlaceParts p = a.Parts;
            switch (beat)
            {
                case 0: return PlaceRules.Hangs(a.Site.Id) && !a.Shell ? Outdoors(a.Site, 24f) : PlacePlanner.ToWorld(a.Site.Origin, a.Site.Yaw, new Vector3(0f, 0.05f, -4.5f));
                case 1: return PlaceRules.Hangs(a.Site.Id) && !a.Shell ? Outdoors(a.Site, 24f) : PlacePlanner.ToWorld(a.Site.Origin, a.Site.Yaw, PlaceRules.WayIn(a.Site.Id));
                case 2: return p.Lamps != null && p.Lamps.Length > 0 ? p.Lamps[0] : a.Site.Origin;
                case 3: return p.Lamps != null && p.Lamps.Length > 1 ? p.Lamps[1] : p.BreachCentre;
                case 4: return p.Lamps != null && p.Lamps.Length > 2 ? p.Lamps[2] : p.GuardianCentre;
                default: return p.GuardianCentre;
            }
        }

        /// <summary>What every place knows, where he is, and which fight runs.</summary>
        public static string DebugState()
        {
            PlaceSystem s = Instance;
            if (s == null) return NotReady;
            StringBuilder o = new StringBuilder();
            Vector3 me = Game.Player != null ? Game.Player.transform.position : Vector3.zero;
            for (int i = 0; i < s._places.Length; i++)
            {
                Place a = s._places[i];
                if (a == null) { o.Append(PlacePlanner.Names[i]).AppendLine(": found no ground"); continue; }
                int bits = Bits(a);
                o.Append(a.Site.Name).Append(": ").Append(BeatNames[PlaceRules.Beat(bits)]).Append(" (marks ").Append(bits).Append("), ").Append(PlacePlanner.Outside(a.Site, me).ToString("0")).Append(" m away, ");
                o.Append(a.Ready ? a.Shell ? "stands as plain rooms" : "stands" : a.Root != null ? "is being built" : a.Far != null && a.Far.activeSelf ? "far shape" : "not in sight");
                if (a.Ready)
                {
                    int open = 0;
                    for (int n = 0; n < a.Needs.Count; n++) if (WorldObjects.Instance != null && WorldObjects.Instance.IsOpen(a.Needs[n])) open++;
                    o.Append(", wheel ").Append(open).Append(" of ").Append(a.Needs.Count).Append(", doors ");
                    for (int d = 0; d < 5; d++) o.Append(a.Door[d] ? 'o' : 'x');
                }
                o.AppendLine();
            }
            o.Append("He is ").Append(s._here != null ? "in the storm of " + s._here.Site.Name : "in no place").Append(", fight ").Append(s._fight).Append(s._mustLeave ? " (he must step out first)" : "");
            o.Append(", keeper ").Append(s._keeper == null ? "none" : s._keeper.Fallen ? "fallen" : s._keeper.Warded ? "sealed" : "awake").Append(", storm presses ").Append(PlaceStorm.Pressing ? "yes" : "no");
            o.Append(", cost ").Append(s._cost.ToString("0.000")).Append(" ms");
            return Say(o.ToString());
        }

        /// <summary>The six spots, what spoke against a wished spot, and how far each is from everything reserved.</summary>
        public static string DebugPlan()
        {
            return Say(_plan == null ? "The world was built without hidden places (see the console at the start)." : PlacePlanner.Describe(_plan, _wilds, _reserved));
        }

        /// <summary>Where a place stands and what it is called, for picture scripts. Null when it found no ground.</summary>
        public static PlaceSite DebugSiteOf(PlaceId id) { Place a = Of(id); return a != null ? a.Site : null; }

        private static Place Of(PlaceId id)
        {
            return Instance != null && (int)id >= 0 && (int)id < Instance._places.Length ? Instance._places[(int)id] : null;
        }

        private static string Say(string what)
        {
            Log.Info(LogPrefix + what);
            return what;
        }

        private void DrawDebug(Rect body)
        {
            float x = body.x, y = body.y, w = body.width;
            UIKit.Text(new Rect(x, y, w, 26f), "HIDDEN PLACES AND WORLD OBJECTS", 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 32f;
            for (int i = 0; i < PlacePlanner.Count; i++)
                if (UIKit.Button(new Rect(x + i % 3 * 244f, y + i / 3 * 40f, 236f, 34f), PlacePlanner.Names[i], _debugPlace == i, 16)) _debugPlace = i;
            y += 86f;
            // The debug menu pauses the game: what begins here goes on as soon as it is closed.
            PlaceId id = (PlaceId)_debugPlace;
            if (UIKit.Button(new Rect(x, y, 142f, 34f), "Go there", false, 16)) CloseThen(DebugGo(id));
            for (int i = 0; i < PlaceRules.Beats; i++)
                if (UIKit.Button(new Rect(x + (i + 1) % 6 * 150f, y + (i + 1) / 6 * 40f, 142f, 34f), "Beat: " + BeatNames[i], false, 16)) CloseThen(DebugBeat(id, i));
            y += 86f;
            string[] things = { "Row of objects", "Open within 40 m", "Shut all objects", "Count objects", "Cost", "Spots" };
            for (int i = 0; i < things.Length; i++)
            {
                if (!UIKit.Button(new Rect(x + i * 150f, y, 142f, 34f), things[i], false, 16)) continue;
                if (i == 0) CloseThen(WorldObjects.DebugRow());
                else if (i == 1) CloseThen(WorldObjects.DebugOpenNear(40f));
                else if (i == 2) CloseThen(WorldObjects.DebugShutAll());
                else if (i == 3) WorldObjects.DebugCount();
                else if (i == 4) WorldObjects.DebugCost();
                else DebugPlan();
            }
            y += 44f;
            UIKit.Text(new Rect(x, y, w, 340f), StateText(), 15, new Color(0.85f, 0.88f, 0.94f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        private string _stateText = "";
        private float _stateAt = -9f;

        /// <summary>The state for the page, made anew once a second (the page is drawn many times a second).</summary>
        private string StateText()
        {
            if (Time.unscaledTime - _stateAt < 1f && _stateAt <= Time.unscaledTime) return _stateText;
            _stateAt = Time.unscaledTime;
            StringBuilder o = new StringBuilder();
            for (int i = 0; i < _places.Length; i++)
            {
                Place a = _places[i];
                if (a == null) { o.Append(PlacePlanner.Names[i]).AppendLine(": found no ground"); continue; }
                Vector3 me = Game.Player != null ? Game.Player.transform.position : Vector3.zero;
                o.Append(a.Site.Name).Append(": ").Append(BeatNames[PlaceRules.Beat(Bits(a))]).Append(", ").Append(PlacePlanner.Outside(a.Site, me).ToString("0")).Append(" m").AppendLine(a.Ready ? a.Shell ? ", plain rooms" : ", stands" : "");
            }
            o.Append("Places ").Append(_cost.ToString("0.000")).Append(" ms a frame. ").Append(WorldObjects.CostLine());
            return _stateText = o.ToString();
        }

        private static void CloseThen(string said)
        {
            if (Game.Menus != null) Game.Menus.Close();
            if (Game.Hud != null && !string.IsNullOrEmpty(said)) Game.Hud.Notify(said.Length > 90 ? said.Substring(0, 90) : said, 5f);
        }
    }
}
