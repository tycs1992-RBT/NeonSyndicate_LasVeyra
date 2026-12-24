using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Throws a material away together with the one object that uses it.</summary>
    public sealed class LookOwnedMaterial : MonoBehaviour
    {
        public Material Mine;

        private void OnDestroy()
        {
            if (Mine != null) Destroy(Mine);
        }
    }
}
