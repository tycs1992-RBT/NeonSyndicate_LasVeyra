using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The colours a piece of an icon can be cut from. Main is the family the icon is asked in.</summary>
    public static class IconTone
    {
        public const int Main = 0, Pale = 1, Gold = 2, Steel = 3, Hole = 4, Ember = 5, Storm = 6, Void = 7, Glass = 8, White = 9;
        public const int Count = 10;
    }

    /// <summary>One cut piece of an icon: outlines that are joined, outlines that are cut away, its colour and how the light falls on it.</summary>
    public sealed class IconPart
    {
        /// <summary>How the two faces of the piece are lit: by a ridge, all middle tone, all light, all dark.</summary>
        public const int Ridged = 0, Flat = 1, Lit = 2, Shade = 3;

        public readonly List<float[]> Add = new List<float[]>(1);
        public List<float[]> Cut;
        public int Tone, Mode;
        /// <summary>True when the ridge was given; otherwise the painter lays it through the middle of the piece.</summary>
        public bool HasRidge;
        public float Rx0, Ry0, Rx1, Ry1;
    }

    /// <summary>
    /// A small list of pure shapes in a unit square (x to the right, y down, angles in degrees with 0 to the right and 90
    /// up). Glyphs are written with it; the painter turns it into a picture. Free of the engine.
    /// </summary>
    public sealed class IconShape
    {
        public readonly List<IconPart> Parts = new List<IconPart>(12);
        private int _tone;
        private IconPart _last;

        private const float Rad = (float)(Math.PI / 180.0);

        /// <summary>Sets the colour of the pieces that follow.</summary>
        public IconShape T(int tone) { _tone = tone; return this; }

        private IconPart New(float[] pts)
        {
            IconPart p = new IconPart { Tone = _tone };
            p.Add.Add(pts);
            Parts.Add(p);
            _last = p;
            return p;
        }

        /// <summary>A polygon: x and y of each corner.</summary>
        public IconShape P(params float[] xy) { New(xy); return this; }

        /// <summary>Joins another outline to the last piece (they are lit as one stone).</summary>
        public IconShape Also(params float[] xy) { if (_last != null) _last.Add.Add(xy); return this; }

        /// <summary>Cuts a polygon out of the last piece.</summary>
        public IconShape Cut(params float[] xy)
        {
            if (_last == null) return this;
            if (_last.Cut == null) _last.Cut = new List<float[]>(1);
            _last.Cut.Add(xy);
            return this;
        }

        /// <summary>Cuts a round hole out of the last piece.</summary>
        public IconShape CutDisc(float cx, float cy, float r, int n = 10) { return Cut(Round(cx, cy, r, r, n, 0f)); }

        /// <summary>Lays the ridge of the last piece: the face on its upper left is the light one.</summary>
        public IconShape Ridge(float x0, float y0, float x1, float y1)
        {
            if (_last == null) return this;
            _last.HasRidge = true; _last.Mode = IconPart.Ridged;
            _last.Rx0 = x0; _last.Ry0 = y0; _last.Rx1 = x1; _last.Ry1 = y1;
            return this;
        }

        public IconShape Flat() { if (_last != null) _last.Mode = IconPart.Flat; return this; }
        public IconShape Lit() { if (_last != null) _last.Mode = IconPart.Lit; return this; }
        public IconShape Shade() { if (_last != null) _last.Mode = IconPart.Shade; return this; }

        private static float[] Round(float cx, float cy, float rx, float ry, int n, float rot)
        {
            float[] p = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float a = (rot + 360f * i / n) * Rad;
                p[i * 2] = cx + rx * (float)Math.Cos(a);
                p[i * 2 + 1] = cy - ry * (float)Math.Sin(a);
            }
            return p;
        }

        /// <summary>A cut disc with n sides.</summary>
        public IconShape Disc(float cx, float cy, float r, int n = 8) { New(Round(cx, cy, r, r, n, 180f / n)); return this; }

        /// <summary>A cut oval.</summary>
        public IconShape Ell(float cx, float cy, float rx, float ry, int n = 12) { New(Round(cx, cy, rx, ry, n, 180f / n)); return this; }

        /// <summary>A ring of the width w.</summary>
        public IconShape Ring(float cx, float cy, float r, float w, int n = 14) { return EllRing(cx, cy, r, r, w, n); }

        /// <summary>An oval ring of the width w.</summary>
        public IconShape EllRing(float cx, float cy, float rx, float ry, float w, int n = 14)
        {
            New(Round(cx, cy, rx + w * 0.5f, ry + w * 0.5f, n, 180f / n));
            return Cut(Round(cx, cy, Math.Max(0.001f, rx - w * 0.5f), Math.Max(0.001f, ry - w * 0.5f), n, 180f / n));
        }

        /// <summary>A band along a circle from the angle a0 to a1.</summary>
        public IconShape Arc(float cx, float cy, float r, float w, float a0, float a1) { return EllArc(cx, cy, r, r, w, a0, a1); }

        /// <summary>A band along an oval from the angle a0 to a1.</summary>
        public IconShape EllArc(float cx, float cy, float rx, float ry, float w, float a0, float a1)
        {
            int n = Math.Max(2, (int)Math.Ceiling(Math.Abs(a1 - a0) / 20f));
            float[] p = new float[(n + 1) * 4];
            for (int i = 0; i <= n; i++)
            {
                float a = (a0 + (a1 - a0) * i / n) * Rad, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                p[i * 2] = cx + (rx + w * 0.5f) * c;
                p[i * 2 + 1] = cy - (ry + w * 0.5f) * s;
                int j = (n * 2 + 1 - i) * 2;
                p[j] = cx + (rx - w * 0.5f) * c;
                p[j + 1] = cy - (ry - w * 0.5f) * s;
            }
            New(p);
            return this;
        }

        /// <summary>A slice of a disc from the angle a0 to a1, between the radius r0 and r1.</summary>
        public IconShape Sector(float cx, float cy, float r0, float r1, float a0, float a1)
        {
            return Arc(cx, cy, (r0 + r1) * 0.5f, r1 - r0, a0, a1);
        }

        /// <summary>A straight bar of the width w.</summary>
        public IconShape Line(float x0, float y0, float x1, float y1, float w) { return Taper(x0, y0, x1, y1, w, w); }

        /// <summary>A bar that is w0 wide at its start and w1 at its end (0 makes a point).</summary>
        public IconShape Taper(float x0, float y0, float x1, float y1, float w0, float w1)
        {
            float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-5f) return this;
            float nx = -dy / l * 0.5f, ny = dx / l * 0.5f;
            if (w1 <= 0f) New(new[] { x0 + nx * w0, y0 + ny * w0, x1, y1, x0 - nx * w0, y0 - ny * w0 });
            else New(new[] { x0 + nx * w0, y0 + ny * w0, x1 + nx * w1, y1 + ny * w1, x1 - nx * w1, y1 - ny * w1, x0 - nx * w0, y0 - ny * w0 });
            return Ridge(x0, y0, x1, y1);
        }

        /// <summary>A crystal shard from its tail to its tip, widest a third of the way.</summary>
        public IconShape Shard(float x0, float y0, float x1, float y1, float w)
        {
            float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-5f) return this;
            float nx = -dy / l * 0.5f * w, ny = dx / l * 0.5f * w, mx = x0 + dx * 0.33f, my = y0 + dy * 0.33f;
            New(new[] { x0, y0, mx + nx, my + ny, x1, y1, mx - nx, my - ny });
            return Ridge(x0, y0, x1, y1);
        }

        /// <summary>A blade from its flat foot to its point.</summary>
        public IconShape Blade(float x0, float y0, float x1, float y1, float w)
        {
            float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-5f) return this;
            float nx = -dy / l * 0.5f * w, ny = dx / l * 0.5f * w, mx = x0 + dx * 0.72f, my = y0 + dy * 0.72f;
            New(new[] { x0 + nx, y0 + ny, mx + nx, my + ny, x1, y1, mx - nx, my - ny, x0 - nx, y0 - ny });
            return Ridge(x0, y0, x1, y1);
        }

        /// <summary>A curved band (one bend toward cx, cy) that is w0 wide at its start and w1 at its end.</summary>
        public IconShape Bez(float w0, float w1, float x0, float y0, float cx, float cy, float x1, float y1)
        {
            const int N = 10;
            float[] p = new float[(N + 1) * 4];
            for (int i = 0; i <= N; i++)
            {
                float t = (float)i / N, u = 1f - t;
                float x = u * u * x0 + 2f * u * t * cx + t * t * x1, y = u * u * y0 + 2f * u * t * cy + t * t * y1;
                float dx = 2f * u * (cx - x0) + 2f * t * (x1 - cx), dy = 2f * u * (cy - y0) + 2f * t * (y1 - cy);
                float l = (float)Math.Sqrt(dx * dx + dy * dy);
                if (l < 1e-6f) { dx = x1 - x0; dy = y1 - y0; l = (float)Math.Sqrt(dx * dx + dy * dy) + 1e-6f; }
                float w = (w0 + (w1 - w0) * t) * 0.5f, nx = -dy / l * w, ny = dx / l * w;
                p[i * 2] = x + nx; p[i * 2 + 1] = y + ny;
                int j = (N * 2 + 1 - i) * 2;
                p[j] = x - nx; p[j + 1] = y - ny;
            }
            New(p);
            return this;
        }

        private static readonly float[] BoltUv = { 0f, 0.05f, 0.55f, -0.35f, 0.55f, -0.05f, 1f, -0.2f, 0.4f, 0.35f, 0.4f, 0.05f, 0f, 0.3f };

        /// <summary>A stroke of lightning from its head to its point.</summary>
        public IconShape Bolt(float x0, float y0, float x1, float y1, float w)
        {
            float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-5f) return this;
            float nx = -dy / l * w * 2f, ny = dx / l * w * 2f;
            float[] p = new float[BoltUv.Length];
            for (int i = 0; i < BoltUv.Length; i += 2)
            {
                p[i] = x0 + dx * BoltUv[i] + nx * BoltUv[i + 1];
                p[i + 1] = y0 + dy * BoltUv[i] + ny * BoltUv[i + 1];
            }
            New(p);
            return Ridge(x0, y0, x1, y1);
        }

        /// <summary>A star with n points.</summary>
        public IconShape Star(float cx, float cy, float ro, float ri, int n, float rot = 90f)
        {
            float[] p = new float[n * 4];
            for (int i = 0; i < n * 2; i++)
            {
                float a = (rot + 180f * i / n) * Rad, r = (i & 1) == 0 ? ro : ri;
                p[i * 2] = cx + r * (float)Math.Cos(a);
                p[i * 2 + 1] = cy - r * (float)Math.Sin(a);
            }
            New(p);
            return this;
        }

        private IconShape Local(float cx, float cy, float sx, float sy, float[] unit)
        {
            float[] p = new float[unit.Length];
            for (int i = 0; i < unit.Length; i += 2) { p[i] = cx + unit[i] * sx; p[i + 1] = cy + unit[i + 1] * sy; }
            New(p);
            return this;
        }

        /// <summary>A line through several points, all of the width w, lit as one piece.</summary>
        public IconShape Path(float w, params float[] xy)
        {
            IconPart part = null;
            for (int i = 0; i + 3 < xy.Length; i += 2)
            {
                float x0 = xy[i], y0 = xy[i + 1], x1 = xy[i + 2], y1 = xy[i + 3], dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
                if (l < 1e-5f) continue;
                float ex = dx / l * w * 0.3f, ey = dy / l * w * 0.3f, nx = -dy / l * 0.5f * w, ny = dx / l * 0.5f * w;
                float[] q = { x0 - ex + nx, y0 - ey + ny, x1 + ex + nx, y1 + ey + ny, x1 + ex - nx, y1 + ey - ny, x0 - ex - nx, y0 - ey - ny };
                if (part == null) part = New(q); else part.Add.Add(q);
            }
            return this;
        }

        /// <summary>The corners of a cut gem (to cut a hollow one).</summary>
        public static float[] GemPts(float cx, float cy, float w, float h)
        {
            return new[] { cx, cy - h * 0.5f, cx + w * 0.5f, cy - h * 0.2f, cx + w * 0.5f, cy + h * 0.2f, cx, cy + h * 0.5f, cx - w * 0.5f, cy + h * 0.2f, cx - w * 0.5f, cy - h * 0.2f };
        }

        /// <summary>A cut gem, pointed above and below.</summary>
        public IconShape Gem(float cx, float cy, float w, float h)
        {
            New(new[] { cx, cy - h * 0.5f, cx + w * 0.5f, cy - h * 0.2f, cx + w * 0.5f, cy + h * 0.2f, cx, cy + h * 0.5f, cx - w * 0.5f, cy + h * 0.2f, cx - w * 0.5f, cy - h * 0.2f });
            return Ridge(cx, cy + h * 0.5f, cx, cy - h * 0.5f);
        }

        private static readonly float[] DropUnit = { 0f, -1.9f, 0.7f, -0.5f, 1f, 0.1f, 0.7f, 0.8f, 0f, 1.1f, -0.7f, 0.8f, -1f, 0.1f, -0.7f, -0.5f };
        private static readonly float[] FlameUnit = { 0f, -1f, 0.28f, -0.5f, 0.5f, -0.72f, 0.62f, -0.1f, 0.5f, 0.45f, 0.2f, 0.8f, -0.2f, 0.8f, -0.52f, 0.42f, -0.62f, -0.05f, -0.4f, -0.5f, -0.3f, -0.25f };
        private static readonly float[] HeartUnit = { 0f, -0.45f, 0.3f, -0.85f, 0.75f, -0.85f, 1f, -0.45f, 0.9f, 0.05f, 0f, 1f, -0.9f, 0.05f, -1f, -0.45f, -0.75f, -0.85f, -0.3f, -0.85f };
        private static readonly float[] SkullUnit = { -0.5f, -1f, 0.5f, -1f, 0.95f, -0.55f, 0.95f, 0.1f, 0.55f, 0.45f, 0.55f, 1f, -0.55f, 1f, -0.55f, 0.45f, -0.95f, 0.1f, -0.95f, -0.55f };
        private static readonly float[] BellUnit = { -0.22f, -1f, 0.22f, -1f, 0.55f, -0.6f, 0.7f, 0.35f, 1f, 0.75f, -1f, 0.75f, -0.7f, 0.35f, -0.55f, -0.6f };
        private static readonly float[] BirdUnit = { 0f, -0.72f, 0.13f, -0.4f, 0.5f, -0.72f, 1f, -0.5f, 0.84f, -0.16f, 0.64f, -0.2f, 0.56f, 0.1f, 0.34f, 0f, 0.16f, 0.32f, 0.34f, 0.86f, 0f, 0.68f, -0.34f, 0.86f, -0.16f, 0.32f, -0.34f, 0f, -0.56f, 0.1f, -0.64f, -0.2f, -0.84f, -0.16f, -1f, -0.5f, -0.5f, -0.72f, -0.13f, -0.4f };

        /// <summary>A drop with its point up; r is the half width.</summary>
        public IconShape Drop(float cx, float cy, float r) { return Local(cx, cy, r, r, DropUnit); }

        /// <summary>A flame about 1.8 s tall, with a pale heart when inner is set.</summary>
        public IconShape Flame(float cx, float cy, float s, bool inner = true)
        {
            Local(cx, cy, s, s, FlameUnit);
            if (!inner) return this;
            int keep = _tone;
            _tone = IconTone.Pale;
            Local(cx, cy + s * 0.32f, s * 0.26f, s * 0.26f, DropUnit).Lit();
            _tone = keep;
            return this;
        }

        /// <summary>A cut heart; s is the half width.</summary>
        public IconShape Heart(float cx, float cy, float s) { return Local(cx, cy, s, s, HeartUnit); }

        /// <summary>A skull with two eyes; s is the half height.</summary>
        public IconShape Skull(float cx, float cy, float s)
        {
            Local(cx, cy, s * 0.8f, s, SkullUnit);
            CutDisc(cx - s * 0.36f, cy - s * 0.25f, s * 0.22f, 6);
            CutDisc(cx + s * 0.36f, cy - s * 0.25f, s * 0.22f, 6);
            return Cut(cx - s * 0.07f, cy + s * 0.55f, cx + s * 0.07f, cy + s * 0.55f, cx + s * 0.07f, cy + s, cx - s * 0.07f, cy + s);
        }

        /// <summary>A bell; s is the half width.</summary>
        public IconShape Bell(float cx, float cy, float s)
        {
            Local(cx, cy, s, s, BellUnit);
            int keep = _tone;
            _tone = IconTone.Pale;
            Disc(cx, cy + s * 0.92f, s * 0.2f, 6).Lit();
            _tone = keep;
            return this;
        }

        /// <summary>A great bird with its wings spread, head up; s is half the wing span.</summary>
        public IconShape Bird(float cx, float cy, float s) { return Local(cx, cy, s, s, BirdUnit); }

        /// <summary>The head of an arrow whose point is at x, y and looks along the angle.</summary>
        public IconShape Head(float x, float y, float deg, float size)
        {
            float a = deg * Rad, dx = (float)Math.Cos(a), dy = -(float)Math.Sin(a), nx = -dy * size * 0.62f, ny = dx * size * 0.62f;
            float bx = x - dx * size, by = y - dy * size;
            New(new[] { x, y, bx + nx, by + ny, bx - nx, by - ny });
            return Ridge(bx, by, x, y);
        }

        /// <summary>An arrow from its tail to its point.</summary>
        public IconShape Arrow(float x0, float y0, float x1, float y1, float w)
        {
            float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-5f) return this;
            float h = Math.Min(l * 0.6f, w * 2.6f);
            Line(x0, y0, x1 - dx / l * h * 0.8f, y1 - dy / l * h * 0.8f, w);
            return Head(x1, y1, (float)(Math.Atan2(-dy, dx) / Rad), h);
        }

        /// <summary>The one small white highlight of a glyph.</summary>
        public IconShape Spark(float cx, float cy, float s)
        {
            int keep = _tone;
            _tone = IconTone.White;
            Star(cx, cy, s, s * 0.28f, 4).Flat();
            _tone = keep;
            return this;
        }

        /// <summary>A paw print; s is the half width.</summary>
        public IconShape Paw(float cx, float cy, float s)
        {
            P(cx, cy - s * 0.15f, cx + s * 0.6f, cy + s * 0.3f, cx + s * 0.45f, cy + s * 0.85f, cx, cy + s * 0.65f, cx - s * 0.45f, cy + s * 0.85f, cx - s * 0.6f, cy + s * 0.3f);
            Ell(cx - s * 0.75f, cy - s * 0.2f, s * 0.2f, s * 0.28f, 6);
            Ell(cx - s * 0.28f, cy - s * 0.65f, s * 0.2f, s * 0.3f, 6);
            Ell(cx + s * 0.28f, cy - s * 0.65f, s * 0.2f, s * 0.3f, 6);
            return Ell(cx + s * 0.75f, cy - s * 0.2f, s * 0.2f, s * 0.28f, 6);
        }

        /// <summary>Copies another shape in: turned around the middle of the unit square, scaled, and its middle moved to cx, cy.</summary>
        public IconShape Place(IconShape src, float cx, float cy, float scale, float rot = 0f)
        {
            float c = (float)Math.Cos(rot * Rad) * scale, s = (float)Math.Sin(rot * Rad) * scale;
            for (int i = 0; i < src.Parts.Count; i++)
            {
                IconPart from = src.Parts[i], to = new IconPart { Tone = from.Tone, Mode = from.Mode, HasRidge = from.HasRidge };
                for (int k = 0; k < from.Add.Count; k++) to.Add.Add(Moved(from.Add[k], cx, cy, c, s));
                if (from.Cut != null)
                {
                    to.Cut = new List<float[]>(from.Cut.Count);
                    for (int k = 0; k < from.Cut.Count; k++) to.Cut.Add(Moved(from.Cut[k], cx, cy, c, s));
                }
                float[] r = Moved(new[] { from.Rx0, from.Ry0, from.Rx1, from.Ry1 }, cx, cy, c, s);
                to.Rx0 = r[0]; to.Ry0 = r[1]; to.Rx1 = r[2]; to.Ry1 = r[3];
                Parts.Add(to);
                _last = to;
            }
            return this;
        }

        private static float[] Moved(float[] p, float cx, float cy, float c, float s)
        {
            float[] q = new float[p.Length];
            for (int i = 0; i < p.Length; i += 2)
            {
                float x = p[i] - 0.5f, y = p[i + 1] - 0.5f;
                q[i] = cx + x * c + y * s;
                q[i + 1] = cy - x * s + y * c;
            }
            return q;
        }
    }
}
