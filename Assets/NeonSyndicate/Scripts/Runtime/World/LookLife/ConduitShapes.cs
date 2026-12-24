using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The geometry of the conduits inside one square of the city, ready to become one mesh.</summary>
    public sealed class ConduitMesh
    {
        /// <summary>The middle of the square; all points are measured from it.</summary>
        public Vector3 Origin;
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        /// <summary>x metres across, y metres along the flow, z what the face is (ConduitShapes.Pool and so on), w one extra number.</summary>
        public readonly List<Vector4> Uv = new List<Vector4>();
        /// <summary>The direction the light flows in the face.</summary>
        public readonly List<Vector3> Flow = new List<Vector3>();
        /// <summary>The colour of the family; alpha is a number per piece (a phase or a reach).</summary>
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Triangles = new List<int>();
        public int Runs, Roses, Risers;
    }

    /// <summary>
    /// Turns a conduit plan into shapes: carved stone lips with a low bed and a lit seam, stones that close and bridge the
    /// channel, round floor roses and slim risers with a crystal head. Pure maths. Every face looks up or outwards, because
    /// the game draws one side only, and nothing on the ground is higher than ConduitPlan.MostRise.
    /// </summary>
    public static class ConduitShapes
    {
        /// <summary>The size of a square of the city that becomes one mesh.</summary>
        public const float Chunk = 160f;
        /// <summary>What a face is, as the shader reads it from uv.z.</summary>
        public const float Pool = 0f, Stone = 1f, Bed = 2f, Rose = 3f, Crystal = 4f, Disc = 5f;
        /// <summary>A stone bridges the channel every so many metres.</summary>
        public const float ClampEvery = 9f, ClampLength = 0.42f;
        /// <summary>How far the pool of light reaches from the middle of a channel: toward the open ground and toward the kerb.</summary>
        public const float PoolIn = 1.05f, PoolOut = 0.45f;
        private const float Lip = ConduitPlan.Width * 0.5f, Slot = 0.095f, BedHalf = 0.085f, BedY = 0.010f, Skirt = 0.04f, Sink = -0.012f, PoolY = 0.004f;

        /// <summary>The colour of a family in a conduit: saturated, never white (linear values).</summary>
        public static Color Tint(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return new Color(1f, 0.40f, 0.05f);
                case WarFamily.Storm: return new Color(0.05f, 0.86f, 0.76f);
                case WarFamily.Void: return new Color(0.52f, 0.16f, 1f);
                default: return new Color(0.14f, 0.52f, 1f);
            }
        }

        /// <summary>All squares of a plan that hold something.</summary>
        public static List<ConduitMesh> Build(ConduitLayout plan)
        {
            Dictionary<long, ConduitMesh> byCell = new Dictionary<long, ConduitMesh>();
            List<ConduitMesh> all = new List<ConduitMesh>();
            if (plan == null) return all;
            foreach (ConduitRun run in plan.Runs) { ConduitMesh m = At(byCell, all, (run.A + run.B) * 0.5f); Run(m, run); m.Runs++; }
            foreach (ConduitRose rose in plan.Roses) { ConduitMesh m = At(byCell, all, rose.Centre); RoseShape(m, rose); m.Roses++; }
            foreach (ConduitRiser riser in plan.Risers) { ConduitMesh m = At(byCell, all, riser.Foot); RiserShape(m, riser); m.Risers++; }
            return all;
        }

        /// <summary>The triangles of a whole set of squares.</summary>
        public static int Triangles(List<ConduitMesh> meshes)
        {
            int n = 0;
            foreach (ConduitMesh m in meshes) n += m.Triangles.Count / 3;
            return n;
        }

        private static ConduitMesh At(Dictionary<long, ConduitMesh> byCell, List<ConduitMesh> all, Vector3 p)
        {
            int i = Mathf.FloorToInt(p.x / Chunk), j = Mathf.FloorToInt(p.z / Chunk);
            long key = ((long)(i + 4096) << 20) | (long)(j + 4096);
            ConduitMesh m;
            if (byCell.TryGetValue(key, out m)) return m;
            m = new ConduitMesh { Origin = new Vector3((i + 0.5f) * Chunk, 0f, (j + 0.5f) * Chunk) };
            byCell.Add(key, m);
            all.Add(m);
            return m;
        }

        // ------------------------------------------------------------------ small tools

        private struct Corner
        {
            public Vector3 P;
            public float U, V, W;
            public Corner(Vector3 p, float u, float v, float w) { P = p; U = u; V = v; W = w; }
        }

        /// <summary>One flat face of four corners (given round the face) that looks the way of the normal.</summary>
        private static void Quad(ConduitMesh m, Corner a, Corner b, Corner c, Corner d, Vector3 normal, float part, Vector3 flow, Color color)
        {
            int at = m.Vertices.Count;
            Put(m, a, normal, part, flow, color);
            Put(m, b, normal, part, flow, color);
            Put(m, c, normal, part, flow, color);
            Put(m, d, normal, part, flow, color);
            bool turn = Vector3.Dot(Vector3.Cross(b.P - a.P, c.P - a.P), normal) < 0f;
            m.Triangles.Add(at); m.Triangles.Add(turn ? at + 2 : at + 1); m.Triangles.Add(turn ? at + 1 : at + 2);
            m.Triangles.Add(at); m.Triangles.Add(turn ? at + 3 : at + 2); m.Triangles.Add(turn ? at + 2 : at + 3);
        }

        /// <summary>One flat triangle whose own plane gives the normal, turned to look away from a point inside the shape.</summary>
        private static void Facet(ConduitMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, float part, float extra, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            bool turn = Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f;
            if (turn) n = -n;
            int at = m.Vertices.Count;
            Put(m, new Corner(a, 0f, a.y, extra), n, part, Vector3.up, color);
            Put(m, new Corner(b, 0f, b.y, extra), n, part, Vector3.up, color);
            Put(m, new Corner(c, 0f, c.y, extra), n, part, Vector3.up, color);
            m.Triangles.Add(at); m.Triangles.Add(turn ? at + 2 : at + 1); m.Triangles.Add(turn ? at + 1 : at + 2);
        }

        private static void Put(ConduitMesh m, Corner c, Vector3 normal, float part, Vector3 flow, Color color)
        {
            m.Vertices.Add(c.P - m.Origin);
            m.Normals.Add(normal);
            m.Uv.Add(new Vector4(c.U, c.V, part, c.W));
            m.Flow.Add(flow);
            m.Colors.Add(color);
        }

        /// <summary>A block of stone from y0 to y1 above its centre point: the faces named in the mask (1 front, 2 back, 4 left, 8 right, 16 top, 32 bottom).</summary>
        private static void Block(ConduitMesh m, Vector3 centre, Vector3 right, Vector3 forward, float halfRight, float halfForward, float y0, float y1, int faces, float tone, Color color, float uAt)
        {
            Vector3 r = right * halfRight, f = forward * halfForward, lo = Vector3.up * y0, hi = Vector3.up * y1;
            Vector3 c = centre;
            float h = y1 - y0;
            if ((faces & 1) != 0) Quad(m, new Corner(c - r + f + lo, uAt - halfRight, y0, tone), new Corner(c + r + f + lo, uAt + halfRight, y0, tone), new Corner(c + r + f + hi, uAt + halfRight, y1, tone), new Corner(c - r + f + hi, uAt - halfRight, y1, tone), forward, Stone, Vector3.up, color);
            if ((faces & 2) != 0) Quad(m, new Corner(c - r - f + lo, uAt - halfRight, y0, tone), new Corner(c + r - f + lo, uAt + halfRight, y0, tone), new Corner(c + r - f + hi, uAt + halfRight, y1, tone), new Corner(c - r - f + hi, uAt - halfRight, y1, tone), -forward, Stone, Vector3.up, color);
            if ((faces & 4) != 0) Quad(m, new Corner(c - r - f + lo, uAt + halfRight, y0, tone), new Corner(c - r + f + lo, uAt + halfRight + 2f * halfForward, y0, tone), new Corner(c - r + f + hi, uAt + halfRight + 2f * halfForward, y1, tone), new Corner(c - r - f + hi, uAt + halfRight, y1, tone), -right, Stone, Vector3.up, color);
            if ((faces & 8) != 0) Quad(m, new Corner(c + r - f + lo, uAt + halfRight, y0, tone), new Corner(c + r + f + lo, uAt + halfRight + 2f * halfForward, y0, tone), new Corner(c + r + f + hi, uAt + halfRight + 2f * halfForward, y1, tone), new Corner(c + r - f + hi, uAt + halfRight, y1, tone), right, Stone, Vector3.up, color);
            if ((faces & 16) != 0) Quad(m, new Corner(c - r - f + hi, uAt - halfRight, y1, tone), new Corner(c + r - f + hi, uAt + halfRight, y1, tone), new Corner(c + r + f + hi, uAt + halfRight, y1 + 2f * halfForward, tone), new Corner(c - r + f + hi, uAt - halfRight, y1 + 2f * halfForward, tone), Vector3.up, Stone, forward, color);
            if ((faces & 32) != 0 && h > 0f) Quad(m, new Corner(c - r - f + lo, uAt - halfRight, y0, tone), new Corner(c + r - f + lo, uAt + halfRight, y0, tone), new Corner(c + r + f + lo, uAt + halfRight, y0 + 2f * halfForward, tone), new Corner(c - r + f + lo, uAt - halfRight, y0 + 2f * halfForward, tone), Vector3.down, Stone, forward, color);
        }

        // ------------------------------------------------------------------ a channel

        /// <summary>A point of the cross section at one end of a piece.</summary>
        private static Vector3 Across(Vector3 at, Vector3 side, float u, float y) { return at + side * u + Vector3.up * y; }

        private static void Run(ConduitMesh m, ConduitRun run)
        {
            Vector3 d = run.B - run.A;
            float length = d.magnitude;
            if (length < 0.05f) return;
            Vector3 flow = d / length;
            Color color = Tint(run.Family);
            // One number for a whole street, so its pulses differ from the next street's.
            color.a = MathUtil.Hash01(run.Track, 77);
            float v0 = run.Along, v1 = run.Along + length;
            Vector3 a = run.A, b = run.B, sa = run.SideA, sb = run.SideB, flat = (sa + sb).normalized;

            // The pool of light on the ground, drawn first so the stone lies over it. Its weight falls to nothing at the rims
            // and beyond a closed end.
            float[] us = { -PoolIn, -Lip, Lip, PoolOut };
            float[] ws = { 0f, 1f, 1f, 0f };
            float fade = 0.9f;
            for (int k = 0; k < 3; k++)
            {
                Quad(m, new Corner(Across(a, sa, us[k], PoolY), us[k], v0, ws[k]), new Corner(Across(a, sa, us[k + 1], PoolY), us[k + 1], v0, ws[k + 1]),
                    new Corner(Across(b, sb, us[k + 1], PoolY), us[k + 1], v1, ws[k + 1]), new Corner(Across(b, sb, us[k], PoolY), us[k], v1, ws[k]), Vector3.up, Pool, flow, color);
                if (run.CapA)
                    Quad(m, new Corner(Across(a - flow * fade, sa, us[k], PoolY), us[k], v0 - fade, 0f), new Corner(Across(a - flow * fade, sa, us[k + 1], PoolY), us[k + 1], v0 - fade, 0f),
                        new Corner(Across(a, sa, us[k + 1], PoolY), us[k + 1], v0, ws[k + 1]), new Corner(Across(a, sa, us[k], PoolY), us[k], v0, ws[k]), Vector3.up, Pool, flow, color);
                if (run.CapB)
                    Quad(m, new Corner(Across(b, sb, us[k], PoolY), us[k], v1, ws[k]), new Corner(Across(b, sb, us[k + 1], PoolY), us[k + 1], v1, ws[k + 1]),
                        new Corner(Across(b + flow * fade, sb, us[k + 1], PoolY), us[k + 1], v1 + fade, 0f), new Corner(Across(b + flow * fade, sb, us[k], PoolY), us[k], v1 + fade, 0f), Vector3.up, Pool, flow, color);
            }

            // The bed with the seam.
            Quad(m, new Corner(Across(a, sa, -BedHalf, BedY), -BedHalf, v0, 0f), new Corner(Across(a, sa, BedHalf, BedY), BedHalf, v0, 0f),
                new Corner(Across(b, sb, BedHalf, BedY), BedHalf, v1, 0f), new Corner(Across(b, sb, -BedHalf, BedY), -BedHalf, v1, 0f), Vector3.up, Bed, flow, color);
            // Two lips: the slope up from the paving, the worn top, and the cut down to the bed.
            float rise = ConduitPlan.Rise;
            for (int side = -1; side <= 1; side += 2)
            {
                float s = side;
                Vector3 outward = flat * s;
                Strip(m, a, b, sa, sb, s * (Lip + Skirt), Sink, s * Lip, rise, (outward * rise + Vector3.up * Skirt).normalized, v0, v1, flow, color);
                Strip(m, a, b, sa, sb, s * Lip, rise, s * Slot, rise, Vector3.up, v0, v1, flow, color);
                Strip(m, a, b, sa, sb, s * Slot, rise, s * BedHalf, BedY, (-outward * (rise - BedY) + Vector3.up * (Slot - BedHalf)).normalized, v0, v1, flow, color);
            }
            // Closing stones at open ends.
            if (run.CapA) Closing(m, a, sa, -flow, v0, color);
            if (run.CapB) Closing(m, b, sb, flow, v1, color);
            // Bridging stones on an even beat along the whole street.
            float first = Mathf.Ceil((v0 - ClampEvery * 0.5f) / ClampEvery) * ClampEvery + ClampEvery * 0.5f;
            for (float v = first; v < v1; v += ClampEvery)
            {
                float along = v - v0;
                if (along < 1.2f || along > length - 1.2f) continue;
                Vector3 c = a + flow * along;
                Block(m, new Vector3(c.x, c.y, c.z), flat, flow, Slot, ClampLength * 0.5f, BedY, rise + 0.002f, 1 | 2 | 16, 1f, color, 0f);
            }
        }

        /// <summary>One long face of the cross section between two points of it.</summary>
        private static void Strip(ConduitMesh m, Vector3 a, Vector3 b, Vector3 sa, Vector3 sb, float u0, float y0, float u1, float y1, Vector3 normal, float v0, float v1, Vector3 flow, Color color)
        {
            Quad(m, new Corner(Across(a, sa, u0, y0), u0, v0, 0f), new Corner(Across(a, sa, u1, y1), u1, v0, 0f),
                new Corner(Across(b, sb, u1, y1), u1, v1, 0f), new Corner(Across(b, sb, u0, y0), u0, v1, 0f), normal, Stone, flow, color);
        }

        /// <summary>The stone that closes an open end: its top, the cut down to the bed and the slope down to the paving.</summary>
        private static void Closing(ConduitMesh m, Vector3 end, Vector3 side, Vector3 outward, float v, Color color)
        {
            float rise = ConduitPlan.Rise, deep = 0.24f;
            Vector3 inner = end - outward * deep, s = side.normalized;
            Quad(m, new Corner(Across(inner, s, -Slot, rise), -Slot, v, 2f), new Corner(Across(inner, s, Slot, rise), Slot, v, 2f),
                new Corner(Across(end, s, Slot, rise), Slot, v + deep, 2f), new Corner(Across(end, s, -Slot, rise), -Slot, v + deep, 2f), Vector3.up, Stone, outward, color);
            Quad(m, new Corner(Across(inner, s, -Slot, BedY), -Slot, v, 2f), new Corner(Across(inner, s, Slot, BedY), Slot, v, 2f),
                new Corner(Across(inner, s, Slot, rise), Slot, v + rise, 2f), new Corner(Across(inner, s, -Slot, rise), -Slot, v + rise, 2f), -outward, Stone, outward, color);
            Quad(m, new Corner(Across(end, s, -Lip, rise), -Lip, v, 2f), new Corner(Across(end, s, Lip, rise), Lip, v, 2f),
                new Corner(Across(end + outward * Skirt, s, Lip + Skirt, Sink), Lip + Skirt, v + Skirt, 2f), new Corner(Across(end + outward * Skirt, s, -Lip - Skirt, Sink), -Lip - Skirt, v + Skirt, 2f),
                (outward * rise + Vector3.up * Skirt).normalized, Stone, outward, color);
        }

        // ------------------------------------------------------------------ a floor rose

        private const int RoseSides = 32;

        private static void RoseShape(ConduitMesh m, ConduitRose rose)
        {
            Color color = Tint(rose.Family);
            float R = rose.Radius, rise = ConduitPlan.Rise, reach = rose.Road ? 1.5f : 0.9f;
            Vector3 c = rose.Centre;
            // The pool of light round the rose: one square, the shader makes it round.
            float half = R + reach;
            Color pool = color;
            pool.a = reach / 4f;
            Quad(m, new Corner(c + new Vector3(-half, PoolY, -half), -half, -half, R), new Corner(c + new Vector3(half, PoolY, -half), half, -half, R),
                new Corner(c + new Vector3(half, PoolY, half), half, half, R), new Corner(c + new Vector3(-half, PoolY, half), -half, half, R), Vector3.up, Disc, Vector3.forward, pool);
            color.a = MathUtil.Hash01(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.z));
            float boss = Mathf.Min(0.42f, R * 0.14f), inner = R * 0.9f;
            float cosT = Mathf.Cos(rose.Turn), sinT = Mathf.Sin(rose.Turn);
            for (int i = 0; i < RoseSides; i++)
            {
                float a0 = i * Mathf.PI * 2f / RoseSides, a1 = (i + 1) * Mathf.PI * 2f / RoseSides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                // The inlaid floor: the shader draws the star from the place of each point, turned by the rose's own angle.
                Quad(m, Local(c, d0 * boss, BedY, cosT, sinT, R), Local(c, d0 * inner, BedY, cosT, sinT, R), Local(c, d1 * inner, BedY, cosT, sinT, R), Local(c, d1 * boss, BedY, cosT, sinT, R), Vector3.up, Rose, Vector3.forward, color);
                // The stone rim: the cut up from the floor, the top, the slope down to the paving.
                Vector3 mid = (d0 + d1).normalized;
                float arc0 = a0 * R, arc1 = a1 * R;
                Quad(m, new Corner(c + d0 * inner + Vector3.up * BedY, 0.10f, arc0, 0f), new Corner(c + d0 * (inner + 0.012f) + Vector3.up * rise, 0.11f, arc0, 0f),
                    new Corner(c + d1 * (inner + 0.012f) + Vector3.up * rise, 0.11f, arc1, 0f), new Corner(c + d1 * inner + Vector3.up * BedY, 0.10f, arc1, 0f), (-mid * (rise - BedY) + Vector3.up * 0.012f).normalized, Stone, MathUtil.RightOf(mid), color);
                Quad(m, new Corner(c + d0 * (inner + 0.012f) + Vector3.up * rise, 0.11f, arc0, 0f), new Corner(c + d0 * R + Vector3.up * rise, 0.11f + R * 0.1f, arc0, 0f),
                    new Corner(c + d1 * R + Vector3.up * rise, 0.11f + R * 0.1f, arc1, 0f), new Corner(c + d1 * (inner + 0.012f) + Vector3.up * rise, 0.11f, arc1, 0f), Vector3.up, Stone, MathUtil.RightOf(mid), color);
                Quad(m, new Corner(c + d0 * R + Vector3.up * rise, 0.4f, arc0, 0f), new Corner(c + d0 * (R + Skirt) + Vector3.up * Sink, 0.44f, arc0, 0f),
                    new Corner(c + d1 * (R + Skirt) + Vector3.up * Sink, 0.44f, arc1, 0f), new Corner(c + d1 * R + Vector3.up * rise, 0.4f, arc1, 0f), (mid * rise + Vector3.up * Skirt).normalized, Stone, MathUtil.RightOf(mid), color);
            }
            // The boss in the middle: a low cut crystal, eight faces, no higher than the rule allows.
            Vector3 top = c + Vector3.up * (ConduitPlan.MostRise - 0.002f);
            for (int i = 0; i < 8; i++)
            {
                float a0 = rose.Turn + i * Mathf.PI * 0.25f, a1 = a0 + Mathf.PI * 0.25f;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (boss + 0.01f) + Vector3.up * BedY, p1 = c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (boss + 0.01f) + Vector3.up * BedY;
                Vector3 q0 = Vector3.Lerp(p0, top, 0.45f) + Vector3.up * 0.008f, q1 = Vector3.Lerp(p1, top, 0.45f) + Vector3.up * 0.008f;
                Facet(m, p0, p1, q1, c - Vector3.up, Crystal, 0f, color);
                Facet(m, p0, q1, q0, c - Vector3.up, Crystal, 0f, color);
                Facet(m, q0, q1, top, c - Vector3.up, Crystal, 0f, color);
            }
        }

        private static Corner Local(Vector3 centre, Vector3 offset, float y, float cosT, float sinT, float radius)
        {
            return new Corner(centre + offset + Vector3.up * y, offset.x * cosT + offset.z * sinT, -offset.x * sinT + offset.z * cosT, radius);
        }

        // ------------------------------------------------------------------ a riser

        private static void RiserShape(ConduitMesh m, ConduitRiser riser)
        {
            Color color = Tint(riser.Family);
            color.a = MathUtil.Hash01(Mathf.RoundToInt(riser.Foot.x * 2f), Mathf.RoundToInt(riser.Foot.z * 2f));
            Vector3 o = riser.Out, r = MathUtil.RightOf(o), foot = riser.Foot;
            float H = riser.Height, depth = ConduitPlan.RiserDepth, half = ConduitPlan.RiserWidth * 0.5f, seam = 0.05f, y0 = -0.06f;
            // The pier: stone at both sides of a bed that the light climbs in.
            Vector3 face = foot + o * depth;
            Quad(m, new Corner(face - r * half + Vector3.up * y0, -half, y0, 0f), new Corner(face - r * seam + Vector3.up * y0, -seam, y0, 0f),
                new Corner(face - r * seam + Vector3.up * H, -seam, H, 0f), new Corner(face - r * half + Vector3.up * H, -half, H, 0f), o, Stone, Vector3.up, color);
            Quad(m, new Corner(face + r * seam + Vector3.up * y0, seam, y0, 0f), new Corner(face + r * half + Vector3.up * y0, half, y0, 0f),
                new Corner(face + r * half + Vector3.up * H, half, H, 0f), new Corner(face + r * seam + Vector3.up * H, seam, H, 0f), o, Stone, Vector3.up, color);
            Quad(m, new Corner(face - r * seam + Vector3.up * y0, -seam, y0, 0f), new Corner(face + r * seam + Vector3.up * y0, seam, y0, 0f),
                new Corner(face + r * seam + Vector3.up * H, seam, H, 0f), new Corner(face - r * seam + Vector3.up * H, -seam, H, 0f), o, Bed, Vector3.up, color);
            Vector3 body = foot + o * (depth * 0.5f - 0.03f);
            Block(m, body, r, o, half, depth * 0.5f + 0.03f, y0, H, 4 | 8, 0f, color, 0f);
            // The foot, two bands and the head stone: each hides the seam for a hand's width, like the stones on the ground.
            Block(m, foot + o * (depth * 0.5f + 0.02f), r, o, half + 0.07f, depth * 0.5f + 0.06f, y0, 0.34f, 1 | 4 | 8 | 16, 1f, color, 0f);
            for (int i = 1; i <= 2; i++)
            {
                float y = H * i / 3f;
                Block(m, foot + o * (depth * 0.5f + 0.01f), r, o, half + 0.035f, depth * 0.5f + 0.035f, y - 0.06f, y + 0.06f, 1 | 4 | 8 | 16 | 32, 1f, color, 0f);
            }
            Block(m, foot + o * (depth * 0.5f + 0.02f), r, o, half + 0.06f, depth * 0.5f + 0.05f, H - 0.16f, H, 1 | 4 | 8 | 16 | 32, 2f, color, 0f);
            // The crystal head: one cut shard with two small ones leaning out of its foot.
            Vector3 seat = foot + o * (depth * 0.5f + 0.02f) + Vector3.up * (H - 0.02f);
            Shard(m, seat, Vector3.up, 0.105f, 0.36f, 0.20f, 6, color);
            Shard(m, seat + r * 0.10f + o * 0.03f, (Vector3.up + r * 0.55f + o * 0.2f).normalized, 0.05f, 0.16f, 0.10f, 4, color);
            Shard(m, seat - r * 0.09f + o * 0.05f, (Vector3.up - r * 0.6f + o * 0.35f).normalized, 0.045f, 0.12f, 0.09f, 4, color);
        }

        /// <summary>A cut crystal: a shaft of flat sides and a point.</summary>
        private static void Shard(ConduitMesh m, Vector3 seat, Vector3 axis, float radius, float shaft, float point, int sides, Color color)
        {
            Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, z = Vector3.Cross(axis, x);
            Vector3 tip = seat + axis * (shaft + point), inside = seat + axis * (shaft * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = x * Mathf.Cos(a0) + z * Mathf.Sin(a0), d1 = x * Mathf.Cos(a1) + z * Mathf.Sin(a1);
                // A shaft that swells a little toward the shoulder reads as grown, not turned.
                Vector3 b0 = seat + d0 * radius * 0.82f, b1 = seat + d1 * radius * 0.82f, s0 = seat + axis * shaft + d0 * radius, s1 = seat + axis * shaft + d1 * radius;
                Facet(m, b0, b1, s1, inside, Crystal, 1f, color);
                Facet(m, b0, s1, s0, inside, Crystal, 1f, color);
                Facet(m, s0, s1, tip, inside, Crystal, 1f, color);
            }
        }
    }
}
