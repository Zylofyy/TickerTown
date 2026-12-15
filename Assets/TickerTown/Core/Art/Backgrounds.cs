using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Procedurally painted scenes. Static layers are cached per location / time-of-day.</summary>
    public static class Backgrounds
    {
        public const int W = 480, H = 252;
        static readonly Dictionary<string, Framebuffer> cache = new Dictionary<string, Framebuffer>();

        static Framebuffer Cached(string key, Action<Framebuffer> paint)
        {
            if (cache.TryGetValue(key, out var fb)) return fb;
            if (cache.Count > 28) cache.Clear();
            fb = new Framebuffer(W, H);
            paint(fb);
            cache[key] = fb;
            return fb;
        }

        public static void ClearCache() => cache.Clear();

        public static int FloorY(string loc) => loc == "park" ? 218 : 214;

        static void Night(Framebuffer fb, int bucket, float strength = 1)
        {
            if (bucket == 0) fb.Multiply(0, 0, W, H, 1 - 0.28f * strength, 1 - 0.26f * strength, 1 - 0.1f * strength);
            else if (bucket == 3) fb.Multiply(0, 0, W, H, 1, 1 - 0.08f * strength, 1 - 0.12f * strength);
        }

        // ================================================================== dispatch

        public static Framebuffer Location(string loc, World w)
        {
            int b = Paint.Bucket(w.Hour());
            switch (loc)
            {
                case "cafe": return Cached("cafe" + b, fb => Cafe(fb, b));
                case "exchange": return Cached("exchange" + b, fb => Exchange(fb, b));
                case "tower": return Cached("tower" + b, fb => Tower(fb, b));
                case "bar": return Cached("bar" + b, fb => Bar(fb, b));
                case "park": return Cached("park" + b, fb => Park(fb, b));
                case "bank": return Cached("bank" + b, fb => Bank(fb, b));
                case "hall":
                    {
                        string ev = w.Time >= Story.T(12, 20, 0) && w.Time < Story.T(12, 21, 0) ? "gala" : w.Time >= Story.T(1, 27, 0) && w.Time < Story.T(1, 28, 0) ? "mixer" : "";
                        return Cached("hall" + b + ev, fb => Hall(fb, b, ev));
                    }
                case "office":
                    {
                        int lvl = w.Company?.OfficeLevel ?? 1;
                        string name = w.Company?.Name ?? "";
                        return Cached("office" + b + lvl + name, fb => Office(fb, b, lvl, name));
                    }
            }
            return Cached("blank", fb => fb.Clear(Pal.Navy));
        }

        // ================================================================== home

        public static Framebuffer Home(World w)
        {
            int b = Paint.Bucket(w.Hour());
            int lvl = w.HomeLevel, rig = w.Rig;
            return Cached("home" + b + lvl + rig, fb => PaintHome(fb, b, lvl, rig));
        }

        public static RectI HomeDeskRect(World w) => new RectI(30, 70, 190, 130);
        public static RectI HomeBedRect(World w) => new RectI(366, 150, 112, 60);

        static List<RectI> Monitors(int rig)
        {
            var l = new List<RectI>();
            switch (rig)
            {
                case 0: l.Add(new RectI(104, 124, 30, 20)); break;
                case 1: l.Add(new RectI(66, 108, 42, 30)); l.Add(new RectI(118, 108, 42, 30)); break;
                case 2: l.Add(new RectI(44, 108, 42, 30)); l.Add(new RectI(92, 104, 46, 34)); l.Add(new RectI(144, 108, 42, 30)); break;
                default:
                    l.Add(new RectI(44, 108, 42, 30)); l.Add(new RectI(92, 104, 46, 34)); l.Add(new RectI(144, 108, 42, 30));
                    l.Add(new RectI(44, 72, 42, 28)); l.Add(new RectI(92, 68, 46, 30)); l.Add(new RectI(144, 72, 42, 28));
                    break;
            }
            return l;
        }

        public static readonly Look WaltLook = new Look { Skin = 0, Hair = HairStyle.Bald, HairColor = 6, Face = 0, Eyes = 0, Beard = 3, Glasses = 1, Outfit = Outfit.Sweater, Cloth = Pal.DeepBlue, Age = 2, Bg = Pal.Beige };

        static void PaintHome(Framebuffer fb, int b, int lvl, int rig)
        {
            int wallB = 168;
            if (lvl == 0)
            {
                Paint.Stripes(fb, 0, 0, W, wallB, Pal.Slate, Pal.Hex(0x434d70), 14, 3);
                fb.Fill(0, 0, W, 6, Pal.Navy);
                Paint.Planks(fb, 0, wallB, W, H - wallB, Pal.DarkBrown, Pal.Hex(0x7d4540), Pal.Umber, 7);
                fb.Fill(0, wallB - 5, W, 5, Pal.Umber);
                Paint.Window(fb, 262, 34, 92, 78, b, Pal.Beige, 21);
                // noodle shop neon glow outside
                Paint.Neon(fb, 300, 98, "NOODL", Pal.Red, 1);
            }
            else if (lvl == 1)
            {
                Paint.Bricks(fb, 0, 0, W, wallB, Pal.Rust, Pal.Hex(0xa8432a), Pal.DarkBrown);
                fb.Fill(0, 0, W, 5, Pal.Umber);
                for (int x = 30; x < W; x += 110) fb.Fill(x, 0, 6, wallB, Pal.Umber);
                Paint.Planks(fb, 0, wallB, W, H - wallB, Pal.Brown, Pal.Hex(0xa86448), Pal.DarkBrown, 7);
                fb.Fill(0, wallB - 5, W, 5, Pal.Umber);
                Paint.Window(fb, 236, 18, 120, 110, b, Pal.Ink, 22, 3, 3);
                Paint.Plant(fb, 226, wallB + 6, 12, Pal.Copper);
            }
            else
            {
                fb.Fill(0, 0, W, wallB, Pal.Silver);
                Paint.Window(fb, 196, 6, 280, 148, b, Pal.Ink, 23, 6, 2);
                Paint.Checker(fb, 0, wallB, W, H - wallB, Pal.White, Pal.Silver, 16);
                for (int x = 0; x < W; x += 16) fb.VLine(x, wallB, H - wallB, Pal.Hex(0xd7dde8));
                fb.Fill(0, wallB - 4, W, 4, Pal.Ink);
            }

            // shelf + photo of Walt
            uint wood = lvl == 2 ? Pal.Ink : Pal.Brown;
            Paint.Shelf(fb, 40, lvl == 3 ? 50 : 54, 110, wood, 3);
            Paint.Plant(fb, 140, 54, 6, Pal.Rust);
            Paint.Frame(fb, 172, 40, 44, 50, lvl == 2 ? Pal.Gold : Pal.DarkBrown, Pal.Beige);
            var walt = Portraits.Get(WaltLook, Expr.Happy);
            fb.Fill(174, 42, 40, 40, Pal.Beige);
            fb.Draw(walt, 174, 42);
            Txt.Draw(fb, "WALT", 182, 83, Pal.DarkBrown, Fonts.Small);

            // desk
            uint deskTop = lvl == 2 ? Pal.White : lvl == 1 ? Pal.DarkBrown : Pal.Brown;
            uint deskFront = lvl == 2 ? Pal.Ink : lvl == 1 ? Pal.Umber : Pal.DarkBrown;
            fb.Fill(34, 146, 184, 5, deskTop);
            fb.HLine(34, 146, 184, Pal.Scale(deskTop, 1.2f));
            fb.Fill(38, 151, 6, 50, deskFront);
            fb.Fill(170, 151, 44, 50, deskFront);
            for (int i = 0; i < 3; i++) { fb.HLine(172, 160 + i * 14, 40, Pal.Ink); fb.Fill(188, 155 + i * 14, 8, 2, Pal.Gold); }
            foreach (var m in Monitors(rig))
            {
                if (rig == 0)
                {
                    fb.Fill(m.X - 4, m.Bottom, m.W + 8, 3, Pal.Gray);
                    fb.Fill(m.X, m.Y, m.W, m.H, Pal.Steel);
                    Paint.Monitor(fb, m.X + 1, m.Y + 1, m.W - 2, m.H - 2, m.X, true);
                }
                else Paint.Monitor(fb, m.X, m.Y, m.W, m.H, m.X + m.Y, true);
            }
            // keyboard + mug
            fb.Fill(90, 143, 40, 3, Pal.Gray); fb.HLine(90, 143, 40, Pal.Silver);
            fb.Fill(150, 137, 7, 9, Pal.White); fb.Fill(157, 139, 2, 4, Pal.White);
            // chair
            fb.Fill(100, 150, 34, 22, Pal.Ink); fb.Fill(102, 152, 30, 18, lvl == 2 ? Pal.Plum : Pal.Slate);
            fb.Fill(98, 172, 40, 6, Pal.Ink); fb.Fill(115, 178, 4, 16, Pal.Ink); fb.Fill(104, 194, 26, 3, Pal.Ink);

            // bed
            uint blanket = lvl == 2 ? Pal.Plum : lvl == 1 ? Pal.Forest : Pal.DeepBlue;
            fb.Fill(470, 132, 8, 76, lvl == 2 ? Pal.Ink : Pal.DarkBrown);
            fb.Fill(372, 176, 100, 20, Pal.White);
            fb.Fill(372, 182, 100, 16, blanket);
            for (int x = 376; x < 466; x += 10) fb.Fill(x, 184, 4, 12, Pal.Scale(blanket, 1.25f));
            fb.Fill(442, 168, 26, 10, Pal.White); fb.HLine(442, 177, 26, Pal.Silver);
            fb.Fill(372, 198, 102, 6, lvl == 2 ? Pal.Ink : Pal.DarkBrown);
            fb.Fill(374, 204, 4, 6, Pal.Umber); fb.Fill(466, 204, 4, 6, Pal.Umber);
            // side table + lamp
            fb.Fill(342, 170, 22, 38, lvl == 2 ? Pal.White : Pal.Brown);
            fb.HLine(342, 180, 22, Pal.Umber);
            fb.Fill(349, 152, 8, 2, Pal.Gold); fb.Fill(347, 154, 12, 10, Pal.Gold); fb.Fill(352, 164, 2, 6, Pal.Ink);

            // rug / sofa
            if (lvl == 0) Paint.Rug(fb, 270, 226, 64, 12, Pal.DarkRed, Pal.Rust);
            else
            {
                Paint.Rug(fb, 280, 228, 80, 14, lvl == 2 ? Pal.Silver : Pal.Teal, lvl == 2 ? Pal.White : Pal.Forest);
                uint sofa = lvl == 2 ? Pal.Ink : Pal.Rust;
                fb.Fill(236, 182, 90, 26, sofa); fb.Fill(232, 176, 10, 32, sofa); fb.Fill(320, 176, 10, 32, sofa);
                fb.Fill(240, 190, 82, 4, Pal.Scale(sofa, 1.3f));
            }
            if (lvl == 2)
            {
                Paint.Plant(fb, 210, wallB + 30, 14, Pal.Gold);
                Paint.Frame(fb, 14, 30, 22, 120, Pal.Gold, Pal.Ink);
            }
            Night(fb, b, 0.6f);
            if (b == 0 || b == 3) for (int i = 0; i < 20; i++) fb.FillBlend(352 - i, 160 - i / 2, i * 2 + 2, 1, Pal.Yellow, 22);
        }

        static Sprite waltPhoto;

        /// <summary>Uncle Walt's portrait shrunk to a 20x20 photo for the frame on the wall.</summary>
        public static Sprite WaltPhoto()
        {
            if (waltPhoto != null) return waltPhoto;
            var src = Portraits.Get(WaltLook, Expr.Happy);
            var px = new uint[20 * 20];
            for (int y = 0; y < 20; y++)
                for (int x = 0; x < 20; x++)
                {
                    uint c = src.Get(x * 2, y * 2);
                    px[y * 20 + x] = (c >> 24) == 0 ? Pal.Beige : c;
                }
            return waltPhoto = new Sprite(20, 20, px);
        }

        public static void HomeAnimated(Framebuffer fb, World w, float t)
        {
            foreach (var m in Monitors(w.Rig)) MonitorScan(fb, m.X, m.Y + Hud.Height, m.W, m.H, t);
        }

        /// <summary>The sweeping refresh line on a lit monitor (screen coordinates).</summary>
        public static void MonitorScan(Framebuffer fb, int mx, int my, int mw, int mh, float t)
        {
            int x = mx + 2 + (int)(t * 12) % Math.Max(1, mw - 4);
            fb.VLine(x, my + 3, mh - 6, Pal.Mix(Pal.Teal, Pal.Cyan, 0.4f));
        }

        // ================================================================== cafe

        static void Cafe(Framebuffer fb, int b)
        {
            int wallB = 160;
            fb.Fill(0, 0, W, wallB, Pal.Beige);
            Paint.Stripes(fb, 0, 0, W, 108, Pal.Beige, Pal.Hex(0xe2c99a), 20, 1);
            fb.Fill(0, 108, W, wallB - 108, Pal.Brown);
            for (int x = 6; x < W; x += 24) { fb.Box(x, 114, 18, 38, Pal.DarkBrown); }
            fb.Fill(0, 106, W, 3, Pal.DarkBrown);
            Paint.TileFloor(fb, 0, wallB, W, H - wallB, Pal.Tan, Pal.Brown, Pal.DarkBrown);

            Paint.Window(fb, 18, 22, 118, 76, b, Pal.DarkBrown, 31, 3, 2);

            // chalkboard menu
            fb.Fill(160, 18, 96, 70, Pal.DarkBrown);
            fb.Fill(163, 21, 90, 64, Pal.Hex(0x23302a));
            Txt.Center(fb, "MENU", 208, 25, Pal.White);
            string[] items = { "LATTE        4.50", "MOCHA        5.00", "BULL BREW    3.75", "BEAR CLAW    3.25", "MARKET MUFFIN 3.00" };
            for (int i = 0; i < items.Length; i++) Txt.Draw(fb, items[i], 168, 38 + i * 9, Pal.Silver, Fonts.Small);

            // shop sign
            fb.Fill(290, 8, 176, 22, Pal.DarkBrown);
            fb.Fill(292, 10, 172, 18, Pal.Umber);
            Txt.Center(fb, "THE DAILY GRIND", 378, 15, Pal.Gold);

            // back shelves with mugs & jars
            for (int s = 0; s < 2; s++)
            {
                int y = 52 + s * 26;
                fb.Fill(300, y, 160, 3, Pal.DarkBrown);
                for (int x = 304; x < 456; x += 12)
                {
                    uint c = ((x / 12) + s) % 3 == 0 ? Pal.White : ((x / 12) + s) % 3 == 1 ? Pal.Salmon : Pal.Cyan;
                    fb.Fill(x, y - 8, 7, 8, c); fb.Fill(x + 7, y - 6, 2, 4, c);
                }
            }

            // counter, espresso machine, pastry case
            Paint.Counter(fb, 286, 122, 194, 60, Pal.DarkBrown, Pal.Brown, Pal.Umber);
            fb.Fill(420, 92, 44, 30, Pal.Silver); fb.Fill(422, 94, 40, 6, Pal.White);
            fb.Fill(426, 104, 6, 10, Pal.Ink); fb.Fill(452, 104, 6, 10, Pal.Ink); fb.Fill(436, 108, 12, 6, Pal.Gray);
            fb.FillCircle(442, 100, 2, Pal.Red);
            fb.Fill(306, 100, 76, 22, Pal.Ink);
            fb.FillBlend(308, 102, 72, 18, Pal.Cyan, 60);
            for (int i = 0; i < 6; i++) { fb.FillEllipse(316 + i * 12, 116, 4, 3, i % 2 == 0 ? Pal.Tan : Pal.Gold); fb.Set(316 + i * 12, 114, Pal.White); }
            for (int i = 0; i < 4; i++) fb.FillEllipse(322 + i * 14, 107, 4, 2, i % 2 == 0 ? Pal.Pink : Pal.Brown);
            fb.Fill(392, 108, 18, 14, Pal.Slate); fb.Fill(394, 110, 14, 5, Pal.Lime);

            for (int i = 0; i < 3; i++) Paint.PendantLamp(fb, 200 + i * 110, 0, 22 + (i % 2) * 6, Pal.Forest, b == 0 || b == 3);

            // tables & chairs
            Paint.Chair(fb, 52, 214, Pal.DarkBrown, false);
            Paint.RoundTable(fb, 82, 186, 36, Pal.Umber, Pal.Ink);
            Paint.Chair(fb, 112, 214, Pal.DarkBrown, true);
            fb.Fill(76, 180, 6, 5, Pal.White);
            Paint.Chair(fb, 204, 214, Pal.DarkBrown, false);
            Paint.RoundTable(fb, 234, 186, 36, Pal.Umber, Pal.Ink);
            fb.Fill(238, 180, 8, 5, Pal.Silver);
            Paint.Plant(fb, 150, 168, 10, Pal.Rust);
            Night(fb, b, 0.5f);
        }

        // ================================================================== exchange

        public static readonly RectI TickerBoard = new RectI(44, 26, 392, 34);

        static void Exchange(Framebuffer fb, int b)
        {
            int wallB = 170;
            Paint.Grad(fb, 0, 0, W, wallB, Pal.Silver, Pal.Gray);
            for (int y = 10; y < wallB; y += 18) fb.HLine(0, y, W, Pal.Hex(0xb3bfd2));
            Paint.TileFloor(fb, 0, wallB, W, H - wallB, Pal.Silver, Pal.Gray, Pal.Steel);
            Txt.Center(fb, "TICKER TOWN STOCK EXCHANGE", 240, 8, Pal.DarkBrown);
            fb.Fill(TickerBoard.X - 4, TickerBoard.Y - 4, TickerBoard.W + 8, TickerBoard.H + 8, Pal.Gold);
            fb.Fill(TickerBoard.X - 2, TickerBoard.Y - 2, TickerBoard.W + 4, TickerBoard.H + 4, Pal.Copper);
            fb.Fill(TickerBoard.X, TickerBoard.Y, TickerBoard.W, TickerBoard.H, Pal.Ink);
            foreach (int cx in new[] { 16, 456 }) Paint.Column(fb, cx - 9, 70, wallB, 18, Pal.White, Pal.Silver);

            // the bell
            fb.Fill(200, 74, 80, 6, Pal.DarkBrown);
            fb.Fill(236, 80, 8, 4, Pal.Ink);
            fb.FillCircle(240, 92, 10, Pal.Gold);
            fb.Fill(230, 92, 21, 10, Pal.Gold);
            fb.Fill(228, 100, 25, 3, Pal.Copper);
            fb.FillCircle(240, 104, 2, Pal.Copper);
            fb.Set(236, 88, Pal.Yellow); fb.Set(237, 87, Pal.Yellow);
            Paint.WallClock(fb, 440, 92, 10, 10 * 60, Pal.Gold);

            // background traders
            var r = new Rng(9);
            for (int i = 0; i < 14; i++) Paint.Person(fb, 40 + i * 30 + r.Range(-5, 6), 150, r.Pick(new[] { Pal.Navy, Pal.Slate, Pal.DeepBlue, Pal.Ink }), Pal.Tan);
            // booths
            for (int i = 0; i < 5; i++)
            {
                int x = 38 + i * 84;
                fb.Fill(x, 128, 70, 4, Pal.DarkBrown);
                fb.Fill(x, 132, 70, 40, Pal.Brown);
                fb.HLine(x, 132, 70, Pal.Umber);
                Paint.Monitor(fb, x + 8, 108, 24, 16, i * 3, true);
                Paint.Monitor(fb, x + 38, 108, 24, 16, i * 5 + 1, true);
                Txt.Draw(fb, "POST " + (i + 1), x + 20, 150, Pal.Beige, Fonts.Small);
            }
            Night(fb, b, 0.3f);
        }

        public static void ExchangeTicker(Framebuffer fb, World w, float t)
        {
            var r = TickerBoard;
            ExchangeTicker(fb, w, t, new RectI(r.X, r.Y + Hud.Height, r.W, r.H));
        }

        /// <summary>The scrolling live-price board, drawn into `r` (screen coordinates).</summary>
        public static void ExchangeTicker(Framebuffer fb, World w, float t, RectI r)
        {
            int y0 = r.Y;
            fb.PushClip(new RectI(r.X, y0, r.W, r.H));
            int x = r.X - (int)(t * 30) % 600;
            for (int rep = 0; rep < 3; rep++)
            {
                foreach (var s in w.Market.Stocks)
                {
                    if (s.Delisted) continue;
                    string a = s.Ticker + " " + Fmt.PriceBare(s.Price);
                    string c = (s.Change >= 0 ? "▲" : "▼") + Fmt.Pct(Math.Abs(s.Change), false, 1);
                    Txt.Draw(fb, a, x, y0 + 5, Pal.Yellow);
                    int aw = Txt.Width(a) + 4;
                    Txt.Draw(fb, c, x + aw, y0 + 5, s.Change >= 0 ? Pal.Lime : Pal.Red);
                    x += aw + Txt.Width(c) + 14;
                }
                if (x > r.Right + 40) break;
            }
            if (r.H >= 28)
                Txt.Draw(fb, "MAIN " + Fmt.F(w.Market.MainIndex, "0.0") + "   VENTURE " + Fmt.F(w.Market.VentureIndex, "0.0") + "   " + w.Market.Regime.Name.ToUpperInvariant() + " MARKET",
                    r.X + 6, y0 + 21, Pal.Cyan, Fonts.Small);
            fb.PopClip();
        }

        // ================================================================== tower

        static void Tower(Framebuffer fb, int b)
        {
            int wallB = 150;
            Paint.Window(fb, 0, 0, W, wallB - 6, b, Pal.Ink, 41, 8, 3);
            fb.Fill(0, wallB - 6, W, 6, Pal.Ink);
            Paint.TileFloor(fb, 0, wallB, W, H - wallB, Pal.Navy, Pal.Slate, Pal.Ink);
            for (int i = 0; i < 6; i++) fb.FillBlend(60 + i * 70, wallB + 4, 20, H - wallB - 10, Pal.White, 12);

            // directory board
            fb.Fill(20, 52, 96, 98, Pal.Ink);
            fb.Box(20, 52, 96, 98, Pal.Gold);
            Txt.Center(fb, "DIRECTORY", 68, 56, Pal.Gold, Fonts.Small);
            string[] dir = { "NIMBUS SYS. 32F", "PETROLUX   28F", "SUMMIT PH.  24F", "OKAFOR FOOD 21F", "HARBOR BANK 18F", "HELIXGEN    12F", "PIXELPOP     9F", "VALE CAP.    7F" };
            for (int i = 0; i < dir.Length; i++) Txt.Draw(fb, dir[i], 26, 66 + i * 10, Pal.Silver, Fonts.Small);

            // elevators
            for (int i = 0; i < 2; i++)
            {
                int x = 378 + i * 48;
                fb.Fill(x, 70, 40, 80, Pal.Gray);
                fb.Fill(x + 2, 76, 17, 74, Pal.Silver); fb.Fill(x + 21, 76, 17, 74, Pal.Silver);
                fb.VLine(x + 19, 76, 74, Pal.Steel); fb.VLine(x + 20, 76, 74, Pal.Steel);
                fb.Fill(x + 14, 63, 12, 6, Pal.Ink); Txt.Draw(fb, (12 + i * 20).ToString(), x + 15, 64, Pal.Red, Fonts.Small);
            }

            // reception desk
            fb.Fill(160, 150, 160, 50, Pal.White);
            fb.Fill(160, 150, 160, 4, Pal.Silver);
            fb.Fill(160, 172, 160, 6, Pal.DeepBlue);
            fb.Fill(160, 196, 160, 4, Pal.Gray);
            Txt.Center(fb, "CORPORATE TOWER", 240, 184, Pal.Navy, Fonts.Small);
            Paint.Monitor(fb, 200, 134, 22, 14, 3, true);
            Paint.Person(fb, 260, 150, Pal.DeepBlue, Pal.Beige);
            fb.FillCircle(260, 122, 4, Pal.Gold);

            Paint.Plant(fb, 140, 200, 14, Pal.Ink);
            Paint.Plant(fb, 346, 200, 14, Pal.Ink);
            Night(fb, b, 0.3f);
        }

        // ================================================================== bar

        static void Bar(Framebuffer fb, int b)
        {
            int wallB = 158;
            Paint.Stripes(fb, 0, 0, W, wallB, Pal.Umber, Pal.Hex(0x4a2f36), 16, 2);
            fb.Fill(0, 0, W, 6, Pal.Ink);
            Paint.Planks(fb, 0, wallB, W, H - wallB, Pal.Umber, Pal.Hex(0x34202a), Pal.Ink, 8);

            // back bar
            fb.FillBlend(196, 34, 280, 96, Pal.Steel, 70);
            for (int s = 0; s < 3; s++)
            {
                int y = 54 + s * 26;
                fb.Fill(196, y, 280, 3, Pal.DarkBrown);
                Paint.Bottles(fb, 200, y, 272, 11 + s);
            }
            Paint.Neon(fb, 30, 22, "BULL", Pal.Red, 2);
            Paint.Neon(fb, 84, 22, "&", Pal.Gold, 2);
            Paint.Neon(fb, 102, 22, "BEAR", Pal.Cyan, 2);
            Paint.Monitor(fb, 40, 58, 80, 46, 12, true);
            Txt.Draw(fb, "LIVE", 44, 61, Pal.Red, Fonts.Small);

            // counter
            Paint.Counter(fb, 176, 140, 304, 56, Pal.DarkBrown, Pal.Brown, Pal.Ink);
            fb.HLine(176, 186, 304, Pal.Gold);
            // the famous bell
            fb.VLine(330, 6, 104, Pal.Ink);
            fb.FillCircle(330, 116, 6, Pal.Gold);
            fb.Fill(324, 116, 13, 6, Pal.Gold);
            fb.Fill(322, 121, 17, 2, Pal.Copper);
            // glasses on counter
            for (int i = 0; i < 4; i++) { int x = 210 + i * 60; fb.Fill(x, 132, 5, 8, Pal.Silver); fb.Fill(x + 1, 135, 3, 4, i % 2 == 0 ? Pal.Gold : Pal.Rust); }

            // booth
            fb.Fill(8, 128, 150, 10, Pal.DarkRed);
            fb.Fill(8, 138, 14, 60, Pal.DarkRed); fb.Fill(144, 138, 14, 60, Pal.DarkRed);
            fb.Fill(40, 156, 86, 4, Pal.DarkBrown); fb.Fill(80, 160, 6, 36, Pal.Ink);
            fb.Fill(56, 150, 5, 6, Pal.Silver);

            for (int i = 0; i < 6; i++) Paint.Stool(fb, 196 + i * 52, 220, Pal.DarkRed, Pal.Ink);
            for (int i = 0; i < 3; i++) Paint.PendantLamp(fb, 230 + i * 100, 6, 16, Pal.Gold, true);
            fb.Multiply(0, 0, W, H, 0.82f, 0.78f, 0.8f);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 30; k++) fb.FillBlend(230 + i * 100 - 4 - k, 30 + k, 9 + k * 2, 1, Pal.Gold, 14);
        }

        // ================================================================== park

        static void Park(Framebuffer fb, int b)
        {
            Paint.Sky(fb, 0, 0, W, 112, b, 51);
            Paint.Skyline(fb, 0, 50, W, 62, b == 0 ? Pal.Navy : b == 2 ? Pal.Gray : Pal.Slate, Pal.Yellow, 52, b == 0 || b == 3);
            Paint.Grad(fb, 0, 108, W, 6, Pal.Forest, Pal.Green);
            Paint.Grad(fb, 0, 114, W, 26, Pal.DeepBlue, Pal.Blue);
            var r = new Rng(3);
            for (int i = 0; i < 40; i++) fb.HLine(r.Range(0, W), 116 + r.Range(0, 22), 4 + r.Range(0, 8), Pal.Cyan);
            fb.Fill(0, 140, W, H - 140, Pal.Green);
            for (int y = 140; y < H; y++) for (int x = 0; x < W; x++) if (Paint.Dith(x, y, 0.15f) && ((x * 7 + y * 13) % 5 == 0)) fb.Set(x, y, Pal.Lime);
            Paint.Grad(fb, 0, 140, W, 6, Pal.Forest, Pal.Green);
            // path
            fb.Fill(0, 196, W, 32, Pal.Tan);
            fb.HLine(0, 196, W, Pal.Brown); fb.HLine(0, 227, W, Pal.Brown);
            for (int x = 0; x < W; x += 9) fb.Set(x + (x / 9 % 3), 205 + (x / 9 % 4) * 4, Pal.Beige);

            foreach (int tx in new[] { 40, 168, 300, 448 }) Paint.Tree(fb, tx, 176, 30, b);
            Paint.Bench(fb, 374, 200);
            Paint.Lamppost(fb, 250, 198, b == 0 || b == 3);
            // flower stall
            fb.Fill(18, 160, 70, 6, Pal.Red); for (int x = 18; x < 88; x += 8) fb.Fill(x, 160, 4, 6, Pal.White);
            fb.Fill(22, 166, 62, 20, Pal.Brown);
            for (int i = 0; i < 12; i++) fb.FillCircle(26 + (i % 6) * 10, 168 + (i / 6) * 6, 2, i % 3 == 0 ? Pal.Pink : i % 3 == 1 ? Pal.Yellow : Pal.Salmon);
            fb.FillCircle(30, 192, 5, Pal.Ink); fb.FillCircle(76, 192, 5, Pal.Ink);
            Paint.Sign(fb, 30, 146, 46, 12, "FLOWERS", Pal.Beige, Pal.DarkRed);
            if (b == 0) fb.Multiply(0, 108, W, H - 108, 0.55f, 0.6f, 0.85f);
            else if (b == 3) fb.Multiply(0, 108, W, H - 108, 0.95f, 0.82f, 0.78f);
            else if (b == 1) fb.Multiply(0, 108, W, H - 108, 0.95f, 0.92f, 0.9f);
            if (b == 0 || b == 3) for (int i = 0; i < 24; i++) fb.FillBlend(247 - i, 140 + i * 2, 7 + i * 2, 2, Pal.Yellow, 18);
        }

        // ================================================================== bank

        static void Bank(Framebuffer fb, int b)
        {
            int wallB = 166;
            Paint.Grad(fb, 0, 0, W, wallB, Pal.Beige, Pal.Tan);
            for (int x = 0; x < W; x += 40) fb.VLine(x, 0, wallB, Pal.Hex(0xdcc39a));
            Paint.Checker(fb, 0, wallB, W, H - wallB, Pal.Beige, Pal.Tan, 14);
            fb.Fill(0, wallB - 4, W, 4, Pal.DarkBrown);
            Txt.Center(fb, "HARBOR BANK", 240, 6, Pal.DarkBrown, null, 2);
            fb.HLine(150, 24, 180, Pal.Gold);
            Paint.WallClock(fb, 240, 48, 18, 14 * 60 + 5, Pal.Gold);

            // vault door
            fb.FillCircle(70, 100, 48, Pal.Gray);
            fb.FillCircle(70, 100, 44, Pal.Silver);
            fb.FillCircle(70, 100, 34, Pal.Gray);
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                fb.Line(70, 100, 70 + (int)(Math.Cos(a) * 28), 100 + (int)(Math.Sin(a) * 28), Pal.Steel);
                fb.FillCircle(70 + (int)(Math.Cos(a) * 28), 100 + (int)(Math.Sin(a) * 28), 3, Pal.Steel);
            }
            fb.FillCircle(70, 100, 7, Pal.Gold);
            Paint.Column(fb, 136, 30, wallB, 16, Pal.White, Pal.Silver);
            Paint.Column(fb, 452, 30, wallB, 16, Pal.White, Pal.Silver);

            // teller windows
            Paint.Counter(fb, 166, 132, 276, 64, Pal.DarkBrown, Pal.Brown, Pal.Umber);
            for (int i = 0; i < 3; i++)
            {
                int x = 176 + i * 90;
                fb.Fill(x, 76, 70, 56, Pal.Hex(0xc8b38a));
                fb.FillBlend(x + 3, 80, 64, 50, Pal.Cyan, 40);
                for (int bx = x + 6; bx < x + 68; bx += 8) fb.VLine(bx, 80, 50, Pal.Gold);
                fb.Fill(x, 74, 70, 4, Pal.DarkBrown);
                Paint.Sign(fb, x + 15, 60, 40, 12, "TELLER " + (i + 1), Pal.DarkBrown, Pal.Beige);
            }
            Paint.Plant(fb, 150, 214, 10, Pal.DarkBrown);
            Night(fb, b, 0.3f);
        }

        // ================================================================== hall

        static void Hall(Framebuffer fb, int b, string ev)
        {
            int wallB = 150;
            fb.Fill(0, 0, W, wallB, Pal.Plum);
            for (int x = 30; x < W; x += 60) { fb.VLine(x, 10, wallB - 20, Pal.Gold); fb.VLine(x + 1, 10, wallB - 20, Pal.Pink); }
            fb.HLine(0, 10, W, Pal.Gold); fb.HLine(0, wallB - 10, W, Pal.Gold);
            Paint.Planks(fb, 0, wallB, W, H - wallB, Pal.Brown, Pal.Tan, Pal.DarkBrown, 6);
            for (int x = 0; x < W; x += 12) fb.VLine(x, wallB, H - wallB, Pal.Hex(0xa86448));

            // stage
            fb.Fill(140, 112, 200, 38, Pal.DarkBrown);
            fb.HLine(140, 112, 200, Pal.Gold);
            fb.Fill(176, 86, 46, 26, Pal.Ink); fb.Fill(180, 82, 38, 6, Pal.Ink); for (int k = 0; k < 9; k++) fb.Fill(180 + k * 4, 104, 3, 6, Pal.White);
            Paint.Person(fb, 260, 112, Pal.Ink, Pal.Tan);
            Paint.Person(fb, 286, 112, Pal.DarkRed, Pal.Brown);
            fb.Fill(290, 88, 2, 16, Pal.Gold);

            Paint.Curtain(fb, 0, 0, 56, wallB + 30, Pal.DarkRed, Pal.Red);
            Paint.Curtain(fb, W - 56, 0, 56, wallB + 30, Pal.DarkRed, Pal.Red);

            foreach (int cx in new[] { 130, 240, 350 })
            {
                fb.VLine(cx, 0, 14, Pal.Gold);
                fb.Fill(cx - 14, 14, 29, 4, Pal.Gold);
                fb.Fill(cx - 10, 18, 21, 4, Pal.Gold);
                for (int k = -2; k <= 2; k++) fb.FillCircle(cx + k * 6, 24, 2, Pal.Yellow);
                for (int i = 0; i < 20; i++) fb.FillBlend(cx - 6 - i, 28 + i, 13 + i * 2, 1, Pal.Yellow, 14);
            }
            foreach (int tx in new[] { 100, 380 })
            {
                fb.FillEllipse(tx, 186, 30, 6, Pal.White);
                fb.Fill(tx - 30, 186, 61, 18, Pal.White);
                fb.HLine(tx - 30, 203, 61, Pal.Silver);
                fb.Fill(tx - 4, 176, 3, 8, Pal.Gold); fb.FillCircle(tx - 3, 175, 2, Pal.Red);
            }
            if (ev == "gala") { Paint.Sign(fb, 150, 40, 180, 20, "WINTER GALA", Pal.DeepBlue, Pal.White, 2); for (int i = 0; i < 60; i++) fb.Set((i * 73) % W, (i * 31) % 100, Pal.White); }
            if (ev == "mixer") Paint.Sign(fb, 130, 40, 220, 20, "CHAMBER MIXER", Pal.Forest, Pal.Gold, 2);
            Night(fb, b, 0.3f);
        }

        // ================================================================== office

        static void Office(Framebuffer fb, int b, int lvl, string name)
        {
            int wallB = 160;
            fb.Fill(0, 0, W, wallB, lvl >= 2 ? Pal.White : Pal.Silver);
            fb.Fill(0, wallB - 4, W, 4, Pal.Steel);
            fb.Fill(0, wallB, W, H - wallB, Pal.Slate);
            for (int y = wallB; y < H; y++) for (int x = 0; x < W; x++) if (Paint.Dith(x, y, 0.3f)) fb.Set(x, y, Pal.Steel);
            Paint.Window(fb, 20, 24, 110, 80, b, Pal.Ink, 61, 2, 2);
            fb.Fill(160, 14, 170, 26, Pal.Navy);
            Txt.Center(fb, Txt.Fit(name.ToUpperInvariant(), 160), 245, 23, Pal.Gold);
            // whiteboard
            fb.Fill(170, 52, 120, 64, Pal.Gray); fb.Fill(172, 54, 116, 60, Pal.White);
            fb.Line(180, 104, 210, 90, Pal.Lime); fb.Line(210, 90, 236, 96, Pal.Lime); fb.Line(236, 96, 276, 64, Pal.Lime);
            Txt.Draw(fb, "Q3 GOALS!", 180, 58, Pal.Red, Fonts.Small);
            if (lvl >= 2) { fb.FillBlend(330, 30, 140, 126, Pal.Cyan, 40); fb.Box(330, 30, 140, 126, Pal.Steel); fb.Fill(360, 110, 80, 4, Pal.Ink); Txt.Draw(fb, "MEETING", 372, 40, Pal.Steel, Fonts.Small); }
            int desks = lvl >= 2 ? 4 : 3;
            for (int i = 0; i < desks; i++)
            {
                int x = 40 + i * (lvl >= 2 ? 104 : 130);
                fb.Fill(x, 168, 80, 4, Pal.White);
                fb.Fill(x + 2, 172, 4, 30, Pal.Steel); fb.Fill(x + 74, 172, 4, 30, Pal.Steel);
                Paint.Monitor(fb, x + 26, 146, 28, 18, i + 7, true);
            }
            Paint.Plant(fb, 150, 160, 10, Pal.White);
            Paint.Plant(fb, 310, 160, 10, Pal.White);
            Night(fb, b, 0.4f);
        }

        // ================================================================== city map

        public static Framebuffer CityMap(World w)
        {
            int b = Paint.Bucket(w.Hour());
            bool office = w.HasFlag("office_rented");
            return Cached("map" + b + (office ? "o" : ""), fb => PaintMap(fb, b));
        }

        static void PaintMap(Framebuffer fb, int b)
        {
            fb.Clear(Pal.Green);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (((x * 7 + y * 11) % 13) == 0) fb.Set(x, y, Pal.Forest);

            // river (diagonal)
            for (int x = -20; x < W + 20; x++)
            {
                double cy = 20 + x * 0.42 + Math.Sin(x / 40.0) * 10;
                for (int k = -9; k <= 9; k++)
                {
                    uint c = Math.Abs(k) >= 8 ? Pal.Tan : Math.Abs(k) >= 6 ? Pal.DeepBlue : Pal.Blue;
                    fb.Set(x, (int)cy + k, c);
                }
                if (x % 11 == 0) fb.Set(x, (int)cy - 2 + x % 5, Pal.Cyan);
            }

            // roads
            uint road = Pal.Slate, dash = Pal.Yellow, walk = Pal.Gray;
            int[] hy = { 40, 112, 172, 230 };
            int[] vx = { 60, 140, 210, 270, 350, 400, 460 };
            foreach (int y in hy) { fb.Fill(0, y - 5, W, 11, walk); fb.Fill(0, y - 4, W, 9, road); for (int x = 0; x < W; x += 10) fb.HLine(x, y, 5, dash); }
            foreach (int x in vx) { fb.Fill(x - 5, 0, 11, H, walk); fb.Fill(x - 4, 0, 9, H, road); for (int y = 0; y < H; y += 10) fb.VLine(x, y, 5, dash); }
            // bridges over the river
            foreach (int x in vx)
            {
                double cy = 20 + x * 0.42 + Math.Sin(x / 40.0) * 10;
                fb.Fill(x - 6, (int)cy - 10, 13, 21, Pal.Brown);
                fb.Fill(x - 4, (int)cy - 10, 9, 21, road);
            }

            // blocks
            var r = new Rng(99);
            for (int bi = 0; bi < hy.Length + 1; bi++)
            {
                int y0 = bi == 0 ? 0 : hy[bi - 1] + 6, y1 = bi < hy.Length ? hy[bi] - 6 : H;
                for (int bj = 0; bj < vx.Length + 1; bj++)
                {
                    int x0 = bj == 0 ? 0 : vx[bj - 1] + 6, x1 = bj < vx.Length ? vx[bj] - 6 : W;
                    // park block (top-left)
                    if (bi <= 1 && bj <= 1) { for (int k = 0; k < 6; k++) { int tx = r.Range(x0 + 5, Math.Max(x0 + 6, x1 - 5)), ty = r.Range(y0 + 5, Math.Max(y0 + 6, y1 - 5)); fb.FillCircle(tx, ty, 4, Pal.Forest); fb.FillCircle(tx - 1, ty - 1, 2, Pal.Lime); } continue; }
                    bool downtown = bj >= 4 && bi <= 2;
                    bool residential = bj <= 2 && bi >= 2;
                    int bx = x0 + 2;
                    while (bx < x1 - 6)
                    {
                        int bw = Math.Min(x1 - bx - 2, 10 + r.Range(0, downtown ? 20 : 12));
                        int by = y0 + 2;
                        while (by < y1 - 6)
                        {
                            int bh = Math.Min(y1 - by - 2, 10 + r.Range(0, 14));
                            if (bw < 6 || bh < 6) break;
                            double rc = 20 + bx * 0.42 + Math.Sin(bx / 40.0) * 10;
                            if (by < rc + 12 && by + bh > rc - 12) { by += bh + 3; continue; }
                            uint roof = residential ? r.Pick(new[] { Pal.Rust, Pal.DarkRed, Pal.Brown, Pal.Copper }) : downtown ? r.Pick(new[] { Pal.Steel, Pal.Gray, Pal.DeepBlue, Pal.Silver, Pal.Slate }) : r.Pick(new[] { Pal.Tan, Pal.Beige, Pal.Gray, Pal.Steel, Pal.Brown });
                            int sh = downtown ? 4 : 2;
                            fb.FillBlend(bx + sh, by + sh, bw, bh, Pal.Ink, 120);
                            fb.Fill(bx, by, bw, bh, roof);
                            fb.HLine(bx, by, bw, Pal.Scale(roof, 1.25f));
                            fb.VLine(bx + bw - 1, by, bh, Pal.Scale(roof, 0.75f));
                            if (residential) fb.HLine(bx, by + bh / 2, bw, Pal.Scale(roof, 0.8f));
                            else if (r.Chance(0.5)) fb.Fill(bx + 2, by + 2, 3, 3, Pal.Scale(roof, 0.8f));
                            by += bh + 3;
                        }
                        bx += bw + 3;
                    }
                }
            }
            if (b == 0)
            {
                fb.Multiply(0, 0, W, H, 0.42f, 0.48f, 0.78f);
                var rr = new Rng(7);
                for (int i = 0; i < 420; i++) { int x = rr.Range(0, W), y = rr.Range(0, H); if (fb.Get(x, y) != fb.Get(0, 0)) fb.Set(x, y, Pal.Yellow); }
                foreach (int y in hy) for (int x = 5; x < W; x += 40) fb.FillBlend(x - 3, y - 3, 7, 7, Pal.Yellow, 60);
            }
            else if (b == 3) fb.Multiply(0, 0, W, H, 0.98f, 0.82f, 0.78f);
            else if (b == 1) fb.Multiply(0, 0, W, H, 0.95f, 0.9f, 0.92f);
            // compass
            fb.FillCircle(458, 26, 10, Pal.Ink); fb.FillCircle(458, 26, 9, Pal.Beige);
            fb.Line(458, 19, 458, 33, Pal.Ink); fb.Line(451, 26, 465, 26, Pal.Ink);
            Txt.Draw(fb, "N", 456, 12, Pal.White, Fonts.Small);
        }

        // ================================================================== title / travel

        static Framebuffer titleBase;

        public static void TitleBackdrop(Framebuffer fb, float t)
        {
            if (titleBase == null)
            {
                titleBase = new Framebuffer(480, 270);
                var f = titleBase;
                Paint.Grad(f, 0, 0, 480, 230, Pal.Ink, Pal.Navy, Pal.Plum, Pal.Pink, Pal.Orange);
                var r = new Rng(1);
                for (int i = 0; i < 120; i++) f.Set(r.Range(0, 480), r.Range(0, 90), r.Chance(0.3) ? Pal.White : Pal.Gray);
                f.FillCircle(380, 150, 26, Pal.Gold);
                f.FillCircle(380, 150, 22, Pal.Yellow);
                Paint.Skyline(f, 0, 120, 480, 90, Pal.Plum, Pal.Salmon, 77, true);
                Paint.Skyline(f, 0, 150, 480, 80, Pal.Navy, Pal.Yellow, 78, true);
                f.Fill(0, 228, 480, 42, Pal.Ink);
            }
            fb.Copy(titleBase, 0, 0);
            // scrolling ticker tape
            string tape = "NMBS 48.20 ▲1.2%   OKFD 31.40 ▲0.4%   PTLX 62.10 ▼0.8%   HLXG 4.20 ▲3.1%   PXPG 2.40 ▼2.2%   GLDE 0.85 ▲9.9%   QNTA 8.80 ▲1.0%   ";
            int tw = Txt.Width(tape);
            int x = -(int)(t * 40) % tw;
            fb.Fill(0, 232, 480, 16, Pal.Navy);
            fb.HLine(0, 232, 480, Pal.Gold); fb.HLine(0, 247, 480, Pal.Gold);
            for (int k = 0; k < 3; k++) Txt.Draw(fb, tape, x + k * tw, 236, Pal.Yellow);
        }

        public static void TravelStrip(Framebuffer fb, float t, int hour)
        {
            int b = Paint.Bucket(hour);
            var basefb = Cached("travel" + b, f =>
            {
                Paint.Sky(f, 0, 0, W, 160, b, 81);
                Paint.Skyline(f, 0, 70, W, 90, b == 0 ? Pal.Navy : Pal.Slate, Pal.Yellow, 82, b == 0 || b == 3);
                f.Fill(0, 160, W, 92, Pal.Gray);
                f.Fill(0, 176, W, 50, Pal.Slate);
                for (int x = 0; x < W; x += 24) f.Fill(x, 200, 12, 2, Pal.Yellow);
                f.Fill(0, 226, W, 26, Pal.Gray);
            });
            fb.Clear(Pal.Ink);
            fb.Copy(basefb, 0, Hud.Height);
            // the taxi
            int cx = (int)(-60 + t * 420);
            int cy = Hud.Height + 188;
            fb.Fill(cx, cy, 56, 16, Pal.Gold);
            fb.Fill(cx + 12, cy - 10, 30, 11, Pal.Gold);
            fb.Fill(cx + 15, cy - 8, 11, 8, Pal.Cyan); fb.Fill(cx + 28, cy - 8, 11, 8, Pal.Cyan);
            fb.Fill(cx + 22, cy - 14, 12, 4, Pal.Ink); Txt.Draw(fb, "TAXI", cx + 22, cy - 14, Pal.Yellow, Fonts.Small);
            fb.HLine(cx, cy + 6, 56, Pal.Ink);
            fb.FillCircle(cx + 12, cy + 16, 6, Pal.Ink); fb.FillCircle(cx + 12, cy + 16, 2, Pal.Gray);
            fb.FillCircle(cx + 44, cy + 16, 6, Pal.Ink); fb.FillCircle(cx + 44, cy + 16, 2, Pal.Gray);
            if (b == 0 || b == 3) for (int i = 0; i < 30; i++) fb.FillBlend(cx + 56 + i, cy + 2 - i / 4, 1, 4 + i / 2, Pal.Yellow, 40);
        }
    }
}
