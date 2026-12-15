using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>A private company that may file for an IPO during play.</summary>
    public sealed class PrivateCompanyDef
    {
        public string Ticker, Name, Ceo, Blurb;
        public Sector Sector;
        public Board Board;
        public long Shares;
        public double Price, Beta = 1.1, Vol = 0.5, Growth = 0.1;
        public bool Profitable = true;
        public string[] Products;
    }

    /// <summary>Text and data that drive the dynamic market events.</summary>
    public static class MarketContent
    {
        /// <summary>Private companies in the IPO pipeline, roughly in the order they go public.</summary>
        public static readonly List<PrivateCompanyDef> IpoPool = new List<PrivateCompanyDef>
        {
            new PrivateCompanyDef { Ticker = "BRPR", Name = "Brightpath Robotics", Sector = Sector.Tech, Board = Board.Venture, Shares = 2_000_000, Price = 9.50, Vol = 0.62, Growth = 0.18, Beta = 1.4, Profitable = false, Ceo = "Hana Okoro", Products = new[] { "warehouse robots", "delivery drones" }, Blurb = "Builds friendly warehouse robots. Growing fast, burning cash." },
            new PrivateCompanyDef { Ticker = "CBAY", Name = "Coral Bay Seafood", Sector = Sector.Food, Board = Board.Venture, Shares = 1_800_000, Price = 6.20, Vol = 0.45, Growth = 0.07, Beta = 0.7, Ceo = "Marco Sandoval", Products = new[] { "sushi kits", "frozen seafood" }, Blurb = "Sustainable seafood and the town's favourite sushi kits." },
            new PrivateCompanyDef { Ticker = "DRFT", Name = "Driftwood Games", Sector = Sector.Media, Board = Board.Venture, Shares = 1_500_000, Price = 7.80, Vol = 0.70, Growth = 0.14, Beta = 1.2, Profitable = false, Ceo = "Ines Larsen", Products = new[] { "mobile games" }, Blurb = "Makes cosy mobile games played by everyone's parents." },
            new PrivateCompanyDef { Ticker = "EMBR", Name = "Ember Solar", Sector = Sector.Energy, Board = Board.Venture, Shares = 2_400_000, Price = 5.40, Vol = 0.60, Growth = 0.16, Beta = 1.3, Profitable = false, Ceo = "Kofi Mensah", Products = new[] { "solar panels", "home batteries" }, Blurb = "Rooftop solar for every street in Ticker Town." },
            new PrivateCompanyDef { Ticker = "KITE", Name = "Kitecloud", Sector = Sector.Tech, Board = Board.Main, Shares = 4_000_000, Price = 26.00, Vol = 0.34, Growth = 0.15, Beta = 1.3, Ceo = "Yuki Tanaka", Products = new[] { "video calls", "cloud storage" }, Blurb = "Video calling and file sharing for small businesses. Profitable and growing." },
            new PrivateCompanyDef { Ticker = "WRHT", Name = "Wildroot Health", Sector = Sector.Biotech, Board = Board.Venture, Shares = 2_200_000, Price = 4.60, Vol = 0.65, Growth = 0.12, Beta = 0.8, Profitable = false, Ceo = "Dr. Ola Abara", Products = new[] { "allergy medicine", "herbal remedies" }, Blurb = "Plant-based allergy treatments in late-stage trials." },
            new PrivateCompanyDef { Ticker = "GRBX", Name = "Gearbox Logistics", Sector = Sector.Transport, Board = Board.Main, Shares = 3_000_000, Price = 22.00, Vol = 0.28, Growth = 0.07, Beta = 1.1, Ceo = "Sven Lund", Products = new[] { "freight shipping", "warehousing" }, Blurb = "Warehouses and delivery vans. Boring, reliable, everywhere." },
            new PrivateCompanyDef { Ticker = "HRTH", Name = "Hearth & Home", Sector = Sector.Retail, Board = Board.Venture, Shares = 1_600_000, Price = 11.50, Vol = 0.48, Growth = 0.08, Beta = 1.0, Ceo = "Pia Byrne", Products = new[] { "home decor", "scented candles" }, Blurb = "Cosy home goods with a cult following." },
            new PrivateCompanyDef { Ticker = "QUIL", Name = "Quill Payments", Sector = Sector.Finance, Board = Board.Venture, Shares = 2_000_000, Price = 12.40, Vol = 0.55, Growth = 0.20, Beta = 1.3, Profitable = false, Ceo = "Ravi Shah", Products = new[] { "mobile payments" }, Blurb = "Tap-to-pay for every market stall in town." },
            new PrivateCompanyDef { Ticker = "LARK", Name = "Larkspur Pharma", Sector = Sector.Biotech, Board = Board.Venture, Shares = 2_000_000, Price = 8.40, Vol = 0.58, Growth = 0.10, Beta = 0.8, Ceo = "Dr. Felix Haddad", Products = new[] { "flu vaccines" }, Blurb = "Seasonal vaccines. Busy every winter." },
            new PrivateCompanyDef { Ticker = "MPLW", Name = "Maplewood Media", Sector = Sector.Media, Board = Board.Venture, Shares = 1_800_000, Price = 5.10, Vol = 0.55, Growth = 0.09, Beta = 1.1, Ceo = "Celia Fox", Products = new[] { "podcasts", "streaming" }, Blurb = "Owns the podcasts you listen to on the bus." },
            new PrivateCompanyDef { Ticker = "ORCH", Name = "Orchard Fresh", Sector = Sector.Food, Board = Board.Main, Shares = 3_000_000, Price = 18.00, Vol = 0.24, Growth = 0.06, Beta = 0.6, Ceo = "Tomas Reyes", Products = new[] { "fresh juice", "frozen fruit" }, Blurb = "Juice and frozen fruit from the valley orchards." },
            new PrivateCompanyDef { Ticker = "NOVR", Name = "Nova Rail", Sector = Sector.Transport, Board = Board.Venture, Shares = 2_200_000, Price = 7.20, Vol = 0.50, Growth = 0.11, Beta = 1.2, Profitable = false, Ceo = "Leo Petrov", Products = new[] { "high-speed rail" }, Blurb = "Wants to build a 20-minute train to the coast." },
            new PrivateCompanyDef { Ticker = "IRLF", Name = "Ironleaf Capital", Sector = Sector.Finance, Board = Board.Main, Shares = 2_500_000, Price = 30.00, Vol = 0.26, Growth = 0.07, Beta = 1.1, Ceo = "Dana Novak", Products = new[] { "wealth management" }, Blurb = "Manages money for Ticker Town's quietly rich." },
            new PrivateCompanyDef { Ticker = "RVBD", Name = "Riverbend Apparel", Sector = Sector.Retail, Board = Board.Venture, Shares = 1_400_000, Price = 9.90, Vol = 0.52, Growth = 0.10, Beta = 1.0, Ceo = "Zara Haddad", Products = new[] { "sneakers", "vintage fashion" }, Blurb = "Limited-edition sneakers that sell out in minutes." },
            new PrivateCompanyDef { Ticker = "SOLS", Name = "Solstice Energy", Sector = Sector.Energy, Board = Board.Main, Shares = 3_500_000, Price = 34.00, Vol = 0.30, Growth = 0.09, Beta = 0.9, Ceo = "Ingrid Moreno", Products = new[] { "wind farms", "electricity" }, Blurb = "Wind farms on the hills north of town." },
        };

        // Procedural names once the pool runs dry (sandbox years).
        public static readonly string[] NamePrefix = { "Silver", "Granite", "Lumen", "Pioneer", "Crescent", "Vector", "Echo", "Cedar", "Beacon", "Willow", "Copperline", "Northstar", "Bluebell", "Saltwater" };
        public static readonly Dictionary<Sector, string[]> NameSuffix = new Dictionary<Sector, string[]>
        {
            { Sector.Tech, new[] { "Labs", "Systems", "Software" } },
            { Sector.Biotech, new[] { "Bio", "Therapeutics", "Health" } },
            { Sector.Energy, new[] { "Power", "Energy", "Renewables" } },
            { Sector.Food, new[] { "Foods", "Bakery", "Farms" } },
            { Sector.Retail, new[] { "Goods", "Outfitters", "Market" } },
            { Sector.Media, new[] { "Media", "Studios", "Pictures" } },
            { Sector.Finance, new[] { "Capital", "Finance", "Pay" } },
            { Sector.Transport, new[] { "Logistics", "Motors", "Air" } },
        };
        public static readonly Dictionary<Sector, string[]> SectorProducts = new Dictionary<Sector, string[]>
        {
            { Sector.Tech, new[] { "smart glasses", "cybersecurity", "chatbots" } },
            { Sector.Biotech, new[] { "sleep aids", "diagnostic tests", "pain relief" } },
            { Sector.Energy, new[] { "hydrogen fuel", "geothermal heat", "EV chargers" } },
            { Sector.Food, new[] { "energy drinks", "artisan bread", "pet food" } },
            { Sector.Retail, new[] { "outdoor gear", "toys", "cosmetics" } },
            { Sector.Media, new[] { "comics", "music streaming", "esports" } },
            { Sector.Finance, new[] { "insurance", "crypto wallets", "student loans" } },
            { Sector.Transport, new[] { "air taxis", "ferries", "car sharing" } },
        };

        public static readonly Dictionary<Sector, string[]> Controversies = new Dictionary<Sector, string[]>
        {
            { Sector.Tech, new[] { "a customer data leak", "misleading AI claims", "secretly recording users" } },
            { Sector.Biotech, new[] { "doctored trial data", "price gouging on medicine", "unsafe lab practices" } },
            { Sector.Energy, new[] { "a toxic spill at the river", "hidden pollution reports", "pipeline safety failures" } },
            { Sector.Food, new[] { "a contamination scare", "misleading health labels", "dirty factory conditions" } },
            { Sector.Retail, new[] { "sweatshop suppliers", "price gouging", "a dangerous product recall" } },
            { Sector.Media, new[] { "a fake-news scandal", "toxic workplace claims", "plagiarism accusations" } },
            { Sector.Finance, new[] { "mis-sold loans", "money laundering allegations", "hidden customer fees" } },
            { Sector.Transport, new[] { "skipped safety checks", "a runaway delivery truck", "unpaid driver wages" } },
        };

        public static readonly string[] DemandUp =
        {
            "Demand for {p} surges, driving up profits at {N}",
            "{P} craze sends orders soaring at {N}",
            "Shortage of {p} lets {N} raise prices",
            "Everyone wants {p}: {N} can't keep up with orders",
        };

        public static readonly string[] DemandDown =
        {
            "Demand for {p} slumps; {N} warns of weaker sales",
            "Glut of {p} squeezes margins at {N}",
            "Shoppers turn away from {p}, hurting {N}",
        };

        public static readonly string[] PartnershipKinds = { "distribution", "technology", "supply", "marketing", "research" };

        public static readonly string[] CeoNames = { "Alma Reyes", "Jonah Pike", "Sasha Ivanova", "Grant Hollis", "Priti Desai", "Owen Mercer", "Lucia Ferreira", "Henrik Dahl", "Nadia Bello", "Felix Morrow" };

        public static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
