using System;
using System.Collections.Generic;

namespace TickerTown
{
    public sealed class TitleScene : Scene
    {
        int mode; // 0 main, 1 new game slots, 2 load slots
        readonly string[] meta = new string[Game.Slots];
        bool[] exists = new bool[Game.Slots];
        float t;

        public override void Enter()
        {
            G.Platform.SetMusic(G.Settings.Music);
            for (int i = 0; i < Game.Slots; i++)
            {
                var m = G.Platform.Load("meta" + i);
                exists[i] = m != null;
                if (m != null)
                {
                    try
                    {
                        var j = JNode.Parse(m);
                        meta[i] = j["name"].S("?") + "  -  " + j["date"].S("") + "  -  NW " + Fmt.MoneyShort(j["nw"].D());
                    }
                    catch { meta[i] = "Saved game"; }
                }
            }
        }

        public override bool OnBack()
        {
            if (mode != 0) mode = 0; else G.Platform.Quit();
            return true;
        }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            Backgrounds.TitleBackdrop(fb, t);
            // logo
            string logo = "TICKER TOWN";
            int lw = Txt.Width(logo) * 4;
            int lx = (Game.W - lw) / 2, ly = 34;
            for (int dy = -1; dy <= 2; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    Fonts.Main.Draw(fb, logo, lx + dx * 2, ly + dy * 2, dy == 2 ? Pal.Umber : Pal.Ink, 4);
            Fonts.Main.Draw(fb, logo, lx, ly, Pal.Gold, 4);
            Txt.Center(fb, "a pixel stock-market life sim", Game.W / 2, ly + 40, Pal.Silver);

            int bx = Game.W / 2 - 80, by = 116;
            if (mode == 0)
            {
                int latest = LatestSlot();
                if (latest >= 0 && ui.Button(new RectI(bx, by, 160, 18), "Continue", Btn.Primary)) Load(latest);
                if (latest >= 0) by += 22;
                if (ui.Button(new RectI(bx, by, 160, 18), "New Game", latest >= 0 ? Btn.Normal : Btn.Primary)) mode = 1;
                by += 22;
                if (ui.Button(new RectI(bx, by, 160, 18), "Load Game", Btn.Normal, latest >= 0)) mode = 2;
                by += 22;
                if (ui.Button(new RectI(bx, by, 160, 18), "Settings", Btn.Normal)) G.Push(new MenuScene(true));
            }
            else
            {
                Txt.Center(fb, mode == 1 ? "Choose a slot for your new game" : "Choose a save to load", Game.W / 2, by - 12, Pal.White);
                for (int i = 0; i < Game.Slots; i++)
                {
                    string label = "Slot " + (i + 1) + ":  " + (exists[i] ? meta[i] : "Empty");
                    bool en = mode == 1 || exists[i];
                    if (ui.Button(new RectI(Game.W / 2 - 150, by + i * 22, 300, 18), label, exists[i] ? Btn.Normal : Btn.Ghost, en))
                    {
                        int slot = i;
                        if (mode == 2) Load(slot);
                        else if (exists[slot])
                            G.Push(new PopupScene("Overwrite?", "Slot " + (slot + 1) + " already has a saved game. Start over in this slot?", new[] { "Cancel", "Overwrite" },
                                c => { if (c == 1) NewGame(slot); }, new[] { Btn.Normal, Btn.Danger }));
                        else NewGame(slot);
                    }
                }
                if (ui.Button(new RectI(Game.W / 2 - 40, by + 72, 80, 16), "Back", Btn.Ghost)) mode = 0;
            }
            Txt.Draw(fb, "v1.5", 4, Game.H - 9, Pal.Steel, Fonts.Small);
        }

        int LatestSlot()
        {
            int best = -1; double bestT = -1;
            for (int i = 0; i < Game.Slots; i++)
            {
                if (!exists[i]) continue;
                var m = G.Platform.Load("meta" + i);
                double tt = 0;
                try { tt = JNode.Parse(m)["saved"].D(); } catch { }
                if (tt >= bestT) { bestT = tt; best = i; }
            }
            return best;
        }

        void Load(int slot)
        {
            var w = G.LoadSlot(slot);
            if (w == null) { G.Push(PopupScene.Info("Load failed", "That save file could not be read.")); return; }
            G.StartWorld(w, slot);
        }

