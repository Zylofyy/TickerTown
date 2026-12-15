# Ticker Town

A 2D pixel-art life sim about trading stocks. You start with $10,000 and your late uncle's dusty trading rig. From there you trade on two simulated exchanges, get to know the people of Ticker Town, and build a company of your own that you can take public with an IPO.

![Screenshots](docs/screenshots.png)

Built for **Unity → Android** (landscape). All game logic and pixel rendering live in plain C#, so the game can also be compiled, tested and screenshotted without Unity.

---

## Features

**Trading from home**
- Two exchanges, starting with 16 fictional companies:
  - **MAIN board:** 8 large caps, some paying dividends.
  - **VENTURE board:** 8 small caps and penny stocks.
- New companies list during play, and others are taken over or go bust (see *A living market*).
- The market model includes:
  - regimes (bull, steady, choppy, bear, crash);
  - sector moves and news shocks;
  - mean reversion to fair value;
  - quarterly earnings with surprises;
  - dividends, overnight gaps and price impact for large orders.
- Order types are market, limit and stop. You can also short and cover, with margin calls. Limit and stop orders keep working while you're out.
- **The home computer is your trading station.** You can trade from your phone anywhere, but every phone order costs 1% battery.
- Rig upgrades unlock in stages:
  1. Limit and stop orders.
  2. Candle charts, 1-year history, P/E and analyst ratings.
  3. An order-flow meter and earnings whispers.

**A living market: dynamic events and news**
- Stories unfold over days and move prices and fundamentals:
  - **IPOs:** private companies file, run a roadshow (the price range moves with demand), then list as new tickers. Some withdraw. You can request shares at the IPO price; hot deals are oversubscribed and only partly filled.
  - **Takeovers:** rumours, then an agreed bid. The target trades just under the offer until the deal closes and shareholders are paid out. Some deals collapse.
  - Also: controversies and investigations, demand booms and slumps for a company's products, partnerships, CEO changes, profit warnings, buybacks, special dividends, share sales, stock splits and bankruptcies.
- **The economy:** the central bank meets on the 2nd Wednesday of each month, and a jobs report comes out on the 1st Friday. Rate moves hit sectors differently and change your savings rate and loan costs.
- **Personal loans** from Harbor Bank (signed in person with Sam, the loan officer):
  - borrow from $500 up to a limit set by your credit score and net worth, over 6, 12 or 24 months;
  - the rate is the central bank rate plus a spread for your credit score, and a little less if Sam counts you as a friend;
  - interest accrues daily, and the monthly payment is collected on the 1st from checking, then savings. Paying early is free;
  - a missed payment costs $35 and lowers your credit score (300-850). Three in a row is a default: the bank seizes your savings and won't lend to you for six months;
  - the loan counts against your net worth, and the bank app shows it and takes repayments anywhere.
- Every story is written up in *The Ledger* with a full article. Major news about stocks you hold, IPOs and deals arrives as a "BREAKING" notification.

**The computer and the phone**
- The home computer is a locked-down browser. Its pinned tabs are the town's websites:
  - **TickerTrade** (trading and IPO requests);
  - **The Ledger** (news);
  - **Chat** (messages);
  - **Market Pulse** (indices, movers, IPO calendar, deals, earnings, economy);
  - **BizPortal** (your company);
  - **Bazaar** (shopping);
  - **Friendbook** (contacts);
  - **Planner** (calendar and goals).
- The phone runs the same features as apps with layouts designed for its small screen, plus a **Harbor Bank** app and **Settings**:
  - The bank app shows checking, savings, IPO money on hold and your company's account.
  - It handles transfers, owner draws and repayments on personal and business loans, shows your credit score, and keeps a full statement.
- **Messages sync:** a conversation started on the phone continues on the computer and vice versa. Quick replies cover chatting, tips, "where are you?", meeting up, work and story talk. People reply after a few minutes, or the next morning if they were asleep.
- **Battery:** the phone drains on standby and faster while you're using it. It charges at home and at your office, and The Daily Grind sells a quick charge for $3. Bazaar sells power banks and the longer-lasting Pear Phone Pro. A dead phone can't trade, text or receive notifications, except at home where the computer picks them up.

