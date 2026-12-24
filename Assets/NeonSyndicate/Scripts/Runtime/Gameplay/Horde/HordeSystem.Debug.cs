using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    // F2 > Hordes and the calls for the test bot. Every call is one line of C# and answers with words.
    public sealed partial class HordeSystem
    {
        private const string NotReady = "The horde system is not ready.";
        private int _debugFamily;

        /// <summary>Opens a breach 20 m in front of him at once. It pays like one of the map. Tier 1 to 5, family 0 Ember, 1 Storm, 2 Void, 3 Glass.</summary>
        public static string DebugOpen(int tier, int family)
        {
            HordeSystem s = Instance;
            PlayerController p = Game.Player;
            if (s == null || p == null) return NotReady;
            if (s._run != null) s.Lose("another debug breach", true);
            tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            Vector3 at = p.transform.position + MathUtil.Flat(p.transform.forward).normalized * 20f;
            float land;
            // From well above, or a tear 20 m on may stand under a rise of the wilds.
            if (CreatureDirector.GroundAt(at, 14f, out land) && Mathf.Abs(land - at.y) < 14f) at.y = land; else at = Floor(at);
            bool ok = s.Begin(new Run
            {
                Kind = HordeKind.Breach, At = at, Centre = at, Reach = HordeRules.LeaveAt, Tier = tier, Waves = HordeRules.Tier(tier).Waves, Family = (WarFamily)Mathf.Clamp(family, 0, 3), Boss = true
            });
            return ok ? DebugState() : "It did not open. The reason is in the Console.";
        }

        /// <summary>Breaks this wave (or ends the pause), so that the next step comes now.</summary>
        public static string DebugWave()
        {
            HordeSystem s = Instance;
            if (s == null) return NotReady;
            Run r = s._run;
            if (r == null) return "No breach runs.";
            switch (r.Stage)
            {
                case HordeStage.Opening:
                case HordeStage.Breath: r.T = 60f; break;
                case HordeStage.Wave:
                    s.SendFoesAway(1.4f);
                    r.Queue.Clear();
                    r.Poured = r.Total;
                    r.Swarm.ShatterAll();
                    s.EndWave(r);
                    break;
                case HordeStage.Boss: return DebugWin();
            }
            return DebugState();
        }

        /// <summary>Wins the breach now, with the pay of its boss and the chest.</summary>
        public static string DebugWin()
        {
            HordeSystem s = Instance;
            if (s == null) return NotReady;
            Run r = s._run;
            if (r == null) return "No breach runs.";
            if (r.Kind == HordeKind.Endless) return "The endless breach has no end: use DebugWave or end the bout.";
            if (r.Stage >= HordeStage.Falling) return DebugState();
            StopPour(r);
            s.SendFoesAway(1.4f);
            r.Queue.Clear();
            if (r.Leader != null) r.Leader.Fold();
            r.Leader = null;
            r.Swarm.Angry = false;
            r.Swarm.ShatterAll();
            if (r.Boss) s.PayBoss(r);
            Go(r, HordeStage.Falling);
            return DebugState();
        }

        /// <summary>So many swarmers now: more for the wave that runs, or a new breach whose first wave has this many.</summary>
        public static string DebugSwarm(int bodies)
        {
            HordeSystem s = Instance;
            if (s == null) return NotReady;
            bodies = Mathf.Clamp(bodies, 1, 400);
            if (s._run == null || s._run.Stage != HordeStage.Wave)
            {
                if (s._run == null) DebugOpen(2, 0);
                if (s._run == null) return "It did not open. The reason is in the Console.";
                s._run.Total = 0;
                s.StartWave(s._run, 1);
            }
            s._run.Total += bodies;
            s._run.T = Mathf.Min(s._run.T, 1f);
            return DebugState();
        }

        /// <summary>The most swarmers at once from now on; 0 lets the game choose by its frame time again.</summary>
        public static string DebugCap(int n)
        {
            if (Instance == null) return NotReady;
            Instance._capForced = n <= 0 ? 0 : Mathf.Clamp(n, 4, SwarmMesh.Most);
            return "At most " + Instance.Cap + " swarmers at once" + (n <= 0 ? " (chosen by the frame time)." : " (forced).");
        }

        /// <summary>The boss of a tier alone in front of him, with twelve swarmers. Null when it cannot stand here.</summary>
        public static HordeBoss DebugBoss(int tier)
        {
            if (Instance != null && Instance._run != null) Instance.Lose("a debug boss", true);
            return HordeBoss.DebugStart(tier);
        }

        /// <summary>Folds the breach that runs, as if he had left it; without one it takes a debug boss and its swarm away.</summary>
        public static string DebugFold()
        {
            if (Instance == null) return NotReady;
            if (Instance._run == null) return DropStrays() ? "The debug boss and its swarm are gone." : "No breach runs.";
            Instance.Lose("debug", false);
            return DebugState();
        }

        /// <summary>Sets the streak, with a full clock.</summary>
        public static string DebugStreak(int n)
        {
            if (Instance == null) return NotReady;
            Instance._streak = Mathf.Clamp(n, 0, HordeRules.TopStreak);
            Instance._streakLeft = Instance._streak > 0 ? HordeRules.StreakSeconds : 0f;
            return DebugState();
        }

        /// <summary>Starts the endless breach on the floor of the Proving Ring.</summary>
        public static string DebugEndless()
        {
            if (RingSystem.Instance == null) return "There is no Proving Ring.";
            return RingSystem.DebugBout("endless") ? DebugState() : "The bout did not begin. The reason is in the Console.";
        }

        /// <summary>Everything about the breaches in one line.</summary>
        public static string DebugState()
        {
            HordeSystem s = Instance;
            if (s == null) return NotReady;
            StringBuilder b = new StringBuilder();
            Run r = s._run;
            if (r == null) b.Append("no breach runs; last: ").Append(string.IsNullOrEmpty(LastEnd) ? "none" : LastEnd + " after " + LastSeconds.ToString("0") + " s, " + LastKills + " kills");
            else
            {
                b.Append(r.Kind).Append(" tier ").Append(r.Tier).Append(' ').Append(r.Family).Append(", ").Append(r.Stage).Append(' ').Append(r.T.ToString("0.0")).Append(" s, wave ").Append(r.Wave).Append(" of ").Append(r.Kind == HordeKind.Endless ? 0 : r.Waves);
                b.Append(", poured ").Append(r.Poured).Append('/').Append(r.Total).Append(", alive ").Append(r.Swarm != null ? r.Swarm.Alive : 0).Append(", full ").Append(s.FoesAlive).Append(" (").Append(r.Queue.Count).Append(" wait)");
                b.Append(", boss ").Append(r.Leader == null ? "none" : HordeBoss.Name(BossTier(r)) + " " + Mathf.RoundToInt(r.Leader.HealthShare * 100f) + "%");
                b.Append(", kills ").Append(r.Kills).Append('+').Append(r.Foes).Append(", crystals ").Append(r.Crystals).Append(", away ").Append(r.Away.ToString("0.0")).Append(" s, time ").Append(r.Clock.ToString("0")).Append(" s");
            }
            b.Append(" | streak ").Append(s._streak).Append(" (").Append(s._streakLeft.ToString("0")).Append(" s)");
            b.Append(", chest ").Append(s._prize == null ? "none" : s._prize.Rarity + (s._prize.Open ? " open" : " shut"));
            b.Append(", marks ").Append(s._marks.Count).Append(s._search != null ? " (looking)" : "").Append(", next in ").Append(Mathf.Max(0f, s._nextMarkIn).ToString("0")).Append(" s");
            b.Append(" | in breach ").Append(InBreach).Append(", quiet ").Append(LocalQuiet.Holds(QuietKey)).Append(", wardens off ").Append(Game.Wanted != null && Game.Wanted.Suppressed);
            b.Append(" | cap ").Append(s.Cap).Append(s._capForced > 0 ? " forced" : "").Append(", swarm ").Append(HordeSwarm.Cost.ToString("0.00")).Append(" ms, breach ").Append(s._cost.ToString("0.000")).Append(" ms");
            HordeSave k = Book;
            b.Append(" | won ");
            for (int i = 0; i < k.WinsByTier.Length; i++) b.Append(i > 0 ? "/" : "").Append(k.WinsByTier[i]);
            b.Append(", first wins paid ").Append(k.FirstWins).Append(", best streak ").Append(k.BestStreak).Append(", kills ").Append(k.Kills).Append(", endless ").Append(k.EndlessBest);
            string why = r == null ? Problem() : null;
            if (why != null) b.Append(" | shut now: ").Append(why);
            return b.ToString();
        }

        /// <summary>The marks with their places, and why other places were refused in the last search.</summary>
        public static string DebugMarks()
        {
            HordeSystem s = Instance;
            if (s == null) return NotReady;
            StringBuilder b = new StringBuilder();
            Vector3 me = Game.PlayerPosition;
            for (int i = 0; i < s._marks.Count; i++)
            {
                Mark m = s._marks[i];
                b.Append(i + 1).Append(". ").Append(m.Label).Append(' ').Append(m.Family).Append(" in ").Append(HordeRules.RegionName((HordeRegion)m.Save.Region)).Append(" at ").Append(m.At.ToString("0"));
                b.Append(", ").Append(MathUtil.FlatDistance(me, m.At).ToString("0")).Append(" m, day ").Append(m.Save.Day).Append(m.Tear != null ? ", tear" : m.Pillar != null ? ", pillar" : "");
                if (m.ClosedUntil > Time.time) b.Append(", shut for ").Append((m.ClosedUntil - Time.time).ToString("0")).Append(" s");
                b.Append('\n');
            }
            if (s._marks.Count == 0) b.Append("No mark stands. ");
            b.Append(PastPrologue ? "" : "Marks wait for the end of the prologue. ").Append("Refused in the last search: ").Append(s.Refusals()).Append('.');
            return b.ToString();
        }

        /// <summary>Goes to the nearest mark (for tests).</summary>
        public static string DebugGo()
        {
            HordeSystem s = Instance;
            Mark m = s != null ? s.Nearest(Game.PlayerPosition) : null;
            if (m == null || Game.Player == null || Game.Player.InVehicle) return "No mark stands, or he is not on foot.";
            Vector3 at = PedManager.Ground(m.At + Vector3.back * 14f + Vector3.up * 2f);
            Game.Player.Teleport(at + Vector3.up * 0.1f, 0f);
            return "At " + m.Label + ".";
        }

        /// <summary>Closes every mark, so that new ones are looked for around him.</summary>
        public static string DebugNewMarks()
        {
            HordeSystem s = Instance;
            if (s == null || s._run != null) return s == null ? NotReady : "A breach runs.";
            for (int i = s._marks.Count - 1; i >= 0; i--) s.CloseMark(s._marks[i], false);
            s._nextMarkIn = 0f;
            s._readyFor = Mathf.Max(s._readyFor, ReadyAfter);
            return "The marks are closed. New ones open in a few seconds.";
        }

        // ================================================================== F2 > Hordes

        private void DrawDebug(Rect body)
        {
            float x = body.x, y = body.y, w = body.width;
            UIKit.Text(new Rect(x, y, w, 26f), "HORDES", 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 30f;
            UIKit.Text(new Rect(x, y, w, 66f), DebugState(), 15, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 72f;
            for (int f = 0; f < 4; f++)
                if (UIKit.Button(new Rect(x + f * 150f, y, 142f, 34f), RingRules.FamilyNames[f], _debugFamily == f, 16)) _debugFamily = f;
            y += 42f;
            // The debug menu pauses the game: what begins here goes on as soon as it is closed.
            string[] top = { "Open tier 1", "Open tier 2", "Open tier 3", "Open tier 4", "Open tier 5" };
            int hit = Buttons(x, ref y, w, top);
            if (hit >= 0) CloseThen(DebugOpen(hit + 1, _debugFamily));
            string[] boss = { "Boss 1", "Boss 2", "Boss 3", "Boss 4", "Boss 5" };
            hit = Buttons(x, ref y, w, boss);
            if (hit >= 0)
            {
                if (Game.Menus != null) Game.Menus.Close();
                DebugBoss(hit + 1);
            }
            string[] run = { "Next step", "Win now", "Fold", "60 swarmers", "Endless", "Streak 3" };
            hit = Buttons(x, ref y, w, run);
            if (hit == 0) CloseThen(DebugWave());
            else if (hit == 1) CloseThen(DebugWin());
            else if (hit == 2) CloseThen(DebugFold());
            else if (hit == 3) CloseThen(DebugSwarm(60));
            else if (hit == 4) CloseThen(DebugEndless());
            else if (hit == 5) DebugStreak(3);
            string[] more = { "Cap by frame time", "Cap 60", "Cap 40", "Cap 20", "Go to a mark", "New marks" };
            hit = Buttons(x, ref y, w, more);
            if (hit == 0) DebugCap(0);
            else if (hit == 1) DebugCap(60);
            else if (hit == 2) DebugCap(40);
            else if (hit == 3) DebugCap(20);
            else if (hit == 4) CloseThen(DebugGo());
            else if (hit == 5) CloseThen(DebugNewMarks());
            UIKit.Text(new Rect(x, y, w, 120f), DebugMarks(), 15, new Color(0.85f, 0.88f, 0.94f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        private static int Buttons(float x, ref float y, float w, string[] labels)
        {
            float bw = (w - (labels.Length - 1) * 8f) / labels.Length;
            int hit = -1;
            for (int i = 0; i < labels.Length; i++) if (UIKit.Button(new Rect(x + i * (bw + 8f), y, bw, 36f), labels[i], false, 16)) hit = i;
            y += 44f;
            return hit;
        }

        private static void CloseThen(string said)
        {
            if (Game.Menus != null) Game.Menus.Close();
            Log.Info(LogPrefix + said);
        }
    }
}
