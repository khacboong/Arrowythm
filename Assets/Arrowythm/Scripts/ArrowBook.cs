// Every arrow in the game: its name, what it does, and the map it first appears on.
using System.Collections.Generic;
using System.Linq;

namespace Arrowythm
{
    public class ArrowInfo
    {
        public readonly string kind, name, about;
        public readonly int from;
        public ArrowInfo(string kind, string name, int from, string about) { this.kind = kind; this.name = name; this.from = from; this.about = about; }
    }

    public static class ArrowBook
    {
        public static readonly ArrowInfo[] ALL =
        {
            new ArrowInfo("white", "WHITE", 1, "FACE THE SIDE IT COMES FROM."),
            new ArrowInfo("yellow", "YELLOW", 1, "SWINGS A QUARTER TURN CLOCKWISE. BLOCK THE NEXT SIDE."),
            new ArrowInfo("curved", "CURVED", 2, "BENDS AS IT FLIES. IT MAY LAND ON A SIDE OR A CORNER."),
            new ArrowInfo("green", "GREEN", 2, "HAS A LONG TAIL. KEEP THE SHIELD THERE UNTIL IT ENDS."),
            new ArrowInfo("blue", "BLUE", 3, "STOPS, WAITS, THEN RUSHES IN. FACE ITS SIDE."),
            new ArrowInfo("stepper", "STEPPER", 3, "JUMPS CLOSER IN FOUR STEPS, ON THE BEAT."),
            new ArrowInfo("slider", "SLIDER", 4, "LANDS, THEN SLIDES AROUND THE RING. FOLLOW IT WITH THE SHIELD."),
            new ArrowInfo("double", "DOUBLE", 4, "BOUNCES OFF AND HITS THE SAME SIDE AGAIN. STAY THERE."),
            new ArrowInfo("uturn", "U-TURN", 5, "SWINGS HALFWAY ROUND AND LANDS ON THE OPPOSITE SIDE."),
        };
        public static readonly Dictionary<string, ArrowInfo> OF = ALL.ToDictionary(a => a.kind);

        /// <summary>Kinds that turn up now and then instead of filling whole turns.</summary>
        public static readonly HashSet<string> RARE = new HashSet<string>(ALL.Select(a => a.kind).Except(new[] { "white", "yellow", "curved", "green" }));

        /// <summary>The arrows that are new on a map.</summary>
        public static IEnumerable<ArrowInfo> NewOn(int map) => ALL.Where(a => a.from == map);
    }
}
