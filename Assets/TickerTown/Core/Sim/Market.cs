using System;
using System.Collections.Generic;
using System.Linq;

namespace TickerTown
{
    public enum Board { Main, Venture }
    public enum Sector { Tech, Biotech, Energy, Food, Retail, Media, Finance, Transport }

    public struct Bar
    {
        public int Day;
        public float O, H, L, C;
        public long V;
    }

    public sealed class Regime
    {
        public string Name;
        public double Drift, Vol;
        public Regime(string n, double d, double v) { Name = n; Drift = d; Vol = v; }

        public static readonly Regime[] All =
        {
            new Regime("Bull", 0.30, 0.12),
            new Regime("Steady", 0.10, 0.14),
            new Regime("Choppy", 0.00, 0.24),
            new Regime("Bear", -0.28, 0.25),
            new Regime("Crash", -2.2, 0.50),
        };
        public const int Bull = 0, Steady = 1, Choppy = 2, Bear = 3, Crash = 4;
    }

    public sealed class Stock
    {
        // --- static-ish description ---
        public string Ticker, Name, Ceo, CeoChar, Blurb;
        public Sector Sector;
        public Board Board;
        public long Shares;
        public double Beta, Vol, Growth, FairVol, DivYield, JumpRate;
        public bool Profitable = true;
        public int EarningsOffset;
        public bool IsPlayerCompany;

        // --- dynamic state ---
        public double Price, PrevClose, Open, High, Low;
        public double Fair;          // intrinsic value per share
        public double Sentiment;     // log premium over fair value; decays
        public double PendingGap;    // log move applied at next open
        public double QuarterBias;   // hidden: sign/size of the next earnings surprise
        public double LastSurprise;
        public int NextEarningsDay = -1;
        public int LastEarningsDay = -1;
        public long VolumeToday;
        public double AvgVolume;     // shares/day
        public bool Delisted, Halted;
        public int Rating;           // analyst rating -2..+2
        public string[] Products = new string[0];
        public double OfferPrice;    // pending takeover price (pins the stock near it)
        public string OfferBy;
        public int LowDays;          // consecutive closes under $0.25 (bankruptcy risk)
        public int ListedDay = -1;   // day of IPO for companies that listed during play
        public List<Bar> Daily = new List<Bar>();
        public float[] Intraday = new float[78];
        public int IntradayCount;

        public double MarketCap => Price * Shares;
        public double Change => PrevClose > 0 ? Price / PrevClose - 1 : 0;
        public double DailyVol => Math.Sqrt(Vol * Vol + Beta * Beta * 0.15 * 0.15) / Math.Sqrt(252);
        public double SectorPE => Market.SectorPE(Sector);
        public double EpsAnnual => Profitable ? Fair / SectorPE : -Fair * 0.04;
        public double PE => Profitable && EpsAnnual > 0 ? Price / EpsAnnual : 0;

        public static string SectorName(Sector s)
        {
            switch (s)
            {
                case Sector.Tech: return "Technology";
                case Sector.Biotech: return "Biotech";
                case Sector.Energy: return "Energy";
                case Sector.Food: return "Food & Bev";
                case Sector.Retail: return "Retail";
                case Sector.Media: return "Media";
                case Sector.Finance: return "Finance";
                default: return "Transport";
            }
        }

        public JNode ToJson()
        {
            var o = JNode.NewObj();
            o.Set("t", Ticker).Set("n", Name).Set("ceo", Ceo).Set("cc", CeoChar).Set("bl", Blurb)
             .Set("sec", (int)Sector).Set("brd", (int)Board).Set("sh", Shares)
             .Set("beta", Beta).Set("vol", Vol).Set("g", Growth).Set("fv", FairVol).Set("div", DivYield).Set("jr", JumpRate)
             .Set("prof", Profitable).Set("eo", EarningsOffset).Set("pc", IsPlayerCompany)
             .Set("p", Price).Set("pp", PrevClose).Set("o", Open).Set("hi", High).Set("lo", Low)
             .Set("fair", Fair).Set("sent", Sentiment).Set("gap", PendingGap).Set("qb", QuarterBias).Set("ls", LastSurprise)
             .Set("ned", NextEarningsDay).Set("led", LastEarningsDay).Set("vt", VolumeToday).Set("av", AvgVolume)
             .Set("dl", Delisted).Set("ht", Halted).Set("rt", Rating).Set("ic", IntradayCount)
             .Set("prod", JNode.Strings(Products)).Set("ofp", OfferPrice).Set("ofb", OfferBy).Set("lowd", LowDays).Set("lst", ListedDay);
            var intra = JNode.NewArr();
            for (int i = 0; i < IntradayCount; i++) intra.Add(JNode.Of(Math.Round(Intraday[i], 4)));
            o.Set("intra", intra);
            var bars = JNode.NewArr();
            foreach (var b in Daily)
            {
                var a = JNode.NewArr();
                a.Add(JNode.Of(b.Day)).Add(JNode.Of(Math.Round(b.O, 4))).Add(JNode.Of(Math.Round(b.H, 4)))
                 .Add(JNode.Of(Math.Round(b.L, 4))).Add(JNode.Of(Math.Round(b.C, 4))).Add(JNode.Of(b.V));
                bars.Add(a);
            }
            o.Set("bars", bars);
            return o;
        }

