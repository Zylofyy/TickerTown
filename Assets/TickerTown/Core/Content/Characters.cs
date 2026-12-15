using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>The cast of Ticker Town: the twelve story characters below plus <see cref="Townsfolk"/>.</summary>
    public static class Characters
    {
        static ScheduleSlot S(int days, int from, int to, string loc) => new ScheduleSlot(days, from, to, loc);
        const int Mon = ScheduleSlot.Mon, Tue = ScheduleSlot.Tue, Wed = ScheduleSlot.Wed, Thu = ScheduleSlot.Thu, Fri = ScheduleSlot.Fri, Sat = ScheduleSlot.Sat, Sun = ScheduleSlot.Sun;
        const int Weekdays = ScheduleSlot.Weekdays, Weekend = ScheduleSlot.Weekend;

        public static readonly List<CharacterDef> All = new List<CharacterDef>
        {
            new CharacterDef
            {
                Id = "theo", Gate59 = "done theo_walt", Gate84 = "done theo_walt", Name = "Theo Grant", Short = "Theo", Title = "Floor Broker",
                Bio = "Forty years on the exchange floor. Knew your uncle Walt. Distrusts algorithms, loves cigars.",
                Look = new Look { Skin = 2, Hair = HairStyle.Bald, HairColor = 5, Face = 2, Beard = 2, Glasses = 1, Outfit = Outfit.Vest, Cloth = Pal.Brown, Cloth2 = Pal.DarkRed, Accessory = Accessory.Cap, Age = 2, Pants = Pal.Umber, Bg = Pal.Teal, Brow = BrowStyle.Thick, Nose = NoseStyle.Big, Mouth = MouthStyle.Smirk, Marks = FaceMark.Bags | FaceMark.Laugh, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 9, 16, "exchange"), S(Weekdays, 17, 21, "bar"), S(Sat, 8, 11, "park") },
                Loves = new[] { "cigar", "book" }, Likes = new[] { "coffee", "wine" }, Dislikes = new[] { "gadget" },
                GivesTips = true, Reliability = 0.75, InvestCap = 150000,
                Hire = new HireProfile { Role = Role.Finance, Skill = 8, Salary = 45000, Perk = "underwriter", PerkName = "Old Connections", PerkDesc = "Theo can underwrite your IPO and boosts IPO readiness.", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Hm? Oh, you're new. Keep your elbows in on the floor, kid.", "The bell rings at nine-thirty. Don't be late, the market never waits." },
                    new[] { "Walt used to say: 'Cut your losers, ride your winners.' Easier said than done.", "These kids with their phone apps. In my day we used our lungs!" },
                    new[] { "You're getting the hang of it, $name. I can see it in how you sit.", "The tape tells a story. Learn to read it and you'll never be lonely." },
                    new[] { "Your uncle would be proud. Don't tell anyone I said that, I have a reputation.", "Fancy a cigar after the close? On me this time." },
                    new[] { "When I retire, I want you to have my old trading jacket. It's lucky. Mostly.", "Forty years, and the best trade I ever made was taking you under my wing." },
                },
                TipIntro = new[] { "The floor's been buzzing.", "An old friend at the clearing house says...", "My gut tells me..." },
            },
            new CharacterDef
            {
                Id = "penny", Gate59 = "done penny_crisis", Gate84 = "done penny_payback", Name = "Penny Park", Short = "Penny", Title = "Day Trader & Streamer",
                Bio = "Streams her trades to 40,000 followers. Loves volatility, memes and pastries. Hates reading 10-Ks.",
                Look = new Look { Skin = 0, Hair = HairStyle.Ponytail, HairColor = 7, Face = 0, Eyes = 1, Outfit = Outfit.Hoodie, Cloth = Pal.Gold, Cloth2 = Pal.White, Accessory = Accessory.Headphones, Pants = Pal.DeepBlue, Bg = Pal.Plum, Brow = BrowStyle.Normal, Nose = NoseStyle.Upturned, Mouth = MouthStyle.Grin, Marks = FaceMark.Freckles | FaceMark.Blush | FaceMark.Lashes, Iris = EyeColor.Amber },
                Schedule = { S(Weekdays, 7, 10, "cafe"), S(Weekend, 10, 14, "cafe"), S(Fri | Sat, 19, 23, "bar"), S(Sun, 15, 18, "park") },
                Loves = new[] { "gadget", "tickets" }, Likes = new[] { "pastry", "coffee" }, Dislikes = new[] { "book" },
                GivesTips = true, Reliability = 0.45, InvestCap = 20000,
                Hire = new HireProfile { Role = Role.Marketing, Skill = 7, Salary = 68000, Perk = "hype", PerkName = "Hype Machine", PerkDesc = "+20% IPO demand and faster customer growth.", NeedFlag = "penny_saved", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Oh hey! Sorry, I'm live right now. Say hi to chat!", "GLDE is gonna MOON. Trust. Or don't. Not financial advice!" },
                    new[] { "Chat says you have 'serious investor energy'. That's a compliment. I think.", "I made 40% yesterday and lost 45% today. Math is fake." },
                    new[] { "Okay you're officially my trading buddy. That means you have to watch my streams.", "Do you ever just... buy something because the logo is cute? No? Just me?" },
                    new[] { "Real talk, you're the only one who doesn't laugh when I talk charts.", "My mom finally asked what I do for a living. I said 'vibes'. She was not amused." },
                    new[] { "If I ever make it big, you're getting a shout-out in my retirement stream.", "You know what? You make this whole crazy market feel less lonely." },
                },
                TipIntro = new[] { "Okay okay okay, chat is going CRAZY about this one:", "My Discord is saying...", "I have a feeling. A big one." },
            },
            new CharacterDef
            {
                Id = "rosa", Gate59 = "done rosa_dream", Gate84 = "done rosa_dream", Name = "Rosa Delgado", Short = "Rosa", Title = "Bartender",
                Bio = "Runs the bar at the Bull & Bear. Hears every secret in town and keeps most of them.",
                Look = new Look { Skin = 1, Hair = HairStyle.Long, HairColor = 1, Face = 1, Eyes = 1, Outfit = Outfit.Apron, Cloth = Pal.DarkRed, Cloth2 = Pal.White, Accessory = Accessory.Earrings, Pants = Pal.Ink, Bg = Pal.DarkBrown, Brow = BrowStyle.Arched, Nose = NoseStyle.Straight, Mouth = MouthStyle.Smirk, Marks = FaceMark.Lipstick | FaceMark.Lashes | FaceMark.Mole, Lip = Pal.DarkRed, Mole = 0, Iris = EyeColor.Brown },
                Schedule = { S(Tue | Wed | Thu | Fri | Sat | Sun, 17, 24, "bar"), S(Mon, 10, 13, "park") },
                Loves = new[] { "flowers", "tickets" }, Likes = new[] { "wine", "plant" }, Dislikes = new[] { "cigar" },
                GivesTips = true, Reliability = 0.7, InvestCap = 0,
                Hire = new HireProfile { Role = Role.Ops, Skill = 8, Salary = 78000, Perk = "spirit", PerkName = "Team Spirit", PerkDesc = "+10 morale for everyone at the company.", NeedFlag = "rosa_hireable", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "What'll it be? We've got a special on the 'Margin Call'. It's mostly tequila.", "First time here? Rule one: never trust a trader who's buying rounds." },
                    new[] { "The usual? I'm starting to remember faces. Yours isn't bad.", "Funny how people talk when they've had two drinks. Funnier what they say after three." },
                    new[] { "You want to know who's nervous this week? Watch who tips big.", "Some nights I think about opening my own place. Somewhere with good light." },
                    new[] { "You're one of the good ones, $name. Don't let this town change that.", "I saved another month's rent toward my own bar. One day." },
                    new[] { "If this place ever burned down I'd save the cash register and you. In that order. Kidding.", "You know you can always come here just to sit. No drink required." },
                },
                TipIntro = new[] { "A couple of suits were whispering at table four...", "You didn't hear this from me.", "Someone had a few too many last night and let slip..." },
            },
            new CharacterDef
            {
                Id = "marcus", Gate59 = "done marcus_walt", Gate84 = "flag marcus_truce", Name = "Marcus Vale", Short = "Marcus", Title = "Hedge Fund Manager",
                Bio = "Runs Vale Capital. Famous short-seller. Wears a watch worth more than most houses.",
                Look = new Look { Skin = 0, Hair = HairStyle.Slick, HairColor = 0, Face = 2, Eyes = 2, Beard = 1, Outfit = Outfit.Suit, Cloth = Pal.Ink, Cloth2 = Pal.Red, Age = 1, Pants = Pal.Ink, Bg = Pal.Slate, Brow = BrowStyle.Cocked, Nose = NoseStyle.Straight, Mouth = MouthStyle.Smirk, Iris = EyeColor.Gray },
                Schedule = { S(Tue | Thu, 9, 16, "exchange"), S(Mon | Wed | Fri, 10, 16, "tower"), S(Thu | Fri, 18, 22, "bar"), S(Sat, 7, 9, "park") },
                Loves = new[] { "watch", "wine" }, Likes = new[] { "cigar" }, Dislikes = new[] { "pastry", "flowers" },
                GivesTips = true, Reliability = 0.65, InvestCap = 2000000,
                Hire = new HireProfile { Role = Role.Sales, Skill = 9, Salary = 160000, Perk = "closer", PerkName = "The Closer", PerkDesc = "+15% revenue from every customer.", NeedFlag = "marcus_truce", NeedRel = 60 },
                SmallTalk = new[]
                {
                    new[] { "Do I know you? No. Should I? Also no.", "Retail money. How adorable." },
                    new[] { "You again. You're either persistent or lost.", "Every bubble needs believers. Thank you for your service." },
                    new[] { "Alright, I'll admit it. You've got instincts. Raw, but there.", "You want to know my secret? I assume everyone is lying. Saves time." },
                    new[] { "I don't have friends, $name. I have... people I don't short.", "My father ran this fund before me. He never once said 'well done'." },
                    new[] { "If you ever repeat this I'll deny it: I'm glad you came to this town.", "Funny. I used to think winning was the point." },
                },
                TipIntro = new[] { "Consider this a free lesson:", "My analysts ran the numbers.", "I'm only telling you because it amuses me." },
            },
            new CharacterDef
            {
                Id = "jules", Gate59 = "done jules_ptlx", Gate84 = "done jules_quit", Name = "Jules Moreau", Short = "Jules", Title = "Reporter, The Ledger",
                Bio = "Business reporter at the Ticker Town Ledger. Chasing the story that will make their name.",
                Look = new Look { Skin = 3, Hair = HairStyle.Curly, HairColor = 0, Face = 1, Eyes = 0, Glasses = 2, Outfit = Outfit.Turtleneck, Cloth = Pal.Rust, Cloth2 = Pal.White, Pants = Pal.Navy, Bg = Pal.Forest, Brow = BrowStyle.Arched, Nose = NoseStyle.Button, Mouth = MouthStyle.Smile, Marks = FaceMark.Mole, Mole = 1, Iris = EyeColor.Brown },
                Schedule = { S(Mon | Wed | Fri, 7, 11, "cafe"), S(Tue | Thu, 12, 17, "exchange"), S(Sat, 9, 13, "park"), S(Wed | Sat, 20, 23, "bar") },
                Loves = new[] { "book", "coffee" }, Likes = new[] { "tickets", "pastry" }, Dislikes = new[] { "watch" },
                GivesTips = true, Reliability = 0.8, InvestCap = 0,
                Hire = new HireProfile { Role = Role.Marketing, Skill = 8, Salary = 85000, Perk = "press", PerkName = "Press Darling", PerkDesc = "+15 brand and better IPO coverage.", NeedFlag = "jules_quit", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Jules Moreau, the Ledger. Got a comment on today's market? No? Fair.", "Everyone in this town has a secret. My job is the paperwork." },
                    new[] { "My editor wants 'fluff pieces'. I want the truth. We compromise: I write fluff.", "Off the record, the markets are mostly feelings with spreadsheets attached." },
                    new[] { "You're a decent source, $name. I mean that as the highest compliment.", "I've been following a paper trail. It leads somewhere big." },
                    new[] { "Sometimes I wonder if anyone reads past the headline.", "Thanks for listening to me rant. Most people's eyes glaze over at 'filing'." },
                    new[] { "If I ever win an award, I'm thanking you in the speech. Anonymously.", "You're the one person in this town I don't fact-check." },
                },
                TipIntro = new[] { "Off the record:", "I've seen a draft that hasn't run yet.", "My sources say..." },
            },
            new CharacterDef
            {
                Id = "sam", Gate59 = "done sam_bonsai", Gate84 = "done sam_dilemma", Name = "Sam Ito", Short = "Sam", Title = "Loan Officer, Harbor Bank",
                Bio = "Careful, kind, and fluent in spreadsheets. Grows bonsai trees on the office windowsill.",
                Look = new Look { Skin = 0, Hair = HairStyle.SidePart, HairColor = 0, Face = 0, Eyes = 0, Glasses = 2, Outfit = Outfit.Suit, Cloth = Pal.Steel, Cloth2 = Pal.Blue, Pants = Pal.Slate, Bg = Pal.DeepBlue, Brow = BrowStyle.Worried, Nose = NoseStyle.Button, Mouth = MouthStyle.Smile, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 9, 17, "bank"), S(Sat, 9, 12, "cafe"), S(Sun, 9, 12, "park") },
                Loves = new[] { "plant", "pastry" }, Likes = new[] { "book", "coffee" }, Dislikes = new[] { "cigar" },
                GivesTips = true, Reliability = 0.6, InvestCap = 0,
                Hire = new HireProfile { Role = Role.Finance, Skill = 7, Salary = 92000, Perk = "banker", PerkName = "Inside Banker", PerkDesc = "Halves the interest rate on company loans.", NeedFlag = "sam_hireable", NeedRel = 60 },
                SmallTalk = new[]
                {
                    new[] { "Welcome to Harbor Bank. Please take a number. Oh, there's no one else. Hi!", "I recommend reading the fine print. I wrote some of it." },
                    new[] { "Did you know compound interest is the eighth wonder of the world? I have a mug.", "My bonsai turned five today. I got it a tiny cake. Is that weird?" },
                    new[] { "You can call me Sam, by the way. 'Mr. Ito' is my dad. And he's a dentist.", "I ran a spreadsheet of your progress. Very impressive slope." },
                    new[] { "Honestly, the bank can be lonely. Nobody's happy to see the loan guy.", "I'd lend you my last dollar. At a very fair rate." },
                    new[] { "I named my newest bonsai after you. It's thriving.", "Whatever you build, $name, I want to be part of it." },
                },
                TipIntro = new[] { "I shouldn't say, but our credit desk noticed...", "Loan applications tell you a lot.", "From the numbers I see at the bank..." },
            },
            new CharacterDef
            {
                Id = "priya", Gate59 = "done priya_quit", Gate84 = "done priya_quit", Name = "Priya Nair", Short = "Priya", Title = "Software Engineer",
                Bio = "Brilliant engineer burned out at Nimbus Systems. Codes at the cafe every evening. Dreams of building her own product.",
                Look = new Look { Skin = 2, Hair = HairStyle.Bun, HairColor = 0, Face = 1, Eyes = 1, Glasses = 1, Outfit = Outfit.Hoodie, Cloth = Pal.Green, Cloth2 = Pal.White, Pants = Pal.Navy, Bg = Pal.Teal, Brow = BrowStyle.Stern, Nose = NoseStyle.Straight, Mouth = MouthStyle.Neutral, Marks = FaceMark.Bags, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 17, 22, "cafe"), S(Sat, 10, 14, "park"), S(Sun, 13, 19, "cafe") },
                Loves = new[] { "gadget", "coffee" }, Likes = new[] { "book", "plant" }, Dislikes = new[] { "wine" },
                GivesTips = true, Reliability = 0.6, InvestCap = 0,
                Hire = new HireProfile { Role = Role.Engineering, Skill = 9, Salary = 115000, Perk = "cofounder", PerkName = "Co-founder", PerkDesc = "+20% product speed and +15 quality.", NeedFlag = "priya_open", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Sorry, in the zone. Hi. Bye. Unless you know what a race condition is.", "Nimbus is a great place to work if you love meetings about meetings." },
                    new[] { "I have 14 side projects. Zero of them finished. It's a lifestyle.", "Coffee number three. Don't judge me." },
                    new[] { "You actually listen when I talk about code. That's rare, $name.", "Sometimes I sketch app ideas on napkins. Rosa keeps them for me." },
                    new[] { "If I ever start something, I'd want someone like you running it.", "I quit my job in my head about twelve times a day." },
                    new[] { "You know what I like about you? You make wild ideas sound possible.", "Let's build something that outlives both of us." },
                },
                TipIntro = new[] { "Tech gossip from my old team:", "Engineers talk. Here's what I heard:", "Friend-of-a-friend at a supplier says..." },
            },
            new CharacterDef
            {
                Id = "vera", Gate59 = "done vera_pxpg", Gate84 = "done vera_board", Name = "Vera Lin", Short = "Vera", Title = "CEO, Nimbus Systems",
                Bio = "Built Nimbus from a garage into the town's most valuable company. Precise, ambitious and impossible to read.",
                Look = new Look { Skin = 0, Hair = HairStyle.Bob, HairColor = 0, Face = 1, Eyes = 2, Outfit = Outfit.Blazer, Cloth = Pal.White, Cloth2 = Pal.Ink, Accessory = Accessory.Earrings, Skirt = true, Pants = Pal.Ink, Bg = Pal.Navy, Brow = BrowStyle.Thin, Nose = NoseStyle.Straight, Mouth = MouthStyle.Stern, Marks = FaceMark.Lipstick | FaceMark.Lashes, Lip = Pal.Red },
                Schedule = { S(Weekdays, 9, 18, "tower"), S(Thu, 19, 22, "bar") },
                Loves = new[] { "watch", "gadget" }, Likes = new[] { "wine" }, Dislikes = new[] { "pastry" },
                Company = "NMBS", InvestCap = 1500000, Hidden = true,
                SmallTalk = new[]
                {
                    new[] { "I have four minutes. Make them count.", "Nimbus doesn't do small talk. Neither do I." },
                    new[] { "You're the one buying our stock. I notice these things.", "Growth is a habit. So is complacency." },
                    new[] { "Most investors want quarterly numbers. You ask about the long game. Refreshing.", "Our board is... cautious. I find caution expensive." },
                    new[] { "I don't trust easily, $name. Consider this a rare exception.", "I started Nimbus with a borrowed laptop and a stubborn streak." },
                    new[] { "When I'm gone, I want Nimbus to still be the best in this town. Help me make sure.", "You're one of maybe three people I'd call a friend." },
                },
            },
            new CharacterDef
            {
                Id = "gus", Gate59 = "done gus_vote", Gate84 = "done gus_dinner", Name = "Gus Okafor", Short = "Gus", Title = "CEO, Okafor Foods",
                Bio = "Third-generation head of Okafor Foods. Big laugh, bigger heart. Worried about who will take over.",
                Look = new Look { Skin = 3, Hair = HairStyle.Short, HairColor = 5, Face = 0, Eyes = 0, Beard = 3, Outfit = Outfit.Sweater, Cloth = Pal.Rust, Cloth2 = Pal.White, Age = 2, Pants = Pal.Umber, Bg = Pal.DarkBrown, Brow = BrowStyle.Thick, Nose = NoseStyle.Big, Mouth = MouthStyle.Grin, Marks = FaceMark.Laugh, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 8, 15, "tower"), S(Weekend, 8, 12, "park") },
                Loves = new[] { "pastry", "plant" }, Likes = new[] { "cigar", "coffee" }, Dislikes = new[] { "gadget" },
                Company = "OKFD", InvestCap = 400000, Hidden = true,
                SmallTalk = new[]
                {
                    new[] { "Ah, hello friend! Have you tried our new pepper sauce? Changes lives.", "My grandmother started this company with one pot. One pot!" },
                    new[] { "You remind me of my son. Ambitious. Hungry. Probably not eating enough.", "Dividends are like family dinners. Regular, warm, a little boring." },
                    new[] { "Come by the factory sometime. The smell of fresh bread fixes everything.", "My kids want me to retire. I want them to want the company." },
                    new[] { "You're good people, $name. My grandmother would have liked you.", "Sometimes I wonder if I'm holding on too long." },
                    new[] { "If anything happens to me, look after Okafor Foods for me, eh?", "Family isn't only blood. Sometimes it's who shows up." },
                },
            },
            new CharacterDef
            {
                Id = "helena", Gate59 = "done helena_result", Gate84 = "done helena_result", Name = "Dr. Helena Ruiz", Short = "Helena", Title = "CEO, HelixGen",
                Bio = "Brilliant geneticist running a tiny biotech with one big drug in trials. Terrible at investor relations.",
                Look = new Look { Skin = 1, Hair = HairStyle.Bun, HairColor = 2, Face = 1, Eyes = 0, Glasses = 1, Outfit = Outfit.LabCoat, Cloth2 = Pal.Blue, Age = 1, Pants = Pal.Slate, Bg = Pal.Teal, Brow = BrowStyle.Worried, Nose = NoseStyle.Straight, Mouth = MouthStyle.Frown, Marks = FaceMark.Bags, Iris = EyeColor.Green },
                Schedule = { S(Weekdays, 10, 18, "tower"), S(Sun, 9, 12, "park"), S(Tue, 19, 21, "cafe") },
                Loves = new[] { "book", "flowers" }, Likes = new[] { "tickets", "plant" }, Dislikes = new[] { "cigar" },
                Company = "HLXG", InvestCap = 0, Hidden = true,
                SmallTalk = new[]
                {
                    new[] { "Oh! Sorry, I was thinking about protein folding. Hello.", "Investors keep asking me for 'catchy slogans'. I gave them a peptide sequence." },
                    new[] { "Our trial is in phase three. That means more paperwork than science.", "Do you know how many mice I've named? Two hundred and twelve." },
                    new[] { "You actually asked about the science. Nobody asks about the science.", "Some nights I sleep at the lab. The couch there is very supportive." },
                    new[] { "My sister had the disease we're treating. That's why I do this.", "Thank you for believing in us, $name. It means more than the money." },
                    new[] { "When the trial results come, you'll be the first person I call. After my sister.", "You make me feel less crazy for trying." },
                },
            },
            new CharacterDef
            {
                Id = "rex", Gate59 = "done rex_tip", Gate84 = "done rex_fall", Name = "Rex Halvorsen", Short = "Rex", Title = "CEO, Petrolux Energy",
                Bio = "Loud, generous with other people's money, and very well connected. Petrolux's dividend is legendary. So are the rumours.",
                Look = new Look { Skin = 4, Hair = HairStyle.SidePart, HairColor = 4, Face = 2, Eyes = 2, Outfit = Outfit.Suit, Cloth = Pal.DarkBrown, Cloth2 = Pal.Gold, Age = 2, Pants = Pal.Umber, Bg = Pal.DarkRed, Brow = BrowStyle.Thick, Nose = NoseStyle.Big, Mouth = MouthStyle.Grin, Marks = FaceMark.Blush | FaceMark.Laugh, Iris = EyeColor.Blue },
                Schedule = { S(Weekdays, 10, 17, "tower"), S(Fri | Sat, 20, 24, "bar") },
                Loves = new[] { "cigar", "watch" }, Likes = new[] { "wine" }, Dislikes = new[] { "flowers", "book" },
                Company = "PTLX", InvestCap = 1000000, Hidden = true,
                SmallTalk = new[]
                {
                    new[] { "Ha! Another hungry young investor. I love the smell of ambition.", "Energy makes the world go round. Literally. Look it up." },
                    new[] { "You hold Petrolux? Smart. We pay our shareholders like royalty.", "The trick to business, kid, is knowing the right people. I know all of them." },
                    new[] { "Stick with me and you'll do fine. Better than fine.", "Regulators? Pfft. Pussycats with clipboards." },
                    new[] { "You and me, we understand each other. Winners.", "Let me tell you about a little opportunity... some other time." },
                    new[] { "I don't say this often: you're alright.", "Money comes and goes. Loyalty, that's the real currency." },
                },
            },
            new CharacterDef
            {
                Id = "maya", Gate59 = "done maya_trouble", Gate84 = "flag pixelpop_resolved", Name = "Maya Chen", Short = "Maya", Title = "CEO, Pixelpop Studios",
                Bio = "Made the cult hit 'Moss Knight' in her bedroom. Now runs a studio of 30 and is learning what 'burn rate' means.",
                Look = new Look { Skin = 0, Hair = HairStyle.Bob, HairColor = 8, Face = 0, Eyes = 1, Outfit = Outfit.TShirt, Cloth = Pal.Plum, Cloth2 = Pal.Lime, Pants = Pal.Ink, Bg = Pal.DeepBlue, Brow = BrowStyle.Normal, Nose = NoseStyle.Button, Mouth = MouthStyle.Smile, Marks = FaceMark.Shadow | FaceMark.Blush, Lip = Pal.Cyan },
                Schedule = { S(Mon | Tue | Wed | Thu, 11, 19, "tower"), S(Fri | Sat | Sun, 12, 16, "cafe"), S(Sat, 20, 24, "bar") },
                Loves = new[] { "tickets", "gadget" }, Likes = new[] { "coffee", "pastry" }, Dislikes = new[] { "watch" },
                Company = "PXPG", InvestCap = 0, Hidden = true,
                Hire = new HireProfile { Role = Role.Engineering, Skill = 8, Salary = 110000, Perk = "creative", PerkName = "Creative Director", PerkDesc = "+10 quality and a higher chance of going viral.", NeedFlag = "pixelpop_sold", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Hi! Have you played Moss Knight? It's okay if not. It's okay. It's fine.", "Running a company is like a boss fight where the boss is spreadsheets." },
                    new[] { "Our next game is going to be HUGE. Probably. Hopefully. Please.", "I have three hours of sleep and eleven ideas." },
                    new[] { "You're like a co-op partner, $name. Real ones help with the grind.", "The board wants a sequel. I want something new. Classic." },
                    new[] { "Sometimes I miss making games alone in my bedroom. No investors. No meetings.", "Thanks for not treating me like a kid with a lucky hit." },
                    new[] { "I'm putting you in the credits. Special thanks. Forever.", "Whatever happens to Pixelpop, I'm glad we met." },
                },
            },
        };

        static readonly Dictionary<string, CharacterDef> byId = new Dictionary<string, CharacterDef>();

        static Characters()
        {
            All.AddRange(Townsfolk.All);
            foreach (var c in All) byId[c.Id] = c;
        }

        public static CharacterDef Get(string id)
        {
            if (id == null) return null;
            byId.TryGetValue(id, out var c);
            return c;
        }

        public static CharacterDef CeoOf(string ticker)
        {
            foreach (var c in All) if (c.Company == ticker) return c;
            return null;
        }
    }
}
