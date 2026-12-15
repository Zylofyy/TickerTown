using System;
using System.Linq;

namespace TickerTown.Headless
{
    /// <summary>End-to-end test that drives the real UI by tapping recorded widgets.</summary>
    public static class UiFlow
    {
        static Game g;
        static int step;

        static void Frames(int n) { for (int i = 0; i < n; i++) { g.Input.Feed(false, -1, -1, false, false, 1 / 60f); g.Frame(1 / 60f); } }

        static void Click(string label, bool prefix = false)
        {
            var hits = g.Ui.Recorded.Where(kv => prefix ? kv.Key.StartsWith(label) : kv.Key == label).ToList();
            if (hits.Count == 0)
                throw new Exception($"step {step}: no widget '{label}'. Visible: " + string.Join(" | ", g.Ui.Recorded.Select(k => k.Key).Distinct()));
            var r = hits[hits.Count - 1].Value;
            Screens.Tap(g, r.CenterX, r.CenterY);
            step++;
        }

        /// <summary>Opens the phone (if needed) and jumps to an app, like tapping a notification.</summary>
        static void PhoneOpen(string app, string arg)
        {
            if (!(g.Top is PhoneScene)) Click("hud:phone");
            Check(g.Top is PhoneScene, "phone open");
            ((PhoneScene)g.Top).Open(app, arg);
            Frames(2);
        }

        /// <summary>Clears any story scenes that popped up after skipping time.</summary>
        static void Settle()
        {
            for (int i = 0; i < 400; i++)
            {
                Frames(1);
                if (g.Top is DialogueScene) DriveDialogue();
                else if (Has("card:continue")) Click("card:continue");
                else if (g.Top is PopupScene && Has("OK")) Click("OK");
                else if (i > 5) break;
            }
        }

        static bool Has(string label, bool prefix = false) => g.Ui.Recorded.Any(kv => prefix ? kv.Key.StartsWith(label) : kv.Key == label);

        static void Check(bool cond, string what) { if (!cond) throw new Exception($"step {step}: expected {what} (top scene: {g.Top?.GetType().Name})"); }

        static void DriveDialogue(int max = 200)
        {
            for (int i = 0; i < max && g.Top is DialogueScene; i++)
            {
                Frames(1);
                if (Has("dialogue:next")) { Click("dialogue:next"); continue; }
                // choices are plain buttons on top of the dialogue: pick the first one
                var choice = g.Ui.Recorded.LastOrDefault(kv => !kv.Key.StartsWith("hud:"));
                if (choice.Key != null) { Screens.Tap(g, choice.Value.CenterX, choice.Value.CenterY); step++; }
            }
            Frames(2);
        }

