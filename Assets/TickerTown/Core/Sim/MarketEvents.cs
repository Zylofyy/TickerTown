using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>A multi-stage market story (an IPO, a takeover, a scandal...) in progress.</summary>
    public sealed class MarketEvent
    {
        public int Id;
        public string Kind;
        public int Stage;
        public long Due;
        public string A, B, Topic;
        public double P1, P2, P3;

        public JNode ToJson() => JNode.NewObj().Set("id", Id).Set("k", Kind).Set("st", Stage).Set("due", Due).Set("a", A).Set("b", B)
            .Set("tp", Topic).Set("p1", P1).Set("p2", P2).Set("p3", P3);

        public static MarketEvent FromJson(JNode o) => new MarketEvent
        {
            Id = o["id"].I(), Kind = o["k"].S(), Stage = o["st"].I(), Due = o["due"].L(), A = o["a"].S(), B = o["b"].S(),
            Topic = o["tp"].S(), P1 = o["p1"].D(), P2 = o["p2"].D(), P3 = o["p3"].D()
        };
    }

    /// <summary>An IPO in the pipeline (or already listed), shown on the IPO calendar.</summary>
    public sealed class IpoInfo
    {
        public string Ticker, Name, Ceo, Blurb, Status = "filed"; // filed, listed, withdrawn
        public Sector Sector;
        public Board Board;
        public long Shares;
        public double Lo, Hi, Price, OpenPrice, Hype, Vol, Beta, Growth;
        public bool Profitable;
        public string[] Products = new string[0];
        public int FiledDay, ListDay;

        public JNode ToJson() => JNode.NewObj().Set("t", Ticker).Set("n", Name).Set("ceo", Ceo).Set("bl", Blurb).Set("st", Status)
            .Set("sec", (int)Sector).Set("brd", (int)Board).Set("sh", Shares).Set("lo", Lo).Set("hi", Hi).Set("px", Price).Set("op", OpenPrice)
            .Set("hy", Hype).Set("vol", Vol).Set("beta", Beta).Set("g", Growth).Set("prof", Profitable).Set("prod", JNode.Strings(Products))
            .Set("fd", FiledDay).Set("ld", ListDay);

        public static IpoInfo FromJson(JNode o) => new IpoInfo
        {
            Ticker = o["t"].S(), Name = o["n"].S(), Ceo = o["ceo"].S(), Blurb = o["bl"].S(""), Status = o["st"].S("filed"),
            Sector = (Sector)o["sec"].I(), Board = (Board)o["brd"].I(), Shares = o["sh"].L(), Lo = o["lo"].D(), Hi = o["hi"].D(),
            Price = o["px"].D(), OpenPrice = o["op"].D(), Hype = o["hy"].D(), Vol = o["vol"].D(), Beta = o["beta"].D(), Growth = o["g"].D(),
            Profitable = o["prof"].B(), Products = o["prod"].StrList().ToArray(), FiledDay = o["fd"].I(), ListDay = o["ld"].I()
        };
    }

    public sealed class DealInfo
    {
        public string Acquirer, Target, TargetName, AcquirerName, Status; // rumor, pending, closed, collapsed
        public double Price, Premium;
        public int Announced, CloseDay;

        public JNode ToJson() => JNode.NewObj().Set("a", Acquirer).Set("t", Target).Set("tn", TargetName).Set("an", AcquirerName).Set("st", Status)
            .Set("px", Price).Set("pm", Premium).Set("ad", Announced).Set("cd", CloseDay);

        public static DealInfo FromJson(JNode o) => new DealInfo
        {
            Acquirer = o["a"].S(), Target = o["t"].S(), TargetName = o["tn"].S(), AcquirerName = o["an"].S(), Status = o["st"].S(),
            Price = o["px"].D(), Premium = o["pm"].D(), Announced = o["ad"].I(), CloseDay = o["cd"].I()
        };
    }

    /// <summary>
    /// Generates the living market: IPO filings and listings, takeovers, controversies, demand shifts,
    /// partnerships, CEO changes, profit warnings, buybacks, splits, share sales, bankruptcies and
    /// central-bank decisions. Each story unfolds over days and moves prices and fundamentals.
    /// </summary>
    public sealed class EventDirector
    {
        public List<MarketEvent> Active = new List<MarketEvent>();
        public List<IpoInfo> Ipos = new List<IpoInfo>();
        public List<DealInfo> Deals = new List<DealInfo>();
        public int NextId = 1, PoolIndex, GenCount;
        public double Rate = 0.035;        // central bank policy rate
        public Dictionary<string, int> Recent = new Dictionary<string, int>(); // ticker -> day of its last story
        public int LastRateDecision;       // -1 cut, 0 hold, +1 hike

        public double SavingsApy => Math.Max(0.005, Rate - 0.01);

        /// <summary>The next central bank meeting (2nd Wednesday of a month) on or after a day.</summary>
        public static int NextRateDay(int day)
        {
            for (int d = day; d < day + 70; d++)
            {
                Cal.MonthDay(d, out _, out int dom);
                if (Cal.Weekday(d) == 3 && dom >= 8 && dom <= 14 && Cal.IsTradingDay(d)) return d;
            }
            return -1;
        }

        /// <summary>The next jobs report (1st Friday of a month) on or after a day.</summary>
        public static int NextJobsDay(int day)
        {
            for (int d = day; d < day + 70; d++)
            {
                Cal.MonthDay(d, out _, out int dom);
                if (Cal.Weekday(d) == 5 && dom <= 7 && Cal.IsTradingDay(d)) return d;
            }
            return -1;
        }

        // ------------------------------------------------------------------ helpers

        static bool StoryLocked(World w, Stock s)
        {
            if (s.IsPlayerCompany) return true;
            switch (s.Ticker)
            {
                case "NMBS": case "OKFD": case "PTLX": case "HLXG": case "PXPG": return true;
                case "GLDE": return !w.HasFlag("glde_crashed");
            }
            return false;
        }

        bool Busy(string ticker)
        {
            foreach (var e in Active) if (e.A == ticker || e.B == ticker) return true;
            return false;
        }

        int Count(string kind)
        {
            int n = 0;
            foreach (var e in Active) if (e.Kind == kind) n++;
            return n;
        }

        static int TradingDaysAhead(int day, int n)
        {
            for (int i = 0; i < n; i++) day = Cal.NextTradingDay(day);
            return day;
        }

        /// <summary>A plausible release time on a day: pre-market, intraday or after the close.</summary>
        static long ReleaseTime(Rng r, int day)
        {
            int[] slots = { 8 * 60, 8 * 60 + 30, 10 * 60 + r.Range(0, 300), 16 * 60 + 15 };
            int m = Cal.IsTradingDay(day) ? slots[r.Range(0, slots.Length)] : 9 * 60 + r.Range(0, 480);
            return (long)day * Cal.DayMin + m;
        }

        List<Stock> Eligible(World w, Func<Stock, bool> extra, bool allowLocked = false)
        {
            var l = new List<Stock>();
            foreach (var s in w.Market.Stocks)
            {
                if (s.Delisted || s.IsPlayerCompany || s.OfferPrice > 0 || Busy(s.Ticker)) continue;
                if (!allowLocked && StoryLocked(w, s)) continue;
                if (s.ListedDay >= 0 && w.Day - s.ListedDay < 10) continue;
                if (Recent.TryGetValue(s.Ticker, out int last) && w.Day - last < 20) continue;
                if (extra == null || extra(s)) l.Add(s);
            }
            return l;
        }

        MarketEvent Start(string kind, long due, string a = null, string b = null)
        {
            var e = new MarketEvent { Id = NextId++, Kind = kind, Due = due, A = a, B = b };
            Active.Add(e);
            return e;
        }

        static string Words(double hype) => hype > 70 ? "red hot" : hype > 50 ? "strong" : hype > 35 ? "steady" : "lukewarm";

        static double Move(Rng r, double lo, double hi) => lo + r.Next() * (hi - lo);

        // ------------------------------------------------------------------ daily scheduling

        /// <summary>Called at 06:00 every day: may start new stories.</summary>
        public void Daily(World w)
        {
            var r = w.Rng;
            int day = w.Day;
            bool weekday = !Cal.IsWeekend(day);

            // Macro calendar: central bank on the 2nd Wednesday, jobs report on the 1st Friday.
            Cal.MonthDay(day, out int month, out int dom);
            if (Cal.Weekday(day) == 3 && dom >= 8 && dom <= 14 && Cal.IsTradingDay(day)) Start("rates", (long)day * Cal.DayMin + 14 * 60);
            if (Cal.Weekday(day) == 5 && dom <= 7 && Cal.IsTradingDay(day)) Start("jobs", (long)day * Cal.DayMin + 8 * 60 + 30);

            if (!weekday || day < Cal.StartDay + 4) return;

            if (Count("ipo") < 2 && r.Chance(0.035)) Start("ipo", ReleaseTime(r, day));
            if (Count("mna") < 1 && r.Chance(0.022)) Start("mna", ReleaseTime(r, day));
            if (Count("scandal") < 2 && r.Chance(0.04)) Start("scandal", ReleaseTime(r, day));
            if (r.Chance(0.06)) Start("demand", ReleaseTime(r, day));
            if (r.Chance(0.025)) Start("partner", ReleaseTime(r, day));
            if (r.Chance(0.012)) Start("ceo", ReleaseTime(r, day));
            if (r.Chance(0.02)) Start("warning", ReleaseTime(r, day));
            if (r.Chance(0.02)) Start("buyback", ReleaseTime(r, day));
            if (r.Chance(0.012)) Start("dividend", ReleaseTime(r, day));
            if (r.Chance(0.012)) Start("secondary", ReleaseTime(r, day));

            foreach (var s in w.Market.Stocks)
            {
                if (s.Delisted || Busy(s.Ticker) || s.IsPlayerCompany) continue;
                if (s.Price > 110 && r.Chance(0.12)) { Start("split", ReleaseTime(r, day), s.Ticker); break; }
                if (s.Board == Board.Venture && s.LowDays >= 6 && !StoryLocked(w, s)) { Start("bankrupt", ReleaseTime(r, day), null, s.Ticker); break; }
            }
        }

        /// <summary>Called every in-game minute: advances any story whose next beat is due.</summary>
        public void Minute(World w)
        {
            if (Active.Count == 0) return;
            for (int i = 0; i < Active.Count; i++)
            {
                var e = Active[i];
                if (e.Due > w.Time) continue;
                bool keep;
                try { keep = Step(w, e); }
                catch (Exception) { keep = false; } // never let a bad story break the simulation
                if (!keep) { Active.RemoveAt(i); i--; }
            }
        }

        bool Step(World w, MarketEvent e)
        {
            switch (e.Kind)
            {
                case "ipo": return Ipo(w, e);
                case "mna": return Mna(w, e);
                case "scandal": return Scandal(w, e);
                case "demand": return Demand(w, e);
                case "partner": return Partner(w, e);
                case "ceo": return Ceo(w, e);
                case "warning": return Warning(w, e);
                case "buyback": return Buyback(w, e);
                case "dividend": return Dividend(w, e);
                case "split": return Split(w, e);
                case "secondary": return Secondary(w, e);
                case "bankrupt": return Bankrupt(w, e);
                case "rates": return Rates(w, e);
                case "jobs": return Jobs(w, e);
            }
            return false;
        }

        void Shock(World w, Stock s, double move, double fairShare = 0.3) => w.Market.NewsShock(s, move, w.MarketOpenNow(), fairShare);

        // ------------------------------------------------------------------ IPOs

        public IpoInfo FindIpo(string ticker)
        {
            foreach (var i in Ipos) if (i.Ticker == ticker) return i;
            return null;
        }

        IpoInfo NextPrivate(World w)
        {
            var r = w.Rng;
            PrivateCompanyDef d = null;
            while (PoolIndex < MarketContent.IpoPool.Count)
            {
                d = MarketContent.IpoPool[PoolIndex++];
                if (w.Market.Get(d.Ticker) == null) break;
                d = null;
            }
            var info = new IpoInfo();
            if (d != null)
            {
                info.Ticker = d.Ticker; info.Name = d.Name; info.Ceo = d.Ceo; info.Blurb = d.Blurb; info.Sector = d.Sector; info.Board = d.Board;
                info.Shares = d.Shares; info.Price = d.Price; info.Vol = d.Vol; info.Beta = d.Beta; info.Growth = d.Growth; info.Profitable = d.Profitable;
                info.Products = d.Products;
            }
            else
            {
                // Procedurally generated company for later years.
                var sec = (Sector)r.Range(0, 8);
                string name = r.Pick(MarketContent.NamePrefix) + " " + r.Pick(MarketContent.NameSuffix[sec]);
                info.Name = name;
                info.Ticker = World.MakeTicker(name, w.Market);
                if (FindIpo(info.Ticker) != null) info.Ticker = info.Ticker.Substring(0, 3) + (char)('A' + GenCount % 26);
                info.Ceo = r.Pick(MarketContent.CeoNames);
                info.Sector = sec;
                info.Board = r.Chance(0.3) ? Board.Main : Board.Venture;
                info.Shares = info.Board == Board.Main ? 3_000_000 : 2_000_000;
                info.Price = info.Board == Board.Main ? 15 + r.Next() * 25 : 3 + r.Next() * 9;
                info.Vol = info.Board == Board.Main ? 0.3 : 0.6;
                info.Beta = 0.8 + r.Next() * 0.6;
                info.Growth = 0.05 + r.Next() * 0.12;
                info.Profitable = r.Chance(0.6);
                info.Products = new[] { r.Pick(MarketContent.SectorProducts[sec]) };
                info.Blurb = "A local " + Stock.SectorName(sec).ToLowerInvariant() + " company known for its " + info.Products[0] + ".";
                GenCount++;
            }
            info.Price = Math.Round(info.Price * Math.Exp(r.Gauss() * 0.08), 2);
            info.Lo = Math.Round(info.Price * 0.9, 2);
            info.Hi = Math.Round(info.Price * 1.1, 2);
            info.Hype = 25 + r.Next() * 60;
            return info;
        }

        bool Ipo(World w, MarketEvent e)
        {
            var r = w.Rng;
            int day = w.Day;
            if (e.Stage == 0)
            {
                var info = NextPrivate(w);
                info.FiledDay = day;
                info.ListDay = TradingDaysAhead(day, 8 + r.Range(0, 5));
                Ipos.Add(info);
                e.A = info.Ticker;
                w.PostNews(info.Name + " files for an IPO on the " + (info.Board == Board.Main ? "MAIN" : "VENTURE") + " board", info.Ticker, 1, true, NewsCat.Ipo,
                    info.Blurb + " The company plans to list as " + info.Ticker + " on " + Cal.DateStr(info.ListDay) + ", pricing shares between " + Fmt.Price(info.Lo) + " and " + Fmt.Price(info.Hi)
                    + ". Early investor interest is said to be " + Words(info.Hype) + ". You can request shares at the IPO price on TickerTrade before listing day.");
                e.Stage = 1;
                e.Due = (long)TradingDaysAhead(day, 4 + r.Range(0, 2)) * Cal.DayMin + 8 * 60 + r.Range(0, 300);
                return true;
            }
            var ipo = FindIpo(e.A);
            if (ipo == null) return false;
            if (e.Stage == 1)
            {
                double regime = w.Market.RegimeId == Regime.Bull ? 12 : w.Market.RegimeId == Regime.Bear ? -15 : w.Market.RegimeId == Regime.Crash ? -30 : 0;
                ipo.Hype = Math.Max(5, Math.Min(98, ipo.Hype + regime + r.Gauss() * 10));
                if (ipo.Hype < 22 && r.Chance(0.5))
                {
                    ipo.Status = "withdrawn";
                    w.PostNews(ipo.Name + " postpones its IPO, citing weak demand", ipo.Ticker, -1, false, NewsCat.Ipo,
                        "Bankers struggled to find buyers for " + ipo.Name + " shares. The company says it will try again \"when the market is ready.\" IPO requests have been cancelled.");
                    w.CancelIpoRequest(ipo.Ticker, "The " + ipo.Name + " IPO was postponed. Your request was cancelled.");
                    return false;
                }
                if (ipo.Hype > 65) { ipo.Lo = Math.Round(ipo.Lo * 1.1, 2); ipo.Hi = Math.Round(ipo.Hi * 1.1, 2); }
                if (ipo.Hype < 35) { ipo.Lo = Math.Round(ipo.Lo * 0.9, 2); ipo.Hi = Math.Round(ipo.Hi * 0.9, 2); }
                string verdict = ipo.Hype > 65 ? "oversubscribed; price range raised" : ipo.Hype > 40 ? "solid demand from investors" : "lukewarm demand; price range cut";
                w.PostNews(ipo.Name + " IPO roadshow: " + verdict, ipo.Ticker, ipo.Hype > 40 ? 1 : -1, false, NewsCat.Ipo,
                    "The new range is " + Fmt.Price(ipo.Lo) + "-" + Fmt.Price(ipo.Hi) + " per share. Listing is set for " + Cal.DateStr(ipo.ListDay) + ".");
                e.Stage = 2;
                e.Due = (long)ipo.ListDay * Cal.DayMin + Cal.OpenMin;
                return true;
            }
            // Stage 2: listing day
            double price = ipo.Hype > 70 ? ipo.Hi * 1.05 : ipo.Hype > 45 ? (ipo.Lo + ipo.Hi) / 2 : ipo.Lo;
            price = Math.Round(price, 2);
            double pop = (ipo.Hype - 50) / 120.0 + r.Gauss() * 0.07;
            var s = new Stock
            {
                Ticker = ipo.Ticker, Name = ipo.Name, Ceo = ipo.Ceo, Blurb = ipo.Blurb, Sector = ipo.Sector, Board = ipo.Board, Shares = ipo.Shares,
                Beta = ipo.Beta, Vol = ipo.Vol, Growth = ipo.Growth, FairVol = ipo.Board == Board.Main ? 0.12 : 0.25, JumpRate = ipo.Board == Board.Main ? 1.5 : 3,
                Profitable = ipo.Profitable, EarningsOffset = 10 + r.Range(0, 16), Products = ipo.Products, ListedDay = w.Day,
                Price = price * Math.Exp(pop), PrevClose = price, Open = price * Math.Exp(pop), High = price * Math.Exp(pop), Low = price * Math.Exp(pop),
                Fair = price * Math.Exp(r.Gauss() * 0.08),
                AvgVolume = ipo.Shares * (ipo.Board == Board.Main ? 0.006 : 0.02),
            };
            s.Sentiment = pop * 0.8;
            s.Intraday[0] = (float)s.Price; s.IntradayCount = 1;
            w.Market.DrawQuarterBias(r, s);
            w.Market.AddListing(s);
            ipo.Price = price; ipo.OpenPrice = s.Price; ipo.Status = "listed";
            w.PostNews(ipo.Name + " (" + ipo.Ticker + ") " + (pop >= 0 ? "jumps" : "slips") + " " + Fmt.Pct(Math.Abs(Math.Exp(pop) - 1), false, 0) + " in its market debut", ipo.Ticker, pop >= 0 ? 1 : -1, true, NewsCat.Ipo,
                "Shares were priced at " + Fmt.Price(price) + " and opened at " + Fmt.Price(s.Price) + ". " + ipo.Name + " is now worth " + Fmt.MoneyShort(s.MarketCap) + ". It trades on the " + (ipo.Board == Board.Main ? "MAIN" : "VENTURE") + " board.");
            w.AllocateIpo(ipo, price);
            return false;
        }

        // ------------------------------------------------------------------ takeovers

        public DealInfo FindDeal(string target)
        {
            for (int i = Deals.Count - 1; i >= 0; i--) if (Deals[i].Target == target) return Deals[i];
            return null;
        }

        bool Mna(World w, MarketEvent e)
        {
            var r = w.Rng;
            int day = w.Day;
            if (e.Stage == 0)
            {
                var targets = Eligible(w, s => s.MarketCap < 150_000_000);
                if (targets.Count == 0) return false;
                var b = targets[r.Range(0, targets.Count)];
                Recent[b.Ticker] = w.Day;
                var buyers = new List<Stock>();
                foreach (var s in w.Market.Stocks)
                    if (!s.Delisted && !s.IsPlayerCompany && s != b && s.OfferPrice <= 0 && s.MarketCap > b.MarketCap * 2 && !Busy(s.Ticker)) buyers.Add(s);
                if (buyers.Count == 0) return false;
                var same = buyers.FindAll(s => s.Sector == b.Sector);
                var a = same.Count > 0 && r.Chance(0.65) ? same[r.Range(0, same.Count)] : buyers[r.Range(0, buyers.Count)];
                e.A = a.Ticker; e.B = b.Ticker;
                e.P3 = b.Price; // pre-deal price
                e.P2 = 0.2 + r.Next() * 0.25; // premium
                Deals.Add(new DealInfo { Acquirer = a.Ticker, Target = b.Ticker, AcquirerName = a.Name, TargetName = b.Name, Status = "rumor", Announced = day });
                if (r.Chance(0.6))
                {
                    Shock(w, b, Move(r, 0.05, 0.10), 0.1);
                    w.PostNews("Rumor: " + a.Name + " is eyeing a takeover of " + b.Name, b.Ticker, 1, false, NewsCat.Deal,
                        "People familiar with the matter say " + a.Name + " has hired bankers to explore a bid. Neither company would comment.", a.Ticker);
                    e.Stage = 1;
                    e.Due = ReleaseTime(r, TradingDaysAhead(day, 3 + r.Range(0, 6)));
                    return true;
                }
                e.Stage = 1;
                e.Due = w.Time + 1;
                return true;
            }
            var t = w.Market.Get(e.B);
            var acq = w.Market.Get(e.A);
            var deal = FindDeal(e.B);
            if (t == null || acq == null || t.Delisted || acq.Delisted || deal == null) return false;
            if (e.Stage == 1)
            {
                double offer = Math.Round(Math.Max(e.P3, t.Price) * (1 + e.P2), t.Price < 1 ? 3 : 2);
                e.P1 = offer;
                int close = TradingDaysAhead(day, 12 + r.Range(0, 10));
                deal.Status = "pending"; deal.Price = offer; deal.Premium = e.P2; deal.CloseDay = close; deal.Announced = day;
                double target = Math.Log(offer * 0.975 / t.Price);
                w.Market.NewsShock(t, target, w.MarketOpenNow(), 0.0);
                t.Sentiment = 0;
                t.Fair = offer * 0.975;
                t.OfferPrice = offer; t.OfferBy = acq.Ticker;
                Shock(w, acq, Move(r, -0.04, 0.02), 0.5);
                w.PostNews(acq.Name + " agrees to buy " + t.Name + " for " + Fmt.Price(offer) + " a share", t.Ticker, 1, true, NewsCat.Deal,
                    "The all-cash offer is a " + Fmt.Pct(e.P2, false, 0) + " premium to where " + t.Ticker + " traded before talk of a deal. The takeover is expected to close around "
                    + Cal.DateStr(close) + ", when " + t.Ticker + " shareholders will be paid " + Fmt.Price(offer) + " per share and the stock will stop trading.", acq.Ticker);
                if (w.Held(t.Ticker)) w.Message("broker", "Corporate action: " + t.Name + " (" + t.Ticker + ") has agreed to be acquired at " + Fmt.Price(offer) + " per share. Expected close: " + Cal.ShortDate(close) + ".");
                e.Stage = 2;
                e.Due = (long)close * Cal.DayMin + 8 * 60;
                return true;
            }
            // Stage 2: close or collapse
            if (r.Chance(0.85))
            {
                double prem = e.P1 / t.Price - 1;
                t.OfferPrice = 0;
                w.Delist(t, prem, acq.Name + " completes its takeover of " + t.Name, NewsCat.Deal,
                    t.Name + " shareholders receive " + Fmt.Price(e.P1) + " per share in cash. " + t.Ticker + " has been removed from the board.");
                acq.Fair *= 1 + Math.Min(0.15, e.P1 * t.Shares / Math.Max(1, acq.MarketCap) * 0.25);
                Shock(w, acq, Move(r, 0.0, 0.04), 0.5);
                deal.Status = "closed";
            }
            else
            {
                t.OfferPrice = 0;
                double back = Math.Log(Math.Max(0.01, e.P3) / t.Price) * 0.85;
                w.Market.NewsShock(t, back, w.MarketOpenNow(), 0.3);
                Shock(w, acq, Move(r, 0.0, 0.03), 0.3);
                w.PostNews("Deal collapses: " + acq.Name + " walks away from " + t.Name, t.Ticker, -1, true, NewsCat.Deal,
                    "The companies could not agree on final terms. " + t.Ticker + " shares fell back toward where they traded before the bid.", acq.Ticker);
                if (w.Held(t.Ticker)) w.Message("broker", "Corporate action: the takeover of " + t.Name + " was cancelled.");
                deal.Status = "collapsed";
            }
            return false;
        }

        // ------------------------------------------------------------------ controversies

        bool Scandal(World w, MarketEvent e)
        {
            var r = w.Rng;
            if (e.Stage == 0)
            {
                var l = Eligible(w, null);
                if (l.Count == 0) return false;
                var s = l[r.Range(0, l.Count)];
                e.B = s.Ticker;
                Recent[s.Ticker] = w.Day;
                e.Topic = r.Pick(MarketContent.Controversies[s.Sector]);
                Shock(w, s, -Move(r, 0.07, 0.14), 0.2);
                w.PostNews(s.Name + " tied up in controversy over " + e.Topic, s.Ticker, -1, true, NewsCat.Scandal,
                    "Reports of " + e.Topic + " at " + s.Name + " spread quickly online. The company says it is \"looking into the matter.\" Shares fell sharply as investors waited for answers.");
                e.Stage = 1;
                e.Due = ReleaseTime(r, TradingDaysAhead(w.Day, 2 + r.Range(0, 5)));
                return true;
            }
            var st = w.Market.Get(e.B);
            if (st == null || st.Delisted) return false;
            if (e.Stage == 1)
            {
                if (r.Chance(0.5))
                {
                    Shock(w, st, -Move(r, 0.05, 0.09), 0.4);
                    w.PostNews("Regulators open probe into " + st.Name, st.Ticker, -1, false, NewsCat.Scandal,
                        "Officials will examine claims of " + e.Topic + ". A probe like this can take weeks and end in heavy fines.");
                    e.Stage = 2;
                    e.Due = ReleaseTime(r, TradingDaysAhead(w.Day, 8 + r.Range(0, 12)));
                    return true;
                }
                Shock(w, st, Move(r, 0.03, 0.06), 0.1);
                w.PostNews(st.Name + " apologizes; outrage fades", st.Ticker, 1, false, NewsCat.Scandal,
                    "After a public apology and promises to do better, customers seem to be moving on. The stock clawed back some of its losses.");
                return false;
            }
            if (r.Chance(0.55))
            {
                double m = Math.Round(st.MarketCap * 0.02 / 1e6, 1);
                Shock(w, st, Move(r, 0.03, 0.05), 0.2);
                w.PostNews(st.Name + " settles probe for $" + Fmt.F(Math.Max(0.1, m), "0.0") + "M", st.Ticker, 1, false, NewsCat.Scandal,
                    "The settlement is smaller than many feared. Relief buying lifted the shares.");
            }
            else if (Characters.CeoOf(st.Ticker) != null)
            {
                // CEOs you can meet in town keep their jobs (their story is yours to follow)
                Shock(w, st, -Move(r, 0.05, 0.08), 0.5);
                w.PostNews(st.Name + " fined heavily; CEO " + st.Ceo + " apologises", st.Ticker, -1, true, NewsCat.Scandal,
                    "Regulators issued one of the biggest fines in town history. " + st.Ceo + " promised a \"top-to-bottom review\" and kept the job, for now.");
            }
            else
            {
                string old = st.Ceo, nu = r.Pick(MarketContent.CeoNames);
                st.Ceo = nu;
                Shock(w, st, -Move(r, 0.06, 0.09), 0.5);
                w.PostNews(st.Name + " fined heavily; CEO " + old + " resigns", st.Ticker, -1, true, NewsCat.Scandal,
                    "Regulators issued one of the biggest fines in town history. " + nu + " takes over as chief executive and promises a \"clean break.\"");
            }
            return false;
        }

        // ------------------------------------------------------------------ demand, partnerships, management

        bool Demand(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, s => s.Products != null && s.Products.Length > 0, true);
            if (l.Count == 0) return false;
            var s0 = l[r.Range(0, l.Count)];
            Recent[s0.Ticker] = w.Day;
            string p = r.Pick(s0.Products);
            bool up = r.Chance(0.6);
            string tmpl = r.Pick(up ? MarketContent.DemandUp : MarketContent.DemandDown);
            string head = tmpl.Replace("{p}", p).Replace("{P}", MarketContent.Cap(p)).Replace("{N}", s0.Name);
            double mv = up ? Move(r, 0.05, 0.12) : -Move(r, 0.04, 0.09);
            Shock(w, s0, mv, 0.6);
            s0.QuarterBias += up ? 0.02 : -0.02;
            foreach (var peer in w.Market.Stocks)
                if (peer != s0 && !peer.Delisted && peer.Sector == s0.Sector && !peer.IsPlayerCompany) Shock(w, peer, mv * 0.25, 0.5);
            w.PostNews(head, s0.Ticker, up ? 1 : -1, Math.Abs(mv) > 0.08, NewsCat.Company,
                (up ? "Sales of " + p + " have jumped across town, and " + s0.Name + " is one of the biggest winners. Analysts are raising profit forecasts. Other " + Stock.SectorName(s0.Sector).ToLowerInvariant() + " stocks rose in sympathy."
                    : "Fewer customers are buying " + p + ", and " + s0.Name + " expects the slowdown to hit its next results. Rival " + Stock.SectorName(s0.Sector).ToLowerInvariant() + " stocks also slipped."));
            return false;
        }

        bool Partner(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, null, true);
            if (l.Count < 2) return false;
            var a = l[r.Range(0, l.Count)];
            l.Remove(a);
            var b = l[r.Range(0, l.Count)];
            Recent[a.Ticker] = w.Day; Recent[b.Ticker] = w.Day;
            string kind = r.Pick(MarketContent.PartnershipKinds);
            Shock(w, a, Move(r, 0.02, 0.05), 0.4);
            Shock(w, b, Move(r, 0.02, 0.06), 0.4);
            w.PostNews(a.Name + " and " + b.Name + " sign a " + kind + " partnership", a.Ticker, 1, false, NewsCat.Deal,
                "The deal pairs " + a.Name + "'s " + (a.Products.Length > 0 ? a.Products[0] : "business") + " with " + b.Name + "'s " + (b.Products.Length > 0 ? b.Products[0] : "business") + ". Both stocks rose on the news.", b.Ticker);
            return false;
        }

        bool Ceo(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, s => Characters.CeoOf(s.Ticker) == null);
            if (l.Count == 0) return false;
            var s0 = l[r.Range(0, l.Count)];
            string old = s0.Ceo, nu = r.Pick(MarketContent.CeoNames);
            if (nu == old) return false;
            s0.Ceo = nu;
            double mv = r.Gauss() * 0.04;
            Shock(w, s0, mv, 0.3);
            w.PostNews(s0.Name + " CEO " + old + " steps down; " + nu + " takes over", s0.Ticker, mv >= 0 ? 1 : -1, false, NewsCat.Company,
                old + " is leaving \"to spend more time with family.\" " + nu + " joins from a rival and promises a fresh strategy. Investors are " + (mv >= 0 ? "cautiously optimistic." : "unconvinced."));
            return false;
        }

        bool Warning(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, null);
            if (l.Count == 0) return false;
            var s0 = l[r.Range(0, l.Count)];
            Recent[s0.Ticker] = w.Day;
            Shock(w, s0, -Move(r, 0.06, 0.12), 0.5);
            s0.QuarterBias -= 0.03;
            w.PostNews(s0.Name + " warns profits will fall short of forecasts", s0.Ticker, -1, false, NewsCat.Company,
                "Rising costs and softer sales mean this year will be weaker than " + s0.Name + " had promised. Several analysts cut their targets.");
            return false;
        }

        bool Buyback(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, s => s.Profitable, true);
            if (l.Count == 0) return false;
            var s0 = l[r.Range(0, l.Count)];
            double frac = Move(r, 0.02, 0.05);
            double amount = s0.MarketCap * frac;
            s0.Shares = (long)(s0.Shares * (1 - frac));
            Shock(w, s0, Move(r, 0.03, 0.05), 0.4);
            w.PostNews(s0.Name + " announces a " + Fmt.MoneyShort(amount) + " share buyback", s0.Ticker, 1, false, NewsCat.Company,
                "Buying back about " + Fmt.Pct(frac, false, 0) + " of its own shares means every remaining share owns a little more of the company. Shareholders cheered.");
            return false;
        }

        bool Dividend(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, s => s.Profitable && (s.DivYield > 0 || s.Board == Board.Main), true);
            if (l.Count == 0) return false;
            var s0 = l[r.Range(0, l.Count)];
            if (s0.DivYield > 0)
            {
                double inc = Move(r, 0.1, 0.3);
                s0.DivYield *= 1 + inc;
                Shock(w, s0, Move(r, 0.01, 0.03), 0.4);
                w.PostNews(s0.Name + " raises its dividend by " + Fmt.Pct(inc, false, 0), s0.Ticker, 1, false, NewsCat.Company,
                    "Dividends are paid every quarter to everyone holding the stock. The new yield is about " + Fmt.Pct(s0.DivYield, false, 1) + ".");
            }
            else
            {
                s0.DivYield = 0.015;
                Shock(w, s0, Move(r, 0.03, 0.05), 0.4);
                w.PostNews(s0.Name + " will start paying a dividend", s0.Ticker, 1, false, NewsCat.Company,
                    "For the first time, " + s0.Name + " will share its profits with shareholders every quarter.");
            }
            return false;
        }

        bool Split(World w, MarketEvent e)
        {
            var s0 = w.Market.Get(e.A);
            if (s0 == null || s0.Delisted) return false;
            int ratio = s0.Price > 250 ? 3 : 2;
            if (e.Stage == 0)
            {
                int day = TradingDaysAhead(w.Day, 3);
                e.P1 = ratio;
                Shock(w, s0, 0.02, 0.0);
                w.PostNews(s0.Name + " announces a " + ratio + "-for-1 stock split", s0.Ticker, 1, false, NewsCat.Company,
                    "On " + Cal.DateStr(day) + " every share becomes " + ratio + " shares, each worth 1/" + ratio + " of the old price. Your stake's value doesn't change, but the lower price makes the stock easier to buy.");
                e.Stage = 1;
                e.Due = (long)day * Cal.DayMin + 8 * 60;
                return true;
            }
            w.SplitStock(s0, (int)e.P1);
            w.PostNews(s0.Ticker + " now trades on a split-adjusted basis", s0.Ticker, 0, false, NewsCat.Company, null);
            return false;
        }

        bool Secondary(World w, MarketEvent e)
        {
            var r = w.Rng;
            var l = Eligible(w, s => s.Board == Board.Venture || !s.Profitable);
            if (l.Count == 0) return false;
            var s0 = l[r.Range(0, l.Count)];
            double frac = Move(r, 0.08, 0.15);
            long add = (long)(s0.Shares * frac);
            double raised = add * s0.Price * 0.95;
            s0.Shares += add;
            Shock(w, s0, -Move(r, 0.05, 0.09), 0.2);
            w.PostNews(s0.Name + " raises " + Fmt.MoneyShort(raised) + " by selling new shares", s0.Ticker, -1, false, NewsCat.Company,
                "The company issued " + Fmt.Compact(add) + " new shares to fund growth. More shares means each existing share owns a smaller slice, so the stock dipped.");
            return false;
        }

        bool Bankrupt(World w, MarketEvent e)
        {
            var r = w.Rng;
            var s0 = w.Market.Get(e.B);
            if (s0 == null || s0.Delisted) return false;
            if (e.Stage == 0)
            {
                Shock(w, s0, -0.2, 0.5);
                w.PostNews(s0.Name + " warns it may run out of cash", s0.Ticker, -1, true, NewsCat.Company,
                    "With its share price collapsing, " + s0.Name + " says it has weeks of money left unless it finds a rescuer.");
                e.Stage = 1;
                e.Due = ReleaseTime(r, TradingDaysAhead(w.Day, 5));
                return true;
            }
            if (r.Chance(0.3))
            {
                s0.LowDays = 0;
                w.Market.NewsShock(s0, 0.6, w.MarketOpenNow(), 0.7);
                w.PostNews(s0.Name + " rescued by a last-minute investor", s0.Ticker, 1, true, NewsCat.Company,
                    "A private fund injected fresh cash at the eleventh hour. The stock soared as bankruptcy fears vanished.");
                return false;
            }
            w.Delist(s0, -0.9, s0.Name + " files for bankruptcy; shares delisted", NewsCat.Company,
                "Shareholders recover only pennies. " + s0.Name + "'s remaining assets will be sold to pay its debts.");
            return false;
        }

        // ------------------------------------------------------------------ macro

        bool Rates(World w, MarketEvent e)
        {
            var r = w.Rng;
            int reg = w.Market.RegimeId;
            double pHike = reg == Regime.Bull ? 0.45 : reg == Regime.Steady ? 0.2 : 0.05;
            double pCut = reg == Regime.Bear || reg == Regime.Crash ? 0.55 : reg == Regime.Choppy ? 0.25 : 0.05;
            double x = r.Next();
            int decision = x < pHike ? 1 : x < pHike + pCut ? -1 : 0;
            if (Rate <= 0.0051 && decision < 0) decision = 0;
            Rate = Math.Round(Rate + decision * 0.0025, 4);
            LastRateDecision = decision;
            string rateStr = Fmt.F(Rate * 100, "0.00") + "%";
            foreach (var s in w.Market.Stocks)
            {
                if (s.Delisted) continue;
                double mv;
                if (decision > 0) mv = s.Sector == Sector.Finance ? 0.02 : s.Sector == Sector.Tech || s.Sector == Sector.Retail ? -0.025 : -0.01;
                else if (decision < 0) mv = s.Sector == Sector.Finance ? -0.01 : s.Sector == Sector.Tech ? 0.03 : 0.015;
                else mv = 0.002;
                w.Market.NewsShock(s, mv * (0.7 + r.Next() * 0.6), w.MarketOpenNow(), 0.2);
            }
            string head = decision > 0 ? "Central Bank raises rates to " + rateStr : decision < 0 ? "Central Bank cuts rates to " + rateStr : "Central Bank holds rates at " + rateStr;
            string body = decision > 0 ? "Policymakers want to cool a hot economy. Higher rates help banks but weigh on tech and shopping stocks. Savings accounts will pay a little more."
                : decision < 0 ? "Policymakers hope cheaper borrowing will revive the economy. Tech stocks rallied; savings accounts will pay a little less."
                : "No change this month. Policymakers said they are \"watching the data closely.\"";
            w.PostNews(head, null, decision < 0 ? 1 : decision > 0 ? -1 : 0, decision != 0, NewsCat.Macro, body);
            if (decision != 0) w.Message("bank", "Rate update: your Harbor Bank savings account now earns " + Fmt.Pct(SavingsApy, false, 2) + " a year.");
            return false;
        }

        bool Jobs(World w, MarketEvent e)
        {
            var r = w.Rng;
            double g = r.Gauss();
            int jobs = (int)(1200 + g * 900);
            double mv = g * 0.012;
            foreach (var s in w.Market.Stocks) if (!s.Delisted) w.Market.NewsShock(s, mv * s.Beta, w.MarketOpenNow(), 0.1);
            w.PostNews(g > 0.4 ? "Hiring booms: town adds " + jobs + " jobs" : g < -0.4 ? "Weak jobs report rattles investors" : "Jobs report comes in about as expected", null, g > 0.4 ? 1 : g < -0.4 ? -1 : 0, Math.Abs(g) > 1.2, NewsCat.Macro,
                "Employers " + (jobs > 0 ? "added " + jobs : "cut " + (-jobs)) + " jobs last month. " + (g > 0.4 ? "A strong economy is good news for company profits." : g < -0.4 ? "Traders worry that shoppers will spend less." : "Markets barely reacted."));
            return false;
        }

        // ------------------------------------------------------------------ persistence

        public JNode ToJson()
        {
            var o = JNode.NewObj().Set("nid", NextId).Set("pool", PoolIndex).Set("gen", GenCount).Set("rate", Rate).Set("lrd", LastRateDecision);
            var rc = JNode.NewObj(); foreach (var kv in Recent) rc.Set(kv.Key, kv.Value); o.Set("recent", rc);
            var a = JNode.NewArr(); foreach (var e in Active) a.Add(e.ToJson()); o.Set("act", a);
            var i = JNode.NewArr(); foreach (var e in Ipos) i.Add(e.ToJson()); o.Set("ipos", i);
            var d = JNode.NewArr(); foreach (var e in Deals) d.Add(e.ToJson()); o.Set("deals", d);
            return o;
        }

        public static EventDirector FromJson(JNode o)
        {
            var ed = new EventDirector { NextId = o["nid"].I(1), PoolIndex = o["pool"].I(), GenCount = o["gen"].I(), Rate = o["rate"].D(0.035), LastRateDecision = o["lrd"].I() };
            foreach (var e in o["act"].Items()) ed.Active.Add(MarketEvent.FromJson(e));
            if (o["recent"].Type == JType.Obj) foreach (var kv in o["recent"].Obj) ed.Recent[kv.Key] = kv.Value.I();
            foreach (var e in o["ipos"].Items()) ed.Ipos.Add(IpoInfo.FromJson(e));
            foreach (var e in o["deals"].Items()) ed.Deals.Add(DealInfo.FromJson(e));
            return ed;
        }
    }
}
