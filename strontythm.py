"""STRONTYTHM - a pixel shield-rhythm prototype.

Run:  python3 strontythm.py        (needs pygame-ce or pygame)
Turn: arrow keys / WASD           Confirm: Z / Enter / Space
Back or pause: X / Esc            Fullscreen: F
"""
import json
import math
import os
import random
import sys
import time

try:
    import pygame
except ImportError:
    sys.exit("pygame is missing. Install it with:\n    python3 -m pip install pygame-ce")

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "assets")
OLD_SAVE = os.path.join(HERE, "save.json")      # where the first version saved


def save_folder():
    """The usual per-user place for game saves on each system."""
    home = os.path.expanduser("~")
    if sys.platform == "darwin":
        base = os.path.join(home, "Library", "Application Support")
    elif sys.platform == "win32":
        base = os.environ.get("APPDATA") or os.path.join(home, "AppData", "Roaming")
    else:
        base = os.environ.get("XDG_DATA_HOME") or os.path.join(home, ".local", "share")
    return os.path.join(base, "Strontythm")


SAVE = os.path.join(save_folder(), "save.json")

W, H = 480, 270
CX, CY = 240, 136          # the lantern never leaves this spot
R_SHIELD = 23              # where arrows meet the shield
SPAWN = 112                # how far away arrows appear
TURN_R = 58                # where yellow arrows swing round

# ============================================================ DIFFICULTY ====
# Every number is a formula of the level, so it keeps scaling up to level 100.
MAX_LEVEL = 20             # levels shown in the menu
MIN_GAP = 0.1              # no two arrows ever land closer than this (seconds)
SONG_SWITCH = 11           # this level and up use the second song

SONGS = {                  # words to look for in the file name, title
    "glamour": (("death", "glamo"), "DEATH BY GLAMOUR"),
    "hopes": (("hopes", "dreams"), "HOPES AND DREAMS"),
}
BUILT_IN_LENGTH = 150      # seconds of the built-in tune per level

# The level each arrow first appears in. RARE ones only turn up now and then.
MAIN = {"white": 1, "yellow": 2, "blue": 3, "curved": 5}
RARE = {"gold": 4, "green": 6, "black": 8, "spiral": 10, "rainbow": 12}


def song_key(n):
    return "glamour" if n < SONG_SWITCH else "hopes"


def difficulty(n):
    x = 1 + (n - 1) * 0.5                                  # gentle steps over 20 levels
    special = min(0.15, 0.07 + 0.01 * x)
    return {
        "travel": max(0.35, 2.4 * 0.88 ** (x - 1)),        # seconds in flight
        "rate": min(9.0, 0.9 + 0.36 * (x - 1)),            # arrows per second
        "gap": max(MIN_GAP, 0.70 * 0.82 ** (x - 1)),       # usual closest pair
        "yellow": special if n >= MAIN["yellow"] else 0,
        "blue": special if n >= MAIN["blue"] else 0,
        "curved": special if n >= MAIN["curved"] else 0,
        "curve_side": min(0.5, 0.25 + 0.05 * (x - 2)),     # curved ones ending on a straight side
        "rare_every": max(6.0, 10 - 0.15 * n),             # seconds between rare arrows
        "doubles": 0 if n < 14 else min(0.5, 0.04 * (n - 13)),  # 0.1s pairs
        "damage": 2 + int(x) // 5,
    }

BASE_HP = 20
HP_CHOICES = [20, 30, 50, 100, 200, 500, 999, 0]     # admin panel; 0 means infinite

# Directions are eighths of a turn, clockwise on screen, starting at right.
RIGHT, DOWN, LEFT, UP = 0, 2, 4, 6
NAMES = ["LEVEL", "LIGHT BREEZE", "SHIFTING AIR", "BACKDRAFT", "GOLDEN HOUR", "CROSSWIND", "LONG GUST",
         "SQUALL", "FALSE CALM", "GALE", "WHIRLWIND", "SECOND WIND", "PRISM SKY", "UPDRAFT", "TWIN GUSTS",
         "TEMPEST", "THUNDERHEAD", "CYCLONE", "BLACK SQUALL", "LAST LIGHT", "EYE OF THE STORM"]
BOSSES = {10: 5, 20: 3}    # boss level: how many levels harder its second round is

# name, title, briefing, what they say, what they say when you win
FOES = [None,
    ("VANE", "THE WEATHERVANE", "A COPPER SPIRIT ON THE TALLEST ROOF. IT POINTS, AND ARROWS FOLLOW. WHITE ARROWS ONLY.",
     "OH. A LITTLE FLAME, ON MY ROOF? I ONLY POINT WHERE THE WIND GOES. HOLD STILL.", "HM. THE WIND LIKES YOU."),
    ("DRIP", "THE RAIN BUCKET", "IT CATCHES EVERY LEAK IN TOWN AND NEVER COMPLAINS. NEW: YELLOW ARROWS SWING ONE SIDE CLOCKWISE.",
     "PLIP. FIRE NEAR THE BUCKET? PLOP. THAT IS MY WHOLE JOB, YOU KNOW.", "PLIP... FINE. STAY DRY."),
    ("SOOT", "THE CHIMNEY GHOST", "MADE OF OLD SMOKE AND OLDER GRUDGES. NEW: BLUE ARROWS. TURN YOUR BACK ON THEM.",
     "FLAMES USED TO LIVE BELOW ME. THEY ALL LEFT. DO NOT LOOK AT ME.", "YOU COULD VISIT. SOMETIMES."),
    ("LINEN", "THE LOST BEDSHEET", "BLEW OFF A WASHING LINE NINE YEARS AGO AND LOVED IT. NEW: GOLD ARROWS HEAL YOU. CATCH THEM!",
     "WHEEE! OH! ARE YOU THE SUN? I AM NOT READY TO BE DRY!", "WARM! YOU ARE SO WARM!"),
    ("TICK", "THE LATE CLOCK", "ALWAYS FOUR MINUTES BEHIND AND FURIOUS ABOUT IT. NEW: CURVED ARROWS. HOLD TWO KEYS FOR CORNERS.",
     "YOU ARE EARLY. OR I AM LATE. EITHER WAY IT IS YOUR FAULT.", "TIME WELL SPENT. DO NOT TELL."),
    ("KITE", "THE RUNAWAY", "SNAPPED ITS OWN STRING TO SEE THE SEA. NEW: GREEN ARROWS HAVE A TAIL. HOLD UNTIL IT ENDS.",
     "HOLD ON TIGHT! THAT IS WHAT THEY ALWAYS TOLD ME. NOW YOU TRY.", "YOU HELD ON. I NEVER COULD."),
    ("BROLLY", "THE UPSIDE UMBRELLA", "TURNED INSIDE OUT IN A STORM AND NOW THINKS IT IS A BAT.",
     "SKREEE! I AM A TERRIFYING CREATURE OF THE NIGHT! ...ARE YOU SCARED YET?", "A LITTLE SCARED? PLEASE?"),
    ("NOD", "THE SLEEPY MOON LAMP", "HAS NOT STAYED AWAKE THROUGH ONE FIGHT. NEW: BLACK ARROWS STOP, WAIT, THEN RUSH IN.",
     "ZZZ... OH, WE STARTED? SORRY. I WILL JUST... REST... MY... NOW!", "GOOD FIGHT... GOOD NIGHT..."),
    ("FIZZ", "THE BROKEN NEON SIGN", "USED TO SAY OPEN. NOW IT ONLY SAYS PEN. VERY TOUCHY ABOUT IT.",
     "BZZT! LOOK AT ME! NOT YOU, EVERYONE ELSE! THE BOSS IS WATCHING TONIGHT!", "BZZT. OKAY. YOU GLOW BETTER."),
    ("LUMORA", "BOSS: THE SPOTLIGHT MOTH", "STAR OF THE NIGHT SKY, IN HER OWN OPINION. SPIRAL ARROWS CIRCLE YOU FIRST. THE SONG PLAYS TWICE.",
     "DARLING! A LIVE FLAME, ON MY STAGE! DO YOU KNOW WHAT MOTHS DO TO FLAMES? WE ADORE THEM.", "TAKE THE BOW, DARLING. YOU EARNED IT."),
    ("POSTWING", "THE UNSENT LETTER", "NOBODY EVER POSTED IT, SO IT GREW WINGS. IT IS ADDRESSED TO YOU.",
     "FINALLY, THE RIGHT ADDRESS! SIGN HERE. AND HERE. AND HERE. AND HERE.", "DELIVERED! AT LAST!"),
    ("PRISMA", "THE FALLEN CHANDELIER", "EVERY COLOUR AT ONCE, AND NO FAVOURITE. NEW: RAINBOW ARROWS. OBEY THE LAST COLOUR.",
     "RED? NO, BLUE. NO! WAIT. LET ME START AGAIN. NO, STAY THERE.", "I CHOOSE... ORANGE. LIKE YOU."),
    ("BEACON", "THE TINY LIGHTHOUSE", "FAR FROM THE SEA AND TOO PROUD TO ASK FOR DIRECTIONS.",
     "HALT, SMALL SHIP! YOU ARE NOT A SHIP? THEN WHY ARE YOU LIT?", "SAFE HARBOUR TO YOU, SMALL SHIP."),
    ("HOB AND NOB", "THE KETTLE TWINS", "THEY FINISH EACH OTHER'S WHISTLES. BEWARE: SOME ARROWS NOW LAND IN QUICK PAIRS.",
     "WE HEARD - THERE WAS - A FIRE - AT LAST! COULD YOU - HOLD STILL - UNDER US?", "TEA - ANY TIME - YOU LIKE."),
    ("RATTLE", "THE LOOSE COG", "FELL OUT OF THE CLOCK TOWER. THE BELL HAS BEEN IN A BAD MOOD SINCE.",
     "CLANK! SHE THINKS I LEFT ON PURPOSE. CLANK! I ONLY SLIPPED!", "TELL HER I MISS THE NOISE."),
    ("CUMULO", "THE STORM KING", "A VERY SMALL CLOUD WITH A VERY LARGE CROWN.",
     "KNEEL! OR FLICKER! WHATEVER YOU DO! I HAVE THUNDER AND I AM NEARLY READY TO USE IT!", "YOU MAY BE MY ROYAL CANDLE."),
    ("WHIRLI", "THE GARDEN PINWHEEL", "SPINS WHEN HAPPY. SPINS WHEN SAD. IT IS HARD TO TELL.",
     "ROUND AND ROUND! I THINK THIS IS WHAT HAPPY FEELS LIKE!", "AGAIN! AGAIN! ...LATER?"),
    ("UMBRA", "THE POCKET ECLIPSE", "IT DOES NOT HATE THE LIGHT. IT JUST STANDS IN THE WAY.",
     "SHH. FOR ONE SONG, LET IT BE DARK. NOTHING BAD HAPPENS IN THE DARK. MOSTLY.", "THERE YOU ARE. STILL SHINING."),
    ("TALLOW", "THE CANDLE QUEEN", "SHE WAS BRIGHT ONCE. SHE GUARDS THE LAST STAIR TO THE BELL TOWER.",
     "I BURNED AS YOU BURN. GO HOME, CHILD, WHILE THERE IS SOMETHING LEFT OF YOU.", "THEN BURN FOR BOTH OF US."),
    ("TOLLA", "BOSS: THE BELL GIANT", "THE GREAT BELL OF THE TOWER, CRACKED AND ALONE. EVERY ARROW YOU KNOW. THE SONG PLAYS TWICE.",
     "FOR A HUNDRED YEARS I RANG, AND NOBODY RANG BACK. ONE LAST SONG, LITTLE LIGHT. LET THEM HEAR IT.", "SO THAT IS WHAT AN ANSWER SOUNDS LIKE."),
]
ROUND_TWO = {10: ("ENCORE!", "DID YOU THINK THAT WAS THE WHOLE SHOW, DARLING?"),
             20: ("SECOND TOLL", "THE CRACK WIDENS. SOMETHING BRIGHT IS INSIDE. AGAIN. LOUDER.")}

MODES = ["normal", "mirror", "duet"]
MODE_INFO = {"normal": "ONE LANTERN, ONE SHIELD.", "mirror": "LEFT AND RIGHT KEYS ARE SWAPPED!",
             "duet": "2 PLAYERS! WASD IS LEFT, ARROW KEYS ARE RIGHT."}

# Tutorial lessons: title, advice, arrow kinds, blocks needed, beats between arrows
LESSONS = [
    ("WHITE", "TURN THE SHIELD TO FACE THE ARROW. USE ARROW KEYS OR WASD.", ("white",), 5, 2),
    ("YELLOW", "IT SWINGS ONE SIDE CLOCKWISE UP CLOSE. LEFT TO UP, UP TO RIGHT, RIGHT TO DOWN, DOWN TO LEFT.", ("yellow",), 5, 2),
    ("BLUE", "TURN YOUR BACK! POINT THE SHIELD THE OPPOSITE WAY.", ("blue",), 5, 2),
    ("CURVED", "IT CURVES IN AND LANDS ON A SIDE OR A CORNER. WATCH THE BEND. CORNERS NEED TWO KEYS.", ("curved",), 6, 2),
    ("ALL MIXED", "NOW ALL OF THEM. THE GLOWING ARROW LANDS NEXT.", ("white", "yellow", "white", "blue", "curved"), 12, 1),
    ("GREEN", "RARE. A LONG TAIL! BLOCK IT AND KEEP THE SHIELD THERE UNTIL IT ENDS.", ("green",), 3, 4),
    ("GOLD", "RARE AND FAST. BLOCK IT TO HEAL. MISSING IT DOES NOT HURT.", ("gold",), 3, 3),
    ("BLACK", "RARE. IT STOPS, WAITS, THEN RUSHES IN. FACE ITS SIDE.", ("black",), 3, 4),
    ("SPIRAL", "RARE. IT CIRCLES YOU, THEN STRIKES. WATCH WHERE IT LEAVES THE CIRCLE.", ("spiral",), 3, 4),
    ("RAINBOW", "RARE. IT KEEPS CHANGING. FOLLOW THE RULE OF ITS LAST COLOUR.", ("rainbow",), 4, 4),
]
OOPS = {"white": "OOPS! FACE THE SIDE IT COMES FROM.", "yellow": "OOPS! GO ONE SIDE CLOCKWISE.",
        "blue": "OOPS! SHIELD GOES ON THE OTHER SIDE.", "curved": "OOPS! THAT WAS A CORNER. HOLD TWO KEYS.",
        "green": "OOPS! HOLD UNTIL THE TAIL ENDS.", "gold": "TOO QUICK! NO HARM DONE.",
        "black": "OOPS! IT WAITS, THEN RUSHES.", "spiral": "OOPS! WATCH WHERE IT TURNS IN.",
        "rainbow": "OOPS! USE THE LAST COLOUR'S RULE."}

# =============================================================== COLOURS ====
INK = (14, 13, 30)
CREAM = (247, 236, 208)
DIM = (122, 116, 150)
AMBER = (255, 178, 64)
EMBER = (240, 98, 54)
TEAL = (84, 224, 196)
TEAL_D = (32, 118, 122)
COPPER = (206, 122, 74)
COPPER_D = (122, 62, 58)
VERD = (92, 166, 144)
VERD_D = (44, 88, 98)
A_COL = {"white": ((244, 244, 252), (150, 156, 190)), "yellow": ((255, 220, 72), (190, 118, 30)),
         "blue": ((88, 164, 255), (40, 74, 190)), "curved": ((240, 126, 226), (138, 52, 156)),
         "green": ((128, 236, 120), (34, 124, 74)), "gold": ((255, 246, 190), (240, 150, 40)),
         "black": ((30, 26, 48), (176, 164, 222)), "spiral": ((255, 146, 92), (176, 58, 66)),
         "rainbow": ((255, 255, 255), (150, 156, 190))}
