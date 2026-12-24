using UnityEngine;

namespace NeonSyndicate
{
    // For testers: jump straight to the duel, end it, read its state. Nothing here runs unless it is called.
    public sealed partial class PrologueDuel
    {
        /// <summary>
        /// Starts the prologue and goes straight to the duel: the opening scene is skipped and Malik is put at the cyan light.
        /// A game must be running (New Game or Free Roam). The prologue then plays on from the duel as usual.
        /// </summary>
        public static string DebugJump()
        {
            MissionManager m = Game.Missions;
            if (m == null || Game.Player == null || m.Story.Count == 0) return "No game is running. Start New Game first.";
            if (Running) return "The duel is running: " + DebugState();
            if (StoryWalk.Busy) return "The story walk is running.";
            m.DebugStart(0);
            new GameObject("Prologue duel jump").AddComponent<Jumper>();
            return "The prologue starts and jumps to the duel.";
        }

        /// <summary>The echo falls now, as if it had been beaten (the lessons that are left are passed over).</summary>
        public static string DebugWin()
        {
            if (!Running) return "No duel is running.";
            if (_live._echo == null) return "The echo has not stepped out yet.";
            _live._fell = true;
            return "The echo falls.";
        }

        /// <summary>Ends the duel as if he had walked away.</summary>
        public static string DebugLeave()
        {
            if (!Running) return "No duel is running.";
            _live.End(DuelEnd.Left);
            return "The duel is over: left.";
        }

        /// <summary>One line about the duel: the beat, the count, the times, the health of both.</summary>
        public static string DebugState()
        {
            if (!Running) return "No duel. Last: " + LastEnd + " after " + PrologueDuelRules.Clock(LastSeconds) + ", lessons by hand " + LastLearned + ".";
            PrologueDuel d = _live;
            PlayerController p = Game.Player;
            string echo = d._echo != null && d._echo.Health != null ? Mathf.RoundToInt(d._echo.Health.Health) + " of " + Mathf.RoundToInt(d._echo.Health.MaxHealth) : "not there";
            string malik = p != null && p.Health != null ? Mathf.RoundToInt(p.Health.Health) + " of " + Mathf.RoundToInt(p.Health.MaxHealth) : "none";
            return d._stage + " " + d._count + " of " + PrologueDuelRules.Need(d._stage) + ", beat " + PrologueDuelRules.Clock(d._stageT) + ", fight " + PrologueDuelRules.Clock(d._fought)
                + ", echo " + echo + ", Malik " + malik + ", off hand " + Gauntlets.Off + (d._lent ? " (lent)" : "") + ", hint: " + d._shown;
        }

        /// <summary>Brings the prologue to the duel: ends the talks and puts the player at the place the step waits for.</summary>
        private sealed class Jumper : MonoBehaviour
        {
            private float _age, _next;

            private void Update()
            {
                _age += Time.unscaledDeltaTime;
                MissionManager m = Game.Missions;
                MissionContext c = m != null ? m.Active : null;
                PlayerController p = Game.Player;
                if (Running || c == null || p == null || c.Def == null || m.Story.Count == 0 || c.Def != m.Story[0] || _age > 40f)
                {
                    Destroy(gameObject);
                    return;
                }
                StepInfo s = c.Now;
                if (s.Kind == StepKind.Talk)
                {
                    c.SkipTalk();
                    return;
                }
                if (s.Kind != StepKind.GoTo || Time.unscaledTime < _next) return;
                _next = Time.unscaledTime + 0.5f;
                if (p.InVehicle) p.ExitVehicleImmediate(false);
                p.Teleport(GameRoot.FindGround(s.Pos) + Vector3.up * 0.05f, p.transform.eulerAngles.y);
                if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
            }
        }
    }
}
