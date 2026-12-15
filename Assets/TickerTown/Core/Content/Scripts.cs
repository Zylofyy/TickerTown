namespace TickerTown
{
    /// <summary>All dialogue, written in the Ticker Town dialogue script format (see DialogueParser).</summary>
    public static partial class Scripts
    {
        public const string Main = @"
=== prologue
narr: January 2nd. A cramped apartment above a noodle shop in Ticker Town.
narr: Your uncle Walt left you three things: $10,000, his old trading rig, and a handwritten note.
narr: 'Kid - the market is just people in a crowd, being people. Learn the people and you'll learn the market.'
narr: 'Theo Grant at the Exchange owes me a favour. Go say hi. And for heaven's sake, don't bet it all on one stock. - Walt'
you: ...Alright, Uncle Walt. Let's see what this old machine can do.
~ flag prologue_done
narr: TIP: Tap the DESK to use your computer. TickerTrade is for trading; the other tabs have news, chat and more. The market is open 9:30 to 16:00 on weekdays.
narr: TIP: Tap MAP to travel around town and meet people. Your phone can trade on the go, but it costs battery.
-> end

=== mixer
narr: The Grand Hall glitters. Waiters glide past with tiny food on enormous plates.
? met vera -> mixer_gus
vera: You must be the one Theo keeps mentioning. Vera Lin, Nimbus Systems.
vera.smug: He says you have Walt's instincts. We'll see.
~ met vera ; rel vera 5
-> mixer_gus
=== mixer_gus
? met gus -> mixer_rex
gus.happy: And I'm Gus! Okafor Foods! Have you tried the jollof? I brought it myself. The caterers were offended.
~ met gus ; rel gus 5
-> mixer_rex
=== mixer_rex
? met rex -> mixer_maya
rex: Rex Halvorsen, Petrolux. If you want to make real money, kid, come see me at the Tower.
~ met rex ; rel rex 3
-> mixer_maya
=== mixer_maya
? met maya -> mixer_helena
maya.happy: Hi! Sorry, I'm hiding from my investors behind this plant. I'm Maya. Pixelpop?
~ met maya ; rel maya 5
-> mixer_helena
=== mixer_helena
? met helena -> mixer_end
helena: Oh! Hello. I'm Helena Ruiz, HelixGen. I'm only here because my board made me come. Is that obvious?
~ met helena ; rel helena 5
-> mixer_end
=== mixer_end
narr: By the end of the night your pockets are full of business cards and your stomach is full of jollof.
narr: The CEOs know your face now. You'll find them at the Corporate Tower on weekdays.
~ flag mixer_done ; time 120
-> end

=== gala
narr: The Winter Gala. Chandeliers, a string quartet, and every important person in Ticker Town.
mc: Ladies and gentlemen, welcome! Before dinner, the Chamber's annual Trader of the Year award!
? nw >= 1000000 -> gala_award
? nw >= 250000 -> gala_mention
mc: This year's winner is... Marcus Vale! Again!
narr: Polite applause. Marcus raises a glass in your direction. Next year, perhaps.
-> gala_friends
=== gala_award
mc: And this year's winner, after a truly remarkable first year... $name!
narr: The hall erupts. Somewhere at the back, Theo is whistling with two fingers.
~ flag trader_of_year
-> gala_friends
=== gala_mention
mc: And a special mention for this year's rising star: $name!
narr: Warm applause. Not bad for someone who started with a dusty rig and ten grand.
-> gala_friends
=== gala_friends
? rel theo >= 60 -> gala_theo
-> gala_2
=== gala_theo
theo.happy: Look at you, kid. Walt would be over the moon.
-> gala_2
=== gala_2
? rel penny >= 60 -> gala_penny
-> gala_3
=== gala_penny
penny.happy: I'm live-streaming this! Say hi to chat! They love you! Mostly!
-> gala_3
=== gala_3
? rel rosa >= 60 -> gala_rosa
-> gala_4
=== gala_rosa
rosa.happy: These cocktails are terrible. Don't tell anyone I said that. Come by later and I'll make you a real one.
-> gala_4
=== gala_4
? listed -> gala_ipo
-> gala_end
=== gala_ipo
narr: People keep stopping you to say they bought $ticker. Some of them even mean it.
-> gala_end
=== gala_end
narr: Long past midnight, you walk home through the snow. The city lights glitter like ticker tape.
~ flag gala_done ; time 180
-> end

=== office_first
narr: Your new office. It smells like fresh paint and ambition.
narr: Use the Manage button below to run $company: hire staff, build products and plan your IPO. Friends you hire will work here on weekdays.
-> end

=== agent_visit
narr: There's a knock at your door.
agent: Good evening. Agent Kerr, Securities Commission. We're reviewing trades in Petrolux made just before its oil field announcement.
agent: Your account bought shares days before. Mr. Halvorsen has been very talkative since his arrest.
* I'll cooperate fully. -> agent_coop {call fine_small}
* I have no idea what you mean. -> agent_deny {call fine_big}
=== agent_coop
agent: Cooperation is noted. You'll pay a fine and hand back your profits. Don't let me see your name again.
-> end
=== agent_deny
agent.angry: We have Mr. Halvorsen's phone records. The fine just doubled. Good evening.
-> end
";

        public const string Traders = @"
=== theo_meet
theo: Well, I'll be. You've got Walt's nose. You must be the kid.
theo.happy: Theo Grant. Forty years on this floor. Your uncle and I traded side by side back when we still shouted our orders.
* Walt said you owe him a favour. -> theo_meet_favour {rel theo 3}
* Nice to meet you, Mr. Grant. -> theo_meet_polite {rel theo 5}
=== theo_meet_favour
theo.smug: Ha! He would say that. Fine. Here's the favour.
-> theo_meet_2
=== theo_meet_polite
theo.happy: Mister Grant was my father. Call me Theo.
-> theo_meet_2
=== theo_meet_2
theo: Walt's old second monitor is gathering dust in my storage. I'll have it sent to your place.
theo: With two screens you can set LIMIT and STOP orders. Buy only below a price, or sell automatically if things go south.
~ rig 1 ; sfx coin
narr: Your rig was upgraded! Limit and stop orders unlocked.
theo: Now go make a trade. Small, mind you. Come back when you've felt the market bite.
-> end

=== theo_short
theo: So, you've made your first trades. How's it feel?
* Exciting! -> theo_short_a
* Terrifying. -> theo_short_b {rel theo 2}
=== theo_short_a
theo.happy: Good. Hold onto that. Now here's something exciting AND terrifying.
-> theo_short_c
=== theo_short_b
theo.happy: Good. That means you're paying attention.
-> theo_short_c
=== theo_short_c
theo: You can SHORT a stock. Borrow shares, sell them, buy them back later. If the price falls, you pocket the difference.
theo.angry: But if it rises, there's no ceiling on your losses. Keep enough equity or the broker will close you out.
* Teach me how. -> theo_short_d {flag unlock_short ; rel theo 4}
* That sounds like gambling. -> theo_short_e {flag unlock_short ; rel theo 6}
=== theo_short_d
theo: It's unlocked on your TickerTrade account now. Use it like a scalpel, not a sledgehammer.
-> end
=== theo_short_e
theo.happy: It is. That's exactly why I'm showing you, so you respect it. It's on your TickerTrade account if you ever need it.
-> end

=== theo_walt
theo.sad: You've been asking about Walt. Alright. Sit down.
theo: Twenty years ago, your uncle went toe-to-toe with Victor Vale. Marcus's father.
theo: Walt was sure Vale's fund was a house of cards. He shorted everything Vale touched.
theo.sad: He was right. But he was early. Vale squeezed him, and Walt lost nearly everything.
theo: Two years later Vale's fund collapsed, exactly like Walt said. Too late to matter.
* That's awful. -> theo_walt_a {rel theo 6}
* Being right too early is the same as being wrong. -> theo_walt_b {rel theo 8}
=== theo_walt_a
theo: He never got bitter. Just quieter. He'd have liked you.
-> end
=== theo_walt_b
theo.surprised: ...That's exactly what Walt used to say. Word for word. You really are his kin.
-> end

=== theo_underwriter
theo: Heard you've got a company now. Look at you.
theo: When you go public you'll need an underwriter. Someone to vouch for you to the big money.
theo.happy: I've still got friends on the syndicate desks. I'll do it for three percent instead of the usual seven.
* Thank you, Theo. Really. -> theo_uw_a {flag theo_underwriter ; rel theo 5}
=== theo_uw_a
theo.happy: Don't thank me. Make me look good.
-> end

=== theo_jacket
theo: I've decided. After the Winter Gala, I'm retiring. Forty-one years is enough shouting.
theo: I want you to have this. My trading jacket. Walt bought it for me after my first big win.
narr: Theo hands you a slightly threadbare navy jacket. It smells faintly of cigars and victory.
* I'll wear it every trading day. -> theo_jacket_a {rel theo 5 ; flag lucky_jacket}
=== theo_jacket_a
theo.happy: Not every day, kid. It's not THAT lucky. Just on the big ones.
-> end

=== penny_meet
penny.happy: OMG hi! Are you new? You have new-person energy. I'm Penny! I stream my trades.
penny: Forty thousand followers. Okay, thirty-eight. Some of them are bots. Probably.
* That sounds fun! -> penny_meet_a {rel penny 5}
* Isn't streaming your trades risky? -> penny_meet_b {rel penny 2}
=== penny_meet_a
penny.happy: It IS fun! Losing money live is a whole genre now.
-> penny_meet_c
=== penny_meet_b
penny.smug: Risky is my middle name. Actually it's Soo-jin. But spiritually, Risky.
-> penny_meet_c
=== penny_meet_c
penny: If you ever want the hottest gossip on the Venture board, I'm here most mornings. Bring pastries.
-> end

=== penny_glde
penny.happy: Okay don't tell anyone, but I just put EVERYTHING into Glide Scooters. On margin!
penny: GLDE is the people's stock. It's going to the moon. Chat agrees.
* Penny, that's way too risky. -> penny_glde_a {rel penny 2 ; flag penny_warned}
* To the moon! -> penny_glde_b {rel penny 5}
=== penny_glde_a
penny.sad: Ugh, you sound like my mom. ...But fine, I'll think about it. Maybe.
-> end
=== penny_glde_b
penny.happy: YES. Finally someone gets it!
-> end

=== penny_crisis
penny.sad: Hey. You heard, right? GLDE. It's gone. Everything's gone.
? flag penny_warned -> penny_crisis_warned
-> penny_crisis_2
=== penny_crisis_warned
penny.sad: You told me. You literally told me and I didn't listen.
-> penny_crisis_2
=== penny_crisis_2
penny.sad: And it was on margin, so now I owe the broker $8,000 I don't have. My stream is a meme. A bad one.
* [cash >= 8000] I'll lend you the $8,000. -> penny_lend {cash -8000 ; rel penny 20 ; flag penny_saved ; flag penny_loan ; setday penny_saved_day}
* [company] Come work for me. You'd be great at marketing. -> penny_job {rel penny 15 ; flag penny_saved ; setday penny_saved_day}
* You'll bounce back. You always do. -> penny_cheer {rel penny 4 ; flag penny_saved ; setday penny_saved_day}
* That's what happens when you gamble. -> penny_harsh {rel penny -12}
=== penny_lend
penny.surprised: You'd... seriously? I'll pay you back. Every cent. With interest. I swear on my ring light.
-> end
=== penny_job
penny.surprised: A real job? With a desk? Okay. Okay! Find me whenever you're ready to make it official!
-> end
=== penny_cheer
penny: ...Yeah. Yeah, I always do. Thanks. I needed someone to say that.
-> end
=== penny_harsh
penny.angry: Wow. Thanks. Really helpful.
-> end

=== penny_payback
penny.happy: GUESS WHAT. I started a new stream: 'Don't Be Like Me'. It's all about my worst trades.
penny.happy: It blew up! Sponsors! Merch! Turns out people love learning from disasters.
? flag penny_loan -> penny_payback_loan
penny: And it started because you believed in me. So... thanks.
~ rel penny 8
-> end
=== penny_payback_loan
penny: Here's your $8,000 back. Plus ten percent. Plus a hug. The hug is mandatory.
~ cash 8800 ; rel penny 8 ; unflag penny_loan ; sfx coin
-> end

=== penny_best
penny: Can I tell you something? Before you, this whole town felt like a game I was losing.
penny.happy: Now it feels like a co-op game. With a really good teammate.
~ rel penny 5
-> end

=== rosa_meet
rosa: Welcome to the Bull & Bear. I'm Rosa. Don't touch the bell over the bar unless you're buying a round for everyone.
* What do you recommend? -> rosa_meet_a {rel rosa 4}
* Do you hear a lot of secrets in here? -> rosa_meet_b {rel rosa 2}
=== rosa_meet_a
rosa.happy: The 'Margin Call'. Tequila, lime, regret. Goes down easy, hits you later. Like most trades.
-> end
=== rosa_meet_b
rosa.smug: Honey, I hear everything. The trick is knowing what's worth repeating.
rosa: Be a regular and maybe you'll find out.
-> end

=== rosa_rumor
rosa: Want a bit of gossip? On the house.
rosa: A couple of Petrolux suits were in here last week. Very late, very drunk. Talking about 'the shredder working overtime'.
rosa.smug: Might be nothing. Might be something. I just pour the drinks.
~ flag rosa_ptlx_rumor
* Interesting... thanks, Rosa. -> rosa_rumor_a {rel rosa 4}
=== rosa_rumor_a
rosa: You didn't hear it from me.
-> end

=== rosa_dream
rosa: Can I tell you something? I've been saving for years to open my own place. 'Rosa's'.
rosa: Good light, good music, no hedge fund guys. I'm $60,000 short of making it real.
* [cash >= 60000] I'll invest. $60,000 for a 30% share. -> rosa_invest {cash -60000 ; flag rosa_owns_bar ; setday rosa_invest_day ; rel rosa 20}
* Talk to Sam at Harbor Bank about a small-business loan. -> rosa_loan {rel rosa 5 ; flag rosa_bar_done ; flag rosa_hireable}
* It's risky. Restaurants fail all the time. -> rosa_no {rel rosa -6 ; flag rosa_bar_done ; flag rosa_hireable}
=== rosa_invest
rosa.surprised: Are you serious? ...You're serious. Oh my god.
rosa.happy: Give me three weeks. Come by the bar in the evening when it's ready. I want you there for the opening.
-> end
=== rosa_loan
rosa: Sam turned me down last year. But maybe with a better plan... Thanks for believing it's possible.
rosa: Honestly? Some days I think I just need a change. If you ever need someone who can wrangle people, call me.
-> end
=== rosa_no
rosa.sad: Yeah. Yeah, you're probably right. Back to the bar it is.
rosa: If you ever need someone to keep a team in line, though... I'm wasted on cocktails.
-> end

=== rosa_opening
narr: The old storefront next to the Bull & Bear has new gold lettering: ROSA'S.
rosa.happy: You came! Everyone, this is my partner! Thirty percent! Drinks are on them. Kidding. On me.
narr: The night is warm and loud. Even Theo dances, badly.
~ rel rosa 10 ; flag rosa_bar_done ; time 120
narr: Your 30% share of Rosa's will pay you a cut of the profits every month.
-> end

=== rosa_close
rosa: Closing time. Stay a minute?
rosa: When I was a kid my dad tended bar too. He said a bartender's job is to make strangers feel like regulars.
rosa.happy: Somewhere along the way you stopped being a regular. You're family now.
~ rel rosa 5
-> end

=== marcus_meet
marcus: You're in my light.
* Sorry. I'm new around here. -> marcus_meet_a {rel marcus 2}
* Then move. -> marcus_meet_b {rel marcus 4 ; flag marcus_sass}
=== marcus_meet_a
marcus.smug: New. I can tell. Marcus Vale, Vale Capital. You'll hear about me.
-> end
=== marcus_meet_b
marcus.surprised: ...Huh. A spine. Marcus Vale, Vale Capital.
marcus.smug: I eat spines for breakfast, but I respect them.
-> end

=== marcus_walt
marcus.smug: Walt's kid. I looked you up. Your uncle was the man who bet against my father and lost.
marcus: Victor Vale crushed him. Taught the whole town a lesson about betting against a Vale.
* My uncle was right. Your father's fund collapsed. -> marcus_walt_a {rel marcus 3 ; flag marcus_rival}
* That was their fight, not ours. -> marcus_walt_b {rel marcus 6}
=== marcus_walt_a
marcus.angry: ...Careful. Being right and being paid are different things. I intend to be both.
-> end
=== marcus_walt_b
marcus.surprised: Hm. Mature. Disappointing, but mature.
-> end

=== marcus_pxpg
marcus.smug: Want a free lesson? I'm short Pixelpop. Heavily.
marcus: The studio is bleeding cash. Vera Lin wants to buy it cheap, and my short helps her get a bargain. Everybody wins.
marcus.smug: Except the kid with the frog game.
* That's ruthless. -> marcus_pxpg_a {flag marcus_short_pxpg ; rel marcus 2}
* What if someone bought enough shares to block the sale? -> marcus_pxpg_b {flag marcus_short_pxpg ; rel marcus 4}
=== marcus_pxpg_a
marcus: That's the market. It doesn't do feelings.
-> end
=== marcus_pxpg_b
marcus.smug: Then they'd be a fool. A fool with five percent of a sinking ship gets to choose which deck to drown on.
narr: If you owned 5% of Pixelpop (PXPG) before July 20, you might decide its fate...
-> end

=== marcus_truce
marcus: ...Well. You got me.
? flag marcus_lost -> marcus_truce_ipo
marcus: That Pixelpop game. Starlight Diner. I covered my short at triple the price I sold it at.
-> marcus_truce_2
=== marcus_truce_ipo
marcus: My short on $company. I covered at a loss my father would have disowned me for.
-> marcus_truce_2
=== marcus_truce_2
marcus: I've spent twenty years trying to be Victor Vale. Turns out he wasn't worth being.
* Truce? -> marcus_truce_a {rel marcus 15 ; flag marcus_truce}
* Enjoy the loss. -> marcus_truce_b {rel marcus 5 ; flag marcus_truce}
=== marcus_truce_a
marcus.happy: Truce. And if you ever need a closer on your sales team... I'm suddenly available. My partners are 'reconsidering my role'.
-> end
=== marcus_truce_b
marcus.smug: Fair. I'd have said worse. Truce anyway. Call me if you need someone who can sell ice to a snowman.
-> end

=== marcus_close
marcus: My father called today. First time in three years. He said he'd read about you.
marcus.sad: He asked if I could introduce him. To you.
marcus.smug: ...I told him to buy your stock like everyone else.
~ rel marcus 5
-> end

=== jules_meet
jules: Jules Moreau, Ticker Town Ledger. Business desk. Mind if I ask what you're trading?
* Mostly the Venture board. -> jules_meet_a {rel jules 3}
* That's private. -> jules_meet_b {rel jules 5}
=== jules_meet_a
jules: Ah, the casino. Kidding. Mostly.
-> jules_meet_c
=== jules_meet_b
jules.happy: Good answer. You'd be surprised how many people tell a journalist everything.
-> jules_meet_c
=== jules_meet_c
jules: I'm always looking for sources who notice things. If you hear anything interesting, find me.
-> end

=== jules_ptlx
jules: Let me ask you something. Have you heard anything strange about Petrolux?
? flag rosa_ptlx_rumor -> jules_ptlx_choice
jules: No? Keep your ears open. Something doesn't add up in their filings.
-> end
=== jules_ptlx_choice
jules: You have. I can see it on your face.
* Someone mentioned late-night document shredding. -> jules_ptlx_share {flag jules_lead ; rel jules 10}
* Nothing I can repeat. -> jules_ptlx_keep {rel jules 2}
=== jules_ptlx_share
jules.surprised: Shredding? That fits. That fits perfectly. Thank you. I owe you one.
-> end
=== jules_ptlx_keep
jules: Fair enough. Sources are sacred. Mine included.
-> end

=== jules_story
jules: Your shredding tip cracked it open. Petrolux hid forty million in environmental fines and buried them in the accounts.
jules: The story runs August 14th. I'm telling you as a friend, not a source.
jules.sad: And as a friend, I'm going to pretend you don't own a single share of anything.
* Thanks for trusting me. -> jules_story_a {rel jules 6}
=== jules_story_a
jules: Just... be careful who you trust at that company.
-> end

=== jules_quit
~ flag jules_quit
jules.angry: I quit the Ledger. The owners killed my follow-up story. Brightwave has 'friends' at Petrolux.
jules: I'm done writing fluff for people who are scared of the truth.
? company -> jules_quit_company
jules: I'll figure something out. I always do.
-> end
=== jules_quit_company
* Come handle communications for $company. -> jules_quit_hire {rel jules 6}
* I'm sure something great is next. -> jules_quit_b {rel jules 3}
=== jules_quit_hire
jules.happy: A comms job where I get to tell the truth? Sold. Talk to me when you're ready to make an offer.
-> end
=== jules_quit_b
jules: Thanks. If you ever need someone who knows how stories work... you know where to find me.
-> end

=== jules_close
jules: Off the record? I'm writing a book. About this town. About the market.
jules.happy: You're in it. Under a fake name. I made you taller.
~ rel jules 5
-> end

=== sam_meet
sam.happy: Welcome to Harbor Bank! I'm Sam Ito, business lending. You're my first visitor today. And yesterday.
sam: If you ever want to start a company or need a loan, I'm your person. I love paperwork. Genuinely.
* You love paperwork? -> sam_meet_a {rel sam 4}
* Good to know. Thanks, Sam. -> sam_meet_b {rel sam 3}
=== sam_meet_a
sam.happy: It's like a puzzle where every piece is a signature!
-> end
=== sam_meet_b
sam: Anytime. Literally any time between nine and five.
-> end

=== sam_bonsai
sam.happy: Want to see a picture of my bonsai? Of course you do. This is Kenji. He's five.
sam: Patience is the whole thing with bonsai. You trim a little, wait a year, trim a little more.
* Sounds like long-term investing. -> sam_bonsai_a {rel sam 6}
* Sounds boring. -> sam_bonsai_b {rel sam -2}
=== sam_bonsai_a
sam.surprised: That's... exactly it! Compound growth, but leafy!
-> end
=== sam_bonsai_b
sam.sad: Boring is underrated. Boring pays the mortgage.
-> end

=== sam_loan
sam: I pulled your company's file. The numbers look promising, so I fought for a better credit line for you.
sam.happy: Higher limit, lower rate. Don't tell my manager I used the word 'fought'.
~ flag sam_loan_offer ; rel sam 4
-> end

=== sam_dilemma
sam.sad: Can I ask you something? Off the record?
sam: My manager wants me to approve a huge loan to Petrolux. The paperwork is... creative. If I refuse, I might lose my job.
* Refuse it. Your name is on that signature. -> sam_dilemma_a {rel sam 10 ; flag sam_hireable}
* Approve it. Protect your job. -> sam_dilemma_b {rel sam -4 ; flag sam_hireable}
=== sam_dilemma_a
sam: You're right. You're right! I'm going to refuse. And if they fire me... well. Maybe I'll need a new job.
-> end
=== sam_dilemma_b
sam.sad: ...Okay. Yeah. That's probably smart.
-> end

=== sam_close
sam.happy: I got promoted! Head of business lending! They said my 'judgement' impressed the board.
sam.happy: I named my newest bonsai after you. It's very small and very determined.
~ rel sam 5
-> end

=== priya_meet
priya: ...and if I cache the... oh. Hi. Sorry, I was talking to my code.
priya: Priya. I write software at Nimbus Systems. For now.
* For now? -> priya_meet_a {rel priya 4}
* What are you working on? -> priya_meet_b {rel priya 3}
=== priya_meet_a
priya.sad: Big company, lots of meetings. I'd rather build something people actually use.
-> end
=== priya_meet_b
priya.happy: A side project. Number fourteen. This one's going to get finished. Probably.
-> end

=== priya_napkin
priya: Look at this. Napkin number thirty-seven. An app that runs the whole back office of a small shop. Stock, payroll, everything.
priya: Every corner shop in town is doing this with paper and prayer.
* That's actually brilliant. -> priya_napkin_a {rel priya 6 ; flag priya_idea}
* Hasn't someone done that already? -> priya_napkin_b {rel priya 2 ; flag priya_idea}
=== priya_napkin_a
priya.happy: You think so? Nobody at Nimbus would even look at it.
-> end
=== priya_napkin_b
priya: Badly. Everyone's done it badly. That's the opportunity.
-> end

=== priya_quit
priya.happy: I did it. I quit Nimbus. I walked out holding a cactus and my dignity.
~ flag priya_open
? company -> priya_quit_company
priya: If you ever start a company... I want in. I mean it.
-> end
=== priya_quit_company
priya: And you have a company now. So. Hi. I'd like to be your engineer. Your best engineer.
* Let's build something together. -> priya_quit_yes {rel priya 6}
=== priya_quit_yes
priya.happy: Make me an offer whenever you're ready. Just use the Recruit option.
-> end

=== priya_launch
priya.happy: WE SHIPPED. It's live! People are using it! Someone left a five-star review that just says 'finally'.
~ rel priya 6
-> end

=== priya_close
priya: You know what the best part of this year was? Not the launch. Not the code.
priya.happy: It was someone finally saying yes to one of my napkins.
~ rel priya 5
-> end
";

        public const string Ceos = @"
=== vera_meet
vera: Vera Lin. Nimbus Systems. You've probably heard of us. Everyone has.
vera: I don't usually talk to retail investors, but you have an interesting look. Hungry.
* I'm a fan of Nimbus. -> vera_meet_a {rel vera 3}
* I don't own any Nimbus. Yet. -> vera_meet_b {rel vera 5}
=== vera_meet_a
vera.smug: Everybody's a fan of a winner. Prove it with your portfolio.
-> end
=== vera_meet_b
vera.happy: 'Yet.' I like that word. It's the most expensive word in finance.
-> end

=== vera_pxpg
vera: You've been noticing Nimbus. I've been noticing you.
vera: Let me get your read on something. I want to buy Pixelpop Studios. Their engine tech is good; their finances are a joke.
* It's a smart acquisition. -> vera_pxpg_a {rel vera 6 ; flag advised_buy_pxpg}
* Maya built that studio. Let her fix it. -> vera_pxpg_b {rel vera 1 ; rel maya 4}
=== vera_pxpg_a
vera.smug: We agree. That's rare. Don't let it go to your head.
-> end
=== vera_pxpg_b
vera: Sentimental. But you're not wrong that she's talented. Talent with no money is called a hobby.
-> end

=== vera_board
vera: The board wants me out. They say I'm 'too aggressive'. Translation: I'm making them uncomfortable.
? holds NMBS -> vera_board_vote
vera: If you were a shareholder, your voice at the meeting might matter. As it is... thank you for listening.
~ rel vera 3
-> end
=== vera_board_vote
vera: You're a Nimbus shareholder, and people in this town have started listening to you. Will you speak up for me at the meeting?
* I'll back you publicly. -> vera_board_yes {rel vera 15 ; flag vera_supported ; news NMBS 0.06 Nimbus shareholders back CEO Vera Lin in tense vote}
* I'll stay out of it. -> vera_board_no {rel vera -5}
=== vera_board_yes
vera.happy: ...Thank you. I won't forget this.
-> end
=== vera_board_no
vera: Noted. I keep very good notes.
-> end

=== vera_deal
vera: I've been watching $company. Your product is good. Nimbus could offer it across our whole client base.
vera: A partnership. We bundle your product with our servers. You get customers, we get a better offering.
* Deal. -> vera_deal_yes {call nimbus_deal ; rel vera 5}
* I need to stay independent. -> vera_deal_no {rel vera -2}
=== vera_deal_yes
vera.happy: Good. My people will call your people. You do have people, right?
-> end
=== vera_deal_no
vera: Independence. Expensive habit. I respect it.
-> end

=== vera_close
vera: Do you know what I miss? The garage. One laptop. No board. No analysts.
vera.sad: Everyone wants something from me now. Except you, somehow.
~ rel vera 5
-> end

=== gus_meet
gus.happy: Ah! A new face! Gus Okafor, Okafor Foods. Here, try a meat pie. I insist.
* (Eat the meat pie) -> gus_meet_a {rel gus 6}
* No thanks, I already ate. -> gus_meet_b {rel gus 1}
=== gus_meet_a
gus.happy: See? See that face? That's the face of a future shareholder!
-> end
=== gus_meet_b
gus.sad: Nobody is ever too full for my grandmother's recipe. But okay. Next time!
-> end

=== gus_kids
gus: My daughter Ada wants to launch a plant-based line. My son Kofi wants me to sell the whole company and retire to a beach.
gus.sad: Seventy years my family has run Okafor Foods. And I can't get my children to agree on lunch.
* Ada's idea sounds like the future. -> gus_kids_a {rel gus 6}
* Maybe Kofi's right. You've earned a beach. -> gus_kids_b {rel gus 3}
=== gus_kids_a
gus.happy: That's what I keep telling them! Vegetables are the future! My grandmother would be horrified.
-> end
=== gus_kids_b
gus: A beach... I'd last three days before I started a beach-front catering business.
-> end

=== gus_vote
gus: Metro Mart has made an offer for Okafor Foods. A big one. Thirty percent above the share price.
? own OKFD >= 0.01 -> gus_vote_owner
gus: The board is split right down the middle. They'll do whatever I recommend. And honestly? I trust your judgement more than theirs.
-> gus_vote_choice
=== gus_vote_owner
gus: You hold a real stake in us, so your voice carries weight at the meeting. I won't pressure you. Much. ...Please don't sell my grandmother's company.
-> gus_vote_choice
=== gus_vote_choice
* Keep Okafor Foods independent. -> gus_vote_keep {growth OKFD 0.06 ; rel gus 20 ; flag okfd_kept ; news OKFD 0.05 Okafor Foods rejects Metro Mart bid and unveils plant-based line}
* Take the deal and sell to Metro Mart. -> gus_vote_sell {rel gus -15 ; call okfd_sell}
=== gus_vote_keep
gus.happy: Ha! HA! Wait until I tell Ada. You're coming to dinner. That's not a request.
-> end
=== gus_vote_sell
gus.sad: ...I understand. Business is business. The shareholders get their premium.
-> end

=== gus_dinner
narr: The Okafor family home smells of pepper, garlic and three generations of arguments.
gus.happy: Everyone! This is the one I told you about!
narr: Ada shows you her product samples. Kofi asks about your trading. The famous recipe lives up to the hype.
~ rel gus 8 ; time 180
-> end

=== gus_close
gus: I've decided. Next year Ada takes over as CEO. I'll stay on as Chief Tasting Officer.
gus.happy: Thank you for helping me see it. Family isn't only blood, you know.
~ rel gus 5
-> end

=== helena_meet
helena: Oh, hello. Sorry, I'm terrible at these things. Dr. Helena Ruiz. HelixGen.
helena: We make gene therapies. Well, one gene therapy. Well, we're trying to.
* That sounds incredible. -> helena_meet_a {rel helena 5}
* Is it a good investment? -> helena_meet_b {rel helena 1}
=== helena_meet_a
helena.happy: It is! I mean, it might be. I mean... thank you.
-> end
=== helena_meet_b
helena: I'm a scientist, not a salesperson. Ask me again after our trial results in late May.
-> end

=== helena_funding
helena: Can I be honest? We're running out of money. The trial results come in late May and we need to survive until then.
helena: The board wants to sell new shares at a discount. Any investor who steps in now gets them ten percent below market.
* [cash >= 50000] I'll invest $50,000 at the discount. -> helena_fund_yes {call helena_placement ; rel helena 15 ; flag helena_funded}
* I can't right now. -> helena_fund_no {rel helena 1}
=== helena_fund_yes
helena.happy: That... that buys us months. Better equipment. Better data. Thank you!
-> end
=== helena_fund_no
helena: I understand. Biotech is a terrifying place to put money. I'd probably say no to me too.
-> end

=== helena_result
? flag hlxg_success -> helena_result_win
helena.sad: It didn't work. Six years. HX-7 didn't work.
* Science is built on failures. Try again. -> helena_res_a {rel helena 12 ; flag helena_hx8}
* I'm so sorry, Helena. -> helena_res_b {rel helena 6}
=== helena_res_a
helena: ...You're right. HX-8. We learned so much. I'm not done.
-> end
=== helena_res_b
helena.sad: Thank you. I think I'll go sit in the park for a while.
-> end
=== helena_result_win
helena.happy: It WORKED! Patients are responding! My sister... my sister would have...
* You did it, Helena. -> helena_res_win {rel helena 12}
=== helena_res_win
helena.happy: WE did it. You believed in us when nobody else did.
-> end

=== helena_close
helena: My sister Lucia had the disease HX-7 was made for. She didn't live to see the trial.
helena: I visit her on Sundays and tell her about my week. I've told her about you. She liked stubborn people.
~ rel helena 5
-> end

=== rex_meet
rex.happy: Rex Halvorsen, Petrolux! Firm handshake. Good, good. You'd be amazed how many people shake like a wet fish.
rex: Petrolux keeps this town's lights on. And pays a dividend that'll keep yours on too.
* Impressive. -> rex_meet_a {rel rex 4}
* I've heard some rumours about Petrolux... -> rex_meet_b {rel rex -3}
=== rex_meet_a
rex.smug: Stick with the winners, kid.
-> end
=== rex_meet_b
rex.angry: Rumours! Jealous people with keyboards. Don't believe everything you hear.
-> end

=== rex_tip
rex: Come here, kid. Closer. I'm going to make you rich.
rex.smug: Petrolux is about to announce a monster oil field. Later this week. Buy now and thank me later.
narr: That sounds like material non-public information. Trading on it would be insider trading.
* I'll pass, Rex. -> rex_tip_no {rel rex -6 ; flag refused_rex}
* Thanks for the tip. -> rex_tip_yes {rel rex 6 ; flag took_rex_tip ; setday rex_tip_day}
=== rex_tip_no
rex.angry: Suit yourself, choirboy. Don't come crying when you miss the boat.
-> end
=== rex_tip_yes
rex.happy: That's my kid! Remember who your friends are.
-> end

=== rex_fall
rex.sad: Look who it is. Come to gloat? Everyone else has.
rex: Thirty years. The board threw me out like yesterday's newspaper. The lawyers are eating what's left.
* Maybe it's time to start over. Honestly, this time. -> rex_fall_a {rel rex 8}
* You brought this on yourself, Rex. -> rex_fall_b {rel rex -5}
=== rex_fall_a
rex: Honestly. Ha. ...Maybe. Buy me a drink and I'll think about it.
-> end
=== rex_fall_b
rex.angry: Get out of my sight.
-> end

=== maya_meet
maya.happy: Hi! I'm Maya! Pixelpop Studios? 'Moss Knight'? The game with the frog who's a knight?
* I loved Moss Knight! -> maya_meet_a {rel maya 6}
* Never heard of it, sorry. -> maya_meet_b {rel maya 2}
=== maya_meet_a
maya.surprised: You did?! Okay, you're my favourite person now. That's how this works.
-> end
=== maya_meet_b
maya.sad: That's okay. It's fine. It's a niche frog. Our next game will be huge though!
-> end

=== maya_trouble
maya.sad: Okay, real talk. Pixelpop is almost out of money. Vera Lin wants to buy us for basically nothing.
maya: And some hedge fund is shorting us to scare the board into saying yes.
maya: The vote is July 20th. My shares plus five percent more would be enough to block it.
* I'll see what I can do. -> maya_trouble_a {rel maya 6 ; flag maya_asked}
* Maybe selling is the safe choice. -> maya_trouble_b {rel maya -3}
=== maya_trouble_a
maya.happy: Really? You're the best co-op partner ever.
narr: Own 5% of PXPG before July 20 to hold the deciding vote.
-> end
=== maya_trouble_b
maya.sad: Yeah. Safe. That's what everyone says.
-> end

=== maya_vote
narr: The Pixelpop boardroom. Vera's lawyers on one side, Maya on the other. Every head turns to you.
maya: With your shares, you hold the swing vote. It's your call.
* Block the takeover. Pixelpop stays independent. -> maya_vote_block {call pxpg_block ; rel maya 25 ; rel vera -10}
* Approve the sale to Nimbus. -> maya_vote_sell {call pxpg_sell ; rel maya -10 ; rel vera 10}
=== maya_vote_block
maya.happy: YES! Okay. Okay. Now I have to actually make a hit game. No pressure. Starlight Diner ships in September!
-> end
=== maya_vote_sell
maya.sad: ...Okay. At least everyone gets paid. Including you.
-> end

=== maya_after
maya: I lasted ten days at Nimbus. TEN. They put me in a meeting about meetings.
maya.happy: So I quit! I'm free! Unemployed, but free!
? company -> maya_after_company
-> end
=== maya_after_company
maya: Hey... does $company need a creative director? I make things fun. It's my whole deal.
~ rel maya 5
-> end

=== maya_close
maya: I added you to the credits. 'Special thanks: $name, for believing in frogs.'
~ rel maya 5
-> end
";
    }
}
