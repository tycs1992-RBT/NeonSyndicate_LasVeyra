using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a horde boss does with its swarm: it drags swarmers to itself, holds them where it wants them, eats them,
    /// throws them, breaks them and makes the rest give way. HordeBoss runs before the swarm each frame, so what it sets
    /// here is what the swarm then walks and draws.
    /// </summary>
    public sealed partial class HordeSwarm
    {
        /// <summary>True for a swarmer the boss can use: alive, out of the tear, not flying and not frozen.</summary>
        internal bool BossCanUse(int i)
        {
            if (i < 0 || i >= Most || !_alive[i]) return false;
            SwarmDeed d = _mind[i].Deed;
            return d != SwarmDeed.Rise && d != SwarmDeed.Thrown && d != SwarmDeed.Breaking && Agents[i].Frozen <= 0.05f;
        }

        /// <summary>True while a swarmer lives (it may still be climbing out).</summary>
        internal bool BossLives(int i) { return i >= 0 && i < Most && _alive[i]; }

        /// <summary>The middle of a swarmer's body.</summary>
        internal Vector3 BossMiddle(int i) { return i >= 0 && i < Most ? Middle(i) : Vector3.zero; }

        /// <summary>The nearest swarmer the boss can use that is not in the list of those it holds already, or -1.</summary>
        internal int BossNearest(Vector3 at, float reach, int[] held, int count)
        {
            int best = -1;
            float least = reach * reach;
            for (int i = 0; i < Most; i++)
            {
                if (!BossCanUse(i)) continue;
                bool taken = false;
                for (int k = 0; k < count && !taken; k++) taken = held[k] == i;
                if (taken) continue;
                Vector3 d = Agents[i].Pos - at;
                float far = d.x * d.x + d.z * d.z;
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        /// <summary>Drags one towards a point at a speed: it cannot bite, it only stumbles there. Call every frame.</summary>
        internal void BossDrag(int i, Vector3 to, float speed, float lift)
        {
            if (!BossCanUse(i)) return;
            Vector3 way = to - Agents[i].Pos;
            way.y = 0f;
            float far = way.magnitude;
            // The swarm takes a little of the speed away each frame; this makes up for it.
            _mind[i].Vel = far > 0.05f ? way / far * Mathf.Min(speed, far * 8f) * 1.1f : Vector3.zero;
            if (far > 0.05f) Agents[i].Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            Agents[i].Lift = Mathf.Max(0f, lift);
            Agents[i].Phase += speed * Time.deltaTime;
            if (_mind[i].Deed != SwarmDeed.Stun || _mind[i].Length - _mind[i].T < 0.2f) Do(i, SwarmDeed.Stun, 0.35f);
        }

        /// <summary>Lights one up as it loads (0 dark to 1 full): the same glow as before its own bite.</summary>
        internal void BossLight(int i, float share)
        {
            if (i >= 0 && i < Most && _alive[i]) Agents[i].Wind = Mathf.Clamp01(share);
        }

        /// <summary>Eaten: it is gone at once, without its own death and without a blast.</summary>
        internal void BossEat(int i)
        {
            if (i < 0 || i >= Most || !_alive[i]) return;
            Lose(i);
        }

        /// <summary>Broken by the boss: it dies its own death (and its kind's blast follows), but the kill is nobody's.</summary>
        internal void BossBreak(int i, Vector3 way)
        {
            if (i < 0 || i >= Most || !_alive[i]) return;
            Harm(i, 99999f, (WarFamily)Agents[i].Kind, way, 5f, false);
        }

        /// <summary>Thrown by the boss: it flies and breaks what it meets.</summary>
        internal void BossThrow(int i, Vector3 speed)
        {
            if (BossCanUse(i)) Thrown(i, speed);
        }

        /// <summary>Everything within a reach of a point is pushed away from it: the swarm gives way to its leader.</summary>
        internal void BossGiveWay(Vector3 from, float reach, float speed, int[] held, int count)
        {
            float r2 = reach * reach;
            for (int i = 0; i < Most; i++)
            {
                if (!BossCanUse(i)) continue;
                Vector3 d = Agents[i].Pos - from;
                d.y = 0f;
                float far = d.sqrMagnitude;
                if (far > r2) continue;
                bool taken = false;
                for (int k = 0; k < count && !taken; k++) taken = held[k] == i;
                if (taken) continue;
                Vector3 out2 = far > 0.01f ? d / Mathf.Sqrt(far) : new Vector3(1f, 0f, 0f);
                Shove(i, out2 * speed, 0.45f);
            }
        }

        /// <summary>Swarmers in a lane (from a point along a way, this long and half this wide) are thrown out of it or broken.</summary>
        internal int BossClearLane(Vector3 from, Vector3 way, float fromAlong, float toAlong, float halfWidth, bool breaks)
        {
            int n = 0;
            Vector3 right = new Vector3(way.z, 0f, -way.x);
            for (int i = 0; i < Most; i++)
            {
                if (!BossCanUse(i)) continue;
                Vector3 d = Agents[i].Pos - from;
                float along = d.x * way.x + d.z * way.z, side = d.x * right.x + d.z * right.z;
                if (along < fromAlong || along > toAlong || Mathf.Abs(side) > halfWidth) continue;
                n++;
                if (breaks) BossBreak(i, way);
                else Thrown(i, way * 9f + right * (side >= 0f ? 5f : -5f) + Vector3.up * 5f);
            }
            return n;
        }

        /// <summary>How many living swarmers stand within a reach of a point.</summary>
        internal int BossCount(Vector3 at, float reach)
        {
            int n = 0;
            float r2 = reach * reach;
            for (int i = 0; i < Most; i++)
            {
                if (!_alive[i]) continue;
                Vector3 d = Agents[i].Pos - at;
                if (d.x * d.x + d.z * d.z <= r2) n++;
            }
            return n;
        }
    }
}