        public static Stock FromJson(JNode o)
        {
            var s = new Stock
            {
                Ticker = o["t"].S(), Name = o["n"].S(), Ceo = o["ceo"].S(), CeoChar = o["cc"].S(), Blurb = o["bl"].S(""),
                Sector = (Sector)o["sec"].I(), Board = (Board)o["brd"].I(), Shares = o["sh"].L(),
                Beta = o["beta"].D(), Vol = o["vol"].D(), Growth = o["g"].D(), FairVol = o["fv"].D(), DivYield = o["div"].D(), JumpRate = o["jr"].D(),
                Profitable = o["prof"].B(true), EarningsOffset = o["eo"].I(), IsPlayerCompany = o["pc"].B(),
                Price = o["p"].D(), PrevClose = o["pp"].D(), Open = o["o"].D(), High = o["hi"].D(), Low = o["lo"].D(),
                Fair = o["fair"].D(), Sentiment = o["sent"].D(), PendingGap = o["gap"].D(), QuarterBias = o["qb"].D(), LastSurprise = o["ls"].D(),
                NextEarningsDay = o["ned"].I(-1), LastEarningsDay = o["led"].I(-1), VolumeToday = o["vt"].L(), AvgVolume = o["av"].D(),
                Delisted = o["dl"].B(), Halted = o["ht"].B(), Rating = o["rt"].I(), IntradayCount = o["ic"].I(),
                Products = o["prod"].StrList().ToArray(), OfferPrice = o["ofp"].D(), OfferBy = o["ofb"].S(), LowDays = o["lowd"].I(), ListedDay = o["lst"].I(-1)
            };
            int k = 0;
            foreach (var v in o["intra"].Items()) if (k < s.Intraday.Length) s.Intraday[k++] = (float)v.D();
            s.IntradayCount = Math.Min(s.IntradayCount, k);
            foreach (var a in o["bars"].Items())
                s.Daily.Add(new Bar { Day = a[0].I(), O = (float)a[1].D(), H = (float)a[2].D(), L = (float)a[3].D(), C = (float)a[4].D(), V = a[5].L() });
            return s;
        }
    }

    /// <summary>The simulated exchanges: price process, regimes, earnings, dividends and indices.</summary>
    public sealed class Market
    {
        public readonly List<Stock> Stocks = new List<Stock>();
        readonly Dictionary<string, Stock> byTicker = new Dictionary<string, Stock>();
        public int RegimeId = Regime.Steady;
        public int ForcedRegimeDays;
        public double MainDivisor = 1, VentureDivisor = 1;
        public List<float> MainIndexHist = new List<float>();
        public List<float> VentureIndexHist = new List<float>();
        public double MainPrevClose, VenturePrevClose;

        const double MinuteDt = 1.0 / (252 * 390);
        const double Kappa = 7.0;          // mean reversion speed toward fair*exp(sentiment), per year
        const double SentimentHalfLife = 18; // trading days
        public const double Commission = 4.95;

        public Regime Regime => Regime.All[RegimeId];

        public static double SectorPE(Sector s)
        {
            switch (s)
            {
                case Sector.Tech: return 30;
                case Sector.Biotech: return 26;
                case Sector.Energy: return 11;
                case Sector.Food: return 18;
                case Sector.Retail: return 16;
                case Sector.Media: return 20;
                case Sector.Finance: return 12;
                default: return 14;
            }
        }

