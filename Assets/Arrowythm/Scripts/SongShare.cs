// Songs that travel with a level: publishing sends them along, and the next player's game fetches the very same file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;
using Arrowythm.Online;

namespace Arrowythm
{
    public partial class Game
    {
        const long SONGS_KEPT = 500L << 20;              // songs from servers may take this much room on this computer
        const int BIGGEST_SONG = 50 << 20;
        string SongDir => Path.Combine(Path.GetDirectoryName(savePath), "songs");
        Job moving;                                      // the song on its way, up or down
        string movingBack = "level", movingName = "";

        /// <summary>A song's id is the SHA-256 of its file. It becomes a file name here, so nothing else is let through.</summary>
        static bool IsSong(string id) => id != null && id.Length == 64 && id.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f');
        static string HashOf(byte[] b) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); }
        static string HashOf(string path)
        {
            try { using (var h = SHA256.Create()) using (var f = File.OpenRead(path)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return ""; }
        }
        static readonly string[] SONG_TYPES = { "mp3", "ogg", "wav" };
        static string TypeOf(string path) => path == null ? "" : Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        /// <summary>Does it begin the way such a file should?</summary>
        static bool Fits(byte[] b, string type)
        {
            bool At(int i, string word) => word.Select((c, k) => b[i + k] == c).All(x => x);
            return b.Length > 1000 && (type == "mp3" ? At(0, "ID3") || b[0] == 0xFF && (b[1] & 0xE0) == 0xE0 : type == "ogg" ? At(0, "OggS") : type == "wav" && At(0, "RIFF") && At(8, "WAVE"));
        }
        static bool HasFile(Obj level) => IsSong(level.Sub("file").Str("sha", ""));

        // -------------------------------------------------------------- sharing
        bool CanShare(Draft q)
        {
            if (q.d.tune != "" || !net.Now.songs) return false;
            return SONG_TYPES.Contains(TypeOf(snd.FileOf(q.d)));
        }

        /// <summary>Will a song file go up with this level?</summary>
        bool Sends(Draft q) => q.d.sha != "" ? net.Now.songs : CanShare(q);

        /// <summary>One screen: say how hard it is, and publish. The song goes along by itself.</summary>
        void KeyPublish(Key k)
        {
            if (busy) return;
            if (IsBack(k)) { snd.Play("back"); Go("draft"); note = ""; return; }
            int d = Way(k);
            if (d >= 0) { Suggest(work.suggest < 0 ? 0 : Mod(work.suggest + (d == RIGHT || d == DOWN ? 1 : -1), 6)); return; }
            if (IsOk(k)) { snd.Play("ok"); PublishNow(); }
        }

        void Suggest(int face) { work.suggest = face; note = ""; snd.Play("move"); }

        void PublishNow()
        {
            var q = work;
            if (q.suggest < 0) { Tell("PICK HOW HARD IT IS FIRST.", true); return; }
            Keep(q);
            if (q.d.sha != "") PublishOwn(q); else if (CanShare(q)) SendSong(q); else PostLevel(q);
        }

        void DrawPublish(Surf s)
        {
            var q = work;
            bool same = q.id != "" && q.server == net.Now.address;
            Heading(s, (same ? "UPDATE " : "PUBLISH ") + q.name, 240, 10, TextW(q.name + "PUBLISH ", 2) < 400 ? 2 : 1);
            Text(s, "HOW HARD IS IT? THIS IS YOUR SUGGESTION, SHOWN UNTIL PLAYERS VOTE.", 240, 40, CREAM, 1, 'c');
            for (int i = 0; i < 6; i++)
            {
                int at = i, x = 18 + i * 75;
                bool on = i == q.suggest, over = Over(x, 58, 70, 94);
                Hot(x, 58, 70, 94, () => { if (!busy) Suggest(at); });
                Panel(s, x, 58, 70, 94, on ? Face.Colour(i) : over ? CREAM : DIM);
                Face.Draw(s, x + 35, 98 - (on ? (int)Abs(Sin(t * 5) * 4) : 0), i, 20);
                Text(s, Face.NAMES[i], x + 35, 132, Face.Colour(i), 1, 'c');
            }
            Hot(150, 168, 180, 28, () => { if (!busy) { snd.Play("ok"); PublishNow(); } });
            Wide(s, 150, 168, 180, 27, GREEN, q.suggest >= 0, same ? "UPDATE" : "PUBLISH");
            if (Sends(q)) Text(s, "BY PUBLISHING, YOU CONFIRM YOU ARE ALLOWED TO SHARE THIS SONG.", 240, 206, DIM, 1, 'c');
            DrawNote(s, 226);
            Text(s, Tip("LEFT/RIGHT CHOOSE   Z " + (same ? "UPDATE" : "PUBLISH") + "   X BACK", "STICK CHOOSES   {OK} " + (same ? "UPDATE" : "PUBLISH") + "   {BACK} BACK"), 240, 256, DIM, 1, 'c');
        }

        /// <summary>A Newgrounds song: publishes the level, then sends the song after it.</summary>
        void SendSong(Draft q)
        {
            string path = snd.FileOf(q.d), wrong = null;
            var got = new Track { path = path, type = TypeOf(path), title = q.d.songName, artist = q.d.artist, song = q.d.song };
            busy = true; note = "";
            net.Work(() =>
            {
                try
                {
                    if (path == null) { wrong = "THE SONG FILE COULD NOT BE READ."; return; }
                    if ((got.bytes = new FileInfo(path).Length) > BIGGEST_SONG) { wrong = "THAT SONG IS " + Size(got.bytes) + ". A PLAYER HAS " + Size(BIGGEST_SONG) + " FOR EVERYTHING."; return; }
                    var bytes = File.ReadAllBytes(path);
                    if (!Fits(bytes, got.type)) wrong = "THAT FILE IS NOT REALLY AN " + got.type.ToUpperInvariant() + "."; else got.sha = HashOf(bytes);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { wrong = "THE SONG FILE COULD NOT BE READ."; }
            }, () =>
            {
                busy = false;
                if (state != "publish") return;
                void Without(string words) => Tell("THE LEVEL IS ONLINE, BUT WITHOUT ITS SONG: " + words, true);
                if (wrong != null) { PostLevel(q, (_, level) => Without(wrong)); return; }
                bool same = q.id != "" && q.server == net.Now.address;
                PostLevel(q, (_, level) =>
                {
                    if (level.Sub("file").Str("sha", "") == got.sha) return;      // it is there already
                    Upload(got, "draft", (card, had) =>
                        Ask("POST", "/v1/levels/" + q.id + "/song", new Obj { ["sha"] = card.Str("sha") }, o => Tell(same ? "UPDATED, WITH ITS SONG!" : Online(q)), (code, words) => Without(words)), Without);
                });
            });
        }

        // ------------------------------------------------------------- fetching
        /// <summary>Finds or downloads the exact file the level was made with, so every arrow is on the beat.</summary>
        void FetchSong(Obj l, LevelData d, Action play)
        {
            var file = l.Sub("file");
            GetTune(file.Str("sha", ""), file.Str("type", ""), file.Long("bytes"), SongOf(l), "level", path => { if (page_ != l) return; d.file = path; play(); }, words =>
            {
                if (page_ != l) return;
                if (d.sha != "") { Tell(words, true); return; }
                if (snd.HasSong(d, true)) { play(); return; }      // the old way: the player's own copy, or the page on Newgrounds
                NeedSong(d, "level", play);
                Tell(words, true);
            }, d.sha == "" ? snd.FileOf(d) : null);
        }

        /// <summary>A level on this computer whose song file is not here: the server may still have it.</summary>
        void GetOwn(LevelData d, string back, Action then)
        {
            if (state != back) Go(back);
            void No(string words) => Tell("THE SONG FILE IS NOT ON THIS COMPUTER. PICK IT AGAIN UNDER SONG.", true);
            Ask("GET", "/v1/songs/" + d.sha, null, c => GetTune(d.sha, c.Str("type", ""), c.Long("bytes"), d.songName, back, path => { d.file = path; then(); }, No), (code, words) => No(words));
        }

        /// <summary>The file with this SHA-256: from this computer if it is here, or else from the server. mine: a file that may be the one.</summary>
        void GetTune(string id, string type, long bytes, string name, string back, Action<string> yes, Action<string> no, string mine = null)
        {
            if (busy || !IsSong(id)) return;
            if (!SONG_TYPES.Contains(type)) type = "mp3";      // it becomes part of a file name
            string kept = Path.Combine(SongDir, id + "." + type), own = Path.Combine(MySongDir, id + "." + type), hit = null, was = state;
            var s = net.Now;
            busy = true; note = "";
            net.Work(() =>
            {
                if (File.Exists(own) && HashOf(own) == id) hit = own;
                else if (File.Exists(kept) && HashOf(kept) == id) { hit = kept; try { File.SetLastWriteTimeUtc(kept, DateTime.UtcNow); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
                else if (mine != null && TypeOf(mine) == type && HashOf(mine) == id) hit = mine;
            }, () =>
            {
                busy = false;
                if (state != was) return;
                if (hit != null) { yes(hit); return; }
                if (bytes < 1 || bytes > BIGGEST_SONG) { no("THE SERVER'S COPY OF THE SONG IS TOO BIG."); return; }
                var job = Moving(back, "GETTING " + name);
                job.total = bytes;
                net.Pull(s, "/v1/songs/" + id + "/file", bytes, job, got =>
                {
                    if (moving != job) return;
                    string wrong = null;
                    net.Work(() =>
                    {
                        if (got.Length != bytes || HashOf(got) != id || !Fits(got, type)) { wrong = "THE SONG ARRIVED BROKEN, SO IT WAS THROWN AWAY."; return; }
                        try { Directory.CreateDirectory(SongDir); PutFile(kept, got); Tidy(SongDir, kept); }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { wrong = "THE SONG COULD NOT BE SAVED ON THIS COMPUTER."; }
                    }, () =>
                    {
                        if (moving != job) return;
                        moving = null; Go(back);
                        if (wrong != null) no(wrong); else yes(kept);
                    });
                }, (code, words) => { if (moving != job) return; moving = null; Go(back); no(code == "no_song" ? "THE SERVER DOES NOT HAVE THE SONG ANY MORE." : words); });
            });
        }

        /// <summary>The songs played longest ago make room. Only files this game downloaded are in that folder.</summary>
        static void Tidy(string dir, string keep)
        {
            var all = new DirectoryInfo(dir).GetFiles().Where(f => IsSong(Path.GetFileNameWithoutExtension(f.Name))).OrderByDescending(f => f.FullName == keep).ThenByDescending(f => f.LastWriteTimeUtc).ToList();
            long sum = 0;
            foreach (var f in all) if ((sum += f.Length) > SONGS_KEPT && f.FullName != keep) f.Delete();
        }

        // ------------------------------------------------------------- the wait
        Job Moving(string back, string name) { moving = new Job(); movingBack = back; movingName = name.Length > 44 ? name.Substring(0, 43) + "." : name; Go("moving"); note = ""; return moving; }
        void StopMoving() { moving?.Stop(); moving = null; Go(movingBack); Tell("STOPPED."); }

        void DrawMoving(Surf s)
        {
            Panel(s, 90, 82, 300, 100, AMBER);
            Text(s, movingName, 240, 94, AMBER, 1, 'c');
            double part = moving == null || moving.total < 1 ? 0 : Clamp01(moving.done / (double)moving.total);
            Bar(s, 110, 114, 260, 12, part, TEAL);
            Text(s, moving == null || moving.total < 1 ? "ONE MOMENT..." : part >= 1 ? "CHECKING IT..." : (int)(part * 100) + "%   " + Size(moving.done) + " OF " + Size(moving.total), 240, 134, CREAM, 1, 'c');
            Hot(190, 152, 100, 20, Key.Esc);
            Wide(s, 190, 152, 100, 18, RUST, true, "CANCEL");
        }
    }
}
