// The start menu and the screens behind its buttons: Change Icon, Profile, Advancements, Arrows and Create.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using Arrowythm.Online;
using static Arrowythm.Px;
using static Arrowythm.Dir;

namespace Arrowythm
{
    public partial class Game
    {
        /// <summary>Every button of the start menu: name, centre, size, and what it says.</summary>
        static readonly (string id, int x, int y, int size, string word)[] HOME =
        {
            ("play", 240, 116, 82, "PLAY THE 6 MAIN MAPS, ONE FOR EACH SONG"), ("icon", 134, 116, 62, "PICK YOUR FLAME AND ITS COLOUR"), ("create", 346, 116, 62, "BUILD YOUR OWN LEVELS"),
            ("profile", 42, 116, 44, "PROFILE"),
            ("awards", 51, 194, 32, "UNLOCK NEW FLAMES"), ("arrows", 105, 194, 32, "SEE WHAT EVERY ARROW DOES"), ("servers", 159, 194, 32, "SERVERS AND YOUR ONLINE ACCOUNT"), ("options", 213, 194, 32, "SOUND, TIMING AND SCREEN SHAKE"),
            ("mode", 267, 194, 32, "MODE"), ("tutorial", 321, 194, 32, "PRACTISE WITH A FLAME THAT NEVER GOES OUT"), ("help", 375, 194, 32, "HOW TO PLAY"),
            ("quit", 18, 18, 24, "QUIT"), ("duels", 438, 116, 44, "FIGHT ANOTHER PLAYER, LIVE"), ("stars", 429, 194, 32, "THE PLAYERS WITH THE MOST STARS"),
        };

        /// <summary>The closest button in a direction.</summary>
        static int Beside(int from, int d)
        {
            var a = HOME[from];
            int hit = from;
            double near = 1e9;
            for (int i = 0; i < HOME.Length; i++)
            {
                double dx = HOME[i].x - a.x, dy = HOME[i].y - a.y;
                double along = d == RIGHT ? dx : d == LEFT ? -dx : d == DOWN ? dy : -dy, across = Abs(d == RIGHT || d == LEFT ? dy : dx);
                if (i == from || along < 6 || across > along * 2.6) continue;
                double far = along + across * 1.6;
                if (far < near) { near = far; hit = i; }
            }
            return hit;
        }

        void KeyTitle(Key k)
        {
            code += k == Key.A ? "a" : k == Key.D ? "d" : k == Key.M ? "m" : k == Key.I ? "i" : k == Key.N ? "n" : " ";
            if (code.EndsWith("admin"))                  // typed on the title screen
            {
                code = "";
                snd.Play("heal");
                Go("admin");
                sel = Array.IndexOf(Rules.HP_CHOICES, opts.hp);
                return;
            }
            if (code.Length > 5) code = code.Substring(code.Length - 5);
            int d = Way(k);
            if (d >= 0)
            {
                int next = Beside(sel, d);
                note = "";
                if (next != sel) { sel = next; typed = st; snd.Play("move"); }
                return;
            }
            if (k == Key.Tab) { CycleMode(); return; }
            if (!IsOk(k)) return;
            snd.Play("ok");
            home = sel;
            switch (HOME[sel].id)
            {
                case "play": Go("levels"); break;
                case "icon": Go("icon"); iconRow = 0; sel = Art.Look; break;
                case "servers": OpenServers(); break;
                case "duels": OpenDuels(); break;
                case "stars": OpenStars(); break;
                case "mode": CycleMode(); break;
                case "tutorial": StartTutorial(); break;
                case "quit": Save(); onQuit(); break;
                default: Go(HOME[sel].id); break;
            }
        }
        int home;                                        // the button to come back to

        // --------------------------------------------------------- start menu
        /// <summary>A chunky square button. The one you are on is bigger and bounces.</summary>
        void Button(Surf s, int x, int y, int size, Col col, bool on)
        {
            if (on) size += 4 + (int)Round(Sin(t * 7) * 1.5);
            int h = size / 2, l = x - h, u = y - h;
            s.Fill(INK, l + 1, u - 1, size - 2, size + 5);
            s.Fill(INK, l - 1, u + 1, size + 2, size + 1);
            s.Fill(on ? CREAM : Mix(col, INK, 0.45), l + 1, u + 1, size - 2, size);
            s.Fill(on ? CREAM : Mix(col, INK, 0.45), l + 2, u, size - 4, size + 2);
            s.Fill(Mix(col, INK, 0.3), l + 3, u + 3, size - 6, size - 3);
            s.Fill(col, l + 3, u + 3, size - 6, size - 7);
            s.Fill(Mix(col, (255, 255, 255), 0.35), l + 4, u + 3, size - 8, 2);
            s.Fill(Mix(col, (255, 255, 255), 0.14), l + 3, u + 5, size - 6, size / 3);
        }

