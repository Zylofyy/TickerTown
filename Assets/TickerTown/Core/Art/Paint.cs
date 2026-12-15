using System;

namespace TickerTown
{
    /// <summary>Reusable pixel-art painting primitives for backgrounds and props.</summary>
    public static class Paint
    {
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        public static bool Dith(int x, int y, float t) => t * 16 > Bayer[(y & 3) * 4 + (x & 3)] + 0.5f;

        /// <summary>Vertical gradient through several colours with ordered dithering.</summary>
        public static void Grad(Framebuffer fb, int x, int y, int w, int h, params uint[] stops)
        {
            for (int yy = 0; yy < h; yy++)
            {
                float f = h <= 1 ? 0 : yy / (float)(h - 1) * (stops.Length - 1);
                int i = Math.Min(stops.Length - 2, (int)f);
                float t = f - i;
                for (int xx = 0; xx < w; xx++)
                    fb.Set(x + xx, y + yy, Dith(x + xx, y + yy, t) ? stops[i + 1] : stops[i]);
            }
        }

        public static void Planks(Framebuffer fb, int x, int y, int w, int h, uint a, uint b, uint line, int plankH = 6)
        {
            var r = new Rng(77);
            for (int yy = 0; yy < h; yy += plankH)
            {
                int off = r.Range(0, 40);
                fb.Fill(x, y + yy, w, Math.Min(plankH, h - yy), (yy / plankH) % 2 == 0 ? a : b);
                fb.HLine(x, y + yy, w, line);
                for (int xx = off; xx < w; xx += 52 + r.Range(0, 30)) fb.VLine(x + xx, y + yy, Math.Min(plankH, h - yy), line);
            }
        }

        public static void Checker(Framebuffer fb, int x, int y, int w, int h, uint a, uint b, int size)
        {
            for (int yy = 0; yy < h; yy++)
                for (int xx = 0; xx < w; xx++)
                    fb.Set(x + xx, y + yy, (((xx / size) + (yy / size)) & 1) == 0 ? a : b);
        }

        /// <summary>Perspective tile floor: rows get taller towards the viewer.</summary>
        public static void TileFloor(Framebuffer fb, int x, int y, int w, int h, uint a, uint b, uint line)
        {
            int yy = 0, row = 0;
            float rh = 5;
            while (yy < h)
            {
                int rhi = (int)rh;
                int tw = 10 + row * 5;
                int shift = (Game.W / 2) % tw;
                for (int xx = 0; xx < w; xx++)
                {
                    bool alt = (((xx + shift) / tw) + row) % 2 == 0;
                    fb.Fill(x + xx, y + yy, 1, Math.Min(rhi, h - yy), alt ? a : b);
                }
                fb.HLine(x, y + yy, w, line);
                yy += rhi; row++; rh *= 1.25f;
            }
        }

        public static void Stripes(Framebuffer fb, int x, int y, int w, int h, uint a, uint b, int period, int width)
        {
            fb.Fill(x, y, w, h, a);
            for (int xx = 0; xx < w; xx++) if (xx % period < width) fb.Fill(x + xx, y, 1, h, b);
        }

        public static void Bricks(Framebuffer fb, int x, int y, int w, int h, uint brick, uint brick2, uint mortar)
        {
            fb.Fill(x, y, w, h, mortar);
            var r = new Rng(5);
            for (int yy = 0; yy < h; yy += 6)
            {
                int off = (yy / 6) % 2 == 0 ? 0 : 7;
                for (int xx = -off; xx < w; xx += 14)
                {
                    uint c = r.Chance(0.3) ? brick2 : brick;
                    fb.Fill(x + Math.Max(0, xx), y + yy, Math.Min(13, w - Math.Max(0, xx)) - (xx < 0 ? -xx : 0), 5, c);
                }
            }
        }

        public static uint SkyTop(int bucket) => bucket == 0 ? Pal.Ink : bucket == 1 ? Pal.DeepBlue : bucket == 2 ? Pal.Blue : Pal.Plum;
        public static uint SkyMid(int bucket) => bucket == 0 ? Pal.Navy : bucket == 1 ? Pal.Pink : bucket == 2 ? Pal.Cyan : Pal.Salmon;
        public static uint SkyLow(int bucket) => bucket == 0 ? Pal.Slate : bucket == 1 ? Pal.Gold : bucket == 2 ? Pal.White : Pal.Orange;

