using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one place where a whole block of the HUD fades: UIKit multiplies every colour it draws with by Alpha, and draws
    /// nothing at all at zero. The count tells whether an overlay had something to show, even while it is hidden.
    /// </summary>
    public static class CalmFade
    {
        private const float Nothing = 0.004f;

        /// <summary>The visibility of what is drawn now, 0 to 1. Always 1 outside the HUD.</summary>
        public static float Alpha { get; private set; } = 1f;

        /// <summary>How many things UIKit was asked to draw so far.</summary>
        public static int Drawn { get; private set; }

        /// <summary>Fully visible again (called by CalmHud.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Alpha = 1f;
            Drawn = 0;
        }

        /// <summary>Sets the visibility for what follows and gives back the one before.</summary>
        public static float Set(float alpha)
        {
            float was = Alpha;
            Alpha = Mathf.Clamp01(alpha);
            // Textures drawn without UIKit (the map) fade through Unity's own colour.
            if (was != Alpha) GUI.color = new Color(1f, 1f, 1f, Alpha);
            return was;
        }

        /// <summary>Counts one thing to draw. True when nothing of it would be seen.</summary>
        public static bool Hides()
        {
            Drawn++;
            return Alpha <= Nothing;
        }

        /// <summary>The colour at the visibility of the block.</summary>
        public static Color Of(Color c) { return Alpha >= 1f ? c : new Color(c.r, c.g, c.b, c.a * Alpha); }
    }
}
