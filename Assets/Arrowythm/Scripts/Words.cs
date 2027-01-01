// Every word the game says, and its fixed tables. Safe to edit: nothing here is code.
using System.Collections.Generic;

namespace Arrowythm
{
    public class FoeInfo
    {
        public readonly string name, title, brief, win;
        public readonly string[] say;
        public FoeInfo(string name, string title, string brief, string[] say, string win)
        {
            this.name = name; this.title = title; this.brief = brief; this.say = say; this.win = win;
        }
    }

    public static class Words
    {
        /// <summary>Map names. Index 0 is unused.</summary>
        public static readonly string[] NAMES =
        {
            "LEVEL",
            "LIGHT BREEZE",
            "SHIFTING AIR",
            "BACKDRAFT",
            "GOLDEN HOUR",
            "CROSSWIND",
            "LONG GUST",
            "SQUALL",
            "FALSE CALM",
            "GALE",
            "WHIRLWIND",
            "SECOND WIND",
            "PRISM SKY",
            "UPDRAFT",
            "TWIN GUSTS",
            "TEMPEST",
            "THUNDERHEAD",
            "CYCLONE",
            "BLACK SQUALL",
            "LAST LIGHT",
            "EYE OF THE STORM",
            "SEA SPRAY",
            "UNDERTOW",
            "INK TIDE",
            "GLASS WATER",
            "RED TIDE",
            "TRUE NORTH",
            "PAPER SAILS",
            "LONG SWELL",
            "THE DEEP",
            "HALCYON'S RETURN",
            "OPENING NIGHT",
            "LOADED DICE",
            "TWO FACES",
            "THE LAST ACE",
            "HOBBY STORM",
            "BIG BANG",
            "RED BALLOON",
            "NO STRINGS",
            "MIRROR WIND",
            "UNDER THE BIG TOP",
            "COLD TEA",
            "BY THE DOOR",
            "ASHES",
            "LULLABY",
            "NOBODY SMILE",
            "NO SUCH LOCK",
            "WOUND DOWN",
            "STILL LIT",
            "END OF THE STREET",
            "HER LAST ROUND",
        };

