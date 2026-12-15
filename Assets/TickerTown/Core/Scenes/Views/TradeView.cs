using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>TickerTrade: the brokerage. Watchlists, charts, orders, positions, news and IPO requests.</summary>
    public sealed class TradeView : AppView
    {
        public override string Id => "trade";
        public override string Name => "TickerTrade";
        public override string ShortName => "Trade";
        public override string Url => "tickertrade.tt/" + (mode == 4 || tab == 5 ? "ipos" : selected.ToLowerInvariant());
        public override Sprite Icon => Icons.Chart;
        public override uint Color => Pal.Forest;

        int board;                 // 0 MAIN, 1 VENTURE, 2 MINE
        string selected = "NMBS";
        int range;                 // 0 1D, 1 1M, 2 3M, 3 1Y
        int tab;                   // desktop: TRADE POSITIONS ORDERS NEWS INFO IPOs
        int mode;                  // phone: 0 list, 1 detail, 2 ticket, 3 orders, 4 IPOs
        Side side = Side.Buy;
        OrderKind kind = OrderKind.Market;
        long qty = 10;
        double trigger;
        string msg; float msgT; bool msgErr;
        bool candles = true;
        readonly ScrollState listScroll = new ScrollState(), tabScroll = new ScrollState();
        float holdT;

        Stock Sel => W.Market.Get(selected);

        public override void OnOpen(string arg)
        {
            if (arg != null && W.Market.Get(arg) != null && !W.Market.Get(arg).Delisted)
            {
                selected = arg;
                if (Compact) mode = 1; else tab = 0;
            }
            else if (arg == "ipos") { if (Compact) mode = 4; else tab = 5; }
            EnsureSelected();
        }

        void EnsureSelected()
        {
            var s = Sel;
            if (s != null && !s.Delisted) return;
            foreach (var st in W.Market.Stocks) if (!st.Delisted) { selected = st.Ticker; break; }
        }

        public override bool Back()
        {
            if (!Compact) return false;
            if (mode == 2) { mode = 1; return true; }
            if (mode != 0) { mode = 0; tabScroll.Reset(); return true; }
            return false;
        }

        List<Stock> ListFor(int b)
        {
            var l = new List<Stock>();
            foreach (var s in W.Market.Stocks)
            {
                if (s.Delisted) continue;
                if (b == 0 && s.Board == Board.Main) l.Add(s);
                if (b == 1 && s.Board == Board.Venture) l.Add(s);
                if (b == 2 && (W.Held(s.Ticker) || W.Orders.Exists(o => o.Ticker == s.Ticker))) l.Add(s);
            }
            return l;
        }

        void Flash(string text, bool err)
        {
            msg = text; msgErr = err; msgT = 3;
            if (err) G.PlaySfx(Sfx.Error);
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            if (msgT > 0) msgT -= dt;
            EnsureSelected();
            if (Compact) Phone(ui, r, dt); else Desktop(ui, r, dt);
        }

        // ================================================================== desktop

        void Desktop(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            var s = Sel;
            fb.Fill(r, Pal.Ink);
            DrawWatchlist(ui, new RectI(r.X, r.Y, 140, r.H), dt, 15);
            fb.VLine(r.X + 141, r.Y, r.H, Pal.Slate);
            int rx = r.X + 144, rw = r.Right - rx - 2;
            DrawHeader(ui, s, new RectI(rx, r.Y + 2, rw, 30), false);
            DrawChart(ui, s, new RectI(rx, r.Y + 32, rw, 64), r.Y + 98, false);
            var tabs = new[] { "TRADE", "POSITIONS", "ORDERS (" + W.Orders.Count + ")", "NEWS", "INFO", "IPOs" };
            int nt = ui.Tabs(new RectI(rx, r.Y + 111, rw, 12), tabs, tab, Fonts.Small);
            if (nt != tab) { tab = nt; tabScroll.Reset(); }
            var area = new RectI(rx, r.Y + 125, rw, r.Bottom - r.Y - 126);
            switch (tab)
            {
                case 0: DrawTicket(ui, s, area, dt); break;
                case 1: DrawPositions(ui, area, dt); break;
                case 2: DrawOrders(ui, area, dt); break;
                case 3: DrawNews(ui, s, area, dt); break;
                case 4: DrawInfo(ui, s, area, dt); break;
                case 5: DrawIpos(ui, area, dt); break;
            }
        }

        void DrawWatchlist(Ui ui, RectI p, float dt, int rowH)
        {
            var fb = ui.Fb;
            fb.Fill(p, Pal.Navy);
            int nb = ui.Tabs(new RectI(p.X + 1, p.Y + 1, p.W - 2, 12), new[] { "MAIN", "VENTURE", "MINE" }, board, Fonts.Small);
            if (nb != board) { board = nb; listScroll.Reset(); }
            double idx = board == 1 ? W.Market.VentureIndex : W.Market.MainIndex;
            double prev = board == 1 ? W.Market.VenturePrevClose : W.Market.MainPrevClose;
            double ic = prev > 0 ? idx / prev - 1 : 0;
            Txt.Draw(fb, (board == 1 ? "VENTURE " : "MAIN ") + Fmt.F(idx, "0.0"), p.X + 3, p.Y + 16, Pal.Silver, Fonts.Small);
            Txt.Right(fb, Fmt.Pct(ic), p.Right - 3, p.Y + 16, ChgCol(ic), Fonts.Small);
            var list = ListFor(board);
            var view = new RectI(p.X, p.Y + 24, p.W, p.H - 24);
            int off = ui.BeginScroll(view, listScroll, list.Count * rowH, dt);
            for (int i = 0; i < list.Count; i++)
            {
                var st = list[i];
                var row = new RectI(p.X, view.Y + i * rowH - off, p.W - 2, rowH - 1);
                if (row.Bottom < view.Y || row.Y > view.Bottom) continue;
                bool sel = st.Ticker == selected && !Compact;
                fb.Fill(row, sel ? Pal.Slate : (i % 2 == 0 ? Pal.Navy : Pal.Hex(0x222741)));
                if (sel) fb.VLine(row.X, row.Y, row.H, Pal.Gold);
                Txt.Draw(fb, st.Ticker, row.X + 4, row.Y + (rowH - 8) / 2, st.IsPlayerCompany ? Pal.Gold : Pal.White);
                if (W.Held(st.Ticker)) fb.Draw(Icons.Dot, row.X + 34, row.Y + rowH / 2 - 2);
                if (st.OfferPrice > 0) Txt.Draw(fb, "DEAL", row.X + 40, row.Y + rowH / 2 - 2, Pal.Cyan, Fonts.Small);
                else if (st.ListedDay >= 0 && W.Day - st.ListedDay < 15) Txt.Draw(fb, "NEW", row.X + 40, row.Y + rowH / 2 - 2, Pal.Gold, Fonts.Small);
                Txt.Right(fb, Fmt.PriceBare(st.Price), row.Right - (Compact ? 50 : 46), row.Y + (rowH - 8) / 2, Pal.White);
                Txt.Right(fb, Arrow(st.Change) + Fmt.Pct(Math.Abs(st.Change), false, 1), row.Right - 3, row.Y + rowH / 2 - 2, ChgCol(st.Change), Fonts.Small);
                if (ui.Area(row, false, "stock:" + st.Ticker))
                {
                    if (selected != st.Ticker) { selected = st.Ticker; trigger = 0; }
                    if (Compact) { mode = 1; tabScroll.Reset(); }
                }
            }
            if (list.Count == 0) Txt.Wrapped(fb, board == 2 ? "You don't own anything yet. Pick a stock from MAIN or VENTURE." : "Nothing listed.", p.X + 5, view.Y + 4, p.W - 10, Pal.Gray);
            ui.EndScroll(view, listScroll);
        }

        void DrawHeader(Ui ui, Stock s, RectI h, bool compact)
        {
            var fb = ui.Fb;
            int sc = compact ? 1 : 2;
            Txt.Draw(fb, s.Ticker, h.X, h.Y, s.IsPlayerCompany ? Pal.Gold : Pal.White, null, sc);
            int tw = Txt.Width(s.Ticker) * sc + 5;
            Txt.Draw(fb, Txt.Fit(s.Name, compact ? h.W - tw - 50 : 110), h.X + tw, h.Y, Pal.Silver);
            if (!compact) Txt.Draw(fb, (s.Board == Board.Main ? "MAIN" : "VENTURE") + " / " + Stock.SectorName(s.Sector).ToUpperInvariant(), h.X + tw, h.Y + 10, Pal.Steel, Fonts.Small);
            Txt.Right(fb, Fmt.Price(s.Price), h.Right, h.Y, Pal.White, null, sc);
            string chg = (s.Change >= 0 ? "+" : "") + Fmt.PriceBare(s.Price - s.PrevClose) + "  " + Fmt.Pct(s.Change);
            Txt.Right(fb, chg, h.Right, h.Y + (compact ? 10 : 16), ChgCol(s.Change), compact ? Fonts.Small : Fonts.Main);
            var p = W.Pos(s.Ticker);
            string own = p == null ? "No position" : (p.Qty > 0 ? "Long " : "Short ") + Fmt.Int(Math.Abs(p.Qty)) + " at " + Fmt.Price(p.AvgCost);
            if (p != null && p.Qty > 0) own += " (" + Fmt.Pct(W.Ownership(s.Ticker), false, 2) + " of co.)";
            if (s.OfferPrice > 0) own = "TAKEOVER PENDING AT " + Fmt.Price(s.OfferPrice) + (p != null ? " - " + own : "");
            Txt.Draw(fb, Txt.Fit(own.ToUpperInvariant(), h.W - (compact ? 0 : 120), Fonts.Small), h.X, h.Y + (compact ? 18 : 20), s.OfferPrice > 0 ? Pal.Cyan : p == null ? Pal.Steel : Pal.Cyan, Fonts.Small);
        }

        // ------------------------------------------------------------------ chart

        void DrawChart(Ui ui, Stock s, RectI r, int rangeY, bool compact)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Hex(0x12101c));
            fb.Box(r, Pal.Navy);
            string[] ranges = W.Rig >= 2 || compact ? new[] { "1D", "1M", "3M", "1Y" } : new[] { "1D", "1M", "3M" };
            if (range >= ranges.Length) range = ranges.Length - 1;
            for (int i = 0; i < ranges.Length; i++)
                if (ui.Button(new RectI(r.X + i * 26, rangeY, 24, 11), ranges[i], i == range ? Btn.TabOn : Btn.Tab, true, null, Fonts.Small, "range:" + ranges[i])) range = i;
            if (!compact && W.Rig >= 2 && range > 0 && ui.Button(new RectI(r.X + ranges.Length * 26 + 6, rangeY, 46, 11), candles ? "CANDLE" : "LINE", Btn.Tab, true, null, Fonts.Small)) candles = !candles;

            var pts = new List<float>();
            var bars = new List<Bar>();
            if (range == 0)
            {
                if (s.IntradayCount > 0) for (int i = 0; i < s.IntradayCount; i++) pts.Add(s.Intraday[i]);
                else pts.Add((float)s.Price);
            }
            else
            {
                int n = range == 1 ? 22 : range == 2 ? 66 : 252;
                for (int i = Math.Max(0, s.Daily.Count - n); i < s.Daily.Count; i++) { bars.Add(s.Daily[i]); pts.Add(s.Daily[i].C); }
                if (pts.Count == 0) pts.Add((float)s.Price);
            }
            bool useCandles = range > 0 && W.Rig >= 2 && candles && bars.Count > 0 && !compact;
            float mn = float.MaxValue, mx = float.MinValue;
            if (useCandles) foreach (var b in bars) { mn = Math.Min(mn, b.L); mx = Math.Max(mx, b.H); }
            else foreach (var v in pts) { mn = Math.Min(mn, v); mx = Math.Max(mx, v); }
            if (range == 0) { mn = Math.Min(mn, (float)s.PrevClose); mx = Math.Max(mx, (float)s.PrevClose); }
            if (mx - mn < mn * 0.004f) { mx += mn * 0.002f + 0.001f; mn -= mn * 0.002f + 0.001f; }
            float pad = (mx - mn) * 0.08f; mn -= pad; mx += pad;
            int axisW = compact ? 30 : 40;
            int plotX = r.X + 3, plotW = r.W - axisW - 2, plotY = r.Y + 3, plotH = r.H - 6;
            Func<float, int> Y = v => plotY + plotH - 1 - (int)Math.Round((v - mn) / (mx - mn) * (plotH - 1));
            for (int g = 0; g <= 2; g++)
            {
                float v = mn + (mx - mn) * g / 2f;
                int gy = Y(v);
                for (int x = plotX; x < plotX + plotW; x += 3) fb.Set(x, gy, Pal.Navy);
                Txt.Draw(fb, Fmt.PriceBare(v), plotX + plotW + 3, gy - 2, Pal.Steel, Fonts.Small);
            }
            if (range == 0) { int py = Y((float)s.PrevClose); for (int x = plotX; x < plotX + plotW; x += 2) fb.Set(x, py, Pal.Slate); }
            if (useCandles)
            {
                int n = bars.Count;
                float cw = plotW / (float)Math.Max(n, 1);
                for (int i = 0; i < n; i++)
                {
                    var b = bars[i];
                    int cx = plotX + (int)(i * cw + cw / 2);
                    uint c = b.C >= b.O ? Pal.Lime : Pal.Red;
                    fb.VLine(cx, Y(b.H), Math.Max(1, Y(b.L) - Y(b.H) + 1), c);
                    int top = Y(Math.Max(b.O, b.C)), bot = Y(Math.Min(b.O, b.C));
                    int bw = Math.Max(1, (int)cw - 1);
                    fb.Fill(cx - bw / 2, top, bw, Math.Max(1, bot - top + 1), c);
                }
            }
            else
            {
                int n = range == 0 ? 78 : pts.Count;
                uint col = pts[pts.Count - 1] >= (range == 0 ? (float)s.PrevClose : pts[0]) ? Pal.Lime : Pal.Red;
                int lastX = -1, lastY = -1;
                for (int i = 0; i < pts.Count; i++)
                {
                    int x = plotX + (int)(i * (plotW - 1) / (float)Math.Max(1, n - 1));
                    int y = Y(pts[i]);
                    for (int yy = y + 1; yy < plotY + plotH; yy += 2) fb.Blend(x, yy, col, 22);
                    if (lastX >= 0) fb.Line(lastX, lastY, x, y, col);
                    lastX = x; lastY = y;
                }
                if (lastX >= 0) fb.FillCircle(lastX, lastY, 1, Pal.White);
            }
            var p = W.Pos(s.Ticker);
            if (p != null && p.AvgCost > mn && p.AvgCost < mx)
            {
                int ay = Y((float)p.AvgCost);
                for (int x = plotX; x < plotX + plotW; x += 4) { fb.Set(x, ay, Pal.Gold); fb.Set(x + 1, ay, Pal.Gold); }
                if (!compact) Txt.Right(fb, "AVG COST", plotX + plotW - 2, ay - 6, Pal.Gold, Fonts.Small);
            }
            foreach (var o in W.Orders)
            {
                if (o.Ticker != s.Ticker || o.Kind == OrderKind.Market || o.Trigger <= mn || o.Trigger >= mx) continue;
                int oy = Y((float)o.Trigger);
                for (int x = plotX; x < plotX + plotW; x += 6) fb.HLine(x, oy, 3, Pal.Cyan);
            }
            string lbl = range == 0 ? (s.IntradayCount > 0 ? "TODAY" : "WAITING FOR THE OPEN") : range == 1 ? "1 MONTH" : range == 2 ? "3 MONTHS" : "1 YEAR";
            Txt.Draw(fb, lbl, plotX + 2, plotY + 1, Pal.Steel, Fonts.Small);
            if (!compact && s.NextEarningsDay >= W.Day) Txt.Right(fb, "EARNINGS " + Cal.ShortDate(s.NextEarningsDay).ToUpperInvariant(), plotX + plotW - 2, plotY + 1, Pal.Gold, Fonts.Small);
            if (!W.MarketOpenNow())
            {
                string c = "MARKET CLOSED";
                int cw = Txt.Width(c, Fonts.Small) + 6;
                fb.FillBlend(plotX + plotW - cw - 2, plotY + plotH - 9, cw, 8, Pal.DarkRed, 170);
                Txt.Draw(fb, c, plotX + plotW - cw + 1, plotY + plotH - 8, Pal.White, Fonts.Small);
            }
        }

        // ------------------------------------------------------------------ ticket

        static long StepFor(long q)
        {
            long step = 1;
            while (step * 10 <= q) step *= 10;
            return step;
        }

        void DrawTicket(Ui ui, Stock s, RectI a, float dt)
        {
            var fb = ui.Fb;
            bool c = Compact;
            int x = a.X, y = a.Y + 1;
            var sides = new List<Side> { Side.Buy, Side.Sell };
            if (W.CanShort) { sides.Add(Side.Short); sides.Add(Side.Cover); }
            int sw = c ? (a.W - 6) / 4 : 44;
            for (int i = 0; i < sides.Count; i++)
            {
                var sd = sides[i];
                Btn st = side == sd ? (sd == Side.Buy || sd == Side.Cover ? Btn.Primary : Btn.Danger) : Btn.Normal;
                if (ui.Button(new RectI(x + i * (sw + 2), y, sw, 13), sd.ToString().ToUpperInvariant(), st, true, null, Fonts.Small, "side:" + sd))
                { side = sd; qty = Math.Max(1, Math.Min(qty, Math.Max(1, W.MaxQty(s, side)))); }
            }
            if (!W.CanShort) Txt.Draw(fb, "SHORTING LOCKED", x + 2 * (sw + 2) + 3, y + 4, Pal.Steel, Fonts.Small);
            string[] kinds = { "MARKET", "LIMIT", "STOP" };
            int kx = c ? x : x + 4 * 46 + 8, ky = c ? y + 16 : y;
            int kw = c ? (a.W - 4) / 3 : 40;
            for (int i = 0; i < 3; i++)
            {
                bool en = i == 0 || W.CanLimit;
                if (ui.Button(new RectI(kx + i * (kw + 2), ky, kw, 13), kinds[i], (int)kind == i ? Btn.TabOn : Btn.Tab, en, null, Fonts.Small, "kind:" + kinds[i]))
                {
                    kind = (OrderKind)i;
                    if (trigger <= 0) trigger = Math.Round(s.Price, s.Price < 1 ? 3 : 2);
                }
            }
            y = ky + 16;
            long max = W.MaxQty(s, side);
            Txt.Draw(fb, "QTY", x, y + 4, Pal.Silver, Fonts.Small);
            var qr = new RectI(x + 18, y, c ? a.W - 20 : 116, 13);
            int d = ui.Stepper(qr, Fmt.Int(qty), qty > 1, true);
            bool holdDec = ui.Held(new RectI(qr.X, qr.Y, 16, qr.H)), holdInc = ui.Held(new RectI(qr.Right - 16, qr.Y, 16, qr.H));
            if (holdDec || holdInc) { holdT += dt; if (holdT > 0.45f) { d = holdInc ? 1 : -1; holdT = 0.38f; } } else holdT = 0;
            if (d > 0) qty += StepFor(qty);
            if (d < 0) qty = Math.Max(1, qty - StepFor(qty - 1));
            string[] presets = { "10%", "25%", "50%", "MAX" };
            double[] fr = { 0.1, 0.25, 0.5, 1 };
            int px0 = c ? x : x + 140, py0 = c ? y + 16 : y;
            int pw = c ? (a.W - 6) / 4 : 38;
            for (int i = 0; i < 4; i++)
                if (ui.Button(new RectI(px0 + i * (pw + 2), py0, pw, 13), presets[i], Btn.Normal, max > 0, null, Fonts.Small, "preset:" + presets[i])) qty = Math.Max(1, (long)(max * fr[i]));
            y = py0 + 16;
            if (kind != OrderKind.Market)
            {
                Txt.Draw(fb, kind == OrderKind.Limit ? "LIMIT" : "STOP", x, y + 4, Pal.Silver, Fonts.Small);
                double step = Math.Max(s.Price < 1 ? 0.001 : 0.01, Math.Round(s.Price * 0.005, s.Price < 1 ? 3 : 2));
                int dd = ui.Stepper(new RectI(x + 24, y, c ? a.W - 72 : 112, 13), Fmt.Price(trigger), trigger > step, true);
                if (dd != 0) trigger = Math.Max(step, Math.Round(trigger + dd * step, s.Price < 1 ? 3 : 2));
                if (ui.Button(new RectI(c ? a.Right - 44 : x + 142, y, 44, 13), "AT LAST", Btn.Normal, true, null, Fonts.Small)) trigger = Math.Round(s.Price, s.Price < 1 ? 3 : 2);
                if (!c)
                {
                    string hint = kind == OrderKind.Limit ? (side == Side.Buy || side == Side.Cover ? "fills at or below" : "fills at or above") : (side == Side.Buy || side == Side.Cover ? "triggers at or above" : "triggers at or below");
                    Txt.Draw(fb, hint.ToUpperInvariant(), x + 192, y + 4, Pal.Steel, Fonts.Small);
                }
                y += 16;
            }
            double est = W.EstimateFill(s, side, qty);
            bool buying = side == Side.Buy || side == Side.Cover;
            double impact = Math.Abs(est / s.Price - 1);
            Txt.Draw(fb, (buying ? "EST. COST " : "EST. PROCEEDS ") + Fmt.Money(est * qty + (buying ? Market.Commission : -Market.Commission), true), x, y + 1, Pal.White, Fonts.Small);
            Txt.Draw(fb, "FILL ~" + Fmt.Price(est) + "  IMPACT " + Fmt.Pct(impact, false, 2) + "  FEE $4.95", x, y + 8, Pal.Steel, Fonts.Small);
            if (side == Side.Buy) Txt.Draw(fb, "AFTER: " + Fmt.Pct((W.Qty(s.Ticker) + qty) / (double)s.Shares, false, 3) + " OF COMPANY (MAX " + Fmt.Compact(max) + ")", x, y + 15, Pal.Steel, Fonts.Small);
            else Txt.Draw(fb, "AVAILABLE: " + Fmt.Int(max), x, y + 15, Pal.Steel, Fonts.Small);
            if (c) Txt.Draw(fb, "PHONE ORDERS USE 1% BATTERY", x, y + 22, Pal.Steel, Fonts.Small);

            var pr = c ? new RectI(a.X, a.Bottom - 18, a.W, 17) : new RectI(a.Right - 106, a.Bottom - 19, 104, 18);
            bool canPlace = qty > 0 && (side != Side.Sell || max > 0) && (side != Side.Cover || max > 0);
            string label = (kind == OrderKind.Market && W.MarketOpenNow() ? "" : "QUEUE ") + side.ToString().ToUpperInvariant() + " " + Fmt.Compact(qty);
            if (ui.Button(pr, label, buying ? Btn.Primary : Btn.Danger, canPlace, null, null, "place"))
            {
                string err = W.PlaceOrder(s.Ticker, side, kind, qty, trigger, Device);
                if (err != null) Flash(err, true);
                else
                {
                    Flash(kind == OrderKind.Market && W.MarketOpenNow() ? "Order filled." : "Order placed.", false);
                    if (c) mode = 1;
                }
            }
            if (msgT > 0 && msg != null)
            {
                var mr = c ? new RectI(a.X, a.Bottom - 38, a.W, 18) : new RectI(a.X, a.Bottom - 19, a.W - 110, 18);
                fb.FillBlend(mr.X, mr.Y, mr.W, mr.H, msgErr ? Pal.DarkRed : Pal.Forest, 220);
                Txt.Wrapped(fb, msg, mr.X + 3, mr.Y + 2, mr.W - 6, Pal.White, Fonts.Small, 2);
            }
        }

        // ------------------------------------------------------------------ positions / orders / news / info

        void DrawPositions(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            bool c = Compact;
            if (!c) Txt.Draw(fb, "TICKER   QTY        AVG      LAST     P/L         OWN", a.X + 2, a.Y, Pal.Steel, Fonts.Small);
            var view = new RectI(a.X, a.Y + (c ? 0 : 8), a.W, a.H - (c ? 18 : 26));
            var list = new List<Position>(W.Positions.Values);
            List(ui, view, tabScroll, list.Count, c ? 18 : 12, dt, (i, row) =>
            {
                var p = list[i];
                var s = W.Market.Get(p.Ticker);
                if (s == null) return;
                if (i % 2 == 0) fb.Fill(row, Pal.Hex(0x1c1a2c));
                double pnl = p.Qty > 0 ? (s.Price - p.AvgCost) * p.Qty : (p.AvgCost - s.Price) * -p.Qty;
                if (c)
                {
                    Txt.Draw(fb, s.Ticker, row.X + 2, row.Y + 1, s.IsPlayerCompany ? Pal.Gold : Pal.White);
                    Txt.Draw(fb, (p.Qty < 0 ? "SHORT " : "") + Fmt.Compact(Math.Abs(p.Qty)) + " AT " + Fmt.PriceBare(p.AvgCost), row.X + 2, row.Y + 10, Pal.Silver, Fonts.Small);
                    Txt.Right(fb, Fmt.MoneyShort(Math.Abs(p.Qty) * s.Price), row.Right - 2, row.Y + 1, Pal.White);
                    Txt.Right(fb, Fmt.MoneyShort(pnl), row.Right - 2, row.Y + 10, ChgCol(pnl), Fonts.Small);
                    return;
                }
                Txt.Draw(fb, s.Ticker, row.X + 2, row.Y + 2, s.IsPlayerCompany ? Pal.Gold : Pal.White);
                Txt.Right(fb, (p.Qty < 0 ? "-" : "") + Fmt.Compact(Math.Abs(p.Qty)), row.X + 74, row.Y + 3, p.Qty < 0 ? Pal.Salmon : Pal.White, Fonts.Small);
                Txt.Right(fb, Fmt.PriceBare(p.AvgCost), row.X + 118, row.Y + 3, Pal.Silver, Fonts.Small);
                Txt.Right(fb, Fmt.PriceBare(s.Price), row.X + 160, row.Y + 3, Pal.Silver, Fonts.Small);
                Txt.Right(fb, Fmt.MoneyShort(pnl), row.X + 220, row.Y + 3, ChgCol(pnl), Fonts.Small);
                if (p.Qty > 0) Txt.Right(fb, Fmt.Pct(W.Ownership(s.Ticker), false, 2), row.X + 268, row.Y + 3, W.Ownership(s.Ticker) >= 0.01 ? Pal.Gold : Pal.Steel, Fonts.Small);
                if (p.Locked > 0) fb.Draw(Icons.Lock, row.X + 274, row.Y + 2);
            }, i =>
            {
                var p = list[i];
                selected = p.Ticker; side = p.Qty > 0 ? Side.Sell : Side.Cover; qty = Math.Max(1, Math.Abs(p.Qty) - p.Locked);
                if (c) mode = 1; else tab = 0;
            }, "pos");
            if (list.Count == 0) Txt.Draw(fb, "No open positions.", a.X + 4, view.Y + 4, Pal.Gray);
            fb.HLine(a.X, a.Bottom - 17, a.W, Pal.Slate);
            Txt.Draw(fb, "CASH " + Fmt.MoneyShort(W.Cash) + "  LONG " + Fmt.MoneyShort(W.LongValue()) + "  SHORT " + Fmt.MoneyShort(W.ShortValue()), a.X + 2, a.Bottom - 15, Pal.Silver, Fonts.Small);
            Txt.Draw(fb, "REALIZED " + Fmt.MoneyShort(W.RealizedPnl) + "  DIVIDENDS " + Fmt.MoneyShort(W.Dividends), a.X + 2, a.Bottom - 8, ChgCol(W.RealizedPnl), Fonts.Small);
        }

        void DrawOrders(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var orders = new List<Order>(W.Orders);
            List(ui, a, tabScroll, orders.Count, Compact ? 22 : 15, dt, (i, row) =>
            {
                var o = orders[i];
                fb.Fill(row, i % 2 == 0 ? Pal.Hex(0x1c1a2c) : Pal.Ink);
                Txt.Draw(fb, Txt.Fit(o.Describe(), row.W - 56, Fonts.Main), row.X + 3, row.Y + 3, o.IsBuy ? Pal.Lime : Pal.Salmon);
                if (Compact) Txt.Draw(fb, "PLACED " + Cal.ShortDate(Cal.Day(o.Placed)).ToUpperInvariant(), row.X + 3, row.Y + 13, Pal.Steel, Fonts.Small);
                if (ui.Button(new RectI(row.Right - 50, row.Y + 1, 48, 12), "CANCEL", Btn.Danger, true, null, Fonts.Small, "cancel:" + o.Id)) W.CancelOrder(o.Id);
            });
            if (orders.Count == 0) Empty(fb, a, "No open orders. Limit and stop orders stay active until they fill or you cancel them, even while you're out of the house.");
        }

        void DrawNews(Ui ui, Stock s, RectI a, float dt)
        {
            var fb = ui.Fb;
            var items = new List<NewsItem>();
            for (int i = W.News.Count - 1; i >= 0; i--) if (W.News[i].Ticker == s.Ticker || W.News[i].Ticker2 == s.Ticker) items.Add(W.News[i]);
            List(ui, a, tabScroll, items.Count, 20, dt, (i, row) =>
            {
                var n = items[i];
                Txt.Draw(fb, Cal.ShortDate(Cal.Day(n.Time)).ToUpperInvariant(), row.X + 2, row.Y + 2, Pal.Steel, Fonts.Small);
                fb.VLine(row.X + 30, row.Y + 1, 17, CatColor(n.Category));
                Txt.Wrapped(fb, n.Text, row.X + 34, row.Y + 1, row.W - 36, n.Tone > 0 ? Pal.Lime : n.Tone < 0 ? Pal.Salmon : Pal.White, Fonts.Main, 2);
            }, i => Host?.Open("news", items[i].Time + "|" + items[i].Text), "news");
            if (items.Count == 0) Empty(fb, a, "No recent news about " + s.Name + ".");
        }

        void DrawInfo(Ui ui, Stock s, RectI a, float dt)
        {
            var fb = ui.Fb;
            var lines = new List<KeyValuePair<string, string>>();
            var ceoChar = Characters.CeoOf(s.Ticker);
            lines.Add(new KeyValuePair<string, string>("CEO", s.Ceo + (ceoChar != null && W.Met(ceoChar.Id) ? " (" + Rel.TierName(W.Rel(ceoChar.Id)) + ")" : "")));
            lines.Add(new KeyValuePair<string, string>("Market cap", Fmt.MoneyShort(s.MarketCap) + " (" + Fmt.Compact(s.Shares) + " shares)"));
            lines.Add(new KeyValuePair<string, string>("Makes", s.Products.Length > 0 ? string.Join(", ", s.Products) : "-"));
            lines.Add(new KeyValuePair<string, string>("Volume", Fmt.Compact(s.VolumeToday) + " today, avg " + Fmt.Compact(s.AvgVolume)));
            lines.Add(new KeyValuePair<string, string>("Day range", Fmt.PriceBare(s.Low) + " - " + Fmt.PriceBare(s.High)));
            if (s.DivYield > 0) lines.Add(new KeyValuePair<string, string>("Dividend", Fmt.Pct(s.DivYield, false, 1) + " yield, paid quarterly"));
            lines.Add(new KeyValuePair<string, string>("Next earnings", s.NextEarningsDay >= W.Day ? Cal.DateStr(s.NextEarningsDay) : "next quarter"));
            if (s.ListedDay >= 0) lines.Add(new KeyValuePair<string, string>("Listed", Cal.DateStr(s.ListedDay)));
            if (s.OfferPrice > 0) lines.Add(new KeyValuePair<string, string>("Takeover", "Bid at " + Fmt.Price(s.OfferPrice) + " by " + s.OfferBy));
            if (W.Rig >= 2)
            {
                lines.Add(new KeyValuePair<string, string>("P/E", s.Profitable && s.PE > 0 ? Fmt.F(s.PE, "0.0") + " (sector " + Fmt.F(s.SectorPE, "0") + ")" : "n/a (not profitable)"));
                string[] ratings = { "Strong Sell", "Sell", "Hold", "Buy", "Strong Buy" };
                lines.Add(new KeyValuePair<string, string>("Analysts", ratings[s.Rating + 2]));
            }
            else lines.Add(new KeyValuePair<string, string>("Fundamentals", "needs a Triple-Screen Rig"));
            if (W.Rig >= 3)
            {
                double flow = Math.Log(s.Fair * Math.Exp(s.Sentiment) / s.Price);
                lines.Add(new KeyValuePair<string, string>("Order flow", flow > 0.03 ? "Buyers in control" : flow < -0.03 ? "Sellers in control" : "Balanced"));
                if (s.NextEarningsDay >= W.Day) lines.Add(new KeyValuePair<string, string>("Whisper", s.QuarterBias > 0.015 ? "Street expects a beat" : s.QuarterBias < -0.015 ? "Street expects a miss" : "No strong whisper"));
            }
            double own = W.Ownership(s.Ticker);
            string tier = own >= 0.10 ? "Board-level" : own >= 0.05 ? "Major shareholder" : own >= 0.01 ? "Notable" : own > 0 ? "Small holder" : "-";
            lines.Add(new KeyValuePair<string, string>("Your stake", own > 0 ? Fmt.Pct(own, false, 3) + " " + tier : "none"));
            int labelW = Compact ? 58 : 82;
            var blurb = Fonts.Main.Wrap(s.Blurb ?? "", a.W - 8);
            int off = ui.BeginScroll(a, tabScroll, lines.Count * 10 + 6 + blurb.Count * 10, dt);
            int y = a.Y + 2 - off;
            foreach (var kv in lines)
            {
                Txt.Draw(fb, kv.Key.ToUpperInvariant(), a.X + 2, y + 2, Pal.Steel, Fonts.Small);
                Txt.Draw(fb, Txt.Fit(kv.Value, a.W - labelW - 4), a.X + labelW, y, Pal.White);
                y += 10;
            }
            y += 6;
            foreach (var l in blurb) { Txt.Draw(fb, l, a.X + 2, y, Pal.Silver); y += 10; }
            ui.EndScroll(a, tabScroll);
        }

        // ------------------------------------------------------------------ IPOs

        void DrawIpos(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var list = new List<IpoInfo>();
            foreach (var i in W.Events.Ipos) if (i.Status == "filed") list.Add(i);
            var recent = new List<IpoInfo>();
            for (int i = W.Events.Ipos.Count - 1; i >= 0 && recent.Count < 6; i--) if (W.Events.Ipos[i].Status == "listed") recent.Add(W.Events.Ipos[i]);
            int cardH = Compact ? 44 : 34;
            int total = list.Count * cardH + 14 + recent.Count * 11 + 10;
            int off = ui.BeginScroll(a, tabScroll, total, dt);
            int y = a.Y - off;
            Section(fb, a.X + 2, y + 1, "Upcoming listings: request shares at the IPO price");
            y += 9;
            if (list.Count == 0) { Txt.Draw(fb, "No IPOs in the pipeline right now. Watch the news!", a.X + 4, y + 2, Pal.Gray); y += 14; }
            foreach (var ipo in list)
            {
                var card = new RectI(a.X, y, a.W - 4, cardH - 2);
                fb.Fill(card, Pal.Hex(0x1c1a2c));
                fb.VLine(card.X, card.Y, card.H, Pal.Gold);
                Txt.Draw(fb, ipo.Ticker, card.X + 4, card.Y + 2, Pal.Gold);
                Txt.Draw(fb, Txt.Fit(ipo.Name, Compact ? 110 : 130), card.X + 36, card.Y + 2, Pal.White);
                string info = (ipo.Board == Board.Main ? "MAIN" : "VENT") + " " + Cal.ShortDate(ipo.ListDay).ToUpperInvariant() + "  " + Fmt.PriceBare(ipo.Lo) + "-" + Fmt.PriceBare(ipo.Hi) + "  DEMAND " + (ipo.Hype > 65 ? "HOT" : ipo.Hype > 40 ? "SOLID" : "WEAK");
                Txt.Draw(fb, info, card.X + 4, card.Y + 12, Pal.Silver, Fonts.Small);
                W.IpoEscrow.TryGetValue(ipo.Ticker, out double req);
                int by = Compact ? card.Y + 21 : card.Y + 20;
                int bx = Compact ? card.X + 4 : card.Right - 210;
                if (req > 0) Txt.Draw(fb, "REQUESTED " + Fmt.MoneyShort(req), Compact ? card.X + 4 : card.X + 4, Compact ? card.Y + 35 : by + 3, Pal.Cyan, Fonts.Small);
                double[] amts = { 1000, 5000, 25000 };
                if (Compact) bx = card.X + 4;
                for (int k = 0; k < amts.Length; k++)
                    if (ui.Button(new RectI(bx + k * 46, by, 44, 12), "+" + Fmt.MoneyShort(amts[k]), Btn.Gold, W.Cash >= amts[k], null, Fonts.Small, "ipo:" + ipo.Ticker + ":" + amts[k]))
                    {
                        string err = W.RequestIpo(ipo.Ticker, amts[k], Device);
                        if (err != null) Flash(err, true);
                    }
                if (req > 0 && ui.Button(new RectI(bx + 3 * 46, by, 46, 12), "CANCEL", Btn.Danger, true, null, Fonts.Small)) W.CancelIpoRequest(ipo.Ticker, null);
                y += cardH;
            }
            y += 4;
            Section(fb, a.X + 2, y, "Recent IPOs");
            y += 9;
            foreach (var ipo in recent)
            {
                var st = W.Market.Get(ipo.Ticker);
                double now = st != null && !st.Delisted ? st.Price : ipo.Price;
                Txt.Draw(fb, ipo.Ticker, a.X + 4, y, Pal.White, Fonts.Small);
                Txt.Draw(fb, "IPO " + Fmt.PriceBare(ipo.Price) + " -> " + Fmt.PriceBare(now), a.X + 30, y, Pal.Silver, Fonts.Small);
                Txt.Right(fb, Fmt.Pct(now / ipo.Price - 1), a.Right - 8, y, ChgCol(now / ipo.Price - 1), Fonts.Small);
                y += 11;
            }
            ui.EndScroll(a, tabScroll);
            if (msgT > 0 && msg != null)
            {
                fb.FillBlend(a.X, a.Bottom - 12, a.W, 12, msgErr ? Pal.DarkRed : Pal.Forest, 220);
                Txt.Draw(fb, Txt.Fit(msg, a.W - 6, Fonts.Small), a.X + 3, a.Bottom - 9, Pal.White, Fonts.Small);
            }
        }

        // ================================================================== phone

        void Phone(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            var s = Sel;
            fb.Fill(r, Pal.Ink);
            switch (mode)
            {
                case 0:
                    {
                        int nb = Chips(ui, new RectI(r.X, r.Y, r.W, 12), new[] { "MAIN", "VENT", "MINE", "ORDERS", "IPOs" }, board > 2 ? 0 : board);
                        if (nb == 3) { mode = 3; tabScroll.Reset(); break; }
                        if (nb == 4) { mode = 4; tabScroll.Reset(); break; }
                        if (nb != board) { board = nb; listScroll.Reset(); }
                        DrawWatchlist(ui, new RectI(r.X, r.Y + 13, r.W, r.H - 13), dt, 15);
                        break;
                    }
                case 1:
                    {
                        DrawHeader(ui, s, new RectI(r.X + 2, r.Y + 1, r.W - 4, 26), true);
                        DrawChart(ui, s, new RectI(r.X, r.Y + 27, r.W, 66), r.Y + 95, true);
                        var info = new RectI(r.X, r.Y + 108, r.W, r.H - 108 - 34);
                        DrawInfo(ui, s, info, dt);
                        int bw = (r.W - 6) / 4;
                        var sides = new List<Side> { Side.Buy, Side.Sell };
                        if (W.CanShort) { sides.Add(Side.Short); sides.Add(Side.Cover); }
                        bw = (r.W - 2 * (sides.Count - 1)) / sides.Count;
                        for (int i = 0; i < sides.Count; i++)
                        {
                            var sd = sides[i];
                            bool buy = sd == Side.Buy || sd == Side.Cover;
                            if (ui.Button(new RectI(r.X + i * (bw + 2), r.Bottom - 32, bw, 15), sd.ToString().ToUpperInvariant(), buy ? Btn.Primary : Btn.Danger, true, null, null, "open:" + sd))
                            {
                                side = sd; kind = OrderKind.Market;
                                qty = Math.Max(1, Math.Min(qty, Math.Max(1, W.MaxQty(s, side))));
                                mode = 2;
                            }
                        }
                        if (ui.Button(new RectI(r.X, r.Bottom - 15, r.W, 14), "NEWS ABOUT " + s.Ticker, Btn.Ghost, true, null, Fonts.Small)) Host?.Open("news", "ticker:" + s.Ticker);
                        break;
                    }
                case 2:
                    Txt.Draw(fb, side.ToString().ToUpperInvariant() + " " + s.Ticker + "  " + Fmt.Price(s.Price), r.X + 2, r.Y + 2, side == Side.Buy || side == Side.Cover ? Pal.Lime : Pal.Salmon);
                    DrawTicket(ui, s, new RectI(r.X + 1, r.Y + 13, r.W - 2, r.H - 14), dt);
                    break;
                case 3:
                    Section(fb, r.X + 2, r.Y + 2, "Open orders");
                    DrawOrders(ui, new RectI(r.X, r.Y + 10, r.W, r.H - 10), dt);
                    break;
                case 4:
                    DrawIpos(ui, new RectI(r.X, r.Y + 1, r.W, r.H - 1), dt);
                    break;
            }
        }
    }
}
