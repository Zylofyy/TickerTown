using System;
using System.Collections.Generic;

namespace TickerTown
{
    public enum Role { Engineering, Sales, Marketing, Finance, Ops }

    public sealed class ScheduleSlot
    {
        public int Days;   // bitmask: Sun=1, Mon=2, Tue=4, Wed=8, Thu=16, Fri=32, Sat=64
        public int From, To; // hours [From, To), To may be 24
        public string Loc;

        public const int Sun = 1, Mon = 2, Tue = 4, Wed = 8, Thu = 16, Fri = 32, Sat = 64;
        public const int Weekdays = Mon | Tue | Wed | Thu | Fri, Weekend = Sat | Sun, All = 127;

        public ScheduleSlot(int days, int from, int to, string loc) { Days = days; From = from; To = to; Loc = loc; }
    }

    public sealed class HireProfile
    {
        public Role Role;
        public int Skill;
        public double Salary;
        public string Perk;        // perk id
        public string PerkName;
        public string PerkDesc;
        public string NeedFlag;    // story flag required (null = none)
        public int NeedRel = 35;
    }

    public sealed class CharacterDef
    {
        public string Id, Name, Short, Title, Bio;
        public Look Look;
        public List<ScheduleSlot> Schedule = new List<ScheduleSlot>();
        public string[] Loves = new string[0], Likes = new string[0], Dislikes = new string[0];
        public double Reliability = 0.6;   // accuracy of tips
        public bool GivesTips;
        public string Company;             // ticker for CEOs
        public HireProfile Hire;
        public double InvestCap;           // max angel investment in player's company (0 = never)
        public string[][] SmallTalk;       // per relationship tier (0..4)
        public string[] TipIntro = { "Between you and me..." };
        public bool Hidden;                // not shown in contacts until met
        public string Gate59, Gate84;      // story conditions required to reach Close Friend / Confidant

        public string WhereAt(int day, int hour)
        {
            int bit = 1 << Cal.Weekday(day);
            foreach (var s in Schedule)
                if ((s.Days & bit) != 0 && hour >= s.From && hour < s.To) return s.Loc;
            return null;
        }
    }

    public sealed class CharState
    {
        public int Rel;
        public bool Met;
        public int LastTalkDay = -99, LastGiftDay = -99, LastTipDay = -99, LastMeetDay = -99, LastTextDay = -99;
        public bool Hired;
        public bool Invested;
        public string AwayUntilFlag; // character temporarily absent (story)

        public JNode ToJson() => JNode.NewObj().Set("r", Rel).Set("m", Met).Set("lt", LastTalkDay).Set("lg", LastGiftDay)
            .Set("lp", LastTipDay).Set("lm", LastMeetDay).Set("h", Hired).Set("inv", Invested).Set("lx", LastTextDay);

        public static CharState FromJson(JNode o) => new CharState
        {
            Rel = o["r"].I(), Met = o["m"].B(), LastTalkDay = o["lt"].I(-99), LastGiftDay = o["lg"].I(-99),
            LastTipDay = o["lp"].I(-99), LastMeetDay = o["lm"].I(-99), Hired = o["h"].B(), Invested = o["inv"].B(), LastTextDay = o["lx"].I(-99)
        };
    }

    public static class Rel
    {
        public static readonly string[] TierNames = { "Stranger", "Acquaintance", "Friend", "Close Friend", "Confidant" };
        public static readonly int[] TierMin = { 0, 15, 35, 60, 85 };

        public static int Tier(int rel)
        {
            for (int i = TierMin.Length - 1; i >= 0; i--) if (rel >= TierMin[i]) return i;
            return 0;
        }

        public static string TierName(int rel) => TierNames[Tier(rel)];
    }

    public sealed class ItemDef
    {
        public string Id, Name, Desc, SoldAt;
        public double Price;
        public Sprite Icon;
    }

