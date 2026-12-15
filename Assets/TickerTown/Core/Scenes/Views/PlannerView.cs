using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Planner: upcoming events (earnings, IPOs, deals, the economy, the story) and chapter goals.</summary>
    public sealed class PlannerView : AppView
    {
        public override string Id => "planner";
        public override string Name => "Planner";
        public override string Url => "planner.tt/" + (Compact && tab == 1 ? "goals" : "calendar");
        public override Sprite Icon => Icons.Calendar;
        public override uint Color => Pal.Rust;

        int tab;
        readonly ScrollState calScroll = new ScrollState(), goalScroll = new ScrollState();

        public override void OnOpen(string arg)
        {
            if (arg == "goals") tab = 1;
            else if (arg == "calendar") tab = 0;
        }

        sealed class Entry
        {
            public int Day;
            public string Text;
            public uint Color;
            public string Link, Arg;
        }

        List<Entry> Events()
        {
            var ev = new List<Entry>();
            int today = W.Day;
            void Add(int day, string text, uint c, string link = null, string arg = null)
            {
                if (day >= today) ev.Add(new Entry { Day = day, Text = text, Color = c, Link = link, Arg = arg });
            }
            foreach (var s in W.Market.Stocks)
                if (!s.Delisted && s.NextEarningsDay >= today && (W.Held(s.Ticker) || s.NextEarningsDay - today <= 14))
                    Add(s.NextEarningsDay, s.Ticker + " earnings" + (W.Held(s.Ticker) ? " (you own it)" : ""), W.Held(s.Ticker) ? Pal.Gold : Pal.White, "trade", s.Ticker);
            foreach (var ipo in W.Events.Ipos)
                if (ipo.Status == "filed") Add(ipo.ListDay, ipo.Ticker + " IPO" + (W.IpoEscrow.ContainsKey(ipo.Ticker) ? " (requested)" : ""), Pal.Gold, "trade", "ipos");
            foreach (var d in W.Events.Deals)
                if (d.Status == "pending") Add(d.CloseDay, d.AcquirerName + " deal for " + d.Target + " closes", Pal.Cyan, "trade", d.Target);
            int rd = EventDirector.NextRateDay(today);
            if (rd >= 0) Add(rd, "Interest rate decision, 2pm", Pal.Pink, "markets", "economy");
            int jd = EventDirector.NextJobsDay(today);
            if (jd >= 0) Add(jd, "Jobs report, 8:30am", Pal.Pink, "markets", "economy");
            void Beat(int m, int d, string t) => Add(Story.D(m, d), t, Pal.Lime);
            Beat(1, 27, "Chamber mixer, Grand Hall 6pm");
            if (W.Met("helena") || W.Held("HLXG")) Beat(5, 22, "HelixGen trial results");
            if (W.HasFlag("maya_asked")) Beat(7, 20, "Pixelpop takeover vote");
            if (W.HasFlag("jules_lead") && W.IsDone("jules_story")) Beat(8, 14, "Jules's story runs");
            Beat(12, 20, "Winter Gala, Grand Hall 6pm");
            Beat(12, 31, "Year end");
            foreach (int m in new[] { 3, 6, 9, 12 }) Add(Story.D(m, 15), "Dividend day", Pal.Silver);
            if (W.Company != null && !W.Company.Bankrupt && W.Company.Listed && W.Day < W.Company.LockupEndDay)
                Add(W.Company.LockupEndDay, "Your founder lock-up ends", Pal.Gold);
            for (int d = today; d < today + 90; d++) if (Cal.IsHoliday(d) && !Cal.IsWeekend(d)) Add(d, Cal.HolidayName(d) + " (market closed)", Pal.Salmon);
            ev.Sort((a, b) => a.Day.CompareTo(b.Day));
            return ev;
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Ink);
            if (Compact)
            {
                int nt = Chips(ui, new RectI(r.X + 1, r.Y + 1, r.W - 2, 12), new[] { "CALENDAR", "GOALS" }, tab);
                if (nt != tab) tab = nt;
                var a = new RectI(r.X, r.Y + 15, r.W, r.H - 15);
                if (tab == 0) Calendar(ui, a, dt); else Goals(ui, a, dt);
                return;
            }
            var left = new RectI(r.X + 2, r.Y + 2, 250, r.H - 4);
            Section(fb, left.X + 2, left.Y + 1, "Coming up");
            Calendar(ui, new RectI(left.X, left.Y + 10, left.W, left.H - 10), dt);
            fb.VLine(left.Right + 3, r.Y + 2, r.H - 4, Pal.Slate);
            var right = new RectI(left.Right + 8, r.Y + 2, r.Right - left.Right - 10, r.H - 4);
            Section(fb, right.X, right.Y + 1, "Goals");
            Goals(ui, new RectI(right.X, right.Y + 10, right.W, right.H - 10), dt);
        }

        void Calendar(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            var ev = Events();
            List(ui, r, calScroll, ev.Count, 18, dt, (i, row) =>
            {
                var e = ev[i];
                fb.Fill(row.X + 2, row.Y + 1, 30, 15, e.Day == W.Day ? Pal.Red : Pal.DarkRed);
                Cal.MonthDay(e.Day, out int mo, out int dom);
                Txt.Center(fb, Cal.MonthName(mo).ToUpperInvariant(), row.X + 17, row.Y + 2, Pal.White, Fonts.Small);
                Txt.Center(fb, dom.ToString(), row.X + 17, row.Y + 8, Pal.White, Fonts.Small);
                Txt.Draw(fb, Txt.Fit(e.Text, row.W - 42), row.X + 36, row.Y + 2, e.Color);
                string when = e.Day == W.Day ? "TODAY" : e.Day == W.Day + 1 ? "TOMORROW" : Cal.WeekdayName(e.Day).ToUpperInvariant() + ", IN " + (e.Day - W.Day) + " DAYS";
                Txt.Draw(fb, when, row.X + 36, row.Y + 11, Pal.Steel, Fonts.Small);
            }, i => { if (ev[i].Link != null) Host?.Open(ev[i].Link, ev[i].Arg); }, "event");
            if (ev.Count == 0) Empty(fb, r, "Nothing scheduled.");
        }

        void Goals(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            int total = 0;
            foreach (var ch in Story.Chapters)
            {
                if (ch.Goals.Count == 0 || ch.Number > W.Chapter || ch.Number < W.Chapter - 1) continue;
                total += 9;
                foreach (var gl in ch.Goals) total += Fonts.Main.Wrap(gl.Text + " (" + Fmt.MoneyShort(gl.Reward) + ")", r.W - 18).Count * 10 + 2;
                total += 4;
            }
            total += 40;
            int off = ui.BeginScroll(r, goalScroll, total, dt);
            int y = r.Y + 2 - off;
            foreach (var ch in Story.Chapters)
            {
                if (ch.Goals.Count == 0 || ch.Number > W.Chapter || ch.Number < W.Chapter - 1) continue;
                Txt.Draw(fb, Txt.Fit(("CH." + ch.Number + " " + ch.Title).ToUpperInvariant(), r.W - 6, Fonts.Small), r.X + 2, y, Pal.Gold, Fonts.Small);
                y += 9;
                foreach (var gl in ch.Goals)
                {
                    bool done = W.GoalsDone.Contains(gl.Id);
                    fb.Draw(done ? Icons.Check : Icons.Dot, r.X + 2, y + 2);
                    y += Txt.Wrapped(fb, gl.Text + " (" + Fmt.MoneyShort(gl.Reward) + ")", r.X + 12, y, r.W - 18, done ? Pal.Steel : Pal.White) + 2;
                }
                y += 4;
            }
            if (W.Chapter >= 5) Txt.Wrapped(fb, "The story year is over. Keep trading, grow your company, and see how high you can go!", r.X + 2, y, r.W - 6, Pal.Silver);
            ui.EndScroll(r, goalScroll);
        }
    }
}
