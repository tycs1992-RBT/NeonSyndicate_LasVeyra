using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What happens to a swarmer that is hit: the wheel of four, being thrown, how each kind dies and what that does to its
    /// neighbours, the marks that spread from kills, and the chain a Fusion runs through the crowd.
    /// </summary>
    public sealed partial class HordeSwarm
    {
        private struct Blast { public int Kind; public Vector3 At; public float When; public bool Mine; }

        private sealed class Run
        {
            public Vector3 At;
            public WarFamily By;
            public int Left, Done;
            public float NextAt;
            public readonly bool[] Met = new bool[Most];
        }

        private readonly List<Blast> _blasts = new List<Blast>(64);
        private readonly List<Run> _chains = new List<Run>(4);
        private readonly Stack<Run> _spareRuns = new Stack<Run>(4);
        private int _mainKills;
        private bool _harming;

        /// <summary>The longest chain since Begin, for the wave card and the tests.</summary>
        public int LongestChain { get; private set; }

        private void Listen(bool on)
        {
            BattleHooks.Hit -= OnHit;
            BattleHooks.SetOff -= OnSetOff;
            if (!on) return;
            BattleHooks.Hit += OnHit;
            BattleHooks.SetOff += OnSetOff;
        }

        // ------------------------------------------------------------------ being hit

        /// <summary>The first look at every hit from outside: what is frozen breaks at any touch, the wheel of four counts.</summary>
        internal bool Filter(int i, ref DamageInfo info)
        {
            if (i < 0 || i >= Most || !_alive[i]) return false;
            if (!info.FromPlayer && info.Source != null)
            {
                // The full enemies of the breach fight beside the swarm; their blows pass through it.
                NpcController n = info.Source.GetComponentInParent<NpcController>();
                if (n != null && n.IsHostileToPlayer) return false;
            }
            if (Agents[i].Frozen > 0.05f) info.Amount = Mathf.Max(info.Amount, 99999f);
            else if (info.HasFamily) info.Amount *= Wheel(info.Family, (WarFamily)Agents[i].Kind, info.FromPlayer);
            return true;
        }

        /// <summary>The wheel of four on one of them. With the trait Wheelbreaker his own crystal is never the weak one.</summary>
        private static float Wheel(WarFamily by, WarFamily kind, bool his)
        {
            float k = SwarmRules.Factor(by, kind);
            return his && k < 1f && LootGauntlets.NeverWeak(by) ? 1f : k;
        }

        internal void Hurt(int i, DamageInfo info)
        {
            if (i < 0 || i >= Most || !_alive[i]) return;
            Agents[i].Hurt = 1f;
            Vector3 way = info.Direction;
            way.y = 0f;
            Vector3 push = way.sqrMagnitude > 0.001f ? way.normalized * Mathf.Clamp(2.5f + info.Force * 0.6f, 2.5f, 8f) : Vector3.zero;
            TurnTo(i, info.Source);
            SwarmFx.Hit(Middle(i), Agents[i].Kind, info.HasFamily ? info.Family : (WarFamily)Agents[i].Kind, push);
            if (info.Type == DamageType.Fire) Kindle(i);
            if (_mind[i].Deed != SwarmDeed.Thrown) Shove(i, push, SwarmRules.StunTime);
        }

        /// <summary>Throws one back a little; it cannot bite for that long.</summary>
        private void Shove(int i, Vector3 speed, float seconds)
        {
            _mind[i].Vel = speed;
            Do(i, SwarmDeed.Stun, seconds);
        }

        /// <summary>A stagger from outside (frost, a ward, a bash): it stands still that long.</summary>
        internal void Stunned(int i, float seconds)
        {
            if (i < 0 || i >= Most || !_alive[i] || _mind[i].Deed == SwarmDeed.Thrown || _mind[i].Deed == SwarmDeed.Rise) return;
            if (_mind[i].Deed == SwarmDeed.Stun && _mind[i].Length - _mind[i].T > seconds) return;
            Do(i, SwarmDeed.Stun, Mathf.Clamp(seconds, 0.1f, 2f));
        }

        /// <summary>A strong throw (a heavy blow, a scythe, a hook, an uppercut): above a certain speed it flies and hits others.</summary>
        internal void Thrown(int i, Vector3 speed)
        {
            if (i < 0 || i >= Most || !_alive[i]) return;
            if (speed.magnitude < SwarmRules.ThrownFrom) { Shove(i, new Vector3(speed.x, 0f, speed.z), SwarmRules.StunTime); return; }
            speed = Vector3.ClampMagnitude(speed, 16f);
            if (speed.y < 2.5f) speed.y = 2.5f;
            _mind[i].Vel = speed;
            Do(i, SwarmDeed.Thrown, SwarmRules.ThrownTime);
        }

        /// <summary>
        /// Draws the crowd toward a point (a well in the ground): everybody on his feet within reach slides to its middle. Those
        /// that still climb out of the tear, fly or are frozen stay as they are.
        /// </summary>
        internal void PullIn(Vector3 at, float reach, float speed, float seconds)
        {
            for (int i = 0; i < Most; i++)
            {
                if (!_alive[i] || _mind[i].Deed == SwarmDeed.Rise || _mind[i].Deed == SwarmDeed.Thrown || Agents[i].Lift > 1.4f || Agents[i].Frozen > 0.05f) continue;
                Vector3 d = at - Agents[i].Pos;
                if (Mathf.Abs(d.y) > 2.5f) continue;
                d.y = 0f;
                float m = d.magnitude;
                if (m > reach || m < 0.7f) continue;
                Shove(i, d / m * Mathf.Min(speed, m * 6f), seconds);
            }
        }

        /// <summary>Freezes one of them solid for a while (a wall of ice): then any touch breaks it.</summary>
        internal void Chill(int i, float seconds)
        {
            if (i < 0 || i >= Most || !_alive[i] || _mind[i].Deed == SwarmDeed.Thrown || _mind[i].Deed == SwarmDeed.Rise) return;
            _mind[i].FrozenUntil = Mathf.Max(_mind[i].FrozenUntil, Time.time + seconds);
            Do(i, SwarmDeed.Stun, 0.4f);
        }

        private void Flying(int i, float dt)
        {
            _mind[i].Vel.y -= 18f * dt;
            Vector3 flat = new Vector3(_mind[i].Vel.x, 0f, _mind[i].Vel.z);
            float up = _mind[i].Vel.y;
            _mind[i].Vel = flat;
            Vector3 before = Agents[i].Pos;
            Walk(i, dt, 1f);
            bool wall = flat.magnitude > 3f && (Agents[i].Pos - before).magnitude < flat.magnitude * dt * 0.35f;
            _mind[i].Vel.y = up;
            Agents[i].Lift = Mathf.Max(0f, Agents[i].Lift + up * dt);
            Agents[i].Yaw += 540f * dt;
            Agents[i].Push = _mind[i].Vel;
            for (int k = 0; k < Most; k++)
            {
                if (k == i || !_alive[k] || _mind[k].Deed == SwarmDeed.Thrown) continue;
                Vector3 d = Agents[k].Pos - Agents[i].Pos;
                if (d.x * d.x + d.z * d.z > 0.95f || Agents[i].Lift > 1.5f + Agents[k].Lift) continue;
                Harm(k, _blow * 0.9f, (WarFamily)Agents[i].Kind, flat, 6f, true);
            }
            if (wall) { Harm(i, _blow, (WarFamily)Agents[i].Kind, -flat, 3f, true); return; }
            if (Agents[i].Lift > 0.01f || up > 0f) return;
            // Down again: the fall hurts it.
            Harm(i, _blow * 0.5f, (WarFamily)Agents[i].Kind, flat, 2f, true);
            if (_alive[i]) Shove(i, flat * 0.3f, 0.5f);
        }

        private Vector3 Middle(int i)
        {
            int k = Agents[i].Kind;
            return Agents[i].Pos + Vector3.up * (Agents[i].Lift + (k == (int)SwarmKind.GlassEye ? SwarmMesh.EyeFloats : 0f) + SwarmMesh.Tall[k] * 0.55f * Agents[i].Size);
        }

        /// <summary>
        /// Damage of the swarm's own making (chains, blasts, thrown bodies, fire). It goes straight to the health, without the
        /// numbers, sounds and hooks of a blow, because it may meet forty of them in half a second.
        /// </summary>
        private void Harm(int i, float amount, WarFamily by, Vector3 way, float force, bool mine)
        {
            if (!_alive[i]) return;
            CharacterHealth h = _body[i].Health;
            amount *= Agents[i].Frozen > 0.05f ? 9999f : Wheel(by, (WarFamily)Agents[i].Kind, mine);
            if (h.Health - amount > 0f)
            {
                h.Health -= amount;
                Agents[i].Hurt = 1f;
                return;
            }
            h.Health = 0f;
            way.y = 0f;
            _body[i].SwarmGone();
            End(i, way.sqrMagnitude > 0.001f ? way.normalized * force : Vector3.zero, mine);
            // This road never passes CharacterHealth, so the traits that feed on kills hear of it here (blows from outside there).
            if (mine) LootGauntlets.Killed(_body[i], Agents[i].Pos + Vector3.up * 0.5f, false);
        }

        /// <summary>A blow from outside killed it.</summary>
        internal void Fell(int i, DamageInfo info)
        {
            if (i < 0 || i >= Most || !_alive[i]) return;
            Vector3 way = info.Direction;
            way.y = 0f;
            FelledBy = info.Source;
            End(i, way.sqrMagnitude > 0.001f ? way.normalized * Mathf.Clamp(3f + info.Force, 3f, 12f) : Vector3.zero, true);
        }

        private void End(int i, Vector3 push, bool mine)
        {
            _alive[i] = false;
            _count--;
            Killed++;
            int kind = Agents[i].Kind;
            Vector3 at = Agents[i].Pos;
            Vector3 thrown = SwarmFeelRules.Throw(push, UnityEngine.Random.value);
            Agents[i].Push = thrown + Vector3.up * 1.5f;
            Agents[i].Dying = thrown.sqrMagnitude > 0.01f ? 0.001f : SwarmMesh.ThrownShare;
            Agents[i].Wind = 0f;
            Agents[i].Mark = 0;
            _mind[i].Vel = Vector3.zero;
            Do(i, SwarmDeed.Breaking, SwarmMesh.GoneSeconds);
            SwarmFx.Thrown(Middle(i), kind, thrown);
            if (_blasts.Count < 48) _blasts.Add(new Blast { Kind = kind, At = at, When = Time.time + 0.09f, Mine = mine });
            if (Fallen != null)
            {
                try { Fallen(kind, at, mine); }
                catch (System.Exception e) { Log.Exception("A fallen swarmer", e); }
            }
        }

        /// <summary>The last ones of a wave break one after the other.</summary>
        public void ShatterAll()
        {
            for (int i = 0; i < Most; i++) if (_alive[i]) Harm(i, 99999f, (WarFamily)Agents[i].Kind, Agents[i].Pos - Game.PlayerPosition, 3f, false);
        }

        // ------------------------------------------------------------------ how each kind dies

        private void TickFalls(float dt)
        {
            float now = Time.time;
            for (int b = _blasts.Count - 1; b >= 0; b--)
            {
                if (now < _blasts[b].When) continue;
                Blast x = _blasts[b];
                _blasts.RemoveAt(b);
                Burst(x);
            }
            for (int c = _chains.Count - 1; c >= 0; c--) if (!Hop(_chains[c], now)) { _spareRuns.Push(_chains[c]); _chains.RemoveAt(c); }
        }

        private void Burst(Blast x)
        {
            WarFamily f = (WarFamily)x.Kind;
            int met = 0;
            for (int i = 0; i < Most; i++)
            {
                if (!_alive[i]) continue;
                Vector3 d = Agents[i].Pos - x.At;
                d.y = 0f;
                float m = d.magnitude;
                switch ((SwarmKind)x.Kind)
                {
                    case SwarmKind.CinderMite:
                        if (m < SwarmRules.PatchReach) { Harm(i, _health * 0.3f, f, d, 3f, x.Mine); if (_alive[i]) Kindle(i); }
                        break;
                    case SwarmKind.SparkHound:
                        if (m < 4f && met < 2) { met++; SwarmFx.Chain(x.At + Vector3.up * 0.5f, Middle(i), f); Harm(i, _health * 0.34f, f, d, 3f, x.Mine); }
                        break;
                    case SwarmKind.Grasp:
                        if (m < 4f && m > 0.4f) Shove(i, -d / m * 5f, 0.3f);
                        break;
                    default:
                        if (m < 2.4f) Harm(i, _health * 0.4f, f, d, 4f, x.Mine);
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ marks in the crowd

        private void Marked(int i, float now, float dt)
        {
            ResonanceState s = ResonanceSystem.StateOf(_body[i]);
            WarFamily f;
            Agents[i].Mark = s != ResonanceState.None && MarkFusionRules.FamilyOf(s, out f) ? (int)f + 1 : 0;
            if (s != _mind[i].Mark)
            {
                _mind[i].Mark = s;
                if (now >= _mind[i].SpentUntil && s != ResonanceState.None && MarkFusionRules.FamilyOf(s, out f))
                {
                    // One look and one weakness for each mark; after it is over the same one has to wait a while.
                    _mind[i].SpentUntil = now + 6f;
                    if (f == WarFamily.Ember) Kindle(i);
                    else if (f == WarFamily.Storm) Shove(i, _mind[i].Vel * 0.2f, 0.7f);
                    else if (f == WarFamily.Void) { _mind[i].FloatUntil = now + SwarmRules.FloatTime; Do(i, SwarmDeed.Stun, 0.4f); }
                    else { _mind[i].FrozenUntil = now + SwarmRules.FrozenTime; Do(i, SwarmDeed.Stun, 0.4f); }
                }
            }
            if (now >= _mind[i].BurnUntil) { Agents[i].Burn = 0f; return; }
            Agents[i].Burn = Mathf.Clamp01((_mind[i].BurnUntil - now) / 0.4f);
            _mind[i].BurnTick -= dt;
            if (_mind[i].BurnTick > 0f) return;
            _mind[i].BurnTick = 0.5f;
            // A burning one lights whoever runs beside it.
            for (int k = 0; k < Most; k++)
                if (k != i && _alive[k] && _mind[k].BurnUntil < now && (Agents[k].Pos - Agents[i].Pos).sqrMagnitude < 1.7f && Random.value < 0.35f) Kindle(k);
            Harm(i, _health * 0.14f, WarFamily.Ember, _mind[i].Vel, 1f, true);
        }

        private void Kindle(int i)
        {
            if (Agents[i].Kind == (int)SwarmKind.CinderMite || _mind[i].BurnUntil > Time.time) return;
            _mind[i].BurnUntil = Time.time + SwarmRules.BurnTime;
            _mind[i].BurnTick = 0.4f;
        }

        /// <summary>Every third swarmer the main hand kills marks the nearest living ones with its crystal.</summary>
        private void OnHit(CharacterBase target, ArmKind form, GauntletHit hit, bool killed)
        {
            Creature c = target as Creature;
            if (!killed || c == null || c.Swarm != this || hit == GauntletHit.Special || hit == GauntletHit.Swap) return;
            _mainKills++;
            if (_mainKills % SwarmRules.KillsForMarks != 0) return;
            MarkNear(c.transform.position, GauntletRules.Family(form), SwarmRules.MarksAtOnce, 9f);
        }

        private readonly bool[] _metMark = new bool[Most];

        private void MarkNear(Vector3 at, WarFamily f, int most, float reach)
        {
            System.Array.Clear(_metMark, 0, Most);
            ResonanceState s = MarkFusionRules.MarkOf(f);
            for (int n = 0; n < most; n++)
            {
                int i = SwarmRules.NextOf(Agents, _metMark, _alive, at, reach);
                if (i < 0) return;
                _metMark[i] = true;
                if (ResonanceSystem.StateOf(_body[i]) != ResonanceState.None) { most++; if (most > 24) return; continue; }
                ResonanceSystem.Prime(_body[i], s, n > 0);
                ResonanceSystem.NotePlayerMark(_body[i], s);
            }
        }

        // ------------------------------------------------------------------ the chain

        private void OnSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource how)
        {
            Creature c = target as Creature;
            if (c == null || c.Swarm != this) return;
            Chain(c.ChestPosition, by, SwarmRules.ChainHops + ExtraHops);
        }

        /// <summary>Steps more for every chain (gear and traits set it).</summary>
        public static int ExtraHops;
        /// <summary>Metres more for every step (the trait Long Chain sets it).</summary>
        public static float ExtraReach;

        /// <summary>Lets a set off run through the crowd: from body to body, each step a blow of that family.</summary>
        public void Chain(Vector3 at, WarFamily by, int hops)
        {
            if (hops <= 0 || _chains.Count >= 4 || _count == 0) return;
            Run r = _spareRuns.Count > 0 ? _spareRuns.Pop() : new Run();
            System.Array.Clear(r.Met, 0, Most);
            r.At = at;
            r.By = by;
            r.Left = hops;
            r.Done = 0;
            r.NextAt = Time.time + SwarmRules.ChainStep;
            _chains.Add(r);
        }

        private bool Hop(Run r, float now)
        {
            while (now >= r.NextAt)
            {
                r.NextAt += SwarmRules.ChainStep;
                int i = r.Left > 0 ? SwarmRules.NextOf(Agents, r.Met, _alive, r.At, SwarmRules.ChainReach + ExtraReach) : -1;
                if (i < 0)
                {
                    LongestChain = Mathf.Max(LongestChain, r.Done);
                    if (r.Done >= 8)
                    {
                        CombatDirector.HitStop(0.12f);
                        if (Game.Cam != null) Game.Cam.LeanIn(-0.8f, 0.45f);
                    }
                    return false;
                }
                r.Met[i] = true;
                Vector3 to = Middle(i);
                SwarmFx.Chain(r.At, to, r.By);
                Harm(i, _blow * SwarmRules.ChainBlow, r.By, to - r.At, 5f, true);
                r.At = to;
                r.Left--;
                r.Done++;
                Pad.Rumble(0.12f, 0.35f, 0.035f);
            }
            return true;
        }
    }
}