**Time**
- The clock runs in real time: 1x = 2 in-game minutes per second. Speeds are pause, 1x, 3x and 6x.
- The market is open 9:30-16:00 on weekdays, with holidays.
- Travel, conversations and interviews cost time. You can sleep or skip the weekend.

**The city map**
- 9 locations, each with its own opening hours, travel time, shop and actions:
  - Home
  - The Daily Grind (café)
  - Stock Exchange
  - Corporate Tower
  - The Bull & Bear (bar)
  - Riverside Park
  - Harbor Bank
  - Grand Hall
  - Your Office (appears once you rent one)
- Every place is an animated 2.5D room; see *Locations (2.5D)* below. People are 2.5D too: shaded three-quarter-view figures that get smaller further back in the room, are lit from the side the room's lamps, windows or sun are on, cast shadows away from the light, show reflections on polished floors, breathe and blink, and wave when they have something to tell you. Every character has their own face, matching in the room and in dialogue: head shape, brows (bushy, arched, stern, worried, one cocked), a nose that can break the line of the cheek, a resting smile, grin, smirk or frown, eye colour, and marks like freckles, moles, blush, lipstick, eyeshadow, tired eyes and laugh lines.
- **Dividend**, Uncle Walt's orange tabby, lives at home. She wanders the floor, eats at her bowls in the morning, naps in the sunbeam, sits on your desk in front of the screens and sleeps on the bed at night. Tap her and she purrs.
- Faces on the map pins show who you know is at each place right now. Busy places show six people at a time, with a button to see the rest.

**People and relationships**
- 32 characters, each with a schedule, gift likes and dislikes, and small talk for every relationship tier.
- **The story cast (12)** each has a storyline of 3-5 beats:
  - 5 CEOs of companies you can invest in;
  - a rival hedge-fund manager;
  - a meme-stock streamer;
  - your uncle's old broker friend;
  - a bartender, a journalist, a loan officer and a software engineer.
- **The wider town (20)** each has a short two-beat storyline:
  - 6 more CEOs, so 11 of the 16 original companies now have a CEO you can meet: Harbor Bank, Voltcell, Sprout Organics, QuantaChip, Thread & Co. and Lumen Clinics;
  - a quant analyst, a retired teacher who invests in dividend stocks, a barista, a violinist who runs the Grand Hall, a food-truck chef, an exchange intern, a bank security guard, a venture capitalist, a cab driver, a securities regulator, a serial startup founder, a gallery owner, a retired trader who plays chess for money, and a finance podcaster.
  - Several of them can be hired with their own perks, invest in your company, or give market tips.
- Relationship tiers run Stranger → Acquaintance → Friend → Close Friend → Confidant. Reaching the two deepest tiers requires sharing story moments with that character.
- Talking to people unlocks market tips (some wrong), invites, phone messages, investments in your company, and the chance to hire them.
- **Ownership matters:**
  - 1% of a company gets the CEO's attention.
  - 5% earns investor briefings, which hint at the next earnings.
  - Story votes, such as the Pixelpop takeover, can hinge on your stake.

**Your own company**
- Register it at Harbor Bank and choose a sector: Software, Fintech, Games & Media, Food or Fashion.
- **Hiring:**
  - Strangers come from a weekly job board. They have hidden traits (Workaholic, Leaker, Visionary…) that an interview reveals.
  - Friends become hireable through their storylines and bring unique perks.
  - Each offer is a salary plus optional equity, which dilutes your stake.
- **Running it:** a weekly simulation covers product development, quality, customers, brand, morale, raise requests, viral moments, bugs and competitors. You set the strategy focus and the marketing budget, and upgrade the office.
- **Funding:** bank loans and angel investments from wealthy friends.
- **IPO:** work through the readiness checklist, run a roadshow (choose your float, demand depends on hype), ring the bell, and watch your own ticker trade on the VENTURE board. A rival may short it.