        static void Trophy(Surf s, int x, int y)
        {
            s.Circle(INK, x, y - 2, 9);
            s.Fill(AMBER, x - 5, y - 8, 10, 8);
            s.Fill(AMBER, x - 3, y, 6, 2);
            s.Fill(COPPER, x - 8, y - 7, 2, 5); s.Fill(COPPER, x + 6, y - 7, 2, 5);
            s.Fill(CREAM, x - 3, y - 7, 2, 5);
            s.Fill(COPPER, x - 1, y + 2, 2, 3);
            s.Fill(COPPER, x - 5, y + 5, 10, 2);
        }

        void HomeSign(Surf s, string id, int x, int y)
        {
            switch (id)
            {
                case "play":
                    s.Poly(INK, new PL { { x - 19, y - 27 }, { x + 28, y }, { x - 19, y + 27 } });
                    s.Poly(AMBER, new PL { { x - 15, y - 21 }, { x + 21, y }, { x - 15, y + 21 } });
                    s.Poly((255, 236, 150), new PL { { x - 15, y - 21 }, { x + 21, y }, { x - 15, y } });
                    break;
                case "icon": Art.Icon(s, x, y + 5, 2, t); break;
                case "create":                           // a hammer over a block
                    s.Fill(INK, x - 17, y + 2, 20, 18); s.Fill(TEAL, x - 15, y + 4, 16, 14); s.Fill(CREAM, x - 13, y + 6, 4, 2);
                    s.Line(INK, x - 8, y + 10, x + 10, y - 10, 8); s.Line(COPPER, x - 8, y + 10, x + 10, y - 10, 4);
                    s.Poly(INK, new PL { { x - 2, y - 14 }, { x + 7, y - 22 }, { x + 23, y - 6 }, { x + 14, y + 3 } });
                    s.Poly(CREAM, new PL { { x + 1, y - 14 }, { x + 7, y - 19 }, { x + 20, y - 6 }, { x + 14, y - 1 } });
                    break;
                case "profile": s.Circle(INK, x, y - 4, 7); s.Circle(CREAM, x, y - 4, 5); s.Fill(INK, x - 10, y + 3, 20, 10); s.Fill(CREAM, x - 8, y + 5, 16, 7); break;
                case "awards": Trophy(s, x, y); break;
                case "arrows": Art.DrawArrow(s, x + 7, y - 6, -PI / 4, "white"); break;
                case "options":
                    for (int i = 0; i < 8; i++) { var q = Polar(x, y, i * PI / 4, 9); s.Fill(INK, q.x - 3, q.y - 3, 6, 6); }
                    for (int i = 0; i < 8; i++) { var q = Polar(x, y, i * PI / 4, 8); s.Fill(CREAM, q.x - 2, q.y - 2, 4, 4); }
                    s.Circle(CREAM, x, y, 7); s.Circle(INK, x, y, 3);
                    break;
                case "mode":
                    if (opts.mode == "duet") { s.Circle(P_COL[0], x - 5, y, 5); s.Circle(P_COL[1], x + 5, y, 5); }
                    else { s.Circle(INK, x, y, 9); s.Circle(AMBER, x, y, 7); }
                    break;
                case "tutorial": s.Poly(INK, new PL { { x - 12, y - 3 }, { x, y - 9 }, { x + 12, y - 3 }, { x, y + 3 } }); s.Fill(INK, x - 6, y, 12, 6); s.Fill(AMBER, x + 9, y - 3, 2, 9); break;
                case "servers":
                    foreach (int i in new[] { -8, 1 }) { s.Fill(INK, x - 10, y + i - 1, 20, 9); s.Fill(CREAM, x - 9, y + i, 18, 7); s.Fill(i < 0 ? AMBER : TEAL, x + 4, y + i + 2, 3, 3); s.Fill(DIM, x - 7, y + i + 3, 8, 1); }
                    break;
                case "duels":                            // two arrows crossed
                    foreach (int i in new[] { -1, 1 })
                    {
                        s.Line(INK, x - i * 11, y + 11, x + i * 9, y - 9, 6); s.Line(CREAM, x - i * 11, y + 11, x + i * 9, y - 9, 2);
                        s.Poly(INK, new PL { { x + i * 14, y - 14 }, { x + i * 2, y - 12 }, { x + i * 12, y - 2 } }); s.Poly(i < 0 ? AMBER : TEAL, new PL { { x + i * 12, y - 12 }, { x + i * 5, y - 11 }, { x + i * 11, y - 5 } });
                    }
                    break;
                case "stars": Star(s, x, y, 10, STAR); break;
                case "help": Text(s, "?", x + 1, y - 7, CREAM, 2, 'c'); break;
                case "quit": s.Line(CREAM, x - 4, y - 4, x + 3, y + 3, 3); s.Line(CREAM, x + 3, y - 4, x - 4, y + 3, 3); break;
            }
        }

