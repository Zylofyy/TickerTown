using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>The persistent top bar: date/time, market status, clock speed, money and navigation.</summary>
    public static class Hud
    {
        public const int Height = 18;

        public static void Draw(Ui ui, Game g, bool showMap = true)
        {
            var fb = ui.Fb;
            var w = g.World;
            fb.Fill(0, 0, Game.W, Height, Pal.Ink);
            fb.HLine(0, Height - 1, Game.W, Pal.Slate);

            // date / time
            int day = w.Day, mod = w.MinuteOfDay;
            Txt.Draw(fb, Cal.TimeStr(mod), 4, 2, Pal.White);
            Txt.Draw(fb, Cal.DateStr(day), 32, 2, Pal.Silver);
            string status; uint sc;
            if (w.MarketOpenNow()) { status = "MARKET OPEN"; sc = Pal.Lime; }
            else if (!Cal.IsTradingDay(day)) { status = Cal.IsHoliday(day) ? "HOLIDAY - CLOSED" : "WEEKEND - CLOSED"; sc = Pal.Gray; }
            else if (mod < Cal.OpenMin) { status = "OPENS IN " + Cal.Duration(Cal.OpenMin - mod).ToUpperInvariant(); sc = Pal.Gold; }
            else { status = "MARKET CLOSED"; sc = Pal.Salmon; }
            fb.FillCircle(6, 13, 1, sc);
            Txt.Draw(fb, status, 10, 11, sc, Fonts.Small);

            // speed
            int sx = 104;
            var icons = new[] { Icons.Pause, Icons.Play, Icons.FF, Icons.FFF };
            for (int i = 0; i < 4; i++)
            {
                int bw = i == 3 ? 20 : 16;
                var r = new RectI(sx, 2, bw, 14);
                bool on = g.Speed == i;
                if (ui.Button(r, null, on ? Btn.Blue : Btn.Normal, true, icons[i], null, "hud:speed" + i)) g.Speed = i;
                sx += bw + 2;
            }

            // money
            int mx = 186;
            fb.Draw(Icons.Coin, mx, 2);
            Txt.Draw(fb, Fmt.Money(w.Cash), mx + 10, 2, w.Cash >= 0 ? Pal.Gold : Pal.Red);
            Txt.Draw(fb, "NET WORTH " + Fmt.MoneyShort(w.NetWorth()), mx + 10, 11, Pal.Silver, Fonts.Small);

            // chapter goal hint
            var ch = Story.Chapters[Math.Min(w.Chapter, Story.Chapters.Count - 1)];
            string goal = null;
            foreach (var gl in ch.Goals) if (!w.GoalsDone.Contains(gl.Id)) { goal = gl.Text; break; }
            if (goal != null)
            {
                fb.Draw(Icons.Star, 286, 3);
                Txt.Draw(fb, Txt.Fit(goal.ToUpperInvariant(), 94, Fonts.Small), 296, 4, Pal.Yellow, Fonts.Small);
                Txt.Draw(fb, "CH." + w.Chapter + " " + ch.Title.ToUpperInvariant(), 296, 11, Pal.Steel, Fonts.Small);
            }

            // nav buttons
            int bx = Game.W - 3 - 24 * 2 - 32 - 4;
            if (showMap && ui.Button(new RectI(bx, 2, 24, 14), null, Btn.Normal, true, Icons.Pin, null, "hud:map"))
                if (!(g.Top is MapScene)) g.Push(new MapScene());
            bx += 26;
            if (ui.Button(new RectI(bx, 2, 32, 14), null, w.PhoneDead ? Btn.Danger : Btn.Normal, true, null, null, "hud:phone") && !(g.Top is PhoneScene)) g.Push(new PhoneScene());
            fb.Draw(Icons.Phone, bx + 3, 2 + (13 - Icons.Phone.H) / 2);
            SettingsView.BatteryGlyph(fb, bx + 14, 5, 15, 7, w.Battery, w.PhoneCharging);
            int unread = w.UnreadMessages();
            if (unread > 0 && w.PushAllowed)
            {
                fb.FillCircle(bx + 29, 3, 3, Pal.Red);
                Txt.Draw(fb, unread > 9 ? "+" : unread.ToString(), bx + 28, 1, Pal.White, Fonts.Small);
            }
            bx += 34;
            if (ui.Button(new RectI(bx, 2, 24, 14), null, Btn.Normal, true, Icons.Gear, null, "hud:menu")) g.Push(new MenuScene());
        }

        /// <summary>A location name plate drawn under the HUD.</summary>
        public static void Plate(Framebuffer fb, string title, string sub, uint accent)
        {
            int w = Math.Max(Txt.Width(title), Txt.Width(sub ?? "", Fonts.Small)) + 14;
            fb.FillBlend(0, Height + 2, w, sub != null ? 20 : 13, Pal.Ink, 210);
            fb.Fill(0, Height + 2, 3, sub != null ? 20 : 13, accent);
            Txt.Draw(fb, title, 7, Height + 4, Pal.White);
            if (sub != null) Txt.Draw(fb, sub, 7, Height + 14, Pal.Silver, Fonts.Small);
        }
    }

    /// <summary>Generic modal popup with a title, body text and buttons.</summary>
    public sealed class PopupScene : Scene
    {
        readonly string title, body;
        readonly string[] buttons;
        readonly Action<int> onChoose;
        readonly Btn[] styles;
        readonly Sprite icon;
        public override bool IsOverlay => true;
        public override bool PausesClock => true;

        public PopupScene(string title, string body, string[] buttons, Action<int> onChoose, Btn[] styles = null, Sprite icon = null)
        {
            this.title = title; this.body = body; this.buttons = buttons; this.onChoose = onChoose; this.styles = styles; this.icon = icon;
        }

        public static PopupScene Info(string title, string body) => new PopupScene(title, body, new[] { "OK" }, null);

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            fb.FillBlend(0, 0, Game.W, Game.H, Pal.Ink, 150);
            int w = 280;
            var lines = Fonts.Main.Wrap(body ?? "", w - 20);
            int h = 30 + lines.Count * 10 + 26;
            var r = new RectI((Game.W - w) / 2, (Game.H - h) / 2, w, h);
            ui.Panel(r, PanelStyle.Dark);
            int tx = r.X + 10;
            if (icon != null) { fb.Draw(icon, tx, r.Y + 8); tx += icon.W + 4; }
            Txt.Draw(fb, title, tx, r.Y + 8, Pal.Gold);
            for (int i = 0; i < lines.Count; i++) Txt.Draw(fb, lines[i], r.X + 10, r.Y + 24 + i * 10, Pal.White);
            int bw = Math.Min(110, (w - 20 - (buttons.Length - 1) * 6) / buttons.Length);
            int bx = r.Right - 10 - buttons.Length * bw - (buttons.Length - 1) * 6;
            for (int i = 0; i < buttons.Length; i++)
            {
                var style = styles != null && i < styles.Length ? styles[i] : (i == buttons.Length - 1 ? Btn.Primary : Btn.Normal);
                if (ui.Button(new RectI(bx + i * (bw + 6), r.Bottom - 22, bw, 16), buttons[i], style))
                {
                    G.Pop();
                    onChoose?.Invoke(i);
                    return;
                }
            }
        }
    }
}