        /// <summary>0 night, 1 morning, 2 day, 3 evening.</summary>
        public static int Bucket(int hour)
        {
            if (hour >= 21 || hour < 6) return 0;
            if (hour < 9) return 1;
            if (hour < 17) return 2;
            return 3;
        }

        public static void Sky(Framebuffer fb, int x, int y, int w, int h, int bucket, int seed = 1)
        {
            Grad(fb, x, y, w, h, SkyTop(bucket), SkyMid(bucket), SkyLow(bucket));
            if (bucket == 0)
            {
                var r = new Rng((ulong)(seed + 11));
                for (int i = 0; i < w * h / 90; i++) fb.Set(x + r.Range(0, w), y + r.Range(0, h * 2 / 3), r.Chance(0.3) ? Pal.White : Pal.Gray);
            }
            if (bucket == 2)
            {
                var r = new Rng((ulong)(seed + 3));
                for (int i = 0; i < 3; i++) Cloud(fb, x + r.Range(0, w), y + r.Range(4, Math.Max(6, h / 2)), 8 + r.Range(0, 10));
            }
        }

        public static void Cloud(Framebuffer fb, int cx, int cy, int s)
        {
            fb.FillEllipse(cx, cy, s, s / 3 + 1, Pal.White);
            fb.FillEllipse(cx - s / 2, cy + 1, s / 2, s / 4 + 1, Pal.White);
            fb.FillEllipse(cx + s / 3, cy - 2, s / 2, s / 3, Pal.White);
            fb.HLine(cx - s, cy + s / 3, s * 2, Pal.Silver);
        }

        /// <summary>City skyline silhouette with optional lit windows.</summary>
        public static void Skyline(Framebuffer fb, int x, int y, int w, int h, uint col, uint lit, int seed, bool lights)
        {
            var r = new Rng((ulong)seed);
            int xx = 0;
            fb.PushClip(new RectI(x, y, w, h));
            while (xx < w)
            {
                int bw = 8 + r.Range(0, 18);
                int bh = h / 3 + r.Range(0, h * 2 / 3);
                fb.Fill(x + xx, y + h - bh, bw, bh, col);
                if (r.Chance(0.25)) fb.Fill(x + xx + bw / 2 - 1, y + h - bh - 5, 2, 5, col);
                if (lights)
                    for (int wy = y + h - bh + 3; wy < y + h - 2; wy += 4)
                        for (int wx = x + xx + 2; wx < x + xx + bw - 2; wx += 3)
                            if (r.Chance(0.35)) fb.Set(wx, wy, lit);
                xx += bw + r.Range(0, 3);
            }
            fb.PopClip();
        }

        public static void Window(Framebuffer fb, int x, int y, int w, int h, int bucket, uint frame, int seed, int panesX = 2, int panesY = 2)
        {
            fb.Fill(x - 3, y - 3, w + 6, h + 6, frame);
            fb.PushClip(new RectI(x, y, w, h));
            Sky(fb, x, y, w, h, bucket, seed);
            Skyline(fb, x, y + h / 3, w, h * 2 / 3, bucket == 0 ? Pal.Navy : bucket == 2 ? Pal.Steel : Pal.Slate, bucket == 0 ? Pal.Yellow : Pal.Silver, seed, bucket == 0 || bucket == 3);
            uint mull = Pal.Scale(frame, 0.8f);
            for (int i = 1; i < panesX; i++) fb.Fill(x + i * w / panesX - 1, y, 2, h, mull);
            for (int i = 1; i < panesY; i++) fb.Fill(x, y + i * h / panesY - 1, w, 2, mull);
            // glare
            for (int i = 0; i < Math.Min(w, h) / 2; i++) fb.Blend(x + 4 + i, y + h - 6 - i, Pal.White, 60);
            fb.PopClip();
            fb.Fill(x - 5, y + h + 3, w + 10, 3, Pal.Scale(frame, 1.15f));
        }

