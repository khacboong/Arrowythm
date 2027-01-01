// Game controllers. Buttons and the D-pad act as the game's keys. A stick does too in menus, but
// while arrows are flying it points the shield at its exact angle.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using static Arrowythm.Dir;

namespace Arrowythm
{
    /// <summary>What the buttons are called on the controller in use.</summary>
    public class PadNames
    {
        public readonly string ok, back, start, select, skipAll;
        public PadNames(string ok, string back, string start, string select, string skipAll) { this.ok = ok; this.back = back; this.start = start; this.select = select; this.skipAll = skipAll; }

        public static readonly PadNames Xbox = new PadNames("A", "B", "MENU", "VIEW", "X"), PlayStation = new PadNames("CROSS", "CIRCLE", "OPTIONS", "SHARE", "SQUARE"), Nintendo = new PadNames("A", "B", "+", "-", "X");
        public static PadNames Of(Gamepad pad) => pad is DualShockGamepad ? PlayStation : IsNintendo(pad) ? Nintendo : Xbox;
        /// <summary>Nintendo puts A on the right and B at the bottom.</summary>
        public static bool IsNintendo(Gamepad pad) => pad.GetType().Name.Contains("Switch");
    }

    public class PadInput
    {
        // Controls in groups of four (right, down, left, up): D-pad, left stick, right stick, face buttons. Then start and select.
        const int DPAD = 0, LEFT_STICK = 4, RIGHT_STICK = 8, FACE = 12, START = 16, SELECT = 17, ALL = 18;
        static readonly Key[] WASD = { Key.D, Key.S, Key.A, Key.W }, ARROWS = { Key.Right, Key.Down, Key.Left, Key.Up };

        class Held
        {
            public Gamepad pad;
            public readonly bool[] on = new bool[ALL], was = new bool[ALL];
            public readonly Key[] sent = new Key[ALL];   // the key each control pressed, so letting go always releases the same one
            public readonly bool[] push = new bool[2], rest = new bool[2];      // each stick: pushed out; must come back before it moves a menu
            public int latest;                           // the stick pushed most recently
        }
        readonly Dictionary<int, Held> pads = new Dictionary<int, Held>();
        int lastUsed;

        public void Read(Game game)
        {
            var all = Gamepad.all;
            game.padCount = all.Count;
            foreach (int id in pads.Keys.Where(id => all.All(p => p.deviceId != id)).ToList())      // unplugged, or out of battery
            {
                foreach (var k in pads[id].sent) if (k != Key.None) game.KeyUp(k);
                pads.Remove(id);
                if (id == lastUsed) { game.LostFocus(); game.pad = null; }
            }
            for (int i = 0; i < all.Count; i++)
            {
                var pad = all[i];
                if (!pads.TryGetValue(pad.deviceId, out var h)) pads[pad.deviceId] = h = new Held { pad = pad };
                Look(h);
                Sticks(game, h, i);
                for (int c = 0; c < ALL; c++)
                {
                    if (h.on[c] == h.was[c]) continue;
                    h.was[c] = h.on[c];
                    if (h.on[c])
                    {
                        game.pad = PadNames.Of(pad);
                        lastUsed = pad.deviceId;
                        h.sent[c] = Meaning(game, pad, i, c);
                        if (h.sent[c] != Key.None) game.KeyDown(h.sent[c]);
                    }
                    else
                    {
                        if (h.sent[c] != Key.None) game.KeyUp(h.sent[c]);
                        h.sent[c] = Key.None;
                    }
                }
            }
        }

        static bool Talking(Game g) => g.state == "talk" || g.state == "ending" || g.state == "play" && g.phase == "speech";

        static void Look(Held h)
        {
            var p = h.pad;
            h.on[DPAD] = p.dpad.right.isPressed; h.on[DPAD + 1] = p.dpad.down.isPressed; h.on[DPAD + 2] = p.dpad.left.isPressed; h.on[DPAD + 3] = p.dpad.up.isPressed;
            h.on[FACE] = p.buttonEast.isPressed; h.on[FACE + 1] = p.buttonSouth.isPressed; h.on[FACE + 2] = p.buttonWest.isPressed; h.on[FACE + 3] = p.buttonNorth.isPressed;
            h.on[START] = p.startButton.isPressed; h.on[SELECT] = p.selectButton.isPressed;
        }

