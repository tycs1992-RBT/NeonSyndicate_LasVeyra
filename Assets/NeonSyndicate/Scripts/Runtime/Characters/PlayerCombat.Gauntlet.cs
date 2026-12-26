using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Fighting with the two crystal gauntlets. With no gun and no blade in hand the main gauntlet's form gives him his moves
    /// (GauntletMoves), a press swaps main and off hand in the middle of a chain, and every landed hit goes to the marks.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        private const float GlassGuardCost = 0.6f;

        /// <summary>One of the two gauntlets has a Glass form: its pane guards.</summary>
        public bool GlassGuard { get { return GauntletsOn && (GauntletRules.Family(Gauntlets.Main) == WarFamily.Glass || GauntletRules.Family(Gauntlets.Off) == WarFamily.Glass); } }

        private static readonly MeleeMove SwapStrike = new MeleeMove
        {
            Name = "Clap", Kind = MoveKind.Light, Anim = MeleeAnim.SpinSlash, Windup = 0.09f, Active = 0.13f, Recovery = 0.20f, Damage = 1f, Poise = 1.2f,
            Stamina = 4f, Range = 2.4f, Arc = 320f, Lunge = 0.6f, Force = 4f, HyperArmor = true, CancelAt = 0.05f
        };

        /// <summary>What the burst of a swap is worth.</summary>
        public const float SwapDamage = 14f;

        private MeleeClass _moveClass;
        private bool _chargeHeard;

        /// <summary>How heavy the running blow is: the pause, the camera, the pad and the body it meets all ask this.</summary>
        internal HitWeight BlowWeight
        {
            get
            {
                if (_move == null) return HitWeight.Light;
                return FeelRules.Weight(_move.Kind, _ender, GauntletMoves.HitOf(_moveClass, _move, Charged) == GauntletHit.Launcher, false, Charged, false);
            }
        }
        private ArmKind _moveForm;
        private bool _gaunt, _burst;
        private float _swapUntil, _swapAsked = -9f, _airLocked;

        /// <summary>True while his hands are free for the gauntlets: no gun and no other weapon in them.</summary>
        public bool GauntletsOn { get { return P.Weapons != null && P.Weapons.Current != null && P.Weapons.Current.Id == WeaponId.Fists; } }

        /// <summary>Set while a far move or an off hand special leads him: he cannot guard in that moment.</summary>
        public bool HandsTaken { get; set; }

        /// <summary>True while a gauntlet move runs, and the form that makes it.</summary>
        public bool GauntletMove { get { return State == Phase.Attacking && _gaunt; } }
        public ArmKind MoveForm { get { return _moveForm; } }

        /// <summary>0 to 1 while a heavy hit is being charged.</summary>
        public float Charged { get { return _move != null && _move.ChargeMax > 0f ? Mathf.Clamp01(_charge / _move.ChargeMax) : 0f; } }

        /// <summary>True while the next hit of the fresh main hand sets a mark off.</summary>
        public bool FreshHand { get { return Time.time < _swapUntil; } }

        /// <summary>The move class of a weapon in his hands; bare hands fight like the main gauntlet.</summary>
        private MeleeClass StyleOf(WeaponId id) { return id == WeaponId.Fists ? GauntletMoves.ClassOf(Gauntlets.Main) : MeleeMoves.ClassOf(id); }

        private static MeleeMove[] LightsOf(MeleeClass c)
        {
            return GauntletMoves.Is(c) ? GauntletMoves.Lights(c, Gauntlets.Level(GauntletMoves.FormOf(c))) : MeleeMoves.Lights(c);
        }

        /// <summary>What a move of the main gauntlet is worth: its form, how well he knows it and the core of the Resonator.</summary>
        public static float GauntletWorth(ArmKind form)
        {
            return GauntletMoves.BaseDamage(form) * (1f + 0.05f * (Gauntlets.Level(form) - 1)) * CoreBonus * LootGauntlets.Worth(form) * BondSystem.NearWorth(form);
        }

        /// <summary>The Resonator's core is the core of the gauntlets: four percent for each level above the first.</summary>
        public static float CoreBonus
        {
            get
            {
                CrystalWarSystem war = CrystalWarSystem.Instance;
                return (war != null && war.Book != null ? 1f + 0.04f * Mathf.Max(0, war.Book.CoreLevel - 1) : 1f) * BondSystem.FormWorth;
            }
        }

        private void NoteMove(MeleeMove move, WeaponDef d)
        {
            _gaunt = d.Id == WeaponId.Fists && move != MeleeMoves.GunBash;
            _moveForm = Gauntlets.Main;
            _moveClass = _gaunt ? GauntletMoves.ClassOf(_moveForm) : MeleeMoves.ClassOf(d.Id);
            _burst = move == SwapStrike;
            if (_burst) _slam = false;
            if (_gaunt) _moveBaseDamage = _burst ? SwapDamage : GauntletWorth(_moveForm) * (_slam ? HandMoveRules.SlamPower : 1f);
            if (_gaunt && move.Kind == MoveKind.Air && LootGauntlets.Has(_moveForm, LootGauntletRules.Skyhook)) _moveBaseDamage *= SkyhookPower;
            NoteLink(move);
            // The attack he caught goes into his next heavy hit: stronger, and it costs nothing.
            if (!_gaunt || _burst || move.Kind != MoveKind.Heavy || !SpendCaught()) return;
            _moveBaseDamage *= CaughtPower;
            Stamina = Mathf.Min(MaxStamina, Stamina + move.Stamina);
        }

        /// <summary>Skyhook: what a hit in the air is worth more, and how high each one lifts him again.</summary>
        private const float SkyhookPower = 1.2f, SkyhookLift = 0.5f;
        /// <summary>Juggernaut: metres the dash hit wants to go on, whoever stands in its way.</summary>
        private const float ThroughWay = 4.5f;

        /// <summary>How much farther his running gauntlet hit reaches (Wide Arc, the long arms of a grown pet). CombatDirector.Strike asks for it.</summary>
        internal float ReachNow { get { return (GauntletMove && !_burst && _move != null ? LootGauntlets.Reach(_moveForm, _move.Kind) : 1f) * OneRules.Reach(P.MorphDepth); } }

        /// <summary>True for a dash hit that does not stop at the first body (Juggernaut).</summary>
        private bool GoesThrough(MeleeMove m)
        {
            return _gaunt && !_burst && GauntletMoves.HitOf(_moveClass, m, Charged) == GauntletHit.Dash && LootGauntlets.Has(_moveForm, LootGauntletRules.Juggernaut);
        }

        /// <summary>He is off the ground and not flying: an attack there is an air attack.</summary>
        private bool InTheAir { get { return !P.IsGroundedPublic && P.TravelState == TravelMode.None && !P.Gliding && Time.time > _airLocked; } }

        // ------------------------------------------------------------------ the swap

        private void TickSwap(bool canControl)
        {
            if (!canControl || !GauntletsOn || P.InVehicle || Finishing) return;
            if (Act.SwapHands) _swapAsked = Time.time;
            if (Time.time - _swapAsked > CombatResponse04G.DodgeBuffer || HandsTaken) return;
            // Quick Hands: he may swap all through the wind-up and almost as soon as the hit is out.
            bool quick = LootGauntlets.Active(LootGauntletRules.QuickHands);
            float before = quick ? 1f : 0.5f, after = quick ? 0.25f : 0.6f;
            bool now = State == Phase.Free || (State == Phase.Attacking && _move != null && !_burst && (_t >= _move.Windup + _move.Active * after || _t < _move.Windup * before))
                || (State == Phase.Attacking && _burst && _t > _move.Windup + _move.Active * (quick ? 0.5f : 1f));
            if (!now) return;
            _swapAsked = -9f;
            // The clap always works; the pairs change places once the second one is awake.
            bool second = Gauntlets.Swap();
            if (!second) TellSleep();
            float keep = Mathf.Max(_comboUntil, Time.time) + 0.4f;
            if (State == Phase.Attacking) EndAttack04G();
            if (Stamina < SwapStrike.Stamina) Stamina = SwapStrike.Stamina;
            if (second) _swapUntil = Time.time + LootGauntlets.SwapWindow;
            _ender = false;
            StartMove(SwapStrike, P.Weapons.Current, 0f);
            _comboUntil = keep;
            if (ArmWeapons.Instance != null) ArmWeapons.Instance.Swapped(P);
            if (second) MoveBook.Used("battle.swap");
        }

        /// <summary>
        /// The off hand wants to act: ends his swing when its hit is out (or has not begun yet). False while the swing has to run.
        /// The chain goes on afterwards.
        /// </summary>
        public bool MakeRoom()
        {
            if (State != Phase.Attacking || _move == null || Finishing) return State == Phase.Free;
            if (_t < _move.Windup + _move.Active * 0.6f && _t >= _move.Windup * 0.5f) return false;
            float keep = Mathf.Max(_comboUntil, Time.time) + 0.7f;
            EndAttack04G();
            _comboUntil = keep;
            return true;
        }

        // ------------------------------------------------------------------ moves with a life of their own

        /// <summary>Holds an air plunge until he meets the ground, and lets a light air hit hang for a moment. Returns the time step to use.</summary>
        private float AirStep(MeleeMove m, float dt)
        {
            if (_linkDash || _linkPound) return LinkStep(m, dt);
            if (m.Kind != MoveKind.Air || !_gaunt) return dt;
            if (m.Area)
            {
                if (_t >= m.Windup * 0.9f && _t < m.Windup && !P.IsGroundedPublic && Time.time - _airFrom < 1.1f)
                {
                    if (!SlamRises) P.FallAt(_slam ? SlamFall : -24f);
                    return 0f;
                }
            }
            else if (_t < m.Windup + m.Active) P.HangAt(0.6f);
            return dt;
        }

        private float _airFrom;

        /// <summary>The active part of a gauntlet move begins: its sound, its light, and what mastery adds.</summary>
        private void OnGauntletSwing(MeleeMove m)
        {
            if (!_gaunt || ArmWeapons.Instance == null) return;
            NoteBlow();
            ArmWeapons.Instance.Strikes(P, _moveForm, m, GauntletMoves.HitOf(_moveClass, m, Charged), _burst, _ender);
            BattleHooks.RaiseSwung(_moveForm, _burst ? GauntletHit.Swap : GauntletMoves.HitOf(_moveClass, m, Charged), P.ChestPosition + P.transform.forward * (m.Range * 0.5f), m.Range * 0.5f + 0.5f);
        }

        /// <summary>Everybody this swing touched for the first time goes to the marks.</summary>
        private void ReportHits(MeleeMove m, int from)
        {
            if (!_gaunt) return;
            GauntletHit hit = _burst ? GauntletHit.Swap : GauntletMoves.HitOf(_moveClass, m, Charged);
            float worth = _moveBaseDamage * m.Damage;
            for (int i = from; i < _hits.Count; i++)
            {
                // Whoever knew this blow took nothing of it.
                if (CrewBattle.KnewIt(_hits[i])) continue;
                if (ResonanceSystem.IsBossLike(_hits[i])) CrewBattle.Told(_hits[i]);
                bool fresh = Time.time < _swapUntil;
                if (GauntletMarks.Landed(_hits[i], _moveForm, hit, fresh, fresh ? BattleSource.Swap : BattleSource.MainHand, worth)) _swapUntil = 0f;
            }
            if (_hits.Count <= from) return;
            if (Game.Abilities != null) Game.Abilities.AddEnergy(MarkRules.Energy(hit));
            // Skyhook: every hit in the air lifts him again.
            if (hit == GauntletHit.Air && !m.Area && LootGauntlets.Has(_moveForm, LootGauntletRules.Skyhook)) P.HangAt(TravelMath.LaunchSpeed(SkyhookLift, TravelMath.FallGravity));
            HandsLanded(m, hit, from);
            if (!_burst && ArmWeapons.Instance != null) ArmWeapons.Instance.Landed(P, _moveForm, hit, _hits, from);
        }
    }
}
