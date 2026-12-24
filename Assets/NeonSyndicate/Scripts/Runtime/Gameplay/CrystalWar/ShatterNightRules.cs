using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What an attacker does on a Shatter Night. Each role is one creature the player already knows.</summary>
    public enum NightRole
    {
        /// <summary>Shard Golem: walks to the gate and breaks it, then goes for the core.</summary>
        Breaker = 0,
        /// <summary>Crystal Basilisk: stays outside and lobs crystal over the walls.</summary>
        Spitter = 1,
        /// <summary>Dune Wyrm: comes up inside the yard.</summary>
        Burrower = 2,
        /// <summary>Violet Wyvern: dives at the turrets.</summary>
        Flier = 3,
        /// <summary>Glass Mite swarm: drains the ward at the core.</summary>
        Leech = 4
    }

    /// <summary>The boss that ends a night.</summary>
    public struct NightBoss
    {
        /// <summary>The creature it is made from.</summary>
        public string Species;
        /// <summary>Its name on the bar.</summary>
        public string Name;
        /// <summary>What it goes for.</summary>
        public NightRole Role;
        /// <summary>One line that tells the player what it does.</summary>
        public string Hint;
        /// <summary>Its health against an ordinary one of its kind.</summary>
        public float HealthScale;
    }

    /// <summary>
    /// The rules of the Shatter Nights: when a night comes, how many waves it has, which attackers come in which wave,
    /// the boss at the end, and what it pays or costs. Engine-free, tested offline (LookHearthTests).
    /// </summary>
    public static class ShatterNightRules
    {
        /// <summary>How many attacker roles there are.</summary>
        public const int Roles = 5;
        /// <summary>Every third in-game night.</summary>
        public const int EveryDays = 3;
        /// <summary>The announcement comes at dawn, or later that day when the player was busy, but not after this hour.</summary>
        public const float DawnHour = 6f;
        /// <summary>After this hour a night is not announced any more; it waits for the next day.</summary>
        public const float LastAnnounceHour = 17f;
        /// <summary>The call home, the start and the hour at which the ward stops waiting for him.</summary>
        public const float CallHour = 19.5f;
        /// <summary>The night can begin from this hour, when he is home.</summary>
        public const float StartHour = 21f;
        /// <summary>Nobody home by this hour: the night passes without him.</summary>
        public const float GiveUpHour = 23.5f;
        /// <summary>The shortest night.</summary>
        public const int MinWaves = 5;
        /// <summary>The longest night.</summary>
        public const int MaxWaves = 8;
        /// <summary>Seconds of peace between two waves.</summary>
        public const float BreakSeconds = 9f;
        /// <summary>A wave that is not beaten after this long lets the next one come (a night can never hang).</summary>
        public const float WaveMaxSeconds = 110f;
        /// <summary>The boss has this long; then it breaks off and the ward has held.</summary>
        public const float BossMaxSeconds = 300f;
        /// <summary>He is at home inside this radius, and the ward falls when he stays away longer than this.</summary>
        public const float HomeRadius = 75f;
        /// <summary>He may be out of the yard this long before the night is lost.</summary>
        public const float AwaySeconds = 20f;
        /// <summary>The ward grows back this share of its full strength in every break.</summary>
        public const float MendShare = 0.12f;
        /// <summary>A night called early pays this much more.</summary>
        public const float EarlyBonus = 1.25f;
        /// <summary>A lost night takes this share of the stored tribute, a skipped one much less. Never more than a quarter.</summary>
        public const float LossShare = 0.25f;
        /// <summary>The share of stored tribute a skipped night costs.</summary>
        public const float SkipShare = 0.1f;
        /// <summary>One swarm counts as this many mites.</summary>
        public const int SwarmSize = 6;

        /// <summary>True when a night is due on this day (never on the day of the last one).</summary>
        public static bool Due(int day, int lastNightDay)
        {
            return lastNightDay < 0 || day - lastNightDay >= EveryDays;
        }

        /// <summary>The day of the next night, given today and the last one.</summary>
        public static int NextDay(int day, int lastNightDay)
        {
            return lastNightDay < 0 ? day : Math.Max(day, lastNightDay + EveryDays);
        }

        /// <summary>Five waves at the start, up to eight in a strong city with a strong core.</summary>
        public static int Waves(int tier, int coreLevel)
        {
            int extra = Math.Max(0, Math.Min(4, tier - 1)) + Math.Max(0, Math.Min(4, coreLevel - 1));
            return Math.Min(MaxWaves, MinWaves + extra / 2);
        }

        /// <summary>The first wave a role joins, so every attacker is met alone before they come together.</summary>
        public static int FirstWave(NightRole role)
        {
            switch (role)
            {
                case NightRole.Breaker: return 0;
                case NightRole.Leech: return 1;
                case NightRole.Spitter: return 2;
                case NightRole.Flier: return 3;
                default: return 4;
            }
        }

        /// <summary>The chance weights of the five roles in a wave (index = NightRole). A role new to the wave comes often.</summary>
        public static void Weights(int wave, IList<int> into)
        {
            for (int i = 0; i < Roles; i++)
            {
                NightRole role = (NightRole)i;
                int first = FirstWave(role), weight = 0;
                if (wave >= first)
                {
                    weight = role == NightRole.Breaker ? 4 : role == NightRole.Leech ? 4 : role == NightRole.Burrower ? 2 : 3;
                    if (wave == first && wave > 0) weight += 4;
                }
                into[i] = weight;
            }
        }

        /// <summary>How many of a role may live at once (a swarm counts as one).</summary>
        public static int MostAlive(NightRole role, int wave)
        {
            int late = wave >= 5 ? 1 : 0;
            switch (role)
            {
                case NightRole.Breaker: return 3 + late;
                case NightRole.Spitter: return 2;
                case NightRole.Burrower: return 1;
                case NightRole.Flier: return 2;
                default: return 2 + late;
            }
        }

        /// <summary>The creature behind a role.</summary>
        public static string SpeciesOf(NightRole role)
        {
            switch (role)
            {
                case NightRole.Breaker: return "shard_golem";
                case NightRole.Spitter: return "crystal_basilisk";
                case NightRole.Burrower: return "dune_wyrm";
                case NightRole.Flier: return "violet_wyvern";
                default: return "glass_mite";
            }
        }

        /// <summary>The letter on the map for a role.</summary>
        public static string LetterOf(NightRole role)
        {
            switch (role)
            {
                case NightRole.Breaker: return "B";
                case NightRole.Spitter: return "S";
                case NightRole.Burrower: return "W";
                case NightRole.Flier: return "F";
                default: return "L";
            }
        }

        /// <summary>What the player is told the first time a role comes in a night.</summary>
        public static string HintOf(NightRole role)
        {
            switch (role)
            {
                case NightRole.Breaker: return "BREAKERS go for the gate. Stop them there.";
                case NightRole.Spitter: return "SPITTERS lob crystal over the walls. Leave the marked rings.";
                case NightRole.Burrower: return "A BURROWER comes up inside the yard. Watch the ground.";
                case NightRole.Flier: return "FLIERS dive at the turrets. Shoot them down.";
                default: return "LEECHES drain the ward at the core. Burst them.";
            }
        }

        /// <summary>How much of a species' own health a role has, so that one never takes forever. Grows gently with the tier.</summary>
        public static float HealthScale(NightRole role, int tier)
        {
            float own = role == NightRole.Breaker ? 0.7f : role == NightRole.Spitter ? 0.7f : role == NightRole.Burrower ? 0.28f : role == NightRole.Flier ? 0.75f : 1f;
            return own * OnslaughtRules.TierFactor(tier);
        }

        /// <summary>How hard attackers hit the player.</summary>
        public static float DamageScale(int tier)
        {
            return 0.7f + 0.06f * (Math.Max(1, Math.Min(5, tier)) - 1);
        }

        /// <summary>The boss of the night: three take turns, and each time round they are stronger.</summary>
        public static NightBoss Boss(int nightsWon, int tier)
        {
            int n = Math.Max(0, nightsWon), turn = n % 3, round = Math.Min(4, n / 3);
            float more = (1f + 0.25f * round) * OnslaughtRules.TierFactor(tier);
            switch (turn)
            {
                case 0:
                    return new NightBoss { Species = "shard_golem", Name = "Gatebreaker", Role = NightRole.Breaker, HealthScale = 2.4f * more, Hint = "It walks straight to the gate, then to the core." };
                case 1:
                    return new NightBoss { Species = "violet_wyvern", Name = "Wardtearer", Role = NightRole.Flier, HealthScale = 3.2f * more, Hint = "It dives at the turrets, then at you." };
                default:
                    return new NightBoss { Species = "dune_wyrm", Name = "Deepcoil", Role = NightRole.Burrower, HealthScale = 0.65f * more, Hint = "It comes up under your feet. Keep moving." };
            }
        }

        // ================================================================== what hits do

        /// <summary>How hard a creature's hit counts against the ward at the core.</summary>
        public static float WardHit(NightRole role, float damage)
        {
            if (float.IsNaN(damage) || damage <= 0f) return 0f;
            return damage * (role == NightRole.Leech ? 1.5f : role == NightRole.Breaker ? 1.25f : 1f);
        }

        /// <summary>One lobbed crystal: what it takes from the ward, from the gate or a turret, and from the player standing in it.</summary>
        public const float SpitWard = 34f;
        /// <summary>What a lobbed crystal takes from the gate or a turret.</summary>
        public const float SpitPost = 45f;
        /// <summary>What it takes from the player when he stands in the ring.</summary>
        public const float SpitPlayer = 20f;
        /// <summary>The size of the marked ring.</summary>
        public const float SpitRadius = 2.6f;
        /// <summary>Seconds from the throw to the landing: time to step out.</summary>
        public const float SpitFlight = 1.7f;
        /// <summary>Seconds between two throws of one Spitter.</summary>
        public const float SpitEvery = 5.5f;

        // ================================================================== pay and price

        /// <summary>Money for a held night.</summary>
        public static int Money(int waves, int tier, bool early)
        {
            float m = (1200f + 300f * Math.Max(0, waves - MinWaves)) * OnslaughtRules.TierFactor(tier) * (early ? EarlyBonus : 1f);
            return (int)Math.Round(m / 50f) * 50;
        }

        /// <summary>The materials of a held night: what the attackers are made of. Fills the two lists.</summary>
        public static void Materials(int waves, bool early, List<string> ids, List<int> counts)
        {
            float k = early ? EarlyBonus : 1f;
            Put(ids, counts, "shard_chunk", 3 + waves / 2, k);
            Put(ids, counts, "mite_dust", 4, k);
            Put(ids, counts, "basilisk_scale", 2, k);
            Put(ids, counts, "wyvern_membrane", 2, k);
            if (waves >= 6) Put(ids, counts, "golem_core", 1, k);
            if (waves >= 7) Put(ids, counts, "rift_shard", 2, k);
        }

        /// <summary>The family crystals of a held night: this many of each of the four, three for the shortest night, six for the longest.</summary>
        public static int Crystals(int waves, bool early)
        {
            int n = Math.Max(MinWaves, Math.Min(MaxWaves, waves)) - 2;
            return (int)Math.Ceiling(n * (early ? EarlyBonus : 1f) - 0.001f);
        }

        private static void Put(List<string> ids, List<int> counts, string id, int n, float k)
        {
            ids.Add(id);
            counts.Add((int)Math.Ceiling(n * k - 0.001f));
        }

        /// <summary>The gun in the chest: Rare at first, Epic from the third held night, Legendary from the sixth, Mythic from the tenth.</summary>
        public static Rarity ChestRarity(int nightsWonBefore)
        {
            if (nightsWonBefore >= 9) return Rarity.Mythic;
            if (nightsWonBefore >= 5) return Rarity.Legendary;
            if (nightsWonBefore >= 2) return Rarity.Epic;
            return Rarity.Rare;
        }

        /// <summary>The share of the stored tribute a night takes: never more than a quarter.</summary>
        public static float Loss(bool skipped)
        {
            return Mathf.Min(WarClockRules.LossCap, skipped ? SkipShare : LossShare);
        }
    }
}
