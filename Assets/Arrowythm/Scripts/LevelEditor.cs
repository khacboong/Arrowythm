// CREATE: your own levels, and the editor that builds them.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;
using Arrowythm.Online;

namespace Arrowythm
{
    /// <summary>A level on this computer. It may also be on a server.</summary>
    public class Draft
    {
        public string file, name = "MY LEVEL", about = "", id = "", server = "", beaten = "";      // beaten: the exact version its maker has cleared
        public LevelData d = new LevelData();
        public int suggest = -1;                         // how hard its maker says it is, shown until players vote
        public Obj own;                                  // the Newgrounds song it had, with its beat, while a game song is chosen
        public string Mark => Hash(d.Core());
        public static string Hash(string s) { using (var h = System.Security.Cryptography.SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s))); }
        public bool Beaten => beaten != "" && beaten == Mark;
    }

    public partial class Game
    {
        string DraftDir => Path.Combine(Path.GetDirectoryName(savePath), "levels");
        public List<Draft> drafts;
        Draft work;

        void LoadDrafts()
        {
            drafts = new List<Draft>();
            if (!Directory.Exists(DraftDir)) return;
            foreach (var f in Directory.GetFiles(DraftDir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
                foreach (var file in new[] { f, f + ".bak" })
                    try
                    {
                        var o = (Obj)ServerJson.Read(File.ReadAllText(file));
                        var q = new Draft { file = f, name = LevelData.Clean(o.Str("name"), 24), about = LevelData.Clean(o.Str("about"), 140), id = o.Str("id", ""), server = o.Str("server", ""), beaten = o.Str("beaten", ""), suggest = Max(-1, Min(5, o.Int("suggest", -1))), own = o.Sub("own"), d = LevelData.Read(o.Str("data", "")) };
                        if (q.d.before != null && q.beaten == Draft.Hash(q.d.before)) q.beaten = q.Mark;      // new arrows for old ones, but still the level its maker beat
                        drafts.Add(q);
                        break;
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException || e is InvalidCastException) { }
        }

        void Keep(Draft q)
        {
            try { Directory.CreateDirectory(DraftDir); Files.Write(q.file, ServerJson.Write(new Obj { ["name"] = q.name, ["about"] = q.about, ["id"] = q.id, ["server"] = q.server, ["beaten"] = q.beaten, ["suggest"] = q.suggest, ["own"] = q.own, ["data"] = q.d.Write() })); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Tell("THE LEVEL COULD NOT BE SAVED.", true); UnityEngine.Debug.LogWarning("Could not save the level: " + e.Message); }
        }

        void NewDraft()
        {
            int n = 1;
            while (File.Exists(Path.Combine(DraftDir, "level-" + n.ToString("000") + ".json"))) n++;
            work = new Draft { file = Path.Combine(DraftDir, "level-" + n.ToString("000") + ".json"), name = "LEVEL " + n };
            UseTune("battle");
            drafts.Add(work);
            Keep(work);
            Go("draft"); note = "";
        }

        void UseTune(string tune)
        {
            if (work.d.tune == "") work.own = new Obj { ["song"] = (double)work.d.song, ["sha"] = work.d.sha, ["name"] = work.d.songName, ["by"] = work.d.artist, ["bpm"] = work.d.bpm, ["offset"] = work.d.offset };
            var m = Sound.BeatMapOf(tune);
            work.d.tune = tune; work.d.song = 0; work.d.sha = ""; work.d.file = null; work.d.songName = work.d.artist = "";
            if (m != null) { work.d.bpm = m.bpm; work.d.offset = m.offset; }
        }

        // --------------------------------------------------------------- menus
        List<Row> CreateRows()
        {
            var r = new List<Row>();
            switch (state)
            {
                case "mine":
                    r.Add(Do("NEW LEVEL", NewDraft));
                    foreach (var q in drafts) r.Add(Do(q.name, () => { work = q; Go("draft"); sel = 1; note = ""; }));
                    break;
                case "draft":
                    bool same = work.id != "" && work.server == net.Now.address;
                    r.Add(Do("EDIT", OpenEditor, "", BLUE, "create"));
                    r.Add(Do("PLAY", TryDraft, "", GREEN, "play"));
                    r.Add(Do(same ? "UPDATE" : "PUBLISH", Publish, "", (52, 150, 150), "up"));
                    r.Add(Do("SETTINGS", () => OpenSetup("draft"), "", SLATE, "options"));
                    r.Add(Do("NAME", () => OpenForm("NAME AND ABOUT", "draft", "SAVE", b => { work.name = b.Str("name") == "" ? work.name : LevelData.Clean(b.Str("name"), 24); work.about = b.Str("about"); Keep(work); CloseForm(); Tell("SAVED."); }, new Box("name", "NAME", 24) { text = work.name }, new Box("about", "WHAT IT IS ABOUT", 140) { text = work.about }), "", GOLD, "pencil"));
                    r.Add(Do("SONG", () => { Go("pick"); note = ""; }, "", VIOLET, "note"));
                    if (work.id != "") r.Add(Do("TAKE DOWN", TakeDown, "", AMBER, "down"));
                    r.Add(Do("DELETE", () => Sure(work.id != "" ? "DELETE " + work.name + " FROM THIS COMPUTER? YOU CANNOT EDIT IT ANY MORE, BUT THE PUBLISHED ONE STAYS ONLINE. TO REMOVE THAT ONE, USE TAKE DOWN FIRST." : "DELETE " + work.name + " FOR GOOD? IT IS ONLY ON THIS COMPUTER.", () => { try { File.Delete(work.file); File.Delete(work.file + ".bak"); } catch (IOException) { } drafts.Remove(work); Go("mine"); Tell("DELETED."); }), "", RUST, "bin"));
                    if (work.id != "") r.Add(Do("VIEW PUBLISHED VERSION", () => ViewOnline(work), "", TEAL_D, "globe"));
                    break;
                case "pick": return PickRows();
                case "song": return SongRows();
                case "getsong":
                    r.Add(Do("OPEN ITS PAGE", () => { onOpen("https://www.newgrounds.com/audio/listen/" + wanted.song); Tell("LOOK IN YOUR BROWSER."); }, "", AMBER));
                    r.Add(Do("I HAVE IT", () => { if (snd.HasSong(wanted, true)) { note = ""; wantedThen(); } else Tell("I CAN'T FIND IT. ITS NAME MUST START WITH " + wanted.song + ".", true); }));
                    r.Add(Do("BACK", () => Go(wantedExit)));
                    break;
            }
            return r;
        }

        void SongForm()
        {
            // a game song's beat says nothing about this one, so it is never filled in here
            var q = work;
            var o = q.d.tune == "" ? new Obj { ["song"] = (double)q.d.song, ["name"] = q.d.songName, ["by"] = q.d.artist, ["bpm"] = q.d.bpm, ["offset"] = q.d.offset } : q.own;
            if (o != null && o.Int("song") == 0) o = null;
            int was = o == null ? 0 : o.Int("song");
            OpenForm("A SONG FROM NEWGROUNDS", "pick", "USE IT", b =>
            {
                if (!int.TryParse(b.Str("song"), out int id) || id < 1 || id > 99999999) { Tell("THE SONG NUMBER IS AT THE END OF ITS WEB ADDRESS.", true); return; }
                var d = q.d;
                bool same = o != null && id == was;      // another song never gets this one's beat
                d.tune = ""; d.song = id; d.sha = ""; d.file = null; d.songName = LevelData.Clean(b.Str("title"), 40); d.artist = LevelData.Clean(b.Str("artist"), 30);
                d.bpm = same ? o.Num("bpm") : 120; d.offset = same ? o.Num("offset") : 0;
                q.own = null;
                bool have = snd.HasSong(d, true);
                if (d.songName == "") d.songName = have ? snd.TitleOf(id) : "SONG " + id;
                Keep(q);
                Go("draft");
                void Say() { if (same) Tell("SONG: " + d.songName); else OpenBeat("draft", true); }
                if (have) Say(); else NeedSong(d, "draft", () => { if (d.songName == "SONG " + id) d.songName = snd.TitleOf(id); Keep(q); Go("draft"); Say(); });
            }, new Box("song", "SONG NUMBER, FROM NEWGROUNDS.COM/AUDIO/LISTEN/...", 8) { text = was > 0 ? was.ToString() : "" }, new Box("title", "TITLE  (EMPTY: TAKEN FROM THE FILE)", 40) { text = o == null ? "" : o.Str("name", ""), spare = true },
                new Box("artist", "ARTIST", 30) { text = o == null ? "" : o.Str("by", ""), spare = true });
        }

        static bool Number(string s, double lo, double hi, out double v) => double.TryParse(s, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out v) && v >= lo && v <= hi;
        static string Tidy2(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

        void TryDraft()
        {
            if (!work.d.Played.Any()) { Tell("PUT SOME ARROWS IN FIRST.", true); return; }
            var q = work;
            string mark = q.Mark;
            PlayCustom(q.d, null, q.name, playerName, "draft", 0, won => { if (won) { q.beaten = mark; Keep(q); Tell("YOU BEAT IT! NOW IT CAN BE PUBLISHED."); } });
        }

        void Publish()
        {
            if (work.d.Played.Count() < 10) { Tell("A LEVEL NEEDS AT LEAST 10 ARROWS.", true); return; }
            if (!work.Beaten) { Tell("BEAT IT YOURSELF FIRST, SO EVERYONE KNOWS IT CAN BE DONE.", true); return; }
            if (!net.Now.SignedIn) { Tell("SIGN IN TO A SERVER FIRST. SEE SERVERS ON THE START MENU.", true); return; }
            if (work.d.sha != "" && !net.Now.songs) { Tell("THIS SERVER DOES NOT KEEP SONGS. PUBLISH ON ANOTHER ONE, OR USE A GAME SONG.", true); return; }
            Go("publish"); note = "";
        }

        /// <summary>The level as everybody else sees it on the server.</summary>
        void ViewOnline(Draft q)
        {
            if (q.server != net.Now.address)
            {
                var home = net.servers.Find(s => s.address == q.server);
                Tell("IT IS ONLINE ON " + (home == null ? "ANOTHER SERVER" : home.name) + ". PICK THAT ONE UNDER SERVERS FIRST.", true);
                return;
            }
            Ask("GET", "/v1/levels/" + q.id, null, o => { Leaving("level"); page_ = o; Go("level"); }, (code, words) =>
            {
                if (code == "no_level") { Offline(q.id); Tell("IT IS NOT ONLINE ANY MORE. YOUR LEVEL IS STILL HERE."); } else Tell(words, true);
            });
        }

        /// <summary>Removes the published copy only. The level on this computer stays, ready to be published again.</summary>
        void TakeDown()
        {
            var q = work;
            if (q.server != net.Now.address)
            {
                var home = net.servers.Find(s => s.address == q.server);
                Tell("IT IS ONLINE ON " + (home == null ? "ANOTHER SERVER" : home.name) + ". PICK THAT ONE UNDER SERVERS FIRST.", true);
                return;
            }
            if (!net.Now.SignedIn) { Tell("SIGN IN TO " + net.Now.name + " FIRST. SEE SERVERS ON THE START MENU.", true); return; }
            Sure(DownWords(q.name) + " YOUR OWN LEVEL STAYS HERE.", () => Ask("POST", "/v1/levels/" + q.id + "/delete", new Obj(), o => { Offline(q.id); Tell("TAKEN DOWN. YOUR LEVEL IS STILL HERE."); }, (code, words) =>
            {
                if (code == "no_level") { Offline(q.id); Tell("IT WAS NOT ONLINE ANY MORE. YOUR LEVEL IS STILL HERE."); } else Tell(words, true);
            }));
        }

        static string DownWords(string name) => "TAKE DOWN " + name + "? THE ONLINE LEVEL IS GONE FOR GOOD, WITH ITS LIKES, COMMENTS AND LEADERBOARD.";

        /// <summary>The level with this number has left the server, so its maker's copy is a private one again.</summary>
        void Offline(string id)
        {
            if (drafts == null) LoadDrafts();
            foreach (var q in drafts.Where(q => q.id == id && q.server == net.Now.address)) { q.id = q.server = ""; Keep(q); }
        }

        static string Online(Draft q) => "ONLINE! ITS NUMBER IS " + q.id.ToUpperInvariant() + ".";

        /// <summary>then: what follows once it is online, if anything.</summary>
        void PostLevel(Draft q, Action<Draft, Obj> then = null)
        {
            bool same = q.id != "" && q.server == net.Now.address;
            if (state != "draft") Go("draft");
            Ask("POST", "/v1/levels", new Obj { ["id"] = same ? q.id : "", ["name"] = q.name, ["about"] = q.about, ["data"] = q.d.Send(), ["suggest"] = q.suggest }, o =>
            {
                q.id = o.Str("id", ""); q.server = net.Now.address; Keep(q);
                Tell(same ? "UPDATED!" : Online(q));
                then?.Invoke(q, o);
            }, (code, words) =>
            {
                if (same && code == "not_allowed") { q.id = ""; Keep(q); words = "IT IS NOT ONLINE ANY MORE. PUBLISH IT AGAIN."; }
                Tell(words, true);
            });
        }

        static string Clock(double sec) => (int)sec / 60 + ":" + ((int)sec % 60).ToString("00");

        // -------------------------------------------------------------- editor
        static readonly int[] LANES = { UP, 7, RIGHT, 1, DOWN, 3, LEFT, 5 }, SNAPS = { 48, 24, 16, 12, 8, 6 };
        const int TX = 82, TY = 28, TW = 244, LH = 14, PX_BEAT = 60;
        int cur, look, laneAt, kindAt, snapAt = 1;       // the cursor, the left edge of the view, and what is chosen
        bool rolling;                                    // the song is playing in the editor
        List<Arrow> flying = new List<Arrow>();
        readonly Stack<(List<Note> notes, List<Trigger> duals)> undo = new Stack<(List<Note>, List<Trigger>)>();
        readonly List<double> taps = new List<double>();
        int Snap => SNAPS[snapAt];

        void OpenEditor()
        {
            if (!snd.HasSong(work.d)) { NeedSong(work.d, "draft", OpenEditor); return; }
            cur = look = 0; who = 0; chosen.Clear(); trig = false; undo.Clear(); taps.Clear(); rolling = false;
            Go("edit"); note = "";
            snd.StopMusic(); snd.playing = null;
        }
        void ReturnToEditor() { rolling = false; }

        void StopRoll() { if (!rolling) return; rolling = false; waiting = null; snd.StopMusic(); snd.playing = null; cur = (int)Round(cur / (double)Snap) * Snap; }

        int editSpeed = 100;                             // how fast PLAY goes in here, in percent; never kept in the level
        double rollSpeed = 1;                            // the same for the song that is playing now
        /// <summary>Where the editor's song is, in the level's own seconds, however slowly it plays.</summary>
        double RollNow() => Now() * rollSpeed;

        void Roll()
        {
            if (rolling) { StopRoll(); return; }
            double from = work.d.Time(cur);
            rollSpeed = editSpeed / 100.0;
            snd.LoadLevel(work.d, rollSpeed);
            waiting = () =>
            {
                if (snd.failed) { Tell("THAT SONG FILE WOULD NOT OPEN.", true); return true; }
                rolling = true; taps.Clear();
                var pace = Pace(work.d);
                flying = work.d.Played.Where(n => work.d.Time(n.at) >= from - 0.01).Select(n => ArrowOf(work.d, n, pace)).OrderBy(a => a.t).ToList();
                snd.Begin(0.05, snd.song.length > 999, from / rollSpeed);
                return true;
            };
        }

        void EditTick()
        {
            if (state != "edit") return;
            EdgeScroll();
            if (waiting != null && snd.Ready) Continue();
            if (!rolling) return;
            double now = RollNow(), last = Max(work.d.End + 4, work.d.Time(cur));
            cur = Max(0, (int)work.d.At(now));
            foreach (var a in flying)
                if (a.state == "fly" && now >= a.t) { snd.Play("block"); if (a.bounces > 0) a.Bounce(); else a.state = a.hold > 0 ? "hold" : "done"; }
                else if (a.state == "hold" && now >= a.t + a.hold) a.state = "done";
            flying.RemoveAll(a => a.state == "done");
            if (now > LevelData.LONGEST || snd.song.length < 999 && now > snd.song.length * rollSpeed) StopRoll();
        }

        (int at, int side)? tuned;                       // the arrow whose slider is showing
        static string PaceWord(string kind) => kind == "green" ? "TAIL" : kind == "blue" ? "WAIT" : kind == "slider" ? "SLIDE SPEED" : kind == "double" ? "BOUNCE SPEED" : "SPEED";

        /// <summary>A slider for an arrow with its own timing. It shows while the mouse is on the arrow, or on the slider itself.</summary>
        void DrawPace(Surf s)
        {
            const int w = 200, h = 27;
            (int x, int y) Spot((int at, int side) q)
            {
                int lane = Array.IndexOf(LANES, q.side), x = TX + (int)((q.at - look) * PX_BEAT / (double)LevelData.BEAT);
                return (Max(8, Min(TX + TW - w, x - w / 2)), lane < 4 ? TY + lane * LH + LH - 1 : TY + lane * LH - h);
            }
            if (rolling || reaching) { tuned = null; return; }
            var l = work.d.notes;
            if (dragging == null)
            {
                bool stay = tuned != null && Spot(tuned.Value) is var p && Over(p.x, p.y - 1, w, h + 2);
                if (!stay)
                {
                    int under = NoteUnder();
                    tuned = under >= 0 && chosen.Count < 2 && LevelData.PACED.Contains(LevelData.KINDS[l[under].kind]) ? (l[under].at, Aim(l[under])) : ((int, int)?)null;
                }
            }
            if (tuned == null) return;
            var (at, side) = tuned.Value;
            int i = l.FindIndex(n => n.at == at && Aim(n) == side && n.who == who);
            if (i < 0) { tuned = null; return; }
            var (x0, y0) = Spot(tuned.Value);
            string kind = LevelData.KINDS[l[i].kind];
            Panel(s, x0, y0, w, h, AMBER);
            Text(s, PaceWord(kind), x0 + 8, y0 + 5, CREAM); Text(s, (l[i].Pace / 100.0).ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture) + "X", x0 + w - 8, y0 + 5, AMBER, 1, 'r');
            int left = x0 + 10, wide = w - 20;
            double part = 0.5 + Log(l[i].Pace / 100.0) / Log(LevelData.WILDEST / 100.0) / 2;      // 1x sits in the middle, a quarter and four times at the ends
            s.Fill(INK, left - 1, y0 + 17, wide + 2, 5); s.Fill((84, 72, 140), left, y0 + 18, wide, 3); s.Fill(AMBER, left, y0 + 18, wide * part, 3); foreach (int q in new[] { 0, 1, 2, 3, 4 }) s.Fill(q == 2 ? CREAM : (150, 140, 200), left + (wide - 1) * q / 4, y0 + 16, 1, 7);
            int knob = left + (int)(wide * part);
            s.Circle(INK, knob, y0 + 19, 5); s.Circle(dragging != null ? CREAM : AMBER, knob, y0 + 19, 4);
            Hot(x0, y0, w, h, () =>
            {
                Remember();
                void Follow()
                {
                    int j = work.d.notes.FindIndex(n => n.at == at && Aim(n) == side && n.who == who);
                    if (j < 0) return;
                    double raw = 100 * Pow(LevelData.WILDEST / 100.0, 2 * Clamp01((mx - left) / wide) - 1), step = raw < 195 ? 5 : raw < 295 ? 10 : 20;
                    int to = (int)(Round(raw / step) * step);
                    var n = work.d.notes[j];
                    if (n.Pace == to) return;
                    n.pace = to; work.d.notes[j] = n;
                    snd.Play("move");
                }
                Follow();
                dragging = Follow;
            });
        }

        /// <summary>The bar under the lanes: the song and the arrows play slower in here, to place arrows finely. TEST always runs at full speed.</summary>
        void DrawEditSpeed(Surf s)
        {
            const int x = 8, y = 153, w = 72, h = 11;
            bool on = dragging == null && Over(x, y, w, h);
            Round(s, INK, x - 1, y - 1, w + 2, h + 2); Round(s, (52, 46, 92), x, y, w, h);
            Round(s, editSpeed < 100 ? RUST : SLATE, x, y, Max(8, (int)(w * (editSpeed - 25) / 75.0)), h);
            Text(s, "SPEED " + editSpeed + "%", x + w / 2, y + 3, on ? AMBER : CREAM, 1, 'c');
            Hot(x, y, w, h, () =>
            {
                bool again = rolling;
                StopRoll();
                void Follow() { int to = 25 + (int)Round(Clamp01((mx - x - 3) / (w - 6)) * 15) * 5; if (to == editSpeed) return; editSpeed = to; snd.Play("move"); }
                Follow();
                dragging = Follow;
                afterDrag = again ? Roll : (Action)null;
            });
        }

        void MoveCursor(int steps) { StopRoll(); cur = Max(0, (cur / Snap + steps) * Snap); }

        void TestFrom(bool here)
        {
            StopRoll();
            if (!work.d.Played.Any()) { Tell("PUT SOME ARROWS IN FIRST.", true); return; }
            Keep(work);
            var q = work;
            string mark = q.Mark;
            PlayCustom(q.d, null, q.name, playerName, "edit", here ? work.d.Time(cur) : 0, won => { if (won) { q.beaten = mark; Keep(q); Tell("YOU BEAT IT! NOW IT CAN BE PUBLISHED."); } });
        }


        void KeyEdit(Key k)
        {
            if (k == Key.Esc || k == Key.X) { dragging = null; afterDrag = null; reaching = false; StopRoll(); Keep(work); snd.Play("back"); Go("draft"); note = ""; return; }
            if (dragging != null) return;
            int d = Way(k);
            if (d == LEFT || d == RIGHT) { MoveCursor(d == RIGHT ? 1 : -1); return; }
            if (d >= 0) { laneAt = Mod(laneAt + (d == DOWN ? 1 : -1), 8); return; }
            switch (k)
            {
                case Key.Space: Roll(); break;
                case Key.Z: case Key.Enter: { int at = (int)Round(cur / (double)Snap) * Snap; if (trig) PlaceTrigger(at); else Place(at, LANES[laneAt]); break; }
                case Key.Erase: Erase(); break;
                case Key.Tab: { int i = trig ? 0 : Array.IndexOf(LevelData.USED, kindAt) + 1; trig = i == LevelData.USED.Length; if (!trig) kindAt = LevelData.USED[i]; } shownAt = t; snd.Play("move"); break;
                case Key.N: snapAt = (snapAt + 1) % SNAPS.Length; snd.Play("move"); break;
                case Key.M: StopRoll(); OpenBeat("edit"); break;
                case Key.I: TestFrom(false); break;
            }
        }

        static readonly string[] SIDES = { "UP", "UP-RIGHT", "RIGHT", "DOWN-RIGHT", "DOWN", "DOWN-LEFT", "LEFT", "UP-LEFT" };
        static readonly string[] STRAIGHT = { "...#...", "..###..", ".#####.", "#######", "..###..", "..###..", "..###.." }, SLANTED = { "..#####", "...####", "...####", "..#####", ".###..#", "###....", ".#....." };
        /// <summary>Two drawings, each turned by quarters, so all eight are the same size and sit in the same place.</summary>
        static void LaneIcon(Surf s, int x0, int y0, int lane, Col col)
        {
            var art = lane % 2 == 0 ? STRAIGHT : SLANTED;
            for (int v = 0; v < 7; v++) for (int u = 0; u < 7; u++)
            {
                if (art[v][u] != '#') continue;
                int x = u, y = v;
                for (int k = 0; k < lane / 2; k++) (x, y) = (6 - y, x);
                s.Fill(col, x0 + x, y0 + y, 1, 1);
            }
        }

        void DrawEdit(Surf s)
        {
            Backdrop(s, 2); Shade(s, 0.65);
            var d = work.d;
            double ppt = PX_BEAT / (double)LevelData.BEAT;    // pixels a tick
            int wide = (int)(TW / ppt);
            if (rolling) look = Max(0, cur - wide / 4);
            else if (!reaching && (cur < look + 12 || cur > look + wide - 24)) look = Max(0, cur - wide / 4);
            var (from, to) = DualPart();                     // where the second player's arrows can go, while they are being edited
            Text(s, who == 0 ? work.name : "PLAYER 2", 28, 7, who == 0 ? AMBER : P_COL[1]);
            Text(s, Clock(d.Time(cur)) + "   BEAT " + (cur / LevelData.BEAT + 1) + "   " + Tidy2(Round(d.bpm * d.Rate * 100) / 100) + " BPM   " + d.notes.Count(n => who == 0 || n.who == 1) + " ARROWS", 326, 7, DIM, 1, 'r');

            // eight lanes, one for each side to aim the shield at
            s.Fill(INK, 8, TY - 9, TX + TW - 6, LH * 8 + 22);
            Text(s, "AIM", 20, TY - 8, FADED);
            for (int i = 0; i < 8; i++)
            {
                s.Fill(who == 0 ? i % 2 == 0 ? (34, 28, 66) : (24, 20, 46) : i % 2 == 0 ? (28, 48, 66) : (20, 36, 50), TX, TY + i * LH, TW, LH - 1);
                LaneIcon(s, 10, TY + i * LH + 3, i, i == laneAt ? AMBER : CREAM);
                Text(s, SIDES[i], 20, TY + i * LH + 3, i == laneAt ? AMBER : DIM);
            }
            if (who == 1)                                // only its own part can be changed
            {
                int a = (int)Max(0, Min(TW, (from - look) * ppt)), b = (int)Max(0, Min(TW, (to - (long)look) * ppt));
                s.Fill((10, 8, 18), TX, TY, a, LH * 8 - 1); s.Fill((10, 8, 18), TX + b, TY, TW - b, LH * 8 - 1);
            }
            for (int q = look / Snap * Snap; q < look + wide; q += Snap)
            {
                if (q < look) continue;
                int x = TX + (int)((q - look) * ppt);
                bool beatLine = q % LevelData.BEAT == 0, bar = q % (LevelData.BEAT * 4) == 0;
                s.Fill(bar ? (150, 140, 200) : beatLine ? (96, 88, 140) : (56, 48, 92), x, TY, 1, LH * 8 - 1);
                if (beatLine) Text(s, (q / LevelData.BEAT + 1).ToString(), x + 1, TY - 8, bar ? CREAM : FADED);
            }
            if (!rolling && dragging == null && tool != "box" && Over(TX, TY, TW, LH * 8))
            {
                int hx = TX + (int)((Pointed() - look) * ppt), hy = TY + Min(7, (int)(my - TY) / LH) * LH;
                s.Fill((90, 78, 140), hx - 6, hy, 13, LH - 1);
            }
            if (!rolling) { int cx = TX + (int)((cur - look) * ppt); s.Fill(AMBER, cx - 7, TY + laneAt * LH - 1, 15, 1); s.Fill(AMBER, cx - 7, TY + laneAt * LH + LH - 1, 15, 1); s.Fill(AMBER, cx - 7, TY + laneAt * LH, 1, LH); s.Fill(AMBER, cx + 7, TY + laneAt * LH, 1, LH); }
            foreach (var n in d.notes.OrderBy(n => n.who == who))
            {
                if (n.at < look || n.at > look + wide - 4) continue;
                int mid = TX + (int)((n.at - look) * ppt), row = TY + Array.IndexOf(LANES, Aim(n)) * LH;
                if (n.who != who) { Col ghost = d.Stray(n) ? RUST : Mix(INK, P_COL[n.who], 0.45); s.Fill(ghost, mid - 3, row + 4, 7, 5); continue; }      // the other player's: only a mark
                // it points at the side to aim at, like its lane, with its middle on the beat
                double way = Ang8(Aim(n));
                if (chosen.Contains((n.at, Aim(n), n.who))) { s.Fill((120, 92, 30), mid - 8, row, 17, LH - 1); Frame(s, mid - 8, row, 17, LH - 1, CREAM); }
                Art.DrawArrow(s, TX + (n.at - look) * ppt + 0.5 + Cos(way) * 5, row + 6 + Sin(way) * 5, way, LevelData.KINDS[n.kind], 0.62);
            }
            DrawTriggers(s, ppt, wide);
            s.Fill(rolling ? CREAM : AMBER, TX + (int)((cur - look) * ppt), TY - 2, 1, LH * 8 + 2);
            Hot(TX, TY, TW, LH * 8 + 12, Press);
            string holds = null;
            int held = 100;
            DrawPace(s);
            DrawTriggerBox(s, ppt);
            DrawBox(s, ppt);
            if (tuned != null) { var n = d.notes.Find(q => q.at == tuned.Value.at && Aim(q) == tuned.Value.side && q.who == who); holds = LevelData.KINDS[n.kind]; held = n.Pace; }
            // how far through the song
            double all = Max(8, Max(d.End, d.Time(cur)) + 4);
            s.Fill(DARK, TX, TY + LH * 8 + 15, TW, 5); s.Fill(TEAL, TX, TY + LH * 8 + 15, TW * Clamp01(d.Time(cur) / all), 5);
            Hot(TX, TY + LH * 8 + 13, TW, 9, () => { StopRoll(); cur = Max(0, (int)Round(d.At((mx - TX) / TW * all) / Snap) * Snap); });

            DrawEditSpeed(s);

            // what it will look like
            Panel(s, 334, 4, 140, 144, who == 0 ? TEAL : P_COL[1]);
            if (!rolling && trig && tuned == null) DrawTwo(s, 404, 76);
            else if (!rolling) DrawSample(s, holds ?? LevelData.KINDS[kindAt], 404, 76, held, tuned != null ? tuned.Value.side : LANES[Over(TX, TY, TW, LH * 8) ? Min(7, (int)(my - TY) / LH) : laneAt]);
            else
            {
                double now = RollNow();
                s.Circle(Mix(INK, TEAL, 0.3), 404, 76, 66, 1);
                Art.Hero(s, 404, 76, t);
                var first = flying.FirstOrDefault(a => a.lane == who);
                if (first != null) sampleAng += AngleTo(first.NeedAng(now), sampleAng) * 0.35;
                Art.Shield(s, 404, 76, sampleAng);
                foreach (var a in flying.Where(a => a.lane == who)) { if (a.t - a.travel > now) { if (a.t - 4 > now) break; continue; } DrawMini(s, a, now, 404, 76); }
            }
            string kind = holds ?? LevelData.KINDS[kindAt];
            DrawTools(s);

            // every arrow
            foreach (var (i, place) in Each(LevelData.USED))
            {
                int x = TileAt(i), y = 166;
                bool on = place == kindAt && !trig;
                Hot(x, y, 45, 48, () => { kindAt = place; trig = false; shownAt = t; snd.Play("move"); });
                Slot(s, x, y, on);
                Art.DrawArrow(s, x + 30, y + 18, 0, LevelData.KINDS[place], 1);
                Text(s, ArrowBook.OF[LevelData.KINDS[place]].name, x + 22, y + 34, on ? AMBER : CREAM, 1, 'c');
            }
            {
                int x = TileAt(LevelData.USED.Length), y = 166;
                Hot(x, y, 45, 48, () => { trig = true; shownAt = t; snd.Play("move"); });
                Slot(s, x, y, trig);
                foreach (int i in new[] { 0, 1 }) { s.Circle(P_COL[i], x + 14 + i * 17, y + 17, 8, 2); s.Circle(AMBER, x + 14 + i * 17, y + 17, 3); }
                Text(s, "DUAL", x + 22, y + 34, trig ? AMBER : CREAM, 1, 'c');
            }
            var buttons = new (string word, Action act, Col col)[]
            {
                (rolling ? "STOP" : "PLAY", Roll, TEAL_D), ("TEST", () => TestFrom(false), (52, 120, 50)), ("TEST HERE", () => TestFrom(true), (52, 120, 50)), ("GRID 1/" + LevelData.BEAT / Snap, () => { snapAt = (snapAt + 1) % SNAPS.Length; snd.Play("move"); }, (84, 72, 140)),
                ("SONG BPM", () => { StopRoll(); OpenBeat("edit"); }, (140, 84, 40)), ("UNDO", Undo, (96, 60, 80)), ("SETTINGS", () => { StopRoll(); OpenSetup("edit"); }, (70, 100, 170)), ("DONE", () => KeyEdit(Key.Esc), (96, 60, 80)),
            };
            for (int i = 0; i < buttons.Length; i++)
            {
                int x = 13 + i * 57;
                Hot(x, 217, 55, 20, buttons[i].act);
                Round(s, INK, x - 1, 217, 57, 21); Round(s, Over(x, 217, 55, 20) ? Mix(buttons[i].col, CREAM, 0.35) : buttons[i].col, x, 218, 55, 18);
                Text(s, buttons[i].word, x + 28, 223, CREAM, 1, 'c');
            }
            if (opts.music == 0)                         // a silent song looks like a broken one
            {
                Hot(100, 237, 280, 16, () => { opts.music = 7; snd.Volume(); Save(); Tell("MUSIC IS ON AGAIN."); });
                Wide(s, 100, 237, 280, 15, RUST, Over(100, 237, 280, 16), "MUSIC VOLUME IS 0. CLICK HERE TO TURN IT ON");
            }
            else if (note != "") DrawNote(s, 242);
            else Text(s, EditAdvice(ArrowBook.OF[kind].about), 240, 243, CREAM, 1, 'c');
            Text(s, ToolTip_, 240, 257, DIM, 1, 'c');
        }

        /// <summary>The grid line nearest to the mouse.</summary>
        int Pointed() => Max(0, (int)Round((look + (mx - TX) * LevelData.BEAT / PX_BEAT) / Snap) * Snap);
    }
}
