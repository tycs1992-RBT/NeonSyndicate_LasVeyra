using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Whom the hand moves hit and what each family adds to a hit: Ember burns, Storm jumps to the next enemy, Void pulls with the
    /// open hand and pushes with the fist, Glass pins and throws splinters at those behind. A hit lands when the picture arrives,
    /// so every one of them waits in a list until its moment. Nothing is made while a fight runs.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private const int LaterCap = 220;

        /// <summary>A hit of a hand move that lands in a moment.</summary>
        private struct HandHit
        {
            /// <summary>When it lands, how many blows it is worth, how far it reaches around him (0 = him alone), the pause it makes and metres it pushes along its way.</summary>
            public float At, Blows, Radius, Pause, Push, Weak;
            public CharacterBase Who;
            /// <summary>The way it goes and, when it is thrown (Throw above 0), how fast it throws him.</summary>
            public Vector3 Way, Throw;
            public HandMove Move;
            public GauntletHit How;
            public ArmKind Kind;
            /// <summary>Touch: the family adds its own. Quiet: it does not count for the marks.</summary>
            public bool Touch, Quiet;
            /// <summary>For enemies that learn: the move it counts as and the number of its blow, once Named is set.</summary>
            public int Read, Serial;
            public bool Named;
        }

        private readonly List<HandHit> _later = new List<HandHit>(LaterCap);
        private readonly List<CharacterBase> _ray = new List<CharacterBase>(80), _around = new List<CharacterBase>(80);
        private bool _unmarked;
        private int _sparks, _sparkFrame = -1, _openSerial;

        private void Later(HandHit h)
        {
            if (_later.Count >= LaterCap) return;
            Name(ref h);
            _later.Add(h);
        }

        /// <summary>What a hit counts as for enemies that learn: his open hands count their own moves, everything else is the blow that runs now (PlayerCombat.BlowOf).</summary>
        private void Name(ref HandHit h)
        {
            if (h.Named) return;
            h.Named = true;
            h.Read = ReadRules.Counted(h.Move);
            h.Serial = _openSerial;
            if (h.Move == HandMove.Palm || h.Move == HandMove.Volley || h.Move == HandMove.Beam || h.Read < 0) return;
            int move, serial;
            if (Game.Player == null || Game.Player.Combat == null || !Game.Player.Combat.BlowOf(out move, out serial)) return;
            h.Read = move;
            h.Serial = serial;
        }

        private void TickLater(PlayerController p)
        {
            if (_later.Count == 0) return;
            float pause = 0f;
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                HandHit h = _later[i];
                if (Time.time < h.At) continue;
                _later.RemoveAt(i);
                if (h.Who == null) continue;
                if (h.Radius > 0f)
                {
                    // Around him: he may be dead by now, the burst comes all the same.
                    Vector3 at = h.Who.ChestPosition;
                    _ring.Clear();
                    _ring.AddRange(Foes(p, at, h.Radius));
                    for (int k = 0; k < _ring.Count; k++) Blow(p, _ring[k], ref h, Flat(_ring[k].ChestPosition - at) + Vector3.up * 0.2f);
                    BattleFx.Impact(at, Vector3.up, GauntletRules.Family(h.Kind), 0.6f);
                    continue;
                }
                if (Fair(h.Who)) pause = Mathf.Max(pause, h.Pause);
                Blow(p, h.Who, ref h, h.Way);
            }
            if (pause > 0f) CombatDirector.HitStop(Calm ? pause * 0.4f : pause);
        }

        private void Blow(PlayerController p, CharacterBase c, ref HandHit h, Vector3 way)
        {
            if (!Fair(c)) return;
            float damage = GauntletMoves.BaseDamage(h.Kind) * h.Blows, was = _weak;
            bool quiet = _unmarked;
            _weak = h.Weak;
            _unmarked = h.Quiet;
            Name(ref h);
            // While he holds the button on, his palm blast may be the beginning of the beam.
            CrewBattle.Say(h.Read, h.Serial, h.Move == HandMove.Palm && h.Serial == _openSerial && HoldsPalm && BeamPays);
            Hit(p, c, h.Kind, damage, way.sqrMagnitude > 0.0001f ? way : Vector3.down, DamageType.Power, 14f + 26f * h.Blows, h.How);
            CrewBattle.Hush();
            _unmarked = quiet;
            _weak = was;
            // Blocked or dodged: nothing of it goes on.
            if (CrewBattle.KnewIt(c)) return;
            if (h.Touch) Touch(p, c, h.Kind, h.Move, damage * h.Weak, way, true);
            if (h.Throw.sqrMagnitude > 0.01f) Fling(p, c, h.Throw);
            else if (h.Push > 0f && !c.IsDead && LightOne(c) && !Creature.InSwarm(c)) Drag(c, Flat(way).normalized * h.Push);
        }

        /// <summary>Throws an ordinary enemy off his feet; the big and the ranked ones stand.</summary>
        private void Fling(PlayerController p, CharacterBase c, Vector3 velocity)
        {
            if (!Fair(c) || Creature.InSwarm(c) || !LightOne(c) || CombatDirector.Ranked(c) || Countered(p, c)) return;
            if (c is NpcController) c.Knockdown(velocity, c.ChestPosition, 1f);
            else Drag(c, Vector3.ClampMagnitude(Flat(velocity) * 0.35f, 3f));
        }

        // ================================================================== what a family adds

        /// <summary>
        /// The family's own part of a hand hit. First is true for the one the hit was meant for: jumps and splinters start only
        /// there, so a crowd does not multiply them.
        /// </summary>
        private void Touch(PlayerController p, CharacterBase c, ArmKind kind, HandMove m, float damage, Vector3 way, bool first)
        {
            if (c == null) return;
            bool small = Creature.InSwarm(c), dead = c.IsDead;
            float size = m == HandMove.Fists || m == HandMove.Volley ? 0f : m == HandMove.Palm || m == HandMove.Dash ? 0.4f : 1f;
            switch (GauntletRules.Family(kind))
            {
                case WarFamily.Ember:
                    if (!dead && c.Health != null) c.Health.Burning = Mathf.Max(c.Health.Burning, HandMoveRules.BurnSeconds(size));
                    break;
                case WarFamily.Storm:
                    if (first && MaySpark()) JumpOn(p, c, kind, damage * HandMoveRules.JumpShare, HandMoveRules.Jumps(m));
                    break;
                case WarFamily.Void:
                {
                    float pull = HandMoveRules.Pull(m);
                    if (pull == 0f || dead || small || !LightOne(c)) break;
                    Vector3 to = Flat(p.transform.position - c.transform.position);
                    float room = to.magnitude - 1.25f - Girth(c);
                    if (pull < 0f) Drag(c, -to.normalized * -pull);
                    else if (room > 0.1f) Drag(c, to.normalized * Mathf.Min(pull, room));
                    break;
                }
                default:
                {
                    float pin = HandMoveRules.Pin(m);
                    if (pin > 0f && !dead && !small) Tie(c, pin);
                    if (first && MaySpark()) Splinters(p, c, kind, damage * HandMoveRules.SplinterShare, way);
                    break;
                }
            }
        }

        /// <summary>At most four hits a frame send sparks or splinters on: enough for the eye, cheap in a crowd.</summary>
        private bool MaySpark()
        {
            if (_sparkFrame != Time.frameCount)
            {
                _sparkFrame = Time.frameCount;
                _sparks = 0;
            }
            return _sparks++ < 4;
        }

        /// <summary>A hit that comes from another hit: plain damage, no mark, nothing of its own.</summary>
        private void Extra(PlayerController p, CharacterBase c, ArmKind kind, float damage, Vector3 way)
        {
            if (!Fair(c)) return;
            bool quiet = _unmarked;
            float was = _weak;
            _unmarked = true;
            _weak = 1f;
            Hit(p, c, kind, damage, way, DamageType.Power, 10f, GauntletHit.Far);
            _weak = was;
            _unmarked = quiet;
        }

        /// <summary>Lightning runs on from one enemy to the next.</summary>
        private void JumpOn(PlayerController p, CharacterBase from, ArmKind kind, float damage, int jumps)
        {
            Vector3 at = from.ChestPosition;
            _around.Clear();
            _around.Add(from);
            for (int j = 0; j < jumps; j++)
            {
                CharacterBase next = null;
                float least = float.MaxValue;
                List<CharacterBase> foes = Foes(p, at, HandMoveRules.JumpReach);
                for (int i = 0; i < foes.Count; i++)
                {
                    float far = (foes[i].ChestPosition - at).sqrMagnitude;
                    if (far >= least || _around.Contains(foes[i]) || !Seen(at, foes[i])) continue;
                    least = far;
                    next = foes[i];
                }
                if (next == null) return;
                Vector3 to = next.ChestPosition;
                LookArmFx.Strike(at, to, 0.08f, 0.2f + 0.05f * j);
                _around.Add(next);
                Extra(p, next, kind, damage, to - at);
                at = to;
            }
        }

        /// <summary>Splinters fly on behind the one that was hit.</summary>
        private void Splinters(PlayerController p, CharacterBase from, ArmKind kind, float damage, Vector3 way)
        {
            Vector3 at = from.ChestPosition, flat = Flat(way);
            if (flat.sqrMagnitude < 0.0001f) return;
            _around.Clear();
            _around.AddRange(Foes(p, at + flat.normalized * (HandMoveRules.SplinterReach * 0.5f), HandMoveRules.SplinterReach * 0.75f));
            int hits = 0;
            for (int i = 0; i < _around.Count && hits < 4; i++)
            {
                CharacterBase c = _around[i];
                Vector3 to = Flat(c.ChestPosition - at);
                if (c == from || to.magnitude - Girth(c) > HandMoveRules.SplinterReach || Vector3.Angle(flat, to) > HandMoveRules.SplinterHalf) continue;
                Extra(p, c, kind, damage, to);
                hits++;
            }
            if (hits > 0) BattleFx.Shards(WarFamily.Glass, at, flat.normalized, 14f, 0.35f, 0.3f, 0.14f, Calm ? 3 : 7);
        }

        // ================================================================== aiming

        /// <summary>
        /// Whom an open hand goes for: the locked enemy, else the one nearest to the middle of the screen (seen from above, so a
        /// small one at his feet counts too), near ones before far ones.
        /// </summary>
        private CharacterBase HandTarget(PlayerController p, float reach, float half)
        {
            Vector3 chest = p.ChestPosition;
            CharacterBase locked = p.Combat != null ? p.Combat.LockTarget : null;
            if (Fair(locked) && (locked.ChestPosition - chest).magnitude - Girth(locked) < reach && Seen(chest, locked)) return locked;
            Vector3 look = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = Foes(p, chest, reach);
            for (int i = 0; i < foes.Count; i++)
            {
                Vector3 to = Flat(foes[i].ChestPosition - chest);
                float far = to.magnitude, off = Vector3.Angle(look, to) - Mathf.Atan2(Girth(foes[i]), Mathf.Max(0.4f, far)) * Mathf.Rad2Deg;
                if (off > half) continue;
                float score = Mathf.Max(0f, off) + far * 0.9f;
                if (score >= least || !Seen(chest, foes[i])) continue;
                least = score;
                best = foes[i];
            }
            return best;
        }

        /// <summary>Walls, cars and things: no bodies, and never his own pane of Glass.</summary>
        private static int ThingMask { get { return Layers.ShootMask & ~((1 << Layers.Characters) | (1 << Layers.Ragdoll) | (1 << GadgetModels.ShieldLayer)); } }

        /// <summary>Where a line from his hand ends: the first wall, car or thing. With damage it hurts what can break there. Bodies do not stop it.</summary>
        private Vector3 HandEnd(PlayerController p, Vector3 from, Vector3 way, ref float far, float damage, out bool wall)
        {
            RaycastHit hit;
            wall = false;
            // From a little behind the hand, so a wall right in front of him counts as well.
            const float back = 0.35f;
            if (!Physics.Raycast(from - way * back, way, out hit, far + back, ThingMask, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<CharacterBase>() != null) return from + way * far;
            wall = true;
            far = Mathf.Max(0.1f, hit.distance - back);
            if (damage <= 0f) return hit.point;
            damage *= Abilities.PowerScale;
            Vehicle car = hit.collider.attachedRigidbody != null ? hit.collider.attachedRigidbody.GetComponent<Vehicle>() : null;
            if (car != null)
            {
                if (car != p.CurrentVehicle) car.ApplyDamage(damage, p.gameObject);
                return hit.point;
            }
            IDamageable thing = hit.collider.GetComponentInParent<IDamageable>();
            if (thing != null) thing.TakeDamage(DamageInfo.Make(damage, hit.point, way, p.gameObject, DamageType.Power));
            return hit.point;
        }

        // ================================================================== the beam bites

        private void Bite(PlayerController p, CharacterBase c, float blows, Vector3 way)
        {
            // The marks count the beam twice a second, not with every bite.
            bool quiet = _unmarked;
            _unmarked = _bites % 4 != 1;
            CrewBattle.Say(ReadRules.Counted(HandMove.Beam), _openSerial);
            Hit(p, c, _kind, GauntletMoves.BaseDamage(_kind) * blows, way, DamageType.Power, 7f, GauntletHit.Far);
            CrewBattle.Hush();
            _unmarked = quiet;
        }

        /// <summary>Everybody in the beam this frame. Returns true when it burns on somebody; the end of the beam moves there.</summary>
        private bool BiteAlong(PlayerController p, Vector3 from, float far, CharacterBase target, float power, bool bite, float dt)
        {
            WarFamily f = GauntletRules.Family(_kind);
            bool crowd = HordeSystem.InBreach;
            float blows = HandMoveRules.BeamBlows * HandMoveRules.BeamBite * power;
            if (f == WarFamily.Void) return BiteBall(p, from, far, target, power, crowd, bite ? blows : 0f, dt);
            Vector3 to = from + _beamWay * far;
            _ray.Clear();
            _ray.AddRange(Foes(p, from + _beamWay * (far * 0.5f), far * 0.5f + 2.5f));
            CharacterBase first = null;
            float firstAt = float.MaxValue;
            for (int i = _ray.Count - 1; i >= 0; i--)
            {
                CharacterBase c = _ray[i];
                float along = Vector3.Dot(c.ChestPosition - from, _beamWay), girth = Girth(c);
                bool inside = along > -0.4f - girth && along - girth <= far &&
                    Off(from, to, c.ChestPosition) <= HandMoveRules.BeamHalf(f, along / HandMoveRules.BeamReach, power, crowd) + girth && (c is UBossLockProxy04E || Seen(from, c));
                if (inside && along < firstAt)
                {
                    first = c;
                    firstAt = along;
                }
                // Those outside stay in the list for the split of the Glass ray.
                if (!inside) continue;
                if (f != WarFamily.Glass) { if (f != WarFamily.Ember) _ray.RemoveAt(i); }
                if (!bite || (f == WarFamily.Storm && !crowd)) continue;
                Bite(p, c, blows, _beamWay);
                if (f == WarFamily.Ember && c.Health != null && !c.IsDead && !CrewBattle.KnewIt(c)) c.Health.Burning = Mathf.Max(c.Health.Burning, 1.6f);
            }
            if (first == null) return false;
            if (f == WarFamily.Ember) return true;
            // Through a swarm the ray runs on for its whole reach.
            Vector3 split = first.ChestPosition;
            if (!crowd) _beamEnd = split;
            if (!bite) return true;
            if (f == WarFamily.Storm)
            {
                if (!crowd) Bite(p, first, blows, _beamWay);
                JumpOn(p, first, _kind, GauntletMoves.BaseDamage(_kind) * blows * 0.5f, HandMoveRules.Jumps(HandMove.Beam) + (crowd ? 2 : 0));
                return true;
            }
            // Glass: behind the first body the ray splits in three.
            for (int i = 0; i < _ray.Count; i++)
            {
                CharacterBase c = _ray[i];
                if (c == first || !Fair(c)) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 way = Quaternion.Euler(0f, side * HandMoveRules.SplitDegrees, 0f) * _beamWay;
                    if (Vector3.Dot(c.ChestPosition - split, way) < 0f || Off(split, split + way * 8f, c.ChestPosition) > (crowd ? 0.7f : 0.45f) + Girth(c)) continue;
                    Extra(p, c, _kind, GauntletMoves.BaseDamage(_kind) * blows * HandMoveRules.SplitShare, way);
                    break;
                }
            }
            return true;
        }

        /// <summary>The dark ball of the Void beam: it wanders after the target and drags everybody near it in.</summary>
        private bool BiteBall(PlayerController p, Vector3 from, float far, CharacterBase target, float power, bool crowd, float blows, float dt)
        {
            Vector3 goal = Fair(target) ? target.ChestPosition : from + _beamWay * Mathf.Min(far, 9f);
            _ballAt = Vector3.MoveTowards(_ballAt, goal, 13f * dt);
            _beamEnd = _ballAt;
            float drag = HandMoveRules.VoidDrag * (crowd ? HandMoveRules.Crowd : 1f), ball = HandMoveRules.VoidBall(power) * (crowd ? HandMoveRules.Crowd : 1f);
            if (blows > 0f && HordeSwarm.Instance != null) HordeSwarm.Instance.PullIn(PedManager.Ground(_ballAt), drag, 7f, 0.22f);
            bool any = false;
            _ray.Clear();
            _ray.AddRange(Foes(p, _ballAt, drag));
            for (int i = 0; i < _ray.Count; i++)
            {
                CharacterBase c = _ray[i];
                Vector3 to = _ballAt - c.ChestPosition;
                if (to.magnitude - Girth(c) <= ball + 0.35f)
                {
                    any = true;
                    if (blows > 0f) Bite(p, c, blows, to);
                }
                else if (!Creature.InSwarm(c) && LightOne(c) && !c.IsDead)
                {
                    CharacterController body = c.GetComponent<CharacterController>();
                    if (body != null && body.enabled) body.Move(Vector3.ClampMagnitude(Flat(to), HandMoveRules.VoidDragSpeed * dt));
                }
            }
            return any;
        }

        /// <summary>The last word of a beam that ran long enough: Ember flares up, Storm strikes on, the ball of Void bursts, Glass pins.</summary>
        private void BeamWord(PlayerController p, float power)
        {
            WarFamily f = GauntletRules.Family(_kind);
            bool crowd = HordeSystem.InBreach;
            float blows = HandMoveRules.BeamBurst * power * (f == WarFamily.Void ? 1f : 0.6f);
            float radius = (f == WarFamily.Void ? 3f : 2f) * (crowd ? HandMoveRules.Crowd : 1f);
            _ray.Clear();
            _ray.AddRange(Foes(p, _beamEnd, radius));
            HandHit h = new HandHit { Kind = _kind, Blows = blows, Move = HandMove.Beam, How = GauntletHit.Far, Weak = 1f };
            for (int i = 0; i < _ray.Count; i++)
            {
                Vector3 away = Flat(_ray[i].ChestPosition - _beamEnd);
                h.Touch = i == 0 || f == WarFamily.Ember;
                h.Throw = f == WarFamily.Void ? away.normalized * 5f + Vector3.up * 3.5f : Vector3.zero;
                Blow(p, _ray[i], ref h, away + Vector3.up * 0.2f);
                if (f == WarFamily.Glass) Tie(_ray[i], 0.8f);
            }
            if (_ray.Count > 0) CombatDirector.HitStop(Calm ? 0.02f : 0.05f);
            Jolt(0.25f, 0.6f, 0.4f, 0.14f);
        }
    }
}
