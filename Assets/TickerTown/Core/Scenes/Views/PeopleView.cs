using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Friendbook: contacts you've met, how close you are, and where to find them.</summary>
    public sealed class PeopleView : AppView
    {
        public override string Id => "people";
        public override string Name => "Friendbook";
        public override string ShortName => "Friends";
        public override string Url => "friendbook.tt/" + (contact ?? "friends");
        public override Sprite Icon => Icons.Person;
        public override uint Color => Pal.Blue;

        string contact;
        readonly ScrollState scroll = new ScrollState(), profScroll = new ScrollState();

        public override void OnOpen(string arg)
        {
            if (arg != null && W.Met(arg)) { contact = arg; profScroll.Reset(); }
        }

        public override bool Back()
        {
            if (contact != null && Compact) { contact = null; return true; }
            return false;
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Ink);
            if (Compact)
            {
                if (contact == null) Contacts(ui, r, dt);
                else Profile(ui, r, dt);
                return;
            }
            var left = new RectI(r.X, r.Y, 170, r.H);
            Contacts(ui, left, dt);
            fb.VLine(left.Right, r.Y, r.H, Pal.Slate);
            var right = new RectI(left.Right + 1, r.Y, r.W - left.W - 1, r.H);
            if (contact == null)
            {
                fb.Fill(right, Pal.Hex(0x12101c));
                Txt.Center(fb, "Pick someone to see their profile.", right.CenterX, right.CenterY - 4, Pal.Gray);
            }
            else Profile(ui, right, dt);
        }

        void Contacts(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Navy);
            var list = new List<CharacterDef>();
            foreach (var c in Characters.All) if (W.Met(c.Id)) list.Add(c);
            List(ui, r, scroll, list.Count, 24, dt, (i, row) =>
            {
                var c = list[i];
                bool sel = c.Id == contact && !Compact;
                fb.Fill(row, sel ? Pal.Slate : (i % 2 == 0 ? Pal.Navy : Pal.Hex(0x222741)));
                if (sel) fb.VLine(row.X, row.Y, row.H, Pal.Gold);
                fb.Fill(row.X + 2, row.Y + 2, 19, 19, c.Look.Bg);
                fb.Draw(Bodies.Head(c.Look), row.X + 6, row.Y + 6);
                Txt.Draw(fb, c.Short, row.X + 25, row.Y + 2, Pal.White);
                ui.Hearts(row.X + 25, row.Y + 13, W.Rel(c.Id));
                string where = W.WhereIs(c.Id);
                if (where != null) Txt.Right(fb, Txt.Fit(Locations.Get(where).Name.ToUpperInvariant(), row.W - 74, Fonts.Small), row.Right - 3, row.Y + 4, Pal.Cyan, Fonts.Small);
                if (W.IsHired(c.Id)) Txt.Right(fb, "EMPLOYEE", row.Right - 3, row.Y + 14, Pal.Gold, Fonts.Small);
            }, i => { contact = list[i].Id; profScroll.Reset(); }, "contact");
            if (list.Count == 0) Empty(fb, r, "You haven't met anyone yet. Get out there!");
        }

        void Profile(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            var c = Characters.Get(contact);
            if (c == null) { contact = null; return; }
            int rel = W.Rel(c.Id);
            int barH = 18;
            var view = new RectI(r.X, r.Y, r.W, r.H - barH);
            int w = r.W - 10;
            var bio = Fonts.Small.Wrap(c.Bio, w);
            int contentH = 50 + bio.Count * 6 + 30 + c.Schedule.Count * 7 + 20;
            int off = ui.BeginScroll(view, profScroll, contentH, dt);
            int x = r.X + 4, y = r.Y + 3 - off;
            fb.Fill(x, y, 40, 40, c.Look.Bg);
            fb.Draw(Portraits.Get(c.Look, rel >= 35 ? Expr.Happy : Expr.Neutral), x, y);
            Txt.Draw(fb, Txt.Fit(c.Name, r.W - 52), x + 44, y + 1, Pal.White);
            Txt.Wrapped(fb, c.Title, x + 44, y + 11, r.W - 52, Pal.Silver, Fonts.Small, 2);
            ui.Hearts(x + 44, y + 24, rel);
            Txt.Draw(fb, Rel.TierName(rel).ToUpperInvariant() + " (" + rel + ")", x + 44, y + 33, Pal.Pink, Fonts.Small);
            y += 46;
            foreach (var l in bio) { Txt.Draw(fb, l, x, y, Pal.White, Fonts.Small); y += 6; }
            y += 4;
            string likes = rel >= Rel.TierMin[1] ? "LOVES: " + string.Join(", ", NameList(c.Loves)) : "LOVES: ???";
            y += Txt.Wrapped(fb, likes.ToUpperInvariant(), x, y, w, Pal.Salmon, Fonts.Small, 3) + 2;
            string lk = rel >= Rel.TierMin[2] ? "LIKES: " + string.Join(", ", NameList(c.Likes)) + "  DISLIKES: " + string.Join(", ", NameList(c.Dislikes)) : "GET CLOSER TO LEARN MORE";
            y += Txt.Wrapped(fb, lk.ToUpperInvariant(), x, y, w, Pal.Gray, Fonts.Small, 3) + 4;
            Txt.Draw(fb, "USUALLY FOUND:", x, y, Pal.Gold, Fonts.Small); y += 7;
            foreach (var s in c.Schedule)
            {
                string line = DaysStr(s.Days) + " " + Cal.HourStr(s.From) + "-" + Cal.HourStr(s.To % 24) + " " + Locations.Get(s.Loc).Name;
                Txt.Draw(fb, Txt.Fit(line.ToUpperInvariant(), w, Fonts.Small), x, y, Pal.Cyan, Fonts.Small);
                y += 7;
            }
            ui.EndScroll(view, profScroll);

            // actions
            int by = r.Bottom - barH + 2;
            fb.Fill(r.X, by - 2, r.W, barH, Pal.Navy);
            int bx = r.X + 3;
            if (Compact)
            {
                if (ui.Button(new RectI(bx, by, 40, 14), "BACK", Btn.Normal, true, null, Fonts.Small, "profile:back")) { contact = null; return; }
                bx += 44;
            }
            if (ui.Button(new RectI(bx, by, 60, 14), "MESSAGE", Btn.Primary, true, Icons.Mail, Fonts.Small, "profile:message")) Host?.Open("messages", c.Id);
            bx += 64;
            string ceoOf = null;
            foreach (var s in W.Market.Stocks) if (!s.Delisted && s.CeoChar == c.Id) { ceoOf = s.Ticker; break; }
            if (ceoOf != null && ui.Button(new RectI(bx, by, 50, 14), ceoOf, Btn.Blue, true, Icons.Chart, Fonts.Small, "profile:stock")) Host?.Open("trade", ceoOf);
        }

        static IEnumerable<string> NameList(string[] ids) { foreach (var i in ids) yield return Items.Get(i)?.Name ?? i; }

        static string DaysStr(int mask)
        {
            if (mask == ScheduleSlot.Weekdays) return "Mon-Fri";
            if (mask == ScheduleSlot.Weekend) return "Sat-Sun";
            if (mask == ScheduleSlot.All) return "Daily";
            string[] n = { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };
            var parts = new List<string>();
            for (int i = 0; i < 7; i++) if ((mask & (1 << i)) != 0) parts.Add(n[i]);
            return string.Join("/", parts);
        }
    }
}
