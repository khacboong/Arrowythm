// Finding levels on a server, and each level's own page: like, vote, comment.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;
using Arrowythm.Online;

namespace Arrowythm
{
    public partial class Game
    {
        static readonly (string id, string word)[] TABS = { ("featured", "FEATURED"), ("recent", "RECENT"), ("downloads", "MOST DOWNLOADED"), ("likes", "MOST LIKED") };
        string tab = "featured", byWho = "", query = "";
        List<Obj> shelf = new List<Obj>();
        int shelfAll, shelfPage, shelfSize = 6;
        Obj page_, person = new Obj();                   // the level and the player being looked at
        List<Obj> talk = new List<Obj>();
        int talkAll, talkPage;

        // -------------------------------------------------------- the way back
        /// <summary>A screen that was left for another one, exactly as it was. Going back takes the last one off the pile, so the way back always ends.</summary>
        class Spot { public string state, tab, byWho, query; public bool talkLiked, boardStars; public Obj boardMine; public int boardAll, boardPage, sel, shelfAll, shelfPage, shelfSize, talkAll, talkPage; public List<Obj> shelf, talk, board; public Obj page, person; }
        readonly List<Spot> trail = new List<Spot>();

        /// <summary>Call before opening another screen, while this one's lists are still in place.</summary>
        void Leaving(string next)
        {
            string from = state == "form" ? formBack : state;
            if (from == next) return;                    // another page of the same screen
            trail.Add(new Spot { state = from, sel = state == "form" ? 0 : sel, tab = tab, byWho = byWho, query = query, shelf = shelf, shelfAll = shelfAll, shelfPage = shelfPage, shelfSize = shelfSize, page = page_, person = person, talk = talk, talkAll = talkAll, talkPage = talkPage, talkLiked = talkLiked, boardStars = boardStars, board = board, boardMine = boardMine, boardAll = boardAll, boardPage = boardPage });
            if (trail.Count > 40) trail.RemoveAt(1);     // the first one is the menu it all began from
        }

        void GoBack()
        {
            if (trail.Count == 0) { Go("create"); return; }
            var p = trail[trail.Count - 1];
            trail.RemoveAt(trail.Count - 1);
            tab = p.tab; byWho = p.byWho; query = p.query; shelf = p.shelf; shelfAll = p.shelfAll; shelfPage = p.shelfPage; shelfSize = p.shelfSize; page_ = p.page; person = p.person; talk = p.talk; talkAll = p.talkAll; talkPage = p.talkPage; talkLiked = p.talkLiked; boardStars = p.boardStars; board = p.board; boardMine = p.boardMine; boardAll = p.boardAll; boardPage = p.boardPage;
            Go(p.state);
            sel = p.sel;
        }