**Story year + sandbox**
- Four chapters (one per quarter), each with goals and cash rewards.
- Scripted events include:
  - a Chamber mixer;
  - a biotech trial result;
  - a meme-stock collapse;
  - a corporate scandal;
  - a takeover vote;
  - a September crash;
  - the Winter Gala.
- An Annual Report closes the year, then the market keeps running.

**Also included:** a savings account with monthly interest, 3 save slots with autosave (daily, on sleep, and when the app is backgrounded), sound effects synthesized in code, and an on-screen pixel keyboard.

**Music:** 10 lo-fi hip hop tracks on shuffle, synthesized in code (`Core/Audio/Lofi.cs`), each exactly 2 minutes long. Each track has its own key, tempo, jazzy chord progression, swung boom-bap groove and lead (electric piano, plucked guitar or flute). Each runs intro, groove, melody, break, reprise and outro, with a dusty low-pass, tape wobble and vinyl crackle, plus rain on two of them. Every track plays once before any repeats, and the same track never plays twice in a row. Tracks are rendered on a worker thread just before they're needed. Settings shows what's playing and has a *Next* button.

---

## Opening the project

1. Install **Unity 6 LTS** (`6000.0.x`) with **Android Build Support** (SDK, NDK and OpenJDK) via Unity Hub. Unity 2022.3 LTS also works.
2. In Unity Hub, click **Add → Add project from disk** and choose this folder. If Hub warns about the editor version, pick your installed 6000.0.x.
3. On first open, `Assets/TickerTown/Editor/ProjectSetup.cs` configures the project automatically:
   - product name `Ticker Town`, package `com.tickertown.game`;
   - landscape only, IL2CPP, ARM64;
   - creates `Assets/Scenes/Main.unity` and adds it to Build Settings.

   You can re-run this at any time with **Ticker Town ▸ Configure Project**.
4. Press **Play**. The game starts even in an empty scene, because the host spawns itself.

> **Input note:** the game reads `UnityEngine.Input` (the legacy input manager). If your project was set to *Input System Package (New)* only, the setup switches *Active Input Handling* to **Both**. Restart the editor when it asks.

### Controls
- **Touch or mouse:** tap everything; drag to scroll lists.
- **Android back / Esc:** go back or close.
- **Space (desktop):** pause or resume the clock.
- **Physical keyboard:** works in name entry.

## Building the APK

**Without Unity:** `android/build-apk.sh` builds a signed APK of the same game with .NET for Android (see [`android/README.md`](android/README.md)). A prebuilt `TickerTown.apk` ships alongside this project.

**With Unity:** choose **Ticker Town ▸ Build Android APK**. It switches the build target to Android if needed and writes `Builds/Android/TickerTown.apk`. You can also use **File ▸ Build Settings ▸ Android ▸ Build**.

For a Play Store release, set up a keystore under *Player Settings ▸ Publishing Settings* and build an App Bundle (`.aab`).

---

## How it's built

