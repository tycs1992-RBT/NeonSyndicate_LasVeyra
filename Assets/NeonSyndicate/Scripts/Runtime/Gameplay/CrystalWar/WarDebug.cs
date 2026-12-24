using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One line requests for pictures and tests in Play mode, for example WarDebug.Stand(4). They go through the same
    /// requests as the F2 War page and are never reached from ordinary play. Every call returns a line that says what
    /// happened.
    /// </summary>
    public static class WarDebug
    {
        private static CrystalWarSystem War { get { return CrystalWarSystem.Instance != null && CrystalWarSystem.Instance.Book != null ? CrystalWarSystem.Instance : null; } }

        private static string IdOf(int keep) { return War != null ? War.Book.IdAt(keep) : null; }

        /// <summary>Puts the player on the street in front of a keep (0 to 7, catalog order), looking at its gate.</summary>
        public static string Stand(int keep)
        {
            string id = IdOf(keep);
            KeepView v = id != null ? War.View(id) : null;
            if (v == null || !War.DebugTravel(id, true)) return "No such keep in this world: " + keep;
            Look(v);
            return "In front of " + v.Definition.title;
        }

        /// <summary>Puts the player just inside the gate of a keep (its siege begins there).</summary>
        public static string Enter(int keep)
        {
            string id = IdOf(keep);
            KeepView v = id != null ? War.View(id) : null;
            if (v == null || !War.DebugTravel(id, false)) return "No such keep in this world: " + keep;
            Look(v);
            return "Inside " + v.Definition.title;
        }

        private static void Look(KeepView v)
        {
            if (Game.Cam != null) Game.Cam.Yaw = MathUtil.YawOf(MathUtil.Flat(v.Origin - Game.PlayerPosition));
        }

        /// <summary>Takes a keep through its siege at once and claims it.</summary>
        public static string Claim(int keep)
        {
            string id = IdOf(keep);
            if (id == null) return "No such keep: " + keep;
            if (War.Book.Status(id).State == SiegeState.Claimed) return "Already yours.";
            War.DebugFinishSiege(id, false);
            return War.DebugChoose(id, SiegeChoice.Claim) ? War.Book.Definition(id).title + " is yours." : "The keep could not be claimed now (" + War.Book.Status(id).State + ").";
        }

        /// <summary>Owns every Strain and fills the open sockets.</summary>
        public static string OwnStrains()
        {
            if (War == null) return "The war is off.";
            foreach (string id in StrainRules.All) War.DebugGrantStrain(id);
            return War.Book.StrainsOwned.Count + " Strains owned.";
        }

        /// <summary>Sets the core level (1 to 10) without a price.</summary>
        public static string Core(int level)
        {
            if (War == null) return "The war is off.";
            War.Book.DebugSetCore(level);
            return "Core level " + War.CoreLevel + ", " + War.Book.Sockets.Count + " sockets.";
        }

        /// <summary>Puts one Strain in the first socket (owning it first if needed), for example "mirrorskin".</summary>
        public static string Socket(string strain)
        {
            if (War == null) return "The war is off.";
            War.DebugGrantStrain(strain);
            War.Book.Socket(0, strain);
            return War.Book.IsSocketed(strain) ? StrainRules.NameOf(strain) + " sits in a socket." : "Unknown Strain: " + strain;
        }

        /// <summary>Shows one Strain now on the nearest enemy (or around the player), without its power.</summary>
        public static string Fire(string strain)
        {
            PlayerController p = Game.Player;
            if (War == null || War.Strains == null || p == null) return "The war is off.";
            CharacterBase foe = LootCombat.NearestFoe(p.ChestPosition, 45f, p.gameObject, null, null);
            switch (strain)
            {
                case StrainRules.Tidemend: War.Strains.RaiseTide(p); return "Tidemend.";
                case StrainRules.Afterimage: War.Strains.RaiseDecoy(p, p.transform.position + p.transform.forward * 3f); return "Afterimage.";
            }
            if (StrainBattleRules.Answers(strain)) return War.Strains.ShowBattle(strain, foe) ? StrainRules.NameOf(strain) + "." : StrainRules.NameOf(strain) + ": no enemy near enough.";
            if (foe == null) return "No enemy near enough.";
            switch (strain)
            {
                case StrainRules.Flarequartz: War.Strains.ThrowFlare(p.ChestPosition, foe); break;
                case StrainRules.TwinRoc: War.Strains.StrikeTwin(foe); break;
                case StrainRules.Mirrorskin:
                    // It passes real hits on, so it needs its socket, the mark and one hit.
                    Socket(strain);
                    ResonanceSystem.PrimeAround(p.transform.position, 45f, 8, ResonanceState.Glassbound, false);
                    return "Mirrorskin: every enemy near you is Glassbound now, hit one of a group.";
                default: War.FireStrain(strain, foe); break;
            }
            return StrainRules.NameOf(strain) + " on " + foe.DisplayName;
        }
    }
}
