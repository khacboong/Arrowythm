// Percentages, lifetime numbers, advancements and the local profile.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    public partial class Game
    {
        public Dictionary<string, int> percents = new Dictionary<string, int>(), stats = new Dictionary<string, int>();
        public HashSet<string> met = new HashSet<string>(), earned = new HashSet<string>();
        public string playerName = "PLAYER", status = "";
        readonly Queue<(string head, string text)> toasts = new Queue<(string, string)>();
        double toastT;
        int reached;                                     // percent of this run so far; it never goes down
        bool furthest;                                   // this run got further than ever before

        public int Stat(string k) => stats.TryGetValue(k, out var v) ? v : 0;
        void Add(string k, int n = 1) => stats[k] = (int)Min(int.MaxValue, (long)Stat(k) + n);
        bool Counts => !tutorial && !admin && custom == null;

        public bool Owns(bool look, int i) { var a = Icons.For(look, i); return a == null || earned.Contains(a.id); }
        public int Percent(int n) => percents.TryGetValue(BestKey(n), out var p) ? p : best.ContainsKey(BestKey(n)) ? 100 : 0;

        // ---------------------------------------------------------------- save
        void ReadExtras(Dictionary<string, object> data)
        {
            Dictionary<string, int> Numbers(string k) => data.TryGetValue(k, out var v) && v is Dictionary<string, object> o
                ? o.Where(p => p.Value is double).ToDictionary(p => p.Key, p => (int)Max(0, Min(int.MaxValue, (double)p.Value))) : new Dictionary<string, int>();
            HashSet<string> Names(string k) => new HashSet<string>(data.TryGetValue(k, out var v) && v is List<object> o ? o.OfType<string>() : new string[0]);
            percents = Numbers("percent").ToDictionary(p => p.Key, p => Min(100, p.Value));
            stats = Numbers("stats");
            levelBest = Numbers("levelBest").ToDictionary(p => p.Key, p => Min(100, p.Value));
            met = Names("met"); met.IntersectWith(ArrowBook.OF.Keys);
            earned = Names("earned"); foreach (var (old, now) in new[] { ("bomb50", "double50"), ("mirror", "uturn50") }) if (earned.Contains(old)) earned.Add(now);      // older advancements with the same prize
            earned.IntersectWith(Icons.ALL.Select(a => a.id));
            if (data.TryGetValue("name", out var n) && n is string name && Clean(name, 15) != "") playerName = Clean(name, 15);
            if (data.TryGetValue("status", out var q) && q is string words) status = Clean(words, 40);
            int At(string k, bool look, int count) => data.TryGetValue(k, out var v) && v is double d && d >= 0 && d < count && Owns(look, (int)d) ? (int)d : 0;
            Art.Look = At("look", true, Icons.LOOKS.Length);
            Art.Tint = At("tint", false, Icons.TINTS.Length);
        }

        void WriteExtras(Dictionary<string, object> data)
        {
            data["percent"] = percents; data["stats"] = stats; data["levelBest"] = levelBest;
            data["met"] = met.OrderBy(k => k).ToArray(); data["earned"] = earned.OrderBy(k => k).ToArray();
            data["name"] = playerName; data["status"] = status;
            data["look"] = Art.Look; data["tint"] = Art.Tint;
        }

        /// <summary>Only letters the game's font can draw.</summary>
        static string Clean(string s, int max)
        {
            s = new string(s.ToUpperInvariant().Where(c => c == ' ' || Words.FONT.ContainsKey(c)).ToArray()).Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        // ------------------------------------------------------------ counting
        void Tally(Arrow a)
        {
            if (!Counts) return;
            Add("blocks");
            if (a.sharp) Add("perfects");
            if (a.kind == "slider") Add("sliders");
            if (a.kind == "double") Add("doubles");
            if (a.kind == "uturn") Add("uturns");
            if (!a.IsFood) met.Add(a.kind);
        }

        /// <summary>How much of the fight is won: the foe's lost HP, and the part of the next strike this turn has earned.</summary>
        int Percent(double now)
        {
            double all = foes.Sum(f => f.max) + fallen, left = foes.Sum(f => f.hp);
            double cap = Ceiling(foes[0].max / (double)Rules.MIN_HITS), next = Min(cap, Rules.AttackPower(flame)) * players.Count;
            double soon = phase == "guard" ? next * Progress(now) : phase == "command" ? next : 0;
            return Max(0, Min(99, (int)(100 * (all - left + Min(left, soon)) / all)));
        }

        void EndRun(bool won)
        {
            furthest = false;
            if (!Counts) return;
            var me = sides[0].me;
            stats["combo"] = Max(Stat("combo"), sides.Max(p => p.me.maxcombo));
            if (won) { reached = 100; Add("wins"); if (me.miss == 0) Add("flawless"); }
            else Add("deaths");
            string key = BestKey(level);
            furthest = reached > Percent(level);
            if (furthest) percents[key] = reached;
        }

        /// <summary>Hands out every advancement that has been earned since the last look.</summary>
        void CheckAdvancements()
        {
            var fresh = Icons.ALL.Where(a => !earned.Contains(a.id) && a.have(this) >= a.goal).ToList();
            if (fresh.Count == 0) return;
            foreach (var a in fresh) earned.Add(a.id);
            if (fresh.Count > 3) toasts.Enqueue((fresh.Count + " ADVANCEMENTS!", "SEE CHANGE ICON FOR NEW FLAMES"));
            else foreach (var a in fresh) toasts.Enqueue((a.name, "NEW: " + a.Prize));
            Save();
        }

        void ToastTick(double dt)
        {
            if (toasts.Count == 0 || state == "play") return;
            if (toastT == 0) snd.Play("win");
            toastT += dt;
            if (toastT > 3) { toasts.Dequeue(); toastT = 0; }
        }

        void DrawToast(Surf s)
        {
            if (toasts.Count == 0 || state == "play" || toastT == 0) return;
            var (head, text) = toasts.Peek();
            int w = Max(TextW(head), TextW(text)) + 44, y = (int)(-34 + 38 * Min(1, Min(toastT, 3 - toastT) * 5));
            Panel(s, 240 - w / 2, y, w, 32, AMBER);
            Trophy(s, 240 - w / 2 + 17, y + 15);
            Text(s, head, 240 - w / 2 + 32, y + 8, AMBER);
            Text(s, text, 240 - w / 2 + 32, y + 18, TEAL);
        }

        // -------------------------------------------------------------- typing
        string field;                                    // what is being typed: name, status, or null
        string draft = "";
        public bool Typing => field != null || state == "form" || state == "twofa";

        void StartTyping(string what) { field = what; draft = what == "name" ? (playerName == "PLAYER" ? "" : playerName) : status; snd.Play("ok"); }

        public void TypeChar(char c)
        {
            if (field == null && Typing) { FormChar(c); return; }
            c = char.ToUpperInvariant(c);
            if (!Typing || c != ' ' && !Words.FONT.ContainsKey(c) || draft.Length >= (field == "name" ? 15 : 40)) return;
            draft += c;
            snd.Play("move");
        }

        /// <summary>While something is being typed, only these three keys do anything else.</summary>
        void KeyTyping(Key k)
        {
            if (field == null) { if (state == "form") FormKey(k); else TwofaKey(k); return; }
            if (k == Key.Erase) { if (draft.Length > 0) draft = draft.Substring(0, draft.Length - 1); }
            else if (k == Key.Esc || pad != null && k == Key.X)      // keys clear pad first, so this X is a controller button
                { field = null; snd.Play("back"); }
            else if (k == Key.Enter || pad != null && k == Key.Z)
            {
                if (field == "name") { string n = Clean(draft, 15); playerName = n == "" ? "PLAYER" : n; }
                else status = Clean(draft, 40);
                field = null;
                Save();
                snd.Play("ok");
            }
        }
    }
}
