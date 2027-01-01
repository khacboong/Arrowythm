// Playing a level somebody made: one long run through the song, with no turns and no foe.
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
        LevelData custom;                                // the level being played, or null for the main maps
        string customId, customName = "", customBy = "", customExit;
        double customFrom;                               // practice from here; nothing counts then
        Action<bool> customDone;
        public Dictionary<string, int> levelBest = new Dictionary<string, int>();      // server and level: best percentage
        public bool Custom => custom != null;

        static Difficulty Pace(LevelData l) => new Difficulty { travel = 1.5 * 10 / l.speed, rate = 2, gap = 0.3, curveSide = 1, damage = (int)Ceiling(Rules.BASE_HP / (double)l.hits) };

        /// <summary>How far round, in eighths, from the side in the file to the side the shield must face. A yellow arrow turns on its way.</summary>
        static int Turned(int kind) => LevelData.KINDS[kind] == "yellow" ? 2 : 0;
        /// <summary>The side to aim the shield at for this note. That is the lane it belongs in.</summary>
        static int Aim(Note n) => Mod(n.side + Turned(n.kind), 8);
        /// <summary>The number to keep in the file so that this kind is blocked on this side.</summary>
        static int SideFor(int kind, int aim) => Mod(aim - Turned(kind), 8);

        /// <summary>The same note always becomes the same arrow, for everyone, and it is always blocked at Aim.</summary>
        static Arrow ArrowOf(LevelData l, Note n, Difficulty d) => ArrowOf(l.Time(n.at), n, d, 60 / (l.bpm * l.Rate));
        static Arrow ArrowOf(double t, Note n, Difficulty d, double beat)
        {
            var a = Charts.Make(t, LevelData.KINDS[n.kind], n.side, d, beat, new PyRandom(n.at * 31L + n.side * 7 + n.kind));
            a.lane = n.who;
            return a.At(LevelData.PACED.Contains(a.kind) ? n.Pace / 100.0 : 1);
        }

        /// <summary>exit: the screen to go back to. done is told whether the run was a win.</summary>
        void PlayCustom(LevelData l, string id, string name, string by, string exit, double from = 0, Action<bool> done = null)
        {
            customId = id; customName = name; customBy = by; customExit = exit; customFrom = from; customDone = done;
            if (!snd.HasSong(l)) { NeedSong(l, exit, () => PlayCustom(l, id, name, by, exit, from, done)); return; }
            custom = l; tutorial = false;
            StartCustom();
        }

        void StartCustom()
        {
            snd.StopMusic();
            snd.LoadLevel(custom);
            waiting = () =>
            {
                if (snd.failed) { string to = customExit; custom = null; Go(to); Tell("THAT SONG FILE WOULD NOT OPEN.", true); return true; }
                Go("play");
                d = Pace(custom);
                ResetRun();
                var arrows = custom.Played.Where(n => custom.Time(n.at) >= customFrom + (customFrom > 0 ? 0.7 : 0)).Select(n => ArrowOf(custom, n, d)).ToList();
                turn = 1; turnStart = 0;
                turnEnd = arrows.Count == 0 ? customFrom + 1 : arrows.Max(a => a.t + a.Tail) + 1;
                end = custom.End;
                sides[0].Give(arrows.Where(a => a.lane == 0).ToList());
                PlanDual(arrows.Where(a => a.lane == 1).ToList());
                double lead = arrows.Count == 0 ? 1.2 : Max(1.2, customFrom + 0.3 - arrows.Min(a => a.t - a.travel));
                if (Duelling) lead = Max(0.1, duelAt - snd.Clock());
                snd.Begin(lead, snd.song.length > 999, customFrom);
                note = "";
                TellStart();
                if (customId != null) pingAt = 0;
                return true;
            };
            if (snd.Ready) Continue(); else Go("loading");
        }

        /// <summary>How many more misses the light can take now. Half a hit is still a hit.</summary>
        int HitsLeft => (int)Ceiling(Max(0, sides[0].me.hp) / (double)d.damage);

        string BestId(string id) => net.Now.address + " " + id;
        int CustomBest => customId != null && levelBest.TryGetValue(BestId(customId), out var p) ? p : 0;

        void EndCustom(bool won)
        {
            furthest = false;
            if (won) reached = 100;
            if (customFrom > 0) return;
            if (customId != null)
            {
                furthest = reached > CustomBest;
                if (furthest) levelBest[BestId(customId)] = reached;
                Save();
                if (net.Now.SignedIn) TellScore();
            }
            customDone?.Invoke(won);
        }

        void FinishCustom()
        {
            var me = sides[0].me;
            double acc = me.Accuracy, sharp = me.perfect / (double)Max(1, me.total);
            rank = acc >= 99.5 && sharp > 0.5 ? "S" : acc >= 97 ? "A" : acc >= 90 ? "B" : acc >= 80 ? "C" : "D";
            EndCustom(true);
            Go("result");
            snd.Fade(1.5);
            snd.Play("win");
        }

        void LeaveCustom()
        {
            if (Duelling) { QuitDuel(); return; }
            custom = null;
            snd.StopMusic(); snd.playing = null;
            string to = customExit;
            Go(to);
            if (to == "edit") ReturnToEditor();
        }

        // ------------------------------------------------------------- drawing
        void CustomHud(Surf s, double now)
        {
            var me = sides[0].me;
            TopBar(s, Clamp01(now / Max(1, end)));
            if (slide2 > 0) { DualHud(s, now); return; }
            if (customFrom > 0) Text(s, "PRACTICE", 156, 5, TEAL, 1, 'r');
            Panel(s, 376, 98, 96, 76);
            var rows = new[] { ("SCORE", me.score.ToString()), ("BLOCKED", me.perfect + me.good + me.miss > 0 ? (int)me.Accuracy + "%" : "-"), ("BEST RUN", me.maxcombo.ToString()), ("BEST", customId == null ? "-" : CustomBest + "%") };
            foreach (var (i, (name, v)) in Each(Duelling ? rows.Take(3).ToArray() : rows)) { Text(s, name, 386, 109 + i * 15, DIM); Text(s, v, 462, 109 + i * 15, CREAM, 1, 'r'); }
            Panel(s, 376, 180, 96, 30);
            int left = HitsLeft;
            Text(s, "FLAME", 386, 187, DIM); Text(s, left + (left == 1 ? " HIT" : " HITS"), 462, 187, left > 1 ? CREAM : WARN, 1, 'r');
            Bar(s, 386, 198, 76, 5, me.hpShow / maxhp, EMBER);
            if (Duelling) { DuelHud(s, now); return; }
            if (now > 1.6 + customFrom) return;
            Text(s, customName, CX, 34, AMBER, TextW(customName, 2) < 400 ? 2 : 1, 'c');
            Text(s, "BY " + customBy + "   " + snd.songName, CX, 54, CREAM, 1, 'c');
        }

        void DrawCustomEnd(Surf s, bool won)
        {
            var me = sides[0].me;
            if (won) { Backdrop(s, CustomSky); Shade(s, 0.4); } else { s.Fill(INK); DrawEffects(s); }
            Heading(s, customFrom > 0 ? "PRACTICE OVER" : won ? "LEVEL COMPLETE!" : customName, 240, 10, 2, won ? AMBER : EMBER);
            Art.Hero(s, CX, 62, t, 0, won);
            Text(s, reached + "%", CX, 84, furthest ? AMBER : CREAM, 4, 'c');
            if (furthest) Text(s, "NEW BEST!", CX, 116, AMBER, 1, 'c'); else if (CustomBest > 0) Text(s, "BEST " + CustomBest + "%", CX, 116, DIM, 1, 'c');
            Panel(s, 110, 128, 260, 44, won ? TEAL : EMBER);
            Text(s, "SCORE " + me.score, 124, 138); Text(s, "BLOCKED " + F1(me.Accuracy) + "%", 356, 138, CREAM, 1, 'r');
            Text(s, won ? "HITS LEFT " + HitsLeft + "/" + custom.hits : "BEST COMBO " + me.maxcombo, 124, 154); Text(s, won ? "RANK " + rank : me.miss + " MISSED", 356, 154, won ? AMBER : DIM, 1, 'r');
            MenuBox(s, new[] { won ? "PLAY AGAIN" : "TRY AGAIN", "BACK" }, 182);
            if (note != "") { int w = TextW(note) + 24; Panel(s, 240 - w / 2, 234, w, 20, noteBad ? RED : STAR); Text(s, note, 240, 241, noteBad ? RED : CREAM, 1, 'c'); }
        }

        int CustomSky => custom == null ? Rules.MAP_SKY + 1 : SkyOf(custom.Look, customName);
        /// <summary>The background a level's maker chose, or one picked by its name.</summary>
        static int SkyOf(int look, string name)
        {
            int back = Mod(look, 100), tint = Mod(look / 100, 100), light = Mod(look / 10000, 10);
            return Backdrops.Index(back > 0 && back <= Backdrops.ALL.Length ? back - 1 : Mod(name.Sum(c => c) * 7, Backdrops.ALL.Length), tint < Backdrops.PAINTS.Length ? tint : 0, light < Backdrops.LIGHTS.Length ? light : 0);
        }

        // ------------------------------------------------ songs from Newgrounds
        LevelData wanted;
        string wantedExit;
        Action wantedThen;

        /// <summary>The way without a shared song file: players get it from Newgrounds, unless its maker may share it (SongShare.cs).</summary>
        void NeedSong(LevelData l, string exit, Action then) { if (l.sha != "") { GetOwn(l, exit, then); return; } wanted = l; wantedExit = exit; wantedThen = then; Go("getsong"); note = ""; }

        void DrawGetSong(Surf s, List<Row> rows)
        {
            Heading(s, "GET THE SONG", 240, 8);
            Panel(s, 60, 34, 360, 118, AMBER);
            Text(s, wanted.songName == "" ? "SONG " + wanted.song : wanted.songName, 240, 46, AMBER, TextW(wanted.songName, 2) < 330 ? 2 : 1, 'c');
            Text(s, (wanted.artist == "" ? "" : "BY " + wanted.artist + "   ") + "NEWGROUNDS SONG " + wanted.song, 240, 66, TEAL, 1, 'c');
            foreach (var (i, ln) in Each(Wrap("1. OPEN ITS PAGE ON NEWGROUNDS.", 54).Concat(Wrap("2. PRESS DOWNLOAD THERE, AND KEEP THE FILE IN YOUR DOWNLOADS FOLDER WITH ITS NAME AS IT IS.", 54)).Concat(Wrap("3. COME BACK HERE AND CHOOSE I HAVE IT.", 54)))) Text(s, ln, 78, 86 + i * 12);
            Panel(s, 130, 158, 220, 16 + rows.Count * 18, TEAL);
            DrawRows(s, rows, 138, 166, 204, 18);
            DrawNote(s);
        }
    }
}
