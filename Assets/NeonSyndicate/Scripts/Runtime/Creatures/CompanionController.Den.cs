using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A companion that lies down: at the den, where it gets up and looks at the player while he stands close, and a master that
    /// rests after it was unleashed.
    /// </summary>
    public sealed partial class CompanionController
    {
        private bool _atDen;
        private float _denWake, _restLie;

        /// <summary>A master after an Unleash: it lies where it came back, dim, and does nothing.</summary>
        public bool Resting;

        /// <summary>This body rests at the den from now on.</summary>
        public void RestAtDen() { _atDen = true; }

        /// <summary>The tired master lies down, and gets up again when it is rested. Gives how bright it still is.</summary>
        private float RestPose(ref CreaturePoseInput p, float dt)
        {
            _restLie = Mathf.MoveTowards(_restLie, Resting && !Flying ? 1f : 0f, dt * 1.4f);
            if (_restLie <= 0f) return 1f;
            float k = _restLie * _restLie * (3f - 2f * _restLie);
            p.Lie = Mathf.Max(p.Lie, k);
            p.Alert *= 1f - k;
            if (Resting) p.HasLookTarget = false;
            return Mathf.Lerp(1f, 0.3f, k);
        }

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
