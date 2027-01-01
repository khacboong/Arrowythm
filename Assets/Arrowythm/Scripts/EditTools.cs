// The editor's hands: adding, selecting, dragging and painting arrows, and the dual triggers.
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;
using Arrowythm.Online;

namespace Arrowythm
{
    public partial class Game
    {
        const int TRIGGER = 2;                           // in a selection: 0 and 1 are the players' arrows, and this is a dual trigger
        static readonly (string id, string word)[] TOOLS = { ("click", "CLICK"), ("box", "BOX"), ("many", "MANY") };
        string tool = "click";                           // what the left button does in the lanes
        bool trig;                                       // the dual trigger is chosen instead of an arrow
        int who, partAt;                                 // whose arrows are being edited, and the trigger that began that part
        readonly HashSet<(int at, int aim, int who)> chosen = new HashSet<(int, int, int)>();
        bool reaching;                                   // something is being dragged through the lanes, so the view moves at its edges
        double scrollAt;
        (double at, double y)? boxFrom;
        int? hovered;                                    // the trigger whose little menu is showing
        static int StripY => TY + LH * 8;

        static (int at, int aim, int who) Key_(Note n) => (n.at, Aim(n), n.who);

        void Remember()
        {
            undo.Push((work.d.notes.ToList(), work.d.duals.ToList()));
            if (undo.Count > 200) { var keep = undo.Take(100).Reverse().ToList(); undo.Clear(); foreach (var k in keep) undo.Push(k); }
        }

        void Undo()
        {
            if (dragging != null) return;
            if (undo.Count == 0) { snd.Play("back"); return; }
            (work.d.notes, work.d.duals) = undo.Pop();
            chosen.Clear(); tuned = null; hovered = null;
            snd.Play("move");
        }

        // --------------------------------------------------------- player 2
        /// <summary>The beats of the dual part that is being edited, or everything for player 1.</summary>
        (int from, int to) DualPart()
        {
            if (who == 1 && !work.d.duals.Any(q => q.at == partAt && q.on)) { who = 0; chosen.Clear(); }      // its trigger is gone
            if (who == 0) return (0, int.MaxValue);
            foreach (var q in work.d.duals) if (q.at > partAt) return (partAt, q.at);
            return (partAt, int.MaxValue);
        }

        void EditPlayer(int next, int at = 0)
        {
            who = next; partAt = at;
            chosen.Clear(); tuned = null; trig = false;
            if (next == 1) cur = at;
            snd.Play("ok");
            if (next == 1) Tell("NOW YOU EDIT PLAYER 2, FROM THIS TRIGGER TO THE NEXT ONE.");
            else note = "";
        }

        /// <summary>Says no to an arrow of player 2 outside its part.</summary>
        bool Outside(int at)
        {
            var (from, to) = DualPart();
            if (at >= from && at < to) return false;
            Tell("PLAYER 2 ONLY HAS ARROWS FROM THIS TRIGGER TO THE NEXT ONE.", true);
            return true;
        }

        // ---------------------------------------------------- adding and erasing
        /// <summary>Undoes the newest change if it made the level impossible.</summary>
        bool Fits()
        {
            if (!(work.d.Wrong() is string why)) return true;
            (work.d.notes, work.d.duals) = undo.Pop();
            Tell(why + ".", true);
            return false;
        }

        /// <summary>Put the chosen arrow here. The same arrow again takes it away; another one replaces it.</summary>
        void Place(int at, int side)
        {
            if (at < 0 || Outside(at)) return;
            int i = work.d.notes.FindIndex(n => Key_(n) == (at, side, who));
            if (i >= 0 && work.d.notes[i].kind == kindAt) { Remember(); work.d.notes.RemoveAt(i); snd.Play("back"); return; }
            Remember();
            if (Put(at, side)) snd.Play("block"); else undo.Pop();
        }

