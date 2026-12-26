using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal gauntlets at work: the moves of his open hands (ArmWeapons.Hands), the far move of the first style and the
    /// special of the second one, the light and the waves of every close blow (ArmWeapons.HandBlows), the style wheel, and how far
    /// the crystal has grown. The close combat itself runs in PlayerCombat. They cost a little crystal energy; without energy they
    /// still work, weaker.
    /// This system runs after the player's own update: it never edits his state, it only leads him while a move runs.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class ArmWeapons : MonoBehaviour
    {
        private enum Move { None, Wave, Charge, Shot, Punch, Throw, Special, Own, Hand }

        /// <summary>The running system, or null.</summary>
        public static ArmWeapons Instance { get; private set; }

        private readonly float[] _ready = new float[GauntletRules.Forms], _wait = new float[GauntletRules.Forms];
        private readonly float[] _specialReady = new float[GauntletRules.Forms];
        private readonly List<CharacterBase> _near = new List<CharacterBase>(32), _hit = new List<CharacterBase>(32);
        private ArmKind _kind;
        private Move _move;
        private HandSpecial _row;
        private float _t, _yaw, _wantYaw, _askFar = -9f, _askSpecial = -9f, _weak = 1f;
        private bool _turned, _struck, _queued, _letGo, _free, _held, _dressed;
        private int _setOffs;

        /// <summary>True while a far move or a special runs.</summary>
        public bool Busy { get { return _move != Move.None; } }

        /// <summary>True while the off hand special runs.</summary>
        public bool Special { get { return _move == Move.Special; } }

        /// <summary>0 to 1 of the charge of the cannon or the bow.</summary>
        public float Charge { get { return _move == Move.Charge ? _charge : 0f; } }

        /// <summary>The far move of the main hand may start now (the aiming cross is bright).</summary>
        public bool FarReady { get { return _free || Time.time >= _ready[(int)Gauntlets.Main]; } }

        /// <summary>Seconds until the far move and the special of a form are ready again.</summary>
        public float FarLeft(ArmKind k) { return Mathf.Max(0f, _ready[(int)k] - Time.time); }
        public float SpecialLeft(ArmKind k) { return Mathf.Max(0f, _specialReady[(int)k] - Time.time); }

        /// <summary>Clears everything static of the gauntlets: this system, its state, its sounds and its looks, and the battle around it.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            System.Array.Clear(_done, 0, _done.Length);
            ResetCatch();
            ArmSounds.ResetStatics();
            HandFx.ResetStatics();
            LinkSign.ResetStatics();
            LookArms.ResetStatics();
            LookArmNamed.ResetStatics();
            BattleHooks.ResetStatics();
            Gauntlets.ResetStatics();
            GauntletMarks.ResetStatics();
            BattleFx.ResetStatics();
            CrewBattle.ResetStatics();
            LootGauntlets.ResetStatics();
            LootGauntletCard.ResetStatics();
            HordeSwarm.ResetStatics();
            HordeBoss.ResetStatics();
            SwarmDraw.ResetStatics();
            SwarmFx.ResetStatics();
            SwarmKit.ResetStatics();
            ResonanceSystem.ResetBattle();
        }

        /// <summary>Called once while the game starts.</summary>
        public void Init()
        {
            Instance = this;
            ArmSounds.Init(transform);
            AddLessons();
            WirePages();
            Gauntlets.LevelUp += OnLevelUp;
            Gauntlets.Granted += OnGranted;
            HudOverlays.Register("arm weapons", DrawHud);
            HudOverlays.Register("gauntlet marks", Hud.DrawFills);
            HudOverlays.Register("battle answers", Hud.DrawExchange);
            gameObject.AddComponent<CrewBattle>();
            gameObject.AddComponent<CaughtArmRunner>();
            gameObject.AddComponent<CaughtBoltRunner>();
            BattleFx.Warm();
        }

        private void OnDestroy()
        {
            if (_wheel) CloseWheel(false);
            if (_disc != null) Destroy(_disc);
            Gauntlets.LevelUp -= OnLevelUp;
            Gauntlets.Granted -= OnGranted;
            if (Instance != this) return;
            Instance = null;
            HudOverlays.Unregister("arm weapons");
            HudOverlays.Unregister("gauntlet marks");
            HudOverlays.Unregister("battle answers");
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            float dt = Time.deltaTime;
            TickLearning();
            // Every playthrough begins with the gauntlets in hand, not with the gun of the last save.
            if (Game.State == GameState.Loading || Game.State == GameState.Title) _dressed = false;
            // Nothing he caught or threw back stays through a scene, an arrest or his death.
            if (!Game.IsPlaying && Game.State != GameState.Paused) EndCatch();
            // Nothing of a named gauntlet stands around in a scene, on the title or while a game loads.
            if ((_iceShown || _mirageShown) && !Game.IsPlaying && Game.State != GameState.Paused) EndNamed();
            if (Game.IsPlaying && p != null)
            {
                if (!_dressed && p.Weapons != null)
                {
                    _dressed = true;
                    if (!p.InVehicle) p.PutGunAway();
                }
                TickWave(p, dt);
                TickThrown(p, dt);
                TickDisc(p, dt);
                TickForms(p, dt);
                TickLater(p);
                TickFlyers(p);
                TickPane();
                TickCatch(p, dt);
                TickLinks(p, dt);
                LootGauntlets.Tick(p);
                TickNamed(p, dt);
                TickLessons(p, dt);
                if (!_wheel && Act.Bare && !CrewBattle.InClash) ReadQuickPowers(p);
            }
            bool can = CanUse(p);
            if (!can)
            {
                if (_wheel) CloseWheel(false);
                if (_move != Move.None) StopMove(p);
                DropGifts();
                _held = false;
                if (Game.IsPlaying) _turned = false;
                Dress(p);
                return;
            }
            if (_wheel)
            {
                if (_gift > 0f) StopMove(p);
                DropGifts();
                TickWheel(p);
                Dress(p);
                return;
            }
            ReadWheelButton(p);
            if (_move != Move.None && (p.Combat.State != PlayerCombat.Phase.Free || !p.Combat.GauntletsOn)) CutOff(p);
            if (p.Combat.GauntletsOn)
            {
                ReadHands(p);
                // Both hands push in a clash.
                if (!CrewBattle.InClash)
                {
                    ReadFar(p);
                    ReadSpecial(p);
                }
                ReadGifts(p);
            }
            else if (Act.HandSpecial || Act.FarDown)
            {
                // Another close weapon is in his hands: the gauntlets are one press away.
                if (Act.HandSpecial) p.PutGunAway();
            }
            TickMove(p, dt);
            Turn(p, dt);
            Pose(p);
            Dress(p);
        }

        /// <summary>On his own two feet, in play, with nothing else holding his hands.</summary>
        private static bool CanUse(PlayerController p)
        {
            if (!Game.IsPlaying || p == null || p.Rig == null || p.Anim == null || p.Combat == null || p.Weapons == null || p.Controller == null || !p.Controller.enabled) return false;
            if (p.IsDead || p.IsRagdolled || p.InVehicle || p.Entering || p.Climbing || !p.ControlsEnabled || GInput.Broken) return false;
            if (p.TravelState != TravelMode.None || p.Gliding || p.FreeRunState != FreeRunState.None || p.InCover) return false;
            if (Game.Cam != null && Game.Cam.InCinematic) return false;
            return (Game.Menus == null || !Game.Menus.IsOpen) && (Game.Phone == null || !Game.Phone.IsOpen) && (Game.Hud == null || !Game.Hud.WheelOpen);
        }

        // ================================================================== the buttons

        /// <summary>Guard or aim held, then attack: the far move of the main hand. A press a moment too early is remembered.</summary>
        private void ReadFar(PlayerController p)
        {
            if (Act.FarDown) { _askFar = Time.time; _held = true; }
            if (_held && !Act.FarHeld)
            {
                _held = false;
                if (_move == Move.Charge) _letGo = true;
            }
            if (Time.time - _askFar > CombatResponse04G.DodgeBuffer) return;
            bool given = _gift > 0f;
            if (_move == Move.Punch && !given) { _queued = true; _askFar = -9f; return; }
            bool palm = _move == Move.Hand && _hand == HandMove.Palm && _struck;
            if ((_move != Move.None && !given && !palm) || p.Combat.State != PlayerCombat.Phase.Free || p.Combat.CounterTarget != null) return;
            ArmKind k = Gauntlets.Main;
            if (!_free && Time.time < _ready[(int)k]) return;
            // His own press comes before a far move that goes by itself.
            if (given || palm) StopMove(p);
            _askFar = -9f;
            _kind = k;
            StartFar(p);
        }

        /// <summary>The far move starts: every form has its own.</summary>
        private void StartFar(PlayerController p)
        {
            if (StartOwnFar(p)) return;
            switch (GauntletRules.Family(_kind))
            {
                case WarFamily.Ember: PressEmber(p); break;
                case WarFamily.Storm: PressStorm(p); break;
                case WarFamily.Void: PressVoid(p); break;
                default: PressGlass(p); break;
            }
        }

        /// <summary>The special of the off hand; it may cut into a chain as soon as the hit before it is out.</summary>
        private void ReadSpecial(PlayerController p)
        {
            if (Act.HandSpecial || _debugSpecial) _askSpecial = Time.time;
            _debugSpecial = false;
            if (Time.time - _askSpecial > CombatResponse04G.DodgeBuffer || (_move != Move.None && _gift <= 0f)) return;
            if (p.Combat.State != PlayerCombat.Phase.Free && !p.Combat.MakeRoom()) return;
            _askSpecial = -9f;
            ArmKind k = Gauntlets.Off;
            HandSpecial row = SpecialRules.Of(k);
            if (!_free && Time.time < _specialReady[(int)k])
            {
                ArmSounds.Play(ArmSounds.Clip.Denied, p.ChestPosition, 0.35f);
                return;
            }
            if (_gift > 0f) StopMove(p);
            _kind = k;
            _row = row;
            _setOffs = 0;
            _weak = Pay(row.Cost) ? 1f : 0.6f;
            _specialReady[(int)k] = Time.time + row.Wait * SpecialWait(k);
            CharacterBase target = Best(p, Mathf.Max(4.5f, row.Reach), row.Half >= 179f ? 180f : 80f);
            Begin(Move.Special, p, YawTo(p, target));
            _aimed = target;
            ArmSounds.Play(GauntletRules.Family(k) == WarFamily.Void ? ArmSounds.Clip.Lunge : ArmSounds.Clip.Grow, p.ChestPosition, 0.7f, 0.9f + 0.06f * ((int)k % 4) + 0.05f * ((int)k / 4));
            MoveBook.Used("battle.special");
            Alarm(p);
        }

        private CharacterBase _aimed;

        /// <summary>Mastery level 4 makes the special of a form ready a quarter sooner.</summary>
        private static float SpecialWait(ArmKind k) { return Gauntlets.Level(k) >= 4 ? 0.75f : 1f; }

        /// <summary>True when the weapon is not cooling down.</summary>
        private bool Ready(PlayerController p, ArmKind k) { return _free || Time.time >= _ready[(int)k]; }

        private bool Pay(float cost)
        {
            return _free || cost <= 0f || Game.Abilities == null || Game.Abilities.SpendHeroEnergyH8S(cost * SkillMods.PowerCost);
        }

        /// <summary>Pays for a far move. Without the energy it still goes, at a little more than half its strength (all of it with the Keepbreaker Sigil).</summary>
        private void PayFar(float cost)
        {
            if (_gift > 0f) { _weak = _gift; return; }
            _weak = Pay(cost * LootGauntlets.FarCost(_kind)) || RelicMods.FarFree ? 1f : 0.55f;
        }

        private void Cool(ArmKind k, float seconds)
        {
            // A far move that goes by itself takes nothing from his own one.
            if (_gift > 0f) return;
            _wait[(int)k] = seconds;
            _ready[(int)k] = Time.time + seconds;
        }

        // ================================================================== growing and moving

        /// <summary>How far both gauntlets have grown: whole in a fight, awake at rest, only their roots with a gun or in a vehicle.</summary>
        private void Dress(PlayerController p)
        {
            LookArms look = LookArms.Of(p);
            if (look == null) return;
            PlayerCombat c = p.Combat;
            ArmKind main = Gauntlets.Main, off = Gauntlets.Off;
            bool bare = !p.InVehicle && c != null && c.GauntletsOn;
            bool fight = bare && !p.IsDead && (_wheel || _move != Move.None || CombatDirector.InCombat || c.LockTarget != null || c.State == PlayerCombat.Phase.Attacking || c.Guarding);
            look.Wear(main, off, Gauntlets.Level(main), Gauntlets.Level(off));
            DressShells(look, main, off);
            look.Want = fight ? 1f : bare ? LookArms.Rest : LookArms.Roots;
            bool pane = bare && c.Guarding && (main == ArmKind.Glass || off == ArmKind.Glass) && _move == Move.None;
            look.PaneUp = pane || (_wheel && (main == ArmKind.Glass || off == ArmKind.Glass));
            if (_move == Move.None)
            {
                look.Cutting = c != null && c.StyleBlow && c.SwingLive;
                look.CutLeft = false;
            }
        }

        private LookArms BringOut(PlayerController p) { return LookArms.Of(p); }

        private void Begin(Move m, PlayerController p, float yaw)
        {
            _move = m;
            _t = 0f;
            _struck = false;
            _queued = false;
            _letGo = m == Move.Charge && !_held;
            _wantYaw = yaw;
            _hit.Clear();
            // A gift leaves him his guard and his counter; only the pounce of Cinder Kin leads him until it lands.
            p.Combat.HandsTaken = _gift <= 0f || _giftHolds;
            p.Combat.KeepsPresses = m == Move.Hand;
            CombatDirector.MarkCombat();
            if (m == Move.Hand) return;
            // The weapon of the style pours out of his hand for the move: right for the first style, left for the second.
            HandLight.Style(p, _kind, m == Move.Special, 0.45f, Tone(_kind));
            if (m != Move.Special && _gift <= 0f) MoveBook.Used("battle.far");
        }

        private void StopMove(PlayerController p)
        {
            if (_move == Move.Charge) ArmSounds.Charging(false, Vector3.zero);
            if (_move == Move.Own) StopOwn(p);
            if (_move == Move.Hand) StopHand();
            _move = Move.None;
            _gift = 0f;
            _giftHolds = false;
            LookArms look = LookArms.Of(p);
            if (look != null)
            {
                look.Cutting = false;
                look.Charge = 0f;
            }
            if (p == null) return;
            if (p.Combat != null) p.Combat.HandsTaken = false;
            if (p.Anim != null && (p.Combat == null || p.Combat.State != PlayerCombat.Phase.Attacking)) p.Anim.AttackT = -1f;
        }

        private void TickMove(PlayerController p, float dt)
        {
            if (_move == Move.None) return;
            // The answer to a parry does not wait for the short stop of the parry itself.
            if (_gift > 0f && !_giftHolds) dt = Mathf.Max(dt, Mathf.Min(Time.unscaledDeltaTime, 0.04f));
            _t += dt;
            LookArms look = LookArms.Of(p);
            switch (_move)
            {
                case Move.Wave: TickCut(p, look, dt); break;
                case Move.Charge: TickCharge(p, look, dt); break;
                case Move.Shot:
                    Brake(p, 0.6f, dt);
                    if (_t > 0.24f) StopMove(p);
                    break;
                case Move.Punch: TickPunch(p, dt); break;
                case Move.Throw: TickThrow(p, look, dt); break;
                case Move.Special: TickSpecial(p, look, dt); break;
                case Move.Own: TickOwn(p, look, dt); break;
                case Move.Hand: TickHand(p, dt); break;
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
                bool rests = Flat(p.FlatVelocity).sqrMagnitude < 0.2f && !p.Aiming && p.Combat.State == PlayerCombat.Phase.Free && !p.Combat.Guarding;
                if (!rests) _yaw = Mathf.MoveTowardsAngle(_yaw, p.Yaw, 900f * dt);
                if (p.Combat.State != PlayerCombat.Phase.Free || Mathf.Abs(Mathf.DeltaAngle(_yaw, p.Yaw)) < 1f) _turned = false;
            }
            if (_turned) p.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        /// <summary>Holds his arms the way a far move needs. The pose solver reads this later in the frame.</summary>
        private void Pose(PlayerController p)
        {
            if (_move == Move.None) return;
            HumanoidAnimator a = p.Anim;
            a.Hold = HoldType.None;
            a.Aiming = false;
            a.HoldBlade = false;
            a.TwoHanded = false;
            a.PairedBlades = false;
            a.Guard = 0f;
            if (_move != Move.Charge && _move != Move.Shot && !OwnAims) return;
            Vector3 aim = p.AimPoint - p.ChestPosition;
            a.Hold = HoldType.Pistol;
            a.Aiming = true;
            a.AimDirection = aim.sqrMagnitude > 0.5f ? aim.normalized : p.transform.forward;
        }

        private void Swing(PlayerController p, MeleeAnim anim, bool mirror, float t, float windup, float active)
        {
            p.Anim.AttackAnim = anim;
            p.Anim.AttackMirror = mirror;
            // The special is swung by the off hand (mirrored), the far move by the main hand.
            p.Anim.Form1 = (int)_kind + 1;
            p.Anim.FormSlot = (int)(mirror ? FormSlot.Special : FormSlot.Far);
            p.Anim.FormCharge = 0f;
            p.Anim.FormTime = 0f;
            p.Anim.AttackWindup = windup;
            p.Anim.AttackActive = active;
            p.Anim.AttackT = Mathf.Clamp01(t);
            // The voice of his crystal once, as the arm comes round.
            bool live = t >= windup;
            if (live && !_swingHeard) BattleSounds.FamilyPlay(mirror ? FamilySound.Special : FamilySound.Swing, GauntletRules.Family(_kind), p.ChestPosition, mirror ? 0.9f : 0.7f);
            if (live && !_swingHeard) BattleHooks.RaiseSwung(_kind, mirror ? GauntletHit.Special : GauntletHit.Far, WorldObjects.FarEnd(p, _kind, mirror), WorldObjects.FarReach(_kind, mirror));
            _swingHeard = live;
        }

        private bool _swingHeard;

        /// <summary>Takes this part of his running speed away for the moment. What goes by itself hardly holds his feet: he did not ask for it.</summary>
        private void Brake(PlayerController p, float part, float dt)
        {
            if (_gift > 0f && !_giftHolds) part *= 0.4f;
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
            // What goes by itself goes for the one it answers.
            if (_gift > 0f && Fair(_giftWho) && Flat(_giftWho.transform.position - p.transform.position).magnitude < reach + Girth(_giftWho) + 1f) return _giftWho;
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

        /// <summary>One hit of a far move: damage with the bonuses of the powers, then it counts towards the family's mark.</summary>
        private void Hit(PlayerController p, CharacterBase c, ArmKind kind, float damage, Vector3 direction, DamageType type, float poise)
        {
            Hit(p, c, kind, damage, direction, type, poise, _echoing || _move == Move.Special ? GauntletHit.Special : GauntletHit.Far);
        }

        /// <summary>One hit of the gauntlets that is not a close swing. A special sets marks off, up to two of them.</summary>
        private void Hit(PlayerController p, CharacterBase c, ArmKind kind, float damage, Vector3 direction, DamageType type, float poise, GauntletHit how)
        {
            if (!Fair(c)) return;
            bool boss = ResonanceSystem.IsBossLike(c), special = how == GauntletHit.Special;
            // A boss takes the damage and nothing else: as a power hit it does not wear down its stance.
            if (boss && type == DamageType.Melee) type = DamageType.Power;
            float worth = damage * _weak * (1f + 0.05f * (Gauntlets.Level(kind) - 1)) * PlayerCombat.CoreBonus * LootGauntlets.Worth(kind) * BondSystem.NearWorth(kind);
            DamageInfo info = DamageInfo.Make(worth * Abilities.PowerScale, c.ChestPosition - direction.normalized * (Girth(c) * 0.6f), direction, p.gameObject, type);
            info.Force = boss ? 0f : 5f;
            info.Poise = boss ? 0f : poise * _weak;
            info.HasFamily = true;
            info.Family = GauntletRules.Family(kind);
            bool other = !_unmarked && CrewBattle.SayOther();
            c.Health.TakeDamage(info);
            if (boss && !_unmarked) CrewBattle.Told(c);
            if (other) CrewBattle.Hush();
            CombatDirector.MarkCombat();
            if (CrewBattle.KnewIt(c)) return;
            if (!_unmarked && GauntletMarks.Landed(c, kind, how, special && _setOffs < MarkRules.SpecialMost, special ? BattleSource.OffHand : BattleSource.MainHand, worth)) _setOffs++;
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
