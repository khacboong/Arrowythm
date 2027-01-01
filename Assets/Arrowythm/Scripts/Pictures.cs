// The background pictures: one for each song and one for each boss.
using System;
using System.Collections.Generic;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    public static class Pictures
    {
        /// <summary>Maps 1-9: neon rooftops.</summary>
        static void City(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(16, 10, 38), new Col(52, 20, 78), new Col(142, 44, 104), 270);
            for (int i = 0; i < 50; i++)
            {
                q.R(new Col(190, 160, 210), rnd.Range(480), rnd.Range(90), 1, 1);
            }
            foreach (var (a, b, c) in new (int, int, int)[] { (40, -30, 60), (330, 250, 320), (452, 420, 480) })
            {
                q.D(new Col(112, 62, 138), 4, new PL { { a - 2, 230 }, { b, 0 }, { c, 0 }, { a + 2, 230 } });
            }
            for (int i2 = 0; i2 < 17; i2++)
            {
                int x = -8 + (i2 * 30);
                int h = 60 + rnd.Range(80);
                q.R(new Col(58, 24, 82), x, 250 - h, 26, h);
                if (Mod(i2, 3) == 0)
                {
                    q.R(new Col(58, 24, 82), x + 12, 230 - h, 2, 20);
                }
                for (int k = 0; k < 6; k++)
                {
                    q.R(new Col(168, 74, 128), (x + 4) + rnd.Range(18), (256 - h) + rnd.Range(h), 2, 2);
                }
            }
            foreach (var (i3, (x2, w, h2)) in Each(new (int, int, int)[] { (-6, 60, 176), (56, 38, 132), (96, 44, 206), (146, 40, 104), (300, 42, 112), (344, 40, 190), (386, 44, 146), (432, 60, 214) }))
            {
                int y = 262 - h2;
                q.R(new Col(26, 14, 46), x2, y, w, h2);
                q.R(new Col(46, 24, 74), x2, y, 3, h2);
                if (Mod(i3, 4) == 0)
                {
                    q.P(new Col(26, 14, 46), new PL { { x2, y }, { x2 + (w / 2.0), y - 22 }, { x2 + w, y } });
                    q.L(new Col(26, 14, 46), 2, new PL { { x2 + (w / 2.0), y - 22 }, { x2 + (w / 2.0), y - 40 } });
                    q.R(new Col(255, 90, 110), (x2 + (w / 2.0)) - 1, y - 42, 3, 3);
                }
                else
                {
                    if (Mod(i3, 4) == 1)
                    {
                        q.R(new Col(26, 14, 46), x2 + 6, y - 8, w - 12, 8);
                        q.R(new Col(26, 14, 46), x2 + 12, y - 16, w - 24, 8);
                    }
                    else
                    {
                        if (Mod(i3, 4) == 2)
                        {
                            q.R(new Col(20, 10, 36), x2 + 10, y - 18, 22, 14);
                            q.P(new Col(20, 10, 36), new PL { { x2 + 8, y - 18 }, { x2 + 21, y - 27 }, { x2 + 34, y - 18 } });
                            q.L(new Col(20, 10, 36), 2, new PL { { x2 + 13, y - 4 }, { x2 + 13, y } });
                            q.L(new Col(20, 10, 36), 2, new PL { { x2 + 29, y - 4 }, { x2 + 29, y } });
                        }
                    }
                }
                for (int wy = y + 8; wy < 246; wy += 10)
                {
                    for (int wx = x2 + 7; wx < ((x2 + w) - 6); wx += 8)
                    {
                        int k2 = rnd.Range(12);
                        if (k2 < 5)
                        {
                            q.R((k2 < 3) ? new Col(236, 180, 96) : ((k2 == 3) ? new Col(92, 190, 210) : new Col(226, 96, 160)), wx, wy, 4, 5);
                        }
                    }
                }
            }
            q.G(118, 96, 30, new Col(50, 10, 34));
            q.R(new Col(18, 8, 32), 108, 66, 20, 62);
            q.L(new Col(255, 86, 160), 2, new PL { { 109, 67 }, { 126, 67 }, { 126, 126 }, { 109, 126 }, { 109, 67 } });
            for (int i4 = 0; i4 < 4; i4++)
            {
                q.R(new Col(110, 236, 236), 113, 73 + (i4 * 13), 9, 3);
                q.R(new Col(110, 236, 236), 113 + (Mod(i4, 2) * 6), 76 + (i4 * 13), 3, 5);
            }
            q.G(364, 58, 26, new Col(8, 36, 42));
            q.O(new Col(18, 8, 32), 364, 58, 17);
            q.O(new Col(98, 226, 232), 364, 58, 17, 2);
            q.L(new Col(255, 206, 90), 3, new PL { { 354, 62 }, { 362, 52 }, { 366, 62 }, { 374, 50 } });
            q.L(new Col(255, 86, 160), 2, new PL { { 0, 196 }, { 34, 196 }, { 40, 190 }, { 34, 184 }, { 0, 184 } });
            q.L(new Col(98, 226, 232), 2, new PL { { 448, 78 }, { 470, 78 }, { 470, 92 }, { 448, 92 }, { 448, 106 }, { 470, 106 } });
            q.R(new Col(12, 8, 24), 0, 250, 480, 20);
            q.R(new Col(70, 34, 88), 0, 250, 480, 1);
            for (int x3 = 6; x3 < 480; x3 += 18)
            {
                q.R(new Col(12, 8, 24), x3, 240, 2, 10);
            }
            q.R(new Col(12, 8, 24), 0, 239, 480, 2);
        }

        /// <summary>Maps 11-19: inside the bell tower.</summary>
        static void Tower(Brush q, PyRandom rnd)
        {
            q.R(new Col(22, 34, 48), 0, 0, 480, 270);
            for (int y = 0; y < 236; y += 12)
            {
                for (int x = -24 + (Mod(Fdiv(y, 12), 2) * 14); x < 480; x += 28)
                {
                    q.R(Mix(new Col(30, 46, 62), new Col(40, 58, 72), rnd.Value()), x, y, 26, 10);
                }
            }
            q.O(new Col(14, 22, 34), 240, 64, 66);
            Col[] cols = new Col[] { new Col(58, 120, 150), new Col(170, 120, 54), new Col(130, 54, 84), new Col(62, 132, 104) };
            for (int i = 0; i < 12; i++)
            {
                double a = (i * PI) / 6;
                q.P(cols[Mod(i, 4)], new PL { Polar(240, 64, a + 0.05, 24), Polar(240, 64, a + 0.05, 58), Polar(240, 64, a + 0.26, 63), Polar(240, 64, a + 0.47, 58), Polar(240, 64, a + 0.47, 24) });
            }
            q.O(new Col(190, 150, 80), 240, 64, 20);
            q.O(new Col(14, 22, 34), 240, 64, 12, 2);
            foreach (var x2 in new int[] { 62, 418 })
            {
                q.G(x2, 84, 60, new Col(18, 26, 20));
                q.R(new Col(14, 22, 34), x2 - 30, 44, 60, 128);
                q.O(new Col(14, 22, 34), x2, 46, 30);
                for (int i2 = 0; i2 < 3; i2++)
                {
                    for (int k = 0; k < 7; k++)
                    {
                        q.R(cols[Mod(((i2 * 3) + (k * 2)) + x2, 4)], (x2 - 25) + (i2 * 17), 50 + (k * 17), 15, 15);
                    }
                }
                q.P(new Col(190, 150, 80), new PL { { x2 - 25, 46 }, { x2 - 18, 32 }, { x2 - 2, 22 }, { x2 - 2, 46 } });
                q.P(new Col(170, 90, 70), new PL { { x2 + 25, 46 }, { x2 + 18, 32 }, { x2 + 2, 22 }, { x2 + 2, 46 } });
                q.P(new Col(226, 196, 120), new PL { { x2, 84 }, { x2 + 9, 98 }, { x2, 112 }, { x2 - 9, 98 } });
                q.R(new Col(62, 82, 96), x2 - 34, 172, 68, 6);
            }
            q.D(new Col(120, 132, 110), 3, new PL { { 34, 60 }, { 88, 60 }, { 206, 238 }, { 110, 238 } });
            q.D(new Col(120, 132, 110), 3, new PL { { 392, 60 }, { 446, 60 }, { 370, 238 }, { 274, 238 } });
            foreach (var x3 in new int[] { 134, 346 })
            {
                q.R(new Col(52, 70, 86), x3 - 11, 0, 22, 236);
                q.R(new Col(76, 98, 112), x3 - 8, 0, 4, 236);
                q.R(new Col(34, 48, 62), x3 + 5, 0, 6, 236);
                q.P(new Col(76, 98, 112), new PL { { x3 - 20, 0 }, { x3 + 20, 0 }, { x3 + 12, 14 }, { x3 - 12, 14 } });
                q.P(new Col(76, 98, 112), new PL { { x3 - 12, 226 }, { x3 + 12, 226 }, { x3 + 18, 238 }, { x3 - 18, 238 } });
            }
            foreach (var (x4, y2) in new (int, int)[] { (164, 176), (178, 128), (304, 150), (318, 196) })
            {
                q.L(new Col(150, 116, 74), 2, new PL { { x4, 0 }, { x4, y2 } });
                q.R(new Col(180, 64, 60), x4 - 2, y2 - 14, 6, 16);
            }
            q.R(new Col(46, 32, 36), 0, 236, 480, 34);
            for (int x5 = -200; x5 < 700; x5 += 34)
            {
                q.L(new Col(30, 20, 26), 1, new PL { { 240 + ((x5 - 240) * 0.8), 236 }, { x5, 270 } });
            }
            q.R(new Col(96, 68, 58), 0, 236, 480, 2);
            foreach (var (x6, h) in new (int, int)[] { (12, 18), (24, 11), (108, 14), (370, 12), (458, 19), (468, 10) })
            {
                q.G(x6, 238 - h, 18, new Col(56, 34, 10));
                q.R(new Col(226, 212, 184), x6 - 2, 242 - h, 5, h);
                q.P(new Col(255, 190, 80), new PL { { x6 - 2, 241 - h }, { x6 + 1, 233 - h }, { x6 + 3, 241 - h } });
            }
        }

        /// <summary>Maps 21-29: the sea in a storm.</summary>
        static void Storm(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(8, 16, 30), new Col(18, 40, 58), new Col(54, 88, 100), 156);
            for (int i = 0; i < 34; i++)
            {
                int x = rnd.Range(-20, 500);
                int y = rnd.Range(-6, 34);
                int r = rnd.Range(14, 34);
                q.O(new Col(14, 24, 40), x, y, r);
                q.O(new Col(26, 42, 60), x - 3, y - 5, r * 0.7);
            }
            q.G(430, 70, 60, new Col(26, 34, 40));
            q.L(new Col(206, 232, 240), 3, new PL { { 436, 34 }, { 424, 62 }, { 434, 66 }, { 416, 100 }, { 426, 104 }, { 410, 150 } });
            q.L(new Col(206, 232, 240), 1, new PL { { 424, 82 }, { 446, 104 }, { 440, 122 } });
            q.D(new Col(168, 160, 110), 4, new PL { { 104, 74 }, { 480, 20 }, { 480, 66 }, { 104, 84 } });
            q.P(new Col(14, 20, 30), new PL { { 0, 158 }, { 0, 128 }, { 34, 118 }, { 70, 122 }, { 112, 116 }, { 138, 140 }, { 160, 158 } });
            q.P(new Col(150, 156, 160), new PL { { 91, 118 }, { 117, 118 }, { 112, 86 }, { 96, 86 } });
            q.P(new Col(140, 52, 56), new PL { { 92, 110 }, { 116, 110 }, { 114, 100 }, { 94, 100 } });
            q.R(new Col(30, 38, 50), 93, 82, 22, 4);
            q.G(104, 78, 22, new Col(70, 60, 24));
            q.R(new Col(255, 236, 160), 98, 72, 12, 10);
            q.P(new Col(140, 52, 56), new PL { { 95, 72 }, { 113, 72 }, { 104, 62 } });
            for (int i2 = 0; i2 < 7; i2++)
            {
                int y2 = 152 + (i2 * 17);
                double amp = 3 + (i2 * 1.6);
                Col c = Mix(new Col(30, 62, 78), new Col(8, 20, 34), i2 / 7.0);
                var l0 = new PL();
                for (int x2 = 0; x2 < 492; x2 += 6)
                {
                    l0.Add(new V(x2, (y2 + (Sin((x2 * (0.075 - (i2 * 0.006))) + (i2 * 2.1)) * amp)) - (Abs(Sin((x2 * 0.02) + i2)) * amp)));
                }
                PL top = l0;
                q.P(c, new PL { top, { 486, 270 }, { 0, 270 } });
                if (i2 == 2)
                {
                    q.P(new Col(12, 16, 26), new PL { { 352, 186 }, { 424, 172 }, { 418, 194 }, { 366, 202 } });
                    q.L(new Col(12, 16, 26), 3, new PL { { 380, 186 }, { 366, 124 } });
                    q.L(new Col(12, 16, 26), 3, new PL { { 402, 180 }, { 392, 128 } });
                    q.P(new Col(126, 140, 146), new PL { { 367, 128 }, { 352, 142 }, { 356, 168 }, { 376, 170 } });
                    q.P(new Col(104, 118, 126), new PL { { 393, 132 }, { 380, 146 }, { 384, 168 }, { 400, 168 } });
                    q.R(new Col(255, 206, 110), 410, 180, 4, 4);
                }
                for (int k = 0; k < (12 + (i2 * 3)); k++)
                {
                    int x3 = rnd.Range(480);
                    q.R(Mix(new Col(150, 190, 196), c, 0.35 + (rnd.Value() * 0.4)), x3, (((y2 + (Sin((x3 * (0.075 - (i2 * 0.006))) + (i2 * 2.1)) * amp)) - (Abs(Sin((x3 * 0.02) + i2)) * amp)) + 1) + rnd.Range(3), 4 + rnd.Range(10), 1);
                }
            }
            foreach (var (x4, h) in new (int, int)[] { (16, 60), (44, 46), (440, 40), (466, 56) })
            {
                q.R(new Col(20, 16, 24), x4, 270 - h, 9, h);
                q.R(new Col(52, 42, 48), x4, 270 - h, 9, 3);
            }
            q.L(new Col(52, 42, 48), 2, new PL { { 20, 218 }, { 32, 232 }, { 48, 230 } });
            q.L(new Col(52, 42, 48), 2, new PL { { 444, 236 }, { 456, 238 }, { 470, 220 } });
            for (int i3 = 0; i3 < 150; i3++)
            {
                int x5 = rnd.Range(500);
                int y3 = rnd.Range(270);
                q.L(new Col(62, 90, 108), 1, new PL { { x5, y3 }, { x5 - 4, y3 + 9 } });
            }
        }

        /// <summary>Maps 31-39: the fair at midnight.</summary>
        static void Fair(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(10, 8, 26), new Col(28, 16, 52), new Col(76, 30, 74), 270);
            Col[] fire = new Col[] { new Col(250, 120, 90), new Col(120, 220, 170), new Col(250, 210, 110), new Col(150, 140, 250) };
            foreach (var (i, (x, y, r)) in Each(new (int, int, int)[] { (58, 44, 34), (212, 30, 24), (300, 46, 20), (150, 66, 16) }))
            {
                q.G(x, y, r, Mix(INK, fire[i], 0.25));
                for (int k = 0; k < 14; k++)
                {
                    double a = (k * PI) / 7;
                    q.L(Mix(fire[i], INK, 0.45), 1, new PL { Polar(x, y, a, r * 0.35), Polar(x, y, a, r * 0.8) });
                    V b = Polar(x, y, a, r);
                    q.R(fire[i], b.x, b.y, 2, 2);
                }
            }
            q.L(new Col(52, 40, 84), 5, new PL { { 408, 118 }, { 372, 252 } });
            q.L(new Col(52, 40, 84), 5, new PL { { 408, 118 }, { 444, 252 } });
            q.O(new Col(86, 64, 122), 408, 118, 88, 4);
            q.O(new Col(62, 46, 96), 408, 118, 70, 2);
            for (int i2 = 0; i2 < 12; i2++)
            {
                double a2 = ((i2 * PI) / 6) + 0.2;
                V b2 = Polar(408, 118, a2, 86);
                q.L(new Col(62, 46, 96), 1, new PL { { 408, 118 }, b2 });
                q.R(fire[Mod(i2, 4)], b2.x - 7, b2.y + 1, 14, 10);
                q.R(new Col(255, 236, 170), b2.x - 4, b2.y + 3, 8, 4);
                q.P(Mix(fire[Mod(i2, 4)], INK, 0.3), new PL { { b2.x - 8, b2.y + 1 }, { b2.x, b2.y - 5 }, { b2.x + 8, b2.y + 1 } });
            }
            q.O(new Col(250, 210, 110), 408, 118, 8);
            var l0 = new PL();
            for (int x2 = 0; x2 < 330; x2 += 6)
            {
                l0.Add(new V(x2, (150 - (Sin((x2 * 0.034) + 0.4) * 44)) - (x2 * 0.05)));
            }
            PL rail = l0;
            for (int x3 = 6; x3 < 326; x3 += 20)
            {
                q.L(new Col(44, 32, 72), 2, new PL { { x3, (150 - (Sin((x3 * 0.034) + 0.4) * 44)) - (x3 * 0.05) }, { x3, 250 } });
            }
            for (int x4 = 6; x4 < 306; x4 += 40)
            {
                q.L(new Col(44, 32, 72), 1, new PL { { x4, 250 }, { x4 + 20, 170 } });
            }
            q.L(new Col(210, 80, 110), 3, new PL { rail });
            for (int i3 = 0; i3 < 4; i3++)
            {
                int x5 = 24 + (i3 * 15);
                double y2 = (150 - (Sin((x5 * 0.034) + 0.4) * 44)) - (x5 * 0.05);
                q.R(fire[Mod(i3 + 2, 4)], x5 - 6, y2 - 10, 12, 8);
            }
            foreach (var (t, (x6, w, h)) in Each(new (int, int, int)[] { (-24, 116, 74), (104, 92, 58), (286, 96, 60), (392, 116, 70) }))
            {
                var (a3, b3) = (Mod(t, 2) == 0) ? (new Col(168, 44, 74), new Col(206, 190, 170)) : (new Col(44, 110, 116), new Col(206, 190, 170));
                a3 = Mix(a3, INK, 0.25);
                b3 = Mix(b3, INK, 0.35);
                int y3 = 256 - h;
                double m = x6 + (w / 2.0);
                for (int i4 = 0; i4 < 6; i4++)
                {
                    double x0 = x6 + ((i4 * w) / 6.0);
                    double x1 = x6 + (((i4 + 1) * w) / 6.0);
                    q.P(Mod(i4, 2) != 0 ? a3 : b3, new PL { { m, y3 }, { x1, y3 + (h * 0.5) }, { x0, y3 + (h * 0.5) } });
                    q.R(Mod(i4, 2) != 0 ? b3 : a3, x0, y3 + (h * 0.5), (w / 6.0) + 1, h * 0.5);
                }
                q.P(new Col(16, 8, 24), new PL { { m, y3 + (h * 0.55) }, { m + 12, 258 }, { m - 12, 258 } });
                q.L(new Col(206, 190, 170), 1, new PL { { m, y3 }, { m, y3 - 12 } });
                q.P(fire[t], new PL { { m + 1, y3 - 12 }, { m + 12, y3 - 8 }, { m + 1, y3 - 4 } });
            }
            for (int x7 = 0; x7 < 480; x7 += 10)
            {
                double y4 = (196 + (Abs(Mod(x7, 120) - 60) * -0.3)) + 12;
                q.R(fire[Mod(Fdiv(x7, 10), 4)], x7, y4, 3, 3);
            }
            q.R(new Col(20, 12, 30), 0, 254, 480, 16);
            for (int i5 = 0; i5 < 70; i5++)
            {
                q.R(Mix(fire[Mod(i5, 4)], INK, 0.4), rnd.Range(480), rnd.Range(255, 269), 2, 1);
            }
        }

        /// <summary>Maps 41-49: the empty street, seen from the middle of it.</summary>
        static void Street(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(34, 36, 54), new Col(62, 64, 84), new Col(112, 108, 118), 158);
            q.R(new Col(38, 38, 54), 0, 158, 480, 112);
            q.O(new Col(142, 136, 140), 240, 124, 26);
            q.P(new Col(58, 58, 74), new PL { { 0, 270 }, { 228, 152 }, { 252, 152 }, { 480, 270 } });
            for (int i = 0; i < 9; i++)
            {
                double y = 154 + ((i * i) * 1.8);
                q.L(new Col(44, 44, 60), 1, new PL { { 240 - ((y - 150) * 1.95), y }, { 240 + ((y - 150) * 1.95), y } });
            }
            for (int i2 = -5; i2 < 6; i2++)
            {
                q.L(new Col(44, 44, 60), 1, new PL { { 240 + (i2 * 2), 153 }, { 240 + (i2 * 42), 270 } });
            }
            q.P(new Col(92, 94, 114), new PL { { 150, 236 }, { 206, 230 }, { 222, 238 }, { 176, 246 } });
            double[] size = new double[] { 1.25, 0.86, 0.6, 0.42, 0.29, 0.2, 0.13 };
            for (int i3 = 5; i3 > -1; i3--)
            {
                foreach (var s in new int[] { -1, 1 })
                {
                    double a = size[i3];
                    double b = size[(i3 + 1)] * 1.04;
                    int tall = 150 + Mod((i3 * 53) + ((s + 1) * 37), 50);
                    Col c = Mix(new Col(30, 30, 46), new Col(96, 92, 106), i3 / 6.5);
                    double xa = 240 + ((s * 230) * a);
                    double xb = 240 + ((s * 230) * b);
                    double ya = 150 - (tall * a);
                    double yb = 150 - (tall * b);
                    double za = 150 + (118 * a);
                    double zb = 150 + (118 * b);
                    q.P(Mix(c, INK, 0.35), new PL { { xa, ya }, { xb, yb }, { (xa + xb) / 2, ((ya + yb) / 2) - ((58 * (a + b)) / 2) } });
                    q.P(c, new PL { { xa, ya }, { xb, yb }, { xb, zb }, { xa, za } });
                    q.L(Mix(c, INK, 0.45), 2, new PL { { xb, yb }, { xb, zb } });
                    foreach (var (u, v) in new (double, double)[] { (0.2, 0.24), (0.62, 0.24), (0.2, 0.52), (0.62, 0.52) })
                    {
                        double x0 = xa + ((xb - xa) * u);
                        double x1 = xa + ((xb - xa) * (u + 0.2));
                        double k0 = a + ((b - a) * u);
                        double k1 = a + ((b - a) * (u + 0.2));
                        double y0 = (150 - (tall * k0)) + (((tall + 118) * k0) * v);
                        double y1 = (150 - (tall * k1)) + (((tall + 118) * k1) * v);
                        double h0 = 44 * k0;
                        double h1 = 44 * k1;
                        bool lit = (i3 == 2) && (s == 1) && (u < 0.5) && (v < 0.3);
                        q.P(lit ? new Col(250, 206, 120) : new Col(14, 14, 26), new PL { { x0, y0 }, { x1, y1 }, { x1, y1 + h1 }, { x0, y0 + h0 } });
                        if (!(lit) && (i3 < 4))
                        {
                            q.L(Mix(c, new Col(150, 130, 120), 0.35), (i3 < 2) ? 2 : 1, new PL { { x0, y0 + (h0 * 0.25) }, { x1, y1 + (h1 * 0.7) } });
                            q.L(Mix(c, new Col(150, 130, 120), 0.35), (i3 < 2) ? 2 : 1, new PL { { x0, y0 + (h0 * 0.8) }, { x1, y1 + (h1 * 0.35) } });
                        }
                    }
                    double x02 = xa + ((xb - xa) * 0.42);
                    double x12 = xa + ((xb - xa) * 0.58);
                    q.P(new Col(14, 14, 26), new PL { { x02, 150 + ((30 * (a + b)) / 2) }, { x12, 150 + ((30 * (a + b)) / 2) }, { x12, 150 + (118 * (a + ((b - a) * 0.58))) }, { x02, 150 + (118 * (a + ((b - a) * 0.42))) } });
                }
            }
            foreach (var (x, h, d) in new (int, int, int)[] { (112, 118, 1), (374, 96, -1) })
            {
                q.L(new Col(16, 16, 28), 3, new PL { { x, 240 }, { x, 240 - h } });
                q.L(new Col(16, 16, 28), 2, new PL { { x, 240 - h }, { x + (d * 12), 236 - h } });
                q.P(new Col(16, 16, 28), new PL { { (x + (d * 12)) - 6, 238 - h }, { (x + (d * 12)) + 6, 238 - h }, { (x + (d * 12)) + 4, 252 - h }, { (x + (d * 12)) - 4, 252 - h } });
                q.R(new Col(74, 76, 92), (x + (d * 12)) - 2, 241 - h, 4, 8);
            }
            q.L(new Col(18, 18, 30), 5, new PL { { 24, 270 }, { 30, 214 }, { 20, 170 } });
            q.L(new Col(18, 18, 30), 3, new PL { { 30, 214 }, { 52, 184 }, { 56, 160 } });
            q.L(new Col(18, 18, 30), 2, new PL { { 26, 194 }, { 6, 172 } });
            q.L(new Col(18, 18, 30), 2, new PL { { 46, 192 }, { 68, 178 } });
            for (int i4 = 0; i4 < 150; i4++)
            {
                q.R(new Col(176, 176, 192), rnd.Range(480), rnd.Range(270), 1 + Fdiv(Mod(i4, 3), 2), 1 + Fdiv(Mod(i4, 3), 2));
            }
        }

        /// <summary>Lumora: a theatre with the lights on.</summary>
        static void Stage(Brush q, PyRandom rnd)
        {
            q.R(new Col(30, 12, 40), 0, 0, 480, 270);
            for (int i = 0; i < 60; i++)
            {
                q.R(new Col(118, 88, 150), rnd.Range(120, 360), rnd.Range(30, 190), 2, 2);
            }
            foreach (var (x, y, r) in new (int, int, int)[] { (156, 74, 18), (326, 88, 13), (240, 44, 24) })
            {
                q.L(new Col(120, 100, 130), 1, new PL { { x, 0 }, { x, y - r } });
                q.O(new Col(214, 170, 90), x, y, r);
                q.O(new Col(30, 12, 40), x + (r * 0.45), y - (r * 0.2), r * 0.8);
            }
            foreach (var (x2, y2) in new (int, int)[] { (186, 112), (298, 130), (206, 150) })
            {
                q.L(new Col(120, 100, 130), 1, new PL { { x2, 0 }, { x2, y2 } });
                q.P(new Col(214, 170, 90), new PL { { x2, y2 - 8 }, { x2 + 3, y2 - 2 }, { x2 + 9, y2 }, { x2 + 3, y2 + 3 }, { x2, y2 + 9 }, { x2 - 3, y2 + 3 }, { x2 - 9, y2 }, { x2 - 3, y2 - 2 } });
            }
            q.P(new Col(92, 52, 44), new PL { { 0, 270 }, { 0, 214 }, { 480, 214 }, { 480, 270 } });
            for (int i2 = -9; i2 < 10; i2++)
            {
                q.L(new Col(58, 30, 32), 1, new PL { { 240 + (i2 * 22), 214 }, { 240 + (i2 * 44), 270 } });
            }
            q.R(new Col(140, 86, 60), 0, 214, 480, 2);
            foreach (var (a, b) in new (int, int)[] { (132, 60), (348, 420), (240, 240) })
            {
                q.D(new Col(206, 160, 120), 3, new PL { { a - 6, 16 }, { a + 6, 16 }, { b + 46, 250 }, { b - 46, 250 } });
            }
            foreach (var s in new int[] { 0, 1 })
            {
                for (int i3 = 0; i3 < 9; i3++)
                {
                    int x3 = (s == 0) ? (i3 * 13) : (467 - (i3 * 13));
                    int w = 13;
                    Col c = new Col[] { new Col(128, 22, 48), new Col(164, 34, 62), new Col(96, 14, 40) }[Mod(i3, 3)];
                    int drop = 232 - (Abs(i3 - 2) * 2);
                    q.R(c, x3, 0, w, drop);
                    q.R(Mix(c, new Col(255, 160, 150), 0.25), x3 + 4, 0, 2, drop);
                    q.R(new Col(214, 170, 90), x3, drop - 5, w, 4);
                }
                int x4 = (s == 0) ? 100 : 380;
                q.P(new Col(96, 14, 40), new PL { { x4, 0 }, { x4 + ((s == 0) ? 20 : -20), 0 }, { x4 + ((s == 0) ? 6 : -6), 120 }, { x4, 150 } });
                q.R(new Col(214, 170, 90), (s == 0) ? 92 : 362, 142, 26, 6);
                q.O(new Col(214, 170, 90), (s == 0) ? 112 : 368, 156, 5);
            }
            for (int i4 = 0; i4 < 9; i4++)
            {
                q.O(new Col(164, 34, 62), 24 + (i4 * 54), 6, 30);
                q.O(new Col(214, 170, 90), 24 + (i4 * 54), 6, 30, 2);
                q.O(new Col(128, 22, 48), 24 + (i4 * 54), 2, 22);
            }
            q.R(new Col(96, 14, 40), 0, 0, 480, 8);
            for (int i5 = 0; i5 < 16; i5++)
            {
                q.G(15 + (i5 * 30), 242, 12, new Col(52, 36, 14));
                q.R(new Col(255, 232, 160), 12 + (i5 * 30), 240, 7, 4);
            }
            for (int i6 = 0; i6 < 26; i6++)
            {
                int x5 = (i6 * 19) + rnd.Range(6);
                int y3 = 262 + (Mod(i6, 2) * 5);
                q.O(new Col(12, 6, 20), x5, y3, 9);
                q.R(new Col(12, 6, 20), x5 - 11, y3 + 6, 22, 12);
                if (Mod(i6, 5) == 1)
                {
                    q.R(new Col(12, 6, 20), x5 - 5, y3 - 18, 10, 12);
                }
            }
        }

        /// <summary>Tolla: the top of the tower, above the clouds.</summary>
        static void Belfry(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(34, 40, 86), new Col(132, 74, 106), new Col(226, 146, 92), 210);
            for (int i = 0; i < 16; i++)
            {
                double a = -PI + ((i * PI) / 15);
                q.D(new Col(236, 178, 112), 3, new PL { { 240, 176 }, Polar(240, 176, a - 0.05, 330), Polar(240, 176, a + 0.05, 330) });
            }
            q.G(240, 160, 120, new Col(60, 34, 14));
            q.O(new Col(250, 206, 130), 240, 160, 72);
            q.O(new Col(255, 228, 166), 236, 154, 58);
            foreach (var (x, h, w) in new (int, int, int)[] { (118, 70, 9), (150, 46, 7), (336, 58, 8), (366, 84, 10), (402, 40, 6) })
            {
                q.R(new Col(84, 56, 92), x - w, 196 - h, w * 2, h + 20);
                q.P(new Col(84, 56, 92), new PL { { (x - w) - 3, 196 - h }, { (x + w) + 3, 196 - h }, { x, 168 - h } });
                q.R(new Col(255, 214, 130), x - 2, 206 - h, 4, 8);
            }
            for (int i2 = 0; i2 < 4; i2++)
            {
                Col c = Mix(new Col(214, 142, 124), new Col(70, 54, 100), i2 / 3.0);
                for (int k = 0; k < 20; k++)
                {
                    int x2 = (-10 + (k * 26)) + rnd.Range(14);
                    int r = 16 + rnd.Range(14);
                    q.O(c, x2, 204 + (i2 * 18), r);
                    q.O(Mix(c, new Col(255, 224, 190), 0.3), x2 - 3, 200 + (i2 * 18), r * 0.72);
                }
                q.R(c, 0, 206 + (i2 * 18), 480, 70);
            }
            foreach (var (x3, y) in new (int, int)[] { (92, 60), (106, 52), (120, 62), (354, 40), (370, 48), (388, 38) })
            {
                q.L(new Col(40, 30, 60), 2, new PL { { x3 - 6, y - 3 }, { x3, y }, { x3 + 6, y - 3 } });
            }
            foreach (var s in new int[] { 0, 1 })
            {
                int x4 = (s == 0) ? 0 : 450;
                q.R(new Col(44, 38, 62), x4, 0, 30, 270);
                q.R(new Col(68, 58, 84), x4 + ((s == 0) ? 24 : 0), 0, 6, 270);
                for (int y2 = 8; y2 < 270; y2 += 22)
                {
                    q.R(new Col(30, 26, 46), x4, y2, 30, 2);
                }
                for (int i3 = 0; i3 < 8; i3++)
                {
                    q.P(new Col(44, 38, 62), new PL { { (s == 0) ? 0 : 480, 0 }, Polar(240, 118, (((s == 0) ? PI : 0) + ((s == 0) ? (i3 * 0.13) : (-i3 * 0.13))) + ((s == 0) ? 0.35 : -0.35), 226), Polar(240, 118, (((s == 0) ? PI : 0) + ((s == 0) ? ((i3 * 0.13) + 0.14) : ((-i3 * 0.13) - 0.14))) + ((s == 0) ? 0.35 : -0.35), 226), { 240, 0 } });
                }
            }
            q.R(new Col(44, 38, 62), 0, 0, 480, 9);
            q.R(new Col(68, 58, 84), 0, 9, 480, 2);
            q.R(new Col(44, 38, 62), 0, 252, 480, 18);
            q.R(new Col(92, 78, 104), 0, 252, 480, 2);
            for (int x5 = 10; x5 < 480; x5 += 32)
            {
                q.R(new Col(30, 26, 46), x5, 256, 2, 14);
            }
        }

        /// <summary>Halcyon: on board the ghost ship.</summary>
        static void Deck(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(4, 14, 24), new Col(10, 40, 48), new Col(40, 100, 96), 172);
            for (int i = 0; i < 70; i++)
            {
                q.R(new Col(150, 200, 196), rnd.Range(480), rnd.Range(130), 1, 1);
            }
            q.G(100, 58, 74, new Col(18, 44, 40));
            q.O(new Col(176, 214, 196), 100, 58, 42);
            q.O(new Col(146, 188, 174), 88, 48, 9);
            q.O(new Col(146, 188, 174), 116, 72, 6);
            q.O(new Col(146, 188, 174), 112, 40, 4);
            q.R(new Col(10, 34, 44), 0, 166, 480, 50);
            for (int i2 = 0; i2 < 40; i2++)
            {
                q.R(new Col(70, 130, 122), (i2 > 16) ? rnd.Range(480) : (70 + rnd.Range(60)), 168 + rnd.Range(24), 5 + rnd.Range(12), 1);
            }
            foreach (var (x, d) in new (int, int)[] { (142, -1), (342, 1) })
            {
                for (int i3 = 0; i3 < 7; i3++)
                {
                    q.L(new Col(22, 34, 40), 1, new PL { { x, 6 + (i3 * 4) }, { x + (d * (60 + (i3 * 16))), 196 } });
                }
                for (int i4 = 0; i4 < 9; i4++)
                {
                    int y = 44 + (i4 * 18);
                    q.L(new Col(22, 34, 40), 1, new PL { { x + ((d * (y - 6)) * 0.32), y }, { x + ((d * (y - 6)) * 0.84), y } });
                }
                q.P(new Col(92, 128, 124), new PL { { x - 66, 18 }, { x + 66, 18 }, { x + 58, 52 }, { x + 62, 84 }, { x + 40, 76 }, { x + 22, 92 }, { x + 4, 78 }, { x - 18, 94 }, { x - 36, 78 }, { x - 62, 88 }, { x - 56, 50 } });
                q.P(new Col(66, 100, 100), new PL { { x + 10, 18 }, { x + 66, 18 }, { x + 58, 52 }, { x + 62, 84 }, { x + 40, 76 }, { x + 22, 60 } });
                q.L(new Col(40, 66, 68), 1, new PL { { x - 40, 20 }, { x - 34, 74 } });
                q.P(new Col(10, 40, 48), new PL { { x - 26, 40 }, { x - 14, 46 }, { x - 20, 62 }, { x - 30, 54 } });
                q.R(new Col(48, 38, 42), x - 5, 0, 10, 226);
                q.R(new Col(78, 62, 62), x - 3, 0, 2, 226);
                q.R(new Col(48, 38, 42), x - 72, 14, 144, 5);
            }
            q.P(new Col(58, 46, 48), new PL { { 0, 270 }, { 0, 214 }, { 480, 214 }, { 480, 270 } });
            for (int i5 = -12; i5 < 13; i5++)
            {
                q.L(new Col(34, 28, 32), 1, new PL { { 240 + (i5 * 26), 214 }, { 240 + (i5 * 46), 270 } });
            }
            foreach (var y2 in new int[] { 222, 234, 250 })
            {
                for (int i6 = 0; i6 < 12; i6++)
                {
                    q.R(new Col(34, 28, 32), (i6 * 44) + (Mod(y2, 7) * 5), y2, 8, 1);
                }
            }
            q.R(new Col(74, 60, 58), 0, 186, 480, 6);
            for (int x2 = 4; x2 < 480; x2 += 15)
            {
                q.P(new Col(62, 50, 50), new PL { { x2 - 2, 192 }, { x2 + 3, 192 }, { x2 + 5, 202 }, { x2 + 3, 214 }, { x2 - 2, 214 }, { x2 - 4, 202 } });
            }
            q.R(new Col(74, 60, 58), 0, 212, 480, 4);
            q.O(new Col(92, 66, 50), 424, 228, 26, 4);
            for (int i7 = 0; i7 < 8; i7++)
            {
                double a = ((i7 * PI) / 4) + 0.2;
                q.L(new Col(92, 66, 50), 3, new PL { { 424, 228 }, Polar(424, 228, a, 34) });
            }
            q.O(new Col(150, 116, 70), 424, 228, 7);
            foreach (var (x3, y3) in new (int, int)[] { (24, 178), (206, 178), (276, 178), (466, 178) })
            {
                q.G(x3, y3, 24, new Col(14, 54, 46));
                q.R(new Col(30, 26, 32), x3 - 5, y3 - 8, 11, 16);
                q.R(new Col(150, 250, 216), x3 - 3, y3 - 5, 7, 10);
            }
            foreach (var (y4, k) in new (int, int)[] { (158, 5), (176, 3), (206, 3), (244, 2) })
            {
                q.D(new Col(112, 158, 150), k, new PL { { 0, y4 }, { 480, y4 - 6 }, { 480, y4 + 6 }, { 0, y4 + 12 } });
            }
        }

        /// <summary>Marquee and Maestro: inside the hungry tent.</summary>
        static void Tent(Brush q, PyRandom rnd)
        {
            q.R(new Col(40, 14, 34), 0, 0, 480, 270);
            for (int i = 0; i < 24; i++)
            {
                double a0 = (i * PI) / 24;
                double a1 = ((i + 1) * PI) / 24;
                Col c = Mod(i, 2) != 0 ? new Col(112, 26, 48) : new Col(150, 128, 112);
                q.P(Mix(c, INK, 0.2 + (Abs(i - 11.5) * 0.02)), new PL { { 240, -34 }, Polar(240, -34, a0, 420), Polar(240, -34, a1, 420) });
                q.L(new Col(52, 16, 34), 1, new PL { { 240, -34 }, Polar(240, -34, a1, 420) });
            }
            for (int i2 = 0; i2 < 5; i2++)
            {
                int y = 168 + (i2 * 15);
                Col c2 = Mix(new Col(70, 30, 52), new Col(24, 12, 28), i2 / 5.0);
                var l0 = new PL();
                for (int x = 0; x < 490; x += 20)
                {
                    l0.Add(new V(x, (y + (Abs(x - 240) * 0.05)) + (((x - 240) * (x - 240)) * -0.0004)));
                }
                PL row = l0;
                q.P(c2, new PL { row, { 480, 270 }, { 0, 270 } });
                for (int x2 = 6 + (Mod(i2, 2) * 8); x2 < 480; x2 += 17)
                {
                    double yy = (y + (Abs(x2 - 240) * 0.05)) + (((x2 - 240) * (x2 - 240)) * -0.0004);
                    q.R(Mix(c2, new Col(190, 70, 80), 0.35), x2, yy - 9, 11, 10);
                    q.R(Mix(c2, INK, 0.4), x2 + 1, yy - 1, 9, 3);
                }
            }
            var l1 = new PL();
            for (int k = 0; k < 32; k++)
            {
                l1.Add(new V(240 + (Cos((k * PI) / 16) * 214), 262 + (Sin((k * PI) / 16) * 30)));
            }
            PL ring = l1;
            var l2 = new PL();
            for (int k2 = 0; k2 < 32; k2++)
            {
                l2.Add(new V(240 + (Cos((k2 * PI) / 16) * 200), 262 + (Sin((k2 * PI) / 16) * 24)));
            }
            PL edge = l2;
            q.P(new Col(196, 62, 70), new PL { ring });
            for (int k3 = 17; k3 < 32; k3 += 2)
            {
                q.P(new Col(226, 204, 170), new PL { ring[(k3 - 1)], ring[k3], edge[k3], edge[(k3 - 1)] });
            }
            q.P(new Col(128, 92, 66), new PL { edge });
            for (int i3 = 0; i3 < 60; i3++)
            {
                q.R(new Col(104, 72, 56), 80 + rnd.Range(320), 246 + rnd.Range(24), 3, 1);
            }
            foreach (var (x3, y2) in new (int, int)[] { (66, 86), (414, 70) })
            {
                q.L(new Col(200, 186, 170), 1, new PL { { x3 + 30, 0 }, { x3 - 12, y2 } });
                q.L(new Col(200, 186, 170), 1, new PL { { x3 + 54, 0 }, { x3 + 12, y2 } });
                q.R(new Col(226, 190, 100), x3 - 15, y2, 30, 3);
            }
            foreach (var (x4, s) in new (int, int)[] { (20, 1), (460, -1) })
            {
                q.R(new Col(52, 34, 50), x4 - 4, 0, 8, 250);
                for (int y3 = 0; y3 < 250; y3 += 16)
                {
                    q.R(new Col(196, 62, 70), x4 - 4, y3, 8, 7);
                }
                q.D(new Col(250, 220, 160), 3, new PL { { x4 + (s * 8), 26 }, { x4 + (s * 8), 34 }, { 240 - (s * 10), 262 }, { 240 + (s * 110), 246 } });
                q.R(new Col(24, 14, 26), x4 - 9, 22, 18, 13);
                q.R(new Col(255, 240, 190), x4 + ((s == 1) ? 7 : -9), 24, 3, 9);
            }
            for (int i4 = 0; i4 < 3; i4++)
            {
                for (int x5 = 0; x5 < 481; x5 += 16)
                {
                    double y4 = (24 + (i4 * 26)) + ((((x5 - 240) * (x5 - 240)) * 0.0005) * (i4 + 1));
                    q.R(Mod(Fdiv(x5, 16) + i4, 3) != 0 ? new Col(255, 226, 130) : new Col(120, 230, 190), x5, y4, 3, 3);
                }
            }
        }

        /// <summary>Elowen: the bridge that went with the flood.</summary>
        static void Bridge(Brush q, PyRandom rnd)
        {
            q.Sky(new Col(6, 8, 24), new Col(18, 22, 54), new Col(52, 58, 100), 180);
            for (int i = 0; i < 9; i++)
            {
                var l0 = new PL();
                for (int k = 0; k < 16; k++)
                {
                    l0.Add(Polar(240, 70, (k * 0.22) + (i * 0.7), (26 + (k * 6)) + (i * 9)));
                }
                PL wind = l0;
                q.L(Mod(i, 2) != 0 ? new Col(36, 42, 84) : new Col(28, 32, 68), 2 + Mod(i, 3), new PL { wind });
            }
            var l1 = new PL();
            for (int x = 0; x < 490; x += 10)
            {
                l1.Add(new V(x, (158 - (Sin(x * 0.0065) * 34)) - (Sin(x * 0.05) * 3)));
            }
            PL hill = l1;
            q.P(new Col(16, 16, 38), new PL { hill, { 480, 200 }, { 0, 200 } });
            for (int i2 = 0; i2 < 26; i2++)
            {
                int x2 = 6 + (i2 * 18);
                double y = 160 - (Sin(x2 * 0.0065) * 34);
                int h = 10 + rnd.Range(12);
                q.R(new Col(12, 12, 30), x2, y - h, 14, h + 8);
                q.P(new Col(12, 12, 30), new PL { { x2 - 2, y - h }, { x2 + 7, (y - h) - 9 }, { x2 + 16, y - h } });
            }
            q.G(389, 126, 16, new Col(60, 40, 14));
            q.R(new Col(255, 214, 130), 387, 124, 4, 5);
            q.R(new Col(14, 20, 44), 0, 186, 480, 84);
            for (int i3 = 0; i3 < 130; i3++)
            {
                int y2 = 188 + rnd.Range(80);
                q.R(Mix(new Col(60, 74, 122), new Col(14, 20, 44), rnd.Value() * 0.7), rnd.Range(480), y2, 6 + rnd.Range(24), 1);
            }
            Col stone = new Col(54, 54, 78);
            Col lite = new Col(84, 84, 110);
            Col dark = new Col(32, 32, 52);
            q.P(stone, new PL { { 0, 270 }, { 0, 148 }, { 108, 140 }, { 150, 142 }, { 160, 152 }, { 152, 160 }, { 164, 170 }, { 150, 180 }, { 146, 206 }, { 138, 270 } });
            q.P(stone, new PL { { 480, 270 }, { 480, 148 }, { 372, 140 }, { 344, 142 }, { 330, 150 }, { 338, 160 }, { 324, 172 }, { 336, 184 }, { 342, 214 }, { 348, 270 } });
            foreach (var x3 in new int[] { 58, 424 })
            {
                q.O(lite, x3, 226, 43);
                q.O(new Col(14, 20, 44), x3, 226, 38);
                q.R(new Col(14, 20, 44), x3 - 38, 226, 76, 44);
                q.R(lite, x3 - 43, 226, 5, 44);
                q.R(lite, x3 + 38, 226, 5, 44);
                for (int i4 = 0; i4 < 12; i4++)
                {
                    q.R(new Col(60, 74, 122), (x3 - 34) + rnd.Range(50), 236 + rnd.Range(32), 5 + rnd.Range(12), 1);
                }
            }
            for (int i5 = 0; i5 < 70; i5++)
            {
                int s = Mod(i5, 2);
                q.R(Mod(i5, 3) != 0 ? dark : lite, (s == 0) ? (4 + rnd.Range(130)) : (346 + rnd.Range(126)), 152 + rnd.Range(26), 7, 1);
            }
            q.P(lite, new PL { { 0, 142 }, { 110, 134 }, { 146, 136 }, { 146, 142 }, { 108, 140 }, { 0, 149 } });
            q.P(lite, new PL { { 480, 142 }, { 370, 134 }, { 348, 136 }, { 348, 142 }, { 372, 140 }, { 480, 149 } });
            foreach (var (x4, y3, r) in new (int, int, int)[] { (176, 214, 6), (190, 236, 9), (306, 226, 7), (290, 250, 10), (214, 256, 6) })
            {
                q.P(stone, new PL { { x4 - r, y3 }, { x4 - (r * 0.4), y3 - r }, { x4 + (r * 0.8), y3 - (r * 0.7) }, { x4 + r, y3 + (r * 0.3) }, { x4, y3 + (r * 0.6) } });
                q.R(new Col(92, 108, 156), (x4 - r) - 3, y3 + (r * 0.5), (r * 2) + 6, 1);
            }
            foreach (var (x5, y4, on) in new (int, int, int)[] { (24, 140, 0), (118, 134, 0), (362, 134, 1), (456, 140, 1) })
            {
                q.L(new Col(14, 12, 26), 3, new PL { { x5, y4 }, { x5, y4 - 58 } });
                q.P(new Col(14, 12, 26), new PL { { x5 - 9, y4 - 72 }, { x5 + 9, y4 - 72 }, { x5, y4 - 82 } });
                if ((on) != 0)
                {
                    q.G(x5, y4 - 64, 34, new Col(74, 48, 18));
                }
                q.P((on) != 0 ? new Col(255, 214, 130) : new Col(40, 42, 66), new PL { { x5 - 7, y4 - 71 }, { x5 + 7, y4 - 71 }, { x5 + 4, y4 - 57 }, { x5 - 4, y4 - 57 } });
            }
            q.L(new Col(14, 12, 26), 3, new PL { { 102, 140 }, { 98, 92 } });
            q.L(new Col(14, 12, 26), 3, new PL { { 112, 140 }, { 110, 92 } });
            for (int i6 = 0; i6 < 6; i6++)
            {
                q.L(new Col(14, 12, 26), 2, new PL { { 101 - (i6 * 0.6), 134 - (i6 * 8) }, { 111, 134 - (i6 * 8) } });
            }
            for (int i7 = 0; i7 < 120; i7++)
            {
                q.R(new Col(150, 160, 206), rnd.Range(480), rnd.Range(270), 1, 1 + Mod(i7, 2));
            }
        }

        /// <summary>How to paint each one, and its colours for the ring (inside, outline) and for what drifts past.</summary>
        public static readonly Dictionary<string, (Action<Brush, PyRandom> paint, Col[] colours)> All = new Dictionary<string, (Action<Brush, PyRandom>, Col[])>
        {
            ["glamour"] = (City, new Col[] { (26, 14, 52), (150, 62, 150), (240, 110, 170) }),
            ["hopes"] = (Tower, new Col[] { (18, 34, 46), (92, 130, 140), (230, 190, 110) }),
            ["hero"] = (Storm, new Col[] { (8, 26, 42), (70, 124, 140), (150, 196, 204) }),
            ["megalo"] = (Fair, new Col[] { (24, 12, 44), (130, 70, 140), (250, 190, 110) }),
            ["asgore"] = (Street, new Col[] { (34, 34, 52), (124, 122, 144), (210, 210, 222) }),
            ["10"] = (Stage, new Col[] { (36, 12, 40), (170, 60, 90), (250, 210, 130) }),
            ["20"] = (Belfry, new Col[] { (44, 34, 74), (220, 140, 110), (255, 220, 170) }),
            ["30"] = (Deck, new Col[] { (6, 28, 36), (80, 150, 140), (170, 240, 214) }),
            ["40"] = (Tent, new Col[] { (44, 12, 36), (180, 70, 80), (255, 220, 130) }),
            ["50"] = (Bridge, new Col[] { (10, 12, 34), (84, 96, 160), (180, 190, 236) }),
        };

        /// <summary>The picture for a foe: bosses have one of their own, and the last street lamp stands in the street. Anything else gets the rooftops.</summary>
        public static string Of(int foe) => All.ContainsKey(foe.ToString()) ? foe.ToString() : foe == 49 ? "asgore" : "glamour";
    }
}
