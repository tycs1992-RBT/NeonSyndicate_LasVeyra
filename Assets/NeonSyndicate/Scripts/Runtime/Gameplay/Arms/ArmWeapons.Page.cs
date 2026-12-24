using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The small sign of a form for pages outside the wheel (the GAUNTLETS page, the moment a form is earned).</summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>Draws the sign of a form around a point, in UIKit's scaled space.</summary>
        public static void PageSign(ArmKind kind, Vector2 centre, float size, Color light)
        {
            DrawSign((int)kind, centre, size, light);
        }
    }
}
