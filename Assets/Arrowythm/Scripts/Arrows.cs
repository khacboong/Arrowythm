// The arrows, and how each turn is written from a song's beat map.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using UnityEngine;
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
            return Max(kind == "yellow" ? 1.0 : 0.6, b * 0.8);
        }
    }

    public static class Charts
    {
        public const double FASTEST = 0.45;              // no arrow is ever on screen for less than this
        static readonly int[] EITHER = { 1, -1 };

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
            return new Arrow(t, kind, side, tr);
        }

        /// <summary>One stretch of a main level's song, between two fights.</summary>
        public class Part
        {
            public string name;
            public bool special;
            public double start, end;
            public List<object> arrows, gift;            // gift: what flies instead on the very last turn of the last level
        }

        static readonly Dictionary<string, List<Part>> read = new Dictionary<string, List<Part>>();

        /// <summary>The main levels are fixed: every arrow is in a file in Resources/Arrowythm/Charts, so each play is the same.
        /// key: the song, or the built-in tune if the song is missing. They have different beats, so each has its own chart.</summary>
        public static List<Part> Of(int level, string key, bool duet)
        {
            string file = level + "-" + key + (duet && Words.PAIRS.ContainsKey(Rules.MapOf(level).foe) ? "-duet" : "");      // two foes: a duet has one each, alone you guard both lanterns
            if (read.TryGetValue(file, out var parts)) return parts;
            var o = (Dictionary<string, object>)Json.Read(Resources.Load<TextAsset>("Arrowythm/Charts/" + file).text);
            parts = ((List<object>)o["parts"]).Cast<Dictionary<string, object>>().Select(p => new Part
            {
                name = (string)p["name"], special = (bool)p["special"], start = (double)p["start"], end = (double)p["end"],
                arrows = (List<object>)p["arrows"], gift = p.TryGetValue("gift", out var g) ? (List<object>)g : null,
            }).ToList();
            return read[file] = parts;
        }

        /// <summary>New arrows from a part of a chart.</summary>
        public static List<Arrow> Arrows(List<object> from) => from.Cast<Dictionary<string, object>>().Select(o =>
        {
            double Num(string k, double usual = 0) => o.TryGetValue(k, out var v) ? (double)v : usual;
            return new Arrow(Num("t"), (string)o["kind"], (int)Num("from"), Num("fly"), (int)Num("spin", 1), Num("hold"), Num("wait"), Num("rush", 0.3), Num("sweep"))
            {
                ease = Num("ease", 1), lane = (int)Num("lane"), bounces = (int)Num("bounces"), hop = Num("hop"),
            };
        }).ToList();
    }
}
