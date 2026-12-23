using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The Crystal War's save block (SaveData.CrystalWar), written by JsonUtility like every block. Later sprints extend
    /// it here without touching SaveSystem.cs again. Append fields only, with a default that suits an old save; never
    /// rename, retype or remove one (CrystalWarSaveTests freezes the field list). A missing block loads as a fresh war.
    /// A siege in progress is never saved: its keep comes back with the ward up. A full siphon waiting for the choice is
    /// kept, so the choice is never lost.
    /// </summary>
    [Serializable]
    public sealed class CrystalWarSave
    {
        public int Version = 1;
        public List<CrystalWarKeepSave> Keeps = new List<CrystalWarKeepSave>();
        /// <summary>Strain ids infused at the Hearthspire core.</summary>
        public List<string> StrainsOwned = new List<string>();
        /// <summary>The Resonator's sockets: a Strain id or empty text, one entry per socket.</summary>
        public List<string> Sockets = new List<string>();
        /// <summary>Echoes siphoned but not yet infused (Strain ids).</summary>
        public List<string> PendingEchoes = new List<string>();
        /// <summary>Counts the seeded occasions so far (keeps the random streams unique across a playthrough).</summary>
        public int Serial;
        /** <summary>The Resonator's core level, 1 to 5 (ResonatorRules says how many sockets that opens).</summary> */ public int CoreLevel = 1;
    }

    /// <summary>One keep's lasting state. Clocks are absolute in-game hours; -1 means not set.</summary>
    [Serializable]
    public sealed class CrystalWarKeepSave
    {
        public string Id = "";
        /// <summary>A SiegeState number (only Dormant, Siphoning with a full siphon, Claimed, Shattered and Rebuilding are saved).</summary>
        public int State;
        public bool FirstSiphonDone;
        public bool SiphonFull;
        public int Level = 1;
        public float ClaimedAt = -1f;
        public float AttackAt = -1f;
        public bool Announced;
        public int Attacks;
        public float AftershockUntil = -1f;
        public float ShatteredAt = -1f;
        /// <summary>Tribute stored at a claimed keep, in in-game days (capped).</summary>
        public float TributeDays;
    }
}
