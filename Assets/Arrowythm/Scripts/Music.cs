// Your own songs: picking a file on this computer, the server's music browser, listening, and uploading.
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
    public partial class Game
    {
        /// <summary>A song file on its way into a level or onto a server.</summary>
        class Track { public string path, sha = "", type = "", title = "", artist = ""; public long bytes; public int song; }

        string MySongDir => Path.Combine(Path.GetDirectoryName(savePath), "my-songs");
        /// <summary>The game's own copy of a song, or null. Picked files are kept for good; downloaded ones make room for each other.</summary>
        string KeptSong(string sha) => !IsSong(sha) ? null : new[] { MySongDir, SongDir }.SelectMany(d => SONG_TYPES.Select(x => Path.Combine(d, sha + "." + x))).FirstOrDefault(File.Exists);

        // --------------------------------------------------- where a song is from
        List<Row> PickRows()
        {
            var r = new List<Row>();
            var q = work;
            if (q.d.tune == "") r.Add(Do("SONG SETTINGS", () => OpenBeat("draft"), "BPM, FIRST BEAT, TITLE", GOLD));
            void Change(Action to) { if (q.d.tune == "") Sure("SWAP " + Brief(q.d.songName, 24) + " FOR A GAME SONG? THE BEAT CHANGES TOO.", to); else to(); }
            r.Add(Do("GAME SONG", () => Change(() => { UseTune(q.d.tune == "battle" ? "lament" : "battle"); Keep(q); Go("draft"); Tell("SONG: " + Rules.TUNES[q.d.tune]); }), "BUILT IN", VIOLET));
            r.Add(Do("UPLOAD MY OWN SONG", () => OpenFiles("pick", UseTrack), "BROWSE FOR MP3, OGG, WAV", BLUE));
            r.Add(Do("MUSIC BROWSER", () => OpenMusic(q), "SONGS PLAYERS UPLOADED", TEAL_D));
            r.Add(Do("NEWGROUNDS", SongForm, "BY ITS NUMBER", (214, 122, 60)));
            if (q.d.tune != "" && q.own != null && (q.own.Int("song") > 0 || IsSong(q.own.Str("sha", ""))))
                r.Add(Do("BACK TO " + Brief(LevelData.Clean(q.own.Str("name"), 40), 24), () =>
                {
                    var d = q.d;
                    d.tune = ""; d.song = q.own.Int("song"); d.sha = d.song > 0 ? "" : q.own.Str("sha", ""); d.file = null; d.songName = LevelData.Clean(q.own.Str("name"), 40); d.artist = LevelData.Clean(q.own.Str("by"), 30);
                    d.bpm = Max(30, Min(400, q.own.Num("bpm"))); d.offset = Max(0, Min(60, q.own.Num("offset")));
                    q.own = null; Keep(q); Go("draft"); Tell("SONG: " + d.songName);
                }, "WITH ITS BEAT", GOLD));
            return r;
        }

        static string Brief(string s, int max) => s.Length > max ? s.Substring(0, max - 1) + "." : s;

        void DrawPick(Surf s, List<Row> rows)
        {
            Heading(s, "CHOOSE A SONG", 240, 12);
            Text(s, "NOW: " + (work.d.tune != "" ? Rules.TUNES[work.d.tune] : work.d.songName), 240, 38, TEAL, 1, 'c');
            Panel(s, 60, 56, 360, 18 + rows.Count * 28, AMBER);
            DrawRows(s, rows, 72, 66, 336, 28);
            DrawNote(s);
        }

        // ------------------------------------------------- a file on this computer
        class Entry { public string path, name; public bool dir; public long bytes; }
        List<Entry> files = new List<Entry>();
        string filesDir = "", filesBack = "pick";
        Action<Track> filesDo;

        static (string word, string path)[] Places()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new[] { ("DOWNLOADS", Path.Combine(home, "Downloads")), ("MUSIC", Path.Combine(home, "Music")), ("DESKTOP", Path.Combine(home, "Desktop")), ("HOME", home) };
        }

        void OpenFiles(string back, Action<Track> then)
        {
            filesBack = back; filesDo = then;
            Go("files"); note = "";
            if (filesDir == "" || !Directory.Exists(filesDir)) filesDir = Places().Select(p => p.path).FirstOrDefault(Directory.Exists) ?? "/";
            List(filesDir);
        }

        /// <summary>Folders first, then songs, newest first, so a song that was just saved is on top.</summary>
        void List(string dir)
        {
            try
            {
                var at = new DirectoryInfo(dir);
                var l = new List<Entry>();
                if (at.Parent != null) l.Add(new Entry { path = at.Parent.FullName, name = "BACK UP TO " + (at.Parent.Name == "" ? "THE TOP" : at.Parent.Name), dir = true });
                var songs = at.GetFiles().Where(f => !f.Name.StartsWith(".") && SONG_TYPES.Contains(TypeOf(f.Name))).OrderByDescending(f => f.LastWriteTimeUtc).Take(2000).Select(f => new Entry { path = f.FullName, name = f.Name, bytes = f.Length });
                l.AddRange(songs);
                l.AddRange(at.GetDirectories().Where(d => !d.Name.StartsWith(".") && (d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).Take(1000).Select(d => new Entry { path = d.FullName, name = d.Name, dir = true }));
                files = l; filesDir = dir; sel = l.Count > 1 && !l[1].dir ? 1 : 0; note = "";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException) { Tell("THAT FOLDER COULD NOT BE OPENED.", true); }
        }

        /// <summary>The computer's own window for picking a file. Null where there is none.</summary>
        public Func<Action<Action>, string> askFile = MacPicker.Can ? MacPicker.Ask : (Func<Action<Action>, string>)null;
        bool picking;                                    // that window is open
        Action stopPicking;
        List<(string word, Col col, Action go)> FileButtons()
        {
            var l = new List<(string, Col, Action)>();
            if (askFile != null) l.Add(("BROWSE THIS MAC...", GREEN, AskFile));
            l.Add(("SONGS ON THE SERVER", TEAL_D, () => { if (filesBack == "songs") { Go("songs"); note = ""; } else OpenMusic(work); }));
            return l;
        }

        void AskFile()
        {
            string path = null;
            picking = true; note = ""; stopPicking = null;
            net.Work(() => path = askFile(stop => stopPicking = stop), () =>
            {
                picking = false; stopPicking = null;
                if (state != "files" || path == "") return;
                if (path == null) { Tell("THE MAC WINDOW WOULD NOT OPEN. PICK FROM THE LIST INSTEAD.", true); return; }
                if (!SONG_TYPES.Contains(TypeOf(path))) { Tell("THAT IS NOT AN MP3, OGG OR WAV FILE.", true); return; }
                TakeFile(new Entry { path = path, name = Path.GetFileName(path) });
            });
        }

        void KeyFiles(Key k)
        {
            if (busy) return;
            if (picking) { if (IsBack(k)) { snd.Play("back"); stopPicking?.Invoke(); } return; }
            if (IsBack(k)) { snd.Play("back"); note = ""; string to = filesBack; Go(to); return; }
            if (k == Key.Tab || Way(k) == LEFT || Way(k) == RIGHT)
            {
                var p = Places();
                List(p[Mod(Array.FindIndex(p, q => q.path == filesDir) + (Way(k) == LEFT ? -1 : 1), p.Length)].path);
                snd.Play("move");
                return;
            }
            var more = FileButtons();
            if (!Choose(k, files.Count + more.Count)) return;
            if (sel >= files.Count) { more[sel - files.Count].go(); return; }
            var f = files[sel];
            if (f.dir) List(f.path); else TakeFile(f);
        }

        /// <summary>Checks the file and keeps a copy, so the level still works when the file is moved or renamed.</summary>
        void TakeFile(Entry f)
        {
            string type = TypeOf(f.path), wrong = null;
            var got = new Track { type = type, bytes = f.bytes };
            busy = true; note = "";
            net.Work(() =>
            {
                try
                {
                    if (new FileInfo(f.path).Length > BIGGEST_SONG) { wrong = "THAT SONG IS " + Size(new FileInfo(f.path).Length) + ". A PLAYER HAS " + Size(BIGGEST_SONG) + " FOR EVERYTHING."; return; }
                    var bytes = File.ReadAllBytes(f.path);
                    if (!Fits(bytes, type)) { wrong = "THAT FILE IS NOT REALLY AN " + type.ToUpperInvariant() + "."; return; }
                    got.sha = HashOf(bytes); got.bytes = bytes.Length;
                    got.path = Path.Combine(MySongDir, got.sha + "." + type);
                    if (File.Exists(got.path) && HashOf(got.path) == got.sha) return;
                    Directory.CreateDirectory(MySongDir);
                    PutFile(got.path, bytes);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { wrong = "THAT FILE COULD NOT BE READ."; }
            }, () =>
            {
                busy = false;
                if (state != "files") return;
                if (wrong != null || got.sha == "") { Tell(wrong ?? "THAT FILE COULD NOT BE READ.", true); return; }
                var words = Path.GetFileNameWithoutExtension(f.path).Replace('_', ' ').Split(new[] { " - " }, 2, StringSplitOptions.None);      // many files are called "artist - title"
                got.title = LevelData.Clean(words[words.Length - 1], 40); got.artist = words.Length > 1 ? LevelData.Clean(words[0], 30) : "";
                filesDo(got);
            });
        }

        static void PutFile(string path, byte[] bytes)
        {
            string part = path + ".part";
            File.WriteAllBytes(part, bytes);
            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }

        void DrawFiles(Surf s)
        {
            Heading(s, "PICK A SONG FILE", 240, 8);
            var p = Places();
            for (int i = 0; i < p.Length; i++)
            {
                string to = p[i].path;
                int x = 14 + i * 114;
                bool on = to == filesDir;
                Hot(x, 28, 111, 17, () => { if (!busy && !picking) { snd.Play("move"); List(to); } });
                Round(s, INK, x - 1, 28, 113, 18); Round(s, on ? AMBER : (62, 54, 104), x, 29, 111, 15);
                Text(s, p[i].word, x + 56, 33, on ? INK : CREAM, 1, 'c', !on);
            }
            // the big buttons: any folder on this computer, or a song somebody uploaded
            var more = FileButtons();
            sel = Max(0, Min(sel, files.Count + more.Count - 1));
            int wide = (452 - (more.Count - 1) * 8) / more.Count;
            for (int i = 0; i < more.Count; i++)
            {
                int row = files.Count + i, x = 14 + i * (wide + 8);
                Hot(x, 49, wide, 21, Key.Enter, () => sel = row);
                Wide(s, x, 49, wide, 19, more[i].col, sel == row, more[i].word);
            }
            const int show = 9;
            Panel(s, 14, 72, 452, 169, TEAL);
            int top = Max(0, Min(files.Count - show, (sel < files.Count ? sel : 0) - show / 2));
            if (files.All(f => f.dir)) Text(s, "NO MP3, OGG OR WAV FILES IN THIS FOLDER.", 240, 228, DIM, 1, 'c');
            for (int i = top; i < Min(files.Count, top + show); i++)
            {
                var f = files[i];
                int at = i, y = 76 + (i - top) * 18;
                bool on = i == sel;
                Hot(20, y, 436, 18, Key.Enter, () => sel = at);
                if (on) Round(s, (92, 62, 30), 20, y, 436, 17);
                if (f.dir) { s.Fill(GOLD, 27, y + 5, 12, 8); s.Fill(GOLD, 27, y + 3, 6, 3); } else { s.Circle(TEAL, 30, y + 12, 2); s.Fill(TEAL, 32, y + 3, 1, 10); s.Fill(TEAL, 32, y + 3, 5, 2); }
                string name = LevelData.Clean(f.name.Replace('_', ' '), 80);
                Text(s, Brief(name == "" ? "?" : name, 58), 48, y + 5, on ? AMBER : f.dir ? DIM : CREAM);
                if (!f.dir) Text(s, Size(f.bytes), 450, y + 5, f.bytes > BIGGEST_SONG ? RED : TEAL, 1, 'r');
            }
            if (files.Count > show) { s.Fill(DARK, 459, 78, 3, 157); s.Fill(TEAL, 459, 78 + 157 * top / files.Count, 3, Max(6, 157 * show / files.Count)); }
            if (picking) Text(s, "PICK YOUR SONG IN THE MAC WINDOW" + new string('.', 1 + (int)(t * 4) % 3), 240, 245, AMBER, 1, 'c'); else if (busy || note != "") DrawNote(s, 245); else Text(s, "THE NEWEST SONGS ARE ON TOP.", 240, 245, DIM, 1, 'c');
            Text(s, Tip("UP/DOWN CHOOSE   LEFT/RIGHT FOLDER   Z PICK   X BACK", "STICK CHOOSES   {OK} PICK   {BACK} BACK"), 240, 257, DIM, 1, 'c');
        }

        /// <summary>A picked file becomes the song of the level that is being made. Nothing is sent until it is published.</summary>
        void UseTrack(Track got)
        {
            var q = work;
            OpenForm("YOUR SONG", "files", "USE IT", b =>
            {
                string title = LevelData.Clean(b.Str("title"), 40), artist = LevelData.Clean(b.Str("artist"), 30);
                if (title.Length < 2) { Tell("GIVE IT A TITLE.", true); return; }
                if (artist == "") { Tell("WHO MADE THIS SONG?", true); return; }
                SetSong(q, got.sha, title, artist, got.path);
            }, new Box("title", "TITLE", 40) { text = got.title }, new Box("artist", "ARTIST", 30) { text = got.artist });
        }

        void SetSong(Draft q, string sha, string title, string artist, string path)
        {
            var d = q.d;
            bool same = d.tune == "" && d.sha == sha;
            d.tune = ""; d.song = 0; d.sha = sha; d.songName = title; d.artist = artist; d.file = path;
            if (!same) { d.bpm = 120; d.offset = 0; }
            q.own = null;
            Keep(q);
            Go("draft"); note = "";
            if (same) Tell("SONG: " + title); else OpenBeat("draft", true);
        }

        // ------------------------------------------------------ the music browser
        static readonly (string id, string word)[] MUSIC = { ("used", "MOST USED"), ("recent", "RECENT"), ("mine", "MY SONGS") };
        Draft musicFor;                                  // the level that is looking for a song, or null
        string musicTab = "used", musicWord = "", heard = "";
        List<Obj> music = new List<Obj>();
        int musicAll, musicPage, musicSize = 6;
        Obj tune_;                                       // the song whose page is open

        void OpenMusic(Draft q)
        {
            if (!net.Now.songs) { Tell("THIS SERVER DOES NOT KEEP SONGS. CHOOSE ANOTHER ONE UNDER SERVERS.", true); return; }
            musicFor = q;
            FindMusic("used", "", 0);
        }

        void FindMusic(string which, string word, int at)
        {
            if (which == "mine" && !net.Now.SignedIn) { Tell("SIGN IN TO SEE YOUR SONGS.", true); return; }
            Ask("GET", "/v1/songs?tab=" + which + "&q=" + Uri.EscapeDataString(word) + "&page=" + at, null, o =>
            {
                musicTab = which; musicWord = word; musicPage = at;
                music = o.List("songs").OfType<Obj>().Where(c => IsSong(c.Str("sha", ""))).Take(8).ToList(); musicAll = Max(0, o.Int("total")); musicSize = Max(1, o.Int("size", 6));
                if (state != "songs") Go("songs");
                sel = 0; note = "";
                if (musicSay != null) { Tell(musicSay); musicSay = null; }
                if (net.Now.SignedIn) MyRoom(null);
            });
        }

        /// <summary>How much this player has stored, fresh from the server.</summary>
        void MyRoom(Action then) { var s = net.Now; net.Ask(s, "GET", "/v1/me", null, o => { s.me = o; then?.Invoke(); }, (c, w) => then?.Invoke()); }
        static long Limit(Obj me) => me == null ? BIGGEST_SONG : Max(0, me.Long("limit"));
        static long Free(Obj me) => me == null ? BIGGEST_SONG : Max(0, me.Long("limit") - me.Long("used"));
        static string NoRoom(long bytes, Obj me) => "THIS SONG NEEDS " + Size(bytes) + ", BUT YOU ONLY HAVE " + Size(Free(me)) + " FREE OF YOUR " + Size(Limit(me)) + ". DELETE A SONG OR A LEVEL TO MAKE ROOM.";

        void KeySongs(Key k)
        {
            if (busy) return;
            if (IsBack(k)) { snd.Play("back"); note = ""; Go(musicFor != null ? "pick" : "create"); return; }
            int d = Way(k);
            if (k == Key.Tab) { FindMusic(MUSIC[(Array.FindIndex(MUSIC, q => q.id == musicTab) + 1) % MUSIC.Length].id, musicWord, 0); return; }
            if (d == LEFT || d == RIGHT) { int to = musicPage + (d == RIGHT ? 1 : -1); if (to >= 0 && to < Pages(musicAll, musicSize)) FindMusic(musicTab, musicWord, to); else snd.Play("back"); return; }
            int n = music.Count + 2;                     // the songs, then SEARCH and UPLOAD
            if (!Choose(k, n)) return;
            if (sel < music.Count) { tune_ = music[sel]; Go("song"); note = ""; }
            else if (sel == music.Count) SearchMusic(); else UploadOne();
        }

        void SearchMusic() => OpenForm("FIND A SONG", "songs", "SEARCH", b => FindMusic(musicTab, b.Str("q"), 0), new Box("q", "TITLE, ARTIST OR PLAYER (EMPTY: ALL)", 30) { text = musicWord, spare = true });

        void DrawSongs(Surf s)
        {
            Heading(s, "MUSIC BROWSER", 240, 8);
            for (int i = 0; i < 4; i++)
            {
                int at = i, x = 14 + i * 114;
                bool find = i == 3, on = find ? sel == music.Count : MUSIC[i].id == musicTab;
                if (find) Hot(x, 28, 111, 17, () => { if (!busy) SearchMusic(); }); else Hot(x, 28, 111, 17, () => { if (!busy) FindMusic(MUSIC[at].id, musicWord, 0); });
                Round(s, INK, x - 1, 28, 113, 18); Round(s, on ? AMBER : find ? TEAL_D : (62, 54, 104), x, 29, 111, 15);
                Text(s, find ? musicWord == "" ? "SEARCH" : "\"" + Brief(musicWord, 14) + "\"" : MUSIC[i].word, x + 56, 33, on ? INK : CREAM, 1, 'c', !on);
            }
            if (music.Count == 0) { Panel(s, 90, 100, 300, 50); Text(s, musicWord != "" ? "NO SONG LIKE THAT." : musicTab == "mine" ? "YOU HAVE NOT UPLOADED A SONG YET." : "NO SONGS HERE YET.", 240, 114, CREAM, 1, 'c'); Text(s, "PRESS UPLOAD A SONG TO ADD ONE!", 240, 128, DIM, 1, 'c'); }
            int step = Min(27, 164 / Max(6, music.Count));
            for (int i = 0; i < music.Count; i++)
            {
                var c = music[i];
                int at = i, y = 49 + i * step, mid = y + step / 2 - 1;
                bool on = i == sel, playing = Hearing(c);
                Hot(14, y, 452, step, Key.Enter, () => sel = at);
                Panel(s, 14, y, 452, step - 1, on ? AMBER : playing ? TEAL : DIM);
                Hot(20, y + 1, 26, step - 2, () => { sel = at; Hear(c); });
                PlaySign(s, 33, mid, playing, Over(20, y + 1, 26, step - 2));
                Text(s, Brief(Said(c, "title", 40), 34), 54, step > 24 ? y + 5 : mid - 3, on ? AMBER : CREAM);
                if (step > 24) Text(s, "BY " + Brief(Said(c, "artist", 30), 22) + "   ADDED BY " + Said(c, "by", 15), 54, y + 15, DIM);
                Text(s, Clock(Max(0, c.Int("seconds"))), 306, mid - 3, TEAL, 1, 'r');
                int points = Points(c);
                Text(s, points == 0 ? "NOT USED YET" : "USED BY " + Short(points), 394, mid - 3, points == 0 ? FADED : AMBER, 1, 'r');
                bool over = Over(402, y + 4, 56, step - 8);
                Hot(402, y + 2, 58, step - 4, () => { sel = at; UseCard(c); });
                Round(s, INK, 401, y + 4, 58, step - 8); Round(s, over ? Mix(GREEN, CREAM, 0.25) : GREEN, 402, y + 5, 56, step - 10); Text(s, "USE", 430, mid - 3, CREAM, 1, 'c');
            }
            // your room, and the way in for new songs
            var me = net.Now.SignedIn ? net.Now.me : null;
            if (me != null)
            {
                double part = me.Long("used") / (double)Max(1, Limit(me));
                Text(s, "YOU USE " + Size(me.Long("used")) + " OF " + Size(Limit(me)), 20, 219, part > 0.9 ? RED : CREAM);
                Bar(s, 21, 231, 200, 5, part, part > 0.9 ? EMBER : TEAL);
            }
            else Text(s, "SIGN IN TO UPLOAD YOUR OWN SONGS.", 20, 223, DIM);
            Hot(290, 217, 176, 20, () => { if (!busy) UploadOne(); });
            Wide(s, 290, 217, 176, 19, GREEN, sel == music.Count + 1, "+  UPLOAD A SONG");
            int pages = Pages(musicAll, musicSize);
            Hot(150, 243, 40, 12, Key.Left); Hot(290, 243, 40, 12, Key.Right);
            if (busy || note != "") DrawNote(s, 243);
            else { Text(s, "PAGE " + (musicPage + 1) + "/" + pages, 240, 244, CREAM, 1, 'c'); if (musicPage > 0) Text(s, "<", 170, 244, AMBER, 1, 'c'); if (musicPage < pages - 1) Text(s, ">", 310, 244, AMBER, 1, 'c'); }
            if (note.Length < 76) Text(s, Tip("UP/DOWN CHOOSE   LEFT/RIGHT PAGE   TAB NEXT LIST   Z OPEN", "STICK CHOOSES   {SELECT} NEXT LIST   {OK} OPEN   {BACK} BACK"), 240, 257, DIM, 1, 'c');
        }

        /// <summary>How many players have a level online with this song. Older servers only count the levels.</summary>
        static int Points(Obj c) => Max(0, c.Int("points", c.Int("uses")));

        /// <summary>A round button: a triangle to listen, a square to stop.</summary>
        void PlaySign(Surf s, int x, int y, bool playing, bool over)
        {
            s.Circle(INK, x, y, 10); s.Circle(over ? AMBER : playing ? TEAL : TEAL_D, x, y, 9);
            if (playing) s.Fill(INK, x - 3, y - 3, 7, 7); else s.Poly(CREAM, new PL { { x - 3, y - 5 }, { x + 5, y }, { x - 3, y + 5 } });
        }

        // ----------------------------------------------------------- one song
        List<Row> SongRows()
        {
            var c = tune_;
            var r = new List<Row>();
            r.Add(Do(Hearing(c) ? "STOP" : "LISTEN", () => Hear(c), "", TEAL_D));
            r.Add(Do(musicFor != null ? "USE IT IN " + musicFor.name : "MAKE A LEVEL WITH IT", () => UseCard(c), "", GREEN));
            if (net.Now.SignedIn && c.Str("by", "").ToUpperInvariant() == net.Now.user.ToUpperInvariant())
                r.Add(Do("DELETE IT FROM THE SERVER", () => Sure("DELETE " + Brief(Said(c, "title", 40), 26) + "? LEVELS THAT USE IT KEEP IT.", () => Ask("POST", "/v1/songs/" + c.Str("sha") + "/delete", new Obj(), o =>
                {
                    int left = o.Int("levels");
                    FindThen("mine", left > 0 ? "NOBODY NEW CAN PICK IT NOW. IT TAKES UP ROOM UNTIL " + (left == 1 ? "THE LEVEL THAT USES IT IS" : "THE " + left + " LEVELS THAT USE IT ARE") + " GONE." : "DELETED.");
                })), "", RUST));
            r.Add(Do("BACK", () => { Go("songs"); note = ""; }));
            return r;
        }

        void FindThen(string which, string words) { FindMusic(which, "", 0); musicSay = words; }
        string musicSay;                                 // said once the list has come

        void DrawSong(Surf s, List<Row> rows)
        {
            var c = tune_;
            string title = Said(c, "title", 40), credit = Said(c, "credit", 100);
            Heading(s, title, 240, 12, TextW(title, 2) < 430 ? 2 : 1);
            Panel(s, 80, 38, 320, 84, TEAL);
            Text(s, "BY " + Said(c, "artist", 30), 240, 48, AMBER, 1, 'c');
            Text(s, Clock(Max(0, c.Int("seconds"))) + "   " + Size(c.Long("bytes")) + "   USED BY " + (Points(c) == 1 ? "1 PLAYER" : Short(Points(c)) + " PLAYERS") + " IN " + (c.Int("uses") == 1 ? "1 LEVEL" : c.Int("uses") + " LEVELS"), 240, 64, CREAM, 1, 'c');
            Text(s, "ADDED BY " + Said(c, "by", 15), 240, 78, DIM, 1, 'c');
            foreach (var (i, ln) in Each(Wrap(credit, 50).Take(2))) Text(s, ln, 240, 94 + i * 11, DIM, 1, 'c');
            Panel(s, 100, 130, 280, 16 + rows.Count * 23, AMBER);
            DrawRows(s, rows, 108, 138, 264, 23);
            DrawNote(s);
        }

        // --------------------------------------------------------- listening
        bool Hearing(Obj c) => snd.Listening && heard == c.Str("sha", "");

        void Hear(Obj c)
        {
            string sha = c.Str("sha", ""), type = c.Str("type", "");
            if (busy || !IsSong(sha)) return;
            if (Hearing(c)) { Hush(); return; }
            Hush();
            if (opts.music == 0) { Tell("YOUR MUSIC VOLUME IS 0. TURN IT UP IN OPTIONS.", true); return; }
            string own = KeptSong(sha);
            if (own != null) { heard = sha; snd.Listen(own); return; }
            if (!SONG_TYPES.Contains(type)) type = "mp3";
            string was = state, clip = Path.Combine(SongDir, "clip." + type), wrong = null;
            busy = true; note = "";
            net.Pull(net.Now, "/v1/songs/" + sha + "/clip", 16 << 20, new Job(), got => net.Work(() =>
            {
                try { if (!Fits(got, type)) wrong = "THAT SONG WOULD NOT OPEN."; else { Directory.CreateDirectory(SongDir); PutFile(clip, got); } }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { wrong = "THE SONG COULD NOT BE SAVED ON THIS COMPUTER."; }
            }, () => { busy = false; if (state != was) return; if (wrong != null) { Tell(wrong, true); return; } heard = sha; snd.Listen(clip); }), (code, words) => { busy = false; Tell(words, true); });
        }

        void Hush() { if (!snd.Listening) return; snd.StopMusic(); snd.playing = null; snd.Menu(); }

        // ------------------------------------------------- using and uploading
        void UseCard(Obj c)
        {
            if (busy) return;
            string sha = c.Str("sha", ""), title = Said(c, "title", 40), artist = Said(c, "artist", 30);
            GetTune(sha, c.Str("type", ""), c.Long("bytes"), title, state, path =>
            {
                if (musicFor == null) { if (drafts == null) LoadDrafts(); NewDraft(); }
                else work = musicFor;
                SetSong(work, sha, title == "" ? "A SONG" : title, artist, path);
            }, words => Tell(words, true));
        }

        /// <summary>From the music browser: a song goes up on its own, without a level.</summary>
        void UploadOne()
        {
            if (!net.Now.SignedIn) { Tell("SIGN IN TO A SERVER FIRST. SEE SERVERS ON THE START MENU.", true); return; }
            OpenFiles("songs", got => { OpenForm("UPLOAD A SONG", "files", "UPLOAD", b =>
            {
                got.title = LevelData.Clean(b.Str("title"), 40); got.artist = LevelData.Clean(b.Str("artist"), 30);
                if (got.title.Length < 2) { Tell("GIVE IT A TITLE.", true); return; }
                if (got.artist == "") { Tell("WHO MADE THIS SONG?", true); return; }
                Upload(got, "songs", (card, had) => FindThen("mine", had ? "THIS SONG WAS ALREADY HERE, SO IT TAKES NO ROOM." : "UPLOADED!"), words => Tell(words, true));
            }, new Box("title", "TITLE", 40) { text = got.title }, new Box("artist", "ARTIST", 30) { text = got.artist }); formFoot = "BY UPLOADING, YOU CONFIRM YOU ARE ALLOWED TO SHARE THIS SONG."; });
        }

        /// <summary>Sends a song, unless the server already has it. yes hears about the server's copy, and whether it was there before.</summary>
        void Upload(Track got, string back, Action<Obj, bool> yes, Action<string> no)
        {
            var s = net.Now;
            var job = Moving(back, "SENDING " + got.title);
            void Done(Action then) { if (moving != job) return; moving = null; Go(back); then(); }
            void No(string code, string words) => Done(() => no(words));
            void Yes(Obj card, bool had) { if (!IsSong(card.Str("sha", ""))) No("", "THE SERVER GAVE AN ODD ANSWER."); else Done(() => yes(card, had)); }
            byte[] bytes = null;
            net.Work(() =>
            {
                try { var b = File.ReadAllBytes(got.path); if (b.Length == got.bytes && HashOf(b) == got.sha) bytes = b; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }, () =>
            {
                if (moving != job) return;
                if (bytes == null) { No("", "THE SONG FILE COULD NOT BE READ."); return; }
                MyRoom(() => net.Ask(s, "POST", "/v1/songs", new Obj { ["sha"] = got.sha, ["bytes"] = bytes.Length, ["type"] = got.type, ["title"] = got.title.Length < 2 ? "SONG " + got.title : got.title, ["artist"] = got.artist == "" ? "UNKNOWN" : got.artist, ["song"] = got.song }, o =>
                {
                    if (moving != job) return;
                    if (o.Yes("have")) { Yes(o.Sub("song"), true); return; }
                    if (!o.Yes("send")) { No("", "THE SERVER GAVE AN ODD ANSWER."); return; }
                    if (s.me != null && bytes.Length > Free(s.me)) { No("no_room", NoRoom(bytes.Length, s.me)); return; }
                    job.total = bytes.Length;
                    net.Push(s, "/v1/songs/data", bytes, job, a => Yes(a.Sub("song"), a.Yes("have")), No);
                }, (code, words) => No(code, s.me != null && bytes.Length > Free(s.me) && code != "sign_in" ? NoRoom(bytes.Length, s.me) : words)));
            });
        }

        /// <summary>Publishing a level with a song of its own: the song goes first, then the level.</summary>
        void PublishOwn(Draft q)
        {
            if (!net.Now.songs) { Tell("THIS SERVER DOES NOT KEEP SONGS. PUBLISH ON ANOTHER ONE, OR USE A GAME SONG.", true); return; }
            Ask("GET", "/v1/songs/" + q.d.sha, null, o => PostLevel(q), (code, words) =>
            {
                if (code != "no_song") { Tell(words, true); return; }
                string path = snd.FileOf(q.d);
                if (path == null) { Tell("THE SONG FILE IS GONE FROM THIS COMPUTER. PICK IT AGAIN UNDER SONG.", true); return; }
                var got = new Track { path = path, sha = q.d.sha, type = TypeOf(path), title = q.d.songName, artist = q.d.artist, bytes = new FileInfo(path).Length };
                Upload(got, "draft", (card, had) =>
                {
                    string sha = card.Str("sha");
                    if (sha != q.d.sha)                  // the same sound with other labels inside: the server keeps only one
                    {
                        bool beaten = q.Beaten;
                        q.d.sha = sha; q.d.file = null;
                        if (beaten) q.beaten = q.Mark;
                        Keep(q);
                    }
                    PostLevel(q);
                }, words => Tell(words, true));
            });
        }
    }
}
