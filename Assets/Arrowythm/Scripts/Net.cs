// Talking to servers. Every question is asked on another thread, and the answer comes back on the game's own.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Arrowythm.Online;

namespace Arrowythm
{
    /// <summary>A server in the player's list.</summary>
    public class ServerEntry
    {
        public string address, name, pin = "", token = "", user = "";      // pin: the key this server showed first
        public bool official;
        // what it said last
        public string state = "wait", words = "", message = "";      // state: wait, up, down
        public int online, players, delay;
        public bool signUps = true, needsOwner, songs;      // songs: it keeps song files for levels, up to songMb each
        public int songMb;
        public Obj me;
        public bool SignedIn => token != "";
        public string Host => address.Substring(0, address.LastIndexOf(':'));
        public int Port => int.Parse(address.Substring(address.LastIndexOf(':') + 1), CultureInfo.InvariantCulture);
        public bool Here => Host == "LOCALHOST" || Host == "127.0.0.1";
    }

    /// <summary>A big file on its way.</summary>
    public class Job
    {
        public long total;
        long moved;
        volatile bool stop;
        public long done => Interlocked.Read(ref moved);
        public void Add(long n) { Interlocked.Add(ref moved, n); if (stop) throw new IOException("stopped"); }
        public void Stop() => stop = true;
    }

    public class Net
    {
        public const string OFFICIAL = "Arrowythm Official Server", HOME = "LOCALHOST:7777";
        public const int API = 1;                        // the newest kind of server this game can talk to
        /// <summary>Stands in while the list is empty, so nothing is ever asked of nobody.</summary>
        static readonly ServerEntry NONE = new ServerEntry { address = "NONE:0", name = "NO SERVER", state = "down" };
        public readonly List<ServerEntry> servers = new List<ServerEntry>();
        public int active;
        readonly string file;
        readonly ConcurrentQueue<Action> answers = new ConcurrentQueue<Action>();
        volatile bool closed;

        public Net(string file)
        {
            this.file = file;
            Load();
        }

        public ServerEntry Now => servers.Count == 0 ? NONE : servers[Math.Max(0, Math.Min(servers.Count - 1, active))];

        // ---------------------------------------------------------------- list
        void Load()
        {
            try
            {
                var o = (Obj)ServerJson.Read(File.ReadAllText(file));
                foreach (var s in o.List("servers").OfType<Obj>())
                {
                    string a = Address(s.Str("address"));
                    if (a != null && servers.All(q => q.address != a)) servers.Add(new ServerEntry { address = a, name = s.Str("name", a), pin = s.Str("pin", ""), token = s.Str("token", ""), user = s.Str("user", ""), official = s.Yes("official") });
                }
                active = o.Int("active"); if (!servers.Any(s => s.official) && !o.Yes("noOfficial")) Restore();
                return;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException || e is InvalidCastException) { }
            if (!servers.Any(s => s.official)) Restore();
        }

        public bool HasOfficial => servers.Any(s => s.official);

        /// <summary>Puts the official server back at the top of the list.</summary>
        public void Restore()
        {
            var had = servers.Find(s => s.address == HOME);
            if (had != null) servers.Remove(had); else had = new ServerEntry { address = HOME, name = OFFICIAL };
            had.official = true;
            servers.Insert(0, had);
            active = 0;
        }