        /// <summary>Adds the chosen arrow, in the place of another one. False if it is there already or does not fit.</summary>
        bool Put(int at, int side)
        {
            var was = work.d.notes;
            int i = was.FindIndex(n => Key_(n) == (at, side, who));
            if (i >= 0 && was[i].kind == kindAt) return false;
            work.d.notes = was.Where((n, k) => k != i).Append(new Note { at = at, kind = kindAt, side = SideFor(kindAt, side), who = who }).ToList();
            if (work.d.Wrong() is string why) { work.d.notes = was; Tell(why + ".", true); return false; }
            work.d.Sort();
            return true;
        }

        /// <summary>A trigger turns dual mode on where it is off, and off where it is on. One that is there already is taken away.</summary>
        void PlaceTrigger(int at)
        {
            Remember();
            var l = work.d.duals;
            if (l.RemoveAll(q => q.at == at) > 0) { snd.Play("back"); return; }
            bool on = !work.d.Dual(at);
            l.Add(new Trigger { at = at, on = on });
            work.d.Sort();
            if (!Fits()) return;
            snd.Play("ok");
            Tell(on ? "DUAL STARTS HERE. POINT AT THE TRIGGER TO EDIT PLAYER 2." : "DUAL ENDS HERE.");
        }

        /// <summary>Everything that is selected, or else the arrow under the cursor.</summary>
        void Erase()
        {
            if (dragging != null) return;
            if (chosen.Count == 0)
            {
                int i = work.d.notes.FindIndex(n => Key_(n) == (cur, LANES[laneAt], who));
                if (i < 0) return;
                Remember();
                work.d.notes.RemoveAt(i);
            }
            else
            {
                Remember();
                work.d.notes.RemoveAll(n => chosen.Contains(Key_(n)));
                work.d.duals.RemoveAll(q => chosen.Contains((q.at, 0, TRIGGER)));
                chosen.Clear();
                if (!Fits()) return;
            }
            tuned = null;
            snd.Play("back");
        }

        // ------------------------------------------------------ under the mouse
        int LaneUnder => Max(0, Min(7, (int)Floor((my - TY) / LH)));
        bool OnStrip => my >= StripY;
        /// <summary>How near the mouse must be to something: less on a fine grid, so the line next to it stays free.</summary>
        double Near => Max(4, Min(8, Snap * PX_BEAT / (double)LevelData.BEAT / 2));
        double Far(int at) => Abs(TX + (at - look) * PX_BEAT / (double)LevelData.BEAT + 1 - mx);

        /// <summary>The arrow under the mouse, or -1. Only those of the player that is being edited.</summary>
        int NoteUnder()
        {
            if (rolling || !Over(TX - 6, TY, TW + 6, LH * 8)) return -1;
            int side = LANES[LaneUnder], hit = -1;
            double least = Near;
            for (int i = 0; i < work.d.notes.Count; i++)
            {
                var n = work.d.notes[i];
                if (n.who == who && Aim(n) == side && n.at >= look && Far(n.at) < least) { least = Far(n.at); hit = i; }
            }
            return hit;
        }

        int? TriggerUnder()
        {
            if (rolling || !Over(TX - 6, StripY, TW + 6, 12)) return null;
            int? hit = null;
            double least = Max(6, Near);
            foreach (var q in work.d.duals) if (q.at >= look && Far(q.at) < least) { least = Far(q.at); hit = q.at; }
            return hit;
        }

        (int at, int aim, int who)? ItemUnder()
        {
            if (OnStrip) return TriggerUnder() is int q ? (q, 0, TRIGGER) : ((int, int, int)?)null;
            int i = NoteUnder();
            return i < 0 ? ((int, int, int)?)null : Key_(work.d.notes[i]);
        }