        static readonly Dictionary<string, string> LABEL = new Dictionary<string, string>
        {
            ["icon"] = "CHANGE ICON", ["play"] = "PLAY", ["create"] = "CREATE", ["awards"] = "AWARDS", ["arrows"] = "ARROWS", ["servers"] = "SERVERS", ["duels"] = "DUEL", ["stars"] = "STARS", ["options"] = "OPTIONS", ["mode"] = "MODE", ["tutorial"] = "TUTORIAL", ["help"] = "HELP",
        };
        static readonly Dictionary<string, Col> HOME_COL = new Dictionary<string, Col>
        {
            ["play"] = (92, 196, 70), ["icon"] = (92, 196, 70), ["create"] = (92, 196, 70), ["profile"] = (70, 130, 220), ["awards"] = (150, 84, 200), ["arrows"] = (52, 140, 180), ["servers"] = (60, 150, 110), ["duels"] = (208, 84, 48), ["stars"] = (196, 140, 30),
            ["options"] = (120, 116, 150), ["mode"] = (32, 118, 122), ["tutorial"] = (214, 122, 60), ["help"] = (190, 70, 110), ["quit"] = (200, 56, 60),
        };

        void DrawTitle(Surf s)
        {
            Backdrop(s, 0);
            // the ground slides by, and your own flame hops along it
            const int ground = 230;
            int slide = (int)(t * 60) % 32;
            s.Fill((38, 28, 66), 0, ground, W, H - ground);
            for (int x = -slide; x < W; x += 32) { s.Fill((56, 42, 92), x + 1, ground + 3, 30, 19); s.Fill((48, 36, 80), x + 1, ground + 24, 30, 22); }
            s.Fill(CREAM, 0, ground, W, 1);
            double run = t * 0.16 % 1.25, hop = t * 1.5 % 1;
            Art.Hero(s, run * 560 - 40, ground - 9 - (hop < 0.7 ? Sin(hop / 0.7 * PI) * 20 : 0), t);
            Logo(s, 240, 18);
            Text(s, "V" + Release.NOW, 474, 255, CREAM, 1, 'r');
            for (int i = 0; i < HOME.Length; i++)
            {
                var b = HOME[i];
                int at = i;
                Hot(b.x - b.size / 2, b.y - b.size / 2, b.size, b.size + 4, Key.Enter, () => sel = at);
                Button(s, b.x, b.y, b.size, HOME_COL[b.id], i == sel);
                HomeSign(s, b.id, b.x, b.y);
                if (LABEL.TryGetValue(b.id, out var label)) Text(s, label, b.x, b.y + b.size / 2 + (i < 3 ? 9 : 7), i == sel ? AMBER : CREAM, 1, 'c');
            }
            Text(s, playerName, playerName.Length > 13 ? 4 : 42, 146, AMBER, 1, playerName.Length > 13 ? 'l' : 'c');
            int lv = Rules.FlameOf(xp);
            Panel(s, 402, 6, 72, 30, TEAL);
            Text(s, "LEVEL " + lv, 438, 13, AMBER, 1, 'c');
            XpBar(s, 411, 25, 54);
            var on = HOME[sel];
            if (net.Now.state == "up") Text(s, net.Now.online + " PLAYING NOW", 470, 48, TEAL, 1, 'r');
            string word = on.id == "mode" ? "MODE: " + ModeName + ".  " + ModeInfo : on.id == "profile" ? "PROFILE: " + playerName : on.word;
            if (busy || note != "") DrawNote(s, 238); else Text(s, word, 240, 238, CREAM, 1, 'c');
            Text(s, Tip("CLICK A BUTTON, OR USE ARROWS AND Z   F FULLSCREEN", "STICK OR D-PAD MOVE   {OK} OK"), 240, 255, DIM, 1, 'c');
        }

