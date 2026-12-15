using System;
using System.Collections.Generic;

namespace TickerTown
{
    public sealed class Employee
    {
        public string Name, CharId, Trait;
        public Look Look;
        public Role Role;
        public int Skill;
        public double Salary;
        public double Morale = 70;
        public long EquityShares;
        public bool TraitKnown;
        public int HiredDay;
        public int LowWeeks;
        public bool WantsRaise;

        public bool IsFriend => CharId != null;

        public JNode ToJson() => JNode.NewObj().Set("n", Name).Set("c", CharId).Set("tr", Trait).Set("lk", Look.ToJson()).Set("r", (int)Role)
            .Set("s", Skill).Set("sal", Salary).Set("m", Morale).Set("eq", EquityShares).Set("tk", TraitKnown).Set("hd", HiredDay)
            .Set("lw", LowWeeks).Set("wr", WantsRaise);

        public static Employee FromJson(JNode o) => new Employee
        {
            Name = o["n"].S(), CharId = o["c"].S(), Trait = o["tr"].S(), Look = Look.FromJson(o["lk"]), Role = (Role)o["r"].I(),
            Skill = o["s"].I(), Salary = o["sal"].D(), Morale = o["m"].D(70), EquityShares = o["eq"].L(), TraitKnown = o["tk"].B(),
            HiredDay = o["hd"].I(), LowWeeks = o["lw"].I(), WantsRaise = o["wr"].B()
        };
    }

    public sealed class Candidate
    {
        public Employee E;
        public int SkillLo, SkillHi;
        public bool Interviewed;
        public double Ask;

        public JNode ToJson() => JNode.NewObj().Set("e", E.ToJson()).Set("lo", SkillLo).Set("hi", SkillHi).Set("iv", Interviewed).Set("a", Ask);
        public static Candidate FromJson(JNode o) => new Candidate { E = Employee.FromJson(o["e"]), SkillLo = o["lo"].I(), SkillHi = o["hi"].I(), Interviewed = o["iv"].B(), Ask = o["a"].D() };
    }

    public sealed class Investor
    {
        public string Name, CharId;
        public long Shares;
        public JNode ToJson() => JNode.NewObj().Set("n", Name).Set("c", CharId).Set("s", Shares);
        public static Investor FromJson(JNode o) => new Investor { Name = o["n"].S(), CharId = o["c"].S(), Shares = o["s"].L() };
    }

    public struct WeekRecord
    {
        public int Day;
        public double Revenue, Expenses, Customers, Cash, Valuation;
    }

    public sealed class SectorProfile
    {
        public Sector Sector;
        public string Label, Product, Pitch;
        public double PricePerCustomer; // weekly revenue per customer
        public double DevNeed;          // engineering points per version
        public double Multiple;         // revenue multiple for valuation
    }

    public static class Traits
    {
        public static readonly string[] All = { "Workaholic", "Flaky", "Visionary", "Leaker", "Mentor", "Negotiator", "Steady" };

        public static string Describe(string t)
        {
            switch (t)
            {
                case "Workaholic": return "+30% output, morale drains faster";
                case "Flaky": return "Output varies wildly week to week";
                case "Visionary": return "Raises product quality";
                case "Leaker": return "Gossips to the press; brand suffers";
                case "Mentor": return "Teammates slowly improve";
                case "Negotiator": return "+5% revenue";
                case "Steady": return "Morale never drops below 50";
                default: return "";
            }
        }
    }

    /// <summary>The player's own company: staff, product, customers, funding and (eventually) a listing.</summary>
    public sealed class PlayerCompany
    {
        public static readonly List<SectorProfile> Sectors = new List<SectorProfile>
        {
            new SectorProfile { Sector = Sector.Tech, Label = "Software", Product = "App", PricePerCustomer = 8, DevNeed = 140, Multiple = 6, Pitch = "High margins, slow to build, rich valuations." },
            new SectorProfile { Sector = Sector.Finance, Label = "Fintech", Product = "Platform", PricePerCustomer = 10, DevNeed = 160, Multiple = 5.5, Pitch = "Pricey to build, lucrative customers." },
            new SectorProfile { Sector = Sector.Media, Label = "Games & Media", Product = "Game", PricePerCustomer = 5, DevNeed = 110, Multiple = 4.5, Pitch = "Hit-driven. Viral moments matter." },
            new SectorProfile { Sector = Sector.Food, Label = "Food Brand", Product = "Snack Line", PricePerCustomer = 4, DevNeed = 70, Multiple = 3, Pitch = "Quick to launch, steady but modest value." },
            new SectorProfile { Sector = Sector.Retail, Label = "Fashion Label", Product = "Collection", PricePerCustomer = 4.5, DevNeed = 60, Multiple = 2.5, Pitch = "Fast collections, fickle customers." },
        };

