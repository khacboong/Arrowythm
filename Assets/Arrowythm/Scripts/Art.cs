// The hero, the shield, the arrows, the fruit, and the tools the foes are drawn with.
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    /// <summary>Small helper so each foe is drawn relative to its own centre.</summary>
    public class Pen
    {
        public readonly Surf d;
        public readonly double x, y, t, beat, aim;
        public readonly int form;
        public Pen(Surf d, double x, double y, double t, double beat, double aim, int form)
        {
            this.d = d; this.x = x; this.y = y; this.t = t; this.beat = beat; this.aim = aim; this.form = form;
        }

        public void Poly(Col col, bool edge, PL pts)
        {
            var q = new PL();
            foreach (var (a, b) in pts) q.Add(x + a, y + b);
            if (edge)
            {
                double mx = q.Average(v => v.x), my = q.Average(v => v.y);
                var o = new PL();
                foreach (var (a, b) in q) o.Add(a + Sign(a - mx), b + Sign(b - my));
                d.Poly(INK, o);
            }
            d.Poly(col, q);
        }

        public void Disc(Col col, double a, double b, double rad, bool edge = true)
        {
            int cx = (int)Round(x + a), cy = (int)Round(y + b);
            if (edge) d.Circle(INK, cx, cy, (int)rad + 1);
            d.Circle(col, cx, cy, (int)rad);
        }

        public void Box(Col col, double a, double b, double w, double h) => d.Fill(col, Round(x + a), Round(y + b), (int)w, (int)h);

        public void Line(Col col, int w, PL pts)
        {
            var q = new PL();
            foreach (var (a, b) in pts) q.Add(Round(x + a), Round(y + b));
            d.Lines(col, q, w);
        }

        public void Glow(double a, double b, double rad, Col col) => Px.Glow(d, x + a, y + b, (int)rad, col);

        /// <summary>Eyes that look where the next arrow comes from, and blink.</summary>
        public void Eyes(double a, double b, double gap, Col? white = null, Col? dark = null, int size = 5, bool angry = false)
        {
            Col col = white ?? CREAM, pupil = dark ?? INK;
            foreach (int s in new[] { -1, 1 })
            {
                double ex = a + s * gap;
                if (Mod(t, 3.7) < 0.12) { Box(pupil, ex - size / 2, b, size, 1); continue; }
                Box(col, ex - size / 2, b - size / 2, size, size);
                Box(pupil, ex - 1 + Cos(aim) * 1.4, b - 1 + Sin(aim) * 1.4, 2, 2);
                if (angry) Poly(INK, false, new PL { { ex - s * 4, b - size / 2 + 1 }, { ex + s * 4, b - size / 2 - 3 }, { ex - s * 4, b - size / 2 - 3 } });
            }
        }
    }

    public static class Art
    {
        static readonly string[][] FLAME =
        {
            new[] { "....y....", "...yy....", "...yyo...", "..yyyoo..", ".oywwyo..", ".oywwwyo.", "oywwwwwyo", "oykwwwkyo", "oykwwwkyo", "oywwwwwyo", ".oywwwyo.", "..ooooo.." },
            new[] { ".....y...", "....yy...", "...oyy...", "..ooyyy..", "..oywwyo.", ".oywwwyo.", "oywwwwwyo", "oykwwwkyo", "oykwwwkyo", "oywwwwwyo", ".oywwwyo.", "..ooooo.." },
        };
        static readonly string[] LANTERN =
        {
            ".......dd.......", "......d..d......", ".......dd.......", ".....cccccc.....", "...cchhhhhhcc...", "..cccccccccccc..",
            "..d..........d..", "..d..........d..", "..c..........d..", "..c..........d..", "..c..........d..", "..c..........d..",
            "..c..........d..", "..c..........d..", "..d..........d..", "..d..........d..", "..d..........d..", "..cccccccccccc..",
            ".cchhhhhhhhhccd.", ".dddddddddddddd.",
        };
        public static readonly Surf lantern;
        static readonly Dictionary<string, Surf> skies = new Dictionary<string, Surf>();

        static Art()
        {
            lantern = Sprite(LANTERN, new Dictionary<char, Col> { ['c'] = COPPER, ['d'] = COPPER_D, ['h'] = (246, 180, 116) });
        }

        /// <summary>The look and colour the player picked on the Change Icon screen.</summary>
        public static int Look, Tint;
        static readonly Dictionary<(int look, int tint, int hue, int mood, int frame), Surf> flames = new Dictionary<(int, int, int, int, int), Surf>();
        static readonly Dictionary<string, Surf> hats = new Dictionary<string, Surf>();

        /// <summary>One frame of a flame. mood: 0 normal, 1 blinking, 2 hurt.</summary>
        public static Surf Flame(double t, int mood = 0, int look = -1, int tint = -1)
        {
            if (look < 0) look = Look;
            if (tint < 0) tint = Tint;
            var c = Icons.TINTS[tint];
            int hue = c.moving ? (int)(t * 8) % 24 : 0, frame = (int)(t * 6) % 2;
            if (flames.TryGetValue((look, tint, hue, mood, frame), out var s)) return s;
            var (hot, edge, core) = c.At(hue);
            var pal = mood == 2 ? new Dictionary<char, Col> { ['y'] = (255, 120, 90), ['o'] = (180, 40, 60), ['w'] = (255, 200, 180), ['k'] = (74, 28, 48) }
                : new Dictionary<char, Col> { ['y'] = hot, ['o'] = edge, ['w'] = core, ['k'] = c.dark ? (255, 60, 80) : (74, 28, 48) };
            var rows = FLAME[frame].ToArray();
            foreach (var (row, text) in Icons.LOOKS[look].face)      // letters replace the plain face, dots leave it alone
                rows[row] = new string(rows[row].Select((ch, i) => text[i] == '.' ? ch : text[i]).ToArray());
            if (mood == 1) rows[7] = rows[7].Replace('k', 'w');
            return flames[(look, tint, hue, mood, frame)] = Sprite(rows, pal);
        }

        /// <summary>What the lantern wears.</summary>
        static void Hat(Surf dst, int x, int y, int look)
        {
            var l = Icons.LOOKS[look];
            if (l.hat == null) return;
            if (!hats.TryGetValue(l.name, out var h)) hats[l.name] = h = Sprite(l.hat, Icons.CLOTH);
            dst.Blit(h, x - h.w / 2, y - 7 - h.h + l.drop);
        }

        /// <summary>A lantern on its own, k times as big.</summary>
        public static void Icon(Surf dst, int x, int y, int k, double t, int look = -1, int tint = -1, bool lit = true)
        {
            var s = new Surf(32, 40, false);
            if (lit) s.Blit(Flame(t, Mod(t, 3.2) < 0.12 ? 1 : 0, look, tint), 12, 19);
            s.Blit(lantern, 8, 12);
            Hat(s, 16, 24, look < 0 ? Look : look);
            dst.Zoom(s, x - 16 * k, y - 23 * k, k);
        }

        static Surf Sprite(string[] rows, Dictionary<char, Col> pal)
        {
            var s = new Surf(rows.Max(r => r.Length), rows.Length, false);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (pal.TryGetValue(rows[y][x], out var c)) s.Set(x, y, c);
            return s;
        }

        public static Surf Sky(int i)
        {
            string key = i >= Backdrops.FIRST ? "level" + i : i > Rules.MAP_SKY ? Pictures.Of(i - Rules.MAP_SKY) : "menu" + i;      // maps with the same song share one picture
            if (i >= Backdrops.FIRST && !skies.ContainsKey(key) && skies.Keys.Count(k => k.StartsWith("level")) > 40) foreach (var old in skies.Keys.Where(k => k.StartsWith("level")).ToList()) skies.Remove(old);
            if (!skies.TryGetValue(key, out var s)) skies[key] = s = Scenery.MakeSky(i);
            return s;
        }

        public static void Hero(Surf dst, double x, double y, double t, double sore = 0, bool lit = true)
        {
            if (lit)
            {
                Glow(dst, x, y, 26 + (int)(Sin(t * 5) * 2), (58, 28, 12));
                dst.Blit(Flame(t, sore > 0 ? 2 : Mod(t, 3.2) < 0.12 ? 1 : 0), (int)x - 4, (int)y - 5);
            }
            dst.Blit(lantern, (int)x - 8, (int)y - 12);
            Hat(dst, (int)x, (int)y, Look);
        }

        /// <summary>A curved plate, redrawn at its true angle so it never blurs.</summary>
        public static void Shield(Surf dst, double x, double y, double ang, double flash = 0, double r = R_SHIELD - 3)
        {
            const double half = Arrowythm.Shield.HALF;
            const int n = 8;
            Col edge = Mix(TEAL, (255, 255, 255), flash);
            void Arc(double r0, double r1, double h, Col col)
            {
                var p = new PL();
                for (int i = 0; i <= n; i++) p.Add(Polar(x, y, ang - h + 2 * h * i / n, r1));
                for (int i = 0; i <= n; i++) p.Add(Polar(x, y, ang + h - 2 * h * i / n, r0));
                dst.Poly(col, p);
            }
            Arc(r - 3, r + 3, half + 0.09, INK);
            Arc(r - 1, r + 2, half, Mix(TEAL_D, edge, flash));
            Arc(r + 1, r + 2, half, edge);
            foreach (double d in new[] { -half, 0, half })
            {
                var q = Polar(x, y, ang + d, r);
                dst.Fill(CREAM, Round(q.x), Round(q.y), 2, 2);
            }
        }

        public static void Food(Surf dst, double fx, double fy, string kind)
        {
            int x = (int)Round(fx), y = (int)Round(fy);
            if (kind == "apple" || kind == "golden")
            {
                bool red = kind == "apple";
                Col c = red ? (222, 60, 66) : (250, 200, 60), hi = red ? (255, 160, 150) : (255, 250, 200);
                dst.Circle(INK, x, y + 1, 7);
                dst.Circle(c, x - 2, y + 1, 4);
                dst.Circle(c, x + 2, y + 1, 4);
                dst.Fill(c, x - 3, y, 6, 5);
                dst.Fill(hi, x - 4, y - 1, 2, 2);
                dst.Fill((110, 70, 50), x, y - 6, 1, 4);
                dst.Fill((110, 200, 110), x + 1, y - 6, 3, 2);
            }
            else if (kind == "scotch")
            {
                dst.Circle(INK, x, y, 6);
                foreach (int q in new[] { -1, 1 })
                {
                    dst.Poly(INK, new PL { { x + q * 3, y }, { x + q * 11, y - 5 }, { x + q * 11, y + 5 } });
                    dst.Poly((255, 226, 150), new PL { { x + q * 4, y }, { x + q * 9, y - 3 }, { x + q * 9, y + 3 } });
                }
                dst.Circle((232, 146, 50), x, y, 5);
                dst.Fill((255, 226, 150), x - 2, y - 3, 2, 2);
            }
            else
            {
                dst.Poly(INK, new PL { { x - 6, y - 1 }, { x + 6, y - 1 }, { x, y + 11 } });
                dst.Poly((214, 156, 92), new PL { { x - 4, y }, { x + 4, y }, { x, y + 8 } });
                dst.Circle(INK, x, y - 3, 6);
                dst.Circle((255, 190, 214), x, y - 3, 5);
                dst.Fill((255, 240, 246), x - 2, y - 6, 2, 2);
                dst.Fill((222, 60, 66), x + 1, y - 9, 2, 2);
            }
        }

        static PL Whole(PL p) { var o = new PL(); foreach (var (a, b) in p) o.Add(Round(a), Round(b)); return o; }

        /// <summary>way: 1 if it is turning clockwise, -1 if not. A curved arrow has a picture for each.</summary>
        public static void DrawArrow(Surf dst, double x, double y, double ang, string kind, double k = 1, int way = 1)
        {
            var (light, dark) = A_COL[kind];
            double ca = Cos(ang), sa = Sin(ang);
            if (Rules.FOOD.ContainsKey(kind))            // a fruit on a stick with feathers
            {
                foreach (var (w, c) in new (int, Col)[] { (5, INK), (2, dark) }) dst.Line(c, (int)(x - ca * 20 * k), (int)(y - sa * 20 * k), (int)x, (int)y, w);
                foreach (int q in new[] { -1, 1 })
                    dst.Line(light, (int)(x - ca * 17), (int)(y - sa * 17), (int)(x - ca * 21 - sa * q * 4), (int)(y - sa * 21 + ca * q * 4));
                Food(dst, x - ca * 4, y - sa * 4, kind);
                return;
            }
            V P(double u, double v) => new V(x + (u * ca - v * sa) * k, y + (u * sa + v * ca) * k);
            double bend = kind == "curved" ? 3.4 * way : 0;
            var shaft = new PL { P(-15, bend * 1.6), P(-8, 0), P(-3, -bend * 0.3) };
            if (kind == "slider") shaft = new PL { P(-9, 0), P(-3, 0) };
            shaft = Whole(shaft);
            dst.Poly(INK, new PL { P(3, 0), P(-9, -7), P(-7, 0), P(-9, 7) });
            dst.Lines(INK, shaft, 5);
            dst.Lines(dark, shaft, 2);
            dst.Poly(light, new PL { P(1, 0), P(-7, -5), P(-5, 0), P(-7, 5) });
            if (kind == "blue") dst.Poly(INK, new PL { P(-2, 0), P(-5, -2), P(-4, 0), P(-5, 2) });      // hollow head
            Mark(dst, kind, P, k, light, dark);
            if (kind != "slider") foreach (int s in new[] { -1, 1 })      // feathers
            {
                V a = P(-15, bend * 1.6), b = P(-18, s * 4 + bend * 1.6);
                dst.Line(light, (int)a.x, (int)a.y, (int)b.x, (int)b.y);
            }
            if (kind == "yellow")                        // a hook on the side it swings towards
            {
                var pts = Whole(new PL { P(-9, -3), P(-10, -7), P(-4, -11) });
                dst.Lines(INK, pts, 4);
                dst.Lines(light, pts, 2);
            }
        }

        /// <summary>The small sign that tells the rarer arrows apart, even without their colour.</summary>
        static void Mark(Surf dst, string kind, System.Func<double, double, V> P, double k, Col light, Col dark)
        {
            void Hook(int q)
            {
                var pts = Whole(new PL { P(-9, q * 3), P(-10, q * 7), P(-4, q * 11) });
                dst.Lines(INK, pts, 4);
                dst.Lines(light, pts, 2);
            }
            void Ball(double u, double r, Col c) { var a = P(u, 0); dst.Circle(INK, (int)Round(a.x), (int)Round(a.y), (int)(r * k) + 1); dst.Circle(c, (int)Round(a.x), (int)Round(a.y), (int)(r * k)); }
            void Dot(double u, double v, int size) { var a = P(u, v); dst.Fill(INK, Round(a.x) - size / 2, Round(a.y) - size / 2, size, size); }
            switch (kind)
            {
                case "uturn": Hook(-1); Hook(1); break;
                case "double":
                    dst.Poly(INK, new PL { P(-6, 0), P(-17, -7), P(-15, 0), P(-17, 7) });
                    dst.Poly(light, new PL { P(-8, 0), P(-15, -5), P(-13, 0), P(-15, 5) });
                    break;
                case "slider": Ball(-12, 5, dark); Ball(-12, 2, light); break;
                case "stepper": Dot(-8, 0, 3); Dot(-13, 0, 3); break;
            }
        }

        public static void Roof(Surf dst, double x, double y)
        {
            dst.Poly((22, 18, 40), new PL { { x - 62, 270 }, { x, y + 58 }, { x + 62, 270 } });
            for (int i = 1; i < 9; i++)
            {
                double yy = y + 58 + i * 9;
                int half = (int)((yy - y - 58) * 62 / Max(1, 270 - y - 58));
                for (int xx = -half + i % 2 * 5; xx < half - 3; xx += 11) dst.Fill((44, 34, 64), x + xx, yy, 7, 1);
            }
        }

        /// <summary>The first foe: a haunted copper weathervane wrapped in wind.</summary>
        public static void Vane(Surf dst, double x, double y, double t, double beat = 0, double aim = 0, bool roof = true)
        {
            if (roof)
            {
                Roof(dst, x, y);
                dst.Fill(COPPER_D, x - 1, y + 20, 3, 44);
                dst.Fill(COPPER, x - 1, y + 20, 1, 44);
                dst.Fill(COPPER, x - 4, y + 54, 9, 3);
            }
            y += Sin(t * 2.2) * 3 - beat * 3;
            // halo: a compass rose that swings to face the next shot
            Glow(dst, x, y - 6, 40, (20, 36, 40));
            for (int i = 0; i < 8; i++)
            {
                double a = aim + i * PI / 4, w = i % 2 == 0 ? 0.17 : 0.13;
                bool big = i % 2 == 0;
                V tip = Polar(x, y - 6, a, (big ? 31 : 19) + beat * 4), l = Polar(x, y - 6, a - w * 2, 12), r = Polar(x, y - 6, a + w * 2, 12);
                dst.Poly(i == 0 ? AMBER : COPPER, new PL { { x, y - 6 }, l, tip });
                dst.Poly(i == 0 ? COPPER : COPPER_D, new PL { { x, y - 6 }, r, tip });
                if (big) dst.Fill(i == 0 ? CREAM : COPPER, (int)tip.x - 1, (int)tip.y - 1, 3, 3);
            }
            // cloak of wind
            for (int layer = 0; layer < 2; layer++)
            {
                var pts = new PL { { x - 9 + layer * 3, y - 2 } };
                int hw = 19 - layer * 5;
                for (int i = 0; i < 9; i++)
                {
                    double f = i / 8.0 * 2 - 1, sway = Sin(t * 4 + i * 0.9 + layer) * 3;
                    pts.Add(x + f * hw + sway, y + 34 - layer * 6 + (i % 2 == 1 ? 6 : 0) + Sin(t * 5 + i) * 2);
                }
                pts.Add(x + 9 - layer * 3, y - 2);
                dst.Poly(layer == 0 ? VERD_D : VERD, pts);
            }
            // face: a smooth copper mask with one shutter over each lamp eye
            dst.Circle(INK, (int)x, (int)y - 7, 14);
            dst.Circle(COPPER_D, (int)x, (int)y - 7, 13);
            dst.Circle(COPPER, (int)x - 1, (int)y - 8, 11);
            dst.Circle((232, 158, 104), (int)x - 4, (int)y - 12, 4);
            dst.Poly(VERD, new PL { { x - 12, y - 5 }, { x, y + 1 }, { x + 12, y - 5 }, { x + 8, y + 4 }, { x, y + 13 }, { x - 8, y + 4 } });
            dst.Poly(VERD_D, new PL { { x, y + 1 }, { x + 12, y - 5 }, { x + 8, y + 4 }, { x, y + 13 } });
            foreach (int s in new[] { -1, 1 })
            {
                double ex = x + s * 5;
                if (Mod(t, 4.1) < 0.12) { dst.Fill(INK, (int)ex - 3, (int)y - 8, 6, 1); continue; }
                dst.Poly(INK, new PL { { ex - 4, y - 9 }, { ex + 4, y - 9 }, { ex, y - 3 } });
                dst.Fill((255, 244, 180), (int)(ex + Cos(aim)) - 1, (int)(y - 8 + Max(0, Sin(aim))), 3, 3);
            }
        }

        static readonly int[] GROUNDED = { 3, 8, 9, 12, 17, 43, 48, 49 };      // these do not bob
        static Surf mini;                                // small canvas for foes drawn at half size

        public static void Foe(Surf dst, int n, double x, double y, double t, double beat = 0, double aim = 0, bool roof = true, int form = 1)
        {
            if (FoeArt.All[n] == null) { Vane(dst, x, y, t, beat, aim, roof); return; }
            if (roof) Roof(dst, x, y);
            double bob = GROUNDED.Contains(n) ? 0 : Sin(t * 2.2) * 2.5 - beat * 2;
            FoeArt.All[n](new Pen(dst, x, y + bob, t, beat, aim, form));
        }

        /// <summary>Half size, for the narrow gap between two arenas.</summary>
        public static void FoeSmall(Surf dst, int n, double x, double y, double t, double beat, double aim, int form)
        {
            mini ??= new Surf(136, 136, false);
            mini.Clear();
            Foe(mini, n, 68, 70, t, beat, aim, false, form);
            dst.Blit(mini.Half(), (int)x - 34, (int)y - 35);
        }
    }
}
