using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where he is with the pet he rides: on foot, on the way into the saddle, in it.</summary>
    public enum MountState { None, Hop, Ride }

    /// <summary>
    /// Riding a grown pet. He is the mover: his own controller becomes as wide and tall as the pet with him on it, his root stays
    /// on the ground under its middle, and the pet's body is carried along in the same frame (CompanionController.Ride). It runs
    /// where the stick points, turns wide at a gallop, leaps or takes off with the jump button and flies by the camera like his own
    /// flight. He turns in the saddle to throw his powers. The numbers stand in PetRideRules, the fight in BondSystem.Ride.
    /// </summary>
    public sealed partial class PlayerController
    {
        private int _offFrame = -1;
        private MountState _mount;
        private CompanionController _beast;
        private string _beastKind = "";
        private int _beastStage;
        private float _beastYaw, _beastSpeed, _beastTurn, _mountT, _hang, _airTime, _airTop, _stride, _wingBeat, _fallFor;
        private bool _beastAir, _beastWings, _diving;
        private Vector3 _hopOnFrom, _diveWay, _footCenter;
        private float _footHeight, _footRadius, _footStep;

        /// <summary>True from the leap into the saddle until he is off again.</summary>
        public bool Mounted { get { return _mount != MountState.None; } }

        /// <summary>True while he sits in the saddle.</summary>
        public bool InSaddle { get { return _mount == MountState.Ride; } }

        /// <summary>The pet under him flies or leaps.</summary>
        public bool MountAir { get { return InSaddle && _beastAir; } }

        /// <summary>It dives out of the air onto the ground.</summary>
        public bool MountDives { get { return InSaddle && _diving; } }

        /// <summary>Metres in a second of the pet under him.</summary>
        public float MountSpeed { get { return InSaddle ? _beastAir ? (_vel + Vector3.up * _vy).magnitude : _beastSpeed : 0f; } }

        /// <summary>Where the pet under him looks (degrees), which pet it is and its stage.</summary>
        public float MountYaw { get { return _beastYaw; } }
        public string MountKind { get { return _beastKind; } }
        public int MountStage { get { return _beastStage; } }
        /// <summary>Where he sits on its back right now (his own place while he is not in a saddle).</summary>
        public Vector3 MountSeat
        {
            get
            {
                Transform s = _beast != null ? _beast.Saddle : null;
                return s != null && s.childCount > 0 ? s.GetChild(0).position : transform.position + Vector3.up;
            }
        }

        /// <summary>He leaps onto its back. False when something stands in the way of it.</summary>
        internal bool BeginMount(CompanionController beast)
        {
            if (Mounted || beast == null || InVehicle || IsDead || IsRagdolled || _enter != EnterPhase.None || _climbing || !_grounded) return false;
            CancelEnter();
            TravelReset();
            if (!beast.BeginRide()) return false;
            Combat.ReleaseLock();
            Crouched = false;
            Sprinting = false;
            Aiming = AimingDownSights = false;
            _beast = beast;
            _beastKind = beast.Archetype;
            _beastStage = beast.BuiltStage;
            _beastYaw = beast.Yaw;
            _beastSpeed = _beastTurn = _airTime = _airTop = _stride = _wingBeat = _fallFor = 0f;
            _beastAir = _beastWings = _diving = false;
            _hopOnFrom = transform.position;
            _mountT = 0f;
            _mount = MountState.Hop;
            _vel = Vector3.zero;
            _vy = 0f;
            _footHeight = Controller.height;
            _footRadius = Controller.radius;
            _footCenter = Controller.center;
            _footStep = Controller.stepOffset;
            Controller.enabled = false;
            Vector3 under = BeastGround(beast.transform.position);
            _hang = Mathf.Max(0f, beast.transform.position.y - under.y);
            Anim.RideRoot = beast.Saddle;
            Anim.Ride = RidePose.Beast;
            Anim.RideLean = 0f;
            if (Game.Audio != null) Game.Audio.PlayVar(SfxId.Jump, transform.position, 0.35f, 0.1f, 15f);
            Pad.Rumble(0.15f, 0.25f, 0.12f);
            return true;
        }

        private static Vector3 BeastGround(Vector3 at)
        {
            RaycastHit hit;
            return Physics.Raycast(at + Vector3.up * 1.4f, Vector3.down, out hit, 6f, Layers.GroundMask, QueryTriggerInteraction.Ignore) ? hit.point : at;
        }

        /// <summary>One frame between his leap onto its back and the moment he is off.</summary>
        private void UpdateMount(float dt, bool canControl)
        {
            if (_beast == null || !_beast.Ridden || _beast.Hidden)
            {
                DropMount();
                return;
            }
            Combat.Tick(dt, false, Vector3.zero);
            if (_mount == MountState.Hop) HopOn(dt);
            else RideOn(dt, canControl);
            if (Mounted) SaddleAnim();
        }

        private void HopOn(float dt)
        {
            _mountT += dt / PetRideRules.HopSeconds;
            float t = Mathf.Clamp01(_mountT);
            Vector3 under = BeastGround(_beast.transform.position);
            Vector3 at = Vector3.Lerp(_hopOnFrom, under, Mathf.SmoothStep(0f, 1f, t));
            at.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
            _yaw = Mathf.LerpAngle(_yaw, _beastYaw, MathUtil.Damp(9f, dt));
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, _yaw, 0f));
            _hang = Mathf.MoveTowards(_hang, PetRideRules.Hang(_beastKind), dt * 2f);
            CarryBeast(dt, under, 0f);
            if (t < 1f) return;
            transform.position = under + Vector3.up * 0.03f;
            Controller.radius = PetRideRules.Radius(_beastStage);
            Controller.height = PetRideRules.Height(_beastKind, _beastStage);
            Controller.center = new Vector3(0f, Controller.height * 0.5f + 0.02f, 0f);
            Controller.stepOffset = _beastStage >= PetStageRules.Master ? 0.75f : 0.55f;
            Controller.enabled = true;
            Physics.SyncTransforms();
            _grounded = true;
            _mount = MountState.Ride;
            Pad.Rumble(0.3f, 0.15f, 0.12f);
            if (Game.Bonds != null) Game.Bonds.SaddleTaken();
        }

        // ================================================================== in the saddle

        private void RideOn(float dt, bool canControl)
        {
            float stick;
            Vector3 wish = TravelWish(canControl, out stick);
            WeaponDef d = Weapons.Current;
            bool aim = canControl && d.Fire != FireKind.Melee && GInput.Aim;
            Aiming = aim || (canControl && _hipFire > 0f && (d.IsGun || d.Fire == FireKind.Throw));
            AimingDownSights = false;
            Sprinting = false;
            Crouched = false;
            bool fast = canControl && Act.SprintHeld && stick > 0.2f && !_diving, jump = canControl && Act.Jump;
            if (!_beastAir) RunOn(dt, wish, stick, fast, jump);
            else if (_diving) DiveOn(dt);
            else if (_beastWings) FlyOn(dt, canControl, fast);
            else LeapOn(dt, wish, stick, canControl);
            if (!Mounted) return;

            Vector3 before = transform.position;
            CollisionFlags flags = Controller.Move((_vel + Vector3.up * _vy + _external) * dt);
            _external = Vector3.MoveTowards(_external, Vector3.zero, dt * 12f);
            Vector3 went = (transform.position - before) / dt;
            bool wall = (flags & CollisionFlags.Sides) != 0;
            if (wall)
            {
                float real = MathUtil.Flat(went).magnitude;
                if (_beastAir) _vel = Vector3.ClampMagnitude(MathUtil.Flat(went), _vel.magnitude);
                else _beastSpeed = Mathf.Min(_beastSpeed, real + 1.5f);
            }
            if ((flags & CollisionFlags.Above) != 0 && _vy > 0f) _vy = 0f;
            bool below = (flags & CollisionFlags.Below) != 0 || Controller.isGrounded;
            if (_beastAir)
            {
                _airTime += dt;
                _airTop = Mathf.Max(_airTop, transform.position.y);
                // A flyer comes down when he sinks onto the ground, a leaper when it falls on it. Skimming along the ground is no landing.
                if (below && _airTime > 0.25f && (_diving || !_beastWings || _vy < -0.8f)) TouchDown();
            }
            else if (below) _fallFor = 0f;
            else
            {
                _fallFor += dt;
                if (_fallFor > 0.14f) StepsOff();
            }
            _grounded = !_beastAir;
            if (transform.position.y < WorldBounds.KillY)
            {
                Vector3 safe = Game.Root != null ? Game.Root.SafeRespawnPoint(transform.position) : Vector3.up * 2f;
                DropMount();
                Respawn(safe, _yaw);
                return;
            }
            CarryBeast(dt, transform.position, _vy);
            // He looks where it goes, and turns in the saddle when his hands have work to do.
            float face = _beastYaw;
            if ((canControl && Act.FarAimHeld) || Aiming || Combat.HandsTaken)
                face += Mathf.Clamp(Mathf.DeltaAngle(_beastYaw, Game.Cam != null ? Game.Cam.Yaw : _beastYaw), -PetRideRules.TwistMost, PetRideRules.TwistMost);
            _yaw = Mathf.MoveTowardsAngle(_yaw, face, 760f * dt);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (canControl && !_diving) SaddleButtons();
        }

        /// <summary>How much faster every pet carries him since the gift of Windrest.</summary>
        private static float BeastPace { get { return (Game.Bonds != null ? Game.Bonds.RidePace : 1f) * (HeartfallSystem.Facet(3) ? 1.05f : 1f); } }

        private void RunOn(float dt, Vector3 wish, float stick, bool fast, bool jump)
        {
            float pace = BeastPace, gallop = PetRideRules.Run(_beastKind, _beastStage, true) * pace;
            float want = 0f;
            if (stick > 0.05f)
            {
                float to = MathUtil.YawOf(wish);
                want = PetRideRules.Run(_beastKind, _beastStage, fast) * pace * stick * PetRideRules.Through(Mathf.DeltaAngle(_beastYaw, to));
                Turn(to, PetRideRules.Turn(_beastStage, _beastSpeed, gallop), dt);
            }
            else Turn(_beastYaw, 0f, dt);
            want = Mathf.Min(want, RoomAhead());
            _beastSpeed = Mathf.MoveTowards(_beastSpeed, want, PetRideRules.Gain(want > _beastSpeed, false) * dt);
            Vector3 way = MathUtil.DirFromYaw(_beastYaw);
            _vel = way * _beastSpeed;
            _vy = -Mathf.Max(3f, _beastSpeed * 0.7f);
            if (_beastSpeed > gallop * PetRideRules.RamFrom)
            {
                ClearSurgePath(way, _beastSpeed);
                if (Game.Bonds != null) Game.Bonds.SaddleRam(way, _beastSpeed);
            }
            Steps(dt, way);
            if (!jump) return;
            if (PetRideRules.Flies(_beastKind) && !StormStops()) TakeOff(8f);
            else
            {
                float high = Mathf.Max(PetRideRules.LeapHeight(_beastKind, _beastStage), 2f);
                IntoAir(false, PetRideRules.LeapSpeed(high, TravelMath.FallGravity));
                _vel = way * Mathf.Max(_beastSpeed, stick > 0.2f ? gallop * 0.6f : 0f);
                _beast.PlayAction(CreatureAction.Pounce, 0.9f, 0.12f, 0.5f, null);
                TravelSound(TravelSounds.Clip.Whoosh, 0.5f, 0.8f);
                TravelShake(0.06f, 0.35f, 0.1f, 0.12f);
            }
        }

        /// <summary>How fast it may still go before its head would be in a wall.</summary>
        private float RoomAhead()
        {
            PetSize size = PetStageRules.Size(_beastKind, _beastStage);
            Vector3 way = MathUtil.DirFromYaw(_beastYaw), from = transform.position + Vector3.up * (Controller.height * 0.55f);
            float reach = size.Front * 0.75f + 1.5f;
            RaycastHit hit;
            if (!Physics.SphereCast(from, 0.35f, way, out hit, reach + _beastSpeed * 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y > 0.6f) return 99f;
            return Mathf.Max(0f, (hit.distance - size.Front * 0.75f) * 6f);
        }

        private void Turn(float to, float rate, float dt)
        {
            float was = _beastYaw;
            if (rate > 0f) _beastYaw = Mathf.MoveTowardsAngle(_beastYaw, to, rate * dt);
            _beastTurn = Mathf.Lerp(_beastTurn, Mathf.DeltaAngle(was, _beastYaw) / dt, MathUtil.Damp(9f, dt));
        }

        private void IntoAir(bool wings, float up)
        {
            _beastAir = true;
            _beastWings = wings;
            _diving = false;
            _airTime = _fallFor = 0f;
            _airTop = transform.position.y;
            _vy = up;
            _grounded = false;
        }

        private void TakeOff(float up)
        {
            IntoAir(true, up);
            _wingBeat = 0f;
            TravelSound(TravelSounds.Clip.Whoosh, 0.8f, 0.7f);
            TravelShake(0.1f, 0.45f, 0.2f, 0.2f);
            if (Game.Fx != null) Game.Fx.GroundDust(transform.position, 1.6f, 14);
            MoveBook.Used("pet.fly");
        }

        /// <summary>The ground ended under it: with wings and depth below it flies on, else it falls.</summary>
        private void StepsOff()
        {
            bool deep = !Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 3.4f, Layers.GroundMask, QueryTriggerInteraction.Ignore);
            if (deep && PetRideRules.Flies(_beastKind) && !StormStops()) IntoAir(true, 0f);
            else IntoAir(false, 0f);
        }

        private void LeapOn(float dt, Vector3 wish, float stick, bool canControl)
        {
            // A held jump button carries the leap further.
            _vy -= (_vy > 0f && canControl && Act.JumpHeld ? 13f : TravelMath.FallGravity) * dt;
            _vy = Mathf.Max(_vy, -TravelMath.TerminalFall);
            if (stick <= 0.05f)
            {
                Turn(_beastYaw, 0f, dt);
                return;
            }
            Turn(MathUtil.YawOf(wish), 110f, dt);
            float speed = Mathf.Max(_vel.magnitude, 6f);
            _vel = Vector3.MoveTowards(_vel, MathUtil.DirFromYaw(_beastYaw) * speed, 16f * dt);
        }

        private void FlyOn(float dt, bool canControl, bool fast)
        {
            Vector2 input = canControl ? Vector2.ClampMagnitude(GInput.Move, 1f) : Vector2.zero;
            if (StormStops())
            {
                // The storm takes its wings: it glides down.
                _vy = Mathf.MoveTowards(_vy, -6f, 20f * dt);
                _vel = Vector3.MoveTowards(_vel, Vector3.zero, 8f * dt);
                PlaceStorm.Took();
                return;
            }
            bool up = canControl && Act.FlyUpHeld, down = canControl && Act.FlyDownHeld;
            fast = fast && input.y > 0.3f;
            float camYaw = Game.Cam != null ? Game.Cam.Yaw : _beastYaw;
            float pitch = TravelMath.FlightPitch(Game.Cam != null ? Game.Cam.Pitch : PlayerCamera.FootPitch) * Mathf.Deg2Rad;
            Vector3 ahead = MathUtil.DirFromYaw(camYaw);
            Vector3 way = (ahead * Mathf.Cos(pitch) - Vector3.up * Mathf.Sin(pitch)) * input.y + MathUtil.RightOf(ahead) * input.x;
            Vector3 target = way * (PetRideRules.Fly(_beastKind, _beastStage, fast) * BeastPace) + Vector3.up * (((up ? 1f : 0f) - (down ? 1f : 0f)) * PetRideRules.Climb(_beastKind, _beastStage, fast) + LevelHelp(up, down));
            AirRoll(dt, input.x, canControl);
            Vector3 vel = _vel + Vector3.up * _vy;
            vel = Vector3.MoveTowards(vel, target, PetRideRules.Gain(target.sqrMagnitude > vel.sqrMagnitude, true) * dt);
            vel.y = TravelMath.CeilingClamp(transform.position.y, vel.y);
            _vel = MathUtil.Flat(vel);
            _vy = vel.y;
            float speed = _vel.magnitude;
            bool goes = speed > 3f;
            Turn(goes ? MathUtil.YawOf(_vel) : camYaw, goes ? 200f : 95f, dt);
            // Its wings are heard when it climbs, starts or hovers; a fast glide is quiet.
            _wingBeat -= dt;
            if (_wingBeat > 0f || (fast && !up)) return;
            _wingBeat = _beastStage >= PetStageRules.Master ? 1.05f : 0.8f;
            TravelSound(TravelSounds.Clip.Whoosh, up || speed < 6f ? 0.32f : 0.18f, 0.55f);
        }

        /// <summary>Heavy attack in the air: it folds its wings and drops on the ground before him.</summary>
        internal bool BeginDive()
        {
            if (!MountAir || _diving || _airTime < 0.15f) return false;
            RaycastHit hit;
            Vector3 from = transform.position + Vector3.up;
            Transform cam = Game.Cam != null ? Game.Cam.transform : transform;
            Vector3 aim = from + MathUtil.DirFromYaw(_beastYaw) * 8f + Vector3.down * 40f;
            if (Physics.Raycast(cam.position + cam.forward * 4f, cam.forward, out hit, 90f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) aim = hit.point;
            Vector3 way = aim - from;
            // Never flat: a dive ends on the ground, not in a wall.
            float flat = MathUtil.Flat(way).magnitude, deep = Mathf.Max(1f, -way.y);
            _diveWay = (MathUtil.Flat(way).normalized * Mathf.Min(flat, deep * 1.6f) + Vector3.down * deep).normalized;
            _diving = true;
            _divePrey = null;
            _airTop = transform.position.y;
            _beast.PlayAction(CreatureAction.Dive, 1.2f, 0.12f, 0.5f, null);
            TravelSound(TravelSounds.Clip.Whoosh, 0.9f, 0.9f);
            return true;
        }

        private void DiveOn(float dt)
        {
            if (SkyDiveOn(dt)) return;
            Vector3 v = Vector3.MoveTowards(_vel + Vector3.up * _vy, _diveWay * PetRideRules.DiveSpeed, 190f * dt);
            _vel = MathUtil.Flat(v);
            _vy = v.y;
            if (_vel.sqrMagnitude > 1f) Turn(MathUtil.YawOf(_vel), 420f, dt);
            if (_airTime > 6f) _diving = false;
        }

        private void TouchDown()
        {
            float fall = Mathf.Max(0f, _airTop - transform.position.y), into = Mathf.Max(0f, -_vy);
            bool dive = _diving;
            _beastAir = _beastWings = _diving = false;
            _beastSpeed = Mathf.Min(_vel.magnitude, PetRideRules.Run(_beastKind, _beastStage, true) * BeastPace);
            if (dive) _beastSpeed *= 0.3f;
            _vy = -3f;
            _fallFor = 0f;
            _beast.ClearAction();
            bool hard = dive || into > 13f;
            TravelSound(TravelSounds.Clip.LandHeavy, hard ? 0.9f : 0.45f, hard ? 0.8f : 1.05f);
            TravelShake(hard ? 0.4f : 0.12f, hard ? 0.8f : 0.3f, 0.3f, hard ? 0.3f : 0.12f);
            if (Game.Fx != null) Game.Fx.GroundDust(transform.position, hard ? 2.6f : 1.5f, hard ? 26 : 12);
            if (hard && Game.Bonds != null) Game.Bonds.SaddleLanding(dive ? Mathf.Max(fall, 12f) : fall);
        }

        /// <summary>The fall of its feet: a sound and a little dust for every stride.</summary>
        private void Steps(float dt, Vector3 way)
        {
            if (_beastSpeed < 1f || PetRideRules.Hang(_beastKind) > 0f) return;
            _stride -= dt * _beastSpeed;
            if (_stride > 0f) return;
            bool big = _beastStage >= PetStageRules.Master;
            _stride = Mathf.Lerp(big ? 2.4f : 1.7f, big ? 4.6f : 3.4f, Mathf.InverseLerp(6f, 22f, _beastSpeed));
            if (Game.Audio != null) Game.Audio.PlayVar(SfxId.Footstep, transform.position, big ? 0.8f : 0.55f, 0.12f, 26f);
            if (_beastSpeed > 9f && Game.Fx != null) Game.Fx.GroundDust(transform.position - way * 0.6f, big ? 1.2f : 0.8f, 3);
            if (big) TravelShake(0.02f, 0.1f, 0f, 0.05f);
        }

        /// <summary>The pet's body goes where he goes, in the same frame.</summary>
        private void CarryBeast(float dt, Vector3 feet, float up)
        {
            float speed = _vel.magnitude;
            if (InSaddle) _hang = Mathf.MoveTowards(_hang, PetRideRules.Hang(_beastKind), dt * 2f);
            bool wings = _beastWings || PetRideRules.Hang(_beastKind) > 0f;
            float ground = _beastAir ? BeastGround(feet).y : feet.y;
            float nose = _beastAir && (_beastWings || _diving) ? PetRideRules.Nose(up, speed) : 0f, roll = RollTurn;
            _beast.RideRoll = roll;
            _beast.RideStep(dt, feet + Vector3.up * _hang, _beastYaw, _beastTurn, _vel + Vector3.up * (_beastAir ? up : 0f), wings, _beastAir, ground, nose, PetRideRules.Bank(_beastTurn, speed, _beastAir));
            Anim.RideLean = PetRideRules.Bank(_beastTurn, speed, _beastAir) + roll;
            Anim.RidePitch = Mathf.Lerp(Anim.RidePitch, nose, MathUtil.Damp(5f, dt));
            Anim.Steer = Mathf.Clamp(_beastTurn / 140f, -1f, 1f);
        }

        private void SaddleAnim()
        {
            Anim.Ride = RidePose.Beast;
            Anim.RideRoot = _beast.Saddle;
            Anim.Velocity = Vector3.zero;
            Anim.VerticalVelocity = 0f;
            Anim.Grounded = false;
            Anim.CrouchWeight = 0f;
            Anim.SitWeight = 0f;
            Anim.Hold = Weapons.Current.Hold;
        }

        // ================================================================== off again

        /// <summary>E, F or Y: what stands beside him is used from the ground, else he gets off.</summary>
        private void SaddleButtons()
        {
            Interactable near = _beastAir || _beastSpeed > 4f ? null : Interactable.Nearest(transform.position, false);
            Focus = near;
            if (!Act.VehicleKey && !Act.InteractKey && !Act.PadUse) return;
            GetOff();
            if (near != null && !Mounted && !Act.VehicleKey) near.Activate();
        }

        /// <summary>He slides off to the side that has room. In the air he leaps off and sails on by himself.</summary>
        internal void GetOff()
        {
            if (!Mounted) return;
            bool air = _beastAir;
            Vector3 v = _vel, seat = _beast != null && _beast.Saddle != null ? _beast.Saddle.GetChild(0).position : transform.position + Vector3.up;
            Vector3 spot = transform.position;
            float yaw = _beastYaw;
            if (!air && _mount == MountState.Ride) spot = BesideBeast(spot, yaw);
            LeaveSaddle();
            Controller.enabled = false;
            transform.position = air ? seat - Vector3.up * 0.85f : spot;
            _yaw = yaw;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            Controller.enabled = true;
            Physics.SyncTransforms();
            if (air)
            {
                _vel = v;
                _vy = 4.5f;
                EnterAir(false, false);
                TravelSound(TravelSounds.Clip.Whoosh, 0.5f, 1.1f);
            }
            else
            {
                _vel = Vector3.zero;
                _vy = -2f;
                _grounded = true;
            }
            if (Game.Bonds != null) Game.Bonds.SaddleLeft();
        }

        private Vector3 BesideBeast(Vector3 feet, float yaw)
        {
            Vector3 right = MathUtil.RightOf(MathUtil.DirFromYaw(yaw));
            float off = PetRideRules.Radius(_beastStage) + 0.75f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 to = feet + (i == 0 ? -right : i == 1 ? right : i == 2 ? -MathUtil.DirFromYaw(yaw) * 2.2f : MathUtil.DirFromYaw(yaw) * 2.6f) * off;
                RaycastHit hit;
                if (!Physics.Raycast(to + Vector3.up * 1.6f, Vector3.down, out hit, 3f, Layers.GroundMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.65f) continue;
                Vector3 low = hit.point + Vector3.up * 0.45f, high = hit.point + Vector3.up * 1.5f;
                if (Physics.CheckCapsule(low, high, 0.34f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(feet + Vector3.up * 1.2f, hit.point + Vector3.up * 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                return hit.point + Vector3.up * 0.03f;
            }
            return feet;
        }

        /// <summary>A car, a bike or a mission takes him: he is out of the saddle and himself again before he sits down in it.</summary>
        public override void EnterVehicleImmediate(Vehicle v, int seat)
        {
            if (v != null)
            {
                DropMount();
                if (Game.Bonds != null) Game.Bonds.DropOneBody();
            }
            base.EnterVehicleImmediate(v, seat);
        }

        /// <summary>Ends the ride at once where he is, without a leap: a teleport, a fall, a scene, the Bond Form.</summary>
        internal void DropMount()
        {
            if (!Mounted) return;
            LeaveSaddle();
            if (Game.Bonds != null) Game.Bonds.SaddleLeft();
        }

        private void LeaveSaddle()
        {
            bool was = Controller.enabled || _mount == MountState.Hop;
            _offFrame = Time.frameCount;
            _mount = MountState.None;
            Controller.enabled = false;
            Controller.height = _footHeight;
            Controller.radius = _footRadius;
            Controller.center = _footCenter;
            Controller.stepOffset = _footStep;
            Controller.enabled = was && !IsRagdolled;
            Anim.Ride = RidePose.None;
            Anim.RideRoot = null;
            Anim.RideLean = 0f;
            Anim.RidePitch = 0f;
            Anim.Steer = 0f;
            _beastAir = _beastWings = _diving = false;
            _beastSpeed = 0f;
            if (_beast != null) _beast.EndRide();
            _beast = null;
        }
    }
}
