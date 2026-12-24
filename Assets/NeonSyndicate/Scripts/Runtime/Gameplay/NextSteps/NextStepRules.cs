using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One good thing to do now, ready for a card.</summary>
    public sealed class NextStep
    {
        /// <summary>The kind of thing ("wild", "keep"), the same as long as the kind is the same.</summary>
        public string Id = "";
        public NextArea Area;
        /// <summary>At most five words, one sentence, and a few words.</summary>
        public string Title = "", Why = "", Reward = "";
        /// <summary>It only waits to be collected or spent.</summary>
        public bool Ready;
        /// <summary>What the button does, and the pause page it opens.</summary>
        public NextDo Do;
        public string Page = "";
        /// <summary>Where it is, when Placed.</summary>
        public Vector3 At;
        public bool Placed;
        /// <summary>The quest whose giver the map can track, or "".</summary>
        public string Quest = "";
        public float Score;
    }

    /// <summary>What NEXT showed lately, on the clock of played seconds, so that the same three do not stand there for ever.</summary>
    public sealed class NextMemory
    {
        /// <summary>The kinds on the page now, and since when.</summary>
        public readonly List<string> Shown = new List<string>();
        public readonly List<float> ShownAt = new List<float>();
        /// <summary>The kinds that had their time, the oldest first.</summary>
        public readonly List<string> Rested = new List<string>();

        /// <summary>Puts a kind at the end of the queue.</summary>
        public void Rest(string id)
        {
            Rested.Remove(id);
            Rested.Add(id);
            while (Rested.Count > NextStepRules.MaxRested) Rested.RemoveAt(0);
        }

        /// <summary>Remembers what is shown now; what was already there keeps its time.</summary>
        public void Keep(List<NextStep> steps, float now)
        {
            for (int i = Shown.Count - 1; i >= 0; i--)
            {
                string id = Shown[i];
                if (steps.Exists(s => s.Id == id)) continue;
                Shown.RemoveAt(i);
                ShownAt.RemoveAt(i);
            }
            foreach (NextStep s in steps)
            {
                if (s.Area == NextArea.Story || Shown.Contains(s.Id)) continue;
                Shown.Add(s.Id);
                ShownAt.Add(now);
                Rested.Remove(s.Id);
            }
        }

        /// <summary>Broken numbers of a save, and times that lie ahead (an older save was loaded), start again.</summary>
        public void Clean(float now)
        {
            while (ShownAt.Count < Shown.Count) ShownAt.Add(now);
            while (ShownAt.Count > Shown.Count) ShownAt.RemoveAt(ShownAt.Count - 1);
            for (int i = 0; i < ShownAt.Count; i++) if (float.IsNaN(ShownAt[i]) || ShownAt[i] > now) ShownAt[i] = now;
        }
    }

    /// <summary>
    /// What to do next. From a plain picture of the playthrough these rules make the list of everything that is open now
    /// and choose the best three: the story first while it is not finished, the other two from different areas, near things
    /// before far ones, and something else after about twenty minutes. Engine-free, tested offline.
    /// </summary>
    public static partial class NextStepRules
    {
        /// <summary>Cards on the page.</summary>
        public const int Cards = 3;
        /// <summary>A step makes room for another one after this many played seconds.</summary>
        public const float RestAfter = 1200f;
        public const int MaxRested = 12;
        public const int MaxTitleWords = 5, MaxTitleLength = 34, MaxRewardLength = 46;
        public const float ReadyBonus = 45f, StayBonus = 18f;

        // ------------------------------------------------------------------ choosing

        /// <summary>The three best things now. The memory makes sure that they change; it is brought up to date here.</summary>
        public static List<NextStep> Refresh(NextFacts f, NextMemory memory, float now)
        {
            List<NextStep> open = Options(f);
            if (memory == null) return Pick(open);
            memory.Clean(now);
            // What is over (a night, a ringing phone) comes back fresh the next time. While a mission runs a lot is only out of reach.
            if (!f.Busy) memory.Rested.RemoveAll(id => !open.Exists(s => s.Id == id));
            for (int i = memory.Shown.Count - 1; i >= 0; i--)
            {
                if (now - memory.ShownAt[i] < RestAfter) continue;
                if (!open.Exists(s => s.Area != NextArea.Story && !memory.Shown.Contains(s.Id))) { memory.ShownAt[i] = now; continue; }
                memory.Rest(memory.Shown[i]);
                memory.Shown.RemoveAt(i);
                memory.ShownAt.RemoveAt(i);
            }
            foreach (NextStep s in open)
            {
                int rest = memory.Rested.IndexOf(s.Id);
                if (memory.Shown.Contains(s.Id)) s.Score += StayBonus;
                else if (rest >= 0) s.Score -= ReadyBonus + 40f + 6f * rest;
            }
            List<NextStep> best = Pick(open);
            memory.Keep(best, now);
            return best;
        }

        /// <summary>
        /// Chooses from everything that is open: the story, then the highest scores, never two of one area. Of the things
        /// that only wait to be collected one is enough, unless there is nothing else.
        /// </summary>
        public static List<NextStep> Pick(List<NextStep> open)
        {
            List<NextStep> best = new List<NextStep>();
            if (open == null) return best;
            NextStep story = open.Find(s => s.Area == NextArea.Story);
            if (story != null) best.Add(story);
            List<NextStep> rest = open.FindAll(s => s.Area != NextArea.Story);
            // Equal scores keep the order of the areas, so the page does not jump.
            rest.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Area != b.Area ? a.Area.CompareTo(b.Area) : string.CompareOrdinal(a.Id, b.Id));
            for (int pass = 0; pass < 2; pass++)
                foreach (NextStep s in rest)
                {
                    if (best.Count >= Cards) return best;
                    if (best.Exists(b => b.Area == s.Area) || (pass == 0 && s.Ready && best.Exists(b => b.Ready))) continue;
                    best.Add(s);
                }
            return best;
        }

        /// <summary>What else only waits to be collected or spent: everything ready that has no card.</summary>
        public static List<NextStep> AlsoReady(List<NextStep> open, List<NextStep> shown)
        {
            return open == null ? new List<NextStep>() : open.FindAll(s => s.Ready && (shown == null || !shown.Exists(b => b.Id == s.Id)));
        }

        /// <summary>Which of the steps the quiet line names: the first one it did not name last time.</summary>
        public static NextStep ForLine(List<NextStep> steps, string last)
        {
            if (steps == null || steps.Count == 0) return null;
            NextStep other = steps.Find(s => s.Id != last);
            return other ?? steps[0];
        }

        // ------------------------------------------------------------------ small rules

        /// <summary>A place close by counts more, a far one less: 14 points beside the player, 0 at 600 m, -12 from 2400 m on.</summary>
        public static float Near(float metres)
        {
            return metres < 600f ? Mathf.Lerp(14f, 0f, metres / 600f) : Mathf.Lerp(0f, -12f, (metres - 600f) / 1800f);
        }

        /// <summary>A keep is suggested when the player is strong enough: levels 1 and 2 always, then from player level 5, 10 and 15.</summary>
        public static bool KeepFits(int keepLevel, int playerLevel)
        {
            return keepLevel <= 2 || playerLevel >= (keepLevel - 2) * 5;
        }

        /// <summary>The number of words in a title.</summary>
        public static int Words(string text)
        {
            return string.IsNullOrEmpty(text) ? 0 : text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        /// <summary>A title that fits a card, or the short one instead.</summary>
        public static string Short(string title, string instead)
        {
            string t = (title ?? "").Trim();
            return t.Length > 0 && t.Length <= MaxTitleLength && Words(t) <= MaxTitleWords ? t : instead;
        }

        /// <summary>The first two parts of a long reward ("1,500 vey, 200 Lumen, 1 skill point" gives "1,500 vey, 200 Lumen").</summary>
        public static string Cut(string reward)
        {
            string r = (reward ?? "").Trim().TrimEnd('.');
            string[] parts = r.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 2) r = parts[0] + ", " + parts[1];
            return r.Length > MaxRewardLength && parts.Length > 1 ? parts[0] : r;
        }

        /// <summary>What passing a story mission opens (0 is the prologue), or "".</summary>
        public static string StoryOpens(int mission)
        {
            switch (mission)
            {
                case 0: return "Super Leap and Glide";
                case 1: return "Flight";
                case 2: return "street races";
                case 3: return "calling stone work";
                case 4: return "a new crystal power";
                case 5: return "routs";
                default: return "";
            }
        }
    }
}
