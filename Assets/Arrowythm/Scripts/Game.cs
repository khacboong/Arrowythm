// The game: menus, turns, fights, saving. It knows nothing about Unity's scene; ArrowythmGame.cs
// feeds it keys and time, and shows the picture it draws.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;

namespace Arrowythm
{
    public enum Key { None, Up, W, Down, S, Left, A, Right, D, Z, Enter, Space, X, Esc, F, Tab, M, I, N, Next, Skip, SkipAll, Erase }

    public class Options
    {
        public int music = 7, sfx = 7, offset = 0, hp = Rules.BASE_HP, terms = 0;      // terms: the version that was accepted
        public bool songs = true, shake = true, tutor = false;
        public string mode = "normal";
    }

    /// <summary>Keys: the newest wins, and two make a corner, which only blocks what lands on that corner.
    /// Sticks and the mouse are free: the shield points anywhere, and blocks whatever touches it.</summary>
    public class Shield
    {
        public int face = UP;
        public readonly List<int> held = new List<int>();
        public double ang = Ang8(UP), pressed = -9;
        public const double HALF = 0.62, CENTRE = 0.2;   // half the shield's width; how close to its middle counts as perfect
        // An arrow is only blocked by a shield that is already waiting for it, so spinning round and round does not work.
        // STILL is how many seconds it must have faced that side; LATE is how long an arrow then needs to get from
        // the shield's ring to the lantern itself, which is the only thing it can hurt: until then it can still be blocked.
        // SURE takes the place of STILL for a shield that only got there after the beat, so mashing keys does not profit from it.
        // Raise STILL to be stricter, raise LATE to be kinder to late turns.
        public static double STILL = 0.06, SURE = 0.09, LATE = 0.15;
        readonly double[] since = Enumerable.Repeat(double.NaN, 8).ToArray(), touched = Enumerable.Repeat(-9.0, 8).ToArray();
        double last = -9;
        public bool free;                                // turned by a stick or the mouse, not by keys
        public double aim;
        double keep = -9;
        bool cornerNext;

        public void Aim(double angle) { free = true; aim = angle; held.Clear(); }

        /// <summary>How far an arrow would land from the middle of the shield.</summary>
        public double Off(int need) => free ? Abs(AngleTo(Ang8(need), aim)) : face == need ? 0 : PI;
        /// <summary>Whether the shield is still on a slider. Keys only turn in steps, so they may be half a step out.</summary>
        public bool On(double angle) => Abs(AngleTo(angle, free ? aim : Ang8(face))) < (free ? 0.75 : PI / 4 + 0.2);

        /// <summary>Whether it has faced this side long enough.</summary>
        public bool Waits(int need, double now, double t) => Off(need) <= HALF && now - since[need] >= (since[need] <= t ? STILL : SURE);
        /// <summary>Whether it got there before this moment.</summary>
        public bool Before(int need, double t) => since[need] <= t;
        /// <summary>It was there, but not for long enough.</summary>
        public bool Brushed(int need, double now) => now - touched[need] < 0.12;

        /// <summary>Remembers how long each side has been covered.</summary>
        void Watch(double now)
        {
            if (now < last) for (int i = 0; i < 8; i++) { since[i] = double.NaN; touched[i] = -9; }      // the song started again
            double from = (now + Min(now, Max(last, now - 0.034))) / 2;                             // it arrived somewhere between two frames
            for (int i = 0; i < 8; i++)
                if (Off(i) > HALF) since[i] = double.NaN;
                else { if (double.IsNaN(since[i])) since[i] = from; touched[i] = now; }
            last = now;
        }

        public void Down(int d, double now) { free = false; held.Remove(d); held.Add(d); pressed = now; keep = -9; }

        public void Up(int d, double now)
        {
            if (held.Remove(d) && cornerNext && face % 2 == 1 && held.Count == 1) keep = now + 0.09;      // letting go of two keys is never perfectly even
        }

        /// <summary>Starts out just like another one.</summary>
        public void Copy(Shield o) { face = o.face; ang = o.ang; free = o.free; aim = o.aim; pressed = o.pressed; held.Clear(); held.AddRange(o.held); }

        public void Update(double now, double dt, bool corner = false)
        {
            cornerNext = corner;
            if (free)
            {
                face = Enumerable.Range(0, 8).OrderBy(Off).First();
                ang += AngleTo(aim, ang) * Min(1, dt * 70);
                Watch(now);
                return;
            }
            if (held.Count > 0 && (now >= keep || !corner))
            {
                int next = held[held.Count - 1];
                for (int i = held.Count - 2; i >= 0; i--)
                    if (Mod(held[i] - next, 4) == 2) { next = Mod(held[i] - next, 8) == 2 ? (next + 1) % 8 : Mod(next - 1, 8); break; }
                face = next;
            }
            ang += AngleTo(Ang8(face), ang) * Min(1, dt * 38);
            Watch(now);
        }
    }

    public class Foe
    {
        public readonly int n, max;
        public readonly string name;
        public int hp, took;
        public double show, hurt, gone;
        public Foe(int n, int hp) { this.n = n; max = this.hp = hp; show = hp; name = Words.FOES[n].name; }
        public bool Alive => hp > 0;
    }

    /// <summary>What a player is doing between turns.</summary>
    public class Act
    {
        public string step = "menu", msg = "";           // step: menu, target, strike, bag
        public int sel, hit;
        public double t, power = -1;
        public double? stop;
        public bool done, ate;
        public Foe foe;
    }

    /// <summary>What one person owns, however many lanterns they are guarding.</summary>
    public class Player
    {
        public int hp, total, score, combo, maxcombo, perfect, good, miss, lost;
        public double hpShow, kick, lostT, cheerT;       // the last three animate the counters
        public double safe;                              // cannot be hurt while above zero
        public bool dead;
        public string cheer = "";
        public Act act;
        public readonly Dictionary<string, int> bag;
        public Player(int hp, Dictionary<string, int> bag) { this.hp = hp; hpShow = hp; this.bag = bag; }
        public int Items => bag.Values.Sum();
        public double Accuracy { get { int n = perfect + good + miss; return n > 0 ? 100.0 * (perfect + good) / n : 0; } }
    }

    /// <summary>One lantern and its shield. Two lanterns of the same person share a Player.</summary>
    public class Side
    {
        public int cx;                                   // it slides over when a second lantern comes or goes
        public readonly Player me;
        public readonly Shield shield = new Shield();
        public List<Arrow> queue = new List<Arrow>(), live = new List<Arrow>();
        public double hurt, flash;
        public Side(int cx, Player me) { this.cx = cx; this.me = me; }

        public void Give(List<Arrow> arrows)
        {
            queue = arrows.OrderBy(a => a.t - a.travel).ToList();      // in the order they are fired
            live.Clear();
            me.total += arrows.Where(a => !a.IsFood).Sum(a => 1 + a.bounces);
        }
    }

    public partial class Game
    {
        const double EARLY = 0.02;
        static readonly string[] MODES = { "normal", "duet" };

        public readonly Options opts = new Options();
        public readonly Sound snd;
        public readonly Surf screen = new Surf(W, H);
        public Action onQuit = () => { }, onFullscreen = () => { };
        readonly Surf view = new Surf(W, H);
        readonly string savePath;
        readonly string[] oldSaves;                      // where to look the very first time
        readonly Random luckyDip = new Random();

        // progress
        public Dictionary<string, (int score, string rank)> best = new Dictionary<string, (int, string)>();
        public int level = 1, xp;
        public HashSet<int> cleared = new HashSet<int>();
        public Dictionary<string, int> bag = Rules.FOODS.ToDictionary(k => k, k => k == "apple" ? 1 : 0);      // a new game starts with one apple
        int gain, was;

        // screens
        public string state = "title";
        public int sel, page;
        public double t, st;
        double typed, shake, wipe;
        string code = "";
        bool tutorial;
        int after;                                       // the map to play when the tutorial is over, or 0
        Func<bool> waiting;                              // what to do once a song has been opened

        // controllers
        public PadNames pad;                             // button names while a controller is in use; null for the keyboard
        public int padCount;

