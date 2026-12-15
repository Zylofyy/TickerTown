using System;

namespace TickerTown
{
    /// <summary>The phone's Settings app: battery, power banks, sound and saving.</summary>
    public sealed class SettingsView : AppView
    {
        public override string Id => "settings";
        public override string Name => "Settings";
        public override string Url => "app://settings";
        public override Sprite Icon => Icons.Gear;
        public override uint Color => Pal.Slate;

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            fb.Fill(r, Pal.Ink);
            int x = r.X + 4, y = r.Y + 4, w = r.W - 8;

            Section(fb, x, y, "Battery");
            y += 9;
            fb.Fill(x, y, w, 36, Pal.Navy);
            BatteryGlyph(fb, x + 4, y + 5, 40, 16, W.Battery, W.PhoneCharging);
            Txt.Draw(fb, Fmt.F(W.Battery, "0") + "%", x + 50, y + 5, Pal.White, null, 2);
            string status;
            if (W.PhoneCharging) status = W.Battery >= 99.5 ? "FULLY CHARGED" : "CHARGING - FULL IN " + Cal.Duration((int)Math.Ceiling(100 - W.Battery)).ToUpperInvariant();
            else
            {
                double perMin = 0.035 * (W.PhoneModel >= 1 ? 0.55 : 1.0);
                status = "ABOUT " + Cal.Duration((int)(W.Battery / perMin)).ToUpperInvariant() + " LEFT ON STANDBY";
            }
            Txt.Draw(fb, Txt.Fit(status, w - 8, Fonts.Small), x + 4, y + 26, W.PhoneCharging ? Pal.Lime : Pal.Silver, Fonts.Small);
            y += 40;
            Txt.Wrapped(fb, "CHARGES AT HOME AND AT YOUR OFFICE. THE DAILY GRIND SELLS A QUICK CHARGE. SCREEN TIME AND PHONE TRADES DRAIN IT FASTER.", x, y, w, Pal.Steel, Fonts.Small);
            y += 20;
            if (ui.Button(new RectI(x, y, w, 15), "USE POWER BANK (" + W.PowerBanks + " LEFT)", Btn.Primary, W.PowerBanks > 0 && W.Battery < 100, null, Fonts.Small, "settings:powerbank")) W.UsePowerBank();
            y += 18;
            if (W.PowerBanks == 0 && ui.Button(new RectI(x, y, w, 13), "BUY POWER BANKS ON BAZAAR", Btn.Ghost, true, null, Fonts.Small, "settings:shop")) Host?.Open("shop", "tech");
            y += 17;
            Txt.Draw(fb, "MODEL: " + (W.PhoneModel >= 1 ? "PEAR PHONE PRO" : "PEAR PHONE (OLD)"), x, y, Pal.Silver, Fonts.Small);
            y += 12;

            Section(fb, x, y, "Sound");
            y += 9;
            int hw = (w - 4) / 2;
            bool snd = ui.Toggle(new RectI(x, y, hw, 14), "SFX", G.Settings.Sound);
            bool mus = ui.Toggle(new RectI(x + hw + 4, y, hw, 14), "MUSIC", G.Settings.Music);
            if (snd != G.Settings.Sound || mus != G.Settings.Music)
            {
                if (mus != G.Settings.Music) G.Platform.SetMusic(mus);
                G.Settings.Sound = snd; G.Settings.Music = mus; G.SaveSettings();
            }
            y += 17;
            if (G.Settings.Music)
            {
                string now = G.Platform.NowPlaying;
                Txt.Draw(fb, Txt.Fit("\u266a " + (now ?? "Tuning in...").ToUpperInvariant(), w - 50, Fonts.Small), x, y + 4, Pal.Cyan, Fonts.Small);
                if (ui.Button(new RectI(x + w - 46, y, 46, 13), "NEXT", Btn.Normal, true, null, Fonts.Small, "settings:nexttrack")) G.Platform.NextTrack();
                y += 17;
            }
            if (ui.Button(new RectI(x, y, w, 15), "SAVE GAME", Btn.Blue, true, null, Fonts.Small, "settings:save")) { G.Save(); W.Notify("Game saved.", Pal.Lime, Sfx.Coin); }
        }

        /// <summary>A battery icon filled to a percentage, with a bolt while charging.</summary>
        public static void BatteryGlyph(Framebuffer fb, int x, int y, int w, int h, double pct, bool charging)
        {
            uint col = pct <= 5 ? Pal.Red : pct < 15 ? Pal.Gold : Pal.Lime;
            fb.Box(x, y, w - 2, h, Pal.Silver);
            fb.Fill(x + w - 2, y + h / 4, 2, Math.Max(1, h / 2), Pal.Silver);
            int fill = (int)Math.Round((w - 6) * Math.Max(0, Math.Min(100, pct)) / 100.0);
            if (fill > 0) fb.Fill(x + 2, y + 2, fill, h - 4, col);
            if (charging)
            {
                int cx = x + (w - 2) / 2, cy = y + h / 2;
                int s = Math.Max(1, h / 6);
                for (int i = -2 * s; i <= 0; i++) fb.Set(cx + 1 + i / 2 + s, cy + i, Pal.White);
                fb.HLine(cx - s, cy, 2 * s + 1, Pal.White);
                for (int i = 0; i <= 2 * s; i++) fb.Set(cx - 1 - i / 2, cy + i, Pal.White);
            }
        }
    }
}