        public static readonly string[] OfficeNames = { "Home Office", "Small Office", "Full Floor" };
        public static readonly int[] OfficeCapacity = { 3, 8, 20 };
        public static readonly double[] OfficeRent = { 0, 2500, 8000 };
        public static readonly double[] OfficeSetup = { 0, 15000, 60000 };
        public const double FoundingFee = 5000;
        public const double AuditCost = 40000;
        public const double BankUnderwriterFee = 150000;

        public string Name, Ticker;
        public Sector Sector;
        public int FoundedDay;
        public double Cash;
        public int OfficeLevel;
        public List<Employee> Staff = new List<Employee>();
        public List<Candidate> Candidates = new List<Candidate>();
        public List<Investor> Investors = new List<Investor>();
        public int Version;
        public double DevProgress, Quality, Customers, Brand = 10;
        public int Focus = 0; // 0 Build, 1 Grow, 2 Profit
        public double Marketing = 500;
        public double Loan;
        public long TotalShares = 10000000, FounderShares = 10000000;
        public bool Listed, AuditDone, Bankrupt;
        public int AuditReadyDay = -1, IpoDay = -1, LockupEndDay = -1;
        public double Valuation = 10000;
        public double LastRevenue, LastExpenses;
        public double QuarterRevenue, LastQuarterRevenue;
        public List<WeekRecord> History = new List<WeekRecord>();
        public int WeeksInRed;
        public bool NimbusDeal;
        public double IpoPrice;

        public SectorProfile Profile
        {
            get { foreach (var p in Sectors) if (p.Sector == Sector) return p; return Sectors[0]; }
        }

        public int Capacity => OfficeCapacity[OfficeLevel];
        public double FounderStake => TotalShares > 0 ? FounderShares / (double)TotalShares : 0;
        public double WeeklyPayroll { get { double s = 0; foreach (var e in Staff) s += e.Salary / 52; return s; } }
        public double WeeklyRent => OfficeRent[OfficeLevel];
        public string ProductName => Profile.Product + (Version > 0 ? " v" + Version : "");
        public double DevNeed => Profile.DevNeed * (1 + Version * 0.35);
        public bool ProductReady => DevProgress >= DevNeed;
        public double SharePrice => TotalShares > 0 ? Valuation / TotalShares : 0;

        public bool HasPerk(string perk, World w)
        {
            foreach (var e in Staff)
            {
                if (e.CharId == null) continue;
                var d = Characters.Get(e.CharId);
                if (d?.Hire != null && d.Hire.Perk == perk) return true;
            }
            return false;
        }

        double Output(Role r)
        {
            double sum = 0;
            foreach (var e in Staff)
            {
                if (e.Role != r) continue;
                double o = e.Skill * (0.5 + e.Morale / 100.0);
                if (e.Trait == "Workaholic") o *= 1.3;
                sum += o;
            }
            return sum;
        }

        // ----------------------------------------------------------------- weekly simulation

