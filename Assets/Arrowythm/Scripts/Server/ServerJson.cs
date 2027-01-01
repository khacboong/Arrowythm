// A strict JSON reader and writer for the server. Anything odd, too deep or too long is refused.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Arrowythm.Online
{
    public class Obj : Dictionary<string, object>
    {
        public Obj() : base(StringComparer.Ordinal) { }
        public string Str(string k, string other = null) => TryGetValue(k, out var v) && v is string s ? s : other;
        public double Num(string k, double other = 0) => TryGetValue(k, out var v) && v is double d ? d : other;
        public int Int(string k, int other = 0) { double d = Num(k, other); return d >= int.MinValue && d <= int.MaxValue ? (int)d : other; }
        public long Long(string k, long other = 0) { double d = Num(k, other); return Math.Abs(d) < 9e15 ? (long)d : other; }
        public bool Yes(string k, bool other = false) => TryGetValue(k, out var v) && v is bool b ? b : other;
        public List<object> List(string k) => TryGetValue(k, out var v) && v is List<object> l ? l : new List<object>();
        public Obj Sub(string k) => TryGetValue(k, out var v) && v is Obj o ? o : new Obj();
    }

    public static class ServerJson
    {
        const int DEEP = 12;

        public static object Read(string s)
        {
            int i = 0;
            var v = Value(s, ref i, 0);
            Skip(s, ref i);
            if (i != s.Length) throw new FormatException("extra text");
            return v;
        }

        static void Skip(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }
        static char At(string s, int i) => i < s.Length ? s[i] : throw new FormatException("ended early");

        static object Value(string s, ref int i, int deep)
        {
            if (deep > DEEP) throw new FormatException("too deep");
            Skip(s, ref i);
            char c = At(s, i);
            if (c == '{')
            {
                var o = new Obj();
                i++; Skip(s, ref i);
                if (At(s, i) == '}') { i++; return o; }
                for (; ; )
                {
                    Skip(s, ref i);
                    if (At(s, i) != '"') throw new FormatException("name expected");
                    string k = Text(s, ref i);
                    Skip(s, ref i);
                    if (At(s, i++) != ':') throw new FormatException("missing :");
                    if (o.ContainsKey(k)) throw new FormatException("name used twice");
                    o[k] = Value(s, ref i, deep + 1);
                    Skip(s, ref i);
                    c = At(s, i++);
                    if (c == '}') return o;
                    if (c != ',') throw new FormatException("missing ,");
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++; Skip(s, ref i);
                if (At(s, i) == ']') { i++; return l; }
                for (; ; )
                {
                    l.Add(Value(s, ref i, deep + 1));
                    Skip(s, ref i);
                    c = At(s, i++);
                    if (c == ']') return l;
                    if (c != ',') throw new FormatException("missing ,");
                }
            }
            if (c == '"') return Text(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            int from = i;
            while (i < s.Length && i - from < 32 && "+-.0123456789eE".IndexOf(s[i]) >= 0) i++;
            if (from == i || !double.TryParse(s.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) || double.IsNaN(d) || double.IsInfinity(d))
                throw new FormatException("not a value");
            return d;
        }

        static bool Word(string s, ref int i, string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false; i += w.Length; return true; }

        static string Text(string s, ref int i)
        {
            var b = new StringBuilder();
            for (i++; ; i++)
            {
                char c = At(s, i);
                if (c == '"') { i++; return b.ToString(); }
                if (c < ' ') throw new FormatException("control character");
                if (c != '\\') { b.Append(c); continue; }
                c = At(s, ++i);
                switch (c)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case '"': case '\\': case '/': b.Append(c); break;
                    case 'u':
                        At(s, i + 4);
                        if (!int.TryParse(s.Substring(i + 1, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int u)) throw new FormatException("bad letter");
                        b.Append((char)u); i += 4; break;
                    default: throw new FormatException("bad escape");
                }
            }
        }

        public static string Write(object v) { var b = new StringBuilder(); Put(b, v); return b.ToString(); }

        static void Put(StringBuilder b, object v)
        {
            switch (v)
            {
                case null: b.Append("null"); break;
                case bool q: b.Append(q ? "true" : "false"); break;
                case string s:
                    b.Append('"');
                    foreach (char c in s)
                        if (c == '"' || c == '\\') b.Append('\\').Append(c);
                        else if (c < ' ' || c > '~') b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                    b.Append('"'); break;
                case IDictionary d:
                    b.Append('{');
                    bool first = true;
                    foreach (DictionaryEntry e in d) { if (!first) b.Append(','); first = false; Put(b, e.Key.ToString()); b.Append(':'); Put(b, e.Value); }
                    b.Append('}'); break;
                case IEnumerable l:
                    b.Append('[');
                    first = true;
                    foreach (var e in l) { if (!first) b.Append(','); first = false; Put(b, e); }
                    b.Append(']'); break;
                case double x: b.Append(x.ToString("R", CultureInfo.InvariantCulture)); break;
                default: b.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }
    }
}
