using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Harbor Bank's phone app: balances, transfers, statements, and personal and business loans.</summary>
    public sealed class BankView : AppView
    {
        public override string Id => "bank";
        public override string Name => "Harbor Bank";
        public override string ShortName => "Bank";
        public override string Url => "app://harborbank/" + Slugs[tab];
        public override Sprite Icon => Icons.Coin;
        public override uint Color => Pal.DeepBlue;

        static readonly string[] Tabs = { "ACCOUNTS", "MOVE", "HISTORY", "LOANS" };
        static readonly string[] Slugs = { "accounts", "move", "history", "loans" };
        static readonly uint BankBg = Pal.Hex(0x14233d), CardBg = Pal.Hex(0x1f3556);

        int tab, histFilter;
        string msg; float msgT; bool msgErr;
        readonly ScrollState scroll = new ScrollState();

        public override void OnOpen(string arg)
        {
            int i = Array.IndexOf(Slugs, arg);
            if (i >= 0) { tab = i; scroll.Reset(); }
        }

        void Result(string err, string ok)
        {
            msgErr = err != null; msg = err ?? ok; msgT = 2.5f;
            G.PlaySfx(err != null ? Sfx.Error : Sfx.Coin);
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            if (msgT > 0) msgT -= dt;
            fb.Fill(r, BankBg);
            int nt = Chips(ui, new RectI(r.X + 1, r.Y + 1, r.W - 2, 12), Tabs, tab);
            if (nt != tab) { tab = nt; scroll.Reset(); }
            var a = new RectI(r.X + 3, r.Y + 16, r.W - 6, r.H - 17 - (msgT > 0 ? 12 : 0));
            switch (tab)
            {
                case 0: Accounts(ui, a, dt); break;
                case 1: Move(ui, a); break;
                case 2: History(ui, a, dt); break;
                case 3: Loans(ui, a, dt); break;
            }
            if (msgT > 0 && msg != null)
            {
                fb.Fill(r.X, r.Bottom - 12, r.W, 12, msgErr ? Pal.DarkRed : Pal.Forest);
                Txt.Center(fb, Txt.Fit(msg, r.W - 6, Fonts.Small), r.CenterX, r.Bottom - 9, Pal.White, Fonts.Small);
            }
        }

        void Account(Framebuffer fb, RectI c, string name, string sub, double bal, uint col)
        {
            fb.RoundFill(c.X, c.Y, c.W, c.H, CardBg);
            fb.Fill(c.X, c.Y + 2, 2, c.H - 4, col);
            Txt.Draw(fb, name, c.X + 6, c.Y + 3, Pal.Silver, Fonts.Small);
            Txt.Draw(fb, Fmt.Money(bal, true), c.X + 6, c.Y + 11, bal >= 0 ? Pal.White : Pal.Red);
            if (sub != null) Txt.Draw(fb, Txt.Fit(sub, c.W - 12, Fonts.Small), c.X + 6, c.Y + 22, Pal.Steel, Fonts.Small);
        }

        void Accounts(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var co = W.Company != null && !W.Company.Bankrupt ? W.Company : null;
            int cards = 3 + (co != null ? 1 : 0);
            int off = ui.BeginScroll(a, scroll, cards * 34 + 50, dt);
            int y = a.Y - off;
            Txt.Draw(fb, "HELLO, " + W.PlayerName.ToUpperInvariant(), a.X, y, Pal.Gold, Fonts.Small);
            y += 9;
            Account(fb, new RectI(a.X, y, a.W - 3, 31), "CHECKING (TRADING CASH)", "USED FOR TRADES AND SHOPPING", W.Cash, Pal.Gold); y += 34;
            Account(fb, new RectI(a.X, y, a.W - 3, 31), "SAVINGS", Fmt.Pct(W.Events.SavingsApy, false, 2) + " APY, PAID ON THE 1ST", W.Savings, Pal.Lime); y += 34;
            Account(fb, new RectI(a.X, y, a.W - 3, 31), "IPO REQUESTS (HELD)", W.IpoEscrow.Count > 0 ? string.Join(", ", new List<string>(W.IpoEscrow.Keys)) : "NONE", W.EscrowTotal, Pal.Cyan); y += 34;
            if (co != null) { Account(fb, new RectI(a.X, y, a.W - 3, 31), Txt.Fit(co.Name.ToUpperInvariant(), a.W - 20, Fonts.Small), "BUSINESS ACCOUNT", co.Cash, Pal.Copper); y += 34; }
            y += 2;
            Txt.Draw(fb, "NET WORTH " + Fmt.Money(W.NetWorth()), a.X, y, Pal.Silver, Fonts.Small);
            y += 8;
            double monthly = W.Savings * W.Events.SavingsApy / 12;
            Txt.Draw(fb, "NEXT INTEREST ~" + Fmt.Money(monthly, true), a.X, y, Pal.Lime, Fonts.Small);
            ui.EndScroll(a, scroll);
        }

        void AmountRow(Ui ui, int x, int y, int w, string prefix, double max, Func<double, string> act, string ok)
        {
            double[] amts = { 1000, 10000, 100000 };
            int bw = (w - 6) / 4;
            for (int i = 0; i < 4; i++)
            {
                bool all = i == 3;
                double amt = all ? max : amts[i];
                string lbl = all ? "ALL" : Fmt.MoneyShort(amts[i]);
                if (ui.Button(new RectI(x + i * (bw + 2), y, bw, 14), lbl, Btn.Blue, max >= (all ? 0.01 : amts[i]), null, Fonts.Small, prefix + ":" + lbl))
                    Result(act(amt), ok.Replace("{a}", Fmt.MoneyShort(Math.Min(amt, max))));
            }
        }

        void Move(Ui ui, RectI a)
        {
            var fb = ui.Fb;
            int y = a.Y;
            Txt.Draw(fb, "CHECKING -> SAVINGS", a.X, y, Pal.Silver, Fonts.Small);
            Txt.Right(fb, Fmt.MoneyShort(W.Cash), a.Right - 2, y, Pal.Gold, Fonts.Small);
            AmountRow(ui, a.X, y + 8, a.W, "save", Math.Max(0, W.Cash), W.MoveToSavings, "MOVED {a} TO SAVINGS.");
            y += 28;
            Txt.Draw(fb, "SAVINGS -> CHECKING", a.X, y, Pal.Silver, Fonts.Small);
            Txt.Right(fb, Fmt.MoneyShort(W.Savings), a.Right - 2, y, Pal.Lime, Fonts.Small);
            AmountRow(ui, a.X, y + 8, a.W, "withdraw", W.Savings, W.MoveFromSavings, "MOVED {a} TO CHECKING.");
            y += 28;
            var co = W.Company;
            if (co != null && !co.Bankrupt)
            {
                Txt.Draw(fb, "OWNER DRAW FROM " + Txt.Fit(co.Name.ToUpperInvariant(), a.W - 80, Fonts.Small), a.X, y, Pal.Silver, Fonts.Small);
                Txt.Right(fb, Fmt.MoneyShort(co.Cash), a.Right - 2, y, Pal.Copper, Fonts.Small);
                AmountRow(ui, a.X, y + 8, a.W, "draw", Math.Max(0, co.Cash), W.OwnerDraw, "PAID YOURSELF {a}.");
                y += 26;
                Txt.Wrapped(fb, "TAKING CASH OUT LEAVES LESS FOR SALARIES. TO PUT MONEY IN, USE BIZPORTAL.", a.X, y, a.W - 4, Pal.Steel, Fonts.Small);
                y += 14;
            }
            Txt.Wrapped(fb, "SAVINGS ARE SAFE FROM MARKET SWINGS AND EARN INTEREST, BUT YOU CAN ONLY TRADE WITH CHECKING CASH.", a.X, y, a.W - 4, Pal.Steel, Fonts.Small);
        }

        void History(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int nf = Chips(ui, new RectI(a.X, a.Y, a.W, 11), new[] { "CHECKING", "SAVINGS" }, histFilter);
            if (nf != histFilter) { histFilter = nf; scroll.Reset(); }
            var list = new List<LedgerEntry>();
            for (int i = W.Ledger.Count - 1; i >= 0; i--) if (W.Ledger[i].Savings == (histFilter == 1)) list.Add(W.Ledger[i]);
            var view = new RectI(a.X, a.Y + 13, a.W, a.H - 13);
            List(ui, view, scroll, list.Count, 18, dt, (i, row) =>
            {
                var e = list[i];
                fb.Fill(row, i % 2 == 0 ? CardBg : BankBg);
                Txt.Draw(fb, Txt.Fit(e.Desc, row.W - 62, Fonts.Small), row.X + 3, row.Y + 2, Pal.White, Fonts.Small);
                Txt.Draw(fb, (Cal.ShortDate(Cal.Day(e.Time)) + " " + Cal.TimeStr(Cal.MinuteOfDay(e.Time))).ToUpperInvariant(), row.X + 3, row.Y + 10, Pal.Steel, Fonts.Small);
                if (Math.Abs(e.Amount) >= 0.005) Txt.Right(fb, (e.Amount > 0 ? "+" : "") + Fmt.Money(e.Amount, true), row.Right - 3, row.Y + 2, e.Amount > 0 ? Pal.Lime : Pal.Salmon, Fonts.Small);
                Txt.Right(fb, Fmt.Money(e.Balance, true), row.Right - 3, row.Y + 10, Pal.Steel, Fonts.Small);
            });
            if (list.Count == 0) Empty(fb, view, "No transactions yet.");
        }

        void Loans(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var c = W.Company != null && !W.Company.Bankrupt ? W.Company : null;
            int off = ui.BeginScroll(a, scroll, 128 + (c != null ? 92 : 24), dt);
            int y = a.Y - off;
            void Row(string k, string v, uint col) { Txt.Draw(fb, k, a.X, y, Pal.Steel, Fonts.Small); Txt.Right(fb, v, a.Right - 5, y, col, Fonts.Small); y += 9; }

            // personal
            Txt.Draw(fb, "PERSONAL", a.X, y, Pal.Gold, Fonts.Small);
            Txt.Right(fb, "CREDIT " + W.CreditScore + " " + Lending.Band(W.CreditScore), a.Right - 5, y, Lending.BandColor(W.CreditScore), Fonts.Small);
            y += 10;
            var l = W.Loan;
            if (l == null)
            {
                double limit = W.LoanLimit();
                Row("YOU COULD BORROW", limit > 0 ? "UP TO " + Fmt.MoneyShort(limit) : "NOT RIGHT NOW", Pal.White);
                Row("TODAY'S RATE", Fmt.Pct(W.LoanApr(), false, 2) + " APR", Pal.White);
                y += 2;
                Txt.Wrapped(fb, "PERSONAL LOANS ARE SIGNED IN PERSON AT HARBOR BANK. YOU CAN MANAGE AND REPAY THEM HERE.", a.X, y, a.W - 6, Pal.Steel, Fonts.Small);
                y += 22;
            }
            else
            {
                Row("OWED", Fmt.Money(l.Owed, true), Pal.Salmon);
                Row("MONTHLY PAYMENT", Fmt.Money(l.Payment, true) + "  (" + l.Paid + "/" + l.Months + ")", Pal.White);
                Row("NEXT PAYMENT", Cal.ShortDate(W.NextLoanPaymentDay()).ToUpperInvariant(), Pal.White);
                if (l.Missed > 0) Row("MISSED", l.Missed + " IN A ROW", Pal.Red);
                y += 2;
                int bw = (a.W - 9) / 3;
                double[] amts = { 1000, 5000 };
                for (int i = 0; i < 2; i++)
                    if (ui.Button(new RectI(a.X + i * (bw + 2), y, bw, 14), "PAY " + Fmt.MoneyShort(amts[i]), Btn.Blue, W.Cash >= Math.Min(amts[i], l.Owed), null, Fonts.Small, "bank:loanpay" + amts[i]))
                        Result(W.RepayLoan(amts[i]), "PAID " + Fmt.MoneyShort(Math.Min(amts[i], l.Owed)) + " OFF YOUR LOAN.");
                if (ui.Button(new RectI(a.X + 2 * (bw + 2), y, bw, 14), "PAY OFF", Btn.Gold, W.Cash >= l.Owed, null, Fonts.Small, "bank:loanpayoff"))
                    Result(W.RepayLoan(l.Owed), "LOAN PAID OFF!");
                y += 20;
            }

            // business
            y += 2;
            fb.HLine(a.X, y, a.W - 5, Pal.Slate);
            y += 4;
            Txt.Draw(fb, "BUSINESS", a.X, y, Pal.Gold, Fonts.Small);
            y += 10;
            if (c == null)
            {
                Txt.Wrapped(fb, "BUSINESS LOANS ARE FOR COMPANY OWNERS. REGISTER A COMPANY AT ANY HARBOR BANK BRANCH.", a.X, y, a.W - 6, Pal.Steel, Fonts.Small);
                ui.EndScroll(a, scroll);
                return;
            }
            double blimit = c.LoanLimit(W);
            Txt.Draw(fb, Txt.Fit(c.Name.ToUpperInvariant(), a.W - 8, Fonts.Small), a.X, y, Pal.White, Fonts.Small); y += 9;
            Row("OUTSTANDING", Fmt.Money(c.Loan), c.Loan > 0 ? Pal.Salmon : Pal.White);
            Row("CREDIT LIMIT", Fmt.Money(blimit), Pal.White);
            Row("INTEREST", Fmt.Pct(c.LoanRate(W), false, 1) + " / YEAR, WEEKLY", Pal.White);
            Row("COMPANY CASH", Fmt.Money(c.Cash), c.Cash >= 0 ? Pal.Lime : Pal.Red);
            y += 2;
            double pay = Math.Min(c.Loan, Math.Max(0, c.Cash));
            if (ui.Button(new RectI(a.X, y, a.W - 5, 14), "REPAY " + Fmt.MoneyShort(pay) + " FROM COMPANY CASH", Btn.Blue, pay > 0, null, Fonts.Small, "bank:repay"))
            {
                c.Loan -= pay; c.Cash -= pay;
                Result(null, "REPAID " + Fmt.MoneyShort(pay) + ".");
            }
            y += 18;
            Txt.Wrapped(fb, "NEW BUSINESS CREDIT IS ARRANGED IN PERSON AT A HARBOR BANK BRANCH.", a.X, y, a.W - 6, Pal.Steel, Fonts.Small);
            ui.EndScroll(a, scroll);
        }
    }
}
