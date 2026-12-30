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
MAX_LEVEL = 10             # levels shown in the menu
MIN_GAP = 0.1              # no two arrows ever land closer than this (seconds)
SONG_SWITCH = 5            # this level and up use the second song

SONGS = {                  # words to look for in the file name, beat map
    "hopes": (("hopes", "dreams"), "HOPES AND DREAMS"),
    "glamour": (("death", "glamo"), "DEATH BY GLAMOUR"),
}
LENGTHS = [32, 42, 54, 66, 78, 90, 102, 114, 125, 136]


def difficulty(n):
    special = 0 if n < 2 else min(0.15, 0.07 + 0.01 * n)
    return {
        "travel": max(0.35, 2.4 * 0.88 ** (n - 1)),        # seconds in flight
        "rate": min(9.0, 0.9 + 0.36 * (n - 1)),            # arrows per second
        "gap": max(MIN_GAP, 0.70 * 0.82 ** (n - 1)),       # usual closest pair
        "yellow": special,
        "blue": special if n >= 3 else 0,
        "curved": special if n >= 4 else 0,
        "curve_side": min(0.5, 0.25 + 0.05 * (n - 3)),     # curved ones ending on a straight side
        "doubles": 0 if n < 8 else min(0.5, 0.05 * (n - 7)),  # 0.1s pairs
        "damage": 2 + n // 5,
        "length": LENGTHS[min(n, len(LENGTHS)) - 1],
    }


BASE_HP = 20
HP_CHOICES = [20, 30, 50, 100, 200, 500, 999, 0]     # admin panel; 0 means infinite

# Directions are eighths of a turn, clockwise on screen, starting at right.
RIGHT, DOWN, LEFT, UP = 0, 2, 4, 6
NAMES = ["LEVEL", "LIGHT BREEZE", "SHIFTING AIR", "BACKDRAFT", "CROSSWIND", "SHOWTIME",
         "SQUALL", "GALE", "TEMPEST", "CYCLONE", "EYE OF THE STORM"]
TALK = ["", "OH. A LITTLE FLAME, ON MY ROOF? I ONLY POINT WHERE THE WIND GOES. HOLD STILL.",
        "STILL LIT? THEN MIND THE YELLOW ONES. THEY CHANGE THEIR MINDS. CLOCKWISE.",
        "BLUE ARROWS HATE BEING STARED AT. TURN YOUR BACK ON THEM.",
        "THE WIND DOES NOT ONLY BLOW FOUR WAYS. HOLD TWO KEYS FOR THE CORNERS.",
        "NEW SONG! I HAVE BEEN PRACTISING MY SPINS. DO TRY TO KEEP UP.",
        "YOU ARE QUITE BRIGHT, FOR SOMETHING SO SMALL. LET US GO FASTER.",
        "THE WHOLE TOWN IS WATCHING THE SKY TONIGHT.",
        "SOME ARROWS TRAVEL IN PAIRS NOW. BLINK AND YOU WILL MISS ONE.",
        "MY BOLTS ARE RATTLING. I HAVE NEVER SPUN LIKE THIS.",
        "EVERY WIND THERE IS, LITTLE EMBER. ALL OF THEM. AT ONCE."]

# Tutorial lessons: title, advice, arrow kinds, blocks needed, beats between arrows
LESSONS = [
    ("WHITE", "TURN THE SHIELD TO FACE THE ARROW. USE ARROW KEYS OR WASD.", ("white",), 5, 2),
    ("YELLOW", "IT SWINGS ONE SIDE CLOCKWISE UP CLOSE. LEFT TO UP, UP TO RIGHT, RIGHT TO DOWN, DOWN TO LEFT.", ("yellow",), 5, 2),
    ("BLUE", "TURN YOUR BACK! POINT THE SHIELD THE OPPOSITE WAY.", ("blue",), 5, 2),
    ("CURVED", "IT CURVES IN AND LANDS ON A SIDE OR A CORNER. WATCH THE BEND. CORNERS NEED TWO KEYS.", ("curved",), 6, 2),
    ("ALL MIXED", "NOW ALL OF THEM. THE GLOWING ARROW LANDS NEXT.", ("white", "yellow", "white", "blue", "curved"), 12, 1),
]
OOPS = {"white": "OOPS! FACE THE SIDE IT COMES FROM.", "yellow": "OOPS! GO ONE SIDE CLOCKWISE.",
        "blue": "OOPS! SHIELD GOES ON THE OTHER SIDE.", "curved": "OOPS! THAT WAS A CORNER. HOLD TWO KEYS."}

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
         "blue": ((88, 164, 255), (40, 74, 190)), "curved": ((240, 126, 226), (138, 52, 156))}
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


