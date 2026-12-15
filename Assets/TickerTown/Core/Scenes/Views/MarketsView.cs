using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Market Pulse: indices, movers, sectors, the IPO calendar, deals, earnings and the economy.</summary>
    public sealed class MarketsView : AppView
    {
        public override string Id => "markets";
        public override string Name => "Market Pulse";
        public override string ShortName => "Pulse";
        public override string Url => "pulse.tt/" + Slugs[tab];
        public override Sprite Icon => Icons.Up;
        public override uint Color => Pal.DeepBlue;

        static readonly string[] Tabs = { "OVERVIEW", "IPO CALENDAR", "DEALS", "EARNINGS", "ECONOMY" };
        static readonly string[] TabsShort = { "MKT", "IPOs", "DEALS", "EARN", "ECON" };
        static readonly string[] Slugs = { "overview", "ipo-calendar", "deals", "earnings", "economy" };

        int tab;
        readonly ScrollState scroll = new ScrollState();

        public override void OnOpen(string arg)
        {
            int i = Array.IndexOf(Slugs, arg);
            if (i >= 0) { tab = i; scroll.Reset(); }
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Hex(0x12101c));
            int nt = Chips(ui, new RectI(r.X + 1, r.Y + 1, r.W - 2, 12), Compact ? TabsShort : Tabs, tab);
            if (nt != tab) { tab = nt; scroll.Reset(); }
            var a = new RectI(r.X + 2, r.Y + 15, r.W - 4, r.H - 16);
            switch (tab)
            {
                case 0: Overview(ui, a, dt); break;
                case 1: IpoCalendar(ui, a, dt); break;
                case 2: Deals(ui, a, dt); break;
                case 3: Earnings(ui, a, dt); break;
                case 4: Economy(ui, a, dt); break;
            }
        }

        // ------------------------------------------------------------------ overview

        void IndexCard(Framebuffer fb, RectI c, string name, double v, double prev, List<float> hist)
        {
            fb.Fill(c, Pal.Navy);
            double ch = prev > 0 ? v / prev - 1 : 0;
            Txt.Draw(fb, name, c.X + 4, c.Y + 3, Pal.Silver, Fonts.Small);
            Txt.Draw(fb, Fmt.F(v, "0.00"), c.X + 4, c.Y + 11, Pal.White);
            Txt.Right(fb, Fmt.Pct(ch), c.Right - 4, c.Y + 12, ChgCol(ch), Fonts.Small);
            Line(fb, new RectI(c.X + 4, c.Y + 22, c.W - 8, c.H - 25), hist, Math.Max(0, hist.Count - 66), hist.Count >= 2 && hist[hist.Count - 1] >= hist[Math.Max(0, hist.Count - 66)] ? Pal.Lime : Pal.Red);
        }

        void Overview(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var m = W.Market;
            var movers = new List<Stock>();
            foreach (var s in m.Stocks) if (!s.Delisted) movers.Add(s);
            var sectors = (Sector[])Enum.GetValues(typeof(Sector));
            int contentH = Compact ? 64 + 14 + 8 * 11 + 14 + sectors.Length * 10 + 20 : a.H;
            int off = Compact ? ui.BeginScroll(a, scroll, contentH, dt) : 0;
            int y = a.Y - off;
            int cw = Compact ? (a.W - 4) / 2 : 150;
            IndexCard(fb, new RectI(a.X, y, cw, 58), "MAIN BOARD", m.MainIndex, m.MainPrevClose, m.MainIndexHist);
            IndexCard(fb, new RectI(a.X + cw + 4, y, cw, 58), "VENTURE BOARD", m.VentureIndex, m.VenturePrevClose, m.VentureIndexHist);
            if (!Compact)
            {
                var mood = new RectI(a.X + 2 * cw + 8, y, a.Right - (a.X + 2 * cw + 8), 58);
                fb.Fill(mood, Pal.Navy);
                Txt.Draw(fb, "MARKET MOOD", mood.X + 4, mood.Y + 3, Pal.Silver, Fonts.Small);
                Txt.Draw(fb, m.Regime.Name, mood.X + 4, mood.Y + 11, RegimeColor(m.RegimeId), null, 2);
                Txt.Wrapped(fb, RegimeBlurb(m.RegimeId), mood.X + 4, mood.Y + 29, mood.W - 8, Pal.Silver, Fonts.Small, 4);
            }
            y += 62;

            movers.Sort((p, q) => q.Change.CompareTo(p.Change));
            int colW = Compact ? a.W : (a.W - 8) / 3;
            int gx = a.X, gy = y;
            int nm = Compact ? 4 : 8;
            Section(fb, gx, gy, "Top gainers");
            for (int i = 0; i < Math.Min(nm, movers.Count / 2); i++) MoverRow(ui, movers[i], gx, gy + 8 + i * 11, colW);
            if (Compact) { gy += 8 + 4 * 11 + 4; }
            else gx += colW + 4;
            Section(fb, gx, gy, "Top losers");
            for (int i = 0; i < Math.Min(nm, movers.Count / 2); i++) MoverRow(ui, movers[movers.Count - 1 - i], gx, gy + 8 + i * 11, colW);
            if (Compact) gy += 8 + 4 * 11 + 6;
            else gx += colW + 4;

            Section(fb, gx, gy, "Sectors today");
            int sy = gy + 8;
            foreach (var sec in sectors)
            {
                double sum = 0; int n = 0;
                foreach (var s in m.Stocks) if (!s.Delisted && s.Sector == sec) { sum += s.Change; n++; }
                double avg = n > 0 ? sum / n : 0;
                Txt.Draw(fb, Stock.SectorName(sec).ToUpperInvariant(), gx, sy + 1, Pal.Silver, Fonts.Small);
                int mid = gx + colW - 46;
                int bar = (int)Math.Max(-20, Math.Min(20, avg * 1000));
                if (bar > 0) fb.Fill(mid, sy + 1, bar, 5, Pal.Lime); else if (bar < 0) fb.Fill(mid + bar, sy + 1, -bar, 5, Pal.Red);
                fb.VLine(mid, sy, 7, Pal.Steel);
                Txt.Right(fb, Fmt.Pct(avg, true, 1), gx + colW - 2, sy + 1, ChgCol(avg), Fonts.Small);
                sy += Compact ? 10 : 9;
            }
            if (Compact)
            {
                sy += 4;
                Txt.Draw(fb, "MOOD: " + m.Regime.Name.ToUpperInvariant(), a.X, sy, RegimeColor(m.RegimeId), Fonts.Small);
                ui.EndScroll(a, scroll);
            }
        }

        void MoverRow(Ui ui, Stock s, int x, int y, int w)
        {
            var fb = ui.Fb;
            Txt.Draw(fb, s.Ticker, x, y, W.Held(s.Ticker) ? Pal.Gold : Pal.White);
            Txt.Right(fb, Fmt.PriceBare(s.Price), x + w - 46, y, Pal.Silver);
            Txt.Right(fb, Fmt.Pct(s.Change, true, 1), x + w - 2, y + 1, ChgCol(s.Change), Fonts.Small);
            if (ui.Area(new RectI(x, y - 1, w, 10), false, "pulse:" + s.Ticker)) Host?.Open("trade", s.Ticker);
        }

        static uint RegimeColor(int id) => id == Regime.Bull ? Pal.Lime : id == Regime.Steady ? Pal.Cyan : id == Regime.Choppy ? Pal.Gold : Pal.Red;

        static string RegimeBlurb(int id)
        {
            switch (id)
            {
                case Regime.Bull: return "Prices drifting higher. Dips get bought fast.";
                case Regime.Steady: return "Calm markets. Fundamentals matter most.";
                case Regime.Choppy: return "Big swings both ways. Size positions carefully.";
                case Regime.Bear: return "Sellers in charge. Cash and shorts shine.";
                default: return "Panic selling everywhere. Bargains for the brave.";
            }
        }

        // ------------------------------------------------------------------ IPOs

        void IpoCalendar(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var filed = new List<IpoInfo>();
            var done = new List<IpoInfo>();
            foreach (var i in W.Events.Ipos) if (i.Status == "filed") filed.Add(i);
            for (int i = W.Events.Ipos.Count - 1; i >= 0; i--) if (W.Events.Ipos[i].Status != "filed") done.Add(W.Events.Ipos[i]);
            filed.Sort((p, q) => p.ListDay.CompareTo(q.ListDay));
            int cardH = Compact ? 44 : 36;
            int total = 10 + Math.Max(1, filed.Count) * cardH + 14 + done.Count * 11 + 4;
            int off = ui.BeginScroll(a, scroll, total, dt);
            int y = a.Y - off;
            Section(fb, a.X, y, "Upcoming listings");
            y += 9;
            if (filed.Count == 0) { Txt.Draw(fb, "No companies have filed to go public right now.", a.X + 2, y + 4, Pal.Gray); y += cardH; }
            foreach (var ipo in filed)
            {
                var c = new RectI(a.X, y, a.W - 4, cardH - 3);
                fb.Fill(c, Pal.Navy);
                fb.VLine(c.X, c.Y, c.H, Pal.Gold);
                Txt.Draw(fb, ipo.Ticker, c.X + 4, c.Y + 2, Pal.Gold);
                Txt.Draw(fb, Txt.Fit(ipo.Name, c.W - 120), c.X + 36, c.Y + 2, Pal.White);
                Txt.Right(fb, "LISTS " + Cal.ShortDate(ipo.ListDay).ToUpperInvariant(), c.Right - 4, c.Y + 3, Pal.Cyan, Fonts.Small);
                string l2 = (ipo.Board == Board.Main ? "MAIN" : "VENTURE") + " / " + Stock.SectorName(ipo.Sector).ToUpperInvariant() + "  RANGE " + Fmt.PriceBare(ipo.Lo) + "-" + Fmt.PriceBare(ipo.Hi)
                    + "  RAISING ~" + Fmt.MoneyShort((ipo.Lo + ipo.Hi) / 2 * ipo.Shares * 0.25);
                Txt.Draw(fb, Txt.Fit(l2, c.W - 8, Fonts.Small), c.X + 4, c.Y + 12, Pal.Silver, Fonts.Small);
                Txt.Wrapped(fb, ipo.Blurb ?? "", c.X + 4, c.Y + 19, c.W - (Compact ? 8 : 130), Pal.Steel, Fonts.Small, Compact ? 2 : 2);
                string hype = ipo.Hype > 65 ? "DEMAND: HOT" : ipo.Hype > 40 ? "DEMAND: SOLID" : "DEMAND: WEAK";
                if (Compact) Txt.Draw(fb, hype, c.X + 4, c.Y + 33, ipo.Hype > 65 ? Pal.Lime : Pal.Silver, Fonts.Small);
                else Txt.Draw(fb, hype, c.Right - 120, c.Y + 21, ipo.Hype > 65 ? Pal.Lime : Pal.Silver, Fonts.Small);
                W.IpoEscrow.TryGetValue(ipo.Ticker, out double req);
                var br = Compact ? new RectI(c.Right - 64, c.Y + 29, 60, 11) : new RectI(c.Right - 62, c.Y + 19, 58, 12);
                if (ui.Button(br, req > 0 ? "REQ " + Fmt.MoneyShort(req) : "REQUEST", req > 0 ? Btn.Blue : Btn.Gold, true, null, Fonts.Small, "pulse:ipo:" + ipo.Ticker)) Host?.Open("trade", "ipos");
                y += cardH;
            }
            y += 4;
            Section(fb, a.X, y, "Past IPOs");
            y += 9;
            foreach (var ipo in done)
            {
                if (ipo.Status == "withdrawn")
                {
                    Txt.Draw(fb, ipo.Ticker, a.X + 2, y, Pal.Steel, Fonts.Small);
                    Txt.Draw(fb, Txt.Fit(ipo.Name, a.W - 120, Fonts.Small), a.X + 28, y, Pal.Steel, Fonts.Small);
                    Txt.Right(fb, "WITHDRAWN", a.Right - 6, y, Pal.Salmon, Fonts.Small);
                }
                else
                {
                    var st = W.Market.Get(ipo.Ticker);
                    double now = st != null && !st.Delisted ? st.Price : ipo.Price;
                    double perf = ipo.Price > 0 ? now / ipo.Price - 1 : 0;
                    Txt.Draw(fb, ipo.Ticker, a.X + 2, y, Pal.White, Fonts.Small);
                    Txt.Draw(fb, Cal.ShortDate(ipo.ListDay).ToUpperInvariant() + "  " + Fmt.PriceBare(ipo.Price) + " -> " + Fmt.PriceBare(now), a.X + 28, y, Pal.Silver, Fonts.Small);
                    Txt.Right(fb, Fmt.Pct(perf, true, 1), a.Right - 6, y, ChgCol(perf), Fonts.Small);
                    if (st != null && !st.Delisted && ui.Area(new RectI(a.X, y - 2, a.W - 4, 10), false, "pulse:past:" + ipo.Ticker)) Host?.Open("trade", ipo.Ticker);
                }
                y += 11;
            }
            if (done.Count == 0) Txt.Draw(fb, "NONE YET THIS YEAR", a.X + 2, y, Pal.Steel, Fonts.Small);
            ui.EndScroll(a, scroll);
        }

        // ------------------------------------------------------------------ deals

        void Deals(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var deals = new List<DealInfo>();
            for (int i = W.Events.Deals.Count - 1; i >= 0; i--) deals.Add(W.Events.Deals[i]);
            int rowH = Compact ? 30 : 24;
            List(ui, a, scroll, deals.Count, rowH, dt, (i, row) =>
            {
                var d = deals[i];
                fb.Fill(row, i % 2 == 0 ? Pal.Navy : Pal.Hex(0x222741));
                uint sc = d.Status == "pending" ? Pal.Cyan : d.Status == "closed" ? Pal.Lime : d.Status == "collapsed" ? Pal.Salmon : Pal.Gold;
                fb.VLine(row.X, row.Y, row.H, sc);
                string title = d.Status == "rumor" ? "Rumoured bid for " + d.TargetName : d.AcquirerName + " -> " + d.TargetName;
                Txt.Draw(fb, Txt.Fit(title, row.W - 70), row.X + 4, row.Y + 2, Pal.White);
                Txt.Right(fb, d.Status.ToUpperInvariant(), row.Right - 4, row.Y + 3, sc, Fonts.Small);
                string info;
                if (d.Status == "rumor") info = "RUMOUR SINCE " + Cal.ShortDate(d.Announced).ToUpperInvariant() + " - UNCONFIRMED";
                else
                {
                    info = Fmt.Price(d.Price) + " A SHARE (" + Fmt.Pct(d.Premium, true, 0) + " PREMIUM)";
                    if (d.Status == "pending") info += "  CLOSES " + Cal.ShortDate(d.CloseDay).ToUpperInvariant();
                    else info += "  " + Cal.ShortDate(d.CloseDay).ToUpperInvariant();
                }
                Txt.Draw(fb, Txt.Fit(info, row.W - 8, Fonts.Small), row.X + 4, row.Y + 12, Pal.Silver, Fonts.Small);
                if (Compact) Txt.Draw(fb, d.Target + (d.Status != "rumor" ? " / " + d.Acquirer : ""), row.X + 4, row.Y + 20, Pal.Steel, Fonts.Small);
                else Txt.Right(fb, d.Target + (d.Status != "rumor" ? " / " + d.Acquirer : ""), row.Right - 4, row.Y + 12, Pal.Steel, Fonts.Small);
            }, i =>
            {
                var s = W.Market.Get(deals[i].Target);
                if (s != null && !s.Delisted) Host?.Open("trade", s.Ticker);
                else Host?.Open("news", "ticker:" + deals[i].Target);
            }, "deal");
            if (deals.Count == 0) Empty(fb, a, "No mergers or takeovers yet. When a company agrees to buy another, the target's shares jump toward the offer price - and shareholders get paid out when the deal closes.");
        }

        // ------------------------------------------------------------------ earnings

        void Earnings(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var list = new List<Stock>();
            foreach (var s in W.Market.Stocks) if (!s.Delisted && s.NextEarningsDay >= W.Day) list.Add(s);
            list.Sort((p, q) => p.NextEarningsDay != q.NextEarningsDay ? p.NextEarningsDay.CompareTo(q.NextEarningsDay) : string.CompareOrdinal(p.Ticker, q.Ticker));
            var recent = new List<Stock>();
            foreach (var s in W.Market.Stocks) if (!s.Delisted && s.LastEarningsDay >= 0 && W.Day - s.LastEarningsDay <= 30) recent.Add(s);
            recent.Sort((p, q) => q.LastEarningsDay.CompareTo(p.LastEarningsDay));
            int total = 10 + Math.Max(1, list.Count) * 11 + 14 + Math.Max(1, recent.Count) * 11;
            int off = ui.BeginScroll(a, scroll, total, dt);
            int y = a.Y - off;
            Section(fb, a.X, y, "Upcoming reports");
            y += 9;
            if (list.Count == 0) { Txt.Draw(fb, "NOT EARNINGS SEASON. REPORTS COME IN MAR, JUN, SEP, DEC.", a.X + 2, y, Pal.Steel, Fonts.Small); y += 11; }
            foreach (var s in list)
            {
                bool held = W.Held(s.Ticker);
                Txt.Draw(fb, Cal.ShortDate(s.NextEarningsDay).ToUpperInvariant(), a.X + 2, y + 1, Pal.Steel, Fonts.Small);
                Txt.Draw(fb, s.Ticker, a.X + 34, y, held ? Pal.Gold : Pal.White);
                if (!Compact) Txt.Draw(fb, Txt.Fit(s.Name, 150), a.X + 70, y, Pal.Silver);
                string hint = W.Rig >= 3 ? (s.QuarterBias > 0.015 ? "WHISPER: BEAT" : s.QuarterBias < -0.015 ? "WHISPER: MISS" : "WHISPER: IN LINE") : held ? "YOU OWN THIS" : "";
                Txt.Right(fb, hint, a.Right - 6, y + 1, W.Rig >= 3 ? (s.QuarterBias > 0.015 ? Pal.Lime : s.QuarterBias < -0.015 ? Pal.Salmon : Pal.Steel) : Pal.Gold, Fonts.Small);
                if (ui.Area(new RectI(a.X, y - 1, a.W - 4, 10), false, "earn:" + s.Ticker)) Host?.Open("trade", s.Ticker);
                y += 11;
            }
            y += 4;
            Section(fb, a.X, y, "Recent results");
            y += 9;
            if (recent.Count == 0) Txt.Draw(fb, "NO RECENT REPORTS.", a.X + 2, y, Pal.Steel, Fonts.Small);
            foreach (var s in recent)
            {
                Txt.Draw(fb, Cal.ShortDate(s.LastEarningsDay).ToUpperInvariant(), a.X + 2, y + 1, Pal.Steel, Fonts.Small);
                Txt.Draw(fb, s.Ticker, a.X + 34, y, W.Held(s.Ticker) ? Pal.Gold : Pal.White);
                string res = s.LastSurprise > 0.01 ? "BEAT" : s.LastSurprise < -0.01 ? "MISSED" : "IN LINE";
                Txt.Right(fb, res + " " + Fmt.Pct(s.LastSurprise, true, 1), a.Right - 6, y + 1, ChgCol(s.LastSurprise), Fonts.Small);
                y += 11;
            }
            ui.EndScroll(a, scroll);
        }

        // ------------------------------------------------------------------ economy

        void Economy(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var ev = W.Events;
            var macro = new List<NewsItem>();
            for (int i = W.News.Count - 1; i >= 0 && macro.Count < 12; i--) if (W.News[i].Category == NewsCat.Macro) macro.Add(W.News[i]);
            int total = 96 + macro.Count * 20;
            int off = ui.BeginScroll(a, scroll, total, dt);
            int y = a.Y - off;
            int cw = Compact ? (a.W - 4) / 2 : (a.W - 12) / 4;
            void Card(int idx, string label, string value, string sub, uint c)
            {
                int cx = a.X + (idx % (Compact ? 2 : 4)) * (cw + 4);
                int cy = y + (Compact ? idx / 2 : 0) * 34;
                fb.Fill(cx, cy, cw, 31, Pal.Navy);
                Txt.Draw(fb, label, cx + 4, cy + 3, Pal.Silver, Fonts.Small);
                Txt.Draw(fb, value, cx + 4, cy + 11, c);
                Txt.Draw(fb, Txt.Fit(sub, cw - 8, Fonts.Small), cx + 4, cy + 22, Pal.Steel, Fonts.Small);
            }
            string dec = ev.LastRateDecision > 0 ? "LAST MOVE: HIKE" : ev.LastRateDecision < 0 ? "LAST MOVE: CUT" : "LAST MOVE: HOLD";
            Card(0, "BASE RATE", Fmt.Pct(ev.Rate, false, 2), dec, Pal.White);
            Card(1, "SAVINGS APY", Fmt.Pct(ev.SavingsApy, false, 2), "HARBOR BANK", Pal.Lime);
            double loan = ev.Rate + (W.HasFlag("sam_loan_offer") ? 0.035 : 0.055);
            Card(2, "BUSINESS LOANS", Fmt.Pct(loan, false, 1), "PER YEAR", Pal.Salmon);
            Card(3, "MARKET MOOD", W.Market.Regime.Name, "", RegimeColor(W.Market.RegimeId));
            y += Compact ? 70 : 36;
            int rd = EventDirector.NextRateDay(W.Day), jd = EventDirector.NextJobsDay(W.Day);
            if (rd >= 0) { Txt.Draw(fb, "NEXT RATE DECISION: " + Cal.DateStr(rd).ToUpperInvariant() + ", 2PM", a.X + 2, y, Pal.Gold, Fonts.Small); y += 8; }
            if (jd >= 0) { Txt.Draw(fb, "NEXT JOBS REPORT: " + Cal.DateStr(jd).ToUpperInvariant() + ", 8:30AM", a.X + 2, y, Pal.Gold, Fonts.Small); y += 8; }
            Txt.Wrapped(fb, "HIGHER RATES HELP BANKS AND SAVERS BUT HURT TECH AND SHOPS. CUTS DO THE OPPOSITE.", a.X + 2, y, a.W - 6, Pal.Steel, Fonts.Small, 2);
            y += 16;
            Section(fb, a.X, y, "Economic news");
            y += 9;
            for (int i = 0; i < macro.Count; i++)
            {
                var n = macro[i];
                Txt.Draw(fb, Cal.ShortDate(Cal.Day(n.Time)).ToUpperInvariant(), a.X + 2, y + 1, Pal.Steel, Fonts.Small);
                Txt.Draw(fb, Txt.Fit(n.Text, a.W - 40), a.X + 32, y, n.Tone > 0 ? Pal.Lime : n.Tone < 0 ? Pal.Salmon : Pal.White);
                var nn = n;
                if (ui.Area(new RectI(a.X, y - 2, a.W - 4, 18), false, "macro:" + i)) Host?.Open("news", nn.Time + "|" + nn.Text);
                y += 20;
            }
            if (macro.Count == 0) Txt.Draw(fb, "NO ECONOMIC NEWS YET.", a.X + 2, y, Pal.Steel, Fonts.Small);
            ui.EndScroll(a, scroll);
        }
    }
}
