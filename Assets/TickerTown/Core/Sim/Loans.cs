using System;

namespace TickerTown
{
    /// <summary>
    /// A personal loan from Harbor Bank: a fixed APR, interest accruing daily, repaid in equal monthly
    /// instalments collected automatically on the 1st (from checking, then savings). Early repayment
    /// is free.
    /// </summary>
    public sealed class PersonalLoan
    {
        public double Principal;   // amount borrowed
        public double Balance;     // principal still owed (late fees are added here)
        public double Accrued;     // interest built up since the last payment
        public double Apr;
        public double Payment;     // the monthly instalment
        public int Months;         // term
        public int StartDay;
        public int Paid;           // instalments paid
        public int Missed;         // instalments missed in a row

        public double Owed => Balance + Accrued;

        public JNode ToJson() => JNode.NewObj().Set("p", Principal).Set("b", Balance).Set("ac", Accrued).Set("apr", Apr).Set("pay", Payment)
            .Set("m", Months).Set("sd", StartDay).Set("pd", Paid).Set("ms", Missed);

        public static PersonalLoan FromJson(JNode o) => new PersonalLoan
        {
            Principal = o["p"].D(), Balance = o["b"].D(), Accrued = o["ac"].D(), Apr = o["apr"].D(), Payment = o["pay"].D(),
            Months = o["m"].I(12), StartDay = o["sd"].I(), Paid = o["pd"].I(), Missed = o["ms"].I(),
        };
    }

    /// <summary>Loan maths and the bank's lending rules.</summary>
    public static class Lending
    {
        public static readonly int[] Terms = { 6, 12, 24 };
        public const double LateFee = 35, MinLoan = 500, MaxLoan = 150000;
        public const int MinScore = 300, MaxScore = 850, StartScore = 680, Refuse = 560;
        /// <summary>The first instalment is skipped if the loan is younger than this on the 1st.</summary>
        public const int GraceDays = 14;

        /// <summary>The equal monthly payment that clears `principal` at `apr` in `months`.</summary>
        public static double Instalment(double principal, double apr, int months)
        {
            if (months <= 0) return principal;
            double r = apr / 12;
            if (r <= 0) return Math.Round(principal / months, 2);
            return Math.Round(principal * r / (1 - Math.Pow(1 + r, -months)), 2);
        }

        /// <summary>Interest over the whole term if every instalment is paid on time.</summary>
        public static double TotalInterest(double principal, double apr, int months) => Math.Max(0, Instalment(principal, apr, months) * months - principal);

        /// <summary>Rate spread over the central bank rate for a credit score.</summary>
        public static double Spread(int score) => score >= 760 ? 0.03 : score >= 700 ? 0.055 : score >= 640 ? 0.09 : 0.14;

        public static string Band(int score) => score >= 760 ? "EXCELLENT" : score >= 700 ? "GOOD" : score >= 640 ? "FAIR" : score >= 580 ? "POOR" : "VERY POOR";

        public static uint BandColor(int score) => score >= 760 ? Pal.Lime : score >= 700 ? Pal.Green : score >= 640 ? Pal.Gold : score >= 580 ? Pal.Orange : Pal.Red;
    }
}
