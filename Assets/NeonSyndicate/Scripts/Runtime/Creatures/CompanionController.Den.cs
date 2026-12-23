using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A companion at the den: it lies there, and gets up and looks at the player while he stands close.</summary>
    public sealed partial class CompanionController
    {
        private bool _atDen;
        private float _denWake;

        /// <summary>This body rests at the den from now on.</summary>
        public void RestAtDen() { _atDen = true; }

        /// <summary>The last word on the pose of a body at the den; nothing for every other one.</summary>
        private void DenPose(ref CreaturePoseInput p)
        {
            if (!_atDen) return;
            PlayerController pl = Game.Player;
            float d2 = pl != null ? (pl.transform.position - transform.position).sqrMagnitude : float.MaxValue;
            if (d2 < 5.5f * 5.5f) _denWake = _clock + 2.5f;
            p.Lie = _clock < _denWake || Flying ? 0f : 1f;
            p.Alert = 0f;
            if (d2 > 14f * 14f) return;
            p.HasLookTarget = true;
            p.LookTarget = pl.HeadPosition;
        }
    }
}
