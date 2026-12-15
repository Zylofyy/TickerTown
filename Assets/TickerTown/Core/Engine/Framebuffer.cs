using System;
using System.Collections.Generic;

namespace TickerTown
{
    public struct RectI
    {
        public int X, Y, W, H;

        public RectI(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }

        public int Right => X + W;
        public int Bottom => Y + H;
        public int CenterX => X + W / 2;
        public int CenterY => Y + H / 2;

        public bool Contains(int px, int py) => px >= X && py >= Y && px < X + W && py < Y + H;
        public RectI Inset(int d) => new RectI(X + d, Y + d, W - 2 * d, H - 2 * d);
        public RectI Offset(int dx, int dy) => new RectI(X + dx, Y + dy, W, H);

        public RectI Intersect(RectI o)
        {
            int x0 = Math.Max(X, o.X), y0 = Math.Max(Y, o.Y);
            int x1 = Math.Min(Right, o.Right), y1 = Math.Min(Bottom, o.Bottom);
            return new RectI(x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0));
        }

        /// <summary>Splits off a strip of the given height from the top.</summary>
        public RectI TakeTop(int h) => new RectI(X, Y, W, h);
        public RectI SkipTop(int h) => new RectI(X, Y + h, W, H - h);
        public RectI TakeLeft(int w) => new RectI(X, Y, w, H);
        public RectI SkipLeft(int w) => new RectI(X + w, Y, W - w, H);
    }

    /// <summary>A software framebuffer with clipping and basic pixel-art drawing primitives.</summary>
    public sealed class Framebuffer
    {
        public readonly int W, H;
        public readonly uint[] Px;
        int cx0, cy0, cx1, cy1;
        readonly Stack<RectI> clipStack = new Stack<RectI>();

        public Framebuffer(int w, int h)
        {
            W = w; H = h;
            Px = new uint[w * h];
            ResetClip();
        }

        public RectI Clip => new RectI(cx0, cy0, cx1 - cx0, cy1 - cy0);

        public void ResetClip() { cx0 = 0; cy0 = 0; cx1 = W; cy1 = H; clipStack.Clear(); }

        void SetClipRect(RectI r)
        {
            cx0 = Math.Max(0, r.X); cy0 = Math.Max(0, r.Y);
            cx1 = Math.Min(W, r.Right); cy1 = Math.Min(H, r.Bottom);
            if (cx1 < cx0) cx1 = cx0;
            if (cy1 < cy0) cy1 = cy0;
        }

        public void PushClip(RectI r)
        {
            clipStack.Push(Clip);
            SetClipRect(Clip.Intersect(r));
        }

        public void PopClip()
        {
            if (clipStack.Count > 0) SetClipRect(clipStack.Pop());
            else { cx0 = 0; cy0 = 0; cx1 = W; cy1 = H; }
        }

        public void Clear(uint c)
        {
            for (int i = 0; i < Px.Length; i++) Px[i] = c;
        }

        public void Set(int x, int y, uint c)
        {
            if (x < cx0 || y < cy0 || x >= cx1 || y >= cy1) return;
            Px[y * W + x] = c;
        }

        public uint Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return 0;
            return Px[y * W + x];
        }

        public void Blend(int x, int y, uint c, int alpha)
        {
            if (x < cx0 || y < cy0 || x >= cx1 || y >= cy1) return;
            int i = y * W + x;
            Px[i] = Pal.Mix(Px[i], c, alpha / 255f);
        }

        public void Fill(int x, int y, int w, int h, uint c)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0);
            int x1 = Math.Min(x + w, cx1), y1 = Math.Min(y + h, cy1);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = yy * W;
                for (int xx = x0; xx < x1; xx++) Px[row + xx] = c;
            }
        }

        public void Fill(RectI r, uint c) => Fill(r.X, r.Y, r.W, r.H, c);

        public void FillBlend(int x, int y, int w, int h, uint c, int alpha)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0);
            int x1 = Math.Min(x + w, cx1), y1 = Math.Min(y + h, cy1);
            float t = alpha / 255f;
            for (int yy = y0; yy < y1; yy++)
            {
                int row = yy * W;
                for (int xx = x0; xx < x1; xx++) Px[row + xx] = Pal.Mix(Px[row + xx], c, t);
            }
        }

        public void Multiply(int x, int y, int w, int h, float r, float g, float b)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0);
            int x1 = Math.Min(x + w, cx1), y1 = Math.Min(y + h, cy1);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = yy * W;
                for (int xx = x0; xx < x1; xx++) Px[row + xx] = Pal.Multiply(Px[row + xx], r, g, b);
            }
        }

        /// <summary>Checkerboard dither fill: pattern 0 = every other pixel, 1 = sparse (1 in 4).</summary>
        public void Dither(int x, int y, int w, int h, uint c, int pattern = 0)
        {
            int x0 = Math.Max(x, cx0), y0 = Math.Max(y, cy0);
            int x1 = Math.Min(x + w, cx1), y1 = Math.Min(y + h, cy1);
            for (int yy = y0; yy < y1; yy++)
            {
                for (int xx = x0; xx < x1; xx++)
                {
                    bool on = pattern == 0 ? ((xx + yy) & 1) == 0 : ((xx & 1) == 0 && (yy & 1) == 0);
                    if (on) Px[yy * W + xx] = c;
                }
            }
        }

        public void HLine(int x, int y, int w, uint c) => Fill(x, y, w, 1, c);
        public void VLine(int x, int y, int h, uint c) => Fill(x, y, 1, h, c);

        public void Box(int x, int y, int w, int h, uint c)
        {
            if (w <= 0 || h <= 0) return;
            HLine(x, y, w, c);
            HLine(x, y + h - 1, w, c);
            VLine(x, y, h, c);
            VLine(x + w - 1, y, h, c);
        }

        public void Box(RectI r, uint c) => Box(r.X, r.Y, r.W, r.H, c);

        /// <summary>Filled rectangle with 1px rounded (clipped) corners.</summary>
        public void RoundFill(int x, int y, int w, int h, uint c)
        {
            Fill(x + 1, y, w - 2, h, c);
            Fill(x, y + 1, 1, h - 2, c);
            Fill(x + w - 1, y + 1, 1, h - 2, c);
        }

        public void RoundBox(int x, int y, int w, int h, uint c)
        {
            HLine(x + 1, y, w - 2, c);
            HLine(x + 1, y + h - 1, w - 2, c);
            VLine(x, y + 1, h - 2, c);
            VLine(x + w - 1, y + 1, h - 2, c);
        }

        public void Line(int x0, int y0, int x1, int y1, uint c)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void FillCircle(int cx, int cy, int r, uint c)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r + r) Set(cx + x, cy + y, c);
        }

        public void FillEllipse(int cx, int cy, int rx, int ry, uint c)
        {
            if (rx <= 0 || ry <= 0) return;
            for (int y = -ry; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                {
                    float fx = x / (float)rx, fy = y / (float)ry;
                    if (fx * fx + fy * fy <= 1.0f) Set(cx + x, cy + y, c);
                }
        }

        public void Draw(Sprite s, int x, int y, bool flipX = false)
        {
            if (s == null) return;
            for (int sy = 0; sy < s.H; sy++)
            {
                int py = y + sy;
                if (py < cy0 || py >= cy1) continue;
                for (int sx = 0; sx < s.W; sx++)
                {
                    uint c = s.Px[sy * s.W + (flipX ? s.W - 1 - sx : sx)];
                    if ((c >> 24) == 0) continue;
                    int px = x + sx;
                    if (px < cx0 || px >= cx1) continue;
                    Px[py * W + px] = c;
                }
            }
        }

        public void DrawScaled(Sprite s, int x, int y, int scale, bool flipX = false)
        {
            if (s == null) return;
            if (scale <= 1) { Draw(s, x, y, flipX); return; }
            for (int sy = 0; sy < s.H; sy++)
                for (int sx = 0; sx < s.W; sx++)
                {
                    uint c = s.Px[sy * s.W + (flipX ? s.W - 1 - sx : sx)];
                    if ((c >> 24) == 0) continue;
                    Fill(x + sx * scale, y + sy * scale, scale, scale, c);
                }
        }

        /// <summary>Draws every opaque pixel of the sprite in a single colour (silhouettes, shadows).</summary>
        public void DrawTinted(Sprite s, int x, int y, uint tint, bool flipX = false)
        {
            if (s == null) return;
            for (int sy = 0; sy < s.H; sy++)
                for (int sx = 0; sx < s.W; sx++)
                {
                    uint c = s.Px[sy * s.W + (flipX ? s.W - 1 - sx : sx)];
                    if ((c >> 24) == 0) continue;
                    Set(x + sx, y + sy, tint);
                }
        }

        /// <summary>Copies an entire framebuffer into this one at an offset (opaque copy).</summary>
        public void Copy(Framebuffer src, int dx, int dy)
        {
            for (int sy = 0; sy < src.H; sy++)
            {
                int py = dy + sy;
                if (py < cy0 || py >= cy1) continue;
                int x0 = Math.Max(dx, cx0), x1 = Math.Min(dx + src.W, cx1);
                if (x1 <= x0) continue;
                Array.Copy(src.Px, sy * src.W + (x0 - dx), Px, py * W + x0, x1 - x0);
            }
        }

        public Sprite ToSprite() => new Sprite(W, H, (uint[])Px.Clone());

        // ---------------------------------------------------------------- alpha + light (2.5D stage)

        static uint Over(uint dst, uint src, uint a)
        {
            uint ia = 255 - a;
            uint r = ((src & 255) * a + (dst & 255) * ia) / 255;
            uint g = (((src >> 8) & 255) * a + ((dst >> 8) & 255) * ia) / 255;
            uint b = (((src >> 16) & 255) * a + ((dst >> 16) & 255) * ia) / 255;
            return r | (g << 8) | (b << 16) | 0xFF000000u;
        }

        /// <summary>Draws a region of a sprite (or all of it) with proper alpha blending.</summary>
        public void DrawAlpha(Sprite s, int x, int y, int sx0 = 0, int sy0 = 0, int w = -1, int h = -1, bool flipX = false)
        {
            if (s == null) return;
            if (w < 0) w = s.W;
            if (h < 0) h = s.H;
            int x0 = Math.Max(x, cx0), x1 = Math.Min(x + w, cx1);
            int y0 = Math.Max(y, cy0), y1 = Math.Min(y + h, cy1);
            if (x0 >= x1) return;
            for (int yy = y0; yy < y1; yy++)
            {
                int srow = (sy0 + yy - y) * s.W + sx0;
                int row = yy * W;
                if (!flipX && s.RowOpaque(sy0 + yy - y))
                {
                    Array.Copy(s.Px, srow + (x0 - x), Px, row + x0, x1 - x0);
                    continue;
                }
                for (int xx = x0; xx < x1; xx++)
                {
                    int lx = xx - x;
                    uint c = s.Px[srow + (flipX ? w - 1 - lx : lx)];
                    uint a = c >> 24;
                    if (a == 0) continue;
                    Px[row + xx] = a == 255 ? c : Over(Px[row + xx], c, a);
                }
            }
        }

        /// <summary>Darkens/tints an ellipse by blending `c` at `alpha` (0..255): soft shadows on the floor.</summary>
        public void BlendEllipse(int cx, int cy, int rx, int ry, uint c, int alpha)
        {
            if (rx <= 0 || ry <= 0 || alpha <= 0) return;
            uint a = (uint)Math.Min(255, alpha);
            for (int y = Math.Max(cy - ry, cy0); y <= Math.Min(cy + ry, cy1 - 1); y++)
            {
                float fy = (y - cy) / (float)ry;
                int half = (int)(rx * Math.Sqrt(Math.Max(0, 1 - fy * fy)));
                for (int x = Math.Max(cx - half, cx0); x <= Math.Min(cx + half, cx1 - 1); x++) Px[y * W + x] = Over(Px[y * W + x], c, a);
            }
        }

        /// <summary>
        /// A mirror image of a standing sprite on a polished floor: flipped vertically below `feetY`,
        /// blended at `alpha` and fading out over `fade` rows.
        /// </summary>
        public void DrawReflection(Sprite s, int x, int feetY, bool flipX, float alpha, int fade)
        {
            if (s == null || alpha <= 0) return;
            for (int r = 0; r < Math.Min(fade, s.H); r++)
            {
                int y = feetY + r;
                if (y < cy0 || y >= cy1) continue;
                float k = alpha * (1 - r / (float)fade);
                if (k <= 0.01f) break;
                int sy = s.H - 1 - r;
                for (int sx = 0; sx < s.W; sx++)
                {
                    int px = x + sx;
                    if (px < cx0 || px >= cx1) continue;
                    uint c = s.Px[sy * s.W + (flipX ? s.W - 1 - sx : sx)];
                    if ((c >> 24) == 0) continue;
                    Px[y * W + px] = Over(Px[y * W + px], c, (uint)(k * 255));
                }
            }
        }

        /// <summary>Draws a horizontally wrapping strip (scrolling backdrops) across [x0, x1).</summary>
        public void DrawWrapped(Sprite s, int offset, int y, int x0, int x1)
        {
            if (s == null) return;
            int start = -(((offset % s.W) + s.W) % s.W);
            for (int x = x0 + start; x < x1; x += s.W) DrawAlpha(s, x, y);
        }

        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>Banded threshold for pixel-art light: quantises v (0..1) into `bands` steps with ordered dither.</summary>
        static float Band(float v, int x, int y, int bands)
        {
            float q = v * bands + (Bayer4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f - 0.5f;
            return Math.Max(0, (float)Math.Floor(q + 0.5f)) / bands;
        }

        void AddAt(int i, uint color, float k)
        {
            uint d = Px[i];
            int r = (int)(d & 255) + (int)((color & 255) * k);
            int g = (int)((d >> 8) & 255) + (int)(((color >> 8) & 255) * k);
            int b = (int)((d >> 16) & 255) + (int)(((color >> 16) & 255) * k);
            Px[i] = (uint)Math.Min(255, r) | ((uint)Math.Min(255, g) << 8) | ((uint)Math.Min(255, b) << 16) | 0xFF000000u;
        }

        /// <summary>Additive elliptical light pool with a soft, banded falloff.</summary>
        public void AddGlow(int cx, int cy, int rx, int ry, uint color, float intensity, int bands = 5)
        {
            if (intensity <= 0.003f || rx <= 0 || ry <= 0) return;
            int x0 = Math.Max(cx - rx, cx0), x1 = Math.Min(cx + rx + 1, cx1);
            int y0 = Math.Max(cy - ry, cy0), y1 = Math.Min(cy + ry + 1, cy1);
            float irx = 1f / rx, iry = 1f / ry;
            for (int y = y0; y < y1; y++)
            {
                float fy = (y - cy) * iry;
                int row = y * W;
                for (int x = x0; x < x1; x++)
                {
                    float fx = (x - cx) * irx;
                    float d2 = fx * fx + fy * fy;
                    if (d2 >= 1) continue;
                    float k = (1 - d2) * (1 - d2);
                    k = Band(k, x, y, bands) * intensity;
                    if (k > 0) AddAt(row + x, color, k);
                }
            }
        }

        /// <summary>Additive filled polygon (light shafts) fading from `top` to `bottom` intensity down its height.</summary>
        public void AddPoly(int[] pts, uint color, float top, float bottom, int bands = 6)
        {
            if (pts == null || pts.Length < 6 || (top <= 0.003f && bottom <= 0.003f)) return;
            int n = pts.Length / 2, minY = int.MaxValue, maxY = int.MinValue;
            for (int i = 0; i < n; i++) { minY = Math.Min(minY, pts[i * 2 + 1]); maxY = Math.Max(maxY, pts[i * 2 + 1]); }
            var xs = new float[n];
            for (int y = Math.Max(minY, cy0); y < Math.Min(maxY, cy1); y++)
            {
                float fy = y + 0.5f;
                int cnt = 0;
                for (int i = 0; i < n; i++)
                {
                    float ax = pts[i * 2], ay = pts[i * 2 + 1], bx = pts[((i + 1) % n) * 2], by = pts[((i + 1) % n) * 2 + 1];
                    if ((ay <= fy && by > fy) || (by <= fy && ay > fy)) xs[cnt++] = ax + (fy - ay) / (by - ay) * (bx - ax);
                }
                Array.Sort(xs, 0, cnt);
                float t = maxY > minY ? (y - minY) / (float)(maxY - minY) : 0;
                float v = top + (bottom - top) * t;
                int row = y * W;
                for (int k = 0; k + 1 < cnt; k += 2)
                {
                    int xa = Math.Max(cx0, (int)Math.Ceiling(xs[k] - 0.5f)), xb = Math.Min(cx1, (int)Math.Floor(xs[k + 1] + 0.5f));
                    for (int x = xa; x < xb; x++)
                    {
                        float q = Band(v, x, y, bands);
                        if (q > 0) AddAt(row + x, color, q);
                    }
                }
            }
        }
    }
}
