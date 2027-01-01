// Live duels against another player on the server: the same arrows, at the same moment, and the last light standing wins.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;
using Arrowythm.Online;

namespace Arrowythm
{
    public partial class Game
    {
        string duelMode = "";                            // "", find, host (waiting for a friend) or on (there is somebody to fight)
        Obj duel = new Obj(), rival = new Obj();         // what the server last said about the duel, and about the other player
        LevelData duelMap;
        string duelName = "", duelBy = "";
        int duelRun, duelAsk, duelSeen, duelOut;         // duelRun: goes up with every new duel, so late answers to an old one are ignored
        double duelNext, duelHeard, duelSent, duelAt = -1, duelFlame = 1;
        bool duelLoaded, duelReady, duelDead, duelDone, duelQuit, duelOver;
        bool Duelling => custom != null && duelMap != null && custom == duelMap;
        static readonly (int, int, int) GOOD = (110, 224, 96);

        // ----------------------------------------------------------- the arrows
        /// <summary>A minute and a half that starts gently and does not stay gentle. The same number always gives the same arrows.</summary>
        public static LevelData DuelLevel(int seed)
        {
            var r = new PyRandom(seed);
            bool lament = r.Value() < 0.5;
            var l = new LevelData { tune = lament ? "lament" : "battle", bpm = lament ? 208 : 150, speed = 11, hits = 6 };
            int half = lament ? 48 : 24;                 // the smallest step, in 48ths of a beat
            double step = l.Time(half);
            int last = -1;
            for (double t = step * 12; t < 88;)
            {
                double hard = Min(1, t / 80);
                var pool = DUEL_KINDS.Where(k => k.from <= t).ToArray();
                var kind = r.Value() < 0.45 - 0.2 * hard ? DUEL_KINDS[0] : r.Pick(pool);
                int side = r.Pick(new[] { 0, 2, 4, 6 });
                if (t > 45 && r.Value() < 0.18) side = (side + 1) % 8;
                if (side == last && r.Value() < 0.6) side = (side + 2) % 8;
                last = side;
                double gap = 0.95 - 0.55 * hard;
                if (kind.room > 0) t += step * Ceiling(kind.before / step);
                l.notes.Add(new Note { at = (int)Round(t / step) * half, kind = Array.IndexOf(LevelData.KINDS, kind.name), side = side });
                t += step * Max(1, Ceiling((gap + kind.room) / step - 0.01));
                if (r.Value() < 0.25) t += step;
            }
            return l;
        }

        /// <summary>from: seconds before it may appear. before and room: extra seconds left free around it.</summary>
        static readonly (string name, double from, double before, double room)[] DUEL_KINDS =
        {
            ("white", 0, 0, 0), ("yellow", 0, 0, 0), ("curved", 8, 0, 0), ("green", 14, 0, 0.9), ("stepper", 20, 0.2, 0.2),
            ("double", 28, 0.1, 1.0), ("uturn", 36, 0.2, 0.2), ("slider", 46, 0.2, 2.0), ("blue", 56, 0.2, 0.3),
        };

        // ------------------------------------------------------ finding somebody
        void OpenDuels() { Go("duels"); note = ""; lookAt = -99; }

        void StartDuel(string how, string level = "")
        {
            if (!net.Now.SignedIn) { Tell("SIGN IN TO DUEL.", true); return; }
            FreshDuel();
            if (how == "find") { duelMode = "find"; Go("seek"); return; }
            int run = duelRun;
            Ask("POST", "/v1/duel/host", new Obj { ["level"] = level }, o => { if (run != duelRun) return; duelMode = "host"; duelHeard = snd.Clock(); duel = o; Go("seek"); DuelSays(o, 0); });
        }

        void JoinForm() => OpenForm("JOIN A FRIEND", "duels", "JOIN", b =>
        {
            FreshDuel();
            int run = duelRun;
            Ask("POST", "/v1/duel/join", new Obj { ["code"] = b.Str("code") }, o => { if (run != duelRun) return; duelMode = "on"; duelHeard = snd.Clock(); DuelSays(o, 0); });
        }, new Box("code", "THE CODE YOUR FRIEND SEES", 6));

        void FreshDuel()
        {
            duelRun++; duelMode = ""; duel = new Obj(); rival = new Obj(); duelMap = null; duelAsk = duelSeen = duelOut = 0; duelNext = 0; duelHeard = duelSent = snd.Clock(); duelAt = -1; duelFlame = 1;
            duelLoaded = duelReady = duelDead = duelDone = duelQuit = duelOver = false; note = "";
        }