        /// <summary>Every foe: name, title, briefing, what they say first, and what they say when you win.</summary>
        public static readonly FoeInfo[] FOES =
        {
            null,
            new FoeInfo("VANE", "THE WEATHERVANE", "A COPPER SPIRIT ON THE TALLEST ROOF. IT POINTS, AND ARROWS FOLLOW. WHITE ARROWS ONLY.", new[] { "OH. A LITTLE FLAME, ON MY ROOF? I ONLY POINT WHERE THE WIND GOES. HOLD STILL." }, "HM. THE WIND LIKES YOU."),
            new FoeInfo("DRIP", "THE RAIN BUCKET", "IT CATCHES EVERY LEAK IN TOWN AND NEVER COMPLAINS. NEW: YELLOW ARROWS SWING A QUARTER TURN CLOCKWISE.", new[] { "PLIP. FIRE NEAR THE BUCKET? PLOP. THAT IS MY WHOLE JOB, YOU KNOW." }, "PLIP... FINE. STAY DRY."),
            new FoeInfo("SOOT", "THE CHIMNEY GHOST", "MADE OF OLD SMOKE AND OLDER GRUDGES. WHITE AND YELLOW ARROWS NOW TAKE TURNS.", new[] { "FLAMES USED TO LIVE BELOW ME. THEY ALL LEFT. DO NOT LOOK AT ME." }, "YOU COULD VISIT. SOMETIMES."),
            new FoeInfo("LINEN", "THE LOST BEDSHEET", "BLEW OFF A WASHING LINE NINE YEARS AGO AND LOVED IT. WATCH FOR FRUIT IN THE WIND. CATCH IT!", new[] { "WHEEE! OH! ARE YOU THE SUN? I AM NOT READY TO BE DRY!" }, "WARM! YOU ARE SO WARM!"),
            new FoeInfo("TICK", "THE LATE CLOCK", "ALWAYS FOUR MINUTES BEHIND AND FURIOUS ABOUT IT. NEW: CURVED ARROWS. HOLD TWO KEYS FOR CORNERS.", new[] { "YOU ARE EARLY. OR I AM LATE. EITHER WAY IT IS YOUR FAULT." }, "TIME WELL SPENT. DO NOT TELL."),
            new FoeInfo("KITE", "THE RUNAWAY", "SNAPPED ITS OWN STRING TO SEE THE SEA. NEW: GREEN ARROWS HAVE A TAIL. HOLD UNTIL IT ENDS.", new[] { "HOLD ON TIGHT! THAT IS WHAT THEY ALWAYS TOLD ME. NOW YOU TRY." }, "YOU HELD ON. I NEVER COULD."),
            new FoeInfo("BROLLY", "THE UPSIDE UMBRELLA", "TURNED INSIDE OUT IN A STORM AND NOW THINKS IT IS A BAT.", new[] { "SKREEE! I AM A TERRIFYING CREATURE OF THE NIGHT! ...ARE YOU SCARED YET?" }, "A LITTLE SCARED? PLEASE?"),
            new FoeInfo("NOD", "THE SLEEPY MOON LAMP", "HAS NOT STAYED AWAKE THROUGH ONE FIGHT. NEW: BLUE ARROWS STOP, WAIT, THEN RUSH IN.", new[] { "ZZZ... OH, WE STARTED? SORRY. I WILL JUST... REST... MY... NOW!" }, "GOOD FIGHT... GOOD NIGHT..."),
            new FoeInfo("FIZZ", "THE BROKEN NEON SIGN", "USED TO SAY OPEN. NOW IT ONLY SAYS PEN. VERY TOUCHY ABOUT IT.", new[] { "BZZT! LOOK AT ME! NOT YOU, EVERYONE ELSE! THE BOSS IS WATCHING TONIGHT!" }, "BZZT. OKAY. YOU GLOW BETTER."),
            new FoeInfo("LUMORA", "BOSS: THE SPOTLIGHT MOTH", "STAR OF THE NIGHT SKY, IN HER OWN OPINION. SHE TAKES IT EASY AT FIRST.", new[] { "DARLING! A LIVE FLAME, ON MY STAGE! DO YOU KNOW WHAT MOTHS DO TO FLAMES? WE ADORE THEM." }, "TAKE THE BOW, DARLING. YOU EARNED IT."),
            new FoeInfo("POSTWING", "THE UNSENT LETTER", "NOBODY EVER POSTED IT, SO IT GREW WINGS. IT IS ADDRESSED TO YOU.", new[] { "FINALLY, THE RIGHT ADDRESS! SIGN HERE. AND HERE. AND HERE. AND HERE." }, "DELIVERED! AT LAST!"),
            new FoeInfo("PRISMA", "THE FALLEN CHANDELIER", "EVERY COLOUR AT ONCE, AND NO FAVOURITE. EXPECT A LITTLE OF EVERYTHING.", new[] { "RED? NO, BLUE. NO! WAIT. LET ME START AGAIN. NO, STAY THERE." }, "I CHOOSE... ORANGE. LIKE YOU."),
            new FoeInfo("BEACON", "THE TINY LIGHTHOUSE", "FAR FROM THE SEA AND TOO PROUD TO ASK FOR DIRECTIONS.", new[] { "HALT, SMALL SHIP! YOU ARE NOT A SHIP? THEN WHY ARE YOU LIT?" }, "SAFE HARBOUR TO YOU, SMALL SHIP."),
            new FoeInfo("HOB AND NOB", "THE KETTLE TWINS", "THEY FINISH EACH OTHER'S WHISTLES. BEWARE: SOME ARROWS NOW LAND IN QUICK PAIRS.", new[] { "WE HEARD - THERE WAS - A FIRE - AT LAST! COULD YOU - HOLD STILL - UNDER US?" }, "TEA - ANY TIME - YOU LIKE."),
            new FoeInfo("RATTLE", "THE LOOSE COG", "FELL OUT OF THE CLOCK TOWER. THE BELL HAS BEEN IN A BAD MOOD SINCE.", new[] { "CLANK! SHE THINKS I LEFT ON PURPOSE. CLANK! I ONLY SLIPPED!" }, "TELL HER I MISS THE NOISE."),
            new FoeInfo("CUMULO", "THE STORM KING", "A VERY SMALL CLOUD WITH A VERY LARGE CROWN.", new[] { "KNEEL! OR FLICKER! WHATEVER YOU DO! I HAVE THUNDER AND I AM NEARLY READY TO USE IT!" }, "YOU MAY BE MY ROYAL CANDLE."),
            new FoeInfo("WHIRLI", "THE GARDEN PINWHEEL", "SPINS WHEN HAPPY. SPINS WHEN SAD. IT IS HARD TO TELL.", new[] { "ROUND AND ROUND! I THINK THIS IS WHAT HAPPY FEELS LIKE!" }, "AGAIN! AGAIN! ...LATER?"),
            new FoeInfo("UMBRA", "THE POCKET ECLIPSE", "IT DOES NOT HATE THE LIGHT. IT JUST STANDS IN THE WAY.", new[] { "SHH. FOR ONE SONG, LET IT BE DARK. NOTHING BAD HAPPENS IN THE DARK. MOSTLY." }, "THERE YOU ARE. STILL SHINING."),
            new FoeInfo("TALLOW", "THE CANDLE QUEEN", "SHE WAS BRIGHT ONCE. SHE GUARDS THE LAST STAIR TO THE BELL TOWER.", new[] { "I BURNED AS YOU BURN. GO HOME, CHILD, WHILE THERE IS SOMETHING LEFT OF YOU." }, "THEN BURN FOR BOTH OF US."),
            new FoeInfo("TOLLA", "BOSS: THE BELL GIANT", "THE GREAT BELL OF THE TOWER, CRACKED AND ALONE. IT HAS A LOT OF HP.", new[] { "FOR A HUNDRED YEARS I RANG, AND NOBODY RANG BACK. ONE LAST SONG, LITTLE LIGHT. LET THEM HEAR IT." }, "SO THAT IS WHAT AN ANSWER SOUNDS LIKE."),
            new FoeInfo("BOB", "THE LOYAL BUOY", "TOLD TO STAY PUT THIRTY YEARS AGO. HE HAS NEVER ONCE CONSIDERED LEAVING.", new[] { "HALT! ROUGH SEAS AHEAD! I MAY NOT MOVE, BUT I CAN BE VERY DISCOURAGING!" }, "PASS, BRAVE LIGHT. I'LL BE HERE."),
            new FoeInfo("ANKA", "THE SUNKEN ANCHOR", "LET GO OF HER SHIP SO IT COULD OUTRUN THE STORM. SHE STILL CHECKS THE HORIZON.", new[] { "I HELD ON UNTIL HOLDING ON WAS THE WRONG THING. SHOW ME YOU KNOW THE DIFFERENCE." }, "HEAVY HEART. STEADY HANDS."),
            new FoeInfo("INKLE", "THE SPILLED INKWELL", "WROTE HALF THE SHIP'S LOG, THEN GREW ARMS OUT OF IMPATIENCE.", new[] { "CHAPTER ONE! A SMALL FLAME FACES EIGHT ARMS AND A STRONG VOCABULARY!" }, "THE END. GOOD TWIST."),
            new FoeInfo("NETTIE", "THE GLASS FLOAT", "A FISHING FLOAT THAT LEARNED TO SWIM. MOSTLY LIGHT, SLIGHTLY STINGING.", new[] { "OH, YOU GLOW TOO! IS IT LONELY FOR YOU? IT IS A BIT LONELY FOR ME." }, "TWO GLOWS! THAT IS A CROWD!"),
            new FoeInfo("TINCRAB", "THE CANNED CRAB", "HIS HOUSE SAYS PEACHES. HE WILL FIGHT ANYONE WHO MENTIONS IT.", new[] { "SNIP SNIP! WHAT ARE YOU READING? STOP READING MY HOUSE!" }, "...THEY WERE NICE PEACHES."),
            new FoeInfo("NORA", "THE LOST COMPASS", "POINTS AT WHATEVER SHE MISSES MOST. IT IS NEVER NORTH.", new[] { "MY NEEDLE HAS NOT STOPPED SHAKING SINCE YOU CAME UP THE PIER." }, "IT POINTS AT YOU NOW. HUH."),
            new FoeInfo("SKIFF", "THE PAPER BOAT", "FOLDED FROM A LETTER THAT BEGINS: DEAR CAPTAIN, PLEASE COME HOME.", new[] { "I CROSSED THE WHOLE OCEAN AND ONLY GOT A LITTLE SOGGY! STAND ASIDE, FIRE!" }, "TELL THEM I MADE IT!"),
            new FoeInfo("CORKY", "THE MESSAGE IN A BOTTLE", "HAS CARRIED THE SAME NOTE FOR DECADES AND REFUSES TO READ IT.", new[] { "WHAT IF IT IS BAD NEWS? WHAT IF IT IS FOR SOMEBODY ELSE? WHAT IF IT IS FOR ME?" }, "IT SAYS: STILL WAITING."),
            new FoeInfo("BRINE", "THE EMPTY DIVING SUIT", "WENT DOWN TO FIND THE CREW. CAME UP WITHOUT ANYONE INSIDE.", new[] { "THERE IS A SHIP OUT THERE THAT WILL NOT STOP SEARCHING. DO NOT LET HER SEE YOU GIVE UP." }, "GO ON. SHE IS WAITING."),
            new FoeInfo("HALCYON", "BOSS: THE GHOST SHIP", "SHE TURNED BACK INTO THE STORM TO SAVE THE TOWN. SHE HAS NEVER DOCKED, OR SUNK.", new[] { "I SEE A LIGHT ON THE SHORE. AFTER ALL THESE YEARS. PROVE YOU ARE REAL, AND I WILL BRING THEM HOME." }, "LIGHT CONFIRMED. ALL HANDS... HOME."),
            new FoeInfo("SPROING", "THE JACK WITH NO BOX", "HE POPPED OUT ONE DAY AND NOBODY EVER PUSHED HIM BACK IN.", new[] { "SURPRISE! SURPRISE! SURPRISE! WHY DOES NOBODY EVER SAY IT BACK?" }, "SURPRISE... YOU WON."),
            new FoeInfo("PIPS", "THE UNLUCKY DIE", "HAS NEVER ROLLED A SIX. IS CERTAIN IT IS EVERYONE ELSE'S FAULT.", new[] { "ROLL HIGH, YOU LIVE! ROLL LOW, I LAUGH! I ALSO CONTROL THE ROLL! HA!" }, "SIX! NO WAIT, THAT IS A NINE."),
            new FoeInfo("MASQUE", "THE SPLIT MASK", "ONE HALF LAUGHS, ONE HALF CRIES. THEY HAVE NOT SPOKEN IN YEARS.", new[] { "WE ARE DELIGHTED TO SEE YOU. WE ARE DEVASTATED TO SEE YOU. PICK ONE. QUICKLY." }, "HA HA. HA. OH."),
            new FoeInfo("ACE", "THE FOLDED CARD", "HID UP A SLEEVE FOR SO LONG THAT THE GAME ENDED WITHOUT HIM.", new[] { "THEY FORGOT TO PLAY ME. SO TONIGHT I PLAY MYSELF. ALL IN, CANDLE." }, "GOOD HAND. WELL PLAYED."),
            new FoeInfo("GALLOP", "THE ROCKING HORSE", "HAS RUN FOR FORTY YEARS AND NEVER LEFT THE SPOT.", new[] { "FASTER! I CAN ALMOST SEE THE FENCE! I HAVE ALMOST SEEN IT FOR FORTY YEARS!" }, "DID WE GET THERE? WE DID!"),
            new FoeInfo("BOOMER", "THE CONFETTI CANNON", "EVERY PARTY ENDED RIGHT AFTER HIM. HE TAKES IT PERSONALLY.", new[] { "THREE! TWO! ONE! NO, WAIT FOR IT! ...NOW! NO! ...NOW!" }, "BEST. PARTY. EVER."),
            new FoeInfo("LOFTY", "THE LAST BALLOON", "A CHILD LET GO. LOFTY NEVER DID.", new[] { "IF I GO UP HIGH ENOUGH I CAN SEE THEIR HOUSE. THE LIGHTS ARE ALWAYS OFF." }, "HOLD MY STRING A MINUTE?"),
            new FoeInfo("TANGLE", "THE CUT PUPPET", "FREE OF HIS STRINGS AND FURIOUS THAT NOBODY WARNED HIM ABOUT GRAVITY.", new[] { "NOBODY MOVES ME NOW! NOT YOU! NOT THE MUSIC! ...OH NO, THE MUSIC." }, "I DANCED BECAUSE I WANTED TO."),
            new FoeInfo("GLIMMER", "THE CRACKED MIRROR", "SHOWS YOU EXACTLY AS YOU ARE, BUT SLIGHTLY MORE DISAPPOINTED.", new[] { "LOOK. A LITTLE FLAME PRETENDING IT IS NOT AFRAID. WE LOOK JUST ALIKE." }, "YOU LOOK... BRAVER THAN ME."),
            new FoeInfo("MARQUEE", "BOSS: THE HUNGRY TENT", "THE FAIR LEFT TOWN. THE TENT DID NOT. ITS RINGMASTER STAYED TOO.", new[] { "STEP RIGHT IN! ONE NIGHT ONLY! EVERY NIGHT! THE CROWD IS GONE BUT THE SHOW! MUST! GO! ON!" }, "SHOW'S OVER. YOU CAN GO HOME NOW."),
            new FoeInfo("MUGGINS", "THE COLD TEA", "POURED FOR SOMEONE WHO SAID THEY WOULD ONLY BE A MINUTE.", new[] { "SHH. THEY ARE COMING BACK. I AM STILL A LITTLE BIT WARM. FEEL." }, "TWO SUGARS. PLEASE REMEMBER."),
            new FoeInfo("LEFT", "THE ONE SHOE", "THE OTHER SHOE GOT TO GO.", new[] { "THEY LEFT IN SUCH A HURRY. I AM SURE IT WAS A MISTAKE. IT WAS A MISTAKE, RIGHT?" }, "WALK A LITTLE FOR ME."),
            new FoeInfo("HEARTH", "THE COLD FIREPLACE", "REMEMBERS EVERY WINTER, AND WHO SAT WHERE.", new[] { "YOU ARE THE FIRST FLAME IN HERE SINCE THAT NIGHT. DO NOT. DO NOT MAKE ME HOPE." }, "THERE. LIKE IT USED TO BE."),
            new FoeInfo("HUSHABYE", "THE EMPTY CRADLE", "THE BABY GREW UP SAFE, FAR AWAY. NOBODY CAME BACK TO TELL THE CRADLE.", new[] { "ROCK, ROCK. QUIET NOW. SOMEBODY SMALL MIGHT BE SLEEPING. SOMEBODY MIGHT." }, "GROWN UP? REALLY? OH. OH, GOOD."),
            new FoeInfo("FRAME", "THE FAMILY PORTRAIT", "THE FACES FADED FIRST. IT STILL KNOWS ALL THEIR NAMES.", new[] { "STAND CLOSER TOGETHER. SMILE. THERE IS ROOM FOR ONE MORE. THERE IS SO MUCH ROOM." }, "GOT IT. THAT IS A KEEPER."),
            new FoeInfo("LATCH", "THE KEY TO NOWHERE", "ITS DOOR WASHED AWAY. IT STILL TURNS, JUST IN CASE.", new[] { "I KEPT THEM SAFE EVERY NIGHT. CLICK. EXCEPT ONE. CLICK. EXCEPT ONE." }, "IT WAS NEVER YOUR FAULT. CLICK."),
            new FoeInfo("CHIME", "THE MUSIC BOX", "PLAYS ONE SONG. THE LAMPLIGHTER USED TO HUM IT ON HER ROUNDS.", new[] { "DO YOU KNOW THIS ONE? YOU SHOULD. SHE SANG IT TO YOU MOST OF ALL." }, "SHE IS CLOSE. LISTEN."),
            new FoeInfo("PANE", "THE LIT WINDOW", "SOMEONE LEFT A CANDLE BURNING SO SHE COULD FIND HER WAY. IT RAN OUT AT DAWN.", new[] { "I WATCHED HER GO BY EVERY EVENING. THAT NIGHT SHE WAS RUNNING. SHE WAS RUNNING TO YOU." }, "GO TO HER. HURRY."),
            new FoeInfo("POST", "THE LAST STREET LAMP", "THE LAMP BEFORE YOURS. THE LAST ONE SHE EVER LIT.", new[] { "SHE LIT ME, AND LOOKED UP AT YOUR ROOF, AND SMILED. THEN THE BRIDGE WENT. I SAW. I AM SORRY. I SAW." }, "SHE IS STILL ON HER ROUNDS. GO."),
            new FoeInfo("ELOWEN", "THE LAMPLIGHTER", "EVERY NIGHT SHE LIT THE WHOLE TOWN. YOU WERE THE LAST LAMP OF HER LAST ROUND. SHE WILL NOT STOP EASILY.", new[] { "THERE YOU ARE. I COUNTED EVERY LAMP, EVERY NIGHT. I ALWAYS COUNTED YOU TWICE.", "WHEN THE WATER ROSE I GOT EVERYONE OUT. THEN I REMEMBERED THE LITTLE LIGHT ON THE TALL ROOF. I SAID I WOULD COME BACK FOR YOU.", "I TRIED, LITTLE ONE. I GOT AS FAR AS THE BRIDGE.", "THIS WIND IS ME. I HAVE BEEN CALLING YOU HOME ALL THIS TIME, AND IT ONLY EVER CAME OUT AS A STORM. I DO NOT KNOW HOW TO STOP." }, "GOODNIGHT, LITTLE LIGHT."),
            new FoeInfo("MAESTRO", "THE EMPTY RINGMASTER", "A TAILCOAT, A TOP HAT, AND NOBODY INSIDE.", new[] { "PLACES, EVERYONE! PLACES! THE TENT EATS, I BOW, AND YOU, LITTLE SPOTLIGHT, FALL!" }, "...AND, SCENE."),
        };

