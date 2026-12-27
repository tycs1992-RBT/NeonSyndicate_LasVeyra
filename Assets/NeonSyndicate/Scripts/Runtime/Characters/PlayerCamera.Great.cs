using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The camera of a great attack: the sire stands between him and the usual place of the camera, so for these four seconds it
    /// swings round to the side with the most room, sees the sire, him and those before him, and comes back. His own view does not
    /// change meanwhile. The angles are in GreatRules.Shot.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private float _greatK;
        private Vector3 _greatPos;
        private Quaternion _greatTurn = Quaternion.identity;

        /// <summary>Lays the picture of a great attack over the camera of this frame.</summary>
        private void GreatView(PlayerController p, float dt)
        {
            Vector3 at = Vector3.zero, dir = Vector3.forward;
            int pet = 0;
            float way = 0f;
            bool on = Game.Bonds != null && Game.Bonds.GreatScene(out at, out dir, out pet, out way);
            _greatK = Mathf.MoveTowards(_greatK, on ? 1f : 0f, dt / (on ? 0.4f : 0.5f));
            if (_greatK <= 0f) return;
            if (on)
            {
                float a, far, high, ahead, look;
                GreatRules.Shot(pet, way, out a, out far, out high, out ahead, out look);
                // The hunt is seen from the middle of its way.
                Vector3 mid = pet == 3 ? at + dir * Mathf.Min(8f, way * 0.2f) : at, goal = mid + dir * ahead + Vector3.up * look;
                Vector3 spot = GreatSpot(mid, dir, a, far, high, Game.Bonds.GreatSide), off = spot - goal;
                float room = GreatRoom(goal, spot);
                _greatPos = goal + off.normalized * room;
                _greatTurn = Quaternion.LookRotation(goal - _greatPos, Vector3.up);
            }
            float k = _greatK * _greatK * (3f - 2f * _greatK);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, _greatPos, k), Quaternion.Slerp(transform.rotation, _greatTurn, k));
            if (IsFirstPerson && p.Rig != null) p.Rig.SetVisible(k > 0.3f, true);
        }

        /// <summary>The side with the most room for this picture: 1 his right, minus 1 his left. Asked once, when the attack begins.</summary>
        internal float GreatSideFor(int pet, Vector3 at, Vector3 dir, float way)
        {
            float a, far, high, ahead, look;
            GreatRules.Shot(pet, way, out a, out far, out high, out ahead, out look);
            Vector3 mid = pet == 3 ? at + dir * Mathf.Min(8f, way * 0.2f) : at, goal = mid + dir * ahead + Vector3.up * look;
            float right = GreatRoom(goal, GreatSpot(mid, dir, a, far, high, 1f)), left = GreatRoom(goal, GreatSpot(mid, dir, a, far, high, -1f));
            return right + (Vector3.Dot(transform.position - at, MathUtil.RightOf(dir)) >= 0f ? 1.5f : -1.5f) >= left ? 1f : -1f;
        }

        private static Vector3 GreatSpot(Vector3 at, Vector3 dir, float angle, float far, float high, float side)
        {
            return at + GreatRules.Turned(-dir, -angle * side) * far + Vector3.up * high;
        }

        /// <summary>How far the camera can go from the point it looks at before a wall is in the way.</summary>
        private static float GreatRoom(Vector3 goal, Vector3 spot)
        {
            Vector3 off = spot - goal;
            float far = off.magnitude;
            RaycastHit hit;
            return Physics.SphereCast(goal, 0.35f, off / Mathf.Max(0.01f, far), out hit, far, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(3f, hit.distance) : far;
        }
    }
}
