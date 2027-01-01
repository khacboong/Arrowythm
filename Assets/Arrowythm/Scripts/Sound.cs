// The song is the clock of the whole game. This base class keeps time in silence, which is
// enough for automatic tests; UnitySound below it plays real audio.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Arrowythm.Online;

namespace Arrowythm
{
    public class Sound
    {
        public Options o;
        public string playing;
        public double? held;                             // the time the song was paused at
        public BeatMap song;
        public string songName = "";
        public string songKey = "";                      // which of the game's own songs or tunes this is
        public readonly Dictionary<string, string> found = new Dictionary<string, string>();     // song key to file, if it was found
        double t0, last;
        bool loop, begun;
        protected double from;                           // where in the song it starts
        public bool failed;                              // a level's song would not open

        public virtual double Clock() => Time.realtimeSinceStartupAsDouble;
        public virtual bool Ready => true;               // false while a song file is still being opened
        protected virtual double Heard() => -1;          // seconds of music played so far, if there is any
        protected virtual void StartMusic(bool loop) { }
        protected virtual void HoldMusic(bool on) { }
        protected virtual void SetTune(string name) { }
        protected virtual void SetSong(string key, string tune) { }
        public virtual void StopMusic() { }
        public virtual void Volume() { }
        /// <summary>A tick exactly at this moment of the song that is playing, up to a tenth of a second ahead.</summary>
        public virtual void Click(double at, bool strong) { }
        /// <summary>How many samples a level's own song has, and how to read them. 0: they cannot be read.</summary>
        public virtual int Samples(out int hz, out int channels) { hz = channels = 0; return 0; }
        public virtual bool Read(float[] into, int from) => false;
        public virtual void Play(string name) { }
        public virtual void Fade(double seconds) => playing = null;

        public static BeatMap BeatMapOf(string key)
        {
            var file = Resources.Load<TextAsset>("Arrowythm/Maps/" + key);
            return file == null ? null : Json.ReadBeatMap(file.text);
        }

        /// <summary>Song file and beat map for a map, or a built-in tune.</summary>
        public void Load(string key, string tune)
        {
            rate = 1;
            bool own = o.songs && found.TryGetValue(key, out var path) && path != null;
            UseSong(own ? key : null, tune);
            SetSong(own ? key : null, tune);
        }

        protected void UseSong(string key, string tune)
        {
            song = BeatMapOf(songKey = key ?? tune);
            songName = key != null ? Rules.SONGS[key].title : Rules.TUNES[tune];
        }

        // ------------------------------------------------- songs of custom levels
        /// <summary>The file of a Newgrounds song on this computer, or null.</summary>
        protected virtual string SongFile(int id) => null;

        public Func<string, string> kept;                // finds the game's own copy of a song by its SHA-256
        /// <summary>Plays a song file once, just to hear it.</summary>
        public virtual void Listen(string path) => playing = "listen";
        public virtual bool Listening => playing == "listen";

        public bool HasSong(LevelData l, bool again = false)
        {
            if (l.tune != "") return true;
            if (l.file != null) { if (File.Exists(l.file)) return true; l.file = null; }
            if (l.sha != "") return (l.file = kept?.Invoke(l.sha)) != null;
            string key = "NG" + l.song;
            if (again || !found.TryGetValue(key, out var path) || path == null) found[key] = SongFile(l.song);
            return found[key] != null;
        }

        /// <summary>The song file this level would play, or null.</summary>
        public string FileOf(LevelData l) => HasSong(l) && l.tune == "" ? l.file ?? found["NG" + l.song] : null;

        /// <summary>Newgrounds calls its files "123456_Some-Song.mp3".</summary>
        public string TitleOf(int id)
        {
            string s = found.TryGetValue("NG" + id, out var path) && path != null ? Path.GetFileNameWithoutExtension(path) : "";
            if (s.StartsWith(id.ToString())) s = s.Substring(id.ToString().Length);
            s = LevelData.Clean(s.Replace('_', ' ').Replace('-', ' '), 40);
            return s == "" ? "SONG " + id : s;
        }

