using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The low hills on the freed lots. They stood on the lawn as square plates of another stone, cut into flat facets. Now they
    /// wear the ground around them, and this gives their slopes one soft light: corners that lie at the same place share a
    /// normal, and the rim looks straight up like the plain it meets. Pure mesh maths; the triangles themselves stay as they are,
    /// so what one sees and what one stands on remain the same.
    /// </summary>
    public static class LookHills
    {
        /// <summary>The height of the rim of every hill over the street level.</summary>
        public const float Rim = 0.018f;

        /// <summary>Softens the light over the slopes of one hill.</summary>
        public static void Soften(MeshBuilder hill)
        {
            if (hill == null) return;
            Dictionary<Vector3, Vector3> sum = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < hill.VertexCount; i++)
            {
                Vector3 n;
                sum.TryGetValue(hill.Vertices[i], out n);
                sum[hill.Vertices[i]] = n + hill.Normals[i];
            }
            for (int i = 0; i < hill.VertexCount; i++)
                hill.Normals[i] = hill.Vertices[i].y <= Rim + 0.001f ? Vector3.up : sum[hill.Vertices[i]].normalized;
        }
    }
}
