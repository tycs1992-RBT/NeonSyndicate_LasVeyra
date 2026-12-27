using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The camera while he rides a pet: it stands behind him and not behind the animal, high enough that its back, its crest and its
    /// tail never hide him, a little further and wider at speed. Left alone it swings in behind the pet. It eases in when he gets on
    /// and out when he is off.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private float _mountBlend, _mountHigh, _mountBack = 4.8f, _mountSide, _mountTilt, _oneBlend, _oneSize = 1f;
        private Vector3 _mountAhead;

        /// <summary>How far the pivot rises above its place on foot.</summary>
        private float MountLift(PlayerController p, float dt)
        {
            if (p.Mounted)
            {
                // The seat rises and sinks with every stride and swings when the body noses up or down: the camera follows it softly.
                Vector3 seat = p.MountSeat - p.transform.position;
                float soft = _mountBlend <= 0f ? 1f : MathUtil.Damp(7f, dt);
                _mountHigh = Mathf.Lerp(_mountHigh, Mathf.Max(0.6f, seat.y) + PetRideRules.CameraOver(p.MountStage), soft);
                _mountAhead = Vector3.Lerp(_mountAhead, MathUtil.Flat(seat), _mountBlend <= 0f ? 1f : MathUtil.Damp(14f, dt));
                _mountBack = PetRideRules.CameraBack(p.MountStage);
                _mountSide = PetRideRules.CameraSide(p.MountStage);
                _mountTilt = PetRideRules.CameraTilt(p.MountStage);
            }
            _mountBlend = Mathf.MoveTowards(_mountBlend, p.Mounted ? 1f : 0f, dt * 2.6f);
            // One with a master he is a giant: the eye point stays at his shoulders.
            _oneBlend = Mathf.MoveTowards(_oneBlend, p.Morphed ? 1f : 0f, dt * 2f);
            if (p.Morphed && p.Anim != null) _oneSize = Mathf.Lerp(_oneSize, Mathf.Clamp(p.Anim.Grow, 1f, 2f), MathUtil.Damp(5f, dt));
            return Mathf.Max(0f, _mountHigh - 1.55f) * Mathf.SmoothStep(0f, 1f, _mountBlend) + OneRules.CameraRise(_oneSize) * Mathf.SmoothStep(0f, 1f, _oneBlend);
        }

        /// <summary>From his feet to the seat, flat: the eye point stands over the rider wherever the animal carries him.</summary>
        private Vector3 MountAhead { get { return _mountBlend <= 0f ? Vector3.zero : _mountAhead * Mathf.SmoothStep(0f, 1f, _mountBlend); } }

        /// <summary>The camera looks down on him a little more than it steers (flight follows Pitch, not the picture).</summary>
        private float MountTilt(PlayerController p)
        {
            return _mountBlend <= 0f ? 0f : _mountTilt * Mathf.SmoothStep(0f, 1f, _mountBlend) * (p.Aiming || Act.FarAimHeld ? 0.35f : 1f);
        }

        private void MountFraming(PlayerController p, ref float dist, ref float shoulder, ref float fov)
        {
            if (_oneBlend > 0f)
            {
                // One with a master he is a giant and may carry wings: he stands to the left of the middle, so that what he fights is seen
                // past him, and with a gun at his eye the camera stands further off.
                float one = Mathf.SmoothStep(0f, 1f, _oneBlend), more = Mathf.Max(0f, _oneSize - 1f);
                dist += (p.AimingDownSights ? 0.8f + 1.75f * more : p.Aiming ? 0.3f + 1.5f * more : OneRules.CameraBack(_oneSize)) * one;
                shoulder += (p.AimingDownSights ? 0.32f + 0.5f * more : OneRules.CameraSide(_oneSize)) * one;
            }
            if (_mountBlend <= 0f) return;
            float k = Mathf.SmoothStep(0f, 1f, _mountBlend), v = p.MountSpeed, fast = Mathf.InverseLerp(8f, 45f, v);
            float zoom = p.Aiming ? 0.72f : 1f;
            dist = Mathf.Lerp(dist, (_mountBack + 1.5f * fast) * zoom, k);
            shoulder = Mathf.Lerp(shoulder, p.Aiming || Act.FarAimHeld ? _mountSide + 0.5f : _mountSide, k);
            fov += (p.MountAir ? 4f + 14f * fast : 12f * fast) * k;
        }

        /// <summary>With the camera left alone it comes in behind the running pet (in the air he steers by it, so not there).</summary>
        private bool MountFollow(PlayerController p, float dt)
        {
            if (!p.InSaddle) return false;
            if (p.MountAir || p.MountSpeed < 5f || _noLookTime < 1f || Act.FarAimHeld || p.Aiming) return true;
            Yaw = Mathf.LerpAngle(Yaw, p.MountYaw, MathUtil.Damp(Mathf.Lerp(0.9f, 2.2f, Mathf.InverseLerp(5f, 22f, p.MountSpeed)), dt));
            return true;
        }
    }
}
