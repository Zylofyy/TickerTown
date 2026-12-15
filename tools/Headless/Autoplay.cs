using System;
using System.Collections.Generic;
using System.Linq;

namespace TickerTown.Headless
{
    /// <summary>
    /// A scripted player that exercises every system for a full story year, periodically rendering
    /// every scene to catch exceptions, and reporting how far it got.
    /// </summary>
    public static class Autoplay
    {
        sealed class Holding { public string Ticker; public int SellDay; }

        /// <summary>Arguments that open each app view on each of its pages.</summary>
        static IEnumerable<string> SmokeArgs(World w, string id)
        {
            switch (id)
            {
                case "trade": return new[] { null, "ipos", w.Positions.Count > 0 ? w.Positions.Keys.First() : "NMBS" };
                case "news": return new[] { null, "ticker:NMBS", w.News.Count > 0 ? w.News[w.News.Count - 1].Time + "|" + w.News[w.News.Count - 1].Text : null };
                case "messages": return new[] { null, "theo", "bank" };
                case "markets": return new[] { "overview", "ipo-calendar", "deals", "earnings", "economy" };
                case "biz": return new[] { "overview", "team", "hire", "product", "money", "ipo" };
                case "shop": return new[] { "gifts", "tech", "homes" };
                case "people": return new[] { null, "theo" };
                case "planner": return new[] { "calendar", "goals" };
                case "bank": return new[] { "accounts", "move", "history", "loans" };
            }
            return new string[] { null };
        }