        /// <summary>What each foe says when two lanterns turn up (Duet mode).</summary>
        public static readonly string[][] DUO =
        {
            null,
            new[] { "TWO FLAMES? THE WIND SAID ONE. THE WIND IS NEVER WRONG. I WILL SIMPLY POINT TWICE." },
            new[] { "PLIP? PLOP? THERE ARE TWO OF YOU? I ONLY BROUGHT ONE BUCKET. I AM THE BUCKET." },
            new[] { "NOBODY VISITS FOR YEARS, THEN TWO AT ONCE. DO NOT BOTH LOOK AT ME." },
            new[] { "TWO SUNS! TWO! I AM GOING TO BE SO DRY!" },
            new[] { "ONE OF YOU IS EARLY AND THE OTHER IS LATE. I AM FURIOUS WITH BOTH." },
            new[] { "YOU BROUGHT A FRIEND? HOLD ON TO THEM. TIGHTER THAN THAT." },
            new[] { "SKREEE! TWO VICTIMS! OR... TWO NEW FRIENDS? NO! VICTIMS! ...UNLESS?" },
            new[] { "ZZZ... AM I SEEING DOUBLE? NO? THEN I AM AWAKE. HOW AWFUL." },
            new[] { "BZZT! AN AUDIENCE OF TWO! THAT IS TWICE MY RECORD!" },
            new[] { "STOP THE MUSIC! YEARS WITHOUT ONE SINGLE FLAME AT MY SHOW, AND TONIGHT THERE ARE TWO?! DARLINGS, WHO WANTS THE SOLO?" },
            new[] { "TWO OF YOU AT ONE ADDRESS? THE ENVELOPE ONLY SAYS ONE NAME. FIGHT FOR IT!" },
            new[] { "ONE LEFT, ONE RIGHT! NOW I HAVE TO CHOOSE BETWEEN THOSE TOO?!" },
            new[] { "TWO SHIPS, SAME HARBOUR! KEEP TO YOUR OWN SIDE OF THE CHANNEL!" },
            new[] { "LOOK, NOB - TWO OF THEM - JUST LIKE US! - DO THEY ALSO - FINISH EACH OTHER'S -" },
            new[] { "CLANK! A MATCHING PAIR! DO YOU KNOW HOW HARD IT IS TO FIND YOUR PAIR? CLANK!" },
            new[] { "TWO SUBJECTS! MY KINGDOM HAS DOUBLED! KNEEL IN ANY ORDER YOU LIKE!" },
            new[] { "ROUND AND ROUND AND ROUND AND ROUND! ONE EACH! IT IS ONLY FAIR!" },
            new[] { "TWO LITTLE LIGHTS. YOU EVEN CAST SHADOWS ON EACH OTHER. HOW SWEET." },
            new[] { "I HAD A TWIN ONCE, ON THE OTHER END OF THE TABLE. WATCH EACH OTHER CLOSELY, CHILDREN." },
            new[] { "A HUNDRED YEARS WITHOUT ONE ANSWER. AND NOW TWO COME UP MY STAIRS TOGETHER? THEN RING, BOTH OF YOU! RING!" },
            new[] { "HALT! TWO VESSELS! I HAVE TRAINED FOR ONE! STAND BY WHILE I PANIC!" },
            new[] { "TIED TOGETHER, ARE YOU? GOOD. KNOW WHICH OF YOU LETS GO FIRST." },
            new[] { "A PLOT TWIST! TWO HEROES! ONE MUST BE THE SIDEKICK. DISCUSS!" },
            new[] { "TWO GLOWS! AND ME MAKES THREE! THIS IS THE BEST NIGHT OF MY LIFE!" },
            new[] { "SNIP SNIP! ONE CLAW EACH! WHICH OF YOU SAID PEACHES?!" },
            new[] { "MY NEEDLE IS SPINNING BETWEEN YOU. NEITHER OF YOU IS NORTH." },
            new[] { "A FLEET! WE COULD BE A FLEET! AFTER I BEAT YOU BOTH, WE SHOULD BE A FLEET!" },
            new[] { "TWO OF YOU. SO THE NOTE COULD BE FOR EITHER. OH, THAT IS SO MUCH WORSE." },
            new[] { "WE WENT DOWN IN PAIRS, TOO. ALWAYS IN PAIRS. BRING EACH OTHER BACK UP." },
            new[] { "TWO LIGHTS ON THE SHORE. ONE COULD BE A TRICK OF THE FOG. BUT TWO? TWO MEANS SOMEBODY IS THERE." },
            new[] { "SURPRISE! AND ALSO, SURPRISE! FINALLY, ONE EACH!" },
            new[] { "TWO PLAYERS! NOW IT IS A REAL GAME! I STILL CHEAT, JUST SO YOU KNOW." },
            new[] { "ONE FOR ME. ONE FOR ME. WE HAVE NOT AGREED ON ANYTHING IN YEARS." },
            new[] { "A PAIR. NOT A BAD HAND. BUT ONE OF YOU IS BLUFFING." },
            new[] { "A RACE! A REAL RACE! WHOEVER WINS, TELL ME WHAT THE FENCE LOOKS LIKE!" },
            new[] { "TWO GUESTS! THAT IS TECHNICALLY A PARTY! STAND BACK! NO, CLOSER!" },
            new[] { "OH. YOU CAME WITH SOMEBODY. THAT IS NICE. I AM NOT JEALOUS. I AM FLOATING." },
            new[] { "TWO OF YOU, AND NOBODY PULLING? HOW DO YOU DECIDE WHO LEADS?" },
            new[] { "FUNNY. I ONLY REFLECT ONE OF YOU. GUESS WHICH ONE." },
            new[] { "TWO TICKETS! TWO! WE HAVE A CROWD! OH, YOU CAN'T LEAVE NOW. EITHER OF YOU. EVER!" },
            new[] { "I ONLY HAVE ONE CUP. YOU WILL HAVE TO SHARE. PLEASE SHARE." },
            new[] { "A PAIR. YOU ARE A PAIR. DO YOU KNOW HOW LUCKY THAT IS?" },
            new[] { "TWO FLAMES IN ONE NIGHT. CAREFUL. I MIGHT REMEMBER WHAT WARM IS." },
            new[] { "SHH, BOTH OF YOU. TWINS? I ALWAYS THOUGHT TWINS WOULD BE NICE." },
            new[] { "TWO MORE! SQUEEZE IN! NO FIGHTING IN THE PICTURE. WELL. A LITTLE FIGHTING." },
            new[] { "ONE KEY, TWO LIGHTS. I WILL NOT LOCK EITHER OF YOU OUT. NEVER AGAIN." },
            new[] { "IT IS A DUET? SHE ALWAYS SAID IT SOUNDED BETTER AS A DUET." },
            new[] { "SHE WAS SO AFRAID YOU WERE UP THERE ALL ALONE. AND LOOK AT YOU. LOOK AT YOU BOTH." },
            new[] { "I THOUGHT YOU WERE THE LAST LAMP. THERE WERE TWO OF YOU? SHE WILL BE SO GLAD." },
            new[] { "TWO LIGHTS? BUT I ONLY LEFT ONE ON THAT ROOF.", "YOU FOUND A FRIEND. ALL THOSE NIGHTS, I WAS SO AFRAID YOU WERE ALONE.", "I WANT TO STOP. I DO. BUT THE WIND WILL NOT LET GO OF MY COAT. HOLD ON TO EACH OTHER. PROMISE ME." },
        };

