// The drawing layer: a 480x270 picture made of plain pixels, so the art stays crisp at any size.
using System;
using System.Collections.Generic;
using static System.Math;

namespace Arrowythm
{
    public readonly struct Col
    {
        public readonly int r, g, b;
        public Col(int r, int g, int b) { this.r = r; this.g = g; this.b = b; }
        public static implicit operator Col((int r, int g, int b) c) => new Col(c.r, c.g, c.b);
        public uint Raw => 0xFF000000u | ((uint)Max(0, Min(255, b)) << 16) | ((uint)Max(0, Min(255, g)) << 8) | (uint)Max(0, Min(255, r));
    }

    public readonly struct V
    {
        public readonly double x, y;
        public V(double x, double y) { this.x = x; this.y = y; }
        public void Deconstruct(out double a, out double b) { a = x; b = y; }
    }

    /// <summary>A list of points. new PL { { 1, 2 }, point, otherList } all work.</summary>
    public class PL : List<V>
    {
        public void Add(double x, double y) => Add(new V(x, y));
        public void Add(IEnumerable<V> more) => AddRange(more);
        public PL Rev() { var r = new PL(); r.AddRange(this); r.Reverse(); return r; }
        public PL From(int i) { var r = new PL(); r.AddRange(GetRange(i, Count - i)); return r; }
        public static PL Cat(PL a, PL b) => new PL { a, b };
    }

    /// <summary>A picture. Each pixel is one uint in RGBA order; zero is see-through.</summary>
    public class Surf
    {
        public readonly int w, h;
        public readonly uint[] px;
        public readonly bool solid;
        public Surf(int w, int h, bool solid = true)
        {
            this.w = w; this.h = h; this.solid = solid;
            px = new uint[w * h];
            if (solid) Fill((0, 0, 0));
        }

        public void Clear() => Array.Clear(px, 0, px.Length);

        public void Fill(Col c) { uint v = c.Raw; for (int i = 0; i < px.Length; i++) px[i] = v; }

        public void Fill(Col c, double x, double y, double fw, double fh)
        {
            int x0 = (int)x, y0 = (int)y, x1 = Min(w, x0 + (int)fw), y1 = Min(h, y0 + (int)fh);
            x0 = Max(0, x0); y0 = Max(0, y0);
            uint v = c.Raw;
            for (int j = y0; j < y1; j++)
                for (int i = j * w + x0, end = j * w + x1; i < end; i++) px[i] = v;
        }

        public void Set(int x, int y, Col c) { if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c.Raw; }

        public Col Get(int x, int y)
        {
            uint v = px[Max(0, Min(h - 1, y)) * w + Max(0, Min(w - 1, x))];
            return new Col((int)(v & 255), (int)(v >> 8 & 255), (int)(v >> 16 & 255));
        }

        public void Blit(Surf o, double dx, double dy)
        {
            int x = (int)dx, y = (int)dy;
            if (x == 0 && y == 0 && o.solid && o.w == w && o.h == h) { Array.Copy(o.px, px, px.Length); return; }
            for (int j = Max(0, -y); j < o.h && y + j < h; j++)
                for (int i = Max(0, -x); i < o.w && x + i < w; i++)
                {
                    uint v = o.px[j * o.w + i];
                    if (v != 0) px[(y + j) * w + x + i] = v;
                }
        }

        /// <summary>Add light on top of what is already there.</summary>
        public void Shine(Surf o, int x, int y)
        {
            for (int j = Max(0, -y); j < o.h && y + j < h; j++)
                for (int i = Max(0, -x); i < o.w && x + i < w; i++)
                {
                    uint a = o.px[j * o.w + i];
                    if ((a & 0xFFFFFF) == 0) continue;
                    int k = (y + j) * w + x + i;
                    uint b = px[k];
                    uint r = Min(255u, (a & 255) + (b & 255)), g = Min(255u, (a >> 8 & 255) + (b >> 8 & 255)), l = Min(255u, (a >> 16 & 255) + (b >> 16 & 255));
                    px[k] = 0xFF000000u | l << 16 | g << 8 | r;
                }
        }

        void Row(uint v, int x0, int x1, int y)          // both ends included
        {
            if (y < 0 || y >= h) return;
            x0 = Max(0, x0); x1 = Min(w - 1, x1);
            for (int i = y * w + x0, end = y * w + x1; i <= end; i++) px[i] = v;
        }

