using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Debug calls for the horde bosses: put one in front of the player, make it use a move, halve it, read its state.</summary>
    public sealed partial class HordeBoss
    {
        /// <summary>Debug: the boss of a tier 9 metres before the player with 12 swarmers (through HordeSystem.DebugBoss).</summary>
        public static HordeBoss DebugSpawn(int tier) { return HordeSystem.DebugBoss(tier); }

        /// <summary>
        /// Debug, the work behind DebugSpawn: folds the boss that stands, makes the body 9 metres before the player, readies
        /// the swarm with 12 swarmers of its family around it and begins the fight. Null without a player.
        /// </summary>
        public static HordeBoss DebugStart(int tier)
        {
            PlayerController p = Game.Player;
            if (p == null) return null;
            tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            if (Instance != null) Instance.Fold();
            Vector3 ahead = MathUtil.Flat(p.transform.forward);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            ahead.Normalize();
            Vector3 at = p.transform.position + ahead * 9f;
            HordeTier t = HordeRules.Tier(tier);
            float hit = GauntletMoves.BaseDamage(default(ArmKind));
            float swarmer = HordeRules.SwarmHealth(tier, hit, 1f);
            HordeSwarm swarm = HordeSwarm.Instance;
            if (swarm == null && BattleFx.Root != null) swarm = HordeSwarm.Make(BattleFx.Root);
            if (swarm != null)
            {
                if (swarm.Alive == 0) swarm.Begin(at, tier, swarmer, t.Bite, hit);
                int kind = (int)HordeBossRules.Family(tier);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 dir = MathUtil.DirFromYaw(i * 30f);
                    swarm.Add(kind, at + dir * 5f, dir);
                }
            }
            CharacterBase body = SpawnBody(tier, at, Mathf.Atan2(-ahead.x, -ahead.z) * Mathf.Rad2Deg, HordeRules.BossHealth(tier, hit, 1f));
            if (body == null) return null;
            HordeBoss b = body.gameObject.AddComponent<HordeBoss>();
            b.Begin(body, tier, swarm);
            return b;
        }

        /// <summary>Debug: the boss that fights uses this move next (0 to 2) as soon as it is free. Returns what happened in words.</summary>
        public static string DebugMove(int move)
        {
            HordeBoss b = Instance;
            if (b == null || b.Body == null || b.Beaten) return "No horde boss stands. Call HordeBoss.DebugSpawn(tier) first.";
            int i = Mathf.Clamp(move, 0, b._row.Moves.Length - 1);
            if (b._m != null) b.StopMove();
            b._forcedMove = i;
            b._stage = Stage.Rest;
            b._rest = 0.05f;
            return b._row.Name + " will use " + b._row.Moves[i].Name + " (" + b._row.Moves[i].Best + ").";
        }

        /// <summary>Debug: takes the boss that fights down to just under half health, so it changes. Returns what happened in words.</summary>
        public static string DebugHalf()
        {
            HordeBoss b = Instance;
            if (b == null || b.Body == null || b.Body.Health == null || b.Beaten) return "No horde boss stands. Call HordeBoss.DebugSpawn(tier) first.";
            if (b.Changed) return b._row.Name + " has changed already (" + b._row.HalfName + ").";
            b.Body.Health.Health = Mathf.Min(b.Body.Health.Health, b.Body.Health.MaxHealth * (HordeBossRules.HalfAt - 0.02f));
            return b._row.Name + " is at half health: " + b._row.HalfName + ". " + b._row.HalfLine;
        }

        /// <summary>Debug: one line on the boss that fights.</summary>
        public static string DebugState()
        {
            HordeBoss b = Instance;
            if (b == null) return "No horde boss.";
            if (b.Body == null) return "Horde boss without a body (" + b._stage + ").";
            string move = b._m != null ? b._m.Name + (b._crystalOn ? " (crystal " + b._ct.ToString("0.0") + " s)" : " (" + b._t.ToString("0.0") + " s)") : "no move";
            return b._row.Name + " tier " + b.Tier + " " + b._family + ", health " + Mathf.RoundToInt(b.HealthShare * 100f) + "%, " + b._stage + ", " + move
                + ", rest " + b._rest.ToString("0.0") + ", changed " + (b.Changed ? "yes" : "no") + ", court " + (b._courtUp ? b._courtN.ToString() : "none")
                + ", swarm " + (b.Swarm != null ? b.Swarm.Alive.ToString() : "none") + ", errors " + b._errors;
        }
    }
}
