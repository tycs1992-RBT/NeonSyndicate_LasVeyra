using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: a gadget in the left hand for a moment (the Chime Scanner while its ring goes out). It follows the palm, stands nearly
    /// upright, trembles a little like a struck fork and is gone again. It changes nothing but the picture.
    /// </summary>
    public sealed class LookHeldGadget : MonoBehaviour
    {
        public Transform Hand, Owner;
        public float Life = 1.35f;
        private float _age;

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            if (_age >= Life || Hand == null || Owner == null)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 along = Hand.parent != null ? (Hand.position - Hand.parent.position).normalized : Vector3.down;
            float ring = Mathf.Sin(_age * 90f) * 1.6f * Mathf.Exp(-_age * 3f);
            transform.SetPositionAndRotation(Hand.position + along * 0.085f, Quaternion.LookRotation(Owner.forward) * Quaternion.Euler(12f, 0f, 12f + ring));
            transform.localScale = Vector3.one * Mathf.Max(0.01f, Mathf.SmoothStep(0f, 1f, Mathf.Min(_age / 0.12f, (Life - _age) / 0.2f)));
        }
    }
}