        protected string exact;                          // the song file to open instead of the one found by its number
        protected double rate = 1;                       // how fast the song plays; every time in the game is in real seconds
        /// <summary>slow: only for the editor, 0.5 plays the song at half speed. Then a second here is half a second of the level.</summary>
        public void LoadLevel(LevelData l, double slow = 1)
        {
            failed = false;
            if (l.tune != "")
            {
                UseSong(null, l.tune); SetSong(null, l.tune);
                rate = l.Rate * slow; song.bpm *= rate; song.pulse *= rate; song.offset /= rate;
                return;
            }
            song = new BeatMap { bpm = l.bpm, offset = l.offset, length = LevelData.LONGEST };
            rate = l.Rate * slow; song.bpm *= rate; song.offset /= rate;
            songName = l.songName == "" ? "SONG " + l.song : l.songName;
            if (l.sha != "") HasSong(l);
            exact = l.file;
            SetSong("NG" + l.song + (exact == null ? "" : "|" + exact), null);
        }

        public void Menu()
        {
            rate = 1;
            if (playing != "menu") { SetTune("menu"); StartMusic(true); }
            playing = "menu";
        }

        public void Lesson() { rate = 1; SetTune("menu"); }

        /// <summary>Begin after a short count-in.</summary>
        public void Begin(double lead, bool loop, double from = 0)
        {
            playing = "song"; this.loop = loop; this.from = from; begun = false;
            t0 = Clock() + lead - from; last = -1; held = null;
        }

        /// <summary>Song time, smoothed so arrows glide.</summary>
        public double Now()
        {
            if (held != null) return held.Value;
            double t = Clock() - t0;
            if (t >= from && !begun) { begun = true; StartMusic(loop); t0 = Clock() - from; t = from; }
            if (begun)
            {
                double p = Heard();
                if (p > 0 && p != last)
                {
                    last = p;
                    double err = p - t;
                    t0 -= Math.Abs(err) > 0.12 ? err : err * 0.05;
                    t = Clock() - t0;
                }
            }
            return t;
        }

        public void Pause(bool on)
        {
            if (on) { held = Now(); HoldMusic(true); }
            else if (held != null) { t0 = Clock() - held.Value; held = null; HoldMusic(false); }
        }
    }

    public class UnitySound : Sound
    {
        readonly MonoBehaviour host;
        readonly AudioSource music, fx;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioClip ownClip;
        string ownKey;
        int ownLead, lead;                               // samples of silence Unity plays before the song
        bool ready = true;
        double fadeFrom, fadeFor;
        float lastTime;
        int laps;

        public UnitySound(MonoBehaviour host)
        {
            this.host = host;
            music = host.gameObject.AddComponent<AudioSource>();
            fx = host.gameObject.AddComponent<AudioSource>();
            music.playOnAwake = fx.playOnAwake = false;
            foreach (var c in Resources.LoadAll<AudioClip>("Arrowythm/Sounds")) clips[c.name] = c;
            foreach (var s in Rules.SONGS) found[s.Key] = Find(s.Value.words);
        }

        /// <summary>Your own songs stay where they are: they are only read from Downloads or Music while playing.</summary>
        static string Find(string[] words)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var dir in new[] { Path.Combine(home, "Downloads"), Path.Combine(home, "Music") })
            {
                try
                {
                    var hit = Directory.GetFiles(dir).OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault(f =>
                    {
                        string n = Path.GetFileName(f).ToLowerInvariant();
                        return (n.EndsWith(".mp3") || n.EndsWith(".ogg") || n.EndsWith(".wav")) && words.All(n.Contains);
                    });
                    if (hit != null) return hit;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            return null;
        }

        protected override string SongFile(int id)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), want = id.ToString();
            foreach (var dir in new[] { Path.Combine(home, "Downloads"), Path.Combine(home, "Music") })
                try
                {
                    var hit = Directory.GetFiles(dir, want + "*").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault(f =>
                    {
                        string n = Path.GetFileName(f).ToLowerInvariant();
                        return (n.EndsWith(".mp3") || n.EndsWith(".ogg") || n.EndsWith(".wav")) && !char.IsDigit(n[want.Length]);      // 12 is not 123
                    });
                    if (hit != null) return hit;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }

        /// <summary>MP3 encoders put a little silence before the song, and Unity plays it. It also plays an
        /// "Info" header as one more silent frame. Skipping both keeps the arrows on the beat.</summary>
        static int Mp3Silence(string path)
        {
            const int frame = 1152, decoder = 529;
            try
            {
                using (var file = File.OpenRead(path))
                {
                    var b = new byte[4096];
                    int n = file.Read(b, 0, 10);
                    if (n == 10 && b[0] == 'I' && b[1] == 'D' && b[2] == '3') file.Position = 10 + (b[6] << 21 | b[7] << 14 | b[8] << 7 | b[9]);
                    else file.Position = 0;
                    n = file.Read(b, 0, b.Length);
                    string text = System.Text.Encoding.GetEncoding(28591).GetString(b, 0, n);
                    int info = text.IndexOf("Info", StringComparison.Ordinal), at = info >= 0 ? info : text.IndexOf("Xing", StringComparison.Ordinal);
                    if (at < 0 || at > 60 || at + 160 > n) return 0;
                    int flags = b[at + 7];
                    at += 8 + ((flags & 1) != 0 ? 4 : 0) + ((flags & 2) != 0 ? 4 : 0) + ((flags & 4) != 0 ? 100 : 0) + ((flags & 8) != 0 ? 4 : 0);
                    int encoder = b[at + 21] << 4 | b[at + 22] >> 4;
                    return encoder + decoder + (info >= 0 ? frame : 0);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return 0; }
        }

        public override bool Ready => ready;

        protected override void SetTune(string name) { music.Stop(); music.clip = clips[name]; lead = 0; ready = true; }

        protected override void SetSong(string key, string tune)
        {
            if (key == null) { SetTune(tune); return; }
            if (key == ownKey && ownClip != null) { if (tune == null) song.length = ownClip.length / rate; music.Stop(); music.clip = ownClip; lead = ownLead; ready = true; return; }
            ready = false;
            host.StartCoroutine(Open(key, tune));
        }

        IEnumerator Open(string key, string tune)
        {
            string path = tune == null && exact != null ? exact : found[key];
            var type = path.ToLowerInvariant().EndsWith(".mp3") ? AudioType.MPEG : path.ToLowerInvariant().EndsWith(".ogg") ? AudioType.OGGVORBIS : AudioType.WAV;
            using (var ask = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type))
            {
                yield return ask.SendWebRequest();
                AudioClip clip = null;
                if (ask.result == UnityWebRequest.Result.Success)
                {
                    try { clip = DownloadHandlerAudioClip.GetContent(ask); }
                    catch (InvalidOperationException e) { Debug.LogWarning("Could not open " + path + ": " + e.Message); }
                }
                else Debug.LogWarning("Could not open " + path + ": " + ask.error);
                if (tune == null) { if (failed = clip == null || clip.length < 1) { ready = true; yield break; } song.length = clip.length / rate; }
                if (clip == null || clip.length < 1) { UseSong(null, tune); SetTune(tune); yield break; }
                if (ownClip != null) UnityEngine.Object.Destroy(ownClip);
                ownClip = clip; ownKey = key;
                lead = ownLead = type == AudioType.MPEG ? Mp3Silence(path) : 0;
                music.Stop(); music.clip = clip;
                ready = true;
            }
        }

        AudioClip sampleClip;
        public override bool Listening => playing == "listen" && (sampleClip == null || music.isPlaying);
        public override void Listen(string path)
        {
            music.Stop();
            if (sampleClip != null) UnityEngine.Object.Destroy(sampleClip);
            sampleClip = null; playing = "listen";
            host.StartCoroutine(Sample(path, ++samples));
        }
        int samples;