        /// <summary>A hint for the keyboard, or for the controller if that was used last.</summary>
        string Tip(string keys, string buttons) => pad == null ? keys
            : buttons.Replace("{OK}", pad.ok).Replace("{BACK}", pad.back).Replace("{START}", pad.start).Replace("{ALL}", pad.skipAll).Replace("{SELECT}", pad.select);
        /// <summary>The tutorial's advice about keys, put another way for a controller.</summary>
        string Advice(string s) => pad == null ? s : s.Replace("USE ARROW KEYS, WASD OR THE MOUSE", "USE A STICK, THE D-PAD OR BUTTONS")
            .Replace("CORNERS NEED TWO KEYS", "POINT THE STICK AT A CORNER").Replace("HOLD TWO KEYS", "PUSH DIAGONALLY");
        /// <summary>What each duet player is holding.</summary>
        string Holding(int player) => player == 0 ? (padCount > 1 ? "PAD 1" : "WASD") : padCount > 1 ? "PAD 2" : padCount == 1 && pad != null ? "PAD" : "ARROWS";
        string ModeName => opts.mode == "duet" ? "2 PLAYER" : "SINGLE PLAYER";
        string ModeInfo => opts.mode == "duet" && padCount > 0 ? (padCount > 1 ? "ONE CONTROLLER EACH." : "WASD IS LEFT, THE CONTROLLER IS RIGHT.") : Words.MODE_INFO[opts.mode];

        // the battle
        public string mode = "normal", phase = "guard", special;
        public int turn, form = 1, flame, maxhp;
        public List<Side> sides = new List<Side>(), players = new List<Side>();
        public List<Foe> foes = new List<Foe>();
        public bool two, duet, admin, endless;
        long luck;
        Difficulty d;
        double end, turnStart, turnEnd, wait, beat, aim, aimTo, overIn;
        Foe speaker;
        int lane = -1, fallen;                           // two foes: whose arrows are left once one is down, and how much HP that one had
        List<string> said = new List<string>(), lines = new List<string>();
        string title, rank, why;
        (string word, Col col)? banner;
        bool goodbye, record;
        int winner = -1;

        // the tutorial
        int lesson, count, shown;
        string tip = "";
        double rest, nextT;

        // effects
        class Part { public double x, y, vx, vy, life; public Col col; }
        class Ring { public double x, y, r, life; }
        class Pop { public string msg; public double x, y, life; public Col col; }
        List<Part> parts = new List<Part>();
        List<Ring> rings = new List<Ring>();
        List<Pop> pops = new List<Pop>();
        readonly double[][] leaves;

        public Game(Sound snd, string savePath, params string[] oldSaves)
        {
            this.snd = snd; this.savePath = savePath; snd.kept = KeptSong; this.oldSaves = oldSaves;
            snd.o = opts;
            leaves = Enumerable.Range(0, 26).Select(_ => new[] { Rnd(0, W), Rnd(0, 250), Rnd(20, 60), Rnd(0, 6) }).ToArray();
            LoadSave();
            foreach (var p in Terms.TEXT) foreach (var (i, ln) in Each(Wrap(p.TrimStart('#'), 68).Append(""))) termsLines.Add((i == 0 && p[0] == '#', ln));
            net = new Net(Path.Combine(Path.GetDirectoryName(savePath), "servers.json"));
            CheckAdvancements();
            Go(opts.terms < Terms.VERSION ? "terms" : "title");
        }

        double Rnd(double a, double b) => a + (b - a) * luckyDip.NextDouble();
        T Pick<T>(IReadOnlyList<T> x) => x[luckyDip.Next(x.Count)];
        bool Chance(double p) => luckyDip.NextDouble() < p;

        // ---------------------------------------------------------------- save
        /// <summary>Read the save, then its backup. The very first time, progress comes over from an older version.</summary>
        void LoadSave()
        {
            foreach (var path in new[] { savePath, savePath + ".bak" }.Concat(oldSaves))
            {
                if (!File.Exists(path)) continue;
                try
                {
                    var data = (Dictionary<string, object>)Json.Read(File.ReadAllText(path));
                    if (!data.TryGetValue("version", out var v) || (double)v < 2) continue;
                    int Num(Dictionary<string, object> o, string k, int other) => o.TryGetValue(k, out var q) && q is double x ? (int)x : other;
                    bool Yes(Dictionary<string, object> o, string k, bool other) => o.TryGetValue(k, out var q) && q is bool x ? x : other;
                    var s = (Dictionary<string, object>)data["opts"];
                    var scores = ((Dictionary<string, object>)data["best"]).ToDictionary(p => p.Key, p => ((int)(double)((List<object>)p.Value)[0], (string)((List<object>)p.Value)[1]));
                    var maps = new HashSet<int>(((List<object>)data["cleared"]).Select(q => (int)(double)q).Where(n => n >= 1 && n <= Rules.MAX_LEVEL));
                    var food = (Dictionary<string, object>)data["bag"];
                    var stock = Rules.FOODS.ToDictionary(k => k, k => Max(0, Num(food, k, 0)));

                    opts.music = Max(0, Min(10, Num(s, "music", 7))); opts.sfx = Max(0, Min(10, Num(s, "sfx", 7)));
                    opts.offset = Max(-200, Min(200, Num(s, "offset", 0))); opts.hp = Num(s, "hp", Rules.BASE_HP);
                    if (!Rules.HP_CHOICES.Contains(opts.hp)) opts.hp = Rules.BASE_HP;
                    opts.songs = Yes(s, "songs", true); opts.shake = Yes(s, "shake", true); opts.tutor = Yes(s, "tutor", false);
                    opts.terms = Num(s, "terms", 0);
                    opts.mode = s.TryGetValue("mode", out var m) && MODES.Contains(m as string) ? (string)m : "normal";
                    best = scores; cleared = maps; xp = Max(0, Num(data, "xp", 0));
                    ReadExtras(data);
                    before50 = data.TryGetValue("before50", out var early) ? early as Dictionary<string, object> : null;
                    if (stock.Values.Sum() <= Rules.BAG_SIZE) bag = stock;
                    level = Nearest(Max(1, Min(Rules.MAX_LEVEL, Num(data, "level", 1))));
                    if (!data.ContainsKey("maps")) FiftyToSix(data);
                    if (path != savePath) Save();
                    return;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException || e is InvalidCastException
                    || e is KeyNotFoundException || e is ArgumentException || e is IndexOutOfRangeException) { }
            }
        }

        Dictionary<string, object> before50;             // everything won on the 50 maps there used to be; kept in the save, never shown

        /// <summary>There used to be 50 maps, about ten to a song. The boss of each song stands for it now.</summary>
        void FiftyToSix(Dictionary<string, object> data)
        {
            before50 = new Dictionary<string, object> { ["best"] = data["best"], ["cleared"] = data["cleared"], ["percent"] = data.TryGetValue("percent", out var p) ? p : new Dictionary<string, object>() };
            var had = new HashSet<int>(((List<object>)data["cleared"]).Select(q => (int)(double)q));
            var far = percents;
            var won = best;
            best = new Dictionary<string, (int, string)>(); percents = new Dictionary<string, int>(); cleared = new HashSet<int>();
            for (int n = 1; n <= Rules.MAX_LEVEL; n++)
            {
                string old = Rules.MapOf(n).foe.ToString();
                if (had.Contains(Rules.MapOf(n).foe)) cleared.Add(n);
                if (cleared.Contains(n)) percents[BestKey(n)] = 100; else if (far.TryGetValue(old, out int q)) percents[BestKey(n)] = q;
                if (n == Rules.FINAL && won.TryGetValue(old, out var b)) best[BestKey(n)] = b;      // the others are easier now, so their scores start again
            }
            level = data.TryGetValue("level", out var at) && at is double d ? Max(1, Min(Rules.MAX_LEVEL, d >= 50 ? 6 : 1 + ((int)d - 1) / 10)) : 1;
        }

