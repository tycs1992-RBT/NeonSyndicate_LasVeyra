using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The ward over the home yard while an attack runs: a soft dome of pale hexagons with a bright line where it meets the
    /// ground. It brightens where hits land, turns from blue to red as it weakens, and bursts when it falls. It has no
    /// collider: everyone walks through it, only its numbers matter.
    /// </summary>
    public sealed class HearthDome : MonoBehaviour
    {
        /// <summary>Wide enough to stand over the corners of the walls.</summary>
        public const float Radius = 21.8f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int TintId = Shader.PropertyToID("_TintColor");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        private MeshRenderer _renderer;
        private Material _material;
        private Mesh _mesh;
        private float _up, _hit, _share = 1f, _shown = 1f;
        private bool _want;

        /// <summary>Builds the dome, hidden, over a point on the ground.</summary>
        public static HearthDome Create(Transform parent, Vector3 center)
        {
            GameObject go = new GameObject("Home ward dome");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            HearthDome d = go.AddComponent<HearthDome>();
            d.Build();
            return d;
        }

        private void Build()
        {
            _mesh = Shell();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            Shader glass = LookMats.On ? Resources.Load<Shader>("Look/Shaders/LookGlass") : null;
            if (glass != null && glass.isSupported)
            {
                _material = new Material(glass) { name = "Home ward dome" };
                _material.SetFloat("_Cells", 2.3f);
            }
            else _material = new Material(Mats.Marker(new Color(0.55f, 0.8f, 1f, 0.1f))) { name = "Home ward dome" };
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        /// <summary>Raises or lowers the dome over about a second.</summary>
        public void Show(bool on)
        {
            _want = on;
            if (on) _share = _shown = 1f;
        }

        /// <summary>The ward's strength, 0 to 1 (its colour follows).</summary>
        public void Set(float share)
        {
            _share = Mathf.Clamp01(share);
        }

        /// <summary>A hit makes the whole shell flare for a moment, harder hits brighter.</summary>
        public void Hit(float power)
        {
            _hit = Mathf.Max(_hit, Mathf.Clamp01(power));
        }

        /// <summary>The ward falls: gone at once (the caller plays the burst).</summary>
        public void Break()
        {
            _want = false;
            _up = 0f;
            _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            _up = Mathf.MoveTowards(_up, _want ? 1f : 0f, dt * (_want ? 0.8f : 1.2f));
            bool see = _up > 0.001f;
            if (_renderer.enabled != see) _renderer.enabled = see;
            if (!see) return;
            _hit = Mathf.MoveTowards(_hit, 0f, dt * 2.2f);
            _shown = Mathf.MoveTowards(_shown, _share, dt * 0.6f);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            // Below a third it breathes red, so its state reads without looking at the bar.
            float danger = Mathf.Clamp01((0.36f - _shown) / 0.2f), breath = calm ? 0f : danger * (0.5f + 0.5f * Mathf.Sin(Time.time * 5f));
            Color c = Color.Lerp(new Color(0.42f, 0.74f, 1f), new Color(1f, 0.30f, 0.34f), Mathf.Clamp01((0.85f - _shown) / 0.65f));
            c.a = _up * (0.115f + 0.045f * breath + (calm ? 0.05f : 0.15f) * _hit);
            if (_material.HasProperty(BaseColorId)) _material.SetColor(BaseColorId, c);
            if (_material.HasProperty(ColorId)) _material.SetColor(ColorId, c);
            if (_material.HasProperty(TintId)) _material.SetColor(TintId, c);
            if (_material.HasProperty(StrengthId)) _material.SetFloat(StrengthId, 1.7f + 1.6f * _hit);
            float grow = 1f - (1f - _up) * (1f - _up);
            transform.localScale = new Vector3(1f, Mathf.Max(0.02f, grow), 1f);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>Half a ball. The picture coordinates grow evenly from the top, so the hexagons keep one size and have no seam.</summary>
        private static Mesh Shell()
        {
            float[] heights = { 0f, 1.1f, 3f, 7f, 13f, 20f, 28f, 37f, 47f, 57f, 67f, 76f, 84f, 90f };
            float[] rims = { 0.72f, 0.34f, 0.10f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };
            const int around = 64;
            int rows = heights.Length, n = 0;
            Vector3[] p = new Vector3[rows * (around + 1)], normals = new Vector3[p.Length];
            Vector2[] uv = new Vector2[p.Length];
            Color[] c = new Color[p.Length];
            for (int r = 0; r < rows; r++)
            {
                float up = heights[r] * Mathf.Deg2Rad, away = (90f - heights[r]) * Mathf.Deg2Rad * Radius;
                for (int a = 0; a <= around; a++, n++)
                {
                    float t = a * Mathf.PI * 2f / around, cos = Mathf.Cos(t), sin = Mathf.Sin(t);
                    normals[n] = new Vector3(cos * Mathf.Cos(up), Mathf.Sin(up), sin * Mathf.Cos(up));
                    p[n] = normals[n] * Radius;
                    uv[n] = new Vector2(cos * away, sin * away);
                    c[n] = new Color(rims[r], 0f, 0f, 1f);
                }
            }
            int[] tri = new int[(rows - 1) * around * 6];
            int k = 0;
            for (int r = 0; r < rows - 1; r++)
                for (int a = 0; a < around; a++)
                {
                    int i = r * (around + 1) + a, j = i + around + 1;
                    tri[k++] = i; tri[k++] = j; tri[k++] = i + 1;
                    tri[k++] = i + 1; tri[k++] = j; tri[k++] = j + 1;
                }
            Mesh m = new Mesh { name = "Home ward dome" };
            m.vertices = p;
            m.normals = normals;
            m.uv = uv;
            m.colors = c;
            m.triangles = tri;
            m.RecalculateBounds();
            return m;
        }
    }
}
