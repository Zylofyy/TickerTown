using System;
using System.Collections.Generic;
using System.IO;

namespace TickerTown.Headless
{
    /// <summary>In-memory platform for running the game outside Unity.</summary>
    public sealed class MemPlatform : IPlatform
    {
        public readonly Dictionary<string, string> Store = new Dictionary<string, string>();
        public readonly List<Sfx> Played = new List<Sfx>();
        public string Load(string key) => Store.TryGetValue(key, out var v) ? v : null;
        public void Save(string key, string data) => Store[key] = data;
        public void Delete(string key) => Store.Remove(key);
        public void PlaySfx(Sfx s) => Played.Add(s);
        public void SetMusic(bool on) { }
        public void NextTrack() { }
        public string NowPlaying => null;
        public void Quit() { }

        /// <summary>Art assets straight from the project's Resources folder (found by walking up from the binary).</summary>
        public static string ArtDir;
        public byte[] LoadAsset(string name)
        {
            if (ArtDir == null)
            {
                var d = new DirectoryInfo(AppContext.BaseDirectory);
                while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets/TickerTown/Resources/TTArt"))) d = d.Parent;
                ArtDir = d == null ? "" : Path.Combine(d.FullName, "Assets/TickerTown/Resources/TTArt");
            }
            string p = Path.Combine(ArtDir, name + ".bytes");
            return ArtDir.Length > 0 && File.Exists(p) ? File.ReadAllBytes(p) : null;
        }
    }

    /// <summary>Renders every major screen to PNG for visual review.</summary>
    public static class Screens
    {
        static string dir;
        static int scale = 2;

        static void Frames(Game g, int n = 3)
        {
            for (int i = 0; i < n; i++) { g.Input.Feed(false, -1, -1, false, false, 1 / 60f); g.Frame(1 / 60f); }
        }

        public static void Tap(Game g, int x, int y)
        {
            g.Input.Feed(true, x, y, true, false, 1 / 60f); g.Frame(1 / 60f);
            g.Input.Feed(false, x, y, false, true, 1 / 60f); g.Frame(1 / 60f);
            Frames(g, 2);
        }

        /// <summary>Taps the widget recorded under an id (needs Ui.Record).</summary>
        public static void TapId(Game g, string id, bool prefix = false)
        {
            RectI? hit = null;
            foreach (var kv in g.Ui.Recorded) if (prefix ? kv.Key.StartsWith(id) : kv.Key == id) hit = kv.Value;
            if (hit == null) throw new Exception("screens: no widget '" + id + "' on " + g.Top?.GetType().Name);
            Tap(g, hit.Value.CenterX, hit.Value.CenterY);
        }

        static void Shot(Game g, string name)
        {
            Png.Save(Path.Combine(dir, name + ".png"), g.Fb.Px, g.Fb.W, g.Fb.H, scale);
        }

        static Game NewGame(ulong seed = 42, int hour = 10, int dayOffset = 0)
        {
            var p = new MemPlatform();
            var g = new Game(p);
            g.Ui.Record = true;
            var w = World.NewGame("Alex", seed);
            w.MarkDone("prologue");
            w.SetFlag("prologue_done");
            g.StartWorld(w, 0);
            Frames(g, 30); // let the fade finish
            long target = (long)(Cal.StartDay + dayOffset) * Cal.DayMin + hour * 60;
            if (target > w.Time) w.AdvanceTo(target);
            g.Speed = 0;
            w.PendingCards.Clear(); w.PendingCutscenes.Clear(); w.Toasts.Clear();
            return g;
        }

        static void Clear(Game g)
        {
            while (g.Depth > 0) g.Pop();
        }