        // -------------------------------------------------------- change icon
        int iconRow;                                     // 0: looks, 1: colours

        void KeyIcon(Key k)
        {
            if (Back(k)) return;
            int d = Way(k), n = iconRow == 0 ? Icons.LOOKS.Length : Icons.TINTS.Length;
            if (d == LEFT || d == RIGHT) { sel = Mod(sel + (d == RIGHT ? 1 : -1), n); typed = st; snd.Play("move"); }
            else if (d >= 0) { iconRow = 1 - iconRow; sel = iconRow == 0 ? Art.Look : Art.Tint; snd.Play("move"); }
            else if (IsOk(k))
            {
                if (!Owns(iconRow == 0, sel)) { snd.Play("back"); return; }
                if (iconRow == 0) Art.Look = sel; else Art.Tint = sel;
                Save();
                snd.Play("heal");
            }
        }

        static void Padlock(Surf s, int x, int y)
        {
            s.Fill(INK, x - 6, y - 7, 12, 14);
            s.Fill(COPPER, x - 5, y - 1, 10, 7);
            s.Fill(COPPER, x - 4, y - 5, 2, 4); s.Fill(COPPER, x + 2, y - 5, 2, 4); s.Fill(COPPER, x - 3, y - 6, 6, 2);
            s.Fill(INK, x - 1, y + 1, 2, 3);
        }

        void DrawIcon(Surf s)
        {
            Backdrop(s, 1); Shade(s);
            Heading(s, "CHANGE ICON", 240, 8);
            bool looks = iconRow == 0, own = Owns(looks, sel);
            Panel(s, 180, 28, 120, 92);
            Glow(s, 240, 82, 44, (58, 28, 12));
            Art.Icon(s, 240, 84, 3, t, looks ? sel : Art.Look, looks ? Art.Tint : sel);
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? Icons.LOOKS.Length : Icons.TINTS.Length, step = row == 0 ? 38 : 28, x0 = 240 - n * step / 2, y = row == 0 ? 126 : 176, high = row == 0 ? 44 : 28;
                for (int i = 0; i < n; i++)
                {
                    int x = x0 + i * step, r = row, item = i;
                    Hot(x, y, step, high, () => { bool twice = iconRow == r && sel == item; iconRow = r; sel = item; if (Owns(r == 0, item) || twice) KeyDown(Key.Enter); else snd.Play("move"); });
                    bool on = row == iconRow && i == sel, worn = i == (row == 0 ? Art.Look : Art.Tint), have = Owns(row == 0, i);
                    Round(s, INK, x, y, step - 1, high + 2);
                    Round(s, on ? AMBER : worn ? TEAL : have ? (128, 118, 176) : (62, 56, 92), x + 1, y, step - 3, high);
                    Round(s, on ? (92, 62, 30) : have ? (48, 40, 90) : (24, 20, 46), x + 3, y + 2, step - 7, high - 4);
                    if (row == 0) Art.Icon(s, x + step / 2, y + 27, 1, t, i, Art.Tint, have);
                    else s.Blit(Art.Flame(t, 0, 0, i), x + step / 2 - 4, y + 7);
                    if (!have) Padlock(s, x + step / 2, y + (row == 0 ? 34 : 15));
                }
            }
            var a = Icons.For(looks, sel);
            Panel(s, 60, 210, 360, 42, own ? TEAL : EMBER);
            Text(s, looks ? Icons.LOOKS[sel].name + " FLAME" : Icons.TINTS[sel].name + " COLOUR", 74, 218, own ? AMBER : CREAM);
            Text(s, own ? sel == (looks ? Art.Look : Art.Tint) ? "WEARING IT" : Tip("Z", "{OK}") + ": WEAR IT" : "LOCKED", 407, 218, own ? TEAL : EMBER, 1, 'r');
            Text(s, a == null ? "YOURS FROM THE START." : a.how, 74, 233, own ? DIM : CREAM);
            if (!own) Text(s, Min(a.goal, a.have(this)) + "/" + a.goal, 407, 233, DIM, 1, 'r');
            Text(s, Tip("LEFT/RIGHT CHOOSE   UP/DOWN FLAME OR COLOUR   X BACK", "STICK CHOOSES   {OK} WEAR   {BACK} BACK"), 240, 258, DIM, 1, 'c');
        }

