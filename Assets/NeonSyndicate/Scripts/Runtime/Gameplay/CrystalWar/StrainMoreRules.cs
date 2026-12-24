using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers and words of the five later Strains (Mirrorskin, Flarequartz, Twin Roc, Afterimage, Tidemend), which
    /// answer a power instead of a burst, and the short hints of the keeps' eight (StrainBattleRules has the words of the
    /// other eight; Letters, Hint and PowerOf answer for all sixteen). Engine-free and tested offline.
    /// </summary>
    public static class StrainMoreRules
    {
        // ------------------------------------------------------------------ Mirrorskin (Glass, Glass Sight)

        /// <summary>A Glassbound enemy passes this share of every hit on to each ally close to it.</summary>
        public const float MirrorShare = 0.20f;
        /// <summary>Allies this close to the enemy that was hit feel it (metres).</summary>
        public const float MirrorRadius = 6f;
        /// <summary>At most this many allies feel one hit (a crowd never turns one bullet into a storm of numbers).</summary>
        public const int MirrorTargets = 5;

        // ------------------------------------------------------------------ Flarequartz (Ember, Quartz Ward)

        /// <summary>Seconds between two answering shards: at most two a second.</summary>
        public const float FlareGap = 0.5f;
        /// <summary>Damage of one burning shard before the core level.</summary>
        public const float FlareDamage = 34f;
        /// <summary>An attacker further away than this gets no answer (metres).</summary>
        public const float FlareReach = 60f;
        /// <summary>How fast a shard flies (metres per second).</summary>
        public const float FlareSpeed = 42f;

        // ------------------------------------------------------------------ Twin Roc (Storm, Roc Call)

        /// <summary>The second strike falls this long after the first one.</summary>
        public const float TwinDelay = 0.65f;
        /// <summary>The second strike looks for a marked enemy this close to the player (metres).</summary>
        public const float TwinReach = 45f;
        /// <summary>Damage of the second strike before the core level.</summary>
        public const float TwinDamage = 85f;

        // ------------------------------------------------------------------ Afterimage (Void, Mirage Step)

        /// <summary>The decoy stands this long, then bursts.</summary>
        public const float DecoySeconds = 3f;
        /// <summary>Enemies this close to the decoy turn on it.</summary>
        public const float DecoyPull = 32f;
        /// <summary>Reach of the burst that ends the decoy (metres).</summary>
        public const float DecoyBurst = 6f;
        /// <summary>Damage of that burst before the core level.</summary>
        public const float DecoyDamage = 60f;

        // ------------------------------------------------------------------ Tidemend (Glass, Canal Mend)

        /// <summary>Enemies this close to the mend turn to glass (metres).</summary>
        public const float TideRadius = 8f;
        /// <summary>At most this many enemies are marked by one mend.</summary>
        public const int TideTargets = 8;
        /// <summary>The pet gets back this share of its health while the mend runs.</summary>
        public const float TidePetShare = 0.35f;
        /// <summary>The pet heals over this many seconds.</summary>
        public const float TideSeconds = 3f;

        /// <summary>True for the three Strains that fire when a mark is set off (the others answer a power or a move).</summary>
        public static bool OnBurst(string id)
        {
            return id == StrainRules.Chainflare || id == StrainRules.Overclock || id == StrainRules.EventHorizon;
        }

        /// <summary>What one hit on a Glassbound enemy does to each ally near it. Nothing for a hit that did nothing.</summary>
        public static float Mirrored(float applied, float strength)
        {
            if (float.IsNaN(applied) || float.IsInfinity(applied) || applied < 1f) return 0f;
            return applied * MirrorShare * Math.Max(1f, Math.Min(2f, strength));
        }

        /// <summary>True when a new shard may answer now (last is the time of the one before).</summary>
        public static bool FlareReady(float now, float last)
        {
            return now - last >= FlareGap || now < last;
        }

        /// <summary>One or two letters for a Strain's small icon.</summary>
        public static string Letters(string id)
        {
            switch (id)
            {
                case StrainRules.Chainflare: return "Ch";
                case StrainRules.Overclock: return "Ov";
                case StrainRules.EventHorizon: return "Eh";
                case StrainRules.Mirrorskin: return "Mi";
                case StrainRules.Flarequartz: return "Fl";
                case StrainRules.TwinRoc: return "Tw";
                case StrainRules.Afterimage: return "Af";
                case StrainRules.Tidemend: return "Ti";
                default: return StrainBattleRules.Answers(id) ? StrainBattleRules.Of(id).Letters : "";
            }
        }

        /// <summary>How to make a Strain happen, short enough for a card.</summary>
        public static string Hint(string id)
        {
            switch (id)
            {
                case StrainRules.Chainflare: return "Leave an Ember mark, then set it off with your other hand, a power or your pet near others.";
                case StrainRules.Overclock: return "Leave a Storm mark, then set it off with your other hand, a power or your pet.";
                case StrainRules.EventHorizon: return "Leave a Void mark, then set it off with your other hand, a power or your pet.";
                case StrainRules.Mirrorskin: return "Cast Glass Sight, then hit one marked enemy: the ones beside it are hurt too.";
                case StrainRules.Flarequartz: return "Cast Quartz Ward and let them hit you: every hit throws a burning shard back.";
                case StrainRules.TwinRoc: return "Cast Roc Call: the Roc strikes twice.";
                case StrainRules.Afterimage: return "Cast Mirage Step in a fight: they strike the image you leave, and it bursts.";
                case StrainRules.Tidemend: return "Cast Canal Mend close to enemies: your pet heals and they turn to glass.";
                default: return StrainBattleRules.Answers(id) ? StrainBattleRules.Of(id).Hint : "";
            }
        }

        /// <summary>What each Strain answers, as players know it: the power it changes, or the move of the battle.</summary>
        public static string PowerOf(string id)
        {
            switch (id)
            {
                case StrainRules.Chainflare: return "Ember Chain";
                case StrainRules.Overclock: return "Static Lance";
                case StrainRules.EventHorizon: return "Gravity Well";
                case StrainRules.Mirrorskin: return "Glass Sight";
                case StrainRules.Flarequartz: return "Quartz Ward";
                case StrainRules.TwinRoc: return "Roc Call";
                case StrainRules.Afterimage: return "Mirage Step";
                case StrainRules.Tidemend: return "Canal Mend";
                default: return StrainBattleRules.Answers(id) ? StrainBattleRules.Of(id).Trigger : "";
            }
        }
    }
}