```
Assets/TickerTown/
  Core/      Plain C# (asmdef with noEngineReferences). The entire game:
    Engine/    480x270 framebuffer, palette, bitmap fonts, immediate-mode UI, input, RNG, formatting
    Art/       Pixel art: generated portraits, 2.5D figures (Figures.cs), icons, the city map; ArtStore + Stage draw
               the pre-rendered 2.5D locations (procedural painters remain as a fallback)
    Sim/       Calendar, market model, orders, positions, news, market events (IPOs, deals, macro...), bank types
    Social/    Characters, schedules, relationships, gifts, dialogue script parser/runner
    Story/     Chapters, goals, scripted events and triggers
    Company/   Your company: staff, candidates, weekly sim, funding, IPO math
    Content/   The data: companies, characters, dialogue scripts, IPO pipeline and event text
    Scenes/    Title, home, map, locations, dialogue, browser (home computer), phone, company, IPO, report...
      Views/   The sites/apps, each with a desktop and a phone layout: trade, news, chat, markets, biz, shop, people, planner, bank, settings
    Save/      JSON DOM + writer/parser (Unity has no System.Text.Json)
    Audio/     Synth for the sound effects; Lofi: the 10 shuffled lo-fi tracks and the Jukebox shuffle
    World.cs   Game state + rules (time, trading, social, story effects, company hooks, save/load)
    Game.cs    Scene stack, clock speed, story interruptions, toasts, autosave
  Resources/TTArt/  Exported location art: PNGs stored as .bytes plus manifest.bytes (generated, see below)
  Unity/     The only MonoBehaviour (GameHost) + UnityPlatform (files, audio, art assets)
  Editor/    ProjectSetup: Android configuration and the APK build menu
tools/
  art/        2.5D location art written in pxl (lib.px.js + locations/*.px.js) and its exporter
  pxl/        vendored copy of crsolver/claude-pxl (MIT), the pixel-art DSL used by tools/art
  Headless/   dotnet console: screenshots, year simulation, autoplay bot
  Tests/      xunit tests for the core
  UnityCheck/ compiles Core + Unity shell against UnityEngine reference assemblies
android/
  TickerTown.Android/  native .NET for Android host (no Unity): framebuffer view, input, audio, saves
  build-apk.sh         builds dist/TickerTown.apk
```

