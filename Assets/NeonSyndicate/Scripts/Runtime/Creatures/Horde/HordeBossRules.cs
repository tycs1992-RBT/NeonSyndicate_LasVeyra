using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The five leaders of the breaches, free of the engine: whose body they wear, what they are called, how much they can take.</summary>
    public static class HordeBossRules
    {
        private static readonly string[] Bodies = { "ember_scavenger", "sun_griffin", "crystal_basilisk", "quartz_drake", "quartz_drake" };

        /// <summary>The creature species whose body the boss of a tier uses.</summary>
        public static string Species(int tier) { return Bodies[Mathf.Clamp(tier, 1, HordeRules.Tiers) - 1]; }

        public static string Name(int tier) { return HordeRules.Tier(tier).Boss; }

        /// <summary>Its health: sixty swarmers of its tier, times the tier.</summary>
        public static float Health(int tier, float swarmer) { return Mathf.Max(200f, swarmer * 60f * Mathf.Clamp(tier, 1, HordeRules.Tiers)); }
    }
}
