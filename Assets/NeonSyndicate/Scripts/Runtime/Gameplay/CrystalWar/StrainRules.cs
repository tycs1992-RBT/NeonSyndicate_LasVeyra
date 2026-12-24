using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The Strains: lasting crystals of one family that change how a power or a move works. Sixteen of them, four for each
    /// family (saves remember the ids, never rename one), and all of them act. A Strain acts only while it sits in one of
    /// the Resonator's sockets. The first eight are the echoes of the eight keeps: Chainflare, Overclock and Event Horizon
    /// answer a mark of their own family that is set off (by whatever set it off), the other five their power
    /// (StrainMoreRules). The second eight answer the battle itself: a parry, a swap, a launcher and so on
    /// (StrainBattleRules). Every number here is engine-free and tested offline.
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
        public const string CinderRing = "cinder_ring";
        public const string Crosscurrent = "crosscurrent";
        public const string Fallstone = "fallstone";
        public const string GlassTwin = "glass_twin";
        public const string Kilnburst = "kilnburst";
        public const string Splitbolt = "splitbolt";
        public const string ThirdToll = "third_toll";
        public const string Kinlight = "kinlight";

        /// <summary>How many Strains are the echoes of the eight keeps; the ones behind them answer the battle.</summary>
        public const int KeepStrains = 8;

        /// <summary>
        /// Every Strain id: the keeps' eight in keep order, then the eight of the battle. Never reorder or remove one
        /// (saves store these ids), only add at the end.
        /// </summary>
        public static readonly string[] All =
        {
            Chainflare, Overclock, EventHorizon, Mirrorskin, Flarequartz, TwinRoc, Afterimage, Tidemend,
            CinderRing, Crosscurrent, Fallstone, GlassTwin, Kilnburst, Splitbolt, ThirdToll, Kinlight
        };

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
        /// <summary>The burst hit it counts with when no gun is in hand (a gauntlet, a power or the pet set the mark off).</summary>
        public const float HorizonHandHit = 150f;

        /// <summary>The hit Event Horizon counts with: that of the hands, or of the gun in hand when that one is bigger.</summary>
        public static float HorizonHit(float gunBurst, float powerScale)
        {
            float hands = HorizonHandHit * Math.Max(1f, float.IsNaN(powerScale) ? 1f : powerScale);
            return float.IsNaN(gunBurst) ? hands : Math.Max(hands, gunBurst);
        }

        public static bool IsKnown(string id)
        {
            return Array.IndexOf(All, id) >= 0;
        }

        /// <summary>True for every Strain that acts in the game: all of them.</summary>
        public static bool Implemented(string id)
        {
            return IsKnown(id);
        }

        public static WarFamily FamilyOf(string id)
        {
            switch (id)
            {
                case Chainflare: case Flarequartz: case CinderRing: case Kilnburst: return WarFamily.Ember;
                case Overclock: case TwinRoc: case Crosscurrent: case Splitbolt: return WarFamily.Storm;
                case EventHorizon: case Afterimage: case Fallstone: case ThirdToll: return WarFamily.Void;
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
                default: return StrainBattleRules.Answers(id) ? StrainBattleRules.Of(id).Name : "Unknown Strain";
            }
        }

        /// <summary>What the Strain does, in one plain sentence.</summary>
        public static string Describe(string id)
        {
            switch (id)
            {
                case Chainflare: return "Set off a Kindled mark and the fire leaps to the two nearest enemies.";
                case Overclock: return "Set off a Stormlit mark and 30 percent of your crystal bar comes back.";
                case EventHorizon: return "Set off an Unmoored mark and a hole opens for three seconds. It drags enemies in, then throws them.";
                case Mirrorskin: return "Glassbound enemies pass 20 percent of the damage they take to allies within 6 m.";
                case Flarequartz: return "Hits the ward absorbs answer with a burning shard that leaves Kindled.";
                case TwinRoc: return "A second strike on the nearest marked target.";
                case Afterimage: return "A decoy that draws fire, then bursts and leaves Unmoored.";
                case Tidemend: return "Also heals the active Bond and leaves Glassbound within 8 m.";
                default: return StrainBattleRules.Answers(id) ? StrainBattleRules.Of(id).Says : "";
            }
        }

        /// <summary>
        /// A socketed burst Strain fires when a mark of its own family is set off, whatever set it off: a gauntlet hit, the
        /// off hand, a swap, a power or the pet (the other Strains wait for their power or their move).
        /// </summary>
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
