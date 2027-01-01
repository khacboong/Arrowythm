// Song settings: the BPM, the first beat, the title and the artist of a level's own song, and the tools to get them right.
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
        LevelData beat_;                                 // what is being tried out; the level itself only changes with DONE
        string beatBack = "draft";
        bool beatNew, beatAsk, beatRoll, beatClick = true;      // beatNew: the song was only just chosen, so its old beat means nothing
        bool beatOpen, beatWant;                         // beatOpen: the song is ready to play; beatWant: use the beat as soon as it is found
        double beatAt, clicked;                          // where the song is, in its own seconds, and the last beat that got a click
        BeatFinder finder;
        (double bpm, double offset, double sure)? foundBeat;
        int beatRead;
        float[] beatBuffer;

        void OpenBeat(string back, bool fresh = false)
        {
            var d = work.d;
            if (d.tune != "") { Tell("GAME SONGS ALREADY KNOW THEIR BEAT. CHOOSE A SONG OF YOUR OWN TO CHANGE IT.", true); return; }
            if (!snd.HasSong(d)) { NeedSong(d, back == "edit" || back == "setup" ? "draft" : back, () => OpenBeat(back, fresh)); return; }
            beat_ = new LevelData { tune = "", song = d.song, sha = d.sha, file = d.file, songName = d.songName, artist = d.artist, bpm = d.bpm, offset = d.offset };
            beatBack = back; beatNew = beatWant = fresh; beatAsk = beatRoll = beatOpen = false; beatAt = 0;
            finder = null; foundBeat = null; beatRead = 0; taps.Clear();
            Go("beat"); note = ""; sel = 16;
            snd.StopMusic(); snd.playing = null;
            snd.LoadLevel(beat_);
        }

        bool SameBeat => Abs(beat_.bpm - work.d.bpm) < 1e-9 && Abs(beat_.offset - work.d.offset) < 1e-9;
        bool SameNames => beat_.songName == work.d.songName && beat_.artist == work.d.artist;
        double BeatLong => 60 / beat_.bpm;

        // ------------------------------------------------------ playing the song
        void BeatStop() { if (!beatRoll) return; beatRoll = false; snd.StopMusic(); snd.playing = null; }

        void BeatPlay()
        {
            if (beatRoll) { BeatStop(); return; }
            if (!beatOpen) { Tell("THE SONG IS STILL OPENING."); return; }
            if (snd.failed) { Tell("THAT SONG FILE WOULD NOT OPEN.", true); return; }
            if (beatAt > snd.song.length - 0.5) beatAt = 0;
            beatRoll = true; clicked = beatAt - 0.01; taps.Clear();
            snd.Begin(0.05, false, beatAt);
        }

        void BeatSeek(double to)
        {
            bool again = beatRoll;
            BeatStop();
            beatAt = Max(0, Min(snd.song.length > 9000 ? to : snd.song.length - 0.5, to));
            if (again) BeatPlay();
        }

        void BeatTick()
        {
            if (state != "beat") return;
            if (!beatOpen)
            {
                if (!snd.Ready) return;
                beatOpen = true;
                if (snd.failed) { Tell("THAT SONG FILE WOULD NOT OPEN.", true); beatWant = false; }
            }
            BeatListen();
            if (!beatRoll) return;
            double now = snd.Now();
            beatAt = Max(0, now);
            if (now > Min(snd.song.length, LevelData.LONGEST)) { BeatStop(); beatAt = 0; return; }
            if (!beatClick) return;
            int next = Max(0, (int)Ceiling((Max(clicked + Min(0.03, BeatLong / 4), now) - beat_.offset) / BeatLong - 1e-6));
            double at = beat_.offset + next * BeatLong;
            if (at < now + 0.12) { clicked = at; snd.Click(at, next % 4 == 0); }
        }

        /// <summary>Reads a few seconds of the song in every picture, then thinks about it in the background.</summary>
        void BeatListen()
        {
            if (foundBeat != null || snd.failed) return;
            int all = snd.Samples(out int hz, out int channels);
            if (finder == null)
            {
                if (all <= 0) { foundBeat = (0, 0, 0); if (beatWant) UseFound(); return; }
                finder = new BeatFinder(hz, channels);
            }
            all = (int)Min(all, (LevelData.LONGEST + 5) * hz);
            if (beatRead >= all) return;
            int part = Min(hz * 6, all - beatRead);
            if (beatBuffer == null || beatBuffer.Length != part * channels) beatBuffer = new float[part * channels];
            if (!snd.Read(beatBuffer, beatRead)) { foundBeat = (0, 0, 0); if (beatWant) UseFound(); return; }
            finder.Add(beatBuffer, part);
            beatRead += part;
            if (beatRead < all) return;
            beatBuffer = null;
            var mine = finder;
            (double, double, double) got = (0, 0, 0);
            net.Work(() => got = mine.Find(), () => { if (finder != mine) return; foundBeat = got; if (beatWant) UseFound(); });
        }

        void FindBeat()
        {
            if (foundBeat == null) { beatWant = true; note = ""; return; }
            UseFound();
        }

        void UseFound()
        {
            beatWant = false;
            var (bpm, offset, sure) = foundBeat.Value;
            if (bpm < 30 || bpm > 400 || sure < 0.12) { Tell("I CANNOT HEAR A STEADY BEAT IN THIS SONG. TAP IT, OR TYPE THE BPM.", true); return; }
            SetBeat(bpm, offset);
            Tell((sure < 0.3 ? "MY BEST GUESS IS " : "FOUND ") + Tidy2(beat_.bpm) + " BPM. PRESS PLAY: THE CLICKS SHOULD LAND ON THE BEAT.");
        }

        /// <summary>A beat that was found or tapped may start at any beat: the one nearest to the old start keeps everything in place.</summary>
        void SetBeat(double bpm, double offset)
        {
            beat_.bpm = Max(30, Min(400, Round(bpm * 1000) / 1000));
            double to = beatNew ? 0 : beat_.offset;
            offset += Round((to - offset) / BeatLong) * BeatLong;
            while (offset < 0) offset += BeatLong;
            beat_.offset = Min(60, Round(offset * 10000) / 10000);
        }

        void TapBeat()
        {
            if (!beatRoll) { BeatPlay(); if (beatRoll) Tell("NOW TAP M, OR THIS BUTTON, ON EVERY BEAT."); return; }
            double now = snd.Now() - opts.offset / 1000.0;
            if (snd.Now() <= 0) return;                  // it has not begun yet
            if (taps.Count > 0 && (now - taps[taps.Count - 1] > 2.5 || now <= taps[taps.Count - 1])) taps.Clear();
            taps.Add(now);
            if (taps.Count < 8) { Tell("KEEP TAPPING: " + (8 - taps.Count) + " MORE"); return; }
            // the straight line that fits all the taps best
            double n = taps.Count, mi = (n - 1) / 2, mt = taps.Average(), each = taps.Select((x, i) => (i - mi) * (x - mt)).Sum() / taps.Select((x, i) => (i - mi) * (i - mi)).Sum();
            double bpm = 60 / each;
            if (Abs(bpm - Round(bpm)) < 0.6) bpm = Round(bpm);
            if (bpm < 30 || bpm > 400) return;
            SetBeat(bpm, mt - mi * 60 / bpm);
            Tell("TAPPED " + Tidy2(beat_.bpm) + " BPM. KEEP GOING TO SHARPEN IT.");
        }

        // ------------------------------------------------------------- changing
        void Bpm(double to) { if (to < 30 || to > 400) { Tell("BPM MUST BE 30 TO 400.", true); return; } beat_.bpm = Round(to * 1000) / 1000; note = ""; taps.Clear(); snd.Play("move"); }
        void First(double to)
        {
            if (to < -1e-9) to += BeatLong;              // before the start of the song: the next beat is the same place in the music
            if (to > 60) { Tell("THE FIRST BEAT MUST BE IN THE FIRST 60 SECONDS.", true); return; }
            beat_.offset = Max(0, Round(to * 10000) / 10000); note = ""; taps.Clear(); snd.Play("move");
        }

        void TypeBeat()
        {
            BeatStop();
            string bpmWas = Tidy2(beat_.bpm), firstWas = Tidy2(Round(beat_.offset * 10000) / 10);
            OpenForm("SONG SETTINGS", "beat", "USE IT", b =>
            {
                string title = LevelData.Clean(b.Str("title"), 40);
                if (title.Length < 2) { Tell("GIVE IT A TITLE.", true); return; }
                if (!Number(b.Str("bpm"), 30, 400, out double bpm)) { Tell("BPM MUST BE 30 TO 400, LIKE 128 OR 174.5", true); return; }
                if (!Number(b.Str("first"), 0, 60000, out double first)) { Tell("THE FIRST BEAT MUST BE 0 TO 60000 MS IN.", true); return; }
                beat_.songName = title; beat_.artist = LevelData.Clean(b.Str("artist"), 30);
                if (b.Str("bpm") != bpmWas) beat_.bpm = bpm;                     // what was not touched is not rounded either
                if (b.Str("first") != firstWas) beat_.offset = first / 1000;
                taps.Clear(); CloseForm(); note = "";
            }, new Box("title", "TITLE", 40) { text = beat_.songName }, new Box("artist", "ARTIST", 30) { text = beat_.artist, spare = true },
                new Box("bpm", "BPM", 8) { text = bpmWas }, new Box("first", "FIRST BEAT, IN MILLISECONDS", 8) { text = firstWas });
        }

        // --------------------------------------------------------------- saving
        void BeatDone()
        {
            BeatStop();
            if (!SameBeat && work.d.notes.Count > 0 && !beatNew) { beatAsk = true; sel = 0; note = ""; snd.Play("ok"); return; }
            BeatSave(false);
        }

        void BeatLeave()
        {
            if (beatAsk) { beatAsk = false; sel = 18; snd.Play("back"); return; }
            snd.Play("back");
            if (beatNew) { BeatDone(); return; }
            if (SameBeat && SameNames) { BeatClose(""); return; }
            BeatStop();
            Sure("LEAVE WITHOUT SAVING? THE SONG KEEPS ITS OLD SETTINGS.", () => BeatClose("NOTHING WAS CHANGED."));
        }

        void BeatClose(string words)
        {
            BeatStop();
            finder = null; beatBuffer = null; beatAsk = false;
            string to = beatBack;
            Go(to); note = "";
            if (to == "edit") { snd.StopMusic(); snd.playing = null; }
            if (words != "") Tell(words);
        }

        /// <summary>stay: every arrow keeps its moment in the song, instead of its beat.</summary>
        void BeatSave(bool stay)
        {
            var q = work;
            var d = q.d;
            bool beaten = q.Beaten, timing = !SameBeat;
            var was = (d.bpm, d.offset, d.songName, d.artist, notes: d.notes.ToList(), duals: d.duals.ToList());
            double at = d.Time(cur) * d.Rate;
            int pushed = 0;
            if (stay && timing) (d.notes, d.duals) = Moved(d, beat_.bpm, ref beat_.offset, out pushed);
            d.bpm = beat_.bpm; d.offset = beat_.offset; d.songName = beat_.songName; d.artist = beat_.artist;
            try { LevelData.Read(d.Write()); }
            catch (FormatException e)
            {
                (d.bpm, d.offset, d.songName, d.artist, d.notes, d.duals) = was;
                beatAsk = false; sel = 18;
                Tell(LevelData.Clean(e.Message, 60) + " WITH THAT BEAT, SO NOTHING WAS SAVED.", true);
                return;
            }
            if (beaten && !timing) q.beaten = q.Mark;    // a new title is still the same level
            if (timing)
            {
                undo.Clear();
                if (stay) cur = Max(0, (int)Round(d.At(at / d.Rate) / Snap) * Snap);
            }
            Keep(q);
            BeatClose("SAVED: " + Tidy2(d.bpm) + " BPM." + (pushed > 0 ? " " + (pushed == 1 ? "1 ARROW" : pushed + " ARROWS") + " BEFORE BEAT 1 MOVED ONTO IT." : "") + (timing && beaten ? " BEAT THE LEVEL AGAIN BEFORE YOU " + (q.id != "" ? "UPDATE" : "PUBLISH") + " IT." : ""));
        }

        /// <summary>The same arrows at the same moments of the song, counted in new beats.</summary>
        static (List<Note>, List<Trigger>) Moved(LevelData d, double bpm, ref double offset, out int pushed)
        {
            double was = d.offset, long_ = 60 / bpm, old = 60 / d.bpm;
            double first = was + d.notes.Min(n => n.at) / (double)LevelData.BEAT * old;
            while (offset > first + 1e-6 && offset - long_ >= -1e-9) offset = Max(0, offset - long_);      // no arrow may come before beat 1
            double from = offset;
            int At(int beat) => (int)Round((was + beat / (double)LevelData.BEAT * old - from) / long_ * LevelData.BEAT);
            pushed = d.notes.Count(n => At(n.at) < 0);
            return (d.notes.Select(n => { n.at = Max(0, At(n.at)); return n; }).ToList(), d.duals.Select(q => { q.at = Max(0, At(q.at)); return q; }).GroupBy(q => q.at).Select(q => q.Last()).ToList());
        }

        // --------------------------------------------------------------- screen
        class Item { public int x, y, w, h; public string word; public Action act; public Col col; }

        List<Item> BeatItems()
        {
            var r = new List<Item>();
            void Add(int x, int y, int w, string word, Col col, Action act) => r.Add(new Item { x = x, y = y, w = w, h = 21, word = word, col = col, act = act });
            double b = beat_.bpm, o = beat_.offset;
            Add(110, 122, 44, "-1", SLATE, () => Bpm(b - 1)); Add(158, 122, 44, "-0.1", SLATE, () => Bpm(b - 0.1)); Add(206, 122, 156, "", BLUE, TypeBeat); Add(366, 122, 44, "+0.1", SLATE, () => Bpm(b + 0.1)); Add(414, 122, 44, "+1", SLATE, () => Bpm(b + 1));
            Add(110, 147, 44, "-10", SLATE, () => First(o - 0.01)); Add(158, 147, 44, "-1", SLATE, () => First(o - 0.001)); Add(206, 147, 156, "", BLUE, TypeBeat); Add(366, 147, 44, "+1", SLATE, () => First(o + 0.001)); Add(414, 147, 44, "+10", SLATE, () => First(o + 0.01));
            Add(20, 174, 143, "HALF THE BPM", VIOLET, () => Bpm(b / 2)); Add(168, 174, 144, "DOUBLE THE BPM", VIOLET, () => Bpm(b * 2)); Add(317, 174, 143, "MOVE HALF A BEAT", VIOLET, () => First(o >= BeatLong / 2 ? o - BeatLong / 2 : o + BeatLong / 2));
            Add(20, 199, 143, "FIND THE BEAT", TEAL_D, FindBeat); Add(168, 199, 144, "TAP THE BEAT", (140, 84, 40), TapBeat); Add(317, 199, 143, beatClick ? "CLICKS: ON" : "CLICKS: OFF", TEAL_D, () => { beatClick = !beatClick; snd.Play("move"); });
            Add(20, 224, 143, beatRoll ? "STOP" : "PLAY", GREEN, BeatPlay); Add(168, 224, 144, "TITLE AND ARTIST", BLUE, TypeBeat); Add(317, 224, 143, "DONE", GREEN, BeatDone);
            return r;
        }

        static readonly (string word, string about)[] STAY = { ("ON THEIR BEATS", "THEY MOVE WITH THE GRID. GOOD WHEN THE OLD BPM WAS WRONG."), ("AT THE SAME MOMENTS", "NO ARROW MOVES IN THE SONG. ONLY THE GRID CHANGES."), ("GO BACK", "CHANGE THE NUMBERS SOME MORE.") };

        void KeyBeat(Key k)
        {
            if (sure != null) { KeyOnline(k); return; }
            if (IsBack(k)) { BeatLeave(); return; }
            int way = Way(k);
            if (beatAsk)
            {
                if (way >= 0) { sel = Mod(sel + (way == DOWN || way == RIGHT ? 1 : -1), 3); snd.Play("move"); }
                else if (IsOk(k)) Stay(sel);
                return;
            }
            if (k == Key.Space) { BeatPlay(); return; }
            if (k == Key.M) { TapBeat(); return; }
            var all = BeatItems();
            sel = Max(0, Min(sel, all.Count - 1));
            if (way >= 0)
            {
                var me = all[sel];
                int mid = me.x + me.w / 2, sx = way == RIGHT ? 1 : way == LEFT ? -1 : 0, sy = way == DOWN ? 1 : way == UP ? -1 : 0;
                var to = all.Where(q => sx != 0 ? q.y == me.y && (q.x - me.x) * sx > 0 : (q.y - me.y) * sy > 0).OrderBy(q => sx != 0 ? Abs(q.x - me.x) : Abs(q.y - me.y) * 1000 + Abs(q.x + q.w / 2 - mid)).FirstOrDefault();
                if (to != null) { sel = all.IndexOf(to); snd.Play("move"); }
            }
            else if (IsOk(k)) all[sel].act();
        }

        void Stay(int i) { if (i == 2) { BeatLeave(); return; } BeatSave(i == 1); }

        void DrawBeat(Surf s)
        {
            Backdrop(s, 2); Shade(s, 0.6);
            Heading(s, "SONG SETTINGS", 240, 6);
            Text(s, beat_.songName + (beat_.artist == "" ? "" : "   BY " + beat_.artist), 240, 28, TEAL, 1, 'c');

            // the song as it passes by, with its beats on top
            const int X = 20, Y = 42, WIDE = 440, TALL = 58, MIDDLE = X + WIDE / 2;
            const double PER = 110;                      // pixels a second
            s.Fill(INK, X - 2, Y - 2, WIDE + 4, TALL + 4); s.Fill((24, 20, 46), X, Y, WIDE, TALL);
            if (finder != null && finder.loud.Count > 0)
            {
                float top = Max(0.0001f, LoudTop());
                for (int x = 0; x < WIDE; x++)
                {
                    double at = beatAt + (X + x - MIDDLE) / PER;
                    int i0 = (int)(at * BeatFinder.HZ), i1 = i0 + 2;
                    if (at < 0 || i1 >= finder.loud.Count) continue;
                    int h = (int)(Min(1, Max(finder.loud[i0], finder.loud[i1 - 1]) / top) * (TALL - 14));
                    s.Fill(X + x < MIDDLE ? (70, 96, 130) : (96, 150, 170), X + x, Y + TALL - 1 - h, 1, h);
                }
            }
            else Text(s, snd.failed ? "THAT SONG FILE WOULD NOT OPEN." : foundBeat != null ? "" : "OPENING THE SONG...", MIDDLE, Y + 26, DIM, 1, 'c');
            double left = beatAt - WIDE / 2 / PER;
            int beat0 = Max(0, (int)Ceiling((left - beat_.offset) / BeatLong));
            for (int i = beat0; ; i++)
            {
                int x = MIDDLE + (int)Round((beat_.offset + i * BeatLong - beatAt) * PER);
                if (x >= X + WIDE) break;
                if (x < X) continue;
                s.Fill(i == 0 ? GOOD : i % 4 == 0 ? CREAM : (150, 130, 190), x, Y + (i % 4 == 0 ? 0 : 9), 1, TALL - (i % 4 == 0 ? 0 : 9));
                if (i % 4 == 0 && x < X + WIDE - 20) Text(s, (i + 1).ToString(), x + 3, Y + 2, i == 0 ? GOOD : CREAM);
            }
            s.Fill(AMBER, MIDDLE - 1, Y, 2, TALL);
            Hot(X, Y, WIDE, TALL, () => BeatSeek(beatAt + (mx - MIDDLE) / PER));
            double length = snd.song != null && snd.song.length < 9000 ? snd.song.length : Max(1, finder == null ? 1 : finder.Seconds);
            s.Fill(INK, X - 1, 105, WIDE + 2, 8); s.Fill(DARK, X, 106, WIDE, 6); s.Fill(TEAL, X, 106, WIDE * Clamp01(beatAt / length), 6);
            Hot(X, 103, WIDE, 12, () => BeatSeek((mx - X) / WIDE * length));
            double since = Mod(beatAt - beat_.offset, BeatLong);
            bool lit = beatRoll && beatAt >= beat_.offset && since < 0.1;

            Text(s, "BPM", 24, 129, CREAM); Text(s, "FIRST BEAT", 24, 154, CREAM);
            s.Circle(INK, 94, 145, 9); s.Circle(lit ? AMBER : (62, 54, 104), 94, 145, 7);      // blinks on every beat
            var all = BeatItems();
            sel = Max(0, Min(sel, beatAsk ? 2 : all.Count - 1));
            for (int i = 0; i < all.Count; i++)
            {
                var q = all[i];
                int at = i;
                Hot(q.x, q.y, q.w, q.h, Key.Enter, () => sel = at);
                string word = i == 2 ? Tidy2(beat_.bpm) + " BPM" : i == 7 ? Tidy2(Round(beat_.offset * 10000) / 10) + " MS" : i == 13 && beatWant ? "LISTENING..." : q.word;
                Wide(s, q.x, q.y, q.w, q.h - 2, q.col, !beatAsk && i == sel, word);
            }
            if (opts.music == 0 && note == "")
            {
                Hot(100, 247, 280, 10, () => { opts.music = 7; snd.Volume(); Save(); Tell("MUSIC IS ON AGAIN."); });
                Text(s, "MUSIC VOLUME IS 0. CLICK HERE TO TURN IT ON.", 240, 248, RED, 1, 'c');
            }
            else if (note != "") Text(s, note, 240, 248, noteBad ? RED : AMBER, 1, 'c');
            else Text(s, "THE CLICKS AND LINES SHOULD LAND RIGHT ON THE BEAT OF THE SONG.", 240, 248, CREAM, 1, 'c');
            Text(s, Tip("SPACE PLAY   M TAP   CLICK THE SONG TO JUMP   X BACK", "STICK CHOOSES   {OK} PRESS   {BACK} BACK"), 240, 259, DIM, 1, 'c');
            if (!beatAsk) return;
            zones.Clear();
            Panel(s, 60, 62, 360, 146, AMBER);
            Text(s, "THIS LEVEL HAS " + work.d.notes.Count + " ARROWS. WHERE SHOULD THEY STAY?", 240, 74, CREAM, 1, 'c');
            for (int i = 0; i < 3; i++)
            {
                int at = i, y = 90 + i * 37;
                Hot(76, y, 328, 34, Key.Enter, () => sel = at);
                Wide(s, 76, y, 328, 19, i == 2 ? SLATE : GREEN, i == sel, STAY[i].word);
                Text(s, STAY[i].about, 240, y + 24, i == sel ? CREAM : DIM, 1, 'c');
            }
        }

        float loudTop; int loudSeen;
        float LoudTop() { if (loudSeen > finder.loud.Count) loudSeen = 0; if (loudSeen == 0) loudTop = 0; for (; loudSeen < finder.loud.Count; loudSeen++) loudTop = Max(loudTop, finder.loud[loudSeen]); return loudTop; }
    }
}