        public void Circle(Col c, int cx, int cy, int r, int width = 0)
        {
            if (r < 1) return;
            uint v = c.Raw;
            double inner = width > 0 ? Max(0, r - width) : -1;
            for (int y = -r; y < r; y++)
            {
                double q = (y + 0.5) * (y + 0.5);
                int half = (int)Floor(Sqrt(r * r - q) + 0.5);
                if (half < 1) continue;
                int hole = inner * inner > q && inner > 0 ? (int)Floor(Sqrt(inner * inner - q) + 0.5) : 0;
                if (hole >= half) hole = half - 1;
                if (hole <= 0) Row(v, cx - half, cx + half - 1, cy + y);
                else { Row(v, cx - half, cx - hole - 1, cy + y); Row(v, cx + hole, cx + half - 1, cy + y); }
            }
        }

        static readonly double[] cross = new double[128];

        public void Poly(Col c, List<V> pts)
        {
            int n = pts.Count;
            if (n < 3) return;
            uint v = c.Raw;
            Span<int> xs = stackalloc int[n];
            Span<int> ys = stackalloc int[n];
            int lo = int.MaxValue, hi = int.MinValue, le = int.MaxValue, ri = int.MinValue;
            for (int i = 0; i < n; i++)
            {
                xs[i] = (int)Round(pts[i].x); ys[i] = (int)Round(pts[i].y);
                lo = Min(lo, ys[i]); hi = Max(hi, ys[i]); le = Min(le, xs[i]); ri = Max(ri, xs[i]);
            }
            if (lo == hi) { Row(v, le, ri, lo); return; }
            for (int y = Max(0, lo); y <= Min(h - 1, hi); y++)
            {
                int k = 0;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    int x1 = xs[j], y1 = ys[j], x2 = xs[i], y2 = ys[i];
                    if (y1 == y2) { if (y == y1) Row(v, Min(x1, x2), Max(x1, x2), y); continue; }
                    if (y1 > y2) { (x1, x2) = (x2, x1); (y1, y2) = (y2, y1); }
                    if (k < cross.Length && (y >= y1 && y < y2 || y == hi && y2 == hi)) cross[k++] = x1 + (double)(y - y1) * (x2 - x1) / (y2 - y1);
                }
                Array.Sort(cross, 0, k);
                for (int i = 0; i + 1 < k; i += 2) Row(v, (int)Round(cross[i]), (int)Round(cross[i + 1]), y);
            }
        }

        public void Line(Col c, int x0, int y0, int x1, int y1, int width = 1)
        {
            uint v = c.Raw;
            int dx = Abs(x1 - x0), dy = Abs(y1 - y0), n = Max(dx, dy), a = (width - 1) / 2, b = width / 2;
            bool flat = dx >= dy;
            for (int i = 0; i <= n; i++)
            {
                double u = n == 0 ? 0 : i / (double)n;
                int x = (int)Round(x0 + (x1 - x0) * u), y = (int)Round(y0 + (y1 - y0) * u);
                if (flat) { for (int k = -a; k <= b; k++) Row(v, x, x, y + k); }
                else Row(v, x - a, x + b, y);
            }
        }

        /// <summary>Joined lines. The points must already be whole pixels.</summary>
        public void Lines(Col c, List<V> p, int width = 1)
        {
            for (int i = 1; i < p.Count; i++) Line(c, (int)p[i - 1].x, (int)p[i - 1].y, (int)p[i].x, (int)p[i].y, width);
        }

        /// <summary>Draw a picture k times as big.</summary>
        public void Zoom(Surf o, int x, int y, int k)
        {
            for (int j = 0; j < o.h; j++)
                for (int i = 0; i < o.w; i++)
                {
                    uint v = o.px[j * o.w + i];
                    if (v == 0) continue;
                    for (int b = Max(0, y + j * k); b < Min(h, y + j * k + k); b++)
                        for (int a = Max(0, x + i * k); a < Min(w, x + i * k + k); a++) px[b * w + a] = v;
                }
        }

