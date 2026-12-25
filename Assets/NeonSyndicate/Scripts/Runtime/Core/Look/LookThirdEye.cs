using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Third Eye as it waits for Malik in the prologue: a hanging storm crystal that turns slowly, with four small
    /// crystals circling it, one of each family. It keeps its light after dark without burning out to a white block.
    /// </summary>
    public sealed class LookThirdEye : MonoBehaviour
    {
        private static readonly string[] Styles = { "ember", "storm", "void", "glass" };
        private static readonly string[] Parts = { "crown_ember", "crown_storm", "crown_void", "crown_glass" };

        private readonly Transform[] _small = new Transform[4];
        private Transform _heart;
        private float _height, _t;

        /// <summary>Hangs the relic on a root that stands on the ground (false: the parts are not here, keep the plain crystal).</summary>
        public static bool Dress(GameObject root, float height)
        {
            if (root == null || !LookKit.On) return false;
            for (int i = 0; i < Parts.Length; i++) if (!LookKit.Has(Parts[i])) return false;
            LookThirdEye eye = root.AddComponent<LookThirdEye>();
            eye._height = Mathf.Max(0.4f, height);
            eye._heart = Hang(root.transform, 1, eye._height * 0.92f);
            for (int i = 0; i < 4; i++) eye._small[i] = Hang(root.transform, i, eye._height * 0.24f);
            eye.Place();
            return true;
        }

        private static Transform Hang(Transform root, int family, float size)
        {
            LookPart part = LookKit.Get(Parts[family]);
            GameObject g = new GameObject("Third Eye " + Styles[family]);
            g.transform.SetParent(root, false);
            g.transform.localScale = Vector3.one * size;
            g.AddComponent<MeshFilter>().sharedMesh = part.Levels[0];
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = LookMats.FightSurface(Parts[family], slots[i], Styles[family]);
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            return g.transform;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            Place();
        }

        private void Place()
        {
            // The parts stand on their lowest point.
            float bob = Mathf.Sin(_t * 1.3f) * 0.05f, middle = _height * 0.56f + bob;
            _heart.localPosition = Vector3.up * (_height * 0.22f + bob);
            _heart.localRotation = Quaternion.Euler(0f, _t * 22f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float a = _t * 0.7f + i * Mathf.PI * 0.5f;
                _small[i].localPosition = new Vector3(Mathf.Cos(a) * _height * 0.46f, middle + Mathf.Sin(_t * 1.1f + i * 1.7f) * _height * 0.16f, Mathf.Sin(a) * _height * 0.46f);
                _small[i].localRotation = Quaternion.Euler(12f, -a * Mathf.Rad2Deg, 8f);
            }
        }
    }
}
