using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Something that hosts app views: the home computer's browser or the phone.</summary>
    public interface IViewHost
    {
        /// <summary>Switches to another site/app, optionally passing an argument (a ticker, a contact...).</summary>
        void Open(string viewId, string arg = null);
    }

    /// <summary>
    /// A feature (trading, news, messages...) that can be shown as a website in the home computer's
    /// browser or as an app on the phone. Each view draws a desktop layout and a compact phone layout.
    /// </summary>
    public abstract class AppView
    {
        public Game G;
        public IViewHost Host;
        public Device Device;
        public World W => G.World;
        public bool Compact => Device == Device.Phone;

        public abstract string Id { get; }
        public abstract string Name { get; }
        /// <summary>Short label for browser tabs and phone home-screen icons.</summary>
        public virtual string ShortName => Name;
        public abstract string Url { get; }
        public virtual Sprite Icon => Icons.Chart;
        public virtual uint Color => Pal.Green;
        public virtual int Badge => 0;

        /// <summary>In-app back navigation. Return true if handled (e.g. leaving an article).</summary>
        public virtual bool Back() => false;
        public virtual void OnOpen(string arg) { }
        public abstract void Frame(Ui ui, RectI r, float dt);

        public static AppView Create(string id)
        {
            switch (id)
            {
                case "trade": return new TradeView();
                case "news": return new NewsView();
                case "messages": return new MessagesView();
                case "markets": return new MarketsView();
                case "biz": return new BizView();
                case "shop": return new ShopView();
                case "people": return new PeopleView();
                case "planner": return new PlannerView();
                case "bank": return new BankView();
                case "settings": return new SettingsView();
            }
            return null;
        }

        // ------------------------------------------------------------- shared drawing helpers

        protected static uint ChgCol(double c) => c > 0.0001 ? Pal.Lime : c < -0.0001 ? Pal.Red : Pal.Gray;
        protected static string Arrow(double c) => c > 0 ? "▲" : c < 0 ? "▼" : " ";

        protected static void Section(Framebuffer fb, int x, int y, string title, uint c = 0)
        {
            Txt.Draw(fb, title.ToUpperInvariant(), x, y, c == 0 ? Pal.Gold : c, Fonts.Small);
        }

        /// <summary>Chip row (small tabs). Returns the selected index.</summary>
        protected static int Chips(Ui ui, RectI r, string[] labels, int sel)
        {
            return ui.Tabs(r, labels, sel, Fonts.Small);
        }

        /// <summary>A small sparkline / line chart of values in a rectangle.</summary>
        protected static void Line(Framebuffer fb, RectI r, IList<float> v, int start, uint col, bool fill = true)
        {
            int n = v.Count - start;
            if (n < 2) return;
            float mn = float.MaxValue, mx = float.MinValue;
            for (int i = start; i < v.Count; i++) { mn = Math.Min(mn, v[i]); mx = Math.Max(mx, v[i]); }
            if (mx - mn < 1e-6f) { mx += 0.5f; mn -= 0.5f; }
            int lx = -1, ly = -1;
            for (int i = 0; i < n; i++)
            {
                int x = r.X + i * (r.W - 1) / Math.Max(1, n - 1);
                int y = r.Bottom - 1 - (int)((v[start + i] - mn) / (mx - mn) * (r.H - 1));
                if (fill) for (int yy = y + 1; yy < r.Bottom; yy += 2) fb.Blend(x, yy, col, 22);
                if (lx >= 0) fb.Line(lx, ly, x, y, col);
                lx = x; ly = y;
            }
        }

        protected static string Ago(World w, long t)
        {
            long d = w.Time - t;
            if (d < 60) return Math.Max(1, d) + "m ago";
            if (d < Cal.DayMin) return (d / 60) + "h ago";
            return Cal.ShortDate(Cal.Day(t));
        }

        protected static uint CatColor(string cat)
        {
            switch (cat)
            {
                case NewsCat.Ipo: return Pal.Gold;
                case NewsCat.Deal: return Pal.Cyan;
                case NewsCat.Scandal: return Pal.Red;
                case NewsCat.Macro: return Pal.Pink;
                case NewsCat.Market: return Pal.Blue;
                default: return Pal.Steel;
            }
        }

        protected static string CatName(string cat)
        {
            switch (cat)
            {
                case NewsCat.Ipo: return "IPO";
                case NewsCat.Deal: return "DEALS";
                case NewsCat.Scandal: return "SCANDAL";
                case NewsCat.Macro: return "ECONOMY";
                case NewsCat.Market: return "MARKETS";
                case NewsCat.Story: return "TOWN";
                default: return "COMPANIES";
            }
        }

        protected static string ContactName(string id)
        {
            if (id == "bank") return "Harbor Bank";
            if (id == "broker") return "TickerTrade";
            return Characters.Get(id)?.Short ?? id;
        }

        protected static void ContactIcon(Framebuffer fb, string id, int x, int y)
        {
            var c = Characters.Get(id);
            if (c != null) { fb.Fill(x, y, 13, 13, c.Look.Bg); fb.Draw(Bodies.Head(c.Look), x + 1, y + 1); return; }
            fb.Fill(x, y, 13, 13, id == "bank" ? Pal.DeepBlue : Pal.Forest);
            fb.Draw(id == "bank" ? Icons.Coin : Icons.Chart, x + 2, y + 3);
        }

        /// <summary>A vertical list with drag scrolling. drawRow returns nothing; tapping a row calls onTap.</summary>
        protected static void List(Ui ui, RectI view, ScrollState sc, int count, int rowH, float dt, Action<int, RectI> drawRow, Action<int> onTap = null, string idPrefix = "row")
        {
            int off = ui.BeginScroll(view, sc, count * rowH, dt);
            for (int i = 0; i < count; i++)
            {
                var row = new RectI(view.X, view.Y + i * rowH - off, view.W - 3, rowH - 1);
                if (row.Bottom < view.Y || row.Y > view.Bottom) continue;
                drawRow(i, row);
                if (onTap != null && ui.Area(row, false, idPrefix + ":" + i)) onTap(i);
            }
            ui.EndScroll(view, sc);
        }

        protected static void Empty(Framebuffer fb, RectI r, string text)
        {
            Txt.Wrapped(fb, text, r.X + 6, r.Y + 6, r.W - 12, Pal.Gray, Fonts.Main, 6);
        }
    }
}
