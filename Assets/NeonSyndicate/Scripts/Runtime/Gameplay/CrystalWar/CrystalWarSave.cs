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
        /// <summary>CW3: Hearthspire's modules, levels 0 to 3 (index: HearthModule), and whether they are offline after a lost night.</summary>
        public int[] HearthLevels = new int[4];
        public bool HearthOffline;
        /// <summary>CW3: Shatter Nights held and lost, the in-game day of the last one, and the rarity of the gun in the unopened chest.</summary>
        public int NightsWon;
        public int NightsLost;
        public int LastNightDay = -1;
        public int NightChest = -1;
        /// <summary>CW3: the pet that keeps guard at the Conservatory (0: none).</summary>
        public int HearthGuard;
        /// <summary>CW6: the in-game days of the last dawn report, street fight and Veil surge.</summary>
        public int LastReportDay = -1;
        public int LastSkirmishDay = -1;
        public int LastSurgeDay = -1;
        /// <summary>Counts the seeded occasions so far (keeps the random streams unique across a playthrough).</summary>
        public int Serial;
        /** <summary>The Resonator's core level, 1 to 10 (ResonatorRules says how many sockets that opens).</summary> */ public int CoreLevel = 1;
        /// <summary>Run 3: the two gauntlets, their forms and mastery, quick powers, facets, pet experience and trials.</summary>
        public BattleSave Battle = new BattleSave();
        /// <summary>The breaches: wins, the open marks on the map, the best of the endless one.</summary>
        public HordeSave Horde = new HordeSave();
        /// <summary>Run 9: the Heartfalls: wins and best times of each tier, and the facets of Heartglass.</summary>
        public HeartfallSave Heartfall = new HeartfallSave();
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