        public Surf Half()
        {
            var o = new Surf(w / 2, h / 2, false);
            for (int y = 0; y < o.h; y++) for (int x = 0; x < o.w; x++) o.px[y * o.w + x] = px[y * 2 * w + x * 2];
            return o;
        }
    }

    /// <summary>Colours, small maths and text, shared by everything that draws.</summary>
    public static class Px
    {
        public const int W = 480, H = 270;
        public const int CX = 240, CY = 136;             // the lantern never leaves this spot
        public const int R_SHIELD = 23;                  // where arrows meet the shield
        public const int SPAWN = 112;                    // how far away arrows appear
        public const int TURN_R = 58;                    // where yellow arrows swing round

        public static readonly Col INK = (14, 13, 30), CREAM = (247, 236, 208), DIM = (182, 176, 214), AMBER = (255, 178, 64),
            EMBER = (240, 98, 54), TEAL = (84, 224, 196), TEAL_D = (32, 118, 122), COPPER = (206, 122, 74), COPPER_D = (122, 62, 58),
            VERD = (92, 166, 144), VERD_D = (44, 88, 98);
        public static readonly Col DARK = (50, 44, 74), FADED = (104, 98, 136), WARN = (255, 90, 90);

        /// <summary>Light and dark colour of every arrow and fruit.</summary>
        public static readonly Dictionary<string, (Col light, Col dark)> A_COL = new Dictionary<string, (Col, Col)>
        {
            ["white"] = ((244, 244, 252), (150, 156, 190)), ["yellow"] = ((255, 220, 72), (190, 118, 30)),
            ["blue"] = ((88, 164, 255), (40, 74, 190)), ["curved"] = ((240, 126, 226), (138, 52, 156)),
            ["green"] = ((128, 236, 120), (34, 124, 74)), ["slider"] = ((70, 236, 255), (20, 120, 170)),
            ["double"] = ((255, 150, 160), (190, 60, 84)), ["stepper"] = ((176, 250, 214), (24, 128, 112)),
            ["uturn"] = ((255, 150, 60), (120, 50, 150)),
            ["apple"] = ((236, 84, 84), (120, 150, 80)), ["scotch"] = ((240, 170, 70), (170, 96, 40)),
            ["cone"] = ((255, 190, 214), (196, 140, 84)), ["golden"] = ((255, 226, 96), (214, 150, 40)),
        };
        public static readonly Col[] P_COL = { AMBER, (120, 200, 255) };      // duet player colours

        // ------------------------------------------------------------- maths
        public static double Mod(double a, double b) { double r = a % b; return r != 0 && (r < 0) != (b < 0) ? r + b : r; }
        public static int Mod(int a, int b) { int r = a % b; return r != 0 && (r < 0) != (b < 0) ? r + b : r; }
        public static int Fdiv(int a, int b) => (int)Floor(a / (double)b);
        public static int B(bool v) => v ? 1 : 0;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Clamp01(double t) => Max(0, Min(1, t));
        public static double Ang8(double d) => d * PI / 4;
        /// <summary>The shortest way round from one angle to another.</summary>
        public static double AngleTo(double to, double from) => Mod(to - from + PI, 2 * PI) - PI;
        public static V Polar(double cx, double cy, double ang, double r) => new V(cx + Cos(ang) * r, cy + Sin(ang) * r);
        public static Col Mix(Col a, Col b, double t)
        {
            t = Clamp01(t);
            return new Col((int)Lerp(a.r, b.r, t), (int)Lerp(a.g, b.g, t), (int)Lerp(a.b, b.b, t));
        }
        public static Col Scale(Col c, double k) => new Col((int)(c.r * k), (int)(c.g * k), (int)(c.b * k));
        public static IEnumerable<(int, T)> Each<T>(IEnumerable<T> items) { int i = 0; foreach (var v in items) yield return (i++, v); }

        // -------------------------------------------------------------- text
        public static int TextW(string s, int k = 1) => s.Length * 6 * k - k;

        /// <summary>Pixel text. align: l, c or r. No colour means cream.</summary>
        public static void Text(Surf dst, string s, double x, double y, Col? col = null, int k = 1, char align = 'l', bool shadow = true)
        {
            s = s.ToUpperInvariant();
            if (align == 'c') x -= Fdiv(TextW(s, k), 2);
            else if (align == 'r') x -= TextW(s, k);
            if (shadow)                                  // an outline all the way round reads on any picture
            {
                foreach (var (dx, dy) in ROUND) Letters(dst, s, (int)x + dx, (int)y + dy, INK, k);
                if (k > 1) Letters(dst, s, (int)(x + k), (int)(y + k), INK, k);
            }
            Letters(dst, s, (int)x, (int)y, col ?? CREAM, k);
        }

        static readonly (int, int)[] ROUND = { (-1, 0), (1, 0), (0, -1), (0, 1), (1, 1) };

        static void Letters(Surf dst, string s, int x, int y, Col c, int k, Col? top = null)
        {
            foreach (char ch in s)
            {
                if (Words.FONT.TryGetValue(ch, out var rows))
                    for (int r = 0; r < 7; r++)
                        for (int i = 0; i < 5; i++)
                            if ((rows[r] >> (4 - i) & 1) != 0) dst.Fill(top != null && r < 3 ? top.Value : c, x + i * k, y + r * k, k, k);
                x += 6 * k;
            }
        }

        /// <summary>Centred text on a dark plate, so it reads on any picture.</summary>
        public static void Label(Surf dst, string s, int x, int y, Col? col = null, int k = 1)
        {
            int w = TextW(s, k);
            dst.Fill(INK, x - w / 2 - 5, y - 3, w + 10, 7 * k + 6);
            Text(dst, s, x, y, col, k, 'c', false);
        }

        public static List<string> Wrap(string s, int n)
        {
            var o = new List<string>();
            string line = "";
            foreach (var w in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length + w.Length + 1 > n && line != "") { o.Add(line); line = w; }
                else line = line == "" ? w : line + " " + w;
            }
            o.Add(line);
            return o;
        }

        // ------------------------------------------------------------- light
        static readonly Dictionary<(int, uint), Surf> glows = new Dictionary<(int, uint), Surf>();

        /// <summary>Stepped additive light, so it still looks like pixel art.</summary>
        public static void Glow(Surf dst, double x, double y, int r, Col col)
        {
            if (!dst.solid) return;                      // light needs a solid background to fall on
            if (!glows.TryGetValue((r, col.Raw), out var g))
            {
                if (glows.Count > 200) glows.Clear();
                g = new Surf(r * 2 + 1, r * 2 + 1);
                for (int i = 0; i < 5; i++) g.Circle(Scale(col, (i + 1) / 5.0), r, r, Max(1, (int)(r * (1 - i / 5.5))));
                glows[(r, col.Raw)] = g;
            }
            dst.Shine(g, (int)x - r, (int)y - r);
        }

        static readonly Dictionary<(int, int, uint), Surf> panels = new Dictionary<(int, int, uint), Surf>();

        /// <summary>A soft rounded card: a bright edge, a violet fill that is lighter at the top, and a shadow.</summary>
        public static void Panel(Surf dst, int x, int y, int w, int h, Col? edge = null)
        {
            Col e = edge ?? CREAM;
            if (!panels.TryGetValue((w, h, e.Raw), out var p))
            {
                if (panels.Count > 80) panels.Clear();
                p = new Surf(w, h + 2, false);
                Round(p, INK, 0, 2, w, h);
                Round(p, Mix(INK, e, 0.92), 0, 0, w, h);
                Round(p, (20, 16, 44), 2, 2, w - 4, h - 4);
                for (int r = 3; r < h - 3; r++)
                    for (int c = 3; c < w - 3; c++)
                        if (r > 4 && r < h - 5 || c > 4 && c < w - 5) p.Set(c, r, Mix((54, 44, 98), (26, 22, 56), r / (double)h));
                p.Fill(Mix((54, 44, 98), (255, 255, 255), 0.2), 6, 3, w - 12, 1);
                panels[(w, h, e.Raw)] = p;
            }
            dst.Blit(p, x, y);
        }

        /// <summary>A filled box with rounded corners.</summary>
        public static void Round(Surf dst, Col c, int x, int y, int w, int h)
        {
            int[] cut = { 4, 2, 1, 1 };
            for (int r = 0; r < h; r++)
            {
                int k = Min(r, h - 1 - r), i = k < 4 && h > 8 ? cut[k] : 0;
                dst.Fill(c, x + i, y + r, w - 2 * i, 1);
            }
        }

        /// <summary>A progress bar that is easy to read.</summary>
        public static void Bar(Surf dst, int x, int y, int w, int h, double part, Col col)
        {
            Round(dst, INK, x - 2, y - 2, w + 4, h + 4);
            dst.Fill((44, 36, 78), x, y, w, h);
            int on = (int)(w * Clamp01(part));
            dst.Fill(col, x, y, on, h);
            dst.Fill(Mix(col, (255, 255, 255), 0.45), x, y, on, Max(1, h / 5));
        }

        /// <summary>Darkens what is behind a menu, so the menu stands out.</summary>
        public static void Shade(Surf dst, double k = 0.5)
        {
            uint keep = (uint)(256 * (1 - k));
            for (int i = 0; i < dst.px.Length; i++)
            {
                uint v = dst.px[i];
                dst.px[i] = 0xFF000000u | ((v >> 16 & 255) * keep >> 8) + 10 << 16 | ((v >> 8 & 255) * keep >> 8) + 4 << 8 | ((v & 255) * keep >> 8) + 6;
            }
        }

        /// <summary>A big golden heading with a dark outline.</summary>
        public static void Heading(Surf dst, string s, int x, int y, int k = 2, Col? col = null)
        {
            s = s.ToUpperInvariant();
            Col c = col ?? AMBER;
            x -= TextW(s, k) / 2;
            for (int dy = -1; dy <= 2; dy++) for (int dx = -1; dx <= 1; dx++) Letters(dst, s, x + dx * (k > 2 ? 2 : 1), y + dy * (k > 2 ? 2 : 1), INK, k);
            Letters(dst, s, x, y, c, k, Mix(c, (255, 255, 255), 0.6));
        }
    }

    /// <summary>Python's random numbers, so every map keeps the exact same arrows as the original.</summary>
    public class PyRandom
    {
        readonly uint[] mt = new uint[624];
        int at = 624;

        public PyRandom(long seed)
        {
            ulong s = (ulong)Abs(seed);
            uint[] key = s >> 32 != 0 ? new[] { (uint)s, (uint)(s >> 32) } : new[] { (uint)s };
            mt[0] = 19650218;
            for (int n = 1; n < 624; n++) mt[n] = 1812433253u * (mt[n - 1] ^ mt[n - 1] >> 30) + (uint)n;
            int i = 1, j = 0;
            for (int k = 624; k > 0; k--)
            {
                mt[i] = (mt[i] ^ (mt[i - 1] ^ mt[i - 1] >> 30) * 1664525u) + key[j] + (uint)j;
                if (++i >= 624) { mt[0] = mt[623]; i = 1; }
                if (++j >= key.Length) j = 0;
            }
            for (int k = 623; k > 0; k--)
            {
                mt[i] = (mt[i] ^ (mt[i - 1] ^ mt[i - 1] >> 30) * 1566083941u) - (uint)i;
                if (++i >= 624) { mt[0] = mt[623]; i = 1; }
            }
            mt[0] = 0x80000000u;
        }

        uint Next()
        {
            if (at >= 624)
            {
                for (int k = 0; k < 624; k++)
                {
                    uint q = (mt[k] & 0x80000000u) | (mt[(k + 1) % 624] & 0x7fffffffu);
                    mt[k] = mt[(k + 397) % 624] ^ q >> 1 ^ ((q & 1) != 0 ? 0x9908b0dfu : 0u);
                }
                at = 0;
            }
            uint y = mt[at++];
            y ^= y >> 11; y ^= y << 7 & 0x9d2c5680u; y ^= y << 15 & 0xefc60000u;
            return y ^ y >> 18;
        }

        public double Value() { uint a = Next() >> 5, b = Next() >> 6; return (a * 67108864.0 + b) / 9007199254740992.0; }

        public int Below(int n)
        {
            int bits = 0;
            while (n >> bits != 0) bits++;
            int r;
            do r = (int)(Next() >> 32 - bits); while (r >= n);
            return r;
        }

        public int Range(int hi) => Below(hi);
        public int Range(int lo, int hi) => lo + Below(hi - lo);
        public double Uniform(double a, double b) => a + (b - a) * Value();
        public T Pick<T>(IReadOnlyList<T> items) => items[Below(items.Count)];
        public void Shuffle<T>(IList<T> x) { for (int i = x.Count - 1; i > 0; i--) { int j = Below(i + 1); (x[i], x[j]) = (x[j], x[i]); } }

        public List<T> Sample<T>(IReadOnlyList<T> from, int k)
        {
            int n = from.Count, size = 21;
            var o = new List<T>();
            if (k > 5) size += (int)Pow(4, Ceiling(Log(k * 3, 4)));
            if (n <= size)
            {
                var pool = new List<T>(from);
                for (int i = 0; i < k; i++) { int j = Below(n - i); o.Add(pool[j]); pool[j] = pool[n - i - 1]; }
                return o;
            }
            var seen = new HashSet<int>();
            for (int i = 0; i < k; i++) { int j = Below(n); while (!seen.Add(j)) j = Below(n); o.Add(from[j]); }
            return o;
        }

        public T Weighted<T>(IReadOnlyList<T> items, Func<T, int> weight)
        {
            int total = 0;
            foreach (var v in items) total += weight(v);
            double x = Value() * total;
            int sum = 0;
            for (int i = 0; i < items.Count - 1; i++) { sum += weight(items[i]); if (x < sum) return items[i]; }
            return items[items.Count - 1];
        }
    }
}
