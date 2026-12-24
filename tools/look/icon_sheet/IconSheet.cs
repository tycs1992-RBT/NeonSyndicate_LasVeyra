using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using NeonSyndicate;

/// <summary>
/// Paints the icon sheets outside Unity with the game's own engine-free code (UI/IconGlyphs*.cs): one sheet of all icons
/// at 128 pixels, one at 28 (the size on the HUD) and one at 48, on the colour of the game's panels, with names under
/// them. Run it with tools/look/icon_sheet/icon_sheet.sh; the pictures go to Builds/Look/F4/icons (never into Assets).
/// </summary>
public static class IconSheet
{
    private static readonly byte[] Back = { 14, 16, 28 };
    private static readonly string[] Font =
    {
        "A010101111101101", "B110101110101110", "C011100100100011", "D110101101101110", "E111100110100111", "F111100110100100", "G011100101101011",
        "H101101111101101", "I111010010010111", "J001001001101010", "K101101110101101", "L100100100100111", "M101111111101101", "N110101101101101",
        "O010101101101010", "P110101110100100", "Q010101101110011", "R110101110101101", "S011100010001110", "T111010010010010", "U101101101101111",
        "V101101101101010", "W101101111111101", "X101101010101101", "Y101101010010010", "Z111001010100111", "0111101101101111", "1010110010010111",
        "2110001010100111", "3110001010001110", "4101101111001001", "5111100110001110", "6011100111101111", "7111001010010010", "8111101111101111",
        "9111101111001110", "'010010000000000"
    };