        // ------------------------------------------------------- advancements
        void KeyAwards(Key k)
        {
            if (Back(k)) return;
            int d = Way(k);
            if (d < 0) return;
            sel = Max(0, Min(Icons.ALL.Length - 1, sel + (d == DOWN ? 1 : d == UP ? -1 : d == RIGHT ? 6 : -6)));
            snd.Play("move");
        }

        void DrawAwards(Surf s)
        {
            Backdrop(s, 2); Shade(s);
            Heading(s, "ADVANCEMENTS", 240, 8);
            Text(s, earned.Count + "/" + Icons.ALL.Length, 466, 12, TEAL, 1, 'r');
            const int show = 6;
            int top = Max(0, Min(Icons.ALL.Length - show, sel - 2));
            for (int i = 0; i < show; i++)
            {
                var a = Icons.ALL[top + i];
                bool done = earned.Contains(a.id), on = top + i == sel;
                int item = top + i;
                Hot(20, 30 + i * 37, 434, 36, () => { sel = item; snd.Play("move"); });
                int y = 30 + i * 37, have = Max(0, Min(a.goal, a.have(this)));
                Panel(s, 20, y, 434, 35, on ? AMBER : done ? TEAL : DIM);
                int look = a.look == null ? 0 : Array.FindIndex(Icons.LOOKS, q => q.name == a.look), tint = a.tint == null ? 0 : Array.FindIndex(Icons.TINTS, q => q.name == a.tint);
                if (a.look != null) Art.Icon(s, 42, y + 20, 1, t, look, 0); else s.Blit(Art.Flame(t, 0, 0, tint), 38, y + 11);
                Text(s, a.name, 64, y + 8, done ? AMBER : CREAM);
                Text(s, a.how, 64, y + 20, DIM);
                Text(s, a.Prize, 442, y + 8, done ? TEAL : DIM, 1, 'r');
                if (done) Text(s, "DONE!", 442, y + 20, TEAL, 1, 'r');
                else
                {
                    Bar(s, 372, y + 21, 70, 5, have / (double)a.goal, AMBER);
                    Text(s, have + "/" + a.goal, 366, y + 20, DIM, 1, 'r');
                }
            }
            s.Fill(DARK, 462, 32, 4, 218);
            s.Fill(TEAL, 462, 32 + 218 * top / Icons.ALL.Length, 4, 218 * show / Icons.ALL.Length);
            Text(s, Tip("UP/DOWN SCROLL   X BACK", "STICK SCROLLS   {BACK} BACK"), 240, 258, DIM, 1, 'c');
        }

        // --------------------------------------------------------- arrow book
        void KeyBook(Key k)
        {
            if (Back(k)) return;
            int d = Way(k), n = ArrowBook.ALL.Length;
            if (d < 0) return;
            sel = Mod(sel + (d == RIGHT ? 1 : d == LEFT ? -1 : d == DOWN ? 3 : -3), n);
            shownAt = t;
            snd.Play("move");
        }

        double shownAt;
        Arrow sample;
        string sampleOf;
        int sampleNo, sampleAim;

