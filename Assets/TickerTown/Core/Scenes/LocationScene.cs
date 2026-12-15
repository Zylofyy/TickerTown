using System;
using System.Collections.Generic;

namespace TickerTown
{
    public struct LocAction
    {
        public string Label;
        public Action Do;
        public bool Enabled;
        public Btn Style;
        public LocAction(string label, Action a, bool enabled = true, Btn style = Btn.Normal) { Label = label; Do = a; Enabled = enabled; Style = style; }
    }

    /// <summary>A town location: painted background, the people currently there, and location actions.</summary>
    public class LocationScene : Scene
    {
        protected readonly string loc;
        protected readonly LocationDef def;
        protected float t, frameDt;
        bool arrivalChecked;
        bool closingShown;

        public override bool AllowsInterrupts => true;

        public LocationScene(string loc) { this.loc = loc; def = Locations.Get(loc); }

        public override void Enter()
        {
            W.Location = loc;
        }

        public override bool OnBack() { G.Push(new MapScene()); return true; }

        protected virtual List<LocAction> Actions()
        {
            var a = new List<LocAction>();
            switch (loc)
            {
                case "cafe":
                    a.Add(Shop("coffee")); a.Add(Shop("pastry"));
                    a.Add(new LocAction("Read the paper", ReadPaper));
                    a.Add(new LocAction("Charge phone ($3)", ChargePhone, W.Battery < 99.5 && W.Cash >= 3));
                    break;
                case "exchange":
                    a.Add(Shop("book")); a.Add(Shop("gadget"));
                    if (W.Company != null && !W.Company.Bankrupt) a.Add(new LocAction(W.Company.Listed ? "IPO desk (done!)" : "IPO desk", () => G.Push(new IpoScene()), !W.Company.Listed, Btn.Gold));
                    a.Add(new LocAction("Watch the floor", WatchFloor));
                    break;
                case "tower":
                    a.Add(new LocAction("Investor relations", InvestorRelations, true, Btn.Blue));
                    a.Add(Shop("watch"));
                    break;
                case "bar":
                    a.Add(Shop("wine")); a.Add(Shop("cigar"));
                    a.Add(new LocAction("Drink & eavesdrop ($12)", Eavesdrop, W.Var("eaves_day") != W.Day));
                    break;
                case "park":
                    a.Add(Shop("flowers")); a.Add(Shop("plant"));
                    a.Add(new LocAction("Take a walk", Walk));
                    break;
                case "bank":
                    if (W.Company == null || W.Company.Bankrupt)
                        a.Add(new LocAction("Register a company", () => G.Push(new FoundCompanyScene()), W.HasFlag("company_unlocked") || W.Chapter >= 2 || W.NetWorth() >= 40000, Btn.Gold));
                    else a.Add(new LocAction("Business loans", () => G.Push(new LoanScene()), true, Btn.Gold));
                    a.Add(new LocAction(W.Loan != null ? "My personal loan" : "Personal loan", () => G.Push(new PersonalLoanScene()), true, Btn.Blue));
                    break;
                case "hall":
                    a.Add(Shop("tickets"));
                    a.Add(new LocAction("What's on?", WhatsOn));
                    break;
                case "office":
                    a.Add(new LocAction("Manage " + Txt.Fit(W.Company?.Name ?? "company", 90), () => G.Push(new CompanyScene()), W.Company != null, Btn.Gold));
                    break;
            }
            return a;
        }

        protected LocAction Shop(string itemId)
        {
            var it = Items.Get(itemId);
            return new LocAction(it.Name + " " + Fmt.MoneyShort(it.Price), () =>
            {
                G.Push(new PopupScene(it.Name, it.Desc + "\n\nPrice: " + Fmt.Money(it.Price) + ". Good as a gift.", new[] { "Cancel", "Buy" }, c =>
                {
                    if (c != 1) return;
                    if (W.Cash < it.Price) { W.Notify("Not enough cash.", Pal.Red, Sfx.Error); return; }
                    W.Pay(-it.Price, "Bought " + it.Name);
                    W.Items.TryGetValue(it.Id, out int n);
                    W.Items[it.Id] = n + 1;
                    W.Notify("Bought " + it.Name + ".", Pal.Gold, Sfx.Coin);
                }));
            }, W.Cash >= it.Price);
        }

        void ReadPaper()
        {
            var lines = new List<string>();
            for (int i = W.News.Count - 1; i >= 0 && lines.Count < 6; i--)
                if (W.News[i].Major || lines.Count < 3) lines.Add("• " + W.News[i].Text);
            W.Advance(15);
            G.Push(PopupScene.Info("The Ticker Town Ledger", lines.Count == 0 ? "Slow news day." : string.Join("\n", lines)));
        }

