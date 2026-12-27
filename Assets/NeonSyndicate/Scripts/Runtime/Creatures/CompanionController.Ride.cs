using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A pet with him on its back. The player moves both (PlayerController.Mount), so its own way of following, waiting and
    /// leaping rests meanwhile. In the same frame its body is posed and the five points of the saddle are set from its bones, so
    /// that he never slides on its back.
    /// </summary>
    public sealed partial class CompanionController
    {
        private static readonly string[] SaddleNames = { RideAnchors.Seat, RideAnchors.HandleL, RideAnchors.HandleR, RideAnchors.FootL, RideAnchors.FootR };

        private Transform _saddle;
        private readonly Transform[] _saddlePoints = new Transform[PetRideRules.Points];
        private readonly Transform[] _saddleBones = new Transform[PetRideRules.Points];
        private readonly Vector3[] _saddleAt = new Vector3[PetRideRules.Points];
        private float _rideNose, _rideBank;
        private bool _rideAir;

        /// <summary>True while he sits on it: the player moves it and its own will rests.</summary>
        public bool Ridden { get; private set; }

        /// <summary>The root of the five saddle points for HumanoidAnimator.RideRoot (null before the first ride).</summary>
        public Transform Saddle { get { return _saddle; } }

        /// <summary>Takes the body out of its own will. False when it has no bones for a saddle.</summary>
        public bool BeginRide()
        {
            if (Ridden) return true;
            if (Rig == null || Rig.Body == null || Rig.Bones == null || Hidden || !MakeSaddle()) return false;
            StopLeap();
            ClearAction();
            ClearLook();
            ClearBlock();
            Resting = false;
            FightSet = false;
            Carried = false;
            SetDissolve(0f);
            _hopT = -1f;
            _rideNose = _rideBank = 0f;
            _rideAir = false;
            Ridden = true;
            return true;
        }

        /// <summary>Gives the body back to itself, where it stands.</summary>
        public void EndRide()
        {
            if (!Ridden) return;
            Ridden = false;
            Vector3 at = transform.position;
            Teleport(at, _yaw);
            ProbeGround(at, true);
        }

        private bool MakeSaddle()
        {
            CreatureSkeleton sk = Rig.Body.Skeleton;
            SaddlePoint[] table = PetRideRules.Saddle(Archetype, BuiltStage);
            if (_saddle == null)
            {
                _saddle = new GameObject("Saddle").transform;
                _saddle.SetParent(transform, false);
                for (int i = 0; i < _saddlePoints.Length; i++)
                {
                    _saddlePoints[i] = new GameObject(SaddleNames[i]).transform;
                    _saddlePoints[i].SetParent(_saddle, false);
                }
            }
            for (int i = 0; i < _saddlePoints.Length; i++)
            {
                int bone = sk.Names.IndexOf(table[i].Bone);
                if (bone < 0) bone = sk.Chest;
                if (bone < 0 || bone >= Rig.Bones.Length) return false;
                // At rest no bone is turned, so its place there is the sum of the offsets up to the root.
                Vector3 rest = Vector3.zero;
                for (int b = bone; b >= 0; b = sk.Parents[b]) rest += sk.LocalPositions[b];
                _saddleBones[i] = Rig.Bones[bone];
                _saddleAt[i] = table[i].At - rest;
            }
            SaddleStep();
            return true;
        }

        private void SaddleStep()
        {
            for (int i = 0; i < _saddlePoints.Length; i++)
                if (_saddleBones[i] != null) _saddlePoints[i].position = _saddleBones[i].TransformPoint(_saddleAt[i]);
        }

        /// <summary>Degrees of a roll in the air, right is positive (PlayerController.Sky).</summary>
        internal float RideRoll;

        /// <summary>
        /// One frame under him: where its feet are, where it looks, how fast it goes, whether it is in the air (wings or a leap),
        /// how high the ground lies, and how far its nose and its side tilt. Poses the body and moves the saddle with it.
        /// </summary>
        public void RideStep(float dt, Vector3 feet, float yaw, float yawRate, Vector3 velocity, bool wings, bool air, float ground, float nose, float bank)
        {
            if (!Ridden || dt <= 0f || Rig == null) return;
            _clock += dt;
            _yaw = yaw;
            _yawRate = yawRate;
            _vel = velocity;
            _lastPos = feet;
            _groundY = ground;
            _hasGround = !air;
            Flying = wings;
            _rideAir = air;
            _rideNose = Mathf.Lerp(_rideNose, air ? nose : 0f, MathUtil.Damp(5f, dt));
            _rideBank = Mathf.Lerp(_rideBank, bank, MathUtil.Damp(5f, dt));
            Quaternion turn = Quaternion.Euler(_rideNose, yaw, -_rideBank - RideRoll);
            // A roll turns it about its middle, not about its feet.
            if (Mathf.Abs(RideRoll) > 0.01f)
            {
                Vector3 mid = Vector3.up * (Profile.BodyHeight * 0.55f);
                feet += Quaternion.Euler(_rideNose, yaw, -_rideBank) * mid - turn * mid;
            }
            transform.SetPositionAndRotation(feet, turn);
            TickAction(dt);
            Animate(dt);
            SaddleStep();
            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 2.5f);
            _glowBoost = Mathf.MoveTowards(_glowBoost, 0f, dt * 1.5f);
        }
    }
}
