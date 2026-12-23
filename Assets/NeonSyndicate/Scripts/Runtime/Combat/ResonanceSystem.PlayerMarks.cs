using System;

namespace NeonSyndicate
{
    /// <summary>
    /// Tells others when one of Malik's own powers has just left a mark on an enemy (the pets answer with a Link Strike).
    /// The call comes from inside a loop over the enemies, so a listener only takes a note and acts in its own Update.
    /// </summary>
    public sealed partial class ResonanceSystem
    {
        /// <summary>Raised for every enemy a power of the player has marked (the enemy and its new mark).</summary>
        public static event Action<CharacterBase, ResonanceState> PlayerMarked;

        /// <summary>Forgets every listener (called with the pets' other statics when a new session starts).</summary>
        public static void ResetPlayerMarks() { PlayerMarked = null; }

        /// <summary>
        /// Tells the listeners that the player has just marked this enemy. Called after the mark is set; a mark that did not
        /// take (a dead or protected target) is not passed on. Other attacks of Malik that mark may call it as well.
        /// </summary>
        public static void NotePlayerMark(CharacterBase c, ResonanceState s)
        {
            if (PlayerMarked == null || c == null || s == ResonanceState.None || StateOf(c) != s) return;
            foreach (Delegate h in PlayerMarked.GetInvocationList())
            {
                try { ((Action<CharacterBase, ResonanceState>)h)(c, s); }
                catch (Exception e) { Log.Exception("PlayerMarked listener", e); }
            }
        }
    }
}