        public void Save()
        {
            var o = new Obj { ["active"] = active, ["noOfficial"] = !HasOfficial, ["servers"] = servers.Select(s => new Obj { ["address"] = s.address, ["name"] = s.name, ["pin"] = s.pin, ["token"] = s.token, ["user"] = s.user, ["official"] = s.official }).ToList() };
            try { Directory.CreateDirectory(Path.GetDirectoryName(file)); Files.Write(file, ServerJson.Write(o)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { UnityEngine.Debug.LogWarning("Could not save the server list: " + e.Message); }
        }

        /// <summary>"example.com" or "1.2.3.4:7777" in one tidy form, or null if it is not an address.</summary>
        public static string Address(string s)
        {
            s = (s ?? "").Trim().ToUpperInvariant();
            foreach (var p in new[] { "HTTPS://", "HTTP://" }) if (s.StartsWith(p)) s = s.Substring(p.Length);
            s = s.TrimEnd('/');
            int at = s.IndexOf(':'), port = 7777;
            string host = at < 0 ? s : s.Substring(0, at);
            if (at >= 0 && (!int.TryParse(s.Substring(at + 1), NumberStyles.None, CultureInfo.InvariantCulture, out port) || port < 1 || port > 65535)) return null;
            if (host.Length < 1 || host.Length > 100 || host.StartsWith(".") || host.StartsWith("-") || host.Any(c => !(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '.' || c == '-'))) return null;
            return host + ":" + port;
        }

        public void Close() => closed = true;

        // -------------------------------------------------------------- asking
        /// <summary>Call every frame: hands over the answers that have arrived.</summary>
        public void Tick() { while (answers.TryDequeue(out var a)) a(); }

        public void Ask(ServerEntry s, string method, string path, Obj body, Action<Obj> yes, Action<string, string> no)
        {
            string token = s.token, pin = s.pin;
            if (s == NONE) { answers.Enqueue(() => no("offline", "NO SERVER IS CHOSEN. ADD ONE UNDER SERVERS.")); return; }
            Task.Run(() =>
            {
                Action then;
                try
                {
                    var (status, o, key) = Send(s.Host, s.Port, s.Here, pin, method, path, body, token);
                    then = () =>
                    {
                        if (key != s.pin && s.pin == "") { s.pin = key; Save(); }
                        if (status == 200) { yes(o); return; }
                        string code = o.Str("error", "oops");
                        if (status == 401 && code == "sign_in" && s.token == token) { s.token = ""; s.me = null; Save(); }
                        no(code, o.Str("message", "SOMETHING WENT WRONG."));
                    };
                }
                catch (AuthenticationException e) { string w = e.Message; then = () => no("key", w); }
                catch (Exception e) when (e is IOException || e is SocketException || e is FormatException || e is ObjectDisposedException || e is InvalidCastException || e is OperationCanceledException || e is AggregateException || e is InvalidOperationException)
                { then = () => no("offline", "THAT SERVER IS NOT ANSWERING."); }
                if (!closed) answers.Enqueue(then);
            });
        }

        /// <summary>Does something slow on another thread, then goes on in the game's own.</summary>
        public void Work(Action slow, Action then) => Task.Run(() =>
        {
            try { slow(); } catch (Exception e) { UnityEngine.Debug.LogWarning("Background work: " + e.Message); }
            if (!closed) answers.Enqueue(then);
        });

        /// <summary>Sends a song file.</summary>
        public void Push(ServerEntry s, string path, byte[] file, Job job, Action<Obj> yes, Action<string, string> no) => Carry(s, "POST", path, file, 1 << 16, job, b => { Obj o; try { o = ServerJson.Read(new UTF8Encoding(false, true).GetString(b)) as Obj; } catch (Exception e) when (e is FormatException || e is ArgumentException) { o = null; } yes(o ?? new Obj()); }, no);
        /// <summary>Gets a song file: exactly as long as the server said, or not at all.</summary>
        public void Pull(ServerEntry s, string path, long bytes, Job job, Action<byte[]> yes, Action<string, string> no) => Carry(s, "GET", path, null, bytes + (1 << 16), job, yes, no);

        void Carry(ServerEntry s, string method, string path, byte[] file, long most, Job job, Action<byte[]> yes, Action<string, string> no)
        {
            string token = s.token, pin = s.pin;
            long size = Math.Max(file == null ? most : file.Length, 1);
            Task.Run(() =>
            {
                Action then;
                try
                {
                    using (var c = new TcpClient())
                    using (new Timer(_ => c.Close(), null, 30000 + size / 32, Timeout.Infinite))
                    {
                        var (line, key) = Connect(c, s.Host, s.Port, s.Here, pin);
                        var head = Head(s.Host, method, path, token, file == null ? "" : "Content-Type: application/octet-stream\r\nContent-Length: " + file.Length + "\r\n");
                        line.Write(head, 0, head.Length);
                        for (int at = 0; file != null && at < file.Length;)
                        {
                            int n = Math.Min(32768, file.Length - at);
                            line.Write(file, at, n);
                            at += n;
                            job.Add(n);
                        }
                        line.Flush();
                        var (status, body) = Split(Hear(line, most, file == null ? job : null));
                        then = () =>
                        {
                            if (key != s.pin && s.pin == "") { s.pin = key; Save(); }
                            if (status == 200) { yes(body); return; }
                            Obj o = null;
                            try { o = (Obj)ServerJson.Read(new UTF8Encoding(false, true).GetString(body)); } catch (Exception e) when (e is FormatException || e is InvalidCastException || e is ArgumentException) { }
                            no(o == null ? "oops" : o.Str("error", "oops"), LevelData.Clean(o == null ? "SOMETHING WENT WRONG." : o.Str("message", "SOMETHING WENT WRONG."), 100));
                        };
                    }
                }
                catch (AuthenticationException e) { string w = e.Message; then = () => no("key", w); }
                catch (Exception e) when (e is IOException || e is SocketException || e is FormatException || e is ObjectDisposedException || e is OperationCanceledException || e is AggregateException || e is InvalidOperationException || e is OverflowException)
                { then = () => no("offline", "THE CONNECTION BROKE. TRY AGAIN."); }
                if (!closed) answers.Enqueue(then);
            });
        }

        const string TRUSTED = "TRUSTED", CHANGED = "THIS SERVER'S KEY HAS CHANGED. IT MAY BE AN IMPOSTOR, SO NOTHING WAS SENT.";

        /// <summary>Everything except a server on this same computer goes through an encrypted connection.</summary>
        static (Stream, string) Connect(TcpClient c, string host, int port, bool here, string pin)
        {
            string key = "", trouble = null;
            if (!c.ConnectAsync(here ? "127.0.0.1" : host.ToLowerInvariant(), port).Wait(6000)) throw new IOException("too slow");
            c.NoDelay = true;
            Stream s = c.GetStream();
            if (here) return (s, key);
            // a certificate the computer trusts is best; otherwise the key seen the first time is the only one accepted
            var ssl = new SslStream(s, false, (_, cert, __, faults) =>
            {
                if (cert == null) return false;
                if (faults == SslPolicyErrors.None) key = TRUSTED;
                else using (var h = SHA256.Create()) key = BitConverter.ToString(h.ComputeHash(cert.GetRawCertData())).Replace("-", "");
                if (pin == "" || pin == key) return true;
                trouble = CHANGED;
                return false;
            });
            try { ssl.AuthenticateAsClient(host.ToLowerInvariant(), null, SslProtocols.Tls12, false); }
            catch (Exception) when (trouble != null) { throw new AuthenticationException(trouble); }
            catch (AuthenticationException) { throw new IOException("no encryption"); }
            return (ssl, key);
        }

        static byte[] Head(string host, string method, string path, string token, string more) => Encoding.ASCII.GetBytes(method + " " + path + " HTTP/1.1\r\nHost: " + host.ToLowerInvariant() + "\r\nConnection: close\r\nAccept: application/json\r\n" + Release.HEADER + ": " + Release.NOW + "\r\n"
            + (token == "" ? "" : "Authorization: Bearer " + token + "\r\n") + more + "\r\n");

        static byte[] Hear(Stream s, long most, Job job)
        {
            var got = new MemoryStream();
            var part = new byte[32768];
            for (int n; (n = s.Read(part, 0, part.Length)) > 0;) { got.Write(part, 0, n); job?.Add(n); if (got.Length > most) throw new IOException("too long"); }
            return got.ToArray();
        }

        static (int, Obj, string) Send(string host, int port, bool here, string pin, string method, string path, Obj body, string token)
        {
            using (var c = new TcpClient())
            using (new Timer(_ => c.Close(), null, 15000, Timeout.Infinite))
            {
                var (s, key) = Connect(c, host, port, here, pin);
                var bytes = body == null ? new byte[0] : Encoding.UTF8.GetBytes(ServerJson.Write(body));
                var all = Head(host, method, path, token, body == null ? "" : "Content-Type: application/json\r\nContent-Length: " + bytes.Length + "\r\n").Concat(bytes).ToArray();
                s.Write(all, 0, all.Length);
                s.Flush();
                var (status, answer) = Split(Hear(s, 8 << 20, null));
                return (status, (Obj)ServerJson.Read(new UTF8Encoding(false, true).GetString(answer)), key);
            }
        }

        static (int, byte[]) Split(byte[] b)
        {
            int end = -1;
            for (int i = 3; i < b.Length && end < 0; i++) if (b[i] == 10 && b[i - 1] == 13 && b[i - 2] == 10 && b[i - 3] == 13) end = i + 1;
            if (end < 0) throw new FormatException("no answer");
            string head = Encoding.ASCII.GetString(b, 0, end);
            if (!head.StartsWith("HTTP/1.") || !int.TryParse(head.Substring(9, 3), out int status)) throw new FormatException("not a server");
            var body = new MemoryStream();
            if (head.IndexOf("transfer-encoding: chunked", StringComparison.OrdinalIgnoreCase) < 0) body.Write(b, end, b.Length - end);
            else                                         // some proxies send the answer in pieces
                for (int at = end; ;)
                {
                    int line = Array.IndexOf(b, (byte)10, at);
                    if (line < 0) throw new FormatException("cut off");
                    int size = int.Parse(Encoding.ASCII.GetString(b, at, line - at).Split(';')[0].Trim(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                    if (size == 0) break;
                    if (size < 0 || line + 1 + size > b.Length) throw new FormatException("cut off");
                    body.Write(b, line + 1, size);
                    at = line + 1 + size + 2;
                }
            return (status, body.ToArray());
        }
    }
}