        void DrawBook(Surf s)
        {
            Backdrop(s, 1); Shade(s);
            Heading(s, "ARROW BOOK", 240, 8);
            for (int i = 0; i < ArrowBook.ALL.Length; i++)
            {
                int x = 14 + i % 3 * 71, y = 32 + i / 3 * 72, item = i;
                bool on = i == sel;
                var info = ArrowBook.ALL[i];
                Hot(x, y, 70, 71, () => { sel = item; shownAt = t; snd.Play("move"); });
                Round(s, INK, x - 1, y, 71, 71);
                Round(s, on ? AMBER : met.Contains(info.kind) ? TEAL_D : (104, 96, 150), x, y, 69, 69);
                Round(s, on ? (92, 62, 30) : (34, 28, 66), x + 2, y + 2, 65, 65);
                Art.DrawArrow(s, x + 44, y + 28, 0, info.kind, 1.4);
                Text(s, info.name, x + 35, y + 53, on ? AMBER : CREAM, 1, 'c');
            }
            var a = ArrowBook.ALL[sel];
            Panel(s, 232, 32, 234, 214, A_COL[a.kind].light);
            Text(s, a.name, 246, 42, A_COL[a.kind].light, 2);
            Text(s, "MAP " + a.from + "+", 453, 46, DIM, 1, 'r');
            DrawSample(s, a.kind, 349, 134);
            foreach (var (i, ln) in Each(Wrap(a.about, 34))) Text(s, ln, 246, 210 + i * 11);
            Text(s, Tip("ARROWS CHOOSE   X BACK", "STICK CHOOSES   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        /// <summary>A small arena where one arrow keeps coming, and a shield that knows what to do.</summary>
        int samplePace = 100;
        void DrawSample(Surf s, string kind, int cx, int cy, int pace = 100, int aim = -1)      // aim: always block it on this side
        {
            const double lead = 0.4;
            if (sample == null || sampleOf != kind || samplePace != pace || sampleAim != aim || t - shownAt > sample.travel + sample.Tail + lead + 0.7)
            {
                if (sampleOf != kind) sampleNo = 0;
                var rnd = new PyRandom(sampleNo * 31 + 7);
                int k = Array.IndexOf(LevelData.KINDS, kind);
                var level = Rules.DifficultyOf(6);
                if (aim >= 0) { level.curveSide = 1; sample = ArrowOf(0, new Note { at = sampleNo++, kind = k, side = SideFor(k, aim), pace = pace }, level, 0.6); }
                else
                sample = Charts.Make(0, kind, new[] { RIGHT, UP, LEFT, DOWN }[sampleNo++ % 4], Rules.DifficultyOf(6), 0.6, rnd).At(pace / 100.0);
                samplePace = pace; sampleAim = aim;
                sample.t = sample.travel + lead;
                shownAt = t; sampleOf = kind;
            }
            var a = sample;
            double now = t - shownAt;
            while (a.bounces > 0 && now >= a.t) a.Bounce();
            if (a.kind == "slider" && now >= a.t && now < a.t + a.hold) a.state = "hold"; else a.state = "fly";
            double at = a.NeedAng(now);
            double turn = a.bounced ? 1 : Clamp01((now - a.t + 0.5) / 0.2);
            s.Circle(Mix(INK, A_COL[kind].dark, 0.3), cx, cy, 70, 1);
            Art.Hero(s, cx, cy, t);
            sampleAng += AngleTo(turn > 0 ? at : sampleAng, sampleAng) * 0.25;
            Art.Shield(s, cx, cy, sampleAng, Max(0, 1 - Abs(now - a.t) * 6));
            DrawMini(s, a, now, cx, cy, lead);
        }

        /// <summary>One arrow in a small arena.</summary>
        void DrawMini(Surf s, Arrow a, double now, int cx, int cy, double from = -99)
        {
            string kind = a.kind;
            var (light, dark) = A_COL[kind];
            if (a.kind == "slider") { DrawSlider(s, a, now, cx, light, dark, cy); if (now >= a.t) return; }
            if (now >= a.t + (a.kind == "green" ? a.hold : 0)) return;
            if (a.kind == "green")
            {
                V e0 = Polar(cx, cy, Ang8(a.dir), Lerp(26, 70, Clamp01((a.t - now) / a.travel))), e1 = Polar(cx, cy, Ang8(a.dir), Lerp(26, 70, Clamp01((a.t + a.hold - now) / a.travel)));
                s.Line(INK, (int)e0.x, (int)e0.y, (int)e1.x, (int)e1.y, 9); s.Line(dark, (int)e0.x, (int)e0.y, (int)e1.x, (int)e1.y, 7); s.Line(light, (int)e0.x, (int)e0.y, (int)e1.x, (int)e1.y, 3);
                if (now >= a.t) return;
            }
            V Near(V q) { double dx = q.x - cx, dy = q.y - cy, r = Sqrt(dx * dx + dy * dy), k = r <= R_SHIELD ? 1 : (R_SHIELD + (r - R_SHIELD) * 0.52) / r; return new V(cx + dx * k, cy + dy * k); }
            if (now < from) return;
            var p = Near(a.Pos(now, cx, cy));
            Art.DrawArrow(s, p.x, p.y, a.Heading(now, cx, cy), kind, 0.85, a.Way);
        }
        double sampleAng;

        // ------------------------------------------------------------ profile
        void KeyProfile(Key k)
        {
            if (Back(k)) return;
            if (!Choose(k, 4)) return;
            if (sel == 3) Go("title"); else if (sel == 2) { if (net.Now.SignedIn) { Go("server"); note = ""; lookAt = -99; } else OpenServers(); } else StartTyping(sel == 0 ? "name" : "status");
        }

        void DrawProfile(Surf s)
        {
            Backdrop(s, 3); Shade(s);
            Heading(s, "PROFILE", 240, 8);
            Panel(s, 20, 30, 440, 92, TEAL);
            Glow(s, 66, 82, 40, (58, 28, 12));
            Art.Icon(s, 66, 84, 3, t);
            Text(s, playerName, 116, 42, AMBER, 2);
            foreach (var (i, ln) in Each(Wrap(status == "" ? "NO STATUS YET." : status, 52))) Text(s, ln, 116, 62 + i * 11, status == "" ? DIM : CREAM);
            int lv = Rules.FlameOf(xp);
            Text(s, "FLAME LV " + lv, 116, 88, TEAL);
            XpBar(s, 190, 90, 120);
            Text(s, net.Now.SignedIn ? "SIGNED IN AS " + net.Now.user + (net.Now.me != null && net.Now.me.Yes("verified") ? ", VERIFIED CREATOR" : "") : "NOT SIGNED IN.", 116, 104, net.Now.SignedIn ? TEAL : DIM);
            Panel(s, 20, 126, 276, 122);
            int blocks = Stat("blocks"), done = cleared.Count;
            var rows = new[]
            {
                ("MAPS CLEARED", done + "/" + Rules.MAX_LEVEL), ("GAME COMPLETE", Total() + "%"), ("ARROWS BLOCKED", blocks.ToString()),
                ("PERFECTS", Stat("perfects").ToString()), ("BEST COMBO", Stat("combo").ToString()), ("TRIES", Stat("tries").ToString()),
                ("TIMES GONE OUT", Stat("deaths").ToString()), ("ADVANCEMENTS", earned.Count + "/" + Icons.ALL.Length),
            };
            foreach (var (i, (n, v)) in Each(rows)) { Text(s, n, 34, 136 + i * 13, DIM); Text(s, v, 282, 136 + i * 13, CREAM, 1, 'r'); }
            Panel(s, 302, 126, 158, 122);
            foreach (var (i, word) in Each(new[] { "CHANGE NAME", "CHANGE STATUS", "ONLINE ACCOUNT", "BACK" }))
            {
                int row = i;
                Hot(306, 137 + i * 18, 150, 18, Key.Enter, () => sel = row);
                Text(s, word, 336, 142 + i * 18, i == sel ? AMBER : CREAM);
                if (i == sel) Cursor(s, 317, 142 + i * 18);
            }
            Text(s, pad == null ? "" : "NEEDS A KEYBOARD", 381, 226, DIM, 1, 'c');
            if (!Typing) { Text(s, Tip("UP/DOWN CHOOSE   Z OK   X BACK", "STICK CHOOSES   {OK} OK   {BACK} BACK"), 240, 256, DIM, 1, 'c'); return; }
            zones.Clear();                               // nothing behind the box can be clicked
            Hot(140, 139, 100, 16, Key.Enter); Hot(240, 139, 100, 16, Key.Esc);
            Panel(s, 90, 96, 300, 66, AMBER);
            Text(s, field == "name" ? "YOUR NAME" : "YOUR STATUS", 240, 107, AMBER, 1, 'c');
            s.Fill(DARK, 104, 121, 272, 14);
            Text(s, draft + (t % 0.8 < 0.45 ? "-" : " "), 109, 125);
            Text(s, "ENTER SAVES   ESC CANCELS", 240, 144, DIM, 1, 'c');
        }

        /// <summary>The average of every main map's percentage.</summary>
        int Total() => Enumerable.Range(1, Rules.MAX_LEVEL).Sum(n => cleared.Contains(n) ? 100 : percents.TryGetValue(n.ToString(), out var p) ? p : 0) / Rules.MAX_LEVEL;
    }
}