        /// <summary>Right click: rub out what is under the mouse. UNDO brings it back.</summary>
        void Rub()
        {
            if (!(ItemUnder() is (int, int, int) hit)) return;
            Remember();
            if (hit.Item3 == TRIGGER) work.d.duals.RemoveAll(q => q.at == hit.Item1);
            else work.d.notes.RemoveAll(n => Key_(n) == hit);
            chosen.Remove(hit);
            tuned = null; hovered = null;
            if (Fits()) snd.Play("back");
        }

        // ------------------------------------------------------- the left button
        void Press()
        {
            if (rolling) { StopRoll(); return; }
            note = "";
            var hit = ItemUnder();
            if (!OnStrip) laneAt = LaneUnder;
            if (tool != "many" && hit != null)
            {
                if (!chosen.Contains(hit.Value)) { chosen.Clear(); chosen.Add(hit.Value); }
                Grab(hit.Value);
                return;
            }
            if (tool == "box") { StartBox(); return; }
            chosen.Clear();
            int at = Pointed();
            if (OnStrip || trig) { if (!work.d.duals.Any(q => q.at == at)) PlaceTrigger(at); return; }
            if (tool == "many") { Paint(); return; }
            if (Outside(at)) return;
            int old = work.d.notes.FindIndex(n => Key_(n) == (at, LANES[laneAt], who));
            if (old < 0) Place(at, LANES[laneAt]);
        }

        /// <summary>Everything that is selected follows the mouse: beats go with it left and right, sides up and down.</summary>
        void Grab((int at, int aim, int who) hit)
        {
            var d = work.d;
            var notes = d.notes.ToList();
            var duals = d.duals.ToList();
            var group = chosen.ToList();
            var moving = notes.Where(n => chosen.Contains(Key_(n))).ToList();
            var rest = notes.Where(n => !chosen.Contains(Key_(n))).ToList();
            var others = duals.Where(q => !chosen.Contains((q.at, 0, TRIGGER))).ToList();
            int first = group.Min(q => q.at), last = group.Max(q => q.at), row = LaneUnder, part = partAt;
            var rows = moving.Select(n => Array.IndexOf(LANES, Aim(n))).DefaultIfEmpty(0).ToList();
            int top = rows.Min(), bottom = rows.Max();
            bool trigger = hit.who == TRIGGER, triggers = others.Count < duals.Count, kept = false, apart = false;
            var (from, to) = DualPart();
            double x0 = mx, y0 = my;
            (int, int) now = (0, 0);
            StartDrag(() =>
            {
                if (!apart && Abs(mx - x0) < 3 && Abs(my - y0) < 3) return;
                apart = true;                            // a shaky click moves nothing
                int by = Max(-first, Pointed() - hit.at), down = trigger || moving.Count == 0 ? 0 : Max(-top, Min(7 - bottom, LaneUnder - row));
                if (who == 1 && !triggers) by = Max(from - first, to == int.MaxValue ? by : Min(to - 1 - last, by));
                if (who == 1 && !triggers && to != int.MaxValue && hit.at + by != Pointed()) by = Max(from - first, (int)Floor((hit.at + by) / (double)Snap) * Snap - hit.at);      // still on the grid
                if ((by, down) == now) return;
                var moved = moving.Select(n => { int aim = LANES[Array.IndexOf(LANES, Aim(n)) + down]; n.at += by; n.side = SideFor(n.kind, aim); return n; }).ToList();
                var spots = new HashSet<(int, int, int)>(moved.Select(Key_));
                var flags = duals.Where(q => picked_(q.at)).Select(q => { q.at += by; return q; }).ToList();
                var (n0, q0) = (d.notes, d.duals);
                d.notes = rest.Where(n => !spots.Contains(Key_(n))).Concat(moved).ToList();
                d.duals = others.Where(q => flags.All(f => f.at != q.at)).Concat(flags).ToList();
                d.Sort();
                if (d.Wrong() is string why) { (d.notes, d.duals) = (n0, q0); Tell(why + ".", true); return; }
                now = (by, down);
                if (!kept) { kept = true; undo.Push((notes, duals)); }
                chosen.Clear();
                foreach (var q in group) chosen.Add((q.at + by, q.who == TRIGGER ? 0 : LANES[Array.IndexOf(LANES, q.aim) + down], q.who));
                if (who == 1 && picked_(part)) partAt = part + by;
                cur = hit.at + by;
                if (!trigger) laneAt = Array.IndexOf(LANES, hit.aim) + down;
                snd.Play("move");
            });
            bool picked_(int at) => group.Contains((at, 0, TRIGGER));
        }