        public static void Plant(Framebuffer fb, int x, int bottom, int size, uint pot)
        {
            int pw = size, ph = size;
            fb.Fill(x - pw / 2, bottom - ph, pw, ph, pot);
            fb.Fill(x - pw / 2 - 1, bottom - ph, pw + 2, 2, Pal.Scale(pot, 1.2f));
            fb.Fill(x + pw / 2 - 2, bottom - ph + 2, 2, ph - 2, Pal.Scale(pot, 0.75f));
            var r = new Rng((ulong)(x * 31 + bottom));
            for (int i = 0; i < 9; i++)
            {
                int lx = x + r.Range(-size, size + 1), ly = bottom - ph - r.Range(2, size * 2 + 2);
                fb.FillEllipse(lx, ly, 3 + size / 4, 2 + size / 6, r.Chance(0.5) ? Pal.Green : Pal.Forest);
                fb.Set(lx - 1, ly - 1, Pal.Lime);
            }
        }

        public static void PendantLamp(Framebuffer fb, int x, int top, int len, uint shade, bool lit)
        {
            fb.VLine(x, top, len, Pal.Ink);
            fb.Fill(x - 6, top + len, 13, 4, shade);
            fb.Fill(x - 7, top + len + 4, 15, 2, Pal.Scale(shade, 0.8f));
            if (lit)
            {
                fb.Fill(x - 3, top + len + 6, 7, 2, Pal.Yellow);
                for (int i = 0; i < 26; i++) fb.FillBlend(x - 4 - i, top + len + 8 + i, 9 + i * 2, 1, Pal.Yellow, 18);
            }
        }

        public static void Frame(Framebuffer fb, int x, int y, int w, int h, uint frame, uint inner)
        {
            fb.Fill(x, y, w, h, frame);
            fb.Fill(x + 2, y + 2, w - 4, h - 4, inner);
            fb.HLine(x, y, w, Pal.Scale(frame, 1.2f));
        }

        public static void Shelf(Framebuffer fb, int x, int y, int w, uint wood, int seed)
        {
            fb.Fill(x, y, w, 3, wood);
            fb.HLine(x, y + 3, w, Pal.Scale(wood, 0.6f));
            var r = new Rng((ulong)seed);
            uint[] books = { Pal.Red, Pal.DeepBlue, Pal.Green, Pal.Gold, Pal.Plum, Pal.Rust, Pal.Teal, Pal.Beige };
            int bx = x + 2;
            while (bx < x + w - 4)
            {
                int bw = 2 + r.Range(0, 3), bh = 8 + r.Range(0, 5);
                if (r.Chance(0.12)) { bx += 4; continue; }
                uint c = r.Pick(books);
                fb.Fill(bx, y - bh, bw, bh, c);
                fb.VLine(bx, y - bh, bh, Pal.Scale(c, 1.2f));
                bx += bw + (r.Chance(0.2) ? 1 : 0);
            }
        }

        public static void Counter(Framebuffer fb, int x, int y, int w, int h, uint top, uint front, uint trim)
        {
            fb.Fill(x, y, w, 4, top);
            fb.HLine(x, y, w, Pal.Scale(top, 1.25f));
            fb.Fill(x, y + 4, w, h - 4, front);
            fb.HLine(x, y + 4, w, Pal.Scale(front, 0.6f));
            for (int xx = x + 14; xx < x + w - 4; xx += 28) fb.VLine(xx, y + 8, h - 12, Pal.Scale(front, 0.8f));
            fb.Fill(x, y + h - 3, w, 3, trim);
        }

        public static void Stool(Framebuffer fb, int x, int bottom, uint seat, uint leg)
        {
            fb.Fill(x - 6, bottom - 26, 13, 4, seat);
            fb.HLine(x - 6, bottom - 26, 13, Pal.Scale(seat, 1.3f));
            fb.Fill(x - 1, bottom - 22, 3, 20, leg);
            fb.Fill(x - 5, bottom - 10, 11, 1, leg);
            fb.Fill(x - 5, bottom - 2, 11, 2, leg);
        }

        public static void RoundTable(Framebuffer fb, int cx, int top, int w, uint topCol, uint leg)
        {
            fb.FillEllipse(cx, top, w / 2, 3, topCol);
            fb.HLine(cx - w / 2 + 2, top - 2, w - 4, Pal.Scale(topCol, 1.2f));
            fb.Fill(cx - 1, top + 3, 3, 24, leg);
            fb.Fill(cx - 8, top + 26, 17, 2, leg);
        }

