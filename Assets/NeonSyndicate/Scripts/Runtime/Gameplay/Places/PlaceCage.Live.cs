using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Stormcage Spire while he is there: strikes, the lift, the hoist and the sled, the pull of the anchor rings, the wheel of the engines and its pulse.</summary>
    public sealed partial class PlaceCageRig
    {
        private readonly int[] _goal = new int[PlaceCagePlan.Movers], _from = new int[PlaceCagePlan.Movers];
        private readonly float[] _wait = new float[PlaceCagePlan.Movers];
        private readonly bool[] _armed = { true, true, true };
        private readonly bool[] _coil = new bool[2];
        private CageWheel _wheel;
        private TellMark _tell;
        private Vector3 _pullFrom;
        private float _pullGone, _look, _clock, _moment, _spark;
        private int _pull = -1, _sparkAt = -1;

        // ------------------------------------------------------------------ strikes

        /// <summary>A strike in the world. True when the socket, an anchor ring, an engine, the breaker or a coil was reached.</summary>
        internal bool Strike(WarFamily family, Vector3 at, float reach)
        {
            if (_far || !_built) return false;
            Vector3 local = transform.InverseTransformPoint(at);
            if (PlaceCageRules.Reaches(local, reach, PlaceCagePlan.SocketAt, PlaceCageRules.SocketReach))
            {
                if (_doorOpen[0]) return true;
                Vector3 socket = transform.TransformPoint(PlaceCagePlan.SocketAt);
                if (!PlaceCageRules.Wakes(family))
                {
                    // Dead iron: any other family only makes it spit.
                    BattleFx.Impact(socket, Vector3.up, WarFamily.Storm, 0.5f);
                    PlaceSounds.Beat(PlaceId.Cage, 7, socket);
                    return true;
                }
                BattleFx.Impact(socket, Vector3.up, WarFamily.Storm, 1.8f);
                PlaceSounds.Beat(PlaceId.Cage, 1, socket);
                SetDoor(0, true);
                _liveDirty = true;
                PlaceCage.RaiseWay();
                return true;
            }
            // The rings are pulled from far (13 m), and two engines want Storm too: only from the place where a pull begins the
            // strike is for the ring, every other one goes on to what it was meant for.
            for (int i = 0; i < 2 && PlaceCageRules.Pulls(family); i++)
            {
                if (!AtRing(i) || !PlaceCageRules.Reaches(local, reach, PlaceCagePlan.Ring(i, 4), PlaceCageRules.RingReach)) continue;
                TryPull(i);
                return true;
            }
            if (PlaceCageRules.Reaches(local, reach, PlaceCagePlan.BreakerAt, PlaceCageRules.BreakerReach))
            {
                Still();
                return true;
            }
            for (int i = 0; i < PlaceCageRules.Engines; i++)
            {
                Vector3 hub = PlaceCagePlan.EngineHub(i);
                if (!PlaceCageRules.Reaches(local, reach, hub, PlaceCageRules.EngineReach)) continue;
                Answer(i, PlaceCageRules.Strike(ref _wheel, i, family, PlaceCagePlan.EngineShows(i)), transform.TransformPoint(hub));
                return true;
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 coil = (i == 0 ? PlaceCagePlan.CoilA : PlaceCagePlan.CoilB) + new Vector3(0f, 1.4f, 0f);
                if (!PlaceCageRules.Reaches(local, reach, coil, PlaceCageRules.CoilReach)) continue;
                if (!PlaceCageRules.Wakes(family)) return true;
                _coil[i] = true;
                _liveDirty = true;
                Vector3 world = transform.TransformPoint(coil);
                BattleFx.Impact(world, Vector3.up, WarFamily.Storm, 1.6f);
                PlaceSounds.Beat(PlaceId.Cage, 6, world);
                PlaceCage.RaiseCoil(i);
                return true;
            }
            // Nothing else was there: the ring only answers with a spark, so he sees that it wants him nearer.
            for (int i = 0; i < 2 && PlaceCageRules.Pulls(family); i++)
            {
                if (!PlaceCageRules.Reaches(local, reach, PlaceCagePlan.Ring(i, 4), PlaceCageRules.RingReach)) continue;
                TryPull(i);
                return true;
            }
            return false;
        }

        /// <summary>True when he stands where the pull of a ring begins.</summary>
        private bool AtRing(int ring)
        {
            PlayerController player = Game.Player;
            if (player == null || player.InVehicle) return false;
            Vector3 local = transform.InverseTransformPoint(player.transform.position), stand = PlaceCagePlan.Ring(ring, 0);
            return Mathf.Abs(local.y - stand.y) <= 1.6f && (local - stand).sqrMagnitude <= PlaceCageRules.RingStand * PlaceCageRules.RingStand;
        }

        private void Answer(int engine, CageAnswer answer, Vector3 world)
        {
            if (answer == CageAnswer.Nothing) return;
            _liveDirty = true;
            if (answer == CageAnswer.Wrong)
            {
                // The pulse is seen coming: a ring fills on the floor round the engine, then it lands.
                PlaceSounds.Beat(PlaceId.Cage, 7, world);
                Vector3 foot = transform.TransformPoint(PlaceCagePlan.EngineFoot(engine) + PlaceCagePlan.EngineOut(engine) * 1.66f + new Vector3(0f, 0.05f, 0f));
                _tell = BattleFx.Ring(foot, PlaceCageRules.PulseRadius, PlaceCagePlan.EngineShows(engine), PlaceCageRules.PulseSeconds);
                return;
            }
            if (answer == CageAnswer.Soft)
            {
                // The right family, but the bus has not reached this engine yet: it coughs and the lit one before it flickers.
                _spark = 0.6f;
                _sparkAt = PlaceCageRules.Next(_wheel);
                BattleFx.Impact(world, Vector3.up, PlaceCagePlan.EngineWants(engine), 0.5f);
                return;
            }
            BattleFx.Impact(world, Vector3.up, PlaceCagePlan.EngineWants(engine), 1.4f);
            PlaceSounds.Beat(PlaceId.Cage, answer == CageAnswer.Solved ? 2 : 6, world);
            if (answer != CageAnswer.Solved) return;
            SetDoor(1, true);
            PlaceCage.RaiseWheel();
        }

        /// <summary>The breaker: every engine stops, unless the wheel is solved.</summary>
        internal void Still()
        {
            if (_wheel.Solved || (_wheel.Lit == 0 && _wheel.Pulse <= 0f)) return;
            PlaceCageRules.Still(ref _wheel);
            if (_tell != null && _tell.Live) _tell.Cancel();
            _tell = null;
            _liveDirty = true;
            Vector3 world = transform.TransformPoint(PlaceCagePlan.BreakerAt);
            BattleFx.Impact(world, Vector3.up, WarFamily.Storm, 0.8f);
            PlaceSounds.Beat(PlaceId.Cage, 7, world);
        }

        /// <summary>The armed pulse lands: whoever still stands near the engine takes its blow.</summary>
        private void Pulse(PlayerController player, Vector3 local)
        {
            int engine = _wheel.PulseAt;
            Vector3 hub = PlaceCagePlan.EngineHub(engine), world = transform.TransformPoint(hub);
            WarFamily shown = PlaceCagePlan.EngineShows(engine);
            BattleFx.Impact(world, Vector3.up, shown, 2.2f);
            _liveDirty = true;
            if (player == null || player.Health == null || Mathf.Abs(local.y - hub.y) > 3f) return;
            Vector3 flat = new Vector3(local.x - hub.x, 0f, local.z - hub.z);
            if (flat.sqrMagnitude > PlaceCageRules.PulseRadius * PlaceCageRules.PulseRadius) return;
            Vector3 away = flat.sqrMagnitude > 1e-4f ? transform.TransformDirection(flat.normalized) : transform.forward;
            DamageInfo hit = DamageInfo.Make(PlaceCageRules.PulseDamage, player.transform.position + Vector3.up, away, gameObject, DamageType.Power);
            hit.HasFamily = true;
            hit.Family = shown;
            player.Health.TakeDamage(hit);
        }

        // ------------------------------------------------------------------ the anchor rings

        /// <summary>The ring pulls him when he stands on the ledge under it; from anywhere else it only rings.</summary>
        private void TryPull(int ring)
        {
            Vector3 world = transform.TransformPoint(PlaceCagePlan.Ring(ring, 4));
            BattleFx.Impact(world, Vector3.down, WarFamily.Void, 0.8f);
            if (_pull >= 0 || !AtRing(ring)) return;
            _pull = ring;
            _pullFrom = transform.InverseTransformPoint(Game.Player.transform.position);
            _pullGone = 0f;
            _liveDirty = true;
            PlaceSounds.Beat(PlaceId.Cage, 6, world);
        }

        /// <summary>Carries him along the pull: out under the porch, up past its lip, down on it. He is set, not pushed, so nothing drags on him.</summary>
        private void MovePull(float dt, PlayerController player)
        {
            if (_pull < 0) return;
            if (player == null) { _pull = -1; return; }
            float length = PlaceCagePlan.PullLength(_pull, _pullFrom);
            _pullGone = Mathf.Min(length, _pullGone + PlaceCageRules.PullSpeed * dt);
            Vector3 at = PlaceCagePlan.PullAt(_pull, _pullFrom, _pullGone);
            player.Teleport(transform.TransformPoint(at), player.transform.eulerAngles.y);
            _liveDirty = true;
            if (_pullGone < length) return;
            BattleFx.Impact(player.transform.position, Vector3.up, WarFamily.Storm, 0.8f);
            _pull = -1;
        }

        // ------------------------------------------------------------------ the lift, the hoist, the sled

        private static void Carry(PlayerController player, Vector3 by)
        {
            if (player == null || player.InVehicle || player.Controller == null || !player.Controller.enabled) return;
            player.Controller.Move(by);
        }

        private bool Runs(int mover)
        {
            return _doorOpen[mover == PlaceCagePlan.Lift ? 0 : mover == PlaceCagePlan.Hoist ? 1 : 4];
        }

        private static float Speed(int mover)
        {
            return mover == PlaceCagePlan.Lift ? PlaceCageRules.LiftSpeed : mover == PlaceCagePlan.Hoist ? PlaceCageRules.HoistSpeed : PlaceCageRules.SledSpeed;
        }

        /// <summary>Where an empty runner should wait so that he finds it: at his own floor.</summary>
        private int Called(int mover, Vector3 local)
        {
            int goal = _goal[mover];
            if (mover == PlaceCagePlan.Lift) return local.y > 14f && local.y < 30f ? 1 : local.y < 8f ? 0 : goal;
            if (mover == PlaceCagePlan.Sled) return local.y > 60f ? 0 : goal;
            for (int k = 0; k < PlaceCagePlan.HoistStops.Length; k++)
                if (Mathf.Abs(local.y - PlaceCagePlan.HoistStops[k]) < 3f && Mathf.Abs(local.z - PlaceCagePlan.HoistZ) < 16f && Mathf.Abs(local.x) < 16f) return k;
            return goal;
        }

        /// <summary>
        /// A runner waits at a stop. It carries whoever has stood on it for a moment to its next stop, then waits until
        /// he has stepped off; empty, it comes to the floor he is on. It never comes down on a man who stands under it.
        /// </summary>
        private void MoveMover(int m, float dt, PlayerController player, Vector3 local)
        {
            if (_mover[m] == null) return;
            Vector3 target = PlaceCagePlan.Stop(m, _goal[m]), before = _moverAt[m];
            bool on = player != null && _pull < 0 && PlaceCagePlan.OnMover(local, before);
            if ((target - before).sqrMagnitude < 1e-6f)
            {
                if (!on)
                {
                    _armed[m] = true;
                    _wait[m] = 0f;
                    if (Runs(m) && player != null)
                    {
                        int called = Called(m, local);
                        if (called != _goal[m]) { _from[m] = _goal[m]; _goal[m] = called; }
                    }
                    return;
                }
                if (!_armed[m] || !Runs(m)) return;
                _wait[m] += dt;
                if (_wait[m] < PlaceCageRules.RideWait) return;
                _from[m] = _goal[m];
                _goal[m] = m == PlaceCagePlan.Hoist ? PlaceCageRules.HoistNext(_goal[m], _doorOpen[2]) : PlaceCageRules.Other(_goal[m]);
                _armed[m] = false;
                _wait[m] = 0f;
                return;
            }
            Vector3 now = Vector3.MoveTowards(before, target, Speed(m) * dt);
            if (now.y < before.y && player != null && !on && Mathf.Abs(local.x - now.x) < 2f && Mathf.Abs(local.z - now.z) < 2f && local.y < now.y - 0.4f && local.y > now.y - 4.5f)
            {
                // A man under it: it goes back to where it came from.
                int back = _from[m];
                _from[m] = _goal[m];
                _goal[m] = back;
                return;
            }
            _moverAt[m] = now;
            _mover[m].localPosition = now;
            if (on) Carry(player, transform.TransformVector(now - before));
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (_far || !_built) return;
            float dt = Time.deltaTime;
            _look -= dt;
            if (_look <= 0f)
            {
                _look = 0.5f;
                bool near = (Game.PlayerPosition - transform.position).sqrMagnitude < NearRange * NearRange;
                if (near != _near)
                {
                    _near = near;
                    LightsOn(near);
                }
            }
            if (_moving) MoveDoors(dt);
            if (!_near) return;
            _clock += dt;
            PlayerController player = Game.Player;
            if (player != null && player.InVehicle) player = null;
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition);
            MovePull(dt, player);
            for (int m = 0; m < PlaceCagePlan.Movers; m++) MoveMover(m, dt, player, local);
            if (PlaceCageRules.Tick(ref _wheel, dt)) Pulse(player, local);
            if (_spark > 0f) { _spark = Mathf.Max(0f, _spark - dt); _liveDirty = true; }
            if (_moment > 0f) _moment = Mathf.Max(0f, _moment - dt);
            Sky(dt);
            LiveLight(dt);
        }

        // ------------------------------------------------------------------ the moment and the debug jump

        /// <summary>The moment the Artifact rises: lightning takes the crown at once, the ring runs down, every lamp swells.</summary>
        internal void Moment()
        {
            if (_far || !_built) return;
            _moment = 3f;
            Vector3 world = transform.TransformPoint(PlaceCagePlan.ShrineSpot);
            BattleFx.Impact(world, Vector3.up, WarFamily.Storm, 2.6f);
            PlaceSounds.Beat(PlaceId.Cage, 5, world);
            StrikeNow();
        }

        /// <summary>Jumps to a stage: 0 far view, 1 way in, 2 puzzle, 3 breach room, 4 guardian, 5 pedestal. The doors before it stand open.</summary>
        internal void Stage(int stage)
        {
            stage = Mathf.Clamp(stage, 0, 5);
            Vector3 at;
            switch (stage)
            {
                case 0: at = new Vector3(-150f, 2f, -370f); break;
                case 1: at = new Vector3(0f, 0f, -2f); break;
                case 2: at = new Vector3(PlaceCagePlan.LampData[6], PlaceCagePlan.Floors[2], PlaceCagePlan.LampData[8]); break;
                case 3: at = PlaceCagePlan.BreachCentre + new Vector3(10f, 0f, 0f); break;
                case 4: at = PlaceCagePlan.GuardianCentre + new Vector3(10.5f, 0f, 0f); break;
                default: at = new Vector3(2.4f, PlaceCagePlan.Floors[3], 39.2f); break;
            }
            // Door k stands open from stage: the gate from the puzzle on, the wheel door from the breach room, the dock from the guardian, the shrine from the pedestal.
            for (int i = 0; i < Doors; i++) SetDoorNow(i, i < 4 && stage >= i + 2);
            if (stage <= 2)
            {
                _wheel = new CageWheel();
                _liveDirty = true;
            }
            _pull = -1;
            Park(PlaceCagePlan.Lift, stage >= 2 ? 1 : 0);
            Park(PlaceCagePlan.Hoist, stage == 3 ? 0 : stage >= 4 ? 2 : 1);
            Park(PlaceCagePlan.Sled, 0);
            PlayerController player = Game.Player;
            if (player == null) { Log.Warn("Stormcage Spire: no player to move."); return; }
            player.Teleport(transform.TransformPoint(at + new Vector3(0f, 0.1f, 0f)), _yaw);
            Log.Info("Stormcage Spire stage " + stage + " at " + at + ".");
        }

        private void Park(int mover, int stop)
        {
            _goal[mover] = stop;
            _from[mover] = stop;
            _moverAt[mover] = PlaceCagePlan.Stop(mover, stop);
            if (_mover[mover] != null) _mover[mover].localPosition = _moverAt[mover];
        }

        private void SetDoorNow(int door, bool open)
        {
            if (open) SetDoor(door, true);
            else _doorOpen[door] = false;
            _doorAt[door] = open ? 1f : 0f;
            MoveDoors(0f);
        }
    }
}
