using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// The smartphone overlay. It runs the same features as the home computer as compact apps, plus the bank app
    /// and settings. It works anywhere, but only while the battery lasts.
    /// </summary>
    public sealed class PhoneScene : Scene, IViewHost
    {
        public static readonly string[] Apps = { "trade", "news", "messages", "markets", "biz", "shop", "people", "planner", "bank", "settings" };
        public static readonly RectI Body = new RectI(136, Hud.Height + 1, 208, Game.H - Hud.Height - 2);
        public static RectI Screen => new RectI(Body.X + 5, Body.Y + 9, Body.W - 10, Body.H - 9 - 18);
        public const int StatusH = 9, HeaderH = 12;
        public static RectI AppRect { get { var s = Screen; return new RectI(s.X, s.Y + StatusH + HeaderH, s.W, s.H - StatusH - HeaderH); } }

        readonly Dictionary<string, AppView> views = new Dictionary<string, AppView>();
        readonly string startApp, startArg;
        AppView cur; // null = home screen
        float t;

        public override bool IsOverlay => true;
        public AppView Current => cur;

        public PhoneScene(string app = null, string arg = null) { startApp = app; startArg = arg; }

        public override void Enter()
        {
            G.PlaySfx(Sfx.Open);
            if (startApp != null) Open(startApp, startArg);
        }

        AppView Get(string id)
        {
            if (!views.TryGetValue(id, out var v))
            {
                v = AppView.Create(id);
                if (v == null) return null;
                v.G = G; v.Host = this; v.Device = Device.Phone;
                views[id] = v;
            }
            return v;
        }

        public void Open(string id, string arg = null)
        {
            var v = Get(id);
            if (v == null) return;
            cur = v;
            v.OnOpen(arg);
        }

        public override bool OnBack()
        {
            if (cur != null && !W.PhoneDead)
            {
                if (!cur.Back()) cur = null;
            }
            else Close();
            return true;
        }

        void Close()
        {
            G.PlaySfx(Sfx.Close);
            G.Pop();
        }

        public override void Frame(Ui ui, float dt)
        {
            t += dt;
            var fb = ui.Fb;
            fb.FillBlend(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink, 140);
            var ph = Body;
            bool pro = W.PhoneModel >= 1;
            fb.RoundFill(ph.X - 1, ph.Y - 1, ph.W + 2, ph.H + 2, Pal.Ink);
            fb.RoundFill(ph.X, ph.Y, ph.W, ph.H, pro ? Pal.Hex(0x8a8f9e) : Pal.Hex(0x3a3d4f));
            fb.RoundFill(ph.X + 2, ph.Y + 2, ph.W - 4, ph.H - 4, pro ? Pal.Hex(0x23262f) : Pal.Hex(0x1b1d29));
            fb.Fill(ph.X + ph.W / 2 - 14, ph.Y + 4, 28, 2, Pal.Ink);
            fb.FillCircle(ph.X + ph.W / 2 + 22, ph.Y + 5, 1, Pal.Slate);
            var scr = Screen;
            fb.Fill(scr, Pal.Ink);

            if (W.PhoneDead) Dead(ui, scr);
            else
            {
                StatusBar(fb, new RectI(scr.X, scr.Y, scr.W, StatusH));
                var body = new RectI(scr.X, scr.Y + StatusH, scr.W, scr.H - StatusH);
                if (cur == null) Home(ui, body);
                else
                {
                    var hdr = new RectI(body.X, body.Y, body.W, HeaderH);
                    fb.Fill(hdr, cur.Color);
                    fb.HLine(hdr.X, hdr.Bottom - 1, hdr.W, Pal.Mix(cur.Color, Pal.Ink, 0.4f));
                    Txt.Draw(fb, cur.Name.ToUpperInvariant(), hdr.X + 4, hdr.Y + 3, Pal.White, Fonts.Small);
                    if (W.Location != "home" && (cur.Id == "trade"))
                        Txt.Right(fb, "1% BATTERY / ORDER", hdr.Right - 3, hdr.Y + 3, Pal.Mix(cur.Color, Pal.White, 0.6f), Fonts.Small);
                    var content = AppRect;
                    fb.PushClip(content);
                    cur.Frame(ui, content, dt);
                    fb.PopClip();
                }
            }

            // hardware-style buttons under the screen
            int by = ph.Bottom - 16;
            int bw = 40;
            int bx = ph.CenterX - bw * 3 / 2 - 4;
            if (ui.Button(new RectI(bx, by, bw, 12), "BACK", Btn.Ghost, true, null, Fonts.Small, "phone:back")) OnBack();
            if (ui.Button(new RectI(bx + bw + 4, by, bw, 12), "HOME", Btn.Ghost, true, null, Fonts.Small, "phone:home")) cur = null;
            if (ui.Button(new RectI(bx + 2 * (bw + 4), by, bw, 12), "CLOSE", Btn.Ghost, true, null, Fonts.Small, "phone:close")) { Close(); return; }

            // tap outside to put the phone away
            if (ui.Interactive && ui.In.Released && !ui.In.Consumed && ui.In.Y > Hud.Height && !ph.Contains(ui.In.X, ui.In.Y) && !ph.Contains(ui.In.PressX, ui.In.PressY))
                Close();
        }

        void StatusBar(Framebuffer fb, RectI r)
        {
            fb.Fill(r, Pal.Hex(0x0d0c14));
            Txt.Draw(fb, Cal.TimeStr(W.MinuteOfDay), r.X + 3, r.Y + 2, Pal.White, Fonts.Small);
            // signal
            for (int i = 0; i < 4; i++) fb.Fill(r.X + 26 + i * 3, r.Y + 6 - i, 2, i + 1, Pal.Silver);
            Txt.Draw(fb, "TOWNCELL", r.X + 40, r.Y + 2, Pal.Steel, Fonts.Small);
            string pct = Fmt.F(W.Battery, "0") + "%";
            SettingsView.BatteryGlyph(fb, r.Right - 18, r.Y + 1, 15, 7, W.Battery, W.PhoneCharging);
            Txt.Right(fb, pct, r.Right - 20, r.Y + 2, W.Battery < 15 ? Pal.Red : Pal.White, Fonts.Small);
        }

        void Home(Ui ui, RectI r)
        {
            var fb = ui.Fb;
            Paint.Grad(fb, r.X, r.Y, r.W, r.H, Pal.DeepBlue, Pal.Plum);
            Txt.Center(fb, Cal.TimeStr(W.MinuteOfDay), r.CenterX, r.Y + 6, Pal.White, null, 2);
            Txt.Center(fb, Cal.DateStr(W.Day), r.CenterX, r.Y + 24, Pal.Silver);
            string idx = "MAIN " + Fmt.F(W.Market.MainIndex, "0.0") + "  VENT " + Fmt.F(W.Market.VentureIndex, "0.0");
            Txt.Center(fb, idx, r.CenterX, r.Y + 35, W.MarketOpenNow() ? Pal.Lime : Pal.Steel, Fonts.Small);
            int cols = 4, cell = 46, iconS = 30;
            int gx = r.X + (r.W - cols * cell) / 2;
            int gy = r.Y + 48;
            for (int i = 0; i < Apps.Length; i++)
            {
                var v = Get(Apps[i]);
                int cx = gx + (i % cols) * cell + (cell - iconS) / 2, cy = gy + (i / cols) * 44;
                var b = new RectI(cx, cy, iconS, iconS);
                bool held = ui.Held(b);
                int dy = held ? 1 : 0;
                fb.RoundFill(b.X, b.Y + dy, b.W, b.H, v.Color);
                fb.HLine(b.X + 2, b.Y + 1 + dy, b.W - 4, Pal.Mix(v.Color, Pal.White, 0.35f));
                fb.HLine(b.X + 2, b.Bottom - 1, b.W - 4, Pal.Mix(v.Color, Pal.Ink, 0.35f));
                fb.Draw(v.Icon, b.CenterX - v.Icon.W / 2, b.CenterY - v.Icon.H / 2 + dy);
                Txt.Center(fb, Txt.Fit(v.ShortName.ToUpperInvariant(), cell - 2, Fonts.Small), b.CenterX, b.Bottom + 3, Pal.White, Fonts.Small);
                int badge = v.Badge;
                if (badge > 0)
                {
                    fb.FillCircle(b.Right - 2, b.Y + 2, 4, Pal.Red);
                    Txt.Center(fb, badge > 9 ? "+" : badge.ToString(), b.Right - 1, b.Y, Pal.White, Fonts.Small);
                }
                if (ui.Area(b, false, "app:" + Apps[i])) Open(Apps[i]);
            }
            string hint = W.PhoneCharging ? "CHARGING" : W.Battery < 15 ? "LOW BATTERY - CHARGE SOON" : Upgrades.HomeNames[W.HomeLevel].ToUpperInvariant();
            Txt.Center(fb, hint, r.CenterX, r.Bottom - 9, W.Battery < 15 && !W.PhoneCharging ? Pal.Salmon : Pal.Silver, Fonts.Small);
        }

        void Dead(Ui ui, RectI r)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Hex(0x050508));
            bool charging = W.PhoneCharging;
            if ((int)(t * 2) % 2 == 0 || charging) SettingsView.BatteryGlyph(fb, r.CenterX - 16, r.CenterY - 30, 32, 14, 0, charging);
            Txt.Center(fb, charging ? "Charging..." : "Battery empty", r.CenterX, r.CenterY - 8, charging ? Pal.Lime : Pal.Red);
            Txt.Wrapped(fb, charging ? "IT WILL TURN ON IN A MOMENT." : "CHARGE AT HOME OR YOUR OFFICE, OR BUY A QUICK CHARGE AT THE DAILY GRIND.", r.X + 12, r.CenterY + 6, r.W - 24, Pal.Steel, Fonts.Small);
            if (W.PowerBanks > 0 && ui.Button(new RectI(r.X + 20, r.CenterY + 34, r.W - 40, 15), "USE POWER BANK (" + W.PowerBanks + ")", Btn.Primary, true, null, Fonts.Small, "phone:powerbank"))
                W.UsePowerBank();
        }
    }
}