        IEnumerator Sample(string path, int mine)
        {
            var type = path.EndsWith(".mp3") ? AudioType.MPEG : path.EndsWith(".ogg") ? AudioType.OGGVORBIS : AudioType.WAV;
            using (var ask = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type))
            {
                yield return ask.SendWebRequest();
                if (playing != "listen" || mine != samples) yield break;      // left, or chose another one
                AudioClip clip = null;
                if (ask.result == UnityWebRequest.Result.Success) try { clip = DownloadHandlerAudioClip.GetContent(ask); } catch (InvalidOperationException) { }
                if (clip == null || clip.length <= 0) { playing = null; Debug.LogWarning("Could not listen to " + path + ": " + ask.error); yield break; }
                sampleClip = clip;
                fadeFor = 0; Volume();
                music.clip = clip; music.loop = false; music.pitch = 1; music.timeSamples = 0;
                music.Play();
            }
        }

        protected override double Heard()
        {
            if (!music.isPlaying || music.clip == null) return -1;
            float t = (float)((music.timeSamples - lead) / (double)music.clip.frequency);
            if (t < lastTime - 1) laps++;                // the tune came round again
            lastTime = t;
            return (laps * (double)music.clip.length + t) / rate;
        }

        protected override void StartMusic(bool loop)
        {
            fadeFor = 0;
            double at = Math.Max(0, from) * rate;
            laps = loop ? (int)(at / music.clip.length) : 0;
            at -= laps * (double)music.clip.length;
            lastTime = (float)at;
            Volume();
            music.loop = loop;
            music.pitch = (float)rate;
            music.timeSamples = Math.Min(music.clip.samples - 1, lead + (int)(at * music.clip.frequency));
            music.Play();
        }

        protected override void HoldMusic(bool on) { if (on) music.Pause(); else music.UnPause(); }
        public override void StopMusic() { music.Stop(); if (ticks != null) foreach (var q in ticks) q.Stop(); }

        // The clicks run on the sound card's own clock, like the song, so they show the beat to the millisecond.
        AudioSource[] ticks;
        AudioClip tick, tock;
        int nextTick;
        public override void Click(double at, bool strong)
        {
            if (!music.isPlaying || music.clip == null) return;
            if (ticks == null)
            {
                ticks = new AudioSource[4];
                for (int i = 0; i < ticks.Length; i++) { ticks[i] = host.gameObject.AddComponent<AudioSource>(); ticks[i].playOnAwake = false; }
                AudioClip Make(string name, double tone)
                {
                    var d = new float[1764];
                    for (int i = 0; i < d.Length; i++) d[i] = (float)(Math.Sin(i * tone * 2 * Math.PI / 44100) * Math.Exp(-i / 260.0));
                    var c = AudioClip.Create(name, d.Length, 1, 44100, false);
                    c.SetData(d, 0);
                    return c;
                }
                tick = Make("tick", 1500); tock = Make("tock", 2300);
            }
            double played = (music.timeSamples - lead) / (double)music.clip.frequency / rate;
            var q = ticks[nextTick++ % ticks.Length];
            q.clip = strong ? tock : tick;
            q.volume = Math.Max(3, Math.Max(o.music, o.sfx)) / 10f;
            q.PlayScheduled(AudioSettings.dspTime + Math.Max(0, at - played));
        }

        public override int Samples(out int hz, out int channels)
        {
            hz = channels = 0;
            if (!ready || failed || ownClip == null || music.clip != ownClip) return 0;
            hz = ownClip.frequency; channels = ownClip.channels;
            return ownClip.samples - ownLead;
        }
        public override bool Read(float[] into, int from) => ownClip != null && ownClip.GetData(into, ownLead + from);
        public override void Volume() { if (fadeFor <= 0) music.volume = o.music / 10f; }

        public override void Play(string name)
        {
            if (clips.TryGetValue(name, out var c)) fx.PlayOneShot(c, o.sfx / 10f * (name == "talk" || name == "move" ? 0.35f : 0.6f));
        }

        public override void Fade(double seconds) { base.Fade(seconds); fadeFrom = Clock(); fadeFor = seconds; }

        public void Tick()
        {
            if (fadeFor <= 0) return;
            double u = (Clock() - fadeFrom) / fadeFor;
            music.volume = o.music / 10f * (float)Math.Max(0, 1 - u);
            if (u >= 1) { fadeFor = 0; music.Stop(); }
        }
    }
}
