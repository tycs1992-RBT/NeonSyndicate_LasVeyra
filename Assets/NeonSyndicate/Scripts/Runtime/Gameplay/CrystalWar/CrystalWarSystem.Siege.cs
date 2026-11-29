using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The siege at one keep, as the player meets it: the request that begins (or resumes) it, and the Heartshard's own
    /// use prompt. Every change is a request to the book; this file only forwards and shows.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>
        /// Asks the book to begin the siege at a keep (or to resume a paused one). The book refuses while the war is closed,
        /// during a story mission and while a counterattack is being fought.
        /// </summary>
        private bool TryBeginSiege(KeepView view)
        {
            if (Book == null || view == null) return false;
            string id = view.Definition.id;
            KeepStatus before = Book.Status(id);
            if (before == null || !Book.Begin(id, WarOpen, StoryMission)) return false;
            bool resumed = before.State != SiegeState.Dormant;
            Color glow = KeepLook.Glow(view.Family);
            if (resumed) Banner("SIEGE RESUMED", view.Definition.title + ": everything you broke is still broken.", glow, 5f);
            else Banner(view.Definition.title.ToUpperInvariant() + " ALERTED",
                        "Break the " + before.Pylons + " ward pylons (aim for their glowing weak points), then siphon the Heartshard.", glow, 6f);
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Alarm, view.Center + Vector3.up * 6f, 0.9f, 1f, 200f);
            Log.Info(LogPrefix + view.Definition.title + (resumed ? ": siege resumed." : ": siege begun (alerted)."));
            RefreshViews(true);
            RaiseGarrison(view);
            return true;
        }

        /// <summary>The Heartshard offers its use only when it has something to do.</summary>
        public bool HeartshardUsable(KeepView view)
        {
            KeepStatus s = view != null && Book != null ? Book.Status(view.Definition.id) : null;
            return s != null && (s.AwaitingChoice || (s.State == SiegeState.Claimed && !s.AttackRunning));
        }

        public string HeartshardPrompt(KeepView view)
        {
            KeepStatus s = view != null && Book != null ? Book.Status(view.Definition.id) : null;
            if (s == null) return "The Heartshard";
            if (s.AwaitingChoice) return "Decide the Heartshard's fate: Claim or Shatter";
            if (s.State == SiegeState.Claimed) return "Collect tribute (" + Mathf.RoundToInt(s.TributeDays * 24f) + " hours stored)";
            return "The Heartshard";
        }

        public void UseHeartshard(KeepView view)
        {
            KeepStatus s = view != null && Book != null ? Book.Status(view.Definition.id) : null;
            if (s == null) return;
            if (s.AwaitingChoice) Note("The choice opens here once the siege is finished (CW1 step 6).", 3f);
            else if (s.State == SiegeState.Claimed) Note("Tribute collection arrives with CW1 step 8.", 3f);
        }
    }
}