        /// <summary>Autosave. Written to a spare file first, so a crash cannot ruin it.</summary>
        public void Save()
        {
            var data = new Dictionary<string, object>
            {
                ["version"] = 2,
                ["opts"] = new Dictionary<string, object>
                {
                    ["music"] = opts.music, ["sfx"] = opts.sfx, ["offset"] = opts.offset, ["songs"] = opts.songs, ["shake"] = opts.shake,
                    ["tutor"] = opts.tutor, ["hp"] = opts.hp, ["mode"] = opts.mode, ["terms"] = opts.terms,
                },
                ["best"] = best.ToDictionary(p => p.Key, p => (object)new object[] { p.Value.score, p.Value.rank }),
                ["level"] = level, ["xp"] = xp, ["cleared"] = cleared.OrderBy(n => n).ToArray(), ["bag"] = bag,
            };
            data["maps"] = Rules.MAX_LEVEL;
            if (before50 != null) data["before50"] = before50;
            WriteExtras(data);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath));
                File.WriteAllText(savePath + ".tmp", Json.Write(data));
                if (File.Exists(savePath)) { File.Copy(savePath, savePath + ".bak", true); File.Delete(savePath); }
                File.Move(savePath + ".tmp", savePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { UnityEngine.Debug.LogWarning("Could not save: " + e.Message); }
        }

        // ------------------------------------------------------------ progress
        /// <summary>Every map is open from the start.</summary>
        bool Playable(int n) => n >= 1 && n <= Rules.MAX_LEVEL;
        int Nearest(int n) { while (!Playable(n)) n--; return n; }

        /// <summary>XP for the map just cleared.</summary>
        void Reward()
        {
            was = Rules.FlameOf(xp);
            gain = admin ? 0 : Rules.MapXp(level, cleared.Contains(level));
            if (admin) return;
            xp = Min(xp + gain, Rules.FlameNeed(Rules.MAX_FLAME));
            cleared.Add(level);
        }

        public void Go(string next)
        {
            if (next == "levels" && custom != null) { LeaveCustom(); return; }
            if (state == "edit" && next != "edit") StopRoll();
            if (state == "beat" && next != "beat") BeatStop();
            if (next == "title" || next == "create") trail.Clear();
            if (next == "title") note = "";
            state = next; sel = 0; st = 0; typed = 0; wipe = 1; page = 0;
            if (next == "terms") { scroll = 0; roll = 0; sel = -1; }
            if (next == "terms" || next == "title" || next == "levels" || next == "help" || next == "options" || next == "admin" || next == "icon" || next == "awards" || next == "arrows" || next == "profile" || next == "create" || next != "edit" && next != "form" && OnlineState(next)) snd.Menu();
            if (next == "title") sel = home;
            if (next == "levels") sel = level - 1;
        }

        // ------------------------------------------------------------- effects
        void Burst(double x, double y, Col col, int n = 10, double speed = 90, double? ang = null)
        {
            for (int i = 0; i < n; i++)
            {
                double a = ang == null ? Rnd(0, 6.28) : ang.Value + Rnd(-0.8, 0.8), v = Rnd(0.3, 1) * speed;
                parts.Add(new Part { x = x, y = y, vx = Cos(a) * v, vy = Sin(a) * v, life = Rnd(0.2, 0.5), col = col });
            }
        }
        void Burst(V at, Col col, int n, double speed) => Burst(at.x, at.y, col, n, speed);

        /// <summary>Show a hit message, replacing the last one in the same place.</summary>
        void Say(string msg, double y, Col col, double life, double x)
        {
            pops.RemoveAll(p => p.x == x && p.y == y);
            pops.Add(new Pop { msg = msg, x = x, y = y, col = col, life = life });
        }

        void Effects(double dt)
        {
            foreach (var p in parts)
            {
                p.x += p.vx * dt; p.y += p.vy * dt;
                p.vx *= 0.95; p.vy = p.vy * 0.95 + 60 * dt;
                p.life -= dt;
            }
            parts.RemoveAll(p => p.life <= 0);
            if (parts.Count > 300) parts.RemoveRange(0, parts.Count - 300);
            foreach (var r in rings) { r.r += dt * 95; r.life -= dt * 3.2; }
            rings.RemoveAll(r => r.life <= 0);
            foreach (var p in pops) p.life -= dt;
            pops.RemoveAll(p => p.life <= 0);
            shake = Max(0, shake - dt * 14);
            foreach (var l in leaves)
            {
                l[0] += l[2] * dt;
                l[1] += Sin(t * 1.5 + l[3]) * 12 * dt + 4 * dt;
                if (l[0] > W + 4 || l[1] > 255) { l[0] = Rnd(-60, -4); l[1] = Rnd(0, 230); }
            }
        }

        // ---------------------------------------------------------------- keys
        /// <summary>The way a key points, or -1.</summary>
        static int Way(Key k)
        {
            switch (k)
            {
                case Key.Up: case Key.W: return UP;
                case Key.Down: case Key.S: return DOWN;
                case Key.Left: case Key.A: return LEFT;
                case Key.Right: case Key.D: return RIGHT;
                default: return -1;
            }
        }
        static bool IsWasd(Key k) => k == Key.W || k == Key.A || k == Key.S || k == Key.D;
        static bool IsOk(Key k) => k == Key.Z || k == Key.Enter || k == Key.Space;
        static bool IsBack(Key k) => k == Key.X || k == Key.Esc;

        /// <summary>Which lantern a key belongs to, and which way it turns the shield.</summary>
        (Side, int) Turner(Key k)
        {
            int d = Way(k);
            return (sides[sides.Count == 2 && (Together || !IsWasd(k)) ? 1 : 0], d);
        }

        public void KeyUp(Key k)
        {
            if (Way(k) >= 0) roll = 0;
            if (state != "play" || Way(k) < 0) return;
            var (p, d) = Turner(k);
            p.shield.Up(d, Now());
            if (Together) sides[0].shield.Up(d, Now());
        }

        public void KeyDown(Key k)
        {
            if (Typing) { KeyTyping(k); return; }
            if (k == Key.Erase && state != "edit" && state != "talk2") return;
            if (k == Key.F) { onFullscreen(); return; }
            switch (state)
            {
                case "title": KeyTitle(k); break;
                case "levels": KeyLevels(k); break;
                case "help": KeyHelp(k); break;
                case "icon": KeyIcon(k); break;
                case "awards": KeyAwards(k); break;
                case "arrows": KeyBook(k); break;
                case "profile": KeyProfile(k); break;
                case "servers": case "server": case "owner": case "players": case "player": case "codes": case "mine": case "draft": case "getsong": case "pick": case "song": case "moving": case "level": case "user": case "duels": case "seek": KeyOnline(k); break;
                case "browse": KeyBrowse(k); break;
                case "files": KeyFiles(k); break;
                case "publish": KeyPublish(k); break;
                case "songs": KeySongs(k); break;
                case "rate": KeyRate(k); break;
                case "talk2": if (sure != null) KeyOnline(k); else KeyTalk2(k); break;
                case "board": KeyBoard(k); break;
                case "edit": KeyEdit(k); break;
                case "setup": case "pictures": KeySetup(k); break;
                case "beat": KeyBeat(k); break;
                case "create": KeyCreate(k); break;
                case "options": KeyOptions(k); break;
                case "admin": KeyAdmin(k); break;
                case "talk": KeyTalk(k); break;
                case "loading": if (IsBack(k)) { waiting = null; Go("levels"); } break;
                case "play": KeyPlay(k); break;
                case "pause": KeyPause(k); break;
                case "over": KeyOver(k); break;
                case "result": KeyResult(k); break;
                case "terms": KeyTerms(k); break;
                case "ending": KeyEnding(k); break;
                case "duel": KeyDuel(k); break;
                case "duelend": KeyDuelEnd(k); break;
            }
        }

        /// <summary>Arrows are flying and the shield can turn.</summary>
        public bool Turning => state == "play" && phase == "guard";

        /// <summary>Points a shield at any angle: 0 is right, a quarter turn is down.</summary>
        public void Aim(int side, double angle)
        {
            if (!Turning) return;
            if (Together) foreach (var p in sides) p.shield.Aim(angle); else sides[sides.Count == 2 ? side : 0].shield.Aim(angle);
        }

        const double BALL = 45;                          // how far the mouse must go to turn the shield right round
        double mouseX, mouseY, bumped, bumpedAt;
        /// <summary>The mouse pushes a point around inside a small circle, and the shield faces that point. The point
        /// starts in the middle every turn and never leaves the circle, so the hand can keep turning for ever.
        /// With two lanterns the mouse has the right one.</summary>
        public void MouseMove(double dx, double dy)
        {
            if (!Turning) return;
            var keys = sides[sides.Count - 1].shield;
            if (keys.held.Count > 0)                     // a key is down: a bumped mouse changes nothing, but a real turn of the hand takes over
            {
                bumped = Now() - bumpedAt > 0.25 ? 0 : bumped;
                bumpedAt = Now(); bumped += Sqrt(dx * dx + dy * dy);
                if (bumped < BALL * 2) { mouseX = mouseY = 0; return; }
                keys.held.Clear();
            }
            bumped = 0;
            mouseX += dx; mouseY += dy;
            double far = Sqrt(mouseX * mouseX + mouseY * mouseY);
            if (far > BALL) { mouseX *= BALL / far; mouseY *= BALL / far; }
            if (far < BALL / 4) return;
            pad = null;
            Aim(1, Atan2(mouseY, mouseX));
        }