        /// <summary>Maps with two foes: the partner, its first words, and what the last one standing says.</summary>
        public static readonly Dictionary<int, (int foe, string hello, string alone)> PAIRS = new Dictionary<int, (int, string, string)>
        {
            [23] = (11, "I CAME FOR THE INK! I STAYED FOR THE VIOLENCE!", "YOU BROKE UP THE BAND! UNFORGIVABLE!"),
            [26] = (13, "I POINT, SHE SHINES! OR IS IT THE OTHER WAY ROUND?", "NOW I REALLY AM LOST. THANKS A LOT."),
            [29] = (22, "WE WENT DOWN TOGETHER. WE COME UP TOGETHER.", "ALWAYS IN PAIRS. YOU WILL PAY FOR THAT."),
            [33] = (12, "HAPPY? SAD? I CAN DO SEVEN MORE THAN THAT!", "I AM DELIGHTED. NO. NO, I AM NOT."),
            [35] = (17, "HE GOES BACK AND FORTH! I GO ROUND AND ROUND!", "WE WERE GOING TO RACE HOME TOGETHER!"),
            [38] = (31, "HE LOST HIS STRINGS! I LOST MY BOX! SURPRISE!", "SOLO ACT, THEN. FINE. FINE!"),
            [40] = (51, "PLACES, EVERYONE! PLACES! THE TENT EATS, I BOW, AND YOU, LITTLE SPOTLIGHT, FALL!", "TWO HUNDRED SHOWS TOGETHER. TWO HUNDRED! ENCORE!"),
            [44] = (8, "SHH... I KEEP THE NIGHT LIGHT ON... ZZZ...", "OH. IT IS SO QUIET NOW."),
            [47] = (5, "I KEEP TIME FOR HER. BADLY. SHE NEVER MINDED.", "ONE OF US ALWAYS HAD TO STOP FIRST."),
        };

