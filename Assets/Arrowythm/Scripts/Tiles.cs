// Big buttons with pictures on them, the pages built from them, and the settings of a level.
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
        static readonly Col GREEN = (92, 196, 70), BLUE = (70, 130, 220), PINK = (214, 76, 140), VIOLET = (140, 88, 208), GOLD = (206, 146, 34), SLATE = (112, 108, 146), RUST = (206, 72, 60);

        // where each choice of a page of buttons is, so the arrow keys can move between them
        readonly List<(int i, int x, int y)> tiles = new List<(int, int, int)>();

        /// <summary>Moves to the nearest button that way.</summary>
        void Step(int way)
        {
            var me = tiles.FirstOrDefault(q => q.i == sel);
            int hit = -1;
            double least = 1e9;
            foreach (var q in tiles)
            {
                if (q.i == sel) continue;
                double dx = q.x - me.x, dy = q.y - me.y;
                double along = way == LEFT ? -dx : way == RIGHT ? dx : way == UP ? -dy : dy, side = way == LEFT || way == RIGHT ? Abs(dy) : Abs(dx);
                if (along < 6) continue;
                double far = along + side * 2;
                if (far < least) { least = far; hit = q.i; }
            }
            if (hit < 0) { snd.Play("back"); return; }
            sel = hit;
            snd.Play("move");
        }

        /// <summary>A square button with a picture, and its name underneath.</summary>
        void Tile(Surf s, List<Row> rows, int i, int x, int y, int size, string word = null)
        {
            var r = rows[i];
            bool on = i == sel;
            int h = size / 2 + 2;
            Hot(x - h, y - h, h * 2, h * 2 + 12, Key.Enter, () => sel = i);
            tiles.Add((i, x, y));
            Button(s, x, y, size, r.col ?? SLATE, on);
            Sign(s, r.icon, x, y);
            Text(s, word ?? r.word, x, y + h + (on ? 7 : 5), on ? AMBER : CREAM, 1, 'c');
        }

        /// <summary>A long button with words on it.</summary>
        void Wide(Surf s, int x, int y, int w, int h, Col col, bool on, string word, string value = "", Col? ink = null)
        {
            Round(s, INK, x - 1, y - 1, w + 2, h + 3);
            Round(s, on ? CREAM : Mix(col, INK, 0.3), x, y, w, h);
            Round(s, Mix(col, INK, on ? 0.15 : 0.45), x + 1, y + 1, w - 2, h - 2);
            s.Fill(Mix(col, CREAM, on ? 0.45 : 0.12), x + 5, y + 2, w - 10, 1);
            int ty = y + (h - 7) / 2;
            if (value == "") Text(s, word, x + w / 2, ty, ink ?? CREAM, 1, 'c');
            else { Text(s, word, x + 10, ty, ink ?? CREAM); Text(s, value, x + w - 9, ty, Mix(col, CREAM, 0.65), 1, 'r'); }
        }

        /// <summary>News in a box of its own, over whatever is at the bottom of a page.</summary>
        void Note(Surf s, int y = 238)
        {
            if (!busy && note == "") return;
            var lines = Wrap(busy ? "ONE MOMENT" + new string('.', 1 + (int)(t * 4) % 3) : note, 66).Take(2).ToList();
            int w = lines.Max(l => TextW(l)) + 28, h = 13 + lines.Count * 11;
            y -= (lines.Count - 1) * 6;
            Panel(s, 240 - w / 2, y, w, h, busy ? AMBER : noteBad ? RED : TEAL);
            for (int i = 0; i < lines.Count; i++) Text(s, lines[i], 240, y + 8 + i * 11, busy ? AMBER : noteBad ? RED : CREAM, 1, 'c');
        }

        void Sign(Surf s, string id, int x, int y)
        {
            void Hearts(Col c, bool split)
            {
                foreach (var (k, col) in new[] { (2, INK), (0, c) }) { s.Circle(col, x - 4, y - 3, 5 + k); s.Circle(col, x + 4, y - 3, 5 + k); s.Poly(col, new PL { { x - 9 - k, y - 1 }, { x + 9 + k, y - 1 }, { x, y + 9 + k } }); }
                if (split) s.Line(INK, x, y - 6, x - 2, y - 2, 2);
                if (split) { s.Line(INK, x - 2, y - 2, x + 2, y + 2, 2); s.Line(INK, x + 2, y + 2, x, y + 8, 2); } else s.Fill((255, 255, 255), x - 6, y - 6, 3, 2);
            }
            switch (id)
            {
                case "heart": Hearts((255, 110, 150), false); break;
                case "split": Hearts((170, 160, 196), true); break;
                case "talk":
                    Round(s, INK, x - 11, y - 9, 22, 16); s.Poly(INK, new PL { { x - 7, y + 5 }, { x + 1, y + 5 }, { x - 7, y + 12 } });
                    Round(s, CREAM, x - 9, y - 7, 18, 12); s.Poly(CREAM, new PL { { x - 5, y + 4 }, { x - 1, y + 4 }, { x - 5, y + 8 } });
                    for (int i = -1; i < 2; i++) s.Fill(INK, x + i * 5 - 1, y - 2, 2, 2);
                    break;
                case "bin":
                    s.Fill(INK, x - 10, y - 9, 20, 5); s.Fill(INK, x - 8, y - 5, 16, 16); s.Fill(INK, x - 4, y - 12, 8, 4);
                    s.Fill(CREAM, x - 8, y - 7, 16, 2); s.Fill(CREAM, x - 2, y - 10, 4, 2); s.Fill(CREAM, x - 6, y - 3, 12, 12);
                    for (int i = -1; i < 2; i++) s.Fill(INK, x + i * 4 - 1, y - 1, 1, 8);
                    break;
                case "crown":
                    s.Poly(INK, new PL { { x - 13, y + 9 }, { x - 13, y - 9 }, { x - 5, y - 3 }, { x, y - 12 }, { x + 5, y - 3 }, { x + 13, y - 9 }, { x + 13, y + 9 } });
                    s.Poly((255, 236, 150), new PL { { x - 10, y + 6 }, { x - 10, y - 4 }, { x - 5, y + 1 }, { x, y - 8 }, { x + 5, y + 1 }, { x + 10, y - 4 }, { x + 10, y + 6 } });
                    s.Fill(EMBER, x - 1, y + 2, 3, 3); s.Fill(TEAL, x - 7, y + 3, 2, 2); s.Fill(TEAL, x + 6, y + 3, 2, 2);
                    break;
                case "pencil":
                    s.Line(INK, x - 8, y + 8, x + 8, y - 8, 9); s.Line((255, 220, 120), x - 5, y + 5, x + 6, y - 6, 5); s.Line((255, 140, 150), x + 6, y - 6, x + 8, y - 8, 5);
                    s.Poly(INK, new PL { { x - 13, y + 13 }, { x - 10, y + 2 }, { x - 2, y + 10 } }); s.Poly(CREAM, new PL { { x - 11, y + 11 }, { x - 8, y + 4 }, { x - 4, y + 8 } });
                    break;
                case "note":
                    foreach (var (k, c) in new[] { (2, INK), (0, CREAM) }) { s.Circle(c, x - 6, y + 6, 4 + k); s.Circle(c, x + 6, y + 4, 4 + k); s.Fill(c, x - 4 - k, y - 9 - k, 3 + 2 * k, 15 + k); s.Fill(c, x + 8 - k, y - 11 - k, 3 + 2 * k, 15 + k); s.Poly(c, new PL { { x - 4 - k, y - 10 - k }, { x + 11 + k, y - 13 - k }, { x + 11 + k, y - 7 + k }, { x - 4 - k, y - 4 + k } }); }
                    break;
                case "globe":
                    s.Circle(INK, x, y, 12); s.Circle((130, 200, 255), x, y, 10); s.Circle(CREAM, x, y, 10, 1); s.Fill(CREAM, x, y - 10, 1, 20); s.Fill(CREAM, x - 10, y, 20, 1); s.Circle(CREAM, x, y, 5, 1);
                    break;
                case "up":
                    s.Poly(INK, new PL { { x, y - 16 }, { x + 15, y }, { x + 7, y }, { x + 7, y + 8 }, { x - 7, y + 8 }, { x - 7, y }, { x - 15, y } }); s.Poly(CREAM, new PL { { x, y - 12 }, { x + 10, y - 2 }, { x + 4, y - 2 }, { x + 4, y + 5 }, { x - 4, y + 5 }, { x - 4, y - 2 }, { x - 10, y - 2 } });
                    s.Fill(INK, x - 14, y + 9, 28, 6); s.Fill(CREAM, x - 12, y + 11, 24, 2);
                    break;
                case "down":
                    s.Poly(INK, new PL { { x, y + 9 }, { x + 15, y - 6 }, { x + 7, y - 6 }, { x + 7, y - 14 }, { x - 7, y - 14 }, { x - 7, y - 6 }, { x - 15, y - 6 } }); s.Poly(CREAM, new PL { { x, y + 5 }, { x + 10, y - 4 }, { x + 4, y - 4 }, { x + 4, y - 11 }, { x - 4, y - 11 }, { x - 4, y - 4 }, { x - 10, y - 4 } });
                    s.Fill(INK, x - 14, y + 9, 28, 6); s.Fill(CREAM, x - 12, y + 11, 24, 2);
                    break;
                case "face": Face.Draw(s, x, y, (int)(t * 1.5) % 6, 9); break;
                case "stars": Star(s, x, y, 11, STAR); break;
                case "": case null: break;
                default: HomeSign(s, id, x, y); break;
            }
        }

        /// <summary>The song of a level, along the bottom of its page.</summary>
        void SongBox(Surf s, string title, string artist, int song, params (string name, string value)[] facts)
        {
            Panel(s, 40, 226, 400, 38, TEAL);
            s.Circle(INK, 62, 245, 13); s.Circle(TEAL_D, 62, 245, 12); Sign(s, "note", 62, 245);
            Text(s, title.Length > 28 ? title.Substring(0, 27) + "." : title, 82, 235, AMBER);
            Text(s, song > 0 ? (artist == "" ? "" : "BY " + (artist.Length > 14 ? artist.Substring(0, 14) : artist) + "  ") + "SONG " + song : artist != "" ? "BY " + Brief(artist, 24) : "BUILT INTO THE GAME", 82, 249, DIM);
            for (int i = 0; i < facts.Length; i++) { int x = 272 + i % 2 * 86, y = 235 + i / 2 * 14; Text(s, facts[i].name, x, y, DIM); Text(s, facts[i].value, x + 76, y, CREAM, 1, 'r'); }
        }

        static string Percents(int rate) => rate == 100 ? "" : "SONG AT " + rate + "%";

        // ------------------------------------------------------- a level's page
        void DrawLevel(Surf s, List<Row> rows)
        {
            sel = Max(0, Min(sel, rows.Count - 1));
            var l = page_;
            string name = Said(l, "name", 24), by = Said(l, "by", 15);
            Heading(s, name, 240, TextW(name, 3) < 390 ? 7 : 11, TextW(name, 3) < 390 ? 3 : 2);
            int At(string icon) => rows.FindIndex(r => r.icon == icon);

            int c = At("by"), bw = TextW("BY " + by) + (l.Yes("verified") ? 34 : 18);
            Hot(240 - bw / 2, 33, bw, 16, Key.Enter, () => sel = c); tiles.Add((c, 240, 40));
            Wide(s, 240 - bw / 2, 33, bw, 14, BLUE, sel == c, l.Yes("verified") ? "BY " + by + "   " : "BY " + by);
            if (l.Yes("verified")) Tick(s, 240 + bw / 2 - 12, 40);
            if (l.Yes("dual")) { int x = 240 + bw / 2 + 6; Round(s, INK, x - 1, 32, 36, 17); Round(s, P_COL[1], x, 33, 34, 14); Text(s, "DUAL", x + 17, 37, INK, 1, 'c', false); }
            string about = Said(l, "about", 140);
            var said = Wrap(about, 64).Take(3).ToList();
            if (about != "") { int w = said.Max(q => TextW(q)) + 20; Panel(s, 240 - w / 2, 51, w, 8 + said.Count * 10, DIM); for (int i = 0; i < said.Count; i++) Text(s, said[i], 240, 55 + i * 10, CREAM, 1, 'c'); }

            // how hard on the left, play in the middle, the numbers on the right
            Panel(s, 40, 86, 112, 78, l.Yes("featured") ? AMBER : DIM);
            int face = l.Int("face", -1), f = At("face");
            int hint = Hint(l), shows = hint >= 0 ? -1 : face;
            VotedFace(s, 96, 113, l, 17);
            Text(s, shows < 0 || shows > 5 ? "NOT RATED" : Face.NAMES[shows], 96, 136, shows < 0 || shows > 5 ? DIM : Face.Colour(shows), 1, 'c');
            if (l.Int("stars") > 0) { Star(s, 105, 153, 6, STAR); Text(s, Short(l.Int("stars")), 95, 150, STAR, 1, 'r'); } else Text(s, l.Yes("featured") ? "FEATURED" : hint >= 0 ? "MAKER: " + Face.NAMES[hint] : f >= 0 ? "VOTE" : "NO STARS", 96, 150, l.Yes("featured") ? AMBER : hint >= 0 ? Face.Colour(hint) : DIM, 1, 'c');
            if (f >= 0) { Hot(40, 86, 112, 78, Key.Enter, () => sel = f); tiles.Add((f, 96, 125)); if (sel == f) { Round(s, AMBER, 60, 146, 72, 14); Text(s, "VOTE", 96, 149, INK, 1, 'c', false); } }

            Hot(202, 82, 76, 72, Key.Enter, () => sel = 0); tiles.Add((0, 240, 116));
            bool old = TooNew(l);
            Button(s, 240, 116, 62, old ? SLATE : GREEN, sel == 0);
            if (old) { s.Circle(INK, 240, 105, 13, 5); s.Circle(CREAM, 240, 105, 11, 2); Round(s, INK, 223, 105, 34, 28); Round(s, CREAM, 225, 107, 30, 24); s.Circle(INK, 240, 116, 4); s.Fill(INK, 239, 117, 3, 9); }
            else Sign(s, "play", 238, 116);

            Panel(s, 328, 86, 112, 78, DIM);
            Down(s, 342, 101, TEAL); Text(s, "PLAYS", 352, 98, DIM); Text(s, Short(l.Int("downloads")), 430, 98, CREAM, 1, 'r');
            Heart(s, 342, 116, (240, 96, 160)); Text(s, "LIKES", 352, 113, DIM); Text(s, Short(l.Int("up") - l.Int("down")), 430, 113, CREAM, 1, 'r');
            s.Circle(l.Int("playing") > 0 ? GOOD : DIM, 342, 131, 3); Text(s, "NOW", 352, 128, DIM); Text(s, l.Int("playing").ToString(), 430, 128, l.Int("playing") > 0 ? GOOD : CREAM, 1, 'r');
            Text(s, "NUMBER", 338, 147, DIM); Text(s, Said(l, "id", 12), 430, 147, CREAM, 1, 'r');

            int best = levelBest.TryGetValue(BestId(l.Str("id", "")), out int p) ? p : l.Int("myBest");
            if (old) { Panel(s, 158, 150, 164, 27, RED); Text(s, "UNPLAYABLE", 240, 155, RED, 1, 'c'); Text(s, "(NEED TO UPDATE GAME)", 240, 165, CREAM, 1, 'c'); }
            else Bar(s, 170, 159, 140, 11, best / 100.0, best == 100 ? GOOD : AMBER);
            if (!old) Text(s, best + "%", 240, 161, CREAM, 1, 'c');

            var small = Enumerable.Range(1, rows.Count - 1).Where(i => i != c && i != f).ToList();
            int gap = Min(62, 420 / Max(1, small.Count));
            for (int i = 0; i < small.Count; i++) Tile(s, rows, small[i], 240 - (small.Count - 1) * gap / 2 + i * gap, 192, 26, rows[small[i]].value != "" ? rows[small[i]].value : rows[small[i]].word);
            SongBox(s, SongOf(l), Said(l, "artist", 30), l.Str("tune", "") == "" ? l.Int("song") : 0, ("LENGTH", Clock(Max(0, l.Int("length")))), ("ARROWS", l.Int("notes").ToString()), ("SPEED", l.Int("rate", 100) + "%"), ("COMMENTS", Short(l.Int("comments"))));
            Note(s);
        }

        // ------------------------------------------------------------ my levels
        void DrawMine(Surf s, List<Row> rows)
        {
            Heading(s, "MY LEVELS", 240, 8);
            sel = Max(0, Min(sel, rows.Count - 1));
            Hot(140, 30, 200, 20, Key.Enter, () => sel = 0);
            Wide(s, 140, 30, 200, 19, GREEN, sel == 0, "+  MAKE A NEW LEVEL");
            const int show = 4, high = 47;
            int n = drafts.Count, top = Max(0, Min(n - show, sel - 1 - show / 2));
            if (n == 0) { Panel(s, 100, 110, 280, 50); Text(s, "YOU HAVE NO LEVELS YET.", 240, 124, CREAM, 1, 'c'); Text(s, "PRESS THE GREEN BUTTON TO MAKE ONE!", 240, 139, DIM, 1, 'c'); }
            for (int i = top; i < Min(n, top + show); i++)
            {
                var q = drafts[i];
                int at = i + 1, y = 55 + (i - top) * high;
                bool on = sel == at, ready = q.Beaten, online = q.id != "";
                Hot(24, y, 432, high - 2, Key.Enter, () => sel = at);
                Panel(s, 24, y, 432, high - 4, on ? AMBER : online ? TEAL : DIM);
                Thumb(s, SkyOf(q.d.Look, q.name), 30, y + 5, 58, 33);
                Text(s, q.name, 98, y + 8, on ? AMBER : CREAM);
                string song = q.d.tune == "" ? q.d.songName : Rules.TUNES[q.d.tune];
                Text(s, song.Length > 30 ? song.Substring(0, 29) + "." : song, 98, y + 19, TEAL);
                Text(s, q.d.Played.Count() + " ARROWS   " + Clock(q.d.End), 98, y + 30, DIM);
                string word = online ? "ONLINE" : ready ? "READY TO PUBLISH" : "NOT BEATEN YET";
                if (online)                              // the version that everybody plays
                {
                    bool over = Over(315, y + 5, 30, 32);
                    Hot(315, y + 5, 30, 32, () => { sel = at; ViewOnline(q); });
                    Button(s, 330, y + 20, 25, over ? Mix(TEAL_D, CREAM, 0.25) : TEAL_D, false); Sign(s, "globe", 330, y + 19);
                    if (over) word = "VIEW PUBLISHED";
                }
                Text(s, word, online ? 308 : 338, y + 8, online ? TEAL : ready ? GOOD : DIM, 1, 'r');
                foreach (var (x, icon, col, act) in new (int, string, Col, Action)[] { (364, "create", BLUE, () => { work = q; OpenEditor(); }), (398, "play", GREEN, () => { work = q; Go("draft"); TryDraft(); }), (432, "options", SLATE, () => { work = q; OpenSetup("mine"); }) })
                {
                    bool over = Over(x - 15, y + 5, 30, 32);
                    Hot(x - 15, y + 5, 30, 32, act);
                    Button(s, x, y + 20, 25, over ? Mix(col, CREAM, 0.25) : col, false);
                    if (icon == "play") { s.Poly(INK, new PL { { x - 7, y + 10 }, { x + 11, y + 20 }, { x - 7, y + 30 } }); s.Poly(AMBER, new PL { { x - 5, y + 13 }, { x + 7, y + 20 }, { x - 5, y + 27 } }); }
                    else if (icon == "create") Sign(s, "pencil", x, y + 19);
                    else Sign(s, icon, x, y + 19);
                }
            }
            if (n > show) { s.Fill(DARK, 464, 56, 4, 184); s.Fill(TEAL, 464, 56 + 184 * top / n, 4, 184 * show / n); }
            Text(s, Tip("UP/DOWN CHOOSE   Z OPEN   X BACK", "STICK CHOOSES   {OK} OPEN   {BACK} BACK"), 240, 257, DIM, 1, 'c');
            Note(s);
        }

        /// <summary>A small picture of a background, in a frame.</summary>
        static void Thumb(Surf s, int sky, int x, int y, int w, int h, Col? edge = null)
        {
            s.Fill(INK, x - 2, y - 2, w + 4, h + 4); s.Fill(edge ?? (104, 96, 150), x - 1, y - 1, w + 2, h + 2);
            var p = Backdrops.Small(sky, w, h);
            if (p == null) s.Fill(DARK, x, y, w, h); else s.Blit(p, x, y);
        }

        void DrawDraft(Surf s, List<Row> rows)
        {
            sel = Max(0, Min(sel, rows.Count - 1));
            var d = work.d;
            bool big = TextW(work.name, 3) < 390;
            Heading(s, work.name, 240, big ? 7 : 11, big ? 3 : 2);
            string about = work.about == "" ? "NOTHING ABOUT IT YET." : work.about;
            var said = Wrap(about, 64).Take(3).ToList();
            int w = said.Max(q => TextW(q)) + 20;
            Panel(s, 240 - w / 2, 36, w, 8 + said.Count * 10, DIM);
            for (int i = 0; i < said.Count; i++) Text(s, said[i], 240, 40 + i * 10, work.about == "" ? DIM : CREAM, 1, 'c');
            Tile(s, rows, 0, 142, 110, 48); Tile(s, rows, 1, 240, 108, 62); Tile(s, rows, 2, 338, 110, 48);
            bool online = work.id != "", ready = work.Beaten;
            string word = online ? ready ? "ONLINE, NUMBER " + work.id.ToUpperInvariant() : "ONLINE. BEAT IT AGAIN TO UPDATE IT" : ready ? "BEATEN, READY TO PUBLISH" : d.Played.Count() < 10 ? "PUT AT LEAST 10 ARROWS IN IT" : "BEAT IT YOURSELF, THEN PUBLISH IT";
            int ww = TextW(word) + 22;
            const int vw = 156;
            int left = 240 - (ww + (online ? vw + 8 : 0)) / 2, small = rows.Count - (online ? 1 : 0);
            Panel(s, left, 155, ww, 17, ready ? GOOD : DIM); Text(s, word, left + ww / 2, 160, ready ? GOOD : CREAM, 1, 'c');
            if (online)
            {
                int x = left + ww + 8, last = rows.Count - 1;
                Hot(x, 153, vw, 20, Key.Enter, () => sel = last);
                tiles.Add((last, x + vw / 2, 163));
                Wide(s, x, 154, vw, 18, TEAL_D, sel == last, rows[last].word);
            }
            for (int i = 3; i < small; i++) Tile(s, rows, i, 240 + (i - 3) * 76 - (small - 4) * 38, 194, 27);
            SongBox(s, d.tune == "" ? d.songName : Rules.TUNES[d.tune], d.artist, d.tune == "" ? d.song : 0, ("LENGTH", Clock(d.End)), ("ARROWS", d.Played.Count().ToString()), ("SPEED", d.rate + "%"), ("BPM", Tidy2(Round(d.bpm * d.Rate * 10) / 10)));
            if (d.tune == "") Hot(40, 226, 400, 38, () => OpenBeat("draft"));
            Note(s);
        }

        // --------------------------------------------------- the level's settings
        class Knob { public string word, about; public Func<string> value; public Action<int> turn; public Func<Col?> col; public Action press; }
        string setupBack = "draft";

        void OpenSetup(string back) { setupBack = back; Go("setup"); note = ""; shownAt = t; }
        void CloseSetup() { Keep(work); snd.Play("back"); string to = setupBack; Go(to); note = ""; if (to == "mine") sel = drafts.IndexOf(work) + 1; }

        List<Knob> Knobs()
        {
            var d = work.d;
            string Name(int i) => i == 0 ? "NONE" : Backdrops.PAINTS[i].name;
            return new List<Knob>
            {
                new Knob { word = "BACKGROUND", about = "THE PICTURE BEHIND THE ARENA.", value = () => d.back == 0 ? "PICKED BY NAME" : Backdrops.ALL[d.back - 1].name, turn = k => d.back = Mod(d.back + k, Backdrops.ALL.Length + 1) },
                new Knob { word = "SEE ALL " + Backdrops.ALL.Length + " BACKGROUNDS", about = "PICK FROM SMALL PICTURES.", press = () => { int at = Max(0, d.back - 1); Go("pictures"); sel = at; } },
                new Knob { word = "COLOUR", about = "PAINTS THE WHOLE BACKGROUND IN ONE COLOUR.", value = () => Name(d.tint), col = () => d.tint == 0 ? (Col?)null : Backdrops.PAINTS[d.tint].col, turn = k => d.tint = Mod(d.tint + k, Backdrops.PAINTS.Length) },
                new Knob { word = "BRIGHTNESS", about = "DARKER BACKGROUNDS MAKE THE ARROWS EASIER TO SEE.", value = () => Backdrops.LIGHTS[d.light], turn = k => d.light = Mod(d.light + k, Backdrops.LIGHTS.Length) },
                new Knob { word = "RING COLOUR", about = "THE CIRCLE THE ARROWS FLY IN.", value = () => Name(d.ring), col = () => d.ring == 0 ? (Col?)null : Backdrops.PAINTS[d.ring].col, turn = k => d.ring = Mod(d.ring + k, Backdrops.PAINTS.Length) },
                new Knob { word = "SONG SETTINGS: BPM, FIRST BEAT", about = "THE BEAT, TITLE AND ARTIST OF THE SONG.", press = () => OpenBeat("setup") },
                new Knob { word = "SONG SPEED", about = "FASTER ALSO SOUNDS HIGHER. THE ARROWS STAY ON THE BEAT.", value = () => d.rate + "%", turn = k => Quick(() => d.rate, v => d.rate = v, Max(LevelData.SLOWEST, Min(LevelData.FASTEST, d.rate + 5 * k))) },
                new Knob { word = "ARROW SPEED", about = "HOW FAST THE ARROWS FLY. 1 IS NORMAL.", value = () => F1(d.speed / 10.0) + "X", turn = k => d.speed = Max(5, Min(30, d.speed + k)) },
                new Knob { word = "MISSES", about = "THIS MANY MISSES PUT THE LIGHT OUT.", value = () => d.hits.ToString(), turn = k => d.hits = Max(1, Min(20, d.hits + k)) },
                new Knob { word = "DONE", about = "NEW SPEEDS OR MISSES MEAN BEATING THE LEVEL AGAIN. NEW COLOURS DO NOT.", press = CloseSetup },
            };
        }

        /// <summary>A faster song can pack the arrows too tightly, or a slower one last too long.</summary>
        void Quick(Func<int> get, Action<int> set, int to)
        {
            int was = get();
            set(to);
            try { LevelData.Read(work.d.Write()); }
            catch (FormatException e) { set(was); Tell(LevelData.Clean(e.Message, 60) + " AT THAT SPEED.", true); }
        }

        void KeySetup(Key k)
        {
            var all = Knobs();
            if (state == "pictures")
            {
                int d = Way(k), n = Backdrops.ALL.Length;
                if (IsBack(k)) { snd.Play("back"); Go("setup"); sel = 1; }
                else if (d >= 0) { sel = Mod(sel + (d == RIGHT ? 1 : d == LEFT ? -1 : d == DOWN ? 6 : -6), n); snd.Play("move"); }
                else if (IsOk(k)) { work.d.back = sel + 1; snd.Play("ok"); Go("setup"); }
                return;
            }
            if (IsBack(k)) { CloseSetup(); return; }
            int way = Way(k);
            if (way == LEFT || way == RIGHT) { Turn(all[sel], way == RIGHT ? 1 : -1); return; }
            if (Choose(k, all.Count)) { if (all[sel].press != null) all[sel].press(); else Turn(all[sel], 1); }
        }

        void Turn(Knob q, int k)
        {
            if (q.turn == null) { snd.Play("back"); return; }
            note = "";
            q.turn(k);
            if (!noteBad || note == "") snd.Play("move");
        }

        void DrawSetup(Surf s)
        {
            var d = work.d;
            int sky = SkyOf(d.Look, work.name);
            Backdrop(s, sky);
            DrawDemo(s, sky);
            var all = Knobs();
            sel = Max(0, Min(sel, all.Count - 1));
            Panel(s, 6, 34, 226, 206, AMBER);
            Heading(s, "LEVEL SETTINGS", 130, 9);
            for (int i = 0; i < all.Count; i++)
            {
                var q = all[i];
                int at = i, y = 40 + i * 20;
                bool on = i == sel;
                if (q.turn == null)
                {
                    Hot(13, y, 212, 19, Key.Enter, () => sel = at);
                    Wide(s, 13, y, 212, 17, i == all.Count - 1 ? GREEN : BLUE, on, q.word);
                    continue;
                }
                Hot(13, y, 212, 19, () => { sel = at; snd.Play("move"); });
                Round(s, on ? (96, 74, 150) : (44, 36, 84), 13, y, 212, 18);
                Text(s, q.word, 19, y + 6, on ? AMBER : CREAM);
                foreach (int way in new[] { -1, 1 })
                {
                    int x = way < 0 ? 112 : 216;
                    bool over = Over(x - 9, y, 18, 19);
                    Hot(x - 9, y, 18, 19, () => { sel = at; Turn(q, way); });
                    s.Poly(INK, new PL { { x + way * 7, y + 9 }, { x - way * 5, y + 1 }, { x - way * 5, y + 18 } });
                    s.Poly(over ? CREAM : on ? AMBER : SLATE, new PL { { x + way * 5, y + 9 }, { x - way * 3, y + 3 }, { x - way * 3, y + 16 } });
                }
                var c = q.col?.Invoke();
                if (c != null) { s.Fill(INK, 122, y + 4, 11, 11); s.Fill(c.Value, 123, y + 5, 9, 9); }
                Text(s, q.value(), c != null ? 171 : 164, y + 6, CREAM, 1, 'c');
            }
            Panel(s, 6, 244, 468, 20, DIM);
            Text(s, all[sel].about, 240, 251, CREAM, 1, 'c');
            if (note != "") Note(s, 238);
        }

        double demoAng;
        /// <summary>A few arrows at the level's own speeds, so every change can be seen at once.</summary>
        void DrawDemo(Surf s, int sky)
        {
            var d = work.d;
            var pace = Pace(d);
            double zero = d.Time(0), now = (t - shownAt) + zero;
            var side = new Side(352, new Player(10, new Dictionary<string, int>()));
            int first = Max(0, (int)(d.At(now) / 96) - 1);
            for (int k = first; k < first + 40; k++)
            {
                var a = ArrowOf(d, new Note { at = k * 96, kind = 0, side = new[] { 6, 0, 4, 2, 0, 6, 2, 4 }[k % 8] }, pace);
                if (a.t - a.travel > now) break;
                if (a.t >= now && k > 1) side.live.Add(a);
            }
            if (side.live.Count > 0) demoAng += AngleTo(Ang8(side.live[0].need), demoAng) * 0.3;
            side.shield.ang = demoAng;
            DrawSide(s, side, now, sky, d);
        }

        void DrawPictures(Surf s)
        {
            Backdrop(s, 2); Shade(s, 0.6);
            Heading(s, "BACKGROUNDS", 240, 8);
            sel = Max(0, Min(sel, Backdrops.ALL.Length - 1));
            for (int pass = 0; pass < 2; pass++)             // the chosen one last, over its neighbours
                for (int i = 0; i < Backdrops.ALL.Length; i++)
                {
                    int at = i, x = 21 + i % 6 * 74, y = 32 + i / 6 * 43;
                    if ((i == sel) != (pass == 1)) continue;
                    Hot(x - 2, y - 2, 74, 43, Key.Enter, () => sel = at);
                    if (i == sel) s.Fill(AMBER, x - 3, y - 3, 74, 44);
                    Thumb(s, Backdrops.Index(i, 0, 0), x, y, 68, 38, i == sel ? AMBER : work.d.back == i + 1 ? GOOD : (Col?)null);
                }
            Text(s, Backdrops.ALL[sel].name, 240, 249, AMBER, 1, 'c');
            Text(s, Tip("ARROWS CHOOSE   Z USE IT   X BACK", "STICK CHOOSES   {OK} USE IT   {BACK} BACK"), 240, 260, DIM, 1, 'c');
        }
    }
}
