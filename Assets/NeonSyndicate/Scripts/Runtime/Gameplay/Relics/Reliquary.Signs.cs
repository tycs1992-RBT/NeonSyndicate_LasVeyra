using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The great signs of the hall: on the dark slab behind each plinth the sign of its Artifact, two metres high, like a
    /// window of cut glass. It is a grey scratch until he owns the thing, then it stands there in the light of its family.
    /// One picture holds all twelve, so the whole wall is one draw.
    /// </summary>
    public sealed partial class ReliquaryView
    {
        private const int SignSize = 192, SignsWide = 4, SignsHigh = 3;
        private const float SignRadius = 8.95f, SignHeight = 2.9f, SignHalf = 1.02f;

        private Mesh _signs;
        private Renderer _signsR;

        /// <summary>Paints the twelve signs once (about 40 ms, while the hall is built) and hangs them on the wall.</summary>
        private void MakeSigns()
        {
            int wide = SignSize * SignsWide, high = SignSize * SignsHigh;
            Color32[] all = new Color32[wide * high];
            byte[] one = new byte[SignSize * SignSize * 4];
            IconPainter painter = new IconPainter();
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                painter.Paint(IconKind.Artifact, i, IconGlyphs.FamilyOf(IconKind.Artifact, i), SignSize, one, true);
                int x0 = i % SignsWide * SignSize, y0 = i / SignsWide * SignSize;
                for (int y = 0; y < SignSize; y++)
                    for (int x = 0; x < SignSize; x++)
                    {
                        int k = (y * SignSize + x) * 4;
                        all[(y0 + y) * wide + x0 + x] = new Color32(one[k], one[k + 1], one[k + 2], one[k + 3]);
                    }
            }
            Texture2D picture = Keep(new Texture2D(wide, high, TextureFormat.RGBA32, true, false) { name = "Reliquary signs", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 });
            picture.SetPixels32(all);
            picture.Apply(true, true);
            Material m = PowerFx.Laid(BattleFx.LightMat("Reliquary signs", Color.white, picture));
            if (m == null) return;
            Keep(m);
            _signs = Keep(new Mesh { name = "Reliquary signs" });
            _signsR = Shapes.MeshObject("Great signs", _signs, new[] { m }, transform, false).GetComponent<Renderer>();
        }

        /// <summary>Lights the signs of what he owns. The two half bays beside the door have no slab and no sign.</summary>
        private void ShowSigns()
        {
            if (_signs == null) return;
            List<Vector3> p = new List<Vector3>(40);
            List<Vector2> uv = new List<Vector2>(40);
            List<Color> c = new List<Color>(40);
            List<int> t = new List<int>(120);
            for (int i = 1; i < ReliquaryLayout.Count - 1; i++)
            {
                Vector3 mid = ReliquaryLayout.Polar(SignRadius, ReliquaryLayout.PlinthAngle(i), SignHeight), ahead = new Vector3(mid.x, 0f, mid.z).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, ahead) * SignHalf, up = Vector3.up * SignHalf;
                int n = p.Count;
                p.Add(mid - right - up); p.Add(mid + right - up); p.Add(mid + right + up); p.Add(mid - right + up);
                float u0 = i % SignsWide / (float)SignsWide, v0 = i / SignsWide / (float)SignsHigh, u1 = u0 + 1f / SignsWide, v1 = v0 + 1f / SignsHigh;
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u1, v0)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u0, v1));
                Color tone = (_owned >> i & 1) != 0 ? new Color(0.55f, 0.55f, 0.55f, 0.92f) : new Color(0.12f, 0.125f, 0.145f, 0.5f);
                for (int k = 0; k < 4; k++) c.Add(tone);
                t.Add(n); t.Add(n + 3); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 1);
            }
            _signs.Clear();
            _signs.SetVertices(p);
            _signs.SetUVs(0, uv);
            _signs.SetColors(c);
            _signs.SetTriangles(t, 0);
            _signs.RecalculateBounds();
        }
    }
}
