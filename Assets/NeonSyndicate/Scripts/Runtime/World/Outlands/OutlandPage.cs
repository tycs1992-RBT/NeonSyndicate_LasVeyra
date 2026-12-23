using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The outer lands on paper: the lines on Pause, EXPLORE (what waits at every found place, the camps with their travel
    /// button, the small Frostline places) and the F2 page that brings the tester anywhere.
    /// </summary>
    public static class OutlandPage
    {
        private static readonly Color Head = new Color(1f, 0.74f, 0.42f), Soft = new Color(1f, 1f, 1f, 0.72f), Good = new Color(0.6f, 1f, 0.7f);

        /// <summary>Adds the F2 page.</summary>
        public static void Register()
        {
            DebugPages.Register(new MenuPage { Title = "Outlands", Order = 60, Draw = Tester });
        }

        private static void Line(Rect r, ref float y, string text, Color c, int size, FontStyle style, float height)
        {
            UIKit.Text(new Rect(r.x, y, r.width, height), text, size, c, TextAnchor.UpperLeft, style, true, true);
            y += height;
        }

        /// <summary>One row: a button on the left, a sentence on the right. True when it was pressed.</summary>
        private static bool Row(Rect r, ref float y, string button, string about, Color c)
        {
            bool hit = UIKit.Button(new Rect(r.x, y, 260f, 42f), button, false, 17);
            UIKit.Text(new Rect(r.x + 276f, y, r.width - 276f, 46f), about, 17, c, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            y += 52f;
            return hit;
        }

        private static void Way(Vector3 at, string name)
        {
            if (Game.Gps == null) return;
            Game.Gps.SetWaypoint(at);
            if (Game.Hud != null) Game.Hud.Notify("Marked on the map: " + name + ".", 3f);
        }

        /// <summary>The lines of the outer lands on the EXPLORE page.</summary>
        public static void Rows(Rect r, ref float y)
        {
            OutlandSystem o = OutlandSystem.Instance;
            y += 14f;
            Line(r, ref y, "THINGS TO DO IN THE OUTER LANDS", Head, 22, FontStyle.Bold, 34f);
            if (o == null || o.Plan == null) { Line(r, ref y, "The outer lands are still being laid out.", Soft, 17, FontStyle.Normal, 34f); return; }
            Line(r, ref y, o.DoneCount + " of " + o.Plan.Spots.Count + " places done.  Skill point pieces: " + o.Pieces + " of " + OutlandRules.PiecesPerPoint + ".  Every finished place gives one; three make a skill point.", Soft, 17, FontStyle.Normal, 48f);
            int hidden = 0;
            foreach (OutlandSpot s in o.Plan.Spots)
            {
                bool done = o.IsDone(s.Id);
                if (!done && (Game.Wilds == null || !Game.Wilds.Found(s.Site))) { hidden++; continue; }
                if (Row(r, ref y, s.Site.Name, done ? "Done: " + s.Task.Title + "." : s.Task.Title + ". " + s.Task.Goal, done ? Good : Color.white)) Way(s.At, s.Site.Name);
            }
            if (hidden > 0) Line(r, ref y, hidden + (hidden == 1 ? " place is" : " places are") + " still unexplored. Look for them past the edge of the city.", Soft, 17, FontStyle.Normal, 40f);

            Line(r, ref y, "REST CAMPS", Head, 22, FontStyle.Bold, 34f);
            OutlandCampSpot here;
            bool can = o.AtTravelPoint(out here);
            string block = o.CampBlock();
            int far = 0;
            foreach (OutlandCampSpot c in o.Plan.Camps)
            {
                if (!o.CampFound(c.Id)) { far++; continue; }
                bool go = can && here != c && block.Length == 0;
                string about = here == c ? "You are here. Rest and travel at the fire." : go ? "Travel there now." : can ? block : "Mark it on the map. Travel starts at home or at a camp fire.";
                if (!Row(r, ref y, c.Name, about, Color.white)) continue;
                if (!go) { Way(c.At, c.Name); continue; }
                Leave = c;
                if (Game.Menus != null) Game.Menus.Close();
            }
            if (far > 0) Line(r, ref y, far + (far == 1 ? " camp is" : " camps are") + " not found yet. Smoke and a red banner show them from afar.", Soft, 17, FontStyle.Normal, 40f);

            Line(r, ref y, "SMALL PLACES OF THE FROSTLINE", Head, 22, FontStyle.Bold, 34f);
            int cold = 0;
            foreach (FrostSpot f in o.Plan.Frost)
            {
                if (!o.FrostFound(f.Id)) { cold++; continue; }
                bool open = f.Kind != FrostKind.Spring && !o.FrostTaken(f.Id);
                if (Row(r, ref y, f.Name, f.About + (open ? " Something is still there to be taken." : ""), open || f.Kind == FrostKind.Spring ? Color.white : Good)) Way(f.At, f.Name);
            }
            if (cold > 0) Line(r, ref y, cold + (cold == 1 ? " is" : " are") + " still hidden in the snow, north west of the city.", Soft, 17, FontStyle.Normal, 40f);
        }

        /// <summary>A camp chosen on the page: the journey starts once the menu has closed.</summary>
        public static OutlandCampSpot Leave;

        /// <summary>Forgets a chosen journey.</summary>
        public static void ResetStatics()
        {
            Leave = null;
        }

        // ------------------------------------------------------------------ F2

        private static void Tester(Rect r)
        {
            OutlandSystem o = OutlandSystem.Instance;
            float y = r.y;
            if (o == null || o.Plan == null) { Line(r, ref y, "The outer lands are not planned yet (they follow the wilds).", Color.white, 18, FontStyle.Normal, 40f); return; }
            Line(r, ref y, "Done " + o.DoneCount + "/" + o.Plan.Spots.Count + ", pieces " + o.Pieces + ", running: " + (o.Current != null ? o.Current.Spot.Task.Title : "nothing") + ". A click takes you there.", Color.white, 17, FontStyle.Normal, 30f);
            List<string> names = new List<string>();
            List<Vector3> at = new List<Vector3>();
            foreach (OutlandSpot s in o.Plan.Spots) { names.Add((o.IsDone(s.Id) ? "[x] " : "") + s.Task.Kind + ": " + s.Site.Name); at.Add(OutlandSystem.Front(s)); }
            foreach (OutlandCampSpot c in o.Plan.Camps) { names.Add("Camp: " + c.Name); at.Add(OutlandSystem.Front(c)); }
            foreach (FrostSpot f in o.Plan.Frost) { names.Add("Frost: " + f.Name); at.Add(OutlandSystem.Front(f)); }
            float w = (r.width - 24f) / 3f;
            for (int i = 0; i < names.Count; i++)
            {
                Rect b = new Rect(r.x + i % 3 * (w + 12f), y + i / 3 * 44f, w, 38f);
                if (UIKit.Button(b, names[i], false, 15)) OutlandSystem.Go(at[i]);
            }
            y += (names.Count + 2) / 3 * 44f + 8f;
            float half = (w - 12f) * 0.5f;
            if (UIKit.Button(new Rect(r.x, y, half, 38f), "Start here", false, 15)) o.StartNear();
            if (UIKit.Button(new Rect(r.x + half + 12f, y, half, 38f), "Win it", false, 15)) o.ForceWin();
            if (UIKit.Button(new Rect(r.x + w + 12f, y, w, 38f), "Find all camps", false, 15)) foreach (OutlandCampSpot c in o.Plan.Camps) o.FindCamp(c);
            if (UIKit.Button(new Rect(r.x + (w + 12f) * 2f, y, w, 38f), "Forget the outer lands", false, 15)) o.ResetAll();
        }
    }
}