        public Stock Get(string ticker)
        {
            if (ticker == null) return null;
            byTicker.TryGetValue(ticker, out var s);
            return s;
        }

        public void Add(Stock s) { Stocks.Add(s); byTicker[s.Ticker] = s; }

        /// <summary>Runs a change to the listed set while keeping both index levels continuous.</summary>
        public void Reindex(Action change)
        {
            double main = MainIndex, ven = VentureIndex;
            change();
            double rm = RawIndex(Board.Main), rv = RawIndex(Board.Venture);
            if (main > 0 && rm > 0) MainDivisor = rm / main;
            if (ven > 0 && rv > 0) VentureDivisor = rv / ven;
        }

        /// <summary>Adds a newly listed company during play.</summary>
        public void AddListing(Stock s) => Reindex(() => Add(s));

        /// <summary>Splits a stock N-for-1: price-like values divide, share counts multiply.</summary>
        public void Split(Stock s, int ratio)
        {
            float rf = ratio;
            s.Price /= ratio; s.PrevClose /= ratio; s.Open /= ratio; s.High /= ratio; s.Low /= ratio; s.Fair /= ratio;
            s.Shares *= ratio; s.AvgVolume *= ratio; s.VolumeToday *= ratio;
            for (int i = 0; i < s.Daily.Count; i++)
            {
                var b = s.Daily[i];
                b.O /= rf; b.H /= rf; b.L /= rf; b.C /= rf; b.V *= ratio;
                s.Daily[i] = b;
            }
            for (int i = 0; i < s.IntradayCount; i++) s.Intraday[i] /= rf;
        }

        public IEnumerable<Stock> OnBoard(Board b)
        {
            foreach (var s in Stocks) if (s.Board == b && !s.Delisted) yield return s;
        }

        // ---------------- indices ----------------

        double RawIndex(Board b)
        {
            double sum = 0;
            foreach (var s in Stocks) if (s.Board == b && !s.IsPlayerCompany && !s.Delisted) sum += s.Price * s.Shares;
            return sum;
        }

        public double MainIndex => RawIndex(Board.Main) / MainDivisor;
        public double VentureIndex => RawIndex(Board.Venture) / VentureDivisor;

        public void CalibrateIndices()
        {
            MainDivisor = RawIndex(Board.Main) / 1000.0;
            VentureDivisor = RawIndex(Board.Venture) / 250.0;
            if (MainDivisor <= 0) MainDivisor = 1;
            if (VentureDivisor <= 0) VentureDivisor = 1;
        }

        // ---------------- setup ----------------

        public void Init(Rng rng)
        {
            Stocks.Clear(); byTicker.Clear();
            foreach (var def in Companies.All) Add(Companies.Create(def));
            // Generate ~7 months of pre-history so charts have data on day one.
            int startDay = Cal.StartDay - 200;
            foreach (var s in Stocks)
            {
                // Start the history somewhere around today's price so it ends near the configured price.
                s.Price = s.Fair * Math.Exp(rng.Gauss() * 0.15 - s.Growth * 0.5);
                s.Fair = s.Price * Math.Exp(rng.Gauss() * 0.05);
                s.PrevClose = s.Price;
            }
            CalibrateIndices();
            for (int day = startDay; day < Cal.StartDay; day++)
            {
                if (!Cal.IsTradingDay(day)) continue;
                SimulateCoarseDay(rng, day);
            }
            // Re-anchor history so that the final close matches each company's intended starting price.
            foreach (var s in Stocks)
            {
                var def = Companies.Find(s.Ticker);
                double k = def.Price / s.Price;
                for (int i = 0; i < s.Daily.Count; i++)
                {
                    var b = s.Daily[i];
                    b.O = (float)(b.O * k); b.H = (float)(b.H * k); b.L = (float)(b.L * k); b.C = (float)(b.C * k);
                    s.Daily[i] = b;
                }
                s.Price = def.Price; s.PrevClose = def.Price; s.Open = def.Price; s.High = def.Price; s.Low = def.Price;
                s.Fair = def.Price * Math.Exp(rng.Gauss() * 0.08);
                s.Sentiment = Math.Log(def.Price / s.Fair) * 0.6;
                s.IntradayCount = 0;
                s.VolumeToday = 0;
            }
            MainIndexHist.Clear(); VentureIndexHist.Clear();
            // Rebuild index history from bars.
            CalibrateIndices();
            var days = new List<int>();
            foreach (var b in Stocks[0].Daily) days.Add(b.Day);
            for (int i = 0; i < days.Count; i++)
            {
                double main = 0, ven = 0;
                foreach (var s in Stocks)
                {
                    if (i >= s.Daily.Count) continue;
                    if (s.Board == Board.Main) main += s.Daily[i].C * s.Shares; else ven += s.Daily[i].C * s.Shares;
                }
                MainIndexHist.Add((float)(main / MainDivisor));
                VentureIndexHist.Add((float)(ven / VentureDivisor));
            }
            MainPrevClose = MainIndex; VenturePrevClose = VentureIndex;
            foreach (var s in Stocks) DrawQuarterBias(rng, s);
            ScheduleEarnings(Cal.StartDay);
        }

