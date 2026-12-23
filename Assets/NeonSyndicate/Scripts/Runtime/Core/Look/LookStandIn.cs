using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A note a shape leaves in its MeshBuilder: "from Medium up, draw this Blender part here instead of my vertices V0 to
    /// V1". Collision keeps the old vertices unless the drawn part brings its own solid (LookSolidRules). Pure data and maths.
    /// </summary>
    public struct LookStandIn
    {
        public int V0, V1;
        /// <summary>A kit part, a family of parts (rock, solo, tree...) or "-" to leave the range out once its tree is drawn.</summary>
        public string Part;
        /// <summary>A style, or null to choose it from the place and the material.</summary>
        public string Style;
        public Matrix4x4 M;

        /// <summary>A placement turned about the vertical axis.</summary>
        public static Matrix4x4 Frame(Vector3 at, float yaw, Vector3 scale)
        {
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return Axes(at, new Vector3(c, 0f, -s) * scale.x, new Vector3(0f, scale.y, 0f), new Vector3(s, 0f, c) * scale.z);
        }

        public static Matrix4x4 Frame(Vector3 at, Quaternion q, Vector3 scale)
        {
            return Axes(at, q * new Vector3(scale.x, 0f, 0f), q * new Vector3(0f, scale.y, 0f), q * new Vector3(0f, 0f, scale.z));
        }

        /// <summary>A placement from its three axes, for sloped rails and leaning crystals.</summary>
        public static Matrix4x4 Axes(Vector3 at, Vector3 x, Vector3 y, Vector3 z)
        {
            Matrix4x4 m = new Matrix4x4();
            m.m00 = x.x; m.m10 = x.y; m.m20 = x.z;
            m.m01 = y.x; m.m11 = y.y; m.m21 = y.z;
            m.m02 = z.x; m.m12 = z.y; m.m22 = z.z;
            m.m03 = at.x; m.m13 = at.y; m.m23 = at.z; m.m33 = 1f;
            return m;
        }
    }
}