    public static int Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(dir);
        IconPainter painter = new IconPainter();
        int total = 0;
        for (int k = 0; k < IconGlyphs.Kinds; k++) total += IconGlyphs.Count((IconKind)k);
        byte[][] icons = new byte[total][];
        string[] names = new string[total];
        int[] kinds = new int[total];
        // Once to warm the code up, then timed.
        byte[] scratch = new byte[128 * 128 * 4];
        for (int k = 0; k < IconGlyphs.Kinds; k++) painter.Paint((IconKind)k, 0, 0, 128, scratch, false);
        double worst = 0.0, sum = 0.0;
        string worstName = "";
        int at = 0;
        for (int k = 0; k < IconGlyphs.Kinds; k++)
            for (int id = 0; id < IconGlyphs.Count((IconKind)k); id++)
            {
                byte[] px = new byte[128 * 128 * 4];
                Stopwatch w = Stopwatch.StartNew();
                painter.Paint((IconKind)k, id, IconGlyphs.FamilyOf((IconKind)k, id), 128, px, false);
                double ms = w.Elapsed.TotalMilliseconds;
                sum += ms;
                if (ms > worst) { worst = ms; worstName = IconGlyphs.Name((IconKind)k, id); }
                icons[at] = px; names[at] = IconGlyphs.Name((IconKind)k, id); kinds[at] = k; at++;
            }
        Console.WriteLine("icons " + total + "  mean " + (sum / total).ToString("0.000") + " ms  worst " + worst.ToString("0.000") + " ms (" + worstName + ")");
        Sheet(Path.Combine(dir, "sheet_128.png"), icons, names, kinds, 128, 150, 150, 10, 2, 0, total);
        Sheet(Path.Combine(dir, "sheet_48.png"), icons, names, kinds, 48, 96, 68, 12, 1, 0, total);
        Sheet(Path.Combine(dir, "sheet_28.png"), icons, names, kinds, 28, 84, 46, 14, 1, 0, total);
        // The big sheet again in pages, so each can be looked at closely.
        for (int page = 0, from = 0; from < total; page++, from += 40)
            Sheet(Path.Combine(dir, "sheet_128_page" + (page + 1) + ".png"), icons, names, kinds, 128, 150, 150, 10, 2, from, Math.Min(total, from + 40));
        // The same glyphs in the other families, to see that every family reads.
        Families(Path.Combine(dir, "sheet_families.png"), painter);
        Numbers(painter);
        return 0;
    }

    /// <summary>Prints the two numbers the tests hold: the nearest pair of each kind and the most a glyph leaves its plate.</summary>
    private static void Numbers(IconPainter painter)
    {
        for (int k = 0; k < IconGlyphs.Kinds; k++)
        {
            IconKind kind = (IconKind)k;
            int n = IconGlyphs.Count(kind);
            float[][] cover = new float[n][];
            float[] plate = painter.Plate(kind, 32);
            double worstOut = 0; string outName = "";
            float[] plain = painter.Cover(kind, -1, 32);
            double leastCover = 9, leastPlain = 9;
            for (int i = 0; i < n; i++)
            {
                cover[i] = painter.Cover(kind, i, 32);
                double all = 0, outside = 0;
                for (int j = 0; j < cover[i].Length; j++) { all += cover[i][j]; outside += cover[i][j] * (1f - plate[j]); }
                double fromPlain = 0;
                for (int j = 0; j < plain.Length; j++) fromPlain += Math.Abs(cover[i][j] - plain[j]);
                leastCover = Math.Min(leastCover, all / plain.Length); leastPlain = Math.Min(leastPlain, fromPlain / plain.Length);
                if (outside / all > worstOut) { worstOut = outside / all; outName = IconGlyphs.Name(kind, i); }
            }
            double nearest = 9; string pair = "";
            for (int a = 0; a < n; a++)
                for (int b = a + 1; b < n; b++)
                {
                    double d = 0;
                    for (int j = 0; j < cover[a].Length; j++) d += Math.Abs(cover[a][j] - cover[b][j]);
                    d /= cover[a].Length;
                    if (d < nearest) { nearest = d; pair = IconGlyphs.Name(kind, a) + " / " + IconGlyphs.Name(kind, b); }
                }
            Console.WriteLine(kind + ": nearest pair " + nearest.ToString("0.000") + " (" + pair + ")  most outside " + (worstOut * 100).ToString("0.0") + "% (" + outName + ")  least cover " + leastCover.ToString("0.000") + "  least from plain gem " + leastPlain.ToString("0.000"));
        }
    }

    private static void Families(string path, IconPainter painter)
    {
        IconKind[] kinds = { IconKind.Trait, IconKind.Trait, IconKind.Trait, IconKind.Form, IconKind.Artifact, IconKind.Answer, IconKind.Power, IconKind.Strain, IconKind.Facet, IconKind.Crystal };
        int[] ids = { 1, 21, 4, 2, 7, 1, 99, 99, 99, 99 };
        int cols = kinds.Length, cell = 140, w = cols * cell, h = 4 * cell;
        byte[] img = Blank(w, h);
        byte[] px = new byte[128 * 128 * 4];
        for (int f = 0; f < 4; f++)
            for (int c = 0; c < cols; c++)
            {
                painter.Paint(kinds[c], ids[c], f, 128, px, false);
                Blit(img, w, px, 128, c * cell + 6, f * cell + 6, 128);
            }
        Png(path, img, w, h);
    }

    private static void Sheet(string path, byte[][] icons, string[] names, int[] kinds, int size, int cw, int ch, int cols, int font, int from, int to)
    {
        int count = to - from, rows = (count + cols - 1) / cols, w = cols * cw, h = rows * ch;
        byte[] img = Blank(w, h);
        for (int i = 0; i < count; i++)
        {
            int x = (i % cols) * cw, y = (i / cols) * ch;
            Blit(img, w, icons[from + i], 128, x + (cw - size) / 2, y + 2, size);
            Label(img, w, h, names[from + i], x + cw / 2, y + size + 5, font, cw - 2);
        }
        Png(path, img, w, h);
    }

    private static byte[] Blank(int w, int h)
    {
        byte[] img = new byte[w * h * 3];
        for (int i = 0; i < img.Length; i += 3) { img[i] = Back[0]; img[i + 1] = Back[1]; img[i + 2] = Back[2]; }
        return img;
    }

    /// <summary>Draws a picture at a smaller size by averaging the pixels each new pixel covers (what a smaller copy on the card does).</summary>
    private static void Blit(byte[] img, int w, byte[] src, int n, int ox, int oy, int size)
    {
        double step = (double)n / size;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                double r = 0, g = 0, b = 0, a = 0, area = 0;
                double x0 = x * step, x1 = (x + 1) * step, y0 = y * step, y1 = (y + 1) * step;
                for (int sy = (int)y0; sy < Math.Ceiling(y1) && sy < n; sy++)
                    for (int sx = (int)x0; sx < Math.Ceiling(x1) && sx < n; sx++)
                    {
                        double wgt = (Math.Min(x1, sx + 1) - Math.Max(x0, sx)) * (Math.Min(y1, sy + 1) - Math.Max(y0, sy));
                        int o = (sy * n + sx) * 4;
                        double al = src[o + 3] / 255.0 * wgt;
                        r += src[o] * al; g += src[o + 1] * al; b += src[o + 2] * al; a += al; area += wgt;
                    }
                if (a <= 0) continue;
                double cover = a / area;
                int d = ((oy + y) * w + ox + x) * 3;
                img[d] = (byte)(img[d] * (1 - cover) + r / a * cover);
                img[d + 1] = (byte)(img[d + 1] * (1 - cover) + g / a * cover);
                img[d + 2] = (byte)(img[d + 2] * (1 - cover) + b / a * cover);
            }
    }

    private static void Label(byte[] img, int w, int h, string text, int cx, int y, int scale, int room)
    {
        text = text.ToUpperInvariant();
        // Two lines when the name is too long for its cell.
        int width = text.Length * 4 * scale;
        if (width > room && text.IndexOf(' ') > 0)
        {
            int cut = text.LastIndexOf(' ', Math.Min(text.Length - 1, room / (4 * scale)));
            if (cut <= 0) cut = text.IndexOf(' ');
            Label(img, w, h, text.Substring(0, cut), cx, y, scale, 100000);
            Label(img, w, h, text.Substring(cut + 1), cx, y + 6 * scale, scale, 100000);
            return;
        }
        int x = cx - width / 2;
        for (int i = 0; i < text.Length; i++, x += 4 * scale)
        {
            string bits = null;
            for (int f = 0; f < Font.Length; f++) if (Font[f][0] == text[i]) { bits = Font[f]; break; }
            if (bits == null) continue;
            for (int b = 0; b < 15; b++)
            {
                if (bits[b + 1] != '1') continue;
                for (int sy = 0; sy < scale; sy++)
                    for (int sx = 0; sx < scale; sx++)
                    {
                        int px = x + (b % 3) * scale + sx, py = y + (b / 3) * scale + sy;
                        if (px < 0 || py < 0 || px >= w || py >= h) continue;
                        int d = (py * w + px) * 3;
                        img[d] = 196; img[d + 1] = 204; img[d + 2] = 220;
                    }
            }
        }
    }

    private static readonly uint[] Crc = MakeCrc();

    private static uint[] MakeCrc()
    {
        uint[] t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        byte[] head = { (byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length, (byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3] };
        s.Write(head, 0, 8);
        s.Write(data, 0, data.Length);
        uint c = 0xFFFFFFFFu;
        for (int i = 4; i < 8; i++) c = Crc[(c ^ head[i]) & 0xFF] ^ (c >> 8);
        for (int i = 0; i < data.Length; i++) c = Crc[(c ^ data[i]) & 0xFF] ^ (c >> 8);
        c ^= 0xFFFFFFFFu;
        s.Write(new[] { (byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c }, 0, 4);
    }

    private static void Png(string path, byte[] rgb, int w, int h)
    {
        using (FileStream f = File.Create(path))
        {
            f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            Chunk(f, "IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0 });
            using (MemoryStream packed = new MemoryStream())
            {
                using (ZLibStream z = new ZLibStream(packed, CompressionLevel.Optimal, true))
                    for (int y = 0; y < h; y++)
                    {
                        z.WriteByte(0);
                        z.Write(rgb, y * w * 3, w * 3);
                    }
                Chunk(f, "IDAT", packed.ToArray());
            }
            Chunk(f, "IEND", new byte[0]);
        }
        Console.WriteLine("wrote " + path + "  " + w + " x " + h);
    }
}
