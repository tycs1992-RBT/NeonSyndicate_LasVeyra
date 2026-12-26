using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The camera while he rides a pet: high enough to look over the crown of the animal, far enough to see all of it, further
    /// still and wider at speed. Left alone it swings in behind the pet. It eases in when he gets on and out when he is off.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private float _mountBlend, _mountHigh, _mountBack = 6.6f, _oneBlend;

        /// <summary>How far the pivot rises above its place on foot.</summary>
        private float MountLift(PlayerController p, float dt)
        {
            if (p.Mounted)
            {
                _mountHigh = PetRideRules.CameraHigh(p.MountKind, p.MountStage);
                _mountBack = PetRideRules.CameraBack(p.MountStage);
            }
            _mountBlend = Mathf.MoveTowards(_mountBlend, p.Mounted ? 1f : 0f, dt * 2.6f);
            // One with a master he stands a head taller.
            _oneBlend = Mathf.MoveTowards(_oneBlend, p.Morphed ? 1f : 0f, dt * 2f);
            return Mathf.Max(0f, _mountHigh - 1.55f) * Mathf.SmoothStep(0f, 1f, _mountBlend) + 0.26f * Mathf.SmoothStep(0f, 1f, _oneBlend);
        }

        private void MountFraming(PlayerController p, ref float dist, ref float shoulder, ref float fov)
        {
            if (_oneBlend > 0f)
            {
                // One with a master he is broader and may carry wings: with a gun at his eye the camera stands further off and aside.
                float one = Mathf.SmoothStep(0f, 1f, _oneBlend);
                dist += (p.AimingDownSights ? 1.15f : p.Aiming ? 0.6f : 1f) * one;
                if (p.AimingDownSights) shoulder += 0.42f * one;
            }
            if (_mountBlend <= 0f) return;
            float k = Mathf.SmoothStep(0f, 1f, _mountBlend), v = p.MountSpeed, fast = Mathf.InverseLerp(8f, 45f, v);
            float zoom = p.Aiming ? 0.72f : 1f;
            dist = Mathf.Lerp(dist, (_mountBack + 3.4f * fast) * zoom, k);
            shoulder = Mathf.Lerp(shoulder, p.Aiming || Act.FarAimHeld ? 0.9f : 0.1f, k);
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