        /// <summary>Runs one week of business. Returns notable events for the player.</summary>
        public List<string> WeeklyTick(World w)
        {
            var notes = new List<string>();
            var r = w.Rng;
            var prof = Profile;
            if (Bankrupt) return notes;

            // flaky staff
            double flakyMult = 1;
            foreach (var e in Staff) if (e.Trait == "Flaky") flakyMult = 0.5 + r.Next() * 0.5;

            double eng = Output(Role.Engineering) * flakyMult;
            double sales = Output(Role.Sales);
            double mkt = Output(Role.Marketing);
            double fin = Output(Role.Finance);
            double ops = Output(Role.Ops);
            bool cofounder = HasPerk("cofounder", w);
            if (cofounder) eng *= 1.2;
            if (HasPerk("quant", w)) eng *= 1.1;
            if (HasPerk("builder", w)) eng *= 1.1;

            // product development
            if (Version == 0 || Focus == 0 || !ProductReady)
            {
                double devMult = Focus == 0 ? 1.3 : 0.8;
                DevProgress += eng * 2.5 * devMult;
                if (DevProgress > DevNeed) DevProgress = DevNeed;
            }

            // customers (only once something has launched)
            double revenue = 0;
            if (Version > 0)
            {
                double growMult = Focus == 1 ? 1.4 : Focus == 2 ? 0.75 : 1.0;
                double qf = 0.5 + Quality / 100.0;
                double acquisition = (mkt * 3 + Marketing / 60.0) * qf * (1 + Brand / 100.0) * growMult;
                if (HasPerk("hype", w)) acquisition *= 1.12;
                if (HasPerk("networker", w)) acquisition *= 1.08;
                if (NimbusDeal) acquisition *= 1.15;
                double organic = Customers * 0.01 * Quality / 60.0;
                double churnRate = Math.Max(0.012, 0.06 - Quality / 2000.0 - ops * 0.0008);
                Customers = Math.Max(0, Customers + acquisition + organic - Customers * churnRate);

                double price = prof.PricePerCustomer * (Focus == 2 ? 1.25 : Focus == 1 ? 0.9 : 1.0);
                revenue = Customers * price * (1 + sales * 0.015);
                if (HasPerk("closer", w)) revenue *= 1.15;
                foreach (var e in Staff) if (e.Trait == "Negotiator") revenue *= 1.05;
                // regime affects demand a little
                if (w.Market.RegimeId == Regime.Bear) revenue *= 0.93;
                if (w.Market.RegimeId == Regime.Crash) revenue *= 0.85;
                if (w.Market.RegimeId == Regime.Bull) revenue *= 1.04;
            }

            // expenses
            double expenses = WeeklyPayroll + WeeklyRent + Marketing + 300;
            double rate = LoanRate(w);
            expenses += Loan * rate / 52;
            expenses *= 1 - Math.Min(0.15, fin * 0.01);
            if (HasPerk("frugal", w)) expenses *= 0.95;

            Cash += revenue - expenses;
            LastRevenue = revenue; LastExpenses = expenses;
            QuarterRevenue += revenue;

            // brand
            Brand += mkt * 0.15 + Marketing / 5000.0 - 0.6;
            if (HasPerk("press", w)) Brand += 0.8;
            if (HasPerk("podcast", w)) Brand += 0.5;
            foreach (var e in Staff) if (e.Trait == "Leaker") Brand -= 1;
            Brand = Math.Max(0, Math.Min(100, Brand));

            // morale
            bool spirit = HasPerk("spirit", w);
            bool espresso = HasPerk("barista", w);
            bool mentor = false;
            foreach (var e in Staff) if (e.Trait == "Mentor") mentor = true;
            var quitters = new List<Employee>();
            foreach (var e in Staff)
            {
                double target = 60 + ops * 1.2 + (spirit ? 10 : 0) + (espresso ? 5 : 0) + (e.EquityShares > 0 ? 6 : 0) + (e.IsFriend ? 8 : 0) - (Cash < 0 ? 18 : 0);
                if (Listed && w.Market.Get(Ticker) != null && e.EquityShares > 0)
                {
                    var s = w.Market.Get(Ticker);
                    target += Math.Max(-10, Math.Min(10, (s.Price / Math.Max(0.01, IpoPrice) - 1) * 20));
                }
                if (e.Trait == "Workaholic") target -= 8;
                e.Morale += (target - e.Morale) * 0.25 + (r.Next() - 0.5) * 6;
                if (e.Trait == "Steady") e.Morale = Math.Max(50, e.Morale);
                e.Morale = Math.Max(0, Math.Min(100, e.Morale));
                if (mentor && e.Trait != "Mentor" && e.Skill < 9 && r.Chance(0.05)) { e.Skill++; notes.Add(e.Name + " learned a lot from their mentor (skill " + e.Skill + ")."); }
                if (e.CharId != null && Characters.Get(e.CharId)?.Hire?.Perk == "learner" && e.Skill < 9 && r.Chance(0.1)) { e.Skill++; notes.Add(e.Name + " is learning fast (skill " + e.Skill + ")."); }
                if (!e.TraitKnown && e.Trait != null && w.Day - e.HiredDay >= 28) { e.TraitKnown = true; notes.Add("You notice " + e.Name + " is a " + e.Trait + "."); }
                if (!e.WantsRaise && e.Morale < 55 && r.Chance(0.12)) { e.WantsRaise = true; notes.Add(e.Name + " is asking for a raise."); }
                if (e.Morale < 25) e.LowWeeks++; else e.LowWeeks = 0;
                if (e.LowWeeks >= 2) quitters.Add(e);
            }
            foreach (var q in quitters)
            {
                Staff.Remove(q);
                notes.Add(q.Name + " quit! Morale was too low.");
                if (q.CharId != null) { w.AddRel(q.CharId, -20); w.Chars[q.CharId].Hired = false; }
            }

            // random events
            if (Version > 0 && r.Chance(0.03 + (HasPerk("creative", w) ? 0.03 : 0) + (HasPerk("hype", w) ? 0.02 : 0)))
            {
                Customers *= 1.2; Brand = Math.Min(100, Brand + 6);
                notes.Add("Your " + prof.Product + " went viral! Customers jumped.");
            }
            else if (Version > 0 && r.Chance(0.05))
            {
                if (eng >= 12) notes.Add("A nasty bug appeared, but your engineers squashed it fast.");
                else { Quality = Math.Max(5, Quality - 8); notes.Add("A nasty bug hurt product quality."); }
            }
            else if (Version > 0 && r.Chance(0.04))
            {
                Customers *= 0.9;
                notes.Add("A competitor launched a rival " + prof.Product.ToLowerInvariant() + ". Some customers left.");
            }
            else if (Version > 0 && sales > 0 && r.Chance(0.05))
            {
                double deal = 2000 + sales * 900;
                Cash += deal;
                notes.Add("Your sales team landed a big client: +" + Fmt.MoneyShort(deal) + ".");
            }

            History.Add(new WeekRecord { Day = w.Day, Revenue = revenue, Expenses = expenses, Customers = Customers, Cash = Cash });
            if (History.Count > 120) History.RemoveAt(0);

            // valuation
            RecomputeValuation();
            var last = History[History.Count - 1]; last.Valuation = Valuation; History[History.Count - 1] = last;

            // money trouble
            if (Cash < 0) WeeksInRed++; else WeeksInRed = 0;
            if (Cash < 0 && WeeksInRed == 1) notes.Add("WARNING: " + Name + " is out of cash! Inject money or take a loan.");
            if (WeeksInRed >= 3)
            {
                GoBankrupt(w);
                notes.Add(Name + " has gone bankrupt.");
            }

            // listed: feed fundamentals to the stock
            if (Listed)
            {
                var s = w.Market.Get(Ticker);
                if (s != null) s.Fair = s.Fair * 0.6 + SharePrice * 0.4;
            }
            return notes;
        }

