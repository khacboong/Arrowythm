// The looks and colours your flame can have, and the advancements that unlock them.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Arrowythm
{
    public class Look
    {
        public readonly string name;
        public readonly int drop;                        // how far the hat sits below the top of the lantern
        public readonly string[] hat;
        public readonly (int row, string text)[] face;
        public Look(string name, int drop, string[] hat, params (int, string)[] face) { this.name = name; this.drop = drop; this.hat = hat; this.face = face; }
    }

    public class Tint
    {
        public readonly string name;
        public readonly Col hot, edge, core;
        public readonly bool moving, dark;               // moving: runs through the colours; dark: glowing eyes
        public Tint(string name, Col hot, Col edge, Col core, bool moving = false, bool dark = false) { this.name = name; this.hot = hot; this.edge = edge; this.core = core; this.moving = moving; this.dark = dark; }

        public (Col hot, Col edge, Col core) At(int hue)
        {
            if (!moving) return (hot, edge, core);
            if (name == "GALAXY")
            {
                double u = Math.Abs(hue - 12) / 12.0;
                return (Px.Mix((120, 90, 255), (255, 90, 200), u), Px.Mix((50, 30, 130), (120, 30, 130), u), (236, 220, 255));
            }
            return (Wheel(hue / 24.0, 1), Wheel(hue / 24.0 + 0.08, 0.7), (255, 250, 235));
        }

        static Col Wheel(double h, double v)
        {
            int Part(double o) => (int)(255 * v * Px.Clamp01(Math.Abs(Px.Mod(h + o, 1.0) * 6 - 3) - 1 + 0.25));
            return new Col(Part(0), Part(2 / 3.0), Part(1 / 3.0));
        }
    }

    public class Advancement
    {
        public readonly string id, name, how, look, tint;
        public readonly int goal;
        public readonly Func<Game, int> have;
        public Advancement(string id, string name, string how, int goal, Func<Game, int> have, string look = null, string tint = null)
        {
            this.id = id; this.name = name; this.how = how; this.goal = goal; this.have = have; this.look = look; this.tint = tint;
        }
        public string Prize => look != null ? look + " FLAME" : tint + " COLOUR";
    }

    public static class Icons
    {
        public static readonly Dictionary<char, Col> CLOTH = new Dictionary<char, Col>
        {
            ['y'] = (255, 214, 84), ['r'] = (226, 62, 76), ['c'] = (206, 122, 74), ['p'] = (255, 160, 170), ['k'] = (30, 26, 48), ['w'] = (247, 240, 226),
            ['g'] = (112, 210, 96), ['d'] = (52, 128, 72), ['v'] = (112, 72, 190), ['u'] = (70, 44, 128), ['t'] = (84, 224, 196),
        };

        public static readonly Look[] LOOKS =
        {
            new Look("CLASSIC", 0, null),
            new Look("SPROUT", 0, new[] { ".gg...gg.", "ggdg.gdgg", ".ggdgdgg.", "...gdg...", "....d...." }),
            new Look("CAT", 2, new[] { ".c..........c.", "ccc........ccc", "cpcc......ccpc", "cppcc....ccppc" }),
            new Look("BOW", 1, new[] { "rr.....rr", "rrrr.rrrr", "rrrrprrrr", "rrrr.rrrr", "rr.....rr" }),
            new Look("CROWN", 1, new[] { "y....y....y", "yy..yyy..yy", "yyyyyyyyyyy", "yryyytyyyry", "yyyyyyyyyyy" }),
            new Look("DEVIL", 2, new[] { "r..........r", "rr........rr", ".rr......rr.", ".rrr....rrr." }, (6, ".k.....k.")),
            new Look("HALO", -2, new[] { "..yyyyyyyy..", ".yy......yy.", "..yyyyyyyy.." }),
            new Look("WIZARD", 1, new[] { "......vv...", ".....vvv...", "....vvv....", "....vyvv...", "...vvvvv...", "...vvvyvv..", "uuuuuuuuuuu" }),
            new Look("STAR", 0, new[] { "....y....", "....y....", "yyyywyyyy", ".yywwwyy.", "..yywyy..", ".yyy.yyy.", ".y.....y." }),
            new Look("PIRATE", 1, new[] { "....kkkkk....", "..kkkwkwkkk..", ".kkkkkwkkkkk.", "kkkkkwkwkkkkk", "kwwwwwwwwwwwk" }, (6, ".....kkk."), (7, ".....kkk."), (8, ".....kkk.")),
            new Look("DJ", 9, new[] { "...tttttttttt...", "..t..........t..", ".t............t.", ".t............t.", "ttt..........ttt", "tkt..........tkt", "tkt..........tkt", "ttt..........ttt" }),
            new Look("SPOOKY", 0, null, (6, ".kk...kk."), (7, ".kk...kk."), (8, ".kk...kk."), (9, "...kkk..."), (10, "...kkk...")),
        };

        public static readonly Tint[] TINTS =
        {
            new Tint("EMBER", (255, 178, 64), (240, 98, 54), (255, 240, 190)),
            new Tint("MINT", (120, 240, 190), (40, 160, 130), (232, 255, 244)),
            new Tint("OCEAN", (90, 170, 255), (40, 80, 200), (220, 240, 255)),
            new Tint("ROSE", (255, 130, 160), (200, 50, 100), (255, 232, 236)),
            new Tint("LIME", (190, 240, 80), (90, 160, 40), (246, 255, 214)),
            new Tint("VIOLET", (190, 130, 255), (110, 50, 190), (244, 230, 255)),
            new Tint("ICE", (180, 236, 255), (90, 160, 220), (255, 255, 255)),
            new Tint("GOLD", (255, 224, 90), (200, 140, 30), (255, 252, 220)),
            new Tint("BLOOD", (220, 40, 50), (120, 16, 40), (255, 190, 170)),
            new Tint("BUBBLEGUM", (255, 150, 220), (90, 170, 240), (255, 240, 250)),
            new Tint("TOXIC", (150, 255, 60), (120, 40, 160), (236, 255, 190)),
            new Tint("SUNSET", (255, 130, 70), (170, 50, 140), (255, 226, 150)),
            new Tint("MOONLIGHT", (236, 236, 250), (130, 130, 170), (255, 255, 255)),
            new Tint("SHADOW", (70, 60, 110), (34, 28, 60), (24, 20, 44), false, true),
            new Tint("GALAXY", (120, 90, 255), (50, 30, 130), (236, 220, 255), true),
            new Tint("RAINBOW", (255, 100, 100), (200, 60, 60), (255, 255, 255), true),
        };

        static int Cleared(Game g, int n) => g.cleared.Contains(n) ? 1 : 0;

        public static readonly Advancement[] ALL =
        {
            new Advancement("map1", "FIRST LIGHT", "CLEAR ANY MAP.", 1, g => g.cleared.Count, tint: "MINT"),
            new Advancement("map10", "CURTAIN CALL", "BEAT LUMORA ON MAP 1.", 1, g => Cleared(g, 1), look: "BOW"),
            new Advancement("map20", "RING THE BELL", "BEAT TOLLA ON MAP 2.", 1, g => Cleared(g, 2), look: "HALO"),
            new Advancement("map30", "SAFE HARBOUR", "BEAT HALCYON ON MAP 3.", 1, g => Cleared(g, 3), look: "PIRATE"),
            new Advancement("map40", "SHOW'S OVER", "BEAT MARQUEE AND MAESTRO ON MAP 4.", 1, g => Cleared(g, 4), look: "WIZARD"),
            new Advancement("map50", "HER LAST ROUND", "BEAT ELOWEN ON MAP 6.", 1, g => Cleared(g, 6), look: "CROWN"),
            new Advancement("block100", "SMALL SHIELD", "BLOCK 100 ARROWS.", 100, g => g.Stat("blocks"), look: "SPROUT"),
            new Advancement("block1000", "STEADY HANDS", "BLOCK 1000 ARROWS.", 1000, g => g.Stat("blocks"), tint: "OCEAN"),
            new Advancement("block10000", "UNBREAKABLE", "BLOCK 10000 ARROWS.", 10000, g => g.Stat("blocks"), tint: "GALAXY"),
            new Advancement("perfect500", "ON THE BEAT", "GET 500 PERFECTS.", 500, g => g.Stat("perfects"), tint: "LIME"),
            new Advancement("perfect5000", "METRONOME", "GET 5000 PERFECTS.", 5000, g => g.Stat("perfects"), look: "DJ"),
            new Advancement("combo50", "WARMING UP", "REACH A 50 COMBO.", 50, g => g.Stat("combo"), tint: "ROSE"),
            new Advancement("combo100", "TRIPLE SCORE", "REACH A 100 COMBO.", 100, g => g.Stat("combo"), tint: "SUNSET"),
            new Advancement("combo250", "WILDFIRE", "REACH A 250 COMBO.", 250, g => g.Stat("combo"), look: "DEVIL"),
            new Advancement("death10", "TRY AGAIN", "RUN OUT OF FLAME 10 TIMES.", 10, g => g.Stat("deaths"), tint: "BLOOD"),
            new Advancement("death100", "NINE LIVES AND THEN SOME", "RUN OUT OF FLAME 100 TIMES.", 100, g => g.Stat("deaths"), look: "CAT"),
            new Advancement("level10", "BRIGHTER", "WIN A MAIN MAP WITH 5 HITS LEFT.", 5, g => g.Stat("hitsleft"), tint: "VIOLET"),
            new Advancement("level20", "AS BRIGHT AS IT GETS", "WIN A MAIN MAP WITH ALL 10 HITS LEFT.", Rules.HITS, g => g.Stat("hitsleft"), tint: "GOLD"),
            new Advancement("s1", "SPOTLESS", "GET AN S RANK ON ANY MAP.", 1, g => g.best.Values.Count(b => b.rank == "S"), look: "STAR"),
            new Advancement("s25", "SHINING", "GET AN S RANK ON ALL 6 MAPS.", Rules.MAX_LEVEL, g => g.best.Values.Count(b => b.rank == "S"), tint: "RAINBOW"),
            new Advancement("arrows", "COLLECTOR", "BLOCK EVERY KIND OF ARROW ONCE.", ArrowBook.ALL.Length, g => g.met.Count, tint: "BUBBLEGUM"),
            new Advancement("slider50", "SMOOTH", "FOLLOW 50 SLIDERS TO THE END.", 50, g => g.Stat("sliders"), tint: "ICE"),
            new Advancement("double50", "KNOCK KNOCK", "BLOCK 50 DOUBLE ARROWS.", 50, g => g.Stat("doubles"), tint: "TOXIC"),
            new Advancement("food25", "BULLSEYE", "STRIKE DEAD CENTRE 25 TIMES.", 25, g => g.Stat("centres"), tint: "MOONLIGHT"),
            new Advancement("uturn50", "THE LONG WAY ROUND", "BLOCK 50 U-TURN ARROWS.", 50, g => g.Stat("uturns"), look: "SPOOKY"),
            new Advancement("flawless", "NOT A SCRATCH", "CLEAR 10 MAPS WITHOUT A MISS.", 10, g => g.Stat("flawless"), tint: "SHADOW"),
        };

        /// <summary>What unlocks a look or colour, or null if everyone has it.</summary>
        public static Advancement For(bool look, int i) => ALL.FirstOrDefault(a => look ? a.look == LOOKS[i].name : a.tint == TINTS[i].name);
    }
}
