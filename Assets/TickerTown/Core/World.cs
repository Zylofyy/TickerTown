using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TickerTown
{
    public sealed class Toast
    {
        public string Text;
        public uint Color;
        public float Age;
    }

    public static class Upgrades
    {
        public static readonly string[] RigNames = { "Walt's Old Laptop", "Dual Monitors", "Triple-Screen Rig", "Command Center" };
        public static readonly double[] RigCost = { 0, 1500, 8000, 45000 };
        public static readonly string[] RigPerks =
        {
            "Market orders, line charts.",
            "Limit & stop orders.",
            "Candle charts, 1-year history, P/E and analyst ratings.",
            "Order-flow meter and earnings whispers on every stock.",
        };
        public static readonly string[] HomeNames = { "Studio Apartment", "Riverside Loft", "Skyline Penthouse" };
        public static readonly double[] HomeCost = { 0, 120000, 900000 };
    }

    /// <summary>The complete simulated game state plus all game rules that act on it.</summary>
    public sealed class World
    {
        // ---------------- persistent state ----------------
        public ulong Seed;
        public Rng Rng;
        public long Time;
        double carry;
        public Market Market = new Market();
        public string PlayerName = "Alex";
        public double Cash = 10000;
        public Dictionary<string, Position> Positions = new Dictionary<string, Position>();
        public List<Order> Orders = new List<Order>();
        public int NextOrderId = 1;
        public List<TradeRecord> Trades = new List<TradeRecord>();
        public string Location = "home";
        public int Rig, HomeLevel;
        public Dictionary<string, int> Items = new Dictionary<string, int>();
        public HashSet<string> Flags = new HashSet<string>();
        public Dictionary<string, double> Vars = new Dictionary<string, double>();
        public HashSet<string> Done = new HashSet<string>();
        public HashSet<string> GoalsDone = new HashSet<string>();
        public Dictionary<string, CharState> Chars = new Dictionary<string, CharState>();
        public PlayerCompany Company;
        public List<NewsItem> News = new List<NewsItem>();
        public List<PhoneMessage> Messages = new List<PhoneMessage>();
        public int Chapter = 1;
        public double RealizedPnl, Dividends, PeakNetWorth = 10000;
        public int TradeCount;
        public List<float> NetWorthHist = new List<float>();
        public Dictionary<string, int> OwnTier = new Dictionary<string, int>();
        public List<string> PendingCutscenes = new List<string>();
        public List<string> PendingCards = new List<string>();
        public EventDirector Events = new EventDirector();
        public double Savings;
        public List<LedgerEntry> Ledger = new List<LedgerEntry>();
        public double Battery = 100;
        public int PhoneModel;
        public int PowerBanks;
        public Dictionary<string, double> IpoEscrow = new Dictionary<string, double>();
        public List<PendingReply> Replies = new List<PendingReply>();
        public PersonalLoan Loan;                       // at most one personal loan at a time
        public int CreditScore = Lending.StartScore;
        public int LoanBlockedUntil = -1;               // after a default the bank won't lend for a while

        // ---------------- transient ----------------
        public readonly List<Toast> Toasts = new List<Toast>();
        public readonly List<Sfx> SfxQueue = new List<Sfx>();
        public bool AutosaveRequested;
        public bool PhoneActive;   // set by the UI while the phone is open (drains the battery faster)
        int batteryWarn;

        static Dictionary<string, DNode> dialogue;
        static readonly object dialogueLock = new object();
        public static List<string> DialogueErrors = new List<string>();

        /// <summary>All dialogue, parsed on first use (published only once complete, so it is safe to share).</summary>
        public static Dictionary<string, DNode> Dialogue
        {
            get
            {
                var d = dialogue;
                if (d != null) return d;
                lock (dialogueLock)
                {
                    if (dialogue == null)
                    {
                        var nodes = new Dictionary<string, DNode>();
                        var errors = new List<string>();
                        DialogueParser.Parse(Scripts.Main, nodes, errors);
                        DialogueParser.Parse(Scripts.Traders, nodes, errors);
                        DialogueParser.Parse(Scripts.Ceos, nodes, errors);
                        DialogueParser.Parse(Scripts.Townsfolk, nodes, errors);
                        DialogueErrors = errors;
                        dialogue = nodes;
                    }
                    return dialogue;
                }
            }
        }

        public int Day => Cal.Day(Time);
        public int Hour() => Cal.Hour(Time);
        public int MinuteOfDay => Cal.MinuteOfDay(Time);
        public bool MarketOpenNow() => Cal.MarketOpen(Time);

        // ================================================================== setup

        public static World NewGame(string name, ulong seed)
        {
            var w = new World { Seed = seed, Rng = new Rng(seed), PlayerName = string.IsNullOrWhiteSpace(name) ? "Alex" : name.Trim() };
            w.Time = (long)Cal.StartDay * Cal.DayMin + 7 * 60;
            w.Market.Init(w.Rng);
            foreach (var c in Characters.All) w.Chars[c.Id] = new CharState();
            w.Hook();
            w.PostNews("Welcome to Ticker Town! The exchange opens at 9:30.", null, 0, false);
            w.NetWorthHist.Add((float)w.NetWorth());
            return w;
        }

        void Hook()
        {
            Market.RegimeChanged += (o, n) =>
            {
                PostNews(Headlines.RegimeHeadline(n), null, n == Regime.Bull || (n == Regime.Steady && o >= Regime.Choppy) ? 1 : n >= Regime.Choppy ? -1 : 0, true);
            };
        }

        // ================================================================== time

        public void Advance(double minutes)
        {
            carry += minutes;
            int guard = 0;
            while (carry >= 1 && guard++ < 200000)
            {
                carry -= 1;
                StepMinute();
            }
        }

        public void AdvanceTo(long t)
        {
            while (Time < t) StepMinute();
            carry = 0;
        }

        void StepMinute()
        {
            Time++;
            int day = Day, mod = MinuteOfDay;
            bool trading = Cal.IsTradingDay(day);
            if (mod == 0) OnNewDay(day);
            if (trading && mod == 8 * 60) OnPreMarket(day);
            if (trading && mod == Cal.OpenMin) { Market.OpenSession(); ProcessOrders(true); }
            Events.Minute(this);
            if (trading && mod >= Cal.OpenMin && mod < Cal.CloseMin)
            {
                Market.TickMinute(Rng, mod - Cal.OpenMin);
                ProcessOrders(false);
                RandomNews();
                if (mod % 15 == 0) CheckMargin();
            }
            if (trading && mod == Cal.CloseMin) OnClose(day);
            UpdateBattery();
            if (Replies.Count > 0) ProcessReplies();
            if (mod % 60 == 0) OnHour();
        }

        void OnNewDay(int day)
        {
            NetWorthHist.Add((float)NetWorth());
            if (NetWorthHist.Count > 800) NetWorthHist.RemoveAt(0);
            Cal.MonthDay(day, out int month, out int dom);

            // chapters
            int ch = Story.ChapterForDay(day);
            if (ch > Chapter)
            {
                Chapter = ch;
                PendingCards.Add("chapter:" + ch);
            }

            // quarter start: schedule earnings, roll quarter revenue for the player's company
            if (dom == 1 && month % 3 == 0)
            {
                if (Company != null && Company.Listed)
                {
                    var s = Market.Get(Company.Ticker);
                    if (s != null)
                    {
                        double expected = Math.Max(1, Company.LastQuarterRevenue * 1.08);
                        double surprise = Company.LastQuarterRevenue > 0 ? Math.Max(-0.4, Math.Min(0.4, Company.QuarterRevenue / expected - 1)) : 0.05;
                        s.QuarterBias = surprise * 0.5;
                    }
                }
                if (Company != null) { Company.LastQuarterRevenue = Company.QuarterRevenue; Company.QuarterRevenue = 0; }
                Market.ScheduleEarnings(day);
            }

            // dividends (15th of Mar/Jun/Sep/Dec)
            if (dom == 15 && (month == 2 || month == 5 || month == 8 || month == 11)) PayDividends();

            // short borrow fees
            double fees = 0;
            foreach (var p in Positions.Values)
            {
                if (p.Qty >= 0) continue;
                var s = Market.Get(p.Ticker);
                if (s != null) fees += -p.Qty * s.Price * 0.04 / 365;
            }
            if (fees > 0) Pay(-fees, "Short borrow fees");

            // savings interest, paid monthly
            if (dom == 1 && Savings > 0)
            {
                double interest = Math.Round(Savings * Events.SavingsApy / 12, 2);
                if (interest > 0)
                {
                    Savings += interest;
                    LogSavings(interest, "Interest (" + Fmt.Pct(Events.SavingsApy, false, 2) + " APY)");
                }
            }

            // personal loan: interest accrues daily, the instalment is collected on the 1st
            if (Loan != null) Loan.Accrued += Loan.Balance * Loan.Apr / 365;
            if (dom == 1) CollectLoanPayment();

            // Rosa's bar profit share
            if (dom == 1 && HasFlag("rosa_owns_bar") && HasFlag("rosa_bar_done"))
            {
                double cut = 1500 + Rng.Next() * 900;
                Pay(cut, "Profit share: Rosa's");
                Message("rosa", "Your share of this month's profits from Rosa's: " + Fmt.Money(cut) + ". Business is good!");
            }

            // company weekly tick on Mondays
            if (Company != null && !Company.Bankrupt && Cal.Weekday(day) == 1)
            {
                var notes = Company.WeeklyTick(this);
                foreach (var n in notes) Notify(n, Pal.Salmon, Sfx.Notify);
                Company.RefreshCandidates(this);
            }
            if (Company != null && !Company.AuditDone && Company.AuditReadyDay >= 0 && day >= Company.AuditReadyDay)
            {
                Company.AuditDone = true;
                Notify("Your company audit is complete.", Pal.Lime, Sfx.Notify);
            }
            if (Company != null && Company.Listed && Company.LockupEndDay == day)
            {
                Positions.TryGetValue(Company.Ticker, out var pos);
                if (pos != null) pos.Locked = 0;
                Notify("IPO lock-up has ended: you can now sell your founder shares.", Pal.Gold, Sfx.Notify);
            }

            AutosaveRequested = true;
        }

        void OnPreMarket(int day)
        {
            foreach (var s in Market.Stocks)
            {
                if (s.Delisted || s.NextEarningsDay != day) continue;
                double surprise = Market.ReleaseEarnings(Rng, s, day, false);
                string verb = surprise > 0.04 ? "crushes" : surprise > 0 ? "beats" : surprise > -0.04 ? "misses" : "badly misses";
                string what = s.Profitable ? "estimates" : "loss forecasts";
                double eps = s.EpsAnnual / 4;
                string txt = s.Name + " " + verb + " " + what + " (EPS " + (eps < 0 ? "-" : "") + "$" + Math.Abs(eps).ToString("0.00", CultureInfo.InvariantCulture) + ")";
                PostNews(txt, s.Ticker, surprise >= 0 ? 1 : -1, Math.Abs(surprise) > 0.04);
                if (Held(s.Ticker)) Notify(s.Ticker + " earnings: " + verb + " " + what, surprise >= 0 ? Pal.Lime : Pal.Red, Sfx.Notify);
            }
        }

        void OnClose(int day)
        {
            Market.CloseSession(day);
            Market.DailyUpdate(Rng, day, true);
            double nw = NetWorth();
            if (nw > PeakNetWorth) PeakNetWorth = nw;
        }

        void OnHour()
        {
            if (Hour() == 6) Events.Daily(this);
            CheckStory();
            CheckGoals();
            int mod = MinuteOfDay;
            if (Day == Story.D(12, 31) && mod == 20 * 60 && !HasFlag("report_queued"))
            {
                SetFlag("report_queued");
                PendingCards.Add("report");
            }
        }

        void RandomNews()
        {
            bool open = true;
            foreach (var s in Market.Stocks)
            {
                if (s.Delisted || s.IsPlayerCompany) continue;
                if (!Rng.Chance(1.0 / (18 * 390))) continue;
                bool good = Rng.Chance(0.5 + Math.Max(-0.2, Math.Min(0.2, Math.Log(s.Fair / s.Price))));
                string tmpl = good ? Rng.Pick(Headlines.Good) : Rng.Pick(Headlines.Bad);
                double mag = (s.Board == Board.Venture ? 0.07 : 0.025) * (0.5 + Rng.Next());
                Market.NewsShock(s, good ? mag : -mag, open);
                if (tmpl.Contains("upgrade")) s.Rating = Math.Min(2, s.Rating + 1);
                if (tmpl.Contains("downgrade")) s.Rating = Math.Max(-2, s.Rating - 1);
                PostNews(Headlines.Fill(tmpl, s), s.Ticker, good ? 1 : -1, false);
                if (Held(s.Ticker)) Notify(s.Ticker + ": " + Headlines.Fill(tmpl, s), good ? Pal.Lime : Pal.Red, Sfx.Blip);
            }
            if (Rng.Chance(1.0 / (3 * 390)))
            {
                var sec = (Sector)Rng.Range(0, 8);
                bool good = Rng.Chance(0.5);
                var pool = good ? Headlines.SectorGood[sec] : Headlines.SectorBad[sec];
                string txt = Rng.Pick(pool);
                foreach (var s in Market.Stocks)
                    if (s.Sector == sec && !s.Delisted) Market.NewsShock(s, (good ? 1 : -1) * 0.02 * (0.5 + Rng.Next()), true, 0.2);
                PostNews(txt, null, good ? 1 : -1, false);
            }
        }

        void PayDividends()
        {
            foreach (var s in Market.Stocks)
            {
                if (s.DivYield <= 0 || s.Delisted) continue;
                double div = s.Price * s.DivYield / 4;
                if (Positions.TryGetValue(s.Ticker, out var p) && p.Qty != 0)
                {
                    double amt = div * p.Qty;
                    Pay(amt, (amt >= 0 ? "Dividend: " : "Dividend owed (short): ") + s.Ticker);
                    if (amt > 0) Dividends += amt;
                    Notify((amt >= 0 ? "Dividend from " : "Dividend owed on short ") + s.Ticker + ": " + Fmt.Money(amt, true), amt >= 0 ? Pal.Gold : Pal.Red, Sfx.Coin);
                }
                s.Price = Math.Max(0.01, s.Price - div);
            }
        }

        // ================================================================== trading

        public Position Pos(string ticker)
        {
            Positions.TryGetValue(ticker, out var p);
            return p;
        }

        public long Qty(string ticker) => Pos(ticker)?.Qty ?? 0;
        public bool Held(string ticker) => Qty(ticker) != 0;

        public double Ownership(string ticker)
        {
            var s = Market.Get(ticker);
            if (s == null || s.Shares <= 0) return 0;
            return Math.Max(0, Qty(ticker)) / (double)s.Shares;
        }

        public double MaxOwnership()
        {
            double m = 0;
            foreach (var p in Positions.Values) if (p.Qty > 0 && Company?.Ticker != p.Ticker) m = Math.Max(m, Ownership(p.Ticker));
            return m;
        }

        public double LongValue()
        {
            double v = 0;
            foreach (var p in Positions.Values) { var s = Market.Get(p.Ticker); if (s != null && p.Qty > 0) v += p.Qty * s.Price; }
            return v;
        }

        public double ShortValue()
        {
            double v = 0;
            foreach (var p in Positions.Values) { var s = Market.Get(p.Ticker); if (s != null && p.Qty < 0) v += -p.Qty * s.Price; }
            return v;
        }

        public double CompanyStakeValue()
        {
            if (Company == null || Company.Listed || Company.Bankrupt) return 0;
            return Company.Valuation * Company.FounderStake;
        }

        public double HomeValue() => Upgrades.HomeCost[HomeLevel] * 0.9;

        /// <summary>Trading equity (cash + positions), excluding the private company and home.</summary>
        public double Equity() => Cash + LongValue() - ShortValue();

        public double NetWorth() => Equity() + Savings + EscrowTotal + CompanyStakeValue() + HomeValue() + (HasFlag("rosa_owns_bar") ? 60000 : 0) - (Loan?.Owed ?? 0);

        public bool CanShort => HasFlag("unlock_short");
        public bool CanLimit => Rig >= 1;

        public double EstimateFill(Stock s, Side side, long qty) => Market.ImpactPrice(s, qty, side == Side.Buy || side == Side.Cover);

        public long MaxQty(Stock s, Side side)
        {
            if (s == null) return 0;
            var p = Pos(s.Ticker);
            switch (side)
            {
                case Side.Buy:
                    {
                        long lo = 0, hi = (long)(Math.Max(0, Cash) / Math.Max(0.01, s.Price)) + 1;
                        while (lo < hi)
                        {
                            long mid = (lo + hi + 1) / 2;
                            if (EstimateFill(s, side, mid) * mid + Market.Commission <= Cash) lo = mid; else hi = mid - 1;
                        }
                        return lo;
                    }
                case Side.Sell: return p != null && p.Qty > 0 ? p.Qty - p.Locked : 0;
                case Side.Cover: return p != null && p.Qty < 0 ? -p.Qty : 0;
                case Side.Short:
                    {
                        double room = (Equity() / 0.5 - ShortValue());
                        return Math.Max(0, (long)(room / Math.Max(0.01, s.Price)));
                    }
            }
            return 0;
        }

        /// <summary>Places an order. Market orders fill immediately if the market is open. Returns an error or null.</summary>
        public string PlaceOrder(string ticker, Side side, OrderKind kind, long qty, double trigger = 0, Device device = Device.Laptop)
        {
            var s = Market.Get(ticker);
            if (s == null || s.Delisted) return "Unknown stock.";
            if (s.Halted) return "Trading in " + ticker + " is halted.";
            if (qty <= 0) return "Quantity must be at least 1.";
            if (kind != OrderKind.Market && !CanLimit) return "Limit and stop orders need a better rig.";
            if ((side == Side.Short || side == Side.Cover) && !CanShort && side == Side.Short) return "Short selling is locked. Ask around...";
            if (device == Device.Laptop && Location != "home") return "The trading computer is at home.";
            if (device == Device.Phone && PhoneDead) return "Your phone is dead. Charge it first.";
            var p = Pos(ticker);
            if (side == Side.Sell && (p == null || p.Qty - p.Locked < qty)) return p != null && p.Locked > 0 ? "Some shares are locked up after your IPO." : "You don't own that many shares.";
            if (side == Side.Cover && (p == null || -p.Qty < qty)) return "You aren't short that many shares.";
            if (side == Side.Buy && p != null && p.Qty < 0) return "Cover your short first.";
            if (side == Side.Short && p != null && p.Qty > 0) return "Sell your shares before shorting.";
            if (side == Side.Short && Company != null && ticker == Company.Ticker) return "Shorting your own company? The Commission would love that.";

            if (kind == OrderKind.Market && MarketOpenNow())
            {
                string err = Execute(s, side, qty, 0);
                if (err == null && device == Device.Phone) DrainPhone(1);
                return err;
            }

            if (kind == OrderKind.Market && side == Side.Buy && EstimateFill(s, side, qty) * qty > Cash) return "Not enough cash.";
            Orders.Add(new Order { Id = NextOrderId++, Ticker = ticker, Side = side, Kind = kind, Qty = qty, Trigger = trigger, Placed = Time });
            if (device == Device.Phone) DrainPhone(1);
            Notify(kind == OrderKind.Market ? "Order queued for the open: " + Orders[Orders.Count - 1].Describe() : "Order placed: " + Orders[Orders.Count - 1].Describe(), Pal.Silver, Sfx.Blip);
            return null;
        }

        public void CancelOrder(int id) => Orders.RemoveAll(o => o.Id == id);

        /// <summary>Fills an order immediately at market (with impact). limit=0 means no limit.</summary>
        string Execute(Stock s, Side side, long qty, double limit)
        {
            bool buy = side == Side.Buy || side == Side.Cover;
            double px = Market.ImpactPrice(s, qty, buy);
            if (limit > 0) px = buy ? Math.Min(px, limit) : Math.Max(px, limit);
            px = Math.Round(px, px < 1 ? 4 : 2);
            double gross = px * qty;
            var p = Pos(s.Ticker);
            double pnl = 0;
            switch (side)
            {
                case Side.Buy:
                    if (gross + Market.Commission > Cash + 0.001) return "Not enough cash.";
                    Pay(-(gross + Market.Commission), "Bought " + Fmt.Int(qty) + " " + s.Ticker);
                    if (p == null) { p = new Position { Ticker = s.Ticker }; Positions[s.Ticker] = p; }
                    p.AvgCost = (p.AvgCost * p.Qty + gross) / (p.Qty + qty);
                    p.Qty += qty;
                    break;
                case Side.Sell:
                    if (p == null || p.Qty - p.Locked < qty) return "Not enough shares.";
                    Pay(gross - Market.Commission, "Sold " + Fmt.Int(qty) + " " + s.Ticker);
                    pnl = (px - p.AvgCost) * qty - Market.Commission;
                    p.Qty -= qty;
                    break;
                case Side.Short:
                    if (qty > MaxQty(s, Side.Short)) return "Not enough margin to short that much.";
                    Pay(gross - Market.Commission, "Shorted " + Fmt.Int(qty) + " " + s.Ticker);
                    if (p == null) { p = new Position { Ticker = s.Ticker }; Positions[s.Ticker] = p; }
                    p.AvgCost = (p.AvgCost * -p.Qty + gross) / (-p.Qty + qty);
                    p.Qty -= qty;
                    break;
                case Side.Cover:
                    if (p == null || -p.Qty < qty) return "Not short that many.";
                    Pay(-(gross + Market.Commission), "Covered " + Fmt.Int(qty) + " " + s.Ticker);
                    pnl = (p.AvgCost - px) * qty - Market.Commission;
                    p.Qty += qty;
                    break;
            }
            if (p != null && p.Qty == 0) Positions.Remove(s.Ticker);
            Market.ApplyImpact(s, qty, buy);
            RealizedPnl += pnl;
            TradeCount++;
            Trades.Add(new TradeRecord { Time = Time, Ticker = s.Ticker, Side = side, Qty = qty, Price = px, Pnl = pnl });
            if (Trades.Count > 200) Trades.RemoveAt(0);
            SetFlag("first_trade");
            PlaySfx(buy ? Sfx.Buy : Sfx.Sell);
            Notify(side.ToString().ToUpperInvariant() + " " + Fmt.Int(qty) + " " + s.Ticker + " @ " + Fmt.Price(px) + (pnl != 0 ? "  P/L " + Fmt.Money(pnl) : ""),
                pnl < 0 ? Pal.Salmon : Pal.Lime, Sfx.Click);
            OnTrade(s, side, qty);
            return null;
        }

        void OnTrade(Stock s, Side side, long qty)
        {
            // insider trading flag (Rex's tip)
            if (s.Ticker == "PTLX" && side == Side.Buy && HasFlag("took_rex_tip") && !HasFlag("ptlx_field"))
            {
                SetFlag("insider_trade");
                Vars["insider_cost"] = Vars.TryGetValue("insider_cost", out var c) ? c + qty * s.Price : qty * s.Price;
            }
            // CEOs dislike shorts and dumping
            var ceo = Characters.CeoOf(s.Ticker);
            if (ceo != null && Met(ceo.Id))
            {
                if (side == Side.Short) AddRel(ceo.Id, -3, true);
                if (side == Side.Sell && qty > s.Shares * 0.01) AddRel(ceo.Id, -2, true);
            }
            CheckOwnershipTier(s);
        }

        void CheckOwnershipTier(Stock s)
        {
            double own = Ownership(s.Ticker);
            int tier = own >= 0.10 ? 3 : own >= 0.05 ? 2 : own >= 0.01 ? 1 : 0;
            OwnTier.TryGetValue(s.Ticker, out int old);
            if (tier == old) return;
            OwnTier[s.Ticker] = tier;
            if (tier <= old || (Company != null && s.Ticker == Company.Ticker)) return;
            string[] names = { "", "a notable shareholder", "a MAJOR shareholder", "a board-level shareholder" };
            Notify("You are now " + names[tier] + " of " + s.Name + " (" + Fmt.Pct(own, false, 1) + ")", Pal.Gold, Sfx.Fanfare);
            var ceo = Characters.CeoOf(s.Ticker);
            if (ceo != null)
            {
                string[] lines =
                {
                    "",
                    "I noticed your name on our shareholder register. Welcome aboard. My door at the Tower is open.",
                    "Five percent! That makes you one of our largest investors. Come by the Tower anytime.",
                    "Ten percent. You have the board's attention now. And mine.",
                };
                Message(ceo.Id, lines[tier]);
                AddRel(ceo.Id, 3 * tier, true);
            }
        }

        void ProcessOrders(bool atOpen)
        {
            if (Orders.Count == 0) return;
            var done = new List<Order>();
            foreach (var o in Orders.ToArray())
            {
                var s = Market.Get(o.Ticker);
                if (s == null || s.Delisted) { done.Add(o); continue; }
                bool fire = false;
                double lim = 0;
                switch (o.Kind)
                {
                    case OrderKind.Market: fire = true; break;
                    case OrderKind.Limit:
                        fire = o.IsBuy ? s.Price <= o.Trigger : s.Price >= o.Trigger;
                        lim = o.Trigger;
                        break;
                    case OrderKind.Stop:
                        fire = o.IsBuy ? s.Price >= o.Trigger : s.Price <= o.Trigger;
                        break;
                }
                if (!fire) continue;
                done.Add(o);
                string saveLoc = Location;
                Location = "home"; // standing orders execute wherever you are
                string err = Execute(s, o.Side, o.Qty, lim);
                Location = saveLoc;
                if (err != null) Notify("Order cancelled (" + o.Describe() + "): " + err, Pal.Red, Sfx.Error);
            }
            foreach (var o in done) Orders.Remove(o);
        }

        void CheckMargin()
        {
            double sv = ShortValue();
            if (sv <= 0) return;
            if (Equity() >= sv * 0.3) return;
            Notify("MARGIN CALL! Your shorts were force-covered.", Pal.Red, Sfx.Error);
            string saveLoc = Location; Location = "home";
            foreach (var p in new List<Position>(Positions.Values))
            {
                if (p.Qty >= 0) continue;
                var s = Market.Get(p.Ticker);
                if (s != null) Execute(s, Side.Cover, -p.Qty, 0);
            }
            Location = saveLoc;
        }

        /// <summary>Removes a stock from the market, paying holders the current price times (1+premium).</summary>
        public void Delist(Stock s, double premium, string headline, string category = NewsCat.Company, string body = null)
        {
            double pay = s.Price * (1 + premium);
            if (Positions.TryGetValue(s.Ticker, out var p))
            {
                double amt = p.Qty * pay;
                Pay(amt, (amt >= 0 ? "Payout: " : "Settled short: ") + s.Ticker + " delisted");
                if (p.Qty > 0) RealizedPnl += (pay - p.AvgCost) * p.Qty; else RealizedPnl += (p.AvgCost - pay) * -p.Qty;
                Positions.Remove(s.Ticker);
                Notify(s.Ticker + " delisted: you received " + Fmt.Money(amt), amt >= 0 ? Pal.Gold : Pal.Red, Sfx.Coin);
                Message("broker", s.Name + " (" + s.Ticker + ") was delisted. " + Fmt.Int(Math.Abs(p.Qty)) + " shares settled at " + Fmt.Price(pay) + " for " + Fmt.Money(amt) + ".");
            }
            Orders.RemoveAll(o => o.Ticker == s.Ticker);
            Market.Reindex(() => { s.Price = pay; s.Delisted = true; s.OfferPrice = 0; });
            PostNews(headline, s.Ticker, premium >= 0 ? 1 : -1, true, category, body);
        }

        /// <summary>Applies an N-for-1 split to the stock and to everything the player holds in it.</summary>
        public void SplitStock(Stock s, int ratio)
        {
            if (ratio < 2) return;
            Market.Split(s, ratio);
            if (Positions.TryGetValue(s.Ticker, out var p))
            {
                p.Qty *= ratio; p.Locked *= ratio; p.AvgCost /= ratio;
                Message("broker", "Stock split: your " + s.Ticker + " position is now " + Fmt.Int(Math.Abs(p.Qty)) + " shares (" + ratio + "-for-1).");
            }
            foreach (var o in Orders) if (o.Ticker == s.Ticker) { o.Qty *= ratio; o.Trigger /= ratio; }
        }

        // ================================================================== IPO requests

        public double EscrowTotal { get { double t = 0; foreach (var v in IpoEscrow.Values) t += v; return t; } }

        /// <summary>Reserves cash to buy shares at the IPO price on listing day.</summary>
        public string RequestIpo(string ticker, double amount, Device device)
        {
            var ipo = Events.FindIpo(ticker);
            if (ipo == null || ipo.Status != "filed") return "That IPO isn't taking requests.";
            if (device == Device.Laptop && Location != "home") return "The trading computer is at home.";
            if (device == Device.Phone && PhoneDead) return "Your phone is dead.";
            if (amount <= 0 || amount > Cash) return "Not enough cash.";
            Pay(-amount, "IPO request: " + ticker + " (held)");
            IpoEscrow.TryGetValue(ticker, out double cur);
            IpoEscrow[ticker] = cur + amount;
            if (device == Device.Phone) Battery = Math.Max(0, Battery - 1);
            Notify("Requested " + Fmt.MoneyShort(amount) + " of the " + ipo.Name + " IPO", Pal.Gold, Sfx.Blip);
            return null;
        }

        public void CancelIpoRequest(string ticker, string reason)
        {
            if (!IpoEscrow.TryGetValue(ticker, out double amt)) return;
            IpoEscrow.Remove(ticker);
            Pay(amt, "IPO request refunded: " + ticker);
            if (reason != null) Message("broker", reason + " " + Fmt.Money(amt) + " was returned to your account.");
        }

        /// <summary>Hot deals are oversubscribed, so requests are cut back; the rest is refunded.</summary>
        public void AllocateIpo(IpoInfo ipo, double price)
        {
            if (!IpoEscrow.TryGetValue(ipo.Ticker, out double amt)) return;
            IpoEscrow.Remove(ipo.Ticker);
            double fill = Math.Max(0.15, Math.Min(1.0, 1.25 - ipo.Hype / 80.0));
            long qty = (long)(amt * fill / price);
            double cost = qty * price;
            if (qty > 0)
            {
                if (!Positions.TryGetValue(ipo.Ticker, out var p)) { p = new Position { Ticker = ipo.Ticker }; Positions[ipo.Ticker] = p; }
                p.AvgCost = (p.AvgCost * p.Qty + cost) / (p.Qty + qty);
                p.Qty += qty;
                Ledger.Add(new LedgerEntry { Time = Time, Amount = 0, Balance = Cash, Desc = "IPO allocation: " + Fmt.Int(qty) + " " + ipo.Ticker + " at " + Fmt.Price(price) });
                TradeCount++;
                SetFlag("first_trade");
                CheckOwnershipTier(Market.Get(ipo.Ticker));
            }
            double refund = amt - cost;
            if (refund > 0.005) Pay(refund, "IPO refund: " + ipo.Ticker);
            Message("broker", "IPO allocation: you received " + Fmt.Int(qty) + " shares of " + ipo.Name + " (" + ipo.Ticker + ") at " + Fmt.Price(price)
                + " - " + Fmt.Pct(fill, false, 0) + " of your request" + (fill < 1 ? " (the deal was oversubscribed)" : "") + "." + (refund > 0.005 ? " " + Fmt.Money(refund) + " was refunded." : ""));
        }

        // ================================================================== banking

        public void Pay(double amount, string desc)
        {
            Cash += amount;
            if (Math.Abs(amount) < 0.005) return;
            Ledger.Add(new LedgerEntry { Time = Time, Amount = amount, Balance = Cash, Desc = desc });
            if (Ledger.Count > 300) Ledger.RemoveAt(0);
        }

        void LogSavings(double amount, string desc)
        {
            Ledger.Add(new LedgerEntry { Time = Time, Amount = amount, Balance = Savings, Desc = desc, Savings = true });
            if (Ledger.Count > 300) Ledger.RemoveAt(0);
        }

        public string MoveToSavings(double amount)
        {
            amount = Math.Min(amount, Cash);
            if (amount <= 0) return "Nothing to move.";
            Pay(-amount, "Transfer to savings");
            Savings += amount;
            LogSavings(amount, "Transfer from checking");
            return null;
        }

        public string MoveFromSavings(double amount)
        {
            amount = Math.Min(amount, Savings);
            if (amount <= 0) return "Nothing to move.";
            Savings -= amount;
            LogSavings(-amount, "Transfer to checking");
            Pay(amount, "Transfer from savings");
            return null;
        }

        // ================================================================== personal loans

        /// <summary>The APR Harbor Bank offers you today: the central bank rate plus a spread for your credit,
        /// a little less if Sam (the loan officer) counts you as a friend.</summary>
        public double LoanApr()
        {
            int tier = Chars.TryGetValue("sam", out var sam) ? TickerTown.Rel.Tier(sam.Rel) : 0;
            double discount = tier >= 3 ? 0.01 : tier >= 2 ? 0.005 : 0;
            return Math.Round(Math.Max(0.02, Events.Rate + Lending.Spread(CreditScore) - discount), 4);
        }

        /// <summary>The most the bank will lend you right now (0 when it won't lend at all).</summary>
        public double LoanLimit()
        {
            if (CreditScore < Lending.Refuse || Day < LoanBlockedUntil) return 0;
            double wealth = Math.Max(0, NetWorth() - HomeValue());
            double limit = 2000 + wealth * 0.4 + (CreditScore - Lending.Refuse) * 60;
            if (Chars.TryGetValue("sam", out var sam) && TickerTown.Rel.Tier(sam.Rel) >= 2) limit *= 1.2;
            return Math.Floor(Math.Min(Lending.MaxLoan, limit) / 500) * 500;
        }

        /// <summary>The day the next instalment will be collected (-1 without a loan).</summary>
        public int NextLoanPaymentDay()
        {
            if (Loan == null) return -1;
            int d = Day + 1;
            while (true)
            {
                Cal.MonthDay(d, out _, out int dom);
                if (dom == 1 && d - Loan.StartDay >= Lending.GraceDays) return d;
                d++;
            }
        }

        /// <summary>Borrows `amount` over `months`. Returns an error message, or null when the money is in checking.</summary>
        public string TakeLoan(double amount, int months)
        {
            if (Loan != null) return "You already have a personal loan. Pay it off before taking another.";
            if (Array.IndexOf(Lending.Terms, months) < 0) return "Harbor Bank offers 6, 12 or 24 month loans.";
            amount = Math.Floor(amount);
            if (amount < Lending.MinLoan) return "The smallest personal loan is " + Fmt.Money(Lending.MinLoan) + ".";
            double limit = LoanLimit();
            if (limit <= 0) return Day < LoanBlockedUntil ? "After your last default, the bank won't lend to you until " + Cal.ShortDate(LoanBlockedUntil) + "." : "Your credit score is too low for a loan right now.";
            if (amount > limit) return "That's more than Harbor Bank will lend you (up to " + Fmt.Money(limit) + ").";
            double apr = LoanApr();
            Loan = new PersonalLoan { Principal = amount, Balance = amount, Apr = apr, Months = months, Payment = Lending.Instalment(amount, apr, months), StartDay = Day };
            Pay(amount, "Personal loan from Harbor Bank");
            Message("bank", "Your personal loan of " + Fmt.Money(amount) + " is in your checking account. " + months + " monthly payments of " + Fmt.Money(Loan.Payment)
                + " (" + Fmt.Pct(apr, false, 2) + " APR) start on " + Cal.ShortDate(NextLoanPaymentDay()) + ".");
            return null;
        }

        void ApplyToLoan(double amount)
        {
            double interest = Math.Min(amount, Loan.Accrued);
            Loan.Accrued -= interest;
            Loan.Balance = Math.Max(0, Loan.Balance - (amount - interest));
        }

        /// <summary>Pays down the loan from checking (interest first). Returns an error message or null.</summary>
        public string RepayLoan(double amount)
        {
            if (Loan == null) return "You don't have a personal loan.";
            amount = Math.Min(amount, Math.Min(Math.Max(0, Cash), Math.Round(Loan.Owed, 2)));
            if (amount < 0.01) return "Not enough cash in checking.";
            Pay(-amount, "Loan repayment (Harbor Bank)");
            ApplyToLoan(amount);
            if (Loan.Owed < 0.01) CloseLoan();
            return null;
        }

        void CloseLoan()
        {
            CreditScore = Math.Min(Lending.MaxScore, CreditScore + 20);
            Message("bank", "Your personal loan is fully repaid. Thank you for banking with Harbor Bank! Your credit score is now " + CreditScore + ".");
            Loan = null;
        }

        /// <summary>On the 1st: collect the instalment (plus any arrears) from checking, then savings.</summary>
        void CollectLoanPayment()
        {
            if (Loan == null || Day - Loan.StartDay < Lending.GraceDays) return;
            double due = Math.Round(Math.Min(Loan.Owed, Loan.Payment * (1 + Loan.Missed)), 2);
            double fromCash = Math.Min(Math.Max(0, Cash), due), fromSavings = Math.Min(Savings, due - fromCash);
            if (fromCash + fromSavings >= due - 0.005)
            {
                if (fromCash > 0) Pay(-fromCash, "Loan payment (Harbor Bank)");
                if (fromSavings > 0) { Savings -= fromSavings; LogSavings(-fromSavings, "Loan payment (Harbor Bank)"); }
                ApplyToLoan(due);
                Loan.Paid += 1 + Loan.Missed;
                Loan.Missed = 0;
                CreditScore = Math.Min(Lending.MaxScore, CreditScore + 6);
                if (Loan.Owed < 0.01) CloseLoan();
                else if (Loan.Paid >= Loan.Months) Loan.Payment = Math.Round(Loan.Owed, 2);   // leftover from late fees: due next month
                return;
            }
            Loan.Missed++;
            Loan.Balance += Lending.LateFee;
            CreditScore = Math.Max(Lending.MinScore, CreditScore - 45);
            if (Loan.Missed >= 3) { DefaultOnLoan(); return; }
            Message("bank", "We couldn't collect your loan payment of " + Fmt.Money(due) + ": not enough in checking or savings. A " + Fmt.Money(Lending.LateFee)
                + " late fee was added and your credit score dropped to " + CreditScore + ". " + (3 - Loan.Missed) + " more missed payment" + (Loan.Missed == 2 ? "" : "s") + " and the loan goes into default.");
            Notify("Missed loan payment! Late fee charged.", Pal.Red, Sfx.Error);
        }

        /// <summary>Three missed payments: the bank takes what it can from your accounts and writes off the rest.</summary>
        void DefaultOnLoan()
        {
            double owed = Loan.Owed;
            double fromSavings = Math.Min(Savings, owed);
            if (fromSavings > 0) { Savings -= fromSavings; LogSavings(-fromSavings, "Seized by Harbor Bank (loan default)"); }
            double fromCash = Math.Min(Math.Max(0, Cash), owed - fromSavings);
            if (fromCash > 0) Pay(-fromCash, "Seized by Harbor Bank (loan default)");
            CreditScore = Math.Max(Lending.MinScore, CreditScore - 120);
            LoanBlockedUntil = Day + 180;
            Loan = null;
            Message("bank", "Your personal loan is in default. We collected " + Fmt.Money(fromSavings + fromCash) + " from your accounts and passed the rest to collections. Your credit score is now "
                + CreditScore + " and we can't lend to you again until " + Cal.ShortDate(LoanBlockedUntil) + ".");
            Notify("Loan default: Harbor Bank seized your savings.", Pal.Red, Sfx.Error);
        }

        /// <summary>Takes money out of your company's account.</summary>
        public string OwnerDraw(double amount)
        {
            if (Company == null || Company.Bankrupt) return "You don't run a company.";
            amount = Math.Min(amount, Company.Cash);
            if (amount <= 0) return "The company has no spare cash.";
            Company.Cash -= amount;
            Pay(amount, "Owner draw: " + Company.Name);
            return null;
        }

        // ================================================================== phone battery

        public bool PhoneDead => Battery <= 0;
        public bool PhoneCharging => Location == "home" || Location == "office";
        /// <summary>Notifications reach you if your phone is alive (or you're at your computer).</summary>
        public bool PushAllowed => !PhoneDead || Location == "home";

        void UpdateBattery()
        {
            double eff = PhoneModel >= 1 ? 0.55 : 1.0;
            if (PhoneCharging) Battery = Math.Min(100, Battery + 1.0);
            else Battery = Math.Max(0, Battery - (PhoneActive ? 0.15 : 0.035) * eff);
            int level = Battery <= 0 ? 3 : Battery < 5 ? 2 : Battery < 15 ? 1 : 0;
            if (level > batteryWarn)
            {
                if (level == 1) Notify("Phone battery low (15%). Charge it at home.", Pal.Gold, Sfx.Blip);
                if (level == 2) Notify("Phone battery critical (5%)!", Pal.Red, Sfx.Error);
                if (level == 3) { Toasts.Add(new Toast { Text = "Your phone died. Charge it at home or at the cafe.", Color = Pal.Red }); PlaySfx(Sfx.Error); }
            }
            batteryWarn = level;
        }

        public void UsePowerBank()
        {
            if (PowerBanks <= 0) return;
            PowerBanks--;
            Battery = Math.Min(100, Battery + 50);
            Notify("Power bank used: +50% battery.", Pal.Lime, Sfx.Coin);
        }

        public void DrainPhone(double pct) { Battery = Math.Max(0, Battery - pct); }

        // ================================================================== texting

        public List<int> TextOptions(string id)
        {
            var l = new List<int> { TextKinds.Chat };
            var def = Characters.Get(id);
            if (def != null && def.GivesTips) l.Add(TextKinds.Tip);
            l.Add(TextKinds.Where);
            l.Add(TextKinds.Meet);
            if (IsHired(id)) l.Add(TextKinds.Work);
            if (TalkEvent(id) != null) l.Add(TextKinds.Story);
            return l;
        }

        public bool AwaitingReply(string id) => Replies.Exists(r => r.From == id);

        /// <summary>Sends a quick text. The reply arrives later and syncs to both phone and computer.</summary>
        public string SendText(string id, int kind, Device device)
        {
            if (device == Device.Phone && PhoneDead) return "Your phone is dead.";
            if (device == Device.Laptop && Location != "home") return "The computer is at home.";
            if (!Met(id)) return "You don't have their number.";
            if (AwaitingReply(id)) return "Wait for them to reply first.";
            Messages.Add(new PhoneMessage { Time = Time, From = id, Text = TextKinds.Label(kind), Read = true, Mine = true });
            if (Messages.Count > 200) Messages.RemoveAt(0);
            if (device == Device.Phone) DrainPhone(0.3);
            int h = Hour();
            long due;
            bool awake = h >= 7 && h < 23;
            if (awake) due = Time + 3 + Rng.Range(0, 22);
            else
            {
                int day = Day + (h >= 23 ? 1 : 0);
                due = (long)day * Cal.DayMin + 8 * 60 + Rng.Range(0, 60);
            }
            Replies.Add(new PendingReply { Due = due, From = id, Kind = kind, Slept = !awake });
            return null;
        }

        void ProcessReplies()
        {
            for (int i = 0; i < Replies.Count; i++)
            {
                var r = Replies[i];
                if (r.Due > Time) continue;
                Replies.RemoveAt(i); i--;
                Message(r.From, (r.Slept ? "Sorry, was asleep! " : "") + ReplyText(r.From, r.Kind));
            }
        }

        string ReplyText(string id, int kind)
        {
            var def = Characters.Get(id);
            var st = Chars[id];
            int tier = TickerTown.Rel.Tier(st.Rel);
            const string pre = "";
            switch (kind)
            {
                case TextKinds.Chat:
                    {
                        var pool = def.SmallTalk[Math.Min(tier, def.SmallTalk.Length - 1)];
                        string line = pool[(Day + id.Length + 1) % pool.Length];
                        if (st.LastTextDay != Day)
                        {
                            st.LastTextDay = Day;
                            if (st.Rel < 35 || Rng.Chance(0.5)) AddRel(id, 1, true);
                        }
                        return pre + Interp(line);
                    }
                case TextKinds.Tip:
                    if (st.Rel < TickerTown.Rel.TierMin[1]) return pre + "Ha, we barely know each other! Buy me a coffee first.";
                    if (st.LastTipDay == Day) return pre + "I already told you everything I know today!";
                    return pre + TipText(id);
                case TextKinds.Where:
                    {
                        string loc = WhereIs(id);
                        if (loc != null) return pre + "I'm at " + Locations.Get(loc).Name + " right now." + (tier >= 2 ? " Come say hi!" : "");
                        int h = Hour();
                        if (h >= 23 || h < 6) return "zzz... (they're asleep)";
                        return pre + "Out and about, running errands. Catch you later!";
                    }
                case TextKinds.Meet:
                    {
                        string when = NextSeen(def);
                        if (tier == 0) return pre + "Uh, who is this? ...Oh, right. Maybe? I'm " + (when ?? "around") + ".";
                        return pre + (when != null ? "Sure! I'll be " + when + "." : "My week is packed, sorry!");
                    }
                case TextKinds.Story:
                    {
                        string when = NextSeen(def);
                        return pre + "Not over text. Come find me in person" + (when != null ? " - I'll be " + when : "") + ".";
                    }
                default:
                    {
                        var e = Company?.Staff.Find(x => x.CharId == id);
                        if (e == null) return pre + "Work? What work?";
                        return pre + (e.Morale > 70 ? "Honestly? Best job I've ever had." : e.Morale > 45 ? "Busy, but good. Could use a coffee machine upgrade." : "I'm burning out, boss. Can we talk about my workload?");
                    }
            }
        }

        /// <summary>"at The Daily Grind tomorrow at 7am" - the next time this person is somewhere public.</summary>
        string NextSeen(CharacterDef def)
        {
            for (int d = 0; d < 7; d++)
            {
                int day = Day + d;
                int startH = d == 0 ? Hour() : 0;
                for (int h = startH; h < 24; h++)
                {
                    string loc = def.WhereAt(day, h);
                    if (loc == null) continue;
                    var l = Locations.Get(loc);
                    string dayStr = d == 0 ? "today" : d == 1 ? "tomorrow" : "on " + Cal.WeekdayName(day);
                    return "at " + l.Name + " " + dayStr + " from " + Cal.HourStr(h);
                }
            }
            return null;
        }

        // ================================================================== social

        public bool Met(string id) => Chars.TryGetValue(id, out var c) && c.Met;

        public void SetMet(string id)
        {
            if (!Chars.TryGetValue(id, out var c) || c.Met) return;
            c.Met = true;
        }

        public int MetCount()
        {
            int n = 0;
            foreach (var c in Chars.Values) if (c.Met) n++;
            return n;
        }

        public int Rel(string id) => Chars.TryGetValue(id, out var c) ? c.Rel : 0;

        public int BestRel()
        {
            int b = 0;
            foreach (var c in Chars.Values) b = Math.Max(b, c.Rel);
            return b;
        }

        public void AddRel(string id, int delta, bool quiet = false)
        {
            if (!Chars.TryGetValue(id, out var c)) return;
            int oldTier = TickerTown.Rel.Tier(c.Rel);
            var def = Characters.Get(id);
            int nv = Math.Max(0, Math.Min(100, c.Rel + delta));
            // deeper tiers are unlocked by sharing story moments with this person
            if (delta > 0 && nv >= 60 && c.Rel < 60 && def.Gate59 != null && !Check(def.Gate59)) nv = 59;
            if (delta > 0 && nv >= 85 && c.Rel < 85 && def.Gate84 != null && !Check(def.Gate84)) nv = 84;
            if (delta > 0 && nv < c.Rel) nv = c.Rel;
            c.Rel = nv;
            int newTier = TickerTown.Rel.Tier(c.Rel);
            if (newTier > oldTier)
                Notify(def.Short + " now considers you: " + TickerTown.Rel.TierNames[newTier] + "!", Pal.Pink, Sfx.Heart);
            else if (!quiet && delta != 0)
                Notify(def.Short + (delta > 0 ? " ♥+" + delta : " ♥" + delta), delta > 0 ? Pal.Salmon : Pal.Gray, delta > 0 ? Sfx.Heart : Sfx.Blip);
        }

        public bool IsHired(string id) => Chars.TryGetValue(id, out var c) && c.Hired;

        /// <summary>Where a character is right now, considering story changes and employment.</summary>
        public string WhereIs(string id)
        {
            var def = Characters.Get(id);
            if (def == null) return null;
            int day = Day, h = Hour(), wd = Cal.Weekday(day);
            if (IsHired(id) && Company != null && !Company.Bankrupt)
            {
                bool workHours = wd >= 1 && wd <= 5 && h >= 9 && h < 17;
                if (workHours) return Company.OfficeLevel >= 1 ? "office" : null;
            }
            if (Time >= Story.T(1, 27, 18) && Time < Story.T(1, 27, 23) && (id == "vera" || id == "gus" || id == "rex" || id == "maya" || id == "helena" || id == "theo")) return "hall";
            if (Time >= Story.T(12, 20, 18) && Time < Story.T(12, 20, 23) && (Met(id) || id == "theo")) return "hall";
            if (id == "rex" && HasFlag("ptlx_scandal")) return h >= 17 ? "bar" : null;
            if (id == "jules" && HasFlag("jules_quit") && def.WhereAt(day, h) == "exchange") return "cafe";
            if (id == "priya" && HasFlag("priya_open") && !IsHired(id) && wd >= 1 && wd <= 5 && h >= 10 && h < 16) return "cafe";
            if (id == "maya" && HasFlag("pixelpop_sold") && def.WhereAt(day, h) == "tower") return "cafe";
            string loc = def.WhereAt(day, h);
            if (loc == null) return null;
            var ld = Locations.Get(loc);
            if (ld != null && !ld.IsOpen(Time)) return null;
            return loc;
        }

        public List<string> CharactersAt(string loc)
        {
            var l = new List<string>();
            foreach (var c in Characters.All) if (WhereIs(c.Id) == loc) l.Add(c.Id);
            return l;
        }

        public bool TalkedToday(string id) => Chars[id].LastTalkDay == Day;

        /// <summary>Daily small talk. Returns the line to show.</summary>
        public string SmallTalk(string id)
        {
            var def = Characters.Get(id);
            var st = Chars[id];
            int tier = TickerTown.Rel.Tier(st.Rel);
            var pool = def.SmallTalk[Math.Min(tier, def.SmallTalk.Length - 1)];
            string line = pool[(Day + id.Length) % pool.Length];
            if (st.LastTalkDay != Day)
            {
                st.LastTalkDay = Day;
                int gain = st.Rel < 35 ? 2 : st.Rel < 60 ? 1 : Rng.Chance(st.Rel < 85 ? 0.5 : 0.25) ? 1 : 0;
                if (gain > 0) AddRel(id, gain);
            }
            Advance(15);
            return Interp(line);
        }

        public string GiftReaction(string id, string item, out int delta)
        {
            var def = Characters.Get(id);
            var st = Chars[id];
            int baseD = 1;
            if (Array.IndexOf(def.Loves, item) >= 0) baseD = 7;
            else if (Array.IndexOf(def.Likes, item) >= 0) baseD = 4;
            else if (Array.IndexOf(def.Dislikes, item) >= 0) baseD = -4;
            delta = baseD > 0 ? Math.Max(1, (int)Math.Round(baseD * (1 - st.Rel / 200.0))) : baseD;
            Items[item]--;
            if (Items[item] <= 0) Items.Remove(item);
            st.LastGiftDay = Day;
            AddRel(id, delta);
            var name = TickerTown.Items.Get(item)?.Name ?? item;
            if (baseD >= 7) return "For me? A " + name.ToLowerInvariant() + "! I absolutely love this. Thank you!";
            if (baseD >= 4) return "Oh, a " + name.ToLowerInvariant() + ". That's really thoughtful. Thanks!";
            if (delta < 0) return "...A " + name.ToLowerInvariant() + ". Huh. Thanks, I guess.";
            return "A " + name.ToLowerInvariant() + "? That's nice of you. Thanks.";
        }

        public bool CanGift(string id) => Day - Chars[id].LastGiftDay >= 7;
        public bool CanTip(string id) => Characters.Get(id).GivesTips && Rel(id) >= TickerTown.Rel.TierMin[1] && Chars[id].LastTipDay != Day;

        /// <summary>Generates a (possibly wrong) market tip from a character.</summary>
        public string Tip(string id)
        {
            string t = TipText(id);
            Advance(10);
            return t;
        }

        string TipText(string id)
        {
            var def = Characters.Get(id);
            Chars[id].LastTipDay = Day;
            var cands = new List<Stock>();
            foreach (var s in Market.Stocks)
            {
                if (s.Delisted || s.IsPlayerCompany) continue;
                if (id == "priya" && s.Sector != Sector.Tech && s.Sector != Sector.Media) continue;
                if (id == "penny" && s.Board != Board.Venture) continue;
                cands.Add(s);
            }
            var pick = cands[Rng.Range(0, cands.Count)];
            bool earningsSoon = pick.NextEarningsDay >= Day && pick.NextEarningsDay - Day <= 30;
            double signal = earningsSoon ? pick.QuarterBias : Math.Log(pick.Fair * Math.Exp(pick.Sentiment * 0.3) / pick.Price);
            bool up = signal >= 0;
            double acc = def.Reliability + TickerTown.Rel.Tier(Rel(id)) * 0.04;
            if (!Rng.Chance(acc)) up = !up;
            string intro = Rng.Pick(def.TipIntro);
            string body;
            if (earningsSoon)
                body = pick.Name + " (" + pick.Ticker + ") will " + (up ? "beat" : "miss") + " on earnings, " + Cal.ShortDate(pick.NextEarningsDay) + ".";
            else
                body = pick.Name + " (" + pick.Ticker + ") looks " + (up ? "undervalued. Could climb from here." : "overpriced. I'd expect it to slide.");
            return intro + " " + body;
        }

        // ================================================================== story

        public bool HasFlag(string f) => Flags.Contains(f);
        public void SetFlag(string f) => Flags.Add(f);
        public bool IsDone(string id) => Done.Contains(id);
        public double Var(string k) => Vars.TryGetValue(k, out var v) ? v : 0;
        public void SetDay(string k) => Vars[k] = Day;
        public int DaysSince(string k) => Vars.TryGetValue(k, out var v) ? Day - (int)v : -9999;

        void CheckStory()
        {
            foreach (var e in Story.Events)
            {
                if (Done.Contains(e.Id)) continue;
                if (e.Trig == Trig.Phone)
                {
                    if (e.When(this))
                    {
                        Done.Add(e.Id);
                        Message(e.Who, e.Text);
                        e.Do?.Invoke(this);
                    }
                }
                else if (e.Trig == Trig.World)
                {
                    if (e.When(this)) { Done.Add(e.Id); e.Do?.Invoke(this); }
                }
                else if (e.Trig == Trig.Cutscene)
                {
                    if (!PendingCutscenes.Contains(e.Id) && e.When(this)) PendingCutscenes.Add(e.Id);
                }
            }
        }

        void CheckGoals()
        {
            foreach (var ch in Story.Chapters)
            {
                if (ch.Number > Chapter) break;
                foreach (var g in ch.Goals)
                {
                    if (GoalsDone.Contains(g.Id)) continue;
                    if (!g.Done(this)) continue;
                    GoalsDone.Add(g.Id);
                    Pay(g.Reward, "Goal reward: " + g.Text);
                    Notify("Goal complete: " + g.Text + "  (+" + Fmt.Money(g.Reward) + ")", Pal.Gold, Sfx.Fanfare);
                }
            }
        }

        /// <summary>Highest-priority available Talk event for a character, or null.</summary>
        public StoryEvent TalkEvent(string id)
        {
            if (!Met(id)) return null;
            StoryEvent best = null;
            foreach (var e in Story.Events)
            {
                if (e.Trig != Trig.Talk || e.Who != id || Done.Contains(e.Id)) continue;
                if (!e.When(this)) continue;
                if (best == null || e.Priority > best.Priority) best = e;
            }
            return best;
        }

        public StoryEvent ArriveEvent(string loc)
        {
            foreach (var e in Story.Events)
            {
                if (e.Trig != Trig.Arrive || e.Who != loc || Done.Contains(e.Id)) continue;
                if (e.When(this)) return e;
            }
            return null;
        }

        public void MarkDone(string id) { Done.Add(id); PendingCutscenes.Remove(id); }

        // ================================================================== dialogue effects

        public string Interp(string s)
        {
            if (s == null) return "";
            return s.Replace("$name", PlayerName).Replace("$company", Company?.Name ?? "your company").Replace("$ticker", Company?.Ticker ?? "your stock");
        }

        public void ApplyEffect(string effect)
        {
            var t = DialogueParser.Tokens(effect);
            if (t.Count == 0) return;
            switch (t[0])
            {
                case "rel": AddRel(t[1], int.Parse(t[2], CultureInfo.InvariantCulture)); break;
                case "flag": SetFlag(t[1]); break;
                case "unflag": Flags.Remove(t[1]); break;
                case "cash":
                    {
                        double d = double.Parse(t[1], CultureInfo.InvariantCulture);
                        Pay(d, d >= 0 ? "Received" : "Paid");
                        Notify((d >= 0 ? "+" : "") + Fmt.Money(d), d >= 0 ? Pal.Gold : Pal.Salmon, Sfx.Coin);
                        break;
                    }
                case "met": SetMet(t[1]); break;
                case "rig": Rig = Math.Max(Rig, int.Parse(t[1], CultureInfo.InvariantCulture)); break;
                case "news":
                    {
                        var s = Market.Get(t[1]);
                        double mv = double.Parse(t[2], CultureInfo.InvariantCulture);
                        if (s != null && !s.Delisted) Market.NewsShock(s, mv, MarketOpenNow());
                        PostNews(string.Join(" ", t.GetRange(3, t.Count - 3)), t[1], mv >= 0 ? 1 : -1, true);
                        break;
                    }
                case "growth": { var s = Market.Get(t[1]); if (s != null) s.Growth += double.Parse(t[2], CultureInfo.InvariantCulture); break; }
                case "setday": SetDay(t[1]); break;
                case "var": Vars[t[1]] = double.Parse(t[2], CultureInfo.InvariantCulture); break;
                case "msg": Message(t[1], string.Join(" ", t.GetRange(2, t.Count - 2))); break;
                case "sfx":
                    if (Enum.TryParse(t[1], true, out Sfx sfx)) PlaySfx(sfx);
                    break;
                case "time": Advance(int.Parse(t[1], CultureInfo.InvariantCulture)); break;
                case "call": Call(t[1]); break;
                default: throw new FormatException("Unknown effect: " + effect);
            }
        }

        public bool Check(string cond)
        {
            if (string.IsNullOrWhiteSpace(cond)) return true;
            foreach (var part in cond.Split('&'))
            {
                var p = part.Trim();
                bool neg = p.StartsWith("!");
                if (neg) p = p.Substring(1).Trim();
                bool r = CheckOne(p);
                if (neg) r = !r;
                if (!r) return false;
            }
            return true;
        }

        static bool Cmp(double a, string op, double b)
        {
            switch (op)
            {
                case ">=": return a >= b;
                case "<=": return a <= b;
                case ">": return a > b;
                case "<": return a < b;
                case "==": return Math.Abs(a - b) < 1e-9;
                default: throw new FormatException("Bad operator " + op);
            }
        }

        bool CheckOne(string c)
        {
            var t = DialogueParser.Tokens(c);
            switch (t[0])
            {
                case "flag": return HasFlag(t[1]);
                case "rel": return Cmp(Rel(t[1]), t[2], double.Parse(t[3], CultureInfo.InvariantCulture));
                case "cash": return Cmp(Cash, t[1], double.Parse(t[2], CultureInfo.InvariantCulture));
                case "nw": return Cmp(NetWorth(), t[1], double.Parse(t[2], CultureInfo.InvariantCulture));
                case "own": return Cmp(Ownership(t[1]), t[2], double.Parse(t[3], CultureInfo.InvariantCulture));
                case "holds": return Qty(t[1]) > 0;
                case "chapter": return Cmp(Chapter, t[1], double.Parse(t[2], CultureInfo.InvariantCulture));
                case "company": return Company != null && !Company.Bankrupt;
                case "listed": return Company != null && Company.Listed;
                case "hired": return IsHired(t[1]);
                case "met": return Met(t[1]);
                case "done": return IsDone(t[1]);
                default: throw new FormatException("Unknown condition: " + c);
            }
        }

        void Call(string name)
        {
            switch (name)
            {
                case "nimbus_deal":
                    if (Company != null) { Company.NimbusDeal = true; Company.Customers += 300; Notify("Nimbus partnership signed! +300 customers", Pal.Lime, Sfx.Fanfare); }
                    break;
                case "okfd_sell":
                    {
                        var s = Market.Get("OKFD");
                        Market.NewsShock(s, 0.24, MarketOpenNow(), 1.0);
                        PostNews("Okafor Foods agrees to Metro Mart takeover at a 30% premium", "OKFD", 1, true);
                        SetFlag("okfd_sold");
                        SetDay("okfd_sold_day");
                        Delist(s, 0.0, "Okafor Foods acquired by Metro Mart; shareholders paid out");
                        Market.NewsShock(Market.Get("MMRT"), -0.03, MarketOpenNow());
                        break;
                    }
                case "helena_placement":
                    {
                        var s = Market.Get("HLXG");
                        double px = s.Price * 0.9;
                        long q = (long)(50000 / px);
                        Pay(-q * px, "Private placement: HLXG");
                        if (!Positions.TryGetValue("HLXG", out var p)) { p = new Position { Ticker = "HLXG" }; Positions["HLXG"] = p; }
                        if (p.Qty >= 0) { p.AvgCost = (p.AvgCost * p.Qty + q * px) / (p.Qty + q); p.Qty += q; }
                        s.Shares += q;
                        Notify("Bought " + Fmt.Int(q) + " HLXG at " + Fmt.Price(px) + " in a private placement", Pal.Lime, Sfx.Buy);
                        CheckOwnershipTier(s);
                        break;
                    }
                case "fine_small":
                case "fine_big":
                    {
                        double profit = Var("insider_cost") * 0.15;
                        double fine = Math.Round((25000 + profit) * (name == "fine_big" ? 2 : 1));
                        Pay(-fine, "Securities Commission fine");
                        SetFlag("fined");
                        Notify("Securities Commission fine: -" + Fmt.Money(fine), Pal.Red, Sfx.Error);
                        break;
                    }
                case "pxpg_block":
                    {
                        SetFlag("pixelpop_resolved"); SetFlag("pxpg_independent");
                        var s = Market.Get("PXPG");
                        Market.NewsShock(s, -0.10, MarketOpenNow());
                        PostNews("Pixelpop shareholders reject Nimbus takeover", "PXPG", -1, true);
                        break;
                    }
                case "pxpg_sell":
                    SellPixelpop();
                    break;
                default: throw new FormatException("Unknown call: " + name);
            }
        }

        public void SellPixelpop()
        {
            if (HasFlag("pixelpop_resolved")) return;
            SetFlag("pixelpop_resolved"); SetFlag("pixelpop_sold"); SetDay("pxpg_sold_day");
            var s = Market.Get("PXPG");
            Delist(s, 0.35, "Nimbus Systems acquires Pixelpop Studios at a 35% premium");
            Market.NewsShock(Market.Get("NMBS"), 0.02, MarketOpenNow());
        }

        // ================================================================== company

        public static string MakeTicker(string name, Market m)
        {
            var sb = new StringBuilder();
            foreach (char c in name.ToUpperInvariant()) if (c >= 'A' && c <= 'Z') sb.Append(c);
            string letters = sb.Length > 0 ? sb.ToString() : "MINE";
            string cons = "";
            foreach (char c in letters) if ("AEIOU".IndexOf(c) < 0 || cons.Length == 0) cons += c;
            string baseT = (cons.Length >= 4 ? cons : letters + "XXXX").Substring(0, 4);
            string t = baseT;
            int i = 0;
            while (m.Get(t) != null && i < 26) { t = baseT.Substring(0, 3) + (char)('A' + i); i++; }
            return t;
        }

        public string FoundCompany(string name, int sectorIndex, double capital)
        {
            if (Company != null && !Company.Bankrupt) return "You already run a company.";
            if (Cash < capital + PlayerCompany.FoundingFee) return "Not enough cash.";
            var prof = PlayerCompany.Sectors[sectorIndex];
            Pay(-PlayerCompany.FoundingFee, "Company registration fee");
            Pay(-capital, "Starting capital: " + name.Trim());
            Company = new PlayerCompany
            {
                Name = name.Trim(),
                Ticker = MakeTicker(name, Market),
                Sector = prof.Sector,
                FoundedDay = Day,
                Cash = capital,
            };
            Company.RefreshCandidates(this);
            Company.RecomputeValuation();
            Notify(Company.Name + " is officially registered!", Pal.Gold, Sfx.Fanfare);
            PostNews("New startup " + Company.Name + " registered by local trader " + PlayerName, null, 1, false);
            return null;
        }

        public void InjectCapital(double amount)
        {
            if (Company == null || amount > Cash) return;
            Pay(-amount, "Invested in " + Company.Name);
            Company.Cash += amount;
        }

        public void RecruitFriend(string id, double salary, double equity)
        {
            var def = Characters.Get(id);
            var e = new Employee { Name = def.Name, CharId = id, Look = def.Look, Role = def.Hire.Role, Skill = def.Hire.Skill, TraitKnown = true };
            Company.Hire(this, e, salary, equity);
            Chars[id].Hired = true;
            AddRel(id, 5);
        }

        public bool CanRecruit(string id)
        {
            var def = Characters.Get(id);
            if (def?.Hire == null || Company == null || Company.Bankrupt || IsHired(id)) return false;
            if (Company.Staff.Count >= Company.Capacity) return false;
            if (def.Hire.NeedFlag != null && !HasFlag(def.Hire.NeedFlag)) return false;
            return Rel(id) >= def.Hire.NeedRel;
        }

        public bool CanPitch(string id)
        {
            var def = Characters.Get(id);
            return def != null && def.InvestCap > 0 && Company != null && !Company.Listed && !Company.Bankrupt
                && !Chars[id].Invested && Rel(id) >= TickerTown.Rel.TierMin[2] && Company.Version >= 1;
        }

        /// <summary>The investment a character would offer: amount and the valuation they'd accept.</summary>
        public void PitchOffer(string id, out double amount, out double valuation)
        {
            var def = Characters.Get(id);
            double relMult = 0.5 + Rel(id) / 100.0;
            amount = Math.Round(Math.Min(def.InvestCap, Math.Max(15000, Company.Valuation * 0.15) * relMult) / 1000) * 1000;
            valuation = Math.Max(Company.Valuation, 150000) * (0.8 + Rel(id) / 250.0);
        }

        public void AcceptInvestment(string id, double amount, double valuation)
        {
            var def = Characters.Get(id);
            double saveVal = Company.Valuation;
            Company.Valuation = valuation;
            Company.TakeInvestment(def.Name, id, amount);
            Chars[id].Invested = true;
            Notify(def.Short + " invested " + Fmt.MoneyShort(amount) + " in " + Company.Name, Pal.Gold, Sfx.Coin);
        }

        /// <summary>Takes the company public. Returns the first-day opening price.</summary>
        public double DoIpo(double floatFrac, double secondaryFrac, double price)
        {
            var c = Company;
            long newShares = (long)(floatFrac * c.TotalShares / (1 - floatFrac));
            long secondary = (long)(c.FounderShares * secondaryFrac);
            double feeRate = HasFlag("theo_underwriter") || c.HasPerk("underwriter", this) ? 0.03 : 0.07;
            double primaryProceeds = newShares * price;
            c.Cash += primaryProceeds * (1 - feeRate);
            c.TotalShares += newShares;
            c.FounderShares -= secondary;
            Pay(secondary * price * (1 - feeRate), "Sold founder shares in IPO");
            c.Listed = true;
            c.IpoDay = Day;
            c.IpoPrice = price;
            c.LockupEndDay = Day + 90;
            SetDay("ipo_day");

            double hype = c.Hype(this);
            double demand = hype / 50.0;
            double pop = (demand - 1) * 0.18 + Rng.Gauss() * 0.06;
            var s = new Stock
            {
                Ticker = c.Ticker, Name = c.Name, Ceo = PlayerName, Blurb = "Your company. " + c.Profile.Label + ".",
                Sector = c.Sector, Board = Board.Venture, Shares = c.TotalShares, Beta = 1.2, Vol = 0.55, Growth = 0.15, FairVol = 0.0,
                DivYield = 0, JumpRate = 2, Profitable = c.LastRevenue > c.LastExpenses, EarningsOffset = 16, IsPlayerCompany = true,
                Price = price, PrevClose = price, Open = price, High = price, Low = price, Fair = c.SharePrice * (0.8 + demand * 0.2),
                AvgVolume = c.TotalShares * 0.015,
            };
            s.Sentiment = Math.Log(price * Math.Exp(pop) / Math.Max(0.01, s.Fair)) * 0.8;
            for (int i = 0; i < 5; i++) s.Daily.Add(new Bar { Day = Day - 5 + i, O = (float)price, H = (float)price, L = (float)price, C = (float)price, V = 0 });
            Market.Add(s);
            Market.ApplyShock(s, pop, MarketOpenNow());
            if (MarketOpenNow()) { s.IntradayCount = 1; s.Intraday[0] = (float)s.Price; s.High = Math.Max(s.High, s.Price); s.Low = Math.Min(s.Low, s.Price); }
            var pos = new Position { Ticker = c.Ticker, Qty = c.FounderShares, AvgCost = 0, Locked = c.FounderShares };
            Positions[c.Ticker] = pos;
            c.FounderShares = 0; // now held as a portfolio position
            OwnTier[c.Ticker] = 3;
            PostNews(c.Name + " (" + c.Ticker + ") rings the bell! IPO priced at " + Fmt.Price(price), c.Ticker, 1, true);
            return price * Math.Exp(pop);
        }

        // ================================================================== notifications

        public void Notify(string text, uint color, Sfx sfx = Sfx.Notify)
        {
            Toasts.Add(new Toast { Text = text, Color = color });
            if (Toasts.Count > 6) Toasts.RemoveAt(0);
            PlaySfx(sfx);
        }

        public void PlaySfx(Sfx s) { if (SfxQueue.Count < 8) SfxQueue.Add(s); }

        public void Message(string from, string text)
        {
            Messages.Add(new PhoneMessage { Time = Time, From = from, Text = Interp(text) });
            if (Messages.Count > 200) Messages.RemoveAt(0);
            string who = Characters.Get(from)?.Short ?? (from == "bank" ? "Harbor Bank" : from == "broker" ? "TickerTrade" : from);
            if (PushAllowed) Notify("New message from " + who, Pal.Cyan, Sfx.Notify);
        }

        public int UnreadMessages()
        {
            int n = 0;
            foreach (var m in Messages) if (!m.Read) n++;
            return n;
        }

        public void PostNews(string text, string ticker, int tone, bool major)
            => PostNews(text, ticker, tone, major, ticker == null ? NewsCat.Market : NewsCat.Company, null);

        public void PostNews(string text, string ticker, int tone, bool major, string category, string body, string ticker2 = null)
        {
            News.Add(new NewsItem { Time = Time, Text = Interp(text), Ticker = ticker, Tone = tone, Major = major, Category = category, Body = body, Ticker2 = ticker2 });
            if (News.Count > 300) News.RemoveAt(0);
            if (major && category != NewsCat.Company && PushAllowed && (ticker == null || Held(ticker) || (ticker2 != null && Held(ticker2)) || category == NewsCat.Ipo || category == NewsCat.Deal))
                Notify("BREAKING: " + Interp(text), tone > 0 ? Pal.Lime : tone < 0 ? Pal.Salmon : Pal.Cyan, Sfx.Notify);
        }

        // ================================================================== persistence

        public JNode ToJson()
        {
            var o = JNode.NewObj();
            o.Set("v", 1).Set("seed", (double)(Seed & 0xFFFFFFFFFFFFUL)).Set("rng", Rng.State.ToString(CultureInfo.InvariantCulture)).Set("rsp", Rng.Spare).Set("rhs", Rng.HasSpare).Set("time", Time)
             .Set("name", PlayerName).Set("cash", Cash).Set("loc", Location).Set("rig", Rig).Set("home", HomeLevel)
             .Set("noi", NextOrderId).Set("ch", Chapter).Set("rpnl", RealizedPnl).Set("div", Dividends).Set("peak", PeakNetWorth).Set("tc", TradeCount);
            o.Set("market", Market.ToJson());
            var pos = JNode.NewArr(); foreach (var p in Positions.Values) pos.Add(p.ToJson()); o.Set("pos", pos);
            var ord = JNode.NewArr(); foreach (var p in Orders) ord.Add(p.ToJson()); o.Set("orders", ord);
            var tr = JNode.NewArr(); foreach (var p in Trades) tr.Add(p.ToJson()); o.Set("trades", tr);
            var it = JNode.NewObj(); foreach (var kv in Items) it.Set(kv.Key, kv.Value); o.Set("items", it);
            o.Set("flags", JNode.Strings(Flags)).Set("done", JNode.Strings(Done)).Set("goals", JNode.Strings(GoalsDone));
            var vars = JNode.NewObj(); foreach (var kv in Vars) vars.Set(kv.Key, kv.Value); o.Set("vars", vars);
            var ch = JNode.NewObj(); foreach (var kv in Chars) ch.Set(kv.Key, kv.Value.ToJson()); o.Set("chars", ch);
            if (Company != null) o.Set("company", Company.ToJson());
            var nw = JNode.NewArr(); foreach (var p in News) nw.Add(p.ToJson()); o.Set("news", nw);
            var ms = JNode.NewArr(); foreach (var p in Messages) ms.Add(p.ToJson()); o.Set("msgs", ms);
            var nh = JNode.NewArr(); foreach (var v in NetWorthHist) nh.Add(JNode.Of(Math.Round(v))); o.Set("nwh", nh);
            var ot = JNode.NewObj(); foreach (var kv in OwnTier) ot.Set(kv.Key, kv.Value); o.Set("ot", ot);
            o.Set("pcs", JNode.Strings(PendingCutscenes)).Set("pcd", JNode.Strings(PendingCards));
            o.Set("events", Events.ToJson()).Set("sav", Savings).Set("bat", Battery).Set("pm", PhoneModel).Set("pb", PowerBanks);
            var led = JNode.NewArr(); foreach (var e in Ledger) led.Add(e.ToJson()); o.Set("ledger", led);
            var esc = JNode.NewObj(); foreach (var kv in IpoEscrow) esc.Set(kv.Key, kv.Value); o.Set("escrow", esc);
            var rep = JNode.NewArr(); foreach (var r in Replies) rep.Add(r.ToJson()); o.Set("replies", rep);
            if (Loan != null) o.Set("loan", Loan.ToJson());
            o.Set("cs", CreditScore).Set("lbu", LoanBlockedUntil);
            return o;
        }

        public static World FromJson(JNode o)
        {
            var w = new World();
            w.Seed = (ulong)o["seed"].L();
            w.Rng = new Rng(ulong.Parse(o["rng"].S("1"), CultureInfo.InvariantCulture)) { Spare = o["rsp"].D(), HasSpare = o["rhs"].B() };
            w.Time = o["time"].L();
            w.PlayerName = o["name"].S("Alex");
            w.Cash = o["cash"].D();
            w.Location = o["loc"].S("home");
            w.Rig = o["rig"].I(); w.HomeLevel = o["home"].I();
            w.NextOrderId = o["noi"].I(1); w.Chapter = o["ch"].I(1);
            w.RealizedPnl = o["rpnl"].D(); w.Dividends = o["div"].D(); w.PeakNetWorth = o["peak"].D(10000); w.TradeCount = o["tc"].I();
            w.Market.FromJson(o["market"]);
            foreach (var p in o["pos"].Items()) { var ps = Position.FromJson(p); w.Positions[ps.Ticker] = ps; }
            foreach (var p in o["orders"].Items()) w.Orders.Add(Order.FromJson(p));
            foreach (var p in o["trades"].Items()) w.Trades.Add(TradeRecord.FromJson(p));
            if (o["items"].Type == JType.Obj) foreach (var kv in o["items"].Obj) w.Items[kv.Key] = kv.Value.I();
            foreach (var f in o["flags"].StrList()) w.Flags.Add(f);
            foreach (var f in o["done"].StrList()) w.Done.Add(f);
            foreach (var f in o["goals"].StrList()) w.GoalsDone.Add(f);
            if (o["vars"].Type == JType.Obj) foreach (var kv in o["vars"].Obj) w.Vars[kv.Key] = kv.Value.D();
            foreach (var c in Characters.All) w.Chars[c.Id] = o["chars"].Has(c.Id) ? CharState.FromJson(o["chars"][c.Id]) : new CharState();
            if (o.Has("company")) w.Company = PlayerCompany.FromJson(o["company"]);
            foreach (var p in o["news"].Items()) w.News.Add(NewsItem.FromJson(p));
            foreach (var p in o["msgs"].Items()) w.Messages.Add(PhoneMessage.FromJson(p));
            foreach (var v in o["nwh"].Items()) w.NetWorthHist.Add((float)v.D());
            if (o["ot"].Type == JType.Obj) foreach (var kv in o["ot"].Obj) w.OwnTier[kv.Key] = kv.Value.I();
            w.PendingCutscenes.AddRange(o["pcs"].StrList());
            w.PendingCards.AddRange(o["pcd"].StrList());
            if (o.Has("events")) w.Events = EventDirector.FromJson(o["events"]);
            w.Savings = o["sav"].D(); w.Battery = o["bat"].D(100); w.PhoneModel = o["pm"].I(); w.PowerBanks = o["pb"].I();
            foreach (var e in o["ledger"].Items()) w.Ledger.Add(LedgerEntry.FromJson(e));
            if (o["escrow"].Type == JType.Obj) foreach (var kv in o["escrow"].Obj) w.IpoEscrow[kv.Key] = kv.Value.D();
            foreach (var e in o["replies"].Items()) w.Replies.Add(PendingReply.FromJson(e));
            if (o.Has("loan")) w.Loan = PersonalLoan.FromJson(o["loan"]);
            w.CreditScore = o["cs"].I(Lending.StartScore); w.LoanBlockedUntil = o["lbu"].I(-1);
            w.Hook();
            return w;
        }
    }
}
