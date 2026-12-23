using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The F2 page "Home base" and the debug calls behind it: set any module level, start a night now, jump to a wave, win
    /// or lose it, force a counterattack, a street fight, a Veil surge or the dawn report. Every one also works from code
    /// through HearthSystem.Instance. Console lines of the home base start with [HOME].
    /// </summary>
    public sealed partial class HearthSystem
    {
        /// <summary>True only inside a debug start: the echo and once-a-day rules are skipped.</summary>
        private bool _force;

        /// <summary>Debug: sets a module's level (0 to 3) and shows it at once.</summary>
        public void DebugLevel(HearthModule m, int level)
        {
            if (_book.Stage == NightStage.Running) return;
            _book.DebugSet(m, level);
            _book.Repair();
            _yardKey = -1;
        }

        /// <summary>Debug: takes the player home (the yard, facing the gate).</summary>
        public bool DebugHome()
        {
            Vector3 core;
            if (Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out core) || Game.Root == null) return false;
            Game.Root.TeleportPlayer(core + new Vector3(2.5f, 0.1f, 4f));
            return true;
        }

        /// <summary>Debug: goes home and starts a night at once, even without an echo or twice a day. Null or the reason why not.</summary>
        public string DebugNight()
        {
            if (!_mine) return "Hearthspire is not claimed yet.";
            if (_book.Stage == NightStage.Running) return "A night runs already.";
            if (!AtHome) DebugHome();
            _book.DebugFreshDay();
            _force = true;
            string why;
            try { BeginNight(true, out why); }
            finally { _force = false; }
            return why;
        }

        /// <summary>Debug: jumps to a wave (1 is the first; one more than the last is the boss).</summary>
        public bool DebugWave(int wave)
        {
            if (_fight == null) return false;
            ClearFoes();
            ClearSpits();
            _wave = Mathf.Clamp(wave - 1, 0, _fight.Waves);
            Enter(Part.Break);
            _partTime = ShatterNightRules.BreakSeconds - 1f;
            return true;
        }

        /// <summary>Debug: ends the running night as held or lost.</summary>
        public bool DebugEnd(bool held)
        {
            if (_fight == null) return false;
            EndNight(held);
            return true;
        }

        /// <summary>Debug: a counterattack on the first claimed keep, now. The player should be there.</summary>
        public string DebugCounterattack()
        {
            SiegeBook war = War;
            for (int i = 0; war != null && i < war.Count; i++)
            {
                KeepStatus s = war.Status(war.IdAt(i));
                if (s == null || s.State != SiegeState.Claimed) continue;
                CrystalWarSystem.Instance.DebugTravel(war.IdAt(i), false);
                return CrystalWarSystem.Instance.DebugStartCounterattack(war.IdAt(i)) ? null : "Another fight runs already.";
            }
            return "No keep is claimed yet.";
        }

        /// <summary>Debug: a street fight close by, now.</summary>
        public string DebugSkirmish()
        {
            if (_fightInTown != null) _fightInTown.End(false);
            return StartSkirmish(true);
        }

        /// <summary>Debug: a Veil surge close by, now.</summary>
        public string DebugSurge()
        {
            if (_surge != null) _surge.End(false);
            return StartSurge(true);
        }

        /// <summary>Debug: the dawn report, now (with at least one line, so there is something to see).</summary>
        public void DebugDawn()
        {
            if (_records.Count == 0) Record("This report was called by hand");
            if (_book.LastReportDay < 0) _book.LastReportDay = 0;
            Dawn();
        }

        private void DrawDebug(Rect r)
        {
            if (this == null) return;
            float x = r.x, y = r.y, bw = 214f, bh = 38f, gap = 10f;
            UIKit.Text(new Rect(x, y, r.width, 28f), "HOME BASE (Console prefix [HOME])", 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 30f;
            string night = _fight != null ? "wave " + (_wave + 1) + " of " + _fight.Waves + ", " + _part + ", " + _foes.Count + " bodies, ward " + Mathf.RoundToInt(_fight.Ward) + " of " + Mathf.RoundToInt(_fight.WardMax) : NightProblem() ?? "can be called now";
            UIKit.Text(new Rect(x, y, r.width, 46f), "Mine: " + (_mine ? "yes" : "no") + "   day " + Day + ", hour " + Hour.ToString("0.0") + "   night: " + _book.Stage + " (" + night + ")   held " + _book.NightsWon + ", lost " + _book.NightsLost +
                       ", last day " + _book.LastNightDay + "   modules " + (_book.Offline ? "DARK" : "lit") + "   chest " + _book.Chest + "   street fight " + (_fightInTown != null ? "on" : "off") + "   surge " + (_surge != null ? "on" : "off"),
                       16, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 52f;
            for (int m = 0; m < HearthRules.Modules; m++)
            {
                HearthModule module = (HearthModule)m;
                UIKit.Text(new Rect(x, y, 200f, bh), HearthRules.NameOf(module), 18, LookPower.Light(HearthRules.FamilyOf(module)), TextAnchor.MiddleLeft, FontStyle.Bold);
                for (int level = 0; level <= HearthRules.MaxLevel; level++)
                    if (UIKit.Button(new Rect(x + 204f + level * 84f, y, 76f, bh), "" + level, _book.Built(module) == level, 18)) DebugLevel(module, level);
                y += bh + 6f;
            }
            y += 6f;
            if (UIKit.Button(new Rect(x, y, bw, bh), "Go home", false, 16)) DebugHome();
            if (UIKit.Button(new Rect(x + (bw + gap), y, bw, bh), "Shatter Night now", false, 16)) Tell(DebugNight());
            if (UIKit.Button(new Rect(x + (bw + gap) * 2f, y, bw, bh), "Next wave", false, 16)) Tell(DebugWave(_wave + (_part == Part.Break ? 1 : 2)) ? null : "No night runs.");
            if (UIKit.Button(new Rect(x + (bw + gap) * 3f, y, bw, bh), "The boss", false, 16)) Tell(DebugWave(99) ? null : "No night runs.");
            y += bh + 6f;
            if (UIKit.Button(new Rect(x, y, bw, bh), "Win the night", false, 16)) Tell(DebugEnd(true) ? null : "No night runs.");
            if (UIKit.Button(new Rect(x + (bw + gap), y, bw, bh), "Lose the night", false, 16)) Tell(DebugEnd(false) ? null : "No night runs.");
            if (UIKit.Button(new Rect(x + (bw + gap) * 2f, y, bw, bh), "Repair", false, 16))
            {
                _book.Repair();
                _yardKey = -1;
            }
            if (UIKit.Button(new Rect(x + (bw + gap) * 3f, y, bw, bh), "Dawn report", false, 16)) DebugDawn();
            y += bh + 6f;
            if (UIKit.Button(new Rect(x, y, bw, bh), "Counterattack", false, 16)) Tell(DebugCounterattack());
            if (UIKit.Button(new Rect(x + (bw + gap), y, bw, bh), "Street fight", false, 16)) Tell(DebugSkirmish());
            if (UIKit.Button(new Rect(x + (bw + gap) * 2f, y, bw, bh), "Veil surge", false, 16)) Tell(DebugSurge());
            if (UIKit.Button(new Rect(x + (bw + gap) * 3f, y, bw, bh), "Waygate ready", false, 16)) _waygateReadyAt = 0f;
        }

        private static void Tell(string problem)
        {
            Note(problem ?? "Done. Close this menu.", 3f);
        }
    }
}
