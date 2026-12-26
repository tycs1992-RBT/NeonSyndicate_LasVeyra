using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The places of the hands: the test player fights with the ten hand moves, by the buttons a player presses, once on a
    /// pretend gamepad and once on a pretend mouse and keyboard. They play only when "-lookOnly" names them, so the round
    /// through the world stays comparable with older ones. How often each move was done goes into the file.
    /// </summary>
    public sealed partial class LookAutopilot
    {
        private static readonly Leg[] HandLegs =
        {
            new Leg("hands_ember", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 0, false), new Leg("hands_ember_keys", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 0, true),
            new Leg("hands_storm", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 1, false), new Leg("hands_storm_keys", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 1, true),
            new Leg("hands_void", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 2, false), new Leg("hands_void_keys", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 2, true),
            new Leg("hands_glass", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 3, false), new Leg("hands_glass_keys", 2f, 0.3f, 20f, 350.5f, Kind.Hands, 3, true),
            new Leg("hands_breach", 1130f, 0.3f, -560f, 0f, Kind.Breach, 1, false), new Leg("hands_breach_keys", 1130f, 0.3f, -560f, 0f, Kind.Breach, 0, true)
        };

        /// <summary>What the hands do in a breach: the clap, the pound and the beam.</summary>
        private static readonly HandMove[] InBreach = { HandMove.Clap, HandMove.Pound, HandMove.Beam };

        /// <summary>How often a move that did not count is tried again at once.</summary>
        private const int Again = 2;

        private readonly int[] _doneBefore = new int[HandMoveRules.Moves], _tried = new int[HandMoveRules.Moves];
        private bool _onKeys, _light, _clap, _grab;
        private int _step, _again, _doneAtStart;
        private float _stepAt;

        /// <summary>The pretend mouse and keyboard hold what the pretend gamepad would hold.</summary>
        private void HoldKeys()
        {
            TestKeys.Next();
            if (!_onKeys) return;
            if (_aim) TestKeys.Hold(KeyCode.Mouse1);
            if (_light) TestKeys.Hold(KeyCode.Mouse0);
            if (_clap) TestKeys.Hold(Keys.Reload);
            if (_grab) TestKeys.Hold(Keys.Interact);
            if (_bond) TestKeys.Hold(Keys.Shoulder);
            if (_jump) TestKeys.Hold(Keys.Jump);
            if (_run) TestKeys.Hold(Keys.Sprint);
            if (_move.y > 0.5f) TestKeys.Hold(Keys.Forward);
        }

        /// <summary>Two pairs of one family on his hands, and ten fighters who take every blow and never stay down, or a breach.</summary>
        private void PrepareHands(Leg leg, Vector3 o, Vector3 f, Vector3 r, System.Random rnd)
        {
            _onKeys = leg.OnKeys;
            _step = 0;
            _stepAt = 0f;
            _again = 0;
            System.Array.Clear(_tried, 0, _tried.Length);
            int family = leg.Do == Kind.Unleash ? OwnHeart[leg.Family] : leg.Family;
            for (int i = 0; i < 2; i++)
            {
                LootGauntlets.DebugGive(family + i * 4, 4, false);
                ArmWeapons.DebugForm(family + i * 4, i == 1);
            }
            for (int i = 0; i < _doneBefore.Length; i++) _doneBefore[i] = ArmWeapons.DoneCount((HandMove)i);
            _doneAtStart = ArmWeapons.DoneCount(leg.Do >= Kind.Breach ? InBreach[0] : HandMove.Fists);
            if (leg.Do == Kind.Unleash)
            {
                _breachAt = -1f;
                _unleashed = 0f;
                return;
            }
            if (leg.Do == Kind.Breach)
            {
                HordeSystem.DebugCap(60);
                Log.Info("Look autopilot horde: " + HordeSystem.DebugSwarm(400));
                return;
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = GameRoot.FindGround(o + f * (2.5f + i % 3 * 2f) + r * ((i - 4.5f) * 1.1f) + Vector3.up);
                NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, leg.Yaw + 180f, NpcRole.Gang, Appearance.Random(rnd), i % 8);
                if (n == null) continue;
                n.Hostile = true;
                n.HostileUntil = Time.time + 120f;
                n.Target = Game.Player;
                CharacterHealth h = n.Health;
                h.OnLethal = d => { h.Heal(h.MaxHealth); return true; };
                _spawned.Add(n.gameObject);
            }
        }

        /// <summary>One move after the other: the camera turns to the nearest fighter, and the buttons of the move are pressed.</summary>
        private void Hands(Leg leg, float t)
        {
            LetGo();
            bool breach = leg.Do >= Kind.Breach;
            NpcController near = null;
            if (breach)
            {
                HordeSwarm swarm = HordeSwarm.Instance;
                if (swarm != null) { _alive += swarm.Alive; _aliveFrames++; }
                Game.Cam.Yaw += 22f * Time.deltaTime;
            }
            else
            {
                near = Nearest();
                if (near != null) Game.Cam.Yaw = Mathf.MoveTowardsAngle(Game.Cam.Yaw, MathUtil.YawOf(MathUtil.Flat(near.transform.position - Game.Player.transform.position)), 300f * Time.deltaTime);
            }
            int move = breach ? (int)InBreach[_step % InBreach.Length] : _step % HandMoveRules.Moves;
            HandPress[] presses = (leg.OnKeys ? HandPresses.OnKeys : HandPresses.OnPad)[move];
            float at = t - _stepAt;
            if (at > HandPresses.Length(presses) + HandPresses.Rests[move])
            {
                _tried[move]++;
                // A blow of the crowd can break a move off, as it does for a person, who would simply press again.
                if (ArmWeapons.DoneCount((HandMove)move) == _doneAtStart && _again < Again) _again++;
                else { _step++; _again = 0; }
                move = breach ? (int)InBreach[_step % InBreach.Length] : _step % HandMoveRules.Moves;
                _doneAtStart = ArmWeapons.DoneCount((HandMove)move);
                _stepAt = t;
                // Every move starts with a full bar, rested and free, as after a pause in the fight.
                if (Game.Abilities != null) Game.Abilities.Refill();
                Game.Player.Combat.ResetState();
                if (!breach && _step % HandMoveRules.Moves == (int)HandMove.GiantHand && near != null)
                {
                    near.RingSway(4f);
                    Game.Player.Combat.OpenFinish(near);
                }
                return;
            }
            foreach (HandPress p in presses)
            {
                if (at < p.From || at >= p.To) continue;
                switch (p.Which)
                {
                    case HandKey.Light: _light = true; break;
                    case HandKey.Heavy: _fire = 1f; break;
                    case HandKey.Palms: _aim = true; break;
                    case HandKey.Clap: _clap = true; break;
                    case HandKey.Grab: _grab = true; break;
                    case HandKey.Jump: _jump = true; break;
                    case HandKey.Dodge: _run = true; break;
                    default: _move = Vector2.up; break;
                }
            }
        }

        private NpcController Nearest()
        {
            NpcController near = null;
            float best = 40f;
            foreach (GameObject g in _spawned)
            {
                NpcController n = g != null ? g.GetComponent<NpcController>() : null;
                if (n == null || n.IsDead || n.IsRagdolled) continue;
                float d = Vector3.Distance(n.transform.position, Game.Player.transform.position);
                if (d >= best) continue;
                best = d;
                near = n;
            }
            return near;
        }

        /// <summary>Writes how often each of the moves was done in the last place.</summary>
        private void NoteHands(string place)
        {
            _onKeys = false;
            _rows.Append("# " + place + " did");
            for (int i = 0; i < _doneBefore.Length; i++) _rows.Append((i > 0 ? ", " : " ") + HandMoveWords.Names[i] + " " + (ArmWeapons.DoneCount((HandMove)i) - _doneBefore[i]));
            _rows.Append("\n# " + place + " tried");
            for (int i = 0; i < _tried.Length; i++) _rows.Append((i > 0 ? ", " : " ") + HandMoveWords.Names[i] + " " + _tried[i]);
            _rows.Append("\n");
        }
    }
}