        void SimulateCoarseDay(Rng rng, int day)
        {
            const int steps = 13;
            double dt = 1.0 / (252 * steps);
            var reg = Regime;
            foreach (var s in Stocks) { s.Open = s.Price; s.High = s.Price; s.Low = s.Price; s.VolumeToday = 0; }
            for (int i = 0; i < steps; i++)
            {
                double m = reg.Drift * dt + reg.Vol * Math.Sqrt(dt) * rng.Gauss();
                foreach (var s in Stocks)
                {
                    double gap = Math.Log(s.Fair) + s.Sentiment - Math.Log(s.Price);
                    double r = s.Beta * m + s.Vol * Math.Sqrt(dt) * rng.Gauss() + Kappa * gap * dt;
                    s.Price = Math.Max(0.02, s.Price * Math.Exp(r));
                    if (s.Price > s.High) s.High = s.Price;
                    if (s.Price < s.Low) s.Low = s.Price;
                }
            }
            foreach (var s in Stocks)
            {
                long v = (long)(s.AvgVolume * (0.6 + rng.Next() * 0.8));
                s.Daily.Add(new Bar { Day = day, O = (float)s.Open, H = (float)s.High, L = (float)s.Low, C = (float)s.Price, V = v });
                s.PrevClose = s.Price;
                s.Fair *= Math.Exp(s.Growth / 252 + s.FairVol * Math.Sqrt(1.0 / 252) * rng.Gauss());
                s.Sentiment *= Math.Pow(0.5, 1.0 / SentimentHalfLife);
            }
            StepRegime(rng);
        }

        // ---------------- live simulation ----------------

        readonly double[] sectorShock = new double[8];

        /// <summary>One market minute during the session.</summary>
        public void TickMinute(Rng rng, int minuteOfSession)
        {
            double sq = Math.Sqrt(MinuteDt);
            var reg = Regime;
            double m = reg.Drift * MinuteDt + reg.Vol * sq * rng.Gauss();
            for (int i = 0; i < sectorShock.Length; i++) sectorShock[i] = 0.06 * sq * rng.Gauss();
            int slot = Math.Min(77, minuteOfSession / 5);
            foreach (var s in Stocks)
            {
                if (s.Delisted || s.Halted) continue;
                double gap = Math.Log(s.Fair) + s.Sentiment - Math.Log(s.Price);
                double r = s.Beta * m + sectorShock[(int)s.Sector] + s.Vol * sq * rng.Gauss() + Kappa * gap * MinuteDt;
                if (s.OfferPrice > 0)
                {
                    // under a takeover offer the stock trades just below the offer price (merger arbitrage)
                    r = 0.04 * sq * rng.Gauss() + 0.004 * (Math.Log(s.OfferPrice * 0.975) - Math.Log(s.Price));
                }
                else if (s.JumpRate > 0 && rng.Chance(s.JumpRate * MinuteDt))
                {
                    double j = rng.Gauss() * (s.Board == Board.Venture ? 0.07 : 0.025);
                    r += j;
                    s.Sentiment += j * 0.7;
                }
                // Keep the minute move bounded (circuit breaker).
                r = Math.Max(-0.08, Math.Min(0.08, r));
                s.Price = Math.Max(0.01, s.Price * Math.Exp(r));
                if (s.Price > s.High) s.High = s.Price;
                if (s.Price < s.Low) s.Low = s.Price;
                double baseVol = s.AvgVolume / 390.0;
                s.VolumeToday += (long)(baseVol * (0.4 + rng.Next() * 1.2) * (1 + 40 * Math.Abs(r)));
                s.Intraday[slot] = (float)s.Price;
                s.IntradayCount = Math.Max(s.IntradayCount, slot + 1);
            }
        }