        public void RecomputeValuation()
        {
            double v;
            if (Version == 0)
            {
                double skill = 0; foreach (var e in Staff) skill += e.Skill;
                v = DevProgress / Math.Max(1, DevNeed) * 100000 + skill * 5000;
            }
            else
            {
                double rev4 = 0, prev4 = 0; int n = History.Count, k = 0;
                for (int i = n - 1; i >= 0 && i >= n - 4; i--) { rev4 += History[i].Revenue; k++; }
                for (int i = n - 5; i >= 0 && i >= n - 8; i--) prev4 += History[i].Revenue;
                if (k == 0) { rev4 = LastRevenue; k = 1; }
                double annual = rev4 / k * 52;
                if (k < 4) prev4 = 0;
                double g = prev4 > 0 ? Math.Max(-0.5, Math.Min(0.6, rev4 / prev4 - 1)) : 0.3;
                double mult = Profile.Multiple * (1 + g * 0.6) * (0.6 + Quality / 250.0);
                v = annual * mult + 50000 * Version;
            }
            v += Math.Max(0, Cash) - Loan;
            Valuation = Math.Max(10000, v);
        }

        public double LoanRate(World w)
        {
            double rate = w.Events.Rate + (w.HasFlag("sam_loan_offer") ? 0.035 : 0.055);
            if (HasPerk("banker", w)) rate *= 0.5;
            return rate;
        }