        void NewGame(int slot)
        {
            G.Push(new TextEntryScene("What's your name?", "", 14, name =>
            {
                ulong seed = (ulong)DateTime.UtcNow.Ticks;
                var w = World.NewGame(name, seed);
                G.StartWorld(w, slot);
                G.Save();
            }, () => TextEntryScene.RandomName(new Rng((ulong)DateTime.UtcNow.Ticks))));
        }
    }

    /// <summary>On-screen pixel keyboard for names (also accepts physical keyboard input).</summary>
    public sealed class TextEntryScene : Scene
    {
        readonly string prompt;
        readonly int maxLen;
        readonly Action<string> onDone;
        readonly Func<string> randomizer;
        string text;
        bool shift = true;
        public override bool PausesClock => true;

        static readonly string[] Rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL'", "ZXCVBNM.&-" };

        public TextEntryScene(string prompt, string initial, int maxLen, Action<string> onDone, Func<string> randomizer = null)
        {
            this.prompt = prompt; text = initial ?? ""; this.maxLen = maxLen; this.onDone = onDone; this.randomizer = randomizer;
            shift = text.Length == 0;
        }

        public static string RandomName(Rng r)
        {
            string[] names = { "Alex", "Sam", "Jamie", "Robin", "Charlie", "Morgan", "Riley", "Casey", "Avery", "Quinn", "Rowan", "Skyler", "Dakota", "Emerson" };
            return r.Pick(names);
        }

        void Type(char c)
        {
            if (text.Length >= maxLen) return;
            if (char.IsLetter(c)) c = shift ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);
            text += c;
            shift = c == ' ';
        }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            Backgrounds.TitleBackdrop(fb, G.Time);
            fb.FillBlend(0, 0, Game.W, Game.H, Pal.Ink, 150);
            Txt.Center(fb, prompt, Game.W / 2, 22, Pal.Gold, null, 2);
            var box = new RectI(Game.W / 2 - 110, 50, 220, 22);
            ui.Panel(box, PanelStyle.Darker);
            string shown = text + ((int)(G.Time * 2) % 2 == 0 ? "_" : " ");
            Txt.Draw(fb, shown, box.X + 8, box.Y + 4, Pal.White, null, 1);

            // physical keyboard
            foreach (char c in ui.In.Text) if (c >= ' ' && c < 127) { if (text.Length < maxLen) text += c; }
            if (ui.In.Backspace && text.Length > 0) text = text.Substring(0, text.Length - 1);
            if (ui.In.Enter && text.Trim().Length > 0) { Finish(); return; }