        /// <summary>Stop looking, or give up.</summary>
        void QuitDuel(string words = "", bool bad = false)
        {
            if (duelMode != "") net.Ask(net.Now, "POST", "/v1/duel/leave", new Obj(), o => { }, (c, w) => { });
            FreshDuel();
            custom = null;
            snd.StopMusic(); snd.playing = null;
            OpenDuels();
            if (words != "") Tell(words, bad);
        }

        // ------------------------------------------------------------- in touch
        /// <summary>Tells the server how it goes, about three times a second, and hears how the other one is doing.</summary>
        void DuelTick(double dt)
        {
            if (duelMode == "") return;
            double now = snd.Clock();
            double foeHp = Max(0, Min(100, duel.Int("hp", 100))) / 100.0;
            duelFlame += (foeHp - duelFlame) * Min(1, dt * 6);
            if (state != "seek" && state != "play" && state != "loading" && state != "duelend" && !busy) { QuitDuel(); return; }
            if (duelMap != null && !duelReady)
            {
                if (!duelLoaded) { snd.StopMusic(); snd.LoadLevel(duelMap); snd.playing = "duel"; duelLoaded = true; }
                if (snd.Ready) { duelReady = true; duelNext = 0; }
            }
            if (now - duelHeard > 9) { QuitDuel("THE CONNECTION TO THE SERVER WAS LOST.", true); return; }
            if (now < duelNext || duelOut >= 2 || duelOut == 1 && now - duelSent < 2) return;
            duelNext = now + (duelMode == "find" ? 1 : duelMode == "host" ? 0.8 : 0.3);
            duelSent = now; duelOut++;
            int run = duelRun, ask = ++duelAsk;
            Obj say = new Obj();
            if (duelMode == "on")
            {
                say["ready"] = duelReady;
                if (Duelling && state != "loading" && sides.Count > 0)
                {
                    var me = sides[0].me;
                    say["at"] = Max(0, Min(LevelData.LONGEST, duelDead || duelDone ? duelEndAt : Now())); say["hp"] = Max(0, (int)Ceiling(100.0 * me.hp / maxhp)); say["score"] = me.score; say["combo"] = me.combo; say["dead"] = duelDead; say["done"] = duelDone;
                }
            }
            net.Ask(net.Now, "POST", duelMode == "find" ? "/v1/duel/find" : "/v1/duel/state", say, o =>
            {
                if (run != duelRun)                      // given up while the question was on its way
                {
                    if (duelMode == "") net.Ask(net.Now, "POST", "/v1/duel/leave", new Obj(), q => { }, (c, w) => { });
                    return;
                }
                duelOut--;
                if (ask < duelSeen) return;
                duelSeen = ask; duelHeard = snd.Clock();
                DuelSays(o, duelHeard - now);
            }, (code, words) =>
            {
                if (run != duelRun) return;
                duelOut--;
                if (code == "offline" || code == "slow_down") { duelNext = snd.Clock() + 1; return; }
                QuitDuel(code == "not_found" ? "THIS SERVER DOES NOT HAVE DUELS YET." : words, true);
            });
        }
        double duelEndAt;

        void DuelSays(Obj o, double delay)
        {
            string phase = o.Str("phase", "");
            duel = o;
            if (o.Sub("foe") != null) rival = o.Sub("foe");
            if (phase == "seek" || phase == "host") return;
            if (phase == "over")
            {
                bool played = Duelling && duelAt >= 0;
                if (!played) { QuitDuel(Said(o, "why", 60) + "."); return; }
                duelMode = ""; duelOver = true; lookAt = -99; duelQuit = false;
                net.Ask(net.Now, "POST", "/v1/duel/leave", new Obj(), q => { }, (c, w) => { });
                net.Ask(net.Now, "GET", "/v1/me", null, q => net.Now.me = q, (c, w) => { });
                snd.Fade(0.8); snd.Play(o.Int("result") > 0 ? "win" : o.Int("result") < 0 ? "dead" : "ok");
                Go("duelend");
                return;
            }
            if (phase != "ready" && phase != "go") return;
            if (duelMode != "on" || state != "seek" && duelMap == null) { duelMode = "on"; duelNext = 0; if (state != "seek") Go("seek"); snd.Play("ok"); }
            if (duelMap == null) FetchDuelMap(o);
            if (phase == "go" && duelAt < 0 && duelReady)
            {
                duelAt = snd.Clock() + Max(0, Min(10, o.Num("startIn") / 1000 - Max(0, delay) / 2));      // the answer took about half the round trip
                customId = null; customName = duelName; customBy = duelBy; customExit = "duels"; customFrom = 0; customDone = null; note = ""; custom = duelMap; tutorial = false;
                StartCustom();
            }
        }

