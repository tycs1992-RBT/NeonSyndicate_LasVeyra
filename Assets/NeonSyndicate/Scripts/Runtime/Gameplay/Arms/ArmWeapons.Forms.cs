using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The moves only one of the newer forms has. A form without its own far move or special uses the one of its family.</summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>Starts the far move of a newer form. False when it uses its family's.</summary>
        private bool StartOwnFar(PlayerController p) { return false; }

        /// <summary>Plays the special of a newer form. False when it uses its family's.</summary>
        private bool OwnSpecial(PlayerController p) { return false; }

        /// <summary>Things the newer forms leave in the world.</summary>
        private void TickForms(PlayerController p, float dt) { }
    }
}