P_COL = [AMBER, (120, 200, 255)]           # duet player colours
SKIES = [((26, 22, 58), (92, 58, 112), (226, 126, 96)), ((12, 26, 56), (28, 80, 108), (112, 180, 150)),
         ((22, 14, 48), (92, 32, 100), (240, 96, 130)), ((14, 14, 34), (62, 32, 66), (206, 74, 58))]

# ============================================================ PIXEL FONT ====
_F = """A0E11111F111111 B1E11111E11111E C0E11101010110E D1E11111111111E E1F10101E10101F F1F10101E101010
G0E11101711110F H1111111F111111 I0E04040404040E J0702020202120C K11121418141211 L1010101010101F
M111B1515111111 N11191513111111 O0E11111111110E P1E11111E101010 Q0E11111115120D R1E11111E141211
S0F10100E01011E T1F040404040404 U1111111111110E V11111111110A04 W11111115151B11 X11110A040A1111
Y11110A04040404 Z1F01020408101F 00E11131519110E 1040C040404040E 20E11010618101F 31F02040201110E
4020614121F0202 51F101E0101110E 60608101E11110E 71F010204080808 80E11110E11110E 90E11110F01020C
.00000000000C0C ,00000000060408 !04040404040004 ?0E110106040004 :0006060006060 -0000001F000000 +0004041F040400
/01010204081010 '06060200000000 %18190204081303 (02040808080402 )08040202020408 >08040201020408 <02040810080402
=00001F001F0000 *0015 0E1F0E1500 #0A0A1F0A1F0A0A"""
FONT = {}
for _tok in _F.replace("0015 0E", "00150E").split():
    _h = _tok[1:].ljust(14, "0")
    FONT[_tok[0]] = [int(_h[_i:_i + 2], 16) for _i in range(0, 14, 2)]
_tcache = {}


def text_w(s, k=1):
    return len(s) * 6 * k - k


def text(dst, s, x, y, col=CREAM, k=1, align="l", shadow=True):
    s = s.upper()
    if align == "c":
        x -= text_w(s, k) // 2
    elif align == "r":
        x -= text_w(s, k)
    key = (s, col, k)
    surf = _tcache.get(key)
    if surf is None:
        if len(_tcache) > 600:
            _tcache.clear()
        surf = pygame.Surface((max(1, len(s) * 6 * k), 7 * k), pygame.SRCALPHA)
        for i, ch in enumerate(s):
            for r, bits in enumerate(FONT.get(ch, ())):
                for c in range(5):
                    if bits >> (4 - c) & 1:
                        surf.fill(col, ((i * 6 + c) * k, r * k, k, k))
        _tcache[key] = surf
    if shadow and col != INK:
        text(dst, s, x + k, y + k, INK, k, "l", False)
    dst.blit(surf, (int(x), int(y)))


def wrap(s, n):
    out, line = [], ""
    for w in s.split():
        if len(line) + len(w) + 1 > n and line:
            out.append(line)
            line = w
        else:
            line = (line + " " + w).strip()
    return out + [line]


# ================================================================ DRAWING ===
def lerp(a, b, t):
    return a + (b - a) * t


def mix(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(lerp(p, q, t)) for p, q in zip(a, b))


def polar(cx, cy, ang, r):
    return cx + math.cos(ang) * r, cy + math.sin(ang) * r


def poly(dst, col, pts):
    pygame.draw.polygon(dst, col, [(int(round(x)), int(round(y))) for x, y in pts])


def sprite(rows, pal):
    s = pygame.Surface((max(map(len, rows)), len(rows)), pygame.SRCALPHA)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal:
                s.set_at((x, y), pal[ch])
    return s


_glow = {}


def glow(dst, x, y, r, col):
    """Stepped additive light, so it still looks like pixel art."""
    key = (r, col)
    if key not in _glow:
        if len(_glow) > 200:
            _glow.clear()
        g = pygame.Surface((r * 2 + 1, r * 2 + 1))
        g.fill((0, 0, 0))
        for i in range(5):
            pygame.draw.circle(g, tuple(int(c * (i + 1) / 5) for c in col), (r, r), max(1, int(r * (1 - i / 5.5))))
        _glow[key] = g
    dst.blit(_glow[key], (int(x) - r, int(y) - r), special_flags=pygame.BLEND_RGB_ADD)


def panel(dst, x, y, w, h, edge=CREAM, fill=INK):
    """Rounded pixel box with a double edge and copper rivets."""
    dst.fill(fill, (x + 1, y + 1, w - 2, h - 2))
    for r in ((x + 3, y, w - 6, 2), (x + 3, y + h - 2, w - 6, 2), (x, y + 3, 2, h - 6), (x + w - 2, y + 3, 2, h - 6)):
        dst.fill(edge, r)
    for px, py in ((x + 1, y + 1), (x + w - 3, y + 1), (x + 1, y + h - 3), (x + w - 3, y + h - 3)):
        dst.fill(COPPER, (px, py, 2, 2))
    dim = mix(fill, edge, 0.22)
    dst.fill(dim, (x + 5, y + 4, w - 10, 1))
    dst.fill(dim, (x + 5, y + h - 5, w - 10, 1))


BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def make_sky(idx):
    """Dithered dusk sky, moon, clouds and the rooftops of the town."""
    rnd = random.Random(idx * 7 + 3)
    top, mid, low = SKIES[idx]
    s = pygame.Surface((W, H))
    steps = 9
    ramp = [mix(top, mid, i / 5) if i < 5 else mix(mid, low, (i - 5) / 4) for i in range(steps + 1)]
    ramp = [mix(c, INK, 0.38) for c in ramp]
    for y in range(H):
        v = (y / 232) ** 1.35 * (steps - 1)
        for x in range(4):
            i = min(steps - 1, int(v))
            c = ramp[min(steps, i + (1 if (v - i) * 16 > BAYER[y % 4][x] else 0))]
            for px in range(x, W, 4):
                s.set_at((px, y), c)
    for _ in range(90):
        x, y = rnd.randrange(W), rnd.randrange(130)
        s.set_at((x, y), mix(top, CREAM, rnd.uniform(0.3, 0.8)))
    mx, my = 398, 52
    glow(s, mx, my, 44, mix(INK, low, 0.25))
    pygame.draw.circle(s, mix(CREAM, low, 0.25), (mx, my), 17)
    pygame.draw.circle(s, mix(CREAM, low, 0.45), (mx - 5, my - 4), 4)
    pygame.draw.circle(s, mix(CREAM, low, 0.45), (mx + 6, my + 5), 3)
    for layer in range(3):
        col = mix(mid, low, 0.15 + layer * 0.2)
        col = mix(col, INK, 0.30)
        for _ in range(4):
            x, y, w = rnd.randrange(-40, W), 78 + layer * 34 + rnd.randrange(16), rnd.randrange(50, 120)
            for k in range(4):
                s.fill(col, (x + k * w // 9, y - k * 3, w - k * w // 4, 3))
    for layer, (base, shade) in enumerate(((206, 0.55), (226, 0.75))):
        col = mix(mid, INK, shade)
        x = -10
        while x < W:
            w, h = rnd.randrange(26, 54), rnd.randrange(6, 34)
            y = base - h
            s.fill(col, (x, y, w, H - y))
            poly(s, col, [(x - 3, y), (x + w // 2, y - rnd.randrange(8, 18)), (x + w + 2, y)])
            if rnd.random() < 0.6:
                s.fill(col, (x + w - 10, y - 13, 5, 14))
            for wy in range(y + 6, H - 8, 11):
                for wx in range(x + 5, x + w - 6, 9):
                    if rnd.random() < 0.2:
                        s.fill(mix(AMBER, col, 0.25 if layer else 0.5), (wx, wy, 3, 4))
            x += w + rnd.randrange(-2, 5)
    s.fill(mix(mid, INK, 0.86), (0, 250, W, 20))
    for x in range(0, W, 12):
        s.fill(mix(mid, INK, 0.7), (x, 250, 10, 1))
    return s


FLAME = [["....y....", "...yy....", "...yyo...", "..yyyoo..", ".oywwyo..", ".oywwwyo.", "oywwwwwyo", "oykwwwkyo", "oykwwwkyo",
          "oywwwwwyo", ".oywwwyo.", "..ooooo.."],
         [".....y...", "....yy...", "...oyy...", "..ooyyy..", "..oywwyo.", ".oywwwyo.", "oywwwwwyo", "oykwwwkyo", "oykwwwkyo",
          "oywwwwwyo", ".oywwwyo.", "..ooooo.."]]
LANTERN = [".......dd.......", "......d..d......", ".......dd.......", ".....cccccc.....", "...cchhhhhhcc...", "..cccccccccccc..",
           "..d..........d..", "..d..........d..", "..c..........d..", "..c..........d..", "..c..........d..", "..c..........d..",
           "..c..........d..", "..c..........d..", "..d..........d..", "..d..........d..", "..d..........d..", "..cccccccccccc..",
           ".cchhhhhhhhhccd.", ".dddddddddddddd."]


class Art:
    def __init__(self):
        pal = {"y": AMBER, "o": EMBER, "w": (255, 240, 190), "k": (74, 28, 48)}
        self.flame = [sprite(f, pal) for f in FLAME]
        shut = [[r.replace("k", "w") if i == 7 else r for i, r in enumerate(f)] for f in FLAME]
        self.blink = [sprite(f, pal) for f in shut]
        self.hurt = [sprite(f, {"y": (255, 120, 90), "o": (180, 40, 60), "w": (255, 200, 180), "k": (74, 28, 48)}) for f in FLAME]
        self.lantern = sprite(LANTERN, {"c": COPPER, "d": COPPER_D, "h": (246, 180, 116)})
        self.sky = {}

    def bg(self, i):
        if i not in self.sky:
            self.sky[i] = make_sky(i)
        return self.sky[i]


ART = None


def draw_hero(dst, x, y, t, hurt=0.0, lit=True):
    f = int(t * 6) % 2
    if lit:
        glow(dst, x, y, 26 + int(math.sin(t * 5) * 2), (58, 28, 12))
        fl = ART.hurt if hurt > 0 else ART.blink if t % 3.2 < 0.12 else ART.flame
        dst.blit(fl[f], (int(x) - 4, int(y) - 5))
    dst.blit(ART.lantern, (int(x) - 8, int(y) - 12))


def draw_shield(dst, x, y, ang, flash=0.0, back=False, r=R_SHIELD - 3):
    """A curved plate, redrawn at its true angle so it never blurs."""
    half = 0.62
    edge = mix(TEAL, (255, 255, 255), flash)
    n = 8

    def arc(r0, r1, h, col):
        outer = [polar(x, y, ang - h + 2 * h * i / n, r1) for i in range(n + 1)]
        inner = [polar(x, y, ang + h - 2 * h * i / n, r0) for i in range(n + 1)]
        poly(dst, col, outer + inner)

    arc(r - 3, r + 3, half + 0.09, INK)
    arc(r - 1, r + 2, half, mix(TEAL_D, edge, flash))
    arc(r + 1, r + 2, half, edge)
    for d in (-half, 0, half):
        px, py = polar(x, y, ang + d, r)
        dst.fill(CREAM, (int(round(px)), int(round(py)), 2, 2))
    if back:     # a small blue rune marks the shield's back
        px, py = polar(x, y, ang + math.pi, r - 1)
        c = A_COL["blue"][0]
        poly(dst, c, [(px - 3, py), (px, py - 3), (px + 3, py), (px, py + 3)])
        dst.fill(INK, (int(round(px)), int(round(py)), 1, 1))


def draw_arrow(dst, x, y, ang, kind, k=1.0, shifting=False):
    light, dark = A_COL[kind]
    ca, sa = math.cos(ang), math.sin(ang)

    def p(u, v):
        return x + (u * ca - v * sa) * k, y + (u * sa + v * ca) * k

    rim = A_COL["black"][1] if kind == "black" else INK
    bend = 2.6 if kind == "curved" else 0
    shaft = [p(-15, bend * 1.6), p(-8, 0), p(-3, -bend * 0.3)]
    head = [p(1, 0), p(-7, -5), p(-5, 0), p(-7, 5)]
    poly(dst, rim, [p(3, 0), p(-9, -7), p(-7, 0), p(-9, 7)])
    ip = [(int(round(a)), int(round(b))) for a, b in shaft]
    pygame.draw.lines(dst, INK, False, ip, 5)
    pygame.draw.lines(dst, dark, False, ip, 2)
    poly(dst, light, head)
    if kind == "blue":        # hollow head
        poly(dst, INK, [p(-2, 0), p(-5, -2), p(-4, 0), p(-5, 2)])
    if kind == "gold":        # a healing plus sign
        a = p(-12, 0)
        dst.fill(dark, (int(a[0]) - 3, int(a[1]) - 1, 7, 3))
        dst.fill(dark, (int(a[0]) - 1, int(a[1]) - 3, 3, 7))
        dst.fill(light, (int(a[0]) - 2, int(a[1]), 5, 1))
        dst.fill(light, (int(a[0]), int(a[1]) - 2, 1, 5))
    if kind == "spiral":      # a ring round the shaft
        a = p(-11, 0)
        pygame.draw.circle(dst, light, (int(a[0]), int(a[1])), 5, 1)
    if shifting:              # rainbow sparks while the colour can still change
        for i, c in enumerate(("yellow", "blue", "curved", "green")):
            a = p(-13 - (i % 2) * 5, (i - 1.5) * 4)
            dst.fill(A_COL[c][0], (int(a[0]), int(a[1]), 2, 2))
    light = dark if kind == "black" else light
    for s in (-1, 1):         # feathers
        a, b = p(-15, bend * 1.6), p(-18, s * 4 + bend * 1.6)
        pygame.draw.line(dst, light, (int(a[0]), int(a[1])), (int(b[0]), int(b[1])), 1)
    if kind == "yellow":      # a hook that shows it turns clockwise
        pts = [p(-9, -3), p(-10, -7), p(-6, -9)]
        pygame.draw.lines(dst, light, False, [(int(a), int(b)) for a, b in pts], 1)


def draw_vane(dst, x, y, t, beat=0.0, aim=0.0, hurt=False, roof=True):
    """The boss: a haunted copper weathervane wrapped in wind."""
    if roof:
        poly(dst, (22, 18, 40), [(x - 62, 270), (x, y + 58), (x + 62, 270)])
        for i in range(1, 9):
            yy = y + 58 + i * 9
            half = int((yy - y - 58) * 62 / max(1, 270 - y - 58))
            for xx in range(-half + (i % 2) * 5, half - 3, 11):
                dst.fill((44, 34, 64), (x + xx, yy, 7, 1))
        dst.fill(COPPER_D, (x - 1, y + 20, 3, 44))
        dst.fill(COPPER, (x - 1, y + 20, 1, 44))
        dst.fill(COPPER, (x - 4, y + 54, 9, 3))
    bob = math.sin(t * 2.2) * 3 - beat * 3
    y = y + bob
    # halo: a compass rose that swings to face the next shot
    glow(dst, x, y - 6, 40, (20, 36, 40))
    for i in range(8):
        a = aim + i * math.pi / 4
        big = i % 2 == 0
        r = (31 if big else 19) + beat * 4
        tip = polar(x, y - 6, a, r)
        w = 0.17 if big else 0.13
        l, rr = polar(x, y - 6, a - w * 2, 12), polar(x, y - 6, a + w * 2, 12)
        poly(dst, AMBER if i == 0 else COPPER, [(x, y - 6), l, tip])
        poly(dst, COPPER if i == 0 else COPPER_D, [(x, y - 6), rr, tip])
        if big:
            dst.fill(CREAM if i == 0 else COPPER, (int(tip[0]) - 1, int(tip[1]) - 1, 3, 3))
    # cloak of wind
    n = 9
    for layer, col in enumerate((VERD_D, VERD)):
        pts = []
        hw = 19 - layer * 5
        for i in range(n):
            f = i / (n - 1) * 2 - 1
            sway = math.sin(t * 4 + i * 0.9 + layer) * 3
            pts.append((x + f * hw + sway, y + 34 - layer * 6 + (6 if i % 2 else 0) + math.sin(t * 5 + i) * 2))
        poly(dst, col, [(x - 9 + layer * 3, y - 2)] + pts + [(x + 9 - layer * 3, y - 2)])
    # face: a smooth copper mask with one shutter over each lamp eye
    pygame.draw.circle(dst, INK, (int(x), int(y) - 7), 14)
    pygame.draw.circle(dst, COPPER_D, (int(x), int(y) - 7), 13)
    pygame.draw.circle(dst, COPPER, (int(x) - 1, int(y) - 8), 11)
    pygame.draw.circle(dst, (232, 158, 104), (int(x) - 4, int(y) - 12), 4)
    poly(dst, VERD, [(x - 12, y - 5), (x, y + 1), (x + 12, y - 5), (x + 8, y + 4), (x, y + 13), (x - 8, y + 4)])
    poly(dst, VERD_D, [(x, y + 1), (x + 12, y - 5), (x + 8, y + 4), (x, y + 13)])
    wink = t % 4.1 < 0.12 or hurt
    for s in (-1, 1):
        ex = x + s * 5
        if wink:
            dst.fill(INK, (int(ex) - 3, int(y) - 8, 6, 1))
        else:
            poly(dst, INK, [(ex - 4, y - 9), (ex + 4, y - 9), (ex, y - 3)])
            dst.fill((255, 244, 180), (int(ex + math.cos(aim)) - 1, int(y - 8 + max(0, math.sin(aim))), 3, 3))
    return x, y - 6


def draw_roof(dst, x, y):
    poly(dst, (22, 18, 40), [(x - 62, 270), (x, y + 58), (x + 62, 270)])
    for i in range(1, 9):
        yy = y + 58 + i * 9
        half = int((yy - y - 58) * 62 / max(1, 270 - y - 58))
        for xx in range(-half + (i % 2) * 5, half - 3, 11):
            dst.fill((44, 34, 64), (x + xx, yy, 7, 1))


class Pen:
    """Small helper so each foe is drawn relative to its own centre."""

    def __init__(self, dst, x, y, t, beat, aim, form):
        self.d, self.x, self.y, self.t, self.beat, self.aim, self.form = dst, x, y, t, beat, aim, form

    def poly(self, col, *pts, edge=True):
        q = [(self.x + a, self.y + b) for a, b in pts]
        if edge:
            mx, my = sum(a for a, _ in q) / len(q), sum(b for _, b in q) / len(q)
            poly(self.d, INK, [(a + (a > mx) - (a < mx), b + (b > my) - (b < my)) for a, b in q])
        poly(self.d, col, q)

    def disc(self, col, a, b, rad, edge=True):
        c = (int(round(self.x + a)), int(round(self.y + b)))
        if edge:
            pygame.draw.circle(self.d, INK, c, int(rad) + 1)
        pygame.draw.circle(self.d, col, c, int(rad))

    def box(self, col, a, b, w, h):
        self.d.fill(col, (int(round(self.x + a)), int(round(self.y + b)), int(w), int(h)))

    def line(self, col, *pts, w=1):
        pygame.draw.lines(self.d, col, False, [(int(round(self.x + a)), int(round(self.y + b))) for a, b in pts], w)

    def glow(self, a, b, rad, col):
        glow(self.d, self.x + a, self.y + b, int(rad), col)

    def eyes(self, a, b, gap, col=CREAM, pupil=INK, size=5, angry=False):
        """Eyes that look where the next arrow comes from, and blink."""
        for s in (-1, 1):
            ex = a + s * gap
            if self.t % 3.7 < 0.12:
                self.box(pupil, ex - size // 2, b, size, 1)
                continue
            self.box(col, ex - size // 2, b - size // 2, size, size)
            self.box(pupil, ex - 1 + math.cos(self.aim) * 1.4, b - 1 + math.sin(self.aim) * 1.4, 2, 2)
            if angry:
                self.poly(INK, (ex - s * 4, b - size // 2 + 1), (ex + s * 4, b - size // 2 - 3), (ex - s * 4, b - size // 2 - 3), edge=False)


def f_drip(p):
    wob = math.sin(p.t * 3) * 2
    p.line((130, 140, 160), (-19, -8), (-14 + wob, -28), (14 + wob, -28), (19, -8), w=2)
    p.poly((112, 126, 158), (-20, -8), (20, -8), (15, 28), (-15, 28))
    p.poly((156, 172, 202), (-20, -8), (-9, -8), (-9, 28), (-15, 28), edge=False)
    p.poly((86, 176, 226), (-18, -8), (-8, -13 + wob), (4, -9 - wob), (18, -8 - p.beat * 4), (17, -4), (-17, -4))
    p.eyes(0, 8, 7)
    p.box(INK, -3, 17, 6, 2)
    d = p.t * 40 % 34
    p.disc((86, 176, 226), 23, -6 + d, 2)


def f_soot(p):
    p.box((92, 50, 58), -14, 14, 28, 44)
    for i in range(4):
        p.box((130, 72, 70), -13 + (i % 2) * 7, 18 + i * 9, 12, 5)
    p.box((150, 90, 80), -17, 10, 34, 6)
    for i in range(7):
        a = i * 0.9 + p.t * 0.8
        p.disc((58, 54, 78), math.cos(a) * 13, -10 + math.sin(a * 1.3) * 9, 10 + p.beat * 2, edge=False)
    p.disc((78, 74, 102), 0, -10, 14, edge=False)
    p.eyes(0, -10, 6, (255, 150, 90), (120, 40, 40), 5, True)


def f_linen(p):
    n = 9
    top = [(-22 + i * 5.5, -24 + math.sin(p.t * 4 + i) * 2) for i in range(n)]
    low = [(-24 + i * 6 + math.sin(p.t * 3 + i * 0.7) * 3, 26 + (5 if i % 2 else -2) + math.sin(p.t * 5 + i) * 3) for i in range(n)]
    p.poly((226, 224, 240), *top, *low[::-1])
    for i in (2, 4, 6):
        p.line((178, 180, 214), top[i], low[i])
    for sx in (-18, 17):
        p.box(AMBER, sx - 1, -30, 4, 9)
    p.eyes(0, -6, 7, INK, CREAM, 5)
    p.disc((240, 150, 160), 0, 5, 3 + p.beat * 2, edge=False)


def f_tick(p):
    for s in (-1, 1):
        p.line((150, 100, 60), (s * 9, 20), (s * 12, 34 + (p.beat * 3 if s > 0 else 0)), w=3)
        p.disc((220, 170, 80), s * 12, -22 - p.beat * 3, 7)
    p.disc((190, 130, 60), 0, 0, 24)
    p.disc((244, 232, 200), 0, 0, 19, edge=False)
    for i in range(12):
        a = i * math.pi / 6
        p.box((120, 80, 60), math.cos(a) * 16 - 1, math.sin(a) * 16 - 1, 2, 2)
    p.eyes(0, -5, 7, CREAM, INK, 5, True)
    p.line((90, 50, 60), (0, 2), polar(0, 2, p.aim, 14), w=2)
    p.line((90, 50, 60), (0, 2), polar(0, 2, p.t * 2, 9), w=2)


def f_kite(p):
    sw = math.sin(p.t * 2.4) * 4
    pts = [(sw + math.sin(p.t * 4 - i * 0.7) * i * 1.2, 22 + i * 5) for i in range(8)]
    p.line(CREAM, *pts)
    for i in (2, 4, 6):
        a, b = pts[i]
        p.poly((250, 120, 120), (a - 5, b - 3), (a, b), (a - 5, b + 3), edge=False)
        p.poly((250, 210, 100), (a + 5, b - 3), (a, b), (a + 5, b + 3), edge=False)
    p.poly((240, 90, 100), (sw, -34 - p.beat * 3), (22, -6), (0, 24), (-22, -6))
    p.poly((255, 206, 96), (sw, -34 - p.beat * 3), (22, -6), (0, -6), edge=False)
    p.poly((88, 190, 200), (-22, -6), (0, -6), (0, 24), edge=False)
    p.eyes(0, -10, 6)


def f_brolly(p):
    f = math.sin(p.t * 5) * 4 - p.beat * 4
    p.line((196, 160, 110), (0, -8), (0, 30), (-4, 34), (-8, 30), w=3)
    for s in (-1, 1):
        p.poly((116, 70, 168), (0, -10), (s * 16, -20 + f), (s * 36, -26 + f), (s * 30, -10 + f), (s * 23, -4 + f), (s * 15, 0), (s * 8, 2))
        p.line((184, 130, 230), (0, -6), (s * 36, -26 + f))
        p.line((184, 130, 230), (0, -4), (s * 23, -4 + f))
        p.poly((116, 70, 168), (s * 3, -16), (s * 9, -27), (s * 11, -13))
    p.disc((140, 90, 196), 0, -8, 12)
    p.eyes(0, -10, 5, (255, 236, 130), INK, 5, True)
    p.poly(CREAM, (-4, -2), (-1, -2), (-3, 3), edge=False)
    p.poly(CREAM, (4, -2), (1, -2), (3, 3), edge=False)


def f_nod(p):
    b = math.sin(p.t * 1.2) * 3
    p.glow(0, -4, 34, (50, 46, 20))
    p.line((130, 120, 160), (0, 58), (0, 26), w=3)
    p.disc((252, 226, 140), 0, -2 + b, 24)
    p.disc((60, 48, 96), 11, -9 + b, 19, edge=False)
    awake = p.beat > 0.55
    if awake:
        p.box(INK, -14, -2 + b, 4, 5)
    else:
        p.line(INK, (-16, 0 + b), (-13, 2 + b), (-10, 0 + b))
    p.poly((96, 120, 210), (-22, -14 + b), (-2, -26 + b), (18, -34 + b), (20, -28 + b), (-8, -14 + b))
    p.disc(CREAM, 20, -29 + b, 4)
    for i in range(3):
        u = (p.t * 0.5 + i / 3) % 1
        text(p.d, "Z", p.x + 14 + u * 16, p.y - 14 - u * 26, mix(CREAM, INK, u), 1, "l", False)


def f_fizz(p):
    on = not (p.t % 2.3 < 0.1 or 0.2 < p.t % 2.3 < 0.26)
    c = (255, 90, 170) if on else (96, 50, 84)
    p.box((44, 40, 62), -30, -26, 60, 44)
    p.box((74, 68, 98), -30, -26, 60, 2)
    p.box((74, 68, 98), -2, 18, 4, 40)
    if on:
        p.glow(0, -4, 36, (60, 16, 40))
    p.line(c, (-26, -22), (26, -22), (26, 14), (-26, 14), (-26, -22), w=2)
    text(p.d, "PEN", p.x + 6, p.y + 3, (110, 240, 240) if on else (50, 80, 90), 1, "c", False)
    text(p.d, "O", p.x - 18, p.y + 3, (60, 64, 84), 1, "l", False)
    p.eyes(0, -10, 8, CREAM if on else DIM, INK, 6, True)
    if p.beat > 0.6:
        for s in (-1, 1):
            p.line((255, 244, 160), (s * 32, -14), (s * 38, -18), (s * 35, -10), (s * 42, -12))


def f_lumora(p):
    f = math.sin(p.t * 3) * 5 - p.beat * 5
    hot = p.form > 1
    wing, inner, lamp = ((250, 90, 130), (255, 180, 90), (255, 250, 210)) if hot else ((120, 60, 150), (186, 96, 190), (255, 226, 130))
    p.glow(0, -4, 54, (70, 26, 40) if hot else (40, 20, 50))
    for s in (-1, 1):
        for i, a in enumerate((-0.5, 0.2)):          # stage beams sweep behind her
            aa = -math.pi / 2 + s * (0.5 + 0.3 * math.sin(p.t * 1.4 + i)) + a * 0.3
            tip = polar(0, -8, aa, 62)
            p.poly(mix(INK, lamp, 0.4), (0, -8), (tip[0] - 7, tip[1]), (tip[0] + 7, tip[1]), edge=False)
        p.poly(wing, (s * 4, -10), (s * 26, -40 - f), (s * 50, -36 - f), (s * 53, -16 - f), (s * 36, 2), (s * 6, 4))
        p.poly(mix(wing, INK, 0.25), (s * 5, 2), (s * 36, 6), (s * 40, 24 + f), (s * 24, 36 + f), (s * 8, 16))
        p.poly(inner, (s * 10, -10), (s * 28, -31 - f), (s * 44, -28 - f), (s * 34, -6), edge=False)
        for a, b, q in ((35, -23 - f, 6), (28, 18 + f * 0.6, 4)):
            p.disc(lamp, s * a, b, q + p.beat * 2)
            p.disc((255, 255, 255), s * a, b, max(1, q - 3), edge=False)
        p.line(CREAM, (s * 3, -22), (s * 9, -36), (s * 17, -40 + f * 0.4))
        p.disc(lamp, s * 17, -40 + f * 0.4, 2)
    p.poly((70, 44, 84), (-6, -2), (6, -2), (5, 26), (0, 34), (-5, 26))
    for i in range(3):
        p.box(inner, -4, 6 + i * 7, 8, 2)
    for i in range(5):                               # feather collar
        p.disc(CREAM, -10 + i * 5, -4 + abs(i - 2), 4)
    p.disc((104, 66, 120), 0, -15, 10)
    p.eyes(0, -16, 5, lamp, (110, 20, 70), 6)
    if hot:
        for i in range(6):
            a = p.t * 2 + i * math.pi / 3
            p.box(lamp, math.cos(a) * 46, -8 + math.sin(a) * 40, 2, 2)


def f_postwing(p):
    f = math.sin(p.t * 7) * 6
    for s in (-1, 1):
        for i in range(3):
            p.poly((236, 238, 250), (s * 18, -8 + i * 4), (s * (42 - i * 5), -24 + f + i * 9), (s * (38 - i * 5), -14 + f + i * 9))
    p.poly((248, 230, 196), (-22, -16), (22, -16), (22, 16), (-22, 16))
    p.poly((228, 200, 156), (-22, -16), (22, -16), (0, 4 + p.beat * 3), edge=False)
    p.line((150, 110, 90), (-22, -16), (0, 4 + p.beat * 3), (22, -16))
    p.disc((214, 60, 70), 0, 5 + p.beat * 3, 5)
    p.eyes(0, -8, 9, INK, CREAM, 5)


def f_prisma(p):
    p.line((190, 160, 90), (0, -58), (0, -24), w=2)
    p.poly((214, 176, 92), (-8, -26), (8, -26), (26, -14), (-26, -14))
    cols = ((255, 110, 110), (255, 200, 90), (120, 230, 130), (100, 180, 255), (210, 130, 250))
    for i in range(5):
        a = -22 + i * 11
        sw = math.sin(p.t * 2 + i) * 2
        c = cols[(i + int(p.t * 3)) % 5]
        ln = 12 if i in (0, 4) else 20 if i in (1, 3) else 30
        p.poly(c, (a + sw, -12), (a + 6 + sw, -4), (a + sw, ln + p.beat * 3), (a - 6 + sw, -4))
        p.poly(mix(c, (255, 255, 255), 0.5), (a + sw, -12), (a + sw, ln), (a - 6 + sw, -4), edge=False)
    p.eyes(0, -2, 8, (255, 255, 255), INK, 6)


def f_beacon(p):
    a = p.t * 1.6
    for q in (0, math.pi):
        t1, t2 = polar(0, -24, a + q - 0.16, 56), polar(0, -24, a + q + 0.16, 56)
        p.poly(mix(INK, (255, 236, 150), 0.4), (0, -24), t1, t2, edge=False)
    p.poly((238, 236, 240), (-10, -14), (10, -14), (16, 40), (-16, 40))
    for i in range(3):
        y0, y1 = -6 + i * 16, 2 + i * 16
        w0, w1 = 10 + (y0 + 14) * 0.11, 10 + (y1 + 14) * 0.11
        p.poly((222, 72, 82), (-w0, y0), (w0, y0), (w1, y1), (-w1, y1), edge=False)
    p.box((60, 66, 100), -13, -17, 26, 4)
    p.box((255, 240, 160), -8, -31, 16, 14)
    p.poly((222, 72, 82), (-11, -31), (0, -42 - p.beat * 3), (11, -31))
    p.eyes(0, -24, 4, (255, 255, 255), INK, 5)
    p.line(INK, (-5, 7), (0, 9), (5, 7), w=2)


def f_twins(p):
    for s, c in ((-1, (226, 98, 90)), (1, (84, 150, 220))):
        up = -p.beat * 6 if (int(p.t * 2) % 2 == 0) == (s < 0) else 0
        x0 = s * 21
        p.line(mix(c, INK, 0.4), (x0 - 9, -4 + up), (x0 - 6, -16 + up), (x0 + 6, -16 + up), (x0 + 9, -4 + up), w=2)
        p.poly(c, (x0 + s * 12, 4 + up), (x0 + s * 24, -6 + up), (x0 + s * 21, 2 + up), (x0 + s * 12, 13 + up))
        p.disc(c, x0, 8 + up, 15)
        p.disc(mix(c, (255, 255, 255), 0.4), x0 - 5, 2 + up, 4, edge=False)
        p.box(mix(c, INK, 0.3), x0 - 8, -6 + up, 16, 3)
        p.eyes(x0, 8 + up, 5, CREAM, INK, 5)
        for i in range(3):
            u = (p.t * 0.9 + i / 3) % 1
            p.disc(mix(CREAM, INK, 0.3 + u * 0.6), x0 + s * (24 + u * 6), -8 + up - u * 24, 2 + u * 2, edge=False)


def f_rattle(p):
    a = p.t * 1.2 + p.beat * 0.3
    for i in range(8):
        q = a + i * math.pi / 4
        p.poly((170, 150, 130), polar(0, 0, q - 0.2, 20), polar(0, 0, q - 0.14, 32), polar(0, 0, q + 0.14, 32), polar(0, 0, q + 0.2, 20))
    p.disc((190, 168, 142), 0, 0, 23)
    p.disc((120, 100, 100), 0, 0, 16, edge=False)
    p.disc((54, 44, 64), 0, 0, 13, edge=False)
    p.eyes(0, -2, 5, (255, 170, 80), INK, 6)
    for i in range(4):
        p.box((90, 74, 80), polar(0, 0, a + i * math.pi / 2, 19)[0] - 1, polar(0, 0, a + i * math.pi / 2, 19)[1] - 1, 3, 3)


def f_cumulo(p):
    if p.beat > 0.5:
        p.line((255, 240, 120), (-6, 14), (-12, 26), (-5, 26), (-13, 42), w=2)
        p.line((255, 240, 120), (10, 14), (6, 24), (13, 24), (8, 36), w=2)
    for a, b, q in ((-19, 4, 12), (18, 4, 13), (-8, -5, 14), (8, -6, 15), (0, 6, 15)):
        p.disc((92, 98, 138), a, b + math.sin(p.t * 2 + a) * 1.5, q)
    for a, b, q in ((-19, 2, 9), (18, 2, 10), (-8, -7, 11), (8, -8, 12), (0, 4, 13)):
        p.disc((134, 142, 186), a, b + math.sin(p.t * 2 + a) * 1.5, q, edge=False)
    j = -p.beat * 5
    p.poly((250, 200, 70), (-17, -18 + j), (-20, -38 + j), (-9, -28 + j), (0, -42 + j), (9, -28 + j), (20, -38 + j), (17, -18 + j))
    for a in (-10, 0, 10):
        p.box((226, 70, 90), a - 1, -23 + j, 3, 3)
    p.eyes(0, 0, 8, CREAM, INK, 6, True)


def f_whirli(p):
    p.box((190, 160, 120), -1, 0, 3, 58)
    a = p.t * 3 + p.beat
    for i, c in enumerate(((255, 120, 130), (255, 210, 100), (110, 214, 170), (120, 170, 255), (206, 140, 250), (255, 160, 90))):
        q = a + i * math.pi / 3
        p.poly(c, (0, 0), polar(0, 0, q, 34), polar(0, 0, q + 0.75, 26))
        p.poly(mix(c, INK, 0.3), (0, 0), polar(0, 0, q + 0.38, 17), polar(0, 0, q + 0.75, 26), edge=False)
    p.disc(CREAM, 0, 0, 11)
    p.eyes(0, -1, 4, INK, CREAM, 4)
    p.line(INK, (-3, 5), (0, 7), (3, 5))


def f_umbra(p):
    for i in range(16):
        q = i * math.pi / 8 + p.t * 0.3
        ln = 34 + (6 if i % 2 else 0) + p.beat * 6 + math.sin(p.t * 3 + i) * 2
        p.poly((255, 190, 110) if i % 2 else (220, 100, 90), polar(0, 0, q - 0.12, 22), polar(0, 0, q, ln), polar(0, 0, q + 0.12, 22), edge=False)
    p.glow(0, 0, 40, (60, 30, 20))
    p.disc((255, 226, 170), 0, 0, 25)
    p.disc((16, 12, 28), 1, 1, 24, edge=False)
    p.eyes(0, -2, 8, (255, 226, 170), (16, 12, 28), 5)


def f_tallow(p):
    p.glow(0, -30, 26, (70, 40, 14))
    p.poly((214, 190, 170), (-13, -12), (13, -12), (20, 40), (-20, 40))
    p.poly((244, 226, 204), (-13, -12), (-3, -12), (-6, 40), (-20, 40), edge=False)
    for i in range(5):
        a = -16 + i * 8
        p.disc((244, 226, 204), a, 34 + math.sin(p.t + i) * 2, 5)
    for a, b in ((-12, 4), (11, 9), (4, 1)):
        p.box((250, 238, 222), a, -10, 3, 8 + b)
    p.poly((190, 60, 80), (-14, 8), (14, 8), (16, 16), (-16, 16))
    p.poly((250, 200, 90), (-14, -12), (-17, -24), (-7, -17), (0, -26), (7, -17), (17, -24), (14, -12))
    f = math.sin(p.t * 9) * 2
    p.poly(EMBER, (-6, -25), (f, -45 - p.beat * 6), (6, -25), (0, -21), edge=False)
    p.poly((255, 230, 150), (-3, -25), (f * 0.6, -36 - p.beat * 4), (3, -25), (0, -22), edge=False)
    p.eyes(0, -2, 5, INK, (255, 210, 120), 5)


def f_tolla(p):
    sw = math.sin(p.t * 2) * 0.07 + (0.10 * p.beat if int(p.t) % 2 else -0.10 * p.beat)
    hot = p.form > 1
    ca, sa = math.cos(sw), math.sin(sw)

    def q(a, b):
        b += 44
        return a * ca - b * sa, a * sa + b * ca - 44

    body, lite, dark = ((200, 120, 60), (244, 176, 96), (130, 66, 52)) if hot else ((164, 112, 64), (212, 160, 96), (96, 62, 60))
    p.glow(0, 0, 56, (76, 40, 12) if hot else (32, 24, 18))
    p.box((70, 52, 60), -50, -50, 100, 6)
    for s in (-1, 1):                                # stone arms
        r1 = q(s * 30, -10)
        hand = (s * 47, 12 + math.sin(p.t * 2 + s) * 4 - p.beat * 7)
        p.line(INK, r1, (s * 48, -14), hand, w=11)
        p.line((112, 106, 132), r1, (s * 48, -14), hand, w=8)
        p.disc((146, 140, 166), hand[0], hand[1], 8)
    p.poly(dark, q(-6, -44), q(6, -44), q(8, -34), q(-8, -34))
    p.poly(body, q(-12, -36), q(12, -36), q(22, -24), q(27, 6), q(38, 28), q(-38, 28), q(-27, 6), q(-22, -24))
    p.poly(lite, q(-12, -34), q(-4, -34), q(-12, 26), q(-34, 26), q(-24, 6), q(-19, -23), edge=False)
    p.poly(dark, q(-39, 24), q(39, 24), q(41, 32), q(-41, 32))
    p.line(lite, q(-24, -14), q(24, -14), w=2)
    sway = math.sin(p.t * 4) * 8
    p.disc(dark, q(sway, 38)[0], q(sway, 38)[1], 8)
    crack = (255, 246, 190) if hot else mix((255, 150, 60), INK, 0.35 - p.beat * 0.3)
    c = [q(10, -34), q(15, -20), q(8, -8), q(18, 6), q(11, 16), q(20, 28)]
    p.line(crack, *c, w=4 if hot else 2)
    if hot:
        p.line(crack, q(8, -8), q(-6, 14), q(-2, 26), w=2)
        p.line(crack, q(18, 6), q(28, 12), w=2)
        for i in range(7):
            u = (p.t * 0.7 + i / 7) % 1
            p.box(crack, -24 + i * 8 + math.sin(p.t * 3 + i) * 3, 10 - u * 60, 2, 2)
    e = q(-2, -2)
    p.eyes(e[0], e[1], 10, (255, 244, 190) if hot else (255, 190, 90), (90, 30, 30), 7, hot)


FOE_ART = [None, None, f_drip, f_soot, f_linen, f_tick, f_kite, f_brolly, f_nod, f_fizz, f_lumora, f_postwing, f_prisma,
           f_beacon, f_twins, f_rattle, f_cumulo, f_whirli, f_umbra, f_tallow, f_tolla]


def draw_foe(dst, n, x, y, t, beat=0.0, aim=0.0, roof=True, form=1):
    if FOE_ART[n] is None:
        draw_vane(dst, x, y, t, beat, aim, roof=roof)
        return
    if roof:
        draw_roof(dst, x, y)
    bob = 0 if n in (3, 8, 9, 12, 17) else math.sin(t * 2.2) * 2.5 - beat * 2
    FOE_ART[n](Pen(dst, x, y + bob, t, beat, aim, form))


# ================================================================= ARROWS ===
def ang8(d):
    return d * math.pi / 4


class Arrow:
    __slots__ = ("t", "kind", "start", "dir", "need", "spin", "travel", "state", "ok", "sharp",
                 "final", "hold", "wait", "rush", "turns", "slip")

    def __init__(self, t, kind, start, travel, spin=1, final=None, hold=0.0, wait=0.0, rush=0.3, turns=1.0):
        self.t, self.kind, self.start, self.travel, self.spin = t, kind, start, travel, spin
        self.final = final or kind         # the rule that counts; only rainbow differs
        self.hold, self.wait, self.rush, self.turns = hold, wait, rush, turns
        self.dir = (start + 2) % 8 if self.final == "yellow" else start       # the side it lands on
        self.need = (self.dir + 4) % 8 if self.final == "blue" else self.dir  # where the shield must face
        self.state, self.ok, self.sharp, self.slip = "fly", False, False, 0.0

    LOCK = 0.6                             # a rainbow arrow settles with this much of its flight left

    def shifting(self, now):
        return self.kind == "rainbow" and (self.t - now) / self.travel > self.LOCK

    def look(self, now):
        """The colour to draw right now."""
        if self.kind != "rainbow":
            return self.kind
        if self.shifting(now):
            return ("yellow", "blue", "white")[int(now / 0.18) % 3]
        return self.final

    def pos(self, now, cx=CX, cy=CY, k=1.0):
        rem = self.t - now
        u = rem / self.travel                      # 1 when fired, 0 at the shield
        a = ang8(self.dir)
        if self.final == "yellow":
            a0 = ang8(self.start)
            if u > 0.56:
                r = lerp(TURN_R, SPAWN, (u - 0.56) / 0.44)
                a = a0
            elif u > 0.26:
                f = 1 - (u - 0.26) / 0.30
                f = f * f * (3 - 2 * f)
                r, a = TURN_R, a0 + f * math.pi / 2
            else:
                r, a = lerp(R_SHIELD, TURN_R, u / 0.26), a0 + math.pi / 2
        elif self.kind == "black":
            far = self.wait + self.rush
            if rem > far:
                r = lerp(68, SPAWN, (rem - far) / max(0.01, self.travel - far))
            elif rem > self.rush:
                r = 68
            else:
                r = lerp(R_SHIELD, 68, rem / self.rush)
        elif self.kind == "spiral":
            f = max(0.0, min(1.0, (u - 0.22) / 0.52))          # 1 before the orbit, 0 after it
            a -= self.spin * f * self.turns * 2 * math.pi
            r = lerp(62, SPAWN, (u - 0.74) / 0.26) if u > 0.74 else 62 if u > 0.22 else lerp(R_SHIELD, 62, u / 0.22)
        else:
            r = lerp(R_SHIELD, SPAWN, u)
            if self.kind == "curved":
                a += self.spin * 1.15 * max(0, u)
        return polar(cx, cy, a, r * k)

    def heading(self, now, cx=CX, cy=CY, k=1.0):
        if self.kind == "black":                   # it stands still for a while
            return ang8(self.dir) + math.pi
        x0, y0 = self.pos(now, cx, cy, k)
        x1, y1 = self.pos(now + 0.012, cx, cy, k)
        return math.atan2(y1 - y0, x1 - x0)


def make_arrow(t, kind, side, d, beat, rnd):
    """Build any arrow so that it lands on, or curves in to, the given side."""
    tr = d["travel"]
    pause = beat * 2 if beat < 0.5 else beat       # long enough to notice in a fast song
    if kind == "yellow":
        return Arrow(t, kind, (side - 2) % 8, tr)
    if kind == "curved":
        turn = 0 if rnd.random() < d["curve_side"] else rnd.choice([1, -1])
        return Arrow(t, kind, (side + turn) % 8, tr, rnd.choice([1, -1]))
    if kind == "green":
        return Arrow(t, kind, side, tr, hold=pause)
    if kind == "gold":
        return Arrow(t, kind, side, max(0.5, tr * 0.62))
    if kind == "black":
        rush = max(0.28, tr * 0.22)
        return Arrow(t, kind, side, tr * 0.55 + pause + rush, wait=pause, rush=rush)
    if kind == "spiral":
        return Arrow(t, kind, side, max(1.6, tr * 1.5), rnd.choice([1, -1]), turns=rnd.choice([0.75, 1.0, 1.25]))
    if kind == "rainbow":
        final = rnd.choice(["white", "blue", "yellow"])
        return Arrow(t, kind, (side - 2) % 8 if final == "yellow" else side, max(1.2, tr * 1.35), final=final)
    return Arrow(t, kind, side, tr)


def build_chart(level, song, boost=0):
    """Pick the song's strongest notes, more of them as the level rises.

    boost makes a boss's second round harder by that many levels."""
    d = difficulty(level + boost)
    rnd = random.Random(level * 101 + boost)
    slot = 30.0 / song["bpm"]                     # one eighth note
    st = song["strength"]
    end = min(song["length"], BUILT_IN_LENGTH if song["length"] > 999 else 9999) - 4.5
    first = max(2.4, d["travel"] + 0.2)
    slots = [(i, song["offset"] + i * slot, st[i]) for i in range(len(st))]
    slots = [q for q in slots if first <= q[1] <= end]
    mean = sum(q[2] for q in slots) / max(1, len(slots))
    chosen = []
    win = 16                                      # two bars at a time
    gap = d["gap"] - 0.004
    for w in range(0, len(slots), win):
        part = slots[w:w + win]
        energy = sum(q[2] for q in part) / len(part) / max(0.1, mean)
        quota = max(1, round(d["rate"] * len(part) * slot * min(1.25, max(0.6, energy))))
        # downbeats get a bonus so easy levels sit on the pulse
        order = sorted(part, key=lambda q: -(q[2] * (1.5 if q[0] % 4 == 0 else 1.25 if q[0] % 2 == 0 else 0.8)))
        got = []
        for q in order:
            if len(got) >= quota:
                break
            if all(abs(q[1] - g[1]) >= gap for g in got) and (not chosen or q[1] - chosen[-1][1] >= gap):
                got.append(q)
        chosen += sorted(got)
    # Now and then one note becomes a rare arrow, with calm space cleared around it.
    times, rare = [q[1] for q in chosen], {}
    pool = [k for k, n in RARE.items() if level >= n]
    newest = [k for k in pool if RARE[k] == level and not boost]
    clear = max(0.4, d["gap"] * 0.98)
    at = first + 7
    while pool:
        t = next((q for q in times if q >= at), None)
        if t is None:
            break
        kind = newest.pop() if newest else rnd.choice(pool)   # show a new arrow early on
        rare[t] = kind
        tail = (slot * 4 if slot < 0.25 else slot * 2) if kind == "green" else 0
        times = [q for q in times if q == t or q in rare or q <= t - clear or q >= t + tail + clear]
        at = t + d["rare_every"] * rnd.uniform(0.8, 1.3)
    room = max(0.17, gap)                         # specials need space either side
    quick = slot / 2 if slot / 2 >= MIN_GAP else max(MIN_GAP, slot * 2 / 3)
    arrows, prev, move, left = [], UP, 2, 0
    for i, t in enumerate(times):
        before = t - times[i - 1] if i else 9
        after = times[i + 1] - t if i + 1 < len(times) else 9
        kind = rare.get(t, "white")
        if kind == "white" and before >= room and after >= room:
            x = rnd.random() * (1 if min(before, after) >= 0.24 else 2.5)     # fewer in fast runs
            for k in ("yellow", "blue", "curved"):
                if x < d[k]:
                    kind = k
                    break
                x -= d[k]
        if left <= 0:                             # short patterns: spin, flip, repeat, zigzag
            move = rnd.choice([2, -2, 4, 0, 2, -2]) if level > 1 else rnd.choice([2, -2, 2, 4])
            left = rnd.randrange(2, 5) if move else rnd.randrange(1, 3)
        left -= 1
        prev = side = (prev + move) % 8
        arrows.append(make_arrow(t, kind, side, d, slot * 2, rnd))
        # rapid pairs: a fraction of a beat later, but never under MIN_GAP
        if kind == "white" and after >= quick + max(0.2, room) and rnd.random() < d["doubles"]:
            prev = (side + rnd.choice([2, -2])) % 8
            arrows.append(Arrow(t + quick, "white", prev, d["travel"]))
    return arrows

# ================================================================== SOUND ===
class Sound:
    def __init__(self, opts):
        self.o, self.on, self.fx = opts, False, {}
        try:
            pygame.mixer.init(44100, -16, 2, 512)
            self.on = True
            for f in os.listdir(ASSETS):
                if f.endswith(".wav"):
                    self.fx[f[:-4]] = pygame.mixer.Sound(os.path.join(ASSETS, f))
        except (pygame.error, OSError) as e:
            print("Sound problem:", e)
        self.playing, self.t0, self.last, self.held = None, None, -1, None
        self.found = {k: self.find(v[0]) for k, v in SONGS.items()}
        self.length = {}
        for k in SONGS:
            with open(os.path.join(ASSETS, k + ".json")) as f:
                self.length[k] = json.load(f)["length"]
        self.volume()

    @staticmethod
    def find(words):
        home = os.path.expanduser("~")
        for d in (HERE, ASSETS, os.path.dirname(HERE), os.path.join(home, "Downloads"), os.path.join(home, "Music")):
            try:
                names = sorted(os.listdir(d))
            except OSError:
                continue
            for n in names:
                if n.lower().endswith((".mp3", ".ogg", ".wav")) and all(w in n.lower() for w in words):
                    return os.path.join(d, n)
        return None

    def volume(self):
        if self.on:
            pygame.mixer.music.set_volume(self.o["music"] / 10)
            for k, s in self.fx.items():
                s.set_volume(self.o["sfx"] / 10 * (0.35 if k in ("talk", "move") else 0.6))

    def play(self, name):
        if name in self.fx:
            self.fx[name].play()

    def load(self, key):
        """Song file and beat map for a level, or the built-in tune."""
        path = self.found.get(key) if self.o["songs"] else None
        if path:
            try:
                if self.on:
                    pygame.mixer.music.load(path)
                with open(os.path.join(ASSETS, key + ".json")) as f:
                    return json.load(f), SONGS[key][1]
            except (pygame.error, OSError) as e:
                print("Could not open", path, e)
        if self.on:
            pygame.mixer.music.load(os.path.join(ASSETS, "battle.ogg"))
        with open(os.path.join(ASSETS, "battle.json")) as f:
            return json.load(f), "ROOFTOP WALTZ OF ARROWS"

    def menu(self):
        if self.on and self.playing != "menu":
            pygame.mixer.music.load(os.path.join(ASSETS, "menu.ogg"))
            pygame.mixer.music.set_volume(self.o["music"] / 10)
            pygame.mixer.music.play(-1)
        self.playing = "menu"

    # The song itself is the clock, smoothed so arrows glide.
    def start(self, lead, loop):
        self.playing, self.loop, self.begun = "song", loop, False
        self.t0, self.last, self.held = time.perf_counter() + lead, -1, None

    def now(self):
        if self.held is not None:
            return self.held
        t = time.perf_counter() - self.t0
        if t >= 0 and not self.begun:
            self.begun = True
            if self.on:
                pygame.mixer.music.set_volume(self.o["music"] / 10)
                pygame.mixer.music.play(-1 if self.loop else 0)
                self.t0 = time.perf_counter()
                t = 0.0
        if self.on and self.begun:
            p = pygame.mixer.music.get_pos() / 1000
            if p > 0 and p != self.last:
                self.last = p
                err = p - t
                self.t0 -= err if abs(err) > 0.12 else err * 0.05
                t = time.perf_counter() - self.t0
        return t

    def pause(self, on):
        if on:
            self.held = self.now()
            if self.on:
                pygame.mixer.music.pause()
        else:
            self.t0 = time.perf_counter() - self.held
            self.held = None
            if self.on:
                pygame.mixer.music.unpause()

    def fade(self, ms=900):
        self.playing = None
        if self.on:
            pygame.mixer.music.fadeout(ms)


# ================================================================== INPUT ===
KEYS = {pygame.K_UP: UP, pygame.K_w: UP, pygame.K_DOWN: DOWN, pygame.K_s: DOWN,
        pygame.K_LEFT: LEFT, pygame.K_a: LEFT, pygame.K_RIGHT: RIGHT, pygame.K_d: RIGHT}
WASD = (pygame.K_w, pygame.K_a, pygame.K_s, pygame.K_d)
OK = (pygame.K_z, pygame.K_RETURN, pygame.K_SPACE)
BACK = (pygame.K_x, pygame.K_ESCAPE)
CODE_KEYS = {pygame.K_a: "a", pygame.K_d: "d", pygame.K_m: "m", pygame.K_i: "i", pygame.K_n: "n"}


class Shield:
    """Newest key wins. Two keys make a corner, which only blocks curved arrows."""

    def __init__(self):
        self.face, self.held, self.ang, self.keep, self.pressed = UP, [], ang8(UP), -9, -9
        self.corner_next = False

    def down(self, d, now):
        if d in self.held:
            self.held.remove(d)
        self.held.append(d)
        self.pressed, self.keep = now, -9

    def up(self, d, now):
        if d in self.held:
            self.held.remove(d)
            if self.corner_next and self.face % 2 and len(self.held) == 1:
                self.keep = now + 0.09       # letting go of two keys is never perfectly even

    def update(self, now, dt, corner_next=False):
        self.corner_next = corner_next
        if self.held and (now >= self.keep or not corner_next):
            new = self.held[-1]
            for o in reversed(self.held[:-1]):
                if (o - new) % 4 == 2:
                    new = (new + 1) % 8 if (o - new) % 8 == 2 else (new - 1) % 8
                    break
            self.face = new
        diff = (ang8(self.face) - self.ang + math.pi) % (2 * math.pi) - math.pi
        self.ang += diff * min(1, dt * 38)


class Side:
    """One lantern: a solo player, or half of a duet."""

    def __init__(self, cx, hp, arrows):
        self.cx, self.hp, self.hp_show, self.shield = cx, hp, hp, Shield()
        self.queue = sorted(arrows, key=lambda a: a.t - a.travel)      # in the order they are fired
        self.total, self.live, self.dead = len(arrows), [], False
        self.score = self.combo = self.maxcombo = self.perfect = self.good = self.miss = 0
        self.hurt = self.flash = 0.0

    def accuracy(self):
        n = self.perfect + self.good + self.miss
        return 100 * (self.perfect + self.good) / n if n else 0


# =================================================================== GAME ===
class Game:
    def __init__(self):
        global ART
        pygame.mixer.pre_init(44100, -16, 2, 512)
        pygame.init()
        pygame.display.set_caption("STRONTYTHM")
        flags = pygame.SCALED | pygame.RESIZABLE
        try:
            self.scr = pygame.display.set_mode((W, H), flags, vsync=1)
        except pygame.error:
            self.scr = pygame.display.set_mode((W, H), flags)
        self.view = pygame.Surface((W, H))
        self.opts = {"music": 7, "sfx": 7, "offset": 0, "songs": True, "shake": True, "tutor": False, "hp": BASE_HP, "mode": "normal"}
        self.best, self.old_best, self.level = {}, {}, 1
        self.load_save()
        ART = Art()
        self.snd = Sound(self.opts)
        self.t, self.shake, self.wipe, self.page = 0.0, 0.0, 0.0, 0
        self.tutorial, self.after, self.code = False, None, ""
        self.parts, self.rings, self.pops = [], [], []
        self.leaves = [[random.uniform(0, W), random.uniform(0, 250), random.uniform(20, 60), random.uniform(0, 6)] for _ in range(26)]
        self.go("title")

    def load_save(self):
        """Read the save, falling back to its backup, then to the old location."""
        for path in (SAVE, SAVE + ".bak", OLD_SAVE):
            try:
                with open(path, encoding="utf-8") as f:
                    data = json.load(f)
                opts = {k: v for k, v in data.get("opts", {}).items() if k in self.opts and type(v) is type(self.opts[k])}
                best = {k: [int(v[0]), str(v[1])] for k, v in data.get("best", {}).items()}
                level = max(1, min(MAX_LEVEL, int(data.get("level", 1))))
            except (OSError, ValueError, TypeError, AttributeError, IndexError, KeyError):
                continue
            if opts.get("hp") not in HP_CHOICES:
                opts["hp"] = BASE_HP
            if opts.get("mode") not in MODES:
                opts["mode"] = "normal"
            self.old_best = data.get("old_best", {})
            if data.get("version", 1) < 2:     # the first ten levels were different songs and lengths
                self.old_best, best, level = best, {}, 1
            self.opts.update(opts)
            self.best, self.level = best, level
            if path != SAVE:
                self.save()
            return

    def save(self):
        """Autosave. Written to a spare file first, so a crash cannot ruin it."""
        try:
            os.makedirs(os.path.dirname(SAVE), exist_ok=True)
            with open(SAVE + ".tmp", "w", encoding="utf-8") as f:
                json.dump({"version": 2, "opts": self.opts, "best": self.best, "level": self.level,
                           "old_best": self.old_best}, f)
            if os.path.exists(SAVE):
                os.replace(SAVE, SAVE + ".bak")
            os.replace(SAVE + ".tmp", SAVE)
        except OSError as e:
            print("Could not save:", e)

    def go(self, state):
        self.state, self.sel, self.st, self.typed = state, 0, 0.0, 0
        self.wipe, self.page = 1.0, 0
        if state in ("title", "levels", "help", "options", "admin"):
            self.snd.menu()
        if state == "levels":
            self.sel = self.level - 1

    # ------------------------------------------------------------- effects
    def burst(self, x, y, col, n=10, speed=90, ang=None):
        for _ in range(n):
            a = random.uniform(0, 6.28) if ang is None else ang + random.uniform(-0.8, 0.8)
            v = random.uniform(0.3, 1) * speed
            self.parts.append([x, y, math.cos(a) * v, math.sin(a) * v, random.uniform(0.2, 0.5), col])

    def pop(self, msg, y, col, life=0.5, x=CX):
        """Show a hit message, replacing the last one in the same place."""
        self.pops = [p for p in self.pops if (p[1], p[2]) != (x, y)] + [[msg, x, y, col, life]]

    def effects(self, dt):
        for p in self.parts:
            p[0] += p[2] * dt
            p[1] += p[3] * dt
            p[2] *= 0.95
            p[3] = p[3] * 0.95 + 60 * dt
            p[4] -= dt
        self.parts = [p for p in self.parts if p[4] > 0][-300:]
        for r in self.rings:
            r[2] += dt * 95
            r[3] -= dt * 3.2
        self.rings = [r for r in self.rings if r[3] > 0]
        for p in self.pops:
            p[4] -= dt
        self.pops = [p for p in self.pops if p[4] > 0]
        self.shake = max(0, self.shake - dt * 14)
        for l in self.leaves:
            l[0] += l[2] * dt
            l[1] += math.sin(self.t * 1.5 + l[3]) * 12 * dt + 4 * dt
            if l[0] > W + 4 or l[1] > 255:
                l[0], l[1] = random.uniform(-60, -4), random.uniform(0, 230)

    def draw_effects(self, s):
        for x, y, r, life in self.rings:
            pygame.draw.circle(s, mix(INK, TEAL, life), (int(x), int(y)), int(r), 1)
        for p in self.parts:
            k = 2 if p[4] > 0.2 else 1
            s.fill(p[5], (int(p[0]), int(p[1]), k, k))
        for msg, x, y, col, life in self.pops:
            text(s, msg, x, y - (0.5 - life) * 22, col, 1, "c")

    def backdrop(self, s, idx):
        s.blit(ART.bg(idx), (0, 0))
        for x, y, v, ph in self.leaves:
            s.fill(mix(SKIES[idx][2], INK, 0.3), (int(x), int(y), 2 if math.sin(self.t * 3 + ph) > 0 else 1, 1))

    # -------------------------------------------------------------- events
    def event(self, e):
        if e.type == pygame.KEYUP and e.key in KEYS and self.state == "play":
            p, d = self.turner(e.key)
            p.shield.up(d, self.now())
            return
        if e.type != pygame.KEYDOWN:
            return
        k = e.key
        if k == pygame.K_f:
            pygame.display.toggle_fullscreen()
            return
        getattr(self, "key_" + self.state)(k)

    def turner(self, k):
        """Which player a key belongs to, and which way it turns them."""
        d = KEYS[k]
        if self.mode == "mirror" and d in (LEFT, RIGHT):
            d = (d + 4) % 8
        return self.sides[1 if len(self.sides) == 2 and k not in WASD else 0], d

    def cycle_mode(self, step=1):
        self.opts["mode"] = MODES[(MODES.index(self.opts["mode"]) + step) % len(MODES)]
        self.typed = self.st
        self.save()
        self.snd.play("flip")

    def pick(self, k, n, step=1):
        """Move a menu cursor; returns True on confirm."""
        d = KEYS.get(k)
        if d in (UP, DOWN):
            self.sel = (self.sel + (step if d == DOWN else -step)) % n
            self.typed = self.st
            self.snd.play("move")
        if k in OK:
            self.snd.play("ok")
            return True
        return False

    def back(self, k, to="title"):
        if k in BACK:
            self.snd.play("back")
            self.go(to)
            return True

    def key_title(self, k):
        self.code = (self.code + CODE_KEYS.get(k, " "))[-5:]
        if self.code == "admin":           # typed on the title screen
            self.code = ""
            self.snd.play("heal")
            self.go("admin")
            self.sel = HP_CHOICES.index(self.opts["hp"])
            return
        if self.sel == 1 and KEYS.get(k) in (LEFT, RIGHT):
            self.cycle_mode(1 if KEYS[k] == RIGHT else -1)
            return
        if self.pick(k, 7):
            if self.sel == 6:
                pygame.event.post(pygame.event.Event(pygame.QUIT))
            elif self.sel == 0:
                self.begin(self.level)
            elif self.sel == 1:
                self.cycle_mode()
            elif self.sel == 2:
                self.start_tutorial()
            else:
                self.go(("levels", "help", "options")[self.sel - 3])

    def key_levels(self, k):
        if self.back(k):
            return
        d = KEYS.get(k)
        if d in (LEFT, RIGHT, UP, DOWN):
            self.sel = (self.sel + {LEFT: -1, RIGHT: 1, UP: -10, DOWN: 10}[d]) % MAX_LEVEL
            self.snd.play("move")
        elif k in OK:
            self.snd.play("ok")
            self.begin(self.sel + 1)
        elif k == pygame.K_TAB:
            self.cycle_mode()

    def key_help(self, k):
        if KEYS.get(k) in (LEFT, RIGHT):
            self.sel = 1 - self.sel
            self.snd.play("move")
        elif k in OK or k in BACK:
            self.snd.play("back")
            self.go("title")

    def key_admin(self, k):
        if self.back(k):
            return
        d = KEYS.get(k)
        if d is not None:
            self.sel = (self.sel + {LEFT: -1, RIGHT: 1, UP: -4, DOWN: 4}[d]) % len(HP_CHOICES)
            self.snd.play("move")
        elif k in OK:
            self.snd.play("ok")
            self.go("title")
            return
        self.opts["hp"] = HP_CHOICES[self.sel]
        self.save()

    def key_options(self, k):
        if self.back(k):
            self.save()
            return
        d, o = KEYS.get(k), self.opts
        hit = self.pick(k, 6)
        step = 1 if d == RIGHT or hit else -1 if d == LEFT else 0
        if not step:
            return
        name = ("music", "sfx", "offset", "songs", "shake", None)[self.sel]
        if name in ("music", "sfx"):
            o[name] = max(0, min(10, o[name] + step))
        elif name == "offset":
            o[name] = max(-200, min(200, o[name] + step * 10))
        elif name:
            o[name] = not o[name]
        elif hit:
            self.save()
            self.go("title")
            return
        self.snd.volume()
        self.save()
        if not hit:
            self.snd.play("move")

    def begin(self, level):
        self.level = level
        self.save()
        if not self.opts["tutor"]:         # first time: learn the arrows, then play
            self.start_tutorial(level)
            return
        self.snd.fade(400)
        self.go("talk")

    def talk_text(self):
        """Page 0 is the briefing, page 1 is what they say."""
        return FOES[self.level][2 + self.page]

    def key_talk(self, k):
        if k in BACK:
            self.go("levels")
        elif k in OK:
            if self.st * 40 < len(self.talk_text()):
                self.st = 99.0
            elif self.page == 0:
                self.page, self.st, self.typed = 1, 0.0, 0
                self.snd.play("move")
            else:
                self.start_level()

    # ------------------------------------------------------------ tutorial
    def start_tutorial(self, after=None):
        """The real battle, but slow, with an endless flame and one lesson at a time."""
        self.go("play")
        self.tutorial, self.after = True, after
        self.song, self.song_name = {"bpm": 84.0, "offset": 0.0, "length": 9999}, ""
        if self.snd.on:
            pygame.mixer.music.load(os.path.join(ASSETS, "menu.ogg"))
        self.d = dict(difficulty(1), damage=0, travel=2.3, curve_side=0.5)
        self.end = 1e9
        self.round = self.rounds = 1
        self.reset_run()
        self.lesson, self.count, self.shown, self.tip, self.rest = 0, 0, 0, "", 0.0
        self.next_t = 0.0
        self.snd.start(1.0, True)

    def leave_tutorial(self):
        self.opts["tutor"] = True
        self.save()
        self.tutorial = False
        if self.after:
            self.begin(self.after)
        else:
            self.go("title")

    def teach(self, dt, now):
        """Feed arrows on the beat until the lesson's goal is reached."""
        p = self.sides[0]
        if self.rest > 0:
            self.rest -= dt
            if self.rest <= 0:
                self.next_lesson()
            return
        _, _, kinds, goal, beats = LESSONS[self.lesson]
        beat = 60 / self.song["bpm"]
        if self.count >= goal:
            p.live, p.queue, self.rest = [], [], 1.8
            self.snd.play("win")
            self.burst(CX, CY, AMBER, 30, 130)
            return
        if len(p.queue) < 2:
            kind = kinds[0] if len(kinds) == 1 else random.choice(kinds)
            side = (LEFT, UP, RIGHT, DOWN)[self.shown % 4] if self.shown < 4 else random.choice((LEFT, UP, RIGHT, DOWN))
            a = make_arrow(self.next_t, kind, side, self.d, beat, random)
            late = now + a.travel + 0.1 - a.t
            if late > 0:                   # not enough time to fly in: wait for a later beat
                self.next_t += math.ceil(late / beat) * beat
                a.t = self.next_t
            p.queue.append(a)
            self.shown += 1
            self.next_t += beat * beats

    def next_lesson(self):
        p = self.sides[0]
        p.live, p.queue, self.rest = [], [], 0.0
        self.lesson, self.count, self.shown, self.tip = self.lesson + 1, 0, 0, ""
        if self.lesson >= len(LESSONS):
            self.leave_tutorial()

    def start_level(self):
        if self.tutorial:
            self.start_tutorial(self.after)
            return
        self.go("play")
        self.song, self.song_name = self.snd.load(song_key(self.level))
        self.d = difficulty(self.level)
        loop = self.song["length"] > 999
        self.end = (BUILT_IN_LENGTH if loop else self.song["length"]) - 1
        self.round, self.rounds = 1, 2 if self.level in BOSSES else 1
        self.reset_run()
        self.snd.start(1.2, loop)

    def reset_run(self):
        hp = BASE_HP if self.tutorial else self.opts["hp"]
        self.mode = "normal" if self.tutorial else self.opts["mode"]
        self.endless = self.tutorial or hp == 0
        self.admin = not self.tutorial and hp != BASE_HP
        self.maxhp = hp or BASE_HP
        spots = (120, 360) if self.mode == "duet" else (CX,)
        # the same chart for both players, so a duet is fair
        self.sides = [Side(x, self.maxhp, [] if self.tutorial else build_chart(self.level, self.song)) for x in spots]
        self.beat = self.aim = self.aim_to = self.over_in = 0.0
        self.ending = False
        self.parts, self.rings, self.pops = [], [], []

    def key_play(self, k):
        if k in KEYS:
            p, d = self.turner(k)
            p.shield.down(d, self.now())
        elif k in BACK:
            self.snd.pause(True)
            self.state, self.sel = "pause", 0

    def pause_items(self):
        return ("RESUME", "RESTART", "NEXT LESSON", "SKIP TUTORIAL") if self.tutorial else ("RESUME", "RESTART", "LEVELS")

    def key_pause(self, k):
        hit = self.pick(k, len(self.pause_items()))
        if k in BACK or (hit and self.sel in (0, 2) and (self.sel == 0 or self.tutorial)):
            skip = hit and self.sel == 2
            self.state = "play"
            for p in self.sides:
                p.shield.held = []
            self.snd.pause(False)
            if skip:
                self.next_lesson()
        elif hit and self.sel == 1:
            self.start_level()
        elif hit and self.tutorial:
            self.leave_tutorial()
        elif hit:
            self.go("levels")

    def key_over(self, k):
        if self.st > 0.8 and self.pick(k, 2):
            if self.sel == 0:
                self.start_level()
            else:
                self.go("levels")
        elif self.st > 0.8 and k in BACK:
            self.go("levels")

    def key_result(self, k):
        if self.st > 0.8:
            n = 3 if self.level < MAX_LEVEL else 2
            if self.pick(k, n):
                if n == 3 and self.sel == 0:
                    self.begin(self.level + 1)
                elif self.sel == n - 2:
                    self.start_level()
                else:
                    self.go("levels")
            elif k in BACK:
                self.go("levels")

    # ---------------------------------------------------------- the battle
    def now(self):
        return self.snd.now() - self.opts["offset"] / 1000

    EARLY, LATE = 0.06, 0.09

    def update_play(self, dt):
        now = self.now()
        if self.tutorial:
            self.teach(dt, now)
            if not self.tutorial:
                return
        for p in self.sides:
            self.update_side(p, dt, now)
        beat = 60 / self.song["bpm"]
        self.beat = max(0, 1 - ((now - self.song["offset"]) % beat) / beat * 2.2) if now > 0 else 0
        diff = (self.aim_to - self.aim + math.pi) % (2 * math.pi) - math.pi
        self.aim += diff * min(1, dt * 12)
        if any(p.dead for p in self.sides):
            if self.mode != "duet":
                self.snd.fade(300)
                self.go("over")
                return
            if self.over_in <= 0:          # let the other player see it happen
                self.over_in = 1.6
                self.snd.fade(1300)
            self.over_in -= dt
            if self.over_in <= 0:
                self.finish_duet()
        elif now > self.end - 1.4 and not self.ending:
            self.ending = True
            self.snd.fade(1300)
        elif now > self.end and not any(p.live or p.queue for p in self.sides):
            if self.round < self.rounds:
                self.second_round()
            elif self.mode == "duet":
                self.finish_duet()
            else:
                self.finish()

    ROUND_LEAD = 5.0

    def second_round(self):
        """The boss gets back up: the song again from the top, but harder."""
        self.round, self.ending = 2, False
        for p in self.sides:
            chart = build_chart(self.level, self.song, BOSSES[self.level])
            p.queue = sorted(chart, key=lambda a: a.t - a.travel)
            p.total += len(chart)
            if not self.endless:
                p.hp = min(self.maxhp, p.hp + self.maxhp // 2)     # a breath before the storm
        self.song, self.song_name = self.snd.load(song_key(self.level))
        self.snd.start(self.ROUND_LEAD, self.song["length"] > 999)
        self.snd.play("dead")
        self.snd.play("heal")
        self.shake = 6.0 if self.opts["shake"] else 0
        x, y = (240, 44) if len(self.sides) == 2 else (62, 128)
        self.burst(x, y, AMBER, 60, 200)
        self.wipe = 1.0

    def update_side(self, p, dt, now):
        p.hurt, p.flash = max(0, p.hurt - dt), max(0, p.flash - dt * 6)
        p.hp_show += (p.hp - p.hp_show) * min(1, dt * 9)
        if p.dead or self.over_in > 0:
            return
        fired = False
        while p.queue and p.queue[0].t - p.queue[0].travel <= now:
            a = p.queue.pop(0)
            p.live.append(a)
            self.aim_to, fired = ang8(a.start), True
        if fired:                          # fast arrows can overtake, so sort by landing time
            p.live.sort(key=lambda a: a.t)
        nxt = p.live[0] if p.live else None
        p.shield.update(now, dt, nxt is not None and nxt.need % 2 == 1)
        face = p.shield.face
        for a in p.live:
            if a.state == "hold":          # a green tail: keep the shield there
                if face != a.need:
                    a.slip += dt
                if a.slip > 0.22:
                    self.struck(p, a)
                elif now >= a.t + a.hold:
                    self.blocked(p, a)
                continue
            if now < a.t - self.EARLY:
                break
            # Exact match only: a corner never covers the two sides next to it.
            if face == a.need and (a is nxt or now >= a.t):
                a.ok = True
            if now >= a.t and a.ok:
                a.sharp = abs(p.shield.pressed - a.t) < 0.08
                if a.hold:
                    a.state = "hold"
                    self.snd.play("block")
                else:
                    self.blocked(p, a)
            elif now > a.t + self.LATE:
                self.struck(p, a)
        p.live = [a for a in p.live if a.state != "done"]
        if p.hp <= 0:
            p.dead, p.live, p.queue = True, [], []
            self.snd.play("dead")
            self.burst(p.cx, CY, AMBER, 40, 140)

    def blocked(self, p, a):
        a.state = "done"
        p.combo += 1
        p.maxcombo = max(p.maxcombo, p.combo)
        mult = min(4, 1 + p.combo // 25)
        p.score += (100 if a.sharp else 60) * mult * (2 if a.kind in RARE else 1)
        x, y = a.pos(a.t, p.cx)
        if a.sharp:
            p.perfect += 1
            self.pop("PERFECT", CY - 48, AMBER, 0.5, p.cx)
            self.rings.append([p.cx, CY, R_SHIELD, 1.0])
        else:
            p.good += 1
            self.pop("GOOD", CY - 48, CREAM, 0.4, p.cx)
        self.snd.play("perfect" if a.sharp else "block")
        self.burst(x, y, A_COL[a.kind][1 if a.kind == "black" else 0], 12 if a.sharp else 7, 100, ang8(a.dir))
        p.flash = 1.0
        if self.tutorial:
            self.count, self.tip = self.count + 1, "GREAT! RIGHT ON THE BEAT." if a.sharp else "BLOCKED!"
        heal = (4 if a.kind == "gold" else 0) + (2 if p.combo % 20 == 0 else 0)
        if heal and (p.hp < self.maxhp or a.kind == "gold"):
            p.hp = min(self.maxhp, p.hp + heal)
            self.snd.play("heal")
            self.pop("+%d FLAME" % heal, CY + 40, TEAL, 0.7, p.cx)

    def struck(self, p, a):
        a.state = "done"
        if a.kind == "gold":               # a missed gift, not a hit
            self.pop("TOO QUICK", CY - 48, DIM, 0.5, p.cx)
            if self.tutorial:
                self.tip = OOPS["gold"]
            return
        p.miss += 1
        p.combo = 0
        if not self.endless:
            p.hp = max(0, p.hp - self.d["damage"])
        p.hurt = 0.35
        self.shake = 4.0 if self.opts["shake"] else 0
        self.snd.play("hurt")
        self.burst(p.cx, CY, EMBER, 16, 120)
        self.pop("MISS", CY - 48, (255, 90, 90), 0.5, p.cx)
        if self.tutorial:
            if a.kind == "curved" and a.need % 2 == 0:
                self.tip = "OOPS! THAT ONE ENDED ON A STRAIGHT SIDE."
            elif a.kind != "curved" and p.shield.face % 2:
                self.tip = "OOPS! CORNERS ONLY BLOCK CURVED ARROWS."
            else:
                self.tip = OOPS[a.kind]

    def best_key(self, n):
        return ("M" if self.opts["mode"] == "mirror" else "") + str(n)

    def finish(self):
        p = self.sides[0]
        acc = p.accuracy()
        sharp = p.perfect / max(1, p.total)
        self.rank = "S" if acc >= 99.5 and sharp > 0.5 else "A" if acc >= 97 else "B" if acc >= 90 else "C" if acc >= 80 else "D"
        old = self.best.get(self.best_key(self.level))
        self.record = not self.admin and (not old or p.score > old[0])
        if self.record:
            self.best[self.best_key(self.level)] = [p.score, self.rank]
        self.save()
        self.go("result")
        self.snd.play("win")

    def finish_duet(self):
        """Last flame standing wins; then more HP; then the higher score."""
        a, b = self.sides
        if a.dead != b.dead:
            self.winner, self.why = (1 if a.dead else 0), "THE OTHER LIGHT WENT OUT"
        elif a.hp != b.hp:
            self.winner, self.why = (0 if a.hp > b.hp else 1), "MORE FLAME LEFT AT THE END"
        elif a.score != b.score:
            self.winner, self.why = (0 if a.score > b.score else 1), "SAME FLAME, HIGHER SCORE"
        else:
            self.winner, self.why = None, "EXACTLY EVEN. HOW?!"
        self.go("duel")
        self.snd.play("win")

    def key_duel(self, k):
        if self.st > 0.8:
            if self.pick(k, 2):
                if self.sel == 0:
                    self.start_level()
                else:
                    self.go("levels")
            elif k in BACK:
                self.go("levels")

    # -------------------------------------------------------------- update
    def update(self, dt):
        self.t += dt
        self.st += dt
        self.wipe = max(0, self.wipe - dt * 3.5)
        if self.state == "pause":
            return
        self.effects(dt)
        if self.state == "play":
            self.update_play(dt)
        elif self.state == "talk":
            n = int(self.st * 40)
            if self.page == 1 and n > self.typed and n <= len(self.talk_text()):
                self.typed = n + 1
                self.snd.play("talk")

    # ---------------------------------------------------------------- draw
    def draw(self):
        s = self.view
        getattr(self, "draw_" + self.state)(s)
        if self.wipe > 0:                  # shutters open on every new screen
            for i in range(0, H, 18):
                s.fill(INK, (0, i, W, int(18 * self.wipe)))
        ox = oy = 0
        if self.shake > 0:
            ox, oy = random.randint(-1, 1) * int(self.shake + 0.9) // 2, random.randint(-1, 1) * int(self.shake + 0.9) // 2
        self.scr.fill(INK)
        self.scr.blit(s, (ox, oy))
        pygame.display.flip()

    def logo(self, s, x, y):
        word = "STRONTYTHM"
        for i, ch in enumerate(word):
            yy = y + round(math.sin(self.t * 2 + i * 0.6) * 1.6)
            px = x - text_w(word, 5) // 2 + i * 30
            text(s, ch, px + 3, yy + 3, COPPER_D, 5, "l", False)
            text(s, ch, px, yy, AMBER if i < 5 else TEAL, 5, "l", False)
            for r in range(5):             # dithered shine on the lower half
                bits = FONT[ch][r + 2] if r + 2 < 7 else 0
                for c in range(5):
                    if bits >> (4 - c) & 1 and r >= 2:
                        s.fill(EMBER if i < 5 else TEAL_D, (px + c * 5, yy + (r + 2) * 5 + (0 if r > 2 else 3), 5, 5 if r > 2 else 2))

    def cursor(self, s, x, y):
        s.blit(ART.flame[int(self.t * 6) % 2], (x + round(math.sin(self.t * 6)), y - 3))

    def draw_title(self, s):
        self.backdrop(s, 0)
        draw_vane(s, 74, 122, self.t, 0, self.t * 0.6)
        self.logo(s, 218, 26)
        text(s, "KEEP THE LITTLE LIGHT LIT", 240, 74, CREAM, 1, "c")
        panel(s, 168, 94, 144, 98)
        for i, item in enumerate(("PLAY", "MODE", "TUTORIAL", "LEVELS", "HOW TO PLAY", "OPTIONS", "QUIT")):
            on = i == self.sel
            label = "PLAY LEVEL %d" % self.level if i == 0 else "MODE: < %s >" % self.opts["mode"] if i == 1 else item
            text(s, label, 200, 102 + i * 12, AMBER if on else CREAM)
            if on:
                self.cursor(s, 183, 102 + i * 12)
        draw_hero(s, 384, 206, self.t)
        draw_shield(s, 384, 206, self.t * 0.9)
        panel(s, 96, 204, 236, 38)
        note = ("THE WIND IS PICKING UP. READY?", MODE_INFO[self.opts["mode"]], "PRACTISE EVERY ARROW. YOUR FLAME CANNOT GO OUT.",
                "TWENTY FOES, EACH ONE A WHOLE SONG. TWO BOSSES.",
                "NINE KINDS OF ARROW. ONE SMALL SHIELD.", "SOUND, TIMING AND SCREEN SHAKE.",
                "THE LANTERN WILL BE HERE WHEN YOU RETURN.")[self.sel]
        shown = note[:int((self.st - self.typed) * 40)]
        for i, ln in enumerate(wrap(shown, 36) if shown else []):
            text(s, ln, 107, 214 + i * 11)
        text(s, "ARROWS/WASD  Z OK  X BACK  F FULLSCREEN", 240, 256, DIM, 1, "c")

    def draw_levels(self, s):
        n = self.sel + 1
        self.backdrop(s, self.sky_of(n))
        text(s, "CHOOSE A STORM", 240, 12, AMBER, 2, "c")
        for i in range(MAX_LEVEL):
            x, y, on = 41 + (i % 10) * 40, 46 + (i // 10) * 52, i == self.sel
            if i % 10 == 0:
                key = song_key(i + 1)
                ok = self.snd.found[key] and self.opts["songs"]
                text(s, SONGS[key][1] if ok else "BUILT-IN TUNE", x, y - 10, CREAM)
            yy = y - (2 if on else 0)
            panel(s, x, yy, 38, 36, AMBER if on else EMBER if i + 1 in BOSSES else DIM)
            text(s, str(i + 1), x + 19, yy + 8, AMBER if on else CREAM, 2 if i < 9 else 1, "c")
            b = self.best.get(self.best_key(i + 1))
            text(s, b[1] if b else "-", x + 19, yy + 25, TEAL if b else DIM, 1, "c")
        d, key = difficulty(n), song_key(n)
        panel(s, 41, 144, 398, 98)
        text(s, "%d. %s" % (n, NAMES[n]), 53, 153, AMBER)
        text(s, ("BOSS: " if n in BOSSES else "VS ") + FOES[n][0], 53, 166, EMBER if n in BOSSES else CREAM)
        ok = self.snd.found[key] and self.opts["songs"]
        secs = int(self.snd.length[key] if ok else BUILT_IN_LENGTH) * (2 if n in BOSSES else 1)
        text(s, "LENGTH %d:%02d  %s" % (*divmod(secs, 60), "SONG X2!" if n in BOSSES else "FULL SONG"), 53, 179)
        text(s, "SPEED", 53, 192)
        for i in range(MAX_LEVEL):
            s.fill(EMBER if i < n else (50, 44, 74), (89 + i * 6, 192, 5, 7))
        text(s, "MODE: %s" % self.opts["mode"], 53, 207, TEAL)
        b = self.best.get(self.best_key(n))
        text(s, "WASD VS ARROW KEYS" if self.opts["mode"] == "duet" else "BEST %d" % b[0] if b else "NOT CLEARED YET", 53, 221, CREAM if b else DIM)
        text(s, "ARROWS", 262, 155, DIM)
        for i, k in enumerate(MAIN):
            if n >= MAIN[k]:
                draw_arrow(s, 282 + i * 32, 178, 0, k)
        text(s, "SOMETIMES", 262, 197, DIM)
        for i, k in enumerate(RARE):
            if n >= RARE[k]:
                draw_arrow(s, 282 + i * 32, 220, 0, k, 1.0, k == "rainbow")
        text(s, "Z START   TAB CHANGE MODE   X BACK", 240, 254, DIM, 1, "c")

    def draw_help(self, s):
        if self.sel == 1:
            self.draw_help_rare(s)
            return
        self.backdrop(s, 1)
        text(s, "HOW TO PLAY", 240, 10, AMBER, 2, "c")
        text(s, "TURN THE SHIELD WITH ARROWS OR WASD. LAND IT ON THE BEAT!", 240, 30, CREAM, 1, "c")
        info = (("white", "WHITE", "FACE IT."), ("yellow", "YELLOW", "SWINGS ONE SIDE CLOCKWISE AS IT GETS CLOSE."),
                ("blue", "BLUE", "TURN YOUR BACK. SHIELD FACES AWAY."), ("curved", "CURVED", "SIDE OR CORNER? WATCH THE BEND. TWO KEYS MAKE A CORNER."))
        for i, (k, name, desc) in enumerate(info):
            x, y = 10 + (i % 2) * 232, 44 + (i // 2) * 100
            panel(s, x, y, 228, 94, A_COL[k][1])
            loop = 2.6
            t = (self.t + i * 0.5) % loop
            turn = int((self.t + i * 0.5) / loop)
            side = (LEFT, UP, RIGHT, DOWN)[turn % 4]
            a = Arrow(1.9, k, (side + 1) % 8 if k == "curved" and turn % 2 == 0 else side, 1.8)
            cx, cy = x + 52, y + 47
            f = max(0, min(1, (t - 1.35) / 0.18))
            diff = (ang8(a.need) - ang8(a.need + 3) + math.pi) % (2 * math.pi) - math.pi
            if a.need % 2 == 0:
                diff = math.pi / 2
            draw_hero(s, cx, cy, self.t)
            draw_shield(s, cx, cy, ang8(a.need) - diff * (1 - f), max(0, 1 - abs(t - 1.95) * 6), k == "blue")
            if 0.1 < t < 1.9:
                px, py = a.pos(t, cx, cy, 0.62 + 0.38 * max(0, 1 - (1.9 - t) * 1.2))
                px, py = max(x + 12, min(x + 94, px)), max(y + 10, min(y + 84, py))
                draw_arrow(s, px, py, a.heading(t, cx, cy), k, 0.8)
            text(s, name, x + 106, y + 14, A_COL[k][0])
            for j, ln in enumerate(wrap(desc, 19)):
                text(s, ln, x + 106, y + 30 + j * 11)
        text(s, "PRESS RIGHT AS IT LANDS = PERFECT.   > RARE ARROWS   X BACK", 240, 254, DIM, 1, "c")

    def draw_help_rare(self, s):
        self.backdrop(s, 1)
        text(s, "RARE ARROWS", 240, 10, AMBER, 2, "c")
        text(s, "THESE ONLY SHOW UP NOW AND THEN.", 240, 30, CREAM, 1, "c")
        info = (("green", "GREEN", "A LONG TAIL. KEEP THE SHIELD THERE UNTIL IT ENDS."),
                ("gold", "GOLD", "FAST! BLOCK IT TO HEAL 4. A MISS DOES NOT HURT."),
                ("black", "BLACK", "STOPS, WAITS, THEN RUSHES IN. FACE ITS SIDE."),
                ("spiral", "SPIRAL", "CIRCLES YOU FIRST. WATCH WHERE IT TURNS IN."),
                ("rainbow", "RAINBOW", "CHANGES COLOUR. FOLLOW THE RULE OF THE LAST ONE."))
        for i, (k, name, desc) in enumerate(info):
            y = 44 + i * 41
            col = A_COL[k][1] if k != "rainbow" else A_COL[("yellow", "blue", "curved")[int(self.t * 3) % 3]][0]
            panel(s, 20, y, 440, 37, col)
            look = ("yellow", "blue", "white")[int(self.t * 4) % 3] if k == "rainbow" else k
            if k == "green":
                s.fill(A_COL[k][1], (30, y + 16, 24, 5))
                s.fill(A_COL[k][0], (30, y + 18, 24, 1))
            draw_arrow(s, 66 + math.sin(self.t * 3 + i) * 2, y + 18, 0, look, 1.0, k == "rainbow")
            text(s, name, 88, y + 15, A_COL[k][1] if k == "black" else A_COL[k][0])
            for j, ln in enumerate(wrap(desc, 50)):
                text(s, ln, 146, y + 15 + j * 10)
        text(s, "< MAIN ARROWS   X BACK", 240, 256, DIM, 1, "c")

    def draw_options(self, s):
        self.backdrop(s, 2)
        text(s, "OPTIONS", 240, 22, AMBER, 2, "c")
        panel(s, 90, 48, 300, 128)
        o = self.opts
        rows = [("MUSIC", o["music"]), ("SOUNDS", o["sfx"]), ("TIMING", "%+d MS" % o["offset"]),
                ("SONGS", "YOUR MP3S" if o["songs"] else "BUILT-IN"), ("SCREEN SHAKE", "ON" if o["shake"] else "OFF"), ("BACK", "")]
        for i, (n, v) in enumerate(rows):
            y, on = 62 + i * 18, i == self.sel
            text(s, n, 124, y, AMBER if on else CREAM)
            if on:
                self.cursor(s, 105, y)
            if i < 2:
                for k in range(10):
                    s.fill((TEAL if on else TEAL_D) if k < v else (50, 44, 74), (250 + k * 11, y, 8, 7))
            else:
                text(s, v, 250, y, TEAL if on else CREAM)
        panel(s, 90, 186, 300, 50)
        if self.sel == 2:
            msg = "ARROWS LAND BEFORE THE BEAT? RAISE IT. AFTER THE BEAT? LOWER IT. BLUETOOTH NEEDS ABOUT +150."
        elif self.sel == 3:
            msg = "  ".join("%s: %s" % (SONGS[k][1], "FOUND." if v else "NOT FOUND.") for k, v in self.snd.found.items())
        else:
            msg = "LEFT AND RIGHT CHANGE A SETTING. EVERYTHING SAVES BY ITSELF."
        for i, ln in enumerate(wrap(msg, 45)):
            text(s, ln, 102, 197 + i * 11)

    def draw_admin(self, s):
        self.backdrop(s, 3)
        text(s, "ADMIN PANEL", 240, 22, EMBER, 2, "c")
        text(s, "STARTING FLAME (HP)", 240, 46, CREAM, 1, "c")
        for i, hp in enumerate(HP_CHOICES):
            x, y, on = 68 + (i % 4) * 88, 64 + (i // 4) * 50, i == self.sel
            panel(s, x, y, 80, 42, AMBER if on else DIM)
            col = AMBER if on else CREAM
            if hp:
                text(s, str(hp), x + 40, y + 14, col, 2, "c")
            else:
                text(s, "INFINITE", x + 40, y + 18, col, 1, "c")
            if on:
                self.cursor(s, x + 5, y + 17)
        panel(s, 68, 176, 344, 50)
        hp = HP_CHOICES[self.sel]
        msg = ("NORMAL GAME. BEST SCORES ARE SAVED." if hp == BASE_HP else
               "ADMIN RUN. BEST SCORES WILL NOT BE SAVED, SO YOUR REAL ONES STAY FAIR.")
        for i, ln in enumerate(wrap(msg, 52)):
            text(s, ln, 80, 188 + i * 12)
        text(s, "ARROWS CHOOSE   Z OR X DONE", 240, 246, DIM, 1, "c")

    @staticmethod
    def sky_of(n):
        return 0 if n <= 5 else 2 if n <= 10 else 1 if n <= 15 else 3

    def draw_talk(self, s):
        n, foe = self.level, FOES[self.level]
        self.backdrop(s, self.sky_of(n))
        draw_foe(s, n, 240, 104, self.t, 0, self.t * 0.8)
        text(s, "LEVEL %d - %s" % (n, NAMES[n]), 240, 12, DIM, 1, "c")
        text(s, foe[0], 240, 24, EMBER if n in BOSSES else AMBER, 2, "c")
        text(s, foe[1], 240, 42, CREAM, 1, "c")
        panel(s, 60, 186, 360, 66, EMBER if n in BOSSES else CREAM)
        msg, left = self.talk_text(), int(self.st * 40)
        text(s, "BRIEFING" if self.page == 0 else foe[0], 74, 196, TEAL if self.page == 0 else COPPER)
        done = left > len(msg)
        for i, ln in enumerate(wrap(msg, 54)):      # wrapped first, so words never jump
            text(s, ln[:max(0, left)], 74, 210 + i * 12, CREAM)
            left -= len(ln) + 1
        if done and self.t % 0.8 < 0.5:
            text(s, "Z", 402, 238, AMBER)

    def draw_play(self, s):
        now = self.now()
        sky = self.sky_of(self.level)
        self.backdrop(s, sky)
        duet = len(self.sides) == 2
        foe = 1 if self.tutorial else self.level
        if duet:
            draw_foe(s, foe, 240, 44, self.t, self.beat, self.aim, False, self.round)
        else:
            draw_foe(s, foe, 62, 128, self.t, self.beat, self.aim, True, self.round)
        for i, p in enumerate(self.sides):
            self.draw_side(s, p, now, sky)
        self.draw_effects(s)
        if self.tutorial:
            self.lesson_box(s)
            return
        if duet:
            self.duet_hud(s, now)
        else:
            self.hud(s, now)
        if self.mode == "mirror":
            text(s, "MIRROR: LEFT AND RIGHT SWAPPED", CX, 6, TEAL, 1, "c")
        if self.round == 2 and now < 0.4:
            title, line = ROUND_TWO[self.level]
            panel(s, 80, 86, 320, 84, EMBER)
            text(s, title, CX, 98, AMBER, 2, "c")
            for i, ln in enumerate(wrap(line, 48)):
                text(s, ln, CX, 122 + i * 12, CREAM, 1, "c")
            text(s, "ROUND 2: SAME SONG, HARDER.  +HALF FLAME", CX, 154, TEAL, 1, "c")
        elif now < 1.6 and self.round == 1:
            y = 104 if duet else 62
            if duet:
                panel(s, 110, 94, 260, 46)
            text(s, NAMES[self.level], CX, y, AMBER, 2, "c")
            text(s, "NOW PLAYING: " + self.song_name, CX, y + 21, CREAM, 1, "c")

    def draw_side(self, s, p, now, sky):
        """One arena: ring, lantern, shield and its arrows."""
        cx = p.cx
        # the ring: quiet enough that the arrows always win
        pygame.draw.circle(s, mix(INK, SKIES[sky][0], 0.1 if p.dead else 0.55), (cx, CY), SPAWN + 6)
        pygame.draw.circle(s, mix(SKIES[sky][1], INK, 0.35 - self.beat * 0.3), (cx, CY), SPAWN + 6, 1)
        for i in range(8):
            a = ang8(i)
            for r in range(36, SPAWN, 12 if i % 2 == 0 else 24):
                x, y = polar(cx, CY, a, r)
                s.fill(mix(SKIES[sky][1], INK, 0.25), (int(x), int(y), 2, 2) if i % 2 == 0 else (int(x), int(y), 1, 1))
        if p.dead:
            draw_hero(s, cx, CY, self.t, lit=False)
            text(s, "LIGHT OUT", cx, CY + 24, EMBER, 1, "c")
            return
        pygame.draw.circle(s, mix(SKIES[sky][1], CREAM, self.beat * 0.4), (cx, CY), R_SHIELD + 4 + int(self.beat * 3), 1)
        blue = any(a.look(now) == "blue" and a.t - now < 0.8 for a in p.live)
        draw_hero(s, cx, CY, self.t, p.hurt)
        if self.tutorial and p.live and self.t % 0.4 < 0.28 and not p.live[0].shifting(now):
            # dotted ghost of where the shield should go
            a = p.live[0]
            for i in range(-3, 4):
                x, y = polar(cx, CY, ang8(a.need) + i * 0.2, R_SHIELD + 7)
                c = A_COL[a.look(now)][1 if a.kind == "black" else 0]
                s.fill(c, (int(round(x)) - 1, int(round(y)) - 1, 2, 2))
        draw_shield(s, cx, CY, p.shield.ang, p.flash, blue)
        for a in reversed(p.live):
            kind = a.look(now)
            light, dark = A_COL[kind]
            if a.hold:                     # the green tail
                near = 0 if a.state == "hold" else max(0, (a.t - now) / a.travel)
                far = max(near, min(1, (a.t + a.hold - now) / a.travel))
                ends = [polar(cx, CY, ang8(a.dir), lerp(R_SHIELD + 3, SPAWN, u)) for u in (near, far)]
                ends = [(int(round(x)), int(round(y))) for x, y in ends]
                if far > near:
                    for c, w in ((INK, 9), (dark, 7), (light, 3 if a.state != "hold" else 5)):
                        pygame.draw.lines(s, c, False, ends, w)
                if a.state == "hold":
                    glow(s, ends[0][0], ends[0][1], 12, mix(INK, light, 0.5))
                    if a.slip > 0 and self.t % 0.1 < 0.05:
                        text(s, "HOLD!", cx, CY - 48, light, 1, "c")
                    continue
            x, y = a.pos(now, cx)
            if a.kind == "black" and a.rush < a.t - now < a.rush + a.wait:
                left = a.t - now - a.rush
                x += (int(self.t * 30) % 2) if left < a.wait * 0.6 else 0
                if left < 0.2:             # it flashes just before it rushes
                    glow(s, x, y, 14, mix(INK, CREAM, 0.5))
            for g in (3, 2, 1):            # ghost trail
                tx, ty = a.pos(now - g * 0.022, cx)
                s.fill(mix(INK, dark, 1 - g * 0.22), (int(tx) - 1, int(ty) - 1, 3, 3))
            if a is p.live[0] or a.kind == "gold":     # the next arrow to land glows
                glow(s, x, y, 11, mix(INK, dark, 0.45))
            draw_arrow(s, x, y, a.heading(now, cx), kind, 1.0, a.shifting(now))

    def progress(self, now):
        return (self.round - 1 + max(0, min(1, now / self.end))) / self.rounds

    def duet_hud(self, s, now):
        for i, p in enumerate(self.sides):
            x = 8 if i == 0 else 292
            text(s, ("P1 WASD", "P2 ARROWS")[i], 8 if i == 0 else 472, 6, P_COL[i], 1, "l" if i == 0 else "r")
            text(s, "%d" % p.score, 8 if i == 0 else 472, 18, CREAM, 1, "l" if i == 0 else "r")
            if p.combo > 4:
                text(s, "%d COMBO" % p.combo, 8 if i == 0 else 472, 30, TEAL, 1, "l" if i == 0 else "r")
            s.fill(INK, (x - 2, 257, 184, 11))
            s.fill((60, 30, 52), (x, 259, 180, 7))
            w = int(180 * p.hp_show / self.maxhp)
            s.fill(CREAM, (x if i == 0 else x + 180 - w, 259, w, 7))
            w = int(180 * p.hp / self.maxhp)
            s.fill(P_COL[i], (x if i == 0 else x + 180 - w, 259, w, 7))
            text(s, "ENDLESS" if self.endless else str(p.hp), 236 if i == 0 else 244, 246 if self.endless and i else 259, P_COL[i], 1, "r" if i == 0 else "l")
        s.fill((50, 44, 74), (200, 2, 80, 3))
        s.fill(TEAL, (200, 2, int(80 * self.progress(now)), 3))

    def lesson_box(self, s):
        name, advice, kinds, goal, _ = LESSONS[min(self.lesson, len(LESSONS) - 1)]
        col = A_COL[kinds[0]][0] if len(kinds) == 1 else AMBER
        panel(s, 364, 22, 112, 226, col)
        text(s, "LESSON %d/%d" % (min(self.lesson + 1, len(LESSONS)), len(LESSONS)), 374, 34, DIM)
        text(s, name, 374, 48, col)
        for i, ln in enumerate(wrap(advice, 16)):
            text(s, ln, 374, 64 + i * 11)
        for i in range(goal):
            s.fill(col if i < self.count else (50, 44, 74), (374 + (i % 6) * 15, 160 + i // 6 * 10, 11, 6))
        tip = "WELL DONE!" if self.rest > 0 else self.tip
        for i, ln in enumerate(wrap(tip, 16) if tip else []):
            text(s, ln, 374, 184 + i * 11, (255, 130, 120) if tip.startswith("OOPS") else TEAL)
        text(s, "ENDLESS FLAME", 374, 222, EMBER)
        text(s, "X: PAUSE/SKIP", 374, 234, DIM)
        if self.rest > 0:
            last = self.lesson == len(LESSONS) - 1
            text(s, "YOU ARE READY!" if last else "NICE!", CX, 66, AMBER, 2, "c")
        else:
            text(s, "DOTS SHOW WHERE THE SHIELD GOES", CX, 6, CREAM, 1, "c")

    def hud(self, s, now):
        p = self.sides[0]
        panel(s, 376, 84, 96, 104)
        text(s, "LEVEL" if self.rounds == 1 else "ROUND %d" % self.round, 386, 95, DIM)
        text(s, str(self.level), 462, 95, AMBER, 1, "r")
        text(s, "SCORE", 386, 111, DIM)
        text(s, "%d" % p.score, 462, 111, CREAM, 1, "r")
        text(s, "COMBO", 386, 127, DIM)
        text(s, str(p.combo), 462, 127, TEAL if p.combo >= 25 else CREAM, 1, "r")
        text(s, "BONUS", 386, 143, DIM)
        text(s, "X%d" % min(4, 1 + p.combo // 25), 462, 143, CREAM, 1, "r")
        text(s, "HIT", 386, 159, DIM)
        text(s, "%d%%" % p.accuracy() if p.perfect + p.good + p.miss else "-", 462, 159, CREAM, 1, "r")
        s.fill((50, 44, 74), (386, 175, 76, 3))
        s.fill(TEAL, (386, 175, int(76 * self.progress(now)), 3))
        panel(s, 376, 194, 96, 32)
        text(s, "FLAME", 386, 202, DIM)
        full = self.maxhp
        text(s, "ENDLESS" if self.endless else "%d/%d" % (p.hp, full), 462, 202,
             CREAM if p.hp > full * 0.3 else (255, 90, 90), 1, "r")
        if self.admin:
            text(s, "ADMIN RUN", 424, 232, EMBER, 1, "c")
        s.fill((60, 30, 52), (386, 213, 76, 5))
        s.fill(CREAM, (386, 213, int(76 * p.hp_show / full), 5))
        s.fill(EMBER, (386, 213, int(76 * p.hp / full), 5))
        s.fill(AMBER, (386, 213, int(76 * p.hp / full), 2))

    def menu_box(self, s, items, y):
        panel(s, 170, y, 140, 16 + 16 * len(items))
        for i, it in enumerate(items):
            text(s, it, 202, y + 12 + i * 16, AMBER if i == self.sel else CREAM)
            if i == self.sel:
                self.cursor(s, 184, y + 12 + i * 16)

    def draw_pause(self, s):
        self.draw_play(s)
        panel(s, 170, 70, 140, 30)
        text(s, "PAUSED", 240, 79, AMBER, 2, "c")
        self.menu_box(s, self.pause_items(), 104)

    def draw_over(self, s):
        s.fill(INK)
        self.draw_effects(s)
        draw_hero(s, CX, 92, self.t, lit=False)
        for i in range(5):                 # a thread of smoke
            yy = 86 - (self.t * 14 + i * 9) % 45
            s.fill((84, 80, 108), (int(CX + math.sin(yy * 0.2 + self.t) * 4), int(yy), 2, 2))
        text(s, "THE LIGHT WENT OUT", 240, 122, EMBER, 2, "c")
        text(s, "BUT AN EMBER REMEMBERS HOW TO BURN.", 240, 146, CREAM, 1, "c")
        text(s, "%d BLOCKED   BEST COMBO %d" % (self.sides[0].perfect + self.sides[0].good, self.sides[0].maxcombo), 240, 162, DIM, 1, "c")
        self.menu_box(s, ("TRY AGAIN", "LEVELS"), 184)

    def draw_result(self, s):
        self.backdrop(s, self.sky_of(self.level))
        text(s, "STORM WEATHERED!", 240, 18, AMBER, 2, "c")
        if self.mode == "mirror":
            text(s, "MIRROR MODE", 240, 36, TEAL, 1, "c")
        panel(s, 90, 44, 300, 116)
        rows = (("SCORE", self.sides[0].score), ("PERFECT", self.sides[0].perfect), ("GOOD", self.sides[0].good), ("MISSED", self.sides[0].miss),
                ("BEST COMBO", self.sides[0].maxcombo), ("BLOCKED", "%.1f%%" % self.sides[0].accuracy()))
        for i, (n, v) in enumerate(rows):
            if self.st > 0.15 * i:
                text(s, n, 106, 58 + i * 15, DIM)
                text(s, str(v), 262, 58 + i * 15, CREAM, 1, "r")
        if self.st > 1:
            col = {"S": AMBER, "A": TEAL, "B": CREAM}.get(self.rank, DIM)
            glow(s, 328, 92, 34, mix(INK, col, 0.4))
            text(s, self.rank, 330, 72, col, 6, "c")
            if self.record:
                text(s, "NEW BEST!", 328, 134, AMBER, 1, "c")
            elif self.admin:
                text(s, "ADMIN: NOT SAVED", 328, 134, EMBER, 1, "c")
        text(s, '%s: %s' % (FOES[self.level][0], FOES[self.level][4]), 240, 163, CREAM, 1, "c")
        items = ("NEXT LEVEL", "PLAY AGAIN", "LEVELS") if self.level < MAX_LEVEL else ("PLAY AGAIN", "LEVELS")
        self.menu_box(s, items, 172)
        draw_hero(s, 64, 214, self.t)
        draw_shield(s, 64, 214, self.t * 2)

    def draw_duel(self, s):
        self.backdrop(s, self.sky_of(self.level))
        w = self.winner
        text(s, "IT IS A DRAW!" if w is None else "PLAYER %d WINS!" % (w + 1), 240, 16, CREAM if w is None else P_COL[w], 3, "c")
        text(s, self.why, 240, 42, CREAM, 1, "c")
        for i, p in enumerate(self.sides):
            x = 40 + i * 206
            panel(s, x, 58, 194, 112, P_COL[i] if w in (i, None) else DIM)
            text(s, ("PLAYER 1 - WASD", "PLAYER 2 - ARROWS")[i], x + 14, 70, P_COL[i])
            rows = (("FLAME", "OUT" if p.dead else "ENDLESS" if self.endless else p.hp), ("SCORE", p.score), ("BLOCKED", "%.1f%%" % p.accuracy()),
                    ("PERFECT", p.perfect), ("BEST COMBO", p.maxcombo))
            for j, (n, v) in enumerate(rows):
                text(s, n, x + 14, 88 + j * 15, DIM)
                text(s, str(v), x + 180, 88 + j * 15, CREAM, 1, "r")
            draw_hero(s, 90 + i * 300, 214, self.t, lit=not p.dead)
            if w == i:
                draw_shield(s, 90 + i * 300, 214, self.t * 2, 0.4)
        self.menu_box(s, ("REMATCH", "LEVELS"), 182)

    def run(self):
        clock = pygame.time.Clock()
        while True:
            dt = min(0.05, clock.tick(120) / 1000)
            for e in pygame.event.get():
                if e.type == pygame.QUIT:
                    self.save()
                    pygame.quit()
                    return
                if e.type == pygame.WINDOWFOCUSLOST and self.state == "play":
                    self.key_play(pygame.K_ESCAPE)
                self.event(e)
            self.update(dt)
            self.draw()


if __name__ == "__main__":
    Game().run()
