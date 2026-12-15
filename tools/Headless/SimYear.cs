using System;
using System.Collections.Generic;
using System.Linq;

namespace TickerTown.Headless
{
    /// <summary>Runs the world for a full story year with no player input and reports market statistics.</summary>
    public static class SimYear
    {
        public static bool Run(ulong seed, bool verbose)
        {
            var w = World.NewGame("Sim", seed);
            var start = new Dictionary<string, double>();
            var min = new Dictionary<string, double>();
            var max = new Dictionary<string, double>();
            foreach (var s in w.Market.Stocks) { start[s.Ticker] = s.Price; min[s.Ticker] = s.Price; max[s.Ticker] = s.Price; }
            double main0 = w.Market.MainIndex, ven0 = w.Market.VentureIndex;
            var regimeDays = new int[5];
            long end = (long)Story.D(12, 31) * Cal.DayMin + 23 * 60;
            int lastDay = -1;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (w.Time < end)
            {
                w.Advance(60);
                foreach (var s in w.Market.Stocks)
                {
                    if (!min.ContainsKey(s.Ticker)) { start[s.Ticker] = s.Price; min[s.Ticker] = s.Price; max[s.Ticker] = s.Price; }
                    min[s.Ticker] = Math.Min(min[s.Ticker], s.Price);
                    max[s.Ticker] = Math.Max(max[s.Ticker], s.Price);
                }
                if (w.Day != lastDay) { lastDay = w.Day; if (Cal.IsTradingDay(w.Day)) regimeDays[w.Market.RegimeId]++; }
                w.Toasts.Clear(); w.SfxQueue.Clear();
            }
            sw.Stop();
            bool ok = true;
            Console.WriteLine($"seed {seed}: simulated a year in {sw.ElapsedMilliseconds} ms");
            Console.WriteLine($"  MAIN index {main0:0} -> {w.Market.MainIndex:0} ({w.Market.MainIndex / main0 - 1:P1}), VENTURE {ven0:0} -> {w.Market.VentureIndex:0} ({w.Market.VentureIndex / ven0 - 1:P1})");
            Console.WriteLine($"  regime days: bull {regimeDays[0]} steady {regimeDays[1]} choppy {regimeDays[2]} bear {regimeDays[3]} crash {regimeDays[4]}");
            foreach (var s in w.Market.Stocks)
            {
                double ret = s.Price / start[s.Ticker] - 1;
                var closes = s.Daily.Where(b => b.Day >= Cal.StartDay).Select(b => (double)b.C).ToList();
                double vol = 0;
                for (int i = 1; i < closes.Count; i++) { double r = Math.Log(closes[i] / closes[i - 1]); vol += r * r; }
                vol = Math.Sqrt(vol / Math.Max(1, closes.Count - 1) * 252);
                if (verbose)
                    Console.WriteLine($"  {s.Ticker,-5} {s.Board,-7} {start[s.Ticker],8:0.00} -> {s.Price,8:0.00} ({ret,7:P0})  range {min[s.Ticker]:0.00}-{max[s.Ticker]:0.00}  vol {vol:P0}{(s.Delisted ? " DELISTED" : "")}");
                if (double.IsNaN(s.Price) || s.Price <= 0) { Console.WriteLine("  !! invalid price for " + s.Ticker); ok = false; }
                if (!s.Delisted && (ret > 12 || ret < -0.97)) { Console.WriteLine("  !! extreme move for " + s.Ticker); ok = false; }
            }
            Console.WriteLine($"  news items: {w.News.Count}, flags: {string.Join(",", w.Flags.OrderBy(x => x))}");
            var ev = w.Events;
            Console.WriteLine($"  events: IPOs filed {ev.Ipos.Count} (listed {ev.Ipos.Count(i => i.Status == "listed")}, withdrawn {ev.Ipos.Count(i => i.Status == "withdrawn")}), deals {ev.Deals.Count} (closed {ev.Deals.Count(d => d.Status == "closed")}, collapsed {ev.Deals.Count(d => d.Status == "collapsed")}), rate {ev.Rate:P2}, listed stocks {w.Market.Stocks.Count(s => !s.Delisted)}");
            Console.WriteLine("  news by category: " + string.Join(", ", w.News.GroupBy(n => n.Category).Select(g => g.Key + " " + g.Count())));
            foreach (var n in w.News.Where(n => n.Category != NewsCat.Company && n.Category != NewsCat.Market).Take(18)) Console.WriteLine("    [" + n.Category + "] " + Cal.ShortDate(Cal.Day(n.Time)) + " " + n.Text);
            Console.WriteLine($"  story events done: {w.Done.Count}, pending cards: {string.Join(",", w.PendingCards)}");
            return ok;
        }
    }
}
