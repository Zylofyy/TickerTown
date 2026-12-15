using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>The company management screen at your office: the BizPortal site on the office computer.</summary>
    public sealed class CompanyScene : Scene, IViewHost
    {
        BizView view;
        public override bool AllowsInterrupts => true;

        public override void Enter()
        {
            view = new BizView { G = G, Host = this, Device = Device.Laptop };
        }

        /// <summary>Links to other sites open on your phone (the office PC only runs BizPortal).</summary>
        public void Open(string viewId, string arg = null)
        {
            if (viewId == "biz") { view.OnOpen(arg); return; }
            G.Push(new PhoneScene(viewId, arg));
        }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            if (W.Company == null) { G.Pop(); return; }
            fb.Fill(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink);
            var r = new RectI(0, Hud.Height, Game.W, Game.H - Hud.Height - 22);
            fb.PushClip(r);
            view.Frame(ui, r, dt);
            fb.PopClip();
            fb.HLine(0, Game.H - 23, Game.W, Pal.Slate);
            if (ui.Button(new RectI(4, Game.H - 20, 100, 17), "Done", Btn.Normal, true, Icons.Back)) G.Pop();
            Txt.Right(fb, "BIZPORTAL IS ALSO ON YOUR HOME COMPUTER AND PHONE", 474, Game.H - 14, Pal.Steel, Fonts.Small);
            Hud.Draw(ui, G);
        }
    }

    /// <summary>Register a new company at Harbor Bank.</summary>
    public sealed class FoundCompanyScene : Scene
    {
        int step;
        int sector;
        string name = "";
        int capIdx = 1;
        static readonly double[] Capital = { 10000, 25000, 50000, 100000, 250000 };
        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 170);
            var r = new RectI(30, Hud.Height + 8, 420, 236);
            ui.Panel(r, PanelStyle.Paper);
            Txt.Draw(fb, "REGISTER A COMPANY", r.X + 10, r.Y + 8, Pal.DarkBrown);
            Txt.Right(fb, "STEP " + (step + 1) + " OF 3", r.Right - 10, r.Y + 9, Pal.Brown, Fonts.Small);
            int y = r.Y + 24;
            if (step == 0)
            {
                Txt.Draw(fb, "What kind of business?", r.X + 10, y, Pal.Ink);
                y += 14;
                for (int i = 0; i < PlayerCompany.Sectors.Count; i++)
                {
                    var p = PlayerCompany.Sectors[i];
                    var br = new RectI(r.X + 10, y, r.W - 20, 30);
                    bool sel = sector == i;
                    fb.Fill(br, sel ? Pal.Tan : Pal.Hex(0xe0c79a));
                    if (sel) fb.Box(br, Pal.DarkBrown);
                    Txt.Draw(fb, p.Label + "  (makes a " + p.Product.ToLowerInvariant() + ")", br.X + 6, br.Y + 4, Pal.Ink);
                    Txt.Draw(fb, p.Pitch, br.X + 6, br.Y + 16, Pal.DarkBrown);
                    if (ui.Area(br)) sector = i;
                    y += 33;
                }
                if (ui.Button(new RectI(r.Right - 100, r.Bottom - 24, 90, 18), "Next", Btn.Primary)) step = 1;
            }
            else if (step == 1)
            {
                Txt.Draw(fb, "Company name:", r.X + 10, y, Pal.Ink);
                var nb = new RectI(r.X + 10, y + 14, 260, 22);
                fb.Fill(nb, Pal.White); fb.Box(nb, Pal.DarkBrown);
                Txt.Draw(fb, name.Length > 0 ? name : "(tap to name it)", nb.X + 6, nb.Y + 7, name.Length > 0 ? Pal.Ink : Pal.Gray);
                if (ui.Area(nb) || ui.Button(new RectI(r.X + 276, y + 14, 70, 22), "Edit", Btn.Normal))
                    G.Push(new TextEntryScene("Name your company", name, 18, n => name = n, () => RandomName(W.Rng)));
                if (name.Length > 0) Txt.Draw(fb, "Ticker symbol if it goes public: " + World.MakeTicker(name, W.Market), r.X + 10, y + 44, Pal.Brown);
                if (ui.Button(new RectI(r.X + 10, r.Bottom - 24, 90, 18), "Back", Btn.Normal)) step = 0;
                if (ui.Button(new RectI(r.Right - 100, r.Bottom - 24, 90, 18), "Next", Btn.Primary, name.Trim().Length >= 2)) step = 2;
            }
            else
            {
                Txt.Draw(fb, "Starting capital (moved from your cash into the company):", r.X + 10, y, Pal.Ink);
                y += 16;
                for (int i = 0; i < Capital.Length; i++)
                {
                    bool afford = W.Cash >= Capital[i] + PlayerCompany.FoundingFee;
                    if (ui.Button(new RectI(r.X + 10 + i * 80, y, 76, 18), Fmt.MoneyShort(Capital[i]), capIdx == i ? Btn.Blue : Btn.Normal, afford)) capIdx = i;
                }
                y += 28;
                Txt.Draw(fb, "Registration fee: " + Fmt.Money(PlayerCompany.FoundingFee), r.X + 10, y, Pal.DarkBrown); y += 12;
                Txt.Draw(fb, "Total from your cash: " + Fmt.Money(Capital[capIdx] + PlayerCompany.FoundingFee) + "   (you have " + Fmt.Money(W.Cash) + ")", r.X + 10, y, Pal.DarkBrown); y += 16;
                Txt.Wrapped(fb, "Salaries, rent and marketing come out of the company's cash every Monday. If it runs dry for three weeks, the company goes bankrupt. You'll start working from home.", r.X + 10, y, r.W - 20, Pal.Brown);
                bool ok = W.Cash >= Capital[capIdx] + PlayerCompany.FoundingFee;
                if (ui.Button(new RectI(r.X + 10, r.Bottom - 24, 90, 18), "Back", Btn.Normal)) step = 1;
                if (ui.Button(new RectI(r.Right - 150, r.Bottom - 24, 140, 18), "Register company", Btn.Gold, ok))
                {
                    string err = W.FoundCompany(name, sector, Capital[capIdx]);
                    G.Pop();
                    if (err != null) G.Push(PopupScene.Info("Can't register", err));
                    else
                    {
                        W.Advance(60);
                        string extra = W.HasFlag("priya_open") ? "\n\nPriya said she wants in. Find her at The Daily Grind and recruit her!" : "";
                        G.Push(new DialogueScene("sam", "Congratulations! " + W.Company.Name + " is officially registered. Manage it from home, hire from the job board, and come back if you need a loan." + extra, Expr.Happy));
                    }
                }
            }
            if (ui.Button(new RectI(r.Right - 22, r.Y + 4, 16, 14), "x", Btn.Danger)) G.Pop();
        }

        public static string RandomName(Rng r)
        {
            string[] a = { "Bright", "Blue", "Copper", "Lucky", "Swift", "North", "Little", "Golden", "Rocket", "Paper", "Velvet", "Iron" };
            string[] b = { "Labs", "Works", "Studio", "Co.", "Kitchen", "Systems", "Goods", "Collective", "Ventures", "Foundry" };
            return r.Pick(a) + " " + r.Pick(b);
        }
    }

    /// <summary>Make a hiring offer to a stranger or recruit a friend.</summary>
    public sealed class OfferScene : Scene
    {
        readonly Candidate cand;
        readonly string friendId;
        double salary;
        int equityIdx;
        static readonly double[] Equity = { 0, 0.0025, 0.005, 0.01, 0.02, 0.05 };
        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        public OfferScene(Candidate c) { cand = c; salary = c.Ask; }
        public OfferScene(string friend) { friendId = friend; }

        public override void Enter()
        {
            if (friendId != null) salary = Characters.Get(friendId).Hire.Salary;
        }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            var c = W.Company;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 170);
            var r = new RectI(70, Hud.Height + 14, 340, 220);
            ui.Panel(r, PanelStyle.Dark);
            Look look; string name; Role role; int skill; double ask; string extra;
            if (friendId != null)
            {
                var d = Characters.Get(friendId);
                look = d.Look; name = d.Name; role = d.Hire.Role; skill = d.Hire.Skill; ask = d.Hire.Salary;
                extra = "PERK - " + d.Hire.PerkName.ToUpperInvariant() + ": " + d.Hire.PerkDesc.ToUpperInvariant();
            }
            else
            {
                look = cand.E.Look; name = cand.E.Name; role = cand.E.Role; skill = cand.Interviewed ? cand.E.Skill : -1; ask = cand.Ask;
                extra = cand.Interviewed ? (cand.E.Trait != null ? cand.E.Trait.ToUpperInvariant() + ": " + Traits.Describe(cand.E.Trait).ToUpperInvariant() : "NO NOTABLE TRAITS") : "NOT INTERVIEWED - SKILL " + cand.SkillLo + "-" + cand.SkillHi + "?";
            }
            fb.Fill(r.X + 10, r.Y + 10, 40, 40, look.Bg);
            fb.Draw(Portraits.Get(look, Expr.Neutral), r.X + 10, r.Y + 10);
            Txt.Draw(fb, name, r.X + 58, r.Y + 12, Pal.White);
            Txt.Draw(fb, PlayerCompany.RoleName(role) + (skill > 0 ? "  -  skill " + skill + "/10" : ""), r.X + 58, r.Y + 24, Pal.Silver);
            Txt.Wrapped(fb, extra, r.X + 58, r.Y + 36, r.W - 68, Pal.Gold, Fonts.Small, 2);

            int y = r.Y + 60;
            Txt.Draw(fb, "SALARY / YEAR (ASKING " + Fmt.MoneyShort(ask) + ")", r.X + 10, y, Pal.Steel, Fonts.Small);
            int d2 = ui.Stepper(new RectI(r.X + 10, y + 8, 160, 16), Fmt.Money(salary), salary > ask * 0.6, salary < ask * 2);
            if (d2 != 0) salary = Math.Round((salary + d2 * ask * 0.05) / 500) * 500;
            y += 30;
            Txt.Draw(fb, "EQUITY (DILUTES YOUR STAKE)", r.X + 10, y, Pal.Steel, Fonts.Small);
            for (int i = 0; i < Equity.Length; i++)
                if (ui.Button(new RectI(r.X + 10 + i * 53, y + 8, 50, 15), i == 0 ? "NONE" : Fmt.Pct(Equity[i], false, Equity[i] < 0.01 ? 2 : 0), equityIdx == i ? Btn.Blue : Btn.Normal, true, null, Fonts.Small)) equityIdx = i;
            y += 28;
            if (Equity[equityIdx] > 0) Txt.Draw(fb, "WORTH ABOUT " + Fmt.MoneyShort(Equity[equityIdx] * c.Valuation) + " AT TODAY'S VALUATION", r.X + 10, y, Pal.Cyan, Fonts.Small);
            y += 12;
            double chance;
            if (friendId != null) chance = salary >= ask * (0.85 - Equity[equityIdx] * 10) ? 1 : 0.1;
            else chance = c.AcceptChance(cand, salary, Equity[equityIdx]);
            string verdict = chance >= 0.95 ? "Will accept" : chance >= 0.7 ? "Likely to accept" : chance >= 0.4 ? "Might accept" : chance >= 0.15 ? "Unlikely" : "Will refuse";
            Txt.Draw(fb, "ODDS: " + verdict.ToUpperInvariant() + " (" + Fmt.Pct(chance, false, 0) + ")", r.X + 10, y, chance >= 0.7 ? Pal.Lime : chance >= 0.4 ? Pal.Gold : Pal.Salmon);
            Txt.Draw(fb, "PAYROLL AFTER: " + Fmt.Money(c.WeeklyPayroll + salary / 52) + "/WEEK", r.X + 10, y + 12, Pal.Silver, Fonts.Small);

            if (ui.Button(new RectI(r.X + 10, r.Bottom - 24, 90, 18), "Cancel", Btn.Ghost)) G.Pop();
            if (ui.Button(new RectI(r.Right - 130, r.Bottom - 24, 120, 18), "Make offer", Btn.Primary))
            {
                G.Pop();
                bool accepted = W.Rng.Next() < chance;
                if (friendId != null)
                {
                    if (accepted)
                    {
                        W.RecruitFriend(friendId, salary, Equity[equityIdx]);
                        G.Push(new DialogueScene(friendId, "Let's do this! I'll start Monday. You won't regret it, boss.", Expr.Happy));
                    }
                    else G.Push(new DialogueScene(friendId, "I'd love to, but I can't live on that. Make me a fairer offer?", Expr.Sad));
                }
                else
                {
                    c.Candidates.Remove(cand);
                    if (accepted)
                    {
                        c.Hire(W, cand.E, salary, Equity[equityIdx]);
                        W.Notify(cand.E.Name + " accepted your offer!", Pal.Lime, Sfx.Fanfare);
                    }
                    else W.Notify(cand.E.Name + " turned down your offer.", Pal.Salmon, Sfx.Error);
                }
            }
        }
    }

    /// <summary>A friend offers to invest in your company.</summary>
    public sealed class PitchScene : Scene
    {
        readonly string id;
        public override bool IsOverlay => true;
        public override bool PausesClock => true;
        public PitchScene(string id) { this.id = id; }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            var def = Characters.Get(id);
            W.PitchOffer(id, out double amount, out double valuation);
            double frac = amount / (valuation + amount);
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 170);
            var r = new RectI(80, 50, 320, 170);
            ui.Panel(r, PanelStyle.Paper);
            fb.Fill(r.X + 10, r.Y + 10, 40, 40, def.Look.Bg);
            fb.Draw(Portraits.Get(def.Look, Expr.Smug), r.X + 10, r.Y + 10);
            Txt.Draw(fb, def.Name + " is interested.", r.X + 58, r.Y + 12, Pal.Ink);
            Txt.Wrapped(fb, "\"I like what you're building with " + W.Company.Name + ". Here's my offer.\"", r.X + 58, r.Y + 24, r.W - 68, Pal.DarkBrown);
            int y = r.Y + 60;
            Txt.Draw(fb, "Investment: " + Fmt.Money(amount), r.X + 14, y, Pal.Ink); y += 12;
            Txt.Draw(fb, "Valuation (pre-money): " + Fmt.MoneyShort(valuation), r.X + 14, y, Pal.Ink); y += 12;
            Txt.Draw(fb, "They get: " + Fmt.Pct(frac, false, 1) + " of the company", r.X + 14, y, Pal.DarkRed); y += 12;
            Txt.Draw(fb, "Your stake after: " + Fmt.Pct(W.Company.FounderStake * (1 - frac), false, 1), r.X + 14, y, Pal.Forest); y += 14;
            Txt.Wrapped(fb, "The money goes into the company's bank account.", r.X + 14, y, r.W - 28, Pal.Brown, Fonts.Small);
            if (ui.Button(new RectI(r.X + 10, r.Bottom - 24, 100, 18), "Not now", Btn.Normal)) G.Pop();
            if (ui.Button(new RectI(r.Right - 130, r.Bottom - 24, 120, 18), "Shake hands", Btn.Gold, amount > 0))
            {
                W.AcceptInvestment(id, amount, valuation);
                W.AddRel(id, 5);
                G.Pop();
            }
        }
    }

    /// <summary>Business loans at Harbor Bank.</summary>
    public sealed class LoanScene : Scene
    {
        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            var c = W.Company;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 170);
            var r = new RectI(90, 50, 300, 170);
            ui.Panel(r, PanelStyle.Paper);
            Txt.Draw(fb, "HARBOR BANK - BUSINESS LENDING", r.X + 10, r.Y + 8, Pal.DarkBrown);
            double limit = c.LoanLimit(W);
            int y = r.Y + 26;
            Txt.Draw(fb, "Company: " + c.Name, r.X + 12, y, Pal.Ink); y += 12;
            Txt.Draw(fb, "Current loan: " + Fmt.Money(c.Loan), r.X + 12, y, Pal.Ink); y += 12;
            Txt.Draw(fb, "Credit limit: " + Fmt.Money(limit), r.X + 12, y, Pal.Ink); y += 12;
            Txt.Draw(fb, "Interest: " + Fmt.Pct(c.LoanRate(W), false, 1) + " per year, charged weekly", r.X + 12, y, Pal.Ink); y += 16;
            double room = Math.Max(0, limit - c.Loan);
            double[] amts = { 10000, 25000, 100000 };
            for (int i = 0; i < amts.Length; i++)
                if (ui.Button(new RectI(r.X + 12 + i * 92, y, 88, 16), "Borrow " + Fmt.MoneyShort(amts[i]), Btn.Blue, room >= amts[i]))
                {
                    c.Loan += amts[i]; c.Cash += amts[i];
                    W.Notify("Borrowed " + Fmt.MoneyShort(amts[i]) + " for " + c.Name, Pal.Gold, Sfx.Coin);
                }
            y += 20;
            if (ui.Button(new RectI(r.X + 12, y, 180, 16), "Repay " + Fmt.MoneyShort(Math.Min(c.Loan, Math.Max(0, c.Cash))) + " from company cash", Btn.Normal, c.Loan > 0 && c.Cash > 0))
            {
                double pay = Math.Min(c.Loan, c.Cash);
                c.Loan -= pay; c.Cash -= pay;
            }
            if (ui.Button(new RectI(r.Right - 90, r.Bottom - 24, 80, 18), "Done", Btn.Primary)) G.Pop();
        }
    }

    /// <summary>The IPO desk at the Exchange: audit, underwriting, roadshow and the bell.</summary>
    public sealed class IpoScene : Scene
    {
        int stage;        // 0 desk, 1 roadshow, 2 bell
        int floatIdx = 1, secIdx;
        static readonly double[] Float = { 0.10, 0.20, 0.30 };
        static readonly double[] Secondary = { 0, 0.10, 0.25 };
        double price, demand, openPrice;
        float t;
        public override bool IsOverlay => true;
        public override bool PausesClock => stage > 0;

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            var c = W.Company;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 180);
            if (stage == 2) { Bell(ui); return; }
            var r = new RectI(40, Hud.Height + 8, 400, 232);
            ui.Panel(r, PanelStyle.Dark);
            fb.Fill(r.X + 8, r.Y + 8, 40, 40, Pal.Forest);
            fb.Draw(Portraits.Get(Extras.All["clerk"].Value, Expr.Neutral), r.X + 8, r.Y + 8);
            Txt.Draw(fb, "IPO DESK", r.X + 56, r.Y + 10, Pal.Gold);
            int y = r.Y + 24;
            if (stage == 0)
            {
                Txt.Wrapped(fb, "\"Thinking of listing " + c.Name + "? Let's see if you're ready.\"", r.X + 56, y, r.W - 66, Pal.Silver);
                y = r.Y + 54;
                foreach (var kv in c.IpoChecklist(W))
                {
                    fb.Draw(kv.Value ? Icons.Check : Icons.Cross, r.X + 12, y + 1);
                    Txt.Draw(fb, kv.Key, r.X + 24, y, kv.Value ? Pal.Lime : Pal.White);
                    y += 12;
                }
                y += 6;
                if (!c.AuditDone)
                {
                    bool inProgress = c.AuditReadyDay >= 0;
                    string lbl = inProgress ? "Audit in progress (done " + Cal.ShortDate(c.AuditReadyDay) + ")" : "Order audit (" + Fmt.MoneyShort(PlayerCompany.AuditCost) + " company cash, 2 weeks)";
                    if (ui.Button(new RectI(r.X + 12, y, 300, 16), lbl, Btn.Normal, !inProgress && c.Cash >= PlayerCompany.AuditCost))
                    {
                        c.Cash -= PlayerCompany.AuditCost;
                        c.AuditReadyDay = W.Day + 14;
                        W.Notify("Auditors are going through your books.", Pal.Silver, Sfx.Blip);
                    }
                    y += 20;
                }
                if (!c.HasUnderwriter(W))
                {
                    if (ui.Button(new RectI(r.X + 12, y, 300, 16), "Hire Shaw & Partners to underwrite (" + Fmt.MoneyShort(PlayerCompany.BankUnderwriterFee) + ")", Btn.Normal, c.Cash >= PlayerCompany.BankUnderwriterFee))
                    {
                        c.Cash -= PlayerCompany.BankUnderwriterFee;
                        W.SetFlag("bank_underwriter");
                    }
                    Txt.Draw(fb, "...or ask a well-connected friend at the Exchange.", r.X + 12, y + 18, Pal.Steel, Fonts.Small);
                    y += 26;
                }
                if (ui.Button(new RectI(r.X + 12, r.Bottom - 24, 90, 18), "Leave", Btn.Ghost)) G.Pop();
                bool ready = c.IpoReady(W);
                if (ui.Button(new RectI(r.Right - 160, r.Bottom - 24, 150, 18), "Start the roadshow", Btn.Gold, ready && W.MarketOpenNow()))
                {
                    stage = 1;
                    W.Advance(60);
                }
                if (ready && !W.MarketOpenNow()) Txt.Right(fb, "COME BACK DURING MARKET HOURS", r.Right - 12, r.Bottom - 34, Pal.Gold, Fonts.Small);
            }
            else
            {
                double hype = c.Hype(W);
                double basePx = c.Valuation / c.TotalShares;
                double mid = basePx * (0.85 + hype / 250.0);
                Txt.Draw(fb, "THE ROADSHOW", r.X + 56, y, Pal.White);
                y = r.Y + 54;
                Txt.Draw(fb, "Investor hype:", r.X + 12, y, Pal.Silver);
                ui.Bar(new RectI(r.X + 110, y, 150, 8), (float)(hype / 100), hype > 65 ? Pal.Lime : hype > 40 ? Pal.Gold : Pal.Red);
                Txt.Draw(fb, Fmt.F(hype, "0"), r.X + 266, y, Pal.White);
                y += 12;
                Txt.Wrapped(fb, "Hype comes from your brand, the market mood, and friends who talk you up (journalists, streamers, mentors).", r.X + 12, y, r.W - 24, Pal.Steel, Fonts.Small);
                y += 18;
                Txt.Draw(fb, "SELL TO THE PUBLIC (NEW SHARES):", r.X + 12, y, Pal.Steel, Fonts.Small);
                for (int i = 0; i < Float.Length; i++) if (ui.Button(new RectI(r.X + 170 + i * 56, y - 4, 52, 14), Fmt.Pct(Float[i], false, 0), floatIdx == i ? Btn.Blue : Btn.Normal, true, null, Fonts.Small)) floatIdx = i;
                y += 16;
                Txt.Draw(fb, "ALSO SELL YOUR OWN SHARES:", r.X + 12, y, Pal.Steel, Fonts.Small);
                for (int i = 0; i < Secondary.Length; i++) if (ui.Button(new RectI(r.X + 170 + i * 56, y - 4, 52, 14), Secondary[i] == 0 ? "NONE" : Fmt.Pct(Secondary[i], false, 0), secIdx == i ? Btn.Blue : Btn.Normal, true, null, Fonts.Small)) secIdx = i;
                y += 18;
                long newShares = (long)(Float[floatIdx] * c.TotalShares / (1 - Float[floatIdx]));
                double fee = W.HasFlag("theo_underwriter") || c.HasPerk("underwriter", W) ? 0.03 : 0.07;
                Txt.Draw(fb, "Price range: " + Fmt.Price(mid * 0.9) + " - " + Fmt.Price(mid * 1.1) + " per share", r.X + 12, y, Pal.White); y += 11;
                Txt.Draw(fb, "Raises ~" + Fmt.MoneyShort(newShares * mid * (1 - fee)) + " for the company (" + Fmt.Pct(fee, false, 0) + " underwriting fee)", r.X + 12, y, Pal.White); y += 11;
                if (Secondary[secIdx] > 0) { Txt.Draw(fb, "You pocket ~" + Fmt.MoneyShort(c.FounderShares * Secondary[secIdx] * mid * (1 - fee)), r.X + 12, y, Pal.Gold); y += 11; }
                Txt.Draw(fb, "Your founder shares are locked for 90 days after listing.", r.X + 12, y, Pal.Steel, Fonts.Small);
                if (ui.Button(new RectI(r.X + 12, r.Bottom - 24, 90, 18), "Not yet", Btn.Ghost)) { stage = 0; }
                if (ui.Button(new RectI(r.Right - 170, r.Bottom - 24, 160, 18), "Price it & ring the bell!", Btn.Gold))
                {
                    demand = hype / 50.0 * (0.85 + W.Rng.Next() * 0.3);
                    price = Math.Round(mid * (demand > 1.5 ? 1.1 : demand > 1.0 ? 1.0 : 0.9), 2);
                    openPrice = W.DoIpo(Float[floatIdx], Secondary[secIdx], price);
                    stage = 2; t = 0;
                    G.PlaySfx(Sfx.Bell);
                }
            }
        }

        void Bell(Ui ui)
        {
            var fb = ui.Fb;
            var c = W.Company;
            fb.Fill(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Navy);
            // confetti
            var r = new Rng(5);
            for (int i = 0; i < 120; i++)
            {
                int x = (r.Range(0, Game.W) + (int)(t * (10 + i % 7))) % Game.W;
                int y = Hud.Height + (r.Range(0, 240) + (int)(t * (30 + i % 13))) % 240;
                fb.Fill(x, y, 2, 2, r.Pick(new[] { Pal.Gold, Pal.Red, Pal.Lime, Pal.Cyan, Pal.Pink, Pal.White }));
            }
            int swing = (int)(Math.Sin(t * 12) * 6 * Math.Max(0, 1.5 - t));
            fb.FillCircle(240 + swing, 90, 24, Pal.Gold);
            fb.Fill(216 + swing, 90, 49, 22, Pal.Gold);
            fb.Fill(212 + swing, 108, 57, 5, Pal.Copper);
            fb.FillCircle(240 + swing * 2, 116, 5, Pal.Copper);
            fb.Set(228 + swing, 80, Pal.Yellow); fb.Set(229 + swing, 79, Pal.Yellow);
            Txt.Center(fb, c.Name.ToUpperInvariant() + " (" + c.Ticker + ")", 240, 136, Pal.White, null, 2);
            Txt.Center(fb, "IPO PRICE " + Fmt.Price(price), 240, 160, Pal.Gold);
            if (t > 1.5f)
            {
                double pop = openPrice / price - 1;
                Txt.Center(fb, "FIRST TRADE: " + Fmt.Price(openPrice) + "  (" + Fmt.Pct(pop) + ")", 240, 176, pop >= 0 ? Pal.Lime : Pal.Red, null, 2);
                string verdict = demand > 1.5 ? "Massively oversubscribed!" : demand > 1.0 ? "Solid demand." : "A lukewarm reception.";
                Txt.Center(fb, verdict, 240, 200, Pal.Silver);
            }
            if (t > 2.5f && ui.Button(new RectI(190, 226, 100, 18), "Celebrate!", Btn.Primary))
            {
                W.Advance(120);
                G.Pop();
            }
        }

        public override bool OnBack() { if (stage != 2) G.Pop(); return true; }
    }
}
