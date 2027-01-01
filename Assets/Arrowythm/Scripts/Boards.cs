// Leaderboards: the best runs on a level, and the players with the most stars on a server.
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
        /// <summary>Stars for a level rated from easy to demon. The server decides; this is for the owner's buttons.</summary>
        static readonly int[] STARS = { 2, 3, 4, 6, 8, 10 };

        bool boardStars;                                 // the star board of the server, or else the board of the level being looked at
        List<Obj> board = new List<Obj>();
        Obj boardMine;
        int boardAll, boardPage, boardSize = 8;
        static readonly Col STAR = (255, 214, 70);

        static void Star(Surf s, int x, int y, int r, Col c)
        {
            foreach (var (size, col) in new[] { (r + 1.5, INK), ((double)r, c) })
                for (int i = 0; i < 5; i++)              // five points, each a triangle from the middle
                {
                    double a = -PI / 2 + i * PI * 2 / 5;
                    s.Poly(col, new PL { { x + Cos(a) * size, y + Sin(a) * size }, { x + Cos(a + PI * 0.6) * size * 0.55, y + Sin(a + PI * 0.6) * size * 0.55 }, { x + Cos(a - PI * 0.6) * size * 0.55, y + Sin(a - PI * 0.6) * size * 0.55 } });
                }
        }

        void OpenStars() => OpenBoard(true, 0);
        void OpenBoard(bool stars, int page) => Ask("GET", (stars ? "/v1/stars" : Post("board")) + "?page=" + page, null, o =>
        {
            Leaving("board");
            boardStars = stars; boardPage = page;
            board = o.List("rows").OfType<Obj>().Take(8).ToList(); boardMine = o["mine"] as Obj; boardAll = Max(0, o.Int("total")); boardSize = Max(1, o.Int("size", 8));
            Go("board");
        }, (code, words) => Tell(code == "not_found" ? "THIS SERVER DOES NOT HAVE LEADERBOARDS YET." : words, true));

        void KeyBoard(Key k)
        {
            if (busy) return;
            if (IsBack(k)) { snd.Play("back"); note = ""; GoBack(); return; }
            int d = Way(k);
            if (d == LEFT || d == RIGHT) { int to = boardPage + (d == RIGHT ? 1 : -1); if (to >= 0 && to < Pages(boardAll, boardSize)) { snd.Play("move"); OpenBoard(boardStars, to); } else snd.Play("back"); return; }
            if (board.Count > 0 && Choose(k, board.Count)) OpenPerson(Said(board[sel], "name", 15));
        }

        void BoardRow(Surf s, Obj r, int y, bool on)
        {
            int rank = r.Int("rank");
            Panel(s, 40, y, 400, 22, on ? AMBER : r.Yes("me") ? TEAL : DIM);
            if (rank <= 3) { Col c = rank == 1 ? STAR : rank == 2 ? (200, 206, 222) : (214, 138, 84); s.Circle(INK, 60, y + 11, 8); s.Circle(c, 60, y + 11, 7); Text(s, rank.ToString(), 61, y + 8, INK, 1, 'c', false); }
            else Text(s, rank.ToString(), 60, y + 8, DIM, 1, 'c');
            Art.Icon(s, 86, y + 14, 1, t, Mod(r.Int("look"), Icons.LOOKS.Length), Mod(r.Int("tint"), Icons.TINTS.Length));
            string name = Said(r, "name", 15);
            Text(s, name, 102, y + 8, on ? AMBER : r.Yes("me") ? TEAL : CREAM);
            if (r.Yes("verified")) Tick(s, 102 + TextW(name) + 9, y + 11);
            if (boardStars) { Star(s, 420, y + 11, 6, STAR); Text(s, r.Int("stars").ToString(), 408, y + 8, STAR, 1, 'r'); return; }
            int p = Max(0, Min(100, r.Int("percent")));
            Bar(s, 206, y + 9, 40, 5, p / 100.0, p == 100 ? GOOD : AMBER);
            Text(s, p + "%", 276, y + 8, p == 100 ? GOOD : CREAM, 1, 'r');
            int left = r.Int("hitsLeft", -1), full = r.Int("hits", page_ != null ? page_.Int("hits") : 0);
            if (left >= 0)
            {
                Tiny(s, 296, y + 11, left > 0 ? AMBER : DIM);
                Text(s, left + (full >= left && full > 0 ? "/" + full : ""), 304, y + 8, left > 0 ? CREAM : DIM);
            }
            else Text(s, "-", 304, y + 8, DIM);
            Text(s, Max(0, r.Int("score")).ToString(), 388, y + 8, CREAM, 1, 'r');
            Text(s, r.Long("at") > 0 ? Ago(r.Long("at")) : "", 430, y + 8, DIM, 1, 'r');
        }

        /// <summary>A little flame: one for the hits that were left.</summary>
        static void Tiny(Surf s, int x, int y, Col c)
        {
            s.Poly(INK, new PL { { x, y - 7 }, { x + 5, y + 1 }, { x, y + 6 }, { x - 5, y + 1 } });
            s.Poly(c, new PL { { x, y - 5 }, { x + 3, y + 1 }, { x, y + 4 }, { x - 3, y + 1 } });
        }

        void DrawBoard(Surf s)
        {
            Heading(s, boardStars ? "MOST STARS" : "LEADERBOARD", 240, 8);
            Text(s, boardStars ? net.Now.name.Length > 22 ? "" : net.Now.name : Said(page_ ?? new Obj(), "name", 24), 466, 12, TEAL, 1, 'r');
            if (board.Count == 0)
            {
                Panel(s, 60, 96, 360, 56);
                Text(s, boardStars ? "NOBODY HAS ANY STARS YET." : "NOBODY HAS PLAYED THIS LEVEL YET.", 240, 110, CREAM, 1, 'c');
                Text(s, boardStars ? "BEAT A LEVEL THE OWNER HAS RATED TO WIN ITS STARS." : "BE THE FIRST!", 240, 128, DIM, 1, 'c');
            }
            if (!boardStars && board.Count > 0) { Tiny(s, 44, 15, AMBER); Text(s, "= HITS LEFT", 53, 12, DIM); }
            for (int i = 0; i < board.Count; i++)
            {
                int at = i;
                Hot(40, 29 + i * 23, 400, 23, Key.Enter, () => sel = at);
                BoardRow(s, board[i], 29 + i * 23, i == sel);
            }
            if (boardMine != null && board.All(r => !r.Yes("me"))) BoardRow(s, boardMine, 217, false);
            else if (boardMine == null) Text(s, !net.Now.SignedIn ? "SIGN IN TO APPEAR ON LEADERBOARDS." : boardStars ? "BEAT LEVELS THE OWNER HAS RATED TO WIN STARS." : "PLAY IT TO APPEAR HERE.", 240, 224, DIM, 1, 'c');
            int pages = Pages(boardAll, boardSize);
            Hot(150, 243, 40, 12, Key.Left); Hot(290, 243, 40, 12, Key.Right);
            if (busy || note != "") DrawNote(s, 244);
            else { Text(s, "PAGE " + (boardPage + 1) + "/" + pages, 240, 244, CREAM, 1, 'c'); if (boardPage > 0) Text(s, "<", 170, 244, AMBER, 1, 'c'); if (boardPage < pages - 1) Text(s, ">", 310, 244, AMBER, 1, 'c'); }
            Text(s, Tip("UP/DOWN CHOOSE   LEFT/RIGHT PAGE   Z PROFILE   X BACK", "STICK CHOOSES   {OK} PROFILE   {BACK} BACK"), 240, 257, DIM, 1, 'c');
        }

        // ---------------------------------------------- the owner decides how hard
        bool forcing;                                    // the owner is rating, instead of a player voting

        void OpenForce() { forcing = true; Go("rate"); sel = page_.Yes("rated") ? Max(0, Min(5, page_.Int("face"))) : 6; note = ""; }

        void KeyForce(Key k)
        {
            if (IsBack(k)) { snd.Play("back"); Go("level"); return; }
            int d = Way(k);
            if (d == LEFT || d == RIGHT) { sel = sel == 6 ? d == RIGHT ? 0 : 5 : Mod(sel + (d == RIGHT ? 1 : -1), 6); snd.Play("move"); }
            else if (d >= 0) { sel = sel == 6 ? 0 : 6; snd.Play("move"); }
            else if (IsOk(k)) Ask("POST", Post("rate"), new Obj { ["face"] = sel == 6 ? -1 : sel }, o => { page_ = o; Go("level"); Tell(o.Yes("rated") ? "RATED " + Face.NAMES[Max(0, Min(5, o.Int("face")))] + ". BEATING IT NOW GIVES " + o.Int("stars") + " STARS." : "THE PLAYERS' VOTES DECIDE AGAIN. IT GIVES NO STARS."); });
        }

        void DrawForce(Surf s)
        {
            Heading(s, "SET THE DIFFICULTY", 240, 20);
            Text(s, "YOUR WORD BEATS EVERY VOTE, AND THE LEVEL GIVES STARS TO WHOEVER BEATS IT.", 240, 46, DIM, 1, 'c');
            for (int i = 0; i < 6; i++)
            {
                int at = i, x = 18 + i * 75;
                bool on = i == sel;
                Hot(x, 70, 70, 110, Key.Enter, () => sel = at);
                Panel(s, x, 70, 70, 110, on ? Face.Colour(i) : DIM);
                Face.Draw(s, x + 35, 112 - (on ? (int)Abs(Sin(t * 5) * 4) : 0), i, 20);
                Text(s, Face.NAMES[i], x + 35, 144, Face.Colour(i), 1, 'c');
                Star(s, x + 45, 163, 6, STAR); Text(s, STARS[i].ToString(), x + 35, 160, STAR, 1, 'r');
            }
            Hot(140, 190, 200, 20, Key.Enter, () => sel = 6);
            Panel(s, 140, 190, 200, 22, sel == 6 ? AMBER : DIM);
            Text(s, "LET PLAYERS VOTE, NO STARS", 240, 198, sel == 6 ? AMBER : CREAM, 1, 'c');
            DrawNote(s, 224);
            Text(s, Tip("ARROWS CHOOSE   Z SET   X BACK", "STICK CHOOSES   {OK} SET   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        // ------------------------------------------------------------- reporting
        void TellStart() { if (customId != null && customFrom == 0 && net.Now.SignedIn) net.Ask(net.Now, "POST", "/v1/levels/" + customId + "/start", new Obj(), o => { }, (c, w) => { }); }

        void TellScore()
        {
            string id = customId;
            net.Ask(net.Now, "POST", "/v1/levels/" + id + "/score", new Obj { ["percent"] = reached, ["score"] = sides[0].me.score, ["hitsLeft"] = Max(0, Min(custom.hits, HitsLeft)) }, o =>
            {
                if (page_ != null && page_.Str("id") == o.Str("id")) page_ = o;
                if (customId != id || state != "result" && state != "over") return;
                int won = o.Int("earned"), rank = o.Int("myRank");
                note = (won > 0 ? "+" + won + " STARS! YOU HAVE " + o.Int("myStars") + ".   " : "") + (rank > 0 ? "YOU ARE NUMBER " + rank + " ON THIS LEVEL." : ""); noteBad = false;
                if (won > 0) snd.Play("heal");
            }, (c, w) => { if (customId == id && (state == "result" || state == "over")) { note = "YOUR RUN WAS NOT SAVED ON THE LEADERBOARD. " + (c == "offline" ? w : ""); noteBad = true; } });
        }
    }
}
