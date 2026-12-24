namespace NeonSyndicate
{
    /// <summary>
    /// One line calls for pictures and tests in Play mode, for example BossDebug.Start(3). Every call returns a line that says
    /// what happened. Never reached from ordinary play.
    /// </summary>
    public static class BossDebug
    {
        private const string Off = "The boss show is not running.";

        /// <summary>Every boss: number, id, name and place.</summary>
        public static string List()
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugList() : Off;
        }

        /// <summary>Brings the player to a fair open place and starts that boss (see List for the numbers).</summary>
        public static string Start(int index)
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugStart(index) : Off;
        }

        /// <summary>Jumps to phase 1, 2 or 3 of the boss being fought.</summary>
        public static string Phase(int n)
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugPhase(n) : Off;
        }

        /// <summary>Leaves the boss 3 percent of its health.</summary>
        public static string Weaken()
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugWeaken() : Off;
        }

        /// <summary>The boss being fought uses its crystal attack now (the six of BossCrystalRules: 0, 1, 2, 7, 8, 9).</summary>
        public static string Crystal()
        {
            return BossCrystal.DebugNow(null);
        }

        /// <summary>Plays the full entrance of a boss as at the first meeting.</summary>
        public static string Entrance(int index)
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugEntrance(index) : Off;
        }

        /// <summary>Ends the fight without a winner and clears everything.</summary>
        public static string Stop()
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugStop() : Off;
        }
    }
}
