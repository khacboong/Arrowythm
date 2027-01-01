// The arrows, and how each turn is written from a song's beat map.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;

namespace Arrowythm
{
    /// <summary>Directions are eighths of a turn, clockwise on screen, starting at right.</summary>
    public static class Dir { public const int RIGHT = 0, DOWN = 2, LEFT = 4, UP = 6; }

    /// <summary>A song's tempo and how strong each eighth note is.</summary>
    public class BeatMap
    {
        public double bpm, offset, length, pulse;
        public double[] strength = new double[0];
        /// <summary>Seconds between full beats.</summary>
        public double Beat => 60 / (pulse > 0 ? pulse : bpm);
    }

    public class Arrow
    {
        public double t;                                 // when it lands
        public readonly string kind;
        public readonly int start, swing;                // fired from, and the eighths it turns on the way
        public int dir, need;                            // lands on, and what the shield must face
        public int bounces;                              // times it still comes back after a block
        public double hop;                               // seconds from one bounce to the next
        public bool bounced;
        public readonly double sweep;                    // slider: how far round the ring it slides
        public readonly int spin;
        public double travel, ease = 1;                  // ease above 1 brakes near you, below 1 lunges
        public readonly double rush;
        public double hold, wait;
        public int lane;                                 // which lantern it flies at, when one player has two
        public string state = "fly";
        public bool ok, sharp;
        public double slip, off = 9;                     // off: how near the middle of a free shield it came

        public Arrow(double t, string kind, int start, double travel, int spin = 1, double hold = 0, double wait = 0, double rush = 0.3, double sweep = 0)
        {
            this.t = t; this.kind = kind; this.start = start; this.travel = travel; this.spin = spin;
            this.hold = hold; this.wait = wait; this.rush = rush;
            this.sweep = sweep;
            swing = kind == "yellow" ? 2 : kind == "uturn" ? 4 * spin : 0;      // yellow is always a quarter turn clockwise
            dir = Mod(start + swing, 8);
            need = dir;
        }

        const double QUICKEST = 0.35;                    // a faster dance than this cannot be seen

        /// <summary>Its own timing, as its maker set it: how long a tail or a wait is, or how fast it dances, slides or bounces.</summary>
        public Arrow At(double pace)
        {
            if (kind == "green") hold *= pace;
            else if (kind == "blue") { travel += wait * (pace - 1); wait *= pace; }
            else if (kind == "slider") hold /= pace;
            else if (bounces > 0) hop /= pace;
            else travel = Max(Min(travel, QUICKEST), travel / pace);
            return this;
        }

        /// <summary>Seconds it goes on for after it first lands.</summary>
        public double Tail => hold + bounces * hop;
        /// <summary>Where the shield is once all of it has been blocked.</summary>
        public int EndNeed => kind == "slider" ? Mod(need + (int)Round(sweep / (PI / 4)), 8) : need;
        /// <summary>Where the shield must point right now: only a slider moves.</summary>
        public double NeedAng(double now) => Ang8(need) + sweep * Clamp01((now - t) / Max(0.01, hold));

        /// <summary>It was blocked, and comes back for more.</summary>
        public void Bounce()
        {
            bounces--; bounced = true; ok = false; off = 9;
            t += hop; travel = hop;
        }

        /// <summary>1 if it turns clockwise as it flies, -1 if counter-clockwise.</summary>
        public int Way => kind == "curved" ? -spin : spin;
        public bool IsFood => Rules.FOOD.ContainsKey(kind);