def draw_arrow(dst, x, y, ang, kind, k=1.0):
    light, dark = A_COL[kind]
    ca, sa = math.cos(ang), math.sin(ang)

    def p(u, v):
        return x + (u * ca - v * sa) * k, y + (u * sa + v * ca) * k

    bend = 2.6 if kind == "curved" else 0
    shaft = [p(-15, bend * 1.6), p(-8, 0), p(-3, -bend * 0.3)]
    head = [p(1, 0), p(-7, -5), p(-5, 0), p(-7, 5)]
    poly(dst, INK, [p(3, 0), p(-9, -7), p(-7, 0), p(-9, 7)])
    ip = [(int(round(a)), int(round(b))) for a, b in shaft]
    pygame.draw.lines(dst, INK, False, ip, 5)
    pygame.draw.lines(dst, dark, False, ip, 2)
    poly(dst, light, head)
    if kind == "blue":        # hollow head
        poly(dst, INK, [p(-2, 0), p(-5, -2), p(-4, 0), p(-5, 2)])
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


# ================================================================= ARROWS ===
def ang8(d):
    return d * math.pi / 4


class Arrow:
    __slots__ = ("t", "kind", "start", "dir", "need", "spin", "travel", "state", "ok", "shot")

    def __init__(self, t, kind, start, travel, spin=1):
        self.t, self.kind, self.start, self.travel, self.spin = t, kind, start, travel, spin
        self.dir = (start + 2) % 8 if kind == "yellow" else start      # the side it lands on
        self.need = (self.dir + 4) % 8 if kind == "blue" else self.dir  # where the shield must face
        self.state, self.ok, self.shot = "fly", False, False

    def pos(self, now, cx=CX, cy=CY, k=1.0):
        u = (self.t - now) / self.travel           # 1 when fired, 0 at the shield
        a = ang8(self.dir)
        if self.kind == "yellow":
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
        else:
            r = lerp(R_SHIELD, SPAWN, u)
            if self.kind == "curved":
                a += self.spin * 1.15 * max(0, u)
        return polar(cx, cy, a, r * k)

    def heading(self, now, cx=CX, cy=CY, k=1.0):
        x0, y0 = self.pos(now, cx, cy, k)
        x1, y1 = self.pos(now + 0.012, cx, cy, k)
        return math.atan2(y1 - y0, x1 - x0)


