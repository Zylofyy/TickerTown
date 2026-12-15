namespace TickerTown
{
    /// <summary>Which screen an action came from: the home computer or the phone.</summary>
    public enum Device { Laptop, Phone }

    /// <summary>A line on the bank statement.</summary>
    public sealed class LedgerEntry
    {
        public long Time;
        public double Amount;   // positive = money in
        public double Balance;  // balance after the transaction
        public string Desc;
        public bool Savings;    // savings account (otherwise checking)

        public JNode ToJson() => JNode.NewObj().Set("tm", Time).Set("a", Amount).Set("b", Balance).Set("d", Desc).Set("s", Savings);
        public static LedgerEntry FromJson(JNode o) => new LedgerEntry { Time = o["tm"].L(), Amount = o["a"].D(), Balance = o["b"].D(), Desc = o["d"].S(""), Savings = o["s"].B() };
    }

    /// <summary>A text reply someone owes you; delivered when it's due.</summary>
    public sealed class PendingReply
    {
        public long Due;
        public string From;
        public int Kind;
        public bool Slept; // they were asleep when you texted

        public JNode ToJson() => JNode.NewObj().Set("due", Due).Set("f", From).Set("k", Kind).Set("sl", Slept);
        public static PendingReply FromJson(JNode o) => new PendingReply { Due = o["due"].L(), From = o["f"].S(), Kind = o["k"].I(), Slept = o["sl"].B() };
    }

    /// <summary>Quick messages the player can text to people they've met.</summary>
    public static class TextKinds
    {
        public const int Chat = 0, Tip = 1, Where = 2, Meet = 3, Story = 4, Work = 5;

        public static string Label(int k)
        {
            switch (k)
            {
                case Chat: return "Hey! How's it going?";
                case Tip: return "Got any market tips?";
                case Where: return "Where are you right now?";
                case Meet: return "Want to meet up?";
                case Story: return "Can we talk about something?";
                default: return "How's work going?";
            }
        }
    }
}
