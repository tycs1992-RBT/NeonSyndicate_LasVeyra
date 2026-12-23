using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The four things that can be built at Hearthspire. The numbers are saved: never renumber.</summary>
    public enum HearthModule
    {
        /// <summary>A ward turret that marks attackers and shoots them.</summary>
        Watchtower = 0,
        /// <summary>A stronger ward and a crystal barricade in the gate.</summary>
        Bulwark = 1,
        /// <summary>A roost: resting pets heal faster and one more pet keeps guard.</summary>
        Conservatory = 2,
        /// <summary>A waygate between home and the claimed keeps.</summary>
        FlightDais = 3
    }

    /// <summary>What one level of a module costs: money and crafting materials.</summary>
    public sealed class HearthCost
    {
        /// <summary>Money.</summary>
        public readonly int Money;
        /// <summary>Crafting material ids.</summary>
        public readonly string[] Materials;
        public readonly int[] Counts;

        /// <summary>A price: money and as many counts as materials.</summary>
        public HearthCost(int money, string[] materials, int[] counts)
        {
            Money = money;
            Materials = materials;
            Counts = counts;
        }
    }

    /// <summary>
    /// The numbers of the home base: what each module costs and does at levels 0 to 3, how strong the ward, the gate and
    /// the turrets are, and what a repair costs. Level 0 is not built; a module that is offline counts as level 0 in a
    /// fight. Engine-free, tested offline (LookHearthTests).
    /// </summary>
    public static class HearthRules
    {
        /// <summary>How many modules there are.</summary>
        public const int Modules = 4;
        /// <summary>The highest level of a module.</summary>
        public const int MaxLevel = 3;

        /// <summary>Seconds between two shots of a ward turret.</summary>
        public const float TowerInterval = 0.3f;
        /// <summary>The guard pet strikes this often, in seconds, and this far.</summary>
        public const float GuardInterval = 2.4f;
        /// <summary>How far the guard pet strikes, in metres.</summary>
        public const float GuardReach = 17f;

        private static readonly HearthCost[,] Costs =
        {
            {
                new HearthCost(1500, new[] { "shard_chunk" }, new[] { 4 }),
                new HearthCost(4000, new[] { "shard_chunk", "regulator_cog" }, new[] { 8, 2 }),
                new HearthCost(9000, new[] { "golem_core", "regulator_cog" }, new[] { 2, 4 })
            },
            {
                new HearthCost(1200, new[] { "shard_chunk" }, new[] { 6 }),
                new HearthCost(3500, new[] { "basilisk_scale", "ember_crystal" }, new[] { 4, 2 }),
                new HearthCost(8000, new[] { "basilisk_scale", "golem_core" }, new[] { 8, 2 })
            },
            {
                new HearthCost(1000, new[] { "mite_dust" }, new[] { 6 }),
                new HearthCost(3000, new[] { "mite_dust", "wyvern_membrane" }, new[] { 10, 3 }),
                new HearthCost(7000, new[] { "wyvern_membrane", "crown_gem" }, new[] { 6, 1 })
            },
            {
                new HearthCost(2000, new[] { "void_thread" }, new[] { 2 }),
                new HearthCost(4500, new[] { "void_thread", "wyvern_membrane" }, new[] { 4, 2 }),
                new HearthCost(9000, new[] { "void_thread", "rift_shard" }, new[] { 6, 4 })
            }
        };

        /// <summary>A level kept inside 0 to 3.</summary>
        public static int Clamp(int level)
        {
            return Math.Max(0, Math.Min(MaxLevel, level));
        }

        /// <summary>True for one of the four modules.</summary>
        public static bool Valid(HearthModule m)
        {
            return (int)m >= 0 && (int)m < Modules;
        }

        /// <summary>The price of raising a module to a level (1 to 3), or null when there is no such level.</summary>
        public static HearthCost CostOf(HearthModule m, int level)
        {
            return Valid(m) && level >= 1 && level <= MaxLevel ? Costs[(int)m, level - 1] : null;
        }

        /// <summary>The module's name on screen.</summary>
        public static string NameOf(HearthModule m)
        {
            switch (m)
            {
                case HearthModule.Watchtower: return "Watchtower";
                case HearthModule.Bulwark: return "Bulwark";
                case HearthModule.Conservatory: return "Conservatory";
                default: return "Flight Dais";
            }
        }

        /// <summary>The crystal family that lights a module (its colour in the yard and in the panel).</summary>
        public static string FamilyOf(HearthModule m)
        {
            switch (m)
            {
                case HearthModule.Watchtower: return "storm";
                case HearthModule.Bulwark: return "glass";
                case HearthModule.Conservatory: return "ember";
                default: return "void";
            }
        }

        /// <summary>What a level gives, in one plain sentence (level 0: what the module is for).</summary>
        public static string Gives(HearthModule m, int level)
        {
            int l = Clamp(level);
            switch (m)
            {
                case HearthModule.Watchtower:
                    if (l == 0) return "A turret that marks attackers and shoots them.";
                    return (TowerCount(l) > 1 ? "Two turrets" : "One turret") + ", range " + Mathf.RoundToInt(TowerRange(l)) + " m, damage " + Mathf.RoundToInt(TowerDamage(l, 1)) + " a shot.";
                case HearthModule.Bulwark:
                    if (l == 0) return "A stronger ward and a crystal barricade in the gate.";
                    return "Ward +" + Mathf.RoundToInt(WardStrength(1, l) - WardStrength(1, 0)) + ", gate barricade " + Mathf.RoundToInt(GateStrength(l)) + ".";
                case HearthModule.Conservatory:
                    if (l == 0) return "A roost where resting pets heal faster. One of them keeps guard.";
                    return "Resting pets heal " + RestSpeed(l).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " times as fast. One guard pet, " + Mathf.RoundToInt(GuardDamage(l)) + " damage a strike.";
                default:
                    if (l == 0) return "A waygate from home to your keeps and back.";
                    if (l == 1) return "Travel to your keeps and back, every " + Mathf.RoundToInt(WaygateWait(l)) + " seconds.";
                    return "Travel every " + Mathf.RoundToInt(WaygateWait(l)) + " seconds. " + (TributeHome(l) >= 1f ? "All tribute" : "Half of all tribute") + " flies home at dawn.";
            }
        }

        // ================================================================== strengths

        /// <summary>How much the ward can take: the core level and the Bulwark make it stronger.</summary>
        public static float WardStrength(int coreLevel, int bulwark)
        {
            return 1000f + 200f * Math.Max(0, Math.Min(6, coreLevel - 1)) + 350f * Clamp(bulwark);
        }

        /// <summary>How much the gate barricade can take (none without a Bulwark: the gate stands open).</summary>
        public static float GateStrength(int bulwark)
        {
            int l = Clamp(bulwark);
            return l == 0 ? 0f : 500f + 450f * (l - 1);
        }

        /// <summary>How many ward turrets stand on the towers.</summary>
        public static int TowerCount(int level)
        {
            int l = Clamp(level);
            return l == 0 ? 0 : (l >= 3 ? 2 : 1);
        }

        /// <summary>How far a turret sees, in metres.</summary>
        public static float TowerRange(int level)
        {
            int l = Clamp(level);
            return l == 0 ? 0f : 34f + 7f * (l - 1);
        }

        /// <summary>One turret shot. Enemies grow with the city tier, so the turret does too.</summary>
        public static float TowerDamage(int level, int tier)
        {
            int l = Clamp(level);
            return l == 0 ? 0f : (9f + 3f * (l - 1)) * OnslaughtRules.TierFactor(tier);
        }

        /// <summary>How much a turret can take before it falls silent for the rest of the night.</summary>
        public static float TowerStrength(int level)
        {
            int l = Clamp(level);
            return l == 0 ? 0f : 260f + 90f * (l - 1);
        }

        /// <summary>How many times as fast a resting pet recovers.</summary>
        public static float RestSpeed(int level)
        {
            switch (Clamp(level))
            {
                case 1: return 1.5f;
                case 2: return 2f;
                case 3: return 3f;
                default: return 1f;
            }
        }

        /// <summary>One strike of the guard pet.</summary>
        public static float GuardDamage(int level)
        {
            int l = Clamp(level);
            return l == 0 ? 0f : 45f + 25f * (l - 1);
        }

        /// <summary>Seconds between two journeys through the waygate.</summary>
        public static float WaygateWait(int level)
        {
            switch (Clamp(level))
            {
                case 1: return 180f;
                case 2: return 60f;
                case 3: return 15f;
                default: return 0f;
            }
        }

        /// <summary>The share of the stored tribute that flies home at dawn by itself.</summary>
        public static float TributeHome(int level)
        {
            switch (Clamp(level))
            {
                case 2: return 0.5f;
                case 3: return 1f;
                default: return 0f;
            }
        }

        /// <summary>Money to bring every module back after a lost night: small, and never more than 3000.</summary>
        public static int RepairCost(int levelsBuilt)
        {
            return levelsBuilt <= 0 ? 0 : Math.Min(3000, 300 + 200 * levelsBuilt);
        }
    }
}
