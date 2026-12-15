using System.Collections.Generic;

namespace TickerTown
{
    public sealed class CompanyDef
    {
        public string Ticker, Name, Ceo, CeoChar, Blurb;
        public Sector Sector;
        public Board Board;
        public long Shares;
        public double Price, Beta, Vol, Growth, FairVol, Div, JumpRate;
        public bool Profitable = true;
        public int EarningsDay;
        public string[] Products = new string[0];
    }

    /// <summary>The 16 listed companies of Ticker Town.</summary>
    public static class Companies
    {
        public static readonly List<CompanyDef> All = new List<CompanyDef>
        {
            // ---------------- MAIN BOARD ----------------
            new CompanyDef { Ticker = "NMBS", Products = new[] { "cloud storage", "data centers" }, Name = "Nimbus Systems", Sector = Sector.Tech, Board = Board.Main,
                Shares = 5_000_000, Price = 48.20, Beta = 1.3, Vol = 0.28, Growth = 0.14, FairVol = 0.14, Div = 0, JumpRate = 2, EarningsDay = 18,
                Ceo = "Vera Lin", CeoChar = "vera", Blurb = "Cloud servers and data storage for half the businesses in town. Fast-growing, priced for perfection." },
            new CompanyDef { Ticker = "OKFD", Products = new[] { "hot sauces", "ready meals" }, Name = "Okafor Foods", Sector = Sector.Food, Board = Board.Main,
                Shares = 2_900_000, Price = 31.40, Beta = 0.6, Vol = 0.18, Growth = 0.05, FairVol = 0.08, Div = 0.032, JumpRate = 1, EarningsDay = 12,
                Ceo = "Gus Okafor", CeoChar = "gus", Blurb = "Family-run maker of sauces, breads and the famous Okafor jollof kits. Steady dividends since 1974." },
            new CompanyDef { Ticker = "PTLX", Products = new[] { "heating oil", "gasoline" }, Name = "Petrolux Energy", Sector = Sector.Energy, Board = Board.Main,
                Shares = 3_000_000, Price = 62.10, Beta = 0.9, Vol = 0.26, Growth = 0.04, FairVol = 0.16, Div = 0.041, JumpRate = 2, EarningsDay = 25,
                Ceo = "Rex Halvorsen", CeoChar = "rex", Blurb = "Fuel depots, a refinery and a lot of political friends. Pays a fat dividend. Rumours follow it everywhere." },
            new CompanyDef { Ticker = "HRBR", Products = new[] { "mortgages", "business loans" }, Name = "Harbor Bank", Sector = Sector.Finance, Board = Board.Main,
                Shares = 5_000_000, Price = 36.75, Beta = 1.1, Vol = 0.20, Growth = 0.06, FairVol = 0.09, Div = 0.035, JumpRate = 1, EarningsDay = 10,
                Ceo = "Edwin Marsh", CeoChar = "edwin", Blurb = "The town's oldest bank. Mortgages, business loans and a lobby with a very large clock." },
            new CompanyDef { Ticker = "MMRT", Products = new[] { "groceries", "discount goods" }, Name = "Metro Mart", Sector = Sector.Retail, Board = Board.Main,
                Shares = 5_000_000, Price = 28.30, Beta = 0.8, Vol = 0.22, Growth = 0.05, FairVol = 0.10, Div = 0.022, JumpRate = 1.5, EarningsDay = 20,
                Ceo = "Dana Whitfield", Blurb = "Supermarkets on every other corner. Thin margins, huge volume." },
            new CompanyDef { Ticker = "ATLS", Products = new[] { "freight shipping", "rail cargo" }, Name = "Atlas Freight", Sector = Sector.Transport, Board = Board.Main,
                Shares = 4_000_000, Price = 19.10, Beta = 1.2, Vol = 0.27, Growth = 0.06, FairVol = 0.13, Div = 0.015, JumpRate = 1.5, EarningsDay = 23,
                Ceo = "Omar Brandt", Blurb = "Trucks, trains and one very old cargo ship. A bellwether for the whole economy." },
            new CompanyDef { Ticker = "BRWV", Products = new[] { "TV advertising", "local news" }, Name = "Brightwave Media", Sector = Sector.Media, Board = Board.Main,
                Shares = 4_000_000, Price = 15.20, Beta = 1.1, Vol = 0.30, Growth = 0.03, FairVol = 0.15, Div = 0.01, JumpRate = 2, EarningsDay = 15,
                Ceo = "Lorraine Pike", Blurb = "Local TV, radio and the Ticker Town Ledger newspaper. Ad revenue has been sliding." },
            new CompanyDef { Ticker = "SMPH", Products = new[] { "allergy medicine", "generic drugs" }, Name = "Summit Pharma", Sector = Sector.Biotech, Board = Board.Main,
                Shares = 3_000_000, Price = 71.50, Beta = 0.7, Vol = 0.24, Growth = 0.07, FairVol = 0.12, Div = 0.018, JumpRate = 1.5, EarningsDay = 27,
                Ceo = "Dr. Felix Amari", Blurb = "Established drug maker with a deep catalogue of generics and allergy meds." },

            // ---------------- VENTURE BOARD ----------------
            new CompanyDef { Ticker = "HLXG", Products = new[] { "gene therapy" }, Name = "HelixGen", Sector = Sector.Biotech, Board = Board.Venture,
                Shares = 2_860_000, Price = 4.20, Beta = 0.8, Vol = 0.70, Growth = 0.10, FairVol = 0.30, Div = 0, JumpRate = 4, EarningsDay = 14, Profitable = false,
                Ceo = "Dr. Helena Ruiz", CeoChar = "helena", Blurb = "Gene-therapy startup. One drug in late trials. If it works, everything changes. If not..." },
            new CompanyDef { Ticker = "PXPG", Products = new[] { "indie games" }, Name = "Pixelpop Studios", Sector = Sector.Media, Board = Board.Venture,
                Shares = 800_000, Price = 2.40, Beta = 1.2, Vol = 0.65, Growth = 0.12, FairVol = 0.28, Div = 0, JumpRate = 4, EarningsDay = 21, Profitable = false,
                Ceo = "Maya Chen", CeoChar = "maya", Blurb = "Indie game studio behind the cult hit 'Moss Knight'. Working on something big. Burning cash." },
            new CompanyDef { Ticker = "VOLT", Products = new[] { "home batteries", "electric cars" }, Name = "Voltcell Batteries", Sector = Sector.Energy, Board = Board.Venture,
                Shares = 2_500_000, Price = 6.10, Beta = 1.4, Vol = 0.60, Growth = 0.15, FairVol = 0.25, Div = 0, JumpRate = 3, EarningsDay = 17, Profitable = false,
                Ceo = "Ingrid Solberg", CeoChar = "ingrid", Blurb = "Solid-state battery maker. Lab results are promising; the factory is not built yet." },
            new CompanyDef { Ticker = "SPRT", Products = new[] { "oat milk", "plant-based snacks" }, Name = "Sprout Organics", Sector = Sector.Food, Board = Board.Venture,
                Shares = 3_000_000, Price = 1.35, Beta = 0.7, Vol = 0.55, Growth = 0.06, FairVol = 0.22, Div = 0, JumpRate = 3, EarningsDay = 11,
                Ceo = "Wren Abernathy", CeoChar = "wren", Blurb = "Organic snacks and oat milk. Popular with students, unpopular with accountants." },
            new CompanyDef { Ticker = "QNTA", Products = new[] { "smart appliances", "AI chips" }, Name = "QuantaChip", Sector = Sector.Tech, Board = Board.Venture,
                Shares = 2_500_000, Price = 8.80, Beta = 1.5, Vol = 0.62, Growth = 0.18, FairVol = 0.26, Div = 0, JumpRate = 3, EarningsDay = 24,
                Ceo = "Raj Patel-Gomez", CeoChar = "raj", Blurb = "Designs tiny chips for smart appliances. Lumpy contracts, big swings." },
            new CompanyDef { Ticker = "GLDE", Products = new[] { "e-scooters" }, Name = "Glide Scooters", Sector = Sector.Transport, Board = Board.Venture,
                Shares = 3_500_000, Price = 0.85, Beta = 1.3, Vol = 0.85, Growth = 0.02, FairVol = 0.35, Div = 0, JumpRate = 5, EarningsDay = 19, Profitable = false,
                Ceo = "Tyler Voss", Blurb = "Rent-by-the-minute electric scooters. Meme-stock favourite. Has never made a profit." },
            new CompanyDef { Ticker = "LUMN", Products = new[] { "walk-in clinics" }, Name = "Lumen Clinics", Sector = Sector.Biotech, Board = Board.Venture,
                Shares = 2_900_000, Price = 3.10, Beta = 0.6, Vol = 0.45, Growth = 0.08, FairVol = 0.18, Div = 0, JumpRate = 2.5, EarningsDay = 26,
                Ceo = "Dr. Amara Okoye", CeoChar = "amara", Blurb = "Chain of walk-in clinics expanding into the suburbs." },
            new CompanyDef { Ticker = "THRD", Products = new[] { "streetwear", "vintage fashion" }, Name = "Thread & Co.", Sector = Sector.Retail, Board = Board.Venture,
                Shares = 1_300_000, Price = 5.40, Beta = 1.0, Vol = 0.50, Growth = 0.07, FairVol = 0.20, Div = 0, JumpRate = 3, EarningsDay = 13,
                Ceo = "Celeste Dubois", CeoChar = "celeste", Blurb = "Trendy clothing boutique chain. Lives and dies by what's in fashion this season." },
        };

        public static CompanyDef Find(string ticker)
        {
            foreach (var d in All) if (d.Ticker == ticker) return d;
            return null;
        }

        public static Stock Create(CompanyDef d)
        {
            return new Stock
            {
                Ticker = d.Ticker, Name = d.Name, Ceo = d.Ceo, CeoChar = d.CeoChar, Blurb = d.Blurb,
                Sector = d.Sector, Board = d.Board, Shares = d.Shares,
                Beta = d.Beta, Vol = d.Vol, Growth = d.Growth, FairVol = d.FairVol, DivYield = d.Div, JumpRate = d.JumpRate,
                Profitable = d.Profitable, EarningsOffset = d.EarningsDay, Products = d.Products,
                Price = d.Price, PrevClose = d.Price, Open = d.Price, High = d.Price, Low = d.Price, Fair = d.Price,
                // ~0.35% (main) / ~1.5% (venture) of shares trade per day
                AvgVolume = d.Shares * (d.Board == Board.Main ? 0.0035 : 0.015),
            };
        }
    }
}