        /// <summary>The window lost focus.</summary>
        public void LostFocus() { if (state == "play" && !Duelling) PauseGame(); }      // the other player does not wait

        void CycleMode(int step = 1)
        {
            opts.mode = MODES[Mod(Array.IndexOf(MODES, opts.mode) + step, MODES.Length)];
            typed = st;
            Save();
            snd.Play("flip");
        }

        /// <summary>Move a menu cursor; true on confirm.</summary>
        bool Choose(Key k, int n)
        {
            int d = Way(k);
            if (d == UP || d == DOWN)
            {
                sel = Mod(sel + (d == DOWN ? 1 : -1), n);
                typed = st;
                snd.Play("move");
            }
            if (!IsOk(k)) return false;
            snd.Play("ok");
            return true;
        }

        bool Back(Key k)
        {
            if (!IsBack(k)) return false;
            snd.Play("back");
            Go("title");
            return true;
        }

        const int TERMS_H = 176;                         // how much of the page fits on screen
        readonly List<(bool head, string text)> termsLines = new List<(bool, string)>();
        double scroll, rolled;
        int roll;
        int TermsEnd => termsLines.Count * 11 - TERMS_H;

        public void ScrollTerms(double d) { if (state == "terms") scroll = Max(0, Min(TermsEnd, scroll + d)); }

        /// <summary>Scroll to the end, then choose. Nothing is chosen at first, so nobody accepts by accident.</summary>
        void KeyTerms(Key k)
        {
            int d = Way(k);
            bool asked = opts.terms < Terms.VERSION;
            if (!asked && IsBack(k)) { snd.Play("back"); Go("options"); }
            else if (d == UP || d == DOWN) { roll = d == DOWN ? 1 : -1; rolled = 0; }
            else if (scroll < TermsEnd) { if (IsOk(k)) ScrollTerms(TERMS_H - 22); }
            else if (asked && d >= 0) { sel = d == LEFT ? 0 : 1; snd.Play("move"); }
            else if (asked && IsOk(k) && sel == 0) { opts.terms = Terms.VERSION; Save(); snd.Play("ok"); Go("title"); }
            else if (asked && IsOk(k) && sel == 1) onQuit();
        }

        void KeyLevels(Key k)
        {
            if (Back(k)) return;
            int d = Way(k);
            if (d >= 0) { sel = Mod(sel + (d == LEFT || d == UP ? -1 : 1), Rules.MAX_LEVEL); slide = d == LEFT || d == UP ? -1 : 1; snd.Play("move"); }
            else if (IsOk(k))
            {
                snd.Play(Playable(sel + 1) ? "ok" : "back");
                if (Playable(sel + 1)) Begin(sel + 1);
            }
            else if (k == Key.Tab) CycleMode();
        }

        void KeyHelp(Key k)
        {
            int d = Way(k);
            if (d == LEFT || d == RIGHT) { sel = Mod(sel + (d == RIGHT ? 1 : -1), HELP_PAGES); snd.Play("move"); }
            else if (IsOk(k) || IsBack(k)) { snd.Play("back"); Go("title"); }
        }

        void KeyAdmin(Key k)
        {
            if (Back(k)) return;
            int d = Way(k), n = Rules.HP_CHOICES.Length;
            if (d >= 0)
            {
                sel = Mod(sel + (d == LEFT ? -1 : d == RIGHT ? 1 : d == UP ? -4 : 4), n);
                snd.Play("move");
            }
            else if (IsOk(k))
            {
                snd.Play("ok");
                Go("title");
                return;
            }
            opts.hp = Rules.HP_CHOICES[sel];
            level = Nearest(level);
            Save();
        }

        void KeyOptions(Key k)
        {
            if (Back(k)) { Save(); return; }
            int d = Way(k);
            bool hit = Choose(k, 7);
            if (sel == 5) { if (hit) Go("terms"); return; }
            int step = d == RIGHT || hit ? 1 : d == LEFT ? -1 : 0;
            if (step == 0) return;
            switch (sel)
            {
                case 0: opts.music = Max(0, Min(10, opts.music + step)); break;
                case 1: opts.sfx = Max(0, Min(10, opts.sfx + step)); break;
                case 2: opts.offset = Max(-200, Min(200, opts.offset + step * 10)); break;
                case 3: opts.songs = !opts.songs; break;
                case 4: opts.shake = !opts.shake; break;
                default: if (hit) { Save(); Go("title"); return; } break;
            }
            snd.Volume();
            Save();
            if (!hit) snd.Play("move");
        }

        // ------------------------------------------------------ before a fight
        public void Begin(int n)
        {
            custom = null;
            level = n;
            Save();
            if (!opts.tutor) { StartTutorial(n); return; }      // first time: learn the arrows, then play
            snd.Fade(0.4);
            Go("talk");
        }

        /// <summary>Who speaks and what: the briefing, then everything the foes have to say.</summary>
        public List<(string who, string text)> Pages()
        {
            int id = Rules.MapOf(level).foe;
            var foe = Words.FOES[id];
            bool both = opts.mode == "duet", pair = Words.PAIRS.TryGetValue(id, out var other);
            var o = new List<(string, string)> { (null, foe.brief) };
            if (pair && !both) o.Add((null, Tip("TWO FOES, TWO LANTERNS, ONE YOU! WASD TURNS THE LEFT SHIELD. ARROW KEYS OR THE MOUSE TURN THE RIGHT. THEY TAKE TURNS ON THE BEAT.",
                "TWO FOES, TWO LANTERNS, ONE YOU! LEFT STICK: LEFT SHIELD. RIGHT STICK OR BUTTONS: RIGHT SHIELD. THEY TAKE TURNS ON THE BEAT.")));
            foreach (var fresh in ArrowBook.NewOn(level)) o.Add((null, (level == 1 ? "" : "NEW ARROW: ") + fresh.name + ". " + fresh.about));
            foreach (var q in both ? Words.DUO[id] : foe.say) o.Add((foe.name, q));
            if (pair) o.Add((Words.FOES[other.foe].name, other.hello));
            return o;
        }

        void KeyTalk(Key k)
        {
            if (IsBack(k)) { Go("levels"); return; }
            var pages = Pages();
            bool typing = st * 40 < pages[page].text.Length;
            if (k == Key.SkipAll) { snd.Play("ok"); StartLevel(); return; }
            if (!IsOk(k) && k != Key.Skip && (k != Key.Next || typing)) return;
            if (typing && IsOk(k)) st = 99;
            else if (page < pages.Count - 1) { page++; st = 0; typed = 0; snd.Play("move"); }
            else StartLevel();
        }

        // ------------------------------------------------------------ tutorial
        /// <summary>The real battle, but slow, with an endless flame and one lesson at a time.</summary>
        void StartTutorial(int then = 0)
        {
            custom = null;
            Go("play");
            tutorial = true; after = then;
            snd.song = new BeatMap { bpm = 84, length = 9999 };
            snd.songName = "";
            snd.Lesson();
            d = Rules.DifficultyOf(1);
            d.damage = 0; d.travel = 2.3; d.curveSide = 0.5;
            end = 1e9;
            ResetRun();
            lesson = count = shown = 0; tip = ""; rest = 0; nextT = 0;
            snd.Begin(1.0, true);
        }

        void LeaveTutorial()
        {
            opts.tutor = true;
            Save();
            tutorial = false;
            if (after > 0) Begin(after); else Go("title");
        }