        void StartBox()
        {
            chosen.Clear();
            boxFrom = (Time_, my);
            StartDrag(() =>
            {
                var (at, y) = boxFrom.Value;
                double a = Min(at, Time_), b = Max(at, Time_), top = Min(y, my), low = Max(y, my), slack = 3.0 * LevelData.BEAT / PX_BEAT;
                chosen.Clear();
                foreach (var n in work.d.notes)
                {
                    double mid = TY + Array.IndexOf(LANES, Aim(n)) * LH + LH / 2.0;
                    if (n.who == who && n.at >= a - slack && n.at <= b + slack && mid >= top - 4 && mid <= low + 4) chosen.Add(Key_(n));
                }
                if (low >= StripY + 3) foreach (var q in work.d.duals) if (q.at >= a - slack && q.at <= b + slack) chosen.Add((q.at, 0, TRIGGER));
            });
            afterDrag = () => { boxFrom = null; KeepView(); if (chosen.Count > 0) Tell(Chosen() + " SELECTED. DRAG ONE OF THEM TO MOVE THEM ALL."); };
        }

        string Chosen() => chosen.Count == 1 ? "1" : chosen.Count.ToString();

        /// <summary>An arrow on every grid line the mouse passes while the button is down.</summary>
        void Paint()
        {
            int last = Pointed(), put = 0;
            bool said = false;
            Remember();
            void Here(int at)
            {
                var (from, to) = DualPart();
                if (at < from || at >= to) { if (!said) Outside(at); said = true; return; }
                if (Put(at, LANES[laneAt])) { put++; cur = at; snd.Play("block"); }
            }
            Here(last);
            StartDrag(() =>
            {
                int to = Pointed(), lane = LaneUnder;
                if (to == last && lane == laneAt) return;
                laneAt = lane;
                while (to != last) { last += Math.Sign(to - last) * Min(Snap, Abs(to - last)); Here(last); }
                Here(to);
            });
            afterDrag = () => { if (put == 0) undo.Pop(); KeepView(); };
        }

        void StartDrag(Action follow)
        {
            reaching = true; tuned = null; hovered = null;
            dragging = () => { if (state == "edit" && !rolling) follow(); };
            afterDrag = KeepView;
        }

        /// <summary>After a drag the view stays where it is, so the cursor comes along.</summary>
        void KeepView()
        {
            reaching = false;
            int wide = TW * LevelData.BEAT / PX_BEAT;
            if (cur < look + 12 || cur > look + wide - 24) cur = Max(0, (int)Ceiling((cur < look + 12 ? look + 12 : look + wide - 24 - Snap) / (double)Snap) * Snap);
        }

        void EdgeScroll()
        {
            if (dragging == null) { reaching = false; boxFrom = null; return; }
            if (!reaching || t < scrollAt) return;
            int step = mx > TX + TW - 7 ? Snap : mx < TX + 5 && look > 0 ? -Snap : 0;
            if (step == 0 || look + step > work.d.At(LevelData.LONGEST)) return;
            scrollAt = t + Max(0.03, Snap / 300.0);
            look = Max(0, look + step);
            dragging();
        }

        /// <summary>The exact beat under the mouse, not on the grid.</summary>
        double Time_ => look + (mx - TX) * LevelData.BEAT / PX_BEAT;

