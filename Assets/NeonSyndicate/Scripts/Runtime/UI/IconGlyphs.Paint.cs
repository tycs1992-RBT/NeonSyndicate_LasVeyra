using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The small software painter of the icons: it fills the plate and the cut pieces of a glyph into a square of pixels,
    /// with four sub-lines for each pixel row and exact cover along the row, so edges are smooth. Free of the engine: it
    /// runs on a worker thread and in tests. One painter keeps its buffers, so painting again makes no garbage but the
    /// shape list itself. Not safe for two threads at once: use one painter for each thread.
    /// </summary>
    public sealed class IconPainter
    {
        private int _n;
        private float[] _cov, _tmp, _mask, _uni, _aux, _r, _g, _b;
        private float[] _pts = new float[128], _xs = new float[64];
        private int _bx0, _by0, _bx1, _by1;
        private readonly float[] _tone = new float[IconTone.Count * 9];
        private float _cx, _cy, _scale;

        private const float InkR = 0.030f, InkG = 0.036f, InkB = 0.074f;

        private void Size(int n)
        {
            if (_n == n && _cov != null) return;
            _n = n;
            int c = n * n;
            _cov = new float[c]; _tmp = new float[c]; _mask = new float[c]; _uni = new float[c]; _aux = new float[c];
            _r = new float[c]; _g = new float[c]; _b = new float[c];
            _bx0 = _by0 = 0; _bx1 = _by1 = n;
        }

        // ------------------------------------------------------------------ what others call

        /// <summary>
        /// Paints one icon, size by size pixels, into dst as red, green, blue, alpha bytes (straight alpha, sRGB). Rows run
        /// from the top, or from the bottom when flip is set (the order a texture wants).
        /// </summary>
        public void Paint(IconKind kind, int id, int family, int size, byte[] dst, bool flip)
        {
            Size(size);
            family = family < 0 || family > 3 ? 0 : family;
            Tones(family);
            Array.Clear(_r, 0, _r.Length); Array.Clear(_g, 0, _g.Length); Array.Clear(_b, 0, _b.Length);
            PlateMask(kind);
            PaintPlate(kind, family);
            IconGlyphs.Box(kind, out _cx, out _cy, out _scale);
            PaintGlyph(IconGlyphs.Glyph(kind, id));
            Write(dst, flip, family);
        }

        /// <summary>Paints only the ring that shows a rarity: white, the shape of the kind's plate, to be tinted when drawn.</summary>
        public void PaintRim(IconKind kind, int size, byte[] dst, bool flip)
        {
            Size(size);
            PlateMask(kind);
            int n = _n, d = Math.Max(1, (int)Math.Round(n * 0.055f));
            Erode(_mask, _tmp, d);
            for (int y = 0; y < n; y++)
            {
                int row = (flip ? n - 1 - y : y) * n * 4;
                for (int x = 0; x < n; x++)
                {
                    float a = _mask[y * n + x] * (1f - _tmp[y * n + x]);
                    int o = row + x * 4;
                    dst[o] = dst[o + 1] = dst[o + 2] = 255;
                    dst[o + 3] = (byte)(a * 255f + 0.5f);
                }
            }
        }

        /// <summary>How much of each pixel the glyph alone covers (0 to 1), before the plate cuts it. For tests.</summary>
        public float[] Cover(IconKind kind, int id, int size)
        {
            Size(size);
            IconGlyphs.Box(kind, out _cx, out _cy, out _scale);
            Union(IconGlyphs.Glyph(kind, id));
            return (float[])_uni.Clone();
        }

        /// <summary>How much of each pixel the plate of a kind covers (0 to 1). For tests.</summary>
        public float[] Plate(IconKind kind, int size)
        {
            Size(size);
            PlateMask(kind);
            return (float[])_mask.Clone();
        }

        // ------------------------------------------------------------------ colours

        private void Tones(int family)
        {
            float fr, fg, fb;
            IconGlyphs.FamilyRgb(family, out fr, out fg, out fb);
            SetTone(IconTone.Main, fr, fg, fb);
            SetTone(IconTone.Pale, fr + (1f - fr) * 0.62f, fg + (1f - fg) * 0.62f, fb + (1f - fb) * 0.62f);
            SetTone(IconTone.Gold, 1f, 0.78f, 0.36f);
            SetTone(IconTone.Steel, 0.58f, 0.64f, 0.78f);
            for (int f = 0; f < 4; f++)
            {
                float r, g, b;
                IconGlyphs.FamilyRgb(f, out r, out g, out b);
                SetTone(IconTone.Ember + f, r, g, b);
            }
            int h = IconTone.Hole * 9, w = IconTone.White * 9;
            for (int i = 0; i < 9; i += 3)
            {
                _tone[h + i] = InkR + fr * 0.05f; _tone[h + i + 1] = InkG + fg * 0.05f; _tone[h + i + 2] = InkB + fb * 0.05f;
                _tone[w + i] = _tone[w + i + 1] = _tone[w + i + 2] = 1f;
            }
        }

        // light, middle, dark
        private void SetTone(int tone, float r, float g, float b)
        {
            int o = tone * 9;
            _tone[o] = r + (1f - r) * 0.6f; _tone[o + 1] = g + (1f - g) * 0.6f; _tone[o + 2] = b + (1f - b) * 0.6f;
            _tone[o + 3] = r * 0.92f; _tone[o + 4] = g * 0.92f; _tone[o + 5] = b * 0.92f;
            _tone[o + 6] = r * 0.46f; _tone[o + 7] = g * 0.46f; _tone[o + 8] = b * 0.50f;
        }

        // ------------------------------------------------------------------ the plate

        private void PlateMask(IconKind kind)
        {
            float cx = _cx, cy = _cy, s = _scale;
            _cx = 0.5f; _cy = 0.5f; _scale = 1f;
            IconShape plate = IconGlyphs.Plate(kind);
            Array.Clear(_mask, 0, _mask.Length);
            for (int i = 0; i < plate.Parts.Count; i++)
            {
                Fill(plate.Parts[i]);
                for (int k = 0; k < _mask.Length; k++) if (_cov[k] > _mask[k]) _mask[k] = _cov[k];
            }
            _cx = cx; _cy = cy; _scale = s;
        }

        private void PaintPlate(IconKind kind, int family)
        {
            int n = _n;
            float fr, fg, fb;
            IconGlyphs.FamilyRgb(family, out fr, out fg, out fb);
            bool gold = kind == IconKind.Named;
            float rr = gold ? 1f : fr, rg = gold ? 0.80f : fg, rb = gold ? 0.40f : fb;
            Erode(_mask, _tmp, Math.Max(1, (int)Math.Round(n * (gold ? 0.05f : 0.036f))));
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    if (_mask[i] <= 0f) continue;
                    // The plate has two flat faces: the upper left one catches the light.
                    float lit = Clamp01(0.5f + (n - x - y) * 0.7f);
                    float face = 0.11f + 0.10f * lit, rim = 1f - _tmp[i], edge = 0.56f + 0.44f * lit;
                    _r[i] = (InkR + fr * face) * (1f - rim) + rr * edge * rim;
                    _g[i] = (InkG + fg * face) * (1f - rim) + rg * edge * rim;
                    _b[i] = (InkB + fb * face) * (1f - rim) + rb * edge * rim;
                }
        }

        // ------------------------------------------------------------------ the glyph

        private void Union(IconShape g)
        {
            Array.Clear(_uni, 0, _uni.Length);
            for (int p = 0; p < g.Parts.Count; p++)
            {
                if (g.Parts[p].Tone == IconTone.Hole) continue;
                Fill(g.Parts[p]);
                int n = _n;
                for (int y = _by0; y < _by1; y++)
                    for (int i = y * n + _bx0, e = y * n + _bx1; i < e; i++) if (_cov[i] > _uni[i]) _uni[i] = _cov[i];
            }
        }

        private void PaintGlyph(IconShape g)
        {
            int n = _n, c = n * n;
            Union(g);
            // A thin glow of the family around the stone.
            Blur(_uni, _aux, _tmp, Math.Max(1, (int)Math.Round(n * 0.05f)));
            int m = IconTone.Main * 9;
            for (int i = 0; i < c; i++)
            {
                float a = _aux[i] * 0.55f;
                if (a <= 0f) continue;
                _r[i] += (_tone[m + 3] - _r[i]) * a; _g[i] += (_tone[m + 4] - _g[i]) * a; _b[i] += (_tone[m + 5] - _b[i]) * a;
            }
            // The dark edge all around it.
            Dilate(_uni, _aux, Math.Max(1, (int)Math.Round(n * 0.022f)));
            for (int i = 0; i < c; i++)
            {
                float a = _aux[i] * 0.93f;
                if (a <= 0f) continue;
                _r[i] += (_tone[m + 6] * 0.22f - _r[i]) * a; _g[i] += (_tone[m + 7] * 0.22f - _g[i]) * a; _b[i] += (_tone[m + 8] * 0.26f - _b[i]) * a;
            }
            int d = Math.Max(1, (int)Math.Round(n * 0.016f));
            for (int p = 0; p < g.Parts.Count; p++) PaintPart(g.Parts[p], d);
        }

        private void PaintPart(IconPart part, int d)
        {
            Fill(part);
            int n = _n, o = part.Tone * 9;
            bool plain = part.Tone == IconTone.White || part.Tone == IconTone.Hole;
            float lr = _tone[o], lg = _tone[o + 1], lb = _tone[o + 2], mr = _tone[o + 3], mg = _tone[o + 4], mb = _tone[o + 5], dr = _tone[o + 6], dg = _tone[o + 7], db = _tone[o + 8];
            // The ridge: a line through the piece; the face on its upper left is light.
            float ax, ay, bx, by;
            if (part.HasRidge) { ax = Tx(part.Rx0); ay = Ty(part.Ry0); bx = Tx(part.Rx1); by = Ty(part.Ry1); }
            else { ax = (_bx0 + _bx1) * 0.5f - 1f; ay = (_by0 + _by1) * 0.5f + 1f; bx = ax + 2f; by = ay - 2f; }
            float nx = by - ay, ny = -(bx - ax), nl = (float)Math.Sqrt(nx * nx + ny * ny);
            if (nl < 1e-5f) { nx = -0.7071f; ny = -0.7071f; } else { nx /= nl; ny /= nl; }
            if (nx + ny > 0f) { nx = -nx; ny = -ny; }
            int mode = plain ? IconPart.Flat : part.Mode;
            for (int y = _by0; y < _by1; y++)
                for (int x = _bx0; x < _bx1; x++)
                {
                    int i = y * n + x;
                    float a = _cov[i];
                    if (a <= 0f) continue;
                    float lit = mode == IconPart.Lit ? 1f : mode == IconPart.Ridged ? Clamp01(0.5f + (x + 0.5f - ax) * nx + (y + 0.5f - ay) * ny) : 0f;
                    float r, g, b;
                    if (mode == IconPart.Shade) { r = dr * 1.25f; g = dg * 1.25f; b = db * 1.25f; }
                    else { r = mr + (lr - mr) * lit; g = mg + (lg - mg) * lit; b = mb + (lb - mb) * lit; }
                    if (!plain)
                    {
                        // The cut: a bright line where the stone begins on the upper left, a dark one on the lower right.
                        float up = x >= d && y >= d ? _cov[i - d * n - d] : 0f, down = x + d < n && y + d < n ? _cov[i + d * n + d] : 0f;
                        float hi = (1f - up) * 0.75f, lo = (1f - down) * 0.7f;
                        r += (1f - r) * hi * 0.8f; g += (1f - g) * hi * 0.8f; b += (1f - b) * hi * 0.8f;
                        r += (dr - r) * lo; g += (dg - g) * lo; b += (db - b) * lo;
                    }
                    _r[i] += (r - _r[i]) * a; _g[i] += (g - _g[i]) * a; _b[i] += (b - _b[i]) * a;
                }
        }

        // ------------------------------------------------------------------ filling

        private float Tx(float x) { return (_cx + (x - 0.5f) * _scale) * _n; }
        private float Ty(float y) { return (_cy + (y - 0.5f) * _scale) * _n; }

        /// <summary>Fills one piece into the cover buffer (everything outside its box stays 0).</summary>
        private void Fill(IconPart part)
        {
            int n = _n;
            for (int y = _by0; y < _by1; y++) Array.Clear(_cov, y * n + _bx0, _bx1 - _bx0);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int k = 0; k < part.Add.Count; k++)
            {
                float[] p = part.Add[k];
                for (int i = 0; i + 1 < p.Length; i += 2)
                {
                    float x = Tx(p[i]), y = Ty(p[i + 1]);
                    if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
            }
            _bx0 = Math.Max(0, Math.Min(n, (int)Math.Floor(x0))); _bx1 = Math.Max(_bx0, Math.Min(n, (int)Math.Ceiling(x1) + 1));
            _by0 = Math.Max(0, Math.Min(n, (int)Math.Floor(y0))); _by1 = Math.Max(_by0, Math.Min(n, (int)Math.Ceiling(y1) + 1));
            for (int k = 0; k < part.Add.Count; k++) Raster(part.Add[k], _cov);
            for (int y = _by0; y < _by1; y++)
                for (int i = y * n + _bx0, e = y * n + _bx1; i < e; i++) if (_cov[i] > 1f) _cov[i] = 1f;
            if (part.Cut == null) return;
            for (int y = _by0; y < _by1; y++) Array.Clear(_tmp, y * n + _bx0, _bx1 - _bx0);
            for (int k = 0; k < part.Cut.Count; k++) Raster(part.Cut[k], _tmp);
            for (int y = _by0; y < _by1; y++)
                for (int i = y * n + _bx0, e = y * n + _bx1; i < e; i++)
                {
                    float t = _tmp[i];
                    if (t > 0f) _cov[i] *= t >= 1f ? 0f : 1f - t;
                }
        }

        /// <summary>Adds the cover of one outline (even and odd crossings) to a buffer, inside the box of the piece.</summary>
        private void Raster(float[] poly, float[] into)
        {
            int count = poly.Length / 2, n = _n;
            if (count < 3) return;
            if (_pts.Length < count * 2) _pts = new float[count * 2];
            if (_xs.Length < count) _xs = new float[count];
            float[] p = _pts, xs = _xs;
            float top = float.MaxValue, low = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                p[i * 2] = Tx(poly[i * 2]);
                float y = p[i * 2 + 1] = Ty(poly[i * 2 + 1]);
                if (y < top) top = y; if (y > low) low = y;
            }
            int ya = Math.Max(_by0, (int)Math.Floor(top)), yb = Math.Min(_by1 - 1, (int)Math.Floor(low));
            for (int y = ya; y <= yb; y++)
            {
                int row = y * n;
                for (int k = 0; k < 4; k++)
                {
                    float sy = y + (k + 0.5f) * 0.25f;
                    int c = 0;
                    float px = p[count * 2 - 2], py = p[count * 2 - 1];
                    for (int i = 0; i < count; i++)
                    {
                        float qx = p[i * 2], qy = p[i * 2 + 1];
                        if ((py <= sy) != (qy <= sy)) xs[c++] = px + (sy - py) * (qx - px) / (qy - py);
                        px = qx; py = qy;
                    }
                    for (int i = 1; i < c; i++)
                    {
                        float v = xs[i];
                        int j = i - 1;
                        while (j >= 0 && xs[j] > v) { xs[j + 1] = xs[j]; j--; }
                        xs[j + 1] = v;
                    }
                    for (int i = 0; i + 1 < c; i += 2)
                    {
                        float xa = xs[i], xb = xs[i + 1];
                        if (xa < _bx0) xa = _bx0;
                        if (xb > _bx1) xb = _bx1;
                        if (xb <= xa) continue;
                        int ia = (int)xa, ib = (int)xb;
                        if (ia == ib) { into[row + ia] += (xb - xa) * 0.25f; continue; }
                        into[row + ia] += (ia + 1 - xa) * 0.25f;
                        for (int x = ia + 1; x < ib; x++) into[row + x] += 0.25f;
                        if (ib < n) into[row + ib] += (xb - ib) * 0.25f;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ whole picture passes

        private void Erode(float[] from, float[] to, int d)
        {
            int n = _n, e = Math.Max(1, (int)Math.Round(d * 0.7f));
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = from[y * n + x];
                    if (v > 0f)
                    {
                        v = Math.Min(v, At(from, x - d, y)); v = Math.Min(v, At(from, x + d, y));
                        v = Math.Min(v, At(from, x, y - d)); v = Math.Min(v, At(from, x, y + d));
                        v = Math.Min(v, At(from, x - e, y - e)); v = Math.Min(v, At(from, x + e, y - e));
                        v = Math.Min(v, At(from, x - e, y + e)); v = Math.Min(v, At(from, x + e, y + e));
                    }
                    to[y * n + x] = v;
                }
        }

        private void Dilate(float[] from, float[] to, int d)
        {
            int n = _n, e = Math.Max(1, (int)Math.Round(d * 0.7f));
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = from[y * n + x];
                    if (v < 1f)
                    {
                        v = Math.Max(v, At(from, x - d, y)); v = Math.Max(v, At(from, x + d, y));
                        v = Math.Max(v, At(from, x, y - d)); v = Math.Max(v, At(from, x, y + d));
                        v = Math.Max(v, At(from, x - e, y - e)); v = Math.Max(v, At(from, x + e, y - e));
                        v = Math.Max(v, At(from, x - e, y + e)); v = Math.Max(v, At(from, x + e, y + e));
                    }
                    to[y * n + x] = v;
                }
        }

        private float At(float[] a, int x, int y) { return x < 0 || y < 0 || x >= _n || y >= _n ? 0f : a[y * _n + x]; }

        private void Blur(float[] from, float[] to, float[] work, int r)
        {
            int n = _n;
            float k = 1f / (r * 2 + 1);
            for (int y = 0; y < n; y++)
            {
                float sum = 0f;
                for (int x = -r; x <= r; x++) if (x >= 0 && x < n) sum += from[y * n + x];
                for (int x = 0; x < n; x++)
                {
                    work[y * n + x] = sum * k;
                    int a = x - r, b = x + r + 1;
                    if (a >= 0) sum -= from[y * n + a];
                    if (b < n) sum += from[y * n + b];
                }
            }
            for (int x = 0; x < n; x++)
            {
                float sum = 0f;
                for (int y = -r; y <= r; y++) if (y >= 0 && y < n) sum += work[y * n + x];
                for (int y = 0; y < n; y++)
                {
                    to[y * n + x] = sum * k;
                    int a = y - r, b = y + r + 1;
                    if (a >= 0) sum -= work[a * n + x];
                    if (b < n) sum += work[b * n + x];
                }
            }
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }

        private void Write(byte[] dst, bool flip, int family)
        {
            int n = _n;
            float fr, fg, fb;
            IconGlyphs.FamilyRgb(family, out fr, out fg, out fb);
            // Clear pixels keep the colour of the rim, so smaller copies of the picture get no dark fringe.
            byte er = (byte)(fr * 0.6f * 255f), eg = (byte)(fg * 0.6f * 255f), eb = (byte)(fb * 0.6f * 255f);
            for (int y = 0; y < n; y++)
            {
                int row = (flip ? n - 1 - y : y) * n * 4;
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x, o = row + x * 4;
                    float a = _mask[i];
                    if (a <= 0f) { dst[o] = er; dst[o + 1] = eg; dst[o + 2] = eb; dst[o + 3] = 0; continue; }
                    dst[o] = (byte)(Clamp01(_r[i]) * 255f + 0.5f);
                    dst[o + 1] = (byte)(Clamp01(_g[i]) * 255f + 0.5f);
                    dst[o + 2] = (byte)(Clamp01(_b[i]) * 255f + 0.5f);
                    dst[o + 3] = (byte)(Clamp01(a) * 255f + 0.5f);
                }
            }
        }
    }
}
