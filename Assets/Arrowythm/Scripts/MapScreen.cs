// Choosing one of the main maps, one for each song: one big card at a time, with a difficulty face and a progress bar.
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    /// <summary>The faces that show how hard something is.</summary>
    public static class Face
    {
        public static readonly string[] NAMES = { "EASY", "NORMAL", "HARD", "HARDER", "INSANE", "DEMON" };
        static readonly Col[] COLS = { (90, 170, 255), (110, 224, 96), (255, 210, 70), (255, 138, 60), (240, 96, 200), (226, 48, 62) };
        public static Col Colour(int i) => COLS[i];

        /// <summary>How hard a main map is, from 0 to 5.</summary>
        public static int OfMap(int n) => Rules.MapOf(n).skill >= 50 ? 5 : Rules.MapOf(n).skill >= 3 ? 1 : 0;

        public static void Draw(Surf s, int x, int y, int face, int r = 18)
        {
            Col c = COLS[face], dark = Mix(c, INK, 0.45);
            double k = r / 18.0;
            void Eye(int q, bool angry)
            {
                double ex = x + q * 6 * k;
                s.Fill(INK, ex - 2 * k, y - 6 * k, 5 * k, 8 * k);
                s.Fill(CREAM, ex - 1 * k, y - 5 * k, 2 * k, 3 * k);
                if (angry) s.Poly(c, new PL { { ex - q * 5 * k, y - 3 * k }, { ex + q * 5 * k, y - 8 * k }, { ex - q * 5 * k, y - 9 * k } });
            }
            if (face == 5)
                foreach (int q in new[] { -1, 1 })
                {
                    s.Poly(INK, new PL { { x + q * 5 * k, y - 13 * k }, { x + q * 19 * k, y - 25 * k }, { x + q * 17 * k, y - 6 * k } });
                    s.Poly(CREAM, new PL { { x + q * 8 * k, y - 13 * k }, { x + q * 17 * k, y - 21 * k }, { x + q * 15 * k, y - 8 * k } });
                }
            s.Circle(INK, x, y, r + 2);
            s.Circle(dark, x, y, r);
            s.Circle(c, x, y - 1, r - 1);
            s.Circle(Mix(c, (255, 255, 255), 0.25), x, y - (int)(5 * k), r - (int)(6 * k));
            Eye(-1, face >= 3); Eye(1, face >= 3);
            double my = y + 7 * k;
            if (face <= 1)                               // a smile
            {
                s.Poly(INK, new PL { { x - 8 * k, my - 2 * k }, { x + 8 * k, my - 2 * k }, { x + 4 * k, my + 4 * k }, { x - 4 * k, my + 4 * k } });
                if (face == 0) s.Poly((255, 120, 120), new PL { { x - 3 * k, my + 1 * k }, { x + 3 * k, my + 1 * k }, { x, my + 3 * k } });
            }
            else if (face == 2) s.Fill(INK, x - 6 * k, my, 12 * k, 3 * k);
            else                                         // teeth
            {
                s.Fill(INK, x - 8 * k, my - 2 * k, 16 * k, 7 * k);
                for (int i = 0; i < 4; i++) s.Poly(CREAM, new PL { { x + (-7 + i * 4) * k, my - 1 * k }, { x + (-3.5 + i * 4) * k, my - 1 * k }, { x + (-5.2 + i * 4) * k, my + (face == 3 ? 1.5 : 4) * k } });
            }
        }
    }

    public partial class Game
    {
        double slide;                                    // the card swings in from the side it came from

        void SideArrow(Surf s, int x, int y, int way)
        {
            bool on = Over(x - 16, y - 26, 32, 52);
            int b = on ? 3 : 0;
            s.Poly(INK, new PL { { x + way * (14 + b), y }, { x - way * (10 + b), y - 24 - b }, { x - way * (10 + b), y + 24 + b } });
            s.Poly(on ? CREAM : (110, 224, 96), new PL { { x + way * (10 + b), y }, { x - way * (7 + b), y - 17 - b }, { x - way * (7 + b), y + 17 + b } });
        }

        static int MapSky(int n) => Rules.MAP_SKY + Rules.MapOf(n).foe;
        static string MapName(int n) => Words.NAMES[Rules.MapOf(n).foe];
        /// <summary>The song that will play: the player's own file if they have it, or else the game's tune.</summary>
        string MapSong(int n) => opts.songs && snd.found.TryGetValue(Rules.SongKey(n), out var file) && file != null ? Rules.SONGS[Rules.SongKey(n)].title : Rules.TUNES[Rules.TuneKey(n)];

        void DrawLevels(Surf s)
        {
            int n = sel + 1, face = Face.OfMap(n), pct = Percent(n);
            bool boss = Rules.BOSSES.ContainsKey(n), both = opts.mode == "duet";
            Backdrop(s, MapSky(n));
            Shade(s, 0.35);
            Heading(s, Rules.MapOf(n).place, 240, 9);

            string song = MapSong(n);
            int off = (int)(slide * 60);
            Col edge = boss ? EMBER : Face.Colour(face);
            Panel(s, 62 + off, 36, 356, 142, edge);
            if (off == 0) Hot(62, 36, 356, 142, Key.Enter);
            {
                Heading(s, song, 240 + off, 48, TextW(song, 3) < 340 ? 3 : 2, CREAM);
                Face.Draw(s, 104 + off, 106, face, 20);
                Text(s, Face.NAMES[face], 104 + off, 134, Face.Colour(face), 1, 'c');
                // the foe waits on the right
                var ids = Rules.FoeIds(n);
                for (int i = 0; i < ids.Length; i++) Art.FoeSmall(s, ids[i], 372 + off + (ids.Length == 1 ? 0 : i * 34 - 17), 106, t + i, 0, t * 0.8, 1);
                Text(s, "MAP " + n + " - " + MapName(n), 240 + off, 78, AMBER, 1, 'c');
                Text(s, (boss ? "BOSS: " : "VS ") + Rules.FoeNames(n), 240 + off, 92, boss ? (255, 140, 110) : CREAM, 1, 'c');
                var fresh = ArrowBook.NewOn(n).ToList();
                if (fresh.Count > 0)
                {
                    string word = n == 1 ? "ARROWS:" : fresh.Count == 1 ? "NEW ARROW:" : "NEW ARROWS:";
                    int x = 240 + off - (TextW(word) + fresh.Sum(a => 26 + TextW(a.name))) / 2;
                    Text(s, word, x, 131, DIM);
                    x += TextW(word);
                    foreach (var a in fresh) { Art.DrawArrow(s, x + 21, 134, 0, a.kind, 0.7); Text(s, a.name, x + 26, 131, A_COL[a.kind].light); x += 26 + TextW(a.name); }
                }
                else Text(s, "EVERY ARROW. GOOD LUCK.", 240 + off, 131, DIM, 1, 'c');
                Bar(s, 140 + off, 149, 200, 15, pct / 100.0, pct == 100 ? (110, 224, 96) : AMBER);
                Text(s, pct + "%", 240 + off, 153, CREAM, 1, 'c');
                if (best.TryGetValue(BestKey(n), out var b)) { Text(s, b.rank, 362 + off, 146, b.rank == "S" ? AMBER : TEAL, 3, 'c'); Text(s, b.score.ToString(), 132 + off, 153, DIM, 1, 'r'); }
            }
            SideArrow(s, 34, 107, -1); SideArrow(s, 446, 107, 1);
            Hot(14, 78, 44, 60, Key.Left); Hot(422, 78, 44, 60, Key.Right);

            for (int i = 0; i < Rules.MAX_LEVEL; i++)
            {
                int m = i + 1, x = 62 + i * 60;
                bool on = m == n;
                Round(s, INK, x - 1, 185, 57, 37);
                Round(s, on ? AMBER : Face.Colour(Face.OfMap(m)), x, 186, 55, 34);
                Round(s, on ? (92, 62, 30) : (34, 28, 66), x + 2, 188, 51, 30);
                Text(s, m.ToString(), x + 28, 192, on ? AMBER : CREAM, 2, 'c');
                Bar(s, x + 9, 211, 37, 3, Percent(m) / 100.0, Percent(m) == 100 ? (110, 224, 96) : AMBER);
                Hot(x - 1, 185, 58, 37, () => { if (sel != m - 1) { slide = m - 1 > sel ? 1 : -1; sel = m - 1; snd.Play("move"); } else KeyDown(Key.Enter); });
            }
            Panel(s, 62, 229, 150, 20, TEAL);
            Text(s, "MODE: " + ModeName, 137, 236, TEAL, 1, 'c');
            Hot(62, 229, 150, 20, Key.Tab);
            if (!both && opts.hp != Rules.BASE_HP)
            {
                Panel(s, 218, 229, 200, 20, EMBER);
                Text(s, "WINS DON'T SAVE! CLICK TO FIX", 318, 236, Over(218, 229, 200, 20) ? CREAM : (255, 140, 110), 1, 'c');
                Hot(218, 229, 200, 20, () => { NormalHp(); snd.Play("ok"); });
                Text(s, "YOUR HP IS " + (opts.hp > 0 ? opts.hp.ToString() : "INFINITE") + " IN OPTIONS. MAPS ONLY COUNT WITH NORMAL HP.", 240, 256, EMBER, 1, 'c');
                return;
            }
            Text(s, both ? Holding(0) + " VS " + Holding(1) : "XP +" + Rules.MapXp(n, cleared.Contains(n)), 418, 236, AMBER, 1, 'r');
            Text(s, "FOE HP " + string.Join(" + ", Rules.FoeIds(n).Select(_ => Rules.FoeShare(n))), 228, 236, CREAM);
            Text(s, Tip("CLICK THE CARD OR PRESS Z TO PLAY   TAB CHANGES MODE", "{OK} PLAY   {SELECT} CHANGE MODE   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }
    }
}