        public static bool Run()
        {
            var p = new MemPlatform();
            g = new Game(p);
            g.Ui.Record = true;
            try
            {
                Frames(2);
                Click("New Game");
                Click("Slot 1", true);
                Check(g.Top is TextEntryScene, "name entry");
                g.Input.Text = "Sam"; Frames(1);
                Click("Done");
                Frames(40);
                Check(g.World != null && g.World.PlayerName == "Sam", "world created with typed name");
                DriveDialogue();
                Check(g.World.HasFlag("prologue_done"), "prologue completed");
                Check(g.Top is HomeScene, "home after prologue");

                Click("desk");
                Check(g.Top is BrowserScene, "home computer browser");
                Click("place");
                Check(g.World.Orders.Count == 1, "an order queued while the market is closed");
                // every site opens from its tab
                foreach (var site in BrowserScene.Sites) { Click("site:" + site); Check(((BrowserScene)g.Top).Current.Id == site, "site " + site); }
                Click("site:trade");
                Click("logoff");
                Check(g.Top is HomeScene, "back home");
                g.World.AdvanceTo((long)g.World.Day * Cal.DayMin + 9 * 60 + 35);
                Check(g.World.Positions.Count == 1, "queued order filled at the open");

                Click("Map");
                Check(g.Top is MapScene, "map");
                Click("pin:exchange");
                Click("Go", true);
                Frames(120);
                Check(g.World.Location == "exchange" && g.Top is LocationScene, "arrived at the exchange");
                Frames(2);
                Click("person:theo");
                Check(g.Top is CharacterMenuScene, "character menu");
                Click("Introduce yourself");
                DriveDialogue();
                Check(g.World.Met("theo") && g.World.Rig >= 1, "met Theo and got the monitor");

                // ---------------- phone: chat with Theo, trade on the go ----------------
                var w0 = g.World;
                Click("hud:phone");
                Check(g.Top is PhoneScene, "phone");
                Click("app:messages");
                int nThreads = g.Ui.Recorded.Count(kv => kv.Key.StartsWith("thread:"));
                for (int i = 0; i < nThreads; i++) { Click("thread:" + i); Click("phone:back"); }
                Check(w0.UnreadMessages() == 0, "messages read");
                // open Theo's thread and send a quick text
                PhoneOpen("messages", "theo");
                int sent = w0.Messages.Count;
                long sentAt = w0.Time;
                Click("text:0");
                Check(w0.Messages.Count == sent + 1 && w0.Messages[w0.Messages.Count - 1].Mine && w0.AwaitingReply("theo"), "text sent from the phone");
                Check(!Has("text:0"), "replies disabled while waiting");
                Click("phone:close");
                Check(g.Top is LocationScene, "phone closed");
                // wait for Theo to answer (arrives on both devices)
                w0.Advance(40);
                Check(w0.Messages.Any(m => m.From == "theo" && !m.Mine && !m.Read && m.Time > sentAt), "Theo replied");
                // trade from the phone while out
                if (!w0.MarketOpenNow()) { w0.AdvanceTo((long)Cal.NextTradingDay(w0.Day) * Cal.DayMin + 10 * 60); Settle(); }
                Check(w0.Location == "exchange" && g.Top is LocationScene, "still at the exchange");
                double batBefore = w0.Battery;
                long q0 = w0.Qty("NMBS");
                PhoneOpen("trade", "NMBS");
                Click("open:Buy");
                Click("place");
                Check(w0.Qty("NMBS") > q0, "bought NMBS from the phone");
                Check(w0.Battery <= batBefore - 1 + 0.01, "phone order used battery");
                Click("phone:close");
                // drain the battery: the phone dies and refuses orders, then a power bank revives it
                w0.Battery = 0.5;
                w0.Advance(30);
                Check(w0.PhoneDead, "phone died away from a charger");
                Check(w0.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 1, 0, Device.Phone) != null, "dead phone can't trade");
                w0.PowerBanks = 1;
                Click("hud:phone");
                Click("phone:powerbank");
                Check(!w0.PhoneDead && w0.PowerBanks == 0, "power bank revived the phone");
                Click("phone:close");
                Check(g.Top is LocationScene, "phone closed again");

                Click("Map");
                Click("pin:home");
                Click("Go", true);
                Frames(120);
                Check(g.Top is HomeScene, "home again");
                // messages synced to the computer: Theo's reply is there, unread until opened
                Check(w0.Battery > 0, "charging at home");
                Click("desk");
                Click("site:messages");
                Check(((BrowserScene)g.Top).Current.Badge > 0, "unread badge on the computer");
                ((BrowserScene)g.Top).Open("messages", "theo"); Frames(2);
                Check(!w0.Messages.Any(m => m.From == "theo" && !m.Read), "reply read on the computer");
                Check(Has("text:0") && Has("chat:profile"), "can reply from the computer");
                Click("logoff");
                long before = g.World.Time;
                Click("Sleep");
                Click("Nap 2 hours");
                Frames(40);
                Check(g.World.Time >= before + 120, "nap advanced time");

                Click("hud:menu");
                Click("Save game");
                Check(p.Store.ContainsKey("save0") && p.Store.ContainsKey("meta0"), "save written");
                Click("Save & quit to title");
                Frames(40);
                Check(g.Top is TitleScene && g.World == null, "title screen");
                Click("Continue");
                Frames(40);
                Check(g.World != null && g.World.Met("theo") && g.World.PlayerName == "Sam", "continued saved game");
                // ---------------- company: register at the bank ----------------
                var w = g.World;
                w.Cash = 400000;
                w.SetFlag("company_unlocked");
                w.AdvanceTo((long)Cal.NextTradingDay(w.Day) * Cal.DayMin + 10 * 60);
                Frames(2);
                while (!(g.Top is HomeScene)) { if (g.Top is DialogueScene) DriveDialogue(); else if (Has("card:continue")) Click("card:continue"); else Frames(1); }
                Click("Map"); Click("pin:bank"); Click("Go", true); Frames(120);
                Check(w.Location == "bank", "at the bank");
                Click("Register a company");
                Check(g.Top is FoundCompanyScene, "registration form");
                Click("Next");
                Click("Edit");
                g.Input.Text = "Pixel Labs"; Frames(1);
                Click("Done");
                Click("Next");
                Click("Register company");
                Check(w.Company != null && w.Company.Name == "Pixel Labs", "company registered");
                DriveDialogue();

                // ---------------- hire from the job board ----------------
                Click("Map"); Click("pin:home"); Click("Go", true); Frames(120);
                Click("My company");
                Check(g.Top is BrowserScene && ((BrowserScene)g.Top).Current.Id == "biz", "BizPortal on the computer");
                Click("HIRE");
                int before2 = w.Company.Candidates.Count;
                Click("interview:0");
                Click("offer:0");
                Check(g.Top is OfferScene, "offer screen");
                Click("Make offer");
                Check(w.Company.Candidates.Count == before2 - 1, "candidate answered the offer");
                foreach (var tab in new[] { "TEAM", "PRODUCT", "MONEY", "IPO", "OVERVIEW" }) Click(tab);
                Click("logoff");
                // savings from the bank app
                double cash0 = w.Cash;
                PhoneOpen("bank", "move");
                Click("save:$10.0K");
                Check(Math.Abs(w.Savings - 10000) < 0.01 && Math.Abs(w.Cash - (cash0 - 10000)) < 0.01, "moved $10K to savings");
                Click("phone:close");

                // ---------------- IPO through the desk ----------------
                var c = w.Company;
                c.FoundedDay -= 200; c.LastRevenue = 30000; c.Valuation = 8000000; c.Version = 2; c.AuditDone = true;
                c.Staff.Add(new Employee { Name = "Fin", Role = Role.Finance, Skill = 6, Look = new Look(), Salary = 80000 });
                w.SetFlag("theo_underwriter");
                Click("Map"); Click("pin:exchange"); Click("Go", true); Frames(120);
                Click("IPO desk");
                Check(g.Top is IpoScene, "IPO desk");
                Click("Start the roadshow");
                Click("Price it & ring the bell!");
                Frames(200);
                Click("Celebrate!");
                Check(c.Listed && w.Market.Get(c.Ticker) != null && w.Qty(c.Ticker) > 0, "company listed with founder shares");
                Click("Map"); Click("pin:home"); Click("Go", true); Frames(120);
                Click("desk");
                Click("VENTURE");
                Click("stock:" + c.Ticker);
                Click("side:Sell");
                Check(g.Top is BrowserScene, "browser after IPO");

                Console.WriteLine($"UI flow passed in {step} taps.");
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("UI flow FAILED: " + e.Message);
                Console.WriteLine(e.StackTrace);
                return false;
            }
        }
    }
}