        public double LoanLimit(World w)
        {
            double annual = LastRevenue * 52;
            return w.HasFlag("sam_loan_offer") ? Math.Max(100000, annual * 0.6) : Math.Max(25000, annual * 0.3);
        }

        public void GoBankrupt(World w)
        {
            Bankrupt = true;
            foreach (var e in Staff) if (e.CharId != null) { w.Chars[e.CharId].Hired = false; w.AddRel(e.CharId, -10); }
            Staff.Clear();
            Customers = 0;
            if (Listed)
            {
                var s = w.Market.Get(Ticker);
                if (s != null) w.Delist(s, 0.02, Name + " files for bankruptcy; shares delisted");
            }
        }

        public void Launch()
        {
            if (!ProductReady) return;
            Version++;
            double avgEng = 0; int n = 0;
            foreach (var e in Staff) if (e.Role == Role.Engineering) { avgEng += e.Skill; n++; }
            avgEng = n > 0 ? avgEng / n : 2;
            double q = 15 + avgEng * 4 + Version * 3;
            foreach (var e in Staff) if (e.Trait == "Visionary") q += 6;
            if (Staff.Exists(e => e.CharId == "priya")) q += 10;
            if (Staff.Exists(e => e.CharId == "maya")) q += 8;
            q = Math.Min(95, q);
            Quality = Math.Max(Quality, Quality * 0.5 + q * 0.5);
            Customers += 20 + Brand * 2;
            DevProgress = 0;
            Brand = Math.Min(100, Brand + 5);
            RecomputeValuation();
        }

        // ----------------------------------------------------------------- hiring

        static readonly string[] FirstNames = { "Alex", "Jordan", "Sasha", "Ravi", "Mina", "Leo", "Nora", "Omar", "Ines", "Tomas", "Yuki", "Kofi", "Hana", "Diego", "Ana", "Felix", "Zara", "Ben", "Lena", "Ike", "Marta", "Quinn", "Rui", "Tara", "Wes", "Ola", "Pia", "Sven", "Aiko", "Dev" };
        static readonly string[] LastNames = { "Kim", "Novak", "Okoro", "Silva", "Hart", "Mendez", "Chen", "Larsen", "Diaz", "Bauer", "Cole", "Ivanova", "Shah", "Moreno", "Tanaka", "Reyes", "Byrne", "Haddad", "Lund", "Abara", "Fox", "Petrov", "Nash", "Yilmaz" };
        public static readonly double[] RoleBaseSalary = { 95000, 70000, 65000, 80000, 60000 };

        public static string RoleName(Role r)
        {
            switch (r)
            {
                case Role.Engineering: return "Engineer";
                case Role.Sales: return "Sales";
                case Role.Marketing: return "Marketing";
                case Role.Finance: return "Finance";
                default: return "Operations";
            }
        }

        public void RefreshCandidates(World w)
        {
            var r = w.Rng;
            Candidates.Clear();
            int n = 3 + r.Range(0, 3);
            for (int i = 0; i < n; i++)
            {
                var role = (Role)r.Range(0, 5);
                int skill = Math.Max(1, Math.Min(10, (int)Math.Round(4.5 + r.Gauss() * 1.8 + OfficeLevel * 0.5 + (Listed ? 1 : 0))));
                var e = new Employee
                {
                    Name = r.Pick(FirstNames) + " " + r.Pick(LastNames),
                    Look = Look.Random(r),
                    Role = role,
                    Skill = skill,
                    Trait = r.Chance(0.45) ? r.Pick(Traits.All) : null,
                };
                double ask = RoleBaseSalary[(int)role] * (0.55 + skill * 0.09) * (0.9 + r.Next() * 0.25);
                ask = Math.Round(ask / 1000) * 1000;
                e.Salary = ask;
                int spread = 1 + r.Range(0, 3);
                Candidates.Add(new Candidate { E = e, Ask = ask, SkillLo = Math.Max(1, skill - spread + r.Range(0, spread + 1)), SkillHi = 0 });
                var c = Candidates[Candidates.Count - 1];
                c.SkillHi = Math.Min(10, c.SkillLo + spread);
                if (c.SkillHi < skill) c.SkillHi = skill;
                if (c.SkillLo > skill) c.SkillLo = skill;
            }
        }

