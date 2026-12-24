using UnityEngine;

namespace NeonSyndicate
{
    // The words around the breaches: the lessons, the line on Pause > NEXT, the list on Pause > EXPLORE and the line on
    // Pause > STATS.
    public sealed partial class HordeSystem
    {
        private const int ToldMark = 1, ToldStreak = 2;
        private const string LessonOpen = "breach.open", LessonSwarm = "breach.swarm";
        private static readonly Color RowPlate = new Color(0.03f, 0.04f, 0.07f, 0.88f), RowWords = new Color(0.9f, 0.92f, 0.96f);

        private static void WriteLessons()
        {
            MoveBook.Add(LessonOpen, "Breaches", "Open a breach", "E", "Y",
                "A pillar of crystal light marks a breach. Step under the tear and open it: waves of swarmers, a boss and a chest. Going too far away folds it.");
            MoveBook.Add(LessonSwarm, "Breaches", "Against a swarm", "Hits, then R or X", "Hits, then X or LB + RT",
                "Swarmers fall to one blow. Sweep. Mark, then set off: it chains.");
        }

        /// <summary>The card of the first breach. The book shows each card once for a player.</summary>
        private static void Teach(PlayerController p)
        {
            MoveBook.Used(LessonOpen);
            MoveBook.Teach(LessonSwarm);
        }

        /// <summary>Once for each game: what the pillar is, and after the first win what the clock at the top means. Asked twice a second in quiet moments.</summary>
        private void Tell()
        {
            HordeSave book = Book;
            if ((book.Taught & ToldMark) == 0 && _marks.Count > 0 && _readyFor > 20f && Greater() == null && !CombatDirector.InCombat)
            {
                book.Taught |= ToldMark;
                Mark m = Nearest(Game.PlayerPosition);
                Note("A breach has torn open, " + Far(m) + ". Look for the pillar of light, or open the map.", 8f);
                MoveBook.Teach(LessonOpen);
                return;
            }
            if ((book.Taught & ToldStreak) != 0 || _streak <= 0 || (_prize != null && !_prize.Open)) return;
            book.Taught |= ToldStreak;
            Note("Open the next breach before the clock runs out: each one in a row pays more crystals and a better chest.", 8f);
        }

        private static string Far(Mark m)
        {
            Vector3 me = Game.PlayerPosition;
            return GuidanceRules04E.DistanceText(MathUtil.FlatDistance(me, m.At), QuestWorld.Direction(me, m.At));
        }

        private static string About(Mark m)
        {
            HordeTier t = HordeRules.Tier(m.Save.Tier);
            return RingRules.FamilyNames[m.Save.Family] + ". " + HordeRules.RegionName((HordeRegion)m.Save.Region) + ", " + Far(m) + ". " + t.Waves + " waves, then " + t.Boss + ".";
        }

        private static bool Show(Mark m)
        {
            if (Game.Gps == null) return false;
            Game.Gps.SetWaypoint(m.At);
            Note("Marked on the map: the breach in " + HordeRules.RegionName((HordeRegion)m.Save.Region) + ".", 5f);
            return true;
        }

        // ================================================================== Pause > NEXT

        /// <summary>The line "A breach is open" with its button. Returns the y below it (the same y when there is nothing to show).</summary>
        public static float NextLine(Rect body, float y, bool small, bool sample)
        {
            HordeSystem s = Instance;
            if (s == null || s._run != null || s._marks.Count == 0 || InVeil) return y;
            Mark m = s.Nearest(Game.PlayerPosition);
            float h = small ? 42f : 52f;
            Rect r = new Rect(body.x, y, body.width, h);
            Color tint = CrystalUi.Family(m.Family);
            UIKit.Rect(r, RowPlate);
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), tint);
            float bw = Mathf.Min(400f, r.width * 0.3f);
            if (UIKit.Button(new Rect(r.x + 16f, r.y + 5f, bw, h - 10f), "A breach is open", false, small ? 18 : 22) && !sample && Show(m) && Game.Menus != null) Game.Menus.Close();
            BreachLook.Icon(new Rect(r.x + bw + 28f, r.y + 5f, (h - 10f) * 0.8f, h - 10f), m.Family, m.Save.Tier);
            float x = r.x + bw + 40f + (h - 10f) * 0.8f;
            UIKit.Text(new Rect(x, r.y, r.xMax - x - 12f, h), HordeRules.Tier(m.Save.Tier).Name + ", tier " + m.Save.Tier + ", " + About(m), small ? 15 : 18, RowWords, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            return y + h + 8f;
        }

        // ================================================================== Pause > EXPLORE

        /// <summary>The breaches that stand now, each with a button that marks the way.</summary>
        public static void ExploreRows(Rect r, ref float y)
        {
            HordeSystem s = Instance;
            if (s == null) return;
            y += 14f;
            UIKit.Text(new Rect(r.x, y, r.width, 30f), "BREACHES", 22, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 34f;
            if (s._marks.Count == 0)
            {
                UIKit.Text(new Rect(r.x, y, r.width, 26f), PastPrologue ? "None is open right now. The next one tears open soon." : "They begin once your story has begun.", 17, RowWords, TextAnchor.MiddleLeft);
                y += 34f;
                return;
            }
            for (int i = 0; i < s._marks.Count; i++)
            {
                Mark m = s._marks[i];
                if (UIKit.Button(new Rect(r.x, y, 260f, 42f), HordeRules.Tier(m.Save.Tier).Name + ", tier " + m.Save.Tier, false, 17)) Show(m);
                BreachLook.Icon(new Rect(r.x + 272f, y + 1f, 32f, 40f), m.Family, m.Save.Tier);
                UIKit.Text(new Rect(r.x + 314f, y, r.width - 314f, 42f), About(m), 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
                y += 52f;
            }
        }

        // ================================================================== Pause > STATS

        /// <summary>One line: breaches closed, the best streak, the best wave of the endless breach.</summary>
        public static void StatsLine(Rect r)
        {
            HordeSave b = Book;
            int won = 0;
            for (int i = 0; i < b.WinsByTier.Length; i++) won += b.WinsByTier[i];
            UIKit.Text(r, "Breaches closed " + won + ", best streak " + b.BestStreak + ", endless breach: wave " + b.EndlessBest, 19, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        }
    }
}