        public static bool Run(ulong seed, bool verbose)
        {
            var w = World.NewGame("Bot", seed);
            var rng = new Rng(seed * 31 + 7);
            var holdings = new List<Holding>();
            int errors = 0;
            int talks = 0, dialogues = 0, gifts = 0, tips = 0, hires = 0, launches = 0, phoneTexts = 0, phoneTrades = 0, phoneDeaths = 0;
            int foundedDay = -1, ipoDay = -1; double giftSpend = 0;
            var timeline = new List<string>();
            long end = (long)Story.D(12, 31) * Cal.DayMin + 22 * 60;
            var platform = new MemPlatform();
            var game = new Game(platform);

            void RunNode(string node)
            {
                var r = new DialogueRunner(w, World.Dialogue, node);
                int guard = 0;
                while (!r.Done && guard++ < 300)
                {
                    if (r.CurrentChoices != null) r.Choose(rng.Chance(0.75) ? 0 : rng.Range(0, r.CurrentChoices.Count));
                    else r.Advance();
                }
                dialogues++;
            }

            void Travel(string loc)
            {
                if (w.Location == loc) return;
                w.Advance(Locations.TravelMinutes(w.Location, loc));
                w.Location = loc;
                var ev = w.ArriveEvent(loc);
                if (ev != null) { w.MarkDone(ev.Id); RunNode(ev.Node); timeline.Add(Cal.ShortDate(w.Day) + " arrive-event " + ev.Id); }
            }

            void Drain()
            {
                while (w.PendingCutscenes.Count > 0)
                {
                    var id = w.PendingCutscenes[0];
                    w.MarkDone(id);
                    var ev = Story.Find(id);
                    if (ev != null) RunNode(ev.Node);
                }
                foreach (var c in w.PendingCards) timeline.Add(Cal.ShortDate(w.Day) + " card " + c);
                w.PendingCards.Clear();
                w.Toasts.Clear(); w.SfxQueue.Clear();
            }

            void Smoke()
            {
                // Render every scene type against the current state to catch drawing exceptions.
                game.World = w;
                var scenes = new List<Func<Scene>>
                {
                    () => new HomeScene(), () => new MapScene(), () => new MenuScene(), () => new HelpScene(),
                    () => new LocationScene("cafe"), () => new LocationScene("exchange"), () => new LocationScene("tower"),
                    () => new LocationScene("bar"), () => new LocationScene("park"), () => new LocationScene("bank"),
                    () => new LocationScene("hall"), () => new ChapterCardScene(w.Chapter), () => new ReportScene(),
                };
                // every website and phone app, on every tab
                foreach (var site in BrowserScene.Sites) foreach (var arg in SmokeArgs(w, site)) { var a = arg; var st = site; scenes.Add(() => new BrowserScene(st, a)); }
                foreach (var app in PhoneScene.Apps) foreach (var arg in SmokeArgs(w, app)) { var a = arg; var ap = app; scenes.Add(() => new PhoneScene(ap, a)); }
                if (w.Company != null)
                {
                    scenes.Add(() => new CompanyScene());
                    scenes.Add(() => new IpoScene());
                    scenes.Add(() => new LoanScene());
                    if (w.HasFlag("office_rented")) scenes.Add(() => new LocationScene("office"));
                }
                foreach (var c in Characters.All) { var id = c.Id; scenes.Add(() => new CharacterMenuScene(id, "cafe")); }
                string saveLoc = w.Location;
                var savePc = new List<string>(w.PendingCutscenes); var saveCards = new List<string>(w.PendingCards);
                foreach (var make in scenes)
                {
                    try
                    {
                        while (game.Depth > 0) game.Pop();
                        var s = make();
                        if (s is BrowserScene) w.Location = "home";
                        game.Push(s);
                        for (int f = 0; f < 3; f++) { game.Input.Feed(false, 200, 150, false, false, 1 / 60f); game.Frame(1 / 60f); }
                        if (s is BrowserScene && game.Top != s) throw new Exception("browser closed itself");
                    }
                    catch (Exception e)
                    {
                        errors++;
                        Console.WriteLine("  !! render exception in " + make().GetType().Name + ": " + e.GetType().Name + ": " + e.Message);
                        Console.WriteLine(e.StackTrace.Split('\n').FirstOrDefault());
                    }
                }
                // the phone with a flat battery, away from a charger
                try
                {
                    while (game.Depth > 0) game.Pop();
                    double bat = w.Battery; w.Battery = 0; w.Location = "park";
                    game.Push(new LocationScene("park")); game.Push(new PhoneScene("trade"));
                    for (int f = 0; f < 3; f++) { game.Input.Feed(false, 200, 150, false, false, 1 / 60f); game.Frame(1 / 60f); }
                    if (w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 1, 0, Device.Phone) == null) throw new Exception("a dead phone placed an order");
                    w.Battery = bat;
                }
                catch (Exception e) { errors++; Console.WriteLine("  !! dead phone: " + e.Message); }
                while (game.Depth > 0) game.Pop();
                w.Location = saveLoc;
                w.PendingCutscenes.Clear(); w.PendingCutscenes.AddRange(savePc);
                w.PendingCards.Clear(); w.PendingCards.AddRange(saveCards);
                w.Toasts.Clear(); w.SfxQueue.Clear();
                // Save/load round trip
                var json = w.ToJson().ToString();
                var w2 = World.FromJson(JNode.Parse(json));
                var json2 = w2.ToJson().ToString();
                if (json != json2) { errors++; Console.WriteLine("  !! save/load round-trip mismatch on " + Cal.ShortDate(w.Day)); }
            }

