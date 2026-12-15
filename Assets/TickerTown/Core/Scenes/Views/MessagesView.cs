using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// Chat: text conversations with everyone you've met (plus the bank and broker). Conversations live in the
    /// world, so the phone app and the computer site always show the same threads.
    /// </summary>
    public sealed class MessagesView : AppView
    {
        public override string Id => "messages";
        public override string Name => "Chat";
        public override string Url => "chat.tt/" + (thread ?? "inbox");
        public override Sprite Icon => Icons.Mail;
        public override uint Color => Pal.Green;
        public override int Badge => W.UnreadMessages();

        string thread;
        int lastCount = -1;
        string err; float errT;
        readonly ScrollState listScroll = new ScrollState(), convScroll = new ScrollState();

        static readonly string[] Short = { "HEY!", "TIPS?", "WHERE R U?", "MEET UP?", "WE NEED TO TALK", "WORK OK?" };

        public override void OnOpen(string arg)
        {
            if (arg != null && (W.Met(arg) || arg == "bank" || arg == "broker")) OpenThread(arg);
        }

        void OpenThread(string id) { thread = id; lastCount = -1; err = null; }

        public override bool Back()
        {
            if (thread != null && Compact) { thread = null; return true; }
            return false;
        }

        sealed class ThreadInfo
        {
            public string Id;
            public PhoneMessage Last;
            public int Unread;
        }

        List<ThreadInfo> Threads()
        {
            var map = new Dictionary<string, ThreadInfo>();
            var list = new List<ThreadInfo>();
            foreach (var m in W.Messages)
            {
                if (!map.TryGetValue(m.From, out var t)) { t = new ThreadInfo { Id = m.From }; map[m.From] = t; list.Add(t); }
                t.Last = m;
                if (!m.Read) t.Unread++;
            }
            list.Sort((a, b) => b.Last.Time.CompareTo(a.Last.Time));
            foreach (var c in Characters.All)
                if (W.Met(c.Id) && !map.ContainsKey(c.Id)) list.Add(new ThreadInfo { Id = c.Id });
            return list;
        }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            if (errT > 0) errT -= dt;
            fb.Fill(r, Pal.Ink);
            if (Compact)
            {
                if (thread == null) ThreadList(ui, r, dt);
                else Conversation(ui, r, dt);
                return;
            }
            var left = new RectI(r.X, r.Y, 150, r.H);
            ThreadList(ui, left, dt);
            fb.VLine(left.Right, r.Y, r.H, Pal.Slate);
            var right = new RectI(left.Right + 1, r.Y, r.W - left.W - 1, r.H);
            if (thread == null)
            {
                fb.Fill(right, Pal.Hex(0x12101c));
                Txt.Center(fb, "Pick a conversation.", right.CenterX, right.CenterY - 10, Pal.Gray);
                Txt.Center(fb, "Messages sync between your phone and this computer.", right.CenterX, right.CenterY + 2, Pal.Steel, Fonts.Small);
            }
            else Conversation(ui, right, dt);
        }

        void ThreadList(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Navy);
            var threads = Threads();
            int rowH = 24;
            List(ui, r, listScroll, threads.Count, rowH, dt, (i, row) =>
            {
                var t = threads[i];
                bool sel = t.Id == thread && !Compact;
                fb.Fill(row, sel ? Pal.Slate : (i % 2 == 0 ? Pal.Navy : Pal.Hex(0x222741)));
                if (sel) fb.VLine(row.X, row.Y, row.H, Pal.Gold);
                ContactIcon(fb, t.Id, row.X + 3, row.Y + 5);
                Txt.Draw(fb, Txt.Fit(ContactName(t.Id), row.W - 60), row.X + 20, row.Y + 3, t.Unread > 0 ? Pal.White : Pal.Silver);
                string preview;
                uint pc = Pal.Steel;
                if (W.AwaitingReply(t.Id)) { preview = "typing..."; pc = Pal.Cyan; }
                else if (t.Last == null) preview = "Say hi!";
                else preview = (t.Last.Mine ? "You: " : "") + t.Last.Text;
                Txt.Draw(fb, Txt.Fit(preview, row.W - 24, Fonts.Small), row.X + 20, row.Y + 14, pc, Fonts.Small);
                if (t.Last != null) Txt.Right(fb, ShortAgo(t.Last.Time), row.Right - 3, row.Y + 4, Pal.Steel, Fonts.Small);
                if (t.Unread > 0)
                {
                    fb.FillCircle(row.Right - 8, row.Y + 15, 4, Pal.Red);
                    Txt.Center(fb, Math.Min(9, t.Unread).ToString(), row.Right - 7, row.Y + 13, Pal.White, Fonts.Small);
                }
            }, i => OpenThread(threads[i].Id), "thread");
            if (threads.Count == 0) Empty(fb, r, "No conversations yet. Meet people around town to get their numbers.");
        }

        string ShortAgo(long t)
        {
            if (Cal.Day(t) == W.Day) return Cal.TimeStr(Cal.MinuteOfDay(t));
            if (W.Day - Cal.Day(t) < 7) return Cal.WeekdayName(Cal.Day(t)).Substring(0, 3).ToUpperInvariant();
            return Cal.ShortDate(Cal.Day(t)).ToUpperInvariant();
        }

        void Conversation(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            string id = thread;
            var def = Characters.Get(id);
            bool automated = def == null;

            // header
            var hdr = new RectI(r.X, r.Y, r.W, 20);
            fb.Fill(hdr, Pal.Navy);
            int hx = r.X + 3;
            if (Compact)
            {
                if (ui.Button(new RectI(hx, r.Y + 3, 14, 14), null, Btn.Ghost, true, Icons.Back, null, "chat:back")) { thread = null; return; }
                hx += 17;
            }
            ContactIcon(fb, id, hx, r.Y + 3);
            Txt.Draw(fb, ContactName(id), hx + 17, r.Y + 2, Pal.White);
            string status;
            uint sc = Pal.Steel;
            if (automated) status = "AUTOMATED ACCOUNT";
            else if (W.AwaitingReply(id)) { status = "TYPING..."; sc = Pal.Cyan; }
            else
            {
                string where = W.WhereIs(id);
                status = where != null ? "AT " + Locations.Get(where).Name.ToUpperInvariant() : Rel.TierName(W.Rel(id)).ToUpperInvariant();
                if (where != null) sc = Pal.Lime;
            }
            Txt.Draw(fb, Txt.Fit(status, r.Right - hx - 60, Fonts.Small), hx + 17, r.Y + 12, sc, Fonts.Small);
            if (!automated && !Compact && ui.Button(new RectI(r.Right - 58, r.Y + 3, 55, 14), "PROFILE", Btn.Normal, true, null, Fonts.Small, "chat:profile")) Host?.Open("people", id);

            // messages
            var msgs = new List<PhoneMessage>();
            foreach (var m in W.Messages) if (m.From == id) { msgs.Add(m); m.Read = true; }
            int replyH = automated ? 0 : Compact ? 34 : 34;
            var view = new RectI(r.X, r.Y + 21, r.W, r.H - 21 - replyH);
            int bubbleW = Math.Min(r.W * 3 / 4, 220);
            var wraps = new List<List<string>>();
            int total = 4;
            long lastDay = -1;
            foreach (var m in msgs)
            {
                var l = Fonts.Main.Wrap(m.Text, bubbleW - 8);
                wraps.Add(l);
                if (Cal.Day(m.Time) != lastDay) { total += 12; lastDay = Cal.Day(m.Time); }
                total += l.Count * 10 + 13;
            }
            bool typing = W.AwaitingReply(id);
            if (typing) total += 16;
            if (msgs.Count != lastCount)
            {
                // jump to the newest message whenever something arrives
                lastCount = msgs.Count;
                convScroll.ContentH = total; convScroll.ViewH = view.H;
                convScroll.ScrollTo(Math.Max(0, total - view.H));
            }
            int off = ui.BeginScroll(view, convScroll, total, dt);
            int y = view.Y + 4 - off;
            lastDay = -1;
            for (int i = 0; i < msgs.Count; i++)
            {
                var m = msgs[i];
                var lines = wraps[i];
                int day = Cal.Day(m.Time);
                if (day != lastDay)
                {
                    lastDay = day;
                    string d = (day == W.Day ? "TODAY" : day == W.Day - 1 ? "YESTERDAY" : Cal.DateStr(day).ToUpperInvariant());
                    Txt.Center(fb, d, view.CenterX, y + 2, Pal.Steel, Fonts.Small);
                    y += 12;
                }
                int h = lines.Count * 10 + 4;
                int w = 0;
                foreach (var l in lines) w = Math.Max(w, Txt.Width(l));
                w += 8;
                int bx = m.Mine ? view.Right - 6 - w : view.X + 4;
                if (y + h + 6 > view.Y && y < view.Bottom)
                {
                    fb.RoundFill(bx, y, w, h, m.Mine ? Pal.DeepBlue : Pal.Slate);
                    for (int j = 0; j < lines.Count; j++) Txt.Draw(fb, lines[j], bx + 4, y + 2 + j * 10, Pal.White);
                    string ts = Cal.TimeStr(Cal.MinuteOfDay(m.Time));
                    if (m.Mine) Txt.Right(fb, ts, bx + w, y + h + 1, Pal.Steel, Fonts.Small);
                    else Txt.Draw(fb, ts, bx, y + h + 1, Pal.Steel, Fonts.Small);
                }
                y += h + 9;
            }
            if (typing)
            {
                fb.RoundFill(view.X + 4, y, 26, 12, Pal.Slate);
                int phase = (int)(ui.Time * 3) % 3;
                for (int k = 0; k < 3; k++) fb.FillCircle(view.X + 10 + k * 7, y + 6 - (k == phase ? 1 : 0), 1, k == phase ? Pal.White : Pal.Silver);
            }
            ui.EndScroll(view, convScroll);
            if (msgs.Count == 0 && !typing) Txt.Center(fb, "No messages yet. Say hi!", view.CenterX, view.Y + 20, Pal.Gray);

            if (automated) return;
            // quick replies
            var rr = new RectI(r.X, r.Bottom - replyH, r.W, replyH);
            fb.Fill(rr, Pal.Navy);
            fb.HLine(rr.X, rr.Y, rr.W, Pal.Slate);
            if (errT > 0 && err != null)
            {
                Txt.Center(fb, Txt.Fit(err, rr.W - 6, Fonts.Small), rr.CenterX, rr.Y + 3, Pal.Salmon, Fonts.Small);
            }
            else if (typing)
            {
                Txt.Center(fb, Txt.Fit(ContactName(id).ToUpperInvariant() + " IS TYPING...", rr.W - 6, Fonts.Small), rr.CenterX, rr.Y + 3, Pal.Cyan, Fonts.Small);
            }
            else Txt.Draw(fb, "QUICK REPLY", rr.X + 3, rr.Y + 3, Pal.Steel, Fonts.Small);
            var opts = W.TextOptions(id);
            int cols = 3;
            int bw = (rr.W - 4 - (cols - 1) * 2) / cols;
            for (int i = 0; i < opts.Count && i < 6; i++)
            {
                int k = opts[i];
                var b = new RectI(rr.X + 2 + (i % cols) * (bw + 2), rr.Y + 10 + (i / cols) * 12, bw, 11);
                if (ui.Button(b, Short[k], k == TextKinds.Story ? Btn.Gold : Btn.Normal, !typing, null, Fonts.Small, "text:" + k))
                {
                    string e = W.SendText(id, k, Device);
                    if (e != null) { err = e; errT = 2.5f; G.PlaySfx(Sfx.Error); }
                    else G.PlaySfx(Sfx.Blip);
                }
            }
        }
    }
}