        void DrawCreate(Surf s)
        {
            Backdrop(s, 2); Shade(s);
            Heading(s, "CREATE", 240, 8);
            for (int i = 0; i < CREATE.Length; i++)
            {
                var (word, about, col) = CREATE[i];
                int at = i, x = 32 + i % 2 * 212, y = 32 + i / 2 * 40;
                bool on = i == sel;
                Hot(x, y, 204, 38, Key.Enter, () => sel = at);
                Panel(s, x, y, 204, 37, on ? AMBER : col);
                Text(s, word, x + 102, y + 9, on ? AMBER : CREAM, 1, 'c'); Text(s, about, x + 102, y + 22, DIM, 1, 'c');
            }
            var q = net.Now;
            Text(s, q.name + (q.state == "up" ? "   " + q.online + " PLAYING NOW" : q.state == "down" ? "   OFFLINE" : ""), 240, 234, q.state == "up" ? TEAL : q.state == "down" ? RED : DIM, 1, 'c');
            DrawNote(s, 246);
            if (note == "" && !busy) Text(s, Tip("ARROWS CHOOSE   Z OPEN   X BACK", "STICK CHOOSES   {OK} OPEN   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        static readonly (string word, string about, Col col)[] CREATE =
        {
            ("MY LEVELS", "BUILD AND PUBLISH", (110, 224, 96)), ("SEARCH", "BY NAME, SONG OR NUMBER", TEAL), ("FEATURED", "PICKED BY THE OWNER", AMBER), ("RECENT", "FRESH FROM THE FORGE", TEAL),
            ("MOST DOWNLOADED", "WHAT EVERYONE PLAYS", (170, 120, 230)), ("MOST LIKED", "WHAT EVERYONE LOVES", (240, 96, 160)), ("BY A PLAYER", "FIND A CREATOR", TEAL), ("SERVERS", "CHOOSE WHERE TO LOOK", (60, 150, 110)), ("MUSIC", "LISTEN, OR UPLOAD YOUR OWN", (240, 160, 70)),
        };

        void KeyCreate(Key k)
        {
            if (Back(k)) return;
            int d = Way(k), n = CREATE.Length;
            if (d >= 0) { sel = Mod(sel + (d == RIGHT ? 1 : d == LEFT ? -1 : d == DOWN ? 2 : -2), n); snd.Play("move"); return; }
            if (!IsOk(k) || busy) return;
            snd.Play("ok"); note = "";
            switch (sel)
            {
                case 0: if (drafts == null) LoadDrafts(); Go("mine"); break;
                case 1: OpenForm("SEARCH", "create", "SEARCH", b => Browse("recent", "", b.Str("q"), 0), new Box("q", "NAME, SONG, CREATOR OR LEVEL NUMBER", 24)); break;
                case 6: OpenForm("BY A PLAYER", "create", "FIND", b => OpenPerson(b.Str("q")), new Box("q", "THE PLAYER'S NAME", 15)); break;
                case 7: OpenServers(); break;
                case 8: OpenMusic(null); break;
                default: Browse(TABS[sel - 2].id, "", "", 0); break;
            }
        }

        // -------------------------------------------------------------- shelves
        void Browse(string which, string by, string q, int page) => Ask("GET", "/v1/levels?tab=" + which + "&by=" + Uri.EscapeDataString(by) + "&q=" + Uri.EscapeDataString(q) + "&page=" + page, null, o =>
        {
            Leaving("browse");
            tab = which; byWho = by; query = q; shelfPage = page;
            shelf = o.List("levels").OfType<Obj>().Take(10).ToList(); shelfAll = Max(0, o.Int("total")); shelfSize = Max(1, o.Int("size", 6));
            Go("browse");
        });

        int Pages(int all, int size) => Max(1, (all + size - 1) / size);

        void KeyBrowse(Key k)
        {
            if (busy) return;
            if (IsBack(k)) { snd.Play("back"); note = ""; GoBack(); return; }
            int d = Way(k), n = shelf.Count;
            if (k == Key.Tab) { Browse(TABS[(Array.FindIndex(TABS, q => q.id == tab) + 1) % TABS.Length].id, byWho, query, 0); return; }
            if (d == LEFT || d == RIGHT)
            {
                int to = shelfPage + (d == RIGHT ? 1 : -1);
                if (to >= 0 && to < Pages(shelfAll, shelfSize)) { snd.Play("move"); Browse(tab, byWho, query, to); } else snd.Play("back");
                return;
            }
            if (n == 0) return;
            if (Choose(k, n)) OpenLevel(shelf[sel].Str("id", ""));
        }

        static string Short(int n) => n >= 1000000 ? F1(n / 1e6) + "M" : n >= 10000 ? n / 1000 + "K" : n.ToString();
        static string SongOf(Obj l) => l.Str("tune", "") != "" ? Rules.TUNES.TryGetValue(l.Str("tune"), out var w) ? w : "?" : LevelData.Clean(l.Str("songName", ""), 40);
        static string Said(Obj o, string k, int max) => LevelData.Clean(o.Str(k, ""), max);

        /// <summary>How hard its maker says it is, while nobody has voted; -1 if that is not known.</summary>
        static int Hint(Obj l) { int hint = l.Int("suggest", -1); return l.Yes("rated") || hint < 0 || hint > 5 || l.List("votes").Any(v => v is double n && n > 0) ? -1 : hint; }
        /// <summary>The face players voted for. Until then a question mark, with its maker's pick as a small face beside it.</summary>
        static void VotedFace(Surf s, int x, int y, Obj l, int r)
        {
            int face = l.Int("face", -1), hint = Hint(l);
            if (hint < 0 && face >= 0 && face < 6) { Face.Draw(s, x, y, face, r); return; }
            s.Circle(INK, x, y, r + 2); s.Circle(FADED, x, y, r); s.Circle((130, 124, 160), x, y - 1, r - 1);
            Text(s, "?", x + 1, y - (r > 14 ? 7 : 4), CREAM, r > 14 ? 2 : 1, 'c');
            if (hint >= 0) Face.Draw(s, x + r, y + r * 2 / 3, hint, r > 14 ? 9 : 5);      // the small one: what its maker thinks
        }

        static void Heart(Surf s, int x, int y, Col c) { s.Circle(c, x - 2, y - 1, 2); s.Circle(c, x + 2, y - 1, 2); s.Poly(c, new PL { { x - 5, y }, { x + 5, y }, { x, y + 5 } }); }
        static void Down(Surf s, int x, int y, Col c) { s.Fill(c, x - 1, y - 4, 3, 5); s.Poly(c, new PL { { x - 4, y }, { x + 4, y }, { x, y + 4 } }); }

        void DrawBrowse(Surf s)
        {
            Heading(s, byWho != "" ? "LEVELS BY " + byWho : query != "" ? "SEARCH: " + query : "LEVELS", 240, 8);
            for (int i = 0; i < TABS.Length; i++)
            {
                int at = i, x = 14 + i * 114;
                bool on = TABS[i].id == tab;
                Hot(x, 28, 111, 17, () => { if (!busy) Browse(TABS[at].id, byWho, query, 0); });
                Round(s, INK, x - 1, 28, 113, 18); Round(s, on ? AMBER : (62, 54, 104), x, 29, 111, 15);
                Text(s, TABS[i].word, x + 56, 33, on ? INK : CREAM, 1, 'c', !on);
            }
            if (shelf.Count == 0) { Panel(s, 100, 100, 280, 50); Text(s, tab == "featured" && query == "" ? "NOTHING FEATURED YET." : "NO LEVELS HERE YET.", 240, 114, CREAM, 1, 'c'); Text(s, "MAKE THE FIRST ONE IN MY LEVELS!", 240, 128, DIM, 1, 'c'); }
            for (int i = 0; i < shelf.Count; i++)
            {
                var l = shelf[i];
                int at = i, y = 49 + i * 32;
                bool on = i == sel;
                Hot(14, y, 452, 31, Key.Enter, () => sel = at);
                Panel(s, 14, y, 452, 30, on ? AMBER : l.Yes("featured") ? (220, 170, 60) : DIM);
                Thumb(s, SkyOf(l.Int("look"), Said(l, "name", 24)), 19, y + 4, 40, 22);
                VotedFace(s, 39, y + 15, l, 8);
                Text(s, Said(l, "name", 24), 68, y + 6, on ? AMBER : CREAM);
                string by = "BY " + Said(l, "by", 15);
                Text(s, by, 68, y + 17, DIM);
                if (l.Yes("verified")) Tick(s, 68 + TextW(by) + 9, y + 20);
                if (l.Int("stars") > 0) { Star(s, 212, y + 20, 5, STAR); Text(s, Short(l.Int("stars")), 205, y + 17, STAR, 1, 'r'); }
                bool old = TooNew(l);
                string song = SongOf(l);
                Text(s, song.Length > 23 ? song.Substring(0, 22) + "." : song, 226, y + 6, TEAL);
                if (old) Text(s, "NEED TO UPDATE GAME", 226, y + 17, RED); else Text(s, Clock(Max(0, l.Int("length"))) + (l.Int("playing") > 0 ? "   " + l.Int("playing") + " PLAYING" : ""), 226, y + 17, l.Int("playing") > 0 ? (110, 220, 90) : DIM);
                Down(s, 374, y + 9, TEAL); Text(s, Short(l.Int("downloads")), 384, y + 6);
                Heart(s, 374, y + 20, (240, 96, 160)); Text(s, Short(l.Int("up") - l.Int("down")), 384, y + 17);
                if (levelBest.TryGetValue(BestId(l.Str("id", "")), out int p)) Text(s, p + "%", 436, y + 11, p == 100 ? (110, 224, 96) : AMBER, 1, 'r');
                if (old) { Button(s, 451, y + 14, 17, SLATE, false); Padlock(s, 451, y + 15); continue; }
                Button(s, 451, y + 14, 17, GREEN, false); s.Poly(INK, new PL { { 447, y + 8 }, { 457, y + 14 }, { 447, y + 20 } }); s.Poly(CREAM, new PL { { 448, y + 10 }, { 454, y + 14 }, { 448, y + 18 } });
            }
            int pages = Pages(shelfAll, shelfSize);
            Hot(150, 243, 40, 12, Key.Left); Hot(290, 243, 40, 12, Key.Right);
            if (busy || note != "") DrawNote(s, 244);
            else { Text(s, "PAGE " + (shelfPage + 1) + "/" + pages, 240, 244, CREAM, 1, 'c'); if (shelfPage > 0) Text(s, "<", 170, 244, AMBER, 1, 'c'); if (shelfPage < pages - 1) Text(s, ">", 310, 244, AMBER, 1, 'c'); }
            Text(s, Tip("UP/DOWN CHOOSE   LEFT/RIGHT PAGE   TAB NEXT LIST   Z OPEN", "STICK CHOOSES   {SELECT} NEXT LIST   {OK} OPEN   {BACK} BACK"), 240, 257, DIM, 1, 'c');
        }

        // --------------------------------------------------------- a level's page
        void OpenLevel(string id) { if (id == "" || id.Any(c => !(c >= 'a' && c <= 'z' || c >= '0' && c <= '9'))) return; Ask("GET", "/v1/levels/" + id, null, o => { Leaving("level"); page_ = o; Go("level"); }); }

        string Post(string what) => "/v1/levels/" + page_.Str("id") + "/" + what;

        /// <summary>Made in a newer version of the game than this one.</summary>
        static bool TooNew(Obj l) => Release.Newer(l.Str("version", ""), Release.NOW);
        const string OUTDATED = "UNPLAYABLE (NEED TO UPDATE GAME)";
        void SayTooNew(Obj l) { snd.Play("back"); Tell(OUTDATED + ". IT NEEDS VERSION " + Release.Tidy(l.Str("version", "")) + " AND YOU HAVE " + Release.NOW + ".", true); }

        void PlayPage()
        {
            var l = page_;
            if (TooNew(l)) { SayTooNew(l); return; }
            Ask("GET", Post("data"), null, o =>
            {
                LevelData d;
                try { d = LevelData.Read(o.Str("data", "")); }      // checked again here: a server is not trusted either
                catch (FormatException e) { Tell("THIS LEVEL WILL NOT OPEN: " + LevelData.Clean(e.Message, 50), true); return; }
                l["downloads"] = (double)Max(1, l.Int("downloads"));
                void Start() => PlayCustom(d, l.Str("id"), Said(l, "name", 24), Said(l, "by", 15), "level");
                if (d.sha != "" && l.Sub("file").Str("sha", "") != d.sha) { Tell("ITS SONG WAS TAKEN OFF THE SERVER, SO IT CAN'T BE PLAYED.", true); return; }
                if (d.tune == "" && HasFile(l)) FetchSong(l, d, Start); else Start();
            });
        }

        void Like(int v)
        {
            if (!net.Now.SignedIn) { Tell("SIGN IN TO LIKE LEVELS.", true); return; }
            Ask("POST", Post("like"), new Obj { ["v"] = page_.Int("myLike") == v ? 0 : v }, o => { page_ = o; snd.Play("ok"); });
        }

        List<Row> LevelRows()
        {
            var r = new List<Row>();
            var l = page_;
            if (state == "user")
            {
                r.Add(Do("LEVELS BY " + Said(person, "name", 15), () => Browse("recent", Said(person, "name", 15), "", 0), "", AMBER));
                r.Add(Do("BACK", GoBack));
                return r;
            }
            int like = l.Int("myLike");
            string who = net.Now.me == null ? "player" : net.Now.me.Str("role", "player");
            r.Add(Do(TooNew(l) ? OUTDATED : "PLAY", PlayPage, "", TooNew(l) ? SLATE : GREEN, "play"));
            if (!l.Yes("mine"))
            {
                r.Add(Do(like > 0 ? "LIKED!" : "LIKE", () => Like(1), "", like > 0 ? PINK : SLATE, "heart"));
                r.Add(Do(like < 0 ? "DISLIKED" : "DISLIKE", () => Like(-1), "", like < 0 ? RUST : SLATE, "split"));
                r.Add(Do("HOW HARD IS IT", () => { if (!net.Now.SignedIn) Tell("SIGN IN TO VOTE.", true); else { forcing = false; Go("rate"); sel = Max(0, l.Int("myFace", -1) >= 0 ? l.Int("myFace", -1) : Hint(l)); note = ""; } }, "", null, "face"));
            }
            r.Add(Do("LEADERBOARD", () => OpenBoard(false, 0), "RANKS", VIOLET, "awards"));
            r.Add(Do("COMMENTS", () => OpenTalk(0), "", (52, 140, 180), "talk"));
            r.Add(Do("CREATOR", () => OpenPerson(Said(l, "by", 15)), "", BLUE, "by"));
            if (who == "owner" && net.Now.SignedIn) r.Add(Do("SET DIFFICULTY", OpenForce, l.Yes("rated") ? "RATED" : "RATE IT", GOLD, "stars"));
            if (who != "player" && net.Now.SignedIn) r.Add(Do(l.Yes("featured") ? "STOP FEATURING" : "FEATURE IT", () => Ask("POST", Post("feature"), new Obj { ["on"] = !l.Yes("featured") }, o => { OpenLevel(o.Str("id", "")); }), l.Yes("featured") ? "UNFEATURE" : "FEATURE", GOLD, "crown"));
            if (l.Yes("mine")) r.Add(Do("TAKE DOWN", () => Sure(DownWords(Said(l, "name", 24)), () => Ask("POST", Post("delete"), new Obj(), o => { Offline(l.Str("id", "")); Go("create"); Tell("TAKEN DOWN."); })), "", AMBER, "down"));
            else if (who != "player" && net.Now.SignedIn) r.Add(Do("DELETE IT", () => Sure("DELETE " + Said(l, "name", 24) + " FROM THE SERVER?", () => Ask("POST", Post("delete"), new Obj(), o => { Go("create"); Tell("DELETED."); })), "DELETE", RUST, "bin"));
            if (net.Now.SignedIn && l.Str("tune", "") != "") r.Add(Do("DUEL A FRIEND", () => { if (TooNew(l)) SayTooNew(l); else StartDuel("host", l.Str("id", "")); }, "DUEL", (208, 84, 48), "duels"));
            return r;
        }

        // ---------------------------------------------------- how hard is it?
        void KeyRate(Key k)
        {
            if (forcing) { KeyForce(k); return; }
            if (IsBack(k)) { snd.Play("back"); Go("level"); return; }
            int d = Way(k);
            if (d >= 0) { sel = Mod(sel + (d == RIGHT || d == DOWN ? 1 : -1), 6); snd.Play("move"); return; }
            if (IsOk(k)) Ask("POST", Post("face"), new Obj { ["face"] = sel }, o => { page_ = o; Go("level"); Tell("THANKS! YOU SAID " + Face.NAMES[Max(0, Min(5, o.Int("myFace")))] + "."); });
        }

        void DrawRate(Surf s)
        {
            if (forcing) { DrawForce(s); return; }
            Heading(s, "HOW HARD IS IT?", 240, 20);
            Text(s, page_.Yes("rated") ? "THE OWNER HAS RATED THIS LEVEL, BUT YOU CAN STILL SAY WHAT YOU THINK." : "THE FACE WITH THE MOST VOTES IS THE ONE EVERYONE SEES.", 240, 46, DIM, 1, 'c');
            var votes = page_.List("votes");
            for (int i = 0; i < 6; i++)
            {
                int at = i, x = 18 + i * 75;
                bool on = i == sel;
                Hot(x, 70, 70, 110, Key.Enter, () => sel = at);
                Panel(s, x, 70, 70, 110, on ? Face.Colour(i) : DIM);
                Face.Draw(s, x + 35, 112 - (on ? (int)Abs(Sin(t * 5) * 4) : 0), i, 20);
                Text(s, Face.NAMES[i], x + 35, 144, Face.Colour(i), 1, 'c');
                int n = i < votes.Count && votes[i] is double v ? (int)v : 0;
                Text(s, n + (n == 1 ? " VOTE" : " VOTES"), x + 35, 160, DIM, 1, 'c');
            }
            DrawNote(s, 200);
            Text(s, Tip("LEFT/RIGHT CHOOSE   Z VOTE   X BACK", "STICK CHOOSES   {OK} VOTE   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        // ------------------------------------------------------------ comments
        void ShowTalk(Obj o, int page) { Leaving("talk2"); talk = o.List("comments").OfType<Obj>().Take(10).ToList(); talkAll = Max(0, o.Int("total")); talkPage = page; page_["comments"] = (double)talkAll; if (state != "talk2") Go("talk2"); sel = Min(sel, talk.Count); }
        void OpenTalk(int page) => Ask("GET", Post("comments") + "?page=" + page + (talkLiked ? "&sort=likes" : ""), null, o => ShowTalk(o, page));
        bool talkLiked;                                  // the most liked first, or the newest
        void SortTalk(bool liked) { if (busy || liked == talkLiked) return; talkLiked = liked; snd.Play("move"); OpenTalk(0); }
        void LikeTalk(Obj c)
        {
            if (!net.Now.SignedIn) { Tell("SIGN IN TO LIKE COMMENTS.", true); return; }
            if (c.Yes("own")) { Tell("YOU CANNOT LIKE YOUR OWN COMMENT.", true); return; }
            Ask("POST", Post("likecomment"), new Obj { ["comment"] = c.Int("id"), ["on"] = !c.Yes("liked") }, o => { c["likes"] = (double)o.Int("likes"); c["liked"] = o.Yes("liked"); snd.Play("ok"); });
        }

        void KeyTalk2(Key k)
        {
            if (busy) return;
            if (IsBack(k)) { snd.Play("back"); note = ""; GoBack(); return; }
            int d = Way(k);
            if (d == LEFT || d == RIGHT) { int to = talkPage + (d == RIGHT ? 1 : -1); if (to >= 0 && to < Pages(talkAll, 6)) OpenTalk(to); else snd.Play("back"); return; }
            if (k == Key.Tab) { SortTalk(!talkLiked); return; }
            if ((k == Key.Z || k == Key.Space) && sel < talk.Count) { LikeTalk(talk[sel]); return; }
            if (k == Key.Erase && sel < talk.Count) { Unsay(talk[sel]); return; }
            if (!Choose(k, talk.Count + 1)) return;
            if (sel < talk.Count) { OpenPerson(Said(talk[sel], "by", 15)); return; }
            if (!net.Now.SignedIn) { Tell("SIGN IN TO COMMENT.", true); return; }
            OpenForm("WRITE A COMMENT", "talk2", "SEND", b => Ask("POST", Post("comment"), new Obj { ["text"] = b.Str("text") }, o => { talkLiked = false; ShowTalk(o, 0); Tell("SENT."); }), new Box("text", "YOUR BEST PERCENTAGE IS SHOWN BESIDE IT", 100));
        }

        void Unsay(Obj c) { if (c.Yes("mine")) Sure("DELETE THIS COMMENT?", () => Ask("POST", Post("uncomment"), new Obj { ["comment"] = c.Int("id") }, o => OpenTalk(0))); }

        static string Ago(long at)
        {
            long m = Max(0, (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - at) / 60000);
            return m < 1 ? "NOW" : m < 60 ? m + " MIN" : m < 1440 ? m / 60 + " H" : m < 43200 ? m / 1440 + " D" : m / 43200 + " MO";
        }

        void DrawTalk2(Surf s)
        {
            Heading(s, "COMMENTS", 240, 8);
            foreach (var (word, x, w, liked) in new[] { ("RECENT", 36, 50, false), ("MOST LIKED", 89, 74, true) })
            {
                bool lit = liked == talkLiked;
                Hot(x, 6, w, 17, () => SortTalk(liked));
                Round(s, INK, x - 1, 7, w + 2, 16); Round(s, lit ? AMBER : (62, 54, 104), x, 8, w, 13);
                Text(s, word, x + w / 2, 11, lit ? INK : CREAM, 1, 'c', !lit);
            }
            Text(s, Said(page_, "name", 24), 466, 12, TEAL, 1, 'r');
            if (talk.Count == 0) Text(s, "NOBODY HAS SAID ANYTHING YET.", 240, 110, DIM, 1, 'c');
            for (int i = 0; i < talk.Count; i++)
            {
                var c = talk[i];
                int at = i, y = 28 + i * 32;
                bool on = i == sel;
                Hot(20, y, 440, 31, Key.Enter, () => sel = at);
                Panel(s, 20, y, 440, 30, on ? AMBER : DIM);
                Art.Icon(s, 38, y + 19, 1, t, Mod(c.Int("look"), Icons.LOOKS.Length), Mod(c.Int("tint"), Icons.TINTS.Length));
                string by = Said(c, "by", 15), role = c.Str("role", "");
                Text(s, by, 56, y + 6, role == "owner" ? EMBER : role == "moderator" ? TEAL : AMBER);
                int x = 56 + TextW(by) + 8;
                if (c.Yes("verified")) { Tick(s, x + 2, y + 9); x += 14; }
                if (c.Yes("creator")) { Text(s, "CREATOR", x, y + 6, TEAL); x += 48; }
                if (c.Int("percent", -1) >= 0) Text(s, Min(100, c.Int("percent")) + "%", x, y + 6, c.Int("percent") >= 100 ? (110, 224, 96) : CREAM);
                Text(s, Ago(c.Long("at")), c.Yes("mine") ? 438 : 450, y + 6, DIM, 1, 'r');
                Hot(376, y, 44, 15, () => LikeTalk(c)); Heart(s, 386, y + 9, c.Yes("liked") ? (240, 96, 160) : (128, 118, 160)); Text(s, Short(Max(0, c.Int("likes"))), 396, y + 6, c.Yes("liked") ? (240, 120, 180) : DIM);
                string words = Said(c, "text", 100);
                Text(s, words.Length > 65 && !on ? words.Substring(0, 64) + "." : words.Length > 65 ? Roll(words, 65) : words, 56, y + 17);
                if (c.Yes("mine")) { Hot(440, y, 20, 14, () => Unsay(c)); Text(s, "X", 450, y + 6, RED, 1, 'c'); }
            }
            Hot(160, 222, 160, 18, Key.Enter, () => sel = talk.Count);
            Round(s, INK, 159, 222, 162, 19); Round(s, sel == talk.Count ? AMBER : TEAL_D, 160, 223, 160, 16); Text(s, "WRITE A COMMENT", 240, 227, sel == talk.Count ? INK : CREAM, 1, 'c', sel != talk.Count);
            if (busy || note != "") DrawNote(s, 244); else Text(s, "PAGE " + (talkPage + 1) + "/" + Pages(talkAll, 6), 240, 244, CREAM, 1, 'c');
            Text(s, Tip("Z LIKE   ENTER PROFILE   TAB SORT   LEFT/RIGHT PAGE   X BACK", "{OK} LIKE   {START} PROFILE   {SELECT} SORT   {BACK} BACK"), 240, 257, DIM, 1, 'c');
        }

        /// <summary>Long words slide past.</summary>
        string Roll(string s, int n) { int over = s.Length - n; int at = Max(0, Min(over, (int)(st * 8 % (over + 16)) - 8)); return s.Substring(at, n); }

        // -------------------------------------------------------------- people
        void OpenPerson(string name)
        {
            if (name == "") { Tell("WHO?", true); return; }
            Ask("GET", "/v1/users/" + Uri.EscapeDataString(name), null, o => { Leaving("user"); person = o; Go("user"); });
        }

        void DrawPerson(Surf s, List<Row> rows)
        {
            string name = Said(person, "name", 15), role = person.Str("role", ""), words = Said(person, "status", 40);
            Heading(s, name, 240, 8);
            Panel(s, 80, 36, 320, 108, TEAL);
            Text(s, "DUELS: " + person.Int("wins") + " WON, " + person.Int("losses") + " LOST   RATING " + person.Int("rating", 1000), 176, 127, CREAM);
            Star(s, 384, 54, 7, STAR); Text(s, person.Int("stars").ToString(), 373, 51, STAR, 1, 'r');
            Glow(s, 126, 92, 40, (58, 28, 12));
            Art.Icon(s, 126, 94, 3, t, Mod(person.Int("look"), Icons.LOOKS.Length), Mod(person.Int("tint"), Icons.TINTS.Length));
            Text(s, name, 176, 50, AMBER, 2);
            Text(s, role == "owner" ? "OWNER" : role == "moderator" ? "MODERATOR" : "PLAYER", 176, 70, role == "player" ? DIM : EMBER);
            if (person.Yes("verified")) { Tick(s, 260, 73); Text(s, "VERIFIED CREATOR", 270, 70, TEAL); }
            foreach (var (i, ln) in Each(Wrap(words == "" ? "NO STATUS." : words, 34))) Text(s, ln, 176, 86 + i * 11, words == "" ? DIM : CREAM);
            Text(s, (person.Yes("online") ? "PLAYING NOW" : "NOT PLAYING") + "   " + person.Int("levels") + (person.Int("levels") == 1 ? " LEVEL" : " LEVELS"), 176, 114, person.Yes("online") ? (110, 220, 90) : DIM);
            Panel(s, 120, 152, 240, 16 + rows.Count * 20, AMBER);
            DrawRows(s, rows, 128, 160, 224, 20);
            DrawNote(s);
        }
    }
}
