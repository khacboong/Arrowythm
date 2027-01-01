// The square code a phone's 2FA app scans. One fixed size (version 5, 37 squares wide) is enough for every account.
using System.Collections.Generic;
using System.Text;

namespace Arrowythm
{
    public static class Qr
    {
        public const int SIZE = 37, ROOM = 106;
        const int DATA = 108, SPARE = 26;

        static int Times(int a, int b)
        {
            int r = 0;
            for (; b > 0; b >>= 1) { if ((b & 1) != 0) r ^= a; a <<= 1; if (a > 255) a ^= 0x11D; }
            return r;
        }

        public static bool[,] Make(string text)
        {
            var t = Encoding.ASCII.GetBytes(text.Length > ROOM ? text.Substring(0, ROOM) : text);
            // what it says: "bytes", how many, the bytes, then filling
            var bits = new List<bool>();
            void Put(int v, int n) { for (int i = n - 1; i >= 0; i--) bits.Add((v >> i & 1) != 0); }
            Put(4, 4); Put(t.Length, 8);
            foreach (byte b in t) Put(b, 8);
            Put(0, 4);
            for (int i = 0; bits.Count < DATA * 8; i++) Put(i % 2 == 0 ? 0xEC : 0x11, 8);
            // spare bytes, so a phone can read it even when part is hidden
            var rule = new int[SPARE];
            rule[SPARE - 1] = 1;
            for (int i = 0, root = 1; i < SPARE; i++, root = Times(root, 2))
                for (int j = 0; j < SPARE; j++) rule[j] = Times(rule[j], root) ^ (j + 1 < SPARE ? rule[j + 1] : 0);
            var rest = new int[SPARE];
            for (int i = 0; i < DATA; i++)
            {
                int v = 0;
                for (int j = 0; j < 8; j++) v = v << 1 | (bits[i * 8 + j] ? 1 : 0);
                int k = v ^ rest[0];
                for (int j = 0; j < SPARE; j++) rest[j] = (j + 1 < SPARE ? rest[j + 1] : 0) ^ Times(rule[j], k);
            }
            foreach (int r in rest) Put(r, 8);

            var on = new bool[SIZE, SIZE];
            var kept = new bool[SIZE, SIZE];
            void Set(int x, int y, bool v) { if (x >= 0 && y >= 0 && x < SIZE && y < SIZE) { on[x, y] = v; kept[x, y] = true; } }
            for (int i = 0; i < SIZE; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); }
            foreach (var (cx, cy) in new[] { (3, 3), (SIZE - 4, 3), (3, SIZE - 4) })
                for (int x = -4; x <= 4; x++) for (int y = -4; y <= 4; y++) { int d = System.Math.Max(System.Math.Abs(x), System.Math.Abs(y)); Set(cx + x, cy + y, d != 2 && d != 4); }
            for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) Set(30 + x, 30 + y, System.Math.Max(System.Math.Abs(x), System.Math.Abs(y)) != 1);
            const int FORMAT = 0x77C4;                   // the least protection, pattern 0
            for (int i = 0; i < 15; i++)
            {
                bool v = (FORMAT >> i & 1) != 0;
                if (i < 6) Set(8, i, v); else if (i < 8) Set(8, i + 1, v); else if (i == 8) Set(7, 8, v); else Set(14 - i, 8, v);
                if (i < 8) Set(SIZE - 1 - i, 8, v); else Set(8, SIZE - 15 + i, v);
            }
            Set(8, SIZE - 8, true);
            int at = 0;
            for (int right = SIZE - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int step = 0; step < SIZE; step++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j, y = (right + 1 & 2) == 0 ? SIZE - 1 - step : step;
                        if (kept[x, y]) continue;
                        on[x, y] = (at < bits.Count && bits[at++]) ^ (x + y) % 2 == 0;
                    }
            }
            return on;
        }
    }
}
