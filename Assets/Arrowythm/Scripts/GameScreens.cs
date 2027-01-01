// Every screen of the game, drawn with plain pixels.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Arrowythm.Online;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;

namespace Arrowythm
{
    public partial class Game
    {
        static string F1(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        static readonly Col BARE = (60, 30, 52);         // an empty HP bar

        public void Draw()
        {
            var s = view;
            zones.Clear(); tiles.Clear(); Backdrops.NewFrame();
            switch (state)
            {
                case "title": DrawTitle(s); break;
                case "levels": DrawLevels(s); break;
                case "help": DrawHelp(s); break;
                case "icon": DrawIcon(s); break;
                case "awards": DrawAwards(s); break;
                case "arrows": DrawBook(s); break;
                case "profile": DrawProfile(s); break;
                case "create": DrawCreate(s); break;
                case "servers": case "server": case "owner": case "players": case "player": case "form": case "twofa": case "codes": case "mine": case "draft": case "getsong": case "pick": case "files": case "songs": case "song": case "publish": case "moving": case "level": case "user": case "browse": case "rate": case "talk2": case "duels": case "seek": case "board": DrawOnline(s); break;
                case "edit": DrawEdit(s); break;
                case "setup": DrawSetup(s); break;
                case "beat": DrawBeat(s); DrawSure(s); break;
                case "pictures": DrawPictures(s); break;
                case "options": DrawOptions(s); break;
                case "admin": DrawAdmin(s); break;
                case "talk": DrawTalk(s); break;
                case "terms": DrawTerms(s); break;
                case "loading": DrawLoading(s); break;
                case "play":
                    DrawPlay(s);
                    if (opts.music == 0 && Now() < (custom != null ? customFrom : 0) + 3) { Panel(s, 100, 236, 280, 20, EMBER); Text(s, "MUSIC VOLUME IS 0. TURN IT UP IN OPTIONS", 240, 243, CREAM, 1, 'c'); }
                    break;
                case "pause": DrawPause(s); break;
                case "over": DrawOver(s); break;
                case "result": DrawResult(s); break;
                case "ending": DrawEnding(s); break;
                case "duel": DrawDuel(s); break;
                case "duelend": DrawDuelEnd(s); break;
            }
            if (!Typing && (state == "levels" || state == "help" || state == "options" || state == "admin" || state == "icon" || state == "awards" || state == "arrows"
                || state == "mine" || state == "draft" || state == "getsong" || state == "pick" || state == "files" || state == "songs" || state == "song" || state == "publish" || state == "moving" || state == "level" || state == "user" || state == "browse" || state == "rate" || state == "talk2" || state == "duels" || state == "seek" || state == "board" || state == "setup" || state == "beat" || state == "pictures" || state == "servers" || state == "server" || state == "owner" || state == "players" || state == "player" || state == "profile" || state == "create" || state == "talk" || state == "loading" || state == "terms" && opts.terms >= Terms.VERSION)) BackButton(s);
            DrawToast(s);
            if (wipe > 0) for (int i = 0; i < H; i += 18) s.Fill(INK, 0, i, W, (int)(18 * wipe));      // shutters open on every new screen
            int ox = 0, oy = 0;
            if (shake > 0) { int k = (int)(shake + 0.9); ox = Fdiv(luckyDip.Next(-1, 2) * k, 2); oy = Fdiv(luckyDip.Next(-1, 2) * k, 2); }
            if (ox != 0 || oy != 0) screen.Fill(INK);
            screen.Blit(s, ox, oy);
        }

        void DrawEffects(Surf s)
        {
            foreach (var r in rings) s.Circle(Mix(INK, TEAL, r.life), (int)r.x, (int)r.y, (int)r.r, 1);
            foreach (var p in parts) { int k = p.life > 0.2 ? 2 : 1; s.Fill(p.col, p.x, p.y, k, k); }
            foreach (var p in pops) Text(s, p.msg, p.x, p.y - (0.5 - p.life) * 22, p.col, 1, 'c');
        }

        void Backdrop(Surf s, int idx)
        {
            s.Blit(Art.Sky(idx), 0, 0);
            Col c = Mix(Scenery.Colours(idx)[2], INK, 0.3);
            foreach (var l in leaves) s.Fill(c, (int)l[0], (int)l[1], Sin(t * 3 + l[3]) > 0 ? 2 : 1, 1);
        }

        void XpBar(Surf s, int x, int y, int w)
        {
            int lv = Rules.FlameOf(xp), a = Rules.FlameNeed(lv), b = Rules.FlameNeed(Min(Rules.MAX_FLAME, lv + 1));
            Bar(s, x, y, w, 4, lv == Rules.MAX_FLAME ? 1 : (xp - a) / (double)(b - a), TEAL);
        }

        void Cursor(Surf s, int x, int y) => s.Blit(Art.Flame(t), x + Round(Sin(t * 6)), y - 3);

        void MenuBox(Surf s, string[] items, int y)
        {
            Panel(s, 170, y, 140, 16 + 16 * items.Length);
            for (int i = 0; i < items.Length; i++)
            {
                int row = i;
                Hot(172, y + 8 + i * 16, 136, 16, Key.Enter, () => sel = row);
                Wide(s, 177, y + 8 + i * 16, 126, 14, (112, 100, 178), i == sel, items[i]);
            }
        }

        // --------------------------------------------------------------- title
        void Logo(Surf s, int x, int y)
        {
            const string word = "ARROWYTHM";
            for (int i = 0; i < word.Length; i++)
            {
                string ch = word.Substring(i, 1);
                int yy = y + (int)Round(Sin(t * 2 + i * 0.6) * 1.6), px = x - TextW(word, 5) / 2 + i * 30;
                Text(s, ch, px + 3, yy + 3, COPPER_D, 5, 'l', false);
                Text(s, ch, px, yy, i < 5 ? AMBER : TEAL, 5, 'l', false);
                for (int r = 2; r < 5; r++)              // dithered shine on the lower half
                    for (int c = 0; c < 5; c++)
                        if ((Words.FONT[word[i]][r + 2] >> (4 - c) & 1) != 0)
                            s.Fill(i < 5 ? EMBER : TEAL_D, px + c * 5, yy + (r + 2) * 5 + (r > 2 ? 0 : 3), 5, r > 2 ? 5 : 2);
            }
        }

        // ---------------------------------------------------------------- maps
        // ---------------------------------------------------------------- help
        void DrawHelp(Surf s)
        {
            Backdrop(s, 1); Shade(s);
            Hot(0, 32, 240, 238, Key.Left); Hot(240, 32, 240, 238, Key.Right);      // click a half to turn the page
            if (sel > 0 && sel < HELP_PAGES - 1) { DrawHelpRare(s, sel - 1); return; }
            if (sel == HELP_PAGES - 1) { DrawHelpFight(s); return; }
            Heading(s, "HOW TO PLAY", 240, 8);
            Text(s, Tip("TURN THE SHIELD WITH ARROWS, WASD OR THE MOUSE. LAND IT ON THE BEAT!", "TURN THE SHIELD WITH A STICK, THE D-PAD OR THE BUTTONS."), 240, 30, CREAM, 1, 'c');
            var info = new[]
            {
                ("white", "WHITE", "FACE IT."), ("yellow", "YELLOW", "ALWAYS SWINGS A QUARTER TURN CLOCKWISE. BLOCK THE NEXT SIDE."),
                ("curved", "CURVED", Tip("SIDE OR CORNER? WATCH THE BEND. TWO KEYS MAKE A CORNER.", "SIDE OR CORNER? WATCH THE BEND. PUSH DIAGONALLY FOR A CORNER.")),
                ("blue", "BLUE", "STOPS, WAITS, THEN RUSHES IN. FACE ITS SIDE."),
            };
            for (int i = 0; i < info.Length; i++)
            {
                var (k, name, desc) = info[i];
                int x = 10 + i % 2 * 232, y = 44 + i / 2 * 100, cx = x + 52, cy = y + 47;
                Panel(s, x, y, 228, 94, A_COL[k].dark);
                const double loop = 2.6;
                double u = (t + i * 0.5) % loop;
                int go = (int)((t + i * 0.5) / loop), side = new[] { LEFT, UP, RIGHT, DOWN }[go % 4];
                var a = new Arrow(1.9, k, k == "curved" && go % 2 == 0 ? (side + 1) % 8 : side, 1.8, go % 4 < 2 ? 1 : -1, wait: k == "blue" ? 0.7 : 0);
                double f = Clamp01((u - 1.35) / 0.18), diff = a.need % 2 == 0 ? PI / 2 : AngleTo(Ang8(a.need), Ang8(a.need + 3));
                Art.Hero(s, cx, cy, t);
                Art.Shield(s, cx, cy, Ang8(a.need) - diff * (1 - f), Max(0, 1 - Abs(u - 1.95) * 6));
                if (u > 0.1 && u < 1.9)
                {
                    var (px, py) = a.Pos(u, cx, cy, 0.62 + 0.38 * Max(0, 1 - (1.9 - u) * 1.2));
                    Art.DrawArrow(s, Max(x + 12, Min(x + 94, px)), Max(y + 10, Min(y + 84, py)), a.Heading(u, cx, cy), k, 0.8, a.Way);
                }
                Text(s, name, x + 106, y + 14, A_COL[k].light);
                foreach (var (j, ln) in Each(Wrap(desc, 19))) Text(s, ln, x + 106, y + 30 + j * 11);
            }
            Text(s, "BE THERE JUST BEFORE IT LANDS.   > MORE ARROWS   " + Tip("X", "{BACK}") + " BACK", 240, 254, DIM, 1, 'c');
        }

        void DrawHelpFight(Surf s)
        {
            Heading(s, "FIGHTING BACK", 240, 8);
            int y = 32;
            foreach (var ln in new[]
            {
                "SURVIVE 15 SECONDS OF ARROWS. THEN IT IS YOUR MOVE.",
                "STRIKE: PICK A FOE, THEN STOP THE SPARK IN THE MIDDLE. A LONG COMBO HITS HARDER TOO. EVERY FOE TAKES AT LEAST 4 HITS.",
                "BAG: EAT FRUIT TO HEAL. IT IS SAVED AND WORKS ON ANY MAP.",
                "SPECIAL ATTACKS COME EVERY FEW TURNS. FAST BURSTS ALWAYS COME FROM ONE SIDE.",
            })
            {
                var rows = Wrap(ln, 66);
                Panel(s, 20, y, 440, 13 + 11 * rows.Count);
                foreach (var (i, q) in Each(rows)) Text(s, q, 34, y + 8 + i * 11);
                y += 17 + 11 * rows.Count;
            }
            Panel(s, 20, y, 440, 60, TEAL);
            foreach (var (i, k) in Each(Rules.FOODS))
            {
                var f = Rules.FOOD[k];
                int x = 75 + i * 110;
                Art.Food(s, x, y + 16, k);
                Text(s, f.name, x, y + 31, CREAM, 1, 'c');
                Text(s, (f.hp > 0 ? "+" + f.hp : "FULL") + (k == "apple" ? "" : "  MAP " + f.from + "+"), x, y + 43, TEAL, 1, 'c');
            }
            Text(s, "< MORE ARROWS    " + Tip("X", "{BACK}") + " BACK", 240, 256, DIM, 1, 'c');
        }

        /// <summary>Every arrow after the four on the first page, six to a page.</summary>
        static readonly ArrowInfo[] MORE = ArrowBook.ALL.Where(a => a.kind != "white" && a.kind != "yellow" && a.kind != "curved" && a.kind != "blue").ToArray();
        static readonly int HELP_PAGES = 2 + (MORE.Length + 5) / 6;

        void DrawHelpRare(Surf s, int part)
        {
            Heading(s, "MORE ARROWS", 240, 8);
            if (HELP_PAGES > 3) Text(s, (part + 1) + "/" + (HELP_PAGES - 2), 466, 12, TEAL, 1, 'r');
            for (int i = 0; i < 6 && part * 6 + i < MORE.Length; i++)
            {
                var a = MORE[part * 6 + i];
                int x = 8 + i % 2 * 234, y = 34 + i / 2 * 72;
                Col light = A_COL[a.kind].light;
                Panel(s, x, y, 230, 66, light);
                if (a.kind == "green") { s.Fill(A_COL[a.kind].dark, x + 6, y + 31, 14, 5); s.Fill(A_COL[a.kind].light, x + 6, y + 33, 14, 1); }
                Art.DrawArrow(s, x + 32 + Sin(t * 3 + i) * 2, y + 33, 0, a.kind, 1.2);
                Text(s, a.name, x + 56, y + 11, light);
                Text(s, "MAP " + a.from + "+", x + 220, y + 11, DIM, 1, 'r');
                foreach (var (j, ln) in Each(Wrap(a.about, 27))) Text(s, ln, x + 56, y + 26 + j * 12);
            }
            Text(s, (part == 0 ? "< MAIN ARROWS" : "< BACK A PAGE") + "    " + (part == HELP_PAGES - 3 ? "> FIGHTING" : "> MORE ARROWS") + "    " + Tip("X", "{BACK}") + " BACK", 240, 257, DIM, 1, 'c');
        }

        // ------------------------------------------------------------ settings
        void DrawTerms(Surf s)
        {
            Backdrop(s, 2); Shade(s);
            Heading(s, "TERMS, SAFETY AND PRIVACY", 240, 10);
            Panel(s, 24, 34, 432, 196);
            for (int i = (int)(scroll / 11); i < termsLines.Count; i++)
            {
                int y = 44 + i * 11 - (int)scroll;
                if (y > 40 + TERMS_H) break;
                if (y >= 40 && termsLines[i].text != "") Text(s, termsLines[i].text, 36, y, termsLines[i].head ? AMBER : CREAM);
            }
            s.Fill(DARK, 447, 42, 3, 180);
            s.Fill(TEAL, 447, 42 + (int)(164 * scroll / TermsEnd), 3, 16);
            if (scroll < TermsEnd) Hot(24, 34, 432, 236, Key.Enter);
            if (opts.terms >= Terms.VERSION) { Text(s, Tip("UP/DOWN SCROLL   Z NEXT PAGE   X BACK", "STICK SCROLLS   {OK} NEXT PAGE   {BACK} BACK"), 240, 246, DIM, 1, 'c'); return; }
            if (scroll < TermsEnd) { Text(s, "PLEASE READ TO THE END.  " + Tip("HOLD DOWN TO SCROLL   Z NEXT PAGE", "STICK SCROLLS   {OK} NEXT PAGE"), 240, 246, CREAM, 1, 'c'); return; }
            foreach (var (i, (word, x)) in Each(new[] { ("I ACCEPT", 150), ("DECLINE AND QUIT", 290) }))
            {
                int pick = i;
                Hot(x - 22, 233, TextW(word) + 30, 18, Key.Enter, () => sel = pick);
                Text(s, word, x, 238, sel == i ? AMBER : CREAM);
                if (sel == i) Cursor(s, x - 18, 238);
            }
            Text(s, Tip("LEFT/RIGHT CHOOSE   Z OK", "STICK CHOOSES   {OK} OK"), 240, 255, DIM, 1, 'c');
        }

        void DrawOptions(Surf s)
        {
            Backdrop(s, 2); Shade(s);
            Heading(s, "OPTIONS", 240, 16, 3);
            Panel(s, 90, 48, 300, 128);
            var names = new[] { "MUSIC", "SOUNDS", "TIMING", "SONGS", "SCREEN SHAKE", "TERMS AND PRIVACY", "BACK" };
            var values = new[] { "", "", (opts.offset >= 0 ? "+" : "") + opts.offset + " MS", opts.songs ? "YOUR MP3S" : "BUILT-IN", opts.shake ? "ON" : "OFF", "", "" };
            for (int i = 0; i < names.Length; i++)
            {
                int y = 59 + i * 16, v = i == 0 ? opts.music : opts.sfx;
                bool on = i == sel;
                int row = i;
                Hot(100, y - 4, 280, 16, Key.Enter, () => sel = row);
                if (i < 2)                               // click a bar to set it
                    for (int k = 0; k <= 10; k++)
                    {
                        int loud = k;
                        Hot(239 + k * 11, y - 4, 11, 16, () => { sel = row; if (row == 0) opts.music = loud; else opts.sfx = loud; snd.Volume(); Save(); snd.Play("move"); });
                    }
                else if (i == 2)
                {
                    Hot(226, y - 4, 20, 16, Key.Left, () => sel = row); Hot(312, y - 4, 20, 16, Key.Right, () => sel = row);
                    Text(s, "<", 234, y, TEAL); Text(s, ">", 318, y, TEAL);
                }
                Text(s, names[i], 124, y, on ? AMBER : CREAM);
                if (on) Cursor(s, 105, y);
                if (i < 2) for (int k = 0; k < 10; k++) s.Fill(k >= v ? DARK : on ? TEAL : TEAL_D, 250 + k * 11, y, 8, 7);
                else Text(s, values[i], 250, y, on ? TEAL : CREAM);
            }
            Panel(s, 90, 184, 300, 62);
            var lost = Rules.SONGS.Where(q => !snd.found.TryGetValue(q.Key, out var f) || f == null).Select(q => q.Value.title).ToList();
            string msg = sel == 2 ? "ARROWS LAND BEFORE THE BEAT? RAISE IT. AFTER THE BEAT? LOWER IT. BLUETOOTH NEEDS ABOUT +150."
                : sel == 3 ? (lost.Count > 0 ? "MISSING FROM DOWNLOADS: " + string.Join(", ", lost) + "." : "ALL YOUR SONGS WERE FOUND.")
                : "LEFT AND RIGHT CHANGE A SETTING. EVERYTHING SAVES BY ITSELF.";
            foreach (var (i, ln) in Each(Wrap(msg, 45))) Text(s, ln, 102, 197 + i * 11);
        }

        void DrawAdmin(Surf s)
        {
            Backdrop(s, 3); Shade(s);
            Heading(s, "ADMIN PANEL", 240, 18, 2, EMBER);
            Text(s, "FLAME (HP)", 240, 46, CREAM, 1, 'c');
            for (int i = 0; i < Rules.HP_CHOICES.Length; i++)
            {
                int hp = Rules.HP_CHOICES[i], x = 68 + i % 4 * 88, y = 64 + i / 4 * 50;
                int box = i;
                Hot(x, y, 80, 42, () => { sel = box; opts.hp = Rules.HP_CHOICES[box]; level = Nearest(level); Save(); snd.Play("ok"); });
                Panel(s, x, y, 80, 42, i == sel ? AMBER : DIM);
                Col col = i == sel ? AMBER : hp == opts.hp ? TEAL : CREAM;
                if (hp == Rules.BASE_HP) Text(s, "BY LEVEL", x + 42, y + 18, col, 1, 'c');
                else if (hp > 0) Text(s, hp.ToString(), x + 40, y + 14, col, 2, 'c');
                else Text(s, "INFINITE", x + 40, y + 18, col, 1, 'c');
                if (i == sel) Cursor(s, x + 5, y + 17);
            }
            Panel(s, 68, 178, 344, 46);
            string msg = opts.hp != Rules.BASE_HP ? "ADMIN RUN. NO SCORES, XP OR CLEARED MAPS, SO YOUR REAL PROGRESS STAYS FAIR." : "NORMAL GAME. SCORES, XP AND CLEARED MAPS ARE SAVED.";
            foreach (var (i, ln) in Each(Wrap(msg, 52))) Text(s, ln, 80, 189 + i * 12);
            Text(s, Tip("ARROWS CHOOSE   Z OR X DONE", "{OK} OR {BACK} DONE"), 240, 246, DIM, 1, 'c');
        }

        // ------------------------------------------------------ before a fight
        void DrawTalk(Surf s)
        {
            Hot(0, 0, W, H, Key.Enter);
            var foe = Words.FOES[Rules.MapOf(level).foe];
            var ids = Rules.FoeIds(level);
            bool boss = Rules.BOSSES.ContainsKey(level), alone = ids.Length == 1;
            Backdrop(s, MapSky(level));
            for (int i = 0; i < ids.Length; i++) Art.Foe(s, ids[i], alone ? 240 : i == 0 ? 150 : 330, 104, t + i, 0, t * 0.8);
            string map = "MAP " + level + " - " + MapName(level), names = Rules.FoeNames(level), about = alone ? foe.title : foe.title + " AND " + Words.FOES[ids[1]].title;
            int w = Max(TextW(names, 2), Max(TextW(about), TextW(map))) + 28;
            Panel(s, 240 - w / 2, 3, w, 52, boss ? EMBER : DIM);
            Text(s, map, 240, 11, DIM, 1, 'c');
            Text(s, names, 240, 22, boss ? EMBER : AMBER, 2, 'c');
            Text(s, about, 240, 40, CREAM, 1, 'c');
            Panel(s, 60, 186, 360, 66, boss ? EMBER : CREAM);
            var (who, msg) = Pages()[page];
            Text(s, who ?? "BRIEFING", 74, 196, who != null ? COPPER : TEAL);
            Text(s, Tip("", "{BACK} SKIP  {ALL} ALL"), 407, 196, DIM, 1, 'r');
            Typed(s, Wrap(msg, 54), (int)(st * 40), 74, 210);
            if ((int)(st * 40) > msg.Length && t % 0.8 < 0.5) Text(s, Tip("Z", "{OK}"), 407, 238, AMBER, 1, 'r');
        }

        /// <summary>Letters appear one by one. The text is wrapped first, so words never jump.</summary>
        static int Typed(Surf s, List<string> rows, int left, int x, int y, int space = 1)
        {
            foreach (var (i, ln) in Each(rows))
            {
                Text(s, ln.Substring(0, Max(0, Min(ln.Length, left))), x, y + i * 12);
                left -= ln.Length + space;
            }
            return left;
        }

        void DrawLoading(Surf s)
        {
            s.Fill(INK);
            Art.Hero(s, CX, 96, t);
            Text(s, "OPENING " + snd.songName, CX, 126, AMBER, 1, 'c');
            Text(s, "ONE MOMENT...", CX, 142, CREAM, 1, 'c');
        }

        // ---------------------------------------------------------- the battle
        void DrawPlay(Surf s)
        {
            double now = Now();
            int sky = custom != null ? CustomSky : tutorial ? Rules.MAP_SKY + 1 : MapSky(level);
            if (custom == null && level == Rules.FINAL && form == 3 && !tutorial) sky = 8;      // the storm breaks and morning comes
            Backdrop(s, sky);
            bool wide = sides.Count == 2, stage = !tutorial && Stage;         // wide: two arenas on screen
            if (custom == null) DrawFoes(s, stage);
            if (stage) Art.Hero(s, CX, 128, t, sides[0].hurt);
            else foreach (var p in Lanterns()) DrawSide(s, p, now, sky);
            DrawEffects(s);
            if (tutorial) { LessonBox(s); return; }
            if (custom != null) { CustomHud(s, now); DrawCombo(s); return; }
            if (two) TwoHud(s, now, stage);
            else if (wide) DuetHud(s, now);
            else Hud(s, now);
            if (!stage) DrawCombo(s);
            if (phase == "command" || phase == "impact")
            {
                foreach (var p in players) DrawCommand(s, p);
                for (int i = 0; i < foes.Count; i++)
                {
                    if (phase != "impact" || foes[i].took == 0) continue;
                    var at = FoeSpot(i);
                    bool small = duet && foes.Count == 2;
                    Text(s, foes[i].took.ToString(), at.x, Max(2, at.y - (small ? 24 : wide ? 40 : 50) - (int)((1.1 - wait) * 12)), AMBER, small ? 2 : 3, 'c');
                }
            }
            else if (phase == "speech") DrawSpeech(s);
            else if (phase == "guard" && turn > 1 && banner != null && now < turnStart + 1.3)
            {
                var (word, col) = banner.Value;
                if (wide) { Panel(s, 240 - TextW(word) / 2 - 12, 100, TextW(word) + 24, 22, col); Text(s, word, CX, 107, col, 1, 'c'); }
                else Text(s, word, CX, 58, col, TextW(word, 2) < 220 ? 2 : 1, 'c');
            }
            else if (now < 1.6 && turn == 1)
            {
                int y = wide ? 104 : 62;
                if (wide) Panel(s, 110, 94, 260, 46);
                Text(s, MapName(level), CX, y, AMBER, 2, 'c');
                Text(s, "NOW PLAYING: " + snd.songName, CX, y + 21, CREAM, 1, 'c');
            }
        }

        /// <summary>One arena: ring, lantern, shield and its arrows.</summary>
        void DrawSide(Surf s, Side p, double now, int sky, LevelData look = null)
        {
            look = look ?? custom;
            int cx = p.cx;
            var me = p.me;
            Col top = Scenery.Colours(sky)[0], mid = Scenery.Colours(sky)[1];
            if (look != null && look.ring > 0) { mid = Backdrops.PAINTS[look.ring].col; top = Mix(INK, mid, 0.3); }
            // the ring: quiet enough that the arrows always win
            s.Circle(Mix(INK, top, me.dead ? 0.1 : 0.55), cx, CY, SPAWN + 6);
            s.Circle(Mix(mid, INK, 0.35 - beat * 0.3), cx, CY, SPAWN + 6, 1);
            Col dot = Mix(mid, INK, 0.25);
            for (int i = 0; i < 8; i++)
                for (int r = 36; r < SPAWN; r += i % 2 == 0 ? 12 : 24)
                {
                    var q = Polar(cx, CY, Ang8(i), r);
                    int k = i % 2 == 0 ? 2 : 1;
                    s.Fill(dot, q.x, q.y, k, k);
                }
            if (me.dead)
            {
                Art.Hero(s, cx, CY, t, 0, false);
                Text(s, "LIGHT OUT", cx, CY + 24, EMBER, 1, 'c');
                return;
            }
            s.Circle(Mix(mid, CREAM, beat * 0.4), cx, CY, R_SHIELD + 4 + (int)(beat * 3), 1);
            if (me.safe > 0)                             // blink, inside a ring that runs out with the time left
                for (int i = 0; i < 24; i++)
                    if (i / 24.0 < me.safe / Rules.SAFE_TIME)
                    {
                        var q = Polar(cx, CY, -PI / 2 + i * PI / 12, 16);
                        s.Fill(CREAM, Round(q.x), Round(q.y), 2, 2);
                    }
            if (me.safe <= 0 || t % 0.16 < 0.09) Art.Hero(s, cx, CY, t, p.hurt);
            if (tutorial && p.live.Count > 0 && t % 0.4 < 0.28)      // dotted ghost of where the shield should go
            {
                var a = p.live[0];
                Col c = A_COL[a.kind].light;
                for (int i = -3; i < 4; i++) { var q = Polar(cx, CY, a.NeedAng(now) + i * 0.2, R_SHIELD + 7); s.Fill(c, Round(q.x) - 1, Round(q.y) - 1, 2, 2); }
            }
            Art.Shield(s, cx, CY, p.shield.ang, p.flash);
            for (int n = p.live.Count - 1; n >= 0; n--)
            {
                var a = p.live[n];
                string kind = a.kind;
                var (light, dark) = A_COL[kind];
                bool holding = a.state == "hold";
                if (a.kind == "slider") { DrawSlider(s, a, now, cx, light, dark); if (holding) continue; }
                else if (a.hold > 0)                     // the green tail
                {
                    double near = holding ? 0 : Max(0, (a.t - now) / a.travel), far = Max(near, Min(1, (a.t + a.hold - now) / a.travel));
                    V e0 = Polar(cx, CY, Ang8(a.dir), Lerp(R_SHIELD + 3, SPAWN, near)), e1 = Polar(cx, CY, Ang8(a.dir), Lerp(R_SHIELD + 3, SPAWN, far));
                    int x0 = (int)Round(e0.x), y0 = (int)Round(e0.y), x1 = (int)Round(e1.x), y1 = (int)Round(e1.y);
                    if (far > near)
                    {
                        s.Line(INK, x0, y0, x1, y1, 9);
                        s.Line(dark, x0, y0, x1, y1, 7);
                        s.Line(light, x0, y0, x1, y1, holding ? 5 : 3);
                    }
                    if (holding)
                    {
                        Glow(s, x0, y0, 12, Mix(INK, light, 0.5));
                        if (a.slip > 0 && t % 0.1 < 0.05) Text(s, "HOLD!", cx, CY - 48, light, 1, 'c');
                        continue;
                    }
                }
                var (x, y) = a.Pos(now, cx);
                double left = a.t - now - a.rush;
                if (a.kind == "blue" && left > 0 && left < a.wait)
                {
                    if (left < a.wait * 0.6) x += (int)(t * 30) % 2;
                    if (left < 0.2) Glow(s, x, y, 14, Mix(INK, CREAM, 0.5));      // it flashes just before it rushes
                }
                for (int g = 3; g > 0; g--)              // a trail behind it
                {
                    var q = a.Pos(now - g * 0.022, cx);
                    s.Fill(Mix(INK, dark, 1 - g * 0.22), (int)q.x - 1, (int)q.y - 1, 3, 3);
                }
                if (n == 0 || goodbye || a.IsFood) Glow(s, x, y, 11, Mix(INK, dark, 0.45));      // the next arrow to land glows
                Art.DrawArrow(s, x, y, a.Heading(now, cx), kind, 1, a.Way);
            }
        }

        /// <summary>The road a slider will take round the ring, and the ball that rides on it.</summary>
        void DrawSlider(Surf s, Arrow a, double now, int cx, Col light, Col dark, int cy = CY, double r = R_SHIELD + 9)
        {
            double from = a.NeedAng(now), to = a.NeedAng(a.t + a.hold);
            int n = Max(1, (int)(Abs(to - from) * 9));
            var road = new PL();
            for (int i = 0; i <= n; i++) { var q = Polar(cx, cy, Lerp(from, to, i / (double)n), r); road.Add(Round(q.x), Round(q.y)); }
            if (road.Count > 1) { s.Lines(INK, road, 7); s.Lines(dark, road, 5); s.Lines(light, road, 1); }
            var end = Polar(cx, cy, to, r);
            s.Circle(INK, (int)end.x, (int)end.y, 6);
            s.Circle(light, (int)end.x, (int)end.y, 5, 2);
            if (a.state != "hold") return;
            var ball = Polar(cx, cy, from, r);
            Glow(s, ball.x, ball.y, 14, Mix(INK, light, 0.5));
            s.Circle(INK, (int)ball.x, (int)ball.y, 7);
            s.Circle(a.slip > 0.05 && t % 0.1 < 0.05 ? WARN : CREAM, (int)ball.x, (int)ball.y, 5);
            if (a.slip > 0.05 && t % 0.1 < 0.05) Text(s, "FOLLOW IT!", cx, cy - 48, light, 1, 'c');
        }

        /// <summary>Beside the ring: centre x, top y and size of a player's combo counter.</summary>
        (int x, int y, int k) ComboSpot(int i) => sides.Count == 1 ? (378, 20, 4) : i == 0 && duet ? (28, 32, 2) : (452, 32, 2);

        void DrawCombo(Surf s)
        {
            for (int i = 0; i < players.Count; i++)
            {
                var me = players[i].me;
                var (x, y, k) = ComboSpot(i);
                int n = me.combo;
                string word = n.ToString();
                if (n <= Rules.COMBO_SHOWS)
                {
                    if (me.lostT <= 0) continue;         // a broken combo drops away
                    double u = 1 - me.lostT / 0.9;
                    word = me.lost.ToString();
                    for (int j = 0; j < word.Length; j++)
                        Text(s, word.Substring(j, 1), x - TextW(word, k) / 2 + j * 6 * k + (j - word.Length / 2.0) * u * 9, y + u * u * 46, Mix(WARN, INK, u * 0.8), k);
                    continue;
                }
                Col col = n >= 100 ? new Col[] { AMBER, (255, 120, 170), TEAL, CREAM }[(int)(t * 9) % 4] : n >= 50 ? AMBER : n >= 25 ? TEAL : CREAM;
                int w = TextW(word, k);
                if (n >= 25)                             // it catches fire, and burns higher as it grows
                {
                    double h = Min(1.0, n / 120.0);
                    for (int q = 0; q <= w / 5; q++)
                    {
                        double a = t * 7 + q * 1.7, fh = (5 + 13 * h) * (0.6 + 0.4 * Sin(a)) * k / 4;
                        int fx = x - w / 2 + q * 5, fy = y + 3 * k;
                        s.Poly(EMBER, new PL { { fx - 4, fy }, { fx + Sin(a * 1.3) * 3, fy - 4 * k - fh }, { fx + 5, fy } });
                        s.Poly(AMBER, new PL { { fx - 2, fy }, { fx + Sin(a * 1.3) * 2, fy - 3 * k - fh * 0.5 }, { fx + 3, fy } });
                    }
                }
                int lift = (int)(me.kick * 4 * k / 4), o = Max(1, k / 2), under = y + 7 * k + 4;
                s.Fill(INK, k == 4 ? x - 38 : x - 17, under - 2, k == 4 ? 76 : 34, k == 4 ? custom != null ? 22 : 33 : 11);
                foreach (int ox in new[] { -o, 0, o })   // a thick outline, so it reads on any sky or flame
                    foreach (int oy in new[] { -o, 0, o }) Text(s, word, x - w / 2 + ox, y - lift + oy, INK, k, 'l', false);
                Text(s, word, x - w / 2, y - lift, me.kick > 0.6 || n >= 25 ? (255, 252, 236) : col, k, 'l', false);
                if (k == 4)
                {
                    Text(s, "COMBO", x, under, col, 1, 'c');
                    Text(s, "SCORE X" + F1(Rules.ComboScore(n)), x, under + 11, CREAM, 1, 'c');
                    if (custom == null) Text(s, "STRIKE +" + (int)(Rules.ComboPower(n) * 100 + 1e-9) + "%", x, under + 22, n < 100 ? EMBER : col, 1, 'c');
                }
                else Text(s, "X" + F1(Rules.ComboScore(n)), x, under, col, 1, 'c');
                if (me.cheerT > 0) Text(s, me.cheer, duet ? players[i].cx : CX, CY - 78 - (int)((1.4 - me.cheerT) * 8), (int)(t * 12) % 2 == 0 ? AMBER : CREAM, 2, 'c');
            }
        }

        /// <summary>How much of this turn is over.</summary>
        double Progress(double now) => phase != "guard" ? 1 : Clamp01((now - turnStart) / Max(1, turnEnd - turnStart));

        void DrawFoes(Surf s, bool stage)
        {
            bool pair = foes.Count == 2;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                var (x, y) = FoeSpot(i);
                bool roof = tutorial || stage || !pair && !duet, last = phase == "dying" && f.took > 0;
                if (roof && (f.hurt > 0 || last || !f.Alive)) Art.Roof(s, x, y);
                if (!f.Alive && !goodbye)                // falling foes flicker out
                {
                    double left = last ? wait - 0.5 : f.gone > 0 ? f.gone : phase == "impact" ? 1 : 0;
                    if (left <= 0 || left < 1 && t % 0.12 > 0.07) continue;
                }
                if (f.hurt > 0) x += (int)(Sin(f.hurt * 60) * 5 * f.hurt / 0.6);
                if (pair && !stage) Art.FoeSmall(s, f.n, x, y, t + i, beat, aim, form);
                else Art.Foe(s, f.n, x, y, t + i, beat, aim, roof, form);
            }
        }

