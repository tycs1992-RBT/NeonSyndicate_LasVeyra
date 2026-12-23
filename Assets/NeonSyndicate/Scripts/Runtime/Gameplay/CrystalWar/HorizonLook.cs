using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The burning disc around the Event Horizon's black core: streaks of violet light that wind inward, white hot at the
    /// inner edge and fading to nothing at the rim. Painted once by code and drawn on a flat square, in place of the plain
    /// bright disc of the older look.
    /// </summary>
    public static class HorizonLook
    {
        private const int Size = 192;

        private static Material _disc, _haze;
        private static Mesh _flat;

        public static void ResetStatics()
        {
            _disc = null;
            _haze = null;
            _flat = null;
        }

        /// <summary>The bright winding streaks.</summary>
        public static Material Disc { get { if (_disc == null) _disc = Mats.Additive("Event Horizon disc", new Color(1.9f, 1.9f, 1.9f, 1f), Paint(3, 1f)); return _disc; } }

        /// <summary>A wider, weaker layer that turns more slowly.</summary>
        public static Material Haze { get { if (_haze == null) _haze = Mats.Additive("Event Horizon haze", new Color(0.8f, 0.8f, 0.8f, 1f), Paint(8, 0.55f)); return _haze; } }

        /// <summary>A flat square of 1 m that is seen from above and from below.</summary>
        public static Mesh Flat
        {
            get
            {
                if (_flat != null) return _flat;
                _flat = new Mesh { name = "Event Horizon square" };
                _flat.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
                _flat.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                _flat.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
                _flat.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }, 0);
                _flat.RecalculateBounds();
                return _flat;
            }
        }

        private static Texture2D Paint(int seed, float hot)
        {
            Texture2D t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "Event Horizon light " + seed, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Color[] px = new Color[Size * Size];
            Color rim = new Color(0.16f, 0.05f, 0.50f), mid = new Color(0.55f, 0.18f, 1f), core = new Color(1f, 0.80f, 1f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size * 2f - 1f, v = (y + 0.5f) / Size * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
                    float light = 0f;
                    if (r > 0.24f && r < 1f)
                    {
                        // Streaks run along spirals: the angle is wound up more the closer it gets to the core.
                        float wound = Mathf.Atan2(v, u) + 5.2f * Mathf.Log(r);
                        float s = 0f, share = 0.55f;
                        for (int k = 0, waves = seed; k < 4; k++, waves = waves * 2 + 1)
                        {
                            s += share * (0.5f + 0.5f * Mathf.Sin(wound * waves + seed * 1.7f + k * 2.1f + 2.4f * Mathf.Sin(r * 9f + k)));
                            share *= 0.55f;
                        }
                        float inner = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 0.34f, r)), outer = Mathf.Pow(Mathf.Clamp01(1f - r), 1.35f);
                        light = Mathf.Clamp01(inner * outer * (0.22f + 1.5f * s * s) * 1.7f);
                    }
                    float heat = Mathf.Clamp01((0.62f - r) / 0.34f) * hot;
                    Color c = heat < 0.5f ? Color.Lerp(rim, mid, heat * 2f) : Color.Lerp(mid, core, heat * 2f - 1f);
                    px[y * Size + x] = new Color(c.r * light, c.g * light, c.b * light, light);
                }
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }
    }
}
