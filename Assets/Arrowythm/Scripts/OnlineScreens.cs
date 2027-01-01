// Servers, accounts, 2FA and the owner's tools.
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
        public Net net;
        public Action<string> onCopy = _ => { }, onOpen = _ => { };
        public bool Busy => busy;
        bool busy;
        string note = "";                                // a problem or a result, shown under the menu
        bool noteBad;
        double pingAt, lookAt = -99;
        string shared = "";                              // the status and flame the server knows about
        static bool OnlineState(string s) => s == "servers" || s == "server" || s == "form" || s == "twofa" || s == "codes" || s == "owner" || s == "players" || s == "player" || s == "mine" || s == "draft" || s == "getsong" || s == "pick" || s == "files" || s == "songs" || s == "song" || s == "publish" || s == "moving" || s == "level" || s == "user" || s == "browse" || s == "rate" || s == "talk2" || s == "edit" || s == "duels" || s == "seek" || s == "board" || s == "setup" || s == "pictures";

        /// <summary>One line of a menu.</summary>
        class Row { public string word, value = "", icon; public Action act; public Col? col; }
        static Row Do(string word, Action act, string value = "", Col? col = null, string icon = null) => new Row { word = word, act = act, value = value, col = col, icon = icon };

        void Tell(string words, bool bad = false) { note = Clean(words, 200); noteBad = bad; snd.Play(bad ? "back" : "ok"); }

        /// <summary>Ask the chosen server something. Only one question at a time, so a double click never does a thing twice.</summary>
        void Ask(string method, string path, Obj body, Action<Obj> yes, Action<string, string> no = null)
        {
            if (busy) return;
            busy = true; note = "";
            var s = net.Now;
            string was = state;
            net.Ask(s, method, path, body, o => { busy = false; yes(o); }, (code, words) =>
            {
                busy = false;
                if (no != null) { no(code, words); return; }
                Tell(words, true);
                if (code == "sign_in" && state != "servers" && OnlineState(state)) Go("server");
            });
        }

        // ------------------------------------------------------------ all the time
        void OnlineTick(double dt)
        {
            if (net == null) return;
            net.Tick();
            DuelTick(dt);
            if (heard != "" && !snd.Listening) { heard = ""; if (state == "songs" || state == "song") { snd.playing = null; snd.Menu(); } }      // it played to its end
            if ((state == "servers" || state == "server" || state == "create" || state == "duels") && t - lookAt > 5) Look();
            if (t < pingAt || opts.terms < Terms.VERSION) return;
            pingAt = t + 20;
            var s = net.Now;
            if (state != "title" && state != "create" && s.state != "up") return;      // a server that is off is only looked for from the menus
            net.Ask(s, "POST", "/v1/ping", new Obj { ["guest"] = guest, ["level"] = state != "play" || tutorial ? "" : custom == null ? "MAIN " + level : customId == null ? "" : "L" + customId }, o => { s.state = "up"; s.online = o.Int("online"); }, (c, w) => { if (c == "offline") s.state = "down"; });
            string now = status + "|" + Art.Look + "|" + Art.Tint;
            if (s.SignedIn && s.user + now != shared)
                net.Ask(s, "POST", "/v1/me", new Obj { ["status"] = status, ["look"] = Art.Look, ["tint"] = Art.Tint }, o => { shared = s.user + now; s.me = o; }, (c, w) => { });
        }
        readonly string guest = Guid.NewGuid().ToString("N").Substring(0, 12);

        /// <summary>See which servers are awake.</summary>
        void Look()
        {
            lookAt = t;
            foreach (var s in net.servers)
            {
                double from = t;
                net.Ask(s, "GET", "/v1/info", null, o =>
                {
                    if (o.Str("game") != "arrowythm") { s.state = "down"; s.words = "NOT AN ARROWYTHM SERVER"; return; }
                    s.state = "up"; s.words = o.Int("api") > Net.API ? "NEEDS A NEWER GAME" : "";
                    string name = Clean(o.Str("name", s.address), 40);
                    if (name != "" && name != s.name) { s.name = name; net.Save(); }
                    s.message = Clean(o.Str("message", ""), 100); s.online = Max(0, o.Int("online")); s.players = Max(0, o.Int("players"));
                    s.signUps = o.Yes("signUps", true); s.needsOwner = o.Yes("needsOwner"); s.songs = o.Yes("songs"); s.songMb = o.Int("songMb", 15); s.delay = (int)((t - from) * 1000);
                }, (code, words) => { s.state = "down"; s.words = code == "key" ? "ITS KEY CHANGED! DO NOT TRUST IT" : code == "offline" ? "OFFLINE" : Clean(words, 40); });
            }
            var me = net.Now;
            if (me.SignedIn) net.Ask(me, "GET", "/v1/me", null, o => me.me = o, (c, w) => { });
        }

        void OpenServers() { Go("servers"); sel = net.active; note = ""; lookAt = -99; }

        // --------------------------------------------------------------- menus
        List<Row> Rows()
        {
            var r = new List<Row>();
            var s = net.Now;
            switch (state)
            {
                case "servers":
                    foreach (var (i, q) in Each(net.servers)) r.Add(Do(q.name, () => { net.active = i; net.Save(); shared = ""; Go("server"); note = ""; lookAt = -99; }));
                    r.Add(Do("ADD A SERVER", AddServer));
                    if (!net.HasOfficial) r.Add(Do("GET THE OFFICIAL SERVER BACK", () => { net.Restore(); net.Save(); sel = 0; lookAt = -99; Tell("IT IS BACK IN YOUR LIST."); }));
                    break;
                case "server":
                    if (s.state != "up") { r.Add(Do("TRY AGAIN", () => { lookAt = -99; s.state = "wait"; })); }
                    else if (!s.SignedIn) { if (s.players > 0) r.Add(Do("SIGN IN", SignInForm)); if (s.signUps || s.needsOwner) r.Add(Do("MAKE AN ACCOUNT", RegisterForm)); }
                    else
                    {
                        bool two = s.me != null && s.me.Yes("twoStep");
                        string role = s.me == null ? "" : s.me.Str("role", "");
                        if (role == "owner" || role == "moderator") r.Add(Do(role == "owner" ? "OWNER TOOLS" : "MODERATOR TOOLS", () => { if (!two) { Tell("TURN ON 2FA FIRST. STAFF TOOLS NEED IT.", true); return; } if (role == "owner") OpenOwner(); else OpenPlayers("", 0); }, "", AMBER));
                        if (!two) r.Add(Do("TURN ON 2FA", Start2fa, "SAFER", TEAL));
                        else r.Add(Do("TURN OFF 2FA", () => Prove("TURN OFF 2FA", "/v1/2fa/off", o => { Go("server"); Tell("2FA IS OFF."); lookAt = -99; })));
                        r.Add(Do("CHANGE PASSWORD", PasswordForm));
                        r.Add(Do("SIGN OUT", () => Ask("POST", "/v1/logout", new Obj(), o => { Forget(s); Tell("SIGNED OUT."); })));
                        r.Add(Do("SIGN OUT EVERYWHERE", () => Ask("POST", "/v1/logout-all", new Obj(), o => { Forget(s); Tell("SIGNED OUT ON EVERY DEVICE."); })));
                        if (role != "owner") r.Add(Do("DELETE ACCOUNT", () => Prove("DELETE THIS ACCOUNT FOR EVER", "/v1/delete-account", o => { Forget(s); Go("server"); Tell("YOUR ACCOUNT IS GONE."); }), "", EMBER));
                    }
                    r.Add(Do("REMOVE SERVER", () => Sure("TAKE " + s.name + " OFF YOUR LIST? THIS ONLY CHANGES YOUR LIST. YOUR ACCOUNT AND LEVELS ON THAT SERVER STAY THERE.", () => { net.servers.Remove(s); net.active = 0; net.Save(); OpenServers(); Tell("REMOVED FROM YOUR LIST."); }), "", EMBER));
                    r.Add(Do("BACK", () => OpenServers()));
                    break;
                case "mine": case "draft": case "getsong": case "pick": case "song": return CreateRows();
                case "level": case "user": return LevelRows();
                case "duels": case "seek": return DuelRows();
                case "owner":
                    r.Add(Do("SERVER NAME", () => OneBox("SERVER NAME", "name", tools.Str("name", ""), 40)));
                    r.Add(Do("WELCOME MESSAGE", () => OneBox("WELCOME MESSAGE", "message", tools.Str("message", ""), 100)));
                    r.Add(Do("STORAGE FOR THE SERVER", () => OneBox("STORAGE FOR THE SERVER, LIKE 500 MB OR 2 GB", "serverMb", Size(tools.Long("serverMb") << 20), 10), Size(tools.Long("serverMb") << 20)));
                    r.Add(Do("STORAGE FOR EACH PLAYER", () => OneBox("STORAGE FOR EACH PLAYER, LIKE 20 MB", "playerMb", Size(tools.Long("playerMb") << 20), 10), Size(tools.Long("playerMb") << 20)));
                    r.Add(Do("NEW ACCOUNTS", () => Setting("signUps", !tools.Yes("signUps")), tools.Yes("signUps") ? "ALLOWED" : "CLOSED"));
                    r.Add(Do("LEVEL UPLOADS", () => Setting("uploads", !tools.Yes("uploads")), tools.Yes("uploads") ? "ALLOWED" : "CLOSED"));
                    r.Add(Do("PLAYERS", () => OpenPlayers("", 0), tools.Int("players").ToString(), AMBER));
                    r.Add(Do("BACK", () => Go("server")));
                    break;
                case "players":
                    foreach (var p in found) r.Add(Do(Clean(p.Str("name", "?"), 15), () => { picked = p; Go("player"); note = ""; }, p.Yes("banned") ? "BANNED" : p.Str("role") != "player" ? Clean(p.Str("role", ""), 12) : p.Yes("verified") ? "VERIFIED" : "", p.Yes("online") ? TEAL : (Col?)null));
                    if ((foundPage + 1) * 10 < foundAll) r.Add(Do("NEXT PAGE", () => OpenPlayers(sought, foundPage + 1)));
                    if (foundPage > 0) r.Add(Do("LAST PAGE", () => OpenPlayers(sought, foundPage - 1)));
                    r.Add(Do("FIND A PLAYER", () => { OpenForm("FIND A PLAYER", "players", "FIND", b => OpenPlayers(b.Str("q", ""), 0), new Box("q", "PART OF THE NAME", 15)); }));
                    r.Add(Do("BACK", LeavePlayers));
                    break;
                case "player":
                    bool own = s.me != null && s.me.Str("role") == "owner";
                    if (picked.Yes("banned")) r.Add(Do("LIFT THE BAN", () => Change("unban")));
                    else r.Add(Do("BAN", BanForm, "", EMBER));
                    if (own)
                    {
                        r.Add(picked.Yes("verified") ? Do("REMOVE VERIFIED", () => Change("unverify")) : Do("MAKE VERIFIED CREATOR", () => Change("verify"), "", TEAL));
                        r.Add(picked.Str("role") == "moderator" ? Do("REMOVE MODERATOR", () => Change("player")) : Do("MAKE MODERATOR", () => Change("moderator")));
                        r.Add(Do("STORAGE LIMIT", () => OpenForm("STORAGE FOR " + picked.Str("name"), "player", "SAVE", b => { long mb = Megabytes(b.Str("mb", "")); if (mb < 0) { Tell("TYPE A SIZE, LIKE 50 MB OR 1 GB.", true); return; } Change("limit", new Obj { ["mb"] = mb }); }, new Box("mb", "MOST THEY MAY STORE", 10) { text = Size(picked.Long("limit")) }), Size(picked.Long("limit"))));
                    }
                    r.Add(Do("BACK", () => OpenPlayers(sought, foundPage)));
                    break;
            }
            return r;
        }

        void KeyOnline(Key k)
        {
            if (state == "moving") { if (IsBack(k) || IsOk(k)) { snd.Play("back"); StopMoving(); } return; }
            if (state == "codes") { if (IsOk(k)) { if (sel == 1) CopyCodes(); else { recovery.Clear(); Go("server"); lookAt = -99; } } else if (Way(k) >= 0) { sel = 1 - sel; snd.Play("move"); } return; }
            if (sure != null)
            {
                if (IsBack(k)) { sure = null; snd.Play("back"); }
                else if (k == Key.Z || k == Key.Enter) { var go = sureDo; sure = null; go(); }
                return;
            }
            if (IsBack(k))
            {
                snd.Play("back");
                if (busy) return;
                note = "";
                if (state == "servers" || state == "duels") Go("title"); else if (state == "seek") QuitDuel(); else if (state == "mine") Go("create"); else if (state == "draft") Go("mine"); else if (state == "getsong") Go(wantedExit); else if (state == "pick") Go("draft"); else if (state == "song") Go("songs"); else if (state == "level" || state == "user") GoBack(); else if (state == "server") OpenServers(); else if (state == "owner") Go("server"); else if (state == "players") LeavePlayers(); else OpenPlayers(sought, foundPage);
                return;
            }
            var rows = Rows();
            sel = Min(sel, rows.Count - 1);
            if (tiles.Count > 1 && Way(k) >= 0) { Step(Way(k)); return; }
            if (busy || !Choose(k, rows.Count)) return;
            rows[sel].act();
        }

        string sure;                                     // a question that needs a yes
        Action sureDo;
        void Sure(string question, Action yes) { sure = question; sureDo = yes; }

        void Forget(ServerEntry s) { s.token = ""; s.user = ""; s.me = null; shared = ""; net.Save(); sel = 0; }

        // ------------------------------------------------------------- drawing
        static readonly Col RED = (255, 120, 100);

        void DrawRows(Surf s, List<Row> rows, int x, int y, int w, int step = 17, int first = 0)
        {
            sel = Max(0, Min(sel, rows.Count - 1));
            foreach (var (i, r) in Each(rows))
            {
                int at = i + first, ry = y + i * step;
                Hot(x, ry, w, step, Key.Enter, () => sel = at);
                bool on = i == sel;
                Wide(s, x + 1, ry + 1, w - 2, step - 3, r.col ?? (112, 100, 178), on, r.word, r.value);
            }
        }

        void DrawNote(Surf s, int y = 240)
        {
            if (busy) { Text(s, "ONE MOMENT" + new string('.', 1 + (int)(t * 4) % 3), 240, y, AMBER, 1, 'c'); return; }
            foreach (var (i, ln) in Each(Wrap(note, 76))) Text(s, ln, 240, y + i * 10, noteBad ? RED : TEAL, 1, 'c');
        }

        static void Tick(Surf s, int x, int y) { s.Circle(INK, x, y, 6); s.Circle(TEAL, x, y, 5); s.Line(CREAM, x - 2, y, x - 1, y + 2, 1); s.Line(CREAM, x - 1, y + 2, x + 3, y - 2, 1); }

        static string Size(long bytes) => bytes >= 1L << 30 ? Tidy(bytes / (double)(1 << 30)) + " GB" : Tidy(bytes / 1048576.0) + " MB";
        static string Tidy(double v) => v.ToString(v < 10 && v != Floor(v) ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>"500 MB", "2GB" or just "500", in megabytes; -1 if it is none of those.</summary>
        static long Megabytes(string s)
        {
            s = s.Replace(" ", "");
            bool big = s.EndsWith("GB");
            if (big || s.EndsWith("MB")) s = s.Substring(0, s.Length - 2);
            return double.TryParse(s, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var v) && v < 1e8 ? (long)Round(v * (big ? 1024 : 1)) : -1;
        }

        void DrawOnline(Surf s)
        {
            bool one = page_ != null && (state == "level" || state == "rate" || state == "talk2" || state == "board" && !boardStars);
            int sky = one ? SkyOf(page_.Int("look"), Said(page_, "name", 24)) : state == "draft" || state == "publish" ? SkyOf(work.d.Look, work.name) : 1;
            Backdrop(s, sky); Shade(s, state == "level" || state == "draft" ? 0.25 : sky == 1 ? 0.5 : 0.62);
            var q = net.Now;
            var rows = state == "moving" || state == "form" || state == "twofa" || state == "codes" || state == "browse" || state == "rate" || state == "talk2" || state == "board" || state == "files" || state == "songs" || state == "publish" ? null : Rows();
            switch (state)
            {
                case "servers": DrawServers(s, rows); break;
                case "server": DrawServer(s, q, rows); break;
                case "form": DrawForm(s); break;
                case "twofa": DrawTwofa(s); break;
                case "mine": DrawMine(s, rows); break;
                case "draft": DrawDraft(s, rows); break;
                case "getsong": DrawGetSong(s, rows); break;
                case "publish": DrawPublish(s); break;
                case "pick": DrawPick(s, rows); break;
                case "files": DrawFiles(s); break;
                case "songs": DrawSongs(s); break;
                case "song": DrawSong(s, rows); break;
                case "moving": DrawMoving(s); break;
                case "level": DrawLevel(s, rows); break;
                case "user": DrawPerson(s, rows); break;
                case "duels": DrawDuels(s, rows); break;
                case "seek": DrawSeek(s, rows); break;
                case "browse": DrawBrowse(s); break;
                case "rate": DrawRate(s); break;
                case "talk2": DrawTalk2(s); break;
                case "board": DrawBoard(s); break;
                case "codes": DrawCodes(s); break;
                case "owner":
                    Heading(s, "OWNER TOOLS", 240, 8);
                    Panel(s, 60, 32, 360, 200, AMBER);
                    Text(s, Clean(tools.Str("name", ""), 40), 240, 42, AMBER, 1, 'c');
                    double part = tools.Long("used") / (double)Max(1, tools.Long("serverMb") << 20);
                    Text(s, "STORED: " + Size(tools.Long("used")) + " OF " + Size(tools.Long("serverMb") << 20), 78, 60, DIM);
                    Bar(s, 290, 61, 112, 5, part, part > 0.9 ? EMBER : TEAL);
                    DrawRows(s, rows, 70, 78, 340, 18);
                    DrawNote(s);
                    break;
                case "players":
                    Heading(s, "PLAYERS", 240, 8);
                    Text(s, foundAll + (sought == "" ? "" : " LIKE " + sought), 466, 12, TEAL, 1, 'r');
                    Panel(s, 90, 30, 300, 14 + rows.Count * 14, AMBER);
                    DrawRows(s, rows, 98, 37, 284, 14);
                    DrawNote(s, 258);
                    break;
                case "player":
                    Heading(s, picked.Str("name", ""), 240, 8);
                    Panel(s, 90, 32, 300, 66, TEAL);
                    Art.Icon(s, 122, 74, 2, t, Mod(picked.Int("look"), Icons.LOOKS.Length), Mod(picked.Int("tint"), Icons.TINTS.Length));
                    Text(s, Clean(picked.Str("status", ""), 40) is var words && words == "" ? "NO STATUS." : words, 150, 44, words == "" ? DIM : CREAM);
                    Text(s, "STORED: " + Size(picked.Long("used")) + " OF " + Size(picked.Long("limit")), 150, 60, DIM);
                    Text(s, (picked.Yes("online") ? "PLAYING NOW" : "NOT PLAYING") + (picked.Yes("verified") ? "   VERIFIED CREATOR" : ""), 150, 76, picked.Yes("online") ? TEAL : DIM);
                    Panel(s, 90, 104, 300, 16 + rows.Count * 18, AMBER);
                    DrawRows(s, rows, 98, 112, 284, 18);
                    DrawNote(s);
                    break;
            }
            DrawSure(s);
        }

        void DrawSure(Surf s)
        {
            if (sure == null) return;
            zones.Clear();
            var asks = Wrap(sure, 44).ToList();
            int more = Max(0, asks.Count - 2) * 11, y0 = 96 - more / 2, yes = y0 + 44 + more;
            Panel(s, 90, y0, 300, 62 + more, EMBER);
            foreach (var (i, ln) in Each(asks)) Text(s, ln, 240, y0 + 12 + i * 11, CREAM, 1, 'c');
            Hot(140, yes - 4, 100, 16, Key.Enter); Hot(240, yes - 4, 100, 16, Key.Esc);
            Text(s, Tip("Z YES", "{OK} YES"), 190, yes, EMBER, 1, 'c'); Text(s, Tip("X NO", "{BACK} NO"), 290, yes, CREAM, 1, 'c');
        }

        void DrawServers(Surf s, List<Row> rows)
        {
            Heading(s, "SERVERS", 240, 8);
            sel = Max(0, Min(sel, rows.Count - 1));
            int n = net.servers.Count, show = 4, top = Max(0, Min(n - show, Min(sel, n - 1) - 1));
            for (int i = top; i < Min(n, top + show); i++)
            {
                var q = net.servers[i];
                int at = i, y = 32 + (i - top) * 40;
                bool on = i == sel;
                Hot(30, y, 420, 38, Key.Enter, () => sel = at);
                Panel(s, 30, y, 420, 37, on ? AMBER : i == net.active ? TEAL : DIM);
                Col light = q.state == "up" ? (110, 220, 90) : q.state == "down" ? RED : AMBER;
                s.Circle(INK, 48, y + 18, 6); s.Circle(light, 48, y + 18, 4);
                Text(s, q.name, 62, y + 9, on ? AMBER : CREAM);
                Text(s, q.SignedIn ? "SIGNED IN AS " + q.user : q.address, 62, y + 21, q.SignedIn ? TEAL : DIM);
                Text(s, q.state == "up" ? q.words != "" ? q.words : q.online + " PLAYING NOW" : q.state == "down" ? q.words == "" ? "OFFLINE" : q.words : "LOOKING...", 438, y + 9, light, 1, 'r');
                if (q.state == "up") Text(s, q.players + (q.players == 1 ? " ACCOUNT" : " ACCOUNTS"), 438, y + 21, DIM, 1, 'r');
            }
            if (n == 0) { Panel(s, 100, 70, 280, 50); Text(s, "YOUR LIST IS EMPTY.", 240, 84, CREAM, 1, 'c'); Text(s, "ADD A SERVER TO PLAY WITH OTHERS.", 240, 98, DIM, 1, 'c'); }
            if (n > show) { s.Fill(DARK, 456, 34, 4, 154); s.Fill(TEAL, 456, 34 + 154 * top / n, 4, 154 * show / n); }
            for (int i = n; i < rows.Count; i++)
            {
                int at = i, wide = rows.Count - n == 1 ? 420 : 207, x = i == n ? 30 : 243;
                Hot(x, 196, wide, 28, Key.Enter, () => sel = at);
                Panel(s, x, 196, wide, 27, i == sel ? AMBER : TEAL);
                Text(s, rows[i].word, x + wide / 2, 206, i == sel ? AMBER : CREAM, 1, 'c');
            }
            DrawNote(s, 232);
            Text(s, Tip("UP/DOWN CHOOSE   Z OPEN   X BACK", "STICK CHOOSES   {OK} OPEN   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        void DrawServer(Surf s, ServerEntry q, List<Row> rows)
        {
            Heading(s, q.name.Length > 34 ? q.name.Substring(0, 34) : q.name, 240, 8, q.name.Length > 28 ? 1 : 2);
            Panel(s, 16, 32, 218, 200, q.state == "up" ? TEAL : EMBER);
            Text(s, q.state == "up" ? q.online + " PLAYING NOW" : q.state == "down" ? q.words : "LOOKING...", 28, 42, q.state == "up" ? TEAL : RED);
            if (q.state == "up") Text(s, q.players + (q.players == 1 ? " ACCOUNT" : " ACCOUNTS"), 222, 42, DIM, 1, 'r');
            int y = 58;
            foreach (var ln in Wrap(q.message, 32)) { Text(s, ln, 28, y); y += 11; }
            y = Max(y + 6, 76);
            if (q.SignedIn && q.me != null)
            {
                Art.Icon(s, 48, y + 26, 2, t);
                Text(s, q.user, 74, y + 4, AMBER);
                if (q.me.Yes("verified")) Tick(s, 74 + TextW(q.user) + 10, y + 7);
                string role = q.me.Str("role", "player");
                Text(s, role == "owner" ? "OWNER" : role == "moderator" ? "MODERATOR" : "PLAYER", 74, y + 16, role == "player" ? DIM : EMBER);
                Text(s, q.me.Yes("twoStep") ? "2FA IS ON" : "2FA IS OFF", 74, y + 28, q.me.Yes("twoStep") ? TEAL : RED);
                foreach (var (i, ln) in Each(Wrap(status == "" ? "NO STATUS. SET IT IN YOUR PROFILE." : status, 32))) Text(s, ln, 28, y + 48 + i * 11, status == "" ? DIM : CREAM);
                long used = q.me.Long("used"), limit = q.me.Long("limit");
                Text(s, "YOUR LEVELS", 28, y + 78, DIM); Text(s, Size(used) + " OF " + Size(limit), 222, y + 78, CREAM, 1, 'r');
                Bar(s, 28, y + 90, 194, 5, used / (double)Max(1, limit), TEAL);
                Text(s, "SIGNED IN ON " + q.me.Int("devices") + (q.me.Int("devices") == 1 ? " DEVICE" : " DEVICES"), 28, y + 102, DIM);
            }
            else if (q.state == "up")
            {
                string words = q.needsOwner ? "THIS SERVER HAS NO OWNER YET. IF YOU RUN IT, MAKE AN ACCOUNT AND TYPE THE OWNER CODE IT SHOWS." : "SIGN IN TO SHARE LEVELS, COMMENT, VOTE AND DUEL. YOU CAN PLAY THE MAIN MAPS WITHOUT AN ACCOUNT.";
                foreach (var (i, ln) in Each(Wrap(words, 32))) Text(s, ln, 28, y + i * 11, q.needsOwner ? AMBER : DIM);
            }
            else foreach (var (i, ln) in Each(Wrap(q.Here ? "THIS SERVER RUNS ON THIS COMPUTER, AND IT IS OFF. START THE ARROWYTHM SERVER PROGRAM, THEN TRY AGAIN." : "CHECK THE ADDRESS AND YOUR INTERNET, THEN TRY AGAIN.", 32))) Text(s, ln, 28, y + i * 11, DIM);
            Text(s, q.address.Length > 32 ? q.address.Substring(0, 32) : q.address, 28, 206, DIM);
            Text(s, q.Here ? "ON THIS COMPUTER" : q.pin == "" ? "" : q.pin == "TRUSTED" ? "SECURE CONNECTION" : "SECURE. KEY " + q.pin.Substring(0, Min(12, q.pin.Length)), 28, 217, TEAL);
            Panel(s, 240, 32, 224, 16 + rows.Count * 19, AMBER);
            DrawRows(s, rows, 247, 40, 210, 19);
            DrawNote(s, 239);
            if (note == "" && !busy) Text(s, Tip("UP/DOWN CHOOSE   Z OK   X BACK", "STICK CHOOSES   {OK} OK   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        // --------------------------------------------------------------- forms
        class Box
        {
            public readonly string id, label;
            public readonly int max;
            public string text = "";
            public bool spare;                           // may stay empty
            public bool secret, tick;                    // secret: shown as stars, with capitals kept; tick: a yes or no
            public Box(string id, string label, int max) { this.id = id; this.label = label; this.max = max; }
        }
        static Box Hidden(string id, string label) => new Box(id, label, 128) { secret = true };

        string formTitle, formBack, formOk;
        Action<Obj> formDo;
        List<Box> boxes = new List<Box>();

        string formFoot = "";                            // a small line under the form
        void OpenForm(string title, string back, string ok, Action<Obj> act, params Box[] b)
        {
            Go("form");
            formTitle = title; formBack = back; formOk = ok; formDo = act; boxes = b.ToList(); note = ""; formFoot = "";
        }

        /// <summary>What was typed. Passwords leave the screen's memory as soon as the form closes.</summary>
        Obj Filled() { var o = new Obj(); foreach (var b in boxes) if (b.tick) o[b.id] = b.text != ""; else o[b.id] = b.secret ? b.text : b.text.Trim(); return o; }
        void CloseForm() { foreach (var b in boxes) if (b.secret) b.text = ""; string to = formBack; Go(to); }

        void FormKey(Key k)
        {
            if (k == Key.Esc || pad != null && k == Key.X) { if (busy) return; snd.Play("back"); note = ""; CloseForm(); return; }
            if (busy) return;
            var b = sel < boxes.Count ? boxes[sel] : null;
            if (k == Key.Erase) { if (b != null && !b.tick && b.text.Length > 0) b.text = b.text.Substring(0, b.text.Length - 1); return; }
            bool typing = b != null && !b.tick && pad == null;
            if (k == Key.Up || k == Key.Down || k == Key.Tab) { sel = Mod(sel + (k == Key.Up ? -1 : 1), boxes.Count + 1); snd.Play("move"); return; }
            if (b != null && b.tick && (k == Key.Space || k == Key.Enter || k == Key.Z)) { b.text = b.text == "" ? "YES" : ""; snd.Play("ok"); return; }
            if (k != Key.Enter && (typing || k != Key.Z && k != Key.Space)) return;
            if (sel < boxes.Count - 1 || b != null && boxes.Any(q => !q.tick && !q.spare && q.text == "")) { sel++; snd.Play("move"); return; }
            snd.Play("ok");
            formDo(Filled());
        }

        void FormChar(char c)
        {
            if (busy || state == "form" && sel >= boxes.Count) return;
            if (state == "twofa") { if (c >= '0' && c <= '9' && draft.Length < 6) { draft += c; snd.Play("move"); } return; }
            var b = boxes[sel];
            if (b.tick || b.text.Length >= b.max) return;
            if (b.secret) { if (c < ' ' || c == 127 || c >= 0xE000 && c < 0xF900) return; }
            else { c = char.ToUpperInvariant(c); if (c != ' ' && !Words.FONT.ContainsKey(c)) return; }
            b.text += c;
            snd.Play("move");
        }

        void DrawForm(Surf s)
        {
            sel = Max(0, Min(sel, boxes.Count));
            int high = 58 + boxes.Sum(b => b.tick ? 18 : 28), y = Max(24, 122 - high / 2);
            Panel(s, 80, y, 320, high, AMBER);
            Text(s, formTitle, 240, y + 11, AMBER, 1, 'c');
            y += 27;
            foreach (var (i, b) in Each(boxes))
            {
                int at = i;
                bool on = i == sel;
                if (b.tick)
                {
                    Hot(92, y, 296, 16, () => { sel = at; FormKey(Key.Enter); });
                    s.Fill(on ? AMBER : DIM, 96, y + 2, 11, 11); s.Fill(DARK, 98, y + 4, 7, 7);
                    if (b.text != "") s.Fill(TEAL, 99, y + 5, 5, 5);
                    Text(s, b.label, 114, y + 4, on ? AMBER : CREAM);
                    y += 18;
                    continue;
                }
                Hot(92, y, 296, 27, () => { sel = at; snd.Play("move"); });
                Text(s, b.label, 96, y, on ? AMBER : DIM);
                s.Fill(on ? AMBER : FADED, 94, y + 9, 292, 15); s.Fill((24, 20, 46), 95, y + 10, 290, 13);
                string shown = b.secret ? new string('*', b.text.Length) : b.text;
                if (on && t % 0.8 < 0.45) shown += "-";
                if (shown.Length > 47) shown = shown.Substring(shown.Length - 47);
                Text(s, shown, 99, y + 13);
                y += 28;
            }
            bool ready = sel == boxes.Count;
            Hot(140, y + 2, 96, 18, () => { sel = boxes.Count; FormKey(Key.Enter); }); Hot(244, y + 2, 96, 18, Key.Esc);
            Round(s, INK, 139, y + 1, 98, 20); Round(s, ready ? AMBER : TEAL_D, 140, y + 2, 96, 17);
            Text(s, formOk, 188, y + 7, CREAM, 1, 'c');
            Round(s, INK, 243, y + 1, 98, 20); Round(s, (96, 60, 80), 244, y + 2, 96, 17);
            Text(s, "CANCEL", 292, y + 7, CREAM, 1, 'c');
            if (formFoot != "" && note == "" && !busy) Text(s, formFoot, 240, Min(248, y + 36), DIM, 1, 'c');
            DrawNote(s, Min(248, y + 36));
        }

        // ------------------------------------------------------------ accounts
        void SignedIn(Obj o)
        {
            var s = net.Now;
            s.token = o.Str("token", ""); s.me = o.Sub("me"); s.user = Clean(s.me.Str("name", ""), 15); shared = ""; pingAt = 0;
            net.Save();
        }

        /// <summary>Send a form. When the server asks for a 2FA code, the form grows a box for it.</summary>
        void SendForm(string path, Obj body, Action<Obj> yes)
        {
            Ask("POST", path, body, yes, (code, words) =>
            {
                if (code == "need_code" && boxes.All(b => b.id != "code")) { boxes.Add(new Box("code", "2FA CODE, OR A RECOVERY CODE", 12)); sel = boxes.Count - 1; }
                else if (code == "bad_code") foreach (var b in boxes) if (b.id == "code") { b.text = ""; sel = boxes.IndexOf(b); }
                Tell(words, code != "need_code");
            });
        }

        void SignInForm() => OpenForm("SIGN IN", "server", "SIGN IN", b => SendForm("/v1/login", b, o => { SignedIn(o); CloseForm(); Tell("WELCOME BACK, " + net.Now.user + "!"); }), new Box("name", "NAME", 15), Hidden("password", "PASSWORD"));

        void RegisterForm()
        {
            var list = new List<Box> { new Box("name", "NAME  (3 TO 15 LETTERS OR NUMBERS)", 15) { text = playerName == "PLAYER" ? "" : playerName }, Hidden("password", "PASSWORD  (AT LEAST 8 LETTERS)"), Hidden("again", "THE SAME PASSWORD AGAIN") };
            if (net.Now.needsOwner) list.Add(new Box("ownerCode", "OWNER CODE  (LEAVE EMPTY UNLESS YOU RUN IT)", 40) { secret = true });
            list.Add(new Box("terms", "I WILL BE KIND, AND SHARE ONLY WHAT IS MINE", 3) { tick = true });
            OpenForm("MAKE AN ACCOUNT", "server", "MAKE IT", b =>
            {
                if (b.Str("password") != b.Str("again")) { Tell("THE TWO PASSWORDS ARE DIFFERENT.", true); return; }
                if (!b.Yes("terms")) { Tell("TICK THE PROMISE FIRST.", true); return; }
                b.Remove("again");
                SendForm("/v1/register", b, o => { SignedIn(o); if (playerName == "PLAYER") { playerName = net.Now.user; Save(); } CloseForm(); Tell("WELCOME, " + net.Now.user + "! TURN ON 2FA TO KEEP YOUR ACCOUNT SAFE."); });
            }, list.ToArray());
        }

        void PasswordForm() => OpenForm("CHANGE PASSWORD", "server", "CHANGE", b =>
        {
            if (b.Str("next") != b.Str("again")) { Tell("THE TWO NEW PASSWORDS ARE DIFFERENT.", true); return; }
            b.Remove("again");
            SendForm("/v1/password", b, o => { SignedIn(o); CloseForm(); Tell("DONE. EVERY OTHER DEVICE WAS SIGNED OUT."); });
        }, Hidden("password", "PASSWORD NOW"), Hidden("next", "NEW PASSWORD"), Hidden("again", "NEW PASSWORD AGAIN"));

        void Prove(string title, string path, Action<Obj> then) => OpenForm(title, "server", "OK", b => SendForm(path, b, then), Hidden("password", "YOUR PASSWORD"));

        void AddServer() => OpenForm("ADD A SERVER", "servers", "ADD", b =>
        {
            string a = Net.Address(b.Str("address"));
            if (a == null) { Tell("THAT IS NOT AN ADDRESS. TRY EXAMPLE.COM OR 1.2.3.4:7777.", true); return; }
            if (net.servers.Any(q => q.address == a)) { Tell("THAT SERVER IS ALREADY IN YOUR LIST.", true); return; }
            if (net.servers.Count >= 50) { Tell("YOUR LIST IS FULL.", true); return; }
            var s = new ServerEntry { address = a, name = a };
            busy = true; note = "";
            net.Ask(s, "GET", "/v1/info", null, o =>
            {
                busy = false;
                if (o.Str("game") != "arrowythm") { Tell("THAT IS NOT AN ARROWYTHM SERVER.", true); return; }
                s.name = Clean(o.Str("name", a), 40);
                net.servers.Add(s); net.Save();
                CloseForm(); sel = net.servers.Count - 1; lookAt = -99;
                Tell("ADDED " + s.name + ".");
            }, (code, words) => { busy = false; Tell(words, true); });
        }, new Box("address", "ADDRESS, LIKE EXAMPLE.COM OR 1.2.3.4:7777", 110));

        // ----------------------------------------------------------------- 2FA
        string secret;
        bool[,] square;
        List<string> recovery = new List<string>();

        void Start2fa() => Prove("TURN ON 2FA", "/v1/2fa/start", o =>
        {
            CloseForm();
            secret = new string(o.Str("secret", "").Where(c => c >= 'A' && c <= 'Z' || c >= '2' && c <= '7').ToArray());
            square = Qr.Make("otpauth://totp/Arrowythm:" + net.Now.user + "?secret=" + secret + "&issuer=Arrowythm");
            Go("twofa"); draft = "";
        });

        void TwofaKey(Key k)
        {
            if (k == Key.Esc || pad != null && k == Key.X) { if (busy) return; snd.Play("back"); secret = null; note = ""; Go("server"); return; }
            if (busy) return;
            if (k == Key.Erase) { if (draft.Length > 0) draft = draft.Substring(0, draft.Length - 1); return; }
            if (k != Key.Enter) return;
            if (draft.Length < 6) { Tell("TYPE THE 6 DIGITS FIRST.", true); return; }
            Ask("POST", "/v1/2fa/confirm", new Obj { ["code"] = draft }, o =>
            {
                recovery = o.List("recovery").OfType<string>().Select(c => Clean(c, 12)).ToList();
                secret = null; draft = "";
                Go("codes"); note = "";
            }, (code, words) => { draft = ""; Tell(words, true); });
        }

        void DrawTwofa(Surf s)
        {
            Heading(s, "TURN ON 2FA", 240, 8);
            const int k = 5;
            s.Fill((255, 255, 255), 14, 32, Qr.SIZE * k + 24, Qr.SIZE * k + 24);
            for (int x = 0; x < Qr.SIZE; x++) for (int y = 0; y < Qr.SIZE; y++) if (square[x, y]) s.Fill((0, 0, 0), 26 + x * k, 44 + y * k, k, k);
            Panel(s, 230, 32, 236, 209, TEAL);
            foreach (var (i, ln) in Each(Wrap("1. OPEN AN AUTHENTICATOR APP ON YOUR PHONE.", 35).Concat(Wrap("2. SCAN THE SQUARE, OR TYPE THIS KEY:", 35)))) Text(s, ln, 242, 44 + i * 12);
            foreach (var (i, part) in Each(Enumerable.Range(0, secret.Length / 4).Select(i => secret.Substring(i * 4, 4)))) Text(s, part, 262 + i % 4 * 44, 98 + i / 4 * 14, AMBER);
            Hot(262, 126, 170, 14, () => { onCopy(secret); Tell("KEY COPIED."); });
            Text(s, "CLICK HERE TO COPY THE KEY", 348, 129, DIM, 1, 'c');
            foreach (var (i, ln) in Each(Wrap("3. TYPE THE 6 DIGITS THE APP SHOWS:", 35))) Text(s, ln, 242, 150 + i * 12);
            for (int i = 0; i < 6; i++)
            {
                s.Fill(i == draft.Length ? AMBER : FADED, 264 + i * 28, 172, 24, 26); s.Fill((24, 20, 46), 265 + i * 28, 173, 22, 24);
                if (i < draft.Length) Text(s, draft[i].ToString(), 271 + i * 28, 178, CREAM, 2);
            }
            Hot(262, 206, 80, 20, Key.Enter); Hot(352, 206, 80, 20, Key.Esc);
            Round(s, TEAL_D, 262, 206, 80, 18); Text(s, "TURN ON", 302, 211, CREAM, 1, 'c');
            Round(s, (96, 60, 80), 352, 206, 80, 18); Text(s, "CANCEL", 392, 211, CREAM, 1, 'c');
            DrawNote(s, 254);
        }

        void CopyCodes() { onCopy(string.Join("\n", recovery)); Tell("COPIED. PASTE THEM SOMEWHERE SAFE."); }

        void DrawCodes(Surf s)
        {
            Heading(s, "2FA IS ON!", 240, 8);
            Panel(s, 70, 32, 340, 200, TEAL);
            foreach (var (i, ln) in Each(Wrap("IF YOU EVER LOSE YOUR PHONE, ONE OF THESE CODES WILL LET YOU IN. EACH WORKS ONCE. SAVE THEM NOW: THEY ARE NEVER SHOWN AGAIN.", 52))) Text(s, ln, 240, 44 + i * 12, CREAM, 1, 'c');
            foreach (var (i, c) in Each(recovery)) { int x = i % 2 == 0 ? 165 : 315, y = 92 + i / 2 * 22; Round(s, (24, 20, 46), x - 66, y - 5, 132, 18); Text(s, c, x, y, AMBER, 1, 'c'); }
            foreach (var (i, word) in Each(new[] { "I SAVED THEM", "COPY THEM" }))
            {
                int at = i, x = 110 + i * 136;
                Hot(x, 192, 124, 24, Key.Enter, () => sel = at);
                Round(s, INK, x - 1, 191, 126, 26); Round(s, i == sel ? AMBER : TEAL_D, x, 192, 124, 23); Round(s, i == sel ? (92, 62, 30) : (30, 60, 70), x + 2, 194, 120, 19);
                Text(s, word, x + 62, 200, i == sel ? AMBER : CREAM, 1, 'c');
            }
            DrawNote(s);
        }

        // --------------------------------------------------------- owner tools
        Obj tools = new Obj(), picked = new Obj();
        List<Obj> found = new List<Obj>();
        int foundAll, foundPage;
        string sought = "";

        void OpenOwner() => Ask("GET", "/v1/owner/settings", null, o => { tools = o; Go("owner"); note = ""; });
        void LeavePlayers() { if (net.Now.me != null && net.Now.me.Str("role") == "owner") OpenOwner(); else Go("server"); }

        void Setting(string id, object v) => Ask("POST", "/v1/owner/settings", new Obj { [id] = v }, o => { tools = o; if (state == "form") CloseForm(); Tell("SAVED."); });

        void OneBox(string title, string id, string now, int max) => OpenForm(title, "owner", "SAVE", b =>
        {
            string words = b.Str("v", "");
            if (!id.EndsWith("Mb")) { Setting(id, words); return; }
            long mb = Megabytes(words);
            if (mb < 0) Tell("TYPE A SIZE, LIKE 500 MB OR 2 GB.", true); else Setting(id, mb);
        }, new Box("v", id.EndsWith("Mb") ? "SIZE" : "TEXT", max) { text = now == null ? "" : Clean(now, max) });

        void OpenPlayers(string q, int page) => Ask("GET", "/v1/owner/players?page=" + page + "&q=" + Uri.EscapeDataString(q), null, o =>
        {
            found = o.List("players").OfType<Obj>().Take(10).ToList(); foundAll = o.Int("total"); foundPage = page; sought = q;
            Go("players"); note = "";
        });

        void Change(string what, Obj more = null)
        {
            var b = more ?? new Obj();
            b["name"] = picked.Str("name"); b["do"] = what;
            Ask("POST", "/v1/owner/player", b, o =>
            {
                foreach (var p in o) picked[p.Key] = p.Value;
                picked["banned"] = what == "ban" || what != "unban" && picked.Yes("banned");
                if (what == "limit") picked["limit"] = (double)(b.Long("mb") << 20);
                if (state == "form") CloseForm();
                Tell("DONE.");
            });
        }

        void BanForm() => OpenForm("BAN " + picked.Str("name"), "player", "BAN", b =>
        {
            if (!double.TryParse(b.Str("days", ""), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var days)) { Tell("HOW MANY DAYS? TYPE A NUMBER.", true); return; }
            Change("ban", new Obj { ["hours"] = days * 24, ["why"] = b.Str("why", "") });
        }, new Box("days", "HOW MANY DAYS", 5) { text = "1" }, new Box("why", "WHY  (THE PLAYER SEES THIS)", 60));
    }
}