        /// <summary>Feed arrows on the beat until the lesson's goal is reached.</summary>
        void Teach(double dt, double now)
        {
            var p = sides[0];
            if (rest > 0) { rest -= dt; if (rest <= 0) NextLesson(); return; }
            var l = Words.LESSONS[lesson];
            double beat = snd.song.Beat;
            if (count >= l.goal)
            {
                p.live.Clear(); p.queue.Clear();
                rest = 1.8;
                snd.Play("win");
                Burst(CX, CY, AMBER, 30, 130);
                return;
            }
            if (p.queue.Count >= 2) return;
            int side = shown < 4 ? new[] { LEFT, UP, RIGHT, DOWN }[shown] : Pick(new[] { LEFT, UP, RIGHT, DOWN });
            var a = Charts.Make(nextT, Pick(l.kinds), side, d, beat, new PyRandom(luckyDip.Next()));
            double late = now + a.travel + 0.1 - a.t;
            if (late > 0) { nextT += Ceiling(late / beat) * beat; a.t = nextT; }      // not enough time to fly in: wait for a later beat
            p.queue.Add(a);
            shown++;
            nextT += beat * l.beats + (a.hold > 0 && l.beats < 3 ? beat * 2 : 0);
        }

        void NextLesson()
        {
            sides[0].live.Clear(); sides[0].queue.Clear();
            rest = 0; count = shown = 0; tip = "";
            nextT = 0;                                  // the first beat it can make: the old lesson may have planned many seconds ahead
            if (++lesson >= Words.LESSONS.Length) LeaveTutorial();
        }

        // -------------------------------------------------------- start a fight
        void StartLevel()
        {
            if (tutorial) { StartTutorial(after); return; }
            if (custom != null) { StartCustom(); return; }
            snd.StopMusic();
            snd.Load(Rules.SongKey(level), Rules.TuneKey(level));
            waiting = () =>
            {
                Go("play");
                d = Rules.DifficultyOf(Rules.MapOf(level).skill);
                end = (snd.song.length > 999 ? Rules.BUILT_IN_LENGTH : snd.song.length) - 1;
                ResetRun();
                if (Counts) Add("tries");
                StartTurn();
                return true;
            };
            if (snd.Ready) Continue(); else Go("loading");
        }

        void Continue() { var next = waiting; waiting = null; next?.Invoke(); }

        void ResetRun()
        {
            int hp = tutorial || custom != null ? Rules.BASE_HP : opts.hp;
            mode = tutorial || custom != null && opts.mode == "duet" ? "normal" : opts.mode;
            endless = tutorial || hp == 0;
            admin = !tutorial && custom == null && (hp != Rules.BASE_HP);
            flame = Rules.FlameOf(xp);
            maxhp = tutorial || custom != null ? Rules.BASE_HP : hp == Rules.BASE_HP || hp == 0 ? Rules.FlameHp(flame) : hp;
            if (custom != null && !Duelling) { d.damage = Rules.BASE_HP; maxhp = Rules.BASE_HP * custom.hits; }      // so that a level puts the light out after exactly as many misses as it says
            duet = mode == "duet";
            two = !tutorial && custom == null && !duet && Words.PAIRS.ContainsKey(Rules.MapOf(level).foe);      // one player, two lanterns: only on maps with two foes
            luck = luckyDip.Next(1 << 30);
            // everyone eats from the one saved bag; practice and admin runs only borrow a copy
            var food = tutorial || admin || custom != null ? new Dictionary<string, int>(bag) : bag;
            var me = new Player(maxhp, food);
            sides = two || duet ? new List<Side> { new Side(120, me), new Side(360, two ? me : new Player(maxhp, food)) } : new List<Side> { new Side(CX, me) };
            players = duet ? sides : sides.GetRange(0, 1);
            phase = "guard"; turn = 0; form = 1; special = null;
            turnStart = turnEnd = wait = 0;
            int share = Rules.FoeShare(level) * players.Count;
            foes = (tutorial ? new[] { 1 } : Rules.FoeIds(level)).Select(n => new Foe(n, share)).ToList();
            lane = -1; fallen = 0; reached = 0;
            speaker = foes[0];
            said = new List<string>(); lines = new List<string>();
            banner = null; goodbye = false;
            beat = aim = aimTo = overIn = 0;
            parts.Clear(); rings.Clear(); pops.Clear();
            second = null; dualParts.Clear(); slide2 = 0; split = false;
        }

        void KeyPlay(Key k)
        {
            if (Way(k) >= 0) { var (p, way) = Turner(k); p.shield.Down(way, Now()); if (Together) sides[0].shield.Down(way, Now()); }
            if (Duelling)
            {
                if (IsBack(k)) duelQuit = !duelQuit; else if (duelQuit && (k == Key.Z || k == Key.Enter)) QuitDuel("YOU GAVE UP.", true);
                return;
            }
            if (phase == "command") KeyCommand(k);
            else if (phase == "speech" && (k == Key.Next || k == Key.Skip || k == Key.SkipAll)) SpeechButton(k);
            else if (phase == "speech" && (IsOk(k) || duet && Way(k) >= 0 && pad == null))
            {
                if (st < 90 && st * 45 < lines.Sum(q => q.Length)) st = 99;
                else if (st >= 90 || wait > 0.25) StartTurn();
            }
            else if (IsBack(k)) PauseGame();
        }

        /// <summary>Controller: next waits for the words to finish, skip drops one line, skip all drops the rest.</summary>
        void SpeechButton(Key k)
        {
            int shown = (int)(st * 45), sum = 0;
            if (k == Key.Skip)
                foreach (var line in lines.Take(lines.Count - 1))
                {
                    sum += line.Length;
                    if (shown < sum) { st = (sum + 0.01) / 45; typed = 0; return; }
                }
            if (k != Key.Next || shown >= lines.Sum(q => q.Length)) StartTurn();
        }

        void PauseGame()
        {
            if (phase == "guard") snd.Pause(true);       // between turns the song is already waiting
            state = "pause"; sel = 0;
        }

        string[] PauseItems => tutorial ? new[] { "RESUME", "RESTART", "NEXT LESSON", "SKIP TUTORIAL" } : new[] { "RESUME", "RESTART", custom != null ? "LEAVE" : "MAPS" };

        void KeyPause(Key k)
        {
            bool hit = Choose(k, PauseItems.Length);
            if (IsBack(k) || hit && (sel == 0 || sel == 2 && tutorial))
            {
                bool skip = hit && sel == 2;
                state = "play";
                foreach (var p in sides) p.shield.held.Clear();
                if (phase == "guard") snd.Pause(false);
                if (skip) NextLesson();
            }
            else if (hit && sel == 1) StartLevel();
            else if (hit && tutorial) LeaveTutorial();
            else if (hit) { Save(); Go("levels"); }
        }

        void KeyOver(Key k)
        {
            if (st <= 0.8) return;
            if (Choose(k, 2)) { if (sel == 0) StartLevel(); else Go("levels"); }
            else if (IsBack(k)) Go("levels");
        }

        const string REAL_HP = "RETRY, NORMAL HP";
        string[] ResultItems => new[] { custom == null && Playable(level + 1) ? "NEXT MAP" : null, "PLAY AGAIN", custom == null && admin ? REAL_HP : null, "MAPS" }.Where(q => q != null).ToArray();
        void NormalHp() { opts.hp = Rules.BASE_HP; Save(); }

        void KeyResult(Key k)
        {
            if (st <= 0.8) return;
            var items = ResultItems;
            if (Choose(k, items.Length))
                switch (items[sel])
                {
                    case "NEXT MAP": Begin(level + 1); break;
                    case "MAPS": Go("levels"); break;
                    case REAL_HP: NormalHp(); StartLevel(); break;
                    default: StartLevel(); break;
                }
            else if (IsBack(k)) Go("levels");
        }

        void KeyDuel(Key k)
        {
            if (st <= 0.8) return;
            if (Choose(k, 2)) { if (sel == 0) StartLevel(); else Go("levels"); }
            else if (IsBack(k)) Go("levels");
        }

        void KeyEnding(Key k)
        {
            bool typing = st * 26 < Words.ENDING[page].Length;
            if (IsBack(k) || k == Key.SkipAll) page = Words.ENDING.Length;
            else if (IsOk(k) || k == Key.Skip || k == Key.Next && !typing)
            {
                if (typing && IsOk(k)) st = 99;
                else { page++; st = 0; }
            }
            if (page >= Words.ENDING.Length) Go("result");
        }

        // ---------------------------------------------------------- the battle
        public double Now() => snd.Now() - opts.offset / 1000.0;

