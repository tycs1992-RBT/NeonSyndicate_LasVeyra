using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The question a part of the game asks before it speaks to the player: NewPlayerGate.Allows("quests"). Keys: companions,
    /// quests, wilds, home (forts), streets (factions, lands), keeps, contracts, relays, underheart and events. The rules are
    /// in NewPlayerGateRules, the list of what was told is in the guidance block of the save. Without that system
    /// everything is allowed, as it was before.
    /// </summary>
    public static class NewPlayerGate
    {
        private static float _nextNote;

        /// <summary>Forgets the pause between two notes.</summary>
        public static void ResetStatics() { _nextNote = 0f; }

        /// <summary>True when this area may be spoken of now. In Free Roam and after the story always.</summary>
        public static bool Allows(string area)
        {
            NextStepSystem s = NextStepSystem.Instance;
            return s == null || Game.Root == null || Game.Missions == null || NewPlayerGateRules.Allows(area, NextStepSystem.AllOpen, s.Told);
        }

        /// <summary>A card of the move book that belongs to an area (pets, streets, the home) waits until that area was introduced.</summary>
        public static bool AllowsCard(string move)
        {
            string area = NewPlayerGateRules.AreaOfMove(move);
            return area.Length == 0 || Allows(area);
        }

        /// <summary>
        /// Allows, and it is this area's turn: only one note every 25 seconds, none in a mission or a fight. An answer of
        /// true takes the turn, so ask only when the note is really shown then.
        /// </summary>
        public static bool Turn(string area)
        {
            if (NextStepSystem.Instance == null) return true;
            if (Time.unscaledTime < _nextNote || !Game.IsPlaying || CombatDirector.InCombat || (Game.Missions != null && Game.Missions.Active != null) || !Allows(area)) return false;
            _nextNote = Time.unscaledTime + NewPlayerGateRules.NoteEvery;
            return true;
        }

        /// <summary>Turn for the greeting of an area. In the story the card of the area says all of it, so the greeting is left out.</summary>
        public static bool Welcome(string area)
        {
            if (NextStepSystem.Instance == null) return true;
            return Game.Root != null && Game.Root.FreeRoam && Turn(area);
        }

        /// <summary>The next note waits at least this long.</summary>
        public static void Hold(float seconds) { _nextNote = Mathf.Max(_nextNote, Time.unscaledTime + seconds); }
    }
}
