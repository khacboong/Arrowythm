// Dual parts of a level: a second lantern slides in, and one flame looks after both.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    public partial class Game
    {
        Side second;                                     // the second lantern of a level that has dual parts, also while it is away
        /// <summary>open: when it slides in. from: when it gets its own keys. to: when it leaves, once its last arrow is done.</summary>
        readonly List<(double open, double from, double to)> dualParts = new List<(double, double, double)>();
        double slide2;                                   // 0: one lantern in the middle, 1: two side by side
        bool split;                                      // each lantern has its own keys now
        double dualSaid = -9;                            // when the newest dual part began to open

        /// <summary>The second lantern is coming, but its first arrow is not here yet: every key still turns both.</summary>
        bool Together => second != null && sides.Count == 2 && !split;

        void PlanDual(List<Arrow> arrows)
        {
            if (!custom.duals.Any(q => q.on)) return;
            second = new Side(360, sides[0].me);
            second.Give(arrows);
            double lead = Min(1.2, d.travel);
            for (int i = 0; i < custom.duals.Count; i++)
            {
                if (!custom.duals[i].on || i > 0 && custom.duals[i - 1].on) continue;
                int off = custom.duals.FindIndex(i, q => !q.on);
                double from = custom.Time(custom.duals[i].at), to = off < 0 ? double.MaxValue : custom.Time(custom.duals[off].at);
                if (off >= 0) to = arrows.Where(a => a.t >= from - 1e-6 && a.t < to - 1e-6).Select(a => a.t + a.Tail + Shield.LATE + 0.1).Append(to).Max();      // the last tail is played to its end
                if (dualParts.Count > 0 && from - lead - dualParts[dualParts.Count - 1].to < 0.8) { var p = dualParts[dualParts.Count - 1]; p.to = to; dualParts[dualParts.Count - 1] = p; }      // too short a break to leave
                else dualParts.Add((from - lead, from, to));
            }
            if (dualParts.Any(p => customFrom >= p.open && customFrom < p.to)) slide2 = 1;
        }

        void DualParts(double dt, double now)
        {
            if (second == null) return;
            int i = dualParts.FindIndex(p => now >= p.open && now < p.to);
            bool here = i >= 0;
            if (here && sides.Count == 1) { sides = new List<Side> { sides[0], second }; second.shield.Copy(sides[0].shield); dualSaid = now; }
            if (!here && sides.Count == 2) { sides = new List<Side> { sides[0] }; second.shield.held.Clear(); mouseX = mouseY = 0; }
            bool own = here && now >= dualParts[i].from;
            if (own && !split) foreach (var p in sides) p.shield.held.Clear();      // a key that is still down belongs to one of them now
            split = two = own;
            slide2 = here ? Min(1, slide2 + dt / 0.45) : Max(0, slide2 - dt / 0.45);
            double ease = slide2 * slide2 * (3 - 2 * slide2);
            sides[0].cx = (int)Round(Lerp(CX, 120, ease)); second.cx = (int)Round(Lerp(W + 130, 360, ease));
        }

        /// <summary>Every lantern to draw, also one that is on its way out.</summary>
        IEnumerable<Side> Lanterns() => second != null && sides.Count == 1 && slide2 > 0 ? sides.Append(second) : sides;

        /// <summary>One flame, two lanterns: shared hits along the bottom, and whose keys are whose at the top.</summary>
        void DualHud(Surf s, double now)
        {
            var me = sides[0].me;
            if (sides.Count == 2)
            {
                bool loud = now - dualSaid < 2.4 && t % 0.3 < 0.18;
                Text(s, Tip("WASD", "LEFT STICK"), 8, 6, loud ? CREAM : P_COL[0]);
                Text(s, Tip("ARROWS OR MOUSE", "RIGHT STICK"), 472, 6, loud ? CREAM : P_COL[1], 1, 'r');
                if (now - dualSaid < 1.8) foreach (var (o, c) in new[] { (1, INK), (0, AMBER) }) Text(s, "DUAL!", CX + o, 222 + o, c, 2, 'c');
            }
            Text(s, me.score.ToString(), 8, 18);
            if (customFrom > 0) Text(s, "PRACTICE", 8, 30, TEAL);
            int left = HitsLeft;
            s.Fill(INK, 6, 255, 468, 14); s.Fill(BARE, 8, 257, 464, 10);
            s.Fill(CREAM, 8, 257, (int)(464 * me.hpShow / maxhp), 10); s.Fill(EMBER, 8, 257, 464 * me.hp / maxhp, 10); s.Fill(AMBER, 8, 257, 464 * me.hp / maxhp, 2);
            s.Fill(INK, CX - 40, 257, 80, 10);
            Text(s, left + (left == 1 ? " HIT LEFT" : " HITS LEFT"), CX, 259, left > 1 ? CREAM : WARN, 1, 'c');
            if (Duelling) DuelHud(s, now);
        }
    }
}
