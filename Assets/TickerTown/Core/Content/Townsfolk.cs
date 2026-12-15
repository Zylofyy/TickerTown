using System.Collections.Generic;

namespace TickerTown
{
    /// <summary>
    /// The wider cast: six CEOs of listed companies and fourteen townsfolk. Each has a schedule, gift tastes,
    /// small talk for every relationship tier and a short two-beat storyline (see TownsfolkScripts / Story).
    /// </summary>
    public static class Townsfolk
    {
        static ScheduleSlot S(int days, int from, int to, string loc) => new ScheduleSlot(days, from, to, loc);
        const int Mon = ScheduleSlot.Mon, Tue = ScheduleSlot.Tue, Wed = ScheduleSlot.Wed, Thu = ScheduleSlot.Thu, Fri = ScheduleSlot.Fri, Sat = ScheduleSlot.Sat, Sun = ScheduleSlot.Sun;
        const int Weekdays = ScheduleSlot.Weekdays, Weekend = ScheduleSlot.Weekend;

        /// <summary>Labels for each character's two story beats (Friend, then Close Friend).</summary>
        public static readonly Dictionary<string, string[]> Beats = new Dictionary<string, string[]>
        {
            { "edwin", new[] { "The stopped clock", "A banker's confession" } },
            { "ingrid", new[] { "The factory question", "Race at dawn" } },
            { "wren", new[] { "Oat milk economics", "Wren's garden" } },
            { "raj", new[] { "The big contract", "Raj's prototype" } },
            { "celeste", new[] { "Fashion week", "Something made for you" } },
            { "amara", new[] { "The new clinic", "Night shift" } },
            { "kenji", new[] { "Kenji's model", "The algorithm is off" } },
            { "dot", new[] { "Dot's portfolio", "Mrs. Kim's students" } },
            { "luca", new[] { "Luca's roastery", "Last call at the Grind?" } },
            { "nina", new[] { "Empty seats", "One last piece" } },
            { "hugo", new[] { "The truck broke down", "Hugo's news" } },
            { "zoe", new[] { "Zoe's thesis", "Graduation day" } },
            { "ben", new[] { "Ben's daughter", "Twenty years at the door" } },
            { "bea", new[] { "Pitch practice", "Bea's worst bet" } },
            { "malik", new[] { "A slow night", "Malik's next chapter" } },
            { "grace", new[] { "A friendly warning", "Grace is tired" } },
            { "arjun", new[] { "Friendly rivals", "Arjun's runway" } },
            { "sofia", new[] { "A painting for you", "Sofia's offer" } },
            { "abe", new[] { "A game of chess", "Abe and Walt" } },
            { "harper", new[] { "On the podcast", "Harper's scoop" } },
        };

