using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The Strains: lasting variations of one power, infused at the Hearthspire core from a Heartshard echo. All eight
    /// ids are reserved (saves remember them, never rename one) and all eight act. A Strain acts only while it sits in one
    /// of the Resonator's sockets: Chainflare, Overclock and Event Horizon on a Resonance Burst on their own family's mark,
    /// the other five when their power is used (StrainMoreRules holds their numbers).
    /// Every number here is engine-free and tested offline.
    /// </summary>
    public static class StrainRules
    {
        /// <summary>Resonator sockets at core level 1 (ResonatorRules.SocketsFor gives more at a higher level).</summary>
        public const int SocketCount = 2;

        public const string Chainflare = "chainflare";
        public const string Overclock = "overclock";
        public const string EventHorizon = "event_horizon";
        public const string Mirrorskin = "mirrorskin";
        public const string Flarequartz = "flarequartz";
        public const string TwinRoc = "twin_roc";
        public const string Afterimage = "afterimage";
        public const string Tidemend = "tidemend";

        /// <summary>Every reserved Strain id, in keep order. Never reorder or remove one: saves store these ids.</summary>
        public static readonly string[] All = { Chainflare, Overclock, EventHorizon, Mirrorskin, Flarequartz, TwinRoc, Afterimage, Tidemend };

        // ------------------------------------------------------------------ Chainflare (Ember)

        /// <summary>Chainflare throws Kindled onto this many of the nearest other enemies.</summary>
        public const int ChainflareTargets = 2;
        /// <summary>Chainflare reaches enemies this close to the burst (metres).</summary>
        public const float ChainflareRadius = 12f;

        // ------------------------------------------------------------------ Overclock (Storm)

        /// <summary>Overclock refunds this share of the crystal bar's maximum.</summary>
        public const float OverclockRefund = 0.30f;

        // ------------------------------------------------------------------ Event Horizon (Void)

        /// <summary>The singularity lasts this long, then throws everything it caught.</summary>
        public const float HorizonSeconds = 3f;
        /// <summary>The singularity pulls enemies this close (metres).</summary>
        public const float HorizonRadius = 10f;
        /// <summary>Fastest pull (metres per second), felt at the edge of the radius.</summary>
        public const float HorizonPullSpeed = 6f;
        /// <summary>Caught enemies stop this close to the core instead of stacking on one point.</summary>
        public const float HorizonCoreRadius = 1.4f;
        /// <summary>The closing throw: outward and upward speed (metres per second).</summary>
        public const float HorizonThrowOut = 9f;
        public const float HorizonThrowUp = 6f;
        /// <summary>The closing throw hurts each caught enemy by this share of the burst hit.</summary>
        public const float HorizonThrowShare = 0.35f;

        public static bool IsKnown(string id)
        {
            return Array.IndexOf(All, id) >= 0;
        }

        /// <summary>True for every Strain that acts in the game: all eight.</summary>
        public static bool Implemented(string id)
        {
            return IsKnown(id);
        }

        public static WarFamily FamilyOf(string id)
        {
            switch (id)
            {
                case Chainflare: case Flarequartz: return WarFamily.Ember;
                case Overclock: case TwinRoc: return WarFamily.Storm;
                case EventHorizon: case Afterimage: return WarFamily.Void;
                default: return WarFamily.Glass;
            }
        }

        public static string NameOf(string id)
        {
            switch (id)
            {
                case Chainflare: return "Chainflare";
                case Overclock: return "Overclock";
                case EventHorizon: return "Event Horizon";
                case Mirrorskin: return "Mirrorskin";
                case Flarequartz: return "Flarequartz";
                case TwinRoc: return "Twin Roc";
                case Afterimage: return "Afterimage";
                case Tidemend: return "Tidemend";
                default: return "Unknown Strain";
            }
        }

        /// <summary>What the Strain does, in one plain sentence.</summary>
        public static string Describe(string id)
        {
            switch (id)
            {
                case Chainflare: return "A burst on a Kindled target throws Kindled onto the two nearest enemies.";
                case Overclock: return "A burst on a Stormlit target refunds 30 percent of the crystal bar.";
                case EventHorizon: return "A burst on an Unmoored target becomes a three second singularity that drags enemies in, then throws them.";
                case Mirrorskin: return "Glassbound enemies pass 20 percent of the damage they take to allies within 6 m.";
                case Flarequartz: return "Hits the ward absorbs answer with a burning shard that leaves Kindled.";
                case TwinRoc: return "A second strike on the nearest marked target.";
                case Afterimage: return "A decoy that draws fire, then bursts and leaves Unmoored.";
                case Tidemend: return "Also heals the active Bond and leaves Glassbound within 8 m.";
                default: return "";
            }
        }

        /// <summary>A socketed burst Strain fires on a burst whose mark belongs to its own family (the others wait for their power).</summary>
        public static bool Triggers(string id, WarFamily markFamily)
        {
            return StrainMoreRules.OnBurst(id) && FamilyOf(id) == markFamily;
        }

        /// <summary>Crystal energy Overclock gives back for a bar of this size.</summary>
        public static float OverclockEnergy(float maxEnergy)
        {
            if (float.IsNaN(maxEnergy) || float.IsInfinity(maxEnergy) || maxEnergy <= 0f) return 0f;
            return maxEnergy * OverclockRefund;
        }

        /// <summary>
        /// How fast the singularity pulls an enemy at this distance (metres per second): strongest at the edge so the
        /// whole circle closes at once, zero inside the core radius, zero outside the reach.
        /// </summary>
        public static float HorizonPull(float distance)
        {
            if (float.IsNaN(distance) || distance <= HorizonCoreRadius || distance > HorizonRadius) return 0f;
            float t = (distance - HorizonCoreRadius) / (HorizonRadius - HorizonCoreRadius);
            return HorizonPullSpeed * (0.35f + 0.65f * t);
        }
    }
}
