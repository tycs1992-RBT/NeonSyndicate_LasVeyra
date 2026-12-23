using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>HUD: the red picture of a hit in three strengths, and the line under the weapon wheel.</summary>
    public sealed partial class Hud
    {
        /// <summary>Draws the red rim of a hit over "screen". The weaker steps push it outward, so the middle stays clear.</summary>
        internal static void DrawRed(Rect screen, float alpha)
        {
            float k = SeeingRules.RedSpread(Settings.HitRed);
            float w = screen.width * k, h = screen.height * k;
            UIKit.Tex(new Rect(screen.center.x - w * 0.5f, screen.center.y - h * 0.5f, w, h), UIKit.Vignette, new Color(0.75f, 0f, 0f, alpha));
        }

        private static string WheelHint()
        {
            return MenuDebug.PadShown
                ? "Right stick: point     " + Pad.Glyph(PadButton.RB) + ": next gun in the slot     Let go: take it"
                : "Mouse: point     Wheel: next gun in the slot     Let go of Tab: take it";
        }
    }
}