        void ChargePhone()
        {
            W.Pay(-3, "Phone charging at The Daily Grind");
            W.Advance(30);
            W.Battery = Math.Min(100, W.Battery + 35);
            W.Notify("You sip a coffee while your phone charges (" + Fmt.F(W.Battery, "0") + "%).", Pal.Lime, Sfx.Coin);
        }

        void WatchFloor()
        {
            W.Advance(30);
            var reg = W.Market.Regime;
            string mood = reg.Name == "Bull" ? "Traders are grinning and shouting buy orders. The mood is euphoric."
                : reg.Name == "Bear" ? "Traders are hunched and quiet. Somebody is crying in the corner."
                : reg.Name == "Choppy" ? "The floor is chaos - prices whipping up and down, nobody sure of anything."
                : reg.Name == "Crash" ? "Pure panic. Sell tickets flutter like snow."
                : "A calm, steady hum. Business as usual.";
            Stock best = null, worst = null;
            foreach (var s in W.Market.Stocks)
            {
                if (s.Delisted) continue;
                if (best == null || s.Change > best.Change) best = s;
                if (worst == null || s.Change < worst.Change) worst = s;
            }
            string movers = best != null ? "\n\nToday's biggest gainer: " + best.Ticker + " " + Fmt.Pct(best.Change) + "\nBiggest loser: " + worst.Ticker + " " + Fmt.Pct(worst.Change) : "";
            G.Push(PopupScene.Info("The trading floor", mood + movers));
        }

        void InvestorRelations()
        {
            var lines = new List<string>();
            foreach (var s in W.Market.Stocks)
            {
                if (s.Delisted || s.IsPlayerCompany || W.Ownership(s.Ticker) < 0.05) continue;
                if (Characters.CeoOf(s.Ticker) != null) { lines.Add(s.Ticker + ": talk to " + s.Ceo + " directly."); continue; }
                string key = "ir_" + s.Ticker;
                if (W.Var(key) > 0 && Cal.Quarter((int)W.Var(key)) == Cal.Quarter(W.Day) && W.Day - (int)W.Var(key) < 80) { lines.Add(s.Ticker + ": already briefed this quarter."); continue; }
                W.Vars[key] = W.Day;
                lines.Add(s.Ticker + " (" + s.Ceo + "): \"" + CharacterMenuScene.Briefing(W, s.Ticker) + "\"");
            }
            if (lines.Count == 0) lines.Add("Investor relations only brief shareholders with a 5%+ stake. Come back when you own more.");
            else W.Advance(30);
            G.Push(PopupScene.Info("Investor Relations", string.Join("\n\n", lines)));
        }

        void Eavesdrop()
        {
            if (W.Cash < 12) return;
            W.Pay(-12, "Drinks at The Bull & Bear");
            W.Vars["eaves_day"] = W.Day;
            var r = W.Rng;
            var stocks = W.Market.Stocks.FindAll(s => !s.Delisted && !s.IsPlayerCompany);
            var s0 = stocks[r.Range(0, stocks.Count)];
            bool up = Math.Log(s0.Fair / s0.Price) + s0.QuarterBias > 0;
            if (r.Chance(0.4)) up = !up;
            string[] who = { "Two analysts at the next table", "A loud man in a tie", "A bartender on break", "A nervous intern" };
            string txt = r.Pick(who) + " whisper: \"" + (up ? "Load up on " + s0.Ticker + " before everyone else catches on." : "Get out of " + s0.Ticker + " while you can.") + "\"";
            W.Advance(30);
            G.Push(PopupScene.Info("Overheard", txt + "\n\n(Bar gossip. Trust it at your own risk.)"));
        }

        void Walk()
        {
            W.Advance(30);
            string[] lines =
            {
                "The river glitters. A duck stares at you judgementally. You feel refreshed.",
                "A jogger in a Vale Capital t-shirt nearly runs you over.",
                "You find a quiet bench and watch the clouds drift over the Financial District.",
                "Someone is feeding pigeons with what looks like a stock certificate.",
            };
            G.Push(PopupScene.Info("A walk in the park", lines[W.Rng.Range(0, lines.Length)]));
        }

