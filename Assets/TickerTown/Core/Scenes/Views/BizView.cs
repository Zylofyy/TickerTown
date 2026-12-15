using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>BizPortal: run your company - overview, team, hiring, product, money and IPO readiness.</summary>
    public sealed class BizView : AppView
    {
        public override string Id => "biz";
        public override string Name => "BizPortal";
        public override string ShortName => "Biz";
        public override string Url => "bizportal.tt/" + (C == null ? "start" : Slugs[tab]);
        public override Sprite Icon => Icons.Briefcase;
        public override uint Color => Pal.Copper;
        public override int Badge
        {
            get
            {
                if (C == null || C.Bankrupt) return 0;
                int n = 0;
                foreach (var e in C.Staff) if (e.WantsRaise) n++;
                return n;
            }
        }

        static readonly string[] Tabs = { "OVERVIEW", "TEAM", "HIRE", "PRODUCT", "MONEY", "IPO" };
        static readonly string[] TabsShort = { "INFO", "TEAM", "HIRE", "PROD", "CASH", "IPO" };
        static readonly string[] Slugs = { "overview", "team", "hire", "product", "money", "ipo" };

        int tab;
        readonly ScrollState scroll = new ScrollState();

        PlayerCompany C => W.Company;

        public override void OnOpen(string arg)
        {
            int i = Array.IndexOf(Slugs, arg);
            if (i >= 0) { tab = i; scroll.Reset(); }
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Ink);
            if (C == null) { NoCompany(ui, r); return; }
            int hh = Compact ? 20 : 22;
            fb.Fill(r.X, r.Y, r.W, hh, Pal.Navy);
            Txt.Draw(fb, Txt.Fit(C.Name, Compact ? r.W - 70 : 220), r.X + 4, r.Y + 2, Pal.Gold);
            string sub = Compact ? (C.Listed ? C.Ticker + "  " : "") + C.Profile.Label.ToUpperInvariant()
                : (C.Listed ? C.Ticker + "  " : "") + C.Profile.Label.ToUpperInvariant() + "  -  " + PlayerCompany.OfficeNames[C.OfficeLevel].ToUpperInvariant() + "  -  FOUNDED " + Cal.ShortDate(C.FoundedDay).ToUpperInvariant();
            Txt.Draw(fb, Txt.Fit(sub, r.W - 80, Fonts.Small), r.X + 4, r.Y + (Compact ? 12 : 13), Pal.Silver, Fonts.Small);
            Txt.Right(fb, Compact ? Fmt.MoneyShort(C.Cash) : "CASH " + Fmt.Money(C.Cash), r.Right - 4, r.Y + 2, C.Cash >= 0 ? Pal.Lime : Pal.Red);
            double value = C.Listed && W.Market.Get(C.Ticker) != null ? W.Market.Get(C.Ticker).MarketCap : C.Valuation;
            Txt.Right(fb, (Compact ? "VAL " : "VALUE ") + Fmt.MoneyShort(value), r.Right - 4, r.Y + (Compact ? 12 : 13), Pal.Silver, Fonts.Small);
            if (C.Bankrupt)
            {
                Txt.Center(fb, "This company is bankrupt.", r.CenterX, r.Y + 60, Pal.Red);
                Txt.Wrapped(fb, "You can register a new one at Harbor Bank.", r.X + 10, r.Y + 80, r.W - 20, Pal.Silver);
                return;
            }
            int nt = Chips(ui, new RectI(r.X, r.Y + hh + 1, r.W, 12), Compact ? TabsShort : Tabs, tab);
            if (nt != tab) { tab = nt; scroll.Reset(); }
            var a = new RectI(r.X + 3, r.Y + hh + 16, r.W - 6, r.H - hh - 17);
            switch (tab)
            {
                case 0: Overview(ui, a, dt); break;
                case 1: Team(ui, a, dt); break;
                case 2: Hire(ui, a, dt); break;
                case 3: Product(ui, a, dt); break;
                case 4: Money(ui, a, dt); break;
                case 5: Ipo(ui, a, dt); break;
            }
        }

        void NoCompany(Ui ui, RectI r)
        {
            var fb = ui.Fb;
            int pad = Compact ? 6 : 40;
            int y = r.Y + (Compact ? 8 : 20);
            Txt.Draw(fb, "BizPortal", r.X + pad, y, Pal.Gold, null, Compact ? 1 : 2);
            y += Compact ? 14 : 22;
            y += Txt.Wrapped(fb, "Run your own business from anywhere. Once you register a company at Harbor Bank, this is where you hire staff, ship products, manage money and prepare for an IPO.", r.X + pad, y, r.W - pad * 2, Pal.White) + 8;
            bool unlocked = W.HasFlag("company_unlocked") || W.Chapter >= 2 || W.NetWorth() >= 40000;
            Txt.Wrapped(fb, unlocked ? "YOU'RE READY: VISIT HARBOR BANK ON THE MAP AND REGISTER A COMPANY (FEE " + Fmt.MoneyShort(PlayerCompany.FoundingFee) + " PLUS STARTING CAPITAL)."
                : "UNLOCKS IN CHAPTER 2, OR ONCE YOUR NET WORTH PASSES $40K.", r.X + pad, y, r.W - pad * 2, unlocked ? Pal.Lime : Pal.Gold, Fonts.Small);
        }

        static void Stat(Framebuffer fb, int x, int y, string label, string value, uint c, int w)
        {
            Txt.Draw(fb, label.ToUpperInvariant(), x, y, Pal.Steel, Fonts.Small);
            Txt.Draw(fb, Txt.Fit(value, w), x, y + 7, c);
        }

        // ------------------------------------------------------------------ overview

        void Overview(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            double stake = C.Listed ? W.Ownership(C.Ticker) : C.FounderStake;
            double stakeVal = C.Listed ? W.Qty(C.Ticker) * (W.Market.Get(C.Ticker)?.Price ?? 0) : W.CompanyStakeValue();
            var stats = new[]
            {
                new KeyValuePair<string, string>("Weekly revenue", Fmt.Money(C.LastRevenue)),
                new KeyValuePair<string, string>("Weekly costs", Fmt.Money(C.LastExpenses)),
                new KeyValuePair<string, string>("Customers", Fmt.Int((long)C.Customers)),
                new KeyValuePair<string, string>("Staff", C.Staff.Count + " / " + C.Capacity),
                new KeyValuePair<string, string>("Your stake", Fmt.Pct(stake, false, 1)),
                new KeyValuePair<string, string>("Stake value", Fmt.MoneyShort(stakeVal)),
                new KeyValuePair<string, string>("Brand", Fmt.F(C.Brand, "0") + " / 100"),
                new KeyValuePair<string, string>("Product", C.Version == 0 ? "In development" : C.ProductName + " (Q " + Fmt.F(C.Quality, "0") + ")"),
            };
            uint[] cols = { Pal.Lime, Pal.Salmon, Pal.White, Pal.White, Pal.Gold, Pal.Gold, Pal.White, Pal.White };
            int ncol = Compact ? 2 : 4;
            int cw = a.W / ncol;
            int rows = (stats.Length + ncol - 1) / ncol;
            int contentH = rows * 20 + 4 + (Compact ? 60 : a.H - rows * 20 - 26) + 24;
            int off = Compact ? ui.BeginScroll(a, scroll, contentH, dt) : 0;
            int y = a.Y + 1 - off;
            for (int i = 0; i < stats.Length; i++)
                Stat(fb, a.X + 2 + (i % ncol) * cw, y + (i / ncol) * 20, stats[i].Key, stats[i].Value, cols[i], cw - 6);
            y += rows * 20 + 2;
            int chartH = Compact ? 60 : a.Bottom - y - 22;
            var cr = new RectI(a.X, y, a.W - (Compact ? 3 : 0), chartH);
            fb.Fill(cr, Pal.Hex(0x12101c));
            fb.Box(cr, Pal.Navy);
            Txt.Draw(fb, Compact ? "REVENUE VS COSTS" : "WEEKLY REVENUE (GREEN) VS COSTS (RED)", cr.X + 4, cr.Y + 3, Pal.Steel, Fonts.Small);
            var h = C.History;
            if (h.Count >= 2)
            {
                double mx = 1;
                foreach (var rec in h) mx = Math.Max(mx, Math.Max(rec.Revenue, rec.Expenses));
                int n = Math.Min(h.Count, 52);
                int px = 0, pr = 0, pe = 0;
                for (int i = 0; i < n; i++)
                {
                    var rec = h[h.Count - n + i];
                    int xx = cr.X + 4 + i * (cr.W - 8) / Math.Max(1, n - 1);
                    int yr = cr.Bottom - 4 - (int)(rec.Revenue / mx * (cr.H - 16));
                    int ye = cr.Bottom - 4 - (int)(rec.Expenses / mx * (cr.H - 16));
                    if (i > 0) { fb.Line(px, pe, xx, ye, Pal.Red); fb.Line(px, pr, xx, yr, Pal.Lime); }
                    px = xx; pr = yr; pe = ye;
                }
                Txt.Right(fb, Fmt.MoneyShort(mx) + "/WK", cr.Right - 4, cr.Y + 3, Pal.Steel, Fonts.Small);
            }
            else Txt.Center(fb, "Results arrive every Monday.", cr.CenterX, cr.CenterY - 2, Pal.Gray);
            y += chartH + 4;
            if (C.OfficeLevel < 2)
            {
                int nl = C.OfficeLevel + 1;
                string lbl = Compact ? "MOVE TO " + PlayerCompany.OfficeNames[nl].ToUpperInvariant() + " " + Fmt.MoneyShort(PlayerCompany.OfficeSetup[nl])
                    : "Move to " + PlayerCompany.OfficeNames[nl] + " (" + Fmt.MoneyShort(PlayerCompany.OfficeSetup[nl]) + " + " + Fmt.MoneyShort(PlayerCompany.OfficeRent[nl]) + "/wk, " + PlayerCompany.OfficeCapacity[nl] + " staff)";
                if (ui.Button(new RectI(a.X, y, Compact ? a.W - 4 : 330, 15), lbl, Btn.Blue, C.Cash >= PlayerCompany.OfficeSetup[nl], null, Compact ? Fonts.Small : null, "biz:office"))
                {
                    C.Cash -= PlayerCompany.OfficeSetup[nl];
                    C.OfficeLevel = nl;
                    W.SetFlag("office_rented");
                    Backgrounds.ClearCache();
                    W.Notify(C.Name + " moved into a " + PlayerCompany.OfficeNames[nl] + "! (See the map)", Pal.Gold, Sfx.Fanfare);
                }
                if (Compact) Txt.Draw(fb, "RENT " + Fmt.MoneyShort(PlayerCompany.OfficeRent[nl]) + "/WK, ROOM FOR " + PlayerCompany.OfficeCapacity[nl], a.X, y + 18, Pal.Steel, Fonts.Small);
            }
            else Txt.Draw(fb, "You occupy a full floor. Very fancy.", a.X, y + 3, Pal.Silver);
            if (!Compact) Txt.Right(fb, "WEEKLY RESULTS EVERY MONDAY", a.Right, y + 5, Pal.Steel, Fonts.Small);
            if (Compact) ui.EndScroll(a, scroll);
        }

        // ------------------------------------------------------------------ team

        void PersonRow(Framebuffer fb, RectI row, Employee e, int i)
        {
            fb.Fill(row, i % 2 == 0 ? Pal.Navy : Pal.Hex(0x222741));
            fb.Fill(row.X + 2, row.Y + 2, 24, 24, e.Look.Bg);
            fb.Draw(Bodies.Head(e.Look), row.X + 9, row.Y + 8);
        }

        void Team(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int rowH = Compact ? 36 : 30;
            var staff = new List<Employee>(C.Staff);
            List(ui, a, scroll, staff.Count, rowH, dt, (i, row) =>
            {
                var e = staff[i];
                PersonRow(fb, row, e, i);
                int tx = row.X + 30;
                Txt.Draw(fb, Txt.Fit(e.Name + (e.IsFriend ? " ♥" : ""), Compact ? row.W - 80 : 160), tx, row.Y + 3, e.IsFriend ? Pal.Pink : Pal.White);
                Txt.Draw(fb, PlayerCompany.RoleName(e.Role).ToUpperInvariant() + "  " + Fmt.MoneyShort(e.Salary) + "/YR" + (e.EquityShares > 0 ? " +EQ" : ""), tx, row.Y + 13, Pal.Silver, Fonts.Small);
                string trait = e.Trait == null ? "" : e.TraitKnown ? e.Trait.ToUpperInvariant() : "???";
                if (Compact)
                {
                    ui.Bar(new RectI(tx, row.Y + 21, 34, 5), e.Skill / 10f, Pal.Cyan);
                    ui.Bar(new RectI(tx + 38, row.Y + 21, 34, 5), (float)e.Morale / 100f, e.Morale > 60 ? Pal.Lime : e.Morale > 35 ? Pal.Gold : Pal.Red);
                    Txt.Draw(fb, e.WantsRaise ? "WANTS A RAISE" : trait, tx, row.Y + 28, e.WantsRaise ? Pal.Yellow : Pal.Gold, Fonts.Small);
                }
                else
                {
                    Txt.Draw(fb, trait, tx, row.Y + 21, Pal.Gold, Fonts.Small);
                    Txt.Draw(fb, "SKILL", row.X + 200, row.Y + 4, Pal.Steel, Fonts.Small);
                    ui.Bar(new RectI(row.X + 226, row.Y + 3, 60, 7), e.Skill / 10f, Pal.Cyan);
                    Txt.Draw(fb, "MORALE", row.X + 194, row.Y + 15, Pal.Steel, Fonts.Small);
                    ui.Bar(new RectI(row.X + 226, row.Y + 14, 60, 7), (float)e.Morale / 100f, e.Morale > 60 ? Pal.Lime : e.Morale > 35 ? Pal.Gold : Pal.Red);
                    if (e.WantsRaise) { fb.Draw(Icons.Bell, row.X + 292, row.Y + 4); Txt.Draw(fb, "WANTS A RAISE", row.X + 302, row.Y + 5, Pal.Yellow, Fonts.Small); }
                }
                var rb = Compact ? new RectI(row.Right - 46, row.Y + 3, 44, 13) : new RectI(row.Right - 112, row.Y + 12, 52, 13);
                var fbx = Compact ? new RectI(row.Right - 46, row.Y + 18, 44, 13) : new RectI(row.Right - 56, row.Y + 12, 48, 13);
                if (ui.Button(rb, Compact ? "RAISE" : "RAISE 10%", Btn.Primary, true, null, Fonts.Small, "raise:" + i))
                {
                    e.Salary = Math.Round(e.Salary * 1.1 / 1000) * 1000;
                    e.Morale = Math.Min(100, e.Morale + 15);
                    e.WantsRaise = false;
                    W.Notify(e.Name + " is thrilled with the raise.", Pal.Lime, Sfx.Coin);
                }
                if (ui.Button(fbx, "LET GO", Btn.Danger, true, null, Fonts.Small, "fire:" + i))
                    G.Push(new PopupScene("Let " + e.Name + " go?", "Severance costs two weeks' pay." + (e.IsFriend ? " They are your friend - this will hurt your relationship." : "") + " The rest of the team will be shaken.",
                        new[] { "Keep", "Let go" }, c => { if (c == 1) C.Fire(W, e); }, new[] { Btn.Normal, Btn.Danger }));
            });
            if (staff.Count == 0) Empty(fb, a, "No employees yet. Hire strangers from the HIRE tab, or recruit friends by talking to them around town.");
        }

        // ------------------------------------------------------------------ hire

        void Hire(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            bool full = C.Staff.Count >= C.Capacity;
            string head = Compact ? "JOB BOARD - " + C.Staff.Count + "/" + C.Capacity + (full ? " FULL" : "") : "JOB BOARD - NEW CANDIDATES EVERY MONDAY.  OFFICE: " + C.Staff.Count + "/" + C.Capacity + (full ? " (FULL - UPGRADE YOUR OFFICE)" : "");
            Txt.Draw(fb, head, a.X, a.Y, full ? Pal.Salmon : Pal.Steel, Fonts.Small);
            int footer = Compact ? 20 : 22;
            var view = new RectI(a.X, a.Y + 8, a.W, a.H - 8 - footer);
            int rowH = Compact ? 36 : 30;
            var cands = new List<Candidate>(C.Candidates);
            List(ui, view, scroll, cands.Count, rowH, dt, (i, row) =>
            {
                var c = cands[i];
                var e = c.E;
                PersonRow(fb, row, e, i);
                int tx = row.X + 30;
                Txt.Draw(fb, Txt.Fit(e.Name, Compact ? row.W - 84 : 160), tx, row.Y + 3, Pal.White);
                Txt.Draw(fb, PlayerCompany.RoleName(e.Role).ToUpperInvariant() + "  ASKS " + Fmt.MoneyShort(c.Ask), tx, row.Y + 13, Pal.Silver, Fonts.Small);
                string sk = c.Interviewed ? "SKILL " + e.Skill : "SKILL " + c.SkillLo + "-" + c.SkillHi + "?";
                string tr = c.Interviewed ? (e.Trait != null ? e.Trait.ToUpperInvariant() + (Compact ? "" : ": " + Traits.Describe(e.Trait).ToUpperInvariant()) : "NO NOTABLE TRAITS") : "TRAITS UNKNOWN";
                if (Compact)
                {
                    Txt.Draw(fb, sk, tx, row.Y + 21, Pal.Cyan, Fonts.Small);
                    Txt.Draw(fb, Txt.Fit(tr, row.W - 84, Fonts.Small), tx, row.Y + 28, c.Interviewed ? Pal.Gold : Pal.Steel, Fonts.Small);
                }
                else
                {
                    Txt.Draw(fb, sk, row.X + 200, row.Y + 4, Pal.Cyan, Fonts.Small);
                    Txt.Draw(fb, Txt.Fit(tr, 150, Fonts.Small), row.X + 200, row.Y + 14, c.Interviewed ? Pal.Gold : Pal.Steel, Fonts.Small);
                }
                var ib = Compact ? new RectI(row.Right - 50, row.Y + 3, 48, 13) : new RectI(row.Right - 124, row.Y + 7, 60, 14);
                var ob = Compact ? new RectI(row.Right - 50, row.Y + 18, 48, 13) : new RectI(row.Right - 60, row.Y + 7, 52, 14);
                if (!c.Interviewed && ui.Button(ib, "INTERVIEW", Btn.Normal, true, null, Fonts.Small, "interview:" + i))
                {
                    c.Interviewed = true;
                    e.TraitKnown = true;
                    W.Advance(60);
                }
                if (ui.Button(ob, "OFFER", Btn.Primary, !full, null, Fonts.Small, "offer:" + i)) G.Push(new OfferScene(c));
            });
            if (cands.Count == 0) Txt.Draw(fb, "No candidates. Check back Monday.", a.X + 4, view.Y + 6, Pal.Gray);
            var friends = new List<string>();
            foreach (var d in Characters.All) if (d.Hire != null && !W.IsHired(d.Id) && W.Met(d.Id)) friends.Add(d.Short + (W.CanRecruit(d.Id) ? " (ready!)" : ""));
            string fl = friends.Count > 0 ? "FRIENDS YOU COULD RECRUIT (TALK TO THEM): " + string.Join(", ", friends).ToUpperInvariant() : "MAKE FRIENDS AROUND TOWN - SOME OF THEM MIGHT JOIN YOU.";
            Txt.Wrapped(fb, fl, a.X, a.Bottom - footer + 2, a.W, Pal.Pink, Fonts.Small, 3);
        }

        // ------------------------------------------------------------------ product

        void Product(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int contentH = 150 + (C.ProductReady ? 22 : 0);
            int off = Compact ? ui.BeginScroll(a, scroll, contentH, dt) : 0;
            int x = a.X + 2, y = a.Y + 2 - off;
            int barW = Compact ? a.W - 70 : 220;
            string title = C.Version == 0 ? "Building your first " + C.Profile.Product.ToLowerInvariant() : "Live: " + C.ProductName + (Compact ? "" : "   -   Working on v" + (C.Version + 1));
            Txt.Draw(fb, Txt.Fit(title, a.W - 4), x, y, Pal.White);
            y += 14;
            Txt.Draw(fb, Compact ? "DEV" : "DEVELOPMENT", x, y, Pal.Steel, Fonts.Small);
            int bx = x + (Compact ? 34 : 60);
            ui.Bar(new RectI(bx, y - 1, barW, 8), (float)(C.DevProgress / C.DevNeed), Pal.Cyan);
            Txt.Draw(fb, Fmt.F(C.DevProgress / C.DevNeed * 100, "0") + "%", bx + barW + 4, y, Pal.Cyan, Fonts.Small);
            y += 12;
            Txt.Draw(fb, "QUALITY", x, y, Pal.Steel, Fonts.Small);
            ui.Bar(new RectI(bx, y - 1, barW, 8), (float)(C.Quality / 100), Pal.Gold);
            y += 12;
            Txt.Draw(fb, "BRAND", x, y, Pal.Steel, Fonts.Small);
            ui.Bar(new RectI(bx, y - 1, barW, 8), (float)(C.Brand / 100), Pal.Pink);
            y += 14;
            bool engineers = C.Staff.Exists(e => e.Role == Role.Engineering);
            if (!engineers) { y += Txt.Wrapped(fb, "You need at least one Engineer to make progress!", x, y, a.W - 6, Pal.Salmon) + 2; }
            if (C.ProductReady)
            {
                if (ui.Button(new RectI(x, y, Compact ? a.W - 6 : 200, 18), "LAUNCH " + C.Profile.Product.ToUpperInvariant() + " v" + (C.Version + 1) + "!", Btn.Gold, true, null, Compact ? Fonts.Small : null, "biz:launch"))
                {
                    C.Launch();
                    W.Notify(C.Name + " launched " + C.ProductName + "!", Pal.Gold, Sfx.Fanfare);
                    W.PostNews(C.Name + " launches " + C.ProductName, C.Listed ? C.Ticker : null, 1, C.Listed);
                    if (C.Listed) { var s = W.Market.Get(C.Ticker); if (s != null) W.Market.NewsShock(s, 0.06, W.MarketOpenNow()); }
                }
                y += 22;
            }
            else y += 2;
            Txt.Draw(fb, "STRATEGY FOCUS", x, y, Pal.Steel, Fonts.Small);
            y += 8;
            string[] focus = { "BUILD", "GROW", "PROFIT" };
            string[] desc = { "Faster development", "More customers, lower prices", "Higher prices, slower growth" };
            int fw = Compact ? (a.W - 10) / 3 : 100;
            for (int i = 0; i < 3; i++)
                if (ui.Button(new RectI(x + i * (fw + 2), y, fw, 15), focus[i], C.Focus == i ? Btn.Blue : Btn.Normal, true, null, Fonts.Small, "focus:" + i)) C.Focus = i;
            if (Compact) { y += 17; Txt.Draw(fb, desc[C.Focus].ToUpperInvariant(), x, y, Pal.Silver, Fonts.Small); y += 10; }
            else { Txt.Draw(fb, desc[C.Focus].ToUpperInvariant(), x + 318, y + 5, Pal.Silver, Fonts.Small); y += 22; }
            Txt.Draw(fb, "MARKETING / WEEK", x, y + 4, Pal.Steel, Fonts.Small);
            int d = ui.Stepper(new RectI(x + (Compact ? 70 : 110), y, Compact ? a.W - 76 : 130, 15), Fmt.Money(C.Marketing), C.Marketing > 0, C.Marketing < 50000);
            if (d > 0) C.Marketing += C.Marketing < 2000 ? 250 : C.Marketing < 10000 ? 1000 : 5000;
            if (d < 0) C.Marketing = Math.Max(0, C.Marketing - (C.Marketing <= 2000 ? 250 : C.Marketing <= 10000 ? 1000 : 5000));
            if (Compact) ui.EndScroll(a, scroll);
        }

        // ------------------------------------------------------------------ money

        void Money(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int contentH = 170 + C.Investors.Count * 7;
            int off = Compact ? ui.BeginScroll(a, scroll, contentH, dt) : 0;
            int x = a.X + 2, y = a.Y + 2 - off;
            if (Compact)
            {
                Txt.Draw(fb, "COMPANY " + Fmt.Money(C.Cash), x, y, Pal.White, Fonts.Small);
                Txt.Draw(fb, "YOU " + Fmt.Money(W.Cash), x + a.W / 2, y, Pal.Gold, Fonts.Small);
                y += 10;
            }
            else { Txt.Draw(fb, "Company cash: " + Fmt.Money(C.Cash) + "    Your cash: " + Fmt.Money(W.Cash), x, y, Pal.White); y += 14; }
            Txt.Draw(fb, "INVEST YOUR OWN MONEY:", x, y, Pal.Steel, Fonts.Small);
            y += 8;
            double[] amts = { 5000, 25000, 100000, 500000 };
            int per = Compact ? 2 : 4;
            int bw = Compact ? (a.W - 8) / 2 : 80;
            for (int i = 0; i < amts.Length; i++)
            {
                var b = new RectI(x + (i % per) * (bw + 4), y + (i / per) * 17, bw, 15);
                if (ui.Button(b, "+" + Fmt.MoneyShort(amts[i]), Btn.Normal, W.Cash >= amts[i], null, Compact ? Fonts.Small : null, "invest:" + amts[i]))
                {
                    W.InjectCapital(amts[i]);
                    W.Notify("Moved " + Fmt.MoneyShort(amts[i]) + " into " + C.Name, Pal.Gold, Sfx.Coin);
                }
            }
            y += (amts.Length / per) * 17 + 4;
            Txt.Draw(fb, Txt.Fit("LOAN " + Fmt.Money(C.Loan) + " AT " + Fmt.Pct(C.LoanRate(W), false, 1) + (Compact ? "" : " (BORROW AT HARBOR BANK)"), Compact ? a.W - 70 : 330, Fonts.Small), x, y + 3, Pal.Silver, Fonts.Small);
            if (C.Loan > 0 && ui.Button(new RectI(a.Right - (Compact ? 64 : 120), y, Compact ? 62 : 112, 13), "REPAY " + Fmt.MoneyShort(Math.Min(C.Loan, Math.Max(0, C.Cash))), Btn.Normal, C.Cash > 0, null, Fonts.Small, "biz:repay"))
            {
                double pay = Math.Min(C.Loan, C.Cash);
                C.Loan -= pay; C.Cash -= pay;
            }
            y += 18;
            Txt.Draw(fb, "OWNERSHIP", x, y, Pal.Gold);
            y += 12;
            long total = C.TotalShares;
            long yours = C.Listed ? W.Qty(C.Ticker) : C.FounderShares;
            long emp = 0; foreach (var e in C.Staff) emp += e.EquityShares;
            long inv = 0; foreach (var i in C.Investors) inv += i.Shares;
            long pub = Math.Max(0, total - yours - emp - inv);
            var bar = new RectI(x, y, a.W - 10, 10);
            fb.Fill(bar, Pal.Slate);
            int sx = bar.X;
            void Seg(long sh, uint col) { int w = (int)(bar.W * (double)sh / Math.Max(1, total)); fb.Fill(sx, bar.Y, w, bar.H, col); sx += w; }
            Seg(yours, Pal.Gold); Seg(emp, Pal.Cyan); Seg(inv, Pal.Pink); Seg(pub, Pal.Steel);
            y += 14;
            string[] labels = { "YOU " + Fmt.Pct(yours / (double)total, false, 1), "EMPLOYEES " + Fmt.Pct(emp / (double)total, false, 1), "INVESTORS " + Fmt.Pct(inv / (double)total, false, 1), C.Listed ? "PUBLIC " + Fmt.Pct(pub / (double)total, false, 1) : null };
            uint[] lc = { Pal.Gold, Pal.Cyan, Pal.Pink, Pal.Steel };
            for (int i = 0; i < 4; i++)
            {
                if (labels[i] == null) continue;
                if (Compact) Txt.Draw(fb, labels[i], x + (i % 2) * (a.W / 2), y + (i / 2) * 8, lc[i], Fonts.Small);
                else Txt.Draw(fb, labels[i], x + i * 100, y, lc[i], Fonts.Small);
            }
            y += Compact ? 18 : 10;
            foreach (var i in C.Investors) { Txt.Draw(fb, i.Name + ": " + Fmt.Pct(i.Shares / (double)total, false, 1), x + 4, y, Pal.Silver, Fonts.Small); y += 7; }
            if (C.Investors.Count == 0) Txt.Wrapped(fb, "NO OUTSIDE INVESTORS. FRIENDS WITH DEEP POCKETS MAY INVEST IF YOU PITCH THEM.", x, y, a.W - 6, Pal.Steel, Fonts.Small);
            if (Compact) ui.EndScroll(a, scroll);
        }

        // ------------------------------------------------------------------ IPO

        void Ipo(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int x = a.X + 2, y = a.Y + 2;
            if (C.Listed)
            {
                var s = W.Market.Get(C.Ticker);
                y += Txt.Wrapped(fb, C.Name + " is a public company!", x, y, a.W - 6, Pal.Gold) + 4;
                if (s != null)
                {
                    Txt.Draw(fb, "IPO PRICE " + Fmt.Price(C.IpoPrice) + "  NOW " + Fmt.Price(s.Price), x, y, Pal.White, Fonts.Small); y += 8;
                    Txt.Draw(fb, "SINCE IPO " + Fmt.Pct(s.Price / C.IpoPrice - 1) + "  MARKET CAP " + Fmt.MoneyShort(s.MarketCap), x, y, Pal.White, Fonts.Small); y += 10;
                    Txt.Wrapped(fb, W.Day < C.LockupEndDay ? "FOUNDER LOCK-UP ENDS " + Cal.ShortDate(C.LockupEndDay).ToUpperInvariant() : "LOCK-UP OVER - YOU CAN SELL SHARES ON TICKERTRADE", x, y, a.W - 6, Pal.Silver, Fonts.Small);
                    y += 16;
                    if (ui.Button(new RectI(x, y, Compact ? a.W - 6 : 140, 15), "VIEW " + C.Ticker + " ON TICKERTRADE", Btn.Primary, true, null, Fonts.Small, "biz:stock")) Host?.Open("trade", C.Ticker);
                }
                return;
            }
            Txt.Draw(fb, "IPO READINESS", x, y, Pal.Gold);
            y += 13;
            foreach (var kv in C.IpoChecklist(W))
            {
                fb.Draw(kv.Value ? Icons.Check : Icons.Cross, x, y + 1);
                Txt.Draw(fb, Txt.Fit(kv.Key, a.W - 18), x + 12, y, kv.Value ? Pal.Lime : Pal.White);
                y += 11;
            }
            y += 5;
            Txt.Wrapped(fb, "Audits and underwriting are arranged at the IPO desk in the Stock Exchange. When every box is ticked, that's where you take " + C.Name + " public.", x, y, a.W - 6, Pal.Silver, Compact ? Fonts.Small : null);
        }
    }
}
