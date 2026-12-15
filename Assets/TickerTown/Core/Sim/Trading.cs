using System;
using System.Collections.Generic;

namespace TickerTown
{
    public enum Side { Buy, Sell, Short, Cover }
    public enum OrderKind { Market, Limit, Stop }

    public sealed class Order
    {
        public int Id;
        public string Ticker;
        public Side Side;
        public OrderKind Kind;
        public long Qty;
        public double Trigger; // limit or stop price
        public long Placed;

        public bool IsBuy => Side == Side.Buy || Side == Side.Cover;

        public string Describe()
        {
            string k = Kind == OrderKind.Market ? "MKT" : Kind == OrderKind.Limit ? "LMT " + Fmt.PriceBare(Trigger) : "STP " + Fmt.PriceBare(Trigger);
            return Side.ToString().ToUpperInvariant() + " " + Fmt.Int(Qty) + " " + Ticker + " " + k;
        }

        public JNode ToJson() => JNode.NewObj().Set("id", Id).Set("t", Ticker).Set("s", (int)Side).Set("k", (int)Kind)
            .Set("q", Qty).Set("tr", Trigger).Set("pl", Placed);

        public static Order FromJson(JNode o) => new Order
        {
            Id = o["id"].I(), Ticker = o["t"].S(), Side = (Side)o["s"].I(), Kind = (OrderKind)o["k"].I(),
            Qty = o["q"].L(), Trigger = o["tr"].D(), Placed = o["pl"].L()
        };
    }

    public sealed class Position
    {
        public string Ticker;
        public long Qty;        // negative = short
        public double AvgCost;  // average entry price
        public long Locked;     // founder shares under lock-up (cannot be sold yet)

        public JNode ToJson() => JNode.NewObj().Set("t", Ticker).Set("q", Qty).Set("c", AvgCost).Set("lk", Locked);
        public static Position FromJson(JNode o) => new Position { Ticker = o["t"].S(), Qty = o["q"].L(), AvgCost = o["c"].D(), Locked = o["lk"].L() };
    }

    public sealed class TradeRecord
    {
        public long Time;
        public string Ticker;
        public Side Side;
        public long Qty;
        public double Price;
        public double Pnl; // realized P/L for closing trades

        public JNode ToJson() => JNode.NewObj().Set("tm", Time).Set("t", Ticker).Set("s", (int)Side).Set("q", Qty).Set("p", Price).Set("pl", Pnl);
        public static TradeRecord FromJson(JNode o) => new TradeRecord
        {
            Time = o["tm"].L(), Ticker = o["t"].S(), Side = (Side)o["s"].I(), Qty = o["q"].L(), Price = o["p"].D(), Pnl = o["pl"].D()
        };
    }

    public sealed class NewsItem
    {
        public long Time;
        public string Text;
        public string Ticker; // optional
        public int Tone;      // -1, 0, +1
        public bool Major;
        public string Category = NewsCat.Company;
        public string Body;   // optional article text
        public string Ticker2; // second company involved (deals, partnerships)

        public JNode ToJson() => JNode.NewObj().Set("tm", Time).Set("x", Text).Set("t", Ticker).Set("tn", Tone).Set("mj", Major)
            .Set("cat", Category).Set("body", Body).Set("t2", Ticker2);
        public static NewsItem FromJson(JNode o) => new NewsItem
        {
            Time = o["tm"].L(), Text = o["x"].S(""), Ticker = o["t"].S(), Tone = o["tn"].I(), Major = o["mj"].B(),
            Category = o["cat"].S(NewsCat.Company), Body = o["body"].S(), Ticker2 = o["t2"].S()
        };
    }

    public static class NewsCat
    {
        public const string Company = "company", Market = "market", Ipo = "ipo", Deal = "deal", Macro = "macro", Scandal = "scandal", Story = "story";
    }

    public sealed class PhoneMessage
    {
        public long Time;
        public string From;   // conversation partner: character id, or "bank" / "broker"
        public string Text;
        public bool Read;
        public bool Mine;     // sent by the player