        void WhatsOn()
        {
            string s = "Concerts most nights. ";
            if (W.Time < Story.T(1, 27, 18)) s += "\n\nCOMING UP: Chamber of Commerce mixer, Fri Jan 27, 6pm-11pm.";
            else if (W.Time < Story.T(12, 20, 18)) s += "\n\nCOMING UP: The Winter Gala, Dec 20, 6pm-11pm.";
            G.Push(PopupScene.Info("Grand Hall", s));
        }

        // ---------------------------------------------------------------- drawing

        protected int[] Spots()
        {
            switch (loc)
            {
                case "cafe": return new[] { 92, 196, 300, 360, 420 };
                case "bar": return new[] { 130, 210, 290, 370, 430 };
                case "park": return new[] { 120, 210, 300, 380, 440 };
                case "exchange": return new[] { 110, 190, 290, 360, 430 };
                case "tower": return new[] { 120, 200, 280, 350, 420 };
                default: return new[] { 120, 200, 280, 360, 430 };
            }
        }

        protected virtual void DrawBackground(Framebuffer fb)
        {
            fb.Copy(Backgrounds.Location(loc, W), 0, Hud.Height);
        }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            frameDt = dt;
            var fb = ui.Fb;
            if (ui.Interactive && !arrivalChecked)
            {
                arrivalChecked = true;
                var ev = W.ArriveEvent(loc);
                if (ev != null) { W.MarkDone(ev.Id); G.Push(new DialogueScene(ev.Node)); }
            }
            var room = ArtStore.Available ? Stage.Room(Stage.RoomFor(loc, W)) : null;
            if (room == null || !DrawStage(ui, room))
            {
                DrawBackground(fb);
                DrawPeople(ui);
                DrawOverlay(ui);
            }
            Hud.Plate(fb, def.Name, def.Always ? null : "OPEN " + def.Hours.ToUpperInvariant(), def.Color);

            // actions bar
            var acts = Actions();
            acts.Add(new LocAction("Map", () => G.Push(new MapScene()), true, Btn.Primary));
            int bh = 18, y = Game.H - bh - 4;
            int totalW = 0;
            var widths = new int[acts.Count];
            for (int i = 0; i < acts.Count; i++) { widths[i] = Math.Max(48, Txt.Width(acts[i].Label) + 14); totalW += widths[i] + 4; }
            float scale = totalW > Game.W - 8 ? (Game.W - 8) / (float)totalW : 1;
            int x = 4;
            for (int i = 0; i < acts.Count; i++)
            {
                int w = (int)(widths[i] * scale);
                string lbl = Txt.Fit(acts[i].Label, w - 8);
                if (ui.Button(new RectI(x, y, w, bh), lbl, acts[i].Style, acts[i].Enabled)) { acts[i].Do(); }
                x += w + 4;
            }
            Hud.Draw(ui, G);

            // closing time
            if (!def.IsOpen(W.Time) && ui.Interactive && !closingShown)
            {
                closingShown = true;
                G.Push(new PopupScene(def.Name, "It's closing time. Everyone is heading out.", new[] { "Open map" }, c => G.Push(new MapScene())));
            }
        }

        protected virtual void DrawOverlay(Ui ui)
        {
            if (loc == "exchange") Backgrounds.ExchangeTicker(ui.Fb, W, t);
        }

        public const int PageSize = 6;
        int peoplePage;

        /// <summary>The people shown right now (six at a time in busy places; anyone with a story moment first).</summary>
        /// <summary>Tools only: show these people instead of whoever is scheduled here.</summary>
        internal static List<string> PreviewCrowd;

        List<string> PeopleOnPage(out int pages)
        {
            var here = PreviewCrowd != null ? new List<string>(PreviewCrowd) : W.CharactersAt(loc);
            here.Sort((a, b) =>
            {
                int ea = W.TalkEvent(a) != null ? 0 : 1, eb = W.TalkEvent(b) != null ? 0 : 1;
                return ea != eb ? ea.CompareTo(eb) : Rng.Hash(a).CompareTo(Rng.Hash(b));
            });
            pages = (here.Count + PageSize - 1) / PageSize;
            if (peoplePage >= pages) peoplePage = 0;
            if (pages > 1) here = here.GetRange(peoplePage * PageSize, Math.Min(PageSize, here.Count - peoplePage * PageSize));
            return here;
        }

        void PeopleChrome(Ui ui, int count, int pages)
        {
            var fb = ui.Fb;
            if (pages > 1)
            {
                var mb = new RectI(Game.W - 118, Hud.Height + 4, 114, 15);
                if (ui.Button(mb, "MORE PEOPLE (" + (peoplePage + 1) + "/" + pages + ")", Btn.Blue, true, Icons.Person, Fonts.Small, "people:more")) peoplePage = (peoplePage + 1) % pages;
            }
            if (count == 0 && loc != "home")
            {
                fb.FillBlend(Game.W / 2 - 70, 130, 140, 14, Pal.Ink, 150);
                Txt.Center(fb, "Nobody you know is here.", Game.W / 2, 133, Pal.Silver);
            }
        }

