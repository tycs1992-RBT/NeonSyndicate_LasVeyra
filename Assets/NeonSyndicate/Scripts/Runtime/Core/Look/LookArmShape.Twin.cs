using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, F1: the second fan of the Glass fans. The fans are one form on one arm, so the twin is not a form of
    /// the other arm: it is a copy of the open fan that the shape of the main hand holds in the palm of the other hand
    /// while he fights. LookArms calls Twin every frame; a growth of 0 folds it away.
    /// </summary>
    public sealed partial class LookArmShape
    {
        /// <summary>How big the twin is beside the fan of the main hand.</summary>
        public const float TwinSize = 0.82f;

        private static readonly string[] TwinParts = { "arm_fans_front_a", "arm_fans_front_b" };
        private static readonly Vector3 TwinAt = new Vector3(0f, -0.062f, 0f);

        private Transform[] _twin;
        private Transform _twinHand;

        /// <summary>
        /// Shows the twin fan in the other hand at a growth (0 gone, 1 open). The parts are made the first time they are
        /// needed and kept; nothing is made per frame. Any form but the Glass fans ignores the call.
        /// </summary>
        public void Twin(Transform otherHand, float growth)
        {
            if (Kind != ArmKind.GlassFans) return;
            if (growth <= 0.001f || otherHand == null)
            {
                if (_twin != null) for (int i = 0; i < _twin.Length; i++) if (_twin[i] != null && _twin[i].gameObject.activeSelf) _twin[i].gameObject.SetActive(false);
                return;
            }
            if (_twin == null || _twinHand != otherHand)
            {
                RemoveTwin();
                _twinHand = otherHand;
                _twin = new Transform[TwinParts.Length];
                for (int i = 0; i < TwinParts.Length; i++)
                {
                    GameObject go = Hang(TwinParts[i], otherHand, false);
                    if (go == null) continue;
                    go.transform.localPosition = new Vector3(_mirror ? TwinAt.x : -TwinAt.x, TwinAt.y, TwinAt.z) * _scale;
                    _twin[i] = go.transform;
                }
            }
            // The fan opens blade by blade: the first half a little before the second.
            for (int i = 0; i < _twin.Length; i++)
            {
                Transform t = _twin[i];
                if (t == null) continue;
                float g = ArmRules.Piece(growth, 0.10f * i, 0.80f + 0.20f * i) * TwinSize * _scale;
                bool on = g > 0.001f;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (on) t.localScale = new Vector3(_mirror ? g : -g, g, g);
            }
        }

        private void RemoveTwin()
        {
            if (_twin != null) for (int i = 0; i < _twin.Length; i++) if (_twin[i] != null) Object.Destroy(_twin[i].gameObject);
            _twin = null;
            _twinHand = null;
        }
    }
}
