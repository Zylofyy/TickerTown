using System;

namespace TickerTown
{
    /// <summary>Harbor Bank's personal loan desk: see your credit, pick an amount and a term, sign; or manage the loan you have.</summary>
    public sealed class PersonalLoanScene : Scene
    {
        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        double amount = -1;
        int termIdx = 1;
        string msg; bool msgErr; float msgT;

        static readonly uint Ink = Pal.Ink, Brown = Pal.DarkBrown;

        void Result(string err, string ok)
        {
            msgErr = err != null; msg = err ?? ok; msgT = 3f;
            G.PlaySfx(err != null ? Sfx.Error : Sfx.Coin);
        }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            if (msgT > 0) msgT -= dt;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 170);
            var r = new RectI(36, Hud.Height + 8, 408, 236);
            ui.Panel(r, PanelStyle.Paper);
            Txt.Draw(fb, "HARBOR BANK - PERSONAL LOANS", r.X + 10, r.Y + 8, Brown);

            // the loan officer
            bool samHere = W.Met("sam");
            var who = Characters.Get("sam");
            fb.Fill(r.X + 10, r.Y + 22, 40, 40, who.Look.Bg);
            fb.Draw(Portraits.Get(who.Look, Expr.Happy), r.X + 10, r.Y + 22);
            Txt.Draw(fb, samHere ? "SAM ITO, LOAN OFFICER" : "LOAN OFFICER", r.X + 56, r.Y + 24, Brown, Fonts.Small);
            int tier = Rel.Tier(W.Chars["sam"].Rel);
            string note = tier >= 2 ? "\"For a friend, I've shaved a little off the rate.\"" : "\"Borrow what you can comfortably pay back.\"";
            Txt.Wrapped(fb, note, r.X + 56, r.Y + 33, 150, Ink, Fonts.Small);

            // credit score gauge
            int score = W.CreditScore;
            var g = new RectI(r.X + 214, r.Y + 22, 184, 40);
            fb.RoundFill(g.X, g.Y, g.W, g.H, Pal.Hex(0xf2e2c0));
            Txt.Draw(fb, "CREDIT SCORE", g.X + 6, g.Y + 4, Brown, Fonts.Small);
            Txt.Draw(fb, score.ToString(), g.X + 6, g.Y + 12, Lending.BandColor(score) == Pal.Lime ? Pal.Green : Lending.BandColor(score));
            Txt.Draw(fb, Lending.Band(score), g.X + 6 + Txt.Width(score.ToString()) + 6, g.Y + 14, Brown, Fonts.Small);
            int bx = g.X + 6, bw = g.W - 12, by = g.Y + 28;
            fb.Fill(bx, by, bw, 5, Pal.Hex(0xd8c6a4));
            for (int i = 0; i < bw; i++)
            {
                int sc = Lending.MinScore + i * (Lending.MaxScore - Lending.MinScore) / bw;
                if (sc <= score) fb.VLine(bx + i, by, 5, Lending.BandColor(sc));
            }
            int mx = bx + (score - Lending.MinScore) * bw / (Lending.MaxScore - Lending.MinScore);
            fb.Fill(mx - 1, by - 2, 3, 9, Ink);

            int y = r.Y + 70;
            if (W.Loan == null) Apply(ui, r, y);
            else Manage(ui, r, y);

