using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>Bazaar: online shopping for gifts, tech (rig upgrades, phones, power banks) and homes.</summary>
    public sealed class ShopView : AppView
    {
        public override string Id => "shop";
        public override string Name => "Bazaar";
        public override string Url => "bazaar.tt/" + Slugs[tab];
        public override Sprite Icon => Icons.Gift;
        public override uint Color => Pal.Pink;

        public const double PhoneProCost = 899, PowerBankCost = 45;
        static readonly string[] Tabs = { "GIFTS", "TECH", "HOMES" };
        static readonly string[] Slugs = { "gifts", "tech", "homes" };

        int tab;
        string msg; float msgT;
        readonly ScrollState scroll = new ScrollState();

        /// <summary>Online gifts cost a little more than in town (delivery).</summary>
        public static double OnlinePrice(ItemDef it) => Math.Round(it.Price * 1.1 + 4);

        public override void OnOpen(string arg)
        {
            int i = Array.IndexOf(Slugs, arg);
            if (i >= 0) { tab = i; scroll.Reset(); }
        }

        void Done(string text) { msg = text; msgT = 2.5f; }

        public override void Frame(Ui ui, RectI r, float dt)
        {
            var fb = ui.Fb;
            if (msgT > 0) msgT -= dt;
            fb.Fill(r, Pal.Hex(0x2a1f35));
            int y = r.Y + 2;
            Txt.Draw(fb, "BAZAAR", r.X + 4, y + 2, Pal.Pink, null, Compact ? 1 : 2);
            Txt.Right(fb, "BALANCE " + Fmt.Money(W.Cash), r.Right - 4, y + 3, Pal.Gold, Fonts.Small);
            y += Compact ? 12 : 18;
            int nt = Chips(ui, new RectI(r.X + 1, y, r.W - 2, 12), Tabs, tab);
            if (nt != tab) { tab = nt; scroll.Reset(); }
            y += 14;
            var a = new RectI(r.X + 2, y, r.W - 4, r.Bottom - y - (msgT > 0 ? 12 : 0));
            switch (tab)
            {
                case 0: Gifts(ui, a, dt); break;
                case 1: Tech(ui, a, dt); break;
                case 2: Homes(ui, a, dt); break;
            }
            if (msgT > 0 && msg != null)
            {
                fb.Fill(r.X, r.Bottom - 12, r.W, 12, Pal.Forest);
                Txt.Center(fb, Txt.Fit(msg, r.W - 6, Fonts.Small), r.CenterX, r.Bottom - 9, Pal.White, Fonts.Small);
            }
        }

        bool Buy(double cost, string what)
        {
            if (W.Cash < cost) { G.PlaySfx(Sfx.Error); Done("NOT ENOUGH CASH."); return false; }
            W.Pay(-cost, "Bazaar: " + what);
            G.PlaySfx(Sfx.Coin);
            return true;
        }

        void Card(Framebuffer fb, RectI c, Sprite icon, uint col, string title, string sub, string desc)
        {
            fb.Fill(c, Pal.Hex(0x3a2b48));
            fb.Fill(c.X + 2, c.Y + 2, 18, 18, col);
            if (icon != null) fb.Draw(icon, c.X + 11 - icon.W / 2, c.Y + 11 - icon.H / 2);
            Txt.Draw(fb, Txt.Fit(title, c.W - 80), c.X + 24, c.Y + 2, Pal.White);
            if (sub != null) Txt.Draw(fb, Txt.Fit(sub, c.W - 80, Fonts.Small), c.X + 24, c.Y + 12, Pal.Gold, Fonts.Small);
            if (desc != null) Txt.Wrapped(fb, desc, c.X + 24, c.Y + 19, c.W - (Compact ? 30 : 90), Pal.Silver, Fonts.Small, 2);
        }

        void Gifts(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            var items = Items.All;
            int rowH = Compact ? 34 : 30;
            int cols = Compact ? 1 : 2;
            int cw = (a.W - 4 - (cols - 1) * 4) / cols;
            int rows = (items.Count + cols - 1) / cols;
            int off = ui.BeginScroll(a, scroll, rows * rowH + 12, dt);
            Txt.Draw(fb, "DELIVERED TO YOUR DOOR. CHEAPER IN TOWN!", a.X + 2, a.Y + 1 - off, Pal.Steel, Fonts.Small);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var c = new RectI(a.X + (i % cols) * (cw + 4), a.Y + 9 + (i / cols) * rowH - off, cw, rowH - 3);
                if (c.Bottom < a.Y || c.Y > a.Bottom) continue;
                W.Items.TryGetValue(it.Id, out int owned);
                double price = OnlinePrice(it);
                Card(fb, c, Icons.Gift, Pal.Pink, it.Name, Fmt.Money(price) + (owned > 0 ? "  - OWNED: " + owned : ""), Compact ? null : it.Desc);
                if (Compact) Txt.Draw(fb, Txt.Fit(it.Desc, c.W - 76, Fonts.Small), c.X + 24, c.Y + 21, Pal.Silver, Fonts.Small);
                if (ui.Button(new RectI(c.Right - 46, c.Y + 4, 42, 14), "BUY", Btn.Gold, W.Cash >= price, null, Fonts.Small, "buy:" + it.Id) && Buy(price, it.Name))
                {
                    W.Items[it.Id] = owned + 1;
                    Done(it.Name.ToUpperInvariant() + " DELIVERED. GIVE IT TO SOMEONE NICE!");
                }
            }
            ui.EndScroll(a, scroll);
        }

        void Tech(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int rowH = 32;
            int n = Upgrades.RigNames.Length + 2;
            int off = ui.BeginScroll(a, scroll, n * rowH + 10, dt);
            int y = a.Y - off;
            // phone accessories first: they matter most on the go
            var c = new RectI(a.X, y, a.W - 4, rowH - 3);
            Card(fb, c, Icons.Phone, Pal.Cyan, "Pear Phone Pro", W.PhoneModel >= 1 ? "OWNED" : Fmt.Money(PhoneProCost), "Battery lasts nearly twice as long.");
            if (W.PhoneModel < 1 && ui.Button(new RectI(c.Right - 46, c.Y + 4, 42, 14), "BUY", Btn.Gold, W.Cash >= PhoneProCost, null, Fonts.Small, "buy:phone") && Buy(PhoneProCost, "Pear Phone Pro"))
            {
                W.PhoneModel = 1;
                W.Battery = 100;
                W.Notify("Your new Pear Phone Pro arrived, fully charged!", Pal.Gold, Sfx.Fanfare);
            }
            y += rowH;
            c = new RectI(a.X, y, a.W - 4, rowH - 3);
            Card(fb, c, Icons.Bell, Pal.Lime, "Power Bank", Fmt.Money(PowerBankCost) + (W.PowerBanks > 0 ? "  - OWNED: " + W.PowerBanks : ""), "One emergency +50% charge. Use it from Settings.");
            if (ui.Button(new RectI(c.Right - 46, c.Y + 4, 42, 14), "BUY", Btn.Gold, W.Cash >= PowerBankCost, null, Fonts.Small, "buy:powerbank") && Buy(PowerBankCost, "Power Bank"))
            {
                W.PowerBanks++;
                Done("POWER BANK ADDED. USE IT FROM THE PHONE'S SETTINGS APP.");
            }
            y += rowH;
            for (int i = 1; i < Upgrades.RigNames.Length; i++)
            {
                c = new RectI(a.X, y, a.W - 4, rowH - 3);
                bool owned = W.Rig >= i;
                Card(fb, c, Icons.Monitor, Pal.Forest, Upgrades.RigNames[i], owned ? "INSTALLED" : Fmt.Money(Upgrades.RigCost[i]), Upgrades.RigPerks[i]);
                if (!owned)
                {
                    bool next = i == W.Rig + 1;
                    double cost = Upgrades.RigCost[i];
                    if (next && ui.Button(new RectI(c.Right - 46, c.Y + 4, 42, 14), "BUY", Btn.Gold, W.Cash >= cost, null, Fonts.Small, "buy:rig" + i) && Buy(cost, Upgrades.RigNames[i]))
                    {
                        W.Rig = i;
                        W.Notify("Installed: " + Upgrades.RigNames[i], Pal.Gold, Sfx.Fanfare);
                    }
                    if (!next) Txt.Right(fb, "NEEDS PREVIOUS", c.Right - 4, c.Y + 8, Pal.Steel, Fonts.Small);
                }
                y += rowH;
            }
            ui.EndScroll(a, scroll);
        }

        void Homes(Ui ui, RectI a, float dt)
        {
            var fb = ui.Fb;
            int rowH = 32;
            int y = a.Y;
            for (int i = 0; i < Upgrades.HomeNames.Length; i++)
            {
                var c = new RectI(a.X, y, a.W - 4, rowH - 3);
                bool owned = W.HomeLevel >= i;
                string sub = owned ? (i == W.HomeLevel ? "YOU LIVE HERE" : "SOLD") : Fmt.Money(Upgrades.HomeCost[i]);
                string desc = i == 0 ? "Cosy. Walt's rig takes up half the room." : i == 1 ? "Exposed brick, river views, room to think." : "The whole city at your feet.";
                Card(fb, c, Icons.Home, Pal.Rust, Upgrades.HomeNames[i], sub, desc);
                if (!owned && i == W.HomeLevel + 1)
                {
                    double cost = Upgrades.HomeCost[i];
                    if (ui.Button(new RectI(c.Right - 46, c.Y + 4, 42, 14), "BUY", Btn.Gold, W.Cash >= cost, null, Fonts.Small, "buy:home" + i) && Buy(cost, Upgrades.HomeNames[i]))
                    {
                        W.HomeLevel = i;
                        Backgrounds.ClearCache();
                        W.Notify("You moved into the " + Upgrades.HomeNames[i] + "!", Pal.Gold, Sfx.Fanfare);
                    }
                }
                y += rowH;
            }
            Txt.Wrapped(fb, "Homes keep 90% of their value in your net worth.", a.X + 2, y + 4, a.W - 6, Pal.Steel, Fonts.Small);
        }
    }
}