def build_chart(level, song, seed=None):
    """Pick the song's strongest notes, more of them as the level rises."""
    d = difficulty(level)
    rnd = random.Random(level * 101 if seed is None else seed)
    slot = 30.0 / song["bpm"]                     # one eighth note
    st = song["strength"]
    end = min(d["length"], song["length"] - 3) - 1.5
    first = max(2.4, d["travel"] + 0.2)
    slots = [(i, song["offset"] + i * slot, st[i]) for i in range(len(st))]
    slots = [s for s in slots if first <= s[1] <= end]
    mean = sum(s[2] for s in slots) / max(1, len(slots))
    chosen = []
    win = 16                                      # two bars at a time
    gap = d["gap"] - 0.004
    for w in range(0, len(slots), win):
        part = slots[w:w + win]
        energy = sum(s[2] for s in part) / len(part) / max(0.1, mean)
        quota = max(1, round(d["rate"] * len(part) * slot * min(1.25, max(0.6, energy))))
        # downbeats get a bonus so easy levels sit on the pulse
        order = sorted(part, key=lambda s: -(s[2] * (1.5 if s[0] % 4 == 0 else 1.25 if s[0] % 2 == 0 else 0.8)))
        got = []
        for s in order:
            if len(got) >= quota:
                break
            if all(abs(s[1] - g[1]) >= gap for g in got) and (not chosen or s[1] - chosen[-1][1] >= gap):
                got.append(s)
        chosen += sorted(got)
    room = max(0.2, d["gap"] * 1.1)               # specials need space either side
    arrows, prev, move, left = [], UP, 2, 0
    for i, (idx, t, _) in enumerate(chosen):
        before = t - chosen[i - 1][1] if i else 9
        after = chosen[i + 1][1] - t if i + 1 < len(chosen) else 9
        kind = "white"
        if before >= room and after >= room:
            r = rnd.random()
            for k in ("yellow", "blue", "curved"):
                if r < d[k]:
                    kind = k
                    break
                r -= d[k]
        if left <= 0:                             # short patterns: spin, flip, repeat, zigzag
            move = rnd.choice([2, -2, 4, 0, 2, -2]) if level > 1 else rnd.choice([2, -2, 2, 4])
            left = rnd.randrange(2, 5) if move else rnd.randrange(1, 3)
        left -= 1
        side = (prev + move) % 8
        prev = side
        if kind == "curved":
            turn = 0 if rnd.random() < d["curve_side"] else rnd.choice([1, -1])
            arrows.append(Arrow(t, kind, (side + turn) % 8, d["travel"], rnd.choice([1, -1])))
        else:
            start = (side - 2) % 8 if kind == "yellow" else side
            arrows.append(Arrow(t, kind, start, d["travel"]))
        # rapid pairs: a 16th note later, but never under MIN_GAP
        quick = max(MIN_GAP, slot / 2)
        if kind == "white" and after >= quick + room and rnd.random() < d["doubles"]:
            prev = (side + rnd.choice([2, -2])) % 8
            arrows.append(Arrow(t + quick, "white", prev, d["travel"]))
    # curved / turning arrows need the most reaction time, so none may break the gap rule
    arrows.sort(key=lambda a: a.t)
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
        self.opts = {"music": 7, "sfx": 7, "offset": 0, "songs": True, "shake": True, "tutor": False, "hp": BASE_HP}
        self.best, self.level = {}, 1
        self.load_save()
        ART = Art()
        self.snd = Sound(self.opts)
        self.t, self.shake, self.wipe = 0.0, 0.0, 0.0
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
                json.dump({"opts": self.opts, "best": self.best, "level": self.level}, f)
            if os.path.exists(SAVE):
                os.replace(SAVE, SAVE + ".bak")
            os.replace(SAVE + ".tmp", SAVE)
        except OSError as e:
            print("Could not save:", e)

    def go(self, state):
        self.state, self.sel, self.st, self.typed = state, 0, 0.0, 0
        self.wipe = 1.0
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

    def pop(self, msg, y, col, life=0.5):
        """Show a hit message, replacing the last one in the same place."""
        self.pops = [p for p in self.pops if p[2] != y] + [[msg, CX, y, col, life]]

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
        if e.type == pygame.KEYUP and e.key in KEYS and self.state in ("play", "pause"):
            self.shield.up(KEYS[e.key], self.snd.now())
            return
        if e.type != pygame.KEYDOWN:
            return
        k = e.key
        if k == pygame.K_f:
            pygame.display.toggle_fullscreen()
            return
        getattr(self, "key_" + self.state)(k)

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
        if self.pick(k, 6):
            if self.sel == 5:
                pygame.event.post(pygame.event.Event(pygame.QUIT))
            elif self.sel == 0:
                self.begin(self.level)
            elif self.sel == 1:
                self.start_tutorial()
            else:
                self.go(("levels", "help", "options")[self.sel - 2])

    def key_levels(self, k):
        if self.back(k):
            return
        d = KEYS.get(k)
        if d in (LEFT, RIGHT, UP, DOWN):
            self.sel = (self.sel + {LEFT: -1, RIGHT: 1, UP: -5, DOWN: 5}[d]) % MAX_LEVEL
            self.snd.play("move")
        elif k in OK:
            self.snd.play("ok")
            self.begin(self.sel + 1)

    def key_help(self, k):
        if k in OK or k in BACK:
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

    def key_talk(self, k):
        msg = TALK[self.level]
        if k in BACK:
            self.go("levels")
        elif k in OK:
            if self.st * 34 < len(msg):
                self.st = 99.0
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
        self.d = dict(difficulty(1), damage=0, travel=2.3)
        self.end, self.arrows = 1e9, []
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
        if self.rest > 0:
            self.rest -= dt
            if self.rest <= 0:
                self.lesson, self.count, self.shown, self.tip = self.lesson + 1, 0, 0, ""
                if self.lesson >= len(LESSONS):
                    self.leave_tutorial()
            return
        _, _, kinds, goal, beats = LESSONS[self.lesson]
        beat = 60 / self.song["bpm"]
        travel = self.d["travel"]
        if self.count >= goal:
            self.live, self.queue, self.rest = [], [], 1.8
            self.snd.play("win")
            self.burst(CX, CY, AMBER, 30, 130)
            return
        if self.next_t < now + travel:
            self.next_t = math.ceil((now + travel + 0.1) / beat) * beat
        if len(self.queue) < 2:
            kind = kinds[self.shown % len(kinds)] if len(kinds) == 1 else random.choice(kinds)
            side = (LEFT, UP, RIGHT, DOWN)[self.shown % 4] if self.shown < 4 else random.choice((LEFT, UP, RIGHT, DOWN))
            if kind == "curved" and (self.shown % 2 == 0 if len(kinds) == 1 else random.random() < 0.5):
                side = (side + 1) % 8      # corner; the others end on a straight side
            self.queue.append(Arrow(self.next_t, kind, side, travel, random.choice((1, -1))))
            self.shown += 1
            self.next_t += beat * beats

    def start_level(self):
        if self.tutorial:
            self.start_tutorial(self.after)
            return
        self.go("play")
        key = "hopes" if self.level < SONG_SWITCH else "glamour"
        self.song, self.song_name = self.snd.load(key)
        self.d = difficulty(self.level)
        self.end = min(self.d["length"], self.song["length"] - 1)
        self.arrows = build_chart(self.level, self.song)
        self.reset_run()
        self.snd.start(1.2, self.song["length"] > 999)

    def reset_run(self):
        self.total, self.live = len(self.arrows), []
        self.queue = list(self.arrows)
        self.shield = Shield()
        hp = BASE_HP if self.tutorial else self.opts["hp"]
        self.endless = self.tutorial or hp == 0
        self.admin = not self.tutorial and hp != BASE_HP
        self.maxhp = hp or BASE_HP
        self.hp = self.hp_show = self.maxhp
        self.score = self.combo = self.maxcombo = self.perfect = self.good = self.miss = 0
        self.hurt = self.flash = self.beat = 0.0
        self.aim = self.aim_to = 0.0
        self.ending = False
        self.parts, self.rings, self.pops = [], [], []

    def key_play(self, k):
        if k in KEYS:
            self.shield.down(KEYS[k], self.now())
        elif k in BACK:
            self.snd.pause(True)
            self.state, self.sel = "pause", 0

    def key_pause(self, k):
        if k in KEYS:                      # keep held keys honest while paused
            self.shield.down(KEYS[k], -9)
        hit = self.pick(k, 3)
        if k in BACK or (hit and self.sel == 0):
            self.state = "play"
            self.shield.held = []
            self.snd.pause(False)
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
        while self.queue and self.queue[0].t - self.queue[0].travel <= now:
            a = self.queue.pop(0)
            self.live.append(a)
            self.aim_to = ang8(a.start)
        nxt = self.live[0] if self.live else None
        self.shield.update(now, dt, nxt is not None and nxt.need % 2 == 1)
        for a in self.live:
            if now < a.t - self.EARLY:
                break
            # Exact match only: a corner never covers the two sides next to it.
            if self.shield.face == a.need and (a is nxt or now >= a.t):
                a.ok = True
            if now >= a.t and a.ok:
                self.blocked(a, now)
            elif now > a.t + self.LATE:
                self.struck(a)
        self.live = [a for a in self.live if a.state == "fly"]
        beat = 60 / self.song["bpm"]
        self.beat = max(0, 1 - ((now - self.song["offset"]) % beat) / beat * 2.2) if now > 0 else 0
        diff = (self.aim_to - self.aim + math.pi) % (2 * math.pi) - math.pi
        self.aim += diff * min(1, dt * 12)
        self.hurt, self.flash = max(0, self.hurt - dt), max(0, self.flash - dt * 6)
        self.hp_show += (self.hp - self.hp_show) * min(1, dt * 9)
        if self.hp <= 0:
            self.snd.fade(300)
            self.snd.play("dead")
            self.burst(CX, CY, AMBER, 40, 140)
            self.go("over")
        elif now > self.end - 1.4 and not self.ending:
            self.ending = True
            self.snd.fade(1300)
        elif now > self.end and not self.live and not self.queue:
            self.finish()

    def blocked(self, a, now):
        a.state = "done"
        sharp = abs(self.shield.pressed - a.t) < 0.08
        self.combo += 1
        self.maxcombo = max(self.maxcombo, self.combo)
        mult = min(4, 1 + self.combo // 25)
        self.score += (100 if sharp else 60) * mult
        x, y = a.pos(a.t)
        if sharp:
            self.perfect += 1
            self.pop("PERFECT", CY - 48, AMBER)
            self.rings.append([CX, CY, R_SHIELD, 1.0])
        else:
            self.good += 1
            self.pop("GOOD", CY - 48, CREAM, 0.4)
        self.snd.play("perfect" if sharp else "block")
        self.burst(x, y, A_COL[a.kind][0], 12 if sharp else 7, 100, ang8(a.dir))
        self.flash = 1.0
        if self.tutorial:
            self.count, self.tip = self.count + 1, "GREAT! RIGHT ON THE BEAT." if sharp else "BLOCKED!"
        if self.combo % 20 == 0 and self.hp < self.maxhp:
            self.hp = min(self.maxhp, self.hp + 2)
            self.snd.play("heal")
            self.pop("+2 FLAME", CY + 40, TEAL)

    def struck(self, a):
        a.state = "done"
        self.miss += 1
        self.combo = 0
        if not self.endless:
            self.hp = max(0, self.hp - self.d["damage"])
        self.hurt = 0.35
        self.shake = 4.0 if self.opts["shake"] else 0
        self.snd.play("hurt")
        self.burst(CX, CY, EMBER, 16, 120)
        self.pop("MISS", CY - 48, (255, 90, 90))
        if self.tutorial:
            if a.kind == "curved" and a.need % 2 == 0:
                self.tip = "OOPS! THAT ONE ENDED ON A STRAIGHT SIDE."
            elif a.kind != "curved" and self.shield.face % 2:
                self.tip = "OOPS! CORNERS ONLY BLOCK CURVED ARROWS."
            else:
                self.tip = OOPS[a.kind]

    def accuracy(self):
        n = self.perfect + self.good + self.miss
        return 100 * (self.perfect + self.good) / n if n else 0

    def finish(self):
        acc = self.accuracy()
        sharp = self.perfect / max(1, self.total)
        self.rank = "S" if acc >= 99.5 and sharp > 0.5 else "A" if acc >= 97 else "B" if acc >= 90 else "C" if acc >= 80 else "D"
        old = self.best.get(str(self.level))
        self.record = not self.admin and (not old or self.score > old[0])
        if self.record:
            self.best[str(self.level)] = [self.score, self.rank]
        self.save()
        self.go("result")
        self.snd.play("win")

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
            n = int(self.st * 34)
            if n > self.typed and n <= len(TALK[self.level]):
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
        for i, item in enumerate(("PLAY", "TUTORIAL", "LEVELS", "HOW TO PLAY", "OPTIONS", "QUIT")):
            on = i == self.sel
            label = "PLAY LEVEL %d" % self.level if i == 0 else item
            text(s, label, 200, 104 + i * 14, AMBER if on else CREAM)
            if on:
                self.cursor(s, 183, 104 + i * 14)
        draw_hero(s, 384, 206, self.t)
        draw_shield(s, 384, 206, self.t * 0.9)
        panel(s, 96, 204, 236, 38)
        note = ("THE WIND IS PICKING UP. READY?", "PRACTISE EVERY ARROW. YOUR FLAME CANNOT GO OUT.",
                "TEN STORMS. NONE OF THEM GENTLE FOR LONG.",
                "FOUR KINDS OF ARROW. ONE SMALL SHIELD.", "SOUND, TIMING AND SCREEN SHAKE.",
                "THE LANTERN WILL BE HERE WHEN YOU RETURN.")[self.sel]
        shown = note[:int((self.st - self.typed) * 40)]
        for i, ln in enumerate(wrap(shown, 36) if shown else []):
            text(s, ln, 107, 214 + i * 11)
        text(s, "ARROWS/WASD  Z OK  X BACK  F FULLSCREEN", 240, 256, DIM, 1, "c")

    def draw_levels(self, s):
        n = self.sel + 1
        self.backdrop(s, self.sky_of(n))
        text(s, "CHOOSE A STORM", 240, 18, AMBER, 2, "c")
        for i in range(MAX_LEVEL):
            x, y = 42 + (i % 5) * 80, 48 + (i // 5) * 58
            on = i == self.sel
            yy = y - (2 if on else 0)
            panel(s, x, yy, 74, 50, AMBER if on else DIM)
            text(s, str(i + 1), x + 37, yy + 11, AMBER if on else CREAM, 2, "c")
            b = self.best.get(str(i + 1))
            text(s, "RANK " + b[1] if b else "- - -", x + 37, yy + 34, TEAL if b else DIM, 1, "c")
        d = difficulty(n)
        panel(s, 42, 170, 394, 72)
        text(s, NAMES[n], 54, 181, AMBER, 1)
        key = "hopes" if n < SONG_SWITCH else "glamour"
        ok = self.snd.found[key] and self.opts["songs"]
        text(s, "SONG: " + (SONGS[key][1] if ok else "BUILT-IN TUNE"), 54, 195, CREAM)
        text(s, "LENGTH %d:%02d" % divmod(d["length"], 60), 54, 209)
        text(s, "SPEED", 54, 223)
        for i in range(10):
            s.fill(EMBER if i < n else (50, 44, 74), (90 + i * 8, 223, 6, 7))
        text(s, "ARROWS", 290, 181, DIM)
        for i, k in enumerate(("white", "yellow", "blue", "curved")):
            if k == "white" or d[k]:
                draw_arrow(s, 310 + i * 32, 206, 0, k)
        b = self.best.get(str(n))
        text(s, "BEST %d" % b[0] if b else "NOT CLEARED YET", 290, 223, CREAM if b else DIM)
        text(s, "Z START   X BACK", 240, 254, DIM, 1, "c")

    def draw_help(self, s):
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
        text(s, "PRESS RIGHT AS IT LANDS = PERFECT.  20 COMBO HEALS.   X BACK", 240, 254, DIM, 1, "c")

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
        return 0 if n <= 2 else 1 if n <= 4 else 2 if n <= 7 else 3

    def draw_talk(self, s):
        self.backdrop(s, self.sky_of(self.level))
        draw_vane(s, 240, 96, self.t, 0, self.t * 0.8)
        text(s, "LEVEL %d - %s" % (self.level, NAMES[self.level]), 240, 16, AMBER, 1, "c")
        panel(s, 60, 186, 360, 62)
        msg = TALK[self.level]
        n = int(self.st * 34)
        text(s, "VANE", 74, 197, COPPER)
        left = n                           # wrap the full line first so words never jump
        for i, ln in enumerate(wrap(msg, 54)):
            text(s, ln[:max(0, left)], 74, 211 + i * 12)
            left -= len(ln) + 1
        if n > len(msg) and self.t % 0.8 < 0.5:
            text(s, "Z", 402, 235, AMBER)

    def draw_play(self, s):
        now = self.now()
        sky = self.sky_of(self.level)
        self.backdrop(s, sky)
        draw_vane(s, 62, 128, self.t, self.beat, self.aim)
        # the ring: quiet enough that the arrows always win
        pygame.draw.circle(s, mix(INK, SKIES[sky][0], 0.55), (CX, CY), SPAWN + 6)
        pygame.draw.circle(s, mix(SKIES[sky][1], INK, 0.35 - self.beat * 0.3), (CX, CY), SPAWN + 6, 1)
        for i in range(8):
            a = ang8(i)
            for r in range(36, SPAWN, 12 if i % 2 == 0 else 24):
                x, y = polar(CX, CY, a, r)
                s.fill(mix(SKIES[sky][1], INK, 0.25), (int(x), int(y), 2, 2) if i % 2 == 0 else (int(x), int(y), 1, 1))
        pygame.draw.circle(s, mix(SKIES[sky][1], CREAM, self.beat * 0.4), (CX, CY), R_SHIELD + 4 + int(self.beat * 3), 1)
        blue = any(a.kind == "blue" and a.t - now < 0.8 for a in self.live)
        draw_hero(s, CX, CY, self.t, self.hurt)
        if self.tutorial and self.live and self.t % 0.4 < 0.28:
            # dotted ghost of where the shield should go
            a = self.live[0]
            for i in range(-3, 4):
                x, y = polar(CX, CY, ang8(a.need) + i * 0.2, R_SHIELD + 7)
                s.fill(A_COL[a.kind][0], (int(round(x)) - 1, int(round(y)) - 1, 2, 2))
        draw_shield(s, CX, CY, self.shield.ang, self.flash, blue)
        for a in reversed(self.live):
            x, y = a.pos(now)
            for g in (3, 2, 1):            # ghost trail
                tx, ty = a.pos(now - g * 0.022)
                s.fill(mix(INK, A_COL[a.kind][1], 1 - g * 0.22), (int(tx) - 1, int(ty) - 1, 3, 3))
            if a is self.live[0]:          # the next arrow to land glows
                glow(s, x, y, 11, mix(INK, A_COL[a.kind][1], 0.45))
            draw_arrow(s, x, y, a.heading(now), a.kind)
        self.draw_effects(s)
        if self.tutorial:
            self.lesson_box(s)
            return
        self.hud(s, now)
        if now < 1.6:
            text(s, NAMES[self.level], CX, 62, AMBER, 2, "c")
            text(s, "NOW PLAYING: " + self.song_name, CX, 84, CREAM, 1, "c")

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
        panel(s, 376, 84, 96, 104)
        text(s, "LEVEL", 386, 95, DIM)
        text(s, str(self.level), 462, 95, AMBER, 1, "r")
        text(s, "SCORE", 386, 111, DIM)
        text(s, "%d" % self.score, 462, 111, CREAM, 1, "r")
        text(s, "COMBO", 386, 127, DIM)
        text(s, str(self.combo), 462, 127, TEAL if self.combo >= 25 else CREAM, 1, "r")
        text(s, "BONUS", 386, 143, DIM)
        text(s, "X%d" % min(4, 1 + self.combo // 25), 462, 143, CREAM, 1, "r")
        text(s, "HIT", 386, 159, DIM)
        text(s, "%d%%" % self.accuracy() if self.perfect + self.good + self.miss else "-", 462, 159, CREAM, 1, "r")
        s.fill((50, 44, 74), (386, 175, 76, 3))
        s.fill(TEAL, (386, 175, int(76 * max(0, min(1, now / self.end))), 3))
        panel(s, 376, 194, 96, 32)
        text(s, "FLAME", 386, 202, DIM)
        full = self.maxhp
        text(s, "ENDLESS" if self.endless else "%d/%d" % (self.hp, full), 462, 202,
             CREAM if self.hp > full * 0.3 else (255, 90, 90), 1, "r")
        if self.admin:
            text(s, "ADMIN RUN", 424, 232, EMBER, 1, "c")
        s.fill((60, 30, 52), (386, 213, 76, 5))
        s.fill(CREAM, (386, 213, int(76 * self.hp_show / full), 5))
        s.fill(EMBER, (386, 213, int(76 * self.hp / full), 5))
        s.fill(AMBER, (386, 213, int(76 * self.hp / full), 2))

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
        self.menu_box(s, ("RESUME", "RESTART", "SKIP TUTORIAL" if self.tutorial else "LEVELS"), 104)

    def draw_over(self, s):
        s.fill(INK)
        self.draw_effects(s)
        draw_hero(s, CX, 92, self.t, lit=False)
        for i in range(5):                 # a thread of smoke
            yy = 86 - (self.t * 14 + i * 9) % 45
            s.fill((84, 80, 108), (int(CX + math.sin(yy * 0.2 + self.t) * 4), int(yy), 2, 2))
        text(s, "THE LIGHT WENT OUT", 240, 122, EMBER, 2, "c")
        text(s, "BUT AN EMBER REMEMBERS HOW TO BURN.", 240, 146, CREAM, 1, "c")
        text(s, "%d BLOCKED   BEST COMBO %d" % (self.perfect + self.good, self.maxcombo), 240, 162, DIM, 1, "c")
        self.menu_box(s, ("TRY AGAIN", "LEVELS"), 184)

    def draw_result(self, s):
        self.backdrop(s, self.sky_of(self.level))
        text(s, "STORM WEATHERED!", 240, 18, AMBER, 2, "c")
        panel(s, 90, 44, 300, 116)
        rows = (("SCORE", self.score), ("PERFECT", self.perfect), ("GOOD", self.good), ("MISSED", self.miss),
                ("BEST COMBO", self.maxcombo), ("BLOCKED", "%.1f%%" % self.accuracy()))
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
        items = ("NEXT LEVEL", "PLAY AGAIN", "LEVELS") if self.level < MAX_LEVEL else ("PLAY AGAIN", "LEVELS")
        self.menu_box(s, items, 172)
        draw_hero(s, 64, 214, self.t)
        draw_shield(s, 64, 214, self.t * 2)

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
