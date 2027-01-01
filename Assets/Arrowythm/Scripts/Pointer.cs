// The mouse in menus. Each screen marks what can be clicked while it draws itself.
using System;
using System.Collections.Generic;
using static System.Math;
using static Arrowythm.Px;
using static Arrowythm.Dir;

namespace Arrowythm
{
    public partial class Game
    {
        class Zone { public double x, y, w, h; public Action pick, act; public Key key; }
        readonly List<Zone> zones = new List<Zone>();
        double mx = -1, my = -1;

        /// <summary>The cursor is only hidden while arrows fly. Between turns it is back, to pick what to do.</summary>
        public bool HideMouse => state == "play" && phase != "command" && phase != "speech";

        /// <summary>Somewhere to click. pick runs when the mouse moves onto it, then a click presses the key.</summary>
        void Hot(double x, double y, double w, double h, Key key, Action pick = null) => zones.Add(new Zone { x = x, y = y, w = w, h = h, key = key, pick = pick });
        /// <summary>Somewhere to click that does something of its own.</summary>
        void Hot(double x, double y, double w, double h, Action act) => zones.Add(new Zone { x = x, y = y, w = w, h = h, act = act });

        Zone Under()
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (mx >= z.x && my >= z.y && mx < z.x + z.w && my < z.y + z.h) return z;
            }
            return null;
        }

        bool Over(double x, double y, double w, double h) => mx >= x && my >= y && mx < x + w && my < y + h;

        /// <summary>The mouse moved, in the game's own 480x270 pixels.</summary>
        public void PointAt(double x, double y)
        {
            mx = x; my = y;
            if (dragging != null) { dragging(); return; }
            int was = sel;
            Under()?.pick?.Invoke();
            if (sel != was) { typed = st; snd.Play("move"); }
        }

        public void Click(double x, double y)
        {
            pad = null;
            dragging = null;
            if (state == "play" && phase != "command") { if (phase == "speech") KeyDown(Key.Enter); return; }
            mx = x; my = y;
            var z = Under();
            if (z == null) return;
            z.pick?.Invoke();
            if (z.act != null) z.act(); else KeyDown(z.key);
            zones.Clear();                               // the next picture marks its own
        }

        /// <summary>Takes an arrow away in the editor, and does nothing anywhere else.</summary>
        public void RightClick(double x, double y)
        {
            pad = null; mx = x; my = y;
            if (state == "edit" && dragging == null) Rub();
        }

        Action dragging;                                 // follows the mouse until the button comes up
        public void LetGo() { if (dragging == null) return; dragging = null; snd.Play("ok"); var then = afterDrag; afterDrag = null; if (state == "edit") then?.Invoke(); }
        Action afterDrag;                                // what to do once it is let go

        /// <summary>d is 1 for down and -1 for up.</summary>
        public void Wheel(int d)
        {
            if (state == "terms") ScrollTerms(d * 33);
            else if (state == "levels" || state == "edit") KeyDown(d > 0 ? Key.Right : Key.Left);
            else if (state == "setup") KeyDown(d > 0 ? Key.Down : Key.Up);
            else if (state == "awards" || state == "servers" || state == "players" || state == "mine" || state == "files" || state == "songs" || state == "browse" || state == "talk2" || state == "board" || state == "play" && phase == "command" && !duet) KeyDown(d > 0 ? Key.Down : Key.Up);
        }

        /// <summary>The round arrow in the corner of every screen that has a way back.</summary>
        void BackButton(Surf s)
        {
            bool on = Over(3, 3, 28, 28);
            Button(s, 17, 16, on ? 24 : 22, HOME_COL["play"], false);
            s.Poly(INK, new PL { { 9, 16 }, { 18, 8 }, { 18, 24 } });
            s.Fill(INK, 17, 13, 8, 6);
            s.Poly(CREAM, new PL { { 11, 16 }, { 17, 11 }, { 17, 21 } });
            s.Fill(CREAM, 16, 14, 7, 4);
            Hot(3, 3, 28, 28, Key.Esc);
        }
    }
}
