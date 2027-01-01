// How every foe is drawn. Each one is a function of time, the beat and where the next arrow comes from.
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    public static class FoeArt
    {
        static void Drip(Pen p)
        {
            double wob = Sin(p.t * 3) * 2;
            p.Line(new Col(130, 140, 160), 2, new PL { { -19, -8 }, { -14 + wob, -28 }, { 14 + wob, -28 }, { 19, -8 } });
            p.Poly(new Col(112, 126, 158), true, new PL { { -20, -8 }, { 20, -8 }, { 15, 28 }, { -15, 28 } });
            p.Poly(new Col(156, 172, 202), false, new PL { { -20, -8 }, { -9, -8 }, { -9, 28 }, { -15, 28 } });
            p.Poly(new Col(86, 176, 226), true, new PL { { -18, -8 }, { -8, -13 + wob }, { 4, -9 - wob }, { 18, -8 - (p.beat * 4) }, { 17, -4 }, { -17, -4 } });
            p.Eyes(0, 8, 7);
            p.Box(INK, -3, 17, 6, 2);
            double d = Mod(p.t * 40, 34);
            p.Disc(new Col(86, 176, 226), 23, -6 + d, 2);
        }

        static void Soot(Pen p)
        {
            p.Box(new Col(92, 50, 58), -14, 14, 28, 44);
            for (int i = 0; i < 4; i++)
            {
                p.Box(new Col(130, 72, 70), -13 + (Mod(i, 2) * 7), 18 + (i * 9), 12, 5);
            }
            p.Box(new Col(150, 90, 80), -17, 10, 34, 6);
            for (int i2 = 0; i2 < 7; i2++)
            {
                double a = (i2 * 0.9) + (p.t * 0.8);
                p.Disc(new Col(58, 54, 78), Cos(a) * 13, -10 + (Sin(a * 1.3) * 9), 10 + (p.beat * 2), false);
            }
            p.Disc(new Col(78, 74, 102), 0, -10, 14, false);
            p.Eyes(0, -10, 6, new Col(255, 150, 90), new Col(120, 40, 40), 5, true);
        }

        static void Linen(Pen p)
        {
            int n = 9;
            var l0 = new PL();
            for (int i = 0; i < n; i++)
            {
                l0.Add(new V(-22 + (i * 5.5), -24 + (Sin((p.t * 4) + i) * 2)));
            }
            PL top = l0;
            var l1 = new PL();
            for (int i2 = 0; i2 < n; i2++)
            {
                l1.Add(new V((-24 + (i2 * 6)) + (Sin((p.t * 3) + (i2 * 0.7)) * 3), (26 + (Mod(i2, 2) != 0 ? 5 : -2)) + (Sin((p.t * 5) + i2) * 3)));
            }
            PL low = l1;
            p.Poly(new Col(226, 224, 240), true, new PL { top, low.Rev() });
            foreach (var i3 in new int[] { 2, 4, 6 })
            {
                p.Line(new Col(178, 180, 214), 1, new PL { top[i3], low[i3] });
            }
            foreach (var sx in new int[] { -18, 17 })
            {
                p.Box(AMBER, sx - 1, -30, 4, 9);
            }
            p.Eyes(0, -6, 7, INK, CREAM, 5);
            p.Disc(new Col(240, 150, 160), 0, 5, 3 + (p.beat * 2), false);
        }

        static void Tick(Pen p)
        {
            foreach (var s in new int[] { -1, 1 })
            {
                p.Line(new Col(150, 100, 60), 3, new PL { { s * 9, 20 }, { s * 12, 34 + ((s > 0) ? (p.beat * 3) : 0) } });
                p.Disc(new Col(220, 170, 80), s * 12, -22 - (p.beat * 3), 7);
            }
            p.Disc(new Col(190, 130, 60), 0, 0, 24);
            p.Disc(new Col(244, 232, 200), 0, 0, 19, false);
            for (int i = 0; i < 12; i++)
            {
                double a = (i * PI) / 6;
                p.Box(new Col(120, 80, 60), (Cos(a) * 16) - 1, (Sin(a) * 16) - 1, 2, 2);
            }
            p.Eyes(0, -5, 7, CREAM, INK, 5, true);
            p.Line(new Col(90, 50, 60), 2, new PL { { 0, 2 }, Polar(0, 2, p.aim, 14) });
            p.Line(new Col(90, 50, 60), 2, new PL { { 0, 2 }, Polar(0, 2, p.t * 2, 9) });
        }

        static void Kite(Pen p)
        {
            double sw = Sin(p.t * 2.4) * 4;
            var l0 = new PL();
            for (int i = 0; i < 8; i++)
            {
                l0.Add(new V(sw + ((Sin((p.t * 4) - (i * 0.7)) * i) * 1.2), 22 + (i * 5)));
            }
            PL pts = l0;
            p.Line(CREAM, 1, new PL { pts });
            foreach (var i2 in new int[] { 2, 4, 6 })
            {
                var (a, b) = pts[i2];
                p.Poly(new Col(250, 120, 120), false, new PL { { a - 5, b - 3 }, { a, b }, { a - 5, b + 3 } });
                p.Poly(new Col(250, 210, 100), false, new PL { { a + 5, b - 3 }, { a, b }, { a + 5, b + 3 } });
            }
            p.Poly(new Col(240, 90, 100), true, new PL { { sw, -34 - (p.beat * 3) }, { 22, -6 }, { 0, 24 }, { -22, -6 } });
            p.Poly(new Col(255, 206, 96), false, new PL { { sw, -34 - (p.beat * 3) }, { 22, -6 }, { 0, -6 } });
            p.Poly(new Col(88, 190, 200), false, new PL { { -22, -6 }, { 0, -6 }, { 0, 24 } });
            p.Eyes(0, -10, 6);
        }

        static void Brolly(Pen p)
        {
            double f = (Sin(p.t * 5) * 4) - (p.beat * 4);
            p.Line(new Col(196, 160, 110), 3, new PL { { 0, -8 }, { 0, 30 }, { -4, 34 }, { -8, 30 } });
            foreach (var s in new int[] { -1, 1 })
            {
                p.Poly(new Col(116, 70, 168), true, new PL { { 0, -10 }, { s * 16, -20 + f }, { s * 36, -26 + f }, { s * 30, -10 + f }, { s * 23, -4 + f }, { s * 15, 0 }, { s * 8, 2 } });
                p.Line(new Col(184, 130, 230), 1, new PL { { 0, -6 }, { s * 36, -26 + f } });
                p.Line(new Col(184, 130, 230), 1, new PL { { 0, -4 }, { s * 23, -4 + f } });
                p.Poly(new Col(116, 70, 168), true, new PL { { s * 3, -16 }, { s * 9, -27 }, { s * 11, -13 } });
            }
            p.Disc(new Col(140, 90, 196), 0, -8, 12);
            p.Eyes(0, -10, 5, new Col(255, 236, 130), INK, 5, true);
            p.Poly(CREAM, false, new PL { { -4, -2 }, { -1, -2 }, { -3, 3 } });
            p.Poly(CREAM, false, new PL { { 4, -2 }, { 1, -2 }, { 3, 3 } });
        }

        static void Nod(Pen p)
        {
            double b = Sin(p.t * 1.2) * 3;
            p.Glow(0, -4, 34, new Col(50, 46, 20));
            p.Line(new Col(130, 120, 160), 3, new PL { { 0, 58 }, { 0, 26 } });
            p.Disc(new Col(252, 226, 140), 0, -2 + b, 24);
            p.Disc(new Col(60, 48, 96), 11, -9 + b, 19, false);
            bool awake = p.beat > 0.55;
            if (awake)
            {
                p.Box(INK, -14, -2 + b, 4, 5);
            }
            else
            {
                p.Line(INK, 1, new PL { { -16, 0 + b }, { -13, 2 + b }, { -10, 0 + b } });
            }
            p.Poly(new Col(96, 120, 210), true, new PL { { -22, -14 + b }, { -2, -26 + b }, { 18, -34 + b }, { 20, -28 + b }, { -8, -14 + b } });
            p.Disc(CREAM, 20, -29 + b, 4);
            for (int i = 0; i < 3; i++)
            {
                double u = Mod((p.t * 0.5) + (i / (double)3), 1);
                Text(p.d, "Z", (p.x + 14) + (u * 16), (p.y - 14) - (u * 26), Mix(CREAM, INK, u), 1, 'l', false);
            }
        }

        static void Fizz(Pen p)
        {
            bool on = !((Mod(p.t, 2.3) < 0.1) || (0.2 < Mod(p.t, 2.3) && Mod(p.t, 2.3) < 0.26));
            Col c = on ? new Col(255, 90, 170) : new Col(96, 50, 84);
            p.Box(new Col(44, 40, 62), -30, -26, 60, 44);
            p.Box(new Col(74, 68, 98), -30, -26, 60, 2);
            p.Box(new Col(74, 68, 98), -2, 18, 4, 40);
            if (on)
            {
                p.Glow(0, -4, 36, new Col(60, 16, 40));
            }
            p.Line(c, 2, new PL { { -26, -22 }, { 26, -22 }, { 26, 14 }, { -26, 14 }, { -26, -22 } });
            Text(p.d, "PEN", p.x + 6, p.y + 3, on ? new Col(110, 240, 240) : new Col(50, 80, 90), 1, 'c', false);
            Text(p.d, "O", p.x - 18, p.y + 3, new Col(60, 64, 84), 1, 'l', false);
            p.Eyes(0, -10, 8, on ? CREAM : DIM, INK, 6, true);
            if (p.beat > 0.6)
            {
                foreach (var s in new int[] { -1, 1 })
                {
                    p.Line(new Col(255, 244, 160), 1, new PL { { s * 32, -14 }, { s * 38, -18 }, { s * 35, -10 }, { s * 42, -12 } });
                }
            }
        }

        static void Lumora(Pen p)
        {
            double f = (Sin(p.t * 3) * 5) - (p.beat * 5);
            bool hot = p.form > 1;
            var (wing, inner, lamp) = hot ? (new Col(250, 90, 130), new Col(255, 180, 90), new Col(255, 250, 210)) : (new Col(120, 60, 150), new Col(186, 96, 190), new Col(255, 226, 130));
            p.Glow(0, -4, 54, hot ? new Col(70, 26, 40) : new Col(40, 20, 50));
            foreach (var s in new int[] { -1, 1 })
            {
                foreach (var (i, a) in Each(new double[] { -0.5, 0.2 }))
                {
                    double aa = ((-PI / 2) + (s * (0.5 + (0.3 * Sin((p.t * 1.4) + i))))) + (a * 0.3);
                    V tip = Polar(0, -8, aa, 62);
                    p.Poly(Mix(INK, lamp, 0.4), false, new PL { { 0, -8 }, { tip.x - 7, tip.y }, { tip.x + 7, tip.y } });
                }
                p.Poly(wing, true, new PL { { s * 4, -10 }, { s * 26, -40 - f }, { s * 50, -36 - f }, { s * 53, -16 - f }, { s * 36, 2 }, { s * 6, 4 } });
                p.Poly(Mix(wing, INK, 0.25), true, new PL { { s * 5, 2 }, { s * 36, 6 }, { s * 40, 24 + f }, { s * 24, 36 + f }, { s * 8, 16 } });
                p.Poly(inner, false, new PL { { s * 10, -10 }, { s * 28, -31 - f }, { s * 44, -28 - f }, { s * 34, -6 } });
                foreach (var (a2, b, q) in new (int, double, int)[] { (35, -23 - f, 6), (28, 18 + (f * 0.6), 4) })
                {
                    p.Disc(lamp, s * a2, b, q + (p.beat * 2));
                    p.Disc(new Col(255, 255, 255), s * a2, b, Max(1, q - 3), false);
                }
                p.Line(CREAM, 1, new PL { { s * 3, -22 }, { s * 9, -36 }, { s * 17, -40 + (f * 0.4) } });
                p.Disc(lamp, s * 17, -40 + (f * 0.4), 2);
            }
            p.Poly(new Col(70, 44, 84), true, new PL { { -6, -2 }, { 6, -2 }, { 5, 26 }, { 0, 34 }, { -5, 26 } });
            for (int i2 = 0; i2 < 3; i2++)
            {
                p.Box(inner, -4, 6 + (i2 * 7), 8, 2);
            }
            for (int i3 = 0; i3 < 5; i3++)
            {
                p.Disc(CREAM, -10 + (i3 * 5), -4 + Abs(i3 - 2), 4);
            }
            p.Disc(new Col(104, 66, 120), 0, -15, 10);
            p.Eyes(0, -16, 5, lamp, new Col(110, 20, 70), 6);
            if (hot)
            {
                for (int i4 = 0; i4 < 6; i4++)
                {
                    double a3 = (p.t * 2) + ((i4 * PI) / 3);
                    p.Box(lamp, Cos(a3) * 46, -8 + (Sin(a3) * 40), 2, 2);
                }
            }
        }

        static void Postwing(Pen p)
        {
            double f = Sin(p.t * 7) * 6;
            foreach (var s in new int[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++)
                {
                    p.Poly(new Col(236, 238, 250), true, new PL { { s * 18, -8 + (i * 4) }, { s * (42 - (i * 5)), (-24 + f) + (i * 9) }, { s * (38 - (i * 5)), (-14 + f) + (i * 9) } });
                }
            }
            p.Poly(new Col(248, 230, 196), true, new PL { { -22, -16 }, { 22, -16 }, { 22, 16 }, { -22, 16 } });
            p.Poly(new Col(228, 200, 156), false, new PL { { -22, -16 }, { 22, -16 }, { 0, 4 + (p.beat * 3) } });
            p.Line(new Col(150, 110, 90), 1, new PL { { -22, -16 }, { 0, 4 + (p.beat * 3) }, { 22, -16 } });
            p.Disc(new Col(214, 60, 70), 0, 5 + (p.beat * 3), 5);
            p.Eyes(0, -8, 9, INK, CREAM, 5);
        }

        static void Prisma(Pen p)
        {
            p.Line(new Col(190, 160, 90), 2, new PL { { 0, -58 }, { 0, -24 } });
            p.Poly(new Col(214, 176, 92), true, new PL { { -8, -26 }, { 8, -26 }, { 26, -14 }, { -26, -14 } });
            Col[] cols = new Col[] { new Col(255, 110, 110), new Col(255, 200, 90), new Col(120, 230, 130), new Col(100, 180, 255), new Col(210, 130, 250) };
            for (int i = 0; i < 5; i++)
            {
                int a = -22 + (i * 11);
                double sw = Sin((p.t * 2) + i) * 2;
                Col c = cols[Mod(i + (int)(p.t * 3), 5)];
                int ln = (i == 0 || i == 4) ? 12 : ((i == 1 || i == 3) ? 20 : 30);
                p.Poly(c, true, new PL { { a + sw, -12 }, { (a + 6) + sw, -4 }, { a + sw, ln + (p.beat * 3) }, { (a - 6) + sw, -4 } });
                p.Poly(Mix(c, new Col(255, 255, 255), 0.5), false, new PL { { a + sw, -12 }, { a + sw, ln }, { (a - 6) + sw, -4 } });
            }
            p.Eyes(0, -2, 8, new Col(255, 255, 255), INK, 6);
        }

        static void Beacon(Pen p)
        {
            double a = p.t * 1.6;
            foreach (var q in new double[] { 0, PI })
            {
                V t1 = Polar(0, -24, (a + q) - 0.16, 56);
                V t2 = Polar(0, -24, (a + q) + 0.16, 56);
                p.Poly(Mix(INK, new Col(255, 236, 150), 0.4), false, new PL { { 0, -24 }, t1, t2 });
            }
            p.Poly(new Col(238, 236, 240), true, new PL { { -10, -14 }, { 10, -14 }, { 16, 40 }, { -16, 40 } });
            for (int i = 0; i < 3; i++)
            {
                int y0 = -6 + (i * 16);
                int y1 = 2 + (i * 16);
                double w0 = 10 + ((y0 + 14) * 0.11);
                double w1 = 10 + ((y1 + 14) * 0.11);
                p.Poly(new Col(222, 72, 82), false, new PL { { -w0, y0 }, { w0, y0 }, { w1, y1 }, { -w1, y1 } });
            }
            p.Box(new Col(60, 66, 100), -13, -17, 26, 4);
            p.Box(new Col(255, 240, 160), -8, -31, 16, 14);
            p.Poly(new Col(222, 72, 82), true, new PL { { -11, -31 }, { 0, -42 - (p.beat * 3) }, { 11, -31 } });
            p.Eyes(0, -24, 4, new Col(255, 255, 255), INK, 5);
            p.Line(INK, 2, new PL { { -5, 7 }, { 0, 9 }, { 5, 7 } });
        }

        static void Twins(Pen p)
        {
            foreach (var (s, c) in new (int, Col)[] { (-1, new Col(226, 98, 90)), (1, new Col(84, 150, 220)) })
            {
                double up = ((Mod((int)(p.t * 2), 2) == 0) == s < 0) ? (-p.beat * 6) : 0;
                int x0 = s * 21;
                p.Line(Mix(c, INK, 0.4), 2, new PL { { x0 - 9, -4 + up }, { x0 - 6, -16 + up }, { x0 + 6, -16 + up }, { x0 + 9, -4 + up } });
                p.Poly(c, true, new PL { { x0 + (s * 12), 4 + up }, { x0 + (s * 24), -6 + up }, { x0 + (s * 21), 2 + up }, { x0 + (s * 12), 13 + up } });
                p.Disc(c, x0, 8 + up, 15);
                p.Disc(Mix(c, new Col(255, 255, 255), 0.4), x0 - 5, 2 + up, 4, false);
                p.Box(Mix(c, INK, 0.3), x0 - 8, -6 + up, 16, 3);
                p.Eyes(x0, 8 + up, 5, CREAM, INK, 5);
                for (int i = 0; i < 3; i++)
                {
                    double u = Mod((p.t * 0.9) + (i / (double)3), 1);
                    p.Disc(Mix(CREAM, INK, 0.3 + (u * 0.6)), x0 + (s * (24 + (u * 6))), (-8 + up) - (u * 24), 2 + (u * 2), false);
                }
            }
        }

        static void Rattle(Pen p)
        {
            double a = (p.t * 1.2) + (p.beat * 0.3);
            for (int i = 0; i < 8; i++)
            {
                double q = a + ((i * PI) / 4);
                p.Poly(new Col(170, 150, 130), true, new PL { Polar(0, 0, q - 0.2, 20), Polar(0, 0, q - 0.14, 32), Polar(0, 0, q + 0.14, 32), Polar(0, 0, q + 0.2, 20) });
            }
            p.Disc(new Col(190, 168, 142), 0, 0, 23);
            p.Disc(new Col(120, 100, 100), 0, 0, 16, false);
            p.Disc(new Col(54, 44, 64), 0, 0, 13, false);
            p.Eyes(0, -2, 5, new Col(255, 170, 80), INK, 6);
            for (int i2 = 0; i2 < 4; i2++)
            {
                p.Box(new Col(90, 74, 80), Polar(0, 0, a + ((i2 * PI) / 2), 19).x - 1, Polar(0, 0, a + ((i2 * PI) / 2), 19).y - 1, 3, 3);
            }
        }

        static void Cumulo(Pen p)
        {
            if (p.beat > 0.5)
            {
                p.Line(new Col(255, 240, 120), 2, new PL { { -6, 14 }, { -12, 26 }, { -5, 26 }, { -13, 42 } });
                p.Line(new Col(255, 240, 120), 2, new PL { { 10, 14 }, { 6, 24 }, { 13, 24 }, { 8, 36 } });
            }
            foreach (var (a, b, q) in new (int, int, int)[] { (-19, 4, 12), (18, 4, 13), (-8, -5, 14), (8, -6, 15), (0, 6, 15) })
            {
                p.Disc(new Col(92, 98, 138), a, b + (Sin((p.t * 2) + a) * 1.5), q);
            }
            foreach (var (a2, b2, q2) in new (int, int, int)[] { (-19, 2, 9), (18, 2, 10), (-8, -7, 11), (8, -8, 12), (0, 4, 13) })
            {
                p.Disc(new Col(134, 142, 186), a2, b2 + (Sin((p.t * 2) + a2) * 1.5), q2, false);
            }
            double j = -p.beat * 5;
            p.Poly(new Col(250, 200, 70), true, new PL { { -17, -18 + j }, { -20, -38 + j }, { -9, -28 + j }, { 0, -42 + j }, { 9, -28 + j }, { 20, -38 + j }, { 17, -18 + j } });
            foreach (var a3 in new int[] { -10, 0, 10 })
            {
                p.Box(new Col(226, 70, 90), a3 - 1, -23 + j, 3, 3);
            }
            p.Eyes(0, 0, 8, CREAM, INK, 6, true);
        }

        static void Whirli(Pen p)
        {
            p.Box(new Col(190, 160, 120), -1, 0, 3, 58);
            double a = (p.t * 3) + p.beat;
            foreach (var (i, c) in Each(new Col[] { new Col(255, 120, 130), new Col(255, 210, 100), new Col(110, 214, 170), new Col(120, 170, 255), new Col(206, 140, 250), new Col(255, 160, 90) }))
            {
                double q = a + ((i * PI) / 3);
                p.Poly(c, true, new PL { { 0, 0 }, Polar(0, 0, q, 34), Polar(0, 0, q + 0.75, 26) });
                p.Poly(Mix(c, INK, 0.3), false, new PL { { 0, 0 }, Polar(0, 0, q + 0.38, 17), Polar(0, 0, q + 0.75, 26) });
            }
            p.Disc(CREAM, 0, 0, 11);
            p.Eyes(0, -1, 4, INK, CREAM, 4);
            p.Line(INK, 1, new PL { { -3, 5 }, { 0, 7 }, { 3, 5 } });
        }

        static void Umbra(Pen p)
        {
            for (int i = 0; i < 16; i++)
            {
                double q = ((i * PI) / 8) + (p.t * 0.3);
                double ln = ((34 + (Mod(i, 2) != 0 ? 6 : 0)) + (p.beat * 6)) + (Sin((p.t * 3) + i) * 2);
                p.Poly(Mod(i, 2) != 0 ? new Col(255, 190, 110) : new Col(220, 100, 90), false, new PL { Polar(0, 0, q - 0.12, 22), Polar(0, 0, q, ln), Polar(0, 0, q + 0.12, 22) });
            }
            p.Glow(0, 0, 40, new Col(60, 30, 20));
            p.Disc(new Col(255, 226, 170), 0, 0, 25);
            p.Disc(new Col(16, 12, 28), 1, 1, 24, false);
            p.Eyes(0, -2, 8, new Col(255, 226, 170), new Col(16, 12, 28), 5);
        }

        static void Tallow(Pen p)
        {
            p.Glow(0, -30, 26, new Col(70, 40, 14));
            p.Poly(new Col(214, 190, 170), true, new PL { { -13, -12 }, { 13, -12 }, { 20, 40 }, { -20, 40 } });
            p.Poly(new Col(244, 226, 204), false, new PL { { -13, -12 }, { -3, -12 }, { -6, 40 }, { -20, 40 } });
            for (int i = 0; i < 5; i++)
            {
                int a = -16 + (i * 8);
                p.Disc(new Col(244, 226, 204), a, 34 + (Sin(p.t + i) * 2), 5);
            }
            foreach (var (a2, b) in new (int, int)[] { (-12, 4), (11, 9), (4, 1) })
            {
                p.Box(new Col(250, 238, 222), a2, -10, 3, 8 + b);
            }
            p.Poly(new Col(190, 60, 80), true, new PL { { -14, 8 }, { 14, 8 }, { 16, 16 }, { -16, 16 } });
            p.Poly(new Col(250, 200, 90), true, new PL { { -14, -12 }, { -17, -24 }, { -7, -17 }, { 0, -26 }, { 7, -17 }, { 17, -24 }, { 14, -12 } });
            double f = Sin(p.t * 9) * 2;
            p.Poly(EMBER, false, new PL { { -6, -25 }, { f, -45 - (p.beat * 6) }, { 6, -25 }, { 0, -21 } });
            p.Poly(new Col(255, 230, 150), false, new PL { { -3, -25 }, { f * 0.6, -36 - (p.beat * 4) }, { 3, -25 }, { 0, -22 } });
            p.Eyes(0, -2, 5, INK, new Col(255, 210, 120), 5);
        }

        static void Tolla(Pen p)
        {
            double sw = (Sin(p.t * 2) * 0.07) + (Mod((int)(p.t), 2) != 0 ? (0.1 * p.beat) : (-0.1 * p.beat));
            bool hot = p.form > 1;
            double ca = Cos(sw);
            double sa = Sin(sw);
            V q(double a, double b)
            {
                b += 44;
                return new V((a * ca) - (b * sa), ((a * sa) + (b * ca)) - 44);
            }
            var (body, lite, dark) = hot ? (new Col(200, 120, 60), new Col(244, 176, 96), new Col(130, 66, 52)) : (new Col(164, 112, 64), new Col(212, 160, 96), new Col(96, 62, 60));
            p.Glow(0, 0, 56, hot ? new Col(76, 40, 12) : new Col(32, 24, 18));
            p.Box(new Col(70, 52, 60), -50, -50, 100, 6);
            foreach (var s in new int[] { -1, 1 })
            {
                V r1 = q(s * 30, -10);
                V hand = new V(s * 47, (12 + (Sin((p.t * 2) + s) * 4)) - (p.beat * 7));
                p.Line(INK, 11, new PL { r1, { s * 48, -14 }, hand });
                p.Line(new Col(112, 106, 132), 8, new PL { r1, { s * 48, -14 }, hand });
                p.Disc(new Col(146, 140, 166), hand.x, hand.y, 8);
            }
            p.Poly(dark, true, new PL { q(-6, -44), q(6, -44), q(8, -34), q(-8, -34) });
            p.Poly(body, true, new PL { q(-12, -36), q(12, -36), q(22, -24), q(27, 6), q(38, 28), q(-38, 28), q(-27, 6), q(-22, -24) });
            p.Poly(lite, false, new PL { q(-12, -34), q(-4, -34), q(-12, 26), q(-34, 26), q(-24, 6), q(-19, -23) });
            p.Poly(dark, true, new PL { q(-39, 24), q(39, 24), q(41, 32), q(-41, 32) });
            p.Line(lite, 2, new PL { q(-24, -14), q(24, -14) });
            double sway = Sin(p.t * 4) * 8;
            p.Disc(dark, q(sway, 38).x, q(sway, 38).y, 8);
            Col crack = hot ? new Col(255, 246, 190) : Mix(new Col(255, 150, 60), INK, 0.35 - (p.beat * 0.3));
            PL c = new PL { q(10, -34), q(15, -20), q(8, -8), q(18, 6), q(11, 16), q(20, 28) };
            p.Line(crack, hot ? 4 : 2, new PL { c });
            if (hot)
            {
                p.Line(crack, 2, new PL { q(8, -8), q(-6, 14), q(-2, 26) });
                p.Line(crack, 2, new PL { q(18, 6), q(28, 12) });
                for (int i = 0; i < 7; i++)
                {
                    double u = Mod((p.t * 0.7) + (i / (double)7), 1);
                    p.Box(crack, (-24 + (i * 8)) + (Sin((p.t * 3) + i) * 3), 10 - (u * 60), 2, 2);
                }
            }
            V e = q(-2, -2);
            p.Eyes(e.x, e.y, 10, hot ? new Col(255, 244, 190) : new Col(255, 190, 90), new Col(90, 30, 30), 7, hot);
        }

        static void Bob(Pen p)
        {
            double tilt = Sin(p.t * 1.8) * 5;
            p.Poly(new Col(226, 70, 66), true, new PL { { -20, 22 }, { 20, 22 }, { 12 + tilt, -8 }, { -12 + tilt, -8 } });
            p.Poly(new Col(240, 236, 230), false, new PL { { -17 + (tilt * 0.3), 12 }, { 17 + (tilt * 0.3), 12 }, { 15 + (tilt * 0.6), 2 }, { -15 + (tilt * 0.6), 2 } });
            p.Line(new Col(180, 180, 196), 2, new PL { { -8 + tilt, -8 }, { tilt * 1.4, -26 }, { 8 + tilt, -8 } });
            p.Disc(new Col(255, 230, 120), tilt * 1.4, -28, 5 + (p.beat * 2));
            p.Eyes(tilt * 0.4, 14, 7, CREAM, INK, 5);
            p.Poly(new Col(40, 100, 150), false, new PL { { -34, 26 }, { -18, 20 }, { 0, 26 }, { 18, 20 }, { 34, 26 }, { 30, 34 }, { -30, 34 } });
        }

        static void Anka(Pen p)
        {
            double a = Sin(p.t * 1.5) * 0.12;
            double c = Cos(a);
            double s = Sin(a);
            var l0 = new PL();
            foreach (var (x, y) in new (int, int)[] { (0, -30), (0, 24), (-26, 6), (-22, 20), (0, 30), (22, 20), (26, 6), (-12, -16), (12, -16) })
            {
                l0.Add(new V((x * c) - (y * s), (x * s) + (y * c)));
            }
            PL q = l0;
            p.Line(INK, 11, new PL { q[0], q[1] });
            p.Line(new Col(104, 120, 146), 8, new PL { q[0], q[1] });
            p.Line(INK, 10, new PL { q[2], q[3], q[4], q[5], q[6] });
            p.Line(new Col(104, 120, 146), 7, new PL { q[2], q[3], q[4], q[5], q[6] });
            p.Line(new Col(150, 166, 190), 5, new PL { q[7], q[8] });
            p.Disc(new Col(104, 120, 146), q[0].x, q[0].y - 4, 8);
            p.Disc(INK, q[0].x, q[0].y - 4, 3, false);
            p.Eyes(q[4].x, q[4].y - 6, 6, new Col(150, 230, 220), INK, 5);
            for (int i = 0; i < 3; i++)
            {
                p.Disc(new Col(60, 140, 130), q[3].x + (i * 3), (q[3].y + 6) + (i * 3), 2, false);
            }
        }

        static void Inkle(Pen p)
        {
            for (int i = 0; i < 6; i++)
            {
                int x = -20 + (i * 8);
                var l0 = new PL();
                for (int k = 1; k < 4; k++)
                {
                    l0.Add(new V(x + (Sin(((p.t * 3) + i) + k) * (3 + (k * 2))), 14 + (k * 8)));
                }
                PL pts = PL.Cat(new PL { { x * 0.7, 14 } }, l0);
                p.Line(INK, 7, new PL { pts });
                p.Line(new Col(70, 60, 140), 4, new PL { pts });
            }
            p.Poly(new Col(150, 200, 220), true, new PL { { -18, -10 }, { 18, -10 }, { 22, 18 }, { -22, 18 } });
            p.Poly(new Col(58, 48, 124), false, new PL { { -17, -2 - (p.beat * 4) }, { 17, -2 }, { 21, 17 }, { -21, 17 } });
            p.Box(new Col(196, 230, 240), -13, -16, 26, 7);
            p.Eyes(0, 7, 8, CREAM, INK, 7);
            p.Line(new Col(236, 226, 200), 3, new PL { { 16, -14 }, { 30, -40 } });
            p.Poly(new Col(250, 244, 224), true, new PL { { 30, -44 }, { 22, -34 }, { 32, -30 }, { 40, -48 } });
        }

        static void Nettie(Pen p)
        {
            double b = (Sin(p.t * 2) * 2) + (p.beat * 3);
            p.Glow(0, -4, 36, new Col(16, 50, 50));
            for (int i = 0; i < 5; i++)
            {
                int x = -16 + (i * 8);
                var l0 = new PL();
                for (int k = 0; k < 4; k++)
                {
                    l0.Add(new V(x + (Sin(((p.t * 3) + i) + k) * 3), 8 + (k * 9)));
                }
                p.Line(new Col(130, 220, 210), Mod(i, 2) != 0 ? 2 : 1, new PL { l0 });
            }
            p.Poly(new Col(96, 206, 196), true, new PL { { -24 - b, 8 }, { -22, -10 }, { -10, -24 - b }, { 10, -24 - b }, { 22, -10 }, { 24 + b, 8 }, { 12, 12 }, { 0, 8 }, { -12, 12 } });
            p.Poly(new Col(176, 244, 230), false, new PL { { -17, -6 }, { -8, -19 }, { 0, -20 }, { -10, -4 } });
            foreach (var k2 in new int[] { -14, 0, 14 })
            {
                p.Line(new Col(214, 196, 140), 1, new PL { { k2, -20 + (Abs(k2) * 0.4) }, { k2 * 1.3, 8 } });
            }
            p.Eyes(0, -3, 7, CREAM, new Col(20, 70, 80), 5);
        }

        static void Tincrab(Pen p)
        {
            foreach (var s in new int[] { -1, 1 })
            {
                double up = (Sin((p.t * 4) + s) * 3) - (p.beat * 6);
                p.Line(new Col(206, 84, 70), 4, new PL { { s * 12, 18 }, { s * 28, 10 }, { s * 32, -4 + up } });
                p.Disc(new Col(236, 104, 84), s * 33, -10 + up, 8);
                p.Poly(INK, false, new PL { { s * 33, -10 + up }, { s * 38, -21 + up }, { s * 29, -21 + up } });
                for (int i = 0; i < 2; i++)
                {
                    p.Line(new Col(206, 84, 70), 3, new PL { { s * 12, 24 }, { s * (20 + (i * 6)), 26 }, { s * (22 + (i * 7)), 36 } });
                }
                p.Line(new Col(236, 104, 84), 2, new PL { { s * 5, 14 }, { s * 7, 2 } });
            }
            p.Poly(new Col(176, 184, 200), true, new PL { { -18, -30 }, { 18, -30 }, { 18, 10 }, { -18, 10 } });
            p.Box(new Col(240, 170, 90), -18, -22, 36, 22);
            Text(p.d, "PEACH", p.x + 1, p.y - 14, new Col(140, 60, 50), 1, 'c', false);
            p.Poly(new Col(236, 104, 84), true, new PL { { -16, 10 }, { 16, 10 }, { 12, 28 }, { -12, 28 } });
            p.Eyes(0, 8, 7, CREAM, INK, 6, true);
        }

        static void Nora(Pen p)
        {
            p.Disc(new Col(190, 146, 76), 0, 0, 27);
            p.Disc(new Col(40, 62, 92), 0, 0, 22, false);
            p.Disc(new Col(190, 146, 76), 0, -31, 5);
            for (int i = 0; i < 8; i++)
            {
                V q = Polar(0, 0, (i * PI) / 4, 18);
                p.Box(CREAM, q.x - 1, q.y - 1, Mod(i, 2) != 0 ? 2 : 3, Mod(i, 2) != 0 ? 2 : 3);
            }
            double a = p.aim + (Sin(p.t * 9) * 0.12);
            foreach (var (d, c) in new (double, Col)[] { (0, new Col(240, 90, 90)), (PI, new Col(220, 226, 240)) })
            {
                p.Poly(c, false, new PL { Polar(0, 0, a + d, 17), Polar(0, 0, (a + d) + 1.57, 4), Polar(0, 0, (a + d) - 1.57, 4) });
            }
            p.Eyes(0, 10, 6, CREAM, INK, 5);
        }

        static void Skiff(Pen p)
        {
            double a = Sin(p.t * 2.2) * 4;
            p.Poly(new Col(236, 240, 248), true, new PL { { -16, 0 + (a * 0.3) }, { 0, -32 - (p.beat * 3) }, { 16, 0 - (a * 0.3) } });
            p.Poly(new Col(200, 208, 226), false, new PL { { 0, -32 - (p.beat * 3) }, { 16, 0 }, { 0, 0 } });
            p.Poly(new Col(248, 250, 255), true, new PL { { -36, -4 + a }, { -14, 2 }, { 14, 2 }, { 36, -4 - a }, { 20, 22 }, { -20, 22 } });
            p.Poly(new Col(206, 214, 232), false, new PL { { 0, 2 }, { 36, -4 - a }, { 20, 22 }, { 0, 22 } });
            for (int i = 0; i < 3; i++)
            {
                p.Line(new Col(160, 170, 200), 1, new PL { { -14, 6 + (i * 4) }, { -4 + i, 6 + (i * 4) } });
            }
            p.Eyes(0, 12, 8, INK, CREAM, 5);
            p.Poly(new Col(50, 110, 170), false, new PL { { -40, 24 }, { -20, 19 }, { 0, 24 }, { 20, 19 }, { 40, 24 }, { 34, 34 }, { -34, 34 } });
        }

        static void Corky(Pen p)
        {
            p.Box(new Col(190, 140, 90), -6, -40 - (p.beat * 6), 12, 9);
            p.Poly(new Col(110, 180, 150), true, new PL { { -7, -32 }, { 7, -32 }, { 8, -18 }, { 17, -8 }, { 17, 34 }, { -17, 34 }, { -17, -8 }, { -8, -18 } });
            p.Poly(new Col(36, 66, 80), false, new PL { { -13, -5 }, { 13, -5 }, { 13, 30 }, { -13, 30 } });
            p.Poly(new Col(246, 230, 190), true, new PL { { -9, 2 }, { 7, -1 }, { 10, 26 }, { -6, 28 } });
            p.Line(new Col(160, 60, 60), 2, new PL { { -7, 14 }, { 9, 12 } });
            p.Eyes(0, 7, 4, INK, CREAM, 4);
            p.Box(new Col(210, 246, 226), -14, -4, 3, 30);
        }

        static void Brine(Pen p)
        {
            foreach (var s in new int[] { -1, 1 })
            {
                p.Line(new Col(150, 110, 70), 8, new PL { { s * 16, 12 }, { s * 28, 22 }, { s * 26, 34 - (p.beat * 5) } });
            }
            p.Poly(new Col(168, 126, 82), true, new PL { { -18, 8 }, { 18, 8 }, { 22, 42 }, { -22, 42 } });
            p.Box(new Col(214, 160, 80), -20, 6, 40, 6);
            p.Disc(new Col(206, 150, 74), 0, -12, 22);
            p.Disc(new Col(244, 200, 120), -8, -20, 5, false);
            p.Disc(new Col(120, 80, 50), 0, -10, 14, false);
            p.Disc(new Col(14, 34, 52), 0, -10, 11, false);
            p.Eyes(0, -10, 4, new Col(120, 240, 230), new Col(14, 34, 52), 4);
            for (int i = 0; i < 4; i++)
            {
                double u = Mod((p.t * 0.5) + (i / (double)4), 1);
                p.Disc(new Col(130, 200, 220), 18 + (Sin((p.t * 3) + i) * 4), -20 - (u * 34), 1 + (u * 2), false);
            }
        }

        static void Halcyon(Pen p)
        {
            double a = (Sin(p.t * 1.6) * 3) - (p.beat * 3);
            bool hot = p.form > 1;
            Col glowc = hot ? new Col(255, 214, 120) : new Col(120, 230, 220);
            Col sail = hot ? new Col(240, 214, 180) : new Col(150, 180, 200);
            p.Glow(0, 0, 56, hot ? new Col(64, 40, 14) : new Col(14, 44, 50));
            foreach (var (x, h) in new (int, int)[] { (-26, 34), (4, 48), (30, 32) })
            {
                p.Line(new Col(96, 74, 80), 3, new PL { { x, 18 }, { x, -h } });
                for (int k = 0; k < 2; k++)
                {
                    int y0 = (-h + 6) + (k * 17);
                    int w = 15 - (k * -3);
                    double bulge = (5 + (Sin((p.t * 2) + x) * 2)) + (p.beat * 4);
                    p.Poly(sail, true, new PL { { x - w, y0 }, { x + w, y0 }, { ((x + w) - 2) + bulge, y0 + 7 }, { (x + w) - 2, y0 + 14 }, { x + 4, (y0 + 11) + (k * 4) }, { x - 4, y0 + 15 }, { (x - w) + 2, y0 + 12 } });
                }
            }
            p.Poly(new Col(74, 52, 66), true, new PL { { -50, 6 + a }, { -40, 14 }, { 38, 14 }, { 56, 0 - a }, { 42, 36 }, { -34, 36 } });
            p.Poly(new Col(112, 80, 88), false, new PL { { -50, 6 + a }, { -40, 14 }, { 38, 14 }, { 56, 0 - a }, { 54, 6 - a }, { 38, 20 }, { -41, 20 } });
            for (int i = 0; i < 5; i++)
            {
                p.Box(glowc, -28 + (i * 14), 24, 5, 4 + (p.beat * 2));
            }
            p.Eyes(40, 11, 6, glowc, INK, 7, hot);
            p.Line(new Col(190, 170, 150), 3, new PL { { 52, 2 - a }, { 62, -10 - a } });
            p.Disc(glowc, 60, -12 - a, 4 + (p.beat * 2));
            for (int i2 = 0; i2 < 8; i2++)
            {
                double u = Mod((p.t * 0.3) + (i2 / (double)8), 1);
                p.Box(Mix(glowc, INK, u), -44 + (i2 * 13), 34 - (u * 50), 2, 2);
            }
        }

        static void Sproing(Pen p)
        {
            double h = (-10 - (Abs(Sin(p.t * 4)) * 8)) - (p.beat * 8);
            var l0 = new PL();
            for (int i = 0; i < 9; i++)
            {
                l0.Add(new V((i % 2 == 0 ? 1 : -1) * 7, 36 - ((i * (36 - h)) / 8)));
            }
            PL pts = l0;
            p.Line(INK, 5, new PL { pts });
            p.Line(new Col(190, 196, 214), 3, new PL { pts });
            p.Disc(new Col(246, 232, 216), 0, h - 10, 14);
            foreach (var (s, c) in new (int, Col)[] { (-1, new Col(230, 70, 110)), (1, new Col(80, 200, 170)) })
            {
                p.Poly(c, true, new PL { { 0, h - 24 }, { s * 13, h - 17 }, { s * 26, (h - 28) + (Sin(p.t * 5) * 3) }, { s * 18, h - 36 } });
                p.Disc(new Col(255, 220, 90), s * 25, (h - 27) + (Sin(p.t * 5) * 3), 3);
                p.Poly(c, true, new PL { { 0, h + 3 }, { s * 16, h + 1 }, { s * 12, h + 10 } });
            }
            p.Eyes(0, h - 12, 5, CREAM, INK, 6);
            p.Line(new Col(200, 40, 70), 2, new PL { { -7, h - 5 }, { 0, h - 1 }, { 7, h - 5 } });
        }

        static void Pips(Pen p)
        {
            double a = (Sin(p.t * 2) * 0.35) + (p.beat * 0.3);
            var l0 = new PL();
            for (int i = 0; i < 4; i++)
            {
                l0.Add(Polar(0, 0, (a + (PI / 4)) + ((i * PI) / 2), 32));
            }
            PL q = l0;
            p.Poly(new Col(226, 60, 90), true, new PL { q });
            var l1 = new PL();
            for (int i2 = 0; i2 < 4; i2++)
            {
                l1.Add(Polar(-1, -1, (a + (PI / 4)) + ((i2 * PI) / 2), 27));
            }
            PL q2 = l1;
            p.Poly(new Col(246, 90, 116), false, new PL { q2 });
            double c = Cos(a);
            double s = Sin(a);
            foreach (var (x, y) in new (int, int)[] { (-13, 14), (0, 14), (13, 14) })
            {
                p.Disc(CREAM, (x * c) - (y * s), (x * s) + (y * c), 3, false);
            }
            V e = new V(3 * s, -5 * c);
            p.Eyes(e.x, e.y, 9, CREAM, INK, 8, true);
        }

        static void Masque(Pen p)
        {
            double g = 2 + (p.beat * 4);
            foreach (var (s, c, d) in new (int, Col, Col)[] { (-1, new Col(250, 236, 200), new Col(240, 170, 70)), (1, new Col(90, 96, 150), new Col(130, 190, 240)) })
            {
                double y = Sin((p.t * 2) + s) * 3;
                p.Poly(c, true, new PL { { s * g, -30 + y }, { s * (24 + g), -24 + y }, { s * (26 + g), 2 + y }, { s * (12 + g), 28 + y }, { s * g, 34 + y } });
                p.Poly(d, false, new PL { { s * (8 + g), -10 + y }, { s * (20 + g), -13 + (y * s) }, { s * (19 + g), -5 + y }, { s * (9 + g), -4 + y } });
                int m0 = (s < 0) ? 10 : 20;
                p.Line(INK, 2, new PL { { s * g, 18 + y }, { s * (8 + g), ((s < 0) ? (m0 + 6) : m0) + y }, { s * (16 + g), ((s < 0) ? m0 : (m0 + 4)) + y } });
                p.Line(d, 2, new PL { { s * (22 + g), -20 + y }, { s * (34 + g), -34 + y } });
            }
            p.Box(new Col(130, 190, 240), 14 + g, 2 + Mod(p.t * 16, 16), 2, 4);
        }

        static void Ace(Pen p)
        {
            for (int i = 0; i < 3; i++)
            {
                double a = ((i - 1) * 0.5) + (Sin(p.t * 2) * 0.1);
                double c = Cos(a);
                double s = Sin(a);
                var l0 = new PL();
                foreach (var (x, y) in new (int, int)[] { (-15, -34), (15, -34), (15, 10), (-15, 10) })
                {
                    l0.Add(new V((x * c) - (y * s), (x * s) + (y * c)));
                }
                PL r2 = l0;
                var l1 = new PL();
                foreach (var (x2, y2) in r2)
                {
                    l1.Add(new V(x2, (y2 + 12) - ((i == 1) ? (p.beat * 4) : 0)));
                }
                p.Poly((i != 1) ? new Col(70, 40, 90) : new Col(244, 240, 236), true, new PL { l1 });
            }
            double y3 = -p.beat * 4;
            p.Poly(new Col(30, 24, 44), false, new PL { { 0, -18 + y3 }, { 10, -4 + y3 }, { 3, -2 + y3 }, { 5, 4 + y3 }, { -5, 4 + y3 }, { -3, -2 + y3 }, { -10, -4 + y3 } });
            p.Eyes(0, -5 + y3, 4, new Col(255, 90, 110), INK, 4, true);
            Text(p.d, "A", p.x - 12, (p.y - 19) + y3, new Col(30, 24, 44), 1, 'l', false);
            foreach (var s2 in new int[] { -1, 1 })
            {
                p.Disc(new Col(246, 246, 250), s2 * 28, 26 - (p.beat * 6), 6);
            }
        }

        static void Gallop(Pen p)
        {
            double a = Sin(p.t * 3) * 0.25;
            double c = Cos(a);
            double s = Sin(a);
            PL q(PL pts)
            {
                var l0 = new PL();
                foreach (var (x, y) in pts)
                {
                    l0.Add(new V((x * c) - (y * s), (x * s) + (y * c)));
                }
                return l0;
            }
            p.Line(new Col(210, 80, 80), 5, new PL { q(new PL { { -32, 26 }, { -18, 34 }, { 0, 37 }, { 18, 34 }, { 32, 26 } }) });
            foreach (var x in new int[] { -14, 12 })
            {
                p.Line(new Col(180, 130, 84), 5, new PL { q(new PL { { x, 8 }, { x * 1.3, 33 } }) });
            }
            p.Poly(new Col(214, 160, 104), true, new PL { q(new PL { { -22, -6 }, { 12, -8 }, { 16, 14 }, { -20, 14 } }) });
            p.Poly(new Col(214, 160, 104), true, new PL { q(new PL { { 6, -4 }, { 12, -32 }, { 24, -36 }, { 36, -22 }, { 32, -14 }, { 22, -18 }, { 18, 4 } }) });
            p.Poly(new Col(236, 226, 210), true, new PL { q(new PL { { 4, -6 }, { 8, -36 }, { 15, -34 }, { 11, -4 } }) });
            p.Line(new Col(236, 226, 210), 4, new PL { q(new PL { { -22, -4 }, { -32, 4 }, { -30, 16 } }) });
            p.Poly(new Col(90, 130, 210), false, new PL { q(new PL { { -10, -9 }, { 4, -9 }, { 5, 4 }, { -11, 4 } }) });
            V e = q(new PL { { 23, -27 } })[0];
            p.Eyes(e.x, e.y, 3, CREAM, INK, 4);
        }

        static void Boomer(Pen p)
        {
            double k = p.beat * 6;
            p.Poly(new Col(90, 60, 150), true, new PL { { -24, 20 + (k * 0.3) }, { -6, -14 + k }, { 20, -30 + k }, { 30, -12 + k }, { 10, 16 + (k * 0.3) } });
            p.Poly(new Col(250, 200, 80), true, new PL { { 17, -35 + k }, { 24, -33 + k }, { 36, -10 + k }, { 30, -6 + k } });
            p.Line(new Col(250, 200, 80), 4, new PL { { -12, -4 + k }, { 2, 18 + (k * 0.4) } });
            p.Disc(new Col(200, 80, 90), -10, 24, 11);
            p.Disc(new Col(250, 200, 80), -10, 24, 4, false);
            p.Eyes(-1, 0 + k, 6, CREAM, INK, 6);
            Col[] cols = new Col[] { new Col(255, 110, 130), new Col(120, 230, 160), new Col(120, 180, 255), new Col(255, 220, 100) };
            for (int i = 0; i < 16; i++)
            {
                double u = Mod((p.t * 0.6) + (i * 0.13), 1);
                p.Box(cols[Mod(i, 4)], (30 + ((u * 22) * Cos(i))) + 4, ((-24 - (u * 26)) + ((u * u) * 30)) + (Mod(i, 5) * 3), 2, 3);
            }
        }

        static void Lofty(Pen p)
        {
            double x = Sin(p.t * 1.3) * 5;
            var l0 = new PL();
            for (int k = 0; k < 8; k++)
            {
                l0.Add(new V((x * (1 - (k / (double)7))) + (Sin((p.t * 2) + k) * 2), 14 + (k * 6)));
            }
            p.Line(CREAM, 1, new PL { l0 });
            p.Poly(new Col(190, 40, 60), true, new PL { { x - 4, 18 }, { x + 4, 18 }, { x, 11 } });
            p.Disc(new Col(230, 60, 80), x, -10, 23 + (p.beat * 2));
            p.Disc(new Col(255, 150, 160), x - 8, -19, 6, false);
            p.Eyes(x, -8, 7, CREAM, INK, 6);
            p.Line(INK, 2, new PL { { x - 4, 3 }, { x, 1 }, { x + 4, 3 } });
        }

        static void Tangle(Pen p)
        {
            double d = Sin(p.t * 4) * 6;
            p.Line(new Col(150, 110, 74), 4, new PL { { -22, -44 }, { 22, -44 } });
            p.Line(new Col(150, 110, 74), 4, new PL { { 0, -50 }, { 0, -38 } });
            foreach (var s in new int[] { -1, 1 })
            {
                p.Line(new Col(200, 196, 214), 1, new PL { { s * 18, -42 }, { s * (20 + (Sin((p.t * 3) + s) * 3)), -24 } });
                V hand = new V(s * 26, (-4 + (s * d)) - (p.beat * 6));
                p.Line(new Col(206, 156, 110), 4, new PL { { s * 9, 2 }, { s * 20, 8 + ((s * d) * 0.4) }, hand });
                p.Disc(new Col(236, 196, 150), hand.x, hand.y, 4);
                p.Line(new Col(206, 156, 110), 4, new PL { { s * 5, 18 }, { s * 9, 28 }, { s * (8 + (d * 0.5)), 40 } });
                p.Disc(new Col(60, 50, 90), (s * (8 + (d * 0.5))) + (s * 2), 41, 4);
            }
            p.Poly(new Col(70, 150, 150), true, new PL { { -11, -4 }, { 11, -4 }, { 8, 20 }, { -8, 20 } });
            p.Disc(new Col(236, 196, 150), 0, -16, 11);
            p.Poly(new Col(220, 170, 70), true, new PL { { -13, -20 }, { 15, -20 }, { 9, -29 }, { -9, -29 } });
            p.Eyes(0, -15, 5, CREAM, INK, 5);
            p.Line(new Col(130, 60, 60), 1, new PL { { -3, -9 }, { -3, -5 } });
            p.Line(new Col(130, 60, 60), 1, new PL { { 3, -9 }, { 3, -5 } });
        }

        static void Glimmer(Pen p)
        {
            p.Poly(new Col(200, 164, 90), true, new PL { { -20, -36 }, { 20, -36 }, { 28, -20 }, { 28, 26 }, { 18, 38 }, { -18, 38 }, { -28, 26 }, { -28, -20 } });
            p.Poly(new Col(126, 158, 190), false, new PL { { -16, -30 }, { 16, -30 }, { 22, -18 }, { 22, 23 }, { 14, 32 }, { -14, 32 }, { -22, 23 }, { -22, -18 } });
            p.Poly(new Col(176, 206, 230), false, new PL { { -16, -30 }, { -4, -30 }, { -22, 8 }, { -22, -18 } });
            int f = Mod((int)(p.t * 6), 2);
            p.d.Blit(Art.Flame(p.t, 2), (int)(p.x) - 4, (int)(p.y) - 1);
            p.Eyes(0, -10, 8, new Col(30, 30, 60), new Col(190, 220, 240), 6, true);
            foreach (var c in new PL[] { new PL { { 2, 2 }, { 10, -12 }, { 22, -16 } }, new PL { { 2, 2 }, { -10, 14 }, { -14, 31 } }, new PL { { 2, 2 }, { 14, 14 }, { 20, 24 } } })
            {
                p.Line(new Col(240, 250, 255), 1, new PL { c });
            }
        }

        static void Marquee(Pen p)
        {
            bool hot = p.form > 1;
            var (a, b) = hot ? (new Col(255, 70, 90), new Col(255, 226, 130)) : (new Col(176, 40, 78), new Col(232, 214, 190));
            double j = p.beat * 5;
            p.Glow(0, 4, 56, hot ? new Col(70, 20, 24) : new Col(36, 14, 40));
            for (int i = 0; i < 8; i++)
            {
                int x0 = -52 + (i * 13);
                int x1 = -39 + (i * 13);
                p.Poly(Mod(i, 2) != 0 ? a : b, false, new PL { { 0, -40 - j }, { x1, -6 }, { x1, 1 }, { x0, 1 }, { x0, -6 } });
            }
            p.Line(INK, 2, new PL { { -53, -5 }, { 0, -41 - j }, { 53, -5 } });
            for (int i2 = 0; i2 < 8; i2++)
            {
                int x02 = -48 + (i2 * 12);
                int x12 = -36 + (i2 * 12);
                p.Poly(Mod(i2, 2) != 0 ? b : a, false, new PL { { x02, 2 }, { x12, 2 }, { x12 - (B(x12 < 0) * 2), 38 }, { x02 + (B(x02 > 0) * 2), 38 } });
            }
            double m0 = (11 + (Abs(Sin(p.t * 3)) * 5)) + j;
            p.Poly(new Col(20, 10, 30), true, new PL { { 0, 6 }, { m0 + 6, 38 }, { -m0 - 6, 38 } });
            foreach (var s in new int[] { -1, 1 })
            {
                for (int k = 0; k < 3; k++)
                {
                    double x = s * (4 + ((k * m0) / 3.2));
                    p.Poly(CREAM, false, new PL { { x - 2, 12 + (k * 8) }, { x + 2, 12 + (k * 8) }, { x - (s * 3), 18 + (k * 8) } });
                }
            }
            p.Eyes(0, -14, 13, new Col(255, 250, 210), new Col(120, 10, 40), 9, true);
            p.Line(new Col(210, 200, 190), 2, new PL { { 0, -40 - j }, { 0, -54 - j } });
            p.Poly(new Col(90, 220, 180), true, new PL { { 1, -54 - j }, { 16 + (Sin(p.t * 6) * 3), -49 - j }, { 1, -45 - j } });
            for (int i3 = 0; i3 < 9; i3++)
            {
                bool on = (Mod((int)(p.t * 6) + i3, 3) == 0) || hot;
                p.Disc(on ? new Col(255, 240, 150) : new Col(120, 80, 70), -52 + (i3 * 13), 3, 2);
            }
        }

        static void Muggins(Pen p)
        {
            p.Disc(new Col(150, 190, 210), 23, 6, 11);
            p.Disc(new Col(40, 44, 70), 23, 6, 6, false);
            p.Poly(new Col(176, 212, 228), true, new PL { { -22, -14 }, { 22, -14 }, { 18, 30 }, { -18, 30 } });
            p.Poly(new Col(214, 238, 246), false, new PL { { -22, -14 }, { -13, -14 }, { -11, 30 }, { -18, 30 } });
            p.Poly(new Col(120, 76, 50), false, new PL { { -20, -14 }, { -12, -17 }, { 12, -17 }, { 20, -14 }, { 12, -11 }, { -12, -11 } });
            p.Eyes(0, 4, 7, INK, CREAM, 5);
            p.Line(INK, 1, new PL { { -4, 17 }, { 0, 15 }, { 4, 17 } });
            double u = Mod(p.t * 0.3, 1);
            p.Disc(Mix(new Col(170, 170, 190), INK, 0.4 + (u * 0.6)), Sin(p.t) * 4, -22 - (u * 18), 2, false);
            p.Line(new Col(236, 236, 220), 1, new PL { { -10, -16 }, { -15, -4 } });
            p.Box(new Col(220, 90, 90), -19, -4, 7, 7);
        }

        static void Left(Pen p)
        {
            double k = (Abs(Sin(p.t * 2)) * 2) + (p.beat * 4);
            p.Poly(new Col(112, 72, 60), true, new PL { { -20, -22 }, { 4, -22 }, { 6, 4 }, { 28, 10 }, { 32, 26 - k }, { -20, 26 } });
            p.Poly(new Col(150, 100, 80), false, new PL { { -20, -22 }, { -10, -22 }, { -10, 24 }, { -20, 24 } });
            p.Box(new Col(60, 42, 48), -21, 25, 30, 5);
            p.Poly(new Col(60, 42, 48), false, new PL { { 8, 25 }, { 34, 25 - k }, { 34, 30 - k }, { 8, 30 } });
            for (int i = 0; i < 3; i++)
            {
                p.Line(CREAM, 2, new PL { { -4 + (i * 3), -14 + (i * 7) }, { 6 + (i * 3), -16 + (i * 7) } });
            }
            p.Line(CREAM, 1, new PL { { 6, -16 }, { 18, -20 + (Sin(p.t * 3) * 3) }, { 22, -10 } });
            p.Eyes(14, 13, 5, CREAM, INK, 5);
        }

        static void Hearth(Pen p)
        {
            p.Box(new Col(104, 86, 96), -32, -36, 64, 72);
            for (int r2 = 0; r2 < 8; r2++)
            {
                for (int c = 0; c < 4; c++)
                {
                    p.Box(new Col(134, 110, 116), (-31 + (c * 16)) + (Mod(r2, 2) * 4), -28 + (r2 * 8), 11, 5);
                }
            }
            p.Poly(new Col(150, 120, 104), true, new PL { { -37, -36 }, { 37, -36 }, { 33, -28 }, { -33, -28 } });
            p.Poly(new Col(22, 18, 32), true, new PL { { -20, 36 }, { -20, 4 }, { -12, -8 }, { 12, -8 }, { 20, 4 }, { 20, 36 } });
            p.Line(new Col(90, 60, 50), 4, new PL { { -13, 32 }, { 12, 27 } });
            p.Line(new Col(90, 60, 50), 4, new PL { { -12, 27 }, { 13, 32 } });
            if (p.beat > 0.2)
            {
                p.Glow(0, 24, 14, Scale(new Col(110, 46, 18), p.beat));
            }
            p.Eyes(0, 8, 8, new Col(255, 170, 90), new Col(60, 20, 20), 6);
        }

        static void Hushabye(Pen p)
        {
            double a = Sin(p.t * 1.6) * 0.16;
            double c = Cos(a);
            double s = Sin(a);
            PL q(PL pts)
            {
                var l0 = new PL();
                foreach (var (x, y) in pts)
                {
                    l0.Add(new V((x * c) - (y * s), (x * s) + (y * c)));
                }
                return l0;
            }
            p.Line(new Col(150, 112, 90), 4, new PL { q(new PL { { -30, 26 }, { -14, 33 }, { 14, 33 }, { 30, 26 } }) });
            p.Poly(new Col(196, 158, 130), true, new PL { q(new PL { { -28, 0 }, { 28, 0 }, { 22, 27 }, { -22, 27 } }) });
            p.Poly(new Col(224, 190, 160), true, new PL { q(new PL { { -32, -26 }, { -14, -30 }, { -10, 2 }, { -28, 2 } }) });
            p.Poly(new Col(190, 214, 240), true, new PL { q(new PL { { -18, 0 }, { -4, -7 }, { 20, -5 }, { 27, 1 } }) });
            p.Line(new Col(160, 184, 220), 1, new PL { q(new PL { { -6, -4 }, { 20, -1 } }) });
            V e = q(new PL { { 0, 13 } })[0];
            p.Eyes(e.x, e.y, 7, INK, CREAM, 5);
            p.Line(new Col(180, 180, 200), 1, new PL { { -16, -28 }, { -8, -44 }, { 10, -44 } });
            for (int i = 0; i < 3; i++)
            {
                int x = -4 + (i * 8);
                double y = -34 + (Sin((p.t * 2) + i) * 2);
                p.Line(new Col(180, 180, 200), 1, new PL { { x, -44 }, { x, y } });
                p.Poly(new Col(255, 226, 140), false, new PL { { x, y - 3 }, { x + 3, y }, { x, y + 4 }, { x - 3, y } });
            }
        }

        static void Frame(Pen p)
        {
            p.Poly(new Col(176, 128, 70), true, new PL { { -34, -30 }, { 34, -30 }, { 34, 28 }, { -34, 28 } });
            p.Box(new Col(230, 190, 110), -31, -27, 62, 2);
            p.Box(new Col(206, 192, 172), -28, -24, 56, 46);
            foreach (var (x, h, w) in new (int, int, int)[] { (-14, 28, 8), (4, 32, 8), (18, 18, 6) })
            {
                p.Poly(new Col(120, 104, 108), false, new PL { { x - w, 22 }, { (x - w) + 2, 22 - (h * 0.55) }, { (x + w) - 2, 22 - (h * 0.55) }, { x + w, 22 } });
                p.Disc(new Col(226, 214, 196), x, (22 - (h * 0.55)) - 6, w * 0.75, false);
            }
            p.Line(new Col(160, 60, 70), 1, new PL { { -8, 12 }, { 0, 14 } });
            p.Eyes(0, -34 + 4, 10, CREAM, INK, 5);
            p.Line(new Col(130, 120, 140), 1, new PL { { -14, -31 }, { 0, -44 - (p.beat * 2) }, { 14, -31 } });
        }

        static void Latch(Pen p)
        {
            double a = (p.beat * 0.5) + (Sin(p.t * 1.5) * 0.1);
            double c = Cos(a);
            double s = Sin(a);
            V q(double x, double y)
            {
                return new V((x * c) - (y * s), (x * s) + (y * c));
            }
            p.Glow(0, -14, 26, new Col(40, 34, 14));
            p.Line(INK, 9, new PL { q(0, 0), q(0, 38) });
            p.Line(new Col(206, 176, 96), 6, new PL { q(0, 0), q(0, 38) });
            foreach (var y in new int[] { 26, 35 })
            {
                p.Line(new Col(206, 176, 96), 5, new PL { q(0, y), q(13, y) });
            }
            foreach (var (x, y2) in new (int, int)[] { (-10, -14), (10, -14), (0, -26) })
            {
                p.Disc(new Col(206, 176, 96), q(x, y2).x, q(x, y2).y, 11);
            }
            p.Disc(new Col(236, 212, 140), q(0, -16).x, q(0, -16).y, 10, false);
            foreach (var (x2, y3) in new (int, int)[] { (-12, -14), (12, -14), (0, -28) })
            {
                p.Disc(new Col(44, 42, 66), q(x2, y3).x, q(x2, y3).y, 4, false);
            }
            V e = q(0, -13);
            p.Eyes(e.x, e.y, 4, INK, CREAM, 4);
        }

        static void Chime(Pen p)
        {
            p.Poly(new Col(120, 70, 110), true, new PL { { -26, 6 }, { 26, 6 }, { 22, 32 }, { -22, 32 } });
            p.Box(new Col(220, 180, 110), -24, 17, 48, 2);
            p.Poly(new Col(90, 50, 90), true, new PL { { -26, 6 }, { -20, -30 }, { 24, -36 }, { 26, 6 } });
            p.Poly(new Col(190, 206, 236), false, new PL { { -19, 2 }, { -14, -24 }, { 18, -29 }, { 20, 2 } });
            double w = Cos(p.t * 2.5);
            double y = -p.beat * 3;
            p.Poly(new Col(250, 220, 230), true, new PL { { (-10 * Abs(w)) - 3, -2 + y }, { (10 * Abs(w)) + 3, -2 + y }, { 2, -14 + y }, { -2, -14 + y } });
            p.Disc(new Col(255, 236, 216), 0, -17 + y, 4);
            p.Line(new Col(255, 236, 216), 1, new PL { { 0, -12 + y }, { 7 * w, -22 + y } });
            p.Line(new Col(255, 236, 216), 1, new PL { { 0, -12 + y }, { -7 * w, -22 + y } });
            V k = Polar(30, 20, p.t * 2.5, 6);
            p.Line(new Col(220, 180, 110), 2, new PL { { 24, 20 }, { 30, 20 }, k });
            p.Eyes(0, 23, 8, CREAM, INK, 5);
            for (int i = 0; i < 3; i++)
            {
                double u = Mod((p.t * 0.4) + (i / (double)3), 1);
                p.Box(Mix(new Col(255, 230, 160), INK, u), (-20 + (i * 18)) + (Sin((p.t * 3) + i) * 4), -34 - (u * 20), 3, 2);
                p.Box(Mix(new Col(255, 230, 160), INK, u), (-18 + (i * 18)) + (Sin((p.t * 3) + i) * 4), -40 - (u * 20), 1, 7);
            }
        }

        static void Pane(Pen p)
        {
            p.Glow(0, 0, 44, new Col(56, 40, 14));
            p.Box(new Col(74, 62, 84), -28, -36, 56, 70);
            p.Box(new Col(255, 214, 120), -22, -30, 44, 56);
            p.Box(new Col(255, 236, 170), -22, -30, 44, 20);
            foreach (var s in new int[] { -1, 1 })
            {
                double w = 9 + (Sin((p.t * 1.4) + s) * 2);
                p.Poly(new Col(160, 80, 100), false, new PL { { s * 22, -30 }, { s * (22 - w), -30 }, { s * 17, 2 }, { s * (22 - (w * 0.5)), 26 }, { s * 22, 26 } });
            }
            p.Box(new Col(74, 62, 84), -1, -30, 3, 56);
            p.Box(new Col(74, 62, 84), -22, -4, 44, 3);
            p.Box(new Col(110, 94, 116), -32, 32, 64, 5);
            p.Box(new Col(250, 244, 230), 9, 16 + 6, 5, 10);
            p.Poly(EMBER, false, new PL { { 9, 21 }, { 11 + Sin(p.t * 8), 11 - (p.beat * 4) }, { 14, 21 } });
            p.Eyes(0, -17, 10, new Col(90, 50, 50), new Col(255, 236, 170), 6);
        }

        static void Post(Pen p)
        {
            p.Line(INK, 7, new PL { { 0, -14 }, { 0, 58 } });
            p.Line(new Col(70, 76, 100), 4, new PL { { 0, -14 }, { 0, 58 } });
            p.Line(new Col(70, 76, 100), 3, new PL { { -11, 4 }, { 11, 4 } });
            double dim = (Mod(p.t, 3) > 0.2) ? (0.55 + (0.45 * Abs(Sin(p.t * 1.3)))) : 0.1;
            p.Glow(0, -26, 34, Scale(new Col(90, 66, 24), dim));
            p.Poly(new Col(70, 76, 100), true, new PL { { -14, -40 }, { 0, -52 }, { 14, -40 } });
            p.Poly(Mix(new Col(60, 54, 70), new Col(255, 226, 140), dim), true, new PL { { -12, -39 }, { 12, -39 }, { 8, -14 }, { -8, -14 } });
            p.Box(new Col(70, 76, 100), -10, -14, 20, 4);
            p.Eyes(0, -27, 5, new Col(255, 255, 240), new Col(110, 70, 40), 5);
            p.Box(new Col(150, 200, 240), 5, -22 + Mod(p.t * 14, 26), 2, 4);
        }

        static void Elowen(Pen p)
        {
            int f = p.form;
            bool warm = p.form >= 3;
            bool kneel = p.form == 4;
            var (coat, dark, rim) = warm ? (new Col(92, 74, 96), new Col(62, 48, 72), new Col(255, 214, 140)) : (new Col(36, 40, 66), new Col(24, 26, 46), new Col(96, 112, 160));
            int dy = kneel ? 14 : 0;
            p.Glow(0, -8, 56, warm ? new Col(72, 46, 20) : new Col(14, 18, 34));
            if (f == 2)
            {
                for (int i = 0; i < 14; i++)
                {
                    double a = (p.t * 1.1) + ((i * PI) / 7);
                    double r2 = 46 + (Sin((p.t * 2) + (i * 2)) * 8);
                    p.Box(new Col(120, 150, 220), Cos(a) * r2, -4 + ((Sin(a) * r2) * 0.8), 3, 3);
                }
                for (int i2 = 0; i2 < 5; i2++)
                {
                    int y = -34 + (i2 * 17);
                    double x = Mod((p.t * 90) + (i2 * 37), 120) - 60;
                    p.Line(new Col(70, 84, 130), 1, new PL { { x - 16, y }, { x, y - 2 }, { x + 16, y + 1 } });
                }
            }
            int px = !(kneel) ? 30 : 40;
            if (!(kneel))
            {
                p.Line(INK, 5, new PL { { px, 46 }, { px - 2, -44 } });
                p.Line(new Col(150, 112, 80), 3, new PL { { px, 46 }, { px - 2, -44 } });
                p.Line(new Col(190, 160, 100), 2, new PL { { px - 2, -44 }, { px - 9, -48 } });
            }
            if ((f != 2) && !(kneel))
            {
                double fl = Sin(p.t * 9) * 2;
                p.Glow(px - 2, -48, 12, warm ? new Col(80, 50, 20) : new Col(30, 40, 70));
                p.Poly(warm ? new Col(255, 200, 110) : new Col(130, 170, 240), false, new PL { { px - 6, -45 }, { (px - 2) + fl, -58 - (p.beat * 5) }, { px + 2, -45 } });
            }
            int n = 9;
            PL hem = new PL();
            for (int i3 = 0; i3 < n; i3++)
            {
                double u = ((i3 / (double)(n - 1)) * 2) - 1;
                double blow = ((f == 2) ? 14 : 5) * Sin((p.t * ((f == 2) ? 5 : 2)) + (i3 * 0.8));
                hem.Add(new V((u * (20 + ((f == 2) ? 6 : 0))) + (blow * 0.5), (44 + (Mod(i3, 2) != 0 ? 7 : 0)) - (Abs(u) * 2)));
            }
            p.Poly(coat, true, new PL { { -10, -14 + dy }, hem, { 10, -14 + dy } });
            var l0 = new PL();
            foreach (var (x2, y2) in hem.From(4))
            {
                l0.Add(new V((x2 * 0.4) + 5, y2 - 1));
            }
            p.Poly(dark, false, new PL { { 0, -12 + dy }, l0, { 9, -13 + dy } });
            p.Line(rim, 1, new PL { { -10, -12 + dy }, { -15, 14 }, hem[0] });
            for (int i4 = 0; i4 < 4; i4++)
            {
                p.Box(new Col(206, 170, 100), -3, (-4 + dy) + (i4 * 9), 2, 2);
            }
            double up = -p.beat * 6;
            if (kneel)
            {
                foreach (var y3 in new int[] { 22, 34 })
                {
                    p.Line(coat, 6, new PL { { 8, -6 + dy }, { 22, y3 - 4 }, { 34, y3 } });
                    p.Disc(new Col(236, 206, 184), 35, y3, 3);
                }
            }
            else
            {
                p.Line(INK, 8, new PL { { 8, -8 }, { 20, 2 }, { px, -4 } });
                p.Line(coat, 6, new PL { { 8, -8 }, { 20, 2 }, { px, -4 } });
                p.Disc(new Col(226, 200, 190), px, -4, 4);
                V reach = (f == 1) ? new V(-30, 0 + up) : new V(-36, -14 + up);
                p.Line(INK, 8, new PL { { -8, -8 }, { -19, 4 }, reach });
                p.Line(coat, 6, new PL { { -8, -8 }, { -19, 4 }, reach });
                p.Disc(new Col(226, 200, 190), reach.x, reach.y, 4);
            }
            double w = (f == 2) ? 1.6 : 0.7;
            var l1 = new PL();
            for (int k = 0; k < 5; k++)
            {
                l1.Add(new V(-4 - (k * 7), ((-13 + dy) + ((Sin((p.t * 5) + (k * 0.8)) * 3) * w)) + (k * ((f == 2) ? 1 : 3))));
            }
            PL sc = l1;
            p.Line(new Col(150, 56, 66), 5, new PL { sc });
            p.Box(new Col(176, 70, 78), -9, -17 + dy, 18, 5);
            for (int i5 = 0; i5 < 4; i5++)
            {
                double k2 = Sin((p.t * 3) + i5) * ((f == 2) ? 5 : 2);
                p.Line(warm ? new Col(250, 214, 150) : new Col(170, 176, 206), 2, new PL { { -8 + i5, -28 + dy }, { (-13 - i5) + k2, -18 + dy }, { (-14 - (i5 * 2)) + (k2 * 1.5), -6 + dy } });
            }
            p.Disc(warm ? new Col(236, 206, 184) : new Col(186, 186, 208), 0, -25 + dy, 9);
            if (warm)
            {
                foreach (var q in new int[] { -4, 4 })
                {
                    p.Line(new Col(90, 50, 60), 1, new PL { { q - 2, -26 + dy }, { q, -24 + dy }, { q + 2, -26 + dy } });
                    double u2 = Mod((p.t * 0.7) + (B(q > 0) * 0.5), 1);
                    p.Box(new Col(255, 240, 180), q, (-22 + dy) + (u2 * 16), 2, 3);
                }
                p.Line(new Col(170, 90, 90), 1, new PL { { -2, -20 + dy }, { 0, -19 + dy }, { 3, -20 + dy } });
                p.Line(new Col(250, 214, 150), 3, new PL { { -8, -31 + dy }, { 0, -34 + dy }, { 8, -31 + dy }, { 9, -24 + dy } });
            }
            else
            {
                p.Poly(new Col(20, 20, 38), false, new PL { { -9, -26 }, { 9, -26 }, { 9, -20 }, { -9, -20 } });
                foreach (var q2 in new int[] { -4, 4 })
                {
                    p.Box(new Col(190, 214, 255), q2 - 1, -25, 3, (Mod(p.t, 4) > 0.14) ? 3 : 1);
                    if (f == 2)
                    {
                        p.Box(new Col(130, 170, 240), q2, -21 + Mod((p.t * 20) + q2, 14), 1, 4);
                    }
                }
                p.Poly(dark, true, new PL { { -22, -28 }, { -9, -32 }, { 9, -32 }, { 22, -28 }, { 10, -25 }, { -10, -25 } });
                p.Poly(coat, true, new PL { { -10, -31 }, { -7, -46 }, { 8, -43 }, { 10, -31 } });
                p.Box(new Col(150, 56, 66), -9, -34, 19, 3);
            }
        }

        static void Maestro(Pen p)
        {
            bool hot = p.form > 1;
            var (coat, trim, dark) = hot ? (new Col(222, 60, 84), new Col(255, 226, 130), new Col(120, 26, 52)) : (new Col(52, 70, 132), new Col(214, 180, 96), new Col(28, 36, 78));
            double sway = Sin(p.t * 2.2) * 3;
            double up = p.beat * 6;
            p.Glow(0, -4, 48, hot ? new Col(60, 30, 24) : new Col(20, 24, 54));
            foreach (var s in new int[] { -1, 1 })
            {
                p.Poly(dark, true, new PL { { s * 3, 14 }, { s * 13, 14 }, { s * (20 + (Sin((p.t * 3) + s) * 3)), 48 }, { s * 9, 40 } });
            }
            p.Poly(coat, true, new PL { { -17, -16 }, { 17, -16 }, { 12, 18 }, { -12, 18 } });
            p.Poly(new Col(236, 232, 224), false, new PL { { -6, -16 }, { 6, -16 }, { 0, 8 } });
            p.Poly(new Col(20, 14, 30), false, new PL { { -5, -17 }, { 5, -17 }, { 0, -10 } });
            for (int i = 0; i < 3; i++)
            {
                p.Box(trim, -10, -4 + (i * 7), 3, 3);
                p.Box(trim, 8, -4 + (i * 7), 3, 3);
            }
            foreach (var s2 in new int[] { -1, 1 })
            {
                p.Poly(trim, true, new PL { { s2 * 12, -19 }, { s2 * 23, -15 }, { s2 * 21, -10 }, { s2 * 12, -13 } });
            }
            int lx = -34;
            double ly = 6 + sway;
            double rx = 32 + (Cos(p.aim) * 5);
            double ry = (-14 + (Sin(p.aim) * 7)) - up;
            p.Line(new Col(230, 220, 200), 2, new PL { { rx, ry }, { rx + (Cos(p.aim) * 18), (ry + (Sin(p.aim) * 18)) - 4 } });
            foreach (var (gx, gy) in new (double, double)[] { (lx, ly), (rx, ry) })
            {
                p.Disc(new Col(246, 246, 250), gx, gy, 6);
                foreach (var k in new int[] { -1, 0, 1 })
                {
                    p.Box(new Col(246, 246, 250), (gx + (k * 4)) - 1, gy - 9, 2, 5);
                }
            }
            double hy = (-40 + (sway * 0.6)) - up;
            p.Eyes(0, -26, 6, hot ? new Col(255, 240, 170) : new Col(170, 230, 255), INK, 6, hot);
            p.Poly(dark, true, new PL { { -20, hy + 5 }, { 20, hy + 5 }, { 17, hy + 9 }, { -17, hy + 9 } });
            p.Poly(coat, true, new PL { { -12, hy + 5 }, { -14, hy - 15 }, { 14, hy - 15 }, { 12, hy + 5 } });
            p.Poly(trim, false, new PL { { -12, hy + 4 }, { -13, hy - 1 }, { 13, hy - 1 }, { 12, hy + 4 } });
        }

        /// <summary>One drawing per foe number. 0 is unused and 1, the weathervane, is Art.Vane.</summary>
        public static readonly System.Action<Pen>[] All =
        {
            null, null, Drip, Soot, Linen, Tick, Kite, Brolly, Nod, Fizz, Lumora, Postwing, Prisma, Beacon, Twins, Rattle, Cumulo, Whirli, Umbra, Tallow, Tolla, Bob, Anka, Inkle, Nettie, Tincrab, Nora, Skiff, Corky, Brine, Halcyon, Sproing, Pips, Masque, Ace, Gallop, Boomer, Lofty, Tangle, Glimmer, Marquee, Muggins, Left, Hearth, Hushabye, Frame, Latch, Chime, Pane, Post, Elowen, Maestro,
        };
    }
}