        public static readonly Dictionary<(int map, int form), (string title, string line)> ROUND_TALK = new Dictionary<(int, int), (string, string)>
        {
            [(10, 2)] = ("ENCORE!", "DID YOU THINK THAT WAS THE WHOLE SHOW, DARLING?"),
            [(20, 2)] = ("SECOND TOLL", "THE CRACK WIDENS. SOMETHING BRIGHT IS INSIDE. AGAIN. LOUDER."),
            [(30, 2)] = ("ABOUT SHIP!", "I TURNED BACK ONCE. I WOULD DO IT AGAIN. EVERY TIME. EVERY TIME!"),
            [(40, 2)] = ("THE SHOW MUST GO ON", "NOBODY LEAVES! IF THE MUSIC STOPS THEN THEY ARE REALLY GONE!"),
            [(50, 2)] = ("I WON'T LEAVE YOU TWICE", "THE LAMPS ARE OUT. THE ROADS ARE GONE. TAKE MY HAND. PLEASE. JUST TAKE MY HAND."),
            [(50, 3)] = ("YOU KEPT THE LIGHT ON", "ALL THIS TIME... YOU STAYED LIT? SO I COULD FIND YOU? OH. OH, LITTLE ONE."),
        };

        /// <summary>The last scene, one page at a time.</summary>
        public static readonly string[] ENDING =
        {
            "THE WIND STOPS.",
            "SHE KNEELS, AND CUPS BOTH HANDS AROUND YOUR GLASS, THE WAY SHE DID EVERY NIGHT.",
            "HER LAST ARROWS WERE SLOW AND SOFT. SHE WAS NOT FIGHTING ANY MORE. SHE WAS GIVING YOU HER LIGHT.",
            "ELOWEN: YOU DON'T NEED ME TO LIGHT YOU NOW. LOOK AT YOU. LOOK HOW BRIGHT.",
            "ELOWEN: I ONLY EVER WANTED TO SAY GOODNIGHT.",
            "BY MORNING SHE IS GONE. IT IS THE FIRST QUIET DAY IN YEARS.",
            "ACROSS THE EMPTY TOWN, ONE WINDOW LIGHTS UP. THEN ANOTHER. THEN ANOTHER.",
            "SOMEBODY HAS TO MAKE THE ROUNDS TONIGHT, LITTLE EMBER.",
            "THANK YOU FOR PLAYING ARROWYTHM.",
        };

