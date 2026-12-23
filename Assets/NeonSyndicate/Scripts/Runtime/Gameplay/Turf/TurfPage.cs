using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The right part of the FACTIONS page: a small map of who holds which street (the chosen syndicate's lands are framed),
    /// what the player's own land pays, and the latest news in plain words.
    /// </summary>
    public static class TurfPage
    {
        private const float Half = 1000f;

        /// <summary>Nothing is kept between plays yet; here so every class of this system resets the same way.</summary>
        public static void ResetStatics() { }

        /// <summary>Cuts the page's detail area in two when the streets are open: the left part stays, turf gets the right one.</summary>
        public static Rect Split(Rect detail, out Rect turf)
        {
            turf = new Rect(detail.xMax, detail.y, 0f, detail.height);
            if (TurfSystem.Instance == null || TurfSystem.Instance.Book == null || !TurfSystem.Open || detail.width < 760f) return detail;
            float w = Mathf.Clamp(detail.width * 0.37f, 320f, 450f);
            turf = new Rect(detail.xMax - w, detail.y, w, detail.height);
            return new Rect(detail.x, detail.y, detail.width - w - 16f, detail.height);
        }

        /// <summary>Draws it. Show is the faction the player looks at.</summary>
        public static void Draw(Rect r, FactionDef show)
        {
            TurfSystem t = TurfSystem.Instance;
            if (r.width < 10f || t == null || t.Book == null) return;
            TurfBook book = t.Book;
            UIKit.Rect(r, new Color(1f, 1f, 1f, 0.04f));
            float x = r.x + 14f, w = r.width - 28f, y = r.y + 10f;
            UIKit.Text(new Rect(x, y, w, 26f), "WHO HOLDS THE STREETS", 19, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 30f;
            float size = Mathf.Min(w, r.height * 0.5f);
            Rect map = new Rect(r.x + (r.width - size) * 0.5f, y, size, size);
            DrawMap(map, book, show != null ? show.GangId : -1);
            y += size + 10f;
            y = Lands(x, y, w, book, show);
            y = Mine(x, y, w, book);
            News(x, y, w, r.yMax - 8f, book);
        }

        private static void DrawMap(Rect map, TurfBook book, int chosen)
        {
            UIKit.Rect(map, new Color(0.05f, 0.05f, 0.06f, 0.95f));
            int hot = -1;
            for (int i = 0; i < book.Count; i++)
            {
                TurfState s = book.State(i);
                Rect r = On(map, TurfMap.All[i]);
                if (Event.current != null && r.Contains(Event.current.mousePosition)) hot = i;
                Color c = TurfSystem.ColorOf(s.Owner);
                float strength = s.Owner == TurfRules.Nobody ? 0.12f : 0.25f + 0.45f * s.Strength / 100f;
                if (s.Phase != TurfPhase.Quiet) c = Color.Lerp(c, TurfSystem.ColorOf(s.Pusher), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
                UIKit.Rect(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), new Color(c.r, c.g, c.b, strength));
                if (s.Owner != TurfRules.Nobody && r.width > 30f && r.height > 22f)
                    UIKit.Text(r, Mathf.RoundToInt(s.Strength).ToString(), 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            for (int i = 0; i < book.Count; i++)
            {
                int owner = book.Owner(i);
                if (owner == TurfRules.Player) UIKit.Frame(On(map, TurfMap.All[i]), UIKit.Cyan, 2f);
                else if (chosen >= 0 && owner == chosen) UIKit.Frame(On(map, TurfMap.All[i]), Color.white, 2f);
            }
            Rect core = Spot(map, -250f, -300f, 250f, 150f);
            UIKit.Text(core, "Core\n<size=12>neutral</size>", 14, new Color(0.7f, 0.7f, 0.72f), TextAnchor.MiddleCenter);
            Vector3 p = Game.PlayerPosition;
            if (Mathf.Abs(p.x) < Half && Mathf.Abs(p.z) < Half)
            {
                Rect at = Spot(map, p.x, p.z, p.x, p.z);
                UIKit.Tex(new Rect(at.x - 5f, at.y - 5f, 10f, 10f), UIKit.Circle, Color.white);
            }
            if (hot < 0) return;
            TurfState h = book.State(hot);
            string line = TurfMap.All[hot].Name + ": " + (h.Owner == TurfRules.Player ? "yours" : h.Owner == TurfRules.Nobody ? "nobody's" : TurfBook.Name(h.Owner)) + ", " + TurfRules.Word(h.Strength) +
                          (h.Phase == TurfPhase.Quiet ? "" : ", " + TurfBook.Name(h.Pusher) + (h.Phase == TurfPhase.Warned ? " are coming" : " attack"));
            Rect strip = new Rect(map.x, map.yMax - 22f, map.width, 22f);
            UIKit.Rect(strip, new Color(0f, 0f, 0f, 0.75f));
            UIKit.Text(new Rect(strip.x + 6f, strip.y, strip.width - 12f, 22f), line, 15, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        private static Rect On(Rect map, TurfLand l)
        {
            return Spot(map, Mathf.Max(l.X0, -Half), Mathf.Max(l.Z0, -Half), Mathf.Min(l.X1, Half), Mathf.Min(l.Z1, Half));
        }

        private static Rect Spot(Rect map, float x0, float z0, float x1, float z1)
        {
            float k = map.width / (Half * 2f);
            return new Rect(map.x + (x0 + Half) * k, map.y + (Half - z1) * k, (x1 - x0) * k, (z1 - z0) * k);
        }

        private static float Lands(float x, float y, float w, TurfBook book, FactionDef show)
        {
            if (show == null || show.GangId < 0) return y;
            string line = "";
            for (int i = 0; i < book.Count; i++) if (book.Owner(i) == show.GangId) line += (line.Length > 0 ? ", " : "") + TurfMap.All[i].Name;
            int lands = book.LandsOf(show.GangId);
            UIKit.Text(new Rect(x, y, w, 40f), "<b>" + show.Name + "</b>: " + (lands == 0 ? "no land left. They will want their home back." : line + "."), 15, new Color(0.9f, 0.9f, 0.92f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            return y + 42f;
        }

        private static float Mine(float x, float y, float w, TurfBook book)
        {
            int lands = book.LandsOf(TurfRules.Player), pot = Mathf.FloorToInt(book.Pot);
            string line = lands == 0 ? "You hold no land. Beat a gang's people on its street, or win a turf fight there."
                : "You hold " + lands + (lands == 1 ? " land" : " lands") + ": " + MathUtil.Money(book.DayIncome()) + " a day.";
            if (pot > 0) line += " " + MathUtil.Money(pot) + " wait at The Collector's. Call him (phone).";
            UIKit.Text(new Rect(x, y, w, 40f), line, 15, UIKit.Cyan, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            return y + 44f;
        }

        private static void News(float x, float y, float w, float bottom, TurfBook book)
        {
            if (y + 40f > bottom) return;
            UIKit.Text(new Rect(x, y, w, 20f), "NEWS (hours ago)", 14, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 20f;
            if (book.News.Count == 0) UIKit.Text(new Rect(x, y, w, 20f), "Quiet streets so far.", 14, new Color(0.75f, 0.75f, 0.78f), TextAnchor.UpperLeft);
            float now = CrystalWarSystem.NowHours;
            for (int i = 0; i < book.News.Count && y + 19f <= bottom; i++)
            {
                float ago = Mathf.Max(0f, now - book.NewsHours[i]);
                string when = ago < 1f ? "now" : ago < 24f ? Mathf.FloorToInt(ago) + " h" : Mathf.FloorToInt(ago / 24f) + (ago < 48f ? " day" : " days");
                UIKit.Text(new Rect(x, y, 46f, 19f), when, 13, new Color(0.6f, 0.6f, 0.64f), TextAnchor.UpperLeft);
                UIKit.Text(new Rect(x + 48f, y, w - 48f, 19f), book.News[i], book.News[i].Length > 46 ? 13 : 14, new Color(0.88f, 0.88f, 0.9f), TextAnchor.UpperLeft);
                y += 19f;
            }
        }
    }
}
