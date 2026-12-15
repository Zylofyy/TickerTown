namespace TickerTown
{
    public static partial class Scripts
    {
        /// <summary>Introductions and two-beat storylines for the wider cast (see Townsfolk).</summary>
        public const string Townsfolk = @"
=== edwin_meet
edwin: Edwin Marsh. I run Harbor Bank. My father ran it before me, and his mother before him.
edwin.smug: You must be Walt's relation. He banked with us for thirty years. Paid every loan early. Infuriating man.
* Walt mentioned the bank. Fondly, mostly. -> edwin_meet_a {rel edwin 5}
* Is Harbor Bank a good investment? -> edwin_meet_b {rel edwin 2}
=== edwin_meet_a
edwin.happy: Mostly is high praise from Walt. Welcome to Harbor Bank.
-> end
=== edwin_meet_b
edwin: We have survived four crashes and one flood. Draw your own conclusions. HRBR, on the MAIN board.
-> end

=== edwin_s1
edwin.sad: The lobby clock stopped this morning. First time since 1911. Ben says it's an omen.
edwin: The board wants to spend the repair money on a phone banking app instead. Young people, they say, don't look at clocks.
* Fix the clock AND build the app. Tradition and the future. -> edwin_s1_a {rel edwin 6 ; news HRBR 0.03 Harbor Bank unveils a new phone banking app}
* Keep the clock. People trust what they can see. -> edwin_s1_b {rel edwin 4}
=== edwin_s1_a
edwin.happy: Both. Of course. Why didn't I think of that? Because I'm sixty-three, that's why.
-> end
=== edwin_s1_b
edwin.happy: Exactly what I told them. The clock stays. They can have their app next year.
-> end

=== edwin_s2
edwin: May I confess something? In the last crash, Harbor Bank came within a day of closing its doors.
edwin.sad: People queued around the block to take their money out. Your uncle walked in, past the queue, and deposited everything he had.
edwin: Others saw him and went home. The run stopped. I never got to thank him properly.
* He'd have hated a fuss. -> edwin_s2_a {rel edwin 6 ; flag sam_loan_offer}
=== edwin_s2_a
edwin.happy: He would. So I'll thank you instead. I've told Mr. Ito: you get our very best rate on business loans. For life.
-> end

=== ingrid_meet
ingrid: Keep up or step aside. Oh. You want to talk. Ingrid Solberg, Voltcell.
ingrid: We're building a battery that charges an electric car in eight minutes. In theory. Theory is the cheap part.
* That sounds incredible. -> ingrid_meet_a {rel ingrid 4}
* What's the expensive part? -> ingrid_meet_b {rel ingrid 6}
=== ingrid_meet_a
ingrid.smug: It is. Now help me convince the people with the money.
-> end
=== ingrid_meet_b
ingrid.happy: The factory. Good question. Most people just say 'wow'. Run with me on Wednesday.
-> end

=== ingrid_s1
ingrid: I have a decision to make and I want a second opinion that isn't from a banker.
ingrid: We can build our own factory: slow, risky, and we keep everything. Or we license the tech to an industrial giant and take royalties.
* Build it yourself. Own the future. -> ingrid_s1_a {rel ingrid 6 ; news VOLT 0.05 Voltcell commits to building its own battery factory ; growth VOLT 0.03}
* License it. Survive first, dream second. -> ingrid_s1_b {rel ingrid 4 ; news VOLT 0.02 Voltcell licenses its battery tech to an industrial partner}
=== ingrid_s1_a
ingrid.happy: That's what my gut said. My gut has an Olympic medal. Let's go.
-> end
=== ingrid_s1_b
ingrid: Sensible. Painfully sensible. Fine. We'll live to race another day.
-> end

=== ingrid_s2
narr: Dawn at the river. Ingrid hands you an oar without asking.
ingrid: My father coached rowing. Every morning at five. He said the water doesn't care how you feel.
ingrid.sad: He died the week before my Olympic final. I came fourth. I've been trying to win that race ever since.
* Maybe Voltcell is the race you win. -> ingrid_s2_a {rel ingrid 7}
=== ingrid_s2_a
ingrid.happy: ...Maybe. Pull, $name. We're drifting.
-> end

=== wren_meet
wren.happy: Oh, hello! Do you want a sample? It's oat milk. It's always oat milk. I'm Wren, I run Sprout Organics.
* I'd love one. -> wren_meet_a {rel wren 5}
* Does Sprout make any money? -> wren_meet_b {rel wren 1}
=== wren_meet_a
wren.happy: A convert! Tell your friends. Tell your enemies. Everyone needs fibre.
-> end
=== wren_meet_b
wren.sad: Not... yet. We're in our 'growing season'. Our very long growing season.
-> end

=== wren_s1
wren: Can I ask your advice? We lose eleven cents on every carton. The accountants have two ideas.
wren: Raise prices and trust our fans. Or switch to cheaper, not-quite-organic oats.
* Raise prices. Quality is your brand. -> wren_s1_a {rel wren 6 ; news SPRT 0.04 Sprout Organics raises prices, loyal fans shrug}
* Cheaper oats. Nobody will notice. -> wren_s1_b {rel wren -2 ; news SPRT -0.03 Sprout Organics quietly changes its recipe. Fans notice.}
=== wren_s1_a
wren.happy: That's what I hoped you'd say! Okay. Deep breath. Prices go up Monday.
-> end
=== wren_s1_b
wren.sad: ...People always notice, $name. They always do. But okay. We'll try it.
-> end

=== wren_s2
narr: Wren leads you to a tiny rooftop garden above the Sprout office. Tomatoes, beans, a very proud sunflower.
wren: This is where it started. One balcony, one blender, too much ambition.
wren.happy: Whenever the board yells at me, I come up here and remember why.
* Thanks for sharing it with me. -> wren_s2_a {rel wren 7}
=== wren_s2_a
wren.happy: You're the first investor who's been up here. Take a tomato. It's a dividend.
-> end

=== raj_meet
raj: Hi, Raj, QuantaChip, sorry, I talk fast, we make the chips inside smart fridges, toasters, doorbells.
raj.happy: If your toaster ever says good morning, that's us. Probably a bug, but still us.
* That's amazing. -> raj_meet_a {rel raj 4}
* Can a toaster really need a chip? -> raj_meet_b {rel raj 5}
=== raj_meet_a
raj.happy: It is! Nobody thinks so, but it is!
-> end
=== raj_meet_b
raj.smug: Need? No. Want? The market says yes. Ask your toaster.
-> end

=== raj_s1
raj: Big news. Possibly terrible news. An appliance giant wants to buy every chip we make for three years.
raj: Huge money. But they'd be our only customer. If they walk away, we're dead.
* Take the contract. Certainty is priceless. -> raj_s1_a {rel raj 4 ; news QNTA 0.06 QuantaChip signs a giant three-year supply deal}
* Turn it down. Never depend on one customer. -> raj_s1_b {rel raj 6 ; news QNTA -0.02 QuantaChip walks away from a big contract}
=== raj_s1_a
raj.happy: Okay! Okay. Signing. If this goes wrong I'm blaming you on the earnings call. Kidding.
-> end
=== raj_s1_b
raj: Smart. Scary, but smart. My CFO is going to faint.
-> end

=== raj_s2
raj.surprised: Come here, quick, nobody's watching. Look at this.
narr: Raj opens a velvet box. Inside is a chip the size of a fingernail.
raj: Our first AI chip. Built in a basement. It's not even on the roadmap yet.
* Your secret's safe with me. -> raj_s2_a {rel raj 7 ; growth QNTA 0.02}
=== raj_s2_a
raj.happy: I know. That's why I showed you. Now go away before I tell you the clock speed.
-> end

=== celeste_meet
celeste: Hello, darling. Celeste Dubois, Thread & Co. And you are... wearing those shoes. Bold.
* Thank you? -> celeste_meet_a {rel celeste 3}
* Help me. Please. -> celeste_meet_b {rel celeste 6}
=== celeste_meet_a
celeste.smug: It wasn't a compliment, but I like your confidence.
-> end
=== celeste_meet_b
celeste.happy: Finally, someone who asks! Come by the Grand Hall show. We'll fix you.
-> end

=== celeste_s1
celeste: My fashion show is next week at the Grand Hall. The board wants something safe. Classic cuts, navy, beige.
celeste: I want to show the collection I actually designed. Bright, strange, risky.
* Show the real collection. -> celeste_s1_a {rel celeste 6 ; news THRD 0.05 Thread & Co.'s daring new collection sells out in a day}
* Play it safe this season. -> celeste_s1_b {rel celeste 3 ; news THRD 0.01 Thread & Co. shows a classic, crowd-pleasing collection}
=== celeste_s1_a
celeste.happy: Courage! You have it, darling. I'm borrowing some.
-> end
=== celeste_s1_b
celeste: Beige. Fine. But I'm putting a pink lining in every coat. They won't even know.
-> end

=== celeste_s2
narr: Celeste hands you a garment bag. Inside is a beautifully cut jacket in your exact size.
celeste: My mother's shop rule: you make one thing a year for someone who deserves it. This year it's you.
* I don't know what to say. -> celeste_s2_a {rel celeste 7 ; flag celeste_jacket}
=== celeste_s2_a
celeste.happy: Say nothing. Just stand up straighter. It's cut for confidence.
-> end

=== amara_meet
amara: Dr. Amara Okoye. I have twelve minutes of lunch left, so let's be efficient.
amara: I run Lumen Clinics. Walk in, see a doctor, walk out. No waiting room purgatory.
* Why did you leave the hospital? -> amara_meet_a {rel amara 5}
* Do clinics make good investments? -> amara_meet_b {rel amara 2}
=== amara_meet_a
amara.sad: I watched a man wait nine hours with a broken arm. I decided to build something better.
-> end
=== amara_meet_b
amara: People always get sick. That's the grim part. The good part is we're quick about it.
-> end

=== amara_s1
amara: The board wants our next clinic in the rich suburbs. I want it in the east district. No clinic there for miles.
amara.sad: It'll lose money for two years. Maybe more. Tell me I'm not crazy.
* You're not crazy. Build it in the east. -> amara_s1_a {rel amara 7 ; news LUMN -0.02 Lumen Clinics opens in an underserved district, investors grumble}
* Profits first, then the east district. -> amara_s1_b {rel amara 2 ; news LUMN 0.02 Lumen Clinics expands into the wealthy suburbs}
=== amara_s1_a
amara.happy: Thank you. I needed one person to say it out loud.
-> end
=== amara_s1_b
amara: ...You're probably right. I'll build the east clinic next. I promise myself that.
-> end

=== amara_s2
amara: I still work one night shift a month in the ER. Nobody on my board knows.
amara: Last night a little girl asked if I was the boss of the clinics. I said no, I'm just a doctor.
* That's the truest job title you have. -> amara_s2_a {rel amara 7}
=== amara_s2_a
amara.happy: It is. Don't tell my board, $name. They think I'm at yoga.
-> end

=== kenji_meet
kenji: Hello. Kenji Mori, quantitative analyst. I build models that predict prices. Badly, but less badly than humans.
* Can your model beat the market? -> kenji_meet_a {rel kenji 4}
* I trade on instinct. -> kenji_meet_b {rel kenji 2}
=== kenji_meet_a
kenji.happy: Fifty-three percent of the time! That's enormous. Nobody ever gets excited with me.
-> end
=== kenji_meet_b
kenji: Instinct is just a model you can't inspect. Interesting.
-> end

=== kenji_s1
kenji: I want to show you something. My model flagged every big move this quarter. Two days late.
kenji.sad: It's perfect at predicting the past. My boss calls it 'a very expensive rear-view mirror'.
* Maybe the market is more than numbers. -> kenji_s1_a {rel kenji 6}
* Add more data. -> kenji_s1_b {rel kenji 4}
=== kenji_s1_a
kenji: ...That's a hypothesis I can't test. I hate it. I'll think about it.
-> end
=== kenji_s1_b
kenji.happy: Yes! More data! Finally, someone who speaks my language.
-> end

=== kenji_s2
kenji.sad: They shut down my strategy. Two years of work, switched off in one meeting.
kenji: I could go to another fund. Or I could build something real for once.
? company -> kenji_s2_company
* Build something real. You're good at it. -> kenji_s2_a {rel kenji 6 ; flag kenji_hireable}
=== kenji_s2_company
* Come build something real with me at $company. -> kenji_s2_b {rel kenji 7 ; flag kenji_hireable}
=== kenji_s2_a
kenji.happy: Something real. Okay. Ping me if you ever need an engineer who loves spreadsheets.
-> end
=== kenji_s2_b
kenji.happy: ...My model says yes with 94% confidence. Make me an offer.
-> end

=== dot_meet
dot: Hello, dear. Dorothy Kim, but everyone calls me Dot. I taught maths at the high school for thirty-eight years.
dot: Half the traders in this town failed my algebra class. The other half cheated.
* Which half was Penny? -> dot_meet_a {rel dot 5}
* I was always good at maths. -> dot_meet_b {rel dot 2}
=== dot_meet_a
dot.smug: Both, dear. Somehow both.
-> end
=== dot_meet_b
dot: Wonderful. Then you'll know a 4% dividend for forty years is a very large number.
-> end

=== dot_s1
dot: I'll show you my portfolio, since you keep asking. It fits on an index card.
narr: Five tickers in neat handwriting. Purchase dates from decades ago.
dot.happy: I bought them, I kept them, I reinvested every penny. That's the whole secret. Nobody believes me because it's boring.
* Boring sounds wonderful. -> dot_s1_a {rel dot 6}
* Don't you ever want to sell? -> dot_s1_b {rel dot 3}
=== dot_s1_a
dot.happy: Good student. Gold star.
-> end
=== dot_s1_b
dot: Once, in 2001. Thank goodness my husband hid the phone.
-> end

=== dot_s2
dot: I've been watching you, dear. You've grown. Theo's proud of you, you know, though he'd never say.
dot: Jules was my student too. And Sam. And that awful Vale boy. He was polite, at least.
dot.happy: You're the first student I've had since retiring. I hope you don't mind.
* I'd be honoured, Mrs. Kim. -> dot_s2_a {rel dot 7 ; cash 500}
=== dot_s2_a
dot.happy: A little graduation present. Invest it. In something boring.
-> end

=== luca_meet
luca: Morning! What can I get you? Let me guess. No, don't tell me. Flat white, extra hot, slightly anxious.
* That's... exactly right. -> luca_meet_a {rel luca 5}
* Just a tea, please. -> luca_meet_b {rel luca 2}
=== luca_meet_a
luca.smug: Fifteen years behind this counter. I can read people like a menu.
-> end
=== luca_meet_b
luca.surprised: Tea. In a coffee shop. Respect. Pure chaos energy.
-> end

=== luca_s1
luca: Can I show you something? Don't laugh.
narr: Luca pulls out a notebook full of sketches: a tiny shop, a roaster in the window, a name in curly letters.
luca: 'Bianchi Roasters'. I've saved for six years. I'm about halfway.
* It's beautiful. You'll get there. -> luca_s1_a {rel luca 6}
* Have you thought about investors? -> luca_s1_b {rel luca 4}
=== luca_s1_a
luca.happy: Thanks, $name. Next coffee's on me. Every coffee's on me.
-> end
=== luca_s1_b
luca: Investors? For coffee beans? ...Huh. Maybe one day.
-> end

=== luca_s2
luca.sad: Bad news. The landlord is tripling the Grind's rent. The owner might close by summer.
luca: I could go back to bartending. Or find something new. Something with a future.
* Things will work out. They always do for good people. -> luca_s2_a {rel luca 6 ; flag luca_hireable}
=== luca_s2_a
luca.happy: Hope so. And hey, if you ever need someone to keep a team caffeinated, you know where I am.
-> end

=== nina_meet
nina: Shh, I'm tuning. ...There. Nina Volkova. I book every show at the Grand Hall and play in half of them.
* What's on this week? -> nina_meet_a {rel nina 4}
* I don't really know classical music. -> nina_meet_b {rel nina 5}
=== nina_meet_a
nina.happy: A string quartet, a jazz night and a magician who is mostly a pickpocket. Come to all three.
-> end
=== nina_meet_b
nina.happy: Good. Then you'll hear it for real, not for show.
-> end

=== nina_s1
nina.sad: Ticket sales are down a third this season. When people are scared about money, music is the first thing they cut.
nina: There's a charity concert for the music school next month. We need a sponsor, or it's cancelled.
* [cash >= 500] I'll sponsor it. ($500) -> nina_s1_a {cash -500 ; rel nina 9 ; flag nina_sponsor}
* I can't right now, but I'll spread the word. -> nina_s1_b {rel nina 3}
=== nina_s1_a
nina.happy: You... really? The children will play your name into the encore. Thank you!
-> end
=== nina_s1_b
nina: That helps too. Thank you. I'll find a way.
-> end

=== nina_s2
narr: The Grand Hall is empty. Nina is alone on stage with her violin.
nina: I wrote something. I've never played it for anyone. Will you listen?
narr: The music fills the hall. It sounds like a busy morning on the Exchange, and then like the river at night.
* That was beautiful. -> nina_s2_a {rel nina 7}
=== nina_s2_a
nina.happy: It's called 'Ticker Town'. You're in the second movement. The fast bit.
-> end

=== hugo_meet
hugo: Bull Market Tacos! First time? Try the Margin Call. Very spicy. No refunds.
* One Margin Call, please. -> hugo_meet_a {rel hugo 5 ; cash -9}
* Is it really that spicy? -> hugo_meet_b {rel hugo 3}
=== hugo_meet_a
hugo.happy: Brave! Here's water. You'll need it. Nine dollars, my friend.
-> end
=== hugo_meet_b
hugo.smug: A trader asked me that once. He cried. Then he ordered two more.
-> end

=== hugo_s1
hugo.sad: The truck's engine died this morning. Smoke everywhere. The mechanic wants eight hundred dollars.
hugo: Without the truck, no tacos. Without tacos, no rent. It's a very spicy situation.
* [cash >= 800] I'll lend you the $800. -> hugo_s1_a {cash -800 ; rel hugo 9 ; flag hugo_loan}
* That's rough. I hope it works out. -> hugo_s1_b {rel hugo 2}
=== hugo_s1_a
hugo.surprised: You'd... really? I'll pay you back, I swear on my abuela's salsa.
-> end
=== hugo_s1_b
hugo: Thanks. I'll sell my good knives. I have bad knives too. They're fine.
-> end

=== hugo_s2
hugo.happy: Guess what! A food magazine wrote about the truck. The line goes to the bridge now!
? flag hugo_loan -> hugo_s2_repay
hugo: I'm thinking about a second truck. Maybe a little restaurant one day.
-> end
=== hugo_s2_repay
hugo: And here. Your eight hundred, plus four hundred for believing in me. No arguing.
~ cash 1200 ; rel hugo 4
-> end

=== zoe_meet
zoe: Oh! Sorry, I'm the intern. Zoe Alvarez. I was supposed to bring Theo his coffee forty minutes ago.
* Want help finding him? -> zoe_meet_a {rel zoe 5}
* Theo's coffee is sacred. Run. -> zoe_meet_b {rel zoe 3}
=== zoe_meet_a
zoe.happy: Would you? He hides behind the big board. I think he naps there.
-> end
=== zoe_meet_b
zoe.surprised: Oh no. Oh no no no. Nice to meet you! Bye!
-> end

=== zoe_s1
zoe: Weird question. My thesis is on how retail traders make decisions. Could I interview you?
* Sure. Ask me anything. -> zoe_s1_a {rel zoe 6 ; time 30}
* Only if I get a copy. -> zoe_s1_b {rel zoe 5}
=== zoe_s1_a
narr: Zoe asks thirty questions in thirty minutes. She writes 'chaotic but principled' in her notes.
zoe.happy: This is gold! Thank you!
-> end
=== zoe_s1_b
zoe.happy: Deal! It's 90 pages. You'll love chapter four. It's about you. Anonymously.
-> end

=== zoe_s2
zoe.happy: I passed! My thesis got a distinction! My professor called it 'unusually grounded in reality'.
zoe: That's because of you. So... thank you. Will you come to my graduation?
* Wouldn't miss it. -> zoe_s2_a {rel zoe 7 ; flag zoe_grad}
=== zoe_s2_a
zoe.happy: My parents are closing the shop for the day. They never close the shop!
-> end

=== ben_meet
ben: Morning. Ben Carver, bank security. Twenty years at this door.
ben: You walk in like someone who's about to ask for a big loan. Or a small one, very confidently.
* Just opening an account. -> ben_meet_a {rel ben 3}
* Twenty years? You must have stories. -> ben_meet_b {rel ben 5}
=== ben_meet_a
ben: Desk on the left. Ask for Sam. He's the nice one.
-> end
=== ben_meet_b
ben.smug: A few. Mostly about people who thought nobody was watching.
-> end

=== ben_s1
ben: Can I ask you something, since you know the markets? My daughter's starting college in two years.
ben: I've saved a bit. A guy at the gym says to put it all in Glide Scooters.
* Index funds. Boring and safe for a deadline. -> ben_s1_a {rel ben 7}
* Glide could double. Or vanish. -> ben_s1_b {rel ben 3}
=== ben_s1_a
ben.happy: Boring. I like boring. Boring is my whole job. Thanks.
-> end
=== ben_s1_b
ben: Vanish is not a word I want near my daughter's tuition. Thanks for being honest.
-> end

=== ben_s2
ben: Twenty years at that door today. Mr. Marsh gave me a cake shaped like a door. It was a strange cake.
ben.sad: My wife says I should retire. But who'd notice the people who look scared walking in?
* You notice people. That's rare. -> ben_s2_a {rel ben 7}
=== ben_s2_a
ben.happy: I noticed you, first day. Thought, that one's going places. I'm right a lot.
-> end

=== bea_meet
bea: Beatrix Calloway. Calloway Ventures. You have forty seconds, pitch me something.
* A taco truck. But two of them. -> bea_meet_a {rel bea 5}
* I'm not here to pitch. -> bea_meet_b {rel bea 4}
=== bea_meet_a
bea.happy: Scalable, delicious, terrible margins. I've funded worse. Call me Bea.
-> end
=== bea_meet_b
bea.surprised: Nobody is ever not here to pitch. How refreshing. Call me Bea.
-> end

=== bea_s1
bea: Let's practise. Pretend I'm a cold-hearted investor. Which is easy, because I am.
? company -> bea_s1_company
bea: You don't have a company yet. So pitch me yourself. Why should anyone back you?
* Because I learn faster than I lose. -> bea_s1_a {rel bea 6}
=== bea_s1_company
bea: Pitch me $company. One sentence.
* We build something people actually want, and we're patient. -> bea_s1_a {rel bea 6}
* We're going to be huge. Trust me. -> bea_s1_b {rel bea 2}
=== bea_s1_a
bea.happy: Not bad. Short, honest, slightly smug. I'd take a second meeting.
-> end
=== bea_s1_b
bea.smug: Every founder says that. The ones who make it never do.
-> end

=== bea_s2
bea.sad: You want to know my worst bet? My own brother's company. I gave him everything. It lasted eleven months.
bea: We didn't speak for five years. He runs a bakery now. Happiest man I know.
* Maybe the bet paid off differently. -> bea_s2_a {rel bea 7}
=== bea_s2_a
bea.happy: ...You might be a better investor than me, $name. Don't tell my partners.
-> end

=== malik_meet
malik: Where to? Oh, sorry, habit. Malik. I drive the yellow cab. Every suit in town has sat in my back seat.
* Do they talk a lot? -> malik_meet_a {rel malik 5}
* Nice to meet you, Malik. -> malik_meet_b {rel malik 3}
=== malik_meet_a
malik.smug: They forget I have ears. It's very educational.
-> end
=== malik_meet_b
malik.happy: Likewise! Need a ride, you call me. Locals get the scenic route for free.
-> end

=== malik_s1
malik.sad: Slow night. Those rental scooters are eating my fares. Who wants a cab when you can fall off a scooter for two dollars?
* People will always need a good driver. -> malik_s1_a {rel malik 6}
* Short Glide Scooters. Revenge is a dish best served cold. -> malik_s1_b {rel malik 5}
=== malik_s1_a
malik.happy: You're right. Scooters can't carry suitcases. Or gossip.
-> end
=== malik_s1_b
malik.smug: Ha! I like how you think. I don't know how to short anything, but I like it.
-> end

=== malik_s2
malik: I've been driving fifteen years. I think I'm done. My back is done, at least.
malik: I know every person in this town. There must be a job for someone who knows everyone.
* Sales. You'd be brilliant at sales. -> malik_s2_a {rel malik 6 ; flag malik_hireable}
=== malik_s2_a
malik.happy: Sales! I've been selling the scenic route for years. Call me if you need someone.
-> end

=== grace_meet
grace: Grace Liu, Securities Commission. Don't look nervous. Nervous people are interesting to me.
* I have nothing to hide. -> grace_meet_a {rel grace 5}
* Is that a threat? -> grace_meet_b {rel grace 2}
=== grace_meet_a
grace.happy: Good. Keep it that way, and we'll get along fine.
-> end
=== grace_meet_b
grace.smug: It's a public service announcement. Have a lovely day.
-> end

=== grace_s1
grace: A friendly word, off the record. People in this town trade on whispers. Some of those whispers are illegal.
grace: If someone gives you inside information, actual inside information, walk away. Promise me.
* I play it straight. Always. -> grace_s1_a {rel grace 7 ; flag grace_trust}
* Everyone uses tips. It's how this town works. -> grace_s1_b {rel grace -3}
=== grace_s1_a
grace.happy: I believe you. That's not something I say often.
-> end
=== grace_s1_b
grace.angry: Rumours are fine. Secrets are not. Learn the difference before I have to teach it.
-> end

=== grace_s2
grace.sad: We lost another case today. They had twelve lawyers. We had me and an intern.
grace: Sometimes I think I could do more good inside a company, keeping it honest from day one.
* Any company would be lucky to have you. -> grace_s2_a {rel grace 6 ; flag grace_hireable}
=== grace_s2_a
grace.happy: Clean books, clear conscience. If you ever need a finance lead, I'm listening.
-> end

=== arjun_meet
arjun: Hey! Quick question. Would you pay for an app that tells you which coffee shop has free tables? Be honest.
* Absolutely. -> arjun_meet_a {rel arjun 4}
* There are only two coffee shops. -> arjun_meet_b {rel arjun 5}
=== arjun_meet_a
arjun.happy: Customer number one! I'm Arjun. Fourth startup. This is the one.
-> end
=== arjun_meet_b
arjun.sad: ...Yeah. Okay. Pivot. I'm Arjun. Nice to meet my first focus group.
-> end

=== arjun_s1
arjun: So I heard you're in the startup game too. Friendly rivals?
? company -> arjun_s1_company
arjun: Well, when you start one. I give you six months. I mean that as a compliment.
* Friendly rivals it is. -> arjun_s1_a {rel arjun 6}
=== arjun_s1_company
arjun: $company, huh? Not bad. Not as good as mine, obviously. Rivals?
* Rivals. May the best founder win. -> arjun_s1_a {rel arjun 6}
=== arjun_s1_a
arjun.happy: Deal. Loser buys coffee. Winner also buys coffee, because Luca insists.
-> end

=== arjun_s2
arjun.sad: It's over. We ran out of money on Tuesday. Fourth startup, fourth funeral.
arjun: I'm a good engineer, you know. I'm just a terrible business person.
* Then work with someone who handles the business. -> arjun_s2_a {rel arjun 6 ; flag arjun_hireable}
=== arjun_s2_a
arjun.happy: ...You mean you. Okay. If you ever want a second-time founder who writes great code, call me.
-> end

=== sofia_meet
sofia: Welcome to the lobby gallery. Please don't touch anything. Sofia Rossi.
* What's the most valuable piece here? -> sofia_meet_a {rel sofia 2}
* Which one is your favourite? -> sofia_meet_b {rel sofia 6}
=== sofia_meet_a
sofia.smug: The one you can't afford. Kidding. Partly.
-> end
=== sofia_meet_b
sofia.happy: The small seascape in the corner. Worth nothing. Worth everything.
-> end

=== sofia_s1
sofia: I have a painting for you. A young artist, nobody knows her yet. I think she'll be famous in a year.
sofia: Two thousand dollars. You can hang it, or treat it as an investment. Your choice.
* [cash >= 2000] I'll take it. -> sofia_s1_a {cash -2000 ; rel sofia 6 ; flag sofia_painting}
* Not right now. -> sofia_s1_b {rel sofia 2}
=== sofia_s1_a
sofia.happy: Excellent taste. It's yours. Don't hang it near the radiator.
-> end
=== sofia_s1_b
sofia: Pity. Someone else will be very lucky.
-> end

=== sofia_s2
sofia.happy: Remember the artist I told you about? She just sold out a show in the city.
? flag sofia_painting -> sofia_s2_buy
sofia: I told you so. I'm insufferable when I'm right.
~ rel sofia 3
-> end
=== sofia_s2_buy
sofia: A collector wants your painting. They're offering six thousand.
* Sell it. Profit is profit. -> sofia_s2_a {cash 6000 ; rel sofia 4}
* Keep it. I like it. -> sofia_s2_b {rel sofia 9}
=== sofia_s2_a
sofia: A tidy return. You'd make a decent dealer.
-> end
=== sofia_s2_b
sofia.happy: You kept it because you love it. Now you're a collector.
-> end

=== abe_meet
abe: Five dollars a game. Sit, sit. Abe Lindqvist. I traded on the old floor with Theo Grant and your uncle.
* You knew Walt? -> abe_meet_a {rel abe 6}
* Do you ever lose? -> abe_meet_b {rel abe 3}
=== abe_meet_a
abe.happy: Knew him? He beat me at this board two hundred times. I won once. He let me.
-> end
=== abe_meet_b
abe.smug: To the pigeons, occasionally. They cheat.
-> end

=== abe_s1
abe: A real game today. Twenty dollars. Show me how you think.
* Attack early. Go for the king. -> abe_s1_a {cash -20 ; rel abe 4}
* Play slowly. Wait for a mistake. -> abe_s1_b {cash 20 ; rel abe 6}
=== abe_s1_a
abe.smug: Checkmate in nine. You trade like that too, I bet. Slow down.
-> end
=== abe_s1_b
abe.surprised: ...I made a mistake. You waited for it. That's how money is made, kid. Take your twenty.
-> end

=== abe_s2
abe: Let me tell you about Walt. Everyone knows he lost to Vale. Nobody knows what he did after.
abe: He spent ten years teaching kids at the community centre how the market works. For free.
abe.sad: Never mentioned it to anyone. Said bragging about kindness spoils it.
* That sounds exactly like him. -> abe_s2_a {rel abe 7 ; rel theo 2}
=== abe_s2_a
abe.happy: It does. And you're a bit like him too. Now, one more game. I'll go easy.
-> end

=== harper_meet
harper: Is this mic on? Oh, you're a person. Hi! Harper Quinn, 'Bulls & Bears', the town's number one finance podcast.
harper: Number one of two. The other one is Penny's livestream.
* I've heard of it! -> harper_meet_a {rel harper 5}
* What's it about? -> harper_meet_b {rel harper 3}
=== harper_meet_a
harper.happy: You have? Oh, wow, okay, I'm putting you in the next episode's thank-yous.
-> end
=== harper_meet_b
harper: Markets, money, and who's feuding with whom. Mostly the feuding.
-> end

=== harper_s1
harper: Come on the show! Ten minutes. Our listeners love a real trader.
* Keep it humble. Talk about the losses. -> harper_s1_a {rel harper 6 ; time 30}
* Go big. Brag about the wins. -> harper_s1_b {rel harper 4 ; time 30}
=== harper_s1_a
harper.happy: That was so honest! Our downloads are going to spike. People love a real person.
-> end
=== harper_s1_b
harper.smug: Very confident! Our comments section is going to be a war zone. I love it.
-> end

=== harper_s2
harper: Off the record? I think I've found something big. A company in town is hiding a lot of debt.
harper.sad: If I'm wrong, they'll sue me. If I'm right, they'll sue me harder.
* Check every fact twice, then publish. -> harper_s2_a {rel harper 7}
=== harper_s2_a
harper.happy: Twice, then a third time for luck. Thanks, $name. You'd make a great producer.
-> end
";
    }
}