        /// <summary>What foes say between turns. The _soft lines are for the sad ones on the last two maps.</summary>
        public static readonly Dictionary<string, string[]> SAY = new Dictionary<string, string[]>
        {
            ["tease"] = new[]
            {
                "IS THAT YOUR SHIELD OR A DINNER PLATE?",
                "I HAVE SEEN CANDLES WITH BETTER REFLEXES.",
                "ARE YOU PLAYING WITH YOUR ELBOWS?",
                "WAS THAT ON PURPOSE? BE HONEST.",
                "MY GRANDMOTHER BLOCKS FASTER. SHE IS A TEAPOT.",
                "OOH, SO CLOSE. NOT TO WINNING, THOUGH.",
                "DO YOU NEED A TUTORIAL? THERE IS ONE. IN THE MENU.",
                "I AM NOT EVEN TRYING. I WANT YOU TO KNOW THAT.",
                "BLINK TWICE IF YOU ARE LOST.",
                "SOMEWHERE, A MATCH IS EMBARRASSED FOR YOU.",
                "YOUR LEFT. NO, YOUR OTHER LEFT.",
                "SHOULD I SLOW DOWN? I WON'T. JUST ASKING.",
                "I GIVE THAT TURN A FOUR. OUT OF A HUNDRED.",
                "KEEP GOING! IT IS FUNNIER THAT WAY.",
                "THAT LOOKED PAINFUL. DO IT AGAIN.",
                "YOU CALL THAT RHYTHM? THE RAIN HAS BETTER RHYTHM.",
                "ARE YOUR KEYS STICKY? THAT MUST BE IT.",
                "DON'T WORRY, NOBODY IS WATCHING. EXCEPT EVERYONE.",
                "I COULD DO THIS ALL NIGHT. CAN YOU? NO? AWW.",
                "PRO TIP: TRY NOT GETTING HIT.",
                "I SAVED MY GOOD ARROWS FOR SOMEBODY BETTER.",
                "SKILL ISSUE? SOUNDS LIKE A SKILL ISSUE.",
            },
            ["cheer"] = new[]
            {
                "OKAY, THAT WAS ACTUALLY GOOD. FORGET I SAID IT.",
                "YOU ARE GETTING BETTER. I HATE IT.",
                "NOT BAD, LITTLE LIGHT. NOT BAD.",
                "HEY, BREATHE. YOU ARE DOING FINE.",
                "FEEL THE BEAT, DON'T CHASE IT.",
                "I HAVE LOST TO WORSE. KEEP GOING.",
                "YOU MIGHT ACTUALLY DO THIS.",
            },
            ["weak"] = new[]
            {
                "WAS THAT A HIT OR A HUG?",
                "OH! A TICKLE. HOW SWEET.",
                "THE MIDDLE. THE MIDDLE! IT IS RIGHT THERE!",
                "I FELT A BREEZE. WAS THAT YOU?",
                "SWING AND... WELL, YOU SWUNG.",
            },
            ["strong"] = new[]
            {
                "OW! OKAY! OW!",
                "HEY! THAT ONE COUNTED!",
                "LUCKY. THAT WAS LUCKY. SAY IT WAS LUCKY.",
                "WHO TAUGHT YOU THAT?!",
            },
            ["ate"] = new[]
            {
                "SNACK BREAK? DURING MY TURN?!",
                "DID YOU BRING ENOUGH FOR EVERYONE?",
                "CHEW WITH YOUR MOUTH CLOSED.",
                "THAT WAS MY FRUIT. I THREW IT, BUT STILL.",
            },
            ["losing"] = new[]
            {
                "THIS IS PART OF MY PLAN. IT IS A LONG PLAN.",
                "I AM NOT TIRED. YOU ARE TIRED.",
                "WAIT, WAIT. BEST OF THREE?",
                "STOP HITTING ME, IT IS WORKING!",
            },
            ["you_low"] = new[]
            {
                "YOU ARE FLICKERING. JUST SAYING.",
                "EAT SOMETHING, YOU LOOK TERRIBLE.",
                "ONE MORE LITTLE PUFF OUGHT TO DO IT.",
                "SHOULD I CALL SOMEBODY? NO? OKAY.",
            },
            ["warn"] = new[]
            {
                "GET READY FOR MY SPECIAL ATTACK!",
                "ENOUGH PLAYING. SPECIAL ATTACK!",
                "I HAVE BEEN SAVING THIS ONE JUST FOR YOU!",
                "YOU ARE GOING TO HATE THIS NEXT BIT.",
                "DEEP BREATH. HERE COMES THE BIG ONE!",
                "SPECIAL ATTACK TIME! TRY TO LOOK SURPRISED.",
            },
            ["duet"] = new[]
            {
                "ONE OF YOU IS CARRYING. WE ALL KNOW WHICH.",
                "TWO OF YOU AND STILL THIS SLOW?",
                "ARE YOU TWO EVEN TALKING TO EACH OTHER?",
                "THE OTHER ONE IS BETTER. YES, YOU HEARD ME.",
                "SHARE A SHIELD, WHY DON'T YOU.",
            },
            ["soft"] = new[]
            {
                "YOU ARE STILL HERE. NOBODY STAYS THIS LONG.",
                "IT IS WARMER WITH YOU IN THE ROOM.",
                "I DO NOT WANT TO WIN. I JUST DO NOT WANT IT TO END.",
                "THEY USED TO LAUGH IN HERE. YOU WOULD HAVE LIKED THEM.",
                "SORRY. I AM OUT OF PRACTICE WITH COMPANY.",
                "KEEP YOUR SHIELD UP. PLEASE.",
                "DID SOMEBODY SEND YOU? NO? THAT IS ALL RIGHT.",
                "YOU REMIND ME OF A BETTER EVENING.",
            },
            ["weak_soft"] = new[]
            {
                "YOU DO NOT HAVE TO BE GENTLE WITH ME.",
                "THAT BARELY LANDED. ARE YOU TIRED TOO?",
            },
            ["strong_soft"] = new[]
            {
                "OH. YES. I REMEMBER BEING USEFUL.",
                "GOOD. THAT WAS GOOD. AGAIN.",
            },
            ["ate_soft"] = new[]
            {
                "THAT IS RIGHT. EAT. YOU LOOK THIN.",
                "THERE WAS ALWAYS FRUIT ON THE TABLE HERE.",
            },
            ["losing_soft"] = new[]
            {
                "IT IS ALL RIGHT. I THINK I AM READY.",
                "STAY A LITTLE LONGER? NO. NO, GO ON.",
            },
            ["you_low_soft"] = new[]
            {
                "DO NOT GO OUT. NOT IN HERE. NOT AGAIN.",
                "SHIELD UP, LITTLE LIGHT. PLEASE.",
            },
            ["warn_soft"] = new[]
            {
                "I CANNOT HOLD THIS NEXT ONE BACK. BE READY.",
                "SOMETHING BIG IS COMING. I AM SORRY.",
                "BRACE YOURSELF, LITTLE LIGHT.",
            },
        };

