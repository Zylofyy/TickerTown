using System;
using System.Collections.Generic;
using System.Text;

namespace TickerTown
{
    public enum StepKind { Line, Effect, Jump, Goto, Choices, End }

    public sealed class Choice
    {
        public string Text, Target, Cond;
        public List<string> Effects = new List<string>();
    }

    public sealed class Step
    {
        public StepKind Kind;
        public string Speaker, Text, Target, Cond;
        public Expr Expr;
        public List<string> Effects = new List<string>();
        public List<Choice> Choices;
        public int Line;
    }

    public sealed class DNode
    {
        public string Id;
        public List<Step> Steps = new List<Step>();
    }

    /// <summary>
    /// Dialogue script parser. Format:
    /// <code>
    /// === node_id
    /// theo: Plain line.                theo.happy: Line with expression.
    /// you: Player line.                narr: Narration.
    /// ~ effect args ; effect args      (run when reached)
    /// ? condition -> target            (conditional jump)
    /// * [condition] Choice -> target {effect ; effect}
    /// -> target                        (goto; "end" finishes)
    /// </code>
    /// </summary>
    public static class DialogueParser
    {
        public static Dictionary<string, DNode> Parse(string src, Dictionary<string, DNode> into = null, List<string> errors = null)
        {
            var nodes = into ?? new Dictionary<string, DNode>();
            DNode cur = null;
            var lines = src.Split('\n');
            for (int li = 0; li < lines.Length; li++)
            {
                string raw = lines[li].Trim();
                if (raw.Length == 0 || raw.StartsWith("//")) continue;
                if (raw.StartsWith("==="))
                {
                    string id = raw.Substring(3).Trim();
                    cur = new DNode { Id = id };
                    if (nodes.ContainsKey(id)) errors?.Add("Duplicate node '" + id + "'");
                    nodes[id] = cur;
                    continue;
                }
                if (cur == null) { errors?.Add("Line outside node: " + raw); continue; }
                if (raw.StartsWith("~"))
                {
                    var st = new Step { Kind = StepKind.Effect, Line = li + 1 };
                    st.Effects.AddRange(SplitEffects(raw.Substring(1)));
                    cur.Steps.Add(st);
                }
                else if (raw.StartsWith("?"))
                {
                    int arrow = raw.IndexOf("->", StringComparison.Ordinal);
                    if (arrow < 0) { errors?.Add("Bad jump: " + raw); continue; }
                    cur.Steps.Add(new Step { Kind = StepKind.Jump, Cond = raw.Substring(1, arrow - 1).Trim(), Target = raw.Substring(arrow + 2).Trim(), Line = li + 1 });
                }
                else if (raw.StartsWith("->"))
                {
                    string t = raw.Substring(2).Trim();
                    cur.Steps.Add(new Step { Kind = t == "end" ? StepKind.End : StepKind.Goto, Target = t, Line = li + 1 });
                }
                else if (raw.StartsWith("*"))
                {
                    Step cs;
                    if (cur.Steps.Count > 0 && cur.Steps[cur.Steps.Count - 1].Kind == StepKind.Choices) cs = cur.Steps[cur.Steps.Count - 1];
                    else { cs = new Step { Kind = StepKind.Choices, Choices = new List<Choice>(), Line = li + 1 }; cur.Steps.Add(cs); }
                    cs.Choices.Add(ParseChoice(raw.Substring(1).Trim(), errors));
                }
                else
                {
                    int colon = raw.IndexOf(':');
                    if (colon <= 0 || colon > 20) { errors?.Add("Bad line in " + cur.Id + ": " + raw); continue; }
                    string who = raw.Substring(0, colon).Trim();
                    Expr ex = Expr.Neutral;
                    int dot = who.IndexOf('.');
                    if (dot > 0)
                    {
                        string e = who.Substring(dot + 1);
                        who = who.Substring(0, dot);
                        if (!TryExpr(e, out ex)) errors?.Add("Unknown expression '" + e + "' in " + cur.Id);
                    }
                    cur.Steps.Add(new Step { Kind = StepKind.Line, Speaker = who, Expr = ex, Text = raw.Substring(colon + 1).Trim(), Line = li + 1 });
                }
            }
            return nodes;
        }

