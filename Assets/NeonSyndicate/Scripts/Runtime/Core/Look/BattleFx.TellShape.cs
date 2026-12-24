using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain maths of a sign on the ground, shared by the mesh (BattleFx.TellBuild.cs), the shader (LookTell.shader)
    /// and the proof renderer (tools/look/blender/tell_show.py): where the edge of a line, a ring or a cone runs, how far
    /// inside it a point lies, how wide the patterned band is and when the edge snaps. Everything is in metres on the
    /// ground, x to the right and z ahead of the start of the sign. A is the length of a line, the radius of a ring or the
    /// reach of a cone; b is the width of a line or the half angle of a cone in degrees. No engine calls.
    /// </summary>
    public static class TellShape
    {
        /// <summary>The edge line is this wide, and the mesh reaches this far past it for the dark side.</summary>
        public const float EdgeWidth = 0.07f, Margin = 0.06f;

        /// <summary>The edge snaps in this last part of the count, in seconds.</summary>
        public const float SnapSeconds = 0.15f;

        /// <summary>The tallest raised piece of any family, in metres.</summary>
        public const float Tallest = 0.12f;

        /// <summary>The spacing of the standing sparks of Storm and of the frost ferns of Glass along the edge.</summary>
        public const float NodeCell = 0.8f, FernCell = 0.5f;

        /// <summary>The first row of Void slabs: from and to (metres inside the edge), length along the edge, gap, lift.</summary>
        public const float SlabFrom = 0.10f, SlabTo = 0.62f, SlabCell = 0.75f, SlabGap = 0.03f, SlabLift = 0.09f;

        /// <summary>How many pieces the edge of a shape has: four sides of a line, one circle, the arc and two sides of a cone.</summary>
        public static int Pieces(int shape)
        {
            return shape == BattleFxMath.Line ? 4 : shape == BattleFxMath.Ring ? 1 : 3;
        }

        /// <summary>The number the shader adds to s on a piece, so that two pieces never share a pattern.</summary>
        public static float PieceOffset(int shape, int piece)
        {
            if (shape == BattleFxMath.Ring) return 0f;
            if (shape == BattleFxMath.Line) return piece == 0 ? 0f : piece == 1 ? 97.3f : piece == 2 ? 211.7f : 331.1f;
            return piece == 0 ? 0f : piece == 1 ? 97.3f : 211.7f;
        }

        /// <summary>The length of a piece of the edge in metres.</summary>
        public static float PieceLength(int shape, int piece, float a, float b)
        {
            if (shape == BattleFxMath.Ring) return 2f * Mathf.PI * a;
            if (shape == BattleFxMath.Line) return piece < 2 ? a : b;
            return piece == 0 ? 2f * b * Mathf.Deg2Rad * a : a;
        }

        /// <summary>
        /// A point on a piece of the edge, s metres along it, with the direction that points into the sign (nx, nz) and
        /// the direction along the edge (tx, tz).
        /// </summary>
        public static void EdgeAt(int shape, int piece, float s, float a, float b, out float x, out float z, out float nx, out float nz, out float tx, out float tz)
        {
            if (shape == BattleFxMath.Ring)
            {
                float th = s / a - Mathf.PI, sn = Mathf.Sin(th), cs = Mathf.Cos(th);
                x = a * sn; z = a * cs; nx = -sn; nz = -cs; tx = cs; tz = -sn;
                return;
            }
            if (shape == BattleFxMath.Line)
            {
                float h = b * 0.5f;
                if (piece == 0) { x = -h; z = s; nx = 1f; nz = 0f; tx = 0f; tz = 1f; }
                else if (piece == 1) { x = h; z = s; nx = -1f; nz = 0f; tx = 0f; tz = 1f; }
                else if (piece == 2) { x = s - h; z = a; nx = 0f; nz = -1f; tx = 1f; tz = 0f; }
                else { x = s - h; z = 0f; nx = 0f; nz = 1f; tx = 1f; tz = 0f; }
                return;
            }
            float half = b * Mathf.Deg2Rad;
            if (piece == 0)
            {
                float phi = s / a - half, sn = Mathf.Sin(phi), cs = Mathf.Cos(phi);
                x = a * sn; z = a * cs; nx = -sn; nz = -cs; tx = cs; tz = -sn;
                return;
            }
            float sign = piece == 1 ? 1f : -1f, dx = Mathf.Sin(sign * half), dz = Mathf.Cos(sign * half);
            x = dx * s; z = dz * s; nx = -sign * dz; nz = sign * dx; tx = dx; tz = dz;
        }

        /// <summary>
        /// Where a point lies in its sign: q metres inside the edge (negative outside), s metres along the nearest piece
        /// of the edge (with the offset of that piece), u from the start (0) to where it lands (1).
        /// </summary>
        public static void Edge(int shape, float x, float z, float a, float b, out float q, out float s, out float u)
        {
            if (shape == BattleFxMath.Line)
            {
                float h = b * 0.5f;
                q = x + h; s = z;
                if (h - x < q) { q = h - x; s = z + 97.3f; }
                if (a - z < q) { q = a - z; s = x + h + 211.7f; }
                if (z < q) { q = z; s = x + h + 331.1f; }
                u = z / Mathf.Max(0.0001f, a);
                return;
            }
            float r = Mathf.Sqrt(x * x + z * z);
            u = r / Mathf.Max(0.0001f, a);
            if (shape == BattleFxMath.Ring)
            {
                q = a - r;
                s = (Mathf.Atan2(x, z) + Mathf.PI) * a;
                return;
            }
            float half = b * Mathf.Deg2Rad, phi = Mathf.Atan2(x, z);
            float w = Mathf.Clamp(half - Mathf.Abs(phi), -Mathf.PI * 0.5f, Mathf.PI * 0.5f);
            q = a - r;
            s = (phi + half) * a;
            float side = r * Mathf.Sin(w);
            if (side < q) { q = side; s = r * Mathf.Cos(w) + (phi > 0f ? 97.3f : 211.7f); }
        }

        /// <summary>The u and v of BattleFxMath.Point for a point in metres (the other way round), for reading the ground grid.</summary>
        public static void Uv(int shape, float x, float z, float a, float b, out float u, out float v)
        {
            if (shape == BattleFxMath.Line)
            {
                u = Mathf.Clamp01(z / Mathf.Max(0.0001f, a));
                v = Mathf.Clamp01(x / Mathf.Max(0.0001f, b) + 0.5f);
                return;
            }
            u = Mathf.Clamp01(Mathf.Sqrt(x * x + z * z) / Mathf.Max(0.0001f, a));
            float phi = Mathf.Atan2(x, z);
            if (shape == BattleFxMath.Ring) v = Mathf.Repeat(phi / (2f * Mathf.PI), 1f);
            else v = Mathf.Clamp01(phi / (2f * Mathf.Max(0.01f, b) * Mathf.Deg2Rad) + 0.5f);
        }

        /// <summary>The farthest any point of a sign lies from its edge: half the width of a line, the radius of a ring, the circle that fits a cone.</summary>
        public static float Inner(int shape, float a, float b)
        {
            if (shape == BattleFxMath.Line) return Mathf.Min(b * 0.5f, a * 0.5f);
            if (shape == BattleFxMath.Ring) return a;
            float k = Mathf.Sin(Mathf.Min(b * Mathf.Deg2Rad, Mathf.PI * 0.5f));
            return a * k / (1f + k);
        }

        /// <summary>
        /// How wide the band along the edge is that carries the pattern at full strength, in metres. Beyond it the pattern
        /// thins out to a quarter, so the middle of a big sign stays calm and bodies in it are read.
        /// </summary>
        public static float Band(float inner)
        {
            return Mathf.Clamp(0.45f * inner, 0.35f, 1.6f);
        }

        /// <summary>How strong the pattern is q metres inside the edge (1 along the edge, 0.25 in the calm middle).</summary>
        public static float Weight(float q, float band)
        {
            float t = Mathf.Clamp01((q - 0.6f * band) / (0.8f * band));
            return 1f - 0.75f * t * t * (3f - 2f * t);
        }

        /// <summary>How hard the edge snaps (0 to 1) with this many seconds left: nothing until the last 0.15 s, then fast.</summary>
        public static float Snap(float secondsLeft)
        {
            if (secondsLeft >= SnapSeconds) return 0f;
            return Mathf.Sqrt(Mathf.Clamp01(1f - secondsLeft / SnapSeconds));
        }

        /// <summary>The length of a cell along a piece: around a ring the cells are fitted so no half cell is left at the seam.</summary>
        public static float Cell(int shape, float a, float cell)
        {
            if (shape != BattleFxMath.Ring) return cell;
            float per = 2f * Mathf.PI * a;
            return per / Mathf.Max(1f, Mathf.Round(per / cell));
        }

        /// <summary>How much smaller the Void slabs of a small sign are (0.45 to 1).</summary>
        public static float SlabScale(float band)
        {
            return Mathf.Clamp(band / 1.2f, 0.45f, 1f);
        }

        /// <summary>Where the standing spark of a cell of the Storm lattice stands, in metres. The shader uses the same rule.</summary>
        public static void Node(int cx, int cz, out float x, out float z)
        {
            x = (cx + 0.5f + 0.3f * Mathf.Sin(cx * 2.4f + cz * 1.7f)) * NodeCell;
            z = (cz + 0.5f + 0.3f * Mathf.Cos(cx * 1.3f - cz * 2.9f)) * NodeCell;
        }

        /// <summary>Where the stem of a frost fern (and its splinter) stands along the edge, in the s of the shader.</summary>
        public static float Fern(int cell, float size)
        {
            return (cell + 0.5f + 0.3f * Mathf.Sin(cell * 7.3f)) * size;
        }
    }
}