            Txt.Wrapped(fb, "PAYMENTS ARE TAKEN AUTOMATICALLY ON THE 1ST, FROM CHECKING AND THEN SAVINGS. A MISSED PAYMENT COSTS " + Fmt.Money(Lending.LateFee)
                + " AND HURTS YOUR SCORE; THREE IN A ROW AND THE BANK SEIZES YOUR SAVINGS. PAYING EARLY IS FREE.", r.X + 10, r.Bottom - 34, r.W - 110, Brown, Fonts.Small);
            if (ui.Button(new RectI(r.Right - 90, r.Bottom - 24, 80, 18), "Done", Btn.Primary, true, null, null, "loan:done")) G.Pop();
            if (msgT > 0 && msg != null)
            {
                fb.Fill(r.X, r.Bottom + 2, r.W, 12, msgErr ? Pal.DarkRed : Pal.Forest);
                Txt.Center(fb, Txt.Fit(msg, r.W - 8, Fonts.Small), r.CenterX, r.Bottom + 5, Pal.White, Fonts.Small);
            }
        }

        void Apply(Ui ui, RectI r, int y)
        {
            var fb = ui.Fb;
            double limit = W.LoanLimit(), apr = W.LoanApr();
            if (limit < Lending.MinLoan)
            {
                string why = W.Day < W.LoanBlockedUntil ? "After your last default, Harbor Bank won't lend to you until " + Cal.ShortDate(W.LoanBlockedUntil) + "."
                    : "Your credit score is too low for a personal loan right now. Paying your bills on time will bring it back up.";
                Txt.Wrapped(fb, why, r.X + 12, y, r.W - 24, Ink);
                return;
            }
            if (amount < 0) amount = Math.Min(limit, Math.Max(Lending.MinLoan, Math.Floor(limit * 0.25 / 500) * 500));
            amount = Math.Max(Lending.MinLoan, Math.Min(limit, amount));
            Txt.Draw(fb, "YOU CAN BORROW UP TO " + Fmt.Money(limit) + " AT " + Fmt.Pct(apr, false, 2) + " APR", r.X + 12, y, Ink, Fonts.Small);
            y += 11;

            // amount
            double step = amount < 5000 ? 500 : amount < 25000 ? 1000 : 5000;
            Txt.Draw(fb, "AMOUNT", r.X + 12, y + 4, Brown, Fonts.Small);
            if (ui.Button(new RectI(r.X + 52, y, 18, 15), "-", Btn.Normal, amount > Lending.MinLoan, null, null, "loan:less")) amount = Math.Max(Lending.MinLoan, amount - step);
            fb.RoundFill(r.X + 72, y, 84, 15, Pal.White);
            Txt.Center(fb, Fmt.Money(amount), r.X + 114, y + 4, Ink);
            if (ui.Button(new RectI(r.X + 158, y, 18, 15), "+", Btn.Normal, amount < limit, null, null, "loan:more")) amount = Math.Min(limit, amount + step);
            string[] quick = { "25%", "50%", "MAX" };
            double[] frac = { 0.25, 0.5, 1 };
            for (int i = 0; i < 3; i++)
                if (ui.Button(new RectI(r.X + 184 + i * 40, y, 38, 15), quick[i], Btn.Blue, true, null, Fonts.Small, "loan:q" + quick[i]))
                    amount = Math.Max(Lending.MinLoan, Math.Floor(limit * frac[i] / 500) * 500);
            y += 20;

            // term
            Txt.Draw(fb, "TERM", r.X + 12, y + 4, Brown, Fonts.Small);
            for (int i = 0; i < Lending.Terms.Length; i++)
                if (ui.Button(new RectI(r.X + 52 + i * 62, y, 60, 15), Lending.Terms[i] + " MONTHS", i == termIdx ? Btn.Gold : Btn.Normal, true, null, Fonts.Small, "loan:term" + Lending.Terms[i]))
                    termIdx = i;
            y += 21;

            int months = Lending.Terms[termIdx];
            double pay = Lending.Instalment(amount, apr, months), interest = Lending.TotalInterest(amount, apr, months);
            fb.RoundFill(r.X + 12, y, 250, 30, Pal.Hex(0xf2e2c0));
            Txt.Draw(fb, "MONTHLY PAYMENT", r.X + 18, y + 4, Brown, Fonts.Small);
            Txt.Draw(fb, Fmt.Money(pay, true), r.X + 18, y + 13, Ink);
            Txt.Draw(fb, "TOTAL INTEREST", r.X + 108, y + 4, Brown, Fonts.Small);
            Txt.Draw(fb, Fmt.Money(interest, true), r.X + 108, y + 13, Pal.DarkRed);
            Txt.Draw(fb, "FIRST PAYMENT", r.X + 190, y + 4, Brown, Fonts.Small);
            Txt.Draw(fb, Cal.ShortDate(FirstPayment()), r.X + 190, y + 13, Ink, Fonts.Small);
            if (ui.Button(new RectI(r.X + 270, y + 6, 126, 18), "Sign for " + Fmt.MoneyShort(amount), Btn.Gold, true, null, null, "loan:sign"))
                Result(W.TakeLoan(amount, months), "BORROWED " + Fmt.Money(amount) + ". IT'S IN YOUR CHECKING ACCOUNT.");
            y += 36;
        }

        /// <summary>When the first instalment would be due if the loan were signed today.</summary>
        int FirstPayment()
        {
            int d = W.Day + 1;
            while (true) { Cal.MonthDay(d, out _, out int dom); if (dom == 1 && d - W.Day >= Lending.GraceDays) return d; d++; }
        }

        void Manage(Ui ui, RectI r, int y)
        {
            var fb = ui.Fb;
            var l = W.Loan;
            int x0 = r.X + 12, x1 = r.X + 200;
            void Row(string k, string v, uint col) { Txt.Draw(fb, k, x0, y, Brown, Fonts.Small); Txt.Right(fb, v, x1, y, col, Fonts.Small); y += 9; }
            Row("BORROWED", Fmt.Money(l.Principal) + " ON " + Cal.ShortDate(l.StartDay).ToUpperInvariant(), Ink);
            Row("OWED NOW", Fmt.Money(l.Owed, true), Pal.DarkRed);
            Row("  INTEREST SO FAR", Fmt.Money(l.Accrued, true), Ink);
            Row("APR", Fmt.Pct(l.Apr, false, 2), Ink);
            Row("MONTHLY PAYMENT", Fmt.Money(l.Payment, true), Ink);
            Row("PAYMENTS MADE", l.Paid + " OF " + l.Months, Ink);
            int next = W.NextLoanPaymentDay();
            Row("NEXT PAYMENT", Cal.ShortDate(next).ToUpperInvariant() + "  " + Fmt.Money(Math.Min(l.Owed, l.Payment * (1 + l.Missed)), true), Ink);
            if (l.Missed > 0) Row("MISSED IN A ROW", l.Missed.ToString(), Pal.Red);

            int bx = r.X + 214, byy = r.Y + 72;
            Txt.Draw(fb, "PAY EARLY FROM CHECKING", bx, byy, Brown, Fonts.Small);
            Txt.Right(fb, Fmt.MoneyShort(W.Cash), r.Right - 12, byy, Pal.Green, Fonts.Small);
            byy += 10;
            double[] amts = { 1000, 5000 };
            for (int i = 0; i < amts.Length; i++)
                if (ui.Button(new RectI(bx + i * 62, byy, 60, 16), "Pay " + Fmt.MoneyShort(amts[i]), Btn.Blue, W.Cash >= Math.Min(amts[i], l.Owed) && l.Owed > 0, null, Fonts.Small, "loan:pay" + amts[i]))
                    Result(W.RepayLoan(amts[i]), "PAID " + Fmt.MoneyShort(Math.Min(amts[i], l.Owed)) + " OFF YOUR LOAN.");
            byy += 20;
            bool canAll = W.Cash >= l.Owed;
            if (ui.Button(new RectI(bx, byy, 184, 18), canAll ? "Pay it all off (" + Fmt.MoneyShort(l.Owed) + ")" : "Pay " + Fmt.MoneyShort(Math.Max(0, W.Cash)) + " (all your cash)", Btn.Gold, W.Cash > 0.01, null, null, "loan:payall"))
            {
                bool all = W.Cash >= l.Owed;
                Result(W.RepayLoan(l.Owed), all ? "LOAN PAID OFF! YOUR CREDIT SCORE WENT UP." : "PAID WHAT YOU COULD.");
            }
        }
    }
}