        public double Prestige => OfficeLevel * 0.08 + (Listed ? 0.15 : 0) + Math.Min(0.15, Valuation / 40000000.0);

        /// <summary>Probability a stranger accepts an offer.</summary>
        public double AcceptChance(Candidate c, double salary, double equityFrac)
        {
            double equityValue = equityFrac * Valuation / 4; // vesting over 4 years
            double score = 0.35 + (salary / c.Ask - 1) * 2.5 + equityValue / c.Ask * 0.8 + Prestige;
            return Math.Max(0.02, Math.Min(0.98, score));
        }

        public long SharesForEquity(double frac) => (long)Math.Round(frac * TotalShares / Math.Max(0.0001, 1 - frac));

        public void Hire(World w, Employee e, double salary, double equityFrac)
        {
            e.Salary = salary;
            e.HiredDay = w.Day;
            if (equityFrac > 0)
            {
                long sh = SharesForEquity(equityFrac);
                e.EquityShares = sh;
                TotalShares += sh;
                if (Listed) { var s = w.Market.Get(Ticker); if (s != null) s.Shares = TotalShares; }
            }
            Staff.Add(e);
            RecomputeValuation();
        }

        public void Fire(World w, Employee e)
        {
            Staff.Remove(e);
            Cash -= e.Salary / 52 * 2; // two weeks' severance
            if (e.CharId != null) { w.Chars[e.CharId].Hired = false; w.AddRel(e.CharId, -25); }
            foreach (var o in Staff) o.Morale = Math.Max(0, o.Morale - 6);
        }

        // ----------------------------------------------------------------- funding

        public void TakeInvestment(string name, string charId, double amount)
        {
            double pricePerShare = Valuation / TotalShares;
            long sh = (long)(amount / pricePerShare);
            TotalShares += sh;
            Cash += amount;
            Investors.Add(new Investor { Name = name, CharId = charId, Shares = sh });
            RecomputeValuation();
        }

        public List<KeyValuePair<string, bool>> IpoChecklist(World w)
        {
            var l = new List<KeyValuePair<string, bool>>();
            l.Add(new KeyValuePair<string, bool>("Operating for 20+ weeks", w.Day - FoundedDay >= 140));
            l.Add(new KeyValuePair<string, bool>("Revenue run-rate $1M+/yr", LastRevenue * 52 >= 1000000));
            l.Add(new KeyValuePair<string, bool>("Valuation $5M+", Valuation >= 5000000));
            l.Add(new KeyValuePair<string, bool>("A Finance person on staff", Staff.Exists(e => e.Role == Role.Finance)));
            l.Add(new KeyValuePair<string, bool>("Audit completed", AuditDone));
            l.Add(new KeyValuePair<string, bool>("Underwriter (Theo, or pay a bank)", HasUnderwriter(w)));
            return l;
        }

        public bool HasUnderwriter(World w) => w.HasFlag("theo_underwriter") || HasPerk("underwriter", w) || w.HasFlag("bank_underwriter");

        public bool IpoReady(World w)
        {
            foreach (var kv in IpoChecklist(w)) if (!kv.Value) return false;
            return !Listed && !Bankrupt;
        }

        public double Hype(World w)
        {
            double h = 45 + Brand * 0.35;
            if (HasPerk("hype", w)) h += 12;
            if (HasPerk("press", w)) h += 8;
            if (HasPerk("podcast", w)) h += 5;
            if (w.Rel("jules") >= 35) h += 6;
            if (w.Rel("penny") >= 35) h += 6;
            if (w.Rel("theo") >= 60) h += 4;
            if (w.Rel("vera") >= 60) h += 4;
            switch (w.Market.RegimeId)
            {
                case Regime.Bull: h += 12; break;
                case Regime.Choppy: h -= 6; break;
                case Regime.Bear: h -= 15; break;
                case Regime.Crash: h -= 30; break;
            }
            return Math.Max(5, Math.Min(100, h));
        }

