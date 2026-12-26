using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// His bare hands in close combat. Most blows are fists and palms and play the row of the hands; the last hit of the light
    /// chain, the big end of a chain and the counter after a parry belong to his style: its weapon flashes out of the fist for that
    /// one blow. Which is which stands in HandMoveRules. The slam that ends an uppercut and the clap that changes his pairs of
    /// gauntlets start here too. Damage, reach and times stay those of the style (GauntletMoves).
    /// </summary>
    public sealed partial class PlayerCombat
    {
        /// <summary>Seconds the slam rises before it comes down, and how fast it falls.</summary>
        private const float SlamRise = 0.22f, SlamFall = -30f;

        private bool _styleBlow, _slam;
        private FormSlot _handRow;
        private MeleeMove _plain;
        private float _slamUntil = -9f, _sleepTold = -99f;

        /// <summary>True while the weapon of his style flashes for the running blow.</summary>
        public bool StyleBlow { get { return GauntletMove && _styleBlow; } }

        /// <summary>The row of the hands that the running blow plays.</summary>
        internal FormSlot HandRow { get { return _handRow; } }

        /// <summary>An uppercut landed: the next heavy press is the slam that ends it.</summary>
        public bool SlamReady { get { return GauntletsOn && Time.time < _slamUntil; } }

        /// <summary>
        /// The running blow gets its body and its light: the row of the hands, or the row of his style with its weapon out of the
        /// fist. Called at the start of every close move.
        /// </summary>
        private void DressBlow(HumanoidAnimator a, MeleeMove move)
        {
            a.Form1 = 0;
            a.FormSlot = 0;
            a.FormCharge = 0f;
            a.FormTime = 0f;
            _styleBlow = false;
            _handRow = FormSlot.Rest;
            MeleeMove plain = _plain ?? move;
            _plain = null;
            if (!_gaunt) return;
            MeleeMove[] chain = LightsOf(_moveClass);
            int at = System.Array.IndexOf(chain, plain);
            FormSlot slot = _burst ? FormSlot.Clap : _slam ? FormSlot.Slam : FormPoseBook.SlotOf(_moveClass, plain);
            HandTone tone = ArmWeapons.Tone(_moveForm);
            _styleBlow = !_burst && !_slam && HandMoveRules.StyleBlow(slot, at, chain.Length);
            if (_styleBlow)
            {
                a.Form1 = (int)_moveForm + 1;
                a.FormSlot = (int)slot;
                HandLight.Style(P, _moveForm, false, move.Windup + move.Active + 0.06f, tone);
                return;
            }
            _handRow = _burst || _slam ? slot : HandMoveRules.HandSlot(slot, at, System.Array.IndexOf(GauntletMoves.Enders(_moveClass), plain));
            a.Form1 = FormPoseBook.Hands + 1;
            a.FormSlot = (int)_handRow;
            a.FormTime = move.Total;
            if (_handRow == FormSlot.Dash || _handRow == FormSlot.Roll) HandFx.Dash(P, MathUtil.DirFromYaw(Facing), move.Windup + move.Active + LinkFlight, tone);
        }

        /// <summary>Set while a move of his open hands leads him: a press of an attack button then waits for its end instead of being lost.</summary>
        internal bool KeepsPresses { get; set; }

        /// <summary>
        /// An attack button pressed while a palm, a volley or the end of a beam still runs. A tap is kept as long as every early
        /// press (FightFeelRules.Memory), a held button as long as it is held, so a charge can begin under it. While he holds his
        /// palms up the buttons belong to them. True while a press of the left mouse button is still open.
        /// </summary>
        private bool KeepPress(bool melee)
        {
            if (!HandsTaken || !KeepsPresses || !melee || Act.FarAimHeld) return false;
            if (Act.PadHeavy || (_askKind == MoveKind.Heavy && Act.PadHeavyHeld && FightFeelRules.Remembered(Time.time, _askAt))) RememberAttack(MoveKind.Heavy);
            else if (Act.PadLight) RememberAttack(MoveKind.Light);
            if (GInput.GameMouseDown(0))
            {
                _lmbDownAt = Time.unscaledTime;
                _lmbConverted = false;
                return true;
            }
            if (_lmbDownAt < 0f || _lmbConverted) return false;
            if (GInput.GameMouse(0)) return true;
            RememberAttack(MoveKind.Light);
            return false;
        }

        /// <summary>While a blow is being charged: the fist gathers its light, or the weapon of the style stays in it.</summary>
        private void GatherLight(MeleeMove m)
        {
            if (!_gaunt || !_charging || _charge < 0.02f) return;
            HandTone tone = ArmWeapons.Tone(_moveForm);
            if (_styleBlow) HandLight.Style(P, _moveForm, false, m.Active + 0.25f, tone);
            else HandFx.Gather(ArmWeapons.HandPoint(P, false), tone, Charged);
        }

        /// <summary>A heavy press right after an uppercut that landed: he jumps after them and drives them into the ground.</summary>
        private bool StartsSlam(MoveKind kind, MeleeClass c)
        {
            _slam = false;
            if (StartsLinkPound(kind, c)) return true;
            if (kind != MoveKind.Heavy || !SlamReady || !GauntletMoves.Is(c) || P.InVehicle || Stamina < GauntletMoves.InAir(c, true).Stamina) return false;
            _slamUntil = -9f;
            _slam = true;
            P.HopUp(P.IsGroundedPublic ? HandMoveRules.SlamHop : HandMoveRules.SlamHop * 0.6f);
            ArmWeapons.Did(HandMove.UpperSlam, Gauntlets.Main);
            if (Links != null) Links.SlamTakes(SlamRise);
            return true;
        }

        /// <summary>The slam first rises after them, then it falls. True while it still rises.</summary>
        private bool SlamRises { get { return _slam && Time.time - _airFrom < SlamRise; } }

        /// <summary>Everybody a close blow touched for the first time: what the family of the hands adds, and the door to the slam.</summary>
        private void HandsLanded(MeleeMove m, GauntletHit hit, int from)
        {
            // A blow that landed flares the gloves (a light on the hand, not a flash of the screen).
            if (_hits.Count > from) HandLight.GlowHit();
            if (hit == GauntletHit.Launcher)
            {
                _slamUntil = Time.time + HandMoveRules.SlamWindow;
                MoveBook.Teach("hands.slam");
                if (Links != null) Links.Uppercut(P, _hits, from);
            }
            LinkDashLanded(from);
            if (_styleBlow || ArmWeapons.Instance == null) return;
            float worth = GauntletMoves.BaseDamage(_moveForm) * m.Damage * (_slam ? HandMoveRules.SlamPower : 1f);
            for (int i = from; i < _hits.Count; i++) ArmWeapons.Instance.HandLanded(P, _hits[i], _moveForm, HandMoveRules.MoveOf(_handRow), worth, i == from);
        }

        /// <summary>His second pair sleeps until the story wakes it: the clap works, only nothing changes places.</summary>
        private void TellSleep()
        {
            if (Time.unscaledTime - _sleepTold < 90f) return;
            _sleepTold = Time.unscaledTime;
            if (Game.Hud != null) Game.Hud.Notify("Your second pair still sleeps, your story wakes it. The clap works all the same.", 3f);
        }

        // ------------------------------------------------------------------ for captures

        /// <summary>Plays the last hit of the light chain, or the big end of a chain: the blows in which the weapon of his style flashes.</summary>
        internal bool DebugStyle(bool end)
        {
            if (!GauntletsOn || State != Phase.Free || P.InVehicle) return false;
            MeleeClass c = StyleOf(P.Weapons.Current.Id);
            MeleeMove[] lights = LightsOf(c);
            MeleeMove move = lights[lights.Length - 1];
            if (end)
            {
                MeleeMove[] ends = GauntletMoves.Enders(c);
                for (int i = 0; i < ends.Length; i++) if (FormPoseBook.SlotOf(c, ends[i]) == FormSlot.Finish) move = ends[i];
            }
            Stamina = MaxStamina;
            _slam = false;
            _ender = false;
            _plain = move;
            return StartMove(move, P.Weapons.Current, 0f);
        }

        /// <summary>Plays one of the ten moves as if its buttons were pressed (captures and checks). False when he cannot now.</summary>
        internal bool DebugHand(HandMove m)
        {
            if (!GauntletsOn || State != Phase.Free || P.InVehicle) return false;
            WeaponDef d = P.Weapons.Current;
            MeleeClass c = StyleOf(d.Id);
            Stamina = MaxStamina;
            _slam = false;
            _ender = false;
            MeleeMove move;
            switch (m)
            {
                case HandMove.Charged: move = MeleeMoves.Heavy(c); break;
                case HandMove.UpperSlam: move = GauntletMoves.Enders(c)[1]; break;
                case HandMove.Dash: move = MeleeMoves.Running(c); break;
                case HandMove.Pound:
                    move = GauntletMoves.InAir(c, true);
                    P.HopUp(9f);
                    _airFrom = Time.time;
                    _airLocked = Time.time + 1f;
                    break;
                case HandMove.Clap: _swapAsked = Time.time; return true;
                case HandMove.GiantHand:
                    CharacterBase t = SoftFoe(MeleeComboRules.FinishReach + 1f);
                    return t != null && BeginGiant(t);
                default: move = LightsOf(c)[0]; break;
            }
            _plain = move;
            if (!StartMove(move, d, 0f)) return false;
            if (m == HandMove.Charged) _charge = move.ChargeMax;
            return true;
        }
    }
}
