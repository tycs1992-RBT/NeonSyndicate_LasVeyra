using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The mind of a horde boss on top of an ordinary creature body: moves that use the swarm (calls it, eats it, throws it),
    /// each with a clear sign first. Stand in: the creature only fights as its species does.
    /// </summary>
    public sealed class HordeBoss : MonoBehaviour
    {
        /// <summary>The body it moves, its tier and the swarm it commands (null when it is tried alone).</summary>
        public CharacterBase Body { get; private set; }
        public int Tier { get; private set; }
        public HordeSwarm Swarm { get; private set; }

        /// <summary>Takes over a creature that HordeSystem has just placed. Its health is already set.</summary>
        public void Begin(CharacterBase body, int tier, HordeSwarm swarm)
        {
            Body = body;
            Tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            Swarm = swarm;
        }

        /// <summary>Spawns the boss of a tier 12 m in front of him, for a look at its moves.</summary>
        public static HordeBoss DebugSpawn(int tier) { return HordeSystem.DebugBoss(tier); }
    }
}
