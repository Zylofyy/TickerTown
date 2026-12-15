using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TickerTown
{
    public enum JType { Null, Bool, Num, Str, Arr, Obj }

    /// <summary>Minimal JSON DOM, parser and writer (Unity has no System.Text.Json).</summary>
    public sealed class JNode
    {
        public JType Type;
        public bool Bool;
        public double Num;
        public string Str;
        public List<JNode> Arr;
        public Dictionary<string, JNode> Obj;

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static readonly JNode NullNode = new JNode { Type = JType.Null };

        public static JNode NewObj() => new JNode { Type = JType.Obj, Obj = new Dictionary<string, JNode>() };
        public static JNode NewArr() => new JNode { Type = JType.Arr, Arr = new List<JNode>() };
        public static JNode Of(double v) => new JNode { Type = JType.Num, Num = v };
        public static JNode Of(string v) => v == null ? NullNode : new JNode { Type = JType.Str, Str = v };
        public static JNode Of(bool v) => new JNode { Type = JType.Bool, Bool = v };

        // ---- building ----
        public JNode Set(string k, JNode v) { Obj[k] = v ?? NullNode; return this; }
        public JNode Set(string k, double v) => Set(k, Of(v));
        public JNode Set(string k, long v) => Set(k, Of(v));
        public JNode Set(string k, int v) => Set(k, Of(v));
        public JNode Set(string k, string v) => Set(k, Of(v));
        public JNode Set(string k, bool v) => Set(k, Of(v));
        public JNode Add(JNode v) { Arr.Add(v); return this; }

        public static JNode Strings(IEnumerable<string> items)
        {
            var a = NewArr();
            foreach (var s in items) a.Add(Of(s));
            return a;
        }

        public static JNode Nums(IEnumerable<double> items)
        {
            var a = NewArr();
            foreach (var s in items) a.Add(Of(s));
            return a;
        }

        // ---- reading ----
        public JNode this[string k] => Type == JType.Obj && Obj.TryGetValue(k, out var v) ? v : NullNode;
        public JNode this[int i] => Type == JType.Arr && i >= 0 && i < Arr.Count ? Arr[i] : NullNode;
        public int Count => Type == JType.Arr ? Arr.Count : Type == JType.Obj ? Obj.Count : 0;
        public bool Has(string k) => Type == JType.Obj && Obj.ContainsKey(k);
        public bool IsNull => Type == JType.Null;

        public double D(double def = 0) => Type == JType.Num ? Num : def;
        public int I(int def = 0) => Type == JType.Num ? (int)Math.Round(Num) : def;
        public long L(long def = 0) => Type == JType.Num ? (long)Math.Round(Num) : def;
        public bool B(bool def = false) => Type == JType.Bool ? Bool : def;
        public string S(string def = null) => Type == JType.Str ? Str : def;
        public IEnumerable<JNode> Items() { if (Type == JType.Arr) foreach (var n in Arr) yield return n; }

        public List<string> StrList()
        {
            var l = new List<string>();
            foreach (var n in Items()) if (n.Type == JType.Str) l.Add(n.Str);
            return l;
        }

        public List<double> NumList()
        {
            var l = new List<double>();
            foreach (var n in Items()) l.Add(n.D());
            return l;
        }

        // ---- writing ----
        public override string ToString()
        {
            var sb = new StringBuilder();
            Write(sb);
            return sb.ToString();
        }

        void Write(StringBuilder sb)
        {
            switch (Type)
            {
                case JType.Null: sb.Append("null"); break;
                case JType.Bool: sb.Append(Bool ? "true" : "false"); break;
                case JType.Num:
                    if (double.IsNaN(Num) || double.IsInfinity(Num)) sb.Append('0');
                    else sb.Append(Num.ToString("R", Inv));
                    break;
                case JType.Str: WriteStr(sb, Str); break;
                case JType.Arr:
                    sb.Append('[');
                    for (int i = 0; i < Arr.Count; i++) { if (i > 0) sb.Append(','); Arr[i].Write(sb); }
                    sb.Append(']');
                    break;
                case JType.Obj:
                    sb.Append('{');
                    bool first = true;
                    foreach (var kv in Obj)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        WriteStr(sb, kv.Key);
                        sb.Append(':');
                        kv.Value.Write(sb);
                    }
                    sb.Append('}');
                    break;
            }
        }

        static void WriteStr(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32 || c > 126) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ---- parsing ----
        public static JNode Parse(string s)
        {
            int i = 0;
            var n = ParseValue(s, ref i);
            return n;
        }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static JNode ParseValue(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON");
            char c = s[i];
            if (c == '{')
            {
                i++;
                var o = NewObj();
                Ws(s, ref i);
                if (s[i] == '}') { i++; return o; }
                while (true)
                {
                    Ws(s, ref i);
                    string k = ParseString(s, ref i);
                    Ws(s, ref i);
                    if (s[i] != ':') throw new FormatException("Expected ':' at " + i);
                    i++;
                    o.Obj[k] = ParseValue(s, ref i);
                    Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return o; }
                    throw new FormatException("Expected ',' or '}' at " + i);
                }
            }
            if (c == '[')
            {
                i++;
                var a = NewArr();
                Ws(s, ref i);
                if (s[i] == ']') { i++; return a; }
                while (true)
                {
                    a.Arr.Add(ParseValue(s, ref i));
                    Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return a; }
                    throw new FormatException("Expected ',' or ']' at " + i);
                }
            }
            if (c == '"') return Of(ParseString(s, ref i));
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return Of(true); }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return Of(false); }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return NullNode; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (start == i) throw new FormatException("Unexpected char '" + c + "' at " + i);
            return Of(double.Parse(s.Substring(start, i - start), NumberStyles.Float, Inv));
        }

        static string ParseString(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("Expected string at " + i);
            i++;
            var sb = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c == '\\')
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, Inv)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            i++;
            return sb.ToString();
        }
    }
}
