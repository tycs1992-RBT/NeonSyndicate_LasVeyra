using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the test player can see of the talk of hands: the beats of a clash, an enemy blow he can meet with his fist, a bolt
    /// in his palm, the move the enemies know, and an open link. One place, so that the tester never looks behind the scenes.
    /// </summary>
    internal static class FightSenses
    {
        public static bool InClash { get { return CrewBattle.InClash; } }
        /// <summary>Seconds until the ring touches the knot (minus when it is past), 99 when there is none.</summary>
        public static float BeatIn { get { return CrewBattle.BeatIn; } }
        /// <summary>How many bolts he holds.</summary>
        public static int Caught { get { return ArmWeapons.CaughtBolts; } }
        /// <summary>The hand move the enemies near him know now, or minus 1.</summary>
        public static int Known { get { return CrewBattle.ReadMove; } }
        /// <summary>The hand move an open link waits for, or minus 1.</summary>
        public static int LinkTo { get { int link = ArmWeapons.OpenLink; return link >= 0 ? (int)LinkRules.Second(link) : -1; } }

        /// <summary>Seconds until the best moment to meet an enemy's blow with his own, 99 when there is none.</summary>
        public static float FistClashIn(out NpcController who) { return CrewBattle.FistClashIn(out who); }

        /// <summary>What the game has counted so far, in the order of FightTally.</summary>
        public static int[] Tally()
        {
            int links = 0, pet = 0;
            for (int i = 0; i < LinkRules.Count; i++)
            {
                links += ArmWeapons.LinkCount(i);
                pet += ArmWeapons.PetLinkCount(i);
            }
            return new[]
            {
                CrewBattle.ClashWon, CrewBattle.ClashLost, ArmWeapons.CaughtCount, ArmWeapons.ThrownHits, links, pet,
                CrewBattle.BlockedCount, CrewBattle.DodgedCount, CrewBattle.BrokenCount, CrewBattle.Landed, CrewBattle.BrokenOff
            };
        }
    }

    /// <summary>
    /// The test player's hands: he plays the ten hand moves as whole moves, links them, times the beats of a clash, meets a blow
    /// with his fist and catches bolts with an open palm. He breaks a move off when somebody strikes at him.
    /// </summary>
    public sealed partial class FightWalk
    {
        /// <summary>He opens his palms this long before a bolt arrives, and holds a caught bolt this long before he throws it (real seconds).</summary>
        private const float PalmsEarly = 0.55f, HoldsBolt = 0.4f;
        /// <summary>From the press to the hit of the first punch (seconds).</summary>
        private const float PunchLead = 0.14f;
        /// <summary>On the mouse a punch starts when the button is let go, and a charged blow when it has been down for this long.</summary>
        private const float MouseHold = 0.18f;

        private HandPress[] _script;
        private float _scriptAt, _scriptEnd, _beatOff, _palmsTo, _boltSince, _fistAt;
        private int _last = -1, _again;
        private bool _beatPressed, _palmsFor;
        private float _flick, _flickTo;
        private NpcController _thrower;

        private void ReadyMoves(float now)
        {
            _script = null;
            _scriptAt = _scriptEnd = now;
            _beatOff = 0f;
            _beatPressed = false;
            _palmsTo = _boltSince = _fistAt = _flickTo = -9f;
            _thrower = null;
            _palmsFor = false;
            _last = -1;
            _again = 0;
        }

        /// <summary>One frame of a clash: one press for each beat, as near to the moment as his skill allows.</summary>
        private void Beats(ref Hands h, float now)
        {
            float beat = FightSenses.BeatIn;
            if (beat > 0.32f)
            {
                _beatPressed = false;
                _beatOff = FightWalkRules.BeatOff(_skill, Roll());
            }
            else if (!_beatPressed && beat <= _beatOff)
            {
                _beatPressed = true;
                _lightTo = now + Tap;
                _pace.PressNow(now, 0f);
            }
            h.Light = now < _lightTo;
        }

        /// <summary>
        /// A bolt flies at him or lies in his hand: he opens his palms, and throws it back a moment later. True while his hands
        /// belong to it. left: seconds until the next bolt lands, 99 when none comes.
        /// </summary>
        private bool Palms(ref Hands h, float left, bool wants, float now)
        {
            if (FightSenses.Caught > 0)
            {
                if (_boltSince < 0f) _boltSince = now;
                h.FarAim = true;
                h.Light = now - _boltSince > HoldsBolt;
                if (h.Light && now - _boltSince > HoldsBolt + Tap) _boltSince = now - HoldsBolt * 0.5f;
                return true;
            }
            _boltSince = -9f;
            if (left < 90f && wants && !_palmsFor && left < PalmsEarly)
            {
                _palmsFor = true;
                _palmsTo = now + PalmsEarly + 0.35f;
                // Whoever throws from the side gets a flick of the right stick: the lock and his palms turn to them.
                float side = _thrower == null ? 0f : Mathf.DeltaAngle(Game.Cam.Yaw, YawTo(_thrower.transform.position));
                _flick = Mathf.Abs(side) > 32f ? Mathf.Sign(side) : 0f;
                _flickTo = now + 0.12f;
                _pace.PressNow(now, Roll());
            }
            else if (left > 90f) _palmsFor = false;
            if (now >= _palmsTo) return false;
            h.FarAim = true;
            if (now < _flickTo) h.Look = new Vector2(_flick, 0f);
            return true;
        }

        private static float YawTo(Vector3 at)
        {
            Vector3 to = at - Game.Player.transform.position;
            return Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        /// <summary>He sees the glint on an enemy's fist and strikes at it: the press comes so early that the two blows meet.</summary>
        private bool MeetsBlow(ref Hands h, float dist, float off, bool wants, float now)
        {
            NpcController who;
            float at = FightSenses.FistClashIn(out who);
            if (who != null && wants && at < 90f && at <= PunchLead + (OnKeys ? Tap : 0f) + off && at > -0.1f && dist < 3.4f && now > _fistAt + 0.6f)
            {
                _fistAt = now;
                _pace.PressNow(now, Roll());
            }
            if (now >= _fistAt + Tap) return false;
            h.Light = true;
            return true;
        }

        /// <summary>The buttons of the move he plays, until it is over.</summary>
        private void RunScript(ref Hands h, Vector2 way, float now)
        {
            float at = now - _scriptAt;
            foreach (HandPress p in _script)
            {
                if (at < p.From || at >= p.To) continue;
                switch (p.Which)
                {
                    case HandKey.Light: h.Light = true; break;
                    case HandKey.Heavy: h.Heavy = true; break;
                    case HandKey.Palms: h.FarAim = true; break;
                    case HandKey.Clap: h.Swap = true; break;
                    case HandKey.Grab: h.Context = true; break;
                    case HandKey.Jump: h.Jump = true; break;
                    case HandKey.Dodge: h.Dodge = true; h.Stick = way; break;
                    default: h.Stick = way; break;
                }
            }
            // An open link is taken as soon as he sees it.
            int link = FightSenses.LinkTo;
            if (link >= 0 && link != _last && at > 0.25f && Roll() < 0.12f) Begin((HandMove)link, now);
            else if (now >= _scriptEnd) _script = null;
        }

        private void Begin(HandMove move, float now)
        {
            _script = (OnKeys ? HandPresses.OnKeys : HandPresses.OnPad)[(int)move];
            _scriptAt = move == HandMove.GiantHand ? now - 0.3f : now;
            _scriptEnd = _scriptAt + HandPresses.Length(_script) + HandPresses.Rests[(int)move] * 0.45f;
            _again = (int)move == _last ? _again + 1 : 1;
            _last = (int)move;
            _nextAct = _scriptEnd;
            if (_now != null) _now.Moves[(int)move]++;
            for (int i = 0; i < _script.Length; i++) _pace.Press(now, Roll());
        }

        /// <summary>The next hand move by what he sees. False when he has to walk nearer.</summary>
        private bool NextMove(PlayerController p, float dist, float now)
        {
            int close = 0;
            Vector3 me = p.transform.position;
            for (int i = 0; i < _foes.Count; i++) if (!_foes[i].Fallen && _foes[i].Who != null && MathUtil.FlatDistance(_foes[i].Who.transform.position, me) < 4f) close++;
            int link = FightSenses.LinkTo;
            int next = link >= 0 && link != _last ? link : FightPlan.Next(new FightSight
            {
                Distance = dist, Close = close, Energy = Game.Abilities != null ? Game.Abilities.Energy : 0f, Known = FightSenses.Known, Last = _last, Again = _again
            }, Roll());
            if (next < 0) return false;
            Begin((HandMove)next, now);
            return true;
        }
    }
}