            int lastSmoke = -999;
            try
            {
                while (w.Time < end)
                {
                    int day = w.Day;
                    // ---------------- morning at home: trading ----------------
                    Travel("home");
                    long t10 = (long)day * Cal.DayMin + 10 * 60;
                    if (w.Time < t10) w.AdvanceTo(t10);
                    Drain();
                    if (Cal.IsTradingDay(day))
                    {
                        foreach (var h in holdings.ToList())
                        {
                            if (day < h.SellDay) continue;
                            var p = w.Pos(h.Ticker);
                            if (p != null && p.Qty - p.Locked > 0) w.PlaceOrder(h.Ticker, Side.Sell, OrderKind.Market, p.Qty - p.Locked);
                            holdings.Remove(h);
                        }
                        if (holdings.Count < 3 && w.Cash > 500 && !(w.Company == null && w.HasFlag("company_unlocked")))
                        {
                            // a decent player: buy what looks undervalued (fundamental analysis)
                            var cands = w.Market.Stocks.Where(s => !s.Delisted && !s.IsPlayerCompany && !holdings.Exists(h => h.Ticker == s.Ticker))
                                .OrderByDescending(s => Math.Log(s.Fair / s.Price) + s.QuarterBias * (s.NextEarningsDay >= w.Day ? 1 : 0) + rng.Gauss() * 0.05).ToList();
                            var s0 = cands[0];
                            long q = (long)(w.Cash * 0.3 / s0.Price);
                            if (q > 0 && w.PlaceOrder(s0.Ticker, Side.Buy, OrderKind.Market, q) == null)
                                holdings.Add(new Holding { Ticker = s0.Ticker, SellDay = day + 7 + rng.Range(0, 20) });
                        }
                        if (w.CanLimit && rng.Chance(0.1))
                        {
                            var s1 = w.Market.Get("NMBS");
                            long q = Math.Max(1, (long)(w.Cash * 0.05 / s1.Price));
                            w.PlaceOrder("NMBS", Side.Buy, OrderKind.Limit, q, Math.Round(s1.Price * 0.97, 2));
                        }
                        if (w.CanShort && rng.Chance(0.05) && !w.Held("GLDE")) w.PlaceOrder("GLDE", Side.Short, OrderKind.Market, Math.Max(1, (long)(w.Equity() * 0.05 / w.Market.Get("GLDE").Price)));
                        if (w.Held("GLDE") && w.Qty("GLDE") < 0 && rng.Chance(0.2)) w.PlaceOrder("GLDE", Side.Cover, OrderKind.Market, -w.Qty("GLDE"));
                        // story-driven trades: build stakes the story cares about
                        if (w.HasFlag("maya_asked") && w.Ownership("PXPG") < 0.06 && !w.HasFlag("pixelpop_resolved") && w.Cash > 20000)
                        {
                            var px = w.Market.Get("PXPG");
                            if (px != null && !px.Delisted) w.PlaceOrder("PXPG", Side.Buy, OrderKind.Market, Math.Min(w.MaxQty(px, Side.Buy), (long)(px.Shares * 0.06) - w.Qty("PXPG")));
                        }
                        if (w.Rig < 3 && w.Cash > Upgrades.RigCost[w.Rig + 1] * 4) { w.Pay(-Upgrades.RigCost[w.Rig + 1], "Rig upgrade"); w.Rig++; timeline.Add(Cal.ShortDate(day) + " rig " + w.Rig); }
                    }

                    // ---------------- company ----------------
                    var c = w.Company;
                    if (c == null && w.HasFlag("company_unlocked") && w.Equity() > 18000 && w.Cash < 16000 && w.MarketOpenNow())
                    {
                        foreach (var h in holdings.ToList()) { var p = w.Pos(h.Ticker); if (p != null && p.Qty > 0) w.PlaceOrder(h.Ticker, Side.Sell, OrderKind.Market, p.Qty); holdings.Remove(h); }
                    }
                    if (c == null && (w.HasFlag("company_unlocked")) && w.Cash > 16000)
                    {
                        Travel("bank");
                        double cap = Math.Min(100000, w.Cash - 6000);
                        if (w.FoundCompany("Bot Works", rng.Range(0, 3), cap) == null) { foundedDay = day; timeline.Add(Cal.ShortDate(day) + " founded company with " + Fmt.MoneyShort(cap)); }
                        c = w.Company;
                    }
                    if (c != null && !c.Bankrupt)
                    {
                        bool hasEng = c.Staff.Exists(e => e.Role == Role.Engineering);
                        foreach (var d in Characters.All.OrderBy(d => d.Hire != null && d.Hire.Role == Role.Engineering ? 0 : 1))
                        {
                            if (!w.CanRecruit(d.Id)) continue;
                            if (!hasEng && d.Hire.Role != Role.Engineering) continue;
                            hasEng = true;
                            double sal = d.Hire.Salary * 0.65;
                            if (c.Cash < (c.WeeklyPayroll + sal / 52 + c.Marketing) * 10 - Math.Max(0, c.LastRevenue) * 10) continue; // keep ~10 weeks of runway
                            w.RecruitFriend(d.Id, sal, 0.02); hires++; timeline.Add(Cal.ShortDate(day) + " recruited " + d.Short);
                        }
                        foreach (var cand in c.Candidates.ToList())
                        {
                            if (c.Staff.Count >= c.Capacity) break;
                            if (!c.Staff.Exists(e => e.Role == Role.Engineering) && cand.E.Role != Role.Engineering) continue;
                            bool need = cand.E.Role == Role.Engineering && c.Staff.Count(e => e.Role == Role.Engineering) < 3
                                || cand.E.Role == Role.Marketing && c.Staff.Count(e => e.Role == Role.Marketing) < 2
                                || cand.E.Role == Role.Finance && c.Staff.Count(e => e.Role == Role.Finance) < 1
                                || cand.E.Role == Role.Sales && c.Version > 0 && c.Staff.Count(e => e.Role == Role.Sales) < 2;
                            if (!need || c.Cash < (c.WeeklyPayroll + cand.Ask / 52 + c.Marketing) * 10 - Math.Max(0, c.LastRevenue) * 10) continue;
                            if (!cand.Interviewed) { cand.Interviewed = true; cand.E.TraitKnown = true; w.Advance(60); }
                            if (cand.E.Trait == "Leaker" || cand.E.Trait == "Flaky") continue;
                            double sal = cand.Ask * 1.05;
                            if (rng.Next() < c.AcceptChance(cand, sal, 0.0025)) { c.Hire(w, cand.E, sal, 0.0025); hires++; }
                            c.Candidates.Remove(cand);
                        }
                        foreach (var e in c.Staff) if (e.WantsRaise) { e.Salary *= 1.1; e.Morale += 15; e.WantsRaise = false; }
                        if (c.ProductReady) { c.Launch(); launches++; timeline.Add(Cal.ShortDate(day) + " launched " + c.ProductName + " Q" + Fmt.F(c.Quality, "0")); }
                        c.Marketing = c.Version > 0 ? Math.Min(5000, Math.Max(500, c.LastRevenue * 0.15)) : 250;
                        c.Focus = c.Version == 0 ? 0 : 1;
                        if (c.Cash < Math.Max(15000, (c.WeeklyPayroll - c.LastRevenue) * 4))
                        {
                            double inj = Math.Min(w.Cash * 0.5, 60000);
                            if (inj > 5000) w.InjectCapital(inj);
                            else if (c.Loan < c.LoanLimit(w)) { double b = Math.Min(25000, c.LoanLimit(w) - c.Loan); c.Loan += b; c.Cash += b; }
                        }
                        if (c.Staff.Count >= c.Capacity && c.OfficeLevel < 2 && c.Cash > PlayerCompany.OfficeSetup[c.OfficeLevel + 1] * 3)
                        {
                            c.Cash -= PlayerCompany.OfficeSetup[c.OfficeLevel + 1]; c.OfficeLevel++; w.SetFlag("office_rented");
                            timeline.Add(Cal.ShortDate(day) + " office level " + c.OfficeLevel);
                        }
                        foreach (var d in Characters.All) if (w.CanPitch(d.Id)) { w.PitchOffer(d.Id, out var amt, out var val); w.AcceptInvestment(d.Id, amt, val); timeline.Add(Cal.ShortDate(day) + " investment from " + d.Short + " " + Fmt.MoneyShort(amt)); }
                        if (!c.Listed && !c.AuditDone && c.AuditReadyDay < 0 && c.LastRevenue * 52 > 700000 && c.Cash > PlayerCompany.AuditCost * 2) { c.Cash -= PlayerCompany.AuditCost; c.AuditReadyDay = day + 14; }
                        if (!c.Listed && !c.HasUnderwriter(w) && c.Valuation > 4000000 && c.Cash > PlayerCompany.BankUnderwriterFee * 2) { c.Cash -= PlayerCompany.BankUnderwriterFee; w.SetFlag("bank_underwriter"); }
                        if (c.IpoReady(w) && w.MarketOpenNow())
                        {
                            double basePx = c.Valuation / c.TotalShares;
                            double price = Math.Round(basePx * (0.85 + c.Hype(w) / 250.0), 2);
                            double open = w.DoIpo(0.2, 0.1, price);
                            ipoDay = day;
                            timeline.Add(Cal.ShortDate(day) + " IPO at " + Fmt.Price(price) + " opened " + Fmt.Price(open) + " valuation " + Fmt.MoneyShort(c.Valuation));
                        }
                    }

                    // ---------------- afternoon/evening: socialise ----------------
                    foreach (int hour in new[] { 13, 18 })
                    {
                        long th = (long)day * Cal.DayMin + hour * 60;
                        if (w.Time < th) w.AdvanceTo(th);
                        Drain();
                        // go where the most people are
                        string best = null; int bestN = 0;
                        foreach (var l in Locations.All)
                        {
                            if (l.Id == "home" || (l.Unlock != null && !w.HasFlag(l.Unlock)) || !l.IsOpen(w.Time)) continue;
                            int n = w.CharactersAt(l.Id).Count(id => w.TalkEvent(id) != null || !w.TalkedToday(id));
                            if (n > bestN) { bestN = n; best = l.Id; }
                        }
                        if (best == null) continue;
                        Travel(best);
                        Drain();
                        // on the go: text a friend, and sometimes trade from the phone
                        if (!w.PhoneDead && rng.Chance(0.3))
                        {
                            var friend = Characters.All.FirstOrDefault(d => w.Met(d.Id) && !w.AwaitingReply(d.Id) && rng.Chance(0.4));
                            if (friend != null && w.SendText(friend.Id, rng.Pick(w.TextOptions(friend.Id).ToArray()), Device.Phone) == null) phoneTexts++;
                        }
                        if (!w.PhoneDead && w.MarketOpenNow() && holdings.Count > 0 && rng.Chance(0.1))
                        {
                            var h = holdings[0];
                            var p = w.Pos(h.Ticker);
                            if (p != null && p.Qty - p.Locked > 0 && w.PlaceOrder(h.Ticker, Side.Sell, OrderKind.Market, p.Qty - p.Locked, 0, Device.Phone) == null) { holdings.RemoveAt(0); phoneTrades++; }
                        }
                        if (w.PhoneDead) phoneDeaths++;
                        foreach (var id in w.CharactersAt(best))
                        {
                            var def = Characters.Get(id);
                            if (!w.Met(id))
                            {
                                if (best == "tower" && def.Company != null && w.Ownership(def.Company) < 0.01) continue;
                                w.SetMet(id); w.Chars[id].LastTalkDay = w.Day; RunNode(id + "_meet"); talks++;
                                continue;
                            }
                            var ev = w.TalkEvent(id);
                            if (ev != null) { w.MarkDone(ev.Id); RunNode(ev.Node); timeline.Add(Cal.ShortDate(w.Day) + " " + ev.Id); }
                            else if (!w.TalkedToday(id)) { w.SmallTalk(id); talks++; }
                            if (w.CanTip(id) && rng.Chance(0.3)) { w.Tip(id); tips++; }
                            if (w.CanGift(id) && def.Loves.Length > 0)
                            {
                                var item = Items.Get(def.Loves[0]);
                                if (item.Price < w.NetWorth() * 0.002 && w.Rel(id) < 85 && rng.Chance(0.5)) { giftSpend += item.Price; w.Items[item.Id] = 1; w.Pay(-item.Price, "Gift"); w.GiftReaction(id, item.Id, out _); gifts++; }
                            }
                            Drain();
                        }
                    }
                    // night: sleep at home
                    Travel("home");
                    long tNext = (long)(day + 1) * Cal.DayMin + 7 * 60;
                    if (w.Time < tNext) w.AdvanceTo(tNext);
                    Drain();
                    if (w.Day - lastSmoke >= 30) { Smoke(); lastSmoke = w.Day; timeline.Add(Cal.ShortDate(w.Day) + " NW " + Fmt.MoneyShort(w.NetWorth()) + (w.Company != null ? " | co rev/wk " + Fmt.MoneyShort(w.Company.LastRevenue) + " val " + Fmt.MoneyShort(w.Company.Valuation) + " staff " + w.Company.Staff.Count + " cash " + Fmt.MoneyShort(w.Company.Cash) : "")); }
                }
                Drain();
                Smoke();
            }
            catch (Exception e)
            {
                errors++;
                Console.WriteLine("  !! exception on " + Cal.ShortDate(w.Day) + ": " + e);
            }

