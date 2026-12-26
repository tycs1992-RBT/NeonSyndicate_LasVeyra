using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace NeonSyndicate
{
    /// <summary>
    /// The eyes and hands of the test player. He sees only what a player sees (the sign over an enemy, a bolt in the air), a
    /// quarter of a second late, answers as well as his skill allows, and presses three or four buttons a second. All his
    /// times are real seconds: when the game slows down his fingers do not.
    /// </summary>
    public sealed partial class FightWalk
    {
        /// <summary>He plays on a pretend mouse and keyboard instead of a pretend controller.</summary>
        public static bool OnKeys;

        /// <summary>What he does with the controller in this frame.</summary>
        private struct Hands
        {
            public Vector2 Stick, Look;
            public bool Light, Heavy, Guard, Dodge, Swap, Context, Lock, FarAim, Jump;
            /// <summary>The quick power he taps: 0 to 3, or minus 1.</summary>
            public int Power;
        }

        /// <summary>How long a tap is, and how long he holds the guard for an answer.</summary>
        private const float Tap = 0.09f, Hold = 0.2f;
        /// <summary>So long he waits before he presses Y at the same swaying enemy again (seconds).</summary>
        private const float GiantAgain = 0.5f;

        private float _lightTo, _heavyTo, _guardTo, _dodgeTo, _contextTo, _lockTo, _powerTo, _specialTo, _chargeTo;
        private float _palmSign, _nextAct, _lockAt, _specialAt, _powerAt, _petAt, _chargeFrom, _giantAt;
        private int _powerNo, _side = 1;
        private bool _inClash, _inGiant, _threatFlies, _palmNext, _callsPet;
        private Foe _at;

        /// <summary>Before a fight: nothing is pressed, and he does not start with everything at once.</summary>
        private void Ready(float now)
        {
            _lightTo = _heavyTo = _guardTo = _dodgeTo = _contextTo = _lockTo = _powerTo = _specialTo = _chargeTo = -9f;
            _nextAct = now + 0.3f;
            _lockAt = now + 0.3f;
            _specialAt = now + 3f;
            _powerAt = now + 4f;
            _petAt = now + 5f;
            _chargeFrom = now;
            _giantAt = now;
            _inGiant = false;
            ReadyMoves(now);
            _inClash = false;
            _at = null;
        }

        /// <summary>One frame of play.</summary>
        private void Play(PlayerController p, float now)
        {
            PlayerCombat c = p.Combat;
            Hands h = new Hands { Power = -1 };
            Vector3 me = p.transform.position;
            Foe near = Nearest(p, me);
            float dist = near != null ? Vector3.Distance(near.Who.transform.position, me) : 99f;
            if (near != _at)
            {
                // Somebody else is in front of him: he needs a moment to turn to him.
                if (_at != null) _nextAct = Mathf.Max(_nextAct, now + FightPace.Reaction);
                _at = near;
            }
            Vector3 to = near != null ? MathUtil.Flat(near.Who.transform.position - me) : p.transform.forward;
            float turn = Mathf.DeltaAngle(Game.Cam.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Vector2 way = new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));

            if (FightSenses.InClash)
            {
                if (!_inClash)
                {
                    _inClash = true;
                    _script = null;
                    _now.Clashes++;
                }
                Beats(ref h, now);
                Send(h);
                return;
            }
            if (_inClash)
            {
                _inClash = false;
                _nextAct = now + FightPace.Reaction;
            }

            bool giant = c != null && c.GiantOn;
            if (giant && !_inGiant) _now.Giants++;
            _inGiant = giant;

            BattleAnswer best;
            FightChoice choice;
            float off, left = Threat(p, me, now, out best, out choice, out off), lead = FightWalkRules.Lead(best) + off + (OnKeys && best == BattleAnswer.Clash ? MouseHold : 0f);
            bool threat = best != BattleAnswer.None && c != null && !c.Finishing;
            bool wants = threat && choice == FightChoice.Best;
            if (Palms(ref h, threat && _threatFlies && best == BattleAnswer.Catch ? left : 99f, wants && _palmNext, now) || MeetsBlow(ref h, dist, off, !threat || wants, now))
            {
                // Both hands belong to the bolt, or his fist is on its way to meet a blow.
                _script = null;
                Send(h);
                return;
            }
            if (threat && choice == FightChoice.Guard)
            {
                // He only gets his guard up in time, without the right moment.
                if (left < 0.36f && now >= _guardTo) Answer(ref _guardTo, now, left + 0.12f);
            }
            else if (threat && best == BattleAnswer.Clash)
            {
                if (left < lead && dist < 7f)
                {
                    MeleeMove m = c.CurrentMove;
                    bool charging = m != null && m.ChargeMax > 0f;
                    if (now > _chargeTo) _pace.PressNow(now, Roll());
                    if (charging) _chargeFrom = now;
                    // Something else he was doing may swallow the press: he tries again until the heavy hit is held back.
                    h.Heavy = charging || Mathf.Repeat(now - _chargeFrom, 0.36f) < 0.3f;
                    _chargeTo = now + 0.1f;
                }
            }
            else if (threat && best == BattleAnswer.Slip)
            {
                if (left < lead && now > _dodgeTo + 0.35f)
                {
                    Answer(ref _dodgeTo, now, Tap);
                    _side = -_side;
                }
            }
            else if (threat && left < lead && now > _guardTo + 0.03f) Answer(ref _guardTo, now, Hold);
            if (!h.Heavy && now < _chargeTo) h.Heavy = true;

            bool busy = threat && left < (best == BattleAnswer.Clash ? FightWalkRules.Lead(best) : 0.42f);
            if (busy || now <= _guardTo) _script = null;
            if (_script != null) RunScript(ref h, way, now);
            else if (!busy && !h.Heavy && now > _guardTo && now > _dodgeTo + 0.2f && near != null && c != null && !c.Finishing)
            {
                if (dist > 2f) h.Stick = way * (dist > 3.2f ? 1f : 0.7f);
                if (now >= _nextAct && _pace.May(now)) NextPress(p, near, dist, now);
            }

            // The buttons that are still down from earlier frames.
            if (now < _specialTo)
            {
                h.Guard = true;
                h.Heavy = now > _specialTo - 0.09f;
            }
            else
            {
                if (now < _guardTo) h.Guard = true;
                if (now < _lightTo && !h.Guard) h.Light = true;
                if (now < _heavyTo && !h.Guard) h.Heavy = true;
            }
            if (now < _dodgeTo)
            {
                h.Dodge = true;
                h.Stick = new Vector2(way.y * _side, -way.x * _side);
            }
            if (now < _contextTo) h.Context = true;
            if (now < _lockTo) h.Lock = true;
            if (now < _powerTo) h.Power = _powerNo & 3;
            // Without a locked enemy he looks around with the right stick.
            if (c != null && c.LockTarget == null && near != null && Mathf.Abs(turn) > 12f) h.Look = new Vector2(Mathf.Clamp(turn / 45f, -1f, 1f), 0f);
            Send(h);
        }

        /// <summary>The next thing he does while nobody threatens him: one press, or a whole hand move.</summary>
        private void NextPress(PlayerController p, Foe near, float dist, float now)
        {
            PlayerCombat c = p.Combat;
            if (c.LockTarget == null && dist < 22f && now >= _lockAt)
            {
                _lockAt = now + 0.8f;
                Press(ref _lockTo, now, Tap, 0.05f);
            }
            else if (c.FinishTarget != null && now >= _giantAt)
            {
                // An enemy whose balance broke sways: Y calls the giant hand, which takes him and throws him where the camera looks.
                _giantAt = now + GiantAgain;
                _callsPet = false;
                Press(ref _contextTo, now, Tap, 0.3f);
            }
            else if (dist < 3f && now >= _specialAt)
            {
                _specialAt = now + 11f;
                _now.Specials++;
                Press(ref _specialTo, now, 0.15f, 0.75f);
            }
            else if (dist < 16f && now >= _powerAt)
            {
                _powerAt = now + 9f;
                _powerNo++;
                _now.Powers++;
                Press(ref _powerTo, now, Tap, 0.5f);
            }
            else if (_now.Round.Pet && now >= _petAt)
            {
                _petAt = now + 6f;
                _callsPet = true;
                Press(ref _contextTo, now, Tap, 0.2f);
            }
            else NextMove(p, dist, now);
        }

        private void Press(ref float until, float now, float hold, float pause)
        {
            until = now + hold;
            _nextAct = now + pause;
            _pace.Press(now, Roll());
        }

        /// <summary>An answer does not wait for its turn, but everything else waits for it.</summary>
        private void Answer(ref float until, float now, float hold)
        {
            until = now + hold;
            _lightTo = _heavyTo = _specialTo = -9f;
            _nextAct = Mathf.Max(_nextAct, now + hold + 0.08f);
            _pace.PressNow(now, Roll());
        }

        /// <summary>The enemy he turns to: the one he has locked while that one is about as near as any other, else the nearest.</summary>
        private Foe Nearest(PlayerController p, Vector3 me)
        {
            CharacterBase locked = p.Combat != null ? p.Combat.LockTarget : null;
            Foe best = null, held = null;
            float d = float.MaxValue, dHeld = 0f;
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe f = _foes[i];
                if (f.Fallen || f.Who == null) continue;
                float to = Vector3.Distance(f.Who.transform.position, me);
                if (f.Who == locked)
                {
                    held = f;
                    dHeld = to;
                }
                if (to >= d) continue;
                d = to;
                best = f;
            }
            return held != null && dHeld < d + 2f ? held : best;
        }

        /// <summary>
        /// The attack that reaches him first among those he has seen and does something about: its best answer, what he makes
        /// of it, how shaky he is, and (returned) the real seconds until it lands.
        /// </summary>
        private float Threat(PlayerController p, Vector3 me, float now, out BattleAnswer best, out FightChoice choice, out float off)
        {
            best = BattleAnswer.None;
            choice = FightChoice.Miss;
            off = 0f;
            _threatFlies = false;
            float left = 99f, speed = Mathf.Max(0.05f, Time.timeScale);
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe f = _foes[i];
                // A bolt is answered when it comes, not when it leaves the hand.
                if (f.Fallen || !f.Open || f.Choice == FightChoice.Miss || now - f.SeenAt < FightPace.Reaction || f.Who.SignFlies) continue;
                float t = (f.Left + f.Who.SignTravel(MathUtil.FlatDistance(f.Who.transform.position, me))) / speed;
                if (t >= left) continue;
                left = t;
                best = f.Best;
                choice = f.Choice;
                off = f.Off;
            }
            NpcController owner;
            BattleAnswer bolt;
            float lands;
            if (CrewBattle.Instance == null || !CrewBattle.Instance.NextBolt(p.ChestPosition, out owner, out bolt, out lands) || lands / speed >= left) return left;
            int who = Find(owner);
            if (who >= 0 && _foes[who].Choice == FightChoice.Miss) return left;
            best = bolt;
            choice = who >= 0 ? _foes[who].Choice : FightChoice.Best;
            off = who >= 0 ? _foes[who].Off : 0f;
            _threatFlies = true;
            _thrower = owner;
            // Six bolts of ten he takes with an open palm, the others with his guard.
            if (who < 0 || Mathf.Abs(_foes[who].SeenAt - _palmSign) > 0.001f)
            {
                _palmSign = who >= 0 ? _foes[who].SeenAt : 0f;
                _palmNext = Roll() < 0.6f;
            }
            return lands / speed;
        }

        private void LetGo() { Send(new Hands { Power = -1 }); }

        // ================================================================== the pretend devices

        /// <summary>The mouse turns the camera this fast (degrees a second): looking round, and the flick that changes the lock.</summary>
        private const float MouseTurn = 200f, MouseFlick = 420f;

        private void Send(Hands h)
        {
            if (OnKeys) HoldKeys(h);
            else SendPad(h);
        }

        private void DropPad()
        {
            TestKeys.ResetStatics();
            UnplugPad();
        }

        /// <summary>The same hands on a mouse and a keyboard, where light and heavy, guard and open palms share a button each.</summary>
        private void HoldKeys(Hands h)
        {
            TestKeys.Next();
            // LB with RT, the special of the second pair, has a key of its own here.
            bool special = h.Guard && h.Heavy;
            if (special) TestKeys.Hold(Keys.Cover);
            else
            {
                if (h.Light || h.Heavy) TestKeys.Hold(KeyCode.Mouse0);
                if (h.Guard || h.FarAim) TestKeys.Hold(KeyCode.Mouse1);
            }
            if (h.Dodge) TestKeys.Hold(Keys.Sprint);
            if (h.Jump) TestKeys.Hold(Keys.Jump);
            if (h.Swap) TestKeys.Hold(Keys.Reload);
            if (h.Context) TestKeys.Hold(_callsPet && _script == null ? Keys.Shoulder : Keys.Interact);
            if (h.Lock) TestKeys.Hold(Keys.LockOn);
            if (h.Power >= 0) TestKeys.Hold(KeyCode.Alpha1 + h.Power);
            if (h.Stick.y > 0.38f) TestKeys.Hold(Keys.Forward);
            else if (h.Stick.y < -0.38f) TestKeys.Hold(Keys.Back);
            if (h.Stick.x > 0.38f) TestKeys.Hold(Keys.Right);
            else if (h.Stick.x < -0.38f) TestKeys.Hold(Keys.Left);
            if (h.Look == Vector2.zero) return;
            float turn = (Time.unscaledTime < _flickTo ? MouseFlick : MouseTurn) * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            TestKeys.Move(h.Look * (turn / Mathf.Max(0.05f, Settings.MouseSensitivity)));
        }

        // ================================================================== the pretend controller