        /// <summary>Called at 09:30 on trading days: applies overnight gaps and resets the session.</summary>
        public void OpenSession()
        {
            MainPrevClose = MainIndex; VenturePrevClose = VentureIndex;
            foreach (var s in Stocks)
            {
                if (s.Delisted) continue;
                s.PrevClose = s.Price;
                if (s.PendingGap != 0)
                {
                    s.Price = Math.Max(0.01, s.Price * Math.Exp(s.PendingGap));
                    s.PendingGap = 0;
                }
                s.Open = s.Price; s.High = s.Price; s.Low = s.Price;
                s.VolumeToday = 0;
                s.IntradayCount = 1;
                s.Intraday[0] = (float)s.Price;
            }
        }

        /// <summary>Called at 16:00: records daily bars and index history.</summary>
        public void CloseSession(int day)
        {
            foreach (var s in Stocks)
            {
                if (s.Delisted) continue;
                s.LowDays = s.Price < 0.25 ? s.LowDays + 1 : 0;
                s.Daily.Add(new Bar { Day = day, O = (float)s.Open, H = (float)s.High, L = (float)s.Low, C = (float)s.Price, V = s.VolumeToday });
                if (s.Daily.Count > 600) s.Daily.RemoveAt(0);
                s.AvgVolume = s.AvgVolume * 0.9 + Math.Max(s.VolumeToday, 1) * 0.1;
            }
            MainIndexHist.Add((float)MainIndex);
            VentureIndexHist.Add((float)VentureIndex);
        }

        /// <summary>End-of-session bookkeeping on trading days: drifts fair values, decays sentiment, steps the regime.</summary>
        public void DailyUpdate(Rng rng, int day, bool tradingDay)
        {
            if (!tradingDay) return;
            foreach (var s in Stocks)
            {
                if (s.Delisted) continue;
                if (!s.IsPlayerCompany)
                    s.Fair *= Math.Exp(s.Growth / 252 + s.FairVol * Math.Sqrt(1.0 / 252) * rng.Gauss());
                s.Sentiment *= Math.Pow(0.5, 1.0 / SentimentHalfLife);
            }
            StepRegime(rng);
        }

        public event Action<int, int> RegimeChanged; // (old, new)

        void StepRegime(Rng rng)
        {
            if (ForcedRegimeDays > 0)
            {
                ForcedRegimeDays--;
                if (ForcedRegimeDays == 0) SetRegime(RegimeId == Regime.Crash ? Regime.Choppy : Regime.Steady);
                return;
            }
            if (!rng.Chance(0.016)) return;
            // Transition weights favour neighbouring regimes.
            double[] w;
            switch (RegimeId)
            {
                case Regime.Bull: w = new[] { 0, 0.65, 0.25, 0.1 }; break;
                case Regime.Steady: w = new[] { 0.5, 0, 0.3, 0.2 }; break;
                case Regime.Choppy: w = new[] { 0.3, 0.5, 0, 0.2 }; break;
                default: w = new[] { 0.2, 0.5, 0.3, 0 }; break;
            }
            double r = rng.Next(), acc = 0;
            for (int i = 0; i < w.Length; i++)
            {
                acc += w[i];
                if (r < acc) { SetRegime(i); return; }
            }
        }

        public void SetRegime(int id, int forcedDays = 0)
        {
            int old = RegimeId;
            RegimeId = id;
            ForcedRegimeDays = forcedDays;
            if (old != id) RegimeChanged?.Invoke(old, id);
        }

        // ---------------- earnings ----------------

        public static bool IsEarningsMonth(int month) => month % 3 == 0;

        public void DrawQuarterBias(Rng rng, Stock s)
        {
            s.QuarterBias = rng.Gauss() * (s.Board == Board.Venture ? 0.06 : 0.025);
        }

        /// <summary>Schedules this quarter's earnings dates for every stock (called at quarter start).</summary>
        public void ScheduleEarnings(int dayInQuarter)
        {
            int month = Cal.Month(dayInQuarter);
            int qMonth = month - month % 3;
            int year = Cal.Year(dayInQuarter);
            foreach (var s in Stocks)
            {
                int d = Cal.TradingDayOnOrAfter(Cal.DayOf(year, qMonth, Math.Max(2, Math.Min(28, s.EarningsOffset))));
                if (d <= s.LastEarningsDay) d = -1;
                s.NextEarningsDay = d;
            }
        }

