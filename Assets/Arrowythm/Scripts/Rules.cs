// Every number that decides how hard the game is, and the player's own level.
using System.Collections.Generic;
using System.Linq;
using static System.Math;

namespace Arrowythm
{
    public class Difficulty
    {
        public double travel, rate, gap, curveSide;
        public int damage;
    }

    public static class Rules
    {
        public const int MAX_LEVEL = 6;                  // maps in the menu, one for each song
        public const int FINAL = 6;
        public const int SAD = 5;                        // from this map on, foes speak softly
        public const int MAP_SKY = 8;                    // backgrounds above this number are maps: MAP_SKY + n
        public const double BURST_GAP = 0.1;
        public const double BUILT_IN_LENGTH = 150;       // seconds of the built-in tune per map

        /// <summary>Closest two arrows may land in a normal turn. Special attacks may go down to 0.1,
        /// but only while every arrow needs the same shield direction.</summary>
        public static double MinGap(int skill) => skill >= 40 ? 0.2 : 0.3;

        // ------------------------------------------------------------- songs
        /// <summary>Words to look for in the file name, and the title.</summary>
        public static readonly Dictionary<string, (string[] words, string title)> SONGS = new Dictionary<string, (string[], string)>
        {
            ["glamour"] = (new[] { "death", "glamo" }, "DEATH BY GLAMOUR"),
            ["hopes"] = (new[] { "hopes", "dreams" }, "HOPES AND DREAMS"),
            ["hero"] = (new[] { "true", "hero" }, "BATTLE AGAINST A TRUE HERO"),
            ["megalo"] = (new[] { "megalovania" }, "MEGALOVANIA"),
            ["asgore"] = (new[] { "asgore" }, "ASGORE"),
            ["finale"] = (new[] { "finale" }, "FINALE"),
        };
        /// <summary>One map: its song, the tune if that song is missing, who you fight (their number in Words and in the pictures),
        /// how hard it is (1 is the gentlest; the last map keeps 50), and how many perfect strikes it takes.</summary>
        public class Map
        {
            public readonly string song, tune, place;
            public readonly int foe, skill, hits;
            public Map(string song, string tune, string place, int foe, int skill, int hits) { this.song = song; this.tune = tune; this.place = place; this.foe = foe; this.skill = skill; this.hits = hits; }
        }
        static readonly Map[] MAPS =
        {
            new Map("glamour", "battle", "ROOFTOPS", 10, 1, 5), new Map("hopes", "battle", "THE BELL TOWER", 20, 1, 6), new Map("hero", "battle", "THE HARBOUR", 30, 3, 6),
            new Map("megalo", "battle", "THE MIDNIGHT FAIR", 40, 3, 7), new Map("asgore", "lament", "THE EMPTY HOUSES", 49, 3, 7), new Map("finale", "lament", "THE BRIDGE", 50, 50, 14),
        };
        public static Map MapOf(int n) => MAPS[n - 1];
        public static readonly Dictionary<string, string> TUNES = new Dictionary<string, string> { ["battle"] = "ROOFTOP WALTZ OF ARROWS", ["lament"] = "EMPTY HOUSES" };
        public static string SongKey(int n) => MapOf(n).song;
        public static string TuneKey(int n) => MapOf(n).tune;

        // ------------------------------------------------------------ arrows
        /// <summary>The map each arrow first appears on. RARE ones only turn up now and then.</summary>
        public static readonly (string kind, int from)[] MAIN = { ("white", 1), ("yellow", 1), ("curved", 2), ("green", 2) };
        public static readonly (string kind, int from)[] RARE = ArrowBook.ALL.Where(a => ArrowBook.RARE.Contains(a.kind)).Select(a => (a.kind, a.from)).ToArray();
        public static bool IsRare(string kind) => ArrowBook.RARE.Contains(kind);

        /// <summary>n: how hard, from 1 to 50.</summary>
        public static Difficulty DifficultyOf(int n, double boost = 0)
        {
            // Steady steps up to map 20, then smaller ones: past there it is already very fast.
            double x = (n <= 20 ? 1 + (n - 1) * 0.5 : 10.5 + (n - 20) * 0.1) + boost;
            return new Difficulty
            {
                travel = Max(0.35, 2.4 * Pow(0.88, x - 1)),            // seconds in flight
                rate = Min(9.0, 0.9 + 0.36 * (x - 1)),                 // arrows per second
                gap = Max(MinGap(n), 0.70 * Pow(0.82, x - 1)),         // usual closest pair
                curveSide = Min(0.5, 0.25 + 0.05 * (x - 2)),           // curved ones ending on a straight side
                damage = 1,                                            // every miss is one hit
            };
        }

        // ------------------------------------------------------------- hits
        public const int HITS = 10;                      // misses that put the light out on a main map; a level of a player has its own number
        public const int HIT_BACK = 30;                  // this many blocks in a row give one hit back
        public const int HIT = 20;                       // how finely the flame of a player's level is counted

        /// <summary>Bosses change form as they lose HP, and each form is this much harder.</summary>
        public static readonly Dictionary<int, double[]> BOSSES = new Dictionary<int, double[]>
        {
            [1] = new[] { 0.5 }, [2] = new[] { 0.5 }, [3] = new[] { 0.5 }, [4] = new[] { 0.5 }, [FINAL] = new[] { 0.7, 1.4 },
        };

        // ------------------------------------------------------------- fight
        public const double TURN = 15;                   // seconds of arrows before you may act
        public const int MIN_HITS = 4;                   // no foe can go down in fewer strikes than this
        public const double SAFE_TIME = 1.0;             // seconds you cannot be hurt after taking a hit
        public const int COMBO_SHOWS = 5;                // a combo appears beside the ring once it passes this
        public const double PAIR_SLOW = 0.65;            // one player guarding two lanterns gets this share of the arrows

        public static readonly Dictionary<int, string> CHEERS = new Dictionary<int, string>
        {
            [10] = "NICE!", [25] = "ON FIRE!", [50] = "BLAZING!", [100] = "UNSTOPPABLE!", [200] = "PURE LIGHT!", [400] = "LEGEND!",
        };

        public const int STRIKE = 20;                    // damage of a strike dead in the middle; no strike ever does more
        /// <summary>Score multiplier: grows evenly with every block in a row, up to x3 at a 100 combo.</summary>
        public static double ComboScore(int combo) => Min(3, 1 + combo * 0.02);
        /// <summary>A strike beside the middle does +0.5% for every block in a row, up to +50%.</summary>
        public static double ComboPower(int combo) => Min(0.5, combo * 0.005);

        /// <summary>A good player lands about 16 a strike, so this is how many turns the fight takes.</summary>
        public static int FoeHp(int n) => MapOf(n).hits * 16;
        /// <summary>HP of each foe on a map. Two together have more than one alone.</summary>
        public static int FoeShare(int n) => (int)Round(FoeHp(n) * (Words.PAIRS.ContainsKey(MapOf(n).foe) ? 0.62 : 1));
        public static int[] FoeIds(int n) => Words.PAIRS.TryGetValue(MapOf(n).foe, out var p) ? new[] { MapOf(n).foe, p.foe } : new[] { MapOf(n).foe };
        public static string FoeNames(int n) => string.Join(" + ", FoeIds(n).Select(k => Words.FOES[k].name));
    }
}
