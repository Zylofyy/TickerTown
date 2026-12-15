using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>The Ticker Town Ledger: the town's news site, with category filters and full articles.</summary>
    public sealed class NewsView : AppView
    {
        public override string Id => "news";
        public override string Name => "The Ledger";
        public override string ShortName => "Ledger";
        public override string Url => "ledger.tt/" + (article != null ? "story/" + (article.Time % 100000) : ticker != null ? "company/" + ticker.ToLowerInvariant() : Slugs[filter]);
        public override Sprite Icon => Icons.News;
        public override uint Color => Pal.Rust;

        static readonly string[] Filters = { "ALL", "MINE", "IPOs", "DEALS", "SCANDAL", "ECONOMY" };
        static readonly string[] Slugs = { "", "my-stocks", "ipos", "deals", "scandals", "economy" };

        static readonly uint PaperBg = Pal.Hex(0xf1e3c6), PaperLine = Pal.Hex(0xd9c49c), InkText = Pal.Hex(0x2a2033), Muted = Pal.Hex(0x7a6650);

        int filter;
        string ticker;          // company page filter
        NewsItem article;
        readonly ScrollState scroll = new ScrollState(), artScroll = new ScrollState();

        public override void OnOpen(string arg)
        {
            if (arg == null) return;
            if (arg.StartsWith("ticker:")) { ticker = arg.Substring(7); article = null; filter = 0; scroll.Reset(); return; }
            int bar = arg.IndexOf('|');
            if (bar > 0 && long.TryParse(arg.Substring(0, bar), out long t))
            {
                string text = arg.Substring(bar + 1);
                foreach (var n in W.News) if (n.Time == t && n.Text == text) { Read(n); break; }
            }
        }

        void Read(NewsItem n) { article = n; artScroll.Reset(); }

        public override bool Back()
        {
            if (article != null) { article = null; return true; }
            if (ticker != null) { ticker = null; scroll.Reset(); return true; }
            return false;
        }

        bool Matches(NewsItem n)
        {
            if (ticker != null) return n.Ticker == ticker || n.Ticker2 == ticker;
            switch (filter)
            {
                case 1: return (n.Ticker != null && W.Held(n.Ticker)) || (n.Ticker2 != null && W.Held(n.Ticker2));
                case 2: return n.Category == NewsCat.Ipo;
                case 3: return n.Category == NewsCat.Deal;
                case 4: return n.Category == NewsCat.Scandal;
                case 5: return n.Category == NewsCat.Macro || n.Category == NewsCat.Market;
            }
            return true;
        }

        List<NewsItem> Items()
        {
            var l = new List<NewsItem>();
            for (int i = W.News.Count - 1; i >= 0; i--) if (Matches(W.News[i])) l.Add(W.News[i]);
            return l;
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, PaperBg);
            if (article != null) { Article(ui, r, dt); return; }

            // masthead
            int y = r.Y + 3;
            if (Compact)
            {
                Txt.Center(fb, "THE TICKER TOWN LEDGER", r.CenterX, y, InkText);
                y += 10;
            }
            else
            {
                Txt.Center(fb, "The Ticker Town Ledger", r.CenterX - 70, y, InkText, null, 2);
                y += 16;
            }
            string sub = Cal.DateStr(W.Day).ToUpperInvariant() + "  -  MAIN " + Fmt.F(W.Market.MainIndex, "0.0") + "  VENTURE " + Fmt.F(W.Market.VentureIndex, "0.0");
            Txt.Center(fb, Txt.Fit(sub, r.W - 8, Fonts.Small), Compact ? r.CenterX : r.CenterX - 70, y, Muted, Fonts.Small);
            y += 7;
            fb.HLine(r.X + 2, y, r.W - 4, InkText);
            fb.HLine(r.X + 2, y + 2, r.W - 4, InkText);
            y += 5;

            int listW = Compact ? r.W : r.W - 150;
            if (ticker != null)
            {
                var s = W.Market.Get(ticker);
                Txt.Draw(fb, "COVERAGE: " + (s != null ? s.Name.ToUpperInvariant() + " (" + ticker + ")" : ticker), r.X + 4, y + 2, InkText, Fonts.Small);
                if (ui.Button(new RectI(r.X + listW - 40, y, 36, 11), "ALL", Btn.Normal, true, null, Fonts.Small, "news:all")) { ticker = null; scroll.Reset(); }
                y += 13;
            }
            else
            {
                var labels = Compact ? new[] { "ALL", "MINE", "IPO", "DEAL", "SCNDL", "ECON" } : Filters;
                int nf = Chips(ui, new RectI(r.X + 2, y, listW - 4, 11), labels, filter);
                if (nf != filter) { filter = nf; scroll.Reset(); }
                y += 13;
            }

            var items = Items();
            var view = new RectI(r.X, y, listW, r.Bottom - y);
            int rowH = Compact ? 32 : 24;
            List(ui, view, scroll, items.Count, rowH, dt, (i, row) =>
            {
                var n = items[i];
                fb.HLine(row.X + 3, row.Bottom, row.W - 6, PaperLine);
                uint cc = CatColor(n.Category);
                string tag = CatName(n.Category);
                int tw = Txt.Width(tag, Fonts.Small) + 4;
                fb.Fill(row.X + 4, row.Y + 2, tw, 7, cc);
                Txt.Draw(fb, tag, row.X + 6, row.Y + 3, Pal.White, Fonts.Small);
                string meta = Ago(W, n.Time).ToUpperInvariant() + (n.Ticker != null ? "  " + n.Ticker + (n.Ticker2 != null ? "/" + n.Ticker2 : "") : "");
                Txt.Draw(fb, meta, row.X + 8 + tw, row.Y + 3, Muted, Fonts.Small);
                if ((n.Ticker != null && W.Held(n.Ticker)) || (n.Ticker2 != null && W.Held(n.Ticker2))) Txt.Right(fb, "YOU OWN", row.Right - 4, row.Y + 3, Pal.Copper, Fonts.Small);
                uint tc = n.Tone > 0 ? Pal.Hex(0x1e6b3a) : n.Tone < 0 ? Pal.Hex(0x9a2a2a) : InkText;
                Txt.Wrapped(fb, n.Text, row.X + 4, row.Y + 11, row.W - 8, tc, Fonts.Main, Compact ? 2 : 1);
            }, i => Read(items[i]), "news");
            if (items.Count == 0) Txt.Wrapped(fb, "Nothing here yet. Stories break throughout the day - check back soon.", view.X + 6, view.Y + 6, view.W - 12, Muted);

            if (!Compact) Sidebar(ui, new RectI(r.Right - 146, view.Y - 12, 144, r.Bottom - view.Y + 9));
        }

        void Sidebar(Ui ui, RectI p)
        {
            var fb = ui.Fb;
            fb.VLine(p.X - 3, p.Y, p.H, PaperLine);
            int y = p.Y;
            Txt.Draw(fb, "TODAY'S MOVERS", p.X + 2, y, InkText, Fonts.Small);
            y += 8;
            var movers = new List<Stock>();
            foreach (var s in W.Market.Stocks) if (!s.Delisted) movers.Add(s);
            movers.Sort((a, b) => Math.Abs(b.Change).CompareTo(Math.Abs(a.Change)));
            for (int i = 0; i < Math.Min(6, movers.Count); i++)
            {
                var s = movers[i];
                Txt.Draw(fb, s.Ticker, p.X + 2, y, InkText);
                Txt.Right(fb, Fmt.PriceBare(s.Price), p.X + 92, y, Muted);
                Txt.Right(fb, Fmt.Pct(s.Change, true, 1), p.Right - 2, y + 1, s.Change >= 0 ? Pal.Hex(0x1e6b3a) : Pal.Hex(0x9a2a2a), Fonts.Small);
                if (ui.Area(new RectI(p.X, y - 1, p.W, 10), false, "mover:" + s.Ticker)) { ticker = s.Ticker; scroll.Reset(); }
                y += 10;
            }
            y += 4;
            fb.HLine(p.X, y, p.W, PaperLine);
            y += 4;
            Txt.Draw(fb, "COMING TO MARKET", p.X + 2, y, InkText, Fonts.Small);
            y += 8;
            int shown = 0;
            foreach (var ipo in W.Events.Ipos)
            {
                if (ipo.Status != "filed" || shown >= 3) continue;
                Txt.Draw(fb, ipo.Ticker, p.X + 2, y, Pal.Copper);
                Txt.Right(fb, Cal.ShortDate(ipo.ListDay).ToUpperInvariant(), p.Right - 2, y + 1, Muted, Fonts.Small);
                y += 10;
                shown++;
            }
            if (shown == 0) { Txt.Draw(fb, "NO IPOS SCHEDULED", p.X + 2, y, Muted, Fonts.Small); y += 8; }
            y += 4;
            fb.HLine(p.X, y, p.W, PaperLine);
            y += 4;
            Txt.Draw(fb, "ECONOMY", p.X + 2, y, InkText, Fonts.Small);
            y += 8;
            Txt.Draw(fb, "BASE RATE " + Fmt.Pct(W.Events.Rate, false, 2), p.X + 2, y, Muted, Fonts.Small);
            y += 7;
            Txt.Draw(fb, "MOOD: " + W.Market.Regime.Name.ToUpperInvariant(), p.X + 2, y, Muted, Fonts.Small);
        }

        void Article(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            var n = article;
            int pad = Compact ? 5 : 30;
            int w = r.W - pad * 2;
            var body = n.Body ?? DefaultBody(n);
            var head = Fonts.Main.Wrap(n.Text, Compact ? w : w / 2 - 4);
            var lines = Fonts.Main.Wrap(body, w);
            int headH = Compact ? head.Count * 10 : head.Count * 18;
            int contentH = 14 + headH + 14 + lines.Count * 10 + 30;
            var view = new RectI(r.X, r.Y, r.W, r.H - 20);
            int off = ui.BeginScroll(view, artScroll, contentH, dt);
            int y = r.Y + 4 - off;
            uint cc = CatColor(n.Category);
            string tag = CatName(n.Category);
            fb.Fill(r.X + pad, y, Txt.Width(tag, Fonts.Small) + 4, 7, cc);
            Txt.Draw(fb, tag, r.X + pad + 2, y + 1, Pal.White, Fonts.Small);
            Txt.Draw(fb, (Cal.DateStr(Cal.Day(n.Time)) + ", " + Cal.TimeStr(Cal.MinuteOfDay(n.Time))).ToUpperInvariant(), r.X + pad + Txt.Width(tag, Fonts.Small) + 8, y + 1, Muted, Fonts.Small);
            y += 12;
            foreach (var l in head)
            {
                Txt.Draw(fb, l, r.X + pad, y, InkText, null, Compact ? 1 : 2);
                y += Compact ? 10 : 18;
            }
            y += 2;
            fb.HLine(r.X + pad, y, w, PaperLine);
            y += 6;
            foreach (var l in lines) { Txt.Draw(fb, l, r.X + pad, y, InkText); y += 10; }
            y += 6;
            Txt.Draw(fb, "- THE LEDGER BUSINESS DESK", r.X + pad, y, Muted, Fonts.Small);
            ui.EndScroll(view, artScroll);

            // action bar
            int by = r.Bottom - 17;
            fb.Fill(r.X, by - 2, r.W, 19, PaperLine);
            int bx = r.X + 3;
            if (ui.Button(new RectI(bx, by, 44, 14), "BACK", Btn.Normal, true, null, Fonts.Small, "article:back")) { article = null; return; }
            bx += 48;
            foreach (var t in new[] { n.Ticker, n.Ticker2 })
            {
                if (t == null) continue;
                var s = W.Market.Get(t);
                if (s == null || s.Delisted) continue;
                string lbl = (Compact ? "" : "TRADE ") + t + " " + Fmt.Pct(s.Change, true, 1);
                int bw = Txt.Width(lbl, Fonts.Small) + 12;
                if (ui.Button(new RectI(bx, by, bw, 14), lbl, Btn.Primary, true, null, Fonts.Small, "article:trade:" + t)) Host?.Open("trade", t);
                bx += bw + 4;
            }
            if (n.Category == NewsCat.Ipo && W.Events.FindIpo(n.Ticker)?.Status == "filed")
            {
                int bw = Compact ? 50 : 90;
                if (ui.Button(new RectI(bx, by, bw, 14), Compact ? "REQUEST" : "REQUEST SHARES", Btn.Gold, true, null, Fonts.Small, "article:ipo")) Host?.Open("trade", "ipos");
            }
        }

        string DefaultBody(NewsItem n)
        {
            var s = n.Ticker != null ? W.Market.Get(n.Ticker) : null;
            if (s == null)
            {
                if (n.Category == NewsCat.Story) return "Locals were talking about little else today. The Ledger will follow up as the story develops.";
                return "Traders across Ticker Town digested the news through the session. The MAIN index stands at " + Fmt.F(W.Market.MainIndex, "0.0")
                    + " and the VENTURE index at " + Fmt.F(W.Market.VentureIndex, "0.0") + ". The market mood is best described as " + W.Market.Regime.Name.ToLowerInvariant() + ".";
            }
            string mood = n.Tone > 0 ? "Investors cheered the news." : n.Tone < 0 ? "Investors did not like what they heard." : "Investors took the news in stride.";
            return mood + " " + s.Name + " (" + s.Ticker + ") last traded at " + Fmt.Price(s.Price) + ", " + (s.Change >= 0 ? "up " : "down ") + Fmt.Pct(Math.Abs(s.Change), false, 1)
                + " on the day, giving the company a market value of " + Fmt.MoneyShort(s.MarketCap) + ". " + (s.Ceo != null ? "CEO " + s.Ceo + " did not respond to a request for comment." : "");
        }
    }
}