        public V Pos(double now, double cx = CX, double cy = CY, double k = 1)
        {
            double rem = t - now, u = rem / travel;      // u is 1 when fired, 0 at the shield
            double a = Ang8(dir), r;
            if (bounced)
            {
                r = R_SHIELD + Sin(Clamp01(u) * PI) * 46;
            }
            else if (swing != 0)
            {
                double a0 = Ang8(start);
                if (u > 0.56) { r = Lerp(TURN_R, SPAWN, (u - 0.56) / 0.44); a = a0; }
                else if (u > 0.26)
                {
                    double f = 1 - (u - 0.26) / 0.30;
                    f = f * f * (3 - 2 * f);
                    r = TURN_R; a = a0 + f * Ang8(swing);
                }
                else { r = Lerp(R_SHIELD, TURN_R, u / 0.26); a = a0 + Ang8(swing); }
            }
            else if (kind == "blue")
            {
                double far = wait + rush;
                r = rem > far ? Lerp(68, SPAWN, (rem - far) / Max(0.01, travel - far)) : rem > rush ? 68 : Lerp(R_SHIELD, 68, rem / rush);
            }
            else if (kind == "stepper")
            {
                double p = Clamp01(1 - u) * 4, step = Min(3, Floor(p)), f = Clamp01((p - step - 0.65) / 0.35);
                r = Lerp(SPAWN, R_SHIELD, (step + f * f) / 4);
            }
            else
            {
                r = Lerp(R_SHIELD, SPAWN, ease != 1 ? Pow(Max(0, u), ease) : u);
                if (kind == "curved") a += spin * 1.15 * Max(0, u);
            }
            if (!bounced && now > t) r = Lerp(R_SHIELD, 9, Clamp01((now - t) / Shield.LATE));      // past the ring: it falls in to the lantern, and only hurts there
            return Polar(cx, cy, a, r * k);
        }

        public double Heading(double now, double cx = CX, double cy = CY, double k = 1)
        {
            if (kind == "blue" || kind == "stepper" || bounced) return Ang8(dir) + PI;      // these stand still or back away for a while
            V a = Pos(now, cx, cy, k), b = Pos(now + 0.012, cx, cy, k);
            return Atan2(b.y - a.y, b.x - a.x);
        }

        /// <summary>The least time it may spend in flight and still be fair.</summary>
        public double Shortest(double b = 0)
        {
            if (kind == "white") return Charts.FASTEST;
            if (Rules.IsRare(kind)) return travel;       // these need their whole dance
            return Max(kind == "yellow" || IsFood ? 1.0 : 0.6, b * 0.8);
        }
    }

    public static class Charts
    {
        public const double FASTEST = 0.45;              // no arrow is ever on screen for less than this
        static readonly int[] EITHER = { 1, -1 }, CROSS = { Dir.RIGHT, Dir.DOWN, Dir.LEFT, Dir.UP };

        /// <summary>One turn is one style: the kinds and the steps between sides both repeat in order.
        /// Name, first map, kinds (w y c g), steps in eighths from one arrow's side to the next.</summary>
        static readonly (string name, int from, string kinds, int[] steps)[] STYLES =
        {
            ("MARCH", 1, "w", new[] { 2 }), ("BACKSPIN", 1, "w", new[] { -2 }), ("CROSSFIRE", 1, "w", new[] { 4, 2 }), ("DOUBLE KNOCK", 1, "w", new[] { 0, 2 }),
            ("HOOKS", 1, "y", new[] { 2 }), ("BAIT", 1, "wwwy", new[] { 2, 2, 2, 4 }), ("SEESAW", 1, "wy", new[] { 4, 2 }),
            ("CORKSCREW", 2, "c", new[] { 2 }), ("CURVEBALL", 2, "wwc", new[] { 4, 2, 2 }), ("SHORT LEASH", 2, "gwww", new[] { 2, 2, -2, 4 }), ("LONG ROPE", 2, "g", new[] { 2 }),
            ("SMOKE RINGS", 3, "wwyy", new[] { 0, 2, 4, 2 }), ("CROSS HOOKS", 3, "yyw", new[] { 4, 2, -2 }), ("THREE WINDS", 3, "wyc", new[] { 2, 2, 4 }),
            ("PINCH", 4, "yc", new[] { 4, -2 }), ("CUT GLASS", 4, "cwy", new[] { 2, 4, -2 }), ("ROPE AND HOOK", 4, "gyy", new[] { 4, 2, 2 }),
            ("BAD WEATHER", 5, "wycy", new[] { 2, 4, -2, 2 }), ("BLIND CORNER", 5, "cy", new[] { 2, 2 }), ("UNDERTOW", 5, "ycc", new[] { 4, 2, 4 }),
            ("EVERY WIND", 6, "wgycwy", new[] { 2, -2, 4, 2, 2, 4 }), ("BAD ODDS", 6, "yywc", new[] { 4, -2, 2, 4 }), ("LAST STREET", 6, "cywy", new[] { -2, 4, 2, 4 }),
        };