    public static class Items
    {
        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            new ItemDef { Id = "coffee", Name = "Fancy Coffee", Price = 6, SoldAt = "cafe", Desc = "A caramel oat latte with a heart drawn in the foam." },
            new ItemDef { Id = "pastry", Name = "Pastry Box", Price = 24, SoldAt = "cafe", Desc = "Six croissants, still warm." },
            new ItemDef { Id = "flowers", Name = "Flowers", Price = 35, SoldAt = "park", Desc = "A cheerful bouquet from the park stall." },
            new ItemDef { Id = "plant", Name = "Bonsai Tree", Price = 60, SoldAt = "park", Desc = "Tiny, ancient-looking, needs patience." },
            new ItemDef { Id = "book", Name = "Investing Classic", Price = 28, SoldAt = "exchange", Desc = "A dog-eared copy of 'The Patient Investor'." },
            new ItemDef { Id = "gadget", Name = "Smart Gadget", Price = 240, SoldAt = "exchange", Desc = "Wireless earbuds with way too many features." },
            new ItemDef { Id = "wine", Name = "Vintage Wine", Price = 90, SoldAt = "bar", Desc = "Rosa's recommendation. Smells like money." },
            new ItemDef { Id = "cigar", Name = "Fine Cigars", Price = 150, SoldAt = "bar", Desc = "Hand-rolled. For celebrating big deals." },
            new ItemDef { Id = "tickets", Name = "Concert Tickets", Price = 300, SoldAt = "hall", Desc = "Two seats for the Grand Hall's next show." },
            new ItemDef { Id = "watch", Name = "Luxury Watch", Price = 2400, SoldAt = "tower", Desc = "Swiss, heavy, and quietly obnoxious." },
        };

        public static ItemDef Get(string id)
        {
            foreach (var i in All) if (i.Id == id) return i;
            return null;
        }
    }

    public sealed class LocationDef
    {
        public string Id, Name, Desc;
        public int MapX, MapY;            // pin position on the city map
        public int OpenHour, CloseHour;   // CloseHour may exceed 24 for after-midnight
        public bool Always;
        public string Unlock;             // flag required to appear (null = always)
        public uint Color;

        public bool IsOpen(long time)
        {
            if (Always) return true;
            int h = Cal.Hour(time);
            if (CloseHour > 24) return h >= OpenHour || h < CloseHour - 24;
            return h >= OpenHour && h < CloseHour;
        }

        public string Hours => Always ? "Always open" : Cal.HourStr(OpenHour) + " - " + Cal.HourStr(CloseHour % 24);
    }

    public static class Locations
    {
        public static readonly List<LocationDef> All = new List<LocationDef>
        {
            new LocationDef { Id = "home", Name = "Home", Desc = "Your apartment and your computer: trading, news, chat and more.", MapX = 92, MapY = 186, Always = true, Color = Pal.Orange },
            new LocationDef { Id = "cafe", Name = "The Daily Grind", Desc = "Coffee shop where traders swap gossip before the bell.", MapX = 168, MapY = 128, OpenHour = 6, CloseHour = 22, Color = Pal.Brown },
            new LocationDef { Id = "exchange", Name = "Stock Exchange", Desc = "The Financial District. Brokers, analysts and the IPO desk.", MapX = 290, MapY = 92, OpenHour = 7, CloseHour = 19, Color = Pal.Gold },
            new LocationDef { Id = "tower", Name = "Corporate Tower", Desc = "Headquarters of several listed companies. CEOs meet shareholders here.", MapX = 372, MapY = 70, OpenHour = 8, CloseHour = 19, Color = Pal.Blue },
            new LocationDef { Id = "bar", Name = "The Bull & Bear", Desc = "After-hours bar. Loose lips, strong drinks.", MapX = 236, MapY = 190, OpenHour = 16, CloseHour = 26, Color = Pal.Red },
            new LocationDef { Id = "park", Name = "Riverside Park", Desc = "Joggers, dog walkers and the occasional billionaire on a bench.", MapX = 120, MapY = 72, OpenHour = 6, CloseHour = 21, Color = Pal.Lime },
            new LocationDef { Id = "bank", Name = "Harbor Bank", Desc = "Loans and business registration.", MapX = 330, MapY = 160, OpenHour = 9, CloseHour = 17, Color = Pal.Cyan },
            new LocationDef { Id = "hall", Name = "Grand Hall", Desc = "Galas, mixers and concerts.", MapX = 420, MapY = 190, OpenHour = 10, CloseHour = 23, Color = Pal.Pink },
            new LocationDef { Id = "office", Name = "Your Office", Desc = "Headquarters of your company.", MapX = 196, MapY = 54, Always = true, Unlock = "office_rented", Color = Pal.Salmon },
        };

        public static LocationDef Get(string id)
        {
            foreach (var l in All) if (l.Id == id) return l;
            return null;
        }

        /// <summary>Travel time in minutes between two locations, based on map distance.</summary>
        public static int TravelMinutes(string from, string to)
        {
            var a = Get(from); var b = Get(to);
            if (a == null || b == null || a == b) return 0;
            double d = Math.Sqrt((a.MapX - b.MapX) * (a.MapX - b.MapX) + (a.MapY - b.MapY) * (a.MapY - b.MapY));
            int m = 15 + (int)(d / 10);
            return (m + 4) / 5 * 5;
        }
    }
}