        /// <summary>Every pre-rendered room at each time of day, with a crowd, for art review.</summary>
        public static void Stages(string outDir, string only)
        {
            dir = outDir;
            Directory.CreateDirectory(dir);
            var rooms = new List<(string room, string loc, int level)>
            {
                ("home0", "home", 0), ("home1", "home", 1), ("home2", "home", 2), ("cafe", "cafe", 0), ("exchange", "exchange", 0),
                ("tower", "tower", 0), ("bar", "bar", 0), ("park", "park", 0), ("bank", "bank", 0), ("hall", "hall", 0),
                ("office1", "office", 1), ("office2", "office", 2),
            };
            var staff = new Dictionary<string, string> { { "cafe", "luca" }, { "bar", "rosa" }, { "bank", "sam" }, { "hall", "nina" }, { "park", "hugo" }, { "exchange", "theo" } };
            int[] hours = { 23, 7, 12, 19 };
            foreach (var (room, loc, level) in rooms)
            {
                if (only != null && Array.IndexOf(only.Split(','), room) < 0 && Array.IndexOf(only.Split(','), loc) < 0) continue;
                for (int tod = 0; tod < 4; tod++)
                {
                    var g = NewGame(42, hours[tod], 2);
                    var w = g.World;
                    foreach (var c in Characters.All) w.SetMet(c.Id);
                    if (loc == "home") { w.HomeLevel = level; w.Rig = (level + tod) % 4; }
                    if (loc == "office")
                    {
                        w.Company = new PlayerCompany { Name = "Moonshot Labs", OfficeLevel = level };
                        w.SetFlag("office_rented");
                    }
                    var crowd = new List<string>();
                    if (loc != "home")
                    {
                        if (staff.TryGetValue(loc, out var st)) crowd.Add(st);
                        foreach (var id in new[] { "theo", "penny", "vera", "marcus", "jules", "priya", "gus" })
                            if (crowd.Count < (tod == 2 ? 6 : 4) && !crowd.Contains(id)) crowd.Add(id);
                    }
                    LocationScene.PreviewCrowd = crowd;
                    w.Location = loc;
                    Clear(g); g.Push(g.SceneForLocation(loc)); Frames(g, 4);
                    while (g.Depth > 1) g.Pop();
                    w.Toasts.Clear();
                    Frames(g, 40);
                    Shot(g, room + "_" + Stage.Tods[tod]);
                    LocationScene.PreviewCrowd = null;
                }
            }
        }

        /// <summary>Watches the house cat for a while in each home (snapshots every few seconds) and pets her.</summary>
        public static void CatWatch(string outDir)
        {
            dir = outDir;
            Directory.CreateDirectory(dir);
            int[] hours = { 23, 7, 12, 19 };
            for (int level = 0; level < 3; level++)
                foreach (int tod in new[] { 1, 2, 3, 0 })
                {
                    var g = NewGame(42, hours[tod], 3 + level);
                    var w = g.World;
                    w.HomeLevel = level; w.Rig = 2; w.Location = "home";
                    Clear(g); g.Push(new HomeScene()); Frames(g, 2);
                    g.Speed = 0;
                    for (int shot = 0; shot < 6; shot++)
                    {
                        for (int i = 0; i < 20 * 7; i++) { g.Input.Feed(false, -1, -1, false, false, 1 / 20f); g.Frame(1 / 20f); }
                        w.Toasts.Clear();
                        Shot(g, "cat_home" + level + "_" + Stage.Tods[tod] + "_" + shot);
                    }
                    if (level == 0 && tod == 2)
                    {
                        TapId(g, "cat"); Frames(g, 10);
                        Shot(g, "cat_home0_petted");
                    }
                }
        }

