using System;
using System.Collections.Generic;

namespace TickerTown
{
    public enum Trig
    {
        Talk,      // offered as a starred option when talking to a character
        Arrive,    // plays as a cutscene when arriving at a location
        Cutscene,  // plays as soon as the player is somewhere safe (home/location/map)
        World,     // silent world change, checked every in-game hour (and at the open)
        Phone,     // delivers a phone message
    }

    public sealed class StoryEvent
    {
        public string Id, Who, Node, Label, Text;
        public Trig Trig;
        public Func<World, bool> When;
        public Action<World> Do;
        public int Priority;
    }

    public sealed class Goal
    {
        public string Id, Text;
        public Func<World, bool> Done;
        public double Reward;
    }

    public sealed class ChapterDef
    {
        public int Number;
        public string Title, Blurb;
        public List<Goal> Goals = new List<Goal>();
    }

    /// <summary>Story timeline: chapters, goals and all scripted events.</summary>
    public static class Story
    {
        public static int D(int month, int dom) => Cal.DayOf(Cal.StoryYear, month - 1, dom);
        public static long T(int month, int dom, int hour, int minute = 0) => (long)D(month, dom) * Cal.DayMin + hour * 60 + minute;

        static bool At(World w, int month, int dom, int hour) => w.Time >= T(month, dom, hour);
        static bool Window(World w, int month, int dom, int fromHour, int toHour) => w.Time >= T(month, dom, fromHour) && w.Time < T(month, dom, toHour);

        // ------------------------------------------------------------------ chapters
        public static readonly List<ChapterDef> Chapters = new List<ChapterDef>
        {
            new ChapterDef { Number = 0, Title = "Prologue", Blurb = "A dusty rig and $10,000." },
            new ChapterDef
            {
                Number = 1, Title = "Learning the Ropes", Blurb = "January - March. Find your feet in Ticker Town.",
                Goals =
                {
                    new Goal { Id = "g1_trade", Text = "Make your first trade", Done = w => w.HasFlag("first_trade"), Reward = 250 },
                    new Goal { Id = "g1_meet", Text = "Meet 4 people around town", Done = w => w.MetCount() >= 4, Reward = 500 },
                    new Goal { Id = "g1_nw", Text = "Reach $15,000 net worth", Done = w => w.NetWorth() >= 15000, Reward = 750 },
                    new Goal { Id = "g1_own", Text = "Own 1% of any company", Done = w => w.MaxOwnership() >= 0.01, Reward = 1000 },
                },
            },
            new ChapterDef
            {
                Number = 2, Title = "Making Moves", Blurb = "April - June. Bigger bets, bigger names.",
                Goals =
                {
                    new Goal { Id = "g2_nw", Text = "Reach $40,000 net worth", Done = w => w.NetWorth() >= 40000, Reward = 2000 },
                    new Goal { Id = "g2_friend", Text = "Become friends with someone", Done = w => w.BestRel() >= Rel.TierMin[2], Reward = 1000 },
                    new Goal { Id = "g2_found", Text = "Found your own company", Done = w => w.Company != null, Reward = 2500 },
                    new Goal { Id = "g2_own", Text = "Own 5% of any company", Done = w => w.MaxOwnership() >= 0.05, Reward = 3000 },
                },
            },
            new ChapterDef
            {
                Number = 3, Title = "Building Something", Blurb = "July - September. Your company takes shape.",
                Goals =
                {
                    new Goal { Id = "g3_hire", Text = "Have 3 employees", Done = w => w.Company != null && w.Company.Staff.Count >= 3, Reward = 5000 },
                    new Goal { Id = "g3_launch", Text = "Launch your first product", Done = w => w.Company != null && w.Company.Version >= 1, Reward = 5000 },
                    new Goal { Id = "g3_nw", Text = "Reach $150,000 net worth", Done = w => w.NetWorth() >= 150000, Reward = 7500 },
                    new Goal { Id = "g3_close", Text = "Have a Close Friend", Done = w => w.BestRel() >= Rel.TierMin[3], Reward = 5000 },
                },
            },
            new ChapterDef
            {
                Number = 4, Title = "The Bell", Blurb = "October - December. Ring it.",
                Goals =
                {
                    new Goal { Id = "g4_ipo", Text = "Take your company public", Done = w => w.Company != null && w.Company.Listed, Reward = 25000 },
                    new Goal { Id = "g4_nw", Text = "Reach $500,000 net worth", Done = w => w.NetWorth() >= 500000, Reward = 20000 },
                    new Goal { Id = "g4_confidant", Text = "Have a Confidant", Done = w => w.BestRel() >= Rel.TierMin[4], Reward = 10000 },
                    new Goal { Id = "g4_gala", Text = "Attend the Winter Gala", Done = w => w.HasFlag("gala_done"), Reward = 5000 },
                },
            },
            new ChapterDef { Number = 5, Title = "Open Market", Blurb = "The story year is over. The market never sleeps." },
        };

