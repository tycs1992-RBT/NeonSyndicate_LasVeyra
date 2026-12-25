using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The words of one Strain that answers a move of the battle.</summary>
    public struct BattleStrain
    {
        /// <summary>Its name, the two letters of its icon and the move it answers.</summary>
        public string Name, Letters, Trigger;
        /// <summary>What it does and how to make it happen, one plain line each.</summary>
        public string Says, Hint;
    }

    /// <summary>
    /// The eight Strains of the crystal battle, two for each family. They answer a move instead of a power: a parry, a
    /// charged hit, a swap of hands, a caught bolt, a launcher, the third mark set off, a slipped blow, the pet. Their words,
    /// numbers and prices, and which of them comes next as an echo. Engine-free and tested offline.
    /// </summary>
    public static class StrainBattleRules
    {
        // ------------------------------------------------------------------ Cinder Ring (Ember, a parry)

        /// <summary>The ring of burning crystal: how wide its crystals stand and how far its fire reaches (metres).</summary>
        public const float RingRadius = 2.6f, RingReach = 4.6f;
        /// <summary>How long it burns, how often it hurts, what its rising does and what each tick does.</summary>
        public const float RingSeconds = 3f, RingTick = 0.5f, RingDamage = 45f, RingBurn = 9f;

        // ------------------------------------------------------------------ Kilnburst (Ember, a charged hit or a won clash)

        /// <summary>The ground erupts this long after the hit, this wide (metres) and this hard.</summary>
        public const float KilnDelay = 0.3f, KilnRadius = 3.4f, KilnDamage = 70f;

        // ------------------------------------------------------------------ Crosscurrent (Storm, a swap of hands)

        /// <summary>The lightning finds its first enemy this close to the player and leaps this far on (metres).</summary>
        public const float CurrentReach = 12f, CurrentLeap = 8f;
        /// <summary>How many enemies it goes through.</summary>
        public const int CurrentTargets = 3;
        /// <summary>What it does to each.</summary>
        public const float CurrentDamage = 40f;

        // ------------------------------------------------------------------ Splitbolt (Storm, a caught bolt)

        /// <summary>A caught bolt comes back as this many.</summary>
        public const int SplitCount = 3;
        /// <summary>What each does, how far they find an enemy (metres) and how fast they fly.</summary>
        public const float SplitDamage = 42f, SplitReach = 40f, SplitSpeed = 48f;

        // ------------------------------------------------------------------ Fallstone (Void, a launcher)

        /// <summary>The dark stone falls this long from this high.</summary>
        public const float StoneFall = 0.45f, StoneHeight = 9f;
        /// <summary>It pulls enemies in from this far (metres) and hurts them.</summary>
        public const float StoneReach = 6.5f, StoneDamage = 50f;

        // ------------------------------------------------------------------ Third Toll (Void, the third mark set off)

        /// <summary>This many marks set off within this many seconds ring the bell.</summary>
        public const int TollCount = 3;
        /// <summary>The window, the reach of the bell (metres) and what each shattered mark does.</summary>
        public const float TollWindow = 10f, TollReach = 14f, TollDamage = 75f;
        /// <summary>At most this many marks shatter in one toll.</summary>
        public const int TollTargets = 8;

        // ------------------------------------------------------------------ Glass Twin (Glass, a slipped blow)

        /// <summary>The glass copy stands this long, then bursts.</summary>
        public const float TwinSeconds = 1.8f;

        // ------------------------------------------------------------------ Kinlight (Glass, the pet)

        /// <summary>Shares of full health a tag move gives Malik and his pet.</summary>
        public const float KinHero = 0.08f, KinPet = 0.15f;
        /// <summary>The Bond Form gives this many times as much.</summary>
        public const float KinForm = 2f;

        // ================================================================== words

        /// <summary>True for the eight Strains that answer a move of the battle.</summary>
        public static bool Answers(string id)
        {
            return Array.IndexOf(StrainRules.All, id) >= StrainRules.KeepStrains;
        }

        /// <summary>The words of one of the eight (empty for any other id).</summary>
        public static BattleStrain Of(string id)
        {
            switch (id)
            {
                case StrainRules.CinderRing:
                    return Row("Cinder Ring", "Ci", "Parry", "A parry leaves a ring of burning crystal around you that hurts enemies and leaves Kindled.",
                               "Parry at the last moment: a ring of burning crystal stands up around you.");
                case StrainRules.Crosscurrent:
                    return Row("Crosscurrent", "Cr", "Crystal Clap", "A clap of your hands throws lightning that leaps through three enemies near you.",
                               "Clap your hands close to enemies: lightning leaps through three of them.");
                case StrainRules.Fallstone:
                    return Row("Fallstone", "Fa", "Launcher hit", "A launcher calls down a heavy dark stone that pulls enemies in and leaves Unmoored.",
                               "Throw an enemy into the air: a dark stone falls and pulls the others in.");
                case StrainRules.GlassTwin:
                    return Row("Glass Twin", "Gl", "Slip a blow", "Slip a blow and a glass copy of you stays. It draws attacks, then bursts and leaves Glassbound.",
                               "Dodge at the last moment: a glass copy of you stays behind, then bursts.");
                case StrainRules.Kilnburst:
                    return Row("Kilnburst", "Ki", "Charged hit, clash", "The ground erupts under an enemy you hit with a charged blow or beat in a clash.",
                               "Hold the attack to charge it, then let go at an enemy: the ground erupts under it.");
                case StrainRules.Splitbolt:
                    return Row("Splitbolt", "Sp", "Catch a bolt", "A bolt you catch splits in three and flies back. Each one leaves Stormlit.",
                               "Catch a bolt with your guard hand: it splits in three and flies back.");
                case StrainRules.ThirdToll:
                    return Row("Third Toll", "Th", "Third set off", "The third mark you set off within ten seconds shatters every other mark near you.",
                               "Set off three marks within ten seconds: every mark near you shatters at once.");
                case StrainRules.Kinlight:
                    return Row("Kinlight", "Kl", "Pet tag move", "Your pet's tag move heals you both. The Bond Form heals you both twice as much.",
                               "Call your pet's tag move in a fight: light runs between you and heals you both.");
                default: return new BattleStrain { Name = "", Letters = "", Trigger = "", Says = "", Hint = "" };
            }
        }

        private static BattleStrain Row(string name, string letters, string trigger, string says, string hint)
        {
            return new BattleStrain { Name = name, Letters = letters, Trigger = trigger, Says = says, Hint = hint };
        }

        /// <summary>The least seconds between two answers of one Strain, so a quick hand never turns one into a storm.</summary>
        public static float Gap(string id)
        {
            switch (id)
            {
                case StrainRules.CinderRing: return 1.5f;
                case StrainRules.Crosscurrent: return 3f;
                case StrainRules.Fallstone: return 2.5f;
                case StrainRules.GlassTwin: return 4f;
                case StrainRules.Kilnburst: return 1f;
                case StrainRules.Splitbolt: return 0.6f;
                case StrainRules.Kinlight: return 5f;
                default: return 0f;
            }
        }

        /// <summary>How hard the second and third enemy of a chain are hit: a little less with every leap.</summary>
        public static float Leap(int hop)
        {
            return Math.Max(0.4f, 1f - 0.15f * Math.Max(0, hop));
        }

        // ================================================================== how they are earned

        private static readonly CoreCost[] Prices = BuildPrices();

        private static CoreCost[] BuildPrices()
        {
            CoreCost[] p = new CoreCost[StrainRules.All.Length - StrainRules.KeepStrains];
            for (int i = 0; i < p.Length; i++)
            {
                WarFamily f = StrainRules.FamilyOf(StrainRules.All[StrainRules.KeepStrains + i]);
                bool first = i < FamilyCrystals.Families;
                p[i] = new CoreCost(first ? 1500 : 3000, FamilyCrystals.Id(f), first ? 10 : 16);
            }
            return p;
        }

        /// <summary>What growing one of the eight at Hearthspire's core costs: crystals of its own family. Null for a keep's echo.</summary>
        public static CoreCost Price(string id)
        {
            int at = Array.IndexOf(StrainRules.All, id) - StrainRules.KeepStrains;
            return at >= 0 ? Prices[at] : null;
        }

        /// <summary>
        /// The next battle Strain that is neither owned nor carried: what a held Shatter Night brings, or (with a family)
        /// what a keep that was built up again holds. Null when there is none left.
        /// </summary>
        public static string NextEcho(IList<string> owned, IList<string> carried, WarFamily? family)
        {
            for (int i = StrainRules.KeepStrains; i < StrainRules.All.Length; i++)
            {
                string id = StrainRules.All[i];
                if (family.HasValue && StrainRules.FamilyOf(id) != family.Value) continue;
                if ((owned == null || !owned.Contains(id)) && (carried == null || !carried.Contains(id))) return id;
            }
            return null;
        }

        // ================================================================== the third toll

        /// <summary>
        /// Counts the marks set off lately. Add says true on the third within the window, then counting starts again. The
        /// toll's own shattering is never counted (it raises no event).
        /// </summary>
        public sealed class Bell
        {
            private readonly float[] _at = new float[TollCount];
            private int _n;

            /// <summary>How many of the last marks are still inside the window.</summary>
            public int Count(float now)
            {
                int n = 0;
                for (int i = 0; i < _n; i++) if (now - _at[i] <= TollWindow && now >= _at[i]) n++;
                return n;
            }

            /// <summary>One more mark was set off at this time. True when the bell rings.</summary>
            public bool Add(float now)
            {
                int keep = 0;
                for (int i = 0; i < _n; i++) if (now - _at[i] <= TollWindow && now >= _at[i]) _at[keep++] = _at[i];
                _n = keep;
                _at[_n++] = now;
                if (_n < TollCount) return false;
                _n = 0;
                return true;
            }

            /// <summary>Forgets every mark.</summary>
            public void Clear() { _n = 0; }
        }
    }
}
