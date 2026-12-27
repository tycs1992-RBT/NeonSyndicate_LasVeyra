using UnityEngine;

namespace NeonSyndicate
{
    // For trying the ring out and for the test bot: debug calls that work from anywhere, and the F2 page "Proving Ring".
    public sealed partial class RingSystem
    {
        /// <summary>Begins the guided first bout now (he is brought to the floor). False when it cannot begin.</summary>
        public static bool DebugFirstBout() { return Instance != null && Instance.DebugBegin(RingMode.First, null); }

        /// <summary>
        /// Begins a bout now. "" is the bout the panel shows; words choose it ("5 ember striker elite slow", "3 mixed",
        /// "1 void captain"); "trial:claws" or "trial:9" begins a trial; "endless" the breach without an end.
        /// </summary>
        public static bool DebugBout(string what)
        {
            RingSystem r = Instance;
            if (r == null) return false;
            what = (what ?? "").Trim().ToLowerInvariant();
            if (what == "endless") return r.DebugBegin(RingMode.Endless, null);
            if (what == "hands") return r.DebugBegin(RingMode.Hands, null);
            if (what.StartsWith("rival"))
            {
                int fight;
                r._rivalFight = int.TryParse(what.Substring(5).Trim(), out fight) ? Mathf.Clamp(fight, 1, RivalRules.Fights) : 1;
                return r.DebugBegin(RingMode.Rival, null);
            }
            if (what.StartsWith("trial:"))
            {
                TrialDef d = RingTrials.Find(what.Substring(6).Trim());
                return d != null && r.DebugBegin(RingMode.Trial, d);
            }
            r.SeedSetup();
            RingSetup s = r._setup;
            string[] words = what.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                int n;
                if (int.TryParse(w, out n)) { s.Number = n; continue; }
                if (w == "elite") { s.Rank = 1; continue; }
                if (w == "captain") { s.Rank = 2; continue; }
                if (w == "ordinary") { s.Rank = 0; continue; }
                if (w == "slow") { s.SlowSigns = true; continue; }
                if (w == "mixed") { s.Kind = s.Family = 4; continue; }
                for (int k = 0; k < 4; k++)
                {
                    if (w.Length > 3 && RingRules.KindNames[k].ToLowerInvariant().StartsWith(w)) s.Kind = k;
                    if (RingRules.FamilyNames[k].ToLowerInvariant() == w) s.Family = k;
                }
            }
            s.Fix(BondSystem.LoanNames.Length);
            return r.DebugBegin(RingMode.Free, null);
        }

        /// <summary>The running bout is won at once: every echo breaks. False when no bout runs.</summary>
        public static bool DebugWin()
        {
            RingSystem r = Instance;
            if (r == null || !r._fighting) return false;
            r._tally.Fallen += r._slots.Count + r._queue.Count;
            r._clockOn = true;
            if (r._clock < 0.1f) r._clock = r._tally.Seconds = 0.1f;
            r.Finish(RingEnd.Won, null);
            return true;
        }

        /// <summary>Ends the running bout as if he had left the floor. False when no bout runs.</summary>
        public static bool DebugEnd()
        {
            RingSystem r = Instance;
            if (r == null || !r._fighting) return false;
            r.Finish(RingEnd.Left, null);
            return true;
        }

        /// <summary>Opens the panel now, wherever he stands. False when something else owns the screen.</summary>
        public static bool DebugPanel()
        {
            RingSystem r = Instance;
            if (r == null || r._fighting || r._panel == null) return false;
            r.SeedSetup();
            return r._panel.Open(RingPanel.Page.Choose);
        }

        /// <summary>One line about the ring for logs and the test bot.</summary>
        public static string DebugState()
        {
            RingSystem r = Instance;
            if (r == null) return "no ring system";
            return "place " + (r._place != null) + ", keeper " + (r._keeper != null) + ", bout " + r._fighting + " (" + r._mode + "), echoes " + r.Alive() + ", waiting " + r._queue.Count +
                   ", lending " + r._loan + ", first done " + FirstDone + ", last " + LastEnd + " " + RingRules.Clock(LastSeconds) + " answers " + LastAnswers + " damage " + LastDamage.ToString("0");
        }

        private bool DebugBegin(RingMode mode, TrialDef d)
        {
            if (_fighting) Finish(RingEnd.Left, null);
            if (_place == null) _place = RingPlace.Instance ?? RingPlace.Build();
            string why;
            if (Begin(mode, d, out why)) return true;
            Log.Info(LogPrefix + "Debug bout refused: " + why);
            return false;
        }

        private Vector2 _debugScroll;

        private void DrawDebug(Rect body)
        {
            float x = body.x, y = body.y, w = body.width;
            UIKit.Text(new Rect(x, y, w, 26f), "PROVING RING", 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 30f;
            UIKit.Text(new Rect(x, y, w, 44f), DebugState(), 16, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 50f;
            string[] labels = { "First bout", "Bout as chosen", "Win now", "End bout", "3 mixed", "1 void captain", "10 mixed" };
            float bw = (w - 6f * 8f) / 7f;
            for (int i = 0; i < labels.Length; i++)
            {
                if (!UIKit.Button(new Rect(x + i * (bw + 8f), y, bw, 40f), labels[i], false, 16)) continue;
                // The debug menu pauses the game: the bout begins as soon as it is closed.
                if (Game.Menus != null && i != 2 && i != 3) Game.Menus.Close();
                switch (i)
                {
                    case 0: DebugFirstBout(); break;
                    case 1: DebugBout(""); break;
                    case 2: DebugWin(); break;
                    case 3: DebugEnd(); break;
                    case 4: DebugBout("3 mixed ordinary"); break;
                    case 5: DebugBout("1 void striker captain"); break;
                    default: DebugBout("10 mixed ordinary"); break;
                }
            }
            y += 50f;
            UIKit.Text(new Rect(x, y, w, 24f), "Trials (begin at once):", 17, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 28f;
            bw = (w - 3f * 8f) / 4f;
            for (int i = 0; i < RingTrials.Count; i++)
            {
                if (!UIKit.Button(new Rect(x + (i % 4) * (bw + 8f), y + (i / 4) * 46f, bw, 38f), RingTrials.All[i].Name, false, 16)) continue;
                if (Game.Menus != null) Game.Menus.Close();
                DebugBout("trial:" + i);
            }
            y += 3f * 46f + 6f;
            for (int i = 1; i <= RivalRules.Fights; i++)
            {
                if (!UIKit.Button(new Rect(x + 320f + (i - 1) * 190f, y, 180f, 38f), "Rival, fight " + i, false, 16)) continue;
                if (Game.Menus != null) Game.Menus.Close();
                DebugBout("rival" + i);
            }
            if (UIKit.Button(new Rect(x, y, 300f, 38f), "Forget the first bout and medals", false, 16))
            {
                BattleSave s = Save;
                s.Ring = 0;
                s.Trials = 0;
                for (int i = 0; i < s.TrialBest.Length; i++) s.TrialBest[i] = 0f;
                for (int i = 0; i < s.TrialMedal.Length; i++) s.TrialMedal[i] = 0;
            }
        }
    }
}