        public static readonly List<CharacterDef> All = new List<CharacterDef>
        {
            // ======================================================== CEOs
            new CharacterDef
            {
                Id = "edwin", Name = "Edwin Marsh", Short = "Edwin", Title = "CEO, Harbor Bank",
                Bio = "Runs Harbor Bank from an office with a grandfather clock. Old money, older manners, and quietly worried the bank is falling behind.",
                Look = new Look { Skin = 4, Hair = HairStyle.SidePart, HairColor = 5, Face = 2, Eyes = 0, Glasses = 1, Outfit = Outfit.Suit, Cloth = Pal.Navy, Cloth2 = Pal.Gold, Age = 2, Pants = Pal.Ink, Bg = Pal.DeepBlue, Brow = BrowStyle.Worried, Nose = NoseStyle.Straight, Mouth = MouthStyle.Stern, Marks = FaceMark.Bags, Iris = EyeColor.Gray },
                Schedule = { S(Weekdays, 10, 15, "bank"), S(Tue | Thu, 18, 22, "hall") },
                Loves = new[] { "watch", "wine" }, Likes = new[] { "book", "cigar" }, Dislikes = new[] { "gadget" },
                Company = "HRBR", InvestCap = 300000,
                SmallTalk = new[]
                {
                    new[] { "Good day. Harbor Bank has served this town for a hundred and twelve years.", "Punctuality, young person, is the courtesy of kings and bankers." },
                    new[] { "Our lobby clock was installed in 1911. It has been wrong twice. Both times were my fault.", "Mr. Ito speaks highly of you. He rarely speaks highly of anyone except his trees." },
                    new[] { "The young ones want banking on telephones. I want them to want a handshake.", "A bank is only a promise, $name. The trick is keeping it." },
                    new[] { "My father ran this bank before me. Some days I still sit in the visitor's chair.", "Join me for a sherry after the concert sometime. I insist." },
                    new[] { "If I ever retire, I hope Harbor Bank goes to someone with your sense.", "You remind me of the depositors who stayed when everyone else ran." },
                },
            },
            new CharacterDef
            {
                Id = "ingrid", Name = "Ingrid Solberg", Short = "Ingrid", Title = "CEO, Voltcell Batteries",
                Bio = "Olympic rower turned battery scientist. Runs Voltcell like a training plan: early, relentless and slightly terrifying.",
                Look = new Look { Skin = 0, Hair = HairStyle.Ponytail, HairColor = 4, Face = 1, Eyes = 2, Outfit = Outfit.Turtleneck, Cloth = Pal.Cyan, Cloth2 = Pal.White, Accessory = Accessory.Headband, Pants = Pal.Navy, Bg = Pal.Teal, Brow = BrowStyle.Stern, Nose = NoseStyle.Straight, Mouth = MouthStyle.Stern, Iris = EyeColor.Blue },
                Schedule = { S(Mon | Wed | Fri, 7, 9, "park"), S(Tue | Thu, 10, 15, "exchange") },
                Loves = new[] { "gadget", "plant" }, Likes = new[] { "coffee", "book" }, Dislikes = new[] { "cigar", "watch" },
                Company = "VOLT",
                SmallTalk = new[]
                {
                    new[] { "I'm mid-interval. Talk while you jog or don't talk at all.", "Voltcell's battery charges in eight minutes. In the lab. The factory is... a work in progress." },
                    new[] { "You're up early. Good. The market rewards the disciplined.", "Solid-state electrolytes. Ask me about them. No, really, nobody ever asks." },
                    new[] { "You kept pace for a whole kilometre today. I'm impressed, $name.", "Investors want a factory yesterday. Physics wants it next year." },
                    new[] { "I used to think losing a race was the worst feeling. Then I ran out of funding once.", "You're one of the few people who doesn't flinch when I talk about cash burn." },
                    new[] { "When the factory opens, you're cutting the ribbon with me.", "Rowing taught me one thing: pick a crew you trust. I trust you." },
                },
            },
            new CharacterDef
            {
                Id = "wren", Name = "Wren Abernathy", Short = "Wren", Title = "CEO, Sprout Organics",
                Bio = "Started Sprout Organics in a shared kitchen. Believes oat milk can save the world. The accountants believe otherwise.",
                Look = new Look { Skin = 1, Hair = HairStyle.Curly, HairColor = 3, Face = 0, Eyes = 1, Outfit = Outfit.Sweater, Cloth = Pal.Forest, Cloth2 = Pal.Lime, Accessory = Accessory.Headband, Pants = Pal.Brown, Bg = Pal.Forest, Brow = BrowStyle.Normal, Nose = NoseStyle.Upturned, Mouth = MouthStyle.Smile, Marks = FaceMark.Freckles | FaceMark.Blush, Iris = EyeColor.Green },
                Schedule = { S(Mon | Tue | Thu, 11, 15, "cafe"), S(Weekend, 13, 17, "park") },
                Loves = new[] { "plant", "flowers" }, Likes = new[] { "pastry", "coffee" }, Dislikes = new[] { "watch", "cigar" },
                Company = "SPRT",
                SmallTalk = new[]
                {
                    new[] { "Hi! Have you tried our oat milk? I carry samples. Always. Everywhere.", "Sprout Organics: good for the planet, terrible for my sleep." },
                    new[] { "Our quarterly numbers are... let's call them 'growing season'.", "I talk to the plants in our office. They're better listeners than the board." },
                    new[] { "You actually read our sustainability report? Nobody reads it. I love you a little.", "Profit and purpose can coexist, $name. I just need to prove it before the cash runs out." },
                    new[] { "Some days I wonder if I'm running a company or a very expensive hobby.", "You're the only investor who's ever asked how the farmers are doing." },
                    new[] { "I'm naming our next flavour after you. It'll be something nutty. Affectionately.", "Whatever happens to Sprout, I'm glad you were in the garden with me." },
                },
            },
            new CharacterDef
            {
                Id = "raj", Name = "Raj Patel-Gomez", Short = "Raj", Title = "CEO, QuantaChip",
                Bio = "Chip designer who talks in benchmarks. QuantaChip's contracts are lumpy, and so is Raj's sleep schedule.",
                Look = new Look { Skin = 2, Hair = HairStyle.Spiky, HairColor = 0, Face = 2, Eyes = 0, Glasses = 1, Outfit = Outfit.TShirt, Cloth = Pal.Blue, Cloth2 = Pal.White, Pants = Pal.Ink, Bg = Pal.DeepBlue, Brow = BrowStyle.Thick, Nose = NoseStyle.Straight, Mouth = MouthStyle.Neutral, Marks = FaceMark.Bags },
                Schedule = { S(Mon | Wed, 10, 15, "exchange"), S(Mon | Tue, 18, 22, "bar") },
                Loves = new[] { "gadget", "tickets" }, Likes = new[] { "coffee", "pastry" }, Dislikes = new[] { "flowers" },
                Company = "QNTA",
                SmallTalk = new[]
                {
                    new[] { "Our new chip uses 40% less power. That's not a pickup line, it's a fact.", "Sorry, I haven't slept. We taped out a design at 4am." },
                    new[] { "Every smart fridge in town runs on QuantaChip. You're welcome for the cold milk.", "Investors hate lumpy revenue. Chips come in batches. I don't make the rules." },
                    new[] { "You understood my explanation of caching. Do you want a job? Kidding. Mostly.", "Moore's law is slowing down, $name. Raj's law is not." },
                    new[] { "My parents still think I 'fix computers'. I've stopped correcting them.", "I trust you with the roadmap. Don't tell my lawyers." },
                    new[] { "If QuantaChip ever makes it big, I'm etching your initials into a die.", "You're the friend who reminds me to sleep. Annoying. Important." },
                },
            },
            new CharacterDef
            {
                Id = "celeste", Name = "Celeste Dubois", Short = "Celeste", Title = "CEO, Thread & Co.",
                Bio = "Designer, CEO and Thread & Co.'s best-dressed employee. Can guess your net worth from your shoes.",
                Look = new Look { Skin = 3, Hair = HairStyle.Long, HairColor = 0, Face = 1, Eyes = 2, Outfit = Outfit.Blazer, Cloth = Pal.Pink, Cloth2 = Pal.Ink, Accessory = Accessory.Earrings, Skirt = true, Pants = Pal.Ink, Bg = Pal.Plum, Brow = BrowStyle.Arched, Nose = NoseStyle.Small, Mouth = MouthStyle.Smirk, Marks = FaceMark.Lipstick | FaceMark.Lashes | FaceMark.Mole, Lip = Pal.Plum, Mole = 1, Iris = EyeColor.Brown },
                Schedule = { S(Wed | Fri, 12, 18, "hall"), S(Sat, 10, 13, "cafe") },
                Loves = new[] { "watch", "tickets" }, Likes = new[] { "flowers", "wine" }, Dislikes = new[] { "book", "gadget" },
                Company = "THRD",
                SmallTalk = new[]
                {
                    new[] { "Darling, those shoes. We need to talk about those shoes.", "Fashion is the only market that crashes every season on purpose." },
                    new[] { "Thread & Co.'s stock moves with the runway. Volatile, but so chic.", "I sketched you a jacket in my head. It's mostly lapels." },
                    new[] { "You've started dressing better, $name. I'm taking full credit.", "Trends are just crowds with good lighting." },
                    new[] { "I grew up sewing hems for my mother's shop. Every stitch was rent.", "You're the first investor who asked about my seamstresses." },
                    new[] { "When I design my last collection, it'll be named after this town. And you'll be in the front row.", "Style fades, $name. Friends like you are classic." },
                },
            },
            new CharacterDef
            {
                Id = "amara", Name = "Dr. Amara Okoye", Short = "Amara", Title = "CEO, Lumen Clinics",
                Bio = "An ER doctor who got tired of waiting rooms and opened her own clinics. Expanding fast into the suburbs.",
                Look = new Look { Skin = 3, Hair = HairStyle.Bun, HairColor = 0, Face = 1, Eyes = 1, Glasses = 2, Outfit = Outfit.LabCoat, Cloth2 = Pal.Teal, Age = 1, Pants = Pal.Slate, Bg = Pal.Teal, Brow = BrowStyle.Normal, Nose = NoseStyle.Button, Mouth = MouthStyle.Smile, Marks = FaceMark.Lashes, Iris = EyeColor.Brown },
                Schedule = { S(Mon | Wed | Fri, 12, 14, "cafe"), S(Sun, 7, 10, "park"), S(Sat, 14, 18, "park") },
                Loves = new[] { "book", "flowers" }, Likes = new[] { "coffee", "plant" }, Dislikes = new[] { "cigar", "wine" },
                Company = "LUMN",
                SmallTalk = new[]
                {
                    new[] { "Lunch break. Twelve minutes. Go.", "Lumen Clinics: no appointment, no waiting room, no nonsense." },
                    new[] { "We opened two new clinics this quarter. My feet opened a complaint.", "Healthcare is a business, but it shouldn't feel like one to the patient." },
                    new[] { "You ask good questions, $name. Most investors only ask about margins.", "I still dream in triage codes." },
                    new[] { "My mother walked three hours to see a doctor when I was a girl. That's why the clinics are close to people.", "Thank you for not telling me to cut the free flu shots." },
                    new[] { "If you ever get sick, you skip the queue. Doctor's orders.", "You're good medicine, $name. Don't let it go to your head." },
                },
            },

            // ======================================================== townsfolk
            new CharacterDef
            {
                Id = "kenji", Name = "Kenji Mori", Short = "Kenji", Title = "Quant Analyst",
                Bio = "Builds trading algorithms that are right 53% of the time. Thinks that's amazing. It is.",
                Look = new Look { Skin = 0, Hair = HairStyle.Short, HairColor = 0, Face = 0, Eyes = 0, Glasses = 2, Outfit = Outfit.Vest, Cloth = Pal.Slate, Cloth2 = Pal.White, Pants = Pal.Navy, Bg = Pal.Navy, Brow = BrowStyle.Normal, Nose = NoseStyle.Small, Mouth = MouthStyle.Smile, Marks = FaceMark.Bags },
                Schedule = { S(Weekdays, 8, 15, "exchange"), S(Wed, 18, 21, "bar") },
                Loves = new[] { "gadget", "book" }, Likes = new[] { "coffee" }, Dislikes = new[] { "tickets", "flowers" },
                GivesTips = true, Reliability = 0.82,
                Hire = new HireProfile { Role = Role.Engineering, Skill = 8, Salary = 120000, Perk = "quant", PerkName = "Backtester", PerkDesc = "+10% product development speed.", NeedFlag = "kenji_hireable", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Hello. Your trading has a Sharpe ratio. I haven't calculated it. Yet.", "The market is a random walk with occasional sprints." },
                    new[] { "I ran 10,000 simulations of lunch. Sandwich wins 61% of the time.", "Feelings are just unlabelled data." },
                    new[] { "Your trades are less random than average, $name. That's the nicest thing I know how to say.", "My model doesn't understand people. That's why I like talking to you." },
                    new[] { "My parents wanted a doctor. I became a doctor of overfitting.", "Sometimes I turn the screens off and just watch the floor. Don't tell anyone." },
                    new[] { "I added a 'trust $name' variable to my model. The weight is very high.", "Correlation isn't causation. But you showing up always correlates with a good day." },
                },
                TipIntro = new[] { "My model flagged something:", "The backtest says...", "Statistically speaking..." },
            },
            new CharacterDef
            {
                Id = "dot", Name = "Dorothy Kim", Short = "Dot", Title = "Retired Teacher & Dividend Investor",
                Bio = "Taught maths for 38 years. Has owned the same five dividend stocks since before you were born. Feeds the ducks with mathematical precision.",
                Look = new Look { Skin = 0, Hair = HairStyle.Bun, HairColor = 6, Face = 0, Eyes = 0, Glasses = 1, Outfit = Outfit.Sweater, Cloth = Pal.Pink, Cloth2 = Pal.White, Age = 2, Skirt = true, Pants = Pal.Plum, Bg = Pal.Plum, Brow = BrowStyle.Thin, Nose = NoseStyle.Button, Mouth = MouthStyle.Smile, Marks = FaceMark.Blush | FaceMark.Lipstick | FaceMark.Laugh, Lip = Pal.Pink, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 8, 12, "park"), S(Weekdays, 13, 15, "cafe") },
                Loves = new[] { "flowers", "book" }, Likes = new[] { "pastry", "plant" }, Dislikes = new[] { "gadget", "cigar" },
                GivesTips = true, Reliability = 0.7, InvestCap = 25000,
                SmallTalk = new[]
                {
                    new[] { "Sit up straight, dear. Good posture is good for your portfolio.", "The ducks get exactly fourteen peas each. Fairness matters." },
                    new[] { "Compound interest, dear. Einstein didn't really say it was a wonder, but he should have.", "My grandson trades on his phone in the bathroom. I worry." },
                    new[] { "You remind me of my best students, $name. Curious, a little reckless.", "I've collected dividends through four recessions. Patience is a superpower." },
                    new[] { "My husband and I bought our first shares on our honeymoon. Romantic, wasn't it?", "Come by on Sundays. I'll teach you how to read a cash flow statement and a crossword." },
                    new[] { "I've left you something in my will. It's a very good book. And maybe a little more.", "You've passed the class, dear. With honours." },
                },
                TipIntro = new[] { "Mrs. Kim's homework for you:", "In my day we called this common sense:", "I read the annual reports so you don't have to." },
            },
            new CharacterDef
            {
                Id = "luca", Name = "Luca Bianchi", Short = "Luca", Title = "Barista, The Daily Grind",
                Bio = "Knows everyone's order and half their secrets. Saving up to open a roastery. Judges people by their milk choices.",
                Look = new Look { Skin = 1, Hair = HairStyle.Slick, HairColor = 1, Face = 0, Eyes = 1, Beard = 1, Outfit = Outfit.Apron, Cloth = Pal.Green, Cloth2 = Pal.White, Pants = Pal.Ink, Bg = Pal.Brown, Brow = BrowStyle.Cocked, Nose = NoseStyle.Straight, Mouth = MouthStyle.Smirk, Iris = EyeColor.Amber },
                Schedule = { S(Weekdays, 6, 13, "cafe"), S(Sat, 6, 11, "cafe"), S(Sun, 18, 22, "bar") },
                Loves = new[] { "tickets", "plant" }, Likes = new[] { "pastry", "wine" }, Dislikes = new[] { "coffee" },
                GivesTips = true, Reliability = 0.5,
                Hire = new HireProfile { Role = Role.Ops, Skill = 6, Salary = 52000, Perk = "barista", PerkName = "Office Espresso", PerkDesc = "Great coffee: +5 morale for the whole team.", NeedFlag = "luca_hireable", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "What can I get you? Let me guess: something with too much syrup.", "Oat, almond or regular? Choose wisely. I'm judging." },
                    new[] { "Your usual's already brewing. Don't look so surprised, it's my job.", "Penny tips in cryptocurrency. I can't buy groceries with it." },
                    new[] { "On the house today, $name. Don't tell the manager. I am the manager on Tuesdays.", "Every trader in town has a coffee order that matches their strategy. Yours is 'cautious but caffeinated'." },
                    new[] { "One day I'll roast my own beans. Small shop. Big window. Good music.", "You're the only customer who asks how MY day is going." },
                    new[] { "When I open my roastery, your coffee is free. For life. Within reason.", "You're family now, $name. Family gets the good beans." },
                },
                TipIntro = new[] { "Traders talk while they wait for their lattes:", "The 7am crowd was buzzing about...", "A guy in a very nice suit ordered a double and said..." },
            },
            new CharacterDef
            {
                Id = "nina", Name = "Nina Volkova", Short = "Nina", Title = "Violinist & Grand Hall Manager",
                Bio = "Concert violinist who now books every show at the Grand Hall. Reads the town's mood in its ticket sales.",
                Look = new Look { Skin = 4, Hair = HairStyle.Long, HairColor = 2, Face = 1, Eyes = 2, Outfit = Outfit.Blouse, Cloth = Pal.Ink, Cloth2 = Pal.Gold, Accessory = Accessory.Earrings, Skirt = true, Pants = Pal.Ink, Bg = Pal.DarkRed, Brow = BrowStyle.Arched, Nose = NoseStyle.Straight, Mouth = MouthStyle.Neutral, Marks = FaceMark.Lipstick | FaceMark.Lashes | FaceMark.Mole, Lip = Pal.Red, Mole = 2, Iris = EyeColor.Gray },
                Schedule = { S(Tue | Wed | Thu | Fri | Sat, 14, 22, "hall") },
                Loves = new[] { "tickets", "flowers" }, Likes = new[] { "wine", "book" }, Dislikes = new[] { "gadget", "cigar" },
                SmallTalk = new[]
                {
                    new[] { "Shh, rehearsal. Unless you're here to buy tickets. Then: hello!", "The Grand Hall has perfect acoustics. You can hear a coin drop from the back row." },
                    new[] { "When the market is up, people buy the expensive seats. When it's down, they buy jazz.", "I've played this violin for twenty years. It's older than the Exchange building." },
                    new[] { "You have a good ear, $name. You noticed the second violin was flat.", "Music and markets both have rhythm. Most people only hear the noise." },
                    new[] { "I gave up touring to stay in one place. Some nights I miss the trains.", "Come to the Thursday rehearsal. Nobody's there. It's the best show of the week." },
                    new[] { "I wrote a little piece. It's called 'Bull Run'. It's about you.", "Some friendships have perfect pitch. This is one." },
                },
            },
            new CharacterDef
            {
                Id = "hugo", Name = "Hugo Batista", Short = "Hugo", Title = "Food Truck Chef",
                Bio = "Runs the Bull Market Tacos truck by the river. Former fine-dining chef who quit to cook for real people.",
                Look = new Look { Skin = 2, Hair = HairStyle.Buzz, HairColor = 0, Face = 2, Eyes = 0, Beard = 3, Outfit = Outfit.Apron, Cloth = Pal.White, Cloth2 = Pal.Red, Accessory = Accessory.Cap, Pants = Pal.Navy, Bg = Pal.Rust, Brow = BrowStyle.Thick, Nose = NoseStyle.Big, Mouth = MouthStyle.Grin, Marks = FaceMark.Laugh, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 11, 15, "park"), S(Sun | Mon, 18, 23, "bar") },
                Loves = new[] { "wine", "plant" }, Likes = new[] { "coffee", "cigar" }, Dislikes = new[] { "pastry" },
                SmallTalk = new[]
                {
                    new[] { "Bull Market Tacos! Today's special is the Margin Call: very spicy, no refunds.", "Line's short today. Market must be up. People skip lunch when they're losing." },
                    new[] { "I used to make foam out of carrots for rich people. Now I make tacos for everyone. Better.", "Theo orders three tacos every day and tells me they're for 'a friend'." },
                    new[] { "Extra guac for you, $name. Don't make it weird.", "Food trucks are like small caps. Volatile, but the upside is delicious." },
                    new[] { "My abuela's salsa recipe is the only thing I'd never sell. Not even for a million.", "You ever just sit by the river and do nothing? Try it. Doctor Hugo's orders." },
                    new[] { "If I ever open a restaurant, there's a table with your name on it. Literally, I'll carve it.", "Good friends are like good salsa. You can't rush them." },
                },
            },
            new CharacterDef
            {
                Id = "zoe", Name = "Zoe Alvarez", Short = "Zoe", Title = "Economics Student & Exchange Intern",
                Bio = "Final-year economics student interning on the Exchange floor. Has read every textbook and zero real balance sheets.",
                Look = new Look { Skin = 1, Hair = HairStyle.Ponytail, HairColor = 0, Face = 0, Eyes = 1, Glasses = 2, Outfit = Outfit.Hoodie, Cloth = Pal.Plum, Cloth2 = Pal.White, Pants = Pal.Navy, Bg = Pal.Pink, Brow = BrowStyle.Worried, Nose = NoseStyle.Button, Mouth = MouthStyle.Smile, Marks = FaceMark.Freckles, Iris = EyeColor.Brown },
                Schedule = { S(Mon | Wed | Fri, 9, 13, "exchange"), S(Tue | Thu, 14, 19, "cafe") },
                Loves = new[] { "book", "coffee" }, Likes = new[] { "pastry", "tickets" }, Dislikes = new[] { "watch", "wine" },
                GivesTips = true, Reliability = 0.5,
                Hire = new HireProfile { Role = Role.Sales, Skill = 4, Salary = 38000, Perk = "learner", PerkName = "Fast Learner", PerkDesc = "Gains skill quickly on the job.", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Hi! I'm the intern. I mostly fetch coffee and update spreadsheets nobody reads.", "Supply and demand! It's literally everywhere! Sorry. Second year was a lot." },
                    new[] { "My professor says markets are efficient. My professor has never met Penny.", "I have three exams and an internship. Sleep is a social construct." },
                    new[] { "Can I use you as a case study, $name? Anonymously. Mostly.", "Theo let me ring the opening bell yesterday. I almost cried." },
                    new[] { "My parents run a corner shop. Every price I learn about, I think about their shelves.", "You treat me like an adult, not an intern. That means a lot." },
                    new[] { "When I'm running a fund one day, you're my first call.", "You taught me more than four years of lectures. Don't tell my university." },
                },
                TipIntro = new[] { "My professor says...", "We did a case study on this:", "Okay, I built a spreadsheet and..." },
            },
            new CharacterDef
            {
                Id = "ben", Name = "Ben Carver", Short = "Ben", Title = "Security Guard, Harbor Bank",
                Bio = "Twenty years at the bank's front door. Sees every banker, CEO and nervous borrower who walks in. Says little, notices everything.",
                Look = new Look { Skin = 3, Hair = HairStyle.Buzz, HairColor = 0, Face = 2, Eyes = 0, Outfit = Outfit.Suit, Cloth = Pal.Navy, Cloth2 = Pal.Gold, Accessory = Accessory.Cap, Age = 1, Pants = Pal.Navy, Bg = Pal.Slate, Brow = BrowStyle.Stern, Nose = NoseStyle.Straight, Mouth = MouthStyle.Stern },
                Schedule = { S(Weekdays, 9, 17, "bank"), S(Sat, 9, 12, "park") },
                Loves = new[] { "pastry", "tickets" }, Likes = new[] { "coffee" }, Dislikes = new[] { "wine", "watch" },
                GivesTips = true, Reliability = 0.55,
                SmallTalk = new[]
                {
                    new[] { "Morning. Bags on the counter, please. Just kidding. Mostly.", "Twenty years at this door. The carpet's been replaced four times. I haven't." },
                    new[] { "You can tell a lot about a person by how they push a door. You pull. Interesting.", "Mr. Marsh winds the big clock every Monday at nine sharp. You could set your watch by it." },
                    new[] { "You're alright, $name. You always say good morning. Most don't.", "Some CEOs walk in like kings and out like ghosts. Bad loan day." },
                    new[] { "My daughter wants to study finance. I want her to be happier than the people I see in here.", "I keep a notebook of every interesting person who walks through that door. You're on page twelve." },
                    new[] { "If anyone ever gives you trouble, you tell Ben.", "Twenty years of faces, and yours is one I'm always glad to see." },
                },
                TipIntro = new[] { "Saw something at the front desk today:", "A certain CEO came in looking very pale...", "I don't gossip. But..." },
            },
            new CharacterDef
            {
                Id = "bea", Name = "Beatrix Calloway", Short = "Bea", Title = "Venture Capitalist",
                Bio = "Runs Calloway Ventures. Writes cheques to startups after a single coffee. Has backed three huge winners and a lot of very expensive failures.",
                Look = new Look { Skin = 0, Hair = HairStyle.Bob, HairColor = 4, Face = 1, Eyes = 2, Outfit = Outfit.Blazer, Cloth = Pal.Gold, Cloth2 = Pal.Ink, Accessory = Accessory.Earrings, Pants = Pal.Ink, Bg = Pal.Ink, Brow = BrowStyle.Cocked, Nose = NoseStyle.Upturned, Mouth = MouthStyle.Smile, Marks = FaceMark.Lipstick | FaceMark.Lashes, Lip = Pal.Pink, Iris = EyeColor.Blue },
                Schedule = { S(Tue | Thu, 8, 10, "cafe"), S(Thu | Fri, 18, 23, "hall") },
                Loves = new[] { "watch", "wine" }, Likes = new[] { "book", "coffee" }, Dislikes = new[] { "plant" },
                GivesTips = true, Reliability = 0.75, InvestCap = 1200000,
                SmallTalk = new[]
                {
                    new[] { "You have forty seconds. Pitch me something. Anything. Go.", "I don't invest in ideas. I invest in people who won't quit." },
                    new[] { "Most startups die of indigestion, not starvation. Too much money, too fast.", "I've heard 'it's like Uber, but for...' eleven times this week." },
                    new[] { "You'd be a good founder, $name. You listen more than you talk.", "The secret to venture capital is being wrong a lot and right enormously." },
                    new[] { "My first fund lost everything. I still keep the empty folder on my desk.", "You're one of the few people who never asks me for money. Refreshing." },
                    new[] { "If you ever start something truly wild, call me before the lawyers.", "In my business, trust is the scarcest asset. I'm long you." },
                },
                TipIntro = new[] { "Portfolio companies talk.", "My partners are piling into...", "Here's a free lesson in pattern matching:" },
            },
            new CharacterDef
            {
                Id = "malik", Name = "Malik Osei", Short = "Malik", Title = "Cab Driver",
                Bio = "Drives the yellow cab every executive in town takes home after a long night. Back-seat phone calls are a gold mine. He's heard it all.",
                Look = new Look { Skin = 3, Hair = HairStyle.Short, HairColor = 0, Face = 0, Eyes = 1, Beard = 2, Outfit = Outfit.TShirt, Cloth = Pal.Gold, Cloth2 = Pal.Ink, Accessory = Accessory.Cap, Pants = Pal.Navy, Bg = Pal.Gold, Brow = BrowStyle.Normal, Nose = NoseStyle.Straight, Mouth = MouthStyle.Smile, Marks = FaceMark.Laugh, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 6, 8, "cafe"), S(Weekdays, 22, 24, "bar") },
                Loves = new[] { "coffee", "pastry" }, Likes = new[] { "cigar", "tickets" }, Dislikes = new[] { "book" },
                GivesTips = true, Reliability = 0.55,
                Hire = new HireProfile { Role = Role.Sales, Skill = 6, Salary = 58000, Perk = "networker", PerkName = "Knows Everyone", PerkDesc = "+8% customer growth from word of mouth.", NeedFlag = "malik_hireable", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Where to, boss? Oh, you're not a fare. Morning, then!", "Fifteen years driving this town. I know every pothole by name." },
                    new[] { "Those scooters are killing my night fares. Glide, more like Slide-into-my-lane.", "A banker cried in my back seat last week. Market must have been rough." },
                    new[] { "You want the scenic route through life, $name? Slow down sometimes.", "I keep a list of who goes where after midnight. For safety. Mostly." },
                    new[] { "My kids think I'm a superhero because I know where everything is. I let them.", "Driving is lonely. Talking with you is like having a good passenger." },
                    new[] { "Any time, anywhere, you call me. Meter's off for you.", "You're one of the good fares, $name. The best one." },
                },
                TipIntro = new[] { "Had a fare in the back seat last night...", "Drove a very chatty banker to the airport:", "You wouldn't believe what people say in a cab." },
            },
            new CharacterDef
            {
                Id = "grace", Name = "Grace Liu", Short = "Grace", Title = "Compliance Officer, Securities Commission",
                Bio = "Enforces the rules on the Exchange floor. Has a sixth sense for insider trading and almost no sense of humour about it.",
                Look = new Look { Skin = 0, Hair = HairStyle.Bun, HairColor = 0, Face = 1, Eyes = 2, Glasses = 2, Outfit = Outfit.Suit, Cloth = Pal.Slate, Cloth2 = Pal.White, Skirt = true, Pants = Pal.Slate, Bg = Pal.Steel, Brow = BrowStyle.Stern, Nose = NoseStyle.Small, Mouth = MouthStyle.Stern, Marks = FaceMark.Mole, Mole = 0 },
                Schedule = { S(Mon | Wed | Fri, 10, 16, "exchange"), S(Sun, 16, 19, "park") },
                Loves = new[] { "book", "plant" }, Likes = new[] { "coffee", "flowers" }, Dislikes = new[] { "cigar", "watch" },
                Hire = new HireProfile { Role = Role.Finance, Skill = 8, Salary = 105000, Perk = "frugal", PerkName = "Clean Books", PerkDesc = "Cuts company expenses by 5%.", NeedFlag = "grace_hireable", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Grace Liu, Securities Commission. Don't worry, you're not in trouble. Yet.", "Every trade leaves a trail. I read trails for a living." },
                    new[] { "No, I can't tell you which stocks are under investigation. Nice try.", "I relax by reading regulatory filings. It's fine. I'm fine." },
                    new[] { "You play it straight, $name. In this town, that's practically a superpower.", "Rumours move markets. I make sure rumours have consequences." },
                    new[] { "My father lost his savings to a pump-and-dump. I became a regulator the next year.", "Sometimes I wonder if anyone appreciates the referee." },
                    new[] { "I appreciate you, $name. Officially and unofficially.", "If the whole market played like you, I'd be out of a job. I'd love that." },
                },
            },
            new CharacterDef
            {
                Id = "arjun", Name = "Arjun Mehta", Short = "Arjun", Title = "Startup Founder",
                Bio = "Building 'the next big thing' from a corner table at the Daily Grind, for the fourth time. Every pitch ends with 'it's like Uber, but for...'.",
                Look = new Look { Skin = 2, Hair = HairStyle.Curly, HairColor = 0, Face = 0, Eyes = 1, Beard = 1, Outfit = Outfit.Hoodie, Cloth = Pal.Navy, Cloth2 = Pal.Orange, Pants = Pal.Ink, Bg = Pal.Blue, Brow = BrowStyle.Normal, Nose = NoseStyle.Straight, Mouth = MouthStyle.Grin, Marks = FaceMark.Bags, Iris = EyeColor.Brown },
                Schedule = { S(Weekdays, 14, 18, "cafe"), S(Sat, 12, 15, "park") },
                Loves = new[] { "gadget", "coffee" }, Likes = new[] { "book" }, Dislikes = new[] { "tickets", "wine" },
                GivesTips = true, Reliability = 0.6,
                Hire = new HireProfile { Role = Role.Engineering, Skill = 8, Salary = 125000, Perk = "builder", PerkName = "Second-Time Founder", PerkDesc = "+10% product development speed.", NeedFlag = "arjun_hireable", NeedRel = 35 },
                SmallTalk = new[]
                {
                    new[] { "Hey! Quick question: would you pay for an app that reminds you to drink water? Be honest. Lie a little.", "Fourth startup. Third time's the charm was last time." },
                    new[] { "My burn rate is mostly coffee. Luca should be a co-founder.", "We pivoted twice this week. That's agile. Right?" },
                    new[] { "You're actually building something real, $name. I'm jealous and also inspired.", "Founders talk a lot about failure. I just do it a lot." },
                    new[] { "My parents want me to get a 'real job'. I keep telling them this IS a real job, it just doesn't pay.", "You never laugh at my ideas. Even the dog-walking blockchain." },
                    new[] { "Whatever I build next, I want you on the cap table.", "You're the co-founder of my sanity, $name." },
                },
                TipIntro = new[] { "Startup gossip:", "My investors keep asking about...", "Word in the founder group chat is..." },
            },
            new CharacterDef
            {
                Id = "sofia", Name = "Sofia Rossi", Short = "Sofia", Title = "Gallery Owner & Collector",
                Bio = "Sells art to people who buy it as an investment and buys art she would never sell. Has opinions about your apartment walls.",
                Look = new Look { Skin = 1, Hair = HairStyle.Long, HairColor = 0, Face = 1, Eyes = 2, Outfit = Outfit.Turtleneck, Cloth = Pal.Ink, Cloth2 = Pal.Gold, Accessory = Accessory.Earrings, Age = 1, Pants = Pal.Ink, Bg = Pal.Plum, Brow = BrowStyle.Cocked, Nose = NoseStyle.Big, Mouth = MouthStyle.Neutral, Marks = FaceMark.Lipstick | FaceMark.Mole, Lip = Pal.DarkRed, Mole = 1, Iris = EyeColor.Green },
                Schedule = { S(Weekdays, 11, 16, "hall"), S(Sat, 17, 20, "bar") },
                Loves = new[] { "wine", "flowers" }, Likes = new[] { "watch", "tickets" }, Dislikes = new[] { "gadget", "pastry" },
                GivesTips = true, Reliability = 0.65, InvestCap = 500000,
                SmallTalk = new[]
                {
                    new[] { "Welcome. Please don't touch the sculptures. Or breathe near them.", "Art is the only asset you can hang in your living room." },
                    new[] { "The Grand Hall lets me show paintings in the lobby. The acoustics make them sound expensive.", "Collectors buy what's rising. I buy what's true." },
                    new[] { "You have an eye, $name. Untrained, but honest.", "A bubble in art looks exactly like a bubble in stocks, just with better frames." },
                    new[] { "My grandfather painted fishing boats. Nobody bought them. I own all of them now.", "You look at the painting before the price tag. That's rare." },
                    new[] { "I'm hanging something in my private collection in your honour. It's a very small, very valuable bird.", "Some things appreciate forever, $name. Friendship, for instance." },
                },
                TipIntro = new[] { "My collectors are buying...", "Art and stocks both run on taste. Taste says:", "A client of mine let slip..." },
            },
            new CharacterDef
            {
                Id = "abe", Name = "Abe Lindqvist", Short = "Abe", Title = "Retired Trader & Chess Hustler",
                Bio = "Traded against Walt and Theo in the old days. Now plays speed chess by the river for five dollars a game and gives advice for free, whether you want it or not.",
                Look = new Look { Skin = 4, Hair = HairStyle.Short, HairColor = 6, Face = 2, Eyes = 0, Beard = 3, Outfit = Outfit.Sweater, Cloth = Pal.Forest, Cloth2 = Pal.Beige, Accessory = Accessory.Cap, Age = 2, Pants = Pal.Umber, Bg = Pal.Forest, Brow = BrowStyle.Thick, Nose = NoseStyle.Big, Mouth = MouthStyle.Smirk, Marks = FaceMark.Bags | FaceMark.Laugh, Iris = EyeColor.Blue },
                Schedule = { S(Weekdays, 13, 18, "park"), S(Sat, 13, 18, "park") },
                Loves = new[] { "book", "cigar" }, Likes = new[] { "coffee", "wine" }, Dislikes = new[] { "gadget" },
                GivesTips = true, Reliability = 0.72, InvestCap = 40000,
                SmallTalk = new[]
                {
                    new[] { "Five dollars a game. Ten if you want to win. Kidding. Nobody wins.", "The market and chess have the same rule: don't fall in love with your pieces." },
                    new[] { "I traded through the crash of '87. Lost my shirt, kept my sense of humour.", "Theo still owes me forty dollars from 1994. Tell him I remember." },
                    new[] { "You play like a trader, $name. Too many queen moves. Develop your pawns.", "The best traders I knew were bored most of the time. Boring is profitable." },
                    new[] { "My wife passed six years ago. Chess gives my hands something to do.", "Sit. Let's not play. Let's just watch the river." },
                    new[] { "When I go, the chess set is yours. The cheap one. The good one's going to Theo, out of spite.", "Checkmate, $name. You've won an old man's respect." },
                },
                TipIntro = new[] { "Chess and markets: think three moves ahead.", "In 1987 I learned this the hard way:", "The board tells me..." },
            },
            new CharacterDef
            {
                Id = "harper", Name = "Harper Quinn", Short = "Harper", Title = "Podcast Host, Bulls & Bears",
                Bio = "Hosts 'Bulls & Bears', the town's most popular finance podcast. Half analysis, half gossip, all confidence.",
                Look = new Look { Skin = 0, Hair = HairStyle.Spiky, HairColor = 10, Face = 0, Eyes = 1, Outfit = Outfit.TShirt, Cloth = Pal.Ink, Cloth2 = Pal.Pink, Accessory = Accessory.Headphones, Pants = Pal.DeepBlue, Bg = Pal.Pink, Brow = BrowStyle.Arched, Nose = NoseStyle.Small, Mouth = MouthStyle.Grin, Marks = FaceMark.Shadow | FaceMark.Lashes | FaceMark.Mole, Lip = Pal.Pink, Mole = 0 },
                Schedule = { S(Mon | Wed, 9, 12, "cafe"), S(Thu, 19, 23, "bar") },
                Loves = new[] { "tickets", "gadget" }, Likes = new[] { "coffee", "wine" }, Dislikes = new[] { "book" },
                GivesTips = true, Reliability = 0.5,
                Hire = new HireProfile { Role = Role.Marketing, Skill = 7, Salary = 72000, Perk = "podcast", PerkName = "On-Air Plugs", PerkDesc = "+brand every week and extra IPO buzz.", NeedRel = 60 },
                SmallTalk = new[]
                {
                    new[] { "Is this thing on? Oh, you're a person. Hi! I'm Harper. Bulls & Bears, episodes every Monday.", "Ten thousand listeners! Okay, eight. Two are my mum on two phones." },
                    new[] { "This week's episode: 'Is the market a vibe?' Spoiler: yes.", "Penny keeps trying to get on the show. I keep saying 'next season'." },
                    new[] { "You'd be a great guest, $name. You say smart things in short sentences.", "My listeners trust me. That's terrifying when you think about it." },
                    new[] { "I started the podcast to talk to my dad about money. He listens every week. Never comments.", "Off-mic, I'm actually pretty shy. Don't tell anyone." },
                    new[] { "Our finale episode is going to be about you. Working title: 'The Natural'.", "You're my favourite recurring character, $name." },
                },
                TipIntro = new[] { "Next week's episode is about...", "My guest last week said off-mic:", "Listeners keep emailing about..." },
            },
        };

        /// <summary>Gives every new character relationship gates tied to their two story beats.</summary>
        static Townsfolk()
        {
            foreach (var c in All)
            {
                c.Gate59 = "done " + c.Id + "_s1";
                c.Gate84 = "done " + c.Id + "_s2";
                if (c.Company != null) c.Hidden = true;
            }
        }
    }
}