        public JNode ToJson() => JNode.NewObj().Set("tm", Time).Set("f", From).Set("x", Text).Set("r", Read).Set("me", Mine);
        public static PhoneMessage FromJson(JNode o) => new PhoneMessage { Time = o["tm"].L(), From = o["f"].S(""), Text = o["x"].S(""), Read = o["r"].B(), Mine = o["me"].B() };
    }

    /// <summary>Headline templates for random market news.</summary>
    public static class Headlines
    {
        public static readonly string[] Good =
        {
            "{N} lands a major new contract",
            "Analysts upgrade {T} to Buy",
            "{N} beats the street with record orders",
            "{C} buys more {T} shares on the open market",
            "{N} unveils a crowd-pleasing new product",
            "Rumour: bigger rival eyeing {N}",
            "{N} wins regulatory approval for expansion",
            "{N} raises full-year guidance",
            "Ledger profile: \"{N} is just getting started\"",
        };

        public static readonly string[] Bad =
        {
            "{N} loses a key customer",
            "Analysts downgrade {T} to Sell",
            "{N} recalls a product line",
            "{C} sells a chunk of {T} stock",
            "{N} hit with a lawsuit",
            "Regulators open probe into {N}",
            "{N} warns of supply-chain delays",
            "Top executive quits {N} suddenly",
            "{N} misses an important deadline",
        };

        public static readonly Dictionary<Sector, string[]> SectorGood = new Dictionary<Sector, string[]>
        {
            { Sector.Tech, new[] { "Tech spending booms across town", "Chip shortage eases; tech names rally" } },
            { Sector.Biotech, new[] { "Health agency speeds up drug approvals", "Biotech funding hits record" } },
            { Sector.Energy, new[] { "Fuel prices jump on supply worries", "Energy demand surges in cold snap" } },
            { Sector.Food, new[] { "Grocery spending holds up well", "Bumper harvest cuts ingredient costs" } },
            { Sector.Retail, new[] { "Shoppers out in force this weekend", "Consumer confidence climbs" } },
            { Sector.Media, new[] { "Ad market rebounds strongly", "Streaming subscriptions surge" } },
            { Sector.Finance, new[] { "Loan demand picks up; banks rally", "Interest margins widen for lenders" } },
            { Sector.Transport, new[] { "Shipping volumes hit a 2-year high", "Freight rates climb" } },
        };

        public static readonly Dictionary<Sector, string[]> SectorBad = new Dictionary<Sector, string[]>
        {
            { Sector.Tech, new[] { "Tech valuations questioned by top fund", "Big clients slash IT budgets" } },
            { Sector.Biotech, new[] { "Drug pricing crackdown announced", "Trial failures rattle biotech" } },
            { Sector.Energy, new[] { "Fuel prices slide on oversupply", "Mild weather hits energy demand" } },
            { Sector.Food, new[] { "Ingredient costs spike", "Shoppers trade down to store brands" } },
            { Sector.Retail, new[] { "Retail footfall slumps", "Shoppers tighten belts" } },
            { Sector.Media, new[] { "Advertisers pull back spending", "Streaming price war heats up" } },
            { Sector.Finance, new[] { "Bad loans tick up at lenders", "Rate fears weigh on banks" } },
            { Sector.Transport, new[] { "Freight volumes slump", "Fuel costs squeeze haulers" } },
        };

        public static string Fill(string tmpl, Stock s)
        {
            return tmpl.Replace("{N}", s.Name).Replace("{T}", s.Ticker).Replace("{C}", s.Ceo ?? "CEO");
        }

        public static string RegimeHeadline(int regime)
        {
            switch (regime)
            {
                case Regime.Bull: return "Bulls in charge: markets surge on strong economy";
                case Regime.Steady: return "Markets settle into a calm, steady rhythm";
                case Regime.Choppy: return "Volatility returns: traders brace for wild swings";
                case Regime.Bear: return "Bear market fears grip Ticker Town";
                default: return "PANIC: markets in freefall!";
            }
        }
    }
}
