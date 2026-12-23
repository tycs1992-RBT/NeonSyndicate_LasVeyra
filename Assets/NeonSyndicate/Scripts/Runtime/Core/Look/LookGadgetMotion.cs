using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the small movements of a gadget that its rules do not know about: the mine's legs step in two groups as it runs, the
    /// drone's wings beat. It only turns the drawn parts.
    /// </summary>
    public sealed class LookGadgetMotion : MonoBehaviour
    {
        /// <summary>Two groups of three legs that take turns.</summary>
        public Transform[] Legs;
        /// <summary>Two right wings, then two left ones.</summary>
        public Transform[] Wings;
        private Vector3 _last;
        private float _walk, _stride, _beat;

        private void OnEnable() { _last = transform.position; }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Legs != null)
            {
                Vector3 step = transform.position - _last;
                _last = transform.position;
                step.y = 0f;
                float moved = Mathf.Min(step.magnitude, 0.5f);
                _walk = Mathf.Repeat(_walk + moved * 15f, Mathf.PI * 2f);
                _stride = Mathf.MoveTowards(_stride, moved / dt > 0.3f ? 1f : 0f, dt * 6f);
                for (int i = 0; i < Legs.Length; i++)
                {
                    float at = _walk + i * Mathf.PI, size = Legs[i].localScale.y;
                    Legs[i].localPosition = new Vector3(0f, Mathf.Max(0f, Mathf.Cos(at)) * 0.03f, Mathf.Sin(at) * 0.035f) * (_stride * size);
                    Legs[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(at) * 7f * _stride, 0f);
                }
            }
            if (Wings == null) return;
            _beat = Mathf.Repeat(_beat + dt * 58f, Mathf.PI * 2f);
            for (int i = 0; i < Wings.Length; i++)
            {
                float lift = 9f + Mathf.Sin(_beat - (i & 1) * 0.9f) * 15f;
                Wings[i].localRotation = Quaternion.Euler(0f, 0f, i < 2 ? lift : -lift);
            }
        }
    }
}
