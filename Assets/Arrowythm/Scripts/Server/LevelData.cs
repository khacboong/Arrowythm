// One custom level, and the strict check every level must pass. The game and the server share this file,
// so a level that the server accepts always opens, and a broken or hostile one never does.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arrowythm.Online
{
    /// <summary>at: in 48ths of a beat; side: eighths of a turn, clockwise from right; pace: percent, for arrows with a dance, a wait or a tail of their own (0 is 100).</summary>
    /// who: 0 for the first lantern, 1 for the second one, which is only there in a dual part.
    public struct Note { public int at, kind, side, pace, who; public int Pace => pace == 0 ? 100 : pace; }

    /// <summary>From this beat on there are two lanterns, or only one again. at: in 48ths of a beat.</summary>
    public struct Trigger { public int at; public bool on; }

    public class LevelData
    {
        public const int BEAT = 48, MOST = 4000, TRIGGERS = 200;
        public const double LONGEST = 600;
        /// <summary>Levels store the place in this list, so a place never moves. "" is a number that is not used any more.</summary>
        public static readonly string[] KINDS =
        {
            "white", "yellow", "", "curved", "green", "", "", "blue", "", "", "", "", "slider", "", "double", "",
            "", "", "", "stepper", "", "uturn", "", "", "", "", "", "", "", "",
        };
        /// <summary>The places that are in use, in the order the game shows them.</summary>
        public static readonly int[] USED = { 0, 1, 3, 4, 7, 19, 12, 14, 21 };
        /// <summary>What to read instead of a number that is not used any more: it lands on the same beat, and the shield goes on the same side.</summary>
        static readonly Dictionary<int, int> NOW = new Dictionary<int, int>
        {
            [2] = 1, [5] = 0, [6] = 3, [8] = 1, [9] = 3, [10] = 0, [11] = 1, [13] = 7, [15] = 19, [16] = 0, [17] = 7, [18] = 7, [20] = 0,
            [22] = 0, [23] = 0, [24] = 3, [25] = 7, [26] = 0, [27] = 1, [28] = 14, [29] = 19,
        };
        /// <summary>Arrows whose own timing can be changed: a dance, a wait, a tail or a bounce.</summary>
        public static readonly HashSet<string> PACED = new HashSet<string> { "yellow", "curved", "green", "blue", "slider", "double", "stepper", "uturn" };
        /// <summary>How slow and how fast that timing can go, in percent.</summary>
        public const int CALMEST = 25, WILDEST = 400;
        public static readonly string[] TUNES = { "battle", "lament" };
        const string TEXT = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,!?':-+/%()><=*#";

        public string tune = "battle", songName = "", artist = "";       // tune: a built-in one, or "" for a Newgrounds song
        public int song;                                 // the song's number on Newgrounds, or 0
        public string sha = "";                          // a song from the server's own library: the SHA-256 of its file
        public double bpm = 120, offset;                 // offset: seconds from the start of the file to the first beat
        public int speed = 10, hits = 5;                 // speed in tenths; hits: how many misses put the light out
        public int rate = 100;                           // how fast the song plays, in percent
        // Only looks from here: what is behind the arena (0: picked by the level's name), a colour over it, how bright it is, and the ring's colour.
        public int back, tint, light, ring;
        public const int BACKS = 30, PAINTS = 13, LIGHTS = 4, SLOWEST = 50, FASTEST = 200;
        public List<Note> notes = new List<Note>();
        /// <summary>Where dual parts begin and end, in order, never two on one beat.</summary>
        public List<Trigger> duals = new List<Trigger>();

        /// <summary>Whether there are two lanterns at this beat.</summary>
        public bool Dual(int at)
        {
            int lo = 0, hi = duals.Count;                // the first one after this beat
            while (lo < hi) { int mid = (lo + hi) / 2; if (duals[mid].at <= at) lo = mid + 1; else hi = mid; }
            return lo > 0 && duals[lo - 1].on;
        }
        /// <summary>An arrow for the second lantern where there is none: it stays in its maker's file, but never flies.</summary>
        public bool Stray(Note n) => n.who == 1 && !Dual(n.at);
        /// <summary>The arrows that really fly.</summary>
        public IEnumerable<Note> Played => notes.Where(n => !Stray(n));

        /// <summary>Never saved or sent: on this computer, the exact song file this level was made with.</summary>
        public string file;
        /// <summary>Never saved or sent: its core as it was in the file, if some of its arrows had to be replaced.</summary>
        public string before;
        public double Rate => rate / 100.0;
        /// <summary>The real seconds until this beat, at the speed the song plays.</summary>
        public double Time(int at) => (offset + at / (double)BEAT * 60 / bpm) / Rate;
        /// <summary>The beat at this many real seconds.</summary>
        public double At(double time) => (time * Rate - offset) * bpm / 60 * BEAT;
        /// <summary>All the looks in one number, for the server's lists.</summary>
        public int Look => back + 100 * tint + 10000 * light;
        public double End => Time(Played.Select(n => n.at).DefaultIfEmpty(-1).Max()) is double t && Played.Any() ? t : 0;

        public static string Clean(string s, int max)
        {
            s = new string((s ?? "").ToUpperInvariant().Where(c => TEXT.IndexOf(c) >= 0).ToArray()).Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        public static bool IsSha(string s) => s != null && s.Length == 64 && s.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f');

        static FormatException Bad(string why) => new FormatException(why);

        /// <summary>Reads a level, or throws a FormatException that says what is wrong with it.</summary>
        public static LevelData Read(string text)
        {
            if (!(ServerJson.Read(text) is Obj o) || o.Int("v") < 1 || o.Int("v") > 3) throw Bad("MADE BY A NEWER GAME");
            var l = new LevelData { tune = o.Str("tune", ""), song = o.Int("song"), songName = Clean(o.Str("name"), 40), artist = Clean(o.Str("by"), 30), bpm = o.Num("bpm"), offset = o.Num("offset"), speed = o.Int("speed"), hits = o.Int("hits") };
            if (l.tune != "" && Array.IndexOf(TUNES, l.tune) < 0 || l.tune == "" && (l.song < 0 || l.song > 99999999)) throw Bad("NO SONG");
            if (l.tune == "" && l.song == 0 && !IsSha(l.sha = o.Str("sha", "") ?? "")) throw Bad("NO SONG");
            if (l.bpm < 30 || l.bpm > 400) throw Bad("BPM MUST BE 30 TO 400");
            if (l.offset < 0 || l.offset > 60) throw Bad("THE FIRST BEAT MUST BE 0 TO 60 SECONDS IN");
            if (l.speed < 5 || l.speed > 30 || l.hits < 1 || l.hits > 20) throw Bad("SPEED OR HITS OUT OF RANGE");
            if (o.Int("v") >= 2)
            {
                l.rate = o.Int("rate", 100); l.back = o.Int("back"); l.tint = o.Int("tint"); l.light = o.Int("light"); l.ring = o.Int("ring");
                if (l.rate < SLOWEST || l.rate > FASTEST) throw Bad("SONG SPEED MUST BE 50 TO 200 PERCENT");
                if (l.back < 0 || l.back > BACKS || l.tint < 0 || l.tint >= PAINTS || l.light < 0 || l.light >= LIGHTS || l.ring < 0 || l.ring >= PAINTS) throw Bad("MADE BY A NEWER GAME");
            }
            var flat = o.List("notes");                  // three numbers each: beats since the last one, kind, side
            if (flat.Count % 3 != 0 || flat.Count > MOST * 3) throw Bad("TOO MANY ARROWS");
            int at = 0;
            for (int i = 0; i < flat.Count; i += 3)
            {
                int N(int k, int max) => flat[i + k] is double d && d >= 0 && d <= max && d == Math.Floor(d) ? (int)d : throw Bad("BROKEN ARROW");
                at += N(0, 1000000);
                if (at > 10000000) throw Bad("TOO LONG");
                l.notes.Add(new Note { at = at, kind = N(1, KINDS.Length - 1), side = N(2, 7) });
            }
            int seen = -1;                               // two numbers each: which arrow, and its pace
            var paces = o.Int("v") >= 2 ? o.List("paces") : new List<object>();
            if (paces.Count % 2 != 0 || paces.Count > l.notes.Count * 2) throw Bad("BROKEN ARROW");
            for (int i = 0; i < paces.Count; i += 2)
            {
                if (!(paces[i] is double n && paces[i + 1] is double p) || n <= seen || n >= l.notes.Count || n != Math.Floor(n) || p < CALMEST || p > WILDEST || p != Math.Floor(p)) throw Bad("BROKEN ARROW");
                var note = l.notes[seen = (int)n];
                note.pace = (int)p;
                l.notes[seen] = note;
            }
            if (o.Int("v") == 3)
            {
                static int Whole(object x, int lo, int hi) => x is double d && d >= lo && d <= hi && d == Math.Floor(d) ? (int)d : throw Bad("BROKEN ARROW");
                var two = o.List("duals");               // two numbers each: beats since the last one, and 1 for two lanterns or 0 for one
                if (two.Count % 2 != 0 || two.Count > TRIGGERS * 2) throw Bad("BROKEN ARROW");
                int when = 0;
                for (int i = 0; i < two.Count; i += 2) { when += Whole(two[i], i == 0 ? 0 : 1, 10000000); if (when > 10000000) throw Bad("TOO LONG"); l.duals.Add(new Trigger { at = when, on = Whole(two[i + 1], 0, 1) == 1 }); }
                int before = -1;                         // which arrows are for the second lantern
                foreach (var x in o.List("second")) { var note = l.notes[before = Whole(x, before + 1, l.notes.Count - 1)]; note.who = 1; l.notes[before] = note; }
            }
            l.Renew();
            if (l.Wrong() is string why) throw Bad(why);
            return l;
        }

        /// <summary>What is too much in this level, or null.</summary>
        public string Wrong()
        {
            if (notes.Count > MOST) return "TOO MANY ARROWS";
            if (duals.Count > TRIGGERS) return "TOO MANY DUAL TRIGGERS";
            var all = Played.Select(n => n.at).OrderBy(n => n).ToList();
            if (all.Count > 0 && Time(all[all.Count - 1]) > LONGEST || duals.Count > 0 && Time(duals[duals.Count - 1].at) > LONGEST) return "LEVELS CAN BE 10 MINUTES LONG";
            // never a wall of arrows: at most 24 in any second
            for (int i = 24; i < all.Count; i++) if (Time(all[i]) - Time(all[i - 24]) < 1) return "TOO MANY ARROWS AT ONCE";
            return null;
        }

        /// <summary>Puts everything in the order it is written in.</summary>
        public void Sort()
        {
            notes = notes.OrderBy(n => n.at).ThenBy(n => n.side).ThenBy(n => n.who).ToList();
            duals = duals.OrderBy(q => q.at).ToList();
        }

        /// <summary>Replaces every arrow that the game does not have any more.</summary>
        void Renew()
        {
            if (!notes.Any(n => NOW.ContainsKey(n.kind))) return;
            before = Core();
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (!NOW.TryGetValue(n.kind, out int to)) continue;
                // yellow turns a quarter on its way, so it starts a quarter earlier; number 2 used to be blocked from behind
                if (to == 1) n.side = (n.side + (n.kind == 2 ? 2 : 6)) % 8;
                if (to == 0 || to == 7) n.pace = 0;      // their timing meant something else
                n.kind = to;
                notes[i] = n;
            }
            Sort();
        }

        /// <summary>Always the same words for the same level, so its size cannot be padded.</summary>
        public string Write() => Words(true, true);
        /// <summary>The same for a server: without the arrows that never fly.</summary>
        public string Send() => Words(true, false);
        /// <summary>Everything that changes how it plays, and nothing that only changes how it looks.</summary>
        public string Core() => Words(false, false);

        string Words(bool looks, bool strays)
        {
            var flat = new List<int>();
            var paces = new List<int>();
            var second = new List<int>();
            int last = 0;
            foreach (var n in (strays ? notes : Played).OrderBy(n => n.at).ThenBy(n => n.side).ThenBy(n => n.who)) { if (n.who == 1) second.Add(flat.Count / 3); if (n.Pace != 100 && (KINDS[n.kind] == "" || PACED.Contains(KINDS[n.kind]))) { paces.Add(flat.Count / 3); paces.Add(n.pace); } flat.Add(n.at - last); flat.Add(n.kind); flat.Add(n.side); last = n.at; }
            bool own = tune == "" && song == 0;
            bool dual = duals.Count > 0 || second.Count > 0;
            bool plain = !dual && !own && rate == 100 && paces.Count == 0 && (!looks || back + tint + light + ring == 0);      // older games can still open it
            var o = new Obj { ["v"] = dual ? 3 : plain ? 1 : 2, ["tune"] = tune, ["song"] = tune == "" ? song : 0 };
            if (own) o["sha"] = sha;
            o["name"] = songName; o["by"] = artist; o["bpm"] = bpm; o["offset"] = offset; o["speed"] = speed; o["hits"] = hits; o["notes"] = flat;
            if (!plain) { o["rate"] = rate; o["paces"] = paces; }
            if (dual)
            {
                var two = new List<int>();
                int from = 0;
                foreach (var q in duals) { two.Add(q.at - from); two.Add(q.on ? 1 : 0); from = q.at; }
                o["duals"] = two; o["second"] = second;
            }
            if (!plain && looks) { o["back"] = back; o["tint"] = tint; o["light"] = light; o["ring"] = ring; }
            return ServerJson.Write(o);
        }
    }
}