        /// <summary>Lines that only this foe would say.</summary>
        public static readonly string[][] JABS =
        {
            new string[0],
            new[] { "I POINTED THAT WAY. YOU LOOKED THIS WAY.", "SQUEAK. THAT WAS MY LAUGH." },
            new[] { "PLIP. THAT IS THE SOUND OF YOU LOSING.", "ONE GOOD SPLASH, THAT IS ALL I NEED." },
            new[] { "COUGH IF YOU ARE SCARED.", "I SAID DO NOT LOOK AT ME." },
            new[] { "WHEEE! WHOSE TURN IS IT? I FORGOT!", "YOU BLOCK LIKE A WET SOCK!" },
            new[] { "LATE. LATE AGAIN. AND I SHOULD KNOW.", "TICK. TOCK. BONK." },
            new[] { "CATCH ME IF YOU CAN! YOU CAN'T!", "UP HERE YOU LOOK EVEN SMALLER." },
            new[] { "FEAR ME! ...PLEASE?", "BATS EAT FLAMES. PROBABLY. I ASSUME." },
            new[] { "ZZZ... HUH? DID I WIN?", "I COULD BEAT YOU ASLEEP. I AM ASLEEP." },
            new[] { "BZZT! YOUR LIGHT IS SO LAST YEAR.", "I AM FAMOUS. ON THIS STREET." },
            new[] { "DARLING, THE CROWD CAME TO SEE ME.", "LEFT WING, RIGHT WING, YOU LOSE!" },
            new[] { "RETURN TO SENDER!", "DEAR FLAME: LOL. YOURS, ME." },
            new[] { "RED! NO, YOU LOSE! NO, BLUE!", "I AM SEVEN TIMES PRETTIER THAN YOU." },
            new[] { "TURN BACK! ROCKS! LOTS OF ROCKS! ME!", "MY BEAM IS BIGGER THAN YOURS." },
            new[] { "HE IS TERRIBLE - AT THIS - ISN'T HE?", "PUT US - ON THE BOIL - WE DARE YOU!" },
            new[] { "CLANK! THAT ONE HAD YOUR NAME ON IT!", "I HAVE A FEW SCREWS LOOSE. WATCH OUT." },
            new[] { "BOW BEFORE MY MODERATE DRIZZLE!", "OFF WITH ITS WICK!" },
            new[] { "DIZZY YET? DIZZY YET? DIZZY YET?", "I NEVER LOSE! I JUST GO ROUND AGAIN!" },
            new[] { "SHH. YOU ARE LOSING QUIETLY. HOW POLITE.", "I AM BETWEEN YOU AND EVERY GOOD THING." },
            new[] { "I HAVE DRIPPED ON BETTER FLAMES.", "STAND UP STRAIGHT WHEN YOU LOSE, CHILD." },
            new[] { "YOU CANNOT OUT-RING A BELL.", "EVERY TOLL HAS A PRICE. PAY IT." },
            new[] { "STAY BACK! OR DON'T! I CAN'T CHASE YOU!", "I HAVE BOBBED THROUGH WORSE." },
            new[] { "SINK OR SWIM. YOU ARE SINKING.", "I WEIGH MORE THAN YOUR WHOLE ROOF." },
            new[] { "PLOT HOLE: YOU THINK YOU CAN WIN.", "I WILL WRITE YOU OUT OF THIS CHAPTER." },
            new[] { "OOPS! SORRY! DID THAT STING?", "I AM MOSTLY WATER AND I AM STILL WINNING." },
            new[] { "SNIP SNIP, THERE GOES YOUR COMBO!", "SIDEWAYS IS THE ONLY WAY TO WIN!" },
            new[] { "YOU ARE LOST. TRUST ME, I KNOW LOST.", "WRONG WAY. WRONG WAY. WRONG WAY." },
            new[] { "I AM MADE OF PAPER AND YOU ARE LOSING!", "ALL ABOARD! NOT YOU!" },
            new[] { "DO NOT OPEN ME. DO NOT EVEN ASK.", "BOTTLED UP? ME? NEVER." },
            new[] { "NOBODY IN HERE CAN HEAR YOU COMPLAIN.", "THE PRESSURE IS GETTING TO YOU." },
            new[] { "SAILORS PRAYED FOR A LIGHT LIKE YOU. EARN IT.", "HOLD FAST! OR FALL OVERBOARD!" },
            new[] { "SURPRISE! YOU ARE STILL LOSING!", "BOING. SORRY. HABIT." },
            new[] { "I ROLLED FOR YOUR CHANCES. OUCH.", "THE HOUSE ALWAYS WINS. I AM THE HOUSE." },
            new[] { "HA HA! OH NO. HA HA! OH NO.", "HALF OF ME FEELS BAD ABOUT THIS." },
            new[] { "I HAVE YOU UP MY SLEEVE.", "READ THEM AND WEEP, CANDLE." },
            new[] { "NEIGH! THAT MEANS GIVE UP!", "FORTY YEARS OF CARDIO, LITTLE FLAME!" },
            new[] { "BOOM! OH, YOU FLINCHED!", "I AM ONE BIG RED BUTTON AND YOU PUSHED IT." },
            new[] { "LET GO OF YOUR EGO. IT HELPS.", "POP ME. I DARE YOU. PLEASE DON'T." },
            new[] { "LOOK, NO HANDS! WELL, TWO HANDS.", "WHO IS PULLING YOUR STRINGS? THEY ARE BAD AT IT." },
            new[] { "I SHOWED YOU YOUR FACE JUST THEN. OOF.", "SEVEN YEARS OF BAD LUCK. STARTING NOW." },
            new[] { "NO REFUNDS! NO EXITS! NO MERCY!", "THE CLOWNS WERE BETTER THAN YOU. AND THEY LEFT." },
            new[] { "IT IS STILL WARM. FEEL. PLEASE.", "THEY SAID ONE MINUTE." },
            new[] { "DO YOU HEAR FOOTSTEPS? NO. NEVER MIND.", "ONE SHOE CANNOT CHASE ANYONE." },
            new[] { "CAREFUL. YOU ARE MAKING ME REMEMBER WINTER.", "SOMEBODY SMALL USED TO SIT RIGHT THERE." },
            new[] { "SHH, SHH. NOT SO LOUD.", "I STILL ROCK AT NIGHT. JUST IN CASE." },
            new[] { "HOLD STILL. I WANT TO REMEMBER THIS ONE.", "I USED TO KNOW ALL THEIR EYES." },
            new[] { "CLICK. IS ANYBODY THERE? CLICK.", "I WOULD HAVE OPENED FOR YOU." },
            new[] { "SHE ALWAYS CAME IN ON THE THIRD NOTE.", "WIND ME UP AGAIN WHEN THIS IS OVER?" },
            new[] { "I LEFT MY LIGHT ON FOR HER.", "SHE WAVED AT ME. EVERY SINGLE NIGHT." },
            new[] { "I SHOULD HAVE CALLED OUT. I AM ONLY A LAMP.", "SHE HUMMED WHEN SHE CLIMBED MY LADDER." },
            new[] { "YOU WERE SO SMALL WHEN I LIT YOU.", "ONE HUNDRED AND TWELVE LAMPS. I NEVER MISSED ONE.", "MY HANDS ARE SO COLD. WERE THEY ALWAYS THIS COLD?", "I CAN SEE THE BRIDGE FROM HERE. I DO NOT LIKE TO LOOK.", "DO YOU REMEMBER THE SONG? I CANNOT FIND THE END OF IT.", "PLEASE STOP BEING SO BRAVE. IT HURTS.", "I SAID GOODNIGHT TO EVERY LAMP BUT YOU.", "WHY DOES THE WIND SOUND LIKE ME?", "IF I LET GO, WHO WILL COME FOR YOU?", "YOU KEPT YOUR FLAME SO TIDY. LOOK AT YOU.", "I WAS NEARLY THERE. I WAS SO NEARLY THERE.", "IT WAS NEVER ANYBODY'S FAULT. WAS IT?", "TELL ME THE OTHERS GOT OUT. TELL ME AGAIN.", "I AM NOT ANGRY. I AM JUST SO TIRED OF MISSING YOU." },
            new[] { "AND FOR MY NEXT TRICK, YOU VANISH!", "NOBODY IN THE SUIT, NOBODY IN THE SEATS. AND STILL, WE BOW!", "I HAVE NO FACE AND I CAN STILL TELL YOU ARE LOSING." },
        };

        /// <summary>Tutorial: title, advice, arrow kinds, blocks needed, beats between arrows.</summary>
        public static readonly (string name, string advice, string[] kinds, int goal, int beats)[] LESSONS =
        {
            ("WHITE", "TURN THE SHIELD TO FACE THE ARROW. USE ARROW KEYS, WASD OR THE MOUSE.", new[] { "white" }, 5, 2),
            ("YELLOW", "IT ALWAYS SWINGS A QUARTER TURN CLOCKWISE. BLOCK THE NEXT SIDE ROUND.", new[] { "yellow" }, 5, 2),
            ("CURVED", "IT CURVES IN AND LANDS ON A SIDE OR A CORNER. WATCH THE BEND. CORNERS NEED TWO KEYS.", new[] { "curved" }, 6, 2),
            ("GREEN", "A LONG TAIL! BLOCK IT AND KEEP THE SHIELD THERE UNTIL IT ENDS.", new[] { "green" }, 4, 4),
            ("ALL MIXED", "NOW ALL OF THEM. THE GLOWING ARROW LANDS NEXT.", new[] { "white", "yellow", "white", "curved", "green" }, 12, 1),
            ("BLUE", "RARE. IT STOPS, WAITS, THEN RUSHES IN. FACE ITS SIDE.", new[] { "blue" }, 3, 4),
            ("STEPPER", "RARE. IT JUMPS IN, FOUR STEPS, ON THE BEAT. BE THERE FOR THE LAST ONE.", new[] { "stepper" }, 3, 4),
            ("SLIDER", "RARE. BLOCK IT, THEN FOLLOW THE BALL ROUND THE RING.", new[] { "slider" }, 3, 6),
            ("DOUBLE", "RARE. IT BOUNCES OFF AND COMES BACK TO THE SAME SIDE. STAY THERE.", new[] { "double" }, 4, 4),
            ("U-TURN", "RARE. IT SWINGS HALFWAY ROUND. BLOCK THE OPPOSITE SIDE.", new[] { "uturn" }, 3, 4),
            ("FRUIT", "BLOCK FRUIT TO PUT IT IN YOUR BAG. IT NEVER HURTS. EAT IT BETWEEN TURNS TO HEAL.", new[] { "apple", "scotch", "cone" }, 3, 2),
        };