        public static void Chair(Framebuffer fb, int x, int bottom, uint col, bool flip)
        {
            int d = flip ? -1 : 1;
            fb.Fill(x - 6, bottom - 16, 13, 3, col);
            fb.Fill(x + d * 5 - (flip ? 2 : 0), bottom - 32, 3, 19, Pal.Scale(col, 0.85f));
            fb.Fill(x - 6, bottom - 13, 2, 13, Pal.Scale(col, 0.7f));
            fb.Fill(x + 5, bottom - 13, 2, 13, Pal.Scale(col, 0.7f));
        }

        public static void Monitor(Framebuffer fb, int x, int y, int w, int h, int seed, bool on)
        {
            fb.Fill(x, y, w, h, Pal.Ink);
            fb.Fill(x + 1, y + 1, w - 2, h - 2, on ? Pal.Teal : Pal.Navy);
            if (on)
            {
                var r = new Rng((ulong)seed);
                int py = y + h / 2;
                for (int xx = x + 2; xx < x + w - 2; xx++)
                {
                    py += r.Range(-1, 2);
                    py = Math.Max(y + 2, Math.Min(y + h - 3, py));
                    fb.Set(xx, py, r.Chance(0.5) ? Pal.Lime : Pal.Green);
                }
                fb.HLine(x + 2, y + 2, Math.Min(10, w - 4), Pal.Cyan);
            }
            fb.Fill(x + w / 2 - 1, y + h, 3, 3, Pal.Steel);
            fb.Fill(x + w / 2 - 4, y + h + 3, 9, 1, Pal.Steel);
        }

        public static void Rug(Framebuffer fb, int cx, int cy, int rx, int ry, uint a, uint b)
        {
            fb.FillEllipse(cx, cy, rx, ry, a);
            fb.FillEllipse(cx, cy, rx - 4, ry - 2, b);
            fb.FillEllipse(cx, cy, rx - 8, ry - 4, a);
        }

        public static void Sign(Framebuffer fb, int x, int y, int w, int h, string text, uint bg, uint fg, int scale = 1)
        {
            fb.RoundFill(x, y, w, h, Pal.Ink);
            fb.Fill(x + 1, y + 1, w - 2, h - 2, bg);
            Txt.Center(fb, text, x + w / 2, y + (h - 7 * scale) / 2, fg, null, scale);
        }

        public static void Neon(Framebuffer fb, int x, int y, string text, uint col, int scale)
        {
            Fonts.Main.Draw(fb, text, x + scale, y + scale, Pal.Scale(col, 0.4f), scale);
            Fonts.Main.Draw(fb, text, x, y, col, scale);
            int w = Fonts.Main.Measure(text) * scale;
            fb.FillBlend(x - 3, y - 3, w + 6, 7 * scale + 6, col, 25);
        }

        public static void Bottles(Framebuffer fb, int x, int bottom, int w, int seed)
        {
            var r = new Rng((ulong)seed);
            uint[] cols = { Pal.Green, Pal.Gold, Pal.Rust, Pal.Cyan, Pal.Plum, Pal.Silver, Pal.Copper, Pal.Forest };
            int bx = x;
            while (bx < x + w - 4)
            {
                uint c = r.Pick(cols);
                int bh = 9 + r.Range(0, 6);
                fb.Fill(bx, bottom - bh, 4, bh, c);
                fb.Fill(bx + 1, bottom - bh - 3, 2, 3, c);
                fb.VLine(bx, bottom - bh + 1, bh - 2, Pal.Scale(c, 1.35f));
                fb.Fill(bx, bottom - bh / 2 - 1, 4, 3, Pal.Beige);
                bx += 6 + r.Range(0, 2);
            }
        }

