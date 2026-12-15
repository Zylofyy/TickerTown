using System;

namespace TickerTown
{
    public sealed class Sprite
    {
        public readonly int W, H;
        public readonly uint[] Px;

        public Sprite(int w, int h, uint[] px = null)
        {
            W = w; H = h;
            Px = px ?? new uint[w * h];
        }

        public uint Get(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? 0u : Px[y * W + x];

        bool[] opaqueRows;

        /// <summary>True when every pixel in row y is fully opaque (lets big blits copy whole rows).
        /// Computed once, so only use it on sprites whose pixels don't change afterwards.</summary>
        public bool RowOpaque(int y)
        {
            if (opaqueRows == null)
            {
                var o = new bool[H];
                for (int yy = 0; yy < H; yy++)
                {
                    bool all = true;
                    for (int xx = 0, i = yy * W; xx < W && all; xx++, i++) all = (Px[i] >> 24) == 255;
                    o[yy] = all;
                }
                opaqueRows = o;
            }
            return opaqueRows[y];
        }

        public Sprite Recolor(uint from, uint to)
        {
            var p = (uint[])Px.Clone();
            for (int i = 0; i < p.Length; i++) if (p[i] == from) p[i] = to;
            return new Sprite(W, H, p);
        }

        public Sprite Tint(float r, float g, float b)
        {
            var p = (uint[])Px.Clone();
            for (int i = 0; i < p.Length; i++) if ((p[i] >> 24) != 0) p[i] = Pal.Multiply(p[i], r, g, b);
            return new Sprite(W, H, p);
        }

        public Sprite FlipX()
        {
            var p = new uint[Px.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    p[y * W + x] = Px[y * W + (W - 1 - x)];
            return new Sprite(W, H, p);
        }
    }

    /// <summary>Builds sprites from palette-character string art.</summary>
    public static class Art
    {
        /// <summary>
        /// Parses string-art rows. Letters map through <see cref="Pal.FromChar"/>, '.' or ' ' is transparent,
        /// and digits 0-9 index into <paramref name="slots"/> for recolourable parts.
        /// </summary>
        public static Sprite Parse(string[] rows, params uint[] slots)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Math.Max(w, r.Length);
            var s = new Sprite(w, h);
            for (int y = 0; y < h; y++)
            {
                var row = rows[y];
                for (int x = 0; x < row.Length; x++)
                {
                    char c = row[x];
                    uint col;
                    if (c >= '0' && c <= '9')
                    {
                        int i = c - '0';
                        col = slots != null && i < slots.Length ? slots[i] : 0u;
                    }
                    else col = Pal.FromChar(c);
                    s.Px[y * w + x] = col;
                }
            }
            return s;
        }
    }

    /// <summary>
    /// A small paint surface used to procedurally build sprites (portraits, bodies, props)
    /// with helpers for shapes, auto-outlining and simple shading.
    /// </summary>
    public sealed class Canvas
    {
        public readonly int W, H;
        public readonly uint[] Px;

        public Canvas(int w, int h) { W = w; H = h; Px = new uint[w * h]; }

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public uint Get(int x, int y) => In(x, y) ? Px[y * W + x] : 0u;
        public bool Opaque(int x, int y) => (Get(x, y) >> 24) != 0;
        public void Set(int x, int y, uint c) { if (In(x, y)) Px[y * W + x] = c; }

        public void Rect(int x, int y, int w, int h, uint c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++) Set(xx, yy, c);
        }

        /// <summary>Ellipse centred on a (possibly half-pixel) centre.</summary>
        public void Ellipse(float cx, float cy, float rx, float ry, uint c)
        {
            for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
                for (int x = (int)(cx - rx - 1); x <= (int)(cx + rx + 1); x++)
                {
                    float fx = (x + 0.5f - cx) / rx, fy = (y + 0.5f - cy) / ry;
                    if (fx * fx + fy * fy <= 1f) Set(x, y, c);
                }
        }

        /// <summary>Trapezoid spanning rows y0..y1 with linearly interpolated left/right edges.</summary>
        public void Trap(int y0, int y1, float l0, float r0, float l1, float r1, uint c)
        {
            for (int y = y0; y <= y1; y++)
            {
                float t = y1 == y0 ? 0 : (y - y0) / (float)(y1 - y0);
                int l = (int)Math.Round(l0 + (l1 - l0) * t), r = (int)Math.Round(r0 + (r1 - r0) * t);
                for (int x = l; x <= r; x++) Set(x, y, c);
            }
        }

        public void Stamp(Sprite s, int x, int y, bool flip = false)
        {
            for (int sy = 0; sy < s.H; sy++)
                for (int sx = 0; sx < s.W; sx++)
                {
                    uint c = s.Px[sy * s.W + (flip ? s.W - 1 - sx : sx)];
                    if ((c >> 24) != 0) Set(x + sx, y + sy, c);
                }
        }

        /// <summary>Replaces colour <paramref name="from"/> with <paramref name="to"/> inside a region.</summary>
        public void Replace(uint from, uint to, int x = 0, int y = 0, int w = -1, int h = -1)
        {
            if (w < 0) w = W; if (h < 0) h = H;
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    if (Get(xx, yy) == from) Set(xx, yy, to);
        }

        /// <summary>Adds a 1px outline around all opaque pixels (4-neighbourhood).</summary>
        public void Outline(uint c)
        {
            var add = new bool[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (Opaque(x, y)) continue;
                    if (Opaque(x - 1, y) || Opaque(x + 1, y) || Opaque(x, y - 1) || Opaque(x, y + 1)) add[y * W + x] = true;
                }
            for (int i = 0; i < add.Length; i++) if (add[i]) Px[i] = c;
        }

        /// <summary>Darkens pixels of colour <paramref name="baseCol"/> that border transparency on the right/bottom edges.</summary>
        public void EdgeShade(uint baseCol, uint shade, int depth = 1)
        {
            var mark = new bool[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (Get(x, y) != baseCol) continue;
                    for (int d = 1; d <= depth; d++)
                        if (Get(x + d, y) != baseCol && !SameFamily(Get(x + d, y), shade)) { mark[y * W + x] = true; break; }
                }
            for (int i = 0; i < mark.Length; i++) if (mark[i]) Px[i] = shade;
        }

        static bool SameFamily(uint a, uint b) => a == b;

        public Sprite ToSprite() => new Sprite(W, H, (uint[])Px.Clone());
    }
}
