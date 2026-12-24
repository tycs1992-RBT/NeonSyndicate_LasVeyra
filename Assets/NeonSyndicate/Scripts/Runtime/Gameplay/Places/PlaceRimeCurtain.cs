using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ribbon of light over the frozen fall, seen from far: three curtains hang one behind the other and wave slowly. Each
    /// has a bright hem and fades upwards, with folds and fine rays that wander along it. One small mesh, moved only while a
    /// camera sees it.
    /// </summary>
    internal sealed class PlaceRimeCurtain : MonoBehaviour
    {
        private const int Bands = 3, Columns = 72, Rows = 4;
        private const float Wide = 58f;

        private static readonly Color High = new Color(0.36f, 0.30f, 1f);

        private Mesh _mesh;
        private Material _light;
        private MeshRenderer _look;
        private readonly Vector3[] _v = new Vector3[Bands * Columns * Rows];
        private readonly Color[] _c = new Color[Bands * Columns * Rows];
        private Color _tone = Color.white;
        private float _next;
        private bool _far;

        public Renderer Look { get { return _look; } }

        /// <summary>Hangs the curtain over a point of the parent. far: the still shape of the distance, which moves in slow steps.</summary>
        public static PlaceRimeCurtain Make(Transform parent, Vector3 at, bool far)
        {
            GameObject go = new GameObject("Rime curtain");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            PlaceRimeCurtain c = go.AddComponent<PlaceRimeCurtain>();
            c._far = far;
            c.Build();
            return c;
        }

        public void Tone(Color c)
        {
            _tone = c;
            _next = 0f;
            Fill(Time.time);
        }

        private void Build()
        {
            _light = PowerFx.Laid(BattleFx.LightMat("Rime curtain", new Color(1.5f, 1.5f, 1.5f, 1f), null));
            _mesh = new Mesh { name = "Rime curtain" };
            _mesh.MarkDynamic();
            int[] t = new int[Bands * (Columns - 1) * (Rows - 1) * 6];
            int n = 0;
            for (int b = 0; b < Bands; b++)
                for (int i = 0; i + 1 < Columns; i++)
                    for (int r = 0; r + 1 < Rows; r++)
                    {
                        int k = (b * Columns + i) * Rows + r, side = k + Rows;
                        t[n++] = k; t[n++] = k + 1; t[n++] = side + 1;
                        t[n++] = k; t[n++] = side + 1; t[n++] = side;
                    }
            _mesh.vertices = _v;
            _mesh.triangles = t;
            _look = Shapes.MeshObject("Curtain", _mesh, new[] { _light }, transform, false).GetComponent<MeshRenderer>();
            Fill(Time.time);
        }

        private void Update()
        {
            if (_look == null || Time.time < _next || !_look.isVisible) return;
            _next = Time.time + (_far ? 0.25f : 0.033f);
            Fill(Time.time);
        }

        private void Fill(float time)
        {
            if (_mesh == null) return;
            for (int b = 0; b < Bands; b++)
            {
                float own = b * 17.3f, wide = Wide * (1f - 0.13f * b);
                for (int i = 0; i < Columns; i++)
                {
                    float s = i / (float)(Columns - 1), x = (s - 0.5f) * wide;
                    float z = b * 3.4f + Mathf.Sin(s * 6.1f + own + time * 0.21f) * 3.6f + Mathf.Sin(s * 14.7f + own * 2f - time * 0.29f) * 1.2f;
                    float hem = -2.4f + Mathf.Sin(s * 4.3f + own + time * 0.15f) * 1.8f + Mathf.PerlinNoise(s * 11f + own, time * 0.10f) * 1.4f;
                    float tall = 7f + 8f * Mathf.PerlinNoise(s * 4.5f + own, 3f + time * 0.07f) - 1.4f * b;
                    float ends = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(s, 1f - s) * 5f));
                    float fold = 0.22f + 0.95f * Mathf.PerlinNoise(s * 7.5f + own, 9f + time * 0.17f);
                    float ray = 0.62f + 0.60f * Mathf.PerlinNoise(s * 38f + own, time * 0.45f);
                    float a = Mathf.Clamp01(ends * fold * ray) * (0.62f - 0.12f * b);
                    int k = (b * Columns + i) * Rows;
                    _v[k] = new Vector3(x, hem - 0.5f, z);
                    _v[k + 1] = new Vector3(x, hem + 0.5f, z);
                    _v[k + 2] = new Vector3(x, hem + tall * 0.42f, z + 0.3f);
                    _v[k + 3] = new Vector3(x, hem + tall, z + 0.7f);
                    Color mid = Color.Lerp(_tone, High, 0.35f), top = Color.Lerp(_tone, High, 0.8f);
                    _c[k] = new Color(_tone.r, _tone.g, _tone.b, 0f);
                    _c[k + 1] = new Color(_tone.r, _tone.g, _tone.b, a);
                    _c[k + 2] = new Color(mid.r, mid.g, mid.b, a * 0.45f);
                    _c[k + 3] = new Color(top.r, top.g, top.b, 0f);
                }
            }
            _mesh.vertices = _v;
            _mesh.colors = _c;
            _mesh.bounds = new Bounds(new Vector3(0f, 5f, 4f), new Vector3(Wide + 4f, 26f, 26f));
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_light != null) Destroy(_light);
        }
    }
}
