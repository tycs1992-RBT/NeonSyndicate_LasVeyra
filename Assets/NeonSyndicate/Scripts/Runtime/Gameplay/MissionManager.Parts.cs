using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Trying again: a failed long mission goes on from its last part, and the pause menu's BRIEF tab can restart or leave the
    /// running mission. So even a mission that went completely wrong never locks the player in.
    /// </summary>
    public sealed partial class MissionManager
    {
        /// <summary>Why the last mission failed (StoryWalk writes it into its report).</summary>
        public string LastFail { get; private set; } = "";

        private MissionDef _keptDef;
        private StoryPart _keptPart;
        private bool _usePart;

        /// <summary>A failed mission that can be tried again from the pause menu, or null.</summary>
        public MissionDef Failed { get { return Active == null ? _keptDef : null; } }

        /// <summary>The part a new try of the failed mission would start from (0: the beginning).</summary>
        public int FailedPart { get { return _keptDef != null ? _keptPart.Number : 0; } }

        /// <summary>Called when a mission starts: hands it the kept part, or forgets that part.</summary>
        private void TakePart(MissionContext ctx)
        {
            if (_usePart && _keptDef == ctx.Def)
            {
                ctx.From = _keptPart;
                ctx.Part = _keptPart;
            }
            _usePart = false;
            _keptDef = null;
        }

        /// <summary>Called when a mission fails: remembers how far it came.</summary>
        private void KeepPart(MissionContext ctx, string reason)
        {
            LastFail = reason ?? "";
            _keptDef = ctx.Def.Quiet ? null : ctx.Def;
            _keptPart = ctx.Part;
        }

        /// <summary>A new game or a loaded save starts without kept parts.</summary>
        private void DropPart()
        {
            _keptDef = null;
            _usePart = false;
            LastFail = "";
        }

        /// <summary>Where a new try starts: at the last part when there is one, or at the usual place.</summary>
        private Vector3 RetryPlace(MissionDef def, Vector3 usual)
        {
            if (def != _keptDef || _keptPart.Number <= 0) return usual;
            _usePart = true;
            return _keptPart.At;
        }

        /// <summary>Tries the failed mission again. fromPart false starts at its very beginning.</summary>
        public void TryAgain(bool fromPart)
        {
            if (Active != null || _keptDef == null) return;
            _retryDef = _keptDef;
            if (!fromPart) _keptPart = default;
            Retry();
        }

        /// <summary>Starts the running mission again, from its last part or from the beginning.</summary>
        public void RestartActive(bool fromPart)
        {
            MissionContext ctx = Active;
            if (ctx == null) return;
            Cleanup(false);
            KeepPart(ctx, "Started again by the player.");
            TryAgain(fromPart);
        }

        /// <summary>Ends the running mission without a pass. Its yellow marker starts it again whenever the player likes.</summary>
        public void LeaveActive()
        {
            MissionContext ctx = Active;
            if (ctx == null) return;
            Cleanup(false);
            CancelRetry();
            KeepPart(ctx, "Left by the player.");
            if (Game.Hud != null) Game.Hud.Notify("Mission stopped. The yellow marker on the map starts it again.", 5f);
        }

        /// <summary>
        /// The buttons under the current mission on the BRIEF tab. Returns true when one was pressed (the menu is closed then).
        /// </summary>
        public bool DrawBriefButtons(Rect r)
        {
            MissionDef def = Active != null ? Active.Def : _keptDef;
            if (def == null || !def.Story || !Story.Contains(def) || Game.Menus == null) return false;
            int part = Active != null ? Active.Part.Number : _keptPart.Number;
            float w = 300f, x = r.xMax - w;
            if (part > 0)
            {
                if (UIKit.Button(new Rect(x - (w + 12f) * 2f, r.y, w, r.height), "Go on from the last part", false, 18)) return Again(true);
            }
            if (UIKit.Button(new Rect(x - (w + 12f), r.y, w, r.height), "Start it from the beginning", false, 18)) return Again(false);
            if (Active != null && UIKit.Button(new Rect(x, r.y, w, r.height), "Leave this mission", false, 18))
            {
                Game.Menus.Close();
                LeaveActive();
                return true;
            }
            return false;
        }

        private bool Again(bool fromPart)
        {
            Game.Menus.Close();
            if (Active != null) RestartActive(fromPart);
            else TryAgain(fromPart);
            return true;
        }
    }
}