        void UpdatePlay(double dt)
        {
            double now = Now();
            if (tutorial) { Teach(dt, now); if (!tutorial) return; }
            DualParts(dt, now);
            foreach (var p in sides) UpdateSide(p, dt, now);
            double beatLength = snd.song.Beat;
            beat = now > 0 && phase == "guard" ? Max(0, 1 - Mod(now - snd.song.offset, beatLength) / beatLength * 2.2) : 0;
            aim += AngleTo(aimTo, aim) * Min(1, dt * 12);
            foreach (var p in players)
            {
                var me = p.me;
                if (phase == "guard") me.safe = Max(0, me.safe - dt);      // the clock waits while the song does
                me.kick = Max(0, me.kick - dt * 6); me.lostT = Max(0, me.lostT - dt); me.cheerT = Max(0, me.cheerT - dt);
            }
            foreach (var f in foes)
            {
                f.show += (f.hp - f.show) * Min(1, dt * 6);
                f.hurt = Max(0, f.hurt - dt); f.gone = Max(0, f.gone - dt);
            }
            if (sides.Any(p => p.me.dead))
            {
                if (Duelling) { snd.Fade(0.3); EndDuel(true); return; }
                if (!duet) { snd.Fade(0.3); if (custom != null) { EndCustom(false); Go("over"); return; } EndRun(false); CheckAdvancements(); Save(); Go("over"); return; }
                if (overIn <= 0) { overIn = 1.6; snd.Fade(1.3); }          // let the other player see it happen
                overIn -= dt;
                if (overIn <= 0) FinishDuet();
                return;
            }
            if (tutorial) return;
            if (custom != null) reached = Max(reached, Min(99, (int)(100 * now / Max(1, end))));
            else if (phase != "dying") reached = Max(reached, Percent(now));
            switch (phase)
            {
                case "guard": DoGuard(now); break;
                case "command": DoCommand(dt); break;
                case "impact": DoImpact(dt); break;
                case "speech": DoSpeech(dt); break;
                case "dying": DoDying(dt); break;
            }
        }

        /// <summary>Fifteen seconds of arrows, picking the song up exactly where it paused.</summary>
        void StartTurn()
        {
            if (two && !goodbye && foes.Count(f => f.Alive) == 1) LastOne();
            mouseX = mouseY = 0;
            phase = "guard"; turn++;
            var song = snd.song;
            double now = snd.held != null ? Now() : 0;
            if (turn == 1 || now + Rules.TURN + 1 > end)                   // the first turn, or the song has run out
            {
                snd.StopMusic();
                snd.Begin(turn == 1 ? 1.2 : 0.6, song.length > 999);
                now = 0;
            }
            else snd.Pause(false);
            turnStart = now;
            turnEnd = song.offset + Ceiling((now + Rules.TURN - song.offset) / song.Beat - 0.001) * song.Beat;      // always stop on a beat
            double boost = form > 1 ? Rules.BOSSES[level][form - 2] : 0;
            for (int i = 0; i < sides.Count; i++)        // the same arrows for both players, so a duet is fair
            {
                sides[i].me.act = null;
                var arrows = Charts.BuildTurn(level, song, now, turnEnd, turn - 1, boost, luck, special, two || lane >= 0);
                int own = lane >= 0 ? lane : i;
                sides[i].Give(two || lane >= 0 ? arrows.Where(a => a.lane == own).ToList() : arrows);
            }
            banner = special == null ? (Charts.StyleFor(level, turn - 1), CREAM) : special == "FAREWELL" ? ((string, Col)?)null : ("SPECIAL: " + special, EMBER);
        }

        /// <summary>One of two foes is down: back to a single lantern. The other foe keeps its own half of
        /// the arrows, and the beats that belonged to the one who fell stay empty.</summary>
        void LastOne()
        {
            var me = sides[0].me;
            lane = foes.FindIndex(f => f.Alive);
            fallen = foes[1 - lane].max;
            foes = new List<Foe> { foes[lane] };
            speaker = foes[0];
            two = false;
            sides = new List<Side> { new Side(CX, me) };
            players = sides.ToList();
        }

        void DoGuard(double now)
        {
            if (now < turnEnd || sides.Any(p => p.live.Count > 0 || p.queue.Count > 0) || second != null && second.queue.Count > 0) return;
            if (Duelling) { EndDuel(false); return; }
            if (custom != null) { FinishCustom(); return; }
            snd.Pause(true);
            if (goodbye) { Defeat(); return; }
            phase = "command"; special = null;
            foreach (var p in players) p.me.act = new Act();
            snd.Play("ok");
        }

        /// <summary>Solo: arrows and Z/X. Duet: each player's own keys, right = yes, left = back.</summary>
        void KeyCommand(Key k)
        {
            int d = Way(k);
            if (d < 0 && (duet || !IsOk(k) && !IsBack(k))) { if (IsBack(k)) PauseGame(); return; }
            var p = sides[duet && !IsWasd(k) ? 1 : 0];
            var a = p.me.act;
            bool yes = duet ? d == RIGHT : IsOk(k), no = duet ? d == LEFT : IsBack(k);
            if (a.done) return;
            if (a.step == "strike") { if (a.t > 0.15 && (yes || duet)) Land(p); return; }
            var alive = foes.Where(f => f.Alive).ToList();
            int n = a.step == "menu" ? 2 : a.step == "target" ? alive.Count : Rules.FOODS.Length;
            if (yes && a.step == "menu")
            {
                if (a.sel == 1 && p.me.Items == 0) { snd.Play("back"); return; }
                a.step = a.sel == 1 ? "bag" : "target"; a.sel = 0;
                if (a.step == "bag") a.sel = Array.FindIndex(Rules.FOODS, f => p.me.bag[f] > 0);
                snd.Play("ok");
            }
            else if (yes && a.step == "target") { a.step = "strike"; a.foe = alive[a.sel]; a.t = 0; snd.Play("ok"); }
            else if (yes) Eat(p, Rules.FOODS[a.sel]);
            else if (no && a.step != "menu") { a.sel = a.step == "bag" ? 1 : 0; a.step = "menu"; snd.Play("back"); }
            else if (no && !duet) PauseGame();
            else if (d == UP || d == DOWN || d >= 0 && !duet) { a.sel = Mod(a.sel + (d == DOWN || d == RIGHT ? 1 : -1), n); snd.Play("move"); }
        }

        /// <summary>The key that says yes or no for whoever a panel belongs to.</summary>
        Key Yes(Side p) => !duet ? Key.Z : p == sides[0] ? Key.D : Key.Right;
        Key No(Side p) => !duet ? Key.X : p == sides[0] ? Key.A : Key.Left;

        void Eat(Side p, string food)
        {
            var me = p.me;
            if (me.bag[food] == 0) { snd.Play("back"); return; }
            me.bag[food]--;
            if (Counts) Add("eaten");
            Save();
            int heal = Rules.FOOD[food].hp > 0 ? Rules.FOOD[food].hp : maxhp, got = Min(maxhp, me.hp + heal) - me.hp;
            me.hp += got;
            me.act.done = me.act.ate = true;
            me.act.msg = got > 0 ? Rules.FOOD[food].name + ": +" + got + " HP" : "TASTY! HP WAS FULL.";
            snd.Play("heal");
            Burst(p.cx, CY, TEAL, 14, 80);
        }

        /// <summary>Where the spark is on the diagonal, 0 to 1. It sweeps up and back, three times in all.</summary>
        (double at, bool over) Spark(Act a)
        {
            double u = a.t / Max(0.75, 1.2 - (custom != null ? 1 : Rules.MapOf(level).skill) * 0.009);
            return ((int)u % 2 == 0 ? u % 1 : 1 - u % 1, u >= 3);
        }

        void Land(Side p)
        {
            var a = p.me.act;
            double u = Spark(a).at, off = Abs(u - 0.5) * 2, k = off < 0.09 ? 1 : Lerp(0.95, 0.25, off);
            int cap = (int)Ceiling(a.foe.max / (double)Rules.MIN_HITS / players.Count);
            a.hit = Min(cap, Max(1, (int)Round(Rules.AttackPower(flame) * k * (1 + Rules.ComboPower(p.me.combo)))));
            a.done = true; a.power = k; a.stop = u;
            a.msg = (k == 1 ? "DEAD CENTRE!" : k > 0.7 ? "SOLID" : "WEAK") + "  " + a.hit + " DAMAGE";
            snd.Play(k == 1 ? "perfect" : "block");
        }

