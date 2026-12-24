using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ribbon of light that a thrown weapon draws through the air: an arrow, a fan or a spear alone is a speck at ten
    /// metres, with its ribbon one sees the whole way from the hand to the target.
    /// </summary>
    public static partial class BattleFx
    {
        private const float FlightSeconds = 0.28f;
        private static readonly Material[] _flight = new Material[4];

        private static void ResetFlight() { for (int i = 0; i < _flight.Length; i++) _flight[i] = null; }

        /// <summary>The colour of the ribbon: deep, so that it stays a colour before a bright sky.</summary>
        private static Color FlightLight(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1.05f, 0.22f, 0.03f, 1f);
                case WarFamily.Storm: return new Color(0.02f, 0.46f, 0.42f, 1f);
                case WarFamily.Void: return new Color(0.42f, 0.09f, 0.95f, 1f);
                default: return new Color(0.03f, 0.26f, 0.85f, 1f);
            }
        }

        /// <summary>A trail for something thrown. It lies over the picture, and it fades out by itself once it stops drawing.</summary>
        internal static TrailRenderer Flight(Transform parent, WarFamily f, float width)
        {
            int i = (int)f & 3;
            if (_flight[i] == null)
            {
                Material line = LineMat;
                _flight[i] = PowerFx.Laid(LightMat("Flight ribbon " + f, FlightLight(f), line != null ? line.mainTexture as Texture2D : null));
            }
            GameObject go = new GameObject("Flight ribbon " + f);
            go.transform.SetParent(parent, false);
            TrailRenderer t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = _flight[i];
            t.time = FlightSeconds;
            t.minVertexDistance = 0.12f;
            t.startWidth = width;
            t.endWidth = width * 0.2f;
            t.startColor = new Color(1f, 1f, 1f, 0.95f);
            t.endColor = new Color(1f, 1f, 1f, 0f);
            t.numCornerVertices = 2;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.emitting = false;
            return t;
        }
    }
}