        // ------------------------------------------------------------- drawing
        static void Frame(Surf s, int x, int y, int w, int h, Col c) { s.Fill(c, x, y, w, 1); s.Fill(c, x, y + h - 1, w, 1); s.Fill(c, x, y, 1, h); s.Fill(c, x + w - 1, y, 1, h); }
        static int TileAt(int i) => 13 + i * 91 / 2;
        void Slot(Surf s, int x, int y, bool on) { Round(s, INK, x, y, 45, 48); Round(s, on ? AMBER : Over(x, y, 45, 48) ? CREAM : (104, 96, 150), x + 1, y + 1, 43, 45); Round(s, on ? (92, 62, 30) : (34, 28, 66), x + 3, y + 3, 39, 41); }

        /// <summary>The row under the lanes: a bar wherever there are two lanterns, and a flag for every trigger.</summary>
        void DrawTriggers(Surf s, double ppt, int wide)
        {
            var l = work.d.duals;
            s.Fill((20, 16, 38), TX, StripY, TW, 11);
            int X(int at) => TX + (int)Max(0, Min(TW, (at - (long)look) * ppt));
            for (int i = 0; i < l.Count; i++)
                if (l[i].on) { int a = X(l[i].at), b = X(i + 1 < l.Count ? l[i + 1].at : int.MaxValue); s.Fill(who == 1 && l[i].at == partAt ? P_COL[1] : Mix(INK, P_COL[1], 0.5), a, StripY + 3, b - a, 5); }
            foreach (var q in l)
            {
                if (q.at < look || q.at > look + wide - 2) continue;
                int x = X(q.at);
                bool on = chosen.Contains((q.at, 0, TRIGGER));
                Col col = q.on ? P_COL[1] : SLATE;
                s.Fill(col, x, TY, 1, LH * 8);
                Round(s, on ? CREAM : INK, x - 7, StripY - 1, 15, 13); Round(s, col, x - 6, StripY, 13, 11);
                Text(s, q.on ? "2" : "1", x + 1, StripY + 2, CREAM, 1, 'c');
            }
            // whose arrows: a button while it is player 2
            if (who == 0) Text(s, "TRIGGERS", 20, StripY + 2, trig ? AMBER : DIM);
            else
            {
                bool over = Over(8, StripY, 73, 11);
                Round(s, over ? CREAM : P_COL[0], 8, StripY - 1, 73, 12); Text(s, "< PLAYER 1", 45, StripY + 2, INK, 1, 'c', false);
                Hot(8, StripY - 1, 73, 12, () => EditPlayer(0));
            }
        }

        /// <summary>The little menu of a trigger, while the mouse is on it.</summary>
        void DrawTriggerBox(Surf s, double ppt)
        {
            const int w = 176, h = 24;
            int Left(int at) => Max(8, Min(TX + TW - w, TX + (int)((at - look) * ppt) - w / 2));
            if (rolling || dragging != null) { hovered = null; return; }
            bool stay = hovered != null && Over(Left(hovered.Value), StripY - h, w, h + 1);
            if (!stay) hovered = TriggerUnder();
            if (hovered == null) return;
            int at = hovered.Value, i = work.d.duals.FindIndex(q => q.at == at);
            if (i < 0) { hovered = null; return; }
            bool on = work.d.duals[i].on, here = who == 1 && partAt == at;
            int x = Left(at), y = StripY - h;
            Panel(s, x, y, w, h, on ? P_COL[1] : SLATE);
            Hot(x, y, w, h, () => { });
            void Push(int bx, int bw, string word, Col col, Action act)
            {
                bool over = Over(bx, y + 4, bw, 16);
                Round(s, INK, bx - 1, y + 4, bw + 2, 16); Round(s, over ? Mix(col, CREAM, 0.35) : col, bx, y + 5, bw, 14);
                Text(s, word, bx + bw / 2, y + 9, CREAM, 1, 'c');
                Hot(bx, y + 4, bw, 16, act);
            }
            Push(x + 6, on ? 68 : w - 12, on ? "DUAL: ON" : "DUAL: OFF. CLICK TO TURN ON", on ? (52, 120, 50) : SLATE, () =>
            {
                Remember();
                work.d.duals[i] = new Trigger { at = at, on = !on };
                if (Fits()) snd.Play("ok");
            });
            if (on) Push(x + 80, w - 86, here ? "EDIT PLAYER 1" : "EDIT PLAYER 2", here ? (140, 84, 40) : (30, 110, 150), () => EditPlayer(here ? 0 : 1, at));
        }