        /// <summary>Lineup of every character as a 2.5D figure (both light sides, a size ramp, the frames).</summary>
        public static void FigureSheet(string outPath)
        {
            var all = new List<CharacterDef>(Characters.All);
            int cols = 16, cw = 44, rh = 78;
            int rows = (all.Count + cols - 1) / cols * 2 + 2;
            var fb = new Framebuffer(cols * cw, rows * rh);
            fb.Clear(Pal.Hex(0x8b7d72));
            for (int i = 0; i < all.Count; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    int col = i % cols, row = (i / cols) * 2 + side;
                    var spr = Figures.Get(all[i].Look, 64, side == 1, Figures.Idle);
                    int x = col * cw + (cw - spr.W) / 2, y = row * rh + 4;
                    fb.FillEllipse(col * cw + cw / 2, y + 64, 11, 2, Pal.Hex(0x5d524c));
                    fb.Draw(spr, x, y);
                }
            }
            int baseRow = (all.Count + cols - 1) / cols * 2;
            var look = Characters.Get("theo").Look;
            int xx = 4;
            foreach (int h in new[] { 50, 54, 58, 62, 66, 70, 74 })
            {
                var spr = Figures.Get(look, h, false, Figures.Idle);
                fb.Draw(spr, xx, baseRow * rh + 4 + 74 - h); xx += spr.W + 2;
            }
            for (int f = 0; f < Figures.FrameCount; f++)
            {
                var spr = Figures.Get(Characters.Get("penny").Look, 64, false, f);
                fb.Draw(spr, xx, baseRow * rh + 14); xx += spr.W + 2;
            }
            xx = 4;
            for (int i = 0; i < 14; i++)
            {
                var spr = Figures.Get(Look.Random(new Rng((ulong)(i * 31 + 7))), 64, false, Figures.Idle);
                fb.Draw(spr, xx, (baseRow + 1) * rh + 4); xx += spr.W + 4;
            }
            Png.Save(outPath, fb.Px, fb.W, fb.H, 3);
        }

        /// <summary>Face review sheet: each character's portrait beside their figure's head (lit from either side, and smaller).</summary>
        public static void FaceSheet(string outPath, int from, int count)
        {
            var all = new List<CharacterDef>(Characters.All);
            count = Math.Min(count, all.Count - from);
            int cols = 2, cw = 186, rh = 66;
            var fb = new Framebuffer(cols * cw, (count + cols - 1) / cols * rh);
            fb.Clear(Pal.Hex(0x8b7d72));
            for (int k = 0; k < count; k++)
            {
                var ch = all[from + k];
                int x0 = (k % cols) * cw + 2, y0 = (k / cols) * rh + 2;
                fb.Draw(Portraits.Get(ch.Look), x0, y0 + 10);
                int x = x0 + 44;
                foreach (var (h, right) in new[] { (64, true), (64, false), (54, true) })
                {
                    // the head and shoulders at 2x
                    var spr = Figures.Get(ch.Look, h, right, Figures.Idle);
                    int cropH = (int)(h * 0.42f), cx = spr.W / 2 - 11;
                    for (int yy = 0; yy < cropH; yy++)
                        for (int xx = 0; xx < 22; xx++)
                        {
                            int sx = cx + xx;
                            if (sx < 0 || sx >= spr.W) continue;
                            uint p = spr.Px[yy * spr.W + sx];
                            if ((p >> 24) == 0) continue;
                            for (int d = 0; d < 4; d++) fb.Px[(y0 + 8 + yy * 2 + (d >> 1)) * fb.W + x + xx * 2 + (d & 1)] = p;
                        }
                    x += 46;
                }
                Txt.Draw(fb, ch.Short, x0, y0, Pal.White, Fonts.Small);
            }
            Png.Save(outPath, fb.Px, fb.W, fb.H, 3);
        }

        /// <summary>Every named character's portrait in one grid (neutral expression unless one is given).</summary>
        public static void PortraitSheet(string outPath, Expr e)
        {
            var all = new List<CharacterDef>(Characters.All);
            int cols = 8, cw = 44, rh = 50;
            var fb = new Framebuffer(cols * cw, (all.Count + cols - 1) / cols * rh);
            fb.Clear(Pal.Hex(0x8b7d72));
            for (int k = 0; k < all.Count; k++)
            {
                int x0 = (k % cols) * cw + 2, y0 = (k / cols) * rh + 1;
                fb.Draw(Portraits.Get(all[k].Look, e), x0, y0 + 8);
                Txt.Draw(fb, all[k].Short, x0, y0, Pal.White, Fonts.Small);
            }
            Png.Save(outPath, fb.Px, fb.W, fb.H, 4);
        }