        /// <summary>Special attacks: first map, the kinds that take turns in it, seconds between them.</summary>
        public static readonly (string name, int from, string[] kinds, double space)[] SPECIALS =
        {
            ("VOLLEY", 1, new[] { "white" }, 0), ("SWING TIME", 1, new[] { "yellow" }, 0.5), ("PINWHEEL", 2, new[] { "curved" }, 0.45),
            ("TUG OF WAR", 2, new[] { "green" }, 0.5), ("FALSE CALM", 3, new[] { "blue" }, 0.6), ("STAIRWAY", 3, new[] { "stepper" }, 0.5),
            ("SLIPSTREAM", 4, new[] { "slider" }, 0.45), ("DOUBLE TROUBLE", 4, new[] { "double" }, 0.45), ("TURNAROUND", 5, new[] { "uturn" }, 0.5),
            ("STOP AND GO", 5, new[] { "blue", "stepper" }, 0.5), ("LEFT, RIGHT, WRONG", 5, new[] { "yellow", "uturn" }, 0.45),
            ("ENCORE", 6, new[] { "double", "slider" }, 0.45), ("THE WORKS", 6, new[] { "uturn", "stepper", "curved", "double", "blue", "yellow" }, 0.45),
        };

        /// <summary>Arrows do not all fly at one speed: it depends on the attack they belong to. from: how hard the map must be.</summary>
        static readonly (string name, int from)[] ATTACKS = { ("steady", 1), ("drift", 1), ("rush", 2), ("ramp", 3), ("swarm", 4), ("mixed", 6), ("lunge", 8), ("brake", 9) };

        static string Letter(char c) => c == 'w' ? "white" : c == 'y' ? "yellow" : c == 'c' ? "curved" : "green";

        /// <summary>Build any arrow so that it lands on, or curves in to, the given side.</summary>
        public static Arrow Make(double t, string kind, int side, Difficulty d, double beat, PyRandom rnd)
        {
            double tr = d.travel, pause = beat < 0.5 ? beat * 2 : beat;      // long enough to notice in a fast song
            switch (kind)
            {
                case "curved":
                    int turn = rnd.Value() < d.curveSide ? 0 : rnd.Pick(EITHER);
                    return new Arrow(t, kind, Mod(side + turn, 8), tr, rnd.Pick(EITHER));
                case "green": return new Arrow(t, kind, side, tr, hold: pause);
                case "blue":
                    double rush = Max(0.28, tr * 0.22);
                    return new Arrow(t, kind, side, tr * 0.55 + pause + rush, wait: pause, rush: rush);
                case "uturn": return new Arrow(t, kind, Mod(side + 4, 8), Max(1.3, tr * 1.4), rnd.Pick(EITHER));
                case "stepper": return new Arrow(t, kind, side, Max(0.34, beat) * 4 > 2.6 ? Max(0.34, beat / 2) * 4 : Max(0.34, beat) * 4);
                case "double": return new Arrow(t, kind, side, Max(0.8, tr)) { bounces = 1, hop = Max(0.5, pause) };
                case "slider":
                    int far = rnd.Pick(new[] { 1, 1, 2 }), round = rnd.Pick(EITHER);      // a quarter or a half of the ring
                    double each = pause;
                    while (each < 0.75) each += pause;   // slow enough to follow
                    return new Arrow(t, kind, side, Max(1.0, tr), hold: each * far, sweep: round * far * PI / 2);
            }
            return new Arrow(t, kind, side, Rules.FOOD.ContainsKey(kind) ? Max(1.2, tr) : tr);
        }