        bool duelFetch;
        void FetchDuelMap(Obj o)
        {
            string id = o.Str("level", "");
            if (id == "") { duelMap = DuelLevel(o.Int("seed")); duelName = "DUEL"; duelBy = ""; return; }
            if (duelFetch) return;
            duelFetch = true;
            int run = duelRun;
            string path = "/v1/levels/" + Uri.EscapeDataString(id);
            net.Ask(net.Now, "GET", path, null, p => { if (run == duelRun && TooNew(p)) QuitDuel(OUTDATED, true); else if (run == duelRun) { duelName = Said(p, "name", 24); duelBy = Said(p, "by", 15); } }, (c, w) => { });
            net.Ask(net.Now, "GET", path + "/data", null, p =>
            {
                duelFetch = false;
                if (run != duelRun) return;
                try { var l = LevelData.Read(p.Str("data", "")); if (l.tune == "") throw new FormatException("SONG"); duelMap = l; }
                catch (FormatException) { QuitDuel("THAT LEVEL WILL NOT OPEN.", true); }
            }, (c, w) => { duelFetch = false; if (run == duelRun) QuitDuel(w, true); });
        }

        /// <summary>My light went out, or I reached the end. The server says who won.</summary>
        void EndDuel(bool dead)
        {
            duelEndAt = Now();
            if (dead) duelDead = true; else duelDone = true;
            duelQuit = false; duelNext = 0;
            Go("duelend");
        }

        // ------------------------------------------------------------- screens
        List<Row> DuelRows()
        {
            var r = new List<Row>();
            if (state == "seek")
            {
                if (duelMode == "host") r.Add(Do("COPY THE CODE", () => { onCopy(duel.Str("code", "")); Tell("COPIED. SEND IT TO YOUR FRIEND."); }, "", AMBER));
                r.Add(Do("CANCEL", () => QuitDuel()));
                return r;
            }
            var s = net.Now;
            if (s.state == "down") r.Add(Do("CHOOSE A SERVER", OpenServers, "", AMBER));
            else if (!s.SignedIn) r.Add(Do("SIGN IN TO DUEL", () => { Go("server"); note = ""; lookAt = -99; }, "", AMBER));
            else
            {
                r.Add(Do("FIND A DUEL", () => StartDuel("find"), "", GOOD));
                r.Add(Do("CHALLENGE A FRIEND", () => StartDuel("host"), "", TEAL));
                r.Add(Do("JOIN WITH A CODE", JoinForm, "", TEAL));
            }
            r.Add(Do("BACK", () => Go("title")));
            return r;
        }

        void Fighter(Surf s, int x, int y, string name, int look, int tint, int rating, int wins, int losses, bool verified, Col col)
        {
            Panel(s, x - 84, y, 168, 128, col);
            Glow(s, x, y + 50, 40, (58, 28, 12));
            Art.Icon(s, x, y + 54, 3, t, Mod(look, Icons.LOOKS.Length), Mod(tint, Icons.TINTS.Length));
            Text(s, name, x, y + 83, col, 1, 'c');
            if (verified) Tick(s, x + TextW(name) / 2 + 10, y + 86);
            Text(s, "RATING " + rating, x, y + 97, CREAM, 1, 'c');
            Text(s, wins + " WON   " + losses + " LOST", x, y + 111, DIM, 1, 'c');
        }
        void Me(Surf s, int x, int y) { var m = net.Now.me ?? new Obj(); Fighter(s, x, y, net.Now.user, Art.Look, Art.Tint, m.Int("rating", 1000), m.Int("wins"), m.Int("losses"), m.Yes("verified"), AMBER); }
        void Rival(Surf s, int x, int y) => Fighter(s, x, y, Said(rival, "name", 15), rival.Int("look"), rival.Int("tint"), rival.Int("rating", 1000), rival.Int("wins"), rival.Int("losses"), rival.Yes("verified"), TEAL);

