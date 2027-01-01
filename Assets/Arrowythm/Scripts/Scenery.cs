// The tools the pictures are painted with, and the dusk sky behind the menus.
using System.Collections.Generic;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    /// <summary>Paints a map's picture with plain pixels.</summary>
    public class Brush
    {
        readonly Surf s;
        public Brush(Surf s) { this.s = s; }

        /// <summary>A dithered blend of three colours, down to a height.</summary>
        public void Sky(Col top, Col mid, Col low, int to)
        {
            for (int y = 0; y < to; y++)
            {
                double v = y / (double)to * 8;
                for (int x = 0; x < W; x++)
                {
                    int i = (int)v + ((v - (int)v) * 16 > Scenery.BAYER[y % 4][x % 4] ? 1 : 0);
                    s.Set(x, y, i < 4 ? Mix(top, mid, i / 4.0) : Mix(mid, low, (i - 4) / 4.0));
                }
            }
        }

        public void R(Col c, double x, double y, double w, double h) => s.Fill(c, x, y, w, h);
        public void P(Col c, PL pts) => s.Poly(c, pts);
        public void L(Col c, int w, PL pts) => s.Lines(c, pts, w);
        public void O(Col c, double x, double y, double r, int w = 0) => s.Circle(c, (int)x, (int)y, (int)r, w);
        public void G(double x, double y, double r, Col c) => Glow(s, x, y, (int)r, c);

        /// <summary>A see-through shape: only k pixels in 16 are painted. No dents allowed.</summary>
        public void D(Col c, int k, PL pts)
        {
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var (_, y) in pts) { lo = Min(lo, Round(y)); hi = Max(hi, Round(y)); }
            for (int y = (int)Max(0, lo); y < Min(H, hi); y++)
            {
                double le = double.MaxValue, ri = double.MinValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    var (x0, y0) = pts[(i + pts.Count - 1) % pts.Count];
                    var (x1, y1) = pts[i];
                    if (Min(y0, y1) > y || y >= Max(y0, y1)) continue;
                    double x = x0 + (y - y0) * (x1 - x0) / (y1 - y0);
                    le = Min(le, x); ri = Max(ri, x);
                }
                if (le >= ri) continue;
                for (int x = Max(0, (int)le); x < Min(W, (int)ri + 1); x++) if (Scenery.BAYER[y % 4][x % 4] < k) s.Set(x, y, c);
            }
        }
    }

    public static class Scenery
    {
        public static readonly int[][] BAYER = { new[] { 0, 8, 2, 10 }, new[] { 12, 4, 14, 6 }, new[] { 3, 11, 1, 9 }, new[] { 15, 7, 13, 5 } };

        /// <summary>Top, middle and low colour behind a screen. 0 to 8 are for the menus; 8 + n belongs to map n.</summary>
        public static Col[] Colours(int idx) => idx >= Backdrops.FIRST ? Backdrops.Colours(idx) : idx > Rules.MAP_SKY ? Pictures.All[Pictures.Of(idx - Rules.MAP_SKY)].colours : Words.SKIES[idx];

        /// <summary>The picture of a map, or for the menus: dusk over the rooftops of the town.</summary>
        public static Surf MakeSky(int idx)
        {
            if (idx >= Backdrops.FIRST) return Backdrops.Make(idx);
            var s = new Surf(W, H);
            if (idx > Rules.MAP_SKY) { Pictures.All[Pictures.Of(idx - Rules.MAP_SKY)].paint(new Brush(s), new PyRandom(7)); return s; }
            var rnd = new PyRandom(idx * 7 + 3);
            Col top = Words.SKIES[idx][0], mid = Words.SKIES[idx][1], low = Words.SKIES[idx][2];
            const int steps = 9;
            var ramp = new Col[steps + 1];
            for (int i = 0; i <= steps; i++) ramp[i] = Mix(i < 5 ? Mix(top, mid, i / 5.0) : Mix(mid, low, (i - 5) / 4.0), INK, 0.38);
            for (int y = 0; y < H; y++)
            {
                double v = Pow(y / 232.0, 1.35) * (steps - 1);
                for (int x = 0; x < W; x++)
                {
                    int i = Min(steps - 1, (int)v);
                    s.Set(x, y, ramp[Min(steps, i + ((v - i) * 16 > BAYER[y % 4][x % 4] ? 1 : 0))]);
                }
            }
            for (int i = 0; i < 90; i++)
            {
                int x = rnd.Range(W), y = rnd.Range(130);
                s.Set(x, y, Mix(top, CREAM, rnd.Uniform(0.3, 0.8)));
            }
            Glow(s, 398, 52, 44, Mix(INK, low, 0.25));
            s.Circle(Mix(CREAM, low, 0.25), 398, 52, 17);
            s.Circle(Mix(CREAM, low, 0.45), 393, 48, 4);
            s.Circle(Mix(CREAM, low, 0.45), 404, 57, 3);
            for (int layer = 0; layer < 3; layer++)
            {
                Col col = Mix(Mix(mid, low, 0.15 + layer * 0.2), INK, 0.30);
                for (int i = 0; i < 4; i++)
                {
                    int x = rnd.Range(-40, W), y = 78 + layer * 34 + rnd.Range(16), w = rnd.Range(50, 120);
                    for (int k = 0; k < 4; k++) s.Fill(col, x + k * w / 9, y - k * 3, w - k * w / 4, 3);
                }
            }
            for (int layer = 0; layer < 2; layer++)
            {
                Col col = Mix(mid, INK, layer == 0 ? 0.55 : 0.75);
                for (int x = -10; x < W;)
                {
                    int w = rnd.Range(26, 54), h = rnd.Range(6, 34), y = (layer == 0 ? 206 : 226) - h;
                    s.Fill(col, x, y, w, H - y);
                    s.Poly(col, new PL { { x - 3, y }, { x + w / 2, y - rnd.Range(8, 18) }, { x + w + 2, y } });
                    if (rnd.Value() < 0.6) s.Fill(col, x + w - 10, y - 13, 5, 14);
                    for (int wy = y + 6; wy < H - 8; wy += 11)
                        for (int wx = x + 5; wx < x + w - 6; wx += 9)
                            if (rnd.Value() < 0.2) s.Fill(Mix(AMBER, col, layer == 1 ? 0.25 : 0.5), wx, wy, 3, 4);
                    x += w + rnd.Range(-2, 5);
                }
            }
            s.Fill(Mix(mid, INK, 0.86), 0, 250, W, 20);
            for (int x = 0; x < W; x += 12) s.Fill(Mix(mid, INK, 0.7), x, 250, 10, 1);
            return s;
        }
    }
}