        public JNode ToJson()
        {
            var o = JNode.NewObj();
            o.Set("n", Name).Set("t", Ticker).Set("sec", (int)Sector).Set("fd", FoundedDay).Set("cash", Cash).Set("ol", OfficeLevel)
             .Set("ver", Version).Set("dev", DevProgress).Set("q", Quality).Set("cu", Customers).Set("br", Brand).Set("fo", Focus)
             .Set("mk", Marketing).Set("loan", Loan).Set("ts", TotalShares).Set("fs", FounderShares).Set("lst", Listed).Set("aud", AuditDone)
             .Set("bk", Bankrupt).Set("ard", AuditReadyDay).Set("ipd", IpoDay).Set("lud", LockupEndDay).Set("val", Valuation)
             .Set("lr", LastRevenue).Set("le", LastExpenses).Set("qr", QuarterRevenue).Set("lqr", LastQuarterRevenue).Set("wir", WeeksInRed)
             .Set("nd", NimbusDeal).Set("ipp", IpoPrice);
            var st = JNode.NewArr(); foreach (var e in Staff) st.Add(e.ToJson()); o.Set("staff", st);
            var ca = JNode.NewArr(); foreach (var c in Candidates) ca.Add(c.ToJson()); o.Set("cand", ca);
            var iv = JNode.NewArr(); foreach (var i in Investors) iv.Add(i.ToJson()); o.Set("inv", iv);
            var h = JNode.NewArr();
            foreach (var r in History)
            {
                var a = JNode.NewArr();
                a.Add(JNode.Of(r.Day)).Add(JNode.Of(Math.Round(r.Revenue))).Add(JNode.Of(Math.Round(r.Expenses))).Add(JNode.Of(Math.Round(r.Customers)))
                 .Add(JNode.Of(Math.Round(r.Cash))).Add(JNode.Of(Math.Round(r.Valuation)));
                h.Add(a);
            }
            o.Set("hist", h);
            return o;
        }

        public static PlayerCompany FromJson(JNode o)
        {
            var c = new PlayerCompany
            {
                Name = o["n"].S(), Ticker = o["t"].S(), Sector = (Sector)o["sec"].I(), FoundedDay = o["fd"].I(), Cash = o["cash"].D(),
                OfficeLevel = o["ol"].I(), Version = o["ver"].I(), DevProgress = o["dev"].D(), Quality = o["q"].D(), Customers = o["cu"].D(),
                Brand = o["br"].D(), Focus = o["fo"].I(), Marketing = o["mk"].D(), Loan = o["loan"].D(), TotalShares = o["ts"].L(),
                FounderShares = o["fs"].L(), Listed = o["lst"].B(), AuditDone = o["aud"].B(), Bankrupt = o["bk"].B(),
                AuditReadyDay = o["ard"].I(-1), IpoDay = o["ipd"].I(-1), LockupEndDay = o["lud"].I(-1), Valuation = o["val"].D(),
                LastRevenue = o["lr"].D(), LastExpenses = o["le"].D(), QuarterRevenue = o["qr"].D(), LastQuarterRevenue = o["lqr"].D(),
                WeeksInRed = o["wir"].I(), NimbusDeal = o["nd"].B(), IpoPrice = o["ipp"].D()
            };
            foreach (var e in o["staff"].Items()) c.Staff.Add(Employee.FromJson(e));
            foreach (var e in o["cand"].Items()) c.Candidates.Add(Candidate.FromJson(e));
            foreach (var e in o["inv"].Items()) c.Investors.Add(Investor.FromJson(e));
            foreach (var a in o["hist"].Items())
                c.History.Add(new WeekRecord { Day = a[0].I(), Revenue = a[1].D(), Expenses = a[2].D(), Customers = a[3].D(), Cash = a[4].D(), Valuation = a[5].D() });
            return c;
        }
    }
}