        /// <summary>Gives the arrows of one turn their speeds.</summary>
        class Attacks
        {
            readonly string name;
            readonly double wild, pace;
            readonly PyRandom rnd;
            int size, left;
            double t0;

            public Attacks(int skill, double pace, PyRandom rnd)
            {
                name = rnd.Pick(ATTACKS.Where(a => skill >= a.from).ToArray()).name;
                wild = Min(1.0, 0.45 + skill * 0.045);
                this.pace = pace; this.rnd = rnd;
            }

            public void Apply(Arrow a)
            {
                if (left <= 0) { size = left = rnd.Range(4, 9); t0 = a.t; }     // speeds run in groups of four to eight
                double done = 1 - left / (double)size;
                left--;
                double mixed = rnd.Pick(new[] { 0.68, 0.85, 1.15, 1.5 });       // always drawn, so every style uses the same luck
                double k = name == "drift" ? 1.45 : name == "rush" ? 0.66 : name == "ramp" ? Lerp(1.45, 0.65, done) : name == "lunge" ? 1.25
                    : name == "brake" ? 0.95 : name == "mixed" ? mixed : 1.0;
                double tr = pace * (1 + (k - 1) * wild);
                if (name == "swarm") tr = pace * 0.9 + (a.t - t0);              // all fired at once, each at its own speed
                if (a.kind == "white") a.ease = name == "lunge" ? 0.72 : name == "brake" ? 1.45 : 1.0;
                a.travel = Max(a.Shortest(pace), Min(tr, 3.2));
            }
        }

        /// <summary>Each foe has a set routine of styles. A map's own styles always open the fight.</summary>
        public static string StyleFor(int level, int turn)
        {
            var open = STYLES.Where(s => level >= s.from).ToList();
            var fresh = open.Where(s => s.from == level).Select(s => s.name).ToList();
            var taste = new PyRandom(level * 7 + 3);
            var rest = open.Select(s => s.name).Where(k => !fresh.Contains(k)).ToList();
            var routine = fresh.Concat(taste.Sample(rest, Min(rest.Count, 7 - fresh.Count))).ToList();
            if (fresh.Count == 0) taste.Shuffle(routine);
            return routine[turn % routine.Count];
        }

        /// <summary>The song's strongest notes in a stretch of time, never closer than the gap.</summary>
        static List<double> NoteTimes(BeatMap song, double start, double end, Difficulty d)
        {
            double slot = 30.0 / song.bpm, off = song.offset;
            var st = song.strength;
            int lo = Max(0, (int)Ceiling((start - off) / slot)), hi = Min(st.Length - 1, (int)((end - off) / slot));
            double mean = st.Sum() / Max(1, st.Length);
            var o = new List<double>();
            int win = Max(4, (int)Round(16 * 0.2 / slot));
            for (int w = lo; w <= hi; w += win)
            {
                var part = Enumerable.Range(w, Min(win, hi - w + 1)).ToList();
                double energy = part.Sum(i => st[i]) / part.Count / Max(0.1, mean);
                int quota = Max(1, (int)Round(d.rate * part.Count * slot * Min(1.25, Max(0.7, energy))));
                var got = new List<double>();
                foreach (int i in part.OrderBy(i => -(st[i] * (i % 4 == 0 ? 1.5 : i % 2 == 0 ? 1.25 : 0.8))))
                {
                    if (got.Count >= quota) break;
                    double t = off + i * slot;
                    if (got.All(g => Abs(t - g) >= d.gap - 0.004) && (o.Count == 0 || Abs(t - o[o.Count - 1]) >= d.gap - 0.004)) got.Add(t);
                }
                got.Sort();
                o.AddRange(got);
            }
            return o;
        }