        /// <summary>Name tag, story star and tap area for someone whose head is at (cx, top).</summary>
        void PersonTag(Ui ui, string id, int cx, int top, RectI hit)
        {
            var fb = ui.Fb;
            var def = Characters.Get(id);
            bool met = W.Met(id);
            string label = met ? def.Short : "???";
            int lw = Txt.Width(label) + 6;
            fb.FillBlend(cx - lw / 2, top - 13, lw, 11, Pal.Ink, 190);
            Txt.Center(fb, label, cx, top - 11, met ? Pal.White : Pal.Gray);
            if ((W.TalkEvent(id) != null || !met) && (int)(t * 2) % 2 == 0) fb.Draw(Icons.Star, cx + lw / 2 + 1, top - 13);
            if (ui.Area(hit, true, "person:" + id)) G.Push(new CharacterMenuScene(id, loc));
        }

        /// <summary>Which pose a person is in right now: breathing, the odd blink, or waving if they have news for you.</summary>
        int FigureFrame(string id, int i)
        {
            float ph = t + i * 1.37f + (Rng.Hash(id) % 97) / 23f;
            if (W.TalkEvent(id) != null && ph % 5f < 1.3f) return (int)(ph * 5) % 2 == 0 ? Figures.WaveA : Figures.WaveB;
            if (ph % 3.9f < 0.14f) return Figures.Blink;
            return (int)(ph * 0.9f) % 2 == 0 ? Figures.Idle : Figures.Breathe;
        }

        /// <summary>
        /// A person's sprite: `height` tall, facing `face` (+1 right, -1 left), lit from `light` (+1 the
        /// right of the screen). Figures face right; facing left mirrors the sprite, and the light with it.
        /// </summary>
        Sprite Figure(string id, int i, int height, int face, int light, int tod, out bool flip)
        {
            flip = face < 0;
            bool lightRight = flip ? light < 0 : light > 0;
            int frame = FigureFrame(id, i);
            var spr = Figures.Get(Characters.Get(id).Look, height, lightRight, frame);
            return Stage.ActorSprite(id + "|" + height + "|" + (lightRight ? 1 : 0) + "|" + frame, spr, tod);
        }

        static RectI FigureHit(int cx, int top, int height) => new RectI(cx - height / 5 - 5, top - 14, height * 2 / 5 + 10, height + 16);

        protected void DrawPeople(Ui ui)
        {
            var fb = ui.Fb;
            var here = PeopleOnPage(out int pages);
            PeopleChrome(ui, here.Count, pages);
            var spots = Spots();
            if (here.Count > spots.Length)
            {
                spots = new int[here.Count];
                for (int k = 0; k < here.Count; k++) spots[k] = 50 + k * 380 / Math.Max(1, here.Count - 1);
            }
            int floorY = Backgrounds.FloorY(loc) + Hud.Height, tod = Paint.Bucket(W.Hour());
            here.Sort((a, b) => Rng.Hash(a).CompareTo(Rng.Hash(b))); // stable left-to-right positions
            for (int i = 0; i < here.Count && i < spots.Length; i++)
            {
                string id = here[i];
                var img = Figure(id, i, 64, spots[i] > Game.W / 2 ? -1 : 1, -1, tod, out bool flip);
                int x = spots[i] - img.W / 2, y = floorY - img.H;
                fb.BlendEllipse(spots[i], floorY - 1, 11, 3, Pal.Ink, 110);
                fb.Draw(img, x, y, flip);
                PersonTag(ui, id, spots[i], y, FigureHit(spots[i], y, img.H));
            }
        }

        // ------------------------------------------------------------- 2.5D stage

        readonly List<StageActor> actors = new List<StageActor>();

        struct Placed { public string Id; public int X, Top; public RectI Hit; }

