using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Minor speakers who appear in scripts but aren't full characters.</summary>
    public static class Extras
    {
        public static readonly Dictionary<string, KeyValuePair<string, Look>> All = new Dictionary<string, KeyValuePair<string, Look>>
        {
            { "agent", new KeyValuePair<string, Look>("Agent Kerr", new Look { Skin = 2, Hair = HairStyle.Buzz, HairColor = 0, Face = 2, Eyes = 2, Glasses = 3, Outfit = Outfit.Suit, Cloth = Pal.Ink, Cloth2 = Pal.Slate, Bg = Pal.Slate }) },
            { "mc", new KeyValuePair<string, Look>("Gala Host", new Look { Skin = 1, Hair = HairStyle.Slick, HairColor = 2, Face = 0, Eyes = 0, Outfit = Outfit.Suit, Cloth = Pal.Plum, Cloth2 = Pal.Gold, Bg = Pal.Plum }) },
            { "receptionist", new KeyValuePair<string, Look>("Receptionist", new Look { Skin = 4, Hair = HairStyle.Bun, HairColor = 4, Face = 1, Eyes = 1, Outfit = Outfit.Blazer, Cloth = Pal.DeepBlue, Cloth2 = Pal.White, Accessory = Accessory.Earrings, Bg = Pal.DeepBlue }) },
            { "clerk", new KeyValuePair<string, Look>("IPO Desk Clerk", new Look { Skin = 3, Hair = HairStyle.Short, HairColor = 0, Face = 0, Eyes = 0, Glasses = 2, Outfit = Outfit.Vest, Cloth = Pal.Forest, Cloth2 = Pal.Gold, Bg = Pal.Forest }) },
            { "vendor", new KeyValuePair<string, Look>("Vendor", new Look { Skin = 1, Hair = HairStyle.Curly, HairColor = 1, Face = 0, Eyes = 0, Outfit = Outfit.Apron, Cloth = Pal.Green, Cloth2 = Pal.Beige, Bg = Pal.Forest }) },
        };
    }

    public struct DLine
    {
        public string Speaker, Text;
        public Expr Expr;
        public DLine(string spk, string text, Expr e = Expr.Neutral) { Speaker = spk; Text = text; Expr = e; }
    }

    /// <summary>Visual-novel style dialogue overlay with portraits, typewriter text and choices.</summary>
    public sealed class DialogueScene : Scene
    {
        DialogueRunner runner;
        readonly List<DLine> simple;
        int simpleIdx;
        readonly Action onDone;
        readonly string startNode;
        float shown;         // characters revealed
        string lastSpeaker, lastText;
        Expr lastExpr;
        float t;
        float blipAcc;

        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        public DialogueScene(string node, Action onDone = null) { startNode = node; this.onDone = onDone; }
        public DialogueScene(List<DLine> lines, Action onDone = null) { simple = lines; this.onDone = onDone; }
        public DialogueScene(string speaker, string text, Expr e = Expr.Neutral, Action onDone = null)
        {
            simple = new List<DLine> { new DLine(speaker, text, e) };
            this.onDone = onDone;
        }

        public override void Enter()
        {
            if (simple == null)
            {
                runner = new DialogueRunner(W, World.Dialogue, startNode);
                if (runner.Done && runner.CurrentLine == null) { Finish(); return; }
                Capture();
            }
            else if (simple.Count > 0)
            {
                lastSpeaker = simple[0].Speaker; lastText = W.Interp(simple[0].Text); lastExpr = simple[0].Expr;
            }
            shown = 0;
        }

        void Capture()
        {
            if (runner.CurrentLine != null)
            {
                lastSpeaker = runner.CurrentLine.Speaker;
                lastText = W.Interp(runner.CurrentLine.Text);
                lastExpr = runner.CurrentLine.Expr;
                shown = 0;
            }
        }

        bool finished;
        void Finish()
        {
            if (finished) return;
            finished = true;
            if (G.Top == this) G.Pop();
            onDone?.Invoke();
        }

        float CharsPerSecond => G.Settings.TextSpeed == 0 ? 30 : G.Settings.TextSpeed == 1 ? 70 : 10000;

        public override bool OnBack() { Next(); return true; }

        void Next()
        {
            if (lastText != null && shown < lastText.Length) { shown = lastText.Length; return; }
            if (simple != null)
            {
                simpleIdx++;
                if (simpleIdx >= simple.Count) { Finish(); return; }
                lastSpeaker = simple[simpleIdx].Speaker; lastText = W.Interp(simple[simpleIdx].Text); lastExpr = simple[simpleIdx].Expr; shown = 0;
                return;
            }
            if (runner.CurrentChoices != null) return;
            runner.Advance();
            if (runner.Done) { Finish(); return; }
            Capture();
        }

        public static void SpeakerInfo(World w, string spk, out string name, out Look look)
        {
            look = null; name = null;
            if (spk == "you") { name = w.PlayerName; return; }
            if (spk == "narr") return;
            var c = Characters.Get(spk);
            if (c != null) { name = c.Name; look = c.Look; return; }
            if (Extras.All.TryGetValue(spk, out var kv)) { name = kv.Key; look = kv.Value; return; }
            name = spk;
        }

        public override void Frame(Ui ui, float dt)
        {
            if (finished) return;
            t += dt;
            var fb = ui.Fb;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 90);

            if (lastText != null && shown < lastText.Length)
            {
                float before = shown;
                shown = Math.Min(lastText.Length, shown + dt * CharsPerSecond);
                blipAcc += shown - before;
                if (blipAcc > 6 && G.Settings.TextSpeed < 2) { blipAcc = 0; G.PlaySfx(Sfx.Blip); }
            }

            SpeakerInfo(W, lastSpeaker, out string name, out Look look);
            bool narr = lastSpeaker == "narr";
            var box = new RectI(6, 196, Game.W - 12, 70);
            if (narr)
            {
                ui.Panel(box, PanelStyle.Glass);
            }
            else
            {
                ui.Panel(box, PanelStyle.Paper);
                if (look != null)
                {
                    var pr = new RectI(10, 108, 84, 84);
                    fb.RoundFill(pr.X, pr.Y, pr.W, pr.H, Pal.Ink);
                    fb.Fill(pr.X + 2, pr.Y + 2, 80, 80, look.Bg);
                    fb.DrawScaled(Portraits.Get(look, lastExpr), pr.X + 2, pr.Y + 2, 2);
                }
                if (name != null)
                {
                    int nx = look != null ? 98 : 14;
                    int nw = Txt.Width(name) + 12;
                    fb.RoundFill(nx, 184, nw, 14, Pal.DarkBrown);
                    Txt.Draw(fb, name, nx + 6, 187, Pal.Beige);
                }
            }
            if (lastText != null)
            {
                int tx = narr ? box.X + 12 : box.X + 10;
                int tw = box.W - 22;
                string vis = lastText.Substring(0, (int)Math.Min(lastText.Length, shown));
                var lines = Fonts.Main.Wrap(lastText, tw);
                int left = vis.Length;
                for (int i = 0; i < lines.Count && i < 6; i++)
                {
                    string ln = lines[i];
                    string part = left >= ln.Length ? ln : ln.Substring(0, Math.Max(0, left));
                    left -= ln.Length + 1;
                    Txt.Draw(fb, part, tx, box.Y + 8 + i * 10, narr ? Pal.Silver : Pal.Ink);
                    if (left < 0) break;
                }
            }

            var choices = runner?.CurrentChoices;
            bool typing = lastText != null && shown < lastText.Length;
            if (choices != null && !typing)
            {
                int cw = 300, ch = 17, gap = 3;
                int cy = box.Y - 6 - choices.Count * (ch + gap);
                for (int i = 0; i < choices.Count; i++)
                {
                    var r = new RectI(Game.W - cw - 10, cy + i * (ch + gap), cw, ch);
                    if (ui.Button(r, Txt.Fit(W.Interp(choices[i].Text), cw - 12), Btn.Blue))
                    {
                        runner.Choose(i);
                        if (runner.Done) { Finish(); return; }
                        Capture();
                        return;
                    }
                }
            }
            else
            {
                if (!typing && (int)(t * 3) % 2 == 0) fb.Draw(Icons.Down, box.Right - 12, box.Bottom - 8);
                if (ui.Area(new RectI(0, Hud.Height, Game.W, Game.H - Hud.Height), false, "dialogue:next")) Next();
                if (ui.In.Enter) Next();
            }
        }
    }

    /// <summary>The interaction menu when tapping a person in a location.</summary>
    public sealed class CharacterMenuScene : Scene
    {
        readonly string id;
        readonly string loc;
        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        public CharacterMenuScene(string id, string loc) { this.id = id; this.loc = loc; }

        bool Gated()
        {
            var def = Characters.Get(id);
            return loc == "tower" && def.Company != null && !W.Met(id) && W.Ownership(def.Company) < 0.01;
        }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            var def = Characters.Get(id);
            var st = W.Chars[id];
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 120);
            var r = new RectI(Game.W / 2 - 130, 32, 260, 220);
            ui.Panel(r, PanelStyle.Dark);
            fb.Fill(r.X + 8, r.Y + 8, 40, 40, def.Look.Bg);
            fb.Draw(Portraits.Get(def.Look, st.Rel >= 35 ? Expr.Happy : Expr.Neutral), r.X + 8, r.Y + 8);
            fb.Box(r.X + 7, r.Y + 7, 42, 42, Pal.Ink);
            bool met = st.Met;
            Txt.Draw(fb, met ? def.Name : "???", r.X + 56, r.Y + 9, Pal.White);
            Txt.Draw(fb, met ? def.Title : "A stranger", r.X + 56, r.Y + 20, Pal.Silver);
            if (met)
            {
                ui.Hearts(r.X + 56, r.Y + 33, st.Rel);
                Txt.Draw(fb, Rel.TierName(st.Rel).ToUpperInvariant(), r.X + 100, r.Y + 33, Pal.Pink, Fonts.Small);
                if (def.Company != null)
                {
                    double own = W.Ownership(def.Company);
                    if (own > 0) Txt.Draw(fb, "YOU OWN " + Fmt.Pct(own, false, 2) + " OF " + def.Company, r.X + 100, r.Y + 41, Pal.Gold, Fonts.Small);
                }
            }

            int y = r.Y + 56;
            int bw = r.W - 16;
            var bx = r.X + 8;
            if (!met)
            {
                if (Gated())
                {
                    Txt.Wrapped(fb, "Receptionist: \"" + def.Short + " only meets shareholders of record (1%+) or people they already know.\"", bx, y, bw, Pal.Silver);
                    y += 34;
                }
                else if (ui.Button(new RectI(bx, y, bw, 18), "Introduce yourself", Btn.Primary))
                {
                    W.SetMet(id);
                    st.LastTalkDay = W.Day;
                    G.Pop();
                    G.Push(new DialogueScene(id + "_meet", () => W.Advance(15)));
                    return;
                }
                y += 22;
            }
            else
            {
                var ev = W.TalkEvent(id);
                if (ev != null)
                {
                    if (ui.Button(new RectI(bx, y, bw, 18), "★ " + ev.Label, Btn.Gold))
                    {
                        W.MarkDone(ev.Id);
                        if (st.LastTalkDay != W.Day) { st.LastTalkDay = W.Day; W.AddRel(id, 2, true); }
                        G.Pop();
                        G.Push(new DialogueScene(ev.Node, () => W.Advance(30)));
                        return;
                    }
                    y += 21;
                }
                if (ui.Button(new RectI(bx, y, bw, 16), W.TalkedToday(id) ? "Chat (already talked today)" : "Chat", Btn.Normal))
                {
                    string line = W.SmallTalk(id);
                    G.Pop();
                    G.Push(new DialogueScene(id, line, st.Rel >= 35 ? Expr.Happy : Expr.Neutral));
                    return;
                }
                y += 19;
                int giftCount = 0; foreach (var kv in W.Items) giftCount += kv.Value;
                bool canGift = W.CanGift(id) && giftCount > 0;
                string giftLabel = giftCount == 0 ? "Give a gift (you have none)" : !W.CanGift(id) ? "Give a gift (once a week)" : "Give a gift";
                if (ui.Button(new RectI(bx, y, bw, 16), giftLabel, Btn.Normal, canGift)) { G.Push(new GiftPickerScene(id)); return; }
                y += 19;
                if (def.GivesTips)
                {
                    bool can = W.CanTip(id);
                    string lbl = W.Rel(id) < Rel.TierMin[1] ? "Ask for a tip (need Acquaintance)" : can ? "Ask for a market tip" : "Ask for a tip (tomorrow)";
                    if (ui.Button(new RectI(bx, y, bw, 16), lbl, Btn.Normal, can))
                    {
                        string tip = W.Tip(id);
                        G.Pop();
                        G.Push(new DialogueScene(id, tip, Expr.Smug));
                        return;
                    }
                    y += 19;
                }
                if (def.Company != null && W.Ownership(def.Company) >= 0.05)
                {
                    bool can = W.Chars[id].LastMeetDay < 0 || Cal.Quarter(W.Chars[id].LastMeetDay) != Cal.Quarter(W.Day) || W.Day - W.Chars[id].LastMeetDay > 80;
                    if (ui.Button(new RectI(bx, y, bw, 16), can ? "Shareholder briefing" : "Briefing (next quarter)", Btn.Blue, can))
                    {
                        W.Chars[id].LastMeetDay = W.Day;
                        string line = Briefing(W, def.Company);
                        W.Advance(30);
                        G.Pop();
                        G.Push(new DialogueScene(id, line, Expr.Neutral));
                        return;
                    }
                    y += 19;
                }
                if (def.Hire != null && W.Company != null && !W.IsHired(id))
                {
                    bool can = W.CanRecruit(id);
                    string why = W.Company.Staff.Count >= W.Company.Capacity ? " (office full)" : can ? "" : " (not ready)";
                    if (ui.Button(new RectI(bx, y, bw, 16), "Recruit to " + Txt.Fit(W.Company.Name, 110) + why, Btn.Primary, can))
                    {
                        G.Pop();
                        G.Push(new OfferScene(id));
                        return;
                    }
                    y += 19;
                }
                if (W.CanPitch(id))
                {
                    if (ui.Button(new RectI(bx, y, bw, 16), "Pitch your company for investment", Btn.Gold))
                    {
                        G.Pop();
                        G.Push(new PitchScene(id));
                        return;
                    }
                    y += 19;
                }
            }
            if (ui.Button(new RectI(bx, r.Bottom - 22, bw, 16), "Leave", Btn.Ghost)) G.Pop();
        }

        public static string Briefing(World w, string ticker)
        {
            var s = w.Market.Get(ticker);
            if (s == null) return "There's nothing to report.";
            bool soon = s.NextEarningsDay >= w.Day;
            if (soon)
            {
                string q = s.QuarterBias > 0.03 ? "well ahead of plan" : s.QuarterBias > 0 ? "slightly ahead of plan" : s.QuarterBias > -0.03 ? "a little behind plan" : "badly behind plan";
                return "Between us, this quarter is tracking " + q + ". Results come out " + Cal.ShortDate(s.NextEarningsDay) + ".";
            }
            double gap = Math.Log(s.Fair / s.Price);
            return gap > 0.1 ? "Honestly? I think the market is undervaluing us right now." : gap < -0.1 ? "I'll be candid: our share price has run ahead of the business." : "The share price looks about right to me. Steady as she goes.";
        }
    }

    public sealed class GiftPickerScene : Scene
    {
        readonly string id;
        public override bool IsOverlay => true;
        public override bool PausesClock => true;
        public GiftPickerScene(string id) { this.id = id; }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            var r = new RectI(Game.W / 2 - 110, 50, 220, 30 + W.Items.Count * 19 + 24);
            ui.Panel(r, PanelStyle.Dark);
            Txt.Draw(fb, "Give which gift?", r.X + 8, r.Y + 8, Pal.Gold);
            int y = r.Y + 24;
            foreach (var kv in new List<KeyValuePair<string, int>>(W.Items))
            {
                var it = Items.Get(kv.Key);
                if (ui.Button(new RectI(r.X + 8, y, r.W - 16, 16), it.Name + "  x" + kv.Value))
                {
                    string line = W.GiftReaction(id, kv.Key, out int delta);
                    G.Pop(); G.Pop();
                    G.Push(new DialogueScene(id, line, delta >= 5 ? Expr.Happy : delta < 0 ? Expr.Sad : Expr.Neutral));
                    return;
                }
                y += 19;
            }
            if (ui.Button(new RectI(r.X + 8, r.Bottom - 22, r.W - 16, 16), "Cancel", Btn.Ghost)) G.Pop();
        }
    }
}