        /// <summary>Applies an earnings release. Returns the surprise (positive = beat).</summary>
        public double ReleaseEarnings(Rng rng, Stock s, int day, bool marketOpen)
        {
            double noise = rng.Gauss() * (s.Board == Board.Venture ? 0.05 : 0.015);
            double surprise = s.QuarterBias + noise;
            s.LastSurprise = surprise;
            s.LastEarningsDay = day;
            s.NextEarningsDay = -1;
            double move = surprise * (s.Board == Board.Venture ? 2.3 : 1.8);
            s.Fair *= Math.Exp(surprise * 1.6);
            s.Sentiment += move * 0.3;
            ApplyShock(s, move, marketOpen);
            DrawQuarterBias(rng, s);
            return surprise;
        }

        /// <summary>Moves a stock by a log amount now (if trading) or at the next open.</summary>
        public void ApplyShock(Stock s, double logMove, bool marketOpen)
        {
            if (marketOpen && !s.Halted)
            {
                s.Price = Math.Max(0.01, s.Price * Math.Exp(logMove));
                if (s.Price > s.High) s.High = s.Price;
                if (s.Price < s.Low) s.Low = s.Price;
            }
            else s.PendingGap += logMove;
        }

        /// <summary>A news-driven shock: moves price and shifts sentiment so the move persists for a while.</summary>
        public void NewsShock(Stock s, double logMove, bool marketOpen, double fairShare = 0.3)
        {
            s.Sentiment += logMove * (1 - fairShare);
            s.Fair *= Math.Exp(logMove * fairShare);
            ApplyShock(s, logMove, marketOpen);
        }

        // ---------------- trading helpers ----------------

        /// <summary>Estimated fill price including square-root market impact.</summary>
        public double ImpactPrice(Stock s, long qty, bool buy)
        {
            double frac = Math.Sqrt(Math.Max(0, qty) / Math.Max(1000.0, s.AvgVolume));
            double impact = 0.6 * s.DailyVol * frac;
            return s.Price * (buy ? 1 + impact : 1 - impact);
        }

        /// <summary>Applies the permanent part of an executed order's impact.</summary>
        public void ApplyImpact(Stock s, long qty, bool buy)
        {
            double frac = Math.Sqrt(Math.Max(0, qty) / Math.Max(1000.0, s.AvgVolume));
            double impact = 0.6 * s.DailyVol * frac * 0.6;
            s.Price = Math.Max(0.01, s.Price * Math.Exp(buy ? impact : -impact));
            if (s.Price > s.High) s.High = s.Price;
            if (s.Price < s.Low) s.Low = s.Price;
            s.VolumeToday += qty;
        }

        // ---------------- persistence ----------------

        public JNode ToJson()
        {
            var o = JNode.NewObj();
            o.Set("reg", RegimeId).Set("frd", ForcedRegimeDays).Set("md", MainDivisor).Set("vd", VentureDivisor)
             .Set("mpc", MainPrevClose).Set("vpc", VenturePrevClose);
            var a = JNode.NewArr();
            foreach (var s in Stocks) a.Add(s.ToJson());
            o.Set("stocks", a);
            var mh = JNode.NewArr(); foreach (var v in MainIndexHist) mh.Add(JNode.Of(Math.Round(v, 2)));
            var vh = JNode.NewArr(); foreach (var v in VentureIndexHist) vh.Add(JNode.Of(Math.Round(v, 2)));
            o.Set("mh", mh).Set("vh", vh);
            return o;
        }

        public void FromJson(JNode o)
        {
            Stocks.Clear(); byTicker.Clear();
            RegimeId = o["reg"].I(1); ForcedRegimeDays = o["frd"].I();
            MainDivisor = o["md"].D(1); VentureDivisor = o["vd"].D(1);
            MainPrevClose = o["mpc"].D(); VenturePrevClose = o["vpc"].D();
            foreach (var s in o["stocks"].Items()) Add(Stock.FromJson(s));
            MainIndexHist.Clear(); VentureIndexHist.Clear();
            foreach (var v in o["mh"].Items()) MainIndexHist.Add((float)v.D());
            foreach (var v in o["vh"].Items()) VentureIndexHist.Add((float)v.D());
        }
    }
}