        /// <summary>Draws the pre-rendered room with the people in it. False if the room has no art.</summary>
        bool DrawStage(Ui ui, StageRoom room)
        {
            var fb = ui.Fb;
            int tod = Paint.Bucket(W.Hour()), oy = Hud.Height;
            var here = PeopleOnPage(out int pages);
            here.Sort((a, b) => Rng.Hash(a).CompareTo(Rng.Hash(b)));
            var spots = Stage.AssignSpots(room, here);
            actors.Clear();
            var placed = new List<Placed>();
            for (int i = 0; i < here.Count; i++)
            {
                string id = here[i];
                int sx, sy, face = 0;
                if (spots.TryGetValue(id, out var sp)) { sx = sp.X; sy = sp.Y; face = sp.Face; }
                else { sx = 60 + (i * 97) % 360; sy = 212; } // more people than the room has places for
                if (face == 0) face = sx > Game.W / 2 ? -1 : 1;
                int light = Stage.LightSide(room, tod, sx), height = Stage.FigureHeight(room, sy);
                var img = Figure(id, i, height, face, light, tod, out bool flip);
                int x = sx - img.W / 2, top = sy + oy - img.H, feet = sy + oy;
                float gloss = room.Gloss;
                actors.Add(new StageActor
                {
                    X = sx, Y = sy,
                    Draw = f =>
                    {
                        // a soft cast shadow thrown away from the light, a dark contact shadow, a reflection on polished floors
                        f.BlendEllipse(sx - light * height / 7, feet - 1, height / 4, Math.Max(2, height / 24), Pal.Ink, 55);
                        f.BlendEllipse(sx, feet - 1, height / 6, Math.Max(2, height / 30), Pal.Ink, 120);
                        if (gloss > 0) f.DrawReflection(img, x, feet, flip, gloss, height / 2);
                        f.Draw(img, x, top, flip);
                    },
                });
                placed.Add(new Placed { Id = id, X = sx, Top = top, Hit = FigureHit(sx, top, img.H) });
            }
            AddStageActors(actors, room, tod, oy);
            if (!Stage.Draw(fb, room, tod, t, oy, actors, f => StageOverlay(f, room, tod))) return false;
            // tags go on top, nearest people last so their tap areas win
            placed.Sort((a, b) => (a.Top + a.Hit.H).CompareTo(b.Top + b.Hit.H));
            foreach (var p in placed) PersonTag(ui, p.Id, p.X, p.Top, p.Hit);
            PeopleChrome(ui, here.Count, pages);
            StageInteract(ui, room);
            return true;
        }

        /// <summary>Live details painted onto the room's walls: clocks, boards, signs, screens.</summary>
        protected virtual void StageOverlay(Framebuffer fb, StageRoom room, int tod)
        {
            int oy = Hud.Height;
            if (room.Anchors.TryGetValue("clock", out var c))
                Stage.ClockHands(fb, c[0], c[1] + oy, c[2], W.MinuteOfDay, c.Length > 3 ? Pal.Hex(c[3]) : Pal.Ink);
            if (room.Anchors.TryGetValue("clock2", out var c2))
                Stage.ClockHands(fb, c2[0], c2[1] + oy, c2[2], W.MinuteOfDay, c2.Length > 3 ? Pal.Hex(c2[3]) : Pal.Ink);
            if (room.Anchors.TryGetValue("ticker", out var tk))
                Backgrounds.ExchangeTicker(fb, W, t, new RectI(tk[0], tk[1] + oy, tk[2], tk[3]));
            if (room.Anchors.TryGetValue("tv", out var tv)) Stage.MarketTv(fb, W, t, new RectI(tv[0], tv[1] + oy, tv[2], tv[3]));
            if (room.Anchors.TryGetValue("sign", out var sg) && W.Company != null)
            {
                string name = Txt.Fit(W.Company.Name.ToUpperInvariant(), sg[2] - 6);
                Txt.Center(fb, name, sg[0] + sg[2] / 2, sg[1] + oy + (sg[3] - 7) / 2, Pal.Gold);
            }
            if (room.Anchors.TryGetValue("banner", out var bn))
            {
                string ev = W.Time >= Story.T(12, 20, 0) && W.Time < Story.T(12, 21, 0) ? "WINTER GALA"
                    : W.Time >= Story.T(1, 27, 0) && W.Time < Story.T(1, 28, 0) ? "CHAMBER MIXER" : null;
                if (ev != null) Paint.Sign(fb, bn[0], bn[1] + oy, bn[2], bn[3], ev, ev == "WINTER GALA" ? Pal.DeepBlue : Pal.Forest, ev == "WINTER GALA" ? Pal.White : Pal.Gold, 2);
            }
            foreach (var kv in room.Anchors)
            {
                // elevator floor indicators: "lift*": [x, y, phase]
                if (!kv.Key.StartsWith("lift", StringComparison.Ordinal)) continue;
                var a = kv.Value;
                int floor = 1 + (int)(Math.Abs(Math.Sin((t + a[2]) * 0.11)) * 32);
                Txt.Draw(fb, floor.ToString(), a[0], a[1] + oy, Pal.Red, Fonts.Small);
            }
        }

