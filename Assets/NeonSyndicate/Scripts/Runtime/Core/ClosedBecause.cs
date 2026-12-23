namespace NeonSyndicate
{
    /// <summary>
    /// The common reasons why a place is closed right now, in the player's words. An empty text means that nothing is in
    /// the way. Used by Interactable.Blocked, so that a closed forge or board says why instead of showing nothing at all.
    /// </summary>
    public static class ClosedBecause
    {
        /// <summary>A fight or the police are near: shrines, forges, guild contacts and dens wait for that.</summary>
        public static string Trouble()
        {
            if (CombatDirector.InCombat) return "Not in the middle of a fight";
            if (Game.Wanted != null && Game.Wanted.Stars > 0) return "Lose your wanted level first";
            return "";
        }

        /// <summary>Another mission or quest is running: garages, boards and relays wait for that.</summary>
        public static string Task()
        {
            MissionContext m = Game.Missions != null ? Game.Missions.Active : null;
            return m != null ? "First finish \"" + m.Def.Title + "\"" : "";
        }

        /// <summary>A task, then trouble.</summary>
        public static string TaskOrTrouble()
        {
            string t = Task();
            return t.Length > 0 ? t : Trouble();
        }
    }
}
