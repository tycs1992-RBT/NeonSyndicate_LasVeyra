using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The floor round a breach, one for each family: a thin sheet laid over the land that is really there (one ray for
    /// each corner, once), drawn in one call with one small pattern picture made in code. Look only, nothing is solid.
    /// Without its shader nothing is laid and the land stays as it is today.
    /// </summary>
    public static class BreachFloor
    {
        /// <summary>The file of the shader under a Resources folder.</summary>
        public const string ShaderFile = "Look/Shaders/NeonBreachFloorURP";

        private static Texture2D _pattern;
        private static Shader _shader;
        private static bool _looked, _warned;

        /// <summary>Forgets the picture and the shader. Call it from a reset hub.</summary>
        public static void ResetStatics()
        {
            _pattern = null;
            _shader = null;
            _looked = false;
            _warned = false;
        }

        /// <summary>Lays the floor of a family (0 Ember, 1 Storm, 2 Void, 3 Glass) round a foot point. Returns null when it cannot.</summary>
        public static GameObject Lay(Transform parent, Vector3 foot, int family, int seed) { return Lay(parent, foot, family, seed, BreachFloorRules.Radius, 0f); }

        /// <summary>The same with its reach in metres, lifted off the land (a plate stands under it).</summary>
        public static GameObject Lay(Transform parent, Vector3 foot, int family, int seed, float reach, float lift)
        {
            try
            {
                if (!_looked)
                {
                    _looked = true;
                    _shader = Resources.Load<Shader>(ShaderFile);
                    if (_shader != null && !_shader.isSupported) _shader = null;
                }
                if (_shader == null)
                {
                    if (!_warned) Log.Warn("BreachFloor: the shader " + ShaderFile + " is missing, breaches keep the plain land.");
                    _warned = true;
                    return null;
                }
                if (_pattern == null)
                {
                    _pattern = new Texture2D(BreachFloorRules.Size, BreachFloorRules.Size, TextureFormat.RGBA32, true, true) { name = "Breach floor pattern", wrapMode = TextureWrapMode.Repeat };
                    // only the full size picture is painted here, Unity makes the smaller ones itself
                    _pattern.SetPixelData(BreachFloorRules.Pattern(), 0);
                    _pattern.Apply(true, true);
                }
                GameObject go = new GameObject("Breach floor");
                if (parent != null) go.transform.SetParent(parent, false);
                go.transform.position = foot;
                go.transform.rotation = Quaternion.identity;
                Material mat = new Material(_shader) { name = "Breach floor" };
                mat.SetTexture("_Pat", _pattern);
                mat.SetVector("_Fl", new Vector4(reach, Mathf.Clamp(family, 0, 3), (seed % 17) * 1.37f, 0f));
                mat.SetVector("_Mid", new Vector4(foot.x, foot.y, foot.z, 0f));
                go.AddComponent<MeshFilter>().sharedMesh = Sheet(foot, reach / BreachFloorRules.Radius, lift);
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }
            catch (System.Exception e)
            {
                Log.Exception("BreachFloor could not be laid", e);
                return null;
            }
        }

        private static Mesh Sheet(Vector3 foot, float size, float lift)
        {
            int rings = BreachFloorRules.Rings, spokes = BreachFloorRules.Spokes;
            List<Vector3> points = new List<Vector3>(rings * spokes + 1);
            List<int> corners = new List<int>(rings * spokes * 6);
            points.Add(new Vector3(0f, Drop(foot, 0f, 0f) + lift, 0f));
            for (int ring = 1; ring <= rings; ring++)
            {
                float far = BreachFloorRules.RingAt(ring) * size;
                for (int s = 0; s < spokes; s++)
                {
                    float a = s * Mathf.PI * 2f / spokes, x = Mathf.Sin(a) * far, z = Mathf.Cos(a) * far;
                    points.Add(new Vector3(x, Drop(foot, x, z) + lift, z));
                }
            }
            for (int s = 0; s < spokes; s++)
            {
                int next = (s + 1) % spokes;
                corners.Add(0); corners.Add(1 + s); corners.Add(1 + next);
                for (int ring = 1; ring < rings; ring++)
                {
                    int a = 1 + (ring - 1) * spokes + s, b = 1 + (ring - 1) * spokes + next, c = a + spokes, d = b + spokes;
                    corners.Add(a); corners.Add(c); corners.Add(d);
                    corners.Add(a); corners.Add(d); corners.Add(b);
                }
            }
            Mesh m = new Mesh { name = "Breach floor" };
            m.SetVertices(points);
            m.SetTriangles(corners, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static float Drop(Vector3 foot, float x, float z)
        {
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(foot.x + x, foot.y + 3f, foot.z + z), Vector3.down, out hit, 8f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return hit.point.y - foot.y + BreachFloorRules.Above;
            return BreachFloorRules.Above;
        }
    }
}