        /// <summary>Average frame time for each room (rendering only), to keep an eye on phone performance.</summary>
        public static void StageBench()
        {
            foreach (var loc in new[] { "home", "cafe", "exchange", "tower", "bar", "park", "bank", "hall" })
            {
                var g = NewGame(42, 12, 2);
                LocationScene.PreviewCrowd = new List<string> { "theo", "penny", "vera", "marcus", "jules", "priya" };
                g.World.Location = loc;
                Clear(g); g.Push(g.SceneForLocation(loc)); Frames(g, 30);
                while (g.Depth > 1) g.Pop();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Frames(g, 300);
                Console.WriteLine(loc.PadRight(10) + (sw.Elapsed.TotalMilliseconds / 300).ToString("0.00") + " ms/frame");
                LocationScene.PreviewCrowd = null;
            }
        }

        public static void Run(string outDir)
        {
            dir = outDir;
            Directory.CreateDirectory(dir);

            // title
            {
                var g = new Game(new MemPlatform());
                g.Frame(1 / 60f); Frames(g, 5);
                Shot(g, "01_title");
                g.Push(new TextEntryScene("What's your name?", "Alex", 14, n => { }));
                Frames(g, 2);
                Shot(g, "02_name");
            }
            // prologue
            {
                var p = new MemPlatform();
                var g = new Game(p);
                var w = World.NewGame("Alex", 7);
                g.StartWorld(w, 0);
                Frames(g, 40);
                for (int i = 0; i < 2; i++) Tap(g, 240, 150);
                Frames(g, 60);
                Shot(g, "03_prologue");
            }
            // home + the computer at mid-morning, with some trading history
            {
                var g = NewGame(42, 11, 0);
                var w = g.World;
                w.Rig = 1;
                w.PlaceOrder("HLXG", Side.Buy, OrderKind.Market, 1200);
                w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 40);
                w.PlaceOrder("OKFD", Side.Sell, OrderKind.Limit, 10, 35);
                w.Advance(90);
                w.Toasts.Clear();
                Clear(g); g.Push(new HomeScene()); Frames(g, 5);
                Shot(g, "04_home_day");
                g.Push(new BrowserScene("trade")); Frames(g, 20);
                Shot(g, "05_browser_trade");
                TapId(g, "POSITIONS"); Shot(g, "06_browser_positions");
                TapId(g, "NEWS"); Shot(g, "07_browser_stock_news");
                TapId(g, "INFO"); Shot(g, "08_browser_info");
                w.Rig = 3; TapId(g, "TRADE");
                TapId(g, "range:3M");
                TapId(g, "VENTURE");
                Shot(g, "09_browser_venture_candles");
                Clear(g); g.Push(new MapScene()); Frames(g, 3);
                Tap(g, 168, 128 + Hud.Height - 8);
                Shot(g, "10_map_day");
            }
            // locations with characters
            var locShots = new (string loc, int day, int hour)[]
            {
                ("cafe", 0, 8), ("exchange", 1, 11), ("tower", 2, 12), ("bar", 3, 19), ("park", 5, 10), ("bank", 1, 10), ("hall", 25, 19),
            };
            int n = 11;
            foreach (var (loc, day, hour) in locShots)
            {
                var g = NewGame(42, hour, day);
                var w = g.World;
                foreach (var c in Characters.All) if (c.Id != "maya") w.SetMet(c.Id);
                w.Chars["theo"].Rel = 40; w.Chars["penny"].Rel = 20; w.Chars["rosa"].Rel = 65;
                w.Location = loc;
                Clear(g); g.Push(g.SceneForLocation(loc)); Frames(g, 4);
                w.Toasts.Clear();
                if (g.Top is DialogueScene) { g.Pop(); Frames(g, 2); }
                Shot(g, (n++).ToString("00") + "_loc_" + loc);
            }
            // night variations
            {
                var g = NewGame(42, 22, 0);
                Clear(g); g.Push(new HomeScene()); Frames(g, 3); Shot(g, "18_home_night");
                Clear(g); g.Push(new MapScene()); Frames(g, 3); Shot(g, "19_map_night");
                var w = g.World; w.Location = "bar"; w.AdvanceTo(w.Time + 60);
                Clear(g); g.Push(new LocationScene("bar")); Frames(g, 3); Shot(g, "20_bar_night");
            }
            // character menu + dialogue
            {
                var g = NewGame(42, 10, 0);
                var w = g.World;
                w.Location = "exchange";
                Clear(g); g.Push(new LocationScene("exchange")); Frames(g, 3);
                g.Push(new CharacterMenuScene("theo", "exchange")); Frames(g, 3);
                Shot(g, "21_charmenu_stranger");
                g.Pop();
                g.Push(new DialogueScene("theo_meet")); Frames(g, 90);
                Shot(g, "22_dialogue");
                for (int i = 0; i < 2; i++) { Tap(g, 240, 230); Frames(g, 90); }
                Shot(g, "23_dialogue_choices");
                w.SetMet("theo"); w.Chars["theo"].Rel = 30; w.Items["cigar"] = 1; w.SetFlag("first_trade");
                Clear(g); g.Push(new LocationScene("exchange")); Frames(g, 3);
                g.Push(new CharacterMenuScene("theo", "exchange")); Frames(g, 3);
                Shot(g, "24_charmenu_friend");
            }
            // a few months in: dynamic market events, sites and phone apps
            {
                var g = NewGame(42, 10, 70);
                var w = g.World;
                // make sure there's an IPO in the pipeline for the calendar shots
                for (int i = 0; i < 250 && !w.Events.Ipos.Exists(x => x.Status == "filed"); i++) w.AdvanceTo(w.Time + Cal.DayMin);
                w.AdvanceTo((long)Cal.TradingDayOnOrAfter(w.Day) * Cal.DayMin + 11 * 60);
                foreach (var c in new[] { "theo", "penny", "rosa", "jules", "vera", "marcus" }) { w.SetMet(c); w.Chars[c].Rel = 10 + c.Length * 7; }
                w.Rig = 2;
                w.Cash = 60000;
                w.PlaceOrder("NMBS", Side.Buy, OrderKind.Market, 120);
                w.PlaceOrder("GLDE", Side.Buy, OrderKind.Market, 3000);
                var ipo = w.Events.Ipos.Find(x => x.Status == "filed");
                if (ipo != null) w.RequestIpo(ipo.Ticker, 5000, Device.Laptop);
                w.MoveToSavings(8000);
                w.Message("theo", "Walt's kid? Come find me on the Exchange floor, weekdays 9-4.");
                w.SendText("theo", TextKinds.Tip, Device.Laptop);
                w.AdvanceTo(w.Time + 30);
                w.SendText("penny", TextKinds.Chat, Device.Laptop);
                w.Message("penny", "omg did you see GLDE today??? to the MOON");
                w.Toasts.Clear(); w.PendingCards.Clear(); w.PendingCutscenes.Clear();
                w.Location = "home";
                Clear(g); g.Push(new HomeScene()); Frames(g, 2);
                g.Push(new BrowserScene("news")); Frames(g, 20); Shot(g, "45_browser_news");
                TapId(g, "news:0"); Shot(g, "46_browser_article");
                TapId(g, "site:messages"); ((BrowserScene)g.Top).Open("messages", "theo"); Frames(g, 3); Shot(g, "47_browser_chat");
                TapId(g, "site:markets"); Shot(g, "48_browser_markets");
                TapId(g, "IPO CALENDAR"); Shot(g, "49_browser_ipo_calendar");
                TapId(g, "DEALS"); Shot(g, "50_browser_deals");
                TapId(g, "ECONOMY"); Shot(g, "51_browser_economy");
                TapId(g, "site:biz"); Shot(g, "52_browser_biz_none");
                TapId(g, "site:shop"); TapId(g, "TECH"); Shot(g, "53_browser_shop_tech");
                TapId(g, "site:people"); TapId(g, "contact:0"); Shot(g, "54_browser_people");
                TapId(g, "site:planner"); Shot(g, "55_browser_planner");
                TapId(g, "site:trade"); TapId(g, "IPOs"); Shot(g, "56_browser_trade_ipos");

                // the phone, out and about
                w.Location = "cafe";
                w.Battery = 63;
                Clear(g); g.Push(new LocationScene("cafe")); Frames(g, 2);
                w.Toasts.Clear();
                if (g.Top is DialogueScene) { g.Pop(); Frames(g, 2); }
                g.Push(new PhoneScene()); Frames(g, 3); Shot(g, "25_phone_home");
                TapId(g, "app:messages"); Shot(g, "26_phone_chat_list");
                TapId(g, "thread:0"); Shot(g, "27_phone_chat_thread");
                TapId(g, "phone:home"); TapId(g, "app:trade"); Shot(g, "28_phone_trade_list");
                TapId(g, "stock:NMBS"); Shot(g, "29_phone_trade_detail");
                TapId(g, "open:Buy"); Shot(g, "57_phone_ticket");
                TapId(g, "phone:home"); TapId(g, "app:news"); Shot(g, "58_phone_news");
                TapId(g, "phone:home"); TapId(g, "app:bank"); Shot(g, "59_phone_bank");
                TapId(g, "HISTORY"); Shot(g, "60_phone_bank_history");
                TapId(g, "phone:home"); TapId(g, "app:markets"); Shot(g, "61_phone_markets");
                TapId(g, "phone:home"); TapId(g, "app:settings"); Shot(g, "62_phone_settings");
                TapId(g, "phone:home"); TapId(g, "app:planner"); Shot(g, "63_phone_planner");
                TapId(g, "phone:home"); TapId(g, "app:people"); TapId(g, "contact:0"); Shot(g, "64_phone_people");
                w.Battery = 0; w.PowerBanks = 1;
                TapId(g, "phone:home"); Frames(g, 2); Shot(g, "65_phone_dead");
                g.Pop(); Frames(g, 2); Shot(g, "66_cafe_dead_phone_hud");
            }
            // company
            {
                var g = NewGame(42, 10, 100);
                var w = g.World;
                w.Cash = 300000;
                w.SetFlag("company_unlocked");
                w.FoundCompany("Copper Labs", 0, 100000);
                var c = w.Company;
                c.RefreshCandidates(w);
                var d = Characters.Get("priya");
                w.Chars["priya"].Rel = 50; w.SetMet("priya");
                w.RecruitFriend("priya", 115000, 0.01);
                c.Hire(w, c.Candidates[0].E, c.Candidates[0].Ask, 0); c.Candidates.RemoveAt(0);
                c.Candidates[0].Interviewed = true;
                for (int i = 0; i < 12; i++) { w.AdvanceTo(w.Time + Cal.DayMin * 7); if (c.ProductReady) c.Launch(); }
                w.Toasts.Clear(); w.PendingCards.Clear(); w.PendingCutscenes.Clear();
                Clear(g); g.Push(new HomeScene()); Frames(g, 2);
                g.Push(new CompanyScene()); Frames(g, 3); Shot(g, "30_company_overview");
                string[] tabs = { "TEAM", "HIRE", "PRODUCT", "MONEY", "IPO" };
                for (int tab = 0; tab < tabs.Length; tab++) { TapId(g, tabs[tab]); Shot(g, "3" + (tab + 1) + "_company_" + tabs[tab].ToLowerInvariant()); }
                g.Push(new PhoneScene("biz", "team")); Frames(g, 3); Shot(g, "67_phone_biz_team");
                g.Pop();
                g.Push(new FoundCompanyScene()); Frames(g, 2); Shot(g, "36_found_company");
                g.Pop();
                g.Push(new OfferScene(c.Candidates[0])); Frames(g, 2); Shot(g, "37_offer");
                g.Pop();
                c.AuditDone = true; w.SetFlag("theo_underwriter");
                w.Location = "exchange";
                w.AdvanceTo((long)Cal.NextTradingDay(w.Day) * Cal.DayMin + 11 * 60);
                Clear(g); g.Push(new LocationScene("exchange")); Frames(g, 2);
                g.Push(new IpoScene()); Frames(g, 2); Shot(g, "38_ipo_desk");
            }
            // mixer at the Grand Hall
            {
                var g = NewGame(42, 19, 25);
                var w = g.World;
                w.Location = "hall";
                w.MarkDone("mixer");
                Clear(g); g.Push(new LocationScene("hall")); Frames(g, 4);
                Shot(g, "43_hall_mixer");
                g.Push(new DialogueScene("penny_crisis_2")); Frames(g, 200);
                Shot(g, "44_dialogue_choices");
            }
            // quit to title through the pause menu (regression: world cleared mid-fade)
            {
                var g = NewGame(42, 10, 0);
                Clear(g); g.Push(new HomeScene()); g.Push(new MenuScene()); Frames(g, 2);
                g.QuitToTitle(); Frames(g, 40);
                if (!(g.Top is TitleScene) || g.World != null) throw new Exception("quit to title failed");
            }
            // chapter card + report + upgrades
            {
                var g = NewGame(42, 10, 0);
                Clear(g); g.Push(new HomeScene()); g.Push(new ChapterCardScene(2)); Frames(g, 60); Shot(g, "39_chapter_card");
                Clear(g); g.Push(new ReportScene()); Frames(g, 80); Shot(g, "41_report");
                Clear(g); g.Push(new TravelScene("home", "cafe", 30)); Frames(g, 30); Shot(g, "42_travel");
            }
            // morning travel (bright sky), the new cast, and a crowded gala
            {
                var g = NewGame(42, 8, 2);
                var w = g.World;
                Clear(g); g.Push(new TravelScene("home", "park", 25)); Frames(g, 30); Shot(g, "68_travel_morning");
                foreach (var c in Characters.All) w.SetMet(c.Id);
                w.Chars["kenji"].Rel = 40; w.Chars["dot"].Rel = 20; w.Chars["luca"].Rel = 70;
                w.Location = "park";
                Clear(g); g.Push(new LocationScene("park")); Frames(g, 4); w.Toasts.Clear();
                if (g.Top is DialogueScene) { g.Pop(); Frames(g, 2); }
                Shot(g, "69_park_morning_cast");
                w.Location = "exchange";
                Clear(g); g.Push(new LocationScene("exchange")); Frames(g, 3);
                g.Push(new CharacterMenuScene("kenji", "exchange")); Frames(g, 3); Shot(g, "70_charmenu_kenji");
                g.Pop(); g.Push(new DialogueScene("kenji_s1")); Frames(g, 120); Shot(g, "71_dialogue_kenji");
                Clear(g); g.Push(new MapScene()); Frames(g, 3); Shot(g, "72_map_cast");
                w.AdvanceTo(Story.T(12, 20, 19));
                w.Location = "hall"; w.MarkDone("gala"); w.PendingCards.Clear(); w.PendingCutscenes.Clear(); w.Toasts.Clear();
                Clear(g); g.Push(new LocationScene("hall")); Frames(g, 4); w.Toasts.Clear();
                if (g.Top is DialogueScene) { g.Pop(); Frames(g, 2); }
                Shot(g, "73_gala_page1");
                TapId(g, "people:more"); Shot(g, "74_gala_page2");
                Clear(g); g.Push(new HomeScene()); w.Location = "home"; w.Battery = 80; g.Push(new PhoneScene("people")); Frames(g, 3); Shot(g, "75_phone_people_cast");
            }
            // personal loans: the desk at the bank, signing, then managing it on the phone
            {
                var g = NewGame(42, 11, 1);
                var w = g.World;
                w.SetMet("sam"); w.Chars["sam"].Rel = 40;
                w.Location = "bank";
                Clear(g); g.Push(new LocationScene("bank")); Frames(g, 4);
                while (g.Depth > 1) g.Pop();
                TapId(g, "Personal loan"); Shot(g, "76_bank_personal_loan");
                TapId(g, "loan:q50%"); TapId(g, "loan:term24"); Shot(g, "77_bank_personal_loan_terms");
                TapId(g, "loan:sign"); Shot(g, "78_bank_personal_loan_signed");
                w.AdvanceTo(Story.T(3, 2, 10)); w.Toasts.Clear();
                Frames(g, 3); Shot(g, "79_bank_personal_loan_manage");
                Clear(g); g.Push(new HomeScene()); w.Location = "home"; w.Battery = 80; g.Push(new PhoneScene("bank")); Frames(g, 3);
                TapId(g, "LOANS"); Shot(g, "80_phone_bank_loans");
            }
            Console.WriteLine("Screens written to " + dir);
        }
    }
}