            int kw = 30, kh = 22, gap = 3;
            int y = 82;
            foreach (var row in Rows)
            {
                int rw = row.Length * (kw + gap) - gap;
                int x = (Game.W - rw) / 2;
                foreach (char c in row)
                {
                    string label = char.IsLetter(c) ? (shift ? c.ToString() : char.ToLowerInvariant(c).ToString()) : c.ToString();
                    if (ui.Button(new RectI(x, y, kw, kh), label, Btn.Normal)) Type(c);
                    x += kw + gap;
                }
                y += kh + gap;
            }
            int bx = Game.W / 2 - 200;
            if (ui.Button(new RectI(bx, y, 60, kh), shift ? "abc" : "ABC", Btn.Normal)) shift = !shift;
            if (ui.Button(new RectI(bx + 64, y, 150, kh), "space", Btn.Normal)) Type(' ');
            if (ui.Button(new RectI(bx + 218, y, 60, kh), "del", Btn.Danger) && text.Length > 0) text = text.Substring(0, text.Length - 1);
            if (randomizer != null && ui.Button(new RectI(bx + 282, y, 50, kh), "?", Btn.Normal)) { text = randomizer(); shift = false; }
            if (ui.Button(new RectI(bx + 336, y, 64, kh), "Done", Btn.Primary, text.Trim().Length > 0)) Finish();
        }

        void Finish()
        {
            string t = text.Trim();
            G.Pop();
            onDone?.Invoke(t);
        }
    }

    /// <summary>Pause / settings menu.</summary>
    public sealed class MenuScene : Scene
    {
        readonly bool fromTitle;
        public override bool IsOverlay => true;
        public override bool PausesClock => true;
        public MenuScene(bool fromTitle = false) { this.fromTitle = fromTitle; }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            fb.FillBlend(0, 0, Game.W, Game.H, Pal.Ink, 160);
            var r = new RectI(Game.W / 2 - 100, 30, 200, fromTitle ? 130 : 210);
            ui.Panel(r, PanelStyle.Dark);
            Txt.Center(fb, fromTitle ? "SETTINGS" : "PAUSED", r.CenterX, r.Y + 8, Pal.Gold);
            int y = r.Y + 24;
            var s = G.Settings;
            if (ui.Button(new RectI(r.X + 10, y, 180, 16), "Sound effects: " + (s.Sound ? "ON" : "OFF"))) { s.Sound = !s.Sound; G.SaveSettings(); }
            y += 20;
            if (ui.Button(new RectI(r.X + 10, y, s.Music ? 126 : 180, 16), "Music: " + (s.Music ? "ON" : "OFF"))) { s.Music = !s.Music; G.Platform.SetMusic(s.Music); G.SaveSettings(); }
            if (s.Music && ui.Button(new RectI(r.X + 140, y, 50, 16), "Next", Btn.Normal, true, null, null, "menu:nexttrack")) G.Platform.NextTrack();
            y += 18;
            if (s.Music) Txt.Center(fb, Txt.Fit("\u266a " + (G.Platform.NowPlaying ?? "Tuning in...").ToUpperInvariant(), 180, Fonts.Small), r.CenterX, y, Pal.Cyan, Fonts.Small);
            y += 10;
            string[] sp = { "Slow", "Normal", "Instant" };
            if (ui.Button(new RectI(r.X + 10, y, 180, 16), "Text speed: " + sp[s.TextSpeed])) { s.TextSpeed = (s.TextSpeed + 1) % 3; G.SaveSettings(); }
            y += 24;
            if (!fromTitle)
            {
                if (ui.Button(new RectI(r.X + 10, y, 180, 16), "Save game", Btn.Blue)) { G.Save(); W.Notify("Game saved to slot " + (G.Slot + 1) + ".", Pal.Lime, Sfx.Notify); }
                y += 20;
                if (ui.Button(new RectI(r.X + 10, y, 180, 16), "How to play")) G.Push(new HelpScene());
                y += 20;
                if (ui.Button(new RectI(r.X + 10, y, 180, 16), "Save & quit to title", Btn.Danger))
                {
                    G.QuitToTitle();
                    return;
                }
                y += 24;
            }
            if (ui.Button(new RectI(r.X + 10, r.Bottom - 22, 180, 16), "Resume", Btn.Primary)) G.Pop();
        }
    }

    public sealed class HelpScene : Scene
    {
        public override bool IsOverlay => true;
        public override bool PausesClock => true;
        readonly ScrollState scroll = new ScrollState();

        const string Text =
            "GOAL: Grow your net worth, build friendships and, one day, take your own company public.\n\n" +
            "TIME: The clock runs while you play. Use the speed buttons at the top to pause or fast-forward. The market is open 9:30-16:00 on weekdays.\n\n" +
            "TRADING: Your home computer has every site you need (TickerTrade, The Ledger, Chat...). The phone has the same apps plus your bank, but each phone order costs 1% battery. Limit and stop orders keep working while you are out.\n\n" +
            "PHONE: Charge it at home or at your office, buy a quick charge at The Daily Grind, or carry a power bank. A dead phone can't trade, text or get notifications.\n\n" +
            "NEWS: Companies file IPOs, merge, get caught in scandals and ride booms. Read The Ledger, and request IPO shares on TickerTrade before listing day.\n\n" +
            "OWNERSHIP: Owning 1% of a company gets the CEO's attention. 5% makes you a major shareholder (ask for briefings at the Tower). 10% lets you decide board votes.\n\n" +
            "PEOPLE: Tap people to talk (once a day builds friendship), give gifts (once a week), or ask for tips. Stars mark story moments.\n\n" +
            "YOUR COMPANY: Register one at Harbor Bank. Hire strangers from the job board or recruit friends. Launch products, grow revenue and reach the IPO checklist.\n\n" +
            "TRAVEL: Use the MAP to visit places. Travel takes time. Places have opening hours.";

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            fb.FillBlend(0, 0, Game.W, Game.H, Pal.Ink, 170);
            var r = new RectI(40, 24, 400, 222);
            ui.Panel(r, PanelStyle.Dark);
            Txt.Draw(fb, "HOW TO PLAY", r.X + 10, r.Y + 8, Pal.Gold);
            var view = new RectI(r.X + 8, r.Y + 22, r.W - 16, r.H - 48);
            var lines = Fonts.Main.Wrap(Text, view.W - 8);
            int off = ui.BeginScroll(view, scroll, lines.Count * 10, dt);
            for (int i = 0; i < lines.Count; i++) Txt.Draw(fb, lines[i], view.X + 2, view.Y + i * 10 - off, Pal.White);
            ui.EndScroll(view, scroll);
            if (ui.Button(new RectI(r.Right - 90, r.Bottom - 22, 80, 16), "Close", Btn.Primary)) G.Pop();
        }
    }

    public sealed class ChapterCardScene : Scene
    {
        readonly int chapter;
        float t;
        public override bool PausesClock => true;
        public ChapterCardScene(int ch) { chapter = ch; }

        public override void Enter() { G.PlaySfx(Sfx.Fanfare); }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            fb.Clear(Pal.Ink);
            for (int i = 0; i < 40; i++) fb.Set((i * 97 + (int)(t * 10)) % Game.W, (i * 53) % Game.H, Pal.Slate);
            var ch = Story.Chapters[Math.Min(chapter, Story.Chapters.Count - 1)];
            string head = chapter >= 5 ? "EPILOGUE" : "CHAPTER " + chapter;
            Txt.Center(fb, head, Game.W / 2, 50, Pal.Steel, null, 2);
            Txt.Center(fb, ch.Title.ToUpperInvariant(), Game.W / 2, 74, Pal.Gold, null, 3);
            Txt.Center(fb, ch.Blurb, Game.W / 2, 108, Pal.Silver);
            int y = 132;
            if (ch.Goals.Count > 0)
            {
                Txt.Center(fb, "GOALS", Game.W / 2, y, Pal.White);
                y += 14;
                foreach (var gl in ch.Goals)
                {
                    string s = "★ " + gl.Text + "   (+" + Fmt.MoneyShort(gl.Reward) + ")";
                    Txt.Center(fb, s, Game.W / 2, y, Pal.Yellow);
                    y += 12;
                }
            }
            if (t > 0.8f)
            {
                Txt.Center(fb, "tap to continue", Game.W / 2, Game.H - 24, (int)(t * 2) % 2 == 0 ? Pal.Gray : Pal.Steel);
                if (ui.Area(new RectI(0, 0, Game.W, Game.H), false, "card:continue")) G.Pop();
            }
        }

        public override bool OnBack() { if (t > 0.8f) G.Pop(); return true; }
    }

    /// <summary>Animated travel between locations. The clock advances by the travel time.</summary>
    public sealed class TravelScene : Scene
    {
        readonly string from, to;
        readonly int minutes;
        float t;
        public override bool PausesClock => true;

        public TravelScene(string from, string to, int minutes) { this.from = from; this.to = to; this.minutes = minutes; }

        public override void Enter()
        {
            G.PlaySfx(Sfx.Travel);
            W.Advance(minutes);
            W.Location = to;
        }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            Backgrounds.TravelStrip(fb, t, W.Hour());
            var dest = Locations.Get(to);
            // a dark plate keeps the text readable on bright daytime skies
            string title = "Heading to " + dest.Name + "...";
            string sub = Cal.Duration(minutes) + " trip  -  arriving " + Cal.TimeStr(W.MinuteOfDay);
            int pw = Math.Max(Txt.Width(title) * 2, Txt.Width(sub)) + 28;
            var plate = new RectI(Game.W / 2 - pw / 2, 32, pw, 48);
            fb.FillBlend(plate.X, plate.Y, plate.W, plate.H, Pal.Ink, 215);
            fb.RoundBox(plate.X, plate.Y, plate.W, plate.H, Pal.Slate);
            fb.Fill(plate.X + 1, plate.Y + 1, 3, plate.H - 2, dest.Color);
            Txt.Shadow(fb, title, Game.W / 2 - Txt.Width(title), 40, Pal.White, Pal.Ink, null, 2);
            Txt.Center(fb, sub, Game.W / 2, 64, Pal.Gold);
            if (t > 1.1f || (t > 0.25f && ui.In.Released))
            {
                G.SwitchTo(G.SceneForLocation(to));
            }
        }

        public override bool OnBack() => true;
    }

    /// <summary>The year-end annual report.</summary>
    public sealed class ReportScene : Scene
    {
        public override bool PausesClock => true;
        float t;

        public override void Enter() { G.PlaySfx(Sfx.Fanfare); }

        public static string Rank(double nw)
        {
            if (nw >= 10000000) return "Market Legend";
            if (nw >= 2000000) return "Mogul";
            if (nw >= 1000000) return "Millionaire";
            if (nw >= 250000) return "Rising Star";
            if (nw >= 50000) return "Steady Hand";
            if (nw >= 10000) return "Survivor";
            return "Hard Lessons";
        }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            fb.Clear(Pal.Navy);
            var r = new RectI(20, 10, 440, 250);
            ui.Panel(r, PanelStyle.Paper);
            Txt.Center(fb, "ANNUAL REPORT", r.CenterX, r.Y + 8, Pal.DarkBrown, null, 2);
            Txt.Center(fb, "Your first year in Ticker Town", r.CenterX, r.Y + 28, Pal.Brown);
            double nw = W.NetWorth();
            int x = r.X + 16, y = r.Y + 46;
            uint ink = Pal.Ink;
            Txt.Draw(fb, "Net worth:", x, y, ink); Txt.Right(fb, Fmt.Money(nw), x + 200, y, Pal.Forest); y += 12;
            Txt.Draw(fb, "Return on $10,000:", x, y, ink); Txt.Right(fb, Fmt.Pct(nw / 10000 - 1, true, 0), x + 200, y, nw >= 10000 ? Pal.Forest : Pal.DarkRed); y += 12;
            Txt.Draw(fb, "Trades made:", x, y, ink); Txt.Right(fb, Fmt.Int(W.TradeCount), x + 200, y, ink); y += 12;
            Txt.Draw(fb, "Realized P/L:", x, y, ink); Txt.Right(fb, Fmt.Money(W.RealizedPnl), x + 200, y, W.RealizedPnl >= 0 ? Pal.Forest : Pal.DarkRed); y += 12;
            Txt.Draw(fb, "Dividends:", x, y, ink); Txt.Right(fb, Fmt.Money(W.Dividends), x + 200, y, ink); y += 12;
            Txt.Draw(fb, "Goals completed:", x, y, ink); Txt.Right(fb, W.GoalsDone.Count + " / 16", x + 200, y, ink); y += 16;
            if (W.Company != null)
            {
                var c = W.Company;
                Txt.Draw(fb, c.Name + (c.Listed ? " (" + c.Ticker + ")" : ""), x, y, Pal.DarkBrown); y += 11;
                string st = c.Bankrupt ? "Bankrupt" : c.Listed ? "Public company" : "Private company";
                Txt.Draw(fb, st + ", " + c.Staff.Count + " staff, value " + Fmt.MoneyShort(c.Listed && W.Market.Get(c.Ticker) != null ? W.Market.Get(c.Ticker).MarketCap : c.Valuation), x, y, ink); y += 12;
            }
            else { Txt.Draw(fb, "You never started a company.", x, y, Pal.Brown); y += 12; }

            int rx = r.X + 240, ry = r.Y + 46;
            Txt.Draw(fb, "Relationships", rx, ry, Pal.DarkBrown); ry += 12;
            var list = new List<CharacterDef>(Characters.All);
            list.Sort((a, b) => W.Rel(b.Id).CompareTo(W.Rel(a.Id)));
            int shown = 0;
            foreach (var c in list)
            {
                if (!W.Met(c.Id) || shown >= 8) continue;
                Txt.Draw(fb, c.Short, rx, ry, ink);
                Txt.Draw(fb, Rel.TierName(W.Rel(c.Id)), rx + 52, ry, Pal.Brown);
                ry += 11; shown++;
            }
            if (shown == 0) Txt.Draw(fb, "You kept to yourself.", rx, ry, Pal.Brown);

            Txt.Center(fb, "Title earned: " + Rank(nw).ToUpperInvariant(), r.CenterX, r.Bottom - 46, Pal.Rust, null, 2);
            if (t > 1 && ui.Button(new RectI(r.CenterX - 90, r.Bottom - 22, 180, 16), "Continue into the open market", Btn.Primary))
            {
                W.SetFlag("report_seen");
                G.Pop();
            }
        }

        public override bool OnBack() => true;
    }
}
