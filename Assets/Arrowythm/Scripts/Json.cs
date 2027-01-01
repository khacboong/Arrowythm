// A tiny JSON reader and writer, enough for beat maps and the save file.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Arrowythm
{
    public static class Json
    {
        /// <summary>Objects become Dictionary&lt;string, object&gt;, lists List&lt;object&gt;, numbers double.</summary>
        public static object Read(string s)
        {
            int i = 0;
            object v = Value(s, ref i);
            Skip(s, ref i);
            if (i != s.Length) throw new FormatException("extra text");
            return v;
        }

        public static BeatMap ReadBeatMap(string s)
        {
            var o = (Dictionary<string, object>)Read(s);
            double Num(string k) => o.TryGetValue(k, out var v) ? (double)v : 0;
            return new BeatMap { bpm = Num("bpm"), offset = Num("offset"), length = Num("length"), pulse = Num("pulse"), strength = ((List<object>)o["strength"]).Select(v => (double)v).ToArray() };
        }

        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("ended early");
            char c = s[i];
            if (c == '{')
            {
                var o = new Dictionary<string, object>();
                for (i++; ; )
                {
                    Skip(s, ref i);
                    if (s[i] == '}') { i++; return o; }
                    if (s[i] == ',') { i++; continue; }
                    string k = (string)Value(s, ref i);
                    Skip(s, ref i);
                    if (s[i++] != ':') throw new FormatException("missing :");
                    o[k] = Value(s, ref i);
                }
            }
            if (c == '[')
            {
                var o = new List<object>();
                for (i++; ; )
                {
                    Skip(s, ref i);
                    if (s[i] == ']') { i++; return o; }
                    if (s[i] == ',') { i++; continue; }
                    o.Add(Value(s, ref i));
                }
            }
            if (c == '"')
            {
                var b = new StringBuilder();
                for (i++; s[i] != '"'; i++)
                {
                    if (s[i] != '\\') { b.Append(s[i]); continue; }
                    c = s[++i];
                    if (c == 'u') { b.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c);
                }
                i++;
                return b.ToString();
            }
            foreach (var (word, v) in new (string, object)[] { ("true", true), ("false", false), ("null", null) })
                if (string.CompareOrdinal(s, i, word, 0, word.Length) == 0) { i += word.Length; return v; }
            int from = i;
            while (i < s.Length && "+-.0123456789eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(from, i - from), CultureInfo.InvariantCulture);
        }

        public static string Write(object v)
        {
            switch (v)
            {
                case null: return "null";
                case bool b: return b ? "true" : "false";
                case string s: return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
                case IDictionary d: return "{" + string.Join(", ", d.Keys.Cast<object>().Select(k => Write(k.ToString()) + ": " + Write(d[k]))) + "}";
                case IEnumerable e: return "[" + string.Join(", ", e.Cast<object>().Select(Write)) + "]";
                default: return Convert.ToString(v, CultureInfo.InvariantCulture);
            }
        }
    }
}
