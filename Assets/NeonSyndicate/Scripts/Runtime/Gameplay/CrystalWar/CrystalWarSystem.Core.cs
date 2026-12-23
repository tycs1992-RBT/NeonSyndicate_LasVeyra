using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Resonator's core at Hearthspire. The player raises it there with money and crafting materials (ResonatorRules);
    /// a higher core opens more Strain sockets or makes the Strains stronger. The prompt shows only when the price is in
    /// hand and no echo waits, so it never takes the button from anything else; Pause > WAR shows the price at any time.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>How close to Hearthspire's core the player must stand to raise it (metres).</summary>
        public const float CoreReach = 5f;

        /// <summary>
        /// How near the prompt itself appears (metres). Smaller than the core's own prompt, so a step back still inspects
        /// the core and nobody buys a level while walking up to the build desk beside it.
        /// </summary>
        public const float CorePromptRadius = 1.6f;

        private Interactable _corePrompt;
        private string _corePriceText;
        private int _corePriceLevel;

        /// <summary>The Resonator's core level, 1 to 5.</summary>
        public int CoreLevel { get { return Book != null ? Book.CoreLevel : 1; } }

        /// <summary>
        /// Raises the core by one level: checks the place, the calm and the price, takes the price and opens what the
        /// level gives. False with a short reason when it cannot be done now.
        /// </summary>
        public bool RaiseCore(out string why)
        {
            why = CorePlaceProblem() ?? CorePriceProblem();
            if (why != null) return false;
            CoreCost cost = ResonatorRules.CostFrom(CoreLevel);
            string gives = ResonatorRules.NextGives(CoreLevel);
            if (cost.Materials.Count > 0 && !Game.Materials.Spend(cost.Materials)) { why = "Some materials are missing."; return false; }
            if (!Game.Economy.Spend(cost.Money, "Hearthspire core"))
            {
                foreach (KeyValuePair<string, int> m in cost.Materials) Game.Materials.Add(m.Key, m.Value, false);
                why = "Not enough money.";
                return false;
            }
            if (!Book.RaiseCore()) { why = "The core is complete."; return false; }
            ShowCoreRise(gives);
            return true;
        }

        /// <summary>Why the core cannot be raised from here, or null at the core with nobody chasing the player.</summary>
        private string CorePlaceProblem()
        {
            if (Book == null) return "The war is off this session.";
            if (_homeMissing) return null;
            Vector3 core;
            if (Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out core)) return "Hearthspire is not ready.";
            if (!Game.Strongholds.CrystalWarHomeFree) return "Claim Hearthspire first (and infuse what it holds).";
            if ((Game.PlayerPosition - core).sqrMagnitude > CoreReach * CoreReach) return "Stand at Hearthspire's core.";
            return Game.Strongholds.CrystalWarHomeBlocked(true);
        }

        /// <summary>What is missing for the next level, or null when the price is in hand.</summary>
        private string CorePriceProblem()
        {
            CoreCost cost = ResonatorRules.CostFrom(CoreLevel);
            if (cost == null) return "The core is complete.";
            if (Game.Economy == null || Game.Materials == null) return "The Resonator is not ready.";
            if (!Game.Economy.CanAfford(cost.Money)) return "Not enough money.";
            foreach (KeyValuePair<string, int> m in cost.Materials)
                if (!Game.Materials.Has(m.Key, m.Value)) return "You need " + m.Value + " " + MaterialDb.NameOf(m.Key) + ".";
            return null;
        }

        /// <summary>The same check without words, for the prompt that asks every frame.</summary>
        private bool CorePriceInHand()
        {
            CoreCost cost = ResonatorRules.CostFrom(CoreLevel);
            if (cost == null || Game.Economy == null || Game.Materials == null || !Game.Economy.CanAfford(cost.Money)) return false;
            for (int i = 0; i < cost.Materials.Count; i++) if (!Game.Materials.Has(cost.Materials[i].Key, cost.Materials[i].Value)) return false;
            return true;
        }

        private void ShowCoreRise(string gives)
        {
            Vector3 core;
            Vector3 at = Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core) ? core : Game.PlayerPosition;
            if (Game.Fx != null)
            {
                foreach (WarFamily f in new[] { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass })
                {
                    Game.Fx.CrystalBurst(at + Vector3.up * (1f + 0.4f * (int)f), KeepLook.Glow(f), 26, 1.8f);
                    Game.Fx.Flash(at + Vector3.up * 1.6f, KeepLook.Glow(f), 5f, 12f, 0.4f + 0.12f * (int)f);
                }
            }
            StrainSounds.Play(StrainSounds.Clip.CoreRise, at + Vector3.up, 1f, 1f, 80f);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Banner("RESONATOR CORE: LEVEL " + CoreLevel, gives, UIKit.Cyan, 6f);
            Log.Info(LogPrefix + "Resonator core raised to level " + CoreLevel + ", " + Book.Sockets.Count + " sockets.");
        }

        /// <summary>The prompt at the core, once Hearthspire was found.</summary>
        private void AddCorePrompt(Vector3 core)
        {
            _corePrompt = Interactable.Create("CW1 / Hearthspire / raise the core", core, CorePromptRadius, "Raise the Resonator's core", delegate
            {
                string why;
                if (!RaiseCore(out why)) Note(why, 4f);
            }, transform);
            _corePrompt.HeightTolerance = 2f;
            _corePrompt.Priority = 1;
            _corePrompt.Condition = delegate
            {
                return Book != null && Book.PendingEchoes.Count == 0 && Game.Strongholds != null && Game.Strongholds.CrystalWarHomeFree && CorePriceInHand();
            };
            _corePrompt.DynamicPrompt = delegate { return "Raise the Resonator's core to level " + (CoreLevel + 1) + " (" + CorePriceText() + ")"; };
            // Money or crystals are missing: say what the next level costs.
            _corePrompt.Blocked = delegate
            {
                if (Book == null || Book.PendingEchoes.Count > 0 || Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeFree || CorePriceInHand()) return "";
                string price = CorePriceText();
                return price.Length > 0 ? "The core's next level costs " + price : "";
            };
        }

        /// <summary>The next level's price as one line, for example "$1,500, 4 Ember Crystal, 2 Regulator Cog".</summary>
        public string CorePriceText()
        {
            if (_corePriceText != null && _corePriceLevel == CoreLevel) return _corePriceText;
            CoreCost cost = ResonatorRules.CostFrom(CoreLevel);
            string line = "";
            if (cost != null)
            {
                line = "$" + cost.Money.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                foreach (KeyValuePair<string, int> m in cost.Materials) line += ", " + m.Value + " " + MaterialDb.NameOf(m.Key);
            }
            _corePriceLevel = CoreLevel;
            _corePriceText = line;
            return line;
        }
    }
}
