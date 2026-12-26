using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The view of a clash: it slides softly round to the side of the two (the side it is already nearer to) and a little
    /// closer, so both bodies and the knot between them stand across the picture. It only turns the yaw he could turn
    /// himself, so nothing has to be put back when the clash ends.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        /// <summary>One frame of a clash. Way looks from him to the enemy; degrees is how far to the side the view goes.</summary>
        public void ClashSide(Vector3 way, float degrees, float closer, float dt)
        {
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f) return;
            float line = MathUtil.YawOf(way), off = Mathf.DeltaAngle(line, Yaw);
            float want = line + (off >= 0f ? degrees : -degrees);
            float calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects ? 0.5f : 1f;
            // Soft: fast while far off, slow at the end, never a jump.
            float left = Mathf.Abs(Mathf.DeltaAngle(Yaw, want));
            Yaw = Mathf.MoveTowardsAngle(Yaw, want, Mathf.Clamp(left * 3.5f, 12f, 150f) * calm * dt);
            LeanIn(closer * calm, 0.2f);
        }
    }
}
