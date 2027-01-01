// Twenty more pictures for the levels players make, and the list they choose from.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    /// <summary>Everything a level can have behind it. Levels store the place in this list, so only ever add to the end.</summary>
    public static class Backdrops
    {
        static Col C(int r, int g, int b) => new Col(r, g, b);
        static (string, Action<Brush, PyRandom>, Col[]) Map(string name, string key) => (name, Pictures.All[key].paint, Pictures.All[key].colours);

        public static readonly (string name, Action<Brush, PyRandom> paint, Col[] colours)[] ALL =
        {
            Map("NEON CITY", "glamour"), Map("BELL TOWER", "hopes"), Map("STORMY SEA", "hero"), Map("MIDNIGHT FAIR", "megalo"), Map("EMPTY STREET", "asgore"),
            Map("THEATRE", "10"), Map("BELFRY", "20"), Map("SHIP'S DECK", "30"), Map("CIRCUS TENT", "40"), Map("BROKEN BRIDGE", "50"),
            ("DEEP FOREST", Forest, new Col[] { (10, 34, 26), (74, 140, 84), (190, 230, 120) }),
            ("CRYSTAL CAVE", Cave, new Col[] { (18, 16, 48), (110, 110, 220), (150, 230, 255) }),
            ("PYRAMIDS", Desert, new Col[] { (58, 28, 30), (214, 140, 80), (255, 220, 150) }),
            ("CORAL REEF", Reef, new Col[] { (6, 32, 58), (60, 150, 180), (160, 240, 240) }),
            ("VOLCANO", Volcano, new Col[] { (38, 10, 14), (200, 76, 40), (255, 170, 60) }),
            ("OUTER SPACE", Space, new Col[] { (10, 8, 32), (110, 86, 190), (220, 200, 255) }),
            ("SNOWY PEAKS", Peaks, new Col[] { (22, 38, 66), (130, 170, 210), (240, 250, 255) }),
            ("NORTHERN LIGHTS", Aurora, new Col[] { (8, 24, 42), (70, 180, 150), (150, 255, 200) }),
            ("CHERRY SHRINE", Shrine, new Col[] { (54, 20, 48), (220, 110, 140), (255, 190, 210) }),
            ("HAUNTED HOUSE", Haunted, new Col[] { (22, 14, 36), (120, 100, 150), (200, 230, 120) }),
            ("CLOCKWORK", Clockwork, new Col[] { (40, 24, 18), (180, 126, 60), (255, 210, 120) }),
            ("GREAT LIBRARY", Library, new Col[] { (40, 20, 20), (170, 104, 62), (255, 214, 140) }),
            ("SUBWAY", Subway, new Col[] { (20, 28, 34), (110, 150, 150), (230, 240, 200) }),
            ("SKY ISLANDS", Islands, new Col[] { (34, 70, 120), (150, 200, 230), (255, 255, 255) }),
            ("NEON GRID", Grid, new Col[] { (26, 6, 48), (230, 60, 180), (90, 240, 255) }),
            ("LIGHTHOUSE", Lighthouse, new Col[] { (14, 22, 50), (110, 130, 180), (255, 236, 160) }),
            ("CASTLE HALL", Castle, new Col[] { (32, 22, 40), (150, 110, 130), (255, 200, 110) }),
            ("MUSHROOM GROVE", Mushrooms, new Col[] { (20, 14, 46), (90, 170, 190), (130, 255, 220) }),
            ("WINDMILLS", Windmills, new Col[] { (64, 32, 58), (230, 140, 90), (255, 230, 150) }),
            ("COMPUTER CORE", Computer, new Col[] { (4, 28, 24), (40, 170, 120), (140, 255, 190) }),
        };

        /// <summary>Colours for backgrounds and rings. The first means "leave it as it is".</summary>
        public static readonly (string name, Col col)[] PAINTS =
        {
            ("NONE", (200, 200, 210)), ("RED", (255, 70, 70)), ("ORANGE", (255, 150, 60)), ("YELLOW", (255, 224, 80)), ("GREEN", (100, 224, 90)), ("MINT", (90, 240, 190)), ("SKY", (90, 190, 255)),
            ("BLUE", (80, 110, 255)), ("PURPLE", (160, 90, 255)), ("PINK", (255, 100, 200)), ("ROSE", (255, 160, 170)), ("GOLD", (230, 176, 90)), ("GREY", (180, 180, 190)),
        };
        public static readonly string[] LIGHTS = { "NORMAL", "BRIGHT", "DARK", "VERY DARK" };

        // a background with its settings, as one number for Backdrop: 1000 + picture + 100 * colour + 10000 * light
        public const int FIRST = 1000;
        public static int Index(int picture, int paint, int light) => FIRST + picture + 100 * paint + 10000 * light;
        static (int picture, int paint, int light) Parts(int idx) { idx -= FIRST; return (Mod(idx % 100, ALL.Length), idx / 100 % 100, idx / 10000); }

        static Col Tint(Col c, int paint)
        {
            if (paint <= 0 || paint >= PAINTS.Length) return c;
            double bright = (c.r * 0.35 + c.g * 0.5 + c.b * 0.15) / 255 * 1.25;
            Col p = PAINTS[paint].col;
            return Mix(c, new Col(Min(255, (int)(p.r * bright)), Min(255, (int)(p.g * bright)), Min(255, (int)(p.b * bright))), 0.8);
        }
        static Col Light(Col c, int light) => light == 0 ? c : light == 1 ? new Col(Min(255, (int)(c.r * 1.35)), Min(255, (int)(c.g * 1.35)), Min(255, (int)(c.b * 1.35))) : Mix(c, INK, light == 2 ? 0.4 : 0.68);

        public static Col[] Colours(int idx) { var (p, paint, _) = Parts(idx); return ALL[p].colours.Select(c => Tint(c, paint)).ToArray(); }

        // small pictures of the backgrounds, for lists; at most one is painted on each frame
        static readonly Dictionary<(int, int, int), Surf> small = new Dictionary<(int, int, int), Surf>();
        static int budget = 1;
        public static void NewFrame() => budget = 1;
        public static Surf Small(int idx, int w, int h)
        {
            if (small.TryGetValue((idx, w, h), out var p)) return p;
            if (budget-- <= 0) return null;
            if (small.Count > 150) small.Clear();
            var big = Make(idx);
            p = new Surf(w, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                // the average of the patch behind each point
                int x0 = x * W / w, x1 = Max(x0 + 1, (x + 1) * W / w), y0 = y * H / h, y1 = Max(y0 + 1, (y + 1) * H / h), n = (x1 - x0) * (y1 - y0); uint r = 0, g = 0, b = 0;
                for (int yy = y0; yy < y1; yy++) for (int xx = x0; xx < x1; xx++) { uint v = big.px[yy * W + xx]; r += v & 255; g += v >> 8 & 255; b += v >> 16 & 255; }
                p.px[y * w + x] = new Col((int)(r / n), (int)(g / n), (int)(b / n)).Raw;
            }
            return small[(idx, w, h)] = p;
        }

        public static Surf Make(int idx)
        {
            var (p, paint, light) = Parts(idx);
            var s = new Surf(W, H);
            ALL[p].paint(new Brush(s), new PyRandom(7));
            if (paint == 0 && light == 0) return s;
            var seen = new Dictionary<uint, uint>();
            for (int i = 0; i < s.px.Length; i++)
            {
                uint v = s.px[i];
                if (!seen.TryGetValue(v, out var to)) seen[v] = to = Light(Tint(new Col((int)(v & 255), (int)(v >> 8 & 255), (int)(v >> 16 & 255)), paint), light).Raw;
                s.px[i] = to;
            }
            return s;
        }

        // ------------------------------------------------------------ pictures
        // the arena covers the middle, so whatever makes a place special stands at the sides

        static void Forest(Brush q, PyRandom rnd)
        {
            q.Sky(C(10, 30, 34), C(24, 74, 58), C(120, 168, 96), 270);
            foreach (var (a, b) in new[] { (60, 130), (190, 250), (330, 420) }) q.D(C(170, 210, 130), 3, new PL { { a, 0 }, { a + 34, 0 }, { b + 70, 270 }, { b, 270 } });
            for (int layer = 0; layer < 3; layer++)
            {
                Col bark = Mix(C(60, 104, 76), C(10, 22, 20), layer / 2.0);
                for (int i = 0; i < 11 - layer * 3; i++)
                {
                    int w = 7 + layer * 8 + rnd.Range(6), x = rnd.Range(-10, 490);
                    if (layer == 2) x = new[] { 14, 78, 392, 450, 128 }[i];
                    q.P(bark, new PL { { x, 0 }, { x + w, 0 }, { x + w + 1, 220 }, { x + w * 1.8, 262 }, { x - w * 0.8, 262 }, { x - 1, 220 } });
                    if (layer < 2) continue;
                    q.R(C(26, 46, 34), x + 2, 0, 3, 240);
                    q.L(bark, 5, new PL { { x + w / 2, 70 + i * 12 }, { x + (i % 2 == 0 ? 46 : -34), 34 + i * 12 } });
                    q.O(C(6, 12, 12), x + w / 2, 128 + i * 9, 5); q.O(C(38, 60, 40), x + w / 2, 128 + i * 9, 6, 1);
                }
            }
            for (int i = 0; i < 60; i++) q.O(Mix(C(16, 50, 34), C(34, 92, 48), rnd.Value()), rnd.Range(-10, 490), rnd.Range(-14, 26), rnd.Range(8, 22));
            q.P(C(10, 26, 20), new PL { { 0, 250 }, { 120, 240 }, { 240, 248 }, { 380, 238 }, { 480, 250 }, { 480, 270 }, { 0, 270 } });
            for (int i = 0; i < 90; i++) { int x = rnd.Range(480), h = rnd.Range(6, 20); q.L(Mix(C(16, 50, 30), C(60, 124, 54), rnd.Value()), 1, new PL { { x, 262 }, { x + rnd.Range(-5, 6), 258 - h } }); }
            for (int i = 0; i < 26; i++) { int x = rnd.Range(480), y = rnd.Range(90, 240); q.G(x, y, 6, C(40, 52, 14)); q.R(C(236, 255, 150), x, y, 2, 2); }
        }

        static void Cave(Brush q, PyRandom rnd)
        {
            q.Sky(C(8, 8, 26), C(26, 26, 74), C(48, 40, 110), 270);
            for (int i = 0; i < 40; i++) { double x = rnd.Range(480), w = rnd.Range(10, 34), h = rnd.Range(16, 70); q.P(Mix(C(22, 20, 54), C(10, 9, 28), rnd.Value()), new PL { { x - w / 2, 0 }, { x + w / 2, 0 }, { x, h } }); }
            q.D(C(96, 170, 230), 5, new PL { { 0, 226 }, { 480, 226 }, { 480, 262 }, { 0, 262 } });
            void Crystal(double x, double y, double w, double h, double lean, Col c)
            {
                q.G(x + lean, y - h * 0.6, h * 0.7, Mix(INK, c, 0.24));
                q.P(Mix(c, INK, 0.45), new PL { { x - w, y }, { x - w * 0.7 + lean, y - h * 0.8 }, { x + lean, y - h }, { x + lean * 0.4, y } });
                q.P(c, new PL { { x + lean * 0.4, y }, { x + lean, y - h }, { x + w * 0.7 + lean, y - h * 0.76 }, { x + w, y } });
                q.L(Mix(c, CREAM, 0.7), 1, new PL { { x + lean * 0.4, y }, { x + lean, y - h } });
            }
            var tones = new[] { C(120, 220, 255), C(170, 130, 255), C(255, 130, 220), C(120, 255, 210) };
            foreach (var (x, y, w, h, l, c) in new (int, int, int, int, int, int)[] { (26, 246, 13, 120, -12, 0), (62, 250, 16, 150, 8, 1), (98, 254, 10, 74, 18, 2), (136, 258, 8, 44, 8, 0), (344, 258, 8, 48, -8, 3), (384, 254, 12, 92, -16, 2), (420, 250, 17, 160, -4, 0), (458, 246, 13, 104, 12, 1), (4, 258, 10, 60, 10, 3), (478, 258, 9, 58, -10, 3) }) Crystal(x, y, w, h, l, tones[c]);
            foreach (var (x, h, c) in new (int, int, int)[] { (44, 60, 3), (92, 38, 1), (398, 44, 1), (440, 66, 2), (200, 26, 0), (286, 24, 2) }) q.P(Mix(tones[c], INK, 0.3), new PL { { x - 8, 0 }, { x + 8, 0 }, { x + 1, h } });
            q.P(C(8, 7, 22), new PL { { 0, 252 }, { 70, 256 }, { 200, 262 }, { 300, 262 }, { 420, 255 }, { 480, 250 }, { 480, 270 }, { 0, 270 } });
            for (int i = 0; i < 50; i++) q.R(C(190, 230, 255), rnd.Range(480), rnd.Range(200), 1, 1);
        }

        static void Desert(Brush q, PyRandom rnd)
        {
            q.Sky(C(70, 34, 70), C(222, 104, 78), C(255, 206, 122), 216);
            q.G(376, 92, 90, C(80, 48, 20)); q.O(C(255, 240, 190), 376, 92, 30); q.O(C(255, 250, 220), 372, 88, 24);
            q.R(C(232, 162, 92), 0, 214, 480, 40);
            void Pyramid(double x, double y, double h) { q.P(C(236, 164, 92), new PL { { x - h * 1.1, y }, { x, y - h }, { x + h * 0.35, y } }); q.P(C(150, 84, 62), new PL { { x + h * 0.35, y }, { x, y - h }, { x + h * 1.1, y } }); for (int k = 8; k < h; k += 9) q.L(C(206, 134, 78), 1, new PL { { x - k * 1.1, y - h + k }, { x + k * 0.35, y - h + k } }); }
            Pyramid(300, 214, 58); Pyramid(74, 222, 140); Pyramid(186, 220, 74); Pyramid(434, 222, 88);
            q.P(C(232, 162, 92), new PL { { 0, 214 }, { 110, 226 }, { 260, 210 }, { 400, 226 }, { 480, 212 }, { 480, 270 }, { 0, 270 } });
            q.P(C(190, 112, 70), new PL { { 0, 236 }, { 150, 224 }, { 300, 244 }, { 480, 230 }, { 480, 270 }, { 0, 270 } });
            q.P(C(116, 60, 54), new PL { { 0, 252 }, { 200, 256 }, { 350, 244 }, { 480, 254 }, { 480, 270 }, { 0, 270 } });
            for (int i = 0; i < 60; i++) q.R(C(214, 140, 84), rnd.Range(480), rnd.Range(236, 250), rnd.Range(3, 12), 1);
            for (int i = 0; i < 4; i++)                  // a caravan
            {
                int x = 344 + i * 32, y = 236 - i % 2; Col k = C(60, 28, 36);
                q.R(k, x, y - 12, 14, 7); q.P(k, new PL { { x + 3, y - 12 }, { x + 7, y - 18 }, { x + 11, y - 12 } });
                foreach (int l in new[] { 0, 4, 9, 12 }) q.R(k, x + l, y - 6, 2, 10);
                q.L(k, 2, new PL { { x, y - 10 }, { x - 5, y - 18 }, { x - 9, y - 18 } });
            }
            foreach (int x in new[] { 24, 452 }) { q.R(C(44, 66, 46), x, 180, 10, 78); q.R(C(44, 66, 46), x - 14, 206, 14, 7); q.R(C(44, 66, 46), x - 14, 190, 6, 20); q.R(C(44, 66, 46), x + 10, 216, 13, 7); q.R(C(44, 66, 46), x + 17, 198, 6, 22); q.R(C(84, 116, 66), x + 2, 182, 2, 74); }
        }

        static void Reef(Brush q, PyRandom rnd)
        {
            q.Sky(C(70, 190, 214), C(18, 98, 150), C(8, 34, 76), 270);
            foreach (int a in new[] { 20, 120, 230, 330, 430 }) q.D(C(170, 240, 240), 3, new PL { { a, 0 }, { a + 26, 0 }, { a + 78, 230 }, { a + 14, 230 } });
            void Fish(double x, double y, double k, int way, Col c) { q.P(c, new PL { { x - 9 * k * way, y }, { x, y - 5 * k }, { x + 8 * k * way, y }, { x, y + 5 * k } }); q.P(c, new PL { { x - 7 * k * way, y }, { x - 14 * k * way, y - 5 * k }, { x - 14 * k * way, y + 5 * k } }); q.R(CREAM, x + 3 * k * way, y - 2, 2, 2); q.R(Mix(c, CREAM, 0.6), x - 1, y - 3 * k, 2, 6 * k); }
            for (int i = 0; i < 16; i++) Fish(rnd.Range(480), rnd.Range(24, 170), 0.6, 1, C(120, 200, 220));
            foreach (var (x, y, k, w, r, g, b) in new (int, int, double, int, int, int, int)[] { (60, 74, 1.5, 1, 255, 150, 60), (104, 132, 1.1, 1, 255, 214, 80), (400, 62, 1.3, -1, 255, 110, 150), (440, 122, 1.6, -1, 120, 230, 255), (30, 168, 1, 1, 200, 120, 255) }) Fish(x, y, k, w, C(r, g, b));
            q.P(C(6, 26, 56), new PL { { 0, 206 }, { 60, 194 }, { 130, 232 }, { 230, 246 }, { 340, 234 }, { 410, 196 }, { 480, 202 }, { 480, 270 }, { 0, 270 } });
            void Branch(double x, double y, double a, double len, int w, Col c) { double x2 = x + Cos(a) * len, y2 = y + Sin(a) * len; q.L(c, w, new PL { { x, y }, { x2, y2 } }); if (w <= 1) { q.O(Mix(c, CREAM, 0.4), x2, y2, 1); return; } Branch(x2, y2, a - 0.45, len * 0.76, w - 1, c); Branch(x2, y2, a + 0.4, len * 0.76, w - 1, c); }
            foreach (var (x, y, w, r, g, b) in new (int, int, int, int, int, int)[] { (30, 240, 5, 240, 80, 110), (88, 250, 4, 255, 150, 70), (138, 260, 3, 190, 90, 220), (346, 260, 3, 255, 120, 180), (394, 248, 5, 160, 90, 230), (452, 238, 5, 255, 110, 90) }) Branch(x, y, -PI / 2, 9 + w * 4.5, w, C(r, g, b));
            for (int i = 0; i < 9; i++) { int x = new[] { 8, 58, 112, 168, 312, 368, 424, 470, 240 }[i]; var pts = new PL(); for (int k = 0; k < 9; k++) pts.Add(x + Sin(k * 0.9 + i) * 5, 268 - k * (i == 8 ? 3 : 11)); q.L(C(40, 150, 100), 3, pts); }
            q.R(C(196, 176, 130), 0, 262, 480, 8);
            for (int i = 0; i < 60; i++) { int x = rnd.Range(480), y = rnd.Range(20, 250); q.O(C(170, 230, 240), x, y, rnd.Range(1, 4), 1); }
        }

        static void Volcano(Brush q, PyRandom rnd)
        {
            q.Sky(C(22, 8, 16), C(82, 20, 24), C(206, 74, 34), 270);
            for (int i = 0; i < 26; i++) q.O(Mix(C(40, 18, 26), C(86, 34, 34), rnd.Value()), 380 + rnd.Range(-70, 80), rnd.Range(0, 60), rnd.Range(12, 34));
            q.G(384, 92, 80, C(130, 40, 10));
            q.P(C(40, 16, 22), new PL { { 236, 240 }, { 350, 92 }, { 416, 92 }, { 500, 200 }, { 500, 240 } });
            q.P(C(62, 26, 28), new PL { { 236, 240 }, { 350, 92 }, { 366, 92 }, { 320, 240 } });
            foreach (var pts in new[] { new PL { { 372, 92 }, { 364, 124 }, { 380, 150 }, { 360, 186 }, { 370, 240 } }, new PL { { 400, 92 }, { 412, 130 }, { 402, 160 }, { 430, 200 }, { 424, 240 } }, new PL { { 386, 92 }, { 388, 116 }, { 396, 138 } } }) { q.L(C(200, 50, 20), 7, pts); q.L(C(255, 150, 40), 4, pts); q.L(C(255, 236, 140), 1, pts); }
            for (int i = 0; i < 40; i++) { double a = rnd.Uniform(-2.6, -0.5), r = rnd.Range(14, 86); q.R(rnd.Value() < 0.5 ? C(255, 210, 90) : C(255, 120, 40), 384 + Cos(a) * r, 92 + Sin(a) * r, 2, 2); }
            q.P(C(26, 10, 18), new PL { { 0, 120 }, { 26, 84 }, { 58, 126 }, { 92, 112 }, { 132, 190 }, { 190, 240 }, { 0, 240 } });
            q.P(C(50, 20, 26), new PL { { 26, 84 }, { 34, 130 }, { 14, 200 }, { 0, 200 }, { 0, 120 } });
            q.R(C(190, 50, 20), 0, 236, 480, 34);        // a lake of lava
            for (int i = 0; i < 90; i++) q.R(rnd.Value() < 0.5 ? C(255, 150, 40) : C(255, 220, 110), rnd.Range(480), rnd.Range(238, 268), rnd.Range(6, 30), 1);
            for (int i = 0; i < 9; i++) { int x = 6 + i * 58, y = 246 + i * 7 % 18; q.P(C(30, 12, 18), new PL { { x, y }, { x + 30, y - 3 }, { x + 40, y + 3 }, { x + 26, y + 8 }, { x + 4, y + 7 } }); q.L(C(255, 180, 70), 1, new PL { { x + 4, y + 8 }, { x + 26, y + 9 } }); }
            for (int i = 0; i < 60; i++) q.R(C(255, 170, 80), rnd.Range(480), rnd.Range(236), 1, 1);
        }

        static void Space(Brush q, PyRandom rnd)
        {
            q.Sky(C(6, 4, 20), C(18, 10, 46), C(34, 16, 64), 270);
            for (int i = 0; i < 90; i++) { double u = rnd.Value(), x = u * 480, y = 230 - u * 190 + rnd.Uniform(-34, 34); q.G(x, y, rnd.Range(10, 30), rnd.Value() < 0.5 ? C(20, 7, 26) : C(7, 12, 30)); }
            for (int i = 0; i < 320; i++) { Col c = Mix(C(150, 150, 220), CREAM, rnd.Value()); q.R(c, rnd.Range(480), rnd.Range(270), 1, 1); }
            foreach (var (x, y) in new (int, int)[] { (150, 30), (330, 40), (22, 200), (300, 246), (462, 180) }) { q.R(CREAM, x - 3, y, 7, 1); q.R(CREAM, x, y - 3, 1, 7); }
            // a planet with rings
            q.G(68, 86, 70, C(44, 24, 18));
            q.L(C(150, 116, 90), 3, new PL { { 0, 108 }, { 68, 84 }, { 138, 60 } });
            q.O(C(150, 84, 70), 68, 86, 40); q.O(C(224, 146, 96), 63, 81, 34); q.O(C(250, 190, 126), 58, 75, 22);
            for (int k = 0; k < 4; k++) q.L(C(186, 108, 80), 2, new PL { { 36, 74 + k * 12 }, { 98 - k * 3, 66 + k * 12 } });
            foreach (var (o, c) in new[] { (0, C(236, 206, 160)), (5, C(180, 146, 120)), (9, C(120, 96, 96)) }) { var pts = new PL(); for (int i = 0; i <= 20; i++) { double a = PI * i / 20; pts.Add(68 + Cos(a) * (66 + o) * 0.95 + Sin(a) * 6, 86 - Cos(a) * (66 + o) * 0.34 + Sin(a) * (14 + o * 0.4)); } q.L(c, 2, pts); }
            // a blue world and its moon
            q.G(420, 206, 74, C(12, 26, 50)); q.O(C(24, 70, 140), 420, 206, 46); q.O(C(50, 124, 200), 415, 200, 39);
            foreach (var (x, y, r) in new (int, int, int)[] { (402, 190, 10), (412, 197, 9), (430, 214, 11), (424, 224, 7), (396, 214, 5) }) q.O(C(80, 170, 110), x, y, r);
            q.L(C(210, 236, 250), 2, new PL { { 386, 184 }, { 404, 178 }, { 424, 182 } }); q.L(C(210, 236, 250), 2, new PL { { 404, 236 }, { 428, 240 }, { 446, 232 } });
            q.O(C(150, 150, 164), 366, 142, 11); q.O(C(204, 204, 214), 364, 140, 9); q.O(C(150, 150, 164), 361, 138, 2); q.O(C(150, 150, 164), 367, 143, 2);
            q.L(C(255, 236, 190), 2, new PL { { 432, 42 }, { 444, 38 } }); for (int i = 0; i < 36; i++) q.R(Mix(C(255, 236, 190), C(40, 24, 80), i / 36.0), 430 - i * 2, 43 + i * 0.7, 2, 1);
        }

        static void Peaks(Brush q, PyRandom rnd)
        {
            q.Sky(C(44, 78, 136), C(126, 170, 214), C(236, 224, 230), 230);
            q.G(96, 60, 70, C(50, 44, 30)); q.O(C(255, 250, 226), 96, 60, 18);
            void Peak(double x, double y, double h, double w, Col rock, Col dark)
            {
                q.P(rock, new PL { { x - w, y }, { x, y - h }, { x + w, y } }); q.P(dark, new PL { { x, y - h }, { x + w, y }, { x + w * 0.12, y }, { x + w * 0.2, y - h * 0.5 } });
                q.P(C(250, 252, 255), new PL { { x, y - h }, { x - w * 0.42, y - h * 0.58 }, { x - w * 0.24, y - h * 0.64 }, { x - w * 0.1, y - h * 0.5 }, { x + w * 0.05, y - h * 0.66 }, { x + w * 0.08, y - h * 0.8 } });
                q.P(C(176, 200, 232), new PL { { x, y - h }, { x + w * 0.08, y - h * 0.8 }, { x + w * 0.05, y - h * 0.66 }, { x + w * 0.2, y - h * 0.52 }, { x + w * 0.42, y - h * 0.58 } });
            }
            q.R(C(206, 222, 242), 0, 216, 480, 30);
            foreach (var (x, h, w) in new (int, int, int)[] { (170, 92, 90), (270, 78, 90), (350, 98, 84) }) Peak(x, 222, h, w, C(142, 170, 206), C(116, 144, 186));
            Peak(56, 238, 176, 104, C(94, 116, 158), C(62, 82, 126)); Peak(430, 238, 196, 116, C(94, 116, 158), C(62, 82, 126)); Peak(140, 240, 84, 60, C(82, 102, 144), C(56, 74, 116));
            q.P(C(226, 238, 250), new PL { { 0, 226 }, { 120, 238 }, { 240, 230 }, { 370, 240 }, { 480, 224 }, { 480, 270 }, { 0, 270 } });
            q.P(C(182, 204, 234), new PL { { 0, 250 }, { 160, 256 }, { 300, 248 }, { 480, 256 }, { 480, 270 }, { 0, 270 } });
            foreach (int x in new[] { 14, 40, 70, 104, 374, 402, 436, 466, 150, 338 }) { double h = 26 + x * 7 % 22, y = 262 - x * 3 % 12; q.R(C(50, 40, 50), x - 1, y - 4, 3, 8); for (int k = 0; k < 3; k++) { q.P(C(28, 62, 72), new PL { { x - 13 + k * 3, y - 3 - k * h * 0.3 }, { x, y - h * 0.5 - k * h * 0.3 }, { x + 13 - k * 3, y - 3 - k * h * 0.3 } }); q.P(C(236, 246, 255), new PL { { x - 5 + k, y - h * 0.32 - k * h * 0.3 }, { x, y - h * 0.5 - k * h * 0.3 }, { x + 5 - k, y - h * 0.32 - k * h * 0.3 } }); } }
            for (int i = 0; i < 200; i++) q.R(C(255, 255, 255), rnd.Range(480), rnd.Range(270), 1 + i % 2, 1 + i % 2);
        }

        static void Aurora(Brush q, PyRandom rnd)
        {
            q.Sky(C(6, 10, 34), C(10, 30, 58), C(24, 70, 84), 186);
            for (int i = 0; i < 130; i++) q.R(Mix(C(120, 150, 190), CREAM, rnd.Value()), rnd.Range(480), rnd.Range(150), 1, 1);
            for (int band = 0; band < 3; band++)
                for (int x = 0; x < 480; x += 2)
                {
                    double y = 74 + band * 24 + Sin(x * 0.014 + band * 1.9) * 26 + Sin(x * 0.041 + band) * 8, h = 52 + Sin(x * 0.09 + band * 2) * 16;
                    Col c = new[] { C(70, 230, 160), C(60, 200, 210), C(170, 100, 230) }[band];
                    for (int k = 0; k < 4; k++) q.D(c, 7 - k * 2 + (k == 0 ? 2 : 0), new PL { { x, y - h * (k + 1) / 4 }, { x + 2, y - h * (k + 1) / 4 }, { x + 2, y - h * k / 4 }, { x, y - h * k / 4 } });
                }
            q.P(C(10, 22, 40), new PL { { 0, 186 }, { 0, 138 }, { 40, 116 }, { 86, 150 }, { 130, 140 }, { 190, 176 }, { 300, 178 }, { 360, 138 }, { 398, 152 }, { 446, 112 }, { 480, 136 }, { 480, 186 } });
            q.Sky(C(14, 40, 62), C(16, 46, 70), C(8, 20, 40), 0);
            for (int y = 186; y < 270; y++) for (int k = 0; k < 1; k++) q.R(Mix(C(22, 74, 84), C(6, 16, 34), (y - 186) / 84.0), 0, y, 480, 1);
            for (int i = 0; i < 170; i++) { int y = rnd.Range(188, 262); q.R(Mix(C(90, 240, 180), C(120, 110, 220), rnd.Value()) is var c && rnd.Value() < 0.5 ? c : C(40, 110, 116), rnd.Range(480), y, rnd.Range(4, 26), 1); }
            for (int i = 0; i < 34; i++) { int x = i < 18 ? i * 9 - 6 : 336 + (i - 18) * 9, h = 20 + i * 13 % 26; q.P(C(5, 13, 26), new PL { { x - 7, 192 }, { x, 190 - h }, { x + 7, 192 } }); }
            q.P(C(5, 12, 24), new PL { { 372, 270 }, { 392, 250 }, { 480, 240 }, { 480, 270 } });      // a cabin on the shore
            q.R(C(36, 24, 28), 412, 214, 46, 34); q.P(C(214, 230, 240), new PL { { 404, 216 }, { 435, 194 }, { 466, 216 } }); q.R(C(36, 24, 28), 450, 194, 6, 14); q.G(428, 230, 26, C(60, 40, 12)); q.R(C(255, 210, 110), 421, 224, 12, 11); q.R(C(36, 24, 28), 426, 224, 2, 11);
        }

        static void Shrine(Brush q, PyRandom rnd)
        {
            q.Sky(C(92, 60, 120), C(238, 134, 150), C(255, 214, 186), 236);
            q.O(C(255, 236, 214), 240, 90, 56);
            q.P(C(168, 110, 160), new PL { { 0, 200 }, { 80, 160 }, { 170, 196 }, { 240, 132 }, { 320, 198 }, { 410, 164 }, { 480, 194 }, { 480, 240 }, { 0, 240 } }); q.P(C(255, 240, 240), new PL { { 240, 132 }, { 220, 150 }, { 234, 146 }, { 242, 152 }, { 252, 145 }, { 263, 151 } });
            void Gate(double x, double y, double k) { Col red = C(204, 50, 52), dark = C(130, 26, 44); q.R(red, x - 34 * k, y - 84 * k, 7 * k, 84 * k); q.R(red, x + 27 * k, y - 84 * k, 7 * k, 84 * k); q.R(dark, x - 29 * k, y - 84 * k, 2 * k, 84 * k); q.R(dark, x + 32 * k, y - 84 * k, 2 * k, 84 * k); q.R(red, x - 42 * k, y - 72 * k, 84 * k, 6 * k); q.P(red, new PL { { x - 52 * k, y - 98 * k }, { x + 52 * k, y - 98 * k }, { x + 44 * k, y - 86 * k }, { x - 44 * k, y - 86 * k } }); q.P(C(44, 22, 40), new PL { { x - 56 * k, y - 104 * k }, { x + 56 * k, y - 104 * k }, { x + 51 * k, y - 97 * k }, { x - 51 * k, y - 97 * k } }); q.R(C(250, 214, 110), x - 5 * k, y - 86 * k, 10 * k, 16 * k); }
            q.P(C(112, 70, 100), new PL { { 0, 226 }, { 480, 226 }, { 480, 270 }, { 0, 270 } });
            for (int i = 0; i < 9; i++) q.P(i % 2 == 0 ? C(210, 190, 196) : C(186, 162, 176), new PL { { 236 - i * 9, 226 + i * 5 }, { 244 + i * 9, 226 + i * 5 }, { 253 + i * 9, 231 + i * 5 }, { 227 - i * 9, 231 + i * 5 } });
            Gate(60, 250, 1.25); Gate(420, 250, 1.25);
            void Tree(double x, double y, int way) { q.L(C(70, 40, 52), 9, new PL { { x, 270 }, { x + way * 6, y + 60 }, { x + way * 26, y + 16 } }); q.L(C(70, 40, 52), 5, new PL { { x + way * 6, y + 60 }, { x + way * 52, y + 30 } }); for (int i = 0; i < 70; i++) q.O(Mix(C(236, 110, 160), C(255, 214, 226), rnd.Value()), x + way * rnd.Range(-24, 84), y + rnd.Range(-34, 34), rnd.Range(5, 14)); }
            Tree(-2, 30, 1); Tree(482, 30, -1);
            foreach (int x in new[] { 126, 354 }) { q.R(C(120, 110, 130), x - 4, 222, 8, 30); q.R(C(150, 140, 156), x - 9, 208, 18, 14); q.G(x, 214, 18, C(70, 46, 12)); q.R(C(255, 226, 140), x - 5, 211, 10, 8); q.P(C(96, 86, 110), new PL { { x - 14, 208 }, { x, 198 }, { x + 14, 208 } }); }
            for (int i = 0; i < 90; i++) q.R(Mix(C(255, 170, 200), C(255, 236, 240), rnd.Value()), rnd.Range(480), rnd.Range(270), 3, 2);
        }

        static void Haunted(Brush q, PyRandom rnd)
        {
            q.Sky(C(12, 8, 24), C(44, 26, 66), C(96, 70, 104), 250);
            q.G(392, 58, 80, C(50, 54, 30)); q.O(C(232, 236, 190), 392, 58, 34); q.O(C(206, 210, 160), 382, 50, 7); q.O(C(206, 210, 160), 402, 68, 5); q.O(C(206, 210, 160), 404, 46, 3);
            foreach (var (x, y, k) in new (int, int, double)[] { (366, 50, 1.2), (424, 34, 0.8), (340, 84, 0.7), (300, 30, 0.6) }) q.P(C(12, 8, 20), new PL { { x, y + 2 * k }, { x - 5 * k, y - 3 * k }, { x - 14 * k, y - 1 * k }, { x - 8 * k, y + 2 * k }, { x, y + 8 * k }, { x + 8 * k, y + 2 * k }, { x + 14 * k, y - 1 * k }, { x + 5 * k, y - 3 * k } });
            q.P(C(26, 18, 38), new PL { { 0, 224 }, { 110, 206 }, { 260, 236 }, { 480, 216 }, { 480, 270 }, { 0, 270 } });
            Col wall = C(24, 16, 36), roof = C(14, 9, 24), lit = C(196, 236, 110);
            void Roof(double x, double y, double w, double h) => q.P(roof, new PL { { x - w / 2 - 5, y }, { x, y - h }, { x + w / 2 + 5, y } });
            q.R(wall, 14, 116, 104, 104); Roof(66, 118, 104, 40); q.R(wall, 4, 80, 30, 140); Roof(19, 82, 30, 46); q.R(wall, 96, 94, 28, 126); Roof(110, 96, 28, 42); q.R(wall, 56, 60, 22, 60); Roof(67, 62, 22, 40);
            foreach (var (x, y) in new (int, int)[] { (15, 98), (106, 110), (62, 76), (36, 136), (78, 136), (36, 172), (15, 146), (106, 158) }) { bool on = (x + y) % 3 != 0; if (on) q.G(x + 4, y + 6, 16, C(30, 38, 12)); q.R(on ? lit : C(50, 38, 66), x, y, 9, 14); q.R(wall, x + 4, y, 1, 14); q.R(wall, x, y + 6, 9, 1); }
            q.R(C(60, 34, 40), 58, 186, 18, 34); q.O(C(60, 34, 40), 67, 187, 9);
            void Dead(double x, double y, double a, double len, int w) { double x2 = x + Cos(a) * len, y2 = y + Sin(a) * len; q.L(C(10, 6, 18), w, new PL { { x, y }, { x2, y2 } }); if (w <= 1) return; Dead(x2, y2, a - 0.5, len * 0.74, w - 1); Dead(x2, y2, a + 0.42, len * 0.7, w - 1); }
            Dead(440, 250, -1.7, 50, 6); Dead(140, 252, -1.4, 26, 4);
            foreach (var (x, y, k) in new (int, int, int)[] { (356, 250, 0), (384, 256, 1), (412, 262, 0), (464, 256, 1), (330, 262, 1) }) { q.R(C(92, 84, 110), x - 8, y - 20, 16, 22); if (k == 0) q.O(C(92, 84, 110), x, y - 20, 8); else { q.R(C(92, 84, 110), x - 2, y - 34, 5, 16); q.R(C(92, 84, 110), x - 7, y - 30, 15, 4); } q.R(C(58, 50, 76), x - 4, y - 14, 8, 1); q.R(C(58, 50, 76), x - 4, y - 10, 8, 1); }
            for (int i = 0; i < 40; i++) { double x = rnd.Range(-40, 460); q.D(C(150, 140, 170), 3, new PL { { x, 244 + i % 24 }, { x + 70, 240 + i % 24 }, { x + 110, 246 + i % 24 }, { x + 40, 251 + i % 24 } }); }
        }

        static void Clockwork(Brush q, PyRandom rnd)
        {
            q.Sky(C(24, 14, 14), C(62, 36, 26), C(98, 60, 34), 270);
            for (int x = 0; x < 480; x += 60) { q.R(C(38, 22, 18), x, 0, 3, 270); for (int y = 12; y < 270; y += 24) q.R(C(120, 80, 46), x, y, 3, 3); }
            void Gear(double x, double y, double r, int teeth, double a, Col c)
            {
                Col dark = Mix(c, INK, 0.5);
                for (int pass = 0; pass < 2; pass++)
                {
                    double o = pass == 0 ? 3 : 0; Col k = pass == 0 ? dark : c;
                    for (int i = 0; i < teeth; i++) { double b = a + i * PI * 2 / teeth, h = PI / teeth * 0.55; q.P(k, new PL { { x + o + Cos(b - h) * r * 0.9, y + o + Sin(b - h) * r * 0.9 }, { x + o + Cos(b - h * 0.6) * r * 1.16, y + o + Sin(b - h * 0.6) * r * 1.16 }, { x + o + Cos(b + h * 0.6) * r * 1.16, y + o + Sin(b + h * 0.6) * r * 1.16 }, { x + o + Cos(b + h) * r * 0.9, y + o + Sin(b + h) * r * 0.9 } }); }
                    q.O(k, x + o, y + o, r);
                }
                q.O(dark, x, y, r * 0.74); q.O(C(34, 20, 18), x, y, r * 0.7);
                for (int i = 0; i < 5; i++) { double b = a + i * PI * 2 / 5; q.L(c, Max(2, (int)(r * 0.14)), new PL { { x, y }, { x + Cos(b) * r * 0.78, y + Sin(b) * r * 0.78 } }); }
                q.O(c, x, y, r * 0.24); q.O(dark, x, y, r * 0.1); q.O(Mix(c, CREAM, 0.4), x, y, r * 0.96, 1);
            }
            Gear(240, 20, 40, 14, 0.1, C(96, 60, 38)); Gear(170, 254, 34, 12, 0.3, C(96, 60, 38)); Gear(320, 262, 44, 14, 0, C(96, 60, 38));
            Gear(50, 66, 58, 16, 0.2, C(208, 144, 66)); Gear(104, 160, 38, 11, 0.12, C(170, 100, 58)); Gear(24, 206, 48, 14, 0, C(190, 160, 110)); Gear(436, 196, 60, 16, 0.1, C(208, 144, 66)); Gear(380, 104, 36, 11, 0.4, C(190, 160, 110)); Gear(452, 60, 46, 13, 0, C(170, 100, 58)); Gear(126, 224, 20, 9, 0, C(208, 144, 66)); Gear(366, 160, 18, 8, 0.2, C(170, 100, 58));
            foreach (int x in new[] { 142, 336 }) { q.R(C(120, 116, 110), x, 0, 5, 60); q.R(C(180, 176, 166), x + 1, 0, 1, 60); }
            for (int i = 0; i < 9; i++) { double x = 130 + i * 27; q.O(C(210, 210, 200), x, 6, 7); }
            foreach (var (x, y) in new (int, int)[] { (92, 104), (398, 236), (470, 128) }) for (int k = 0; k < 5; k++) q.D(C(220, 210, 200), 5 - k / 2, new PL { { x - 5 - k * 3, y - k * 12 }, { x + 3 + k * 3, y - 3 - k * 12 }, { x + 7 + k * 3, y - 14 - k * 12 }, { x - 3 - k * 3, y - 12 - k * 12 } });
        }

        static void Library(Brush q, PyRandom rnd)
        {
            q.Sky(C(34, 18, 20), C(70, 38, 30), C(110, 66, 40), 270);
            q.R(C(36, 48, 86), 196, 0, 88, 150); q.O(C(36, 48, 86), 240, 26, 44); for (int i = 0; i < 30; i++) q.R(CREAM, rnd.Range(198, 282), rnd.Range(140), 1, 1); q.O(C(250, 240, 200), 262, 40, 9);
            foreach (int x in new[] { 196, 224, 253, 282 }) q.R(C(50, 28, 24), x, 0, 3, 152); foreach (int y in new[] { 50, 100, 150 }) q.R(C(50, 28, 24), 194, y, 92, 3);
            var books = new[] { C(170, 50, 50), C(50, 90, 150), C(60, 130, 80), C(200, 150, 60), C(120, 70, 150), C(200, 180, 150), C(60, 60, 90), C(190, 90, 50) };
            foreach (int left in new[] { 0, 318 })
                for (int row = 0; row < 6; row++)
                {
                    int y = 6 + row * 41;
                    q.R(C(40, 20, 18), left, y, 162, 41); q.R(C(118, 68, 40), left, y + 36, 162, 5); q.R(C(160, 100, 58), left, y + 36, 162, 1);
                    foreach (int d in new[] { 0, 52, 105, 157 }) q.R(C(118, 68, 40), left + d, y, 5, 41);
                    for (int x = left + 6; x < left + 156;)
                    {
                        int w = rnd.Range(4, 9), h = rnd.Range(20, 33);
                        if (Mod(x - left, 52) > 5 && Mod(x - left + w, 52) > 5 && Mod(x - left, 52) < Mod(x - left + w, 52)) { Col c = rnd.Pick(books); q.R(c, x, y + 36 - h, w, h); q.R(Mix(c, CREAM, 0.3), x, y + 36 - h, 1, h); if (w > 5) { q.R(Mix(c, C(255, 220, 130), 0.7), x + 2, y + 41 - h, w - 3, 1); q.R(Mix(c, C(255, 220, 130), 0.7), x + 2, y + 30, w - 3, 1); } }
                        x += w + (rnd.Value() < 0.08 ? 6 : 1);
                    }
                }
            foreach (int x in new[] { 142, 338 }) { q.L(C(150, 96, 56), 3, new PL { { x, 262 }, { x + (x < 240 ? 14 : -14), 20 } }); q.L(C(150, 96, 56), 3, new PL { { x + 18, 262 }, { x + 18 + (x < 240 ? 14 : -14), 20 } }); for (int k = 0; k < 13; k++) q.R(C(176, 116, 68), x + 1 + (x < 240 ? 13 : -13) * k / 13.0, 250 - k * 18, 19, 3); }
            q.R(C(58, 28, 28), 0, 252, 480, 18); for (int x = 0; x < 480; x += 40) q.R(C(80, 42, 36), x, 252, 38, 8);
            foreach (int x in new[] { 80, 400 }) { q.G(x, 226, 40, C(84, 50, 14)); q.R(C(90, 50, 34), x - 24, 240, 48, 5); q.R(C(90, 50, 34), x - 20, 245, 4, 20); q.R(C(90, 50, 34), x + 16, 245, 4, 20); q.R(C(240, 230, 210), x - 3, 226, 6, 14); q.P(C(255, 200, 80), new PL { { x - 3, 226 }, { x, 214 }, { x + 3, 226 } }); q.P(C(236, 226, 200), new PL { { x + 6, 240 }, { x + 22, 238 }, { x + 22, 235 }, { x + 7, 236 } }); }
        }

        static void Subway(Brush q, PyRandom rnd)
        {
            q.R(C(86, 100, 96), 0, 0, 480, 270);
            for (int y = 0; y < 176; y += 10) for (int x = y / 10 % 2 * 10 - 10; x < 480; x += 20) q.R(Mix(C(112, 130, 124), C(94, 112, 108), rnd.Value()), x, y, 19, 9);
            q.R(C(34, 98, 104), 0, 34, 480, 14); q.R(C(230, 190, 70), 0, 48, 480, 3);
            q.R(C(24, 30, 38), 0, 0, 480, 16); foreach (int x in new[] { 30, 150, 270, 390 }) { q.G(x + 34, 18, 44, C(40, 44, 34)); q.R(C(250, 255, 230), x, 14, 68, 5); }
            q.R(C(16, 18, 26), 132, 62, 216, 130);       // the train in its tunnel
            foreach (var (x, w) in new[] { (0, 126), (354, 126) })
            {
                q.R(C(54, 62, 78), x, 64, w, 132); q.R(C(140, 148, 162), x, 68, w, 124); q.R(C(200, 60, 60), x, 150, w, 10); q.R(C(100, 108, 122), x, 184, w, 8);
                foreach (int d in new[] { 8, 84 }) { q.R(C(40, 50, 70), x + d, 82, 34, 50); q.R(C(255, 236, 170), x + d + 2, 84, 30, 46); q.O(C(50, 40, 60), x + d + 12, 108, 6); q.P(C(50, 40, 60), new PL { { x + d + 3, 130 }, { x + d + 6, 117 }, { x + d + 19, 117 }, { x + d + 22, 130 } }); q.R(C(180, 170, 140), x + d + 26, 84, 1, 46); }
                q.R(C(90, 100, 116), x + 48, 76, 30, 112); q.R(C(150, 170, 190), x + 51, 84, 11, 52); q.R(C(150, 170, 190), x + 64, 84, 11, 52); q.R(C(40, 48, 62), x + 62, 76, 2, 112);
            }
            q.R(C(74, 80, 88), 0, 194, 480, 76); q.R(C(240, 200, 60), 0, 196, 480, 7); for (int x = 0; x < 480; x += 8) q.R(C(190, 150, 40), x, 198, 4, 3);
            for (int i = -8; i < 9; i++) q.L(C(60, 66, 74), 1, new PL { { 240 + i * 34, 203 }, { 240 + i * 74, 270 } }); foreach (int y in new[] { 216, 236, 262 }) q.R(C(60, 66, 74), 0, y, 480, 1);
            foreach (int x in new[] { 124, 340 }) { q.R(C(44, 52, 62), x, 0, 16, 236); q.R(C(88, 100, 112), x + 2, 0, 4, 236); q.R(C(34, 40, 50), x - 4, 230, 24, 8); q.R(C(34, 98, 104), x - 2, 90, 20, 12); }
            q.R(C(34, 40, 50), 26, 216, 70, 5); q.R(C(34, 40, 50), 32, 221, 5, 17); q.R(C(34, 40, 50), 85, 221, 5, 17); q.R(C(34, 40, 50), 392, 216, 70, 5); q.R(C(34, 40, 50), 398, 221, 5, 17); q.R(C(34, 40, 50), 451, 221, 5, 17);
        }

        static void Islands(Brush q, PyRandom rnd)
        {
            q.Sky(C(58, 128, 210), C(140, 200, 238), C(250, 232, 214), 270);
            void Cloud(double x, double y, double k, Col c) { foreach (var (dx, dy, r) in new[] { (-22, 3, 9), (-10, -3, 12), (5, -6, 14), (19, 0, 10), (29, 4, 7) }) q.O(c, x + dx * k, y + dy * k, r * k); q.R(c, x - 28 * k, y + 4 * k, 62 * k, 8 * k); }
            for (int i = 0; i < 9; i++) Cloud(rnd.Range(480), rnd.Range(20, 210), 0.5 + rnd.Value() * 0.5, C(206, 230, 246));
            void Isle(double x, double y, double w)
            {
                q.P(C(112, 78, 72), new PL { { x - w, y }, { x + w, y }, { x + w * 0.6, y + w * 0.5 }, { x + w * 0.2, y + w * 0.75 }, { x, y + w * 1.15 }, { x - w * 0.35, y + w * 0.7 }, { x - w * 0.7, y + w * 0.4 } });
                q.P(C(78, 54, 62), new PL { { x + w * 0.1, y }, { x + w, y }, { x + w * 0.6, y + w * 0.5 }, { x + w * 0.2, y + w * 0.75 }, { x, y + w * 1.15 } });
                q.P(C(84, 176, 82), new PL { { x - w - 3, y + 3 }, { x - w * 0.8, y - 5 }, { x + w * 0.8, y - 5 }, { x + w + 3, y + 3 }, { x + w * 0.7, y + 8 }, { x + w * 0.2, y + 5 }, { x - w * 0.3, y + 9 }, { x - w * 0.8, y + 6 } });
                q.R(C(150, 220, 110), x - w * 0.8, y - 5, w * 1.6, 2);
            }
            void Tree(double x, double y, double k) { q.R(C(96, 62, 50), x - 2 * k, y - 16 * k, 4 * k, 17 * k); q.O(C(50, 130, 70), x, y - 24 * k, 12 * k); q.O(C(96, 184, 84), x - 3 * k, y - 27 * k, 8 * k); }
            Isle(170, 60, 20); Tree(170, 56, 0.6); Isle(312, 46, 24); Tree(306, 42, 0.7); Tree(322, 42, 0.5);
            Isle(62, 138, 58); Tree(28, 134, 1.3); Tree(94, 134, 1);
            q.R(C(240, 224, 196), 48, 106, 26, 28); q.P(C(210, 80, 70), new PL { { 42, 108 }, { 61, 88 }, { 80, 108 } }); q.R(C(110, 66, 54), 57, 119, 9, 15); q.R(C(110, 190, 230), 52, 110, 6, 6);
            Isle(418, 118, 54); Tree(384, 114, 1.2); Tree(456, 114, 1.4); q.R(C(170, 230, 255), 412, 116, 9, 7);
            for (int i = 0; i < 120; i++) q.R(i % 3 == 0 ? C(240, 252, 255) : C(150, 214, 246), 412 + rnd.Range(9), 122 + i, 3, 2);      // a waterfall into nothing
            Isle(120, 232, 26); Tree(120, 228, 0.8); Isle(350, 226, 22); Tree(352, 222, 0.7);
            foreach (var (x, y, k) in new (int, int, double)[] { (10, 260, 1.6), (90, 272, 1.7), (200, 268, 1.4), (300, 272, 1.7), (400, 266, 1.5), (476, 262, 1.6) }) Cloud(x, y, k, C(255, 255, 255));
            foreach (var (x, y) in new (int, int)[] { (120, 90), (134, 98), (346, 84), (360, 78), (226, 26) }) q.L(C(60, 80, 120), 1, new PL { { x - 5, y - 2 }, { x, y + 1 }, { x + 5, y - 2 } });
        }

        static void Grid(Brush q, PyRandom rnd)
        {
            q.Sky(C(14, 4, 36), C(74, 14, 100), C(240, 70, 150), 168);
            for (int i = 0; i < 120; i++) q.R(C(220, 190, 255), rnd.Range(480), rnd.Range(110), 1, 1);
            q.G(240, 118, 110, C(70, 20, 40));
            for (int y = 48; y < 168; y++) { double dy = y - 118, h = 70 * 70 - dy * dy; if (h < 0 || y > 92 && (y - 92) % 12 < 1 + (y - 92) / 14) continue; q.R(Mix(C(255, 230, 90), C(255, 50, 150), (y - 48) / 120.0), 240 - Sqrt(h), y, Sqrt(h) * 2, 1); }
            void Hill(params (int x, int y)[] p) { var pts = new PL(); pts.Add(p[0].x, 168); foreach (var a in p) pts.Add(a.x, a.y); pts.Add(p[p.Length - 1].x, 168); q.P(C(24, 6, 46), pts); for (int i = 1; i < p.Length; i++) { q.L(C(90, 240, 255), 1, new PL { { p[i - 1].x, p[i - 1].y }, { p[i].x, p[i].y } }); q.L(C(60, 90, 170), 1, new PL { { p[i].x, p[i].y }, { p[i].x - 14, 168 } }); q.L(C(60, 90, 170), 1, new PL { { p[i].x, p[i].y }, { p[i].x + 18, 168 } }); } }
            Hill((-10, 120), (20, 78), (44, 104), (66, 62), (94, 112), (116, 100), (150, 168)); Hill((330, 168), (360, 108), (380, 122), (412, 58), (436, 96), (460, 72), (490, 110));
            q.R(C(16, 4, 34), 0, 168, 480, 102);
            for (int i = 0; i < 12; i++) { double y = 168 + Pow(i / 11.0, 1.9) * 100; q.R(C(255, 60, 190), 0, y, 480, i > 7 ? 2 : 1); }
            for (int i = -16; i <= 16; i++) q.L(C(200, 50, 200), 1, new PL { { 240 + i * 12, 168 }, { 240 + i * 62, 270 } });
            q.R(C(255, 200, 240), 0, 167, 480, 2);
            foreach (int side in new[] { -1, 1 })        // palms
            {
                double x = 240 + side * 198; var trunk = new PL(); for (int k = 0; k < 8; k++) trunk.Add(x + side * k * k * 0.5, 264 - k * 21); q.L(C(12, 4, 26), 7, trunk); q.L(C(90, 240, 255), 1, trunk);
                double tx = x + side * 24, ty = 117; foreach (double a in new[] { -2.9, -2.3, -1.6, -0.9, -0.3, 0.3, 2.8 }) { var leaf = new PL(); for (int k = 0; k <= 5; k++) leaf.Add(tx + Cos(a) * k * 9, ty + Sin(a) * k * 7 + k * k * 1.1); q.L(C(12, 4, 26), 6, leaf); q.L(C(255, 80, 200), 1, leaf); }
            }
        }

        static void Lighthouse(Brush q, PyRandom rnd)
        {
            q.Sky(C(10, 14, 40), C(36, 48, 92), C(120, 110, 150), 196);
            for (int i = 0; i < 90; i++) q.R(C(200, 210, 240), rnd.Range(480), rnd.Range(140), 1, 1);
            foreach (int k in new[] { 3, 3 }) { q.D(C(255, 240, 170), k, new PL { { 408, 62 }, { 0, 6 }, { 0, 76 }, { 408, 70 } }); q.D(C(255, 240, 170), k, new PL { { 420, 62 }, { 480, 50 }, { 480, 84 }, { 420, 70 } }); }
            for (int y = 192; y < 270; y++) q.R(Mix(C(60, 76, 124), C(10, 18, 44), (y - 192) / 78.0), 0, y, 480, 1);
            for (int i = 0; i < 130; i++) { int y = rnd.Range(194, 266); q.R(rnd.Value() < 0.3 ? C(230, 214, 160) : C(110, 130, 180), rnd.Range(480), y, 4 + (y - 190) / 6, 1); }
            q.P(C(20, 20, 36), new PL { { 330, 270 }, { 346, 226 }, { 372, 214 }, { 392, 190 }, { 440, 186 }, { 480, 200 }, { 480, 270 } }); q.P(C(44, 44, 66), new PL { { 372, 214 }, { 392, 190 }, { 440, 186 }, { 420, 200 }, { 396, 224 } });
            for (int k = 0; k < 6; k++) q.P(k % 2 == 0 ? C(232, 230, 232) : C(200, 60, 64), new PL { { 398 + k * -1.6 + 1, 80 + k * 19 }, { 430 + k * 1.6 - 1, 80 + k * 19 }, { 431 + k * 1.6, 99 + k * 19 }, { 397 - k * 1.6, 99 + k * 19 } });
            q.D(C(30, 24, 50), 7, new PL { { 418, 80 }, { 430, 80 }, { 440, 194 }, { 420, 194 } });
            q.R(C(30, 28, 44), 392, 76, 44, 5); q.G(414, 66, 46, C(90, 74, 26)); q.R(C(255, 246, 190), 404, 56, 20, 20); q.R(C(30, 28, 44), 404, 56, 2, 20); q.R(C(30, 28, 44), 422, 56, 2, 20); q.P(C(200, 60, 64), new PL { { 398, 57 }, { 414, 42 }, { 430, 57 } }); q.R(C(60, 60, 84), 408, 150, 9, 13); q.R(C(60, 60, 84), 410, 116, 7, 10);
            // a little boat finding its way home
            q.P(C(66, 36, 40), new PL { { 34, 212 }, { 108, 212 }, { 96, 230 }, { 46, 230 } }); q.R(C(140, 80, 60), 34, 210, 74, 3); q.R(C(40, 26, 34), 70, 140, 3, 72); q.P(C(236, 226, 210), new PL { { 76, 144 }, { 112, 200 }, { 76, 204 } }); q.P(C(200, 186, 180), new PL { { 67, 150 }, { 67, 204 }, { 38, 200 } }); q.G(40, 204, 20, C(76, 50, 16)); q.R(C(255, 220, 120), 38, 202, 4, 5);
            for (int i = 0; i < 14; i++) q.L(C(170, 186, 220), 1, new PL { { 26 + i * 7, 233 + i % 3 }, { 31 + i * 7, 231 + i % 3 }, { 36 + i * 7, 233 + i % 3 } });
        }

        static void Castle(Brush q, PyRandom rnd)
        {
            q.R(C(52, 42, 62), 0, 0, 480, 270);
            for (int y = 0; y < 220; y += 16) for (int x = y / 16 % 2 * 16 - 16; x < 480; x += 32) q.R(Mix(C(74, 62, 84), C(56, 46, 68), rnd.Value()), x, y, 31, 15);
            foreach (int x in new[] { 156, 240, 324 }) { q.R(C(30, 22, 40), x - 21, 40, 42, 110); q.O(C(30, 22, 40), x, 42, 21); q.R(C(70, 90, 160), x - 17, 44, 34, 102); q.O(C(70, 90, 160), x, 44, 17); foreach (var (dx, dy, c) in new[] { (-10, 60, C(220, 70, 80)), (6, 74, C(240, 190, 70)), (-8, 96, C(70, 180, 130)), (7, 114, C(200, 90, 200)), (0, 44, C(240, 190, 70)) }) q.P(c, new PL { { x + dx, dy - 10 }, { x + dx + 8, dy }, { x + dx, dy + 10 }, { x + dx - 8, dy } }); q.R(C(30, 22, 40), x - 1, 26, 2, 120); q.R(C(30, 22, 40), x - 17, 84, 34, 2); q.D(C(255, 220, 170), 3, new PL { { x - 16, 146 }, { x + 16, 146 }, { x + 44, 250 }, { x - 30, 250 } }); }
            foreach (int x in new[] { 6, 106, 346, 446 })
            {
                q.R(C(92, 78, 102), x, 0, 28, 236); q.R(C(122, 106, 130), x + 3, 0, 6, 236); q.R(C(62, 50, 76), x + 21, 0, 7, 236); q.R(C(110, 94, 118), x - 5, 224, 38, 14); q.R(C(110, 94, 118), x - 5, 10, 38, 8);
            }
            foreach (int x in new[] { 70, 410 })
            {
                q.R(C(230, 190, 80), x - 22, 30, 44, 4); q.P(C(156, 30, 50), new PL { { x - 19, 34 }, { x + 19, 34 }, { x + 19, 146 }, { x, 166 }, { x - 19, 146 } }); q.L(C(230, 190, 80), 2, new PL { { x - 16, 34 }, { x - 16, 143 }, { x, 160 }, { x + 16, 143 }, { x + 16, 34 } });
                q.P(C(240, 200, 90), new PL { { x - 11, 98 }, { x - 11, 78 }, { x - 5, 88 }, { x, 74 }, { x + 5, 88 }, { x + 11, 78 }, { x + 11, 98 } }); q.R(C(240, 200, 90), x - 11, 101, 22, 4);
                q.R(C(70, 56, 60), x - 2, 196, 4, 48); q.R(C(110, 90, 80), x - 9, 192, 18, 5); q.G(x, 180, 40, C(100, 56, 14)); q.P(C(255, 140, 40), new PL { { x - 8, 192 }, { x - 5, 178 }, { x, 164 }, { x + 6, 179 }, { x + 8, 192 } }); q.P(C(255, 230, 130), new PL { { x - 4, 192 }, { x, 175 }, { x + 4, 192 } });
            }
            q.R(C(44, 34, 52), 0, 236, 480, 34); for (int i = -9; i < 10; i++) q.L(C(66, 54, 76), 1, new PL { { 240 + i * 30, 236 }, { 240 + i * 52, 270 } }); q.R(C(66, 54, 76), 0, 250, 480, 1);
            q.P(C(150, 28, 48), new PL { { 206, 236 }, { 274, 236 }, { 306, 270 }, { 174, 270 } }); q.L(C(230, 190, 80), 1, new PL { { 210, 236 }, { 182, 270 } }); q.L(C(230, 190, 80), 1, new PL { { 270, 236 }, { 298, 270 } });
        }

        static void Mushrooms(Brush q, PyRandom rnd)
        {
            q.Sky(C(8, 6, 28), C(22, 26, 70), C(34, 74, 104), 270);
            for (int i = 0; i < 14; i++) { int x = rnd.Range(480), h = rnd.Range(60, 160); q.R(C(18, 30, 66), x - 2, 250 - h, 5, h); q.P(C(26, 44, 86), new PL { { x - 22, 252 - h }, { x - 14, 238 - h }, { x, 232 - h }, { x + 14, 238 - h }, { x + 22, 252 - h } }); }
            void Shroom(double x, double y, double h, double w, Col c, double lean)
            {
                q.G(x + lean, y - h, w * 1.7, Mix(INK, c, 0.3));
                q.P(C(196, 206, 214), new PL { { x - w * 0.16, y }, { x - w * 0.11 + lean, y - h }, { x + w * 0.11 + lean, y - h }, { x + w * 0.2, y } }); q.P(C(130, 144, 170), new PL { { x + w * 0.05, y }, { x + w * 0.03 + lean, y - h }, { x + w * 0.11 + lean, y - h }, { x + w * 0.2, y } });
                double cx = x + lean, cy = y - h; var cap = new PL(); for (int i = 0; i <= 12; i++) { double a = PI + PI * i / 12; cap.Add(cx + Cos(a) * w, cy + 4 + Sin(a) * w * 0.72); } q.P(c, cap);
                q.P(Mix(c, INK, 0.45), new PL { { cx - w, cy + 4 }, { cx + w, cy + 4 }, { cx + w * 0.7, cy + 9 }, { cx - w * 0.7, cy + 9 } }); for (int i = -3; i < 4; i++) q.R(Mix(c, CREAM, 0.5), cx + i * w * 0.2, cy + 5, 1, 4);
                foreach (var (dx, dy, r) in new[] { (-0.5, -0.2, 0.13), (0.05, -0.5, 0.16), (0.5, -0.22, 0.1), (-0.15, -0.14, 0.08), (0.28, -0.1, 0.07) }) q.O(Mix(c, CREAM, 0.72), cx + dx * w, cy + dy * w + 2, Max(1, r * w));
            }
            Shroom(54, 262, 156, 52, C(230, 70, 110), 8); Shroom(424, 262, 170, 56, C(60, 190, 200), -8); Shroom(110, 264, 84, 30, C(120, 230, 150), 6); Shroom(372, 264, 78, 28, C(240, 150, 70), -4); Shroom(16, 264, 72, 24, C(150, 110, 240), -4); Shroom(464, 264, 86, 26, C(230, 90, 200), 4); Shroom(146, 266, 34, 15, C(90, 200, 240), 0); Shroom(334, 266, 30, 14, C(200, 120, 250), 0); Shroom(204, 268, 14, 9, C(240, 150, 70), 0); Shroom(282, 268, 16, 10, C(120, 230, 150), 0);
            q.P(C(12, 28, 40), new PL { { 0, 258 }, { 130, 264 }, { 260, 260 }, { 380, 265 }, { 480, 257 }, { 480, 270 }, { 0, 270 } });
            for (int i = 0; i < 70; i++) { int x = rnd.Range(480), y = rnd.Range(250); Col c = rnd.Value() < 0.5 ? C(130, 255, 220) : C(255, 190, 240); if (i < 14) q.G(x, y, 5, Mix(INK, c, 0.25)); q.R(c, x, y, 1 + i % 2, 1 + i % 2); }
        }

        static void Windmills(Brush q, PyRandom rnd)
        {
            q.Sky(C(110, 62, 112), C(240, 134, 96), C(255, 224, 140), 206);
            q.G(240, 176, 90, C(60, 44, 20)); q.O(C(255, 246, 200), 240, 180, 32);
            for (int i = 0; i < 16; i++) { int x = rnd.Range(-30, 440), y = rnd.Range(20, 130), w = rnd.Range(40, 120); q.R(C(255, 178, 130), x, y, w, 3); q.R(C(220, 120, 110), x + 10, y + 3, w - 22, 2); }
            q.P(C(170, 92, 92), new PL { { 0, 196 }, { 100, 184 }, { 230, 202 }, { 360, 184 }, { 480, 198 }, { 480, 270 }, { 0, 270 } });
            void Mill(double x, double y, double k, double a)
            {
                q.P(C(110, 58, 66), new PL { { x - 20 * k, y }, { x - 12 * k, y - 78 * k }, { x + 12 * k, y - 78 * k }, { x + 20 * k, y } }); q.P(C(236, 196, 160), new PL { { x - 20 * k, y }, { x - 12 * k, y - 78 * k }, { x + 2 * k, y - 78 * k }, { x + 4 * k, y } }); q.P(C(84, 40, 56), new PL { { x - 16 * k, y - 76 * k }, { x, y - 98 * k }, { x + 16 * k, y - 76 * k } });
                q.R(C(84, 40, 56), x - 5 * k, y - 20 * k, 10 * k, 20 * k); q.R(C(255, 220, 130), x - 4 * k, y - 52 * k, 7 * k, 8 * k);
                for (int i = 0; i < 4; i++) { double b = a + i * PI / 2, dx = Cos(b), dy = Sin(b), cx = x, cy = y - 80 * k; q.P(C(250, 232, 206), new PL { { cx + dx * 12 * k, cy + dy * 12 * k }, { cx + dx * 60 * k, cy + dy * 60 * k }, { cx + dx * 60 * k - dy * 13 * k, cy + dy * 60 * k + dx * 13 * k }, { cx + dx * 12 * k - dy * 13 * k, cy + dy * 12 * k + dx * 13 * k } }); for (int m = 1; m < 5; m++) q.L(C(190, 130, 110), 1, new PL { { cx + dx * 12 * m * k, cy + dy * 12 * m * k }, { cx + dx * 12 * m * k - dy * 13 * k, cy + dy * 12 * m * k + dx * 13 * k } }); q.L(C(70, 36, 50), 2, new PL { { cx, cy }, { cx + dx * 62 * k, cy + dy * 62 * k } }); }
                q.O(C(70, 36, 50), x, y - 80 * k, 4 * k);
            }
            Mill(170, 194, 0.4, 0.2); Mill(318, 192, 0.45, 0.6); Mill(62, 226, 1.25, 0.35); Mill(420, 228, 1.35, 0.7);
            for (int row = 0; row < 7; row++) { Col c = new[] { C(230, 90, 90), C(250, 190, 80), C(240, 130, 170), C(250, 236, 200) }[row % 4]; double y = 212 + row * 9; q.R(C(70 - row * 3, 84 - row * 4, 60), 0, y, 480, 10); for (int x = row % 2 * 4; x < 480; x += 7 + row) { int j = rnd.Range(3); q.R(C(60, 110, 60), x + 1, y + 3 + j, 1, 5); q.R(c, x, y + j, 3 + row / 3, 3 + row / 4); } }
        }

        static void Computer(Brush q, PyRandom rnd)
        {
            q.Sky(C(2, 14, 16), C(4, 34, 32), C(6, 52, 44), 270);
            Col wire = C(24, 110, 84), hot = C(110, 255, 180);
            for (int i = 0; i < 64; i++)
            {
                double x = rnd.Range(480) / 8 * 8, y = rnd.Range(270) / 8 * 8; var pts = new PL { { x, y } };
                for (int k = 0; k < 4; k++) { int way = rnd.Range(4), n = rnd.Range(2, 7) * 8; if (way == 0) x += n; else if (way == 1) x -= n; else if (way == 2) y += n; else { x += n / 2; y += n / 2; } pts.Add(x, y); }
                q.L(i % 6 == 0 ? C(60, 200, 140) : wire, 1, pts); q.O(i % 6 == 0 ? hot : wire, x, y, 2, 1);
            }
            foreach (int left in new[] { 0, 366 })
            {
                q.R(C(6, 18, 20), left, 8, 114, 254); q.R(C(20, 60, 54), left, 8, 114, 2); q.R(C(20, 60, 54), left + (left == 0 ? 112 : 0), 8, 2, 254);
                for (int row = 0; row < 9; row++)
                {
                    int y = 16 + row * 27;
                    q.R(C(14, 38, 38), left + 6, y, 102, 23); q.R(C(28, 74, 66), left + 6, y, 102, 1);
                    if (row % 3 == 1)
                    {
                        q.R(C(4, 24, 20), left + 10, y + 4, 60, 15); var wave = new PL(); for (int k = 0; k < 15; k++) wave.Add(left + 11 + k * 4, y + 11 + Sin(k * 1.1 + row) * 5); q.L(hot, 1, wave);
                    }
                    else for (int k = 0; k < 8; k++) q.R(C(4, 20, 20), left + 10 + k * 8, y + 4, 5, 15);
                    for (int k = 0; k < 8; k++) { Col c = rnd.Value() < 0.5 ? hot : rnd.Value() < 0.4 ? C(255, 180, 70) : rnd.Value() < 0.2 ? C(255, 80, 90) : C(20, 70, 60); q.R(c, left + 78 + k % 4 * 7, y + 6 + k / 4 * 8, 3, 3); }
                }
                q.G(left + 57, 135, 90, C(2, 18, 12));
            }
            for (int i = 0; i < 26; i++) { int x = 126 + i * 9, y = rnd.Range(-20, 60); for (int k = 0; k < 12; k++) q.R(Mix(hot, C(4, 34, 32), k / 12.0), x, y + 100 - k * 8 + rnd.Range(0, 130), rnd.Value() < 0.5 ? 1 : 3, 5); }
            q.R(C(4, 20, 20), 0, 262, 480, 8); for (int x = 0; x < 480; x += 12) q.R(hot, x, 262, 6, 1);
        }
    }
}