        static bool TryExpr(string s, out Expr e)
        {
            switch (s)
            {
                case "happy": e = Expr.Happy; return true;
                case "sad": e = Expr.Sad; return true;
                case "angry": e = Expr.Angry; return true;
                case "surprised": e = Expr.Surprised; return true;
                case "smug": e = Expr.Smug; return true;
                case "neutral": e = Expr.Neutral; return true;
            }
            e = Expr.Neutral;
            return false;
        }

        static Choice ParseChoice(string s, List<string> errors)
        {
            var c = new Choice();
            if (s.StartsWith("["))
            {
                int close = s.IndexOf(']');
                c.Cond = s.Substring(1, close - 1).Trim();
                s = s.Substring(close + 1).Trim();
            }
            int brace = s.IndexOf('{');
            if (brace >= 0)
            {
                int close = s.LastIndexOf('}');
                c.Effects.AddRange(SplitEffects(s.Substring(brace + 1, close - brace - 1)));
                s = s.Substring(0, brace).Trim();
            }
            int arrow = s.IndexOf("->", StringComparison.Ordinal);
            if (arrow < 0) { errors?.Add("Choice without target: " + s); c.Text = s; c.Target = "end"; return c; }
            c.Text = s.Substring(0, arrow).Trim();
            c.Target = s.Substring(arrow + 2).Trim();
            return c;
        }

        static IEnumerable<string> SplitEffects(string s)
        {
            foreach (var part in s.Split(';'))
            {
                var p = part.Trim();
                if (p.Length > 0) yield return p;
            }
        }

        /// <summary>Splits an effect/condition into tokens, keeping quoted strings and trailing text together.</summary>
        public static List<string> Tokens(string s)
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            bool q = false;
            foreach (char c in s)
            {
                if (c == '"') { q = !q; continue; }
                if (c == ' ' && !q) { if (sb.Length > 0) { list.Add(sb.ToString()); sb.Clear(); } continue; }
                sb.Append(c);
            }
            if (sb.Length > 0) list.Add(sb.ToString());
            return list;
        }
    }

    /// <summary>Steps through a dialogue graph, applying effects via the world.</summary>
    public sealed class DialogueRunner
    {
        readonly Dictionary<string, DNode> nodes;
        readonly World world;
        DNode node;
        int index;
        int guard;

        public bool Done { get; private set; }
        public Step CurrentLine { get; private set; }
        public List<Choice> CurrentChoices { get; private set; } // filtered by conditions
        public string StartNode { get; private set; }

        public DialogueRunner(World w, Dictionary<string, DNode> nodes, string start)
        {
            world = w; this.nodes = nodes; StartNode = start;
            Jump(start);
            Advance();
        }

        void Jump(string id)
        {
            if (id == "end" || !nodes.TryGetValue(id, out node)) { Done = true; node = null; return; }
            index = 0;
        }

        /// <summary>Moves to the next line or choice set, executing effects and jumps on the way.</summary>
        public void Advance()
        {
            CurrentLine = null; CurrentChoices = null;
            guard = 0;
            while (!Done && guard++ < 500)
            {
                if (node == null || index >= node.Steps.Count) { Done = true; return; }
                var st = node.Steps[index++];
                switch (st.Kind)
                {
                    case StepKind.Line:
                        CurrentLine = st;
                        return;
                    case StepKind.Effect:
                        foreach (var e in st.Effects) world.ApplyEffect(e);
                        break;
                    case StepKind.Jump:
                        if (world.Check(st.Cond)) Jump(st.Target);
                        break;
                    case StepKind.Goto:
                        Jump(st.Target);
                        break;
                    case StepKind.End:
                        Done = true;
                        return;
                    case StepKind.Choices:
                        var avail = new List<Choice>();
                        foreach (var c in st.Choices) if (c.Cond == null || world.Check(c.Cond)) avail.Add(c);
                        if (avail.Count == 0) break;
                        CurrentChoices = avail;
                        return;
                }
            }
            if (guard >= 500) Done = true;
        }

        public void Choose(int i)
        {
            if (CurrentChoices == null || i < 0 || i >= CurrentChoices.Count) return;
            var c = CurrentChoices[i];
            foreach (var e in c.Effects) world.ApplyEffect(e);
            Jump(c.Target);
            Advance();
        }
    }
}
