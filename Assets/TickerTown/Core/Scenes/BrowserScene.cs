using System;
using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// The home computer: a locked-down browser whose tabs are the town's websites (trading, news, chat...).
    /// Only usable at home.
    /// </summary>
    public sealed class BrowserScene : Scene, IViewHost
    {
        public static readonly string[] Sites = { "trade", "news", "messages", "markets", "biz", "shop", "people", "planner" };
        public const int TabY = Hud.Height, AddrY = TabY + 14, ContentY = AddrY + 12;
        public static RectI ContentRect => new RectI(0, ContentY, Game.W, Game.H - ContentY);

        readonly Dictionary<string, AppView> views = new Dictionary<string, AppView>();
        readonly List<string> history = new List<string>();
        readonly string startSite, startArg;
        AppView cur;
        float bootT;

        public override bool AllowsInterrupts => true;
        public AppView Current => cur;

        public BrowserScene(string site = "trade", string arg = null) { startSite = site; startArg = arg; }

        public override void Enter()
        {
            G.PlaySfx(Sfx.Open);
            Open(startSite ?? "trade", startArg);
            history.Clear();
        }

        AppView Get(string id)
        {
            if (!views.TryGetValue(id, out var v))
            {
                v = AppView.Create(id);
                if (v == null) return null;
                v.G = G; v.Host = this; v.Device = Device.Laptop;
                views[id] = v;
            }
            return v;
        }

        public void Open(string id, string arg = null)
        {
            if (Array.IndexOf(Sites, id) < 0)
            {
                W.Notify("That's a phone app - open it on your phone.", Pal.Silver, Sfx.Blip);
                return;
            }
            var v = Get(id);
            if (cur != null && cur != v)
            {
                history.Add(cur.Id);
                if (history.Count > 20) history.RemoveAt(0);
            }
            cur = v;
            v.OnOpen(arg);
        }

        bool GoBack()
        {
            if (cur.Back()) return true;
            if (history.Count > 0)
            {
                cur = Get(history[history.Count - 1]);
                history.RemoveAt(history.Count - 1);
                return true;
            }
            return false;
        }

        public override bool OnBack()
        {
            if (!GoBack()) LogOff();
            return true;
        }

        void LogOff()
        {
            G.PlaySfx(Sfx.Close);
            G.Pop();
        }

        public override void Frame(Ui ui, float dt)
        {
            var fb = ui.Fb;
            if (W.Location != "home") { G.Pop(); return; }
            bootT += dt;
            fb.Fill(0, Hud.Height, Game.W, Game.H - Hud.Height, Pal.Ink);

            // tab strip: every site is pinned as a tab
            fb.Fill(0, TabY, Game.W, 14, Pal.Hex(0x15131f));
            int logW = 44;
            int tabW = (Game.W - logW - 6) / Sites.Length;
            for (int i = 0; i < Sites.Length; i++)
            {
                var v = Get(Sites[i]);
                bool on = cur == v;
                var t = new RectI(2 + i * tabW, TabY + 2, tabW - 2, 12);
                fb.RoundFill(t.X, t.Y, t.W, t.H + 2, on ? Pal.Slate : Pal.Navy);
                if (!on && ui.Hover(t)) fb.FillBlend(t.X + 1, t.Y + 1, t.W - 2, t.H - 1, Pal.White, 20);
                fb.Fill(t.X + 3, t.Y + 3, 7, 7, v.Color);
                fb.Box(t.X + 3, t.Y + 3, 7, 7, Pal.Mix(v.Color, Pal.White, 0.4f));
                int bw = v.Badge > 0 ? 8 : 0;
                Txt.Draw(fb, Txt.Fit(v.ShortName.ToUpperInvariant(), t.W - 16 - bw, Fonts.Small), t.X + 13, t.Y + 4, on ? Pal.White : Pal.Silver, Fonts.Small);
                if (v.Badge > 0)
                {
                    fb.FillCircle(t.Right - 6, t.Y + 6, 3, Pal.Red);
                    Txt.Center(fb, v.Badge > 9 ? "+" : v.Badge.ToString(), t.Right - 5, t.Y + 4, Pal.White, Fonts.Small);
                }
                if (ui.Area(t, false, "site:" + Sites[i]) && !on) Open(Sites[i]);
            }
            if (ui.Button(new RectI(Game.W - logW - 2, TabY + 1, logW, 12), "LOG OFF", Btn.Danger, true, null, Fonts.Small, "logoff")) { LogOff(); return; }

            // address bar
            fb.Fill(0, AddrY, Game.W, 12, Pal.Slate);
            if (ui.Button(new RectI(2, AddrY + 1, 14, 10), null, Btn.Tab, true, Icons.Back, null, "browser:back")) GoBack();
            var bar = new RectI(19, AddrY + 1, Game.W - 23, 10);
            fb.RoundFill(bar.X, bar.Y, bar.W, bar.H, Pal.Ink);
            fb.Draw(Icons.Lock, bar.X + 3, bar.Y + 1);
            int ux = bar.X + 13;
            ux = Txt.Draw(fb, "https://", ux, bar.Y + 3, Pal.Steel, Fonts.Small);
            Txt.Draw(fb, Txt.Fit(cur.Url.ToUpperInvariant(), bar.Right - ux - 70, Fonts.Small), ux, bar.Y + 3, Pal.White, Fonts.Small);
            Txt.Right(fb, Upgrades.RigNames[W.Rig].ToUpperInvariant(), bar.Right - 4, bar.Y + 3, Pal.Steel, Fonts.Small);

            // page
            var content = ContentRect;
            fb.PushClip(content);
            cur.Frame(ui, content, dt);
            fb.PopClip();
            if (bootT < 0.25f) fb.FillBlend(content.X, content.Y, content.W, content.H, Pal.White, (int)((0.25f - bootT) * 4 * 120));

            Hud.Draw(ui, G);
        }
    }
}