        void DrawDuels(Surf s, List<Row> rows)
        {
            Heading(s, "LIVE DUELS", 240, 8);
            var q = net.Now;
            Text(s, q.state == "up" ? q.online + " PLAYING NOW" : q.state == "down" ? "OFFLINE" : "LOOKING...", 466, 12, q.state == "up" ? TEAL : RED, 1, 'r');
            if (q.SignedIn) Me(s, 110, 36);
            else { Panel(s, 26, 36, 168, 128, DIM); Art.Hero(s, 110, 90, t); Text(s, "NOT SIGNED IN", 110, 128, DIM, 1, 'c'); }
            Panel(s, 206, 36, 248, 128, AMBER);
            DrawRows(s, rows, 216, 100 - rows.Count * 13, 228, 26);
            Panel(s, 26, 172, 428, 54, TEAL);
            foreach (var (i, ln) in Each(new[] { "YOU BOTH GET THE SAME ARROWS AT THE SAME MOMENT.", "LAST LIGHT STANDING WINS. AT THE END, THE BIGGER FLAME WINS.", "A FOUND DUEL CHANGES YOUR RATING. A DUEL WITH A CODE IS JUST FOR FUN." })) Text(s, ln, 240, 182 + i * 13, i == 1 ? CREAM : DIM, 1, 'c');
            DrawNote(s, 236);
            Text(s, Tip("UP/DOWN CHOOSE   Z OPEN   X BACK", "STICK CHOOSES   {OK} OPEN   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        void DrawSeek(Surf s, List<Row> rows)
        {
            string dots = new string('.', 1 + (int)(t * 3) % 3);
            bool met = duelMode == "on";
            Heading(s, met ? "GET READY!" : duelMode == "host" ? "WAITING FOR A FRIEND" : "FINDING A DUEL", 240, 8, 2, met ? EMBER : AMBER);
            Me(s, 110, 44);
            if (met && rival.Count > 0) Rival(s, 370, 44);
            else
            {
                Panel(s, 286, 44, 168, 128, DIM);
                Text(s, "?", 371, 78, DIM, 4, 'c');
                Text(s, "WAITING" + dots, 370, 140, DIM, 1, 'c');
            }
            Text(s, "VS", 241, 96, EMBER, 3, 'c');
            if (duelMode == "host") { Text(s, "YOUR FRIEND CHOOSES JOIN WITH A CODE AND TYPES", 240, 178, CREAM, 1, 'c'); Text(s, duel.Str("code", ""), 240, 190, AMBER, 2, 'c'); }
            else if (met) Text(s, duelReady ? "WAITING FOR THE OTHER PLAYER" + dots : "OPENING THE SONG" + dots, 240, 188, CREAM, 1, 'c');
            else { int n = duel.Int("seeking"); Text(s, "LOOKING FOR " + (int)st + " S" + (n > 1 ? "   " + n + " PLAYERS LOOKING" : ""), 240, 182, CREAM, 1, 'c'); if (st > 20) Text(s, "NOBODY YET. YOU CAN ALSO CHALLENGE A FRIEND WITH A CODE.", 240, 195, DIM, 1, 'c'); }
            DrawRows(s, rows, 170, 211, 140, 16);
            DrawNote(s, 250);
        }

        /// <summary>The other player's flame, next to your own while you both play.</summary>
        void DuelHud(Surf s, double now)
        {
            bool gone = duel.Yes("dead");
            if (slide2 > 0)                              // two lanterns leave no room at the side
            {
                Round(s, INK, 170, 232, 140, 21);
                Text(s, Said(rival, "name", 15), 176, 236, TEAL); Text(s, Max(0, duel.Int("score")).ToString(), 304, 236, CREAM, 1, 'r');
                Bar(s, 176, 246, 128, 4, gone ? 0 : duelFlame, EMBER);
            }
            else
            {
                Panel(s, 8, 98, 96, 112, TEAL);
                Art.Icon(s, 56, 134, 2, t, Mod(rival.Int("look"), Icons.LOOKS.Length), Mod(rival.Int("tint"), Icons.TINTS.Length), !gone);
                Text(s, Said(rival, "name", 15), 56, 152, TEAL, 1, 'c');
                Text(s, "SCORE", 18, 164, DIM); Text(s, Max(0, duel.Int("score")).ToString(), 94, 164, CREAM, 1, 'r');
                Text(s, "COMBO", 18, 177, DIM); Text(s, Max(0, duel.Int("combo")).ToString(), 94, 177, CREAM, 1, 'r');
                Bar(s, 18, 194, 76, 7, gone ? 0 : duelFlame, EMBER);
            }
            if (now < 0) Text(s, ((int)Ceiling(-now)).ToString(), CX, 40, AMBER, 4, 'c');
            else if (now < 0.8) Text(s, "DUEL!", CX, 40, EMBER, 4, 'c');
            if (!duelQuit) return;
            Panel(s, 110, 214, 260, 40, EMBER);
            Text(s, "GIVE UP? THE ARROWS WILL NOT WAIT.", 240, 222, CREAM, 1, 'c');
            Text(s, Tip("Z GIVE UP     X KEEP PLAYING", "{OK} GIVE UP     {BACK} KEEP PLAYING"), 240, 237, AMBER, 1, 'c');
        }

        string[] DuelEndItems => new[] { duel.Yes("rated") ? "FIND ANOTHER" : "NEW CODE", "BACK" };

        void KeyDuelEnd(Key k)
        {
            if (!duelOver) { if (IsBack(k) && st > 0.8) QuitDuel(); return; }
            if (st <= 0.8) return;
            if (IsBack(k)) { QuitDuel(); return; }
            if (!Choose(k, 2)) return;
            if (sel == 1) { QuitDuel(); return; }
            bool rated = duel.Yes("rated");
            string level = duel.Str("level", "");
            custom = null;
            StartDuel(rated ? "find" : "host", level);
        }

        void DrawDuelEnd(Surf s)
        {
            var me = sides[0].me;
            int result = duel.Int("result");
            Backdrop(s, CustomSky); Shade(s, 0.5);
            string dots = new string('.', 1 + (int)(t * 3) % 3);
            Heading(s, !duelOver ? duelDead ? "YOUR LIGHT WENT OUT" : "YOU MADE IT!" : result > 0 ? "YOU WIN!" : result < 0 ? "YOU LOSE" : "IT IS A DRAW!", 240, 10, duelOver ? 3 : 2, result > 0 ? AMBER : duelOver && result == 0 ? CREAM : EMBER);
            Text(s, duelOver ? Said(duel, "why", 60) : Said(rival, "name", 15) + " IS STILL PLAYING" + dots, 240, 40, CREAM, 1, 'c');
            var look = new[] { (net.Now.user, Art.Look, Art.Tint, Max(0, me.hp * 100 / Max(1, maxhp)), me.score, me.combo, AMBER, duelOver && result > 0, 134),
                (Said(rival, "name", 15), rival.Int("look"), rival.Int("tint"), Max(0, Min(100, duel.Int("hp"))), Max(0, duel.Int("score")), Max(0, duel.Int("combo")), TEAL, duelOver && result < 0, 346) };
            foreach (var (name, l, tint, hp, score, combo, col, won, x) in look)
            {
                Panel(s, x - 94, 56, 188, 104, won ? col : DIM);
                if (won) Glow(s, x - 60, 96, 34, (90, 60, 10));
                Art.Icon(s, x - 60, 100, 3, t, Mod(l, Icons.LOOKS.Length), Mod(tint, Icons.TINTS.Length), hp > 0);
                Text(s, name, x - 22, 72, col);
                Text(s, "SCORE", x - 22, 90, DIM); Text(s, score.ToString(), x + 82, 90, CREAM, 1, 'r');
                Text(s, "COMBO", x - 22, 104, DIM); Text(s, combo.ToString(), x + 82, 104, CREAM, 1, 'r');
                Text(s, "FLAME", x - 80, 128, DIM); Text(s, hp == 0 ? "OUT" : hp + "%", x + 82, 128, hp == 0 ? RED : CREAM, 1, 'r');
                Bar(s, x - 80, 141, 162, 7, hp / 100.0, EMBER);
            }
            if (!duelOver) { Text(s, Tip("X LEAVE", "{BACK} LEAVE"), 240, 214, DIM, 1, 'c'); return; }
            int change = duel.Int("change");
            Text(s, !duel.Yes("rated") ? "A FRIENDLY DUEL. RATINGS STAY THE SAME." : change == 0 ? "YOUR RATING STAYS " + duel.Int("rating") : "YOUR RATING: " + duel.Int("rating") + "  (" + (change > 0 ? "+" : "") + change + ")", 240, 168, change > 0 ? GOOD : change < 0 ? RED : DIM, 1, 'c');
            MenuBox(s, DuelEndItems, 184);
            DrawNote(s, 246);
        }
    }
}
