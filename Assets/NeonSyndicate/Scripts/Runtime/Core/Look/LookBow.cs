using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the string of light and the arrow of ice of the glass bow. The limbs themselves are pieces of the form;
    /// this draws what moves between their ends. It changes nothing but the picture.
    /// </summary>
    public sealed class LookBow
    {
        /// <summary>The growth of the arm at which the limbs, and so the string, start to show.</summary>
        public const float ShowsFrom = 0.55f;

        private readonly Transform _root, _arrow;
        private readonly LineRenderer _string;
        private readonly float _scale;
        private readonly bool _mirror;
        private bool _shown;

        /// <summary>Where the arrow sits on the string, and where it points (both in the world).</summary>
        public Vector3 Notch { get; private set; }
        public Vector3 Aim { get; private set; }

        /// <summary>Builds string and arrow under a parent that does not move with the arm. Mirror for the left arm.</summary>
        public LookBow(Transform parent, float scale, bool mirror = false)
        {
            _scale = Mathf.Max(0.3f, scale) / LookArmRules.MadeFor;
            _mirror = mirror;
            _root = new GameObject("Look bow").transform;
            if (parent != null)
            {
                _root.SetParent(parent, false);
                _root.gameObject.layer = parent.gameObject.layer;
            }
            _string = LookArmFx.Line(_root, 3);
            _string.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            _string.widthMultiplier = 0.011f * _scale;
            _string.numCornerVertices = 2;
            _string.enabled = false;
            GameObject arrow = LookArmShape.Hang(LookArmRules.BowArrow, _root, false);
            if (arrow != null)
            {
                _arrow = arrow.transform;
                arrow.SetActive(false);
            }
            Aim = Vector3.forward;
        }

        /// <summary>
        /// Shows the string between the ends of the limbs on this forearm. Pull (0 to 1) draws it back, to the other hand
        /// when that hand is behind the bow and else straight back along the arm, and lets the arrow grow on it.
        /// </summary>
        public void Draw(Transform forearm, Transform otherHand, float pull, float growth)
        {
            float g = Mathf.Clamp01(ArmRules.Piece(growth, ShowsFrom, 1f));
            if (forearm == null || _root == null || g <= 0.05f)
            {
                Hide();
                return;
            }
            pull = Mathf.Clamp01(pull);
            float x = (_mirror ? -LookArmRules.BowNotch.x : LookArmRules.BowNotch.x) * _scale, y = LookArmRules.BowNotch.y * _scale;
            float half = LookArmRules.BowHalf * g * _scale, most = LookArmRules.BowDraw * _scale;
            Vector3 rest = forearm.TransformPoint(x, y, 0f), back = forearm.up;
            Vector3 notch = rest + back * (pull * most);
            if (otherHand != null && pull > 0.02f)
            {
                Vector3 to = otherHand.position - rest;
                float behind = Vector3.Dot(to, back), off = (to - back * behind).magnitude;
                if (behind > 0.02f && behind < most * 1.4f && off < 0.22f * _scale) notch = rest + Vector3.ClampMagnitude(to, most);
            }
            _string.enabled = true;
            _string.SetPosition(0, forearm.TransformPoint(x, y, half));
            _string.SetPosition(1, notch);
            _string.SetPosition(2, forearm.TransformPoint(x, y, -half));
            _string.widthMultiplier = (0.011f + 0.010f * pull) * _scale;
            Vector3 aim = forearm.TransformPoint(x, y - 0.45f * _scale, 0f) - notch;
            Notch = notch;
            Aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : -back;
            bool nocked = _arrow != null && pull > 0.03f && g > 0.6f;
            if (_arrow != null && _arrow.gameObject.activeSelf != nocked) _arrow.gameObject.SetActive(nocked);
            if (nocked)
            {
                float grown = Mathf.Clamp01(pull / 0.3f);
                _arrow.SetPositionAndRotation(notch, Quaternion.LookRotation(Aim, forearm.forward));
                _arrow.localScale = new Vector3(_scale * (0.6f + 0.4f * grown), _scale * (0.6f + 0.4f * grown), _scale * grown);
            }
            _shown = true;
        }

        /// <summary>Takes string and arrow out of sight (an arrow was loosed, or the bow folded).</summary>
        public void Hide()
        {
            if (!_shown) return;
            _shown = false;
            if (_string != null) _string.enabled = false;
            if (_arrow != null && _arrow.gameObject.activeSelf) _arrow.gameObject.SetActive(false);
        }

        /// <summary>Takes them away for good.</summary>
        public void Remove()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
        }
    }
}