        /// <summary>Tappable furniture in the room (home: desk and bed).</summary>
        protected virtual void StageInteract(Ui ui, StageRoom room) { }

        /// <summary>Anything else that lives in the room and is depth-sorted with the furniture (the house cat).</summary>
        protected virtual void AddStageActors(List<StageActor> list, StageRoom room, int tod, int oy) { }
    }

    /// <summary>The player's home: the computer (browser), the bed, and the company's first office.</summary>
    public sealed class HomeScene : LocationScene
    {
        public HomeScene() : base("home") { }

        public override bool OnBack() { G.Push(new MapScene()); return true; }

        protected override List<LocAction> Actions()
        {
            var a = new List<LocAction>();
            a.Add(new LocAction("Computer", () => G.Push(new BrowserScene("trade")), true, Btn.Gold));
            if (W.Company != null && !W.Company.Bankrupt) a.Add(new LocAction("My company", () => G.Push(new BrowserScene("biz")), true, Btn.Blue));
            a.Add(new LocAction("Sleep", Sleep));
            return a;
        }

        void Sleep()
        {
            int h = W.Hour();
            bool night = h >= 20 || h < 6;
            var opts = new List<string> { "Cancel", "Nap 2 hours" };
            if (night || h >= 17) opts.Add("Sleep until 7am");
            if (Cal.IsWeekend(W.Day) || (Cal.Weekday(W.Day) == 5 && h >= 16)) opts.Add("Skip to Monday");
            G.Push(new PopupScene("Rest", night ? "It's late. Your bed looks very inviting." : "A little rest wouldn't hurt.", opts.ToArray(), c =>
            {
                if (c == 0) return;
                long target;
                if (opts[c] == "Nap 2 hours") target = W.Time + 120;
                else if (opts[c] == "Sleep until 7am")
                {
                    int day = W.Day + (h >= 7 ? 1 : 0);
                    target = (long)day * Cal.DayMin + 7 * 60;
                }
                else
                {
                    int day = W.Day + 1;
                    while (Cal.Weekday(day) != 1) day++;
                    target = (long)day * Cal.DayMin + 7 * 60;
                }
                G.FadeThen(() => { W.AdvanceTo(target); G.Save(); });
            }));
        }

        protected override void DrawBackground(Framebuffer fb)
        {
            fb.Copy(Backgrounds.Home(W), 0, Hud.Height);
            // animated monitor glow
            Backgrounds.HomeAnimated(fb, W, t);
        }

        protected override void StageOverlay(Framebuffer fb, StageRoom room, int tod)
        {
            base.StageOverlay(fb, room, tod);
            int oy = Hud.Height;
            if (room.Anchors.TryGetValue("photo", out var ph)) fb.Draw(Stage.ActorSprite("walt", Backgrounds.WaltPhoto(), tod), ph[0], ph[1] + oy);
            if (room.Monitors.Count == 0) return;
            int level = Math.Min(W.Rig, room.Monitors.Count - 1);
            var rig = room.Monitors[level];
            int deskY = room.Anchors.TryGetValue("desktop", out var dt) ? dt[0] + oy : -1;
            // stands first, so the upper row's poles pass behind the lower screens
            if (level > 0 && deskY > 0)
                foreach (var m in rig)
                {
                    fb.Fill(m.CenterX - 1, m.Y + oy + m.H, 3, Math.Max(0, deskY - (m.Y + oy + m.H)), Pal.Steel);
                    fb.Fill(m.CenterX - 6, deskY - 1, 13, 2, Pal.Gray);
                }
            for (int i = 0; i < rig.Count; i++)
            {
                var m = rig[i];
                int y = m.Y + oy;
                if (level == 0)
                {
                    // Walt's old laptop: lid and keyboard deck
                    for (int k = 0; k < 3; k++) fb.Fill(m.X - 2 - k, y + m.H + k, m.W + 4 + 2 * k, 1, k == 0 ? Pal.Silver : Pal.Gray);
                    fb.Fill(m.X, y, m.W, m.H, Pal.Steel);
                    Paint.Monitor(fb, m.X + 1, y + 1, m.W - 2, m.H - 2, m.X, true);
                    fb.Fill(m.X - 1, y + m.H, m.W + 2, 1, Pal.Steel);
                }
                else Paint.Monitor(fb, m.X, y, m.W, m.H, m.X + m.Y, true);
                Backgrounds.MonitorScan(fb, m.X, y, m.W, m.H, t + i * 0.7f);
                // screens light the desk and the wall behind them after dark
                if (tod == 0 || tod == 3) fb.AddGlow(m.CenterX, y + m.H / 2, m.W, m.H + 8, Pal.Cyan, tod == 0 ? 0.16f : 0.1f, 4);
            }
        }

        HouseCat cat;
        string catRoom;

        protected override void AddStageActors(List<StageActor> list, StageRoom room, int tod, int oy)
        {
            if (room.Pet == null) { cat = null; return; }
            if (cat == null || catRoom != room.Id) { cat = new HouseCat(room.Pet, tod, (ulong)(W.Day * 31 + W.HomeLevel * 7 + 3)); catRoom = room.Id; }
            cat.Update(frameDt, tod);
            var a = cat.Actor(tod, oy);
            if (a != null) list.Add(a);
        }

        protected override void StageInteract(Ui ui, StageRoom room)
        {
            if (cat != null && ui.Area(cat.Hit(Hud.Height), false, "cat"))
            {
                bool woke = cat.Asleep;
                cat.Pet();
                W.Notify(woke ? HouseCat.Name + " opens one eye and starts to purr." : HouseCat.Name + " purrs and headbutts your hand.", Pal.Salmon, Sfx.Meow);
                return;
            }
            var desk = Backgrounds.HomeDeskRect(W);
            if (room.Hotspots.TryGetValue("desk", out var d)) desk = d;
            var bed = Backgrounds.HomeBedRect(W);
            if (room.Hotspots.TryGetValue("bed", out var b)) bed = b;
            // label the computer just above the screens the player actually owns
            int labelY = desk.Y, labelX = desk.CenterX;
            if (room.Monitors.Count > 0)
            {
                var rig = room.Monitors[Math.Min(W.Rig, room.Monitors.Count - 1)];
                int top = int.MaxValue, left = int.MaxValue, right = int.MinValue;
                foreach (var m in rig) { top = Math.Min(top, m.Y); left = Math.Min(left, m.X); right = Math.Max(right, m.Right); }
                labelY = top - 2; labelX = (left + right) / 2;
            }
            Furniture(ui, desk, bed, labelX, labelY);
        }

        protected override void DrawOverlay(Ui ui)
        {
            var desk = Backgrounds.HomeDeskRect(W);
            Furniture(ui, desk, Backgrounds.HomeBedRect(W), desk.CenterX, desk.Y);
        }

        /// <summary>Tappable desk and bed; the blinking "COMPUTER" tag sits centred at (labelX, labelY) (room coords).</summary>
        void Furniture(Ui ui, RectI desk, RectI bed, int labelX, int labelY)
        {
            desk.Y += Hud.Height;
            labelY += Hud.Height;
            if (ui.Area(desk, true, "desk")) G.Push(new BrowserScene("trade"));
            if (ui.Hover(desk) || (int)(t * 1.5f) % 3 == 0)
            {
                int lw = Txt.Width("COMPUTER") + 6;
                ui.Fb.FillBlend(labelX - lw / 2, labelY - 12, lw, 11, Pal.Ink, 200);
                Txt.Center(ui.Fb, "COMPUTER", labelX, labelY - 10, Pal.Gold);
            }
            bed.Y += Hud.Height;
            if (ui.Area(bed, true, "bed")) Sleep();
        }
    }

    /// <summary>The city map: tap a location to travel there.</summary>
    public sealed class MapScene : Scene
    {
        string selected;
        float t;
        public override bool AllowsInterrupts => true;

        public override void Enter() { selected = null; }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            fb.Copy(Backgrounds.CityMap(W), 0, Hud.Height);
            Hud.Plate(fb, "Ticker Town", "TAP A PLACE TO TRAVEL", Pal.Gold);

            foreach (var l in Locations.All)
            {
                if (l.Unlock != null && !W.HasFlag(l.Unlock)) continue;
                int x = l.MapX, y = l.MapY + Hud.Height;
                bool open = l.IsOpen(W.Time);
                bool here = W.Location == l.Id;
                bool sel = selected == l.Id;
                // pin
                int bob = sel ? (int)(Math.Sin(t * 6) * 2) : 0;
                fb.FillEllipse(x, y + 1, 6, 2, Pal.Mix(fb.Get(x, y + 1), Pal.Ink, 0.5f));
                fb.FillCircle(x, y - 10 + bob, 6, Pal.Ink);
                fb.FillCircle(x, y - 10 + bob, 5, open ? l.Color : Pal.Steel);
                fb.FillCircle(x, y - 10 + bob, 2, Pal.White);
                fb.Line(x, y - 4 + bob, x, y, Pal.Ink);
                if (here)
                {
                    int rr = 9 + (int)(t * 4) % 4;
                    for (int a = 0; a < 24; a++) { double an = a * Math.PI / 12; fb.Set(x + (int)(Math.Cos(an) * rr), y - 10 + (int)(Math.Sin(an) * rr), Pal.White); }
                }
                string name = l.Name;
                int w = Txt.Width(name, Fonts.Small) + 6;
                fb.FillBlend(x - w / 2, y + 3, w, 8, Pal.Ink, 200);
                Txt.Center(fb, name.ToUpperInvariant(), x, y + 4, open ? Pal.White : Pal.Gray, Fonts.Small);
                // heads of known people
                var ppl = W.CharactersAt(l.Id);
                int hx = x + 8, shown = 0, extra = 0;
                foreach (var p in ppl)
                {
                    if (!W.Met(p)) continue;
                    if (shown == 4) { extra++; continue; }
                    fb.Draw(Bodies.Head(Characters.Get(p).Look), hx, y - 16);
                    hx += 9;
                    shown++;
                }
                if (extra > 0)
                {
                    string more = "+" + extra;
                    fb.FillBlend(hx, y - 15, Txt.Width(more, Fonts.Small) + 3, 7, Pal.Ink, 200);
                    Txt.Draw(fb, more, hx + 1, y - 14, Pal.White, Fonts.Small);
                }
                if (ui.Area(new RectI(x - 14, y - 20, 28, 34), false, "pin:" + l.Id)) selected = l.Id;
            }

            // bottom info bar (kept below every pin)
            var bar = new RectI(0, Game.H - 42, Game.W, 42);
            fb.FillBlend(bar.X, bar.Y, bar.W, bar.H, Pal.Ink, 225);
            fb.HLine(0, bar.Y, Game.W, Pal.Slate);
            if (selected != null)
            {
                var l = Locations.Get(selected);
                bool open = l.IsOpen(W.Time);
                int travel = Locations.TravelMinutes(W.Location, l.Id);
                fb.Fill(4, bar.Y + 5, 3, 32, l.Color);
                Txt.Draw(fb, l.Name, 12, bar.Y + 4, Pal.Gold);
                Txt.Draw(fb, (open ? "OPEN NOW" : "CLOSED") + "  " + l.Hours.ToUpperInvariant(), 12 + Txt.Width(l.Name) + 8, bar.Y + 6, open ? Pal.Lime : Pal.Salmon, Fonts.Small);
                Txt.Draw(fb, Txt.Fit(l.Desc, 330), 12, bar.Y + 16, Pal.Silver);
                var ppl = W.CharactersAt(l.Id);
                var known = new List<string>();
                foreach (var p in ppl) known.Add(W.Met(p) ? Characters.Get(p).Short : "someone new");
                Txt.Draw(fb, Txt.Fit(known.Count > 0 ? "HERE NOW: " + string.Join(", ", known).ToUpperInvariant() : "NOBODY YOU KNOW IS HERE", 330, Fonts.Small), 12, bar.Y + 30, Pal.Cyan, Fonts.Small);
                var go = new RectI(Game.W - 120, bar.Y + 6, 112, 30);
                if (W.Location == l.Id)
                {
                    if (ui.Button(go, "Go back inside", Btn.Primary)) GoBack();
                }
                else if (ui.Button(go, open || l.Id == "home" ? "Go  (" + Cal.Duration(travel) + ")" : "Closed", Btn.Primary, open || l.Id == "home"))
                {
                    G.Travel(l.Id);
                }
            }
            else
            {
                Txt.Draw(fb, "Tap a place on the map. Travel takes time, and places keep opening hours.", 12, bar.Y + 9, Pal.Silver);
                Txt.Draw(fb, "FACES ON PINS SHOW WHO YOU KNOW IS THERE RIGHT NOW.", 12, bar.Y + 23, Pal.Steel, Fonts.Small);
                if (ui.Button(new RectI(Game.W - 120, bar.Y + 6, 112, 30), "\u2190 Back", Btn.Normal)) GoBack();
            }
            Hud.Draw(ui, G, false);
        }

        void GoBack()
        {
            if (G.Depth > 1) G.Pop();
            else G.SwitchTo(G.SceneForLocation(W.Location));
        }

        public override bool OnBack() { GoBack(); return true; }
    }
}
