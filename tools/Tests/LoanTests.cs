using System;
using System.Linq;
using Xunit;

namespace TickerTown.Tests
{
    public class LoanTests
    {
        static World At(int month, int day, ulong seed = 5)
        {
            var w = World.NewGame("Test", seed);
            long t = (long)Story.D(month, day) * Cal.DayMin + 10 * 60;
            if (t > w.Time) w.AdvanceTo(t);
            w.Toasts.Clear();
            return w;
        }

        static void To(World w, int month, int day) => w.AdvanceTo((long)Story.D(month, day) * Cal.DayMin + 10 * 60);

        [Fact]
        public void InstalmentMatchesTheAnnuityFormula()
        {
            Assert.Equal(1066.19, Lending.Instalment(12000, 0.12, 12), 2);
            Assert.Equal(500, Lending.Instalment(6000, 0, 12), 2);
            Assert.Equal(1066.19 * 12 - 12000, Lending.TotalInterest(12000, 0.12, 12), 1);
        }

        [Fact]
        public void BorrowingAddsCashAndAnEqualDebt()
        {
            var w = At(1, 3);
            double cash = w.Cash, nw = w.NetWorth();
            Assert.True(w.LoanLimit() >= 5000);
            Assert.Null(w.TakeLoan(5000, 12));
            Assert.Equal(cash + 5000, w.Cash, 6);
            Assert.Equal(nw, w.NetWorth(), 6);                       // cash in, the same amount owed
            Assert.Contains(w.Ledger, e => e.Desc.Contains("Personal loan") && e.Amount == 5000);
            Assert.NotNull(w.TakeLoan(1000, 12));                     // one loan at a time
            Assert.NotNull(At(1, 3).TakeLoan(1000, 7));               // only 6, 12 or 24 months
            Assert.NotNull(At(1, 3).TakeLoan(100, 12));               // too small
            Assert.NotNull(At(1, 3).TakeLoan(10_000_000, 12));        // over the limit
        }

        [Fact]
        public void PaymentsAreCollectedMonthlyUntilTheLoanIsRepaid()
        {
            var w = At(1, 3);
            w.Cash = 20000;
            int score = w.CreditScore;
            Assert.Null(w.TakeLoan(6000, 6));
            double pay = w.Loan.Payment;
            To(w, 2, 2);
            Assert.Equal(1, w.Loan.Paid);
            Assert.Contains(w.Ledger, e => e.Desc.StartsWith("Loan payment") && Math.Abs(e.Amount + pay) < 0.01);
            Assert.True(w.Loan.Balance < 6000);
            To(w, 7, 2);
            Assert.Null(w.Loan);                                     // six payments made, loan closed
            Assert.True(w.CreditScore > score);
            double paidTotal = -w.Ledger.Where(e => e.Desc.StartsWith("Loan payment")).Sum(e => e.Amount);
            Assert.InRange(paidTotal, 6000, 6000 * 1.06);            // roughly principal + a few % interest
        }

        [Fact]
        public void TheFirstPaymentWaitsForTheGracePeriod()
        {
            var w = At(1, 25);
            Assert.Null(w.TakeLoan(2000, 12));
            int first = w.NextLoanPaymentDay();
            Cal.MonthDay(first, out int m, out int d);
            Assert.Equal(1, d);
            Assert.True(first - w.Day >= Lending.GraceDays);
            To(w, 2, 2);
            Assert.Equal(0, w.Loan.Paid);                            // borrowed on the 25th: nothing due on Feb 1
        }

        [Fact]
        public void PayingEarlyClearsInterestFirstAndCanCloseTheLoan()
        {
            var w = At(1, 3);
            w.Cash = 30000;
            Assert.Null(w.TakeLoan(10000, 24));
            To(w, 1, 20);
            Assert.True(w.Loan.Accrued > 0);
            double accrued = w.Loan.Accrued;
            Assert.Null(w.RepayLoan(1000));
            Assert.Equal(0, w.Loan.Accrued, 6);
            Assert.Equal(10000 - (1000 - accrued), w.Loan.Balance, 4);
            Assert.Null(w.RepayLoan(w.Loan.Owed));
            Assert.Null(w.Loan);
        }

        [Fact]
        public void MissedPaymentsCostFeesAndThreeMeanDefault()
        {
            var w = At(1, 3);
            w.Cash = 1000;
            int score = w.CreditScore;
            Assert.Null(w.TakeLoan(4000, 12));
            w.MoveToSavings(100);                                   // not enough to cover an instalment
            w.Cash = 0;                                             // spent it all
            To(w, 2, 2);
            Assert.Equal(1, w.Loan.Missed);
            Assert.True(w.CreditScore < score);
            Assert.True(w.Loan.Balance > 4000);                      // late fee added
            To(w, 4, 2);
            Assert.Null(w.Loan);                                     // third miss: default
            Assert.Equal(0, w.Savings, 6);                           // savings seized
            Assert.True(w.CreditScore <= score - 120);
            Assert.Equal(0, w.LoanLimit());
            Assert.NotNull(w.TakeLoan(1000, 12));
        }

        [Fact]
        public void BetterCreditAndFriendshipWithSamMeanCheaperLoans()
        {
            var w = At(1, 3);
            w.CreditScore = 620;
            double poor = w.LoanApr();
            w.CreditScore = 780;
            double great = w.LoanApr();
            Assert.True(great < poor);
            w.Chars["sam"].Rel = 70;
            Assert.True(w.LoanApr() < great);
        }

        [Fact]
        public void LoansSurviveSaveAndLoad()
        {
            var w = At(1, 3);
            Assert.Null(w.TakeLoan(3000, 12));
            To(w, 1, 15);
            var back = World.FromJson(JNode.Parse(w.ToJson().ToString()));
            Assert.NotNull(back.Loan);
            Assert.Equal(w.Loan.Owed, back.Loan.Owed, 6);
            Assert.Equal(w.Loan.Payment, back.Loan.Payment, 6);
            Assert.Equal(w.CreditScore, back.CreditScore);
            Assert.Equal(w.NetWorth(), back.NetWorth(), 4);
        }
    }
}