            var cfinal = w.Company;
            Console.WriteLine($"autoplay seed {seed}: NW {Fmt.Money(w.NetWorth())}, cash {Fmt.Money(w.Cash)}, chapter {w.Chapter}, goals {w.GoalsDone.Count}/16, trades {w.TradeCount}");
            Console.WriteLine($"  realized P/L {Fmt.Money(w.RealizedPnl)}, dividends {Fmt.Money(w.Dividends)}, gift spend {Fmt.Money(giftSpend)}");
            Console.WriteLine($"  talks {talks}, dialogues {dialogues}, gifts {gifts}, tips {tips}, hires {hires}, launches {launches}, story events {w.Done.Count}/{Story.Events.Count}");
            Console.WriteLine($"  phone: texts {phoneTexts}, trades {phoneTrades}, dead-battery checks {phoneDeaths}; messages {w.Messages.Count} ({w.Messages.Count(m => m.Mine)} sent); savings {Fmt.Money(w.Savings)}; ledger {w.Ledger.Count}");
            Console.WriteLine($"  market: {w.Market.Stocks.Count(s => !s.Delisted)} listed, {w.Events.Ipos.Count(i => i.Status == "listed")} IPOs, {w.Events.Deals.Count(d => d.Status == "closed")} deals closed, rate {Fmt.Pct(w.Events.Rate, false, 2)}");
            Console.WriteLine($"  met {w.MetCount()}/{Characters.All.Count}, best rel {w.BestRel()}, rels: " + string.Join(" ", Characters.All.Select(cc => cc.Short + ":" + w.Rel(cc.Id))));
            if (cfinal != null)
                Console.WriteLine($"  company: founded {(foundedDay >= 0 ? Cal.ShortDate(foundedDay) : "-")}, staff {cfinal.Staff.Count}, v{cfinal.Version} Q{cfinal.Quality:0}, customers {cfinal.Customers:0}, rev/wk {Fmt.Money(cfinal.LastRevenue)}, val {Fmt.MoneyShort(cfinal.Valuation)}, listed {cfinal.Listed} {(ipoDay >= 0 ? Cal.ShortDate(ipoDay) : "")}, bankrupt {cfinal.Bankrupt}");
            Console.WriteLine("  flags: " + string.Join(",", w.Flags.OrderBy(f => f)));
            if (verbose) foreach (var t in timeline) Console.WriteLine("   - " + t);
            Console.WriteLine($"  render/runtime errors: {errors}");
            return errors == 0;
        }
    }
}
