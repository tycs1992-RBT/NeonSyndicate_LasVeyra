using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// CW1 (Crystal War): what the war needs to know about Hearthspire, read only, so a Strain echo carried home can be
    /// infused at its core. Nothing here changes the stronghold book: its Resonance counter, echoes, tiers and sockets
    /// stay exactly as they were. The war adds its own prompt at the core, which shows only when the home is claimed and
    /// the stronghold has no echo of its own waiting (so the core's own prompt always comes first).
    /// </summary>
    public sealed partial class StrongholdSystem
    {
        /// <summary>CW1: Hearthspire's core point, false until the home fort stands in this world.</summary>
        public bool CrystalWarHomeCore(out Vector3 core)
        {
            core = Vector3.zero;
            if (!_ready) return false;
            foreach (StrongholdView v in _views)
                if (v.Definition.home)
                {
                    core = v.CorePoint;
                    return true;
                }
            return false;
        }

        /// <summary>CW1: true when Hearthspire is claimed and the stronghold has no echo of its own waiting at the core.</summary>
        public bool CrystalWarHomeFree
        {
            get
            {
                if (!_ready || Book == null) return false;
                foreach (StrongholdView v in _views)
                {
                    if (!v.Definition.home) continue;
                    StrongholdSiteSave s;
                    return _snapshots.TryGetValue(v.Definition.id, out s) && s.Owned && Book.PendingEchoes == 0;
                }
                return false;
            }
        }

        /// <summary>The same rule for a button on the WAR page, where the game is paused (fromPage true).</summary>
        public string CrystalWarHomeBlocked(bool fromPage) { return SafetyReason(fromPage); }

        /// <summary>CW1: why the core cannot be used right now (the stronghold's own safety rule), or null when it can.</summary>
        public string CrystalWarHomeBlocked()
        {
            return SafetyReason(false);
        }
    }
}