        /// <summary>All arrows for one turn. The style is scripted; fruit is luck.</summary>
        public static List<Arrow> BuildTurn(int level, BeatMap song, double start, double end, int turn, double boost = 0, long luck = 0, string special = null, bool two = false)
        {
            int skill = Rules.MapOf(level).skill;
            var d = Rules.DifficultyOf(skill, boost);
            if (two) { d.rate *= Rules.PAIR_SLOW; d.gap = Max(0.45, d.gap); d.travel *= 1.3; }      // one beat shared between two lanterns
            var rnd = new PyRandom(level * 1000 + turn);
            var dice = new PyRandom(luck * 97 + turn);
            double beat = song.Beat, first = start + 1.15, last = end - 0.15;
            if (special == "FAREWELL")                   // she stops fighting, and gives you her light
            {
                var gift = new List<Arrow>();
                int side = Dir.UP;
                for (double t = start + 2.4; t <= last;)
                {
                    t = Snap(song.offset, t, beat);
                    gift.Add(new Arrow(t, "white", side, 2.2));
                    side = (side + 2) % 8;
                    t += Max(1.1, beat);
                }
                return gift;
            }
            var speeds = new Attacks(skill, d.travel, rnd);
            List<Arrow> arrows;
            if (special != null) arrows = SpecialArrows(level, song, first, last, special, d, beat, rnd, two);
            else
            {
                arrows = StyleArrows(level, song, first, last, StyleFor(level, turn), d, beat, rnd, turn, two);
                foreach (var a in arrows) if (!Rules.IsRare(a.kind)) speeds.Apply(a);
            }
            AddFruit(ref arrows, level, two ? 0.45 : Rules.MinGap(skill), song.offset, first, last, beat, dice, two);
            for (int i = 0; i < arrows.Count; i++)       // nothing may be fired before the turn starts
            {
                var a = arrows[i];
                double room = a.t - start - 0.05;
                if (room < a.Shortest()) arrows[i] = a = new Arrow(a.t, "white", a.dir, d.travel) { lane = a.lane };
                a.travel = Min(Max(a.travel, a.Shortest()), room);
            }
            return arrows;
        }

        static double Snap(double off, double t, double step) => off + Ceiling((t - off) / step - 0.001) * step;

        static List<Arrow> StyleArrows(int level, BeatMap song, double first, double last, string style, Difficulty d, double beat, PyRandom rnd, int turn, bool two)
        {
            var (_, _, kinds, steps) = STYLES.First(s => s.name == style);
            var times = NoteTimes(song, first, last, d);
            // each lantern walks through the pattern by itself; the turns pass between them in order
            int[] order = two ? rnd.Pick(new[] { new[] { 0, 1 }, new[] { 0, 0, 1, 1 }, new[] { 0, 1, 1, 0 } }) : new[] { 0 };
            int[] sides = { rnd.Pick(CROSS), rnd.Pick(CROSS) }, count = { 0, 0 };
            var arrows = new List<Arrow>();
            double busy = -9;
            int placed = 0;
            var pool = Rules.RARE.Where(r => level >= r.from).Select(r => r.kind).ToArray();
            var guests = new Queue<int>();               // where this turn's rare guests come in: more of them on later maps
            int many = pool.Length == 0 ? 0 : level == Rules.FINAL ? 5 : level == 1 ? 0 : 1 + turn % 2;
            for (int g = 1; g <= many; g++) guests.Enqueue(times.Count * g / (many + 1));
            var stars = new Queue<string>(Rules.RARE.Where(r => r.from == level).Select(r => r.kind));      // this map's new arrows come first
            for (int j = 0; j < times.Count; j++)
            {
                double t = times[j];
                if (t < busy) continue;
                int lane = order[placed++ % order.Length], i = count[lane]++;
                int side = sides[lane] = Mod(sides[lane] + steps[i % steps.Length], 8);
                string kind = Letter(kinds[i % kinds.Length]);
                if (guests.Count > 0 && j >= guests.Peek()) { guests.Dequeue(); kind = stars.Count > 0 ? stars.Dequeue() : rnd.Pick(pool); }
                var a = Make(t, kind, side, d, beat, rnd);
                if (t + a.Tail > last) a = new Arrow(t, kind = "white", side, d.travel);
                a.lane = lane;
                arrows.Add(a);
                busy = a.Tail > 0 ? t + a.Tail + Max(Rules.MinGap(Rules.MapOf(level).skill), d.gap) - 0.004 : Rules.IsRare(kind) ? t + 0.4 - 0.004 : t;
            }
            return arrows;
        }

