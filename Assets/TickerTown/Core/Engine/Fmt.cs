using System;
using System.Globalization;

namespace TickerTown
{
    /// <summary>Number formatting helpers (culture-invariant).</summary>
    public static class Fmt
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Money(double v, bool cents = false)
        {
            string sign = v < 0 ? "-" : "";
            v = Math.Abs(v);
            return sign + "$" + v.ToString(cents ? "#,##0.00" : "#,##0", Inv);
        }

        /// <summary>Compact money: $950, $12.4K, $3.21M, $1.05B.</summary>
        public static string MoneyShort(double v)
        {
            string sign = v < 0 ? "-" : "";
            double a = Math.Abs(v);
            if (a >= 1e9) return sign + "$" + (a / 1e9).ToString("0.00", Inv) + "B";
            if (a >= 1e6) return sign + "$" + (a / 1e6).ToString(a >= 1e8 ? "0" : "0.00", Inv) + "M";
            if (a >= 1e4) return sign + "$" + (a / 1e3).ToString("0.0", Inv) + "K";
            return sign + "$" + a.ToString("#,##0", Inv);
        }

        public static string Price(double v)
        {
            if (v < 1) return "$" + v.ToString("0.000", Inv);
            return "$" + v.ToString("#,##0.00", Inv);
        }

        public static string PriceBare(double v) => v < 1 ? v.ToString("0.000", Inv) : v.ToString("#,##0.00", Inv);

        public static string Pct(double frac, bool sign = true, int decimals = 2)
        {
            string f = decimals == 0 ? "0" : "0." + new string('0', decimals);
            string s = (frac * 100).ToString(f, Inv) + "%";
            if (sign && frac > 0) s = "+" + s;
            return s;
        }

        public static string Int(long v) => v.ToString("#,##0", Inv);

        public static string Compact(double v)
        {
            double a = Math.Abs(v);
            if (a >= 1e9) return (v / 1e9).ToString("0.0", Inv) + "B";
            if (a >= 1e6) return (v / 1e6).ToString("0.0", Inv) + "M";
            if (a >= 1e3) return (v / 1e3).ToString("0.0", Inv) + "K";
            return v.ToString("0", Inv);
        }

        public static string F(double v, string fmt) => v.ToString(fmt, Inv);
    }
}