        void FoeBar(Surf s, int x, int y, int w, Foe f)
        {
            s.Fill(INK, x - 1, y - 1, w + 2, 6);
            s.Fill(BARE, x, y, w, 4);
            s.Fill(CREAM, x, y, (int)(w * f.show / f.max), 4);
            s.Fill((226, 70, 90), x, y, Ceiling(w * f.hp / (double)f.max), 4);
        }

        /// <summary>How far you are, in the middle at the top on every kind of map. The ring starts right below it.</summary>
        void TopBar(Surf s, double part)
        {
            Bar(s, CX - 75, 4, 150, 9, part, reached >= 100 ? (110, 224, 96) : AMBER);
            string word = reached + "%";
            foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) }) Text(s, word, CX + dx, 5 + dy, INK, 1, 'c', false);
            Text(s, word, CX, 5, CREAM, 1, 'c', false);
        }

        /// <summary>One player, one lantern.</summary>
        void Hud(Surf s, double now)
        {
            var me = sides[0].me;
            var f = foes[0];
            Panel(s, 376, 84, 96, 104);
            Panel(s, 6, 6, 112, 34);
            Text(s, f.name, 15, 14, COPPER);
            Text(s, f.hp.ToString(), 109, 14, CREAM, 1, 'r');
            FoeBar(s, 15, 27, 94, f);
            var rows = new (string, string, Col)[]
            {
                ("MAP", level.ToString(), AMBER), ("SCORE", me.score.ToString(), CREAM),
                ("BLOCKED", me.perfect + me.good + me.miss > 0 ? (int)me.Accuracy + "%" : "-", CREAM), ("BEST RUN", me.maxcombo.ToString(), CREAM),
            };
            foreach (var (i, (name, v, col)) in Each(rows)) { Text(s, name, 386, 95 + i * 16, DIM); Text(s, v, 462, 95 + i * 16, col, 1, 'r'); }
            Text(s, "TURN " + Max(1, turn), 386, 163, DIM);
            s.Fill(DARK, 386, 175, 76, 3);
            s.Fill(TEAL, 386, 175, (int)(76 * Progress(now)), 3);
            TopBar(s, reached / 100.0);
            Panel(s, 376, 194, 96, 32);
            Text(s, "LV " + flame, 386, 202, DIM);
            Text(s, endless ? "ENDLESS" : me.hp + "/" + maxhp, 462, 202, me.hp > maxhp * 0.3 ? CREAM : WARN, 1, 'r');
            if (admin) Label(s, "ADMIN RUN", 424, 232, EMBER);
            s.Fill(BARE, 386, 213, 76, 5);
            s.Fill(CREAM, 386, 213, (int)(76 * me.hpShow / maxhp), 5);
            s.Fill(EMBER, 386, 213, 76 * me.hp / maxhp, 5);
            s.Fill(AMBER, 386, 213, 76 * me.hp / maxhp, 2);
        }

        /// <summary>One player, two lanterns: shared HP along the bottom, a bar for each foe.</summary>
        void TwoHud(Surf s, double now, bool stage)
        {
            var me = sides[0].me;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (!stage) { FoeBar(s, i == 0 ? 186 : 242, 63, 52, f); continue; }
                int x = i == 0 ? 24 : 320;
                Panel(s, x, 6, 136, 34);
                Text(s, f.name, x + 9, 14, f.Alive ? COPPER : DIM);
                Text(s, f.Alive ? f.hp.ToString() : "DOWN", x + 127, 14, f.Alive ? CREAM : DIM, 1, 'r');
                FoeBar(s, x + 9, 27, 118, f);
            }
            TopBar(s, reached / 100.0);
            if (!stage)
            {
                Text(s, Tip("WASD", "LEFT STICK"), 8, 6, P_COL[0]);
                Text(s, Tip("ARROWS", "RIGHT STICK"), 472, 6, P_COL[1], 1, 'r');
                Text(s, me.score.ToString(), 8, 18);
                s.Fill(DARK, 214, 70, 52, 2);
                s.Fill(TEAL, 214, 70, (int)(52 * Progress(now)), 2);
            }
            s.Fill(INK, 6, 255, 468, 14);
            s.Fill(BARE, 8, 257, 464, 10);
            s.Fill(CREAM, 8, 257, (int)(464 * me.hpShow / maxhp), 10);
            s.Fill(EMBER, 8, 257, 464 * me.hp / maxhp, 10);
            s.Fill(AMBER, 8, 257, 464 * me.hp / maxhp, 2);
            s.Fill(INK, CX - 62, 257, 124, 10);
            Text(s, "LV " + flame + "   " + (endless ? "ENDLESS" : me.hp + "/" + maxhp) + (admin ? "   ADMIN" : ""), CX, 259, CREAM, 1, 'c');
        }

        void DuetHud(Surf s, double now)
        {
            for (int i = 0; i < 2; i++)
            {
                var me = sides[i].me;
                bool l = i == 0;
                int x = l ? 8 : 292, w = (int)(180 * me.hpShow / maxhp);
                Text(s, (l ? "P1 " : "P2 ") + Holding(i), l ? 8 : 472, 6, P_COL[i], 1, l ? 'l' : 'r');
                Text(s, me.score.ToString(), l ? 8 : 472, 18, CREAM, 1, l ? 'l' : 'r');
                s.Fill(INK, x - 2, 257, 184, 11);
                s.Fill(BARE, x, 259, 180, 7);
                s.Fill(CREAM, l ? x : x + 180 - w, 259, w, 7);
                w = 180 * me.hp / maxhp;
                s.Fill(P_COL[i], l ? x : x + 180 - w, 259, w, 7);
                Text(s, endless ? "ENDLESS" : me.hp.ToString(), l ? 236 : 244, endless && !l ? 246 : 259, P_COL[i], 1, l ? 'r' : 'l');
            }
            TopBar(s, reached / 100.0);
            s.Fill(DARK, 200, 247, 80, 3);
            s.Fill(TEAL, 200, 247, (int)(80 * Progress(now)), 3);
            if (foes.Count == 1) FoeBar(s, 180, 18, 120, foes[0]);
            else { FoeBar(s, 186, 63, 52, foes[0]); FoeBar(s, 242, 63, 52, foes[1]); }
        }

        void DrawCommand(Surf s, Side p)
        {
            var me = p.me;
            var a = me.act;
            int cx = two ? CX : p.cx;
            const int w = 176;
            // every choice can be clicked: with two players each panel answers for its own
            void Pick(double y, double h, int i)
            {
                if (Over(cx - w / 2, y, w, h)) s.Fill((70, 56, 122), cx - w / 2 + 4, (int)y, w - 8, (int)h - 1);
                zones.Add(new Zone { x = cx - w / 2, y = y, w = w, h = h, pick = () => a.sel = i, act = () => { a.sel = i; KeyCommand(Yes(p)); } });
            }
            void Leave(double y) => Hot(cx - w / 2, y, w, 12, () => KeyCommand(No(p)));
            if (a.step == "strike" && !a.done) Hot(duet ? cx - 120 : 0, 0, duet ? 240 : W, H, () => KeyCommand(Yes(p)));
            if (a.step == "strike")                      // a spark runs along the diagonal; the middle hurts most
            {
                int x0 = cx - 72, y0 = CY + 52, x1 = cx + 72, y1 = CY - 52;
                s.Poly(INK, new PL { { x0 - 12, y0 - 2 }, { x1 - 12, y1 - 14 }, { x1 + 12, y1 + 2 }, { x0 + 12, y0 + 14 } });
                double x, y;
                for (int i = 0; i < 37; i++)
                {
                    double v = i / 36.0, off = Abs(v - 0.5) * 2;
                    Col c = off < 0.09 ? TEAL : off < 0.7 ? Mix(AMBER, EMBER, off * 1.3) : (110, 50, 70);
                    int h = 2 + (int)((1 - off) * 5);
                    x = Lerp(x0, x1, v); y = Lerp(y0, y1, v);
                    s.Line(c, (int)(x - h * 0.6), (int)(y - h * 0.8), (int)(x + h * 0.6), (int)(y + h * 0.8), 2);
                }
                double u = a.stop ?? Spark(a).at;
                x = Lerp(x0, x1, u); y = Lerp(y0, y1, u);
                Glow(s, x, y, 13, (90, 76, 40));
                s.Line(INK, (int)(x - 9), (int)(y - 12), (int)(x + 9), (int)(y + 12), 6);
                s.Line(CREAM, (int)(x - 8), (int)(y - 11), (int)(x + 8), (int)(y + 11), 3);
            }
            bool first = p == sides[0];
            bool OnPad(bool one) => pad != null && (one ? padCount > 1 : padCount > 0);
            if (a.done)
            {
                Panel(s, cx - w / 2, 208, w, 26, a.ate ? TEAL : AMBER);
                Text(s, a.msg, cx, 217, CREAM, 1, 'c');
            }
            else if (a.step == "strike")
            {
                Panel(s, cx - w / 2, 208, w, 26, AMBER);
                Text(s, "HIT THE MIDDLE!  " + (duet ? Tip("ANY KEY", "ANY BUTTON") : Tip("PRESS Z", "PRESS {OK}")), cx, 217, CREAM, 1, 'c');
            }
            else if (a.step == "target")
            {
                var alive = foes.Where(f => f.Alive).ToList();
                int h = 38 + 18 * alive.Count;
                Panel(s, cx - w / 2, 246 - h, w, h, EMBER);
                Text(s, "STRIKE WHO?", cx - 78, 256 - h, DIM);
                for (int i = 0; i < alive.Count; i++)
                {
                    int y = 270 - h + i * 18;
                    bool on = i == a.sel;
                    Pick(y - 5, 18, i);
                    Text(s, alive[i].name, cx - 64, y, on ? AMBER : CREAM);
                    FoeBar(s, cx + 30, y + 1, 48, alive[i]);
                    if (!on) continue;
                    Cursor(s, cx - 80, y);
                    var at = FoeSpot(foes.IndexOf(alive[i]));
                    double top = at.y - (foes.Count == 2 && !two ? 26 : 62);
                    if (t % 0.5 < 0.3 && top > 4) s.Poly(AMBER, new PL { { at.x - 6, top - 8 }, { at.x + 6, top - 8 }, { at.x, top } });      // point at them, too
                }
            }
            else if (a.step == "menu")
            {
                Panel(s, cx - w / 2, 184, w, 60, duet ? P_COL[sides.IndexOf(p)] : CREAM);
                var words = new[] { "STRIKE", "BAG  (" + me.Items + "/" + Rules.BAG_SIZE + ")" };
                for (int i = 0; i < 2; i++)
                {
                    Pick(190 + i * 18, 18, i);
                    Wide(s, cx - 72, 191 + i * 18, 144, 15, i == 0 ? RUST : (40, 140, 130), i == a.sel, words[i], "", i == 0 || me.Items > 0 ? CREAM : DIM);
                }
                Text(s, !duet ? Tip("ARROWS CHOOSE   Z OK", "STICK CHOOSES   {OK} OK") : OnPad(first) ? Tip("", "STICK MOVE  {OK} OK") : first ? "W/S MOVE  D OK" : "UP/DOWN  RIGHT OK", cx, 228, DIM, 1, 'c');
            }
            else
            {
                Panel(s, cx - w / 2, 158, w, 88, TEAL);
                foreach (var (i, k) in Each(Rules.FOODS))
                {
                    var f = Rules.FOOD[k];
                    int y = 169 + i * 15;
                    bool on = i == a.sel, has = me.bag[k] > 0;
                    Pick(y - 4, 15, i);
                    Art.Food(s, cx - 60, y + 3, k);
                    Text(s, f.name + " X" + me.bag[k], cx - 46, y, on ? AMBER : has ? CREAM : FADED);
                    Text(s, f.hp > 0 ? "+" + f.hp : "FULL", cx + 78, y, has ? TEAL : FADED, 1, 'r');
                    if (on) Cursor(s, cx - 80, y);
                }
                Leave(230);
                Text(s, !duet ? Tip("Z EAT   X BACK", "{OK} EAT   {BACK} BACK") : OnPad(first) ? Tip("", "{OK} EAT  {BACK} BACK") : first ? "D EAT  A BACK" : "RIGHT EAT  LEFT BACK", cx, 232, DIM, 1, 'c');
            }
        }

        void DrawSpeech(Surf s)
        {
            var rows = lines.SelectMany(ln => Wrap(ln, 36)).ToList();
            int h = 32 + 12 * rows.Count + (title != null ? 18 : 0), y = 246 - h;
            Panel(s, 122, y, 236, h, title != null || special != null ? EMBER : CREAM);
            if (title != null) { Text(s, title, CX, y + 10, AMBER, TextW(title, 2) < 220 ? 2 : 1, 'c'); y += 18; }
            Text(s, speaker.name, 134, y + 10, COPPER);
            Text(s, Tip("", "{BACK} SKIP  {ALL} ALL"), 349, y + 10, DIM, 1, 'r');
            int left = Typed(s, rows, (int)(st * 45), 134, y + 23, 0);
            if (left > 0 && t % 0.8 < 0.5) Text(s, Tip("Z", "{OK}"), 349, 231, AMBER, 1, 'r');
        }

        void LessonBox(Surf s)
        {
            int all = Words.LESSONS.Length;
            var l = Words.LESSONS[Min(lesson, all - 1)];
            Col col = l.kinds.Length == 1 ? A_COL[l.kinds[0]].light : AMBER;
            Panel(s, 364, 22, 112, 226, col);
            Text(s, "LESSON " + Min(lesson + 1, all) + "/" + all, 374, 34, DIM);
            Text(s, l.name, 374, 48, col);
            foreach (var (i, ln) in Each(Wrap(Advice(l.advice), 16))) Text(s, ln, 374, 64 + i * 11);
            for (int i = 0; i < l.goal; i++) s.Fill(i < count ? col : DARK, 374 + i % 6 * 15, 160 + i / 6 * 10, 11, 6);
            string note = rest > 0 ? "WELL DONE!" : Advice(tip);
            foreach (var (i, ln) in Each(Wrap(note, 16))) Text(s, ln, 374, 184 + i * 11, note.StartsWith("OOPS", StringComparison.Ordinal) ? (255, 130, 120) : TEAL);
            Text(s, "ENDLESS FLAME", 374, 222, EMBER);
            Text(s, Tip("X: PAUSE/SKIP", "{START}: PAUSE"), 374, 234, DIM);
            if (rest > 0) Text(s, lesson == all - 1 ? "YOU ARE READY!" : "NICE!", CX, 66, AMBER, 2, 'c');
            else Text(s, "DOTS SHOW WHERE THE SHIELD GOES", CX, 6, CREAM, 1, 'c');
        }

        void DrawPause(Surf s)
        {
            DrawPlay(s);
            Panel(s, 170, 70, 140, 30);
            Text(s, "PAUSED", 240, 79, AMBER, 2, 'c');
            MenuBox(s, PauseItems, 104);
        }

        // -------------------------------------------------------- after a fight
        void DrawOver(Surf s)
        {
            if (custom != null) { DrawCustomEnd(s, false); return; }
            var me = sides[0].me;
            s.Fill(INK);
            DrawEffects(s);
            Art.Hero(s, CX, 92, t, 0, false);
            for (int i = 0; i < 5; i++)                  // a thread of smoke
            {
                double yy = 86 - (t * 14 + i * 9) % 45;
                s.Fill((84, 80, 108), (int)(CX + Sin(yy * 0.2 + t) * 4), (int)yy, 2, 2);
            }
            Text(s, "THE LIGHT WENT OUT", 240, 122, EMBER, 2, 'c');
            Text(s, "BUT AN EMBER REMEMBERS HOW TO BURN.", 240, 146, CREAM, 1, 'c');
            Text(s, reached + "%", 240, 30, furthest ? AMBER : CREAM, 4, 'c');
            if (furthest) Text(s, "NEW BEST!", 240, 64, AMBER, 1, 'c');
            else if (Percent(level) > 0) Text(s, "BEST " + Percent(level) + "%", 240, 64, DIM, 1, 'c');
            Text(s, me.perfect + me.good + " BLOCKED   BEST COMBO " + me.maxcombo, 240, 162, DIM, 1, 'c');
            MenuBox(s, new[] { "TRY AGAIN", "MAPS" }, 184);
        }

        void DrawResult(Surf s)
        {
            if (custom != null) { DrawCustomEnd(s, true); return; }
            var me = sides[0].me;
            Backdrop(s, MapSky(level));
            Label(s, "STORM WEATHERED!", 240, 14, AMBER, 2);
            Panel(s, 90, 44, 300, 116);
            var rows = new[] { ("SCORE", me.score.ToString()), ("PERFECT", me.perfect.ToString()), ("GOOD", me.good.ToString()), ("MISSED", me.miss.ToString()),
                ("BEST COMBO", me.maxcombo.ToString()), ("BLOCKED", F1(me.Accuracy) + "%") };
            foreach (var (i, (n, v)) in Each(rows))
                if (st > 0.15 * i) { Text(s, n, 106, 54 + i * 14, DIM); Text(s, v, 262, 54 + i * 14, CREAM, 1, 'r'); }
            if (st > 1)
            {
                Col col = rank == "S" ? AMBER : rank == "A" ? TEAL : rank == "B" ? CREAM : DIM;
                Glow(s, 328, 92, 34, Mix(INK, col, 0.4));
                Text(s, rank, 330, 72, col, 6, 'c');
                if (record) Text(s, "NEW BEST!", 328, 134, AMBER, 1, 'c');
            }
            if (admin)
            {
                Text(s, "THIS WIN WAS NOT SAVED.", 240, 138, EMBER, 1, 'c');
                Text(s, "YOUR HP IS " + (maxhp > 0 && !endless ? "SET TO " + maxhp : "INFINITE") + " IN OPTIONS.", 240, 149, CREAM, 1, 'c');
            }
            if (st > 1 && !admin)
            {
                int now = Rules.FlameOf(xp);
                Text(s, was < Rules.MAX_FLAME ? "XP +" + gain : "XP MAX", 106, 140, TEAL);
                Text(s, "FLAME LV " + now, 262, 140, CREAM, 1, 'r');
                if (now > was) Text(s, t % 2 < 1 ? "LEVEL UP!" : "HP " + Rules.FlameHp(was) + " > " + Rules.FlameHp(now), 328, 145, TEAL, 1, 'c');
                XpBar(s, 106, 150, 156);
            }
            Label(s, Words.FOES[Rules.MapOf(level).foe].name + ": " + Words.FOES[Rules.MapOf(level).foe].win, 240, 163);
            MenuBox(s, ResultItems, 172);
            Art.Hero(s, 64, 214, t);
            Art.Shield(s, 64, 214, t * 2);
        }

        void DrawDuel(Surf s)
        {
            Backdrop(s, MapSky(level));
            Label(s, winner < 0 ? "IT IS A DRAW!" : "PLAYER " + (winner + 1) + " WINS!", 240, 13, winner < 0 ? CREAM : P_COL[winner], 3);
            Label(s, why, 240, 44);
            for (int i = 0; i < 2; i++)
            {
                var me = sides[i].me;
                int x = 40 + i * 206;
                Panel(s, x, 58, 194, 112, winner == i || winner < 0 ? P_COL[i] : DIM);
                Text(s, "PLAYER " + (i + 1) + " - " + Holding(i), x + 14, 70, P_COL[i]);
                var rows = new[] { ("FLAME", me.dead ? "OUT" : endless ? "ENDLESS" : me.hp.ToString()), ("SCORE", me.score.ToString()),
                    ("BLOCKED", F1(me.Accuracy) + "%"), ("PERFECT", me.perfect.ToString()), ("BEST COMBO", me.maxcombo.ToString()) };
                foreach (var (j, (n, v)) in Each(rows)) { Text(s, n, x + 14, 88 + j * 15, DIM); Text(s, v, x + 180, 88 + j * 15, CREAM, 1, 'r'); }
                Art.Hero(s, 90 + i * 300, 214, t, 0, !me.dead);
                if (winner == i) Art.Shield(s, 90 + i * 300, 214, t * 2, 0.4);
            }
            MenuBox(s, new[] { "REMATCH", "MAPS" }, 182);
            Text(s, "2 PLAYER IS JUST FOR FUN: IT DOES NOT CLEAR THE MAP.", 240, 246, DIM, 1, 'c');
        }

        /// <summary>The morning after. Windows light up one by one.</summary>
        void DrawEnding(Surf s)
        {
            int n = Min(page, Words.ENDING.Length - 1);
            Hot(0, 0, W, H, Key.Enter);
            Backdrop(s, n < 1 ? 7 : 8);
            var rnd = new PyRandom(12);
            int lit = n < 6 ? 0 : n == 6 ? Min(70, (int)(st * 9)) : 70;
            for (int i = 0; i < lit; i++)
            {
                int x = rnd.Range(6, W - 8), y = rnd.Range(208, 246);
                Glow(s, x + 1, y + 2, 5, (44, 26, 8));
                s.Fill((255, 220, 130), x, y, 3, 4);
            }
            Art.Roof(s, 240, 112);
            if (n < 5)                                   // she fades into sparks as the pages turn
            {
                if (n < 4 || t % 0.3 < 0.2) FoeArt.All[Rules.MapOf(Rules.FINAL).foe](new Pen(s, 196, 118, t, 0, 0.3, 4));
                for (int i = 0; i < 6 + n * 8; i++)
                {
                    double u = (t * 0.25 + i * 0.137) % 1;
                    s.Fill((255, 226, 150), (int)(196 + Sin(i * 2.3 + t) * (10 + u * 26)), (int)(150 - u * 110), 2, 2);
                }
            }
            Glow(s, 240, 158, 40, (60, 34, 12));
            Art.Hero(s, 240, 158, t);
            Panel(s, 60, 14, 360, 50);
            if (Typed(s, Wrap(Words.ENDING[n], 54), (int)(st * 26), 74, 26) > 0 && t % 0.8 < 0.5) Text(s, Tip("Z", "{OK}"), 407, 49, AMBER, 1, 'r');
        }
    }
}