**Locations (2.5D).** Every place is a pre-rendered room drawn with a one-point perspective camera in [pxl](https://github.com/crsolver/claude-pxl), lit for four times of day (night, morning, day, evening). At runtime `Stage` composites, in order:
1. the sky, scrolling clouds and skyline behind any windows;
2. the room;
3. animated details (steam, neon, screens, water, a ceiling fan, falling ticker slips...);
4. live overlays drawn by the game (the exchange's price board, wall clocks, the bar's TV and the boardroom TV, your office's name plate, the home computer's monitors for your rig level, Uncle Walt's photo, event banners, elevator floor numbers);
5. props and people, sorted by depth so characters can stand behind counters and tables;
6. moving ambient light: flickering lamps, sun shafts that dim as clouds pass, dust motes, sweeping spotlights and fireflies.

Staff have their own places (Luca behind the café counter, Rosa behind the bar, Sam at the loans desk, Hugo in his food truck, Nina on stage...). If the art is missing, the old procedural painters are used instead.

**Rendering.** `Game.Frame()` draws into a 480x270 RGBA framebuffer. `GameHost` uploads it to a point-filtered texture and draws it scaled to the screen's safe area. On 1080p-tall phones that is an exact 4x scale. There are no sprites, Canvas or TextMeshPro, so nothing depends on render pipelines.

### Adding content
- **Companies:** `Core/Content/Companies.cs`.
- **Characters:** `Core/Content/Characters.cs` (story cast) and `Core/Content/Townsfolk.cs` (wider town, with dialogue in `TownsfolkScripts.cs`). Each one is defined by:
  - a `Look` (skin, hair style and colour, outfit, glasses, beard, accessory, and the face: head shape, eyes, brows, nose, mouth, eye colour and marks), from which the portrait and the 2.5D figure (`Core/Art/Figures.cs`) are generated;
  - a schedule, gift preferences, small talk and an optional hire profile.
- **Dialogue:** `Core/Content/Scripts.cs`, in a small script format:
  ```
  === node_id
  theo: A line.                 theo.happy: A line with an expression.
  narr: Narration.              you: The player speaks.
  ~ rel theo 5 ; flag some_flag ; cash -100 ; news NMBS 0.05 Headline text
  ? rel theo >= 35 -> other_node
  * [cash >= 8000] A choice -> target_node {rel penny 10 ; flag helped}
  -> end
  ```
  - **Effects:** `rel`, `flag`/`unflag`, `cash`, `met`, `rig`, `news`, `growth`, `setday`, `var`, `msg`, `sfx`, `time`, `call`.
  - **Conditions** (joined with `&`, negated with `!`): `flag`, `rel`, `cash`, `nw`, `own`, `holds`, `chapter`, `company`, `listed`, `hired`, `met`, `done`.
- **Story events:** `Core/Story/Story.cs`. Each event has a trigger (talk, arrive, cutscene, world or phone) and a condition lambda.
- **Market events:** `Core/Sim/MarketEvents.cs` holds the event stories and their odds. `Core/Content/MarketContent.cs` holds the private companies waiting to IPO and the headline text.
- **Location art:** edit `tools/art/locations/<place>.px.js` (shared helpers for the camera, rooms, furniture, plants, windows and lighting are in `tools/art/lib.px.js`). Then export and look at the result in the game:
  ```bash
  node tools/art/export.mjs                  # all locations -> Assets/TickerTown/Resources/TTArt (needs Node 22.18+)
  tools/art/review.sh cafe                   # re-export one file and render it at every time of day (tools/art/out/stage)
  ```
  The cat's poses are drawn in `tools/art/cat.px.js` (four sizes for depth); each home's `pet` spots say where she can go. Each file sets `LAYOUT`. It lists the props that people can stand behind, the animations, lights, sun shafts, things that move across the scene, where people stand (`who` reserves a spot for staff), tap areas, and anchors for the live overlays. The exporter warns about see-through pixels that aren't on a window.
- **Sites and apps:** subclass `AppView` in `Core/Scenes/Views/`, draw both layouts (`Compact` is true on the phone), and register the id in `AppView.Create`, `BrowserScene.Sites` and/or `PhoneScene.Apps`.

## Development tools (no Unity required)

You need the .NET 8 SDK.

```bash
tools/verify.sh                                              # everything below in one go
dotnet test tools/Tests                                      # 87 unit tests
dotnet run -c Release --project tools/Headless -- sim 4      # simulate 4 market-years, print stats
dotnet run -c Release --project tools/Headless -- autoplay 4 # bot plays 4 full years; renders every scene, site and app tab monthly
dotnet run -c Release --project tools/Headless -- uiflow     # taps through the real UI: new game -> computer -> travel -> meet -> phone texts/trades/battery -> synced chat on the computer -> save/load -> found company -> hire -> bank app -> IPO
dotnet run -c Release --project tools/Headless -- screens out # PNG screenshot of every screen
dotnet run -c Release --project tools/Headless -- stage out  # every 2.5D room at all four times of day, with a crowd
dotnet run -c Release --project tools/Headless -- stagebench # per-room frame time
dotnet run -c Release --project tools/Headless -- figures out/figures.png # every character as a 2.5D figure, both light sides, sizes and frames
dotnet run -c Release --project tools/Headless -- faces out/faces.png 0 8   # portraits beside close-ups of the figures' faces (8 characters from #0)
dotnet run -c Release --project tools/Headless -- portraits out/portraits.png [Happy] # every portrait in one grid, optionally with an expression
dotnet run -c Release --project tools/Headless -- cat out/cat # watch the house cat in each home for a few minutes
dotnet run -c Release --project tools/Headless -- music out/music # render the 10 lo-fi tracks to WAV files
dotnet build tools/UnityCheck                                # compile-check against UnityEngine
```

Save files are written to `Application.persistentDataPath` as `save0.json`…`save2.json`, along with small `meta*.json` slot summaries and `settings.json`.

## Status / known limitations
- **Verified without Unity:** everything in Core, through unit tests, multi-year simulations, the autoplay bot (which renders every scene and round-trips saves every month), an end-to-end UI test that drives the real screens by tapping, and screenshots. The Unity runtime shell is compile-checked against UnityEngine 2021.3 reference assemblies.
- **Android (native .NET build):** the APK was installed and run on an Android 9 emulator in software mode. It launched, rendered, and accepted taps, keyboard typing and the back button. It went through the prologue, the computer and the phone, and it saved when sent to the background and resumed with "Continue" after a restart. Sound wasn't checked because the emulator had no audio device.
- **Not yet verified:** the game has not been run inside the Unity editor or on a physical Android device. Touch feel, scaling on unusual aspect ratios and performance should get a quick pass on hardware. The editor setup script (`ProjectSetup.cs`) could not be compiled here and was reviewed by hand.
