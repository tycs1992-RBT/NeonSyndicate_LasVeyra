using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The ground of the lots in the open land, with an edge that runs out into the sand instead of a drawn line.</summary>
    public sealed partial class CityBuilder
    {
        /// <summary>How far the ragged edge reaches to both sides of the lot's own line.</summary>
        private const float PadEdge = 3f;

        /// <summary>Lays the lot's ground as a thin blended skin. False where the plain sheet has to do (look off, an opening in the ground).</summary>
        private bool SoftPad(Material ground, RectF area, float y)
        {
            Material soft = LookMats.On ? WildsMaterials.SkinFrom(ground) : null;
            if (soft == null || area.Width < PadEdge * 4f || area.Depth < PadEdge * 4f) return false;
            if (WorldApertures.Any && WorldApertures.Overlaps(area.Inset(-PadEdge))) return false;
            _noShadow.Add(soft);
            MeshBuilder m = Get(new Vector3((area.X0 + area.X1) * 0.5f, 0f, (area.Z0 + area.Z1) * 0.5f), soft, 5f);
            float own = (MathUtil.Hash((int)area.X0, (int)area.Z0) & 1023) / 1023f;
            Vector2 full = new Vector2(1f, own), rim = new Vector2(0f, own);
            // The four corners of the part that is all ground, counted against the clock from the south west.
            Vector3[] c =
            {
                new Vector3(area.X0 + PadEdge, y, area.Z0 + PadEdge), new Vector3(area.X1 - PadEdge, y, area.Z0 + PadEdge),
                new Vector3(area.X1 - PadEdge, y, area.Z1 - PadEdge), new Vector3(area.X0 + PadEdge, y, area.Z1 - PadEdge)
            };
            Vector3[] away = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            Up(m, c[0], c[1], c[2], full, full, full);
            Up(m, c[0], c[2], c[3], full, full, full);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = c[i], b = c[(i + 1) % 4], a1 = a + away[i] * PadEdge * 2f, b1 = b + away[i] * PadEdge * 2f;
                Up(m, a, a1, b1, full, rim, rim);
                Up(m, a, b1, b, full, rim, full);
                // The round of the corner between this side and the next.
                Vector3 last = b1;
                for (int k = 1; k <= 5; k++)
                {
                    float t = k / 5f * Mathf.PI * 0.5f;
                    Vector3 next = b + (away[i] * Mathf.Cos(t) + away[(i + 1) % 4] * Mathf.Sin(t)) * PadEdge * 2f;
                    Up(m, b, last, next, full, rim, rim);
                    last = next;
                }
            }
            return true;
        }

        /// <summary>A flat triangle that looks up, whichever way round its corners come.</summary>
        private static void Up(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            if (Vector3.Cross(b - a, c - a).y >= 0f) m.Triangle(0, a, b, c, Vector3.up, ua, ub, uc);
            else m.Triangle(0, a, c, b, Vector3.up, ua, uc, ub);
        }
    }
}