#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
        private Gamepad _pad;
        private readonly List<InputDevice> _real = new List<InputDevice>();
        private InputSettings.BackgroundBehavior _wasBehind;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _wasView;
#endif

        /// <summary>Plugs the pretend controller in; it is read even while the window is behind another one.</summary>
        private bool OpenPad()
        {
            if (_pad != null) return true;
            _wasBehind = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _wasView = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _pad = InputSystem.AddDevice<Gamepad>("Fight walk");
            QaPads.Hold(_real);
            return _pad != null;
        }

        private void UnplugPad()
        {
            if (_pad == null) return;
            InputSystem.RemoveDevice(_pad);
            _pad = null;
            QaPads.Free(_real);
            InputSystem.settings.backgroundBehavior = _wasBehind;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _wasView;
#endif
        }

        private void SendPad(Hands h)
        {
            if (_pad == null) return;
            GamepadState s = new GamepadState { leftStick = h.Stick, rightStick = h.Look, leftTrigger = h.FarAim ? 1f : 0f, rightTrigger = h.Heavy ? 1f : 0f };
            if (h.Light) s = s.WithButton(GamepadButton.RightShoulder);
            if (h.Guard) s = s.WithButton(GamepadButton.LeftShoulder);
            if (h.Dodge) s = s.WithButton(GamepadButton.East);
            if (h.Jump) s = s.WithButton(GamepadButton.South);
            if (h.Swap) s = s.WithButton(GamepadButton.West);
            if (h.Context) s = s.WithButton(GamepadButton.North);
            if (h.Lock) s = s.WithButton(GamepadButton.RightStick);
            if (h.Power >= 0) s = s.WithButton(h.Power == 0 ? GamepadButton.DpadLeft : h.Power == 1 ? GamepadButton.DpadUp : h.Power == 2 ? GamepadButton.DpadRight : GamepadButton.DpadDown);
            InputSystem.QueueStateEvent(_pad, s);
        }
#else
        private bool OpenPad() { return false; }

        private void UnplugPad() { }

        private void SendPad(Hands h) { }
#endif
    }
}
