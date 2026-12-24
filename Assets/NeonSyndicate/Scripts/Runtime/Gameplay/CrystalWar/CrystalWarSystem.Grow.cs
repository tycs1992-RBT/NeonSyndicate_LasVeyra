using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How the eight Strains of the battle are won. Each one can be grown at Hearthspire's core for crystals of its own
    /// family (Pause > CRYSTALS, standing at the core), so none can ever be missed. A held Shatter Night brings the echo of
    /// the next one, and so does a keep that was siphoned before: that echo is carried home and infused like a keep's first.
    /// The prices of Strains and of the core go through the same three checks here.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>What is missing for a price, in a few plain words, or null when it is in hand.</summary>
        private static string PriceProblem(CoreCost cost)
        {
            if (cost == null) return "It has no price.";
            if (Game.Economy == null || Game.Materials == null) return "The Resonator is not ready.";
            if (!Game.Economy.CanAfford(cost.Money)) return "Not enough money.";
            foreach (KeyValuePair<string, int> m in cost.Materials)
                if (!Game.Materials.Has(m.Key, m.Value)) return "You need " + m.Value + " " + MaterialDb.NameOf(m.Key) + ".";
            return null;
        }

        /// <summary>The same check without words, for prompts and pages that ask every frame.</summary>
        public static bool PriceInHand(CoreCost cost)
        {
            if (cost == null || Game.Economy == null || Game.Materials == null || !Game.Economy.CanAfford(cost.Money)) return false;
            for (int i = 0; i < cost.Materials.Count; i++) if (!Game.Materials.Has(cost.Materials[i].Key, cost.Materials[i].Value)) return false;
            return true;
        }

        /// <summary>Takes money and materials, or nothing at all when a part of the price is missing.</summary>
        private static bool TakePrice(CoreCost cost, string what, out string why)
        {
            why = PriceProblem(cost);
            if (why != null) return false;
            if (!Game.Materials.Spend(cost.Materials)) { why = "Some materials are missing."; return false; }
            if (Game.Economy.Spend(cost.Money, what)) return true;
            foreach (KeyValuePair<string, int> m in cost.Materials) Game.Materials.Add(m.Key, m.Value, false);
            why = "Not enough money.";
            return false;
        }

        /// <summary>Why nothing can be raised or grown from here, or null at Hearthspire's core with nobody chasing the player.</summary>
        public string AtCoreProblem { get { return CorePlaceProblem(); } }

        /// <summary>Grows one battle Strain at Hearthspire's core for its price. False with a short reason when it cannot be done now.</summary>
        public bool GrowStrain(string strain, out string why)
        {
            CoreCost cost = StrainBattleRules.Price(strain);
            if (Book == null || cost == null) { why = "It cannot be grown."; return false; }
            if (Book.Owns(strain)) { why = StrainRules.NameOf(strain) + " is yours already."; return false; }
            if (Book.PendingEchoes.Contains(strain)) { why = "You carry its echo: infuse it at Hearthspire's core, that is free."; return false; }
            why = CorePlaceProblem();
            if (why != null || !TakePrice(cost, "Strain " + StrainRules.NameOf(strain), out why)) return false;
            if (!Book.Grow(strain, true))
            {
                Game.Economy.Earn(cost.Money, "Strain not grown");
                foreach (KeyValuePair<string, int> m in cost.Materials) Game.Materials.Add(m.Key, m.Value, false);
                why = "It cannot be grown.";
                return false;
            }
            Vector3 core;
            Vector3 at = Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core) ? core : Game.PlayerPosition;
            ShowStrainBorn(strain, at, "STRAIN GROWN: ");
            return true;
        }

        /// <summary>The flash, the chime and the words when a Strain becomes the player's.</summary>
        private void ShowStrainBorn(string strain, Vector3 at, string title)
        {
            Color glow = KeepLook.Glow(StrainRules.FamilyOf(strain));
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(at + Vector3.up * 1.2f, glow, 50, 1.6f);
                Game.Fx.Flash(at + Vector3.up * 1.5f, glow, 7f, 10f, 0.5f);
            }
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Chime, at + Vector3.up, 1f, 1f, 60f);
            bool sits = Book != null && Book.IsSocketed(strain);
            Banner(title + StrainRules.NameOf(strain).ToUpperInvariant(), StrainRules.Describe(strain) + (sits ? " It sits in a socket now." : " Give it a socket in Pause > CRYSTALS."), glow, 7f);
            Log.Info(LogPrefix + "Strain won: " + strain + (sits ? " (socketed)." : "."));
        }

        /// <summary>Marks Hearthspire's core on the map. False when it is not in this world.</summary>
        public bool MarkCore()
        {
            Vector3 core;
            if (Game.Gps == null || Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out core)) return false;
            Game.Gps.SetWaypoint(core);
            return true;
        }

        /// <summary>The keep whose first siphon gives this Strain, or null for one of the battle.</summary>
        public KeepDefinition KeepOf(string strain)
        {
            foreach (KeepDefinition k in Catalog.keeps) if (k.strain == strain) return k;
            return null;
        }

        /// <summary>Marks the gate of the keep that holds a Strain on the map.</summary>
        public bool MarkKeep(string strain)
        {
            KeepDefinition k = KeepOf(strain);
            KeepView v = k != null ? View(k.id) : null;
            if (v == null || Game.Gps == null) return false;
            Game.Gps.SetWaypoint(v.GateWorld);
            return true;
        }

        /// <summary>
        /// One more echo for the player to carry home: of a keep's family when it was siphoned before, of any family after a
        /// held Shatter Night. Returns the Strain's name, or null when every battle Strain is owned or carried.
        /// </summary>
        public string BringEcho(WarFamily? family)
        {
            string strain = Book != null ? Book.NextEcho(family) : null;
            if (strain == null || !Book.AddEcho(strain)) return null;
            Log.Info(LogPrefix + "Another echo is carried: " + strain + ".");
            return StrainRules.NameOf(strain);
        }
    }
}
