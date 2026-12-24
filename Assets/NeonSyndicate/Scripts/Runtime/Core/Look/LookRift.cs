using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the picture of a rift. The torn hole is one upright sheet with its own shader (LookRift), the pieces that
    /// circle it are real crystals. The game's own nodes stay: they pulse, circle and collapse as before.
    /// </summary>
    public static class LookRift
    {
        private const float HalfWidth = 1.9f, Height = 5.4f;
        private static Shader _shader;
        private static Mesh _sheet, _gem;
        private static Material _heart, _piece;
        private static int _count;

        public static void ResetStatics()
        {
            _shader = null;
            _sheet = null;
            _gem = null;
            _heart = null;
            _piece = null;
            _count = 0;
        }

        /// <summary>Gives a rift its new picture. False when the look is off or something is missing: the plain shapes stay.</summary>
        public static bool Dress(Transform tear, Transform core, List<Transform> shards)
        {
            if (!LookMats.On || tear == null || core == null) return false;
            if (_shader == null) _shader = LookMats.LoadShader("LookRift", "NeonSyndicate/Look Rift");
            if (_shader == null) return false;
            LookWorld.Ensure();
            Hide(tear);
            Material m = new Material(_shader);
            m.name = "Look rift";
            m.SetVector("_Half", new Vector4(HalfWidth, Height, 0f, 0f));
            m.SetFloat("_Seed", (_count++ % 9) * 0.37f);
            GameObject go = new GameObject("Look rift");
            go.transform.SetParent(tear, false);
            go.AddComponent<MeshFilter>().sharedMesh = Sheet();
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.AddComponent<LookOwnedMaterial>().Mine = m;
            if (_heart == null) _heart = Glass("Look rift heart", new Color(0.86f, 0.30f, 0.52f), new Color(0.30f, 0.02f, 0.12f), new Color(1.9f, 0.34f, 0.85f));
            if (_piece == null) _piece = Glass("Look rift piece", new Color(0.40f, 0.18f, 0.74f), new Color(0.07f, 0.02f, 0.18f), new Color(0.62f, 0.20f, 1.35f));
            Crystal(core, new Vector3(0.5f, 1.35f, 0.5f), _heart);
            for (int i = 0; i < shards.Count; i++) Crystal(shards[i], new Vector3(0.24f + 0.05f * (i % 3), 0.72f + 0.16f * (i % 4), 0.22f + 0.04f * (i % 2)), _piece);
            return true;
        }

        private static void Hide(Transform root)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        private static Material Glass(string name, Color body, Color deep, Color light)
        {
            Material m = LookMats.Crystal(name, body, deep, light, 0.12f);
            if (m != null) m.SetFloat("_Scale", 1.4f);
            return m;
        }

        /// <summary>Puts a crystal with two points in place of a node's own shape.</summary>
        private static void Crystal(Transform node, Vector3 size, Material mat)
        {
            if (node == null || mat == null) return;
            Hide(node);
            GameObject go = new GameObject("Look crystal");
            go.transform.SetParent(node, false);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = Gem();
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>One metre high, one wide: six uneven sides, a long point below and a short one above, hard edges.</summary>
        private static Mesh Gem()
        {
            if (_gem != null) return _gem;
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            float[] turn = { 0f, 52f, 118f, 178f, 246f, 303f }, wide = { 0.5f, 0.44f, 0.5f, 0.42f, 0.48f, 0.45f }, high = { 0.24f, 0.18f, 0.27f, 0.20f, 0.15f, 0.22f }, low = { -0.12f, -0.18f, -0.08f, -0.14f, -0.20f, -0.10f };
            Vector3 top = new Vector3(0.05f, 0.5f, -0.03f), foot = new Vector3(-0.03f, -0.5f, 0.02f);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                Vector3 a = Rim(turn[i], wide[i]), b = Rim(turn[j], wide[j]);
                Vector3 a1 = a + Vector3.up * high[i], b1 = b + Vector3.up * high[j], a0 = a * 0.92f + Vector3.up * low[i], b0 = b * 0.92f + Vector3.up * low[j];
                Face(v, n, t, a0, a1, b1);
                Face(v, n, t, a0, b1, b0);
                Face(v, n, t, a1, top, b1);
                Face(v, n, t, b0, foot, a0);
            }
            _gem = new Mesh();
            _gem.name = "Look rift crystal";
            _gem.SetVertices(v);
            _gem.SetNormals(n);
            _gem.SetTriangles(t, 0);
            _gem.RecalculateBounds();
            return _gem;
        }

        private static Vector3 Rim(float degrees, float r)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
        }

        /// <summary>A flat triangle whose front looks away from the middle.</summary>
        private static void Face(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 up = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(up, a + b + c) < 0f)
            {
                Vector3 k = b;
                b = c;
                c = k;
                up = -up;
            }
            int at = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            n.Add(up);
            n.Add(up);
            n.Add(up);
            t.Add(at);
            t.Add(at + 1);
            t.Add(at + 2);
        }

        private static Mesh Sheet()
        {
            if (_sheet != null) return _sheet;
            _sheet = new Mesh();
            _sheet.name = "Look rift sheet";
            _sheet.vertices = new[] { new Vector3(-HalfWidth, 0f, 0f), new Vector3(-HalfWidth, Height, 0f), new Vector3(HalfWidth, Height, 0f), new Vector3(HalfWidth, 0f, 0f) };
            _sheet.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            // It turns to the player in the shader, so its box is as deep as it is wide.
            _sheet.bounds = new Bounds(new Vector3(0f, Height * 0.5f, 0f), new Vector3(HalfWidth * 2f, Height, HalfWidth * 2f));
            return _sheet;
        }
    }
}