        void DrawBox(Surf s, double ppt)
        {
            if (boxFrom == null) return;
            int a = (int)Max(TX, Min(TX + TW, TX + (boxFrom.Value.at - look) * ppt)), b = (int)Max(TX, Min(TX + TW, mx));
            int c = (int)Max(TY, Min(StripY + 11, boxFrom.Value.y)), e = (int)Max(TY, Min(StripY + 11, my));
            Frame(s, Min(a, b), Min(c, e), Abs(a - b) + 1, Abs(c - e) + 1, AMBER);
        }

        /// <summary>What the left button does: three buttons, the chosen one lit.</summary>
        void DrawTools(Surf s)
        {
            for (int i = 0; i < TOOLS.Length; i++)
            {
                var (id, word) = TOOLS[i];
                int x = 334 + i * 47;
                bool on = tool == id;
                Hot(x, 149, 46, 15, () => { tool = id; note = ""; snd.Play("move"); });
                Round(s, INK, x - 1, 149, 48, 15); Round(s, on ? AMBER : Over(x, 149, 46, 15) ? Mix(SLATE, CREAM, 0.3) : SLATE, x, 150, 46, 13);
                Text(s, word, x + 23, 153, on ? INK : CREAM, 1, 'c', !on);
            }
        }

        /// <summary>What the trigger does, as a picture.</summary>
        void DrawTwo(Surf s, int cx, int cy)
        {
            for (int i = 0; i < 2; i++)
            {
                int x = cx - 32 + i * 64;
                s.Circle(Mix(INK, P_COL[i], 0.5), x, cy, 30, 1); Art.Hero(s, x, cy, t); Art.Shield(s, x, cy, t * (i == 0 ? 1.4 : -1.1));
            }
            Text(s, "DUAL", cx, 18, AMBER, 1, 'c'); Text(s, "DUAL FROM HERE", cx, 122, CREAM, 1, 'c'); Text(s, "TO THE NEXT TRIGGER", cx, 134, CREAM, 1, 'c');
        }

        string EditAdvice(string about)
        {
            int lost = work.d.notes.Count(work.d.Stray);
            if (lost > 0) return (lost == 1 ? "1 ARROW OF PLAYER 2 IS" : lost + " ARROWS OF PLAYER 2 ARE") + " OUTSIDE DUAL, SO " + (lost == 1 ? "IT DOES" : "THEY DO") + " NOT PLAY.";
            if (chosen.Count > 1) return chosen.Count + " SELECTED. DRAG ONE OF THEM TO MOVE THEM ALL. BACKSPACE DELETES THEM.";
            if (trig) return "CLICK A BEAT: DUAL STARTS THERE. THE NEXT TRIGGER ENDS IT.";
            return about.Length > 78 ? about.Substring(0, 78) : about;
        }

        string ToolTip_ => tool == "box" ? "DRAG A BOX TO SELECT   THEN DRAG TO MOVE   RIGHT CLICK DELETES" : tool == "many" ? "HOLD AND DRAG TO ADD MANY   RIGHT CLICK DELETES   ESC BACK"
            : "CLICK ADDS OR SELECTS   DRAG MOVES   RIGHT CLICK DELETES   ESC BACK";
    }
}