        public static readonly Dictionary<string, string> OOPS = new Dictionary<string, string>
        {
            ["white"] = "OOPS! FACE THE SIDE IT COMES FROM.",
            ["yellow"] = "OOPS! ONE SIDE FURTHER, CLOCKWISE.",
            ["curved"] = "OOPS! THAT WAS A CORNER. HOLD TWO KEYS.",
            ["green"] = "OOPS! HOLD UNTIL THE TAIL ENDS.",
            ["food"] = "TOO QUICK! NO HARM DONE.",
            ["blue"] = "OOPS! IT WAITS, THEN RUSHES.",
            ["stepper"] = "OOPS! IT LANDS ON THE FOURTH STEP.",
            ["slider"] = "OOPS! KEEP THE SHIELD ON THE BALL.",
            ["double"] = "OOPS! IT COMES BACK. STAY THERE.",
            ["uturn"] = "OOPS! IT LANDS ON THE OPPOSITE SIDE.",
        };

        public static readonly Dictionary<string, string> MODE_INFO = new Dictionary<string, string>
        {
            ["normal"] = "ONE LANTERN, ONE SHIELD.",
            ["duet"] = "WASD IS LEFT, ARROW KEYS ARE RIGHT.",
        };

        /// <summary>Sky colours of the menus (top, middle, low).</summary>
        public static readonly Col[][] SKIES =
        {
            new Col[] { (26, 22, 58), (92, 58, 112), (226, 126, 96) },
            new Col[] { (12, 26, 56), (28, 80, 108), (112, 180, 150) },
            new Col[] { (22, 14, 48), (92, 32, 100), (240, 96, 130) },
            new Col[] { (14, 14, 34), (62, 32, 66), (206, 74, 58) },
            new Col[] { (10, 24, 44), (20, 66, 96), (80, 150, 190) },
            new Col[] { (18, 10, 40), (74, 24, 96), (70, 190, 150) },
            new Col[] { (24, 28, 46), (62, 68, 98), (160, 150, 160) },
            new Col[] { (8, 8, 20), (22, 24, 48), (86, 96, 140) },
            new Col[] { (52, 40, 92), (190, 104, 116), (255, 206, 130) },
        };

        /// <summary>The pixel font: seven rows of five bits for each character.</summary>
        public static readonly Dictionary<char, int[]> FONT = new Dictionary<char, int[]>
        {
            ['A'] = new[] { 14, 17, 17, 31, 17, 17, 17 },
            ['B'] = new[] { 30, 17, 17, 30, 17, 17, 30 },
            ['C'] = new[] { 14, 17, 16, 16, 16, 17, 14 },
            ['D'] = new[] { 30, 17, 17, 17, 17, 17, 30 },
            ['E'] = new[] { 31, 16, 16, 30, 16, 16, 31 },
            ['F'] = new[] { 31, 16, 16, 30, 16, 16, 16 },
            ['G'] = new[] { 14, 17, 16, 23, 17, 17, 15 },
            ['H'] = new[] { 17, 17, 17, 31, 17, 17, 17 },
            ['I'] = new[] { 14, 4, 4, 4, 4, 4, 14 },
            ['J'] = new[] { 7, 2, 2, 2, 2, 18, 12 },
            ['K'] = new[] { 17, 18, 20, 24, 20, 18, 17 },
            ['L'] = new[] { 16, 16, 16, 16, 16, 16, 31 },
            ['M'] = new[] { 17, 27, 21, 21, 17, 17, 17 },
            ['N'] = new[] { 17, 25, 21, 19, 17, 17, 17 },
            ['O'] = new[] { 14, 17, 17, 17, 17, 17, 14 },
            ['P'] = new[] { 30, 17, 17, 30, 16, 16, 16 },
            ['Q'] = new[] { 14, 17, 17, 17, 21, 18, 13 },
            ['R'] = new[] { 30, 17, 17, 30, 20, 18, 17 },
            ['S'] = new[] { 15, 16, 16, 14, 1, 1, 30 },
            ['T'] = new[] { 31, 4, 4, 4, 4, 4, 4 },
            ['U'] = new[] { 17, 17, 17, 17, 17, 17, 14 },
            ['V'] = new[] { 17, 17, 17, 17, 17, 10, 4 },
            ['W'] = new[] { 17, 17, 17, 21, 21, 27, 17 },
            ['X'] = new[] { 17, 17, 10, 4, 10, 17, 17 },
            ['Y'] = new[] { 17, 17, 10, 4, 4, 4, 4 },
            ['Z'] = new[] { 31, 1, 2, 4, 8, 16, 31 },
            ['0'] = new[] { 14, 17, 19, 21, 25, 17, 14 },
            ['1'] = new[] { 4, 12, 4, 4, 4, 4, 14 },
            ['2'] = new[] { 14, 17, 1, 6, 24, 16, 31 },
            ['3'] = new[] { 31, 2, 4, 2, 1, 17, 14 },
            ['4'] = new[] { 2, 6, 20, 18, 31, 2, 2 },
            ['5'] = new[] { 31, 16, 30, 1, 1, 17, 14 },
            ['6'] = new[] { 6, 8, 16, 30, 17, 17, 14 },
            ['7'] = new[] { 31, 1, 2, 4, 8, 8, 8 },
            ['8'] = new[] { 14, 17, 17, 14, 17, 17, 14 },
            ['9'] = new[] { 14, 17, 17, 15, 1, 2, 12 },
            ['.'] = new[] { 0, 0, 0, 0, 0, 12, 12 },
            [','] = new[] { 0, 0, 0, 0, 6, 4, 8 },
            ['!'] = new[] { 4, 4, 4, 4, 4, 0, 4 },
            ['?'] = new[] { 14, 17, 1, 6, 4, 0, 4 },
            [':'] = new[] { 0, 6, 6, 0, 6, 6, 0 },
            ['-'] = new[] { 0, 0, 0, 31, 0, 0, 0 },
            ['+'] = new[] { 0, 4, 4, 31, 4, 4, 0 },
            ['/'] = new[] { 1, 1, 2, 4, 8, 16, 16 },
            ['\''] = new[] { 6, 6, 2, 0, 0, 0, 0 },
            ['%'] = new[] { 24, 25, 2, 4, 8, 19, 3 },
            ['('] = new[] { 2, 4, 8, 8, 8, 4, 2 },
            [')'] = new[] { 8, 4, 2, 2, 2, 4, 8 },
            ['>'] = new[] { 8, 4, 2, 1, 2, 4, 8 },
            ['<'] = new[] { 2, 4, 8, 16, 8, 4, 2 },
            ['='] = new[] { 0, 0, 31, 0, 31, 0, 0 },
            ['*'] = new[] { 0, 21, 14, 31, 14, 21, 0 },
            ['#'] = new[] { 10, 10, 31, 10, 31, 10, 10 },
        };
    }
}