        public static void WallClock(Framebuffer fb, int cx, int cy, int r, int minuteOfDay, uint rim)
        {
            fb.FillCircle(cx, cy, r + 1, rim);
            fb.FillCircle(cx, cy, r - 1, Pal.Beige);
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                fb.Set(cx + (int)Math.Round(Math.Sin(a) * (r - 2)), cy - (int)Math.Round(Math.Cos(a) * (r - 2)), Pal.DarkBrown);
            }
            double ha = (minuteOfDay / 60.0 % 12) / 12 * Math.PI * 2, ma = (minuteOfDay % 60) / 60.0 * Math.PI * 2;
            fb.Line(cx, cy, cx + (int)Math.Round(Math.Sin(ha) * r * 0.5), cy - (int)Math.Round(Math.Cos(ha) * r * 0.5), Pal.Ink);
            fb.Line(cx, cy, cx + (int)Math.Round(Math.Sin(ma) * r * 0.8), cy - (int)Math.Round(Math.Cos(ma) * r * 0.8), Pal.Ink);
        }

        public static void Tree(Framebuffer fb, int cx, int bottom, int size, int bucket)
        {
            uint trunk = Pal.DarkBrown;
            fb.Fill(cx - 2, bottom - size, 5, size, trunk);
            fb.VLine(cx + 2, bottom - size, size, Pal.Umber);
            uint a = bucket == 0 ? Pal.Teal : Pal.Forest, b = bucket == 0 ? Pal.Forest : Pal.Green, c = bucket == 0 ? Pal.Green : Pal.Lime;
            int top = bottom - size;
            fb.FillCircle(cx, top - size / 3, size * 2 / 3, a);
            fb.FillCircle(cx - size / 3, top, size / 2, a);
            fb.FillCircle(cx + size / 3, top, size / 2, a);
            fb.FillCircle(cx - size / 6, top - size / 2, size / 2, b);
            fb.FillCircle(cx + size / 4, top - size / 6, size / 3, b);
            fb.FillCircle(cx - size / 4, top - size * 2 / 3, size / 5, c);
        }

        public static void Bench(Framebuffer fb, int x, int bottom)
        {
            fb.Fill(x, bottom - 14, 40, 3, Pal.Brown);
            fb.Fill(x, bottom - 22, 40, 3, Pal.Brown);
            fb.HLine(x, bottom - 22, 40, Pal.Tan);
            fb.Fill(x + 3, bottom - 22, 2, 22, Pal.Ink);
            fb.Fill(x + 35, bottom - 22, 2, 22, Pal.Ink);
        }

        public static void Lamppost(Framebuffer fb, int x, int bottom, bool lit)
        {
            fb.Fill(x - 1, bottom - 60, 3, 60, Pal.Ink);
            fb.Fill(x - 4, bottom - 66, 9, 7, Pal.Ink);
            fb.Fill(x - 3, bottom - 65, 7, 5, lit ? Pal.Yellow : Pal.Gray);
            if (lit) for (int i = 0; i < 24; i++) fb.FillBlend(x - 3 - i, bottom - 58 + i * 2, 7 + i * 2, 2, Pal.Yellow, 14);
            fb.Fill(x - 3, bottom - 3, 7, 3, Pal.Ink);
        }

        public static void Column(Framebuffer fb, int x, int top, int bottom, int w, uint light, uint shade)
        {
            fb.Fill(x, top, w, bottom - top, light);
            for (int xx = x + 2; xx < x + w - 2; xx += 4) fb.VLine(xx, top + 6, bottom - top - 12, shade);
            fb.Fill(x + w - 3, top, 3, bottom - top, shade);
            fb.Fill(x - 3, top, w + 6, 6, light);
            fb.HLine(x - 3, top + 6, w + 6, shade);
            fb.Fill(x - 3, bottom - 6, w + 6, 6, light);
            fb.HLine(x - 3, bottom - 6, w + 6, shade);
        }

        public static void Curtain(Framebuffer fb, int x, int y, int w, int h, uint a, uint b)
        {
            for (int xx = 0; xx < w; xx++)
            {
                uint c = (xx / 4) % 2 == 0 ? a : b;
                fb.VLine(x + xx, y, h, c);
            }
            fb.Fill(x, y, w, 4, Pal.Gold);
        }

        public static void Person(Framebuffer fb, int x, int bottom, uint col, uint head)
        {
            // small background silhouette person
            fb.FillCircle(x, bottom - 26, 4, head);
            fb.Fill(x - 4, bottom - 21, 9, 13, col);
            fb.Fill(x - 3, bottom - 8, 3, 8, Pal.Scale(col, 0.6f));
            fb.Fill(x + 1, bottom - 8, 3, 8, Pal.Scale(col, 0.6f));
        }
    }
}
