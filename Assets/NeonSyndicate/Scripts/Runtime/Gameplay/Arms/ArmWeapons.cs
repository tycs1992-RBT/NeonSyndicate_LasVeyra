using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The four weapons that grow out of Malik's bracer: Ember blade, Storm cannon, Void fist and Glass shield. One button:
    /// a tap grows the chosen one and attacks at once, holding it opens the arm wheel. While a weapon is out the button is
    /// its trigger, so holding charges the cannon or keeps the shield up. They cost crystal energy, leave their family's mark
    /// for guns to burst, and fold back a few seconds after the last use or as soon as he fires, aims or dodges.
    /// This system runs after the player's own update: it never edits his state, it only leads him while a move runs.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class ArmWeapons : MonoBehaviour
    {
        private enum Move { None, Slash, Charge, Shot, Punch, Slam, Guard, Throw }

        private const string Pref = "NSLV_arm_weapon";

        /// <summary>The running system, or null.</summary>
        public static ArmWeapons Instance { get; private set; }

        private readonly float[] _ready = new float[ArmRules.Count], _wait = new float[ArmRules.Count];
        private readonly List<CharacterBase> _near = new List<CharacterBase>(32), _hit = new List<CharacterBase>(32);
        private ArmKind _kind;
        private Move _move;
        private float _t, _idle, _pressFor, _yaw, _wantYaw;
        private bool _out, _pressed, _wasOut, _turned, _struck, _queued, _letGo, _free, _again, _aimed;

        /// <summary>The arm weapon the button uses.</summary>
        public ArmKind Selected { get { return _kind; } }

        /// <summary>True while a weapon has grown out of the bracer.</summary>
        public bool IsOut { get { return _out; } }

        /// <summary>True while the Glass shield is up.</summary>
        public bool Shielding { get { return _move == Move.Guard; } }

        /// <summary>True while an attack, a charge or the shield is running.</summary>
        public bool Busy { get { return _move != Move.None; } }

        /// <summary>Clears everything static of the arm weapons: this system, its sounds and its looks.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            ArmSounds.ResetStatics();
            LookArms.ResetStatics();
        }

        /// <summary>Called once while the game starts.</summary>
        public void Init()
        {
            Instance = this;
            _kind = (ArmKind)Mathf.Clamp(PlayerPrefs.GetInt(Pref, 0), 0, ArmRules.Count - 1);
            ArmSounds.Init(transform);
            AddLessons();
            HudOverlays.Register("arm weapons", DrawHud);
        }

        private void OnDestroy()
        {
            if (_wheel) CloseWheel(false);
            if (_disc != null) Destroy(_disc);
            if (Instance != this) return;
            Instance = null;
            HudOverlays.Unregister("arm weapons");
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            float dt = Time.deltaTime;
            TickLearning();
            if (Game.IsPlaying && p != null)
            {
                StandInFront(p);
                TickWave(p, dt);
                TickThrown(p, dt);
                TickDisc(p, dt);
            }
            if (!CanUse(p))
            {
                if (_wheel) CloseWheel(false);
                if (_out || _move != Move.None) PutAway(p);
                _pressed = false;
                if (!Game.IsPlaying) return;
                _turned = false;
                if (p != null && p.InCover && Act.ArmDown && Game.Hud != null) Game.Hud.Notify("Step out of cover to use the arm.", 1.8f);
                return;
            }
            if (Time.frameCount % 30 == 0 && Has(ArmKind.Ember)) LookArms.Of(p);
            if (_wheel)
            {
                TickWheel(p);
                Pose(p);
                return;
            }
            if (_out && WantsHands(p)) PutAway(p);
            _aimed = GInput.Aim;
            ReadButton(p);
            TickMove(p, dt);
            Turn(p, dt);
            Pose(p);
        }

        /// <summary>
        /// He dodges, staggers or strikes, or the player reaches for the gun: the arm folds at once. Aim or fire held down from
        /// before the tap do not count until the move and the time for the next tap of it are over.
        /// </summary>
        private bool WantsHands(PlayerController p)
        {
            if (p.Combat != null && p.Combat.State != PlayerCombat.Phase.Free) return true;
            bool aim = GInput.Aim;
            if (GInput.FireDown || (aim && !_aimed)) return true;
            bool more = (_combo > 0 && Time.time < _comboUntil) || Time.time < _slamUntil;
            return (aim || GInput.Fire) && _move == Move.None && !_pressed && !more && _idle > 0.15f;
        }

        /// <summary>On his own two feet, in play, with nothing else holding his hands.</summary>
        private static bool CanUse(PlayerController p)
        {
            if (!Game.IsPlaying || p == null || p.Rig == null || p.Anim == null || p.Controller == null || !p.Controller.enabled) return false;
            if (p.IsDead || p.IsRagdolled || p.InVehicle || p.Entering || p.Climbing || !p.ControlsEnabled || GInput.Broken) return false;
            if (p.TravelState != TravelMode.None || p.Gliding || p.FreeRunState != FreeRunState.None || p.InCover) return false;
            if (Game.Cam != null && Game.Cam.InCinematic) return false;
            return (Game.Menus == null || !Game.Menus.IsOpen) && (Game.Phone == null || !Game.Phone.IsOpen) && (Game.Hud == null || !Game.Hud.WheelOpen);
        }

        // ================================================================== the button

        private void ReadButton(PlayerController p)
        {
            bool held = Act.ArmHeldRaw;
            if (Act.ArmDown && !_pressed)
            {
                _again = false;
                if (!Has(_kind)) { Refuse(p); return; }
                _pressed = true;
                _pressFor = 0f;
                _wasOut = _out;
                if (_out) Press(p);
                else
                {
                    LookArms look = LookArms.Of(p);
                    if (look != null) look.Grow(_kind);
                }
            }
            if (!_pressed) return;
            _pressFor += Time.unscaledDeltaTime;
            if (held)
            {
                bool trigger = _wasOut && (_kind == ArmKind.Storm || _kind == ArmKind.Glass);
                if (trigger && _again && _move == Move.None && Time.time >= _ready[(int)_kind])
                {
                    // Pressed a moment too early and still held: it starts as soon as it is ready.
                    _again = false;
                    Press(p);
                }
                if (!trigger && _move == Move.None && _pressFor >= (_wasOut ? ArmRules.WheelHoldOut : ArmRules.WheelHold)) OpenWheel(p);
                return;
            }
            _pressed = false;
            if (!_wasOut) Press(p);
            Release();
            if (!_out && _move == Move.None)
            {
                LookArms look = LookArms.Of(p);
                if (look != null) look.Fold();
            }
        }

        /// <summary>The button acts: every weapon has its own answer.</summary>
        private void Press(PlayerController p)
        {
            if (p.Combat != null && p.Combat.State != PlayerCombat.Phase.Free) return;
            switch (_kind)
            {
                case ArmKind.Ember: PressEmber(p); break;
                case ArmKind.Storm: PressStorm(p); break;
                case ArmKind.Void: PressVoid(p); break;
                default: PressGlass(p); break;
            }
        }

        private void Release()
        {
            if (_move == Move.Charge || _move == Move.Guard) _letGo = true;
        }

        private void Refuse(PlayerController p)
        {
            ArmSounds.Play(ArmSounds.Clip.Denied, p.ChestPosition, 0.4f);
            if (Game.Hud != null) Game.Hud.Notify("The bracer is still asleep. Finish the first night.", 2.5f);
        }

        /// <summary>True when the weapon is not cooling down; otherwise a short dull tone.</summary>
        private bool Ready(PlayerController p, ArmKind k)
        {
            if (_free || Time.time >= _ready[(int)k]) return true;
            _again = true;
            ArmSounds.Play(ArmSounds.Clip.Denied, p.ChestPosition, 0.35f);
            return false;
        }

        private bool Pay(float cost)
        {
            return _free || cost <= 0f || Game.Abilities == null || Game.Abilities.SpendHeroEnergyH8S(cost * SkillMods.PowerCost);
        }

        private void Cool(ArmKind k, float seconds)
        {
            _wait[(int)k] = seconds;
            _ready[(int)k] = Time.time + seconds;
        }

        // ================================================================== growing, folding, moving

        /// <summary>The weapon grows and what he holds goes out of the way.</summary>
        private LookArms BringOut(PlayerController p)
        {
            LookArms look = LookArms.Of(p);
            if (!_out) ArmSounds.Play(ArmSounds.Clip.Grow, look != null ? look.Wrist(_kind) : p.ChestPosition, 0.6f, 1f + 0.05f * (int)_kind);
            _out = true;
            _idle = 0f;
            if (look != null) look.Grow(_kind);
            return look;
        }

        /// <summary>Folds the weapon at once and gives him back his gun.</summary>
        private void PutAway(PlayerController p)
        {
            StopMove(p);
            if (_out) ArmSounds.Play(ArmSounds.Clip.Fold, p != null ? p.ChestPosition : transform.position, 0.4f);
            _out = false;
            _combo = 0;
            LookArms look = LookArms.Of(p);
            if (look != null) look.Fold();
            if (p != null && p.Weapons != null && !p.InVehicle && !p.IsDead && !p.IsRagdolled && !p.HandsBusy) p.Weapons.SetHidden(false);
        }

        private void Begin(Move m, PlayerController p, float yaw)
        {
            BringOut(p);
            _move = m;
            _t = 0f;
            _struck = false;
            _queued = false;
            _letGo = false;
            _wantYaw = yaw;
            _hit.Clear();
            MoveBook.Used(Lesson(_kind));
        }

        private void StopMove(PlayerController p)
        {
            if (_move == Move.Charge) ArmSounds.Charging(false, Vector3.zero);
            if (_move == Move.Guard) Cool(ArmKind.Glass, ArmRules.Cooldown(ArmKind.Glass, 0f));
            _move = Move.None;
            _idle = 0f;
            LookArms look = LookArms.Of(p);
            if (look != null)
            {
                look.Cutting = false;
                look.Charge = 0f;
                look.PaneUp = false;
            }
            if (p != null && p.Anim != null && (p.Combat == null || p.Combat.State != PlayerCombat.Phase.Attacking)) p.Anim.AttackT = -1f;
        }

        private void TickMove(PlayerController p, float dt)
        {
            if (!_out) return;
            if (p.Weapons != null) p.Weapons.SetHidden(true);
            if (_move == Move.None)
            {
                _idle += dt;
                if (_idle > ArmRules.StayOut && !_pressed) PutAway(p);
                return;
            }
            _t += dt;
            LookArms look = LookArms.Of(p);
            switch (_move)
            {
                case Move.Slash: TickSlash(p, look, dt); break;
                case Move.Charge: TickCharge(p, look, dt); break;
                case Move.Shot:
                    Brake(p, 0.6f, dt);
                    if (_t > 0.30f) StopMove(p);
                    break;
                case Move.Punch: TickPunch(p, dt); break;
                case Move.Slam: TickSlam(p, dt); break;
                case Move.Guard: TickGuard(p, look, dt); break;
                case Move.Throw: TickThrow(p, look, dt); break;
            }
        }

        /// <summary>
        /// Turns him towards his target while a move runs. Afterwards he keeps looking there until he walks, aims or fights on,
        /// then he turns back to where he is going.
        /// </summary>
        private void Turn(PlayerController p, float dt)
        {
            if (_move != Move.None)
            {
                if (!_turned)
                {
                    _yaw = p.transform.eulerAngles.y;
                    _turned = true;
                }
                _yaw = Mathf.MoveTowardsAngle(_yaw, _wantYaw, 1400f * dt);
            }
            else if (_turned)
            {
                bool rests = Flat(p.FlatVelocity).sqrMagnitude < 0.2f && !p.Aiming && (p.Combat == null || p.Combat.State == PlayerCombat.Phase.Free);
                if (!rests) _yaw = Mathf.MoveTowardsAngle(_yaw, p.Yaw, 620f * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(_yaw, p.Yaw)) < 1f) _turned = false;
            }
            if (_turned) p.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        /// <summary>Holds his arms the way the weapon needs. The pose solver reads this later in the frame.</summary>
        private void Pose(PlayerController p)
        {
            if (!_out) return;
            HumanoidAnimator a = p.Anim;
            a.Hold = HoldType.None;
            a.Aiming = false;
            a.HoldBlade = false;
            a.TwoHanded = false;
            a.PairedBlades = false;
            a.EnergyGuard = false;
            a.Guard = _move == Move.Guard ? Mathf.Clamp01(_t / 0.10f) : 0f;
            if (_move != Move.Charge && _move != Move.Shot) return;
            Vector3 aim = p.AimPoint - p.ChestPosition;
            a.Hold = HoldType.Pistol;
            a.Aiming = true;
            a.AimDirection = aim.sqrMagnitude > 0.5f ? aim.normalized : p.transform.forward;
        }

        private void Swing(PlayerController p, MeleeAnim anim, bool mirror, float t, float windup, float active)
        {
            p.Anim.AttackAnim = anim;
            p.Anim.AttackMirror = mirror;
            p.Anim.AttackWindup = windup;
            p.Anim.AttackActive = active;
            p.Anim.AttackT = Mathf.Clamp01(t);
        }

        /// <summary>Takes this part of his running speed away for the moment.</summary>
        private static void Brake(PlayerController p, float part, float dt)
        {
            Vector3 v = Vector3.ClampMagnitude(Flat(p.Controller.velocity), 12f);
            Step(p, -v * (part * dt));
            p.Anim.Velocity *= 1f - part;
        }

        /// <summary>Moves him without lifting him off the ground.</summary>
        private static void Step(PlayerController p, Vector3 step)
        {
            if (step.sqrMagnitude < 0.0000001f) return;
            if (p.IsGroundedPublic) step.y -= 0.04f;
            p.Controller.Move(step);
        }

        // ================================================================== targets and hits

        private static bool Fair(CharacterBase c) { return c != null && !c.IsDead && !c.NeverHarmed && !c.IsPlayer && c.Health != null; }

        /// <summary>
        /// Enemies around a point, never children, protected people, allies or the pet (the pet is not a target at all). The
        /// running Underheart boss counts through its lock stand-in. The list is reused.
        /// </summary>
        private List<CharacterBase> Foes(PlayerController p, Vector3 at, float radius)
        {
            _near.Clear();
            List<CharacterBase> found = LootCombat.FoesAround(at, radius, p.gameObject);
            for (int i = 0; i < found.Count; i++)
            {
                Creature beast = found[i] as Creature;
                if (Fair(found[i]) && (beast == null || beast.IsHostileToPlayer)) _near.Add(found[i]);
            }
            UBossLockProxy04E boss = UBossLockProxy04E.Active;
            if (boss != null && (boss.ChestPosition - at).sqrMagnitude <= (radius + 2.5f) * (radius + 2.5f)) _near.Add(boss);
            return _near;
        }

        private static float Girth(CharacterBase c)
        {
            Creature beast = c as Creature;
            return beast != null ? beast.Radius : c is UBossLockProxy04E ? 2f : 0.4f;
        }

        private static bool Seen(Vector3 from, CharacterBase c)
        {
            return c is UBossLockProxy04E || !Physics.Linecast(from, c.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The enemy a close attack turns to: the locked one, else the nearest one roughly in front of the camera.</summary>
        private CharacterBase Best(PlayerController p, float reach, float halfAngle)
        {
            CharacterBase locked = p.Combat != null ? p.Combat.LockTarget : null;
            if (Fair(locked) && Flat(locked.transform.position - p.transform.position).magnitude < reach + Girth(locked) + 2f) return locked;
            Vector3 ahead = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = Foes(p, p.ChestPosition, reach);
            for (int i = 0; i < foes.Count; i++)
            {
                Vector3 to = Flat(foes[i].ChestPosition - p.ChestPosition);
                float angle = Vector3.Angle(ahead, to), far = Mathf.Max(0f, to.magnitude - Girth(foes[i]));
                if ((angle > halfAngle && far > 1.6f) || !Seen(p.ChestPosition, foes[i])) continue;
                float score = far + angle * 0.035f;
                if (score < least) { least = score; best = foes[i]; }
            }
            return best;
        }

        /// <summary>Where he should look: at the target, else the way he walks, else where the camera looks.</summary>
        private static float YawTo(PlayerController p, CharacterBase target)
        {
            Vector3 d = target != null ? Flat(target.transform.position - p.transform.position) : Vector3.zero;
            if (d.sqrMagnitude < 0.01f) d = Flat(p.FlatVelocity);
            if (d.sqrMagnitude < 1f && target == null) d = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>One hit of an arm weapon: damage with the bonuses of the powers, then the family's mark.</summary>
        private void Hit(PlayerController p, CharacterBase c, ArmKind kind, float damage, Vector3 direction, DamageType type, float poise)
        {
            if (!Fair(c)) return;
            bool boss = ResonanceSystem.IsBossLike(c);
            // A boss takes the damage and nothing else: as a power hit it does not wear down its stance.
            if (boss && type == DamageType.Melee) type = DamageType.Power;
            DamageInfo info = DamageInfo.Make(damage * Abilities.PowerScale, c.ChestPosition - direction.normalized * (Girth(c) * 0.6f), direction, p.gameObject, type);
            info.Force = boss ? 0f : 5f;
            info.Poise = boss ? 0f : poise;
            c.Health.TakeDamage(info);
            CombatDirector.MarkCombat();
            ResonanceSystem.Prime(c, ArmRules.Mark(kind));
            // The pet answers marks Malik has left himself: the arm weapons count like his powers.
            ResonanceSystem.NotePlayerMark(c, ArmRules.Mark(kind));
            if (Game.Hud != null) Game.Hud.HitMarker(c.IsDead);
        }

        private static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        private static void Jolt(float shake, float low, float high, float seconds)
        {
            if (Game.Cam != null) Game.Cam.Shake(Calm ? shake * 0.4f : shake);
            Pad.Rumble(low, high, seconds);
        }

        private static void Alarm(PlayerController p) { Threats.Report(p.transform.position, 25f, p.gameObject, ThreatKind.Power); }
    }
}