        public static int ChapterForDay(int day)
        {
            int m = Cal.Month(day);
            if (Cal.Year(day) > Cal.StoryYear) return 5;
            return 1 + m / 3;
        }

        // ------------------------------------------------------------------ events
        static StoryEvent Talk(string id, string who, string label, Func<World, bool> when, int pri = 0)
            => new StoryEvent { Id = id, Trig = Trig.Talk, Who = who, Node = id, Label = label, When = when, Priority = pri };

        static StoryEvent Arrive(string id, string loc, Func<World, bool> when)
            => new StoryEvent { Id = id, Trig = Trig.Arrive, Who = loc, Node = id, When = when };

        static StoryEvent Cut(string id, Func<World, bool> when, string node = null)
            => new StoryEvent { Id = id, Trig = Trig.Cutscene, Node = node ?? id, When = when };

        static StoryEvent WorldEv(string id, Func<World, bool> when, Action<World> act)
            => new StoryEvent { Id = id, Trig = Trig.World, When = when, Do = act };

        static StoryEvent Phone(string id, string from, string text, Func<World, bool> when, Action<World> act = null)
            => new StoryEvent { Id = id, Trig = Trig.Phone, Who = from, Text = text, When = when, Do = act };

        public static readonly List<StoryEvent> Events = new List<StoryEvent>
        {
            // ---------------- prologue & chapters ----------------
            Arrive("prologue", "home", w => true),
            Phone("theo_invite", "theo", "Walt's kid? It's Theo Grant, your uncle's old friend. Come find me on the Exchange floor, weekdays 9-4. -T", w => w.HasFlag("prologue_done")),
            Phone("mixer_invite", "theo", "Chamber of Commerce mixer at the Grand Hall, Fri Jan 27, 6pm-11pm. Every CEO in town will be there. Wear a jacket.", w => At(w, 1, 20, 9)),
            Arrive("mixer", "hall", w => Window(w, 1, 27, 18, 23)),
            Phone("company_unlock", "sam", "Hi! Sam Ito from Harbor Bank. With your track record, have you thought about starting your own business? Drop by the bank and we can register it.",
                w => !w.HasFlag("company_unlocked") && (w.Chapter >= 2 || w.NetWorth() >= 40000), w => w.SetFlag("company_unlocked")),
            WorldEv("sept_crash", w => At(w, 9, 19, 10) && w.MarketOpenNow(), w =>
            {
                w.Market.SetRegime(Regime.Crash, 3);
                w.PostNews("BLACK TUESDAY: panic selling sweeps every board", null, -1, true);
                foreach (var s in w.Market.Stocks) if (!s.Delisted) w.Market.NewsShock(s, -0.06 * s.Beta, true, 0.1);
                w.Notify("Market crash! Prices are collapsing.", Pal.Red, Sfx.Error);
            }),
            Phone("gala_invite", "theo", "The Winter Gala is Dec 20 at the Grand Hall, 6pm-11pm. Everyone who matters will be there. You matter now, kid.", w => At(w, 12, 10, 9)),
            Arrive("gala", "hall", w => Window(w, 12, 20, 18, 23)),

            // ---------------- Theo ----------------
            Talk("theo_short", "theo", "A dangerous lesson", w => w.Rel("theo") >= 15 && w.HasFlag("first_trade") && !w.HasFlag("unlock_short")),
            Talk("theo_walt", "theo", "About Uncle Walt", w => w.Rel("theo") >= 35 && w.Chapter >= 2),
            Talk("theo_underwriter", "theo", "Help with my company", w => w.Rel("theo") >= 60 && w.Company != null && w.IsDone("theo_walt")),
            Talk("theo_jacket", "theo", "Theo's news", w => w.Rel("theo") >= 85 && w.Chapter >= 4),

            // ---------------- Penny ----------------
            Talk("penny_glde", "penny", "Penny's big bet", w => w.Rel("penny") >= 15),
            WorldEv("glde_crash", w => At(w, 6, 12, 10) && w.MarketOpenNow(), w =>
            {
                var s = w.Market.Get("GLDE");
                w.Market.NewsShock(s, -0.75, true, 0.6);
                w.PostNews("Glide Scooters misses debt payment; shares collapse", "GLDE", -1, true);
                w.SetFlag("glde_crashed");
                if (w.Met("penny")) w.Message("penny", "i'm wiped out. like, totally. GLDE... can we talk? please?");
            }),
            Talk("penny_crisis", "penny", "Penny's crisis", w => w.HasFlag("glde_crashed"), 5),
            Talk("penny_payback", "penny", "Penny's comeback", w => w.HasFlag("penny_saved") && w.Rel("penny") >= 60 && w.DaysSince("penny_saved_day") >= 30),
            Talk("penny_best", "penny", "Something to say", w => w.Rel("penny") >= 85 && w.IsDone("penny_payback")),

            // ---------------- Rosa ----------------
            Talk("rosa_rumor", "rosa", "Bar gossip", w => w.Rel("rosa") >= 15),
            Talk("rosa_dream", "rosa", "Rosa's dream", w => w.Rel("rosa") >= 35 && w.Chapter >= 2),
            Arrive("rosa_opening", "bar", w => w.HasFlag("rosa_owns_bar") && w.DaysSince("rosa_invest_day") >= 21 && w.Hour() >= 18),
            Talk("rosa_close", "rosa", "A quiet moment", w => w.Rel("rosa") >= 85 && w.IsDone("rosa_dream")),

            // ---------------- Marcus ----------------
            Talk("marcus_walt", "marcus", "Vale and Walt", w => w.Chapter >= 2 && w.HasFlag("first_trade")),
            Talk("marcus_pxpg", "marcus", "Marcus's next target", w => w.Chapter >= 3 && w.IsDone("marcus_walt") && !w.HasFlag("pixelpop_resolved")),
            WorldEv("marcus_report", w => w.Company != null && w.Company.Listed && w.DaysSince("ipo_day") >= 14 && w.MarketOpenNow(), w =>
            {
                var s = w.Market.Get(w.Company.Ticker);
                if (s == null) return;
                w.Vars["marcus_attack_price"] = s.Price;
                w.Market.NewsShock(s, -0.16, true, 0.0);
                w.PostNews("Vale Capital publishes short report on " + w.Company.Name + ": 'All hype, no substance'", s.Ticker, -1, true);
                w.SetFlag("marcus_attack");
                w.SetDay("marcus_attack_day");
                w.Notify("Marcus Vale is shorting your company!", Pal.Red, Sfx.Error);
                if (w.Met("jules")) w.Message("jules", "Saw Vale's short report on your company. Want to fight back? Beat your next numbers. Nothing kills a short like good earnings.");
            }),
            WorldEv("marcus_squeezed", w => w.HasFlag("marcus_attack") && w.Company != null && w.Company.Listed && w.Market.Get(w.Company.Ticker) != null
                && w.Market.Get(w.Company.Ticker).Price >= w.Var("marcus_attack_price") * 1.2 && w.MarketOpenNow(), w =>
            {
                var s = w.Market.Get(w.Company.Ticker);
                w.Market.NewsShock(s, 0.10, true, 0.0);
                w.PostNews("SHORT SQUEEZE! Vale Capital forced to cover " + s.Ticker + " at a heavy loss", s.Ticker, 1, true);
                w.SetFlag("marcus_lost");
                w.Notify("You beat Marcus's short attack!", Pal.Lime, Sfx.Fanfare);
            }),
            Talk("marcus_truce", "marcus", "Marcus wants a word", w => w.HasFlag("marcus_lost") || w.HasFlag("marcus_burned"), 5),
            Talk("marcus_close", "marcus", "Marcus, unguarded", w => w.Rel("marcus") >= 85 && w.IsDone("marcus_truce")),

            // ---------------- Jules ----------------
            Talk("jules_ptlx", "jules", "Jules is digging", w => w.Rel("jules") >= 15),
            Talk("jules_story", "jules", "The big story", w => w.Chapter >= 3 && w.HasFlag("jules_lead") && w.Rel("jules") >= 35 && !w.HasFlag("ptlx_scandal")),
            WorldEv("ptlx_expose", w => !w.HasFlag("ptlx_scandal") && w.MarketOpenNow() && (w.HasFlag("jules_lead") ? At(w, 8, 14, 10) : At(w, 9, 11, 10)), w =>
            {
                var s = w.Market.Get("PTLX");
                w.Market.NewsShock(s, -0.45, true, 0.7);
                w.PostNews(w.HasFlag("jules_lead") ? "LEDGER EXCLUSIVE: Petrolux hid $40M in fines, cooked the books" : "Regulators raid Petrolux headquarters over hidden fines", "PTLX", -1, true);
                s.Ceo = "Interim CEO";
                w.SetFlag("ptlx_scandal");
                w.SetDay("ptlx_scandal_day");
                w.Notify("Petrolux scandal breaks!", Pal.Red, Sfx.Notify);
            }),
            Talk("jules_quit", "jules", "Jules's news", w => w.HasFlag("ptlx_scandal") && w.Rel("jules") >= 35 && w.DaysSince("ptlx_scandal_day") >= 5),
            Talk("jules_close", "jules", "Off the record", w => w.Rel("jules") >= 85 && w.IsDone("jules_quit")),

            // ---------------- Sam ----------------
            Talk("sam_bonsai", "sam", "Sam's hobby", w => w.Rel("sam") >= 15),
            Talk("sam_loan", "sam", "A better loan", w => w.Rel("sam") >= 35 && w.Company != null),
            Talk("sam_dilemma", "sam", "Sam's dilemma", w => w.Rel("sam") >= 60 && w.Chapter >= 3),
            Talk("sam_close", "sam", "Sam's thank-you", w => w.Rel("sam") >= 85 && w.IsDone("sam_dilemma")),

            // ---------------- Priya ----------------
            Talk("priya_napkin", "priya", "Napkin sketches", w => w.Rel("priya") >= 15),
            Talk("priya_quit", "priya", "Priya's decision", w => w.Rel("priya") >= 35 && w.Chapter >= 2 && w.IsDone("priya_napkin")),
            Talk("priya_launch", "priya", "Launch party", w => w.IsHired("priya") && w.Company != null && w.Company.Version >= 1),
            Talk("priya_close", "priya", "Late night at the cafe", w => w.Rel("priya") >= 85 && w.IsDone("priya_quit")),

            // ---------------- Vera ----------------
            Talk("vera_pxpg", "vera", "Vera's plans", w => w.Ownership("NMBS") >= 0.01 || w.Rel("vera") >= 15),
            Talk("vera_board", "vera", "Trouble on the board", w => w.Chapter >= 3 && w.Rel("vera") >= 35 && w.IsDone("vera_pxpg")),
            Talk("vera_deal", "vera", "A proposal", w => w.Rel("vera") >= 60 && w.Company != null && w.Company.Version >= 1),
            Talk("vera_close", "vera", "Vera, after hours", w => w.Rel("vera") >= 85 && w.IsDone("vera_board")),

            // ---------------- Gus ----------------
            Talk("gus_kids", "gus", "Gus's family", w => w.Rel("gus") >= 15),
            Talk("gus_vote", "gus", "The Okafor vote", w => w.Chapter >= 2 && (w.Rel("gus") >= 35 || w.Ownership("OKFD") >= 0.01) && w.IsDone("gus_kids")),
            Talk("gus_dinner", "gus", "An invitation", w => w.Rel("gus") >= 60 && w.IsDone("gus_vote")),
            Talk("gus_close", "gus", "Gus, reflective", w => w.Rel("gus") >= 85 && w.IsDone("gus_dinner")),

            // ---------------- Helena ----------------
            Talk("helena_funding", "helena", "HelixGen needs money", w => (w.Rel("helena") >= 15 || w.Ownership("HLXG") >= 0.01) && w.Time < T(5, 20, 9)),
            WorldEv("hlxg_trial", w => At(w, 5, 22, 10) && w.MarketOpenNow(), w =>
            {
                var s = w.Market.Get("HLXG");
                double p = 0.55 + (w.HasFlag("helena_funded") ? 0.15 : 0);
                bool ok = new Rng(w.Seed ^ 0xBADC0FFEUL).Next() < p;
                if (ok)
                {
                    w.Market.NewsShock(s, 0.85, true, 0.8);
                    s.Profitable = true; s.Growth = 0.25;
                    w.PostNews("HelixGen's HX-7 succeeds in final trial! Shares explode higher", "HLXG", 1, true);
                    w.SetFlag("hlxg_success");
                }
                else
                {
                    w.Market.NewsShock(s, -0.95, true, 0.8);
                    w.PostNews("HelixGen's HX-7 fails final trial; shares crushed", "HLXG", -1, true);
                    w.SetFlag("hlxg_fail");
                }
                w.SetFlag("hlxg_done");
                if (w.Met("helena")) w.Message("helena", ok ? "It WORKED. I can't stop crying. Come see me at the Tower?" : "The trial failed. I'm at the Tower. I don't really know what to do now.");
            }),
            Talk("helena_result", "helena", "The trial results", w => w.HasFlag("hlxg_done") && w.Met("helena"), 5),
            Talk("helena_close", "helena", "Helena's sister", w => w.Rel("helena") >= 85 && w.IsDone("helena_result")),

            // ---------------- Rex ----------------
            Talk("rex_tip", "rex", "Rex has a 'tip'", w => (w.Rel("rex") >= 15 || w.Ownership("PTLX") >= 0.01) && !w.HasFlag("ptlx_scandal")),
            WorldEv("ptlx_field", w => w.HasFlag("took_rex_tip") && w.DaysSince("rex_tip_day") >= 3 && w.MarketOpenNow() && !w.HasFlag("ptlx_scandal"), w =>
            {
                var s = w.Market.Get("PTLX");
                w.Market.NewsShock(s, 0.13, true, 0.6);
                w.PostNews("Petrolux announces major new oil field discovery", "PTLX", 1, true);
                w.SetFlag("ptlx_field");
            }),
            Arrive("agent_visit", "home", w => w.HasFlag("ptlx_scandal") && w.HasFlag("insider_trade") && w.DaysSince("ptlx_scandal_day") >= 7),
            Talk("rex_fall", "rex", "Rex, fallen", w => w.HasFlag("ptlx_scandal")),

            // ---------------- Maya ----------------
            Talk("maya_trouble", "maya", "Pixelpop's trouble", w => w.Rel("maya") >= 15 && !w.HasFlag("pixelpop_resolved")),
            Phone("pxpg_vote_msg", "maya", "Board vote on the Nimbus takeover is happening. You own enough of us to decide it. I'm at the Tower. Please come.",
                w => At(w, 7, 20, 9) && w.Ownership("PXPG") >= 0.05 && !w.HasFlag("pixelpop_resolved")),
            Talk("maya_vote", "maya", "The takeover vote", w => At(w, 7, 20, 9) && w.Ownership("PXPG") >= 0.05 && !w.HasFlag("pixelpop_resolved"), 10),
            WorldEv("pxpg_sale", w => At(w, 7, 25, 10) && !w.HasFlag("pixelpop_resolved") && w.MarketOpenNow(), w =>
            {
                w.SellPixelpop();
            }),
            WorldEv("starlight", w => w.HasFlag("pxpg_independent") && At(w, 9, 26, 10) && w.MarketOpenNow(), w =>
            {
                var s = w.Market.Get("PXPG");
                w.Market.NewsShock(s, 0.65, true, 0.8);
                s.Profitable = true;
                w.PostNews("Pixelpop's 'Starlight Diner' sells a million copies in a week!", "PXPG", 1, true);
                if (w.HasFlag("marcus_short_pxpg")) { w.SetFlag("marcus_burned"); w.PostNews("Vale Capital nursing big losses on Pixelpop short", "PXPG", 1, false); }
            }),
            Talk("maya_after", "maya", "Maya's next move", w => w.HasFlag("pixelpop_sold") && w.DaysSince("pxpg_sold_day") >= 10),
            Talk("maya_close", "maya", "Maya's thanks", w => w.Rel("maya") >= 85 && (w.IsDone("maya_after") || w.IsDone("maya_vote"))),

            // ---------------- company ----------------
            Phone("ipo_ready_msg", "theo", "Heard your company's numbers are looking strong. When you're ready to go public, the IPO desk at the Exchange is where it starts.",
                w => w.Company != null && !w.Company.Listed && w.Company.Valuation >= 3000000),
            Arrive("office_first", "office", w => true),
        };

        /// <summary>Each townsfolk character has two beats: one at Friend, one at Close Friend.</summary>
        static Story()
        {
            foreach (var kv in Townsfolk.Beats)
            {
                string who = kv.Key, s1 = who + "_s1", s2 = who + "_s2";
                Events.Add(Talk(s1, who, kv.Value[0], w => w.Rel(who) >= Rel.TierMin[2]));
                Events.Add(Talk(s2, who, kv.Value[1], w => w.Rel(who) >= Rel.TierMin[3] && w.IsDone(s1)));
            }
        }

        public static StoryEvent Find(string id)
        {
            foreach (var e in Events) if (e.Id == id) return e;
            return null;
        }
    }
}