        void DoCommand(double dt)
        {
            foreach (var p in players)
            {
                var a = p.me.act;
                if (a.step != "strike" || a.done) continue;
                a.t += dt;
                if (Spark(a).over) { a.done = true; a.msg = "YOU NEVER SWUNG!"; a.power = 0; a.stop = 1; snd.Play("back"); }
            }
            if (!players.All(p => p.me.act.done)) return;
            phase = "impact"; wait = 1.1;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                f.took = players.Where(p => p.me.act.foe == f).Sum(p => p.me.act.hit);
                if (f.took == 0) continue;
                f.hp = Max(0, f.hp - f.took); f.hurt = 0.6;
                shake = opts.shake ? 3 : 0;
                snd.Play("hurt");
                Burst(FoeSpot(i), CREAM, 24, 130);
            }
        }

        /// <summary>Between turns on a two-foe map the arenas make room for both of them.</summary>
        bool Stage => two && phase != "guard";

        V FoeSpot(int i = 0)
        {
            if (foes.Count == 2) return Stage ? new V(i == 0 ? 96 : 392, 118) : new V(i == 0 ? 213 : 267, 30);
            return duet ? new V(240, 44) : new V(62, 128);
        }

        void DoImpact(double dt)
        {
            wait -= dt;
            if (wait > 0) return;
            var fell = foes.Where(f => f.took > 0 && !f.Alive).ToList();
            var alive = foes.Where(f => f.Alive).ToList();
            foreach (var f in fell) { f.gone = 1.2; Burst(FoeSpot(foes.IndexOf(f)), AMBER, 50, 160); }
            if (alive.Count == 0)
            {
                if (level != Rules.FINAL) { Defeat(); return; }
                goodbye = true; special = "FAREWELL";    // one last turn, and none of it hurts
                Speak(new[] { "...OH.", "I REMEMBER THIS PART.", "HERE. TAKE IT. ALL OF IT." });
                return;
            }
            int forms = Rules.BOSSES.TryGetValue(level, out var b) ? b.Length : 0;
            double left = foes.Sum(f => f.hp) / (double)(foes.Sum(f => f.max) + fallen);
            int next = 1 + (forms == 1 ? new[] { 0.5 } : forms == 2 ? new[] { 0.6, 0.25 } : new double[0]).Count(e => left <= e);
            speaker = Pick(alive);
            string alone = fell.Count > 0 ? Words.PAIRS[Rules.MapOf(level).foe].alone : null;
            if (next > form)
            {
                form = next;
                var talk = Words.ROUND_TALK[(Rules.MapOf(level).foe, form)];
                foreach (var p in players) p.me.hp = Min(maxhp, p.me.hp + maxhp / 2);      // a breath before the storm
                snd.Play("dead"); snd.Play("heal");
                shake = opts.shake ? 6 : 0;
                Burst(FoeSpot(foes.IndexOf(speaker)), AMBER, 60, 200);
                Speak(alone == null ? new[] { talk.line } : new[] { talk.line, alone }, talk.title);
                return;
            }
            PickSpecial();
            if (alone != null)
            {
                snd.Play("dead");
                Speak(special == null ? new[] { alone } : new[] { alone, Pick(Words.SAY[level >= Rules.SAD ? "warn_soft" : "warn"]) });
                return;
            }
            Speak(ChooseLines());
        }

        /// <summary>Every third turn or so; bosses do it more.</summary>
        void PickSpecial()
        {
            int every = Rules.BOSSES.ContainsKey(level) ? 2 : 3;
            if (turn % every != every - 1) return;
            var pool = Charts.SPECIALS.Where(s => level >= s.from).Select(s => s.name).ToList();
            var fresh = pool.Where(k => !said.Contains(k)).ToList();
            special = Pick(fresh.Count > 0 ? fresh : pool);
            said.Add(special);
        }

        /// <summary>One to three lines: a reaction, some teasing, and a warning if one is due.</summary>
        List<string> ChooseLines()
        {
            bool soft = level >= Rules.SAD;
            string[] Words_(string k) => Words.SAY[soft ? k + "_soft" : k];
            int count = Pick(new[] { 1, 2, 2, 3 });
            var pools = new List<string[]>();
            double power = players.Max(p => p.me.act.power);
            if (players.Any(p => p.me.act.ate) && power < 0) pools.Add(Words_("ate"));
            else if (power == 1) pools.Add(Words_("strong"));
            else if (power >= 0 && power < 0.55) pools.Add(Words_("weak"));
            if (speaker.hp < speaker.max * 0.3) pools.Add(Words_("losing"));
            else if (sides.Min(p => p.me.hp) < maxhp * 0.3 && !endless) pools.Add(Words_("you_low"));
            if (pools.Count == 2 && Chance(0.5)) pools.Reverse();
            var own = Words.JABS[speaker.n];
            pools.Add(own);
            for (int i = 0; i < 3; i++)
                pools.Add(level == Rules.FINAL ? own : duet && Chance(0.5) ? Words.SAY["duet"] : soft ? Words.SAY["soft"] : Words.SAY[Chance(0.22) ? "cheer" : "tease"]);
            var o = new List<string>();
            foreach (var pool in pools)
            {
                var fresh = pool.Where(q => !said.Contains(q) && !o.Contains(q)).ToList();
                if (fresh.Count > 0) o.Add(Pick(fresh));
            }
            if (special != null) o = o.Take(count - 1).Append(Pick(Words_("warn"))).ToList();
            o = o.Take(count).ToList();
            said.AddRange(o);
            if (said.Count > 40) said.RemoveRange(0, said.Count - 40);
            return o;
        }

        void Speak(IEnumerable<string> words, string heading = null)
        {
            phase = "speech"; lines = words.ToList(); title = heading;
            st = 0; typed = 0; wait = 0;
        }

        void DoSpeech(double dt)
        {
            int n = (int)(st * 45), total = lines.Sum(q => q.Length);
            if (typed < n && n <= total) { typed = n + 1; snd.Play("talk"); }
            if (n < total) return;
            wait += dt;
            if (wait > 3.5) StartTurn();                 // moves on by itself if nobody presses anything
        }

        /// <summary>The foe is beaten. The win counts and is saved right now, whatever is pressed next.</summary>
        void Defeat() { phase = "dying"; wait = 1.6; snd.Play("dead"); if (!duet) KeepWin(); }

        void DoDying(double dt)
        {
            wait -= dt;
            var at = FoeSpot(foes.Count == 2 && foes[1].took > foes[0].took ? 1 : 0);
            if (Chance(0.5)) Burst(at.x + Rnd(-24, 24), at.y + Rnd(-30, 30), Pick(new[] { AMBER, CREAM, TEAL }), 4, 70);
            if (wait <= 0) { if (duet) FinishDuet(); else Finish(); }
        }

        void UpdateSide(Side p, double dt, double now)
        {
            var me = p.me;
            p.hurt = Max(0, p.hurt - dt); p.flash = Max(0, p.flash - dt * 6);
            me.hpShow += (me.hp - me.hpShow) * Min(1, dt * 9);
            if (me.dead || overIn > 0) return;
            bool fired = false;
            while (p.queue.Count > 0 && p.queue[0].t - p.queue[0].travel <= now)
            {
                var a = p.queue[0];
                p.queue.RemoveAt(0);
                p.live.Add(a);
                aimTo = Ang8(a.start);
                fired = true;
            }
            if (fired) p.live = p.live.OrderBy(a => a.t).ToList();         // fast arrows can overtake, so sort by landing time
            var next = p.live.Count > 0 ? p.live[0] : null;
            p.shield.Update(now, dt, next != null && next.need % 2 == 1);
            bool back = false;
            foreach (var a in p.live)
            {
                if (a.state == "hold")                   // a green tail: keep the shield there
                {
                    if (a.kind == "slider" ? !p.shield.On(a.NeedAng(now)) : p.shield.Off(a.need) > Shield.HALF) a.slip += dt;
                    if (a.slip > (a.kind == "slider" ? 0.3 : 0.22)) Struck(p, a);
                    else if (now >= a.t + a.hold - 0.08) Blocked(p, a);      // let go a touch early, so the next arrow can land right as it ends
                    continue;
                }
                if (now < a.t - EARLY) continue;
                // With keys this is an exact match: a corner never covers the two sides next to it.
                double off = p.shield.Off(a.need);
                if (p.shield.Waits(a.need, now, a.t) && (a == next || now >= a.t)) { a.ok = true; a.off = Min(a.off, off); }
                if (now >= a.t && a.ok)
                {
                    a.sharp = p.shield.Before(a.need, a.t) && (p.shield.free ? a.off < Shield.CENTRE : a.t - p.shield.pressed < 0.13);      // keys: on the beat; free: right in the middle
                    if (a.hold > 0) { a.state = "hold"; snd.Play("block"); }
                    else { Blocked(p, a); back |= a.state != "done"; }
                }
                else if (now > a.t + Shield.LATE) Struck(p, a, p.shield.Brushed(a.need, now));
            }
            if (back) p.live = p.live.OrderBy(a => a.t).ToList();          // a bounced arrow lands again later
            p.live.RemoveAll(a => a.state == "done");
            if (me.hp > 0) return;
            me.dead = true;
            p.live.Clear(); p.queue.Clear();
            snd.Play("dead");
            Burst(p.cx, CY, AMBER, 40, 140);
        }

        void Blocked(Side p, Arrow a)
        {
            var me = p.me;
            a.state = "done";
            Tally(a);
            var at = a.kind == "slider" ? Polar(p.cx, CY, a.NeedAng(a.t + a.hold), R_SHIELD) : a.Pos(a.t, p.cx);
            me.maxcombo = Max(me.maxcombo, ++me.combo);
            me.kick = 1; me.lostT = 0;
            if (Rules.CHEERS.TryGetValue(me.combo, out var cheer))
            {
                me.cheer = cheer; me.cheerT = 1.4;
                if (!tutorial) { var (sx, sy, _) = ComboSpot(sides.IndexOf(p)); Burst(sx, sy + 10, AMBER, 26, 120); }
            }
            me.score += (int)((a.sharp ? 100 : 60) * Rules.ComboScore(me.combo) * (a.hold > 0 || Rules.IsRare(a.kind) ? 2 : 1));
            if (a.sharp) { me.perfect++; Say("PERFECT", CY - 48, AMBER, 0.5, p.cx); rings.Add(new Ring { x = p.cx, y = CY, r = R_SHIELD, life = 1 }); }
            else { me.good++; Say("GOOD", CY - 48, CREAM, 0.4, p.cx); }
            snd.Play(a.sharp ? "perfect" : "block");
            Burst(at.x, at.y, A_COL[a.kind].light, a.sharp ? 12 : 7, 100, Ang8(a.dir));
            p.flash = 1;
            if (a.bounces > 0) { a.Bounce(); a.state = "fly"; }
            if (tutorial) { count++; tip = a.sharp ? "GREAT! RIGHT ON THE BEAT." : "BLOCKED!"; }
            if (a.IsFood)
            {
                var food = Rules.FOOD[a.kind];
                if (me.Items < Rules.BAG_SIZE)
                {
                    me.bag[a.kind]++;
                    Save();
                    Say("+1 " + food.name, CY + 40, TEAL, 0.9, p.cx);
                }
                else                                     // no room left: eat it on the spot
                {
                    me.hp = Min(maxhp, me.hp + (food.hp > 0 ? food.hp * (custom != null ? maxhp / Rules.BASE_HP : 1) : maxhp));
                    Say("BAG FULL: ATE " + food.name, CY + 40, TEAL, 0.9, p.cx);
                }
                snd.Play("heal");
                return;
            }
            int heal = (goodbye ? Max(4, maxhp / 8) : 0) + (me.combo % 20 == 0 ? Max(2, maxhp / 20) : 0);
            if (heal == 0 || me.hp >= maxhp && !goodbye) return;
            me.hp = Min(maxhp, me.hp + heal);
            snd.Play("heal");
            Say(custom != null ? "+FLAME" : "+" + heal + " FLAME", CY + 40, TEAL, 0.7, p.cx);
        }

        void Struck(Side p, Arrow a, bool brushed = false)
        {
            // it came past the right side, but was still turning or turned up too late
            string why = !brushed ? "MISS" : p.shield.Off(a.need) <= Shield.HALF ? "TOO LATE! AIM SOONER" : "TOO FAST! HOLD IT THERE";
            var me = p.me;
            a.state = "done";
            if (goodbye || a.IsFood)                     // a missed gift, not a hit
            {
                Say("TOO QUICK", CY - 48, DIM, 0.5, p.cx);
                if (tutorial) tip = Words.OOPS["food"];
                return;
            }
            if (me.safe > 0) { Say("SAFE", CY - 48, TEAL, 0.4, p.cx); return; }      // still blinking from the last hit: this one passes through
            if (!tutorial) me.safe = Rules.SAFE_TIME;
            me.miss++;
            if (me.combo > Rules.COMBO_SHOWS) { me.lost = me.combo; me.lostT = 0.9; }
            me.combo = 0; me.cheerT = 0;
            if (!endless) me.hp = Max(0, me.hp - d.damage);
            p.hurt = 0.35;
            shake = opts.shake ? 4 : 0;
            snd.Play("hurt");
            Burst(p.cx, CY, EMBER, 16, 120);
            Say(why, CY - 48, WARN, brushed ? 0.9 : 0.5, p.cx);
            if (!tutorial) return;
            tip = brushed ? "SO CLOSE! BE THERE JUST BEFORE IT LANDS, AND STAY." : p.shield.free && a.kind == "curved" ? "OOPS! POINT THE SHIELD WHERE IT LANDS."
                : a.kind == "curved" && a.need % 2 == 0 ? "OOPS! THAT ONE ENDED ON A STRAIGHT SIDE."
                : a.need % 2 == 0 && p.shield.face % 2 == 1 && !p.shield.free ? "OOPS! THAT ONE NEEDED A STRAIGHT SHIELD." : Words.OOPS[a.kind];
        }

        // -------------------------------------------------------- after a fight
        static string BestKey(int n) => n.ToString();

        void KeepWin()
        {
            var me = sides[0].me;
            double acc = me.Accuracy, sharp = me.perfect / (double)Max(1, me.total);
            rank = acc >= 99.5 && sharp > 0.5 ? "S" : acc >= 97 ? "A" : acc >= 90 ? "B" : acc >= 80 ? "C" : "D";
            record = !admin && (!best.TryGetValue(BestKey(level), out var old) || me.score > old.score);
            if (record) best[BestKey(level)] = (me.score, rank);
            Reward();
            EndRun(true);
            CheckAdvancements();
            Save();
        }

        void Finish()
        {
            if (level == Rules.FINAL) { Go("ending"); snd.Menu(); return; }
            Go("result");
            snd.Play("win");
        }

        /// <summary>Last flame standing wins; then more HP; then the higher score.</summary>
        void FinishDuet()
        {
            Player a = sides[0].me, b = sides[1].me;
            if (a.dead != b.dead) { winner = a.dead ? 1 : 0; why = "THE OTHER LIGHT WENT OUT"; }
            else if (a.hp != b.hp) { winner = a.hp > b.hp ? 0 : 1; why = "MORE FLAME LEFT AT THE END"; }
            else if (a.score != b.score) { winner = a.score > b.score ? 0 : 1; why = "SAME FLAME, HIGHER SCORE"; }
            else { winner = -1; why = "EXACTLY EVEN. HOW?!"; }
            Go("duel");
            snd.Play("win");
        }

        // -------------------------------------------------------------- update
        public void Update(double dt)
        {
            t += dt; st += dt;
            ToastTick(dt);
            OnlineTick(dt);
            EditTick();
            BeatTick();
            wipe = Max(0, wipe - dt * 3.5);
            slide *= Max(0, 1 - dt * 14);
            if (state == "pause") return;
            Effects(dt);
            if (state == "play") UpdatePlay(dt);
            else if (state == "loading" && snd.Ready) Continue();
            else if (state == "terms" && roll != 0)
            {
                rolled += dt;                            // the longer you hold, the faster it goes
                ScrollTerms(roll * dt * Min(900, 130 + rolled * 260));
            }
            else if (state == "talk")
            {
                int n = (int)(st * 40);
                var (who, words) = Pages()[page];
                if (who != null && n > typed && n <= words.Length) { typed = n + 1; snd.Play("talk"); }
            }
        }
    }
}
