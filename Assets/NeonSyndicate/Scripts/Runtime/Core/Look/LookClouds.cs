using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The tiling cloud map the Look sky reads, built once on worker threads: puffy cloud height (red), fine billows that
    /// eat the edges (green), wind-drawn wisps (blue) and a broad pattern of open and covered sky (alpha). Pure noise.
    /// </summary>
    public static class LookClouds
    {
        public const int Size = 1024;

        private static Texture2D _map;

        public static void ResetStatics() { _map = null; }

        /// <summary>Builds the map if needed and binds it for the sky shader.</summary>
        public static void Ensure()
        {
            if (_map == null)
            {
                Color32[] px = Build(Size);
                _map = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true);
                _map.name = "Look clouds";
                _map.wrapMode = TextureWrapMode.Repeat;
                _map.filterMode = FilterMode.Trilinear;
                _map.SetPixels32(px);
                _map.Apply(true, true);
            }
            Shader.SetGlobalTexture("_LookClouds", _map);
        }

        /// <summary>The map as pixels (pure, so it can be tested or previewed without a graphics card).</summary>
        public static Color32[] Build(int n)
        {
            Color32[] px = new Color32[n * n];
            Parallel.For(0, n, y =>
            {
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float p = 0f, k = 0.5f, sum = 0f;
                    for (int o = 0; o < 6; o++) { p += Gradient(u, v, 5 << o, 11 + o) * k; sum += k; k *= 0.52f; }
                    p = Mathf.Clamp01(p / sum * 1.55f + 0.5f);
                    float w = Cells(u, v, 9, 71) * 0.6f + Cells(u, v, 19, 72) * 0.27f + Cells(u, v, 41, 73) * 0.13f;
                    float puffy = Mathf.Clamp01((p - (w - 1f) * 0.55f - 0.30f) / 0.95f);
                    float fine = Cells(u, v, 37, 81) * 0.55f + Cells(u, v, 79, 82) * 0.30f + Cells(u, v, 157, 83) * 0.15f;
                    float bx = u + Gradient(u, v, 4, 91) * 0.09f, by = v + Gradient(u, v, 5, 92) * 0.07f;
                    float wisp = 0f; k = 0.5f; sum = 0f;
                    for (int o = 0; o < 5; o++) { wisp += (1f - Mathf.Abs(Stretched(bx, by, 3 << o, 9 << o, 101 + o)) * 2.1f) * k; sum += k; k *= 0.55f; }
                    wisp = Mathf.Clamp01((wisp / sum - 0.42f) * 2.1f);
                    float broad = Mathf.Clamp01(Gradient(u, v, 3, 121) * 0.9f + Gradient(u, v, 7, 122) * 0.4f + 0.5f);
                    px[y * n + x] = new Color32(B(puffy), B(fine), B(wisp), B(broad));
                }
            });
            return px;
        }

        private static byte B(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255); }

        private static uint Hash(int x, int y, int seed)
        {
            uint h = unchecked((uint)(x * 374761393 + y * 668265263 + seed * 1274126177));
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return h ^ (h >> 16);
        }

        private static int Wrap(int i, int n) { return ((i % n) + n) % n; }

        private static float Corner(int xi, int yi, int cx, int cy, int seed, float dx, float dy)
        {
            float a = (Hash(Wrap(xi, cx), Wrap(yi, cy), seed) & 0xffff) / 65535f * Mathf.PI * 2f;
            return Mathf.Cos(a) * dx + Mathf.Sin(a) * dy;
        }

        private static float Gradient(float u, float v, int cells, int seed) { return Stretched(u, v, cells, cells, seed); }

        /// <summary>Tiling gradient noise, about -0.7 to 0.7, with its own cell count each way.</summary>
        private static float Stretched(float u, float v, int cx, int cy, int seed)
        {
            float x = u * cx, y = v * cy;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Mathf.Lerp(Corner(xi, yi, cx, cy, seed, fx, fy), Corner(xi + 1, yi, cx, cy, seed, fx - 1f, fy), sx);
            float b = Mathf.Lerp(Corner(xi, yi + 1, cx, cy, seed, fx, fy - 1f), Corner(xi + 1, yi + 1, cx, cy, seed, fx - 1f, fy - 1f), sx);
            return Mathf.Lerp(a, b, sy);
        }

        /// <summary>Tiling rounded cells: 1 in the middle of a billow, 0 in the creases between them.</summary>
        private static float Cells(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells, best = 9f;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    uint h = Hash(Wrap(xi + i, cells), Wrap(yi + j, cells), seed);
                    float dx = xi + i + (h & 0xff) / 255f - x, dy = yi + j + ((h >> 8) & 0xff) / 255f - y;
                    float d = dx * dx + dy * dy;
                    if (d < best) best = d;
                }
            return 1f - Mathf.Clamp01(Mathf.Sqrt(best));
        }
    }
}
