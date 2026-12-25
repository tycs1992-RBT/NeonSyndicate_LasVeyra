using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The moves only one of the eight newer forms has: its far move and its off hand special. This file holds what they
    /// share: the things that fly (arrows, the spear, the crescent, the fans), hits that come a moment later, enemies that are
    /// dragged a step, and the clean end of all of it. The forms themselves are in the FormsEmber, FormsStorm, FormsVoid and
    /// FormsGlass files. Everything is pooled here and nothing is made while a fight runs.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private const int FlyerCap = 8, JobCap = 24, TugCap = 8;
        private const int BodyArrow = 0, BodySpear = 1, BodyFan = 2, BodyKinds = 3;

        /// <summary>One thing in flight.</summary>
        private sealed class Flyer
        {
            public bool On, Pierce;
            public ArmKind Kind;
            /// <summary>0 on its way out, 1 stuck in something, 2 on its way back.</summary>
            public int Phase;
            public Vector3 At, Way, From, Ahead, Right;
            public float Gone, Range, Speed, Half, Damage, Poise, Age, Side, Weak, Until, Next;
            public CharacterBase In;
            public GameObject Body, Bolt;
            /// <summary>The ribbon it draws now, and the kept ones of the four families.</summary>
            public TrailRenderer Trail;
            public readonly TrailRenderer[] Trails = new TrailRenderer[4];
            public readonly GameObject[] Bodies = new GameObject[BodyKinds];
            public readonly List<CharacterBase> Hit = new List<CharacterBase>(12);
        }

        /// <summary>A hit that lands a moment later, perhaps several times.</summary>
        private struct Job
        {
            public float At, Every, Damage, Poise, Radius, Weak;
            public ArmKind Kind;
            public Vector3 Point, Step;
            public CharacterBase Who;
            public int Left;
            /// <summary>It stays with Malik, hits nobody twice, or lands where the thrown enemy is.</summary>
            public bool Follow, Once, OnWho, Special;
        }

        private struct Tug
        {
            public CharacterBase Who;
            public CharacterController Body;
            public Vector3 Left;
        }

        private readonly Flyer[] _fly = new Flyer[FlyerCap];
        private readonly List<Job> _jobs = new List<Job>(JobCap);
        private readonly List<Tug> _tugs = new List<Tug>(TugCap);
        private readonly List<CharacterBase> _lineHit = new List<CharacterBase>(24);
        private readonly GameObject[] _mirrorFans = new GameObject[2];
        private FormFar _far;
        private CharacterBase _ownWho;
        private Vector3 _ownAt;
        private GameObject _rod;
        private int _ownStep;
        private float _ownFrom, _mirrorUntil = -9f, _rodUntil = -9f, _offLashFrom = -9f;
        private Vector3 _offLashTo;
        private bool _ownBring, _ownWall;

        /// <summary>True while the mirror pair of the fans turns bolts back.</summary>
        public bool Mirrors { get { return Time.time < _mirrorUntil; } }

        /// <summary>The bow aims while it is drawn.</summary>
        private bool OwnAims { get { return _move == Move.Own && _kind == ArmKind.GlassBow; } }

        /// <summary>Starts the far move of a newer form. False when it uses its family's.</summary>
        private bool StartOwnFar(PlayerController p)
        {
            if (!FormMoveRules.Has(_kind)) return false;
            // A thrown spear or a pair of fans has to be back in the hand first.
            if (Flying(_kind) && (_kind == ArmKind.StormSpear || _kind == ArmKind.GlassFans)) return true;
            _far = FormMoveRules.Of(_kind);
            _ownStep = 0;
            _ownWho = null;
            _ownWall = false;
            _ownBring = false;
            switch (_kind)
            {
                case ArmKind.EmberClaws: PressClaws(p); break;
                case ArmKind.StormWhip: PressWhip(p); break;
                case ArmKind.VoidScythe: PressScythe(p); break;
                case ArmKind.GlassBow: PressBow(p); break;
                case ArmKind.EmberMaul: PressMaul(p); break;
                case ArmKind.StormSpear: PressSpear(p); break;
                case ArmKind.VoidHook: PressHook(p); break;
                default: PressFans(p); break;
            }
            // The press shows on the arm at once, before the move itself reaches its hit.
            LookArms look = LookArms.Of(p);
            if (look != null) look.Kick(0.7f);
            Alarm(p);
            return true;
        }

        private void TickOwn(PlayerController p, LookArms look, float dt)
        {
            switch (_kind)
            {
                case ArmKind.EmberClaws: TickClaws(p, look, dt); break;
                case ArmKind.StormWhip: TickWhip(p, look, dt); break;
                case ArmKind.VoidScythe: TickScythe(p, look, dt); break;
                case ArmKind.GlassBow: TickBow(p, look, dt); break;
                case ArmKind.EmberMaul: TickMaul(p, look, dt); break;
                case ArmKind.StormSpear: TickSpear(p, look, dt); break;
                case ArmKind.VoidHook: TickHook(p, look, dt); break;
                case ArmKind.GlassFans: TickFans(p, look, dt); break;
                default: StopMove(p); break;
            }
        }

        /// <summary>A far move of a newer form ends, also when it is broken off.</summary>
        private void StopOwn(PlayerController p)
        {
            _ownWho = null;
            _ownStep = 0;
            _lunge = 0f;
        }

        /// <summary>Plays the special of a newer form. False when it uses its family's.</summary>
        private bool OwnSpecial(PlayerController p)
        {
            switch (_kind)
            {
                case ArmKind.EmberClaws: Rend(p); return true;
                case ArmKind.StormWhip: WireRing(p); return true;
                case ArmKind.VoidScythe: Reap(p); return true;
                case ArmKind.GlassBow: GlassRain(p); return true;
                case ArmKind.EmberMaul: FaultLine(p); return true;
                case ArmKind.StormSpear: StormRod(p); return true;
                case ArmKind.VoidHook: ThrowDown(p); return true;
                case ArmKind.GlassFans: MirrorPair(p); return true;
                default: return false;
            }
        }

        // ================================================================== every frame

        /// <summary>Things the newer forms leave in the world. Called before the moves of this frame.</summary>
        private void TickForms(PlayerController p, float dt)
        {
            LookArms look = LookArms.Of(p);
            if (p.IsDead || p.InVehicle)
            {
                EndForms();
                if (look != null) ClearLook(look);
                return;
            }
            TickFlyers(p, dt);
            TickJobs(p);
            TickTugs(dt);
            TickStanding(p);
            if (look == null) return;
            ClearLook(look);
            look.SpearOut = Flying(ArmKind.StormSpear);
            look.FansOut = Flying(ArmKind.GlassFans) || Mirrors;
            // The chain of the off hand after a throw down: out to its catch and back.
            float since = Time.time - _offLashFrom;
            if (since >= 0f && since < 0.5f)
            {
                look.LashLeft = true;
                look.LashTo = _offLashTo;
                look.LashShare = since / 0.5f;
            }
        }

        private static void ClearLook(LookArms look)
        {
            look.LashShare = -1f;
            look.SpearOut = false;
            look.FansOut = false;
        }

        /// <summary>Takes everything of the newer forms out of the world at once (he died or drives).</summary>
        private void EndForms()
        {
            for (int i = 0; i < _fly.Length; i++) if (_fly[i] != null && _fly[i].On) End(_fly[i]);
            _jobs.Clear();
            _tugs.Clear();
            _mirrorUntil = -9f;
            _rodUntil = -9f;
            _offLashFrom = -9f;
            EndNamed();
            if (_rod != null && _rod.activeSelf) _rod.SetActive(false);
            for (int i = 0; i < _mirrorFans.Length; i++) if (_mirrorFans[i] != null && _mirrorFans[i].activeSelf) _mirrorFans[i].SetActive(false);
        }

        // ================================================================== hits

        /// <summary>A hit that is not part of the running move: it carries its own strength and its own kind.</summary>
        private void Late(PlayerController p, CharacterBase c, ArmKind kind, float damage, Vector3 direction, DamageType type, float poise, bool special, float weak)
        {
            float was = _weak;
            _weak = weak;
            Hit(p, c, kind, damage, direction.sqrMagnitude > 0.0001f ? direction : Vector3.down, type, poise, special ? GauntletHit.Special : GauntletHit.Far);
            _weak = was;
        }

        /// <summary>How far a point is from the line between two others.</summary>
        private static float Off(Vector3 a, Vector3 b, Vector3 point)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
            return (point - (a + ab * t)).magnitude;
        }

        /// <summary>Holds an enemy still for a moment. A boss shrugs it off.</summary>
        private static void Tie(CharacterBase c, float seconds)
        {
            if (c == null || c.IsDead || ResonanceSystem.IsBossLike(c)) return;
            NpcController n = c as NpcController;
            Creature beast = c as Creature;
            if (n != null) n.CreatureStagger(seconds);
            else if (beast != null) beast.Stagger(seconds);
        }

        /// <summary>He runs or leaps along his lunge, never over an edge. True while there is way left.</summary>
        private bool Rush(PlayerController p, float speed, float dt)
        {
            if (_lunge <= 0f) return false;
            float step = Mathf.Min(_lunge, speed * dt);
            Vector3 next = p.transform.position + _lungeWay * (step + 0.5f) + Vector3.up;
            if (p.IsGroundedPublic && !Physics.Raycast(next, Vector3.down, 3.2f, Layers.GroundMask, QueryTriggerInteraction.Ignore))
            {
                _lunge = 0f;
                return false;
            }
            _lunge -= step;
            Step(p, _lungeWay * step);
            return _lunge > 0f;
        }

        // ================================================================== later hits

        private void Add(Job j)
        {
            if (_jobs.Count < JobCap) _jobs.Add(j);
        }

        private void TickJobs(PlayerController p)
        {
            for (int i = _jobs.Count - 1; i >= 0; i--)
            {
                Job j = _jobs[i];
                if (Time.time < j.At) continue;
                if (j.Follow) j.Point = p.transform.position;
                if (j.OnWho && j.Who != null) j.Point = j.Who.transform.position;
                Land(p, j);
                if (j.Left <= 0)
                {
                    _jobs.RemoveAt(i);
                    continue;
                }
                j.Left--;
                j.At += j.Every;
                j.Point += j.Step;
                _jobs[i] = j;
            }
        }

        /// <summary>The ribbon of a hero move on the arm that makes it, for this long. Never a ring in the air: rings are enemy signs.</summary>
        private void Arc(PlayerController p, bool left, float seconds, float power)
        {
            LookArms look = _echoing ? null : LookArms.Of(p);
            if (look != null) look.Swing(left, seconds, power);
        }

        /// <summary>One later hit lands: everybody around its point, and the look of its form.</summary>
        private void Land(PlayerController p, Job j)
        {
            Vector3 ground = PedManager.Ground(j.Point + Vector3.up * 0.6f);
            if (Mathf.Abs(ground.y - j.Point.y) > 2.5f) ground = j.Point;
            Vector3 middle = ground + Vector3.up * 0.9f;
            WarFamily f = GauntletRules.Family(j.Kind);
            string family = ArmRules.Family(j.Kind);
            DamageType type = f == WarFamily.Ember ? DamageType.Fire : DamageType.Power;
            List<CharacterBase> foes = Foes(p, middle, j.Radius);
            _fan.Clear();
            _fan.AddRange(foes);
            int hits = 0;
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                if (c == j.Who && j.OnWho) continue;
                if (j.Once && _lineHit.Contains(c)) continue;
                if (j.Once) _lineHit.Add(c);
                Late(p, c, j.Kind, j.Damage, Flat(c.ChestPosition - middle) + Vector3.up * 0.2f, type, j.Poise, j.Special, j.Weak);
                if (j.Kind == ArmKind.StormSpear) LookArmFx.Strike(ground + Vector3.up * 1.9f, c.ChestPosition, 0.08f, 0.2f);
                hits++;
            }
            switch (j.Kind)
            {
                case ArmKind.EmberClaws:
                    // His own moves never draw rings (those are enemy signs): the claws leave their ribbon and cracks that cool.
                    if (j.Follow) Arc(p, false, 0.3f, 1f);
                    BattleFx.Trace(WarFamily.Ember, ground, j.Step.sqrMagnitude > 0.001f ? j.Step : p.transform.forward, j.Radius * 0.6f);
                    ArmSounds.Form(j.Kind, 1, middle, 0.8f);
                    break;
                case ArmKind.EmberMaul:
                    LookArmFx.Rise(ground, j.Step * 0.25f, family, Random.Range(0.9f, 1.3f), 0.7f);
                    if (Game.Fx != null) { Game.Fx.FirePuff(middle, 0.9f); Game.Fx.CrystalDust(GauntletRules.Family(j.Kind), ground, 1f, Calm ? 3 : 7); }
                    ArmSounds.Play(ArmSounds.Clip.Wall, ground, 0.8f, 0.8f, 80f);
                    Jolt(0.3f, 0.7f, 0.3f, 0.1f);
                    break;
                case ArmKind.StormSpear:
                    if (hits == 0 && !Calm) LookArmFx.Strike(ground + Vector3.up * 1.9f, ground + Random.insideUnitSphere * 1.6f, 0.05f, 0.16f);
                    if (hits > 0) ArmSounds.Play(ArmSounds.Clip.Bolt, middle, 0.45f, 1.5f);
                    // Every shock of the planted rod burns its branches into the floor again.
                    if (j.Special) BattleFx.Trace(WarFamily.Storm, ground, Quaternion.Euler(0f, j.Left * 97f, 0f) * Vector3.forward, j.Radius * 0.55f);
                    break;
                case ArmKind.GlassBow:
                    BattleFx.Shards(WarFamily.Glass, ground + Vector3.up * 5f, Vector3.down, 30f, 0.05f, 0.5f, 0.3f, Calm ? 2 : 4);
                    LookArmFx.Rise(ground, Vector3.up * 0.1f, family, Random.Range(0.5f, 0.8f), 0.6f);
                    if (Game.Fx != null) Game.Fx.GlassBurst(ground + Vector3.up * 0.3f, LookPower.Light(family), Calm ? 4 : 10);
                    ArmSounds.Play(ArmSounds.Clip.ShieldHit, ground, 0.7f, Random.Range(1.2f, 1.5f));
                    break;
                default:
                    LookPower.Burst(ground, middle, ArmRules.Mark(j.Kind), 1.1f);
                    if (Game.Fx != null) Game.Fx.CrystalDust(GauntletRules.Family(j.Kind), ground, 1.3f, Calm ? 5 : 12);
                    ArmSounds.Play(ArmSounds.Clip.Wall, ground, 0.95f, 0.75f, 90f);
                    Jolt(0.5f, 0.9f, 0.4f, 0.2f);
                    break;
            }
            if (hits > 0 && j.Kind != ArmKind.StormSpear) CombatDirector.HitStop(0.03f);
        }

        // ================================================================== a step closer

        /// <summary>Drags somebody this far over the next moments (the whip).</summary>
        private void Drag(CharacterBase c, Vector3 way)
        {
            if (c == null || _tugs.Count >= TugCap || way.sqrMagnitude < 0.01f) return;
            CharacterController body = c.GetComponent<CharacterController>();
            if (body == null) return;
            _tugs.Add(new Tug { Who = c, Body = body, Left = way });
        }

        private void TickTugs(float dt)
        {
            for (int i = _tugs.Count - 1; i >= 0; i--)
            {
                Tug t = _tugs[i];
                if (t.Who == null || t.Who.IsDead || t.Body == null || !t.Body.enabled || t.Left.sqrMagnitude < 0.0004f)
                {
                    _tugs.RemoveAt(i);
                    continue;
                }
                Vector3 step = Vector3.ClampMagnitude(t.Left, 9f * dt);
                t.Body.Move(step);
                t.Left -= step;
                _tugs[i] = t;
            }
        }

        // ================================================================== things in flight

        private bool Flying(ArmKind kind)
        {
            for (int i = 0; i < _fly.Length; i++) if (_fly[i] != null && _fly[i].On && _fly[i].Kind == kind) return true;
            return false;
        }

        /// <summary>A free flyer, or null when all eight are in the air (then the throw simply does not happen).</summary>
        private Flyer Take(PlayerController p, ArmKind kind, int body)
        {
            Flyer f = null;
            for (int i = 0; i < _fly.Length && f == null; i++)
            {
                if (_fly[i] == null) _fly[i] = new Flyer();
                if (!_fly[i].On) f = _fly[i];
            }
            if (f == null) return null;
            f.On = true;
            f.Kind = kind;
            f.Phase = 0;
            f.Gone = 0f;
            f.Age = 0f;
            f.Next = 0f;
            f.Side = 1f;
            f.Pierce = true;
            f.In = null;
            f.Weak = _weak;
            f.Hit.Clear();
            f.Body = null;
            f.Bolt = null;
            f.Trail = null;
            if (body < 0) return f;
            int light = (int)GauntletRules.Family(kind) & 3;
            if (f.Trails[light] == null) f.Trails[light] = BattleFx.Flight(transform, (WarFamily)light, body == BodyFan ? 0.20f : 0.16f);
            f.Trail = f.Trails[light];
            f.Trail.emitting = false;
            if (f.Bodies[body] == null)
            {
                string part = body == BodyArrow ? LookArmRules.BowArrow : body == BodySpear ? LookArmRules.SpearLoose : LookArmRules.FanLoose;
                f.Bodies[body] = LookArmShape.Hang(part, transform, false);
                if (f.Bodies[body] != null) f.Bodies[body].transform.localScale = Vector3.one * (BodyScale(p) * (body == BodyArrow ? 1.9f : 1.25f));
            }
            f.Body = f.Bodies[body];
            if (f.Body != null) f.Body.SetActive(true);
            return f;
        }

        private static float BodyScale(PlayerController p) { return (p != null && p.Rig != null ? Mathf.Max(0.3f, p.Rig.Scale) : 1f) / LookArmRules.MadeFor; }

        private void End(Flyer f)
        {
            f.On = false;
            BattleFx.FarLand(f);
            f.In = null;
            if (f.Trail != null && f.Trail.emitting)
            {
                f.Trail.AddPosition(f.At);
                f.Trail.emitting = false;
            }
            f.Trail = null;
            if (f.Body != null) f.Body.SetActive(false);
            if (f.Bolt != null) BattleFx.Return(f.Bolt);
            f.Body = null;
            f.Bolt = null;
        }

        private void TickFlyers(PlayerController p, float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < _fly.Length; i++)
            {
                Flyer f = _fly[i];
                if (f == null || !f.On) continue;
                f.Age += dt;
                switch (f.Kind)
                {
                    case ArmKind.GlassBow: FlyArrow(p, f, dt); break;
                    case ArmKind.StormSpear: FlySpear(p, f, dt); break;
                    case ArmKind.VoidScythe: FlyCrescent(p, f, dt); break;
                    default: FlyFan(p, f, dt); break;
                }
                if (f.On && f.Phase == 0) BattleFx.FarFollow(f, (int)f.Kind, f.At, f.Way);
                if (!f.On || f.Trail == null) continue;
                f.Trail.transform.position = f.At;
                if (f.Trail.emitting) continue;
                f.Trail.Clear();
                f.Trail.emitting = true;
            }
        }

        /// <summary>Everybody a flyer passes on this step and has not touched yet. The list is the shared one.</summary>
        private List<CharacterBase> Passed(PlayerController p, Flyer f, Vector3 from, Vector3 to)
        {
            _fan.Clear();
            List<CharacterBase> foes = Foes(p, (from + to) * 0.5f, f.Half + (to - from).magnitude * 0.5f + 1.5f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (f.Hit.Contains(c) || Off(from, to, c.ChestPosition) > f.Half + Girth(c)) continue;
                int n = 0;
                while (n < _fan.Count && (_fan[n].ChestPosition - from).sqrMagnitude < (c.ChestPosition - from).sqrMagnitude) n++;
                _fan.Insert(n, c);
            }
            return _fan;
        }

        // ================================================================== what stands for a while

        /// <summary>The planted storm spear and the mirror pair: shown while they last.</summary>
        private void TickStanding(PlayerController p)
        {
            if (_rod != null && _rod.activeSelf && Time.time > _rodUntil)
            {
                _rod.SetActive(false);
                if (Game.Fx != null) Game.Fx.CrystalBurst(_rod.transform.position, LookPower.Light("storm"), Calm ? 5 : 12, 2.5f);
            }
            bool on = Mirrors;
            for (int i = 0; i < _mirrorFans.Length; i++)
            {
                if (_mirrorFans[i] == null)
                {
                    if (!on) continue;
                    _mirrorFans[i] = LookArmShape.Hang(LookArmRules.FanLoose, transform, false);
                    if (_mirrorFans[i] == null) continue;
                    _mirrorFans[i].transform.localScale = Vector3.one * BodyScale(p);
                }
                if (_mirrorFans[i].activeSelf != on) _mirrorFans[i].SetActive(on);
                if (!on) continue;
                // Two fans stand upright and circle him, face outwards.
                float a = Time.time * 300f + i * 180f;
                Vector3 outward = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                _mirrorFans[i].transform.SetPositionAndRotation(p.ChestPosition + outward * 1.05f, Quaternion.LookRotation(outward, Vector3.up));
            }
        }

        /// <summary>A crystal attack reached him while the mirror pair stands: it goes back to whoever sent it.</summary>
        internal void TurnBack(PlayerController p, CharacterBase attacker, DamageInfo info)
        {
            Vector3 at = info.Point.sqrMagnitude > 0.01f ? info.Point : p.ChestPosition;
            BattleFx.Impact(at, -info.Direction, WarFamily.Glass, 0.9f);
            ArmSounds.Play(ArmSounds.Clip.Reflect, at, 0.9f, 1.15f, 80f);
            LookArms look = LookArms.Of(p);
            if (look != null) look.Kick(1f, true);
            if (!Fair(attacker)) return;
            LookArmFx.Strike(at, attacker.ChestPosition, 0.07f, 0.2f);
            if (Game.Fx != null) Game.Fx.GlassBurst(attacker.ChestPosition, LookPower.Light("glass"), Calm ? 4 : 10);
            Late(p, attacker, ArmKind.GlassFans, Mathf.Clamp(info.Amount * 1.5f, 14f, 60f), attacker.ChestPosition - at, DamageType.Power, 40f, true, 1f);
        }
    }
}
