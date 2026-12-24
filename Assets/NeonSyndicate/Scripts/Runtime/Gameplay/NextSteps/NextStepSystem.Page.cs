using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // The pause page NEXT: three large cards with what is good to do now, and below them the whole game with a bar for every area.
    public sealed partial class NextStepSystem
    {
        private const int Rows = 7, Columns = 3;
        private static readonly Color Grey = new Color(0.72f, 0.76f, 0.84f), Dim = new Color(0.72f, 0.76f, 0.84f, 0.45f), Plate = new Color(0.03f, 0.04f, 0.07f, 0.88f);
        private static readonly Color Violet = new Color(0.62f, 0.36f, 1f), Groove = new Color(1f, 1f, 1f, 0.13f), Words = new Color(0.9f, 0.92f, 0.96f);

        private string _note = "", _pretend;
        private NextFacts _madeUp;
        private List<NextStep> _madeUpOpen, _madeUpSteps;

        /// <summary>Shows the page as it would look in a made-up playthrough until the menu closes. Nothing is changed or saved.</summary>
        internal void PretendTo(string when)
        {
            _pretend = when;
            _madeUp = when != null ? NextSamples.Make(when) : null;
            _madeUpOpen = when != null ? NextStepRules.Options(_madeUp) : null;
            _madeUpSteps = when != null ? NextStepRules.Refresh(_madeUp, null, 0f) : null;
        }

        private void DrawPage(Rect body)
        {
            // The game stands still behind the menu, but points and money are spent on other pages.
            List<NextStep> steps = _pretend != null ? _madeUpSteps : Choose(2.5f);
            List<NextStep> open = _pretend != null ? _madeUpOpen : _open;
            NextFacts f = _pretend != null ? _madeUp : Facts(2.5f);
            // A large HUD scale leaves little height: everything moves closer together then.
            bool small = body.height < 640f;
            int words = small ? 15 : 18;
            float y = body.y, head = small ? 32f : 40f, line = small ? 21f : 27f;
            Heading(new Rect(body.x, y, body.width, head), NextAreas.Percent(f), small);
            y += head + 4f;
            // Run 3: until the first bout at the Proving Ring is done, its line comes first.
            y = RingNext.Top(body, y, small, _pretend != null);
            // Run 3, F2: a breach that stands on the map.
            y = HordeSystem.NextLine(body, y, small, _pretend != null);
            string news = _pretend != null ? "A sample of the page (\"" + _pretend + "\"). The buttons do nothing here, and nothing is saved."
                : _note.Length > 0 ? _note
                : f.Running.Length > 0 ? "Running now: " + f.Running + ". Finish it or leave it before you begin something new." : "";
            if (news.Length > 0)
            {
                UIKit.Text(new Rect(body.x, y - 3f, body.width, line), news, words, UIKit.Cyan, TextAnchor.MiddleLeft);
                y += line;
            }
            float tall = small ? 182f : Mathf.Clamp(body.height * 0.31f, 214f, 256f), gap = 20f, wide = (body.width - gap * 2f) / 3f;
            for (int i = 0; i < steps.Count && i < NextStepRules.Cards; i++) Card(new Rect(body.x + i * (wide + gap), y, wide, tall), steps[i], f, small);
            if (steps.Count == 0)
            {
                tall = 90f;
                UIKit.Rect(new Rect(body.x, y, body.width, tall), Plate);
                UIKit.Text(new Rect(body.x + 24f, y, body.width - 48f, tall), f.Prologue ? "Follow the story. The city opens step by step." : "Nothing is left to do. You have seen all of Las Veyra.", 24, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            y += tall + 6f;
            string also = Also(NextStepRules.AlsoReady(open, steps));
            if (also.Length > 0)
            {
                UIKit.Text(new Rect(body.x, y, body.width, line), "Also waiting for you: " + also + ".", words, UIKit.Gold, TextAnchor.MiddleLeft);
                y += line;
            }
            Everything(new Rect(body.x, y, body.width, body.yMax - y), f, small);
        }

        private static void Heading(Rect r, int percent, bool small)
        {
            UIKit.Text(new Rect(r.x, r.y, r.width * 0.5f, r.height), "THREE GOOD THINGS TO DO NOW", small ? 22 : 28, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            float bar = Mathf.Min(420f, r.width * 0.22f);
            UIKit.Text(new Rect(r.xMax - bar - 416f, r.y, 400f, r.height), percent + " percent of the whole game", small ? 17 : 20, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Bar(new Rect(r.xMax - bar, r.y + r.height * 0.5f - 6f, bar, 12f), percent / 100f, UIKit.Gold, Groove);
        }

        /// <summary>The largest size, down to a least one, at which the text fits the room in one line.</summary>
        private static int Fit(string text, int size, int least, float room)
        {
            while (size > least && UIKit.Measure(text, size, FontStyle.Bold).x > room) size--;
            return size;
        }

        // ------------------------------------------------------------------ the cards

        private void Card(Rect r, NextStep s, NextFacts f, bool small)
        {
            UIKit.Rect(r, Plate);
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), s.Ready ? UIKit.Gold : s.Area == NextArea.Story ? UIKit.Cyan : Violet);
            bool narrow = r.width < 470f;
            float x = r.x + 20f, w = r.width - 36f, y = r.y + (small ? 8f : 12f), high = small ? 36f : 44f, foot = r.yMax - high - (small ? 9f : 12f);
            UIKit.Text(new Rect(x, y, w, 20f), NextAreas.Name(s.Area).ToUpperInvariant(), small ? 14 : 16, Grey, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (s.Ready) UIKit.Text(new Rect(x, y, w, 20f), "READY NOW", small ? 14 : 16, UIKit.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            y += small ? 20f : 24f;
            float title = small ? 28f : 36f, reward = small ? 24f : 30f;
            UIKit.Text(new Rect(x, y, w, title), s.Title, Fit(s.Title, narrow ? 22 : 27, 16, w), Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += title + (small ? 2f : 4f);
            UIKit.Text(new Rect(x, y, w, foot - reward - y), s.Why, narrow ? 15 : 18, Words, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (s.Reward.Length > 0) UIKit.Text(new Rect(x, foot - reward, w, reward - 4f), s.Reward, Fit(s.Reward, small ? 16 : 18, 13, w), UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            bool runs = s.Area == NextArea.Story && f.StoryRuns;
            string label = runs ? "Back to the game" : s.Do == NextDo.Page ? "Open page" : s.Do == NextDo.Collector ? "Call the Collector" : "Show me the way";
            float button = Mathf.Min(240f, w * 0.56f);
            if (UIKit.Button(new Rect(x, foot, button, high), label, false, small ? 17 : 20)) Go(s, runs);
            if (s.Placed && !runs)
                UIKit.Text(new Rect(x + button + 14f, foot, w - button - 14f, high), GuidanceRules04E.DistanceText(MathUtil.FlatDistance(f.Here, s.At), QuestWorld.Direction(f.Here, s.At)), small ? 15 : 17, Grey, TextAnchor.MiddleLeft);
        }

        /// <summary>What the button of a card does: marks the way and goes back to the game, opens a page, or calls.</summary>
        private void Go(NextStep s, bool runs)
        {
            if (_pretend != null || Game.Menus == null) return;
            _note = "";
            if (runs) { Game.Menus.Close(); return; }
            if (s.Do == NextDo.Page)
            {
                if (!Game.Menus.OpenPage(s.Page)) _note = "That page cannot be opened right now.";
                return;
            }
            if (s.Do == NextDo.Collector)
            {
                // The same call as in the phone.
                Game.Menus.Close();
                string says = TurfSystem.PhoneLine() + (Game.LootWorld != null ? Game.LootWorld.CallCollector() : "Not now. Call me when the city settles.");
                if (Game.Hud != null) Game.Hud.Subtitle("The Collector", says, 9f);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneRing, 0.3f, 1.1f);
                Stale();
                return;
            }
            if (Game.Gps == null) { _note = "The map is not ready yet."; return; }
            if (s.Quest.Length > 0 && Game.Campaign != null) Game.Campaign.TrackLead(s.Quest);
            else
            {
                Game.Gps.SetWaypoint(s.At);
                if (Game.Hud != null) Game.Hud.Notify("Marked: " + s.Title + ". " + (Game.Gps.HasMissionTarget ? "Your mission route comes first." : "Follow the line on the map."), 5f);
            }
            Game.Menus.Close();
        }

        private static string Also(List<NextStep> ready)
        {
            string line = "";
            for (int i = 0; i < ready.Count && i < 4; i++)
            {
                string t = ready[i].Title;
                line += (line.Length > 0 ? ", " : "") + (line.Length > 0 && t.Length > 1 ? char.ToLowerInvariant(t[0]) + t.Substring(1) : t);
            }
            return ready.Count > 4 ? line + " and more" : line;
        }

        // ------------------------------------------------------------------ the whole game

        private void Everything(Rect r, NextFacts f, bool small)
        {
            float head = small ? 24f : 34f, gap = 28f, wide = (r.width - gap * (Columns - 1)) / Columns;
            float step = Mathf.Clamp((r.height - head) / Rows, 24f, 52f);
            UIKit.Text(new Rect(r.x, r.y, r.width, head - 4f), "THE WHOLE GAME", small ? 16 : 20, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            RingNext.Low(new Rect(r.xMax - 250f, r.y, 250f, head - 6f), small, _pretend != null);
            for (int i = 0; i < NextAreas.Count; i++)
                Area(new Rect(r.x + i / Rows * (wide + gap), r.y + head + i % Rows * step, wide, step - (step < 34f ? 3f : 6f)), (NextArea)i, f);
        }

        private void Area(Rect r, NextArea a, NextFacts f)
        {
            int i = (int)a;
            bool tight = r.height < 30f, open = f.Allowed[i] && f.Total[i] > 0 && (!f.Prologue || a == NextArea.Story), full = open && f.Done[i] >= f.Total[i];
            string page = NextAreas.Page(a);
            float key = tight ? 58f : 78f, w = r.width - key - 14f, bar = tight ? 3f : 5f, words = r.height - bar - (tight ? 0f : 3f);
            string count = f.Total[i] <= 0 ? (a == NextArea.Story && f.FreeRoam ? "not in Free Roam" : "not here") : !open ? "later" : NextAreas.Count01(f.Done[i], f.Total[i]);
            UIKit.Text(new Rect(r.x, r.y, w * 0.66f, words), NextAreas.Name(a), tight ? 15 : 18, open ? Color.white : Dim, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + w * 0.5f, r.y, w * 0.5f, words), count, tight ? 14 : 17, full ? UIKit.Gold : open ? Grey : Dim, TextAnchor.MiddleRight);
            UIKit.Bar(new Rect(r.x, r.yMax - bar, w, bar), open ? NextAreas.Share(f.Done[i], f.Total[i]) : 0f, full ? UIKit.Gold : Violet, Groove);
            if (page.Length > 0 && open && UIKit.Button(new Rect(r.xMax - key, r.y, key, Mathf.Min(34f, r.height)), "Open", false, tight ? 13 : 16) && _pretend == null && Game.Menus != null)
                _note = Game.Menus.OpenPage(page) ? "" : "That page cannot be opened right now.";
        }
    }
}
