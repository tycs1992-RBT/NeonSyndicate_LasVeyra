using UnityEngine;

namespace NeonSyndicate
{
    // What the tiers and the Echoes ask, in words, and the F2 page.
    public sealed partial class HeartfallSystem
    {
        internal static string TierAsks(int tier)
        {
            switch (tier)
            {
                case 1: return "Tier 1: learn the four acts.";
                case 2: return "Tier 2: every blow is " + Harder(2) + " percent harder.";
                case 3: return "Tier 3: one more crystal fighter steps out with every wave.";
                case 4: return "Tier 4: every blow is " + Harder(4) + " percent harder than in the first. Keep every anchor.";
                default: return "Tier 5: nothing forgives you here.";
            }
        }

        /// <summary>By how many percent a blow of this tier is harder than one of the first. The words take it from the rules, so they stay true.</summary>
        private static int Harder(int tier) { return Mathf.RoundToInt((HeartfallRules.HarmScale(tier) - 1f) * 100f); }

        internal static string EchoesBring(int echoes)
        {
            switch (echoes)
            {
                case 0: return "Three anchors, one attacked at a time. Two pairs of Wardens.";
                case 1: return "Ashka of the Ember comes. Two anchors are attacked at once. Better rewards.";
                case 2: return "Ashka and Virel come. A third pair of Wardens waits. Better rewards still.";
                default: return "Ashka, Virel and Onn come. The Titan has two weak points that must break together. The best rewards.";
            }
        }

        internal static string LostAdvice(HeartAct act)
        {
            switch (act)
            {
                case HeartAct.Fall: return "Roll through the dust, and take the seals one by one.";
                case HeartAct.Storm: return "Let a full anchor sing when they stand thick round it.";
                case HeartAct.Wardens: return "Each pair has one answer: guard, cut, or both at once.";
                default: return "Stay off the ground, cut the strings, and keep your bond for the heart.";
            }
        }

        private Vector2 _scroll;

        private void DrawDebug(Rect area)
        {
            float y = area.y;
            UIKit.Text(new Rect(area.x, y, area.width, 60f), State, 15, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 66f;
            float w = (area.width - 30f) / 4f;
            for (int t = 1; t <= HeartfallRules.Tiers; t++) if (UIKit.Button(new Rect(area.x + ((t - 1) % 4) * (w + 10f), y + (t - 1) / 4 * 50f, w, 44f), "Call tier " + t, false, 18)) Call(t, 0);
            y += 106f;
            for (int e = 1; e < HeartfallRules.MostFighters; e++) if (UIKit.Button(new Rect(area.x + (e - 1) * (w + 10f), y, w, 44f), "Tier 1, " + e + " Echoes", false, 18)) Call(1, e);
            if (UIKit.Button(new Rect(area.x + 3f * (w + 10f), y, w, 44f), "End it", false, 18)) End(true);
            y += 56f;
            if (_run == null) return;
            if (UIKit.Button(new Rect(area.x, y, w, 44f), "To act 2", false, 18)) _run.Book.DebugAct(HeartAct.Storm);
            if (UIKit.Button(new Rect(area.x + w + 10f, y, w, 44f), "To act 3", false, 18)) _run.Book.DebugAct(HeartAct.Wardens);
            if (UIKit.Button(new Rect(area.x + 2f * (w + 10f), y, w, 44f), "To act 4", false, 18)) _run.Book.DebugAct(HeartAct.Titan);
            if (UIKit.Button(new Rect(area.x + 3f * (w + 10f), y, w, 44f), "Win", false, 18)) _run.Book.DebugAct(HeartAct.Won);
        }

        /// <summary>Ends the battle at once, without a page: for tests.</summary>
        public static void DebugLeave() { if (Instance != null && Running) Instance.End(true); }

        /// <summary>For the test bot: jumps to an act.</summary>
        public static void DebugTo(HeartAct act) { if (Instance != null && Instance._run != null) Instance._run.Book.DebugAct(act); }
        /// <summary>For the test bot: the running battle's fight with the Titan.</summary>
        public static TitanFight DebugTitan { get { return Instance != null ? Instance._titan : null; } }
        public static WardenPair DebugPair { get { return Instance != null ? Instance._pair : null; } }
        public static Scene Now { get { return Instance != null ? Instance._scene : Scene.None; } }
    }
}
