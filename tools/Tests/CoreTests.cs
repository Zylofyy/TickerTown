using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace TickerTown.Tests
{
    public class CalendarTests
    {
        [Fact]
        public void StoryStartsOnMondayJan2()
        {
            Assert.Equal(1, Cal.Weekday(Cal.StartDay));
            Cal.MonthDay(Cal.StartDay, out int m, out int d);
            Assert.Equal(0, m);
            Assert.Equal(2, d);
            Assert.True(Cal.IsTradingDay(Cal.StartDay));
        }

        [Fact]
        public void HolidaysAndWeekendsAreClosed()
        {
            Assert.True(Cal.IsHoliday(Story.D(7, 4)));
            Assert.True(Cal.IsHoliday(Story.D(12, 25)));
            Assert.False(Cal.IsTradingDay(Story.D(1, 7))); // Saturday
            long t = (long)Cal.StartDay * Cal.DayMin;
            Assert.False(Cal.MarketOpen(t + 9 * 60 + 29));
            Assert.True(Cal.MarketOpen(t + 9 * 60 + 30));
            Assert.False(Cal.MarketOpen(t + 16 * 60));
            Assert.Equal(Cal.StartDay + 1, Cal.NextTradingDay(Cal.StartDay));
        }
    }

    public class TradingTests
    {
        static World AtOpen(ulong seed = 1)
        {
            var w = World.NewGame("Test", seed);
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 10 * 60);
            w.Toasts.Clear();
            return w;
        }

        [Fact]
        public void MarketBuyChargesCashAndFee()
        {
            var w = AtOpen();
            var s = w.Market.Get("NMBS");
            double cash = w.Cash;
            Assert.Null(w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 10));
            var p = w.Pos("NMBS");
            Assert.Equal(10, p.Qty);
            Assert.Equal(cash - p.AvgCost * 10 - Market.Commission, w.Cash, 6);
            Assert.True(w.HasFlag("first_trade"));
        }

        [Fact]
        public void CannotTradeAwayFromHome()
        {
            var w = AtOpen();
            w.Location = "cafe";
            Assert.NotNull(w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 1));
        }

        [Fact]
        public void CannotBuyMoreThanCash()
        {
            var w = AtOpen();
            Assert.NotNull(w.PlaceOrder("SMPH", Side.Buy, OrderKind.Market, 100000));
            long max = w.MaxQty(w.Market.Get("SMPH"), Side.Buy);
            Assert.True(max > 0);
            Assert.Null(w.PlaceOrder("SMPH", Side.Buy, OrderKind.Market, max));
            Assert.True(w.Cash >= 0);
        }

        [Fact]
        public void SellRealizesProfitAndLoss()
        {
            var w = AtOpen();
            w.PlaceOrder("OKFD", Side.Buy, OrderKind.Market, 50);
            var s = w.Market.Get("OKFD");
            s.Price *= 1.10;
            Assert.Null(w.PlaceOrder("OKFD", Side.Sell, OrderKind.Market, 50));
            Assert.True(w.RealizedPnl > 0);
            Assert.Null(w.Pos("OKFD"));
        }

        [Fact]
        public void MarketOrderWhileClosedQueuesForOpen()
        {
            var w = World.NewGame("Test", 2); // 07:00, closed
            Assert.Null(w.PlaceOrder("HLXG", Side.Buy, OrderKind.Market, 100));
            Assert.Single(w.Orders);
            Assert.Null(w.Pos("HLXG"));
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 9 * 60 + 31);
            Assert.Empty(w.Orders);
            Assert.Equal(100, w.Qty("HLXG"));
        }

        [Fact]
        public void LimitOrdersNeedRigAndFillWhenPriceCrosses()
        {
            var w = AtOpen();
            var s = w.Market.Get("QNTA");
            Assert.NotNull(w.PlaceOrder("QNTA", Side.Buy, OrderKind.Limit, 10, s.Price * 0.9));
            w.Rig = 1;
            Assert.Null(w.PlaceOrder("QNTA", Side.Buy, OrderKind.Limit, 10, Math.Round(s.Price * 0.9, 2)));
            Assert.Single(w.Orders);
            s.Price *= 0.85; // drop through the limit
            w.Advance(1);
            Assert.Empty(w.Orders);
            Assert.Equal(10, w.Qty("QNTA"));
            Assert.True(w.Pos("QNTA").AvgCost <= Math.Round(s.Price / 0.85 * 0.9, 2) + 0.01);
        }

        [Fact]
        public void StopLossSellsWhenPriceFalls()
        {
            var w = AtOpen();
            w.Rig = 1;
            w.PlaceOrder("VOLT", Side.Buy, OrderKind.Market, 100);
            var s = w.Market.Get("VOLT");
            Assert.Null(w.PlaceOrder("VOLT", Side.Sell, OrderKind.Stop, 100, Math.Round(s.Price * 0.95, 2)));
            s.Price *= 0.9;
            w.Advance(1);
            Assert.Equal(0, w.Qty("VOLT"));
            Assert.True(w.RealizedPnl < 0);
        }

        [Fact]
        public void ShortingIsLockedThenProfitsWhenPriceFalls()
        {
            var w = AtOpen();
            Assert.NotNull(w.PlaceOrder("GLDE", Side.Short, OrderKind.Market, 1000));
            w.SetFlag("unlock_short");
            Assert.Null(w.PlaceOrder("GLDE", Side.Short, OrderKind.Market, 1000));
            Assert.Equal(-1000, w.Qty("GLDE"));
            w.Market.Get("GLDE").Price *= 0.8;
            Assert.Null(w.PlaceOrder("GLDE", Side.Cover, OrderKind.Market, 1000));
            Assert.True(w.RealizedPnl > 0);
        }

        [Fact]
        public void MarginCallForceCoversShorts()
        {
            var w = AtOpen();
            w.SetFlag("unlock_short");
            var s = w.Market.Get("GLDE");
            long q = w.MaxQty(s, Side.Short);
            Assert.Null(w.PlaceOrder("GLDE", Side.Short, OrderKind.Market, q));
            s.Price *= 3; s.Fair *= 3;
            w.Advance(16);
            Assert.True(w.Qty("GLDE") >= 0);
        }

        [Fact]
        public void ImpactGrowsWithSize()
        {
            var w = AtOpen();
            var s = w.Market.Get("HLXG");
            double a = w.Market.ImpactPrice(s, 100, true), b = w.Market.ImpactPrice(s, 100000, true);
            Assert.True(b > a);
            Assert.True(w.Market.ImpactPrice(s, 100000, false) < s.Price);
        }

        [Fact]
        public void OwnershipTierNotifiesCeo()
        {
            var w = AtOpen();
            w.Cash = 1_000_000;
            var s = w.Market.Get("HLXG");
            long q = (long)(s.Shares * 0.011);
            Assert.Null(w.PlaceOrder("HLXG", Side.Buy, OrderKind.Market, q));
            Assert.True(w.Ownership("HLXG") >= 0.01);
            Assert.Contains(w.Messages, m => m.From == "helena");
        }
    }

    public class SocialTests
    {
        [Fact]
        public void TierThresholds()
        {
            Assert.Equal(0, Rel.Tier(0));
            Assert.Equal(1, Rel.Tier(15));
            Assert.Equal(2, Rel.Tier(35));
            Assert.Equal(3, Rel.Tier(60));
            Assert.Equal(4, Rel.Tier(85));
        }

        [Fact]
        public void DeepTiersRequireStoryMoments()
        {
            var w = World.NewGame("Test", 3);
            w.AddRel("theo", 80, true);
            Assert.Equal(59, w.Rel("theo"));
            w.MarkDone("theo_walt");
            w.AddRel("theo", 40, true);
            Assert.Equal(99, w.Rel("theo"));
        }

        [Fact]
        public void GiftsAndChatsRaiseRelationship()
        {
            var w = World.NewGame("Test", 4);
            w.SetMet("penny");
            w.SmallTalk("penny");
            Assert.Equal(2, w.Rel("penny"));
            w.SmallTalk("penny"); // same day: no extra gain
            Assert.Equal(2, w.Rel("penny"));
            w.Items["gadget"] = 1;
            w.GiftReaction("penny", "gadget", out int d);
            Assert.True(d >= 6);
            Assert.False(w.CanGift("penny"));
        }

        [Fact]
        public void SchedulesPlaceCharactersInOpenLocations()
        {
            var w = World.NewGame("Test", 5);
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 8 * 60);
            Assert.Contains("penny", w.CharactersAt("cafe"));
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 11 * 60);
            Assert.Contains("theo", w.CharactersAt("exchange"));
            Assert.DoesNotContain("theo", w.CharactersAt("cafe"));
        }
    }

    public class ContentTests
    {
        static readonly HashSet<string> Verbs = new HashSet<string> { "rel", "flag", "unflag", "cash", "met", "rig", "news", "growth", "setday", "var", "msg", "sfx", "time", "call" };
        static readonly HashSet<string> Calls = new HashSet<string> { "nimbus_deal", "okfd_sell", "helena_placement", "fine_small", "fine_big", "pxpg_block", "pxpg_sell" };

        [Fact]
        public void DialogueParsesWithoutErrors()
        {
            var d = World.Dialogue;
            Assert.Empty(World.DialogueErrors);
            Assert.True(d.Count > 100);
        }

        [Fact]
        public void AllTargetsSpeakersEffectsAndConditionsAreValid()
        {
            var nodes = World.Dialogue;
            var w = World.NewGame("Test", 9);
            var problems = new List<string>();
            foreach (var n in nodes.Values)
            {
                foreach (var st in n.Steps)
                {
                    if (st.Kind == StepKind.Line && st.Speaker != "you" && st.Speaker != "narr" && Characters.Get(st.Speaker) == null && !Extras.All.ContainsKey(st.Speaker))
                        problems.Add(n.Id + ": unknown speaker " + st.Speaker);
                    if ((st.Kind == StepKind.Goto || st.Kind == StepKind.Jump) && !nodes.ContainsKey(st.Target)) problems.Add(n.Id + ": missing target " + st.Target);
                    if (st.Cond != null) { try { w.Check(st.Cond); } catch (Exception e) { problems.Add(n.Id + ": bad condition " + st.Cond + " " + e.Message); } }
                    var effects = new List<string>(st.Effects);
                    if (st.Choices != null)
                        foreach (var c in st.Choices)
                        {
                            effects.AddRange(c.Effects);
                            if (c.Target != "end" && !nodes.ContainsKey(c.Target)) problems.Add(n.Id + ": missing choice target " + c.Target);
                            if (c.Cond != null) { try { w.Check(c.Cond); } catch (Exception e) { problems.Add(n.Id + ": bad choice cond " + c.Cond + " " + e.Message); } }
                        }
                    foreach (var e in effects)
                    {
                        var t = DialogueParser.Tokens(e);
                        if (!Verbs.Contains(t[0])) { problems.Add(n.Id + ": unknown effect " + e); continue; }
                        if (t[0] == "rel" && Characters.Get(t[1]) == null) problems.Add(n.Id + ": rel unknown " + t[1]);
                        if (t[0] == "met" && Characters.Get(t[1]) == null) problems.Add(n.Id + ": met unknown " + t[1]);
                        if ((t[0] == "news" || t[0] == "growth") && w.Market.Get(t[1]) == null) problems.Add(n.Id + ": unknown ticker " + t[1]);
                        if (t[0] == "call" && !Calls.Contains(t[1])) problems.Add(n.Id + ": unknown call " + t[1]);
                    }
                }
            }
            Assert.Empty(problems);
        }

        [Fact]
        public void EveryCharacterHasAMeetNodeAndEveryEventHasANode()
        {
            var nodes = World.Dialogue;
            foreach (var c in Characters.All) Assert.True(nodes.ContainsKey(c.Id + "_meet"), c.Id + "_meet missing");
            foreach (var e in Story.Events)
            {
                if (e.Trig == Trig.Talk || e.Trig == Trig.Arrive || e.Trig == Trig.Cutscene) Assert.True(nodes.ContainsKey(e.Node), "node missing for " + e.Id);
                if (e.Trig == Trig.Talk) Assert.NotNull(Characters.Get(e.Who));
                if (e.Trig == Trig.Arrive) Assert.NotNull(Locations.Get(e.Who));
            }
            Assert.Equal(Story.Events.Count, Story.Events.Select(e => e.Id).Distinct().Count());
        }

        [Fact]
        public void AllTextUsesGlyphsTheFontHas()
        {
            var text = new List<string> { Scripts.Main, Scripts.Traders, Scripts.Ceos, Scripts.Townsfolk };
            foreach (var c in Characters.All) { text.Add(c.Bio); text.Add(c.Title); foreach (var tier in c.SmallTalk) text.AddRange(tier); text.AddRange(c.TipIntro); if (c.Hire != null) { text.Add(c.Hire.PerkName); text.Add(c.Hire.PerkDesc); } }
            foreach (var c in Companies.All) { text.Add(c.Blurb); text.Add(c.Name); }
            foreach (var i in Items.All) { text.Add(i.Desc); text.Add(i.Name); }
            foreach (var l in Locations.All) text.Add(l.Desc);
            text.AddRange(Headlines.Good); text.AddRange(Headlines.Bad);
            var missing = new HashSet<char>();
            var q = Fonts.Main.Get('?');
            foreach (var s in text)
                foreach (char ch in s)
                    if (ch != '\n' && ch != '\r' && ch != '?' && Fonts.Main.Get(ch) == q) missing.Add(ch);
            Assert.Empty(missing);
        }

        [Fact]
        public void CompanyDefinitionsAreConsistent()
        {
            Assert.Equal(16, Companies.All.Count);
            Assert.Equal(Companies.All.Count, Companies.All.Select(c => c.Ticker).Distinct().Count());
            foreach (var c in Companies.All)
            {
                Assert.Equal(4, c.Ticker.Length);
                if (c.CeoChar != null) Assert.Equal(c.Ticker, Characters.Get(c.CeoChar).Company);
            }
        }
    }

    public class CastTests
    {
        static readonly string[] KnownPerks = { "underwriter", "hype", "spirit", "closer", "press", "banker", "cofounder", "creative", "quant", "builder", "frugal", "podcast", "barista", "learner", "networker" };

        [Fact]
        public void ThirtyTwoCharactersWithValidData()
        {
            Assert.Equal(32, Characters.All.Count);
            Assert.Equal(32, Characters.All.Select(c => c.Id).Distinct().Count());
            foreach (var c in Characters.All)
            {
                Assert.Same(c, Characters.Get(c.Id));
                Assert.Equal(5, c.SmallTalk.Length);
                Assert.All(c.SmallTalk, tier => Assert.NotEmpty(tier));
                foreach (var it in c.Loves.Concat(c.Likes).Concat(c.Dislikes)) Assert.True(Items.Get(it) != null, c.Id + " gift " + it);
                Assert.NotEmpty(c.Schedule);
                foreach (var sl in c.Schedule) Assert.True(Locations.Get(sl.Loc) != null, c.Id + " at " + sl.Loc);
                if (c.Hire != null) Assert.Contains(c.Hire.Perk, KnownPerks);
                if (c.Company != null)
                {
                    var co = Companies.All.Find(x => x.Ticker == c.Company);
                    Assert.NotNull(co);
                    Assert.Equal(c.Id, co.CeoChar);
                    Assert.Equal(c.Name, co.Ceo);
                }
            }
            Assert.Equal(11, Characters.All.Count(c => c.Company != null));
        }

        [Fact]
        public void NoLocationIsOvercrowded()
        {
            int worst = 0; string where = "";
            for (int wd = 0; wd < 7; wd++)
            {
                int day = Cal.StartDay; while (Cal.Weekday(day) != wd) day++;
                for (int h = 0; h < 24; h++)
                {
                    var counts = new Dictionary<string, int>();
                    foreach (var c in Characters.All)
                    {
                        string loc = c.WhereAt(day, h);
                        if (loc == null || !Locations.Get(loc).IsOpen((long)day * Cal.DayMin + h * 60)) continue;
                        counts.TryGetValue(loc, out int n);
                        counts[loc] = n + 1;
                    }
                    foreach (var kv in counts) if (kv.Value > worst) { worst = kv.Value; where = kv.Key + " day " + wd + " " + h + ":00"; }
                }
            }
            Assert.True(worst <= LocationScene.PageSize, "busiest: " + worst + " at " + where);
        }

        [Fact]
        public void TownsfolkStoryBeatsGateTheDeepestTiers()
        {
            var w = World.NewGame("Test", 9);
            w.SetMet("kenji");
            w.AddRel("kenji", 100, true);
            Assert.Equal(59, w.Rel("kenji")); // Close Friend needs the first beat
            var s1 = w.TalkEvent("kenji");
            Assert.NotNull(s1);
            Assert.Equal("kenji_s1", s1.Id);
            new DialogueRunnerHelper(w, s1.Node).RunFirstChoices();
            w.MarkDone(s1.Id);
            w.AddRel("kenji", 100, true);
            Assert.Equal(84, w.Rel("kenji")); // Confidant needs the second beat
            var s2 = w.TalkEvent("kenji");
            Assert.Equal("kenji_s2", s2.Id);
            new DialogueRunnerHelper(w, s2.Node).RunFirstChoices();
            w.MarkDone(s2.Id);
            Assert.True(w.HasFlag("kenji_hireable"));
            w.AddRel("kenji", 100, true);
            Assert.Equal(100, w.Rel("kenji"));
        }

        [Fact]
        public void EveryTownsfolkDialogueRunsToTheEnd()
        {
            foreach (var kv in Townsfolk.Beats)
                foreach (var node in new[] { kv.Key + "_meet", kv.Key + "_s1", kv.Key + "_s2" })
                    for (int pick = 0; pick < 3; pick++)
                    {
                        var w = World.NewGame("Test", 11);
                        w.Cash = 50000;
                        w.SetFlag("hugo_loan"); w.SetFlag("sofia_painting");
                        if (pick == 2) { w.Cash = 300000; w.SetFlag("company_unlocked"); w.FoundCompany("Test Co", 0, 50000); }
                        var r = new DialogueRunner(w, World.Dialogue, node);
                        int guard = 0;
                        while (!r.Done && guard++ < 50)
                        {
                            if (r.CurrentChoices != null) r.Choose(Math.Min(pick, r.CurrentChoices.Count - 1));
                            else r.Advance();
                        }
                        Assert.True(r.Done, node + " did not finish");
                    }
        }

        [Fact]
        public void OldSavesWithoutTheNewCastStillLoad()
        {
            var w = World.NewGame("Old", 4);
            var json = w.ToJson();
            var chars = json["chars"];
            foreach (var c in Townsfolk.All) chars.Obj.Remove(c.Id);
            var w2 = World.FromJson(JNode.Parse(json.ToString()));
            foreach (var c in Townsfolk.All) { Assert.True(w2.Chars.ContainsKey(c.Id)); Assert.False(w2.Met(c.Id)); }
            w2.Advance(60 * 24);
        }

        sealed class DialogueRunnerHelper
        {
            readonly DialogueRunner r;
            public DialogueRunnerHelper(World w, string node) { r = new DialogueRunner(w, World.Dialogue, node); }
            public void RunFirstChoices()
            {
                int guard = 0;
                while (!r.Done && guard++ < 50) { if (r.CurrentChoices != null) r.Choose(0); else r.Advance(); }
            }
        }
    }

    public class CompanyTests
    {
        static World WithCompany()
        {
            var w = World.NewGame("Test", 11);
            w.Cash = 200000;
            Assert.Null(w.FoundCompany("Test Labs", 0, 50000));
            return w;
        }

        [Fact]
        public void FoundingMovesCashAndCreatesTicker()
        {
            var w = WithCompany();
            Assert.Equal(200000 - 50000 - PlayerCompany.FoundingFee, w.Cash, 6);
            Assert.Equal(50000, w.Company.Cash, 6);
            Assert.Equal("TSTL", w.Company.Ticker);
            Assert.Equal(1.0, w.Company.FounderStake, 6);
            Assert.NotNull(w.FoundCompany("Again", 0, 10000));
        }

        [Fact]
        public void EquityGrantsDilute()
        {
            var w = WithCompany();
            var c = w.Company;
            var cand = c.Candidates[0];
            c.Hire(w, cand.E, cand.Ask, 0.02);
            Assert.Equal(0.98, c.FounderStake, 3);
            Assert.Single(c.Staff);
        }

        [Fact]
        public void AcceptChanceRisesWithSalaryAndEquity()
        {
            var w = WithCompany();
            var c = w.Company;
            var cand = c.Candidates[0];
            double lo = c.AcceptChance(cand, cand.Ask * 0.8, 0), hi = c.AcceptChance(cand, cand.Ask * 1.2, 0), eq = c.AcceptChance(cand, cand.Ask * 0.8, 0.05);
            Assert.True(hi > lo);
            Assert.True(eq >= lo);
        }

        [Fact]
        public void WeeklyTickBurnsCashWithoutProduct()
        {
            var w = WithCompany();
            var c = w.Company;
            c.Hire(w, c.Candidates[0].E, 80000, 0);
            double before = c.Cash;
            c.WeeklyTick(w);
            Assert.True(c.Cash < before);
            Assert.Equal(0, c.LastRevenue);
        }

        [Fact]
        public void ProductLaunchBringsRevenue()
        {
            var w = WithCompany();
            var c = w.Company;
            c.Hire(w, new Employee { Name = "Eng", Role = Role.Engineering, Skill = 9, Look = new Look() }, 90000, 0);
            c.Hire(w, new Employee { Name = "Mkt", Role = Role.Marketing, Skill = 8, Look = new Look() }, 70000, 0);
            for (int i = 0; i < 30 && !c.ProductReady; i++) c.WeeklyTick(w);
            Assert.True(c.ProductReady);
            c.Launch();
            Assert.Equal(1, c.Version);
            for (int i = 0; i < 8; i++) c.WeeklyTick(w);
            Assert.True(c.LastRevenue > 0);
            Assert.True(c.Customers > 0);
        }

        [Fact]
        public void IpoListsStockAndLocksFounderShares()
        {
            var w = WithCompany();
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 10 * 60);
            var c = w.Company;
            c.Valuation = 6000000;
            long before = c.TotalShares;
            double open = w.DoIpo(0.2, 0.1, 0.5);
            Assert.True(c.Listed);
            var s = w.Market.Get(c.Ticker);
            Assert.NotNull(s);
            Assert.True(s.IsPlayerCompany);
            Assert.Equal(c.TotalShares, s.Shares);
            Assert.True(c.TotalShares > before);
            var p = w.Pos(c.Ticker);
            Assert.True(p.Qty > 0);
            Assert.Equal(p.Qty, p.Locked);
            Assert.NotNull(w.PlaceOrder(c.Ticker, Side.Sell, OrderKind.Market, 1)); // locked
            Assert.True(open > 0);
        }
    }

    public class PersistenceTests
    {
        [Fact]
        public void JsonRoundTripsSpecialCharacters()
        {
            var o = JNode.NewObj().Set("s", "quote\" back\\ \n tab\t ♥").Set("n", 1.0 / 3).Set("b", true);
            var p = JNode.Parse(o.ToString());
            Assert.Equal(o["s"].S(), p["s"].S());
            Assert.Equal(o["n"].D(), p["n"].D());
            Assert.True(p["b"].B());
        }

        [Fact]
        public void WorldSaveLoadIsLossless()
        {
            var w = World.NewGame("Saver", 77);
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 11 * 60);
            w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 20);
            w.SetMet("theo"); w.AddRel("theo", 12, true);
            w.Cash += 50000;
            w.FoundCompany("Saver Co", 2, 20000);
            w.Advance(60 * 24 * 10);
            string a = w.ToJson().ToString();
            var w2 = World.FromJson(JNode.Parse(a));
            Assert.Equal(a, w2.ToJson().ToString());
            // the loaded world keeps simulating identically
            w.Advance(600); w2.Advance(600);
            Assert.Equal(w.ToJson().ToString(), w2.ToJson().ToString());
        }
    }

    public class EventTests
    {
        static World AtTen(ulong seed = 3)
        {
            var w = World.NewGame("Test", seed);
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + 10 * 60);
            w.Cash = 100000;
            w.Toasts.Clear();
            return w;
        }

        static IpoInfo FileIpo(World w)
        {
            w.Events.Active.Add(new MarketEvent { Id = 999, Kind = "ipo", Due = w.Time + 1 });
            w.Advance(2);
            return w.Events.Ipos.Last();
        }

        [Theory]
        [InlineData(3UL)]
        [InlineData(11UL)]
        [InlineData(19UL)]
        public void IpoListsAndFillsRequestsAtTheIpoPrice(ulong seed)
        {
            var w = AtTen(seed);
            var ipo = FileIpo(w);
            Assert.Equal("filed", ipo.Status);
            Assert.Null(w.Market.Get(ipo.Ticker));
            double nw = w.NetWorth();
            Assert.Null(w.RequestIpo(ipo.Ticker, 5000, Device.Laptop));
            Assert.Equal(95000, w.Cash, 6);
            Assert.Equal(5000, w.EscrowTotal, 6);
            Assert.Equal(nw, w.NetWorth(), 6); // escrow still counts toward net worth
            int listings = w.Market.Stocks.Count;
            w.AdvanceTo((long)ipo.ListDay * Cal.DayMin + 12 * 60);
            Assert.Equal(0, w.EscrowTotal, 6);
            if (ipo.Status == "withdrawn") { Assert.Equal(100000, w.Cash, 6); return; }
            Assert.Equal("listed", ipo.Status);
            var s = w.Market.Get(ipo.Ticker);
            Assert.NotNull(s);
            Assert.Equal(listings + 1, w.Market.Stocks.Count);
            Assert.Equal(w.Day, s.ListedDay);
            long q = w.Qty(ipo.Ticker);
            Assert.True(q > 0);
            Assert.Equal(ipo.Price, w.Pos(ipo.Ticker).AvgCost, 6);
            // every dollar requested is either shares at the IPO price or refunded
            double flows = w.Ledger.Where(l => !l.Savings && l.Desc.Contains(ipo.Ticker)).Sum(l => l.Amount);
            Assert.Equal(-q * ipo.Price, flows, 2);
            Assert.Contains(w.News, n => n.Category == NewsCat.Ipo && n.Ticker == ipo.Ticker);
        }

        [Theory]
        [InlineData(3UL)]
        [InlineData(8UL)]
        [InlineData(13UL)]
        public void TakeoverPinsTheTargetAndPaysShareholders(ulong seed)
        {
            var w = AtTen(seed);
            var t = w.Market.Get("SPRT");
            var a = w.Market.Get("HRBR");
            Assert.Null(w.PlaceOrder("SPRT", Side.Buy, OrderKind.Market, 1000));
            w.Events.Deals.Add(new DealInfo { Acquirer = a.Ticker, Target = t.Ticker, AcquirerName = a.Name, TargetName = t.Name, Status = "rumor", Announced = w.Day });
            w.Events.Active.Add(new MarketEvent { Id = 998, Kind = "mna", Stage = 1, A = a.Ticker, B = t.Ticker, P2 = 0.3, P3 = t.Price, Due = w.Time + 1 });
            w.Advance(2);
            var deal = w.Events.FindDeal(t.Ticker);
            Assert.Equal("pending", deal.Status);
            Assert.True(t.OfferPrice > 0);
            w.AdvanceTo((long)Cal.NextTradingDay(Cal.NextTradingDay(w.Day)) * Cal.DayMin + 12 * 60);
            Assert.InRange(t.Price / t.OfferPrice, 0.93, 1.02); // trades just under the offer
            double cash = w.Cash;
            w.AdvanceTo((long)deal.CloseDay * Cal.DayMin + 12 * 60);
            if (deal.Status == "closed")
            {
                Assert.True(t.Delisted);
                Assert.Null(w.Pos("SPRT"));
                Assert.Equal(cash + 1000 * t.Price, w.Cash, 2);
                Assert.InRange(t.Price / deal.Price, 0.999, 1.001);
            }
            else
            {
                Assert.Equal("collapsed", deal.Status);
                Assert.False(t.Delisted);
                Assert.Equal(0, t.OfferPrice);
            }
        }

        [Fact]
        public void DelistingKeepsTheIndexContinuous()
        {
            var w = AtTen();
            double main = w.Market.MainIndex, vent = w.Market.VentureIndex;
            w.Delist(w.Market.Get("SPRT"), 0.25, "Test delisting");
            Assert.Equal(vent, w.Market.VentureIndex, 6);
            Assert.Equal(main, w.Market.MainIndex, 6);
        }

        [Fact]
        public void SplitAdjustsPositionsOrdersAndPrice()
        {
            var w = AtTen();
            var s = w.Market.Get("SMPH");
            Assert.Null(w.PlaceOrder("SMPH", Side.Buy, OrderKind.Market, 100));
            w.Rig = 1;
            Assert.Null(w.PlaceOrder("SMPH", Side.Buy, OrderKind.Limit, 10, Math.Round(s.Price * 0.8, 2)));
            double price = s.Price, cost = w.Pos("SMPH").AvgCost, cap = s.MarketCap, main = w.Market.MainIndex;
            double trig = w.Orders[0].Trigger;
            w.SplitStock(s, 2);
            Assert.Equal(200, w.Qty("SMPH"));
            Assert.Equal(cost / 2, w.Pos("SMPH").AvgCost, 6);
            Assert.Equal(price / 2, s.Price, 6);
            Assert.Equal(cap, s.MarketCap, 2);
            Assert.Equal(main, w.Market.MainIndex, 6);
            Assert.Equal(20, w.Orders[0].Qty);
            Assert.Equal(trig / 2, w.Orders[0].Trigger, 6);
        }

        [Fact]
        public void RateDecisionsFallOnTheSecondWednesday()
        {
            int d = Cal.StartDay;
            for (int i = 0; i < 12; i++)
            {
                int rd = EventDirector.NextRateDay(d);
                Cal.MonthDay(rd, out _, out int dom);
                Assert.Equal(3, Cal.Weekday(rd));
                Assert.InRange(dom, 8, 14);
                d = rd + 1;
            }
        }
    }

    public class BankAndPhoneTests
    {
        static World At(int hour, string loc = "home", ulong seed = 5)
        {
            var w = World.NewGame("Test", seed);
            w.AdvanceTo((long)Cal.StartDay * Cal.DayMin + hour * 60);
            w.Location = loc;
            w.Toasts.Clear();
            return w;
        }

        [Fact]
        public void LedgerTracksEveryCashMovement()
        {
            var w = At(10);
            Assert.Null(w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 10));
            var e = w.Ledger.Last();
            Assert.True(e.Amount < 0);
            Assert.Equal(w.Cash, e.Balance, 6);
            Assert.Null(w.MoveToSavings(2000));
            Assert.Equal(2000, w.Savings, 6);
            Assert.Contains(w.Ledger, l => l.Savings && l.Amount == 2000);
            Assert.Null(w.MoveFromSavings(500));
            Assert.Equal(1500, w.Savings, 6);
            Assert.NotNull(w.MoveToSavings(0));
        }

        [Fact]
        public void SavingsEarnInterestMonthly()
        {
            var w = At(10);
            w.Cash = 50000;
            w.MoveToSavings(40000);
            double apy = w.Events.SavingsApy;
            w.AdvanceTo((long)Story.D(2, 1) * Cal.DayMin + 12 * 60);
            Assert.InRange(w.Savings - 40000, 40000 * apy / 12 * 0.5, 40000 * apy / 12 * 1.5);
        }

        [Fact]
        public void BatteryDrainsAwayAndChargesAtHome()
        {
            var w = At(10, "park");
            w.Battery = 50;
            w.Advance(100);
            Assert.Equal(50 - 3.5, w.Battery, 3);
            w.PhoneModel = 1;
            w.Advance(100);
            Assert.Equal(50 - 3.5 - 3.5 * 0.55, w.Battery, 3);
            w.PhoneActive = true;
            double b = w.Battery;
            w.Advance(10);
            Assert.True(w.Battery < b - 0.5);
            w.PhoneActive = false;
            w.Location = "home";
            w.Battery = 10;
            w.Advance(30);
            Assert.Equal(40, w.Battery, 3);
            w.Advance(120);
            Assert.Equal(100, w.Battery, 3);
        }

        [Fact]
        public void PhoneTradesAnywhereButCostsBattery()
        {
            var w = At(10, "park");
            w.Battery = 30;
            Assert.NotNull(w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 5, 0, Device.Laptop));
            Assert.Null(w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 5, 0, Device.Phone));
            Assert.Equal(5, w.Qty("NMBS"));
            Assert.Equal(29, w.Battery, 3);
            w.Battery = 0;
            Assert.NotNull(w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 5, 0, Device.Phone));
            w.SetMet("theo");
            Assert.NotNull(w.SendText("theo", TextKinds.Chat, Device.Phone));
            Assert.False(w.PushAllowed);
            w.PowerBanks = 1;
            w.UsePowerBank();
            Assert.Equal(50, w.Battery, 3);
            Assert.True(w.PushAllowed);
        }

        [Fact]
        public void TextsGetRepliesThatShowOnBothDevices()
        {
            var w = At(10, "cafe");
            w.SetMet("theo");
            int n = w.Messages.Count;
            Assert.Null(w.SendText("theo", TextKinds.Where, Device.Phone));
            Assert.True(w.AwaitingReply("theo"));
            Assert.NotNull(w.SendText("theo", TextKinds.Chat, Device.Phone)); // one at a time
            Assert.True(w.Messages[n].Mine);
            w.Advance(30);
            Assert.False(w.AwaitingReply("theo"));
            var reply = w.Messages.Last();
            Assert.Equal("theo", reply.From);
            Assert.False(reply.Mine);
            Assert.False(reply.Read);
            Assert.Equal(1, w.UnreadMessages() - w.Messages.Count(m => m.From != "theo" && !m.Read));
            // the laptop only works at home
            Assert.NotNull(w.SendText("theo", TextKinds.Chat, Device.Laptop));
            w.Location = "home";
            Assert.Null(w.SendText("theo", TextKinds.Chat, Device.Laptop));
        }

        [Fact]
        public void LateNightTextsAreAnsweredInTheMorning()
        {
            var w = At(23, "home");
            w.AdvanceTo(w.Time + 30);
            w.SetMet("rosa");
            int day = w.Day;
            Assert.Null(w.SendText("rosa", TextKinds.Chat, Device.Laptop));
            w.AdvanceTo((long)(day + 1) * Cal.DayMin + 7 * 60 + 59);
            Assert.True(w.AwaitingReply("rosa"));
            w.AdvanceTo((long)(day + 1) * Cal.DayMin + 9 * 60 + 5);
            var reply = w.Messages.Last(m => m.From == "rosa");
            Assert.False(reply.Mine);
            Assert.StartsWith("Sorry, was asleep!", reply.Text);
        }

        [Fact]
        public void NewSystemsSurviveSaveAndLoad()
        {
            var w = At(10, "home");
            w.Cash = 50000;
            w.MoveToSavings(1234);
            w.SetMet("theo");
            w.SendText("theo", TextKinds.Tip, Device.Laptop);
            w.Battery = 42.5; w.PowerBanks = 2; w.PhoneModel = 1;
            w.Events.Active.Add(new MarketEvent { Id = 997, Kind = "ipo", Due = w.Time + 1 });
            w.Advance(2);
            var ipo = w.Events.Ipos.Last();
            w.RequestIpo(ipo.Ticker, 3000, Device.Laptop);
            string a = w.ToJson().ToString();
            var w2 = World.FromJson(JNode.Parse(a));
            Assert.Equal(a, w2.ToJson().ToString());
            Assert.Equal(1234, w2.Savings, 6);
            Assert.Equal(3000, w2.EscrowTotal, 6);
            Assert.True(w2.AwaitingReply("theo"));
            Assert.Equal(2, w2.PowerBanks);
            w.Advance(600); w2.Advance(600);
            Assert.Equal(w.ToJson().ToString(), w2.ToJson().ToString());
        }
    }

    public class SimulationTests
    {
        [Fact]
        public void YearOfSimulationKeepsPricesSane()
        {
            var w = World.NewGame("Sim", 1234);
            w.AdvanceTo((long)Story.D(12, 31) * Cal.DayMin + 20 * 60);
            foreach (var s in w.Market.Stocks)
            {
                Assert.False(double.IsNaN(s.Price));
                Assert.True(s.Price > 0);
            }
            Assert.True(w.Chapter >= 4);
            Assert.Contains("report", w.PendingCards);
            Assert.True(w.News.Count > 50);
        }
    }
}