        void Sticks(Game g, Held h, int index)
        {
            for (int s = 0; s < 2; s++)
            {
                var v = (s == 0 ? h.pad.leftStick : h.pad.rightStick).ReadValue();
                int at = s == 0 ? LEFT_STICK : RIGHT_STICK;
                if (g.Turning)
                {
                    bool far = v.magnitude > (h.push[s] ? 0.45f : 0.6f);        // a stick springing back never turns the shield
                    if (far && !h.push[s]) { h.latest = s; g.pad = PadNames.Of(h.pad); lastUsed = h.pad.deviceId; }
                    h.push[s] = h.rest[s] = far;
                    for (int i = 0; i < 4; i++) h.on[at + i] = false;
                    // two lanterns: a stick each; duet: a controller each; otherwise the stick pushed last
                    if (far && (g.two || h.latest == s || !h.push[1 - s]))
                        g.Aim(g.two ? s : g.duet && g.padCount > 1 && index == 0 ? 0 : 1, Mathf.Atan2(-v.y, v.x));
                    continue;
                }
                h.push[s] = false;
                if (h.rest[s] && v.magnitude > 0.35f) continue;
                h.rest[s] = false;
                Stick(v, h.on, at);
            }
        }

        /// <summary>In menus a stick becomes four directions.</summary>
        static void Stick(Vector2 v, bool[] on, int at)
        {
            bool held = on[at] || on[at + 1] || on[at + 2] || on[at + 3];
            bool far = v.magnitude > (held ? 0.35f : 0.55f);           // easier to keep than to start, so it never flickers
            float a = Mathf.Repeat(Mathf.Atan2(-v.y, v.x) * Mathf.Rad2Deg, 360);
            int near = Mathf.RoundToInt(a / 90) % 4;
            for (int i = 0; i < 4; i++) on[at + i] = far && i == near;
        }

        /// <summary>The key a control stands for right now.</summary>
        static Key Meaning(Game g, Gamepad pad, int index, int c)
        {
            bool talking = Talking(g);
            int menu = FACE + (PadNames.IsNintendo(pad) ? 3 : 2);          // X does the same as the menu button, except while turning
            if (g.state != "edit" && (c == START || c == menu && !g.Turning)) return talking ? Key.SkipAll : g.state == "play" || g.state == "pause" ? Key.Esc : Key.Enter;
            if (c == SELECT) return g.state == "talk" ? Key.Esc : Key.Tab;      // leaves a briefing
            if (g.state == "edit" && c >= FACE)          // the editor: menu or X leaves, B rubs out, and the one left over plays the song
            {
                if (c == START || c == menu) return Key.Esc;
                return c == FACE + (PadNames.IsNintendo(pad) ? 0 : 1) ? Key.Z : c == FACE + (PadNames.IsNintendo(pad) ? 1 : 0) ? Key.Erase : Key.Space;
            }
            bool playing = g.state == "play", duet = playing && g.duet, choosing = duet && g.phase == "command";
            bool first = duet && g.padCount > 1 && index == 0;             // duet: with one controller, the keyboard is player 1
            if (c >= FACE && !g.Turning)
            {
                int ok = PadNames.IsNintendo(pad) ? 0 : 1, way = c - FACE;
                if (talking && way < 2) return way == ok ? Key.Next : Key.Skip;
                if (way == ok) return !choosing ? Key.Z : first ? Key.D : Key.Right;
                if (way == 1 - ok) return !choosing ? Key.X : first ? Key.A : Key.Left;
                return Key.None;
            }
            bool left = duet ? first : playing && g.two && c < RIGHT_STICK;      // two lanterns: each hand turns its own
            return (left ? WASD : ARROWS)[c % 4];
        }
    }
}