        static List<Arrow> SpecialArrows(int level, BeatMap song, double first, double last, string name, Difficulty d, double beat, PyRandom rnd, bool two)
        {
            var (_, _, main, space) = SPECIALS.First(s => s.name == name);
            double off = song.offset, gap = two ? 0.45 : Rules.MinGap(Rules.MapOf(level).skill);
            int skill = Rules.MapOf(level).skill;
            double tick = new[] { 1, 2, 3, 4, 6, 8 }.Select(k => beat / k).Where(q => q >= Rules.BURST_GAP).Min();
            var arrows = new List<Arrow>();
            int side = Dir.UP;
            double busy = first;
            space = Max(gap, space * (1.35 - Min(skill, 50) * 0.007) * (two ? 1.3 : 1));
            for (int n = 0; ; n++)
            {
                double t = Snap(off, busy, beat / 2);
                int made = arrows.Count;
                if (t > last) return arrows;
                side = Mod(side + rnd.Pick(new[] { 2, -2, 4 }), 8);
                if (name == "VOLLEY" || n % 5 == 4)      // a machine-gun burst, all from one side
                {
                    int size = rnd.Range(3, 5 + Min(4, skill / 10));
                    for (int k = 0; k < size; k++)
                        if (t + k * tick <= last) arrows.Add(new Arrow(t + k * tick, "white", side, Max(0.8, d.travel)));
                    busy = arrows[arrows.Count - 1].t + Max(gap, 0.4);
                }
                else
                {
                    string kind = n % 4 != 3 ? main[n % main.Length] : "white";
                    var a = Make(t, kind, side, d, beat, rnd);
                    if (t + a.Tail > last) a = new Arrow(t, kind = "white", side, d.travel);
                    arrows.Add(a);
                    busy = t + a.Tail + (kind != "white" ? space : gap);
                }
                if (two) for (int k = made; k < arrows.Count; k++) arrows[k].lane = n % 2;      // a whole burst always goes to one lantern
            }
        }

        /// <summary>At most one fruit a turn: a random beat and a random side, new on every run.</summary>
        static void AddFruit(ref List<Arrow> arrows, int level, double gap, double off, double first, double last, double beat, PyRandom dice, bool two)
        {
            if (dice.Value() > Rules.FOOD_CHANCE) return;
            var all = arrows;
            var beats = new List<double>();
            for (int k = (int)Ceiling((first + 0.2 - off) / beat); k <= (int)((last - off) / beat); k++) beats.Add(off + k * beat);
            var free = beats.Where(q => all.All(a => q <= a.t - gap || q >= a.t + a.Tail + gap));
            // white arrows that land on a full beat can also turn into the fruit
            var swap = all.Where(a => a.kind == "white" && a.t > first + 0.2 && beats.Any(q => Abs(a.t - q) < 0.006)
                && all.All(b => b == a || Abs(b.t - a.t) >= gap - 0.005)).ToList();
            var spots = free.Concat(swap.Select(a => a.t)).ToList();
            if (spots.Count == 0) return;
            double t = dice.Pick(spots);
            int lane = two ? dice.Range(2) : 0;
            var gone = swap.FirstOrDefault(a => a.t == t);
            if (gone != null) arrows.Remove(gone);
            string food = dice.Weighted(Rules.FOODS.Where(k => level >= Rules.FOOD[k].from).ToArray(), k => Rules.FOOD[k].weight);
            arrows.Add(new Arrow(t, food, dice.Pick(CROSS), 1.6) { lane = lane });
            arrows = arrows.OrderBy(a => a.t).ToList();
        }
    }
}
