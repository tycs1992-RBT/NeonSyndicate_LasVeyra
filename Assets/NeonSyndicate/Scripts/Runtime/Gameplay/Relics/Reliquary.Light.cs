using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>The painted light of the hall: the pool each found Artifact stands in, the spark on the newest, the beam of the full hall.</summary>
    public sealed partial class ReliquaryView
    {
        /// <summary>
        /// A material for painted light. Laid over (not added), so a saturated colour stays that colour on pale stone and under
        /// a bright sky; both sides are drawn; it follows the eye of the camera at night.
        /// </summary>
        private Material Paint(string name, Color c, Texture2D tex, bool over)
        {
            Material m = BattleFx.LightMat(name, c, tex);
            if (m == null) return null;
            if (over && m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Off);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", 0.7f);
            return Keep(m);
        }

        private void MakeLight()
        {
            _paint = Keep(new Mesh { name = "Reliquary pools" });
            _paintR = Shapes.MeshObject("Pools", _paint, new[] { Paint("Reliquary pool light", Color.white, null, true) }, transform, false).GetComponent<Renderer>();

            // The spark: two crossed soft dots.
            Mesh star = Keep(new Mesh { name = "Reliquary spark" });
            List<Vector3> p = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int q = 0; q < 2; q++)
            {
                Vector3 side = q == 0 ? Vector3.right : Vector3.forward;
                int first = p.Count;
                p.Add((-side - Vector3.up) * 0.11f); p.Add((-side + Vector3.up) * 0.11f); p.Add((side + Vector3.up) * 0.11f); p.Add((side - Vector3.up) * 0.11f);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
                t.Add(first); t.Add(first + 1); t.Add(first + 2); t.Add(first); t.Add(first + 2); t.Add(first + 3);
            }
            star.SetVertices(p);
            star.SetUVs(0, uv);
            star.SetTriangles(t, 0);
            GameObject spark = Shapes.MeshObject("Spark", star, new[] { Paint("Reliquary spark", new Color(1f, 0.80f, 0.40f, 1f), Tex.SoftDot(), false) }, transform, false);
            _spark = spark.transform;
            _sparkR = spark.GetComponent<Renderer>();

            // The beam: four quarters in the four colours round a dark core, thin over the lamp, fading far above the roof.
            // Inside the hall it is only a thread: as broad as it was it stood in the middle of the room like a white post.
            float[] high = { 2.7f, 8f, 13f, 30f, 70f }, wide = { 0.025f, 0.05f, 0.50f, 0.95f, 1.3f }, strong = { 0.35f, 0.25f, 0.55f, 0.4f, 0f };
            Mesh beam = Keep(new Mesh { name = "Reliquary beam" });
            List<Vector3> bp = new List<Vector3>();
            List<Color> bc = new List<Color>();
            List<int> bt = new List<int>();
            const int steps = 5;
            for (int layer = 0; layer < 2; layer++)
            {
                for (int q = 0; q < 4; q++)
                {
                    Color c = layer == 0 ? Color.black : ArtifactLook.Light(q) * 1.1f;
                    int first = bp.Count;
                    for (int h = 0; h < high.Length; h++)
                    {
                        for (int a = 0; a <= steps; a++)
                        {
                            bp.Add(ReliquaryLayout.Polar(wide[h] * (layer == 0 ? 0.45f : 1f), q * 90f + a * 90f / steps, high[h]));
                            bc.Add(new Color(c.r, c.g, c.b, strong[h] * (layer == 0 ? 0.6f : 1f)));
                        }
                    }
                    for (int h = 0; h + 1 < high.Length; h++)
                    {
                        for (int a = 0; a < steps; a++)
                        {
                            int i0 = first + h * (steps + 1) + a, i1 = i0 + 1, i2 = i0 + steps + 1, i3 = i2 + 1;
                            bt.Add(i0); bt.Add(i2); bt.Add(i1); bt.Add(i1); bt.Add(i2); bt.Add(i3);
                        }
                    }
                }
            }
            beam.SetVertices(bp);
            beam.SetColors(bc);
            beam.SetTriangles(bt, 0);
            beam.RecalculateBounds();
            _beamR = Shapes.MeshObject("Beam", beam, new[] { Paint("Reliquary beam", Color.white, null, true) }, transform, false).GetComponent<Renderer>();
            _beamR.enabled = false;
        }

        /// <summary>Paints each found Artifact's own light again: a pool on the cap of its plinth and a glow on the dark wall behind it.</summary>
        private void ShowLight()
        {
            if (_paint == null) return;
            List<Vector3> p = new List<Vector3>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                if ((_owned >> i & 1) == 0) continue;
                Color light = ArtifactLook.Light(ArtifactLook.Family(i)) * 1.5f;
                float a = ReliquaryLayout.PlinthAngle(i);
                Vector3 foot = ReliquaryLayout.PlinthAt(i), outward = ReliquaryLayout.Polar(1f, a, 0f), along = new Vector3(-outward.z, 0f, outward.x);
                Fan(p, c, t, foot + Vector3.up * (ReliquaryLayout.PlinthTop + 0.006f), outward * 0.40f, along * 0.40f, light, 0.55f);
                // Plinths 0 and 11 stand beside the door and have no niche.
                if (i > 0 && i < 11) Fan(p, c, t, ReliquaryLayout.Polar(ReliquaryLayout.Radius + 0.25f, a, ReliquaryLayout.ArtifactHeight + 0.1f), along * 1.05f, Vector3.up * 1.3f, light, 0.45f);
            }
            _paint.Clear();
            if (p.Count > 0)
            {
                _paint.SetVertices(p);
                _paint.SetColors(c);
                _paint.SetTriangles(t, 0);
                _paint.RecalculateBounds();
            }
            if (_paintR != null) _paintR.enabled = p.Count > 0;
        }

        /// <summary>A soft round patch of light: full in the middle, nothing at the rim.</summary>
        private static void Fan(List<Vector3> p, List<Color> c, List<int> t, Vector3 mid, Vector3 u, Vector3 v, Color light, float strength)
        {
            const int n = 14;
            int first = p.Count;
            p.Add(mid);
            c.Add(new Color(light.r, light.g, light.b, strength));
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                p.Add(mid + u * Mathf.Cos(a) + v * Mathf.Sin(a));
                c.Add(new Color(light.r, light.g, light.b, 0f));
            }
            for (int i = 0; i < n; i++) { t.Add(first); t.Add(first + 1 + i); t.Add(first + 1 + (i + 1) % n); }
        }
    }
}
