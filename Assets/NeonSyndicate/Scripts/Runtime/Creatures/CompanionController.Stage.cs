using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the age of a pet changes in how it moves. A baby sits on Malik's shoulder while he walks, runs, fights, jumps or flies
    /// and plays on the ground before him when he stands, so it is always in the picture. From junior on it takes a place in a fight where the camera sees it (PetFightPlace),
    /// faces the enemy there and never stands between the camera and him.
    /// </summary>
    public sealed partial class CompanionController
    {
        private const float PerchHop = 0.42f, PerchStay = 2.8f, LieOnShoulder = 0.42f;

        /// <summary>Set by the bond system while a fight is on: the place it keeps and the point it faces.</summary>
        public bool FightSet;
        public Vector3 FightAt, FightFace;

        /// <summary>Folded into a light: the hidden body is carried along at this point.</summary>
        public bool Carried;
        public Vector3 CarryAt;

        private bool _perched;
        private float _perchT = -1f, _perchHold, _offGround, _walks;
        private Vector3 _perchFrom;
        private static readonly System.Func<float, float, float> FlatFloor = (x, z) => 0f;

        /// <summary>True while it sits on his shoulder (or jumps there).</summary>
        public bool Perched { get { return _perched || _perchT >= 0f; } }

        /// <summary>True while it keeps the place of a fight.</summary>
        private bool FightOn { get { return FightSet && Mode == CompanionMode.Follow && !ShelterH8S; } }

        // ------------------------------------------------------------------ the shoulder

        private static Vector3 PerchPoint(PlayerController pl)
        {
            Transform arm = pl.Rig.UpperArmL, t = pl.transform;
            return arm.position + Vector3.up * 0.115f - t.right * 0.03f - t.forward * 0.03f;
        }

        private bool WantsPerch(PlayerController pl, Vector3 pos, float dt)
        {
            if (Combat || CombatDirector.InCombat || pl.TravelState != TravelMode.None || pl.Climbing) return true;
            _offGround = pl.IsGroundedPublic ? 0f : _offGround + dt;
            if (_offGround > 0.18f) return true;
            float speed = MathUtil.Flat(pl.Velocity).magnitude;
            _walks = speed > PetStageRules.BabyPace ? _walks + dt : 0f;
            if (_walks > PetStageRules.BabyWalk) return true;
            return (pl.Sprinting && speed > 4.2f) || speed > 6.4f || (pl.transform.position - pos).sqrMagnitude > 81f;
        }

        /// <summary>One frame of a baby on his shoulder. False when it runs on its own feet.</summary>
        private bool PerchStep(float dt, ref Vector3 pos)
        {
            PlayerController pl = Game.Player;
            if (Carried)
            {
                pos = CarryAt;
                Rest(pos);
                return true;
            }
            bool may = BuiltStage == PetStageRules.Baby && Mode == CompanionMode.Follow && pl != null && !pl.InVehicle && !pl.IsRagdolled && pl.Rig != null && pl.Rig.UpperArmL != null;
            if (!may)
            {
                if (Perched) JumpDown(pl, ref pos);
                return false;
            }
            _perchHold = WantsPerch(pl, pos, dt) ? PerchStay : _perchHold - dt;
            if (_perchHold > 0f && !Perched)
            {
                _perchT = 0f;
                // From far away it is simply there: the jump starts beside him.
                _perchFrom = (pos - pl.transform.position).sqrMagnitude > 36f ? pl.transform.position - pl.transform.right * 1.2f : pos;
                PlayAction(CreatureAction.Pounce, PerchHop, 0.2f, 0.7f, null);
            }
            if (_perchT >= 0f)
            {
                _perchT += dt / PerchHop;
                float t = Mathf.Clamp01(_perchT);
                pos = Vector3.Lerp(_perchFrom, PerchPoint(pl), t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.45f);
                _yaw = Mathf.MoveTowardsAngle(_yaw, pl.transform.eulerAngles.y, 900f * dt);
                if (t >= 1f)
                {
                    _perchT = -1f;
                    _perched = true;
                    ClearAction();
                    Rig.Pose.Reset(Vector3.zero, 0f);
                }
                Rest(pos);
                return true;
            }
            if (!_perched) return false;
            if (_perchHold <= 0f && pl.IsGroundedPublic)
            {
                JumpDown(pl, ref pos);
                return true;
            }
            pos = PerchPoint(pl);
            _yaw = pl.transform.eulerAngles.y;
            Rest(pos);
            return true;
        }

        private void Rest(Vector3 pos)
        {
            _vel = Vector3.zero;
            _vy = 0f;
            _yawRate = 0f;
            _groundY = pos.y;
            _hopT = -1f;
            Flying = false;
            _stuck.Reset();
            ClearBlock();
        }

        private void JumpDown(PlayerController pl, ref Vector3 pos)
        {
            _perched = false;
            _perchT = -1f;
            _perchHold = 0f;
            Rig.Pose.Reset(pos, _yaw);
            Vector3 to = pos + Vector3.down * 1.4f;
            string why;
            if (pl != null && !BabyPlace(pl, out to)) FindSafePoint(pl, Profile, out to, out why);
            if (to.sqrMagnitude < 0.01f) to = pl != null ? pl.transform.position : pos;
            StartHop(pos, to);
        }

        /// <summary>The open floor before him where a baby plays. False when there is none (a wall, a step, water).</summary>
        private bool BabyPlace(PlayerController pl, out Vector3 spot)
        {
            Vector3 feet = pl.transform.position;
            spot = PetStageRules.BabySpot(feet, pl.transform.forward, Profile.Side);
            if (BuiltStage != PetStageRules.Baby || !pl.IsGroundedPublic) return false;
            RaycastHit floor;
            if (!YieldSpotOkH8S(feet, spot) || !Physics.Raycast(spot + Vector3.up, Vector3.down, out floor, 2.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            spot = floor.point;
            return true;
        }

        /// <summary>After his body has its pose of this frame the small one is set on his shoulder once more, so it never trails behind.</summary>
        internal void PerchLate()
        {
            PlayerController pl = Game.Player;
            if (!_perched || Hidden || pl == null || pl.Rig == null || pl.Rig.UpperArmL == null) return;
            float lean = Mathf.Clamp(MathUtil.Flat(pl.Velocity).magnitude * 1.6f, 0f, 14f);
            transform.SetPositionAndRotation(PerchPoint(pl), Quaternion.Euler(lean, pl.transform.eulerAngles.y, 0f));
        }

        /// <summary>On the shoulder the pose is solved in the body's own space: the feet hold on, whatever he does.</summary>
        private void PerchPose(ref CreaturePoseInput p)
        {
            if (!_perched) return;
            p.RootPosition = Vector3.zero;
            p.Yaw = 0f;
            p.YawRate = 0f;
            p.Velocity = Vector3.zero;
            p.Grounded = true;
            p.Flying = false;
            p.Altitude = 0f;
            p.GroundHeight = FlatFloor;
            p.Lie = Mathf.Max(p.Lie, LieOnShoulder);
            if (p.HasLookTarget) p.LookTarget = transform.InverseTransformPoint(p.LookTarget);
        }

        // ------------------------------------------------------------------ the place in a fight

        /// <summary>In a fight a flyer stays in the picture instead of rising above it.</summary>
        private float FightHoverNow(float usual) { return FightOn ? PetFightPlace.Hover(BuiltStage) : usual; }
    }

    /// <summary>Sets a baby on his shoulder after his body has moved in this frame.</summary>
    [DefaultExecutionOrder(2120)]
    public sealed class PetPerch : MonoBehaviour
    {
        private CompanionController _pet;

        private void Awake() { _pet = GetComponent<CompanionController>(); }

        private void LateUpdate()
        {
            if (_pet != null) _pet.PerchLate();
        }
    }
}
