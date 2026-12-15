using System;
using System.IO;
using System.IO.Compression;

namespace TickerTown
{
    /// <summary>
    /// Minimal PNG reader for the game's art assets: 8-bit RGBA, RGB, gray (+alpha) and indexed
    /// images (with tRNS), all five row filters, no interlacing. Returns sprites in the engine's
    /// packed format (R | G &lt;&lt; 8 | B &lt;&lt; 16 | A &lt;&lt; 24).
    /// </summary>
    public static class PngDecoder
    {
        static int BE32(byte[] d, int i) => (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];

        public static Sprite Decode(byte[] data)
        {
            if (data == null || data.Length < 33 || data[0] != 137 || data[1] != 80 || data[2] != 78 || data[3] != 71)
                throw new FormatException("not a PNG");
            int w = 0, h = 0, depth = 0, type = 0;
            byte[] plte = null, trns = null;
            var idat = new MemoryStream();
            int pos = 8;
            while (pos + 8 <= data.Length)
            {
                int len = BE32(data, pos);
                string ct = new string(new[] { (char)data[pos + 4], (char)data[pos + 5], (char)data[pos + 6], (char)data[pos + 7] });
                int body = pos + 8;
                if (body + len > data.Length) throw new FormatException("truncated PNG chunk " + ct);
                if (ct == "IHDR")
                {
                    w = BE32(data, body); h = BE32(data, body + 4); depth = data[body + 8]; type = data[body + 9];
                    if (data[body + 12] != 0) throw new FormatException("interlaced PNGs are not supported");
                }
                else if (ct == "PLTE") { plte = new byte[len]; Array.Copy(data, body, plte, 0, len); }
                else if (ct == "tRNS") { trns = new byte[len]; Array.Copy(data, body, trns, 0, len); }
                else if (ct == "IDAT") idat.Write(data, body, len);
                else if (ct == "IEND") break;
                pos = body + len + 4;
            }
            if (w <= 0 || h <= 0) throw new FormatException("PNG without IHDR");
            if (depth != 8) throw new FormatException("only 8-bit PNGs are supported");
            int ch = type == 6 ? 4 : type == 2 ? 3 : type == 4 ? 2 : 1;
            int stride = w * ch;

            var raw = new byte[(stride + 1) * h];
            var z = idat.ToArray();
            using (var ms = new MemoryStream(z, 2, z.Length - 2)) // skip the 2-byte zlib header
            using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
            {
                int got = 0;
                while (got < raw.Length)
                {
                    int n = ds.Read(raw, got, raw.Length - got);
                    if (n <= 0) break;
                    got += n;
                }
                if (got < raw.Length) throw new FormatException("PNG data ended early");
            }

            // undo the row filters in place
            var cur = new byte[stride];
            var prev = new byte[stride];
            var px = new uint[w * h];
            for (int y = 0; y < h; y++)
            {
                int o = y * (stride + 1);
                int f = raw[o];
                for (int i = 0; i < stride; i++)
                {
                    int x = raw[o + 1 + i];
                    int a = i >= ch ? cur[i - ch] : 0, b = prev[i], c = i >= ch ? prev[i - ch] : 0;
                    switch (f)
                    {
                        case 1: x += a; break;
                        case 2: x += b; break;
                        case 3: x += (a + b) >> 1; break;
                        case 4:
                            {
                                int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                                x += pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
                                break;
                            }
                    }
                    cur[i] = (byte)x;
                }
                int row = y * w;
                for (int xx = 0; xx < w; xx++)
                {
                    int r, g, bl, al = 255;
                    switch (type)
                    {
                        case 6: r = cur[xx * 4]; g = cur[xx * 4 + 1]; bl = cur[xx * 4 + 2]; al = cur[xx * 4 + 3]; break;
                        case 2: r = cur[xx * 3]; g = cur[xx * 3 + 1]; bl = cur[xx * 3 + 2]; break;
                        case 4: r = g = bl = cur[xx * 2]; al = cur[xx * 2 + 1]; break;
                        case 0: r = g = bl = cur[xx]; break;
                        default:
                            {
                                int k = cur[xx];
                                if (plte == null || k * 3 + 2 >= plte.Length) { r = g = bl = 0; al = 0; break; }
                                r = plte[k * 3]; g = plte[k * 3 + 1]; bl = plte[k * 3 + 2];
                                al = trns != null && k < trns.Length ? trns[k] : 255;
                                break;
                            }
                    }
                    px[row + xx] = al == 0 ? 0u : (uint)(r | (g << 8) | (bl << 16) | (al << 24));
                }
                var t = prev; prev = cur; cur = t;
            }
            return new Sprite(w, h, px);
        }
    }
}
