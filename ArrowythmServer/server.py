#!/usr/bin/env python3
"""
Arrowythm server.

Keeps the accounts, levels, comments, leaderboards and duels, and answers the game.
Needs Python 3.9 or newer and nothing else.

    python3 server.py                     start it (type help at the > prompt)
    python3 server.py --data FOLDER       keep the data somewhere else
    python3 server.py --no-panel          do not open the control hub

The control hub is a separate program, panel.py, which this one starts and stops.
"""
import argparse
import asyncio
import base64
import bisect
import collections
import concurrent.futures
import datetime
import glob
import hashlib
import hmac
import ipaddress
import json
import math
import mmap
import os
import re
import secrets
import shutil
import signal
import socket
import ssl
import struct
import subprocess
import sys
import threading
import time
import traceback
import urllib.parse
import webbrowser
import zipfile

if sys.version_info < (3, 9):
    sys.exit("This server needs Python 3.9 or newer. You have " + sys.version.split()[0] + ".")

VERSION = "0.0.1"
API = 1
HERE = os.path.dirname(os.path.abspath(__file__))
DAY = 86400000
STAY = 30 * DAY                      # how long a sign-in lasts
FOREVER = 24 * 36500                 # hours
UPPER = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"
LETTERS = UPPER + "0123456789-."
TEXT = set(" " + UPPER + "0123456789.,!?':-+/%()><=*#")
COMMON = {"password", "12345678", "123456789", "1234567890", "qwertyuiop", "11111111", "00000000", "password1",
          "password123", "iloveyou", "arrowythm", "qwerty123", "abcd1234", "1q2w3e4r"}
FACES = ["EASY", "NORMAL", "HARD", "HARDER", "INSANE", "DEMON"]
STARS = [2, 3, 4, 6, 8, 10]
SLOW = "SLOW DOWN A LITTLE."


def now():
    return int(time.time() * 1000)


def up(s):
    """Capital letters, for plain English letters only, so no odd letter can turn into another."""
    return "".join(c.upper() if "a" <= c <= "z" else c for c in s or "")


OLDEST = "0.0.1"                     # the game version that counts for levels and games that do not say


def version(s):
    """A game version such as 0.0.1 (stage, major, minor) as numbers that can be compared, or None if it is badly formed."""
    ok = isinstance(s, str) and re.fullmatch(r"(0|[1-9][0-9]{0,3})(\.(0|[1-9][0-9]{0,3})){2}", s)
    return tuple(int(x) for x in s.split(".")) if ok else None


def clean(s, most):
    return "".join(c for c in up(s) if c in TEXT).strip()[:most]


class ApiError(Exception):
    def __init__(self, status, code, words):
        super().__init__(words)
        self.status, self.code, self.words = status, code, words


# ---------------------------------------------------------------- JSON
# A strict reader: anything odd, too deep or too long is refused.
class Obj(dict):
    def str(self, k, other=None):
        v = self.get(k)
        return v if isinstance(v, str) else other

    def num(self, k, other=0):
        v = self.get(k)
        return v if isinstance(v, (int, float)) and not isinstance(v, bool) else other

    def int(self, k, other=0):
        v = self.num(k, other)
        return int(v) if -2147483648 <= v <= 2147483647 else other

    def long(self, k, other=0):
        v = self.num(k, other)
        return int(v) if abs(v) < 9e15 else other

    def yes(self, k, other=False):
        v = self.get(k)
        return v if isinstance(v, bool) else other

    def list(self, k):
        v = self.get(k)
        return v if isinstance(v, list) else []

    def sub(self, k):
        v = self.get(k)
        return v if isinstance(v, Obj) else Obj()


def _pairs(pairs):
    o = Obj(pairs)
    if len(o) != len(pairs):
        raise ValueError("name used twice")
    return o


def _number(s):
    if len(s) > 32:
        raise ValueError("number too long")
    v = float(s)
    if math.isinf(v) or math.isnan(v):
        raise ValueError("not a number")
    return int(s) if s.lstrip("-").isdigit() else v


def _refuse(_):
    raise ValueError("not a value")


def read_json(text):
    try:
        v = json.loads(text, object_pairs_hook=_pairs, parse_float=_number, parse_int=_number, parse_constant=_refuse)
    except RecursionError:
        raise ValueError("too deep") from None
    except json.JSONDecodeError:
        raise ValueError("not a value") from None
    rows, deep = [v], 0
    while rows:
        if deep > 12:
            raise ValueError("too deep")
        below = []
        for x in rows:
            if isinstance(x, dict):
                for k, y in x.items():
                    k.encode("utf-8")
                    below.append(y)
            elif isinstance(x, list):
                below.extend(x)
            elif isinstance(x, str):
                x.encode("utf-8")                   # half a letter is a UnicodeEncodeError, which is a ValueError
        rows, deep = below, deep + 1
    return v


def _tidy(v):
    if isinstance(v, float) and v == int(v) and abs(v) < 1e15:
        return int(v)
    return v


def write_json(v):
    return json.dumps(v, separators=(",", ":"), allow_nan=False)


# ---------------------------------------------------------------- secrets
def digest(s):
    """Tokens and recovery codes are long and random, so one fast hash is enough: a stolen file cannot be used to sign in."""
    return base64.b64encode(hashlib.sha256(s.encode("utf-8")).digest()).decode()


def new_token():
    return secrets.token_urlsafe(32)


def new_id(n=9, letters="abcdefghjkmnpqrstuvwxyz23456789"):
    return "".join(secrets.choice(letters) for _ in range(n))


def same(a, b):
    return hmac.compare_digest((a or "").encode("utf-8"), (b or "").encode("utf-8"))


class Passwords:
    rounds = 600000
    nobody = None

    @staticmethod
    def derive(password, salt, rounds):
        return hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt, rounds, 32)

    @classmethod
    def tune(cls):
        """As many rounds as this computer can do in about a third of a second, within safe limits."""
        t = time.perf_counter()
        cls.derive("tune", bytes(16), 40000)
        each = max(1e-7, (time.perf_counter() - t) / 40000)
        cls.rounds = int(max(210000, min(600000, 0.35 / each)))
        cls.nobody = cls.hash(new_token())

    @classmethod
    def hash(cls, password):
        salt = secrets.token_bytes(16)
        return "%d.%s.%s" % (cls.rounds, base64.b64encode(salt).decode(), base64.b64encode(cls.derive(password, salt, cls.rounds)).decode())

    @classmethod
    def check(cls, password, stored):
        """With no account, the same work is done anyway, so timing never tells which names exist."""
        rounds, salt, key = (stored or cls.nobody).split(".")
        ok = hmac.compare_digest(cls.derive(password, base64.b64decode(salt), int(rounds)), base64.b64decode(key))
        return ok and stored is not None


def totp(secret, step):
    """The six digits an authenticator app shows for one half-minute (RFC 6238)."""
    x = hmac.new(base64.b32decode(secret + "=" * (-len(secret) % 8)), struct.pack(">q", step), hashlib.sha1).digest()
    at = x[19] & 15
    return "%06d" % ((struct.unpack(">I", x[at:at + 4])[0] & 0x7fffffff) % 1000000)


def find_step(secret, code, used):
    """The half-minute a code belongs to, or 0. One step either side is allowed; a used code never works again."""
    step, hit = int(time.time()) // 30, 0
    for s in range(step - 1, step + 2):
        if same(totp(secret, s), code) and s > used:
            hit = s
    return hit


class Limiter:
    """A bucket that drips: each visitor may spend this much at once, and gets it back slowly."""

    def __init__(self, size, per_second):
        self.size, self.per, self.cups = size, per_second, {}

    def take(self, who, cost=1):
        t = now()
        cup = self.cups.get(who)
        if cup is None:
            if len(self.cups) > 50000:
                self.sweep()
            if len(self.cups) > 50000:
                return False
            cup = self.cups[who] = [self.size, t]
        cup[0] = min(self.size, cup[0] + max(0, t - cup[1]) / 1000 * self.per)
        cup[1] = t
        if cup[0] < cost:
            return False
        cup[0] -= cost
        return True

    def sweep(self):
        t = now()
        for k in [k for k, c in self.cups.items() if c[0] + (t - c[1]) / 1000 * self.per >= self.size]:
            del self.cups[k]


SHA = re.compile("[0-9a-f]{64}")
SONG_MOST = 50 << 20                                 # no upload is ever bigger, even for a player with more storage


# ---------------------------------------------------------------- one level
class LevelData:
    """The same strict check the game makes, so a level the server accepts always opens, and a hostile one never does."""
    BEAT, MOST, LONGEST, TRIGGERS = 48, 4000, 600, 200
    KINDS = 30                                       # the numbers never move; a gone one is never used again
    KEPT = {0: "white", 1: "yellow", 3: "curved", 4: "green", 7: "blue", 12: "slider", 14: "double", 19: "stepper", 21: "uturn"}
    ARROWS = 1                                       # raise this whenever GONE changes, and stored levels are rewritten once
    GONE = {2: 1, 5: 0, 6: 3, 8: 1, 9: 3, 10: 0, 11: 1, 13: 7, 15: 19, 16: 0, 17: 7, 18: 7, 20: 0, 22: 0, 23: 0, 24: 3, 25: 7, 26: 0, 27: 1, 28: 14, 29: 19}      # what took their place
    TUNES = ("battle", "lament")

    def __init__(self, text):
        o = read_json(text)
        if not isinstance(o, Obj) or o.int("v") not in (1, 2, 3):
            raise ValueError("MADE BY A NEWER GAME")
        self.tune, self.song = o.str("tune", ""), o.int("song")
        self.sha = "" if self.tune or self.song else o.str("sha") or ""      # a song from this server's library, by its file
        self.song_name, self.artist = clean(o.str("name"), 40), clean(o.str("by"), 30)
        self.bpm, self.offset, self.speed, self.hits = o.num("bpm"), o.num("offset"), o.int("speed"), o.int("hits")
        self.rate, self.back, self.tint, self.light, self.ring = 100, 0, 0, 0, 0
        if self.tune and self.tune not in self.TUNES or not self.tune and not (1 <= self.song <= 99999999 or self.song == 0 and SHA.fullmatch(self.sha)):
            raise ValueError("NO SONG")
        if not 30 <= self.bpm <= 400:
            raise ValueError("BPM MUST BE 30 TO 400")
        if not 0 <= self.offset <= 60:
            raise ValueError("THE FIRST BEAT MUST BE 0 TO 60 SECONDS IN")
        if not 5 <= self.speed <= 30 or not 1 <= self.hits <= 20:
            raise ValueError("SPEED OR HITS OUT OF RANGE")
        if o.int("v") >= 2:
            self.rate, self.back, self.tint, self.light, self.ring = o.int("rate", 100), o.int("back"), o.int("tint"), o.int("light"), o.int("ring")
            if not 50 <= self.rate <= 200:
                raise ValueError("SONG SPEED MUST BE 50 TO 200 PERCENT")
            if not (0 <= self.back <= 30 and 0 <= self.tint < 13 and 0 <= self.light < 4 and 0 <= self.ring < 13):
                raise ValueError("MADE BY A NEWER GAME")
        flat = o.list("notes")
        if len(flat) % 3 or len(flat) > self.MOST * 3:
            raise ValueError("TOO MANY ARROWS")

        def whole(v, low, high):
            if isinstance(v, bool) or not isinstance(v, (int, float)) or not low <= v <= high or v != int(v):
                raise ValueError("BROKEN ARROW")
            return int(v)
        self.old = any(k in self.GONE for k in flat[1::3] if isinstance(k, (int, float)))
        self.notes, at = [], 0                      # [at, kind, side, pace, player 2]
        for i in range(0, len(flat), 3):
            at += whole(flat[i], 0, 1000000)
            if at > 10000000:
                raise ValueError("TOO LONG")
            kind = whole(flat[i + 1], 0, self.KINDS - 1)
            side, new = whole(flat[i + 2], 0, 7), self.GONE.get(kind, kind)
            if new == 1 != kind:                     # a yellow is written two eighths before the side that blocks it; black was blocked with the back
                side = (side + (2 if kind == 2 else 6)) % 8
            self.notes.append([at, new, side, 100, False])
        paces = o.list("paces") if o.int("v") >= 2 else []
        if len(paces) % 2 or len(paces) > len(self.notes) * 2:
            raise ValueError("BROKEN ARROW")
        seen = -1
        for i in range(0, len(paces), 2):
            seen = whole(paces[i], seen + 1, len(self.notes) - 1)
            pace, kind = whole(paces[i + 1], 25, 400), int(flat[seen * 3 + 1])
            if kind not in self.GONE or self.GONE[kind] in (1, 3, 14, 19):      # for the others it meant something else
                self.notes[seen][3] = pace
        self.duals, at = [], 0                      # where a second lantern joins (1) or leaves (0): [at, on]
        if o.int("v") == 3:
            flat = o.list("duals")
            if len(flat) % 2 or not 2 <= len(flat) <= self.TRIGGERS * 2:
                raise ValueError("BROKEN ARROW")
            for i in range(0, len(flat), 2):
                at += whole(flat[i], 1 if i else 0, 10000000)
                if self.time(at) > self.LONGEST:
                    raise ValueError("BROKEN ARROW")
                self.duals.append([at, whole(flat[i + 1], 0, 1)])
            seen, places = -1, [d[0] for d in self.duals]
            for x in o.list("second"):
                seen = whole(x, seen + 1, len(self.notes) - 1)
                part = bisect.bisect_right(places, self.notes[seen][0]) - 1
                if part < 0 or not self.duals[part][1]:
                    raise ValueError("PLAYER 2 ARROW OUTSIDE A DUAL PART")
                self.notes[seen][4] = True
        self.end = self.time(self.notes[-1][0]) if self.notes else 0
        if self.end > self.LONGEST:
            raise ValueError("LEVELS CAN BE 10 MINUTES LONG")
        for i in range(24, len(self.notes)):        # never a wall of arrows: at most 24 in any second
            if self.time(self.notes[i][0]) - self.time(self.notes[i - 24][0]) < 1:
                raise ValueError("TOO MANY ARROWS AT ONCE")

    def time(self, at):
        return (self.offset + at / self.BEAT * 60 / self.bpm) / (self.rate / 100)

    @property
    def look(self):
        return self.back + 100 * self.tint + 10000 * self.light

    def write(self, looks=True):
        """Always the same words for the same level, so its size cannot be padded. Without looks: only what changes how it plays."""
        flat, paces, second, duals, last = [], [], [], [], 0
        for at, on in self.duals:
            duals += [at - last, on]
            last = at
        last = 0
        for at, kind, side, pace, two in sorted(self.notes, key=lambda n: (n[0], n[2], n[4])):
            if two:
                second.append(len(flat) // 3)
            if pace != 100 and kind != 0:
                paces += [len(flat) // 3, pace]
            flat += [at - last, kind, side]
            last = at
        plain = self.rate == 100 and not paces and (not looks or not (self.back + self.tint + self.light + self.ring))
        plain = plain and not self.sha and not duals
        o = {"v": 1 if plain else 3 if duals else 2, "tune": self.tune, "song": 0 if self.tune else self.song, **({"sha": self.sha} if self.sha else {}), "name": self.song_name if looks else "", "by": self.artist if looks else "",
             "bpm": _tidy(self.bpm), "offset": _tidy(self.offset), "speed": self.speed, "hits": self.hits, "notes": flat}
        if not plain:
            o.update(rate=self.rate, paces=paces)
            if duals:
                o.update(duals=duals, second=second)
            if looks:
                o.update(back=self.back, tint=self.tint, light=self.light, ring=self.ring)
        return write_json(o)


# ---------------------------------------------------------------- one song
class Audio:
    """Reads a sound file from start to end, or raises ValueError. A file with something else inside is refused.
    Gives its length in seconds, a fingerprint of the sound alone (without title, artist or picture), and where a short piece to listen to is."""
    RATES = {3: (44100, 48000, 32000), 2: (22050, 24000, 16000), 0: (11025, 12000, 8000)}
    KBIT = {True: (0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320), False: (0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160)}
    LONGEST, CLIP = 1200, 20

    @classmethod
    def check(cls, path, kind):
        with open(path, "rb") as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as b:
            try:
                seconds, parts, clip = {"mp3": cls.mp3, "ogg": cls.ogg, "wav": cls.wav}[kind](b)
            except (IndexError, struct.error, ZeroDivisionError):
                raise ValueError("cut off")
            if not 1 <= seconds <= cls.LONGEST:
                raise ValueError("too short or too long")
            h = hashlib.sha256(kind.encode())
            with memoryview(b) as m:
                for at, to in parts:
                    h.update(m[at:to])
        return dict(seconds=round(seconds, 2), music=h.hexdigest(), clip=clip)       # clip: bytes to say first (hex), and the piece of the file after them

    @classmethod
    def mp3(cls, b):
        at, end, junk, kind, seconds, frames, first, marks = 0, len(b), 0, None, 0.0, 0, 0, []
        while b[at:at + 3] == b"ID3":
            n = b[at + 6:at + 10]
            if max(n) > 127:
                raise ValueError("broken tag")
            at += 10 + (n[0] << 21 | n[1] << 14 | n[2] << 7 | n[3]) + (10 if b[at + 5] & 16 else 0)
        if at > 4 << 20:
            raise ValueError("the tag is too large")
        while at + 4 <= end:
            if b[at] == 255 and b[at + 1] & 0xe6 == 0xe2:      # layer III
                v, rate, kbit = b[at + 1] >> 3 & 3, b[at + 2] >> 2 & 3, b[at + 2] >> 4
                if v != 1 and rate < 3 and 0 < kbit < 15 and kind in (None, (v, rate)):
                    hz = cls.RATES[v][rate]
                    size = (144 if v == 3 else 72) * 1000 * cls.KBIT[v == 3][kbit] // hz + (b[at + 2] >> 1 & 1)
                    if not frames:
                        first = at
                    if seconds >= len(marks):
                        marks.append(at)             # where each second begins
                        if seconds > cls.LONGEST:
                            raise ValueError("longer than 20 minutes")
                    kind, frames, seconds, at = (v, rate), frames + 1, seconds + (1152 if v == 3 else 576) / hz, at + size
                    continue
            if frames and (end - at <= 128 or b[at:at + 3] in (b"TAG", b"LYR") or b[at:at + 8] == b"APETAGEX") and end - at <= 1 << 18:
                break                                # the tags at the end
            at, junk = at + 1, junk + 1
            if junk > 8192:
                raise ValueError("not an MP3")
        if frames < 30 or at > end + 2000:
            raise ValueError("not an MP3")
        at, a = min(at, end), max(0, min(len(marks) // 3, len(marks) - cls.CLIP))
        return seconds, [(first, at)], ("", marks[a], marks[a + cls.CLIP] if a + cls.CLIP < len(marks) else at)

    @classmethod
    def ogg(cls, b):
        at, serial, first, last, parts, clip = 0, None, b"", 0, [], 0
        while at < len(b):
            if b[at:at + 5] != b"OggS\0":
                raise ValueError("not an Ogg file")
            place, who = struct.unpack_from("<qI", b, at + 6)
            n = b[at + 26]
            body = at + 27 + n
            size = sum(b[at + 27:body])
            if serial is None:
                serial, first = who, b[body:body + size]
            if who != serial or body + size > len(b):
                raise ValueError("more than one stream, or cut off")
            if place:                                # not the pages with the title and artist
                parts.append((body, body + size))
            last, at = max(last, place), body + size
            if not clip and first[:7] == b"\x01vorbis" and last >= cls.CLIP * struct.unpack_from("<I", first, 12)[0]:
                clip = at
        if first[:7] != b"\x01vorbis":
            raise ValueError("not Ogg Vorbis")
        return last / struct.unpack_from("<I", first, 12)[0], parts, ("", 0, clip or at)

    @classmethod
    def wav(cls, b):
        if b[:4] != b"RIFF" or b[8:12] != b"WAVE":
            raise ValueError("not a WAV")
        at, rate, data, other, form, parts = 12, 0, 0, 0, b"", []
        while at + 8 <= len(b):
            name, size = b[at:at + 4], struct.unpack_from("<I", b, at + 4)[0]
            if at + 8 + size > len(b):
                raise ValueError("cut off")
            if name == b"fmt ":
                if form or size > 64:
                    raise ValueError("a kind of WAV that is not allowed")
                form = b[at + 8:at + 8 + size]
                code, channels, _, rate, block = struct.unpack_from("<HHIIH", form)
                if code not in (1, 3, 0xfffe) or not 1 <= channels <= 2 or not block:
                    raise ValueError("a kind of WAV that is not allowed")
            elif name == b"data":
                data += size
                parts.append((at + 8, at + 8 + size))
            else:
                other += size
            at += 8 + size + (size & 1)
        if other > 1 << 20 or len(b) - at > 8:
            raise ValueError("more than sound inside")
        seconds, (a, z) = data / rate, (parts or [(0, 0)])[0]
        a += int(max(0, min(seconds / 3, seconds - cls.CLIP)) * rate) // block * block
        z = min(z, a + cls.CLIP * rate // block * block)
        if z <= a:
            a, z = parts[0]
        head = b"RIFF" + struct.pack("<I", 20 + len(form) + z - a) + b"WAVEfmt " + struct.pack("<I", len(form)) + form + b"data" + struct.pack("<I", z - a)
        return seconds, parts, (head.hex(), a, z)


class FileAnswer:
    """An answer that is a file, sent piece by piece."""

    def __init__(self, path, at, to, done, head=b""):
        self.path, self.at, self.head, self.size, self.done = path, at, head, len(head) + to - at, done


# ---------------------------------------------------------------- what is remembered
class Account:
    FIELDS = dict(id=None, name=None, password=None, secret=None, pending=None, status="", role="player", banWhy="", made=0, seen=0,
                  lastStep=0, banUntil=0, limit=-1, look=0, tint=0, rating=1000, wins=0, losses=0, verified=False, muteUntil=0)

    def __init__(self, **kw):
        for k, v in self.FIELDS.items():
            setattr(self, k, kw.get(k, v))
        self.homes = kw.get("homes", [])            # hashes of the last addresses this player signed in from
        self.recovery = kw.get("recovery", [])      # hashes
        self.tokens = kw.get("tokens", {})          # hash of the token: when it runs out

    @classmethod
    def read(cls, o):
        got = {}
        for k, v in cls.FIELDS.items():
            got[k] = o.yes(k) if isinstance(v, bool) else o.long(k, v) if isinstance(v, int) else o.str(k, v)
        got["homes"] = [x for x in o.list("homes") if isinstance(x, str)]
        got["recovery"] = [x for x in o.list("recovery") if isinstance(x, str)]
        got["tokens"] = {k: o.sub("tokens").long(k) for k in o.sub("tokens")}
        a = cls(**got)
        ok = a.id and re.fullmatch("[a-z0-9]{1,32}", a.id) and a.name and len(a.name) <= 15 and all(c in LETTERS for c in a.name) and a.password and len(a.password.split(".")) == 3
        return a if ok and a.role in ("player", "moderator", "owner") else None

    def dump(self):
        o = {k: getattr(self, k) for k in self.FIELDS}
        o.update(homes=self.homes, recovery=self.recovery, tokens=self.tokens)
        return o

    two_step = property(lambda s: s.secret is not None)
    owner = property(lambda s: s.role == "owner")
    staff = property(lambda s: s.role in ("owner", "moderator"))
    banned = property(lambda s: s.banUntil > now())
    muted = property(lambda s: s.muteUntil > now())


class Level:
    TEXTS = dict(owner=None, name="?", about="", songName="", artist="", tune="", version=OLDEST, songFile="")
    NUMBERS = dict(song=0, notes=0, length=0, look=0, rate=100, downloads=0, talked=0, made=0, changed=0, featured=0, bytes=0, rated=-1, suggest=-1, hits=0, dual=0, numbering=0)

    def __init__(self, id, owner=None):
        self.id = id
        for k, v in list(self.TEXTS.items()) + list(self.NUMBERS.items()):
            setattr(self, k, v)
        self.owner, self.numbering = owner, 1
        self.hidden = self.renumbered = False
        self.rights = Obj()
        self.likes, self.faces, self.best, self.comments = {}, {}, {}, []
        self.count()

    @classmethod
    def read(cls, id, o, known):
        l = cls(id)
        for k, v in cls.TEXTS.items():
            setattr(l, k, o.str(k, v))
        for k, v in cls.NUMBERS.items():
            setattr(l, k, o.long(k, v))
        l.rated = max(-1, min(5, l.rated))
        l.suggest = max(-1, min(5, l.suggest))       # how hard its creator says it is: shown until players vote, never worth stars
        l.version = l.version if version(l.version) else OLDEST
        if l.numbering < 1:                          # the game was renumbered from 0.0.12 to 0.0.1, and every level from before stays playable
            l.numbering, l.renumbered = 1, l.version != OLDEST
            l.version = OLDEST
        l.hidden = o.yes("hidden")
        l.rights = o.sub("rights")                   # from when a song belonged to one level
        l.likes = {k: o.sub("likes").int(k) for k in o.sub("likes") if k in known and o.sub("likes").int(k) in (1, -1)}
        l.faces = {k: o.sub("faces").int(k) for k in o.sub("faces") if k in known and 0 <= o.sub("faces").int(k, -1) <= 5}
        for k, v in o.sub("best").items():
            if k not in known:
                continue
            q = v if isinstance(v, Obj) else Obj(percent=v)      # older servers kept only the percentage
            l.best[k] = dict(percent=max(0, min(100, q.int("percent"))), score=q.int("score"), hitsLeft=max(-1, min(20, q.int("hitsLeft", -1))), at=q.long("at"))
        for c in o.list("comments"):
            if isinstance(c, Obj) and c.str("who") in known:
                l.comments.append(dict(id=c.int("id"), who=c.str("who"), text=clean(c.str("text"), 100), percent=c.int("percent"), at=c.long("at"),
                                       likes=[x for x in c.list("likes") if isinstance(x, str) and x in known]))
        l.count()
        return l

    def dump(self):
        o = {k: getattr(self, k) for k in list(self.TEXTS) + list(self.NUMBERS)}
        o.update(hidden=self.hidden, likes=self.likes, faces=self.faces, best=self.best, comments=self.comments)
        return o

    def count(self):
        self.up = sum(v > 0 for v in self.likes.values())
        self.down = len(self.likes) - self.up
        self.votes = [0] * 6
        for f in self.faces.values():
            self.votes[f] += 1

    @property
    def face(self):
        """The owner's word, or else the face most players voted for; between two, the easier one."""
        if self.rated >= 0:
            return self.rated
        most = max(self.votes)
        return self.votes.index(most) if most else -1

    @property
    def stars(self):
        return STARS[self.rated] if self.rated >= 0 else 0


class Track:
    """A song in the library. Its file is songs/SHA.type, stored once however many levels use it."""
    TEXTS = dict(type="", music="", title="?", artist="?", owner="", rights="", note="")
    NUMBERS = dict(bytes=0, song=0, at=0)

    def __init__(self, sha, **kw):
        self.sha, self.listed, self.seconds, self.clip = sha, True, 0, ["", 0, 0]
        for k, v in dict(self.TEXTS, **self.NUMBERS).items():
            setattr(self, k, v)
        vars(self).update(kw)

    @classmethod
    def read(cls, sha, o):
        t = cls(sha, listed=o.yes("listed"), seconds=o.num("seconds"))
        for k, v in cls.TEXTS.items():
            setattr(t, k, o.str(k, v))
        for k, v in cls.NUMBERS.items():
            setattr(t, k, o.long(k, v))
        c = o.list("clip")
        ok = len(c) == 3 and isinstance(c[0], str) and re.fullmatch("([0-9a-f]{2}){0,200}", c[0]) and all(type(x) is int for x in c[1:]) and 0 <= c[1] < c[2] <= t.bytes
        t.clip = c if ok else ["", 0, t.bytes]
        return t

    def dump(self):
        return dict({k: getattr(self, k) for k in [*self.TEXTS, *self.NUMBERS, "listed", "seconds"]}, clip=list(self.clip))


class Settings:
    FIELDS = dict(name="Arrowythm Official Server", message="WELCOME!", port=7777, openToInternet=False, trustProxy=False, signUps=True, uploads=True,
                  ownerNeeds2fa=True, serverMb=1024, playerMb=50, maxAccounts=100000, certificate="", certificatePassword="",
                  songs=True, limits=2, arrows=0,
                  maintenance=False, autoBackup=True, openPanel=True, panelPort=7788, adminPort=7778, words=[])

    def __init__(self, o):
        for k, v in self.FIELDS.items():
            got = o.yes(k, v) if isinstance(v, bool) else o.long(k, v) if isinstance(v, int) else [w for w in o.list(k) if isinstance(w, str)] if isinstance(v, list) else o.str(k, v)
            setattr(self, k, got)
        if "limits" not in o and self.playerMb == 20:
            self.playerMb = self.FIELDS["playerMb"]  # 20 was the first default

    def dump(self):
        return {k: getattr(self, k) for k in self.FIELDS}


def write_file(path, text):
    """Written to a spare file first, so a crash cannot ruin it. The version before stays as .bak."""
    with open(path + ".tmp", "w", encoding="utf-8", newline="") as f:
        f.write(text)
        f.flush()
        os.fsync(f.fileno())
    if os.path.exists(path):
        try:
            if os.path.exists(path + ".bak"):
                os.remove(path + ".bak")
            os.link(path, path + ".bak")
        except OSError:
            shutil.copyfile(path, path + ".bak")
    os.replace(path + ".tmp", path)


def read_records(folder):
    for f in sorted(glob.glob(os.path.join(glob.escape(folder), "*.json"))):
        for file in (f, f + ".bak"):
            try:
                with open(file, encoding="utf-8") as h:
                    o = read_json(h.read())
                if isinstance(o, Obj):
                    yield os.path.basename(f)[:-5], o
                    break
            except (OSError, ValueError):
                continue


class Store:
    """Everything lives in memory, and each record is also one small file. The files are the ones the in-game server used."""

    def __init__(self, folder):
        self.dir = folder
        for d in ("", *FOLDERS, "backups", "songs"):
            os.makedirs(os.path.join(folder, d), exist_ok=True)
        if os.name == "posix":
            os.chmod(folder, 0o700)                 # nobody else on this computer may look
        self.fresh = self.take_in()                  # an import or a backup may bring levels with old arrows
        f = self.path("settings.json")
        o = Obj()
        if os.path.exists(f):
            with open(f, encoding="utf-8") as h:
                try:
                    o = read_json(h.read())
                except ValueError as e:
                    raise SystemExit("settings.json is broken (%s).\nFix or delete this file, then start again: %s" % (e, f))
        self.set = Settings(o if isinstance(o, Obj) else Obj())
        self.accounts, self.by_name, self.by_token = {}, {}, {}
        self.used, self.used_total = collections.Counter(), 0
        self.dirty, self.writing, self.notes, self.lines = {}, {}, [], []
        self.disk = threading.Lock()
        for _, o in read_records(self.path("accounts")):
            a = Account.read(o)
            if a and a.name not in self.by_name:
                self.accounts[a.id] = self.by_name[a.name] = a
                for t in a.tokens:
                    self.by_token[t] = a
        self.setup_code = None
        self.check_setup_code()
        write_file(f, json.dumps(self.set.dump(), indent=1))
        self.panel_key = self.keep_secret("panel-key.txt", new_token)

    def path(self, *p):
        return os.path.join(self.dir, *p)

    def keep_secret(self, name, make):
        f = self.path(name)
        try:
            with open(f, encoding="utf-8") as h:
                s = h.read().strip()
            if len(s) >= 20:
                return s
        except OSError:
            pass
        s = make()
        write_file(f, s)
        return s

    def check_setup_code(self):
        """The code that makes the first owner. It exists only while there is no owner."""
        if any(a.owner for a in self.accounts.values()):
            self.setup_code = None
            for f in ("owner-setup-code.txt", "owner-setup-code.txt.bak"):
                if os.path.exists(self.path(f)):
                    os.remove(self.path(f))
        elif not self.setup_code:
            self.setup_code = self.keep_secret("owner-setup-code.txt", lambda: secrets.token_urlsafe(18))

    def take_in(self):
        """An import or a restored backup waits in the folder 'incoming' and is moved into place here, before anything is open."""
        inc = self.path("incoming")
        ready = os.path.exists(os.path.join(inc, "ready"))
        if ready:
            for d in FOLDERS:
                if os.path.isdir(os.path.join(inc, d)):
                    shutil.rmtree(self.path(d), ignore_errors=True)
                    os.rename(os.path.join(inc, d), self.path(d))
            for f in os.listdir(inc):
                if f != "ready" and os.path.isfile(os.path.join(inc, f)):
                    os.replace(os.path.join(inc, f), self.path(f))
        shutil.rmtree(inc, ignore_errors=True)
        return ready

    # ------------------------------------------------------------ saving
    def save_settings(self):
        self.dirty["settings.json"] = json.dumps(self.set.dump(), indent=1)

    def keep(self, a):
        if a.id in self.accounts:
            self.dirty[os.path.join("accounts", a.id + ".json")] = write_json(a.dump())

    def keep_text(self, file, text):
        self.dirty[file] = text

    def drop(self, file):
        self.dirty[file] = None

    def read_text(self, file):
        """A file as it is now, even if it has not reached the disk yet."""
        for waiting in (self.dirty, self.writing):
            if file in waiting:
                return waiting[file]
        try:
            with open(self.path(file), encoding="utf-8") as h:
                return h.read()
        except (OSError, ValueError):
            return None

    def log(self, who, what):
        """A line in the log of everything staff do."""
        self.notes.append("%sZ  %s  %s" % (datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%S"), who, "".join(c for c in what if c >= " ")))

    def begin_flush(self):
        """On the server's own thread: takes what is waiting."""
        work, self.writing, self.dirty = self.dirty, dict(self.dirty), {}
        notes, self.notes = self.notes, []
        lines, self.lines = self.lines, []
        return work, notes, lines

    def do_flush(self, job):
        """On any thread: puts it on the disk. Returns what could not be written."""
        work, notes, lines = job
        left = {}
        with self.disk:
            for file, text in work.items():
                f = self.path(file)
                try:
                    if text is None:
                        for x in (f, f + ".bak"):
                            if os.path.exists(x):
                                os.remove(x)
                    else:
                        write_file(f, text)
                except OSError:
                    left[file] = text
            for file, rows in (("staff-log.txt", notes), ("server-log.txt", lines)):
                if rows:
                    try:
                        if os.path.exists(self.path(file)) and os.path.getsize(self.path(file)) > 4 << 20:
                            os.replace(self.path(file), self.path(file + ".old"))
                        with open(self.path(file), "a", encoding="utf-8") as h:
                            h.write("\n".join(rows) + "\n")
                    except OSError:
                        pass
        return left

    def end_flush(self, left):
        self.writing = {}
        for k, v in left.items():                   # full disk: try again later
            self.dirty.setdefault(k, v)

    def tail(self, file, n):
        try:
            with open(self.path(file), "rb") as h:
                h.seek(0, 2)
                h.seek(max(0, h.tell() - n * 300))
                return h.read().decode("utf-8", "replace").splitlines()[-n:]
        except OSError:
            return []

    # ----------------------------------------------------------- backups
    def backup(self, kind="backup"):
        base = "%s-%s" % (kind, datetime.datetime.now().strftime("%Y%m%d-%H%M%S"))
        name, n = base + ".zip", 2
        while os.path.exists(self.path("backups", name)):
            name, n = "%s-%d.zip" % (base, n), n + 1
        out = self.path("backups", name)
        with self.disk:
            with zipfile.ZipFile(out + ".tmp", "w", zipfile.ZIP_DEFLATED) as z:
                for d in FOLDERS:
                    for f in sorted(os.listdir(self.path(d))):
                        if f.endswith((".json", ".level")):
                            z.write(self.path(d, f), d + "/" + f)
                for f in ("settings.json", "blocked.json", "staff-log.txt", "server-key.pem"):
                    if os.path.exists(self.path(f)):
                        z.write(self.path(f), f)
            os.replace(out + ".tmp", out)
        old = sorted(b for b in os.listdir(self.path("backups")) if b.startswith("auto-") and b.endswith(".zip"))
        for b in old[:-7]:
            os.remove(self.path("backups", b))
        return name

    def backups(self):
        rows = []
        for f in os.listdir(self.path("backups")):
            if BACKUP.fullmatch(f):
                s = os.stat(self.path("backups", f))
                rows.append(dict(name=f, bytes=s.st_size, at=int(s.st_mtime * 1000)))
        return sorted(rows, key=lambda r: (-r["at"], r["name"]))

    def _incoming(self):
        inc = self.path("incoming")
        shutil.rmtree(inc, ignore_errors=True)
        for d in FOLDERS:
            os.makedirs(os.path.join(inc, d))
        return inc

    def stage_backup(self, name):
        """Accounts, levels and blocks come back. The settings and the server's key stay as they are now."""
        inc = self._incoming()
        with zipfile.ZipFile(self.path("backups", name)) as z:
            for i in z.infolist():
                if (RECORD.fullmatch(i.filename) or i.filename == "blocked.json") and i.file_size <= 32 << 20:
                    with z.open(i) as src, open(os.path.join(inc, *i.filename.split("/")), "wb") as dst:
                        shutil.copyfileobj(src, dst)
        open(os.path.join(inc, "ready"), "w").close()

    def stage_folder(self, src):
        """Copies the data of the server inside the game. The original is only read."""
        inc = self._incoming()
        for d in ("accounts", "levels"):
            for f in os.listdir(os.path.join(src, d)) if os.path.isdir(os.path.join(src, d)) else []:
                p = os.path.join(src, d, f)
                if RECORD.fullmatch(d + "/" + f) and os.path.isfile(p) and not os.path.islink(p):
                    shutil.copyfile(p, os.path.join(inc, d, f))
        for f in ("settings.json", "staff-log.txt", "server-key.pfx", "server-key.pem"):
            p = os.path.join(src, f)
            if os.path.isfile(p) and not os.path.islink(p):
                shutil.copyfile(p, os.path.join(inc, f))
        open(os.path.join(inc, "ready"), "w").close()


BACKUP = re.compile(r"(backup|auto|before-restore|before-import|before-arrows|before-numbers)-\d{8}-\d{6}(-\d+)?\.zip")
FOLDERS = ("accounts", "levels", "trash", "tracks")
RECORD = re.compile(r"(accounts|levels|trash)/[a-z0-9]{1,32}\.(json|level)|tracks/[0-9a-f]{64}\.json")


def game_servers():
    """Folders where the server inside the game keeps its data."""
    home = os.path.expanduser("~")
    roots = [home + "/Library/Application Support/*", home + "/AppData/LocalLow/*", home + "/.config/unity3d/*"]
    found = []
    for r in roots:
        for f in glob.glob(r + "/*/my-server"):
            a, l = len(glob.glob(glob.escape(f) + "/accounts/*.json")), len(glob.glob(glob.escape(f) + "/levels/*.level"))
            if a:
                found.append((f, a, l))
    return found


# ---------------------------------------------------------------- https
def openssl(*args):
    try:
        r = subprocess.run(["openssl", *args], stdin=subprocess.DEVNULL, capture_output=True, timeout=60)
    except (OSError, subprocess.TimeoutExpired):
        raise SystemExit("To open the server to the internet, the program 'openssl' is needed to make its key. Install it, or put your own certificate in settings.json.")
    return r.stdout if r.returncode == 0 else None


def pem_of(pfx, password):
    for more in ([], ["-legacy"]):
        out = openssl("pkcs12", "-in", pfx, "-nodes", "-passin", "pass:" + password, *more)
        if out and b"PRIVATE KEY" in out:
            return out.decode("ascii", "replace")
    raise SystemExit("The certificate file could not be opened: " + pfx)


def certificate(store):
    """(context, fingerprint), or (None, "") for a server that only this computer can reach."""
    s = store.set
    if s.certificate:
        file, password = os.path.join(store.dir, os.path.expanduser(s.certificate)), s.certificatePassword
        if file.lower().endswith((".pfx", ".p12")):
            text = pem_of(file, password)
            file, password = store.path("certificate.pem"), ""
            write_file(file, text)
    elif s.openToInternet:                           # never let passwords cross the internet unlocked
        file, password = store.path("server-key.pem"), ""
        if not os.path.exists(file):
            if os.path.exists(store.path("server-key.pfx")):      # the key players' games already remember
                write_file(file, pem_of(store.path("server-key.pfx"), ""))
            else:
                key, crt = store.path("k.tmp"), store.path("c.tmp")
                done = openssl("req", "-x509", "-newkey", "rsa:2048", "-sha256", "-nodes", "-days", "7300", "-subj", "/CN=Arrowythm server", "-keyout", key, "-out", crt)
                if done is None:
                    raise SystemExit("openssl could not make a key for this server.")
                with open(key) as a, open(crt) as b:
                    write_file(file, a.read() + b.read())
                os.remove(key)
                os.remove(crt)
    else:
        return None, ""
    ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    ctx.minimum_version = ssl.TLSVersion.TLSv1_2
    ctx.load_cert_chain(file, password=password or "")
    with open(file) as h:
        pem = h.read()
    first = pem[pem.index("-----BEGIN CERTIFICATE-----"):]
    first = first[:first.index("-----END CERTIFICATE-----") + 25]
    return ctx, hashlib.sha256(ssl.PEM_cert_to_DER_cert(first)).hexdigest().upper()


# ---------------------------------------------------------------- the network
class Req:
    __slots__ = ("method", "path", "query", "head", "address", "token", "body")


def parse_head(raw):
    rows = raw.decode("ascii", "replace")[:-4].split("\r\n")
    first = rows[0].split(" ")
    if len(first) != 3 or first[2] not in ("HTTP/1.1", "HTTP/1.0") or not first[1].startswith("/") or len(first[1]) > 1024 or first[0] not in ("GET", "POST", "DELETE"):
        raise ValueError
    head = {}
    for row in rows[1:]:
        at = row.find(":")
        if at <= 0 or len(head) > 60 or "\r" in row or "\n" in row or row[at - 1] == " " or row[0] in " \t":
            raise ValueError
        name = row[:at].lower()
        if name in head and name in ("content-length", "authorization", "host"):
            raise ValueError
        head[name] = row[at + 1:].strip()
    if "transfer-encoding" in head or "expect" in head:      # two ways to say how long a body is invite tricks
        raise ValueError
    r = Req()
    r.method, r.head, r.body, r.query, r.token = first[0], head, Obj(), {}, None
    r.path, _, q = first[1].partition("?")
    for part in q.split("&")[:12]:
        k, eq, v = part.partition("=")
        if k and eq:
            r.query[urllib.parse.unquote(k)] = urllib.parse.unquote_plus(v)
    auth = head.get("authorization", "")
    if auth.startswith("Bearer ") and len(auth) < 100:
        r.token = auth[7:]
    return r


def shorten(address):
    """One home usually owns a whole /64 of IPv6 addresses, so those count as one."""
    a = ipaddress.ip_address(address.split("%")[0])
    if a.version == 6 and a.ipv4_mapped:
        a = a.ipv4_mapped
    if a.version == 4 or a.is_loopback:
        return str(a)
    return str(ipaddress.ip_network((a, 64), strict=False))


def is_local(who):
    return who in ("127.0.0.1", "::1")


class Door:
    """A very small web server that only speaks JSON and gives nobody more than their share."""
    HEAD, MOST, EACH, KEEP = 8192, 600, 16, 200
    BODY, LEVEL = 64 * 1024, 2 * 1024 * 1024         # only a level may be large

    def __init__(self, host, port, handler, ctx=None, guard=True, proxy=False, raw=lambda r, size: None, log=lambda s: None, blocked=lambda who: False, event=lambda *a: None):
        self.host, self.port, self.handler, self.ctx, self.guard, self.proxy = host, port, handler, ctx, guard, proxy
        self.raw = raw                               # takes a song that is coming in, or gives None for every other visit
        self.log, self.blocked, self.event = log, blocked, event
        self.open, self.total = collections.Counter(), 0
        self.asks, self.doors, self.strikes = Limiter(60, 12), Limiter(40, 8), Limiter(60, 0.5)
        self.jail, self.tasks = {}, set()
        self.answered = self.refused = 0
        self.tunnel = 0                              # when a visit last came through a tunnel or proxy that is not trusted yet
        self.ear = None

    async def start(self):
        s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        if os.name == "posix":
            s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        try:
            with socket.create_connection(("127.0.0.1", self.port), 0.5):
                raise OSError("in use")              # some systems would let two programs share the port
        except (ConnectionRefusedError, socket.timeout):
            pass
        s.bind((self.host, self.port))
        s.listen(256)
        s.setblocking(False)
        self.ear = s
        self.main = asyncio.ensure_future(self.listen())

    async def stop(self):
        if self.ear:
            self.main.cancel()
            self.ear.close()
            if self.tasks:
                await asyncio.wait(self.tasks, timeout=1.5)
            for t in list(self.tasks):
                t.cancel()

    async def listen(self):
        loop = asyncio.get_running_loop()
        while True:
            try:
                c, addr = await loop.sock_accept(self.ear)
            except asyncio.CancelledError:
                raise
            except OSError:
                await asyncio.sleep(0.05)
                continue
            who = addr[0]
            proxy = self.proxy and is_local(who)     # behind a proxy every visitor comes from one place
            ok = self.total < self.MOST and (proxy or not self.guard or self.open[who] < self.EACH and not self.jailed(who) and not self.blocked(who) and self.doors.take(who))
            if not ok:
                if not self.open[who]:
                    del self.open[who]
                self.refused += 1
                self.event("too many connections", who)
                c.close()
                continue
            self.open[who] += 1
            self.total += 1
            t = asyncio.ensure_future(self.visit(c, who))
            self.tasks.add(t)
            t.add_done_callback(self.tasks.discard)

    async def visit(self, c, who):
        writer = None
        try:
            loop = asyncio.get_running_loop()
            c.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
            reader = asyncio.StreamReader(limit=self.HEAD, loop=loop)
            proto = asyncio.StreamReaderProtocol(reader, loop=loop)
            transport, _ = await loop.connect_accepted_socket(lambda: proto, c, ssl=self.ctx, ssl_handshake_timeout=6 if self.ctx else None)
            writer = asyncio.StreamWriter(transport, proto, reader, loop)
            await self.serve(reader, writer, who)
        except (OSError, EOFError, asyncio.TimeoutError, asyncio.CancelledError):
            pass                                     # a broken connection is not news
        except Exception as e:
            self.log("ERROR in a connection: %r" % e)
        finally:
            if writer:
                try:
                    writer.close()
                    await asyncio.wait_for(writer.wait_closed(), 4)
                except (OSError, asyncio.TimeoutError, asyncio.CancelledError):
                    pass
                writer.transport.abort()
            else:
                c.close()
            self.total -= 1
            self.open[who] -= 1
            if self.open[who] <= 0:
                del self.open[who]

    def jailed(self, who):
        return self.jail.get(who, 0) > now()

    def strike(self, who):
        """Keep ignoring the limits and the door stays shut for a minute."""
        self.refused += 1
        if self.strikes.take(who):
            return
        if len(self.jail) > 20000:
            self.jail.clear()
        if not self.jailed(who):
            self.log("shut out for a minute: " + who)
            self.event("shut out", who, "too many requests")
        self.jail[who] = now() + 60000

    def sweep(self):
        for l in (self.asks, self.doors, self.strikes):
            l.sweep()
        for k in [k for k, t in self.jail.items() if t < now()]:
            del self.jail[k]

    async def serve(self, reader, writer, who):
        for n in range(self.KEEP):
            try:
                raw = await asyncio.wait_for(reader.readuntil(b"\r\n\r\n"), 6 if n == 0 else 20)      # the whole head must arrive in time
            except asyncio.LimitOverrunError:
                return await self.reply(writer, 431, err("too_big", "REQUEST TOO LARGE."), False)
            if len(raw) > self.HEAD:
                return await self.reply(writer, 431, err("too_big", "REQUEST TOO LARGE."), False)
            try:
                r = parse_head(raw)
            except ValueError:
                return await self.reply(writer, 400, err("bad_request", "THAT REQUEST MAKES NO SENSE."), False)
            r.address = who
            if self.proxy and is_local(who) and "x-forwarded-for" in r.head:
                try:
                    r.address = shorten(r.head["x-forwarded-for"].split(",")[-1].strip())
                except ValueError:
                    pass
            elif is_local(who) and ("x-forwarded-for" in r.head or "cf-connecting-ip" in r.head):
                self.tunnel = now()
            text = r.head.get("content-length", "0")
            most = self.LEVEL if not self.guard or r.path.rstrip("/") == "/v1/levels" else self.BODY
            song = self.guard and r.method == "POST" and r.path == "/v1/songs/data"
            if song:
                most = SONG_MOST
            size = int(text) if re.fullmatch("[0-9]{1,9}", text) else -1
            if not 0 <= size <= most:
                return await self.reply(writer, 413, err("too_big", "REQUEST TOO LARGE."), False)
            if self.guard:                           # checked before the body is read
                if self.blocked(r.address) or self.jailed(r.address) and r.address != who:
                    self.refused += 1
                    return await self.reply(writer, 403, err("blocked", "THIS SERVER DOES NOT TAKE VISITS FROM YOU."), False)
                if not self.asks.take(r.address, 1 if song else 1 + size / 200000):
                    self.strike(r.address)
                    return await self.reply(writer, 429, err("slow_down", SLOW), False)
            if song:
                return await self.take_song(r, reader, writer, size)
            body = await asyncio.wait_for(reader.readexactly(size), 5 + size / 20000) if size else b""
            stay = "close" not in r.head.get("connection", "").lower() and n < self.KEEP - 1
            status = 200
            try:
                if size:
                    if not r.head.get("content-type", "").lower().startswith("application/json"):
                        raise ApiError(415, "not_json", "ONLY JSON IS UNDERSTOOD HERE.")
                    try:
                        r.body = read_json(body.decode("utf-8"))
                    except ValueError:
                        r.body = None
                    if not isinstance(r.body, Obj):
                        raise ApiError(400, "bad_request", "THAT REQUEST MAKES NO SENSE.")
                answer = await self.handler(r)
                if isinstance(answer, FileAnswer):
                    self.answered += 1
                    return await self.send_file(writer, answer)
                answer = write_json(answer)
            except ApiError as e:
                status, answer = e.status, write_json(err(e.code, e.words))
            except Exception:                        # details stay in the log
                status, answer = 500, write_json(err("oops", "THE SERVER TRIPPED. TRY AGAIN."))
                self.log("ERROR " + r.method + " " + r.path + ": " + traceback.format_exc())
            self.answered += 1
            await self.reply(writer, status, answer, stay)
            if not stay:
                return

    @staticmethod
    def patience(size):
        """Seconds a song may take: at least 32 KB each second."""
        return 30 + size / 32768

    async def take_song(self, r, reader, writer, size):
        left, status = size, 200
        try:
            job = self.raw(r, size)                  # refuses before anything is read
            try:
                end = time.monotonic() + self.patience(size)
                while left:
                    if time.monotonic() > end:
                        raise ApiError(408, "too_slow", "THAT TOOK TOO LONG. TRY AGAIN.")
                    part = await asyncio.wait_for(reader.read(min(65536, left)), 20)
                    if not part:
                        return
                    left -= len(part)
                    job.write(part)
                answer = await job.finish()
            finally:
                job.close()
        except ApiError as e:
            status, answer = e.status, err(e.code, e.words)
        except OSError as e:
            if left and not isinstance(e, FileNotFoundError) and e.errno != 28:
                raise
            status, answer = 507, err("server_full", "THIS SERVER'S STORAGE IS FULL.")
            self.log("ERROR storing a song: %s" % e)
        self.answered += 1
        await self.reply(writer, status, answer, False)
        end = time.monotonic() + 5                   # lets a visitor who is still sending hear the answer
        while left and time.monotonic() < end:
            part = await asyncio.wait_for(reader.read(65536), 5)
            if not part:
                return
            left -= len(part)

    async def send_file(self, writer, answer):
        try:
            with open(answer.path, "rb") as f:
                writer.write(("HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Length: %d\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\n"
                              "Content-Disposition: attachment\r\nContent-Security-Policy: default-src 'none'\r\nConnection: close\r\n\r\n" % answer.size).encode("ascii"))
                writer.write(answer.head)
                f.seek(answer.at)
                left, end = answer.size - len(answer.head), time.monotonic() + self.patience(answer.size)
                while time.monotonic() < end:
                    part = f.read(min(65536, left))
                    if not part:
                        return
                    left -= len(part)
                    writer.write(part)
                    await asyncio.wait_for(writer.drain(), 20)
            writer.transport.abort()                 # too slow
        except (ConnectionError, asyncio.TimeoutError):
            writer.transport.abort()                 # the player left
        finally:
            answer.done()

    async def reply(self, writer, status, answer, stay):
        body = (answer if isinstance(answer, str) else write_json(answer)).encode("ascii")
        writer.write(("HTTP/1.1 %d %s\r\nContent-Type: application/json\r\nContent-Length: %d\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\n"
                      "Content-Security-Policy: default-src 'none'\r\nConnection: %s\r\n\r\n" % (status, "OK" if status < 300 else "No", len(body), "keep-alive" if stay else "close")).encode("ascii") + body)
        await asyncio.wait_for(writer.drain(), 20)


def err(code, words):
    return {"error": code, "message": words}


# ---------------------------------------------------------------- what the game can ask
def wrong():
    return ApiError(401, "wrong", "WRONG NAME OR PASSWORD.")


def not_found():
    return ApiError(404, "not_found", "NOTHING HERE.")


def ban_error(a):
    left = a.banUntil - now()
    return ApiError(403, "banned", "THIS ACCOUNT IS BANNED" + ("" if left > 3650 * DAY else " FOR %d MORE HOURS" % max(1, left // 3600000)) + (": " + a.banWhy if a.banWhy else "."))


def page_of(r):
    s = r.query.get("page", "")
    return min(100000, int(s)) if re.fullmatch("[0-9]{1,6}", s) else 0


def good_name(name):
    name = up((name or "").strip())
    if not 3 <= len(name) <= 15 or any(c not in LETTERS for c in name) or not any(c.isalnum() for c in name):
        raise ApiError(400, "bad_name", "NAMES ARE 3 TO 15 LETTERS, NUMBERS, - OR .")
    return name


def good_password(p, name):
    if p is None or len(p) < 8:
        raise ApiError(400, "weak_password", "USE AT LEAST 8 LETTERS IN YOUR PASSWORD.")
    if len(p) > 128:
        raise ApiError(400, "weak_password", "THAT PASSWORD IS TOO LONG.")
    if p.lower() in COMMON or p.lower() == name.lower() or len(set(p)) < 4:
        raise ApiError(400, "weak_password", "THAT PASSWORD IS TOO EASY TO GUESS.")
    return p


class Fighter:
    def __init__(self, who):
        self.who, self.seen = who, now()
        self.ready = self.dead = self.done = self.left = False
        self.at, self.hp, self.score, self.combo, self.change = 0, 100, 0, 0, 0


class Duel:
    def __init__(self, a):
        self.id, self.seed, self.made = new_id(), secrets.randbelow(1 << 30), now()
        self.a, self.b, self.winner = Fighter(a), None, None
        self.code = self.level = self.why = ""
        self.least, self.rated, self.start, self.over = 60, False, 0, 0

    def of(self, x):
        return self.a if self.a.who is x else self.b

    def against(self, f):
        return self.b if f is self.a else self.a


class SongJob:
    """One song on its way in. It only gets its real name once it is complete and checked."""

    def __init__(self, server, a, o, address):
        self.g, self.a, self.o = server, a, o
        self.path = server.store.path("songs", new_id(16) + ".part")
        self.file, self.hash = open(self.path, "wb"), hashlib.sha256()
        server.sending[a.id] = (o["bytes"], address)

    def write(self, part):
        self.file.write(part)
        self.hash.update(part)

    async def finish(self):
        self.file.close()
        g, o = self.g, self.o
        if self.hash.hexdigest() != o["sha"]:
            raise ApiError(400, "bad_song", "THE SONG DID NOT ARRIVE WHOLE. TRY AGAIN.")
        try:
            o.update(await asyncio.get_running_loop().run_in_executor(g.audio_pool, Audio.check, self.path, o["type"]))
        except ValueError as e:
            raise ApiError(400, "bad_song", "THAT IS NOT A SONG THE GAME CAN PLAY: %s." % clean(str(e), 60))
        if self.a.banned:
            raise ban_error(self.a)
        same = g.songs.get(o["sha"]) or g.music.get(o["music"])      # the same sound, even when its title or picture inside the file differ
        if same:
            return g.claim(self.a, same, o)
        g.song_room(self.a, o)                       # much can change while a song is on its way
        t = Track(o["sha"], owner=self.a.id, **dict({k: v for k, v in o.items() if k != "sha"}, at=now()))
        os.replace(self.path, g.song_path(t))
        g.add_track(t)
        g.keep_track(t)
        g.log("new song: %s by %s, from %s" % (t.title, t.artist, self.a.name))
        return {"have": False, "song": g.track_card(t)}

    def close(self):
        self.file.close()
        self.g.sending.pop(self.a.id, None)
        if os.path.exists(self.path):
            os.remove(self.path)


class GameServer:
    PAGE, SONGS, TALK, ROWS = 6, 8, 300, 8                   # levels on a page; comments a level keeps; rows of a leaderboard
    QUIET, LOADING, COUNTDOWN, LINGER = 8000, 25000, 5000, 60000
    HURRY = 3                                        # seconds a run may arrive too early, for slow connections

    def __init__(self, folder, say=lambda s: None):
        self.store = s = Store(folder)
        self.set = s.set
        self.say = say
        self.started = now()
        self.recent = collections.deque(maxlen=400)              # server log, newest last
        self.events = collections.deque(maxlen=200)              # security events, newest last
        self.history = collections.deque(maxlen=360)             # one sample every ten seconds
        self.last_counts = (0, 0)
        self.workers = max(1, min(4, (os.cpu_count() or 2) // 2))
        self.heavy_pool = concurrent.futures.ThreadPoolExecutor(self.workers, "password")
        self.disk_pool = concurrent.futures.ThreadPoolExecutor(1, "disk")
        self.heavy_waiting = 0
        self.sign_ins, self.sign_ups, self.edits = Limiter(10, 1 / 20), Limiter(3, 1 / 1200), Limiter(20, 0.2)
        self.uploads, self.talk, self.taps, self.daily = Limiter(6, 1 / 300), Limiter(4, 1 / 15), Limiter(30, 0.5), Limiter(1, 1 / 86400)
        self.pairs, self.codes, self.starts = Limiter(3, 1 / 14400), Limiter(10, 0.1), Limiter(10, 0.2)
        self.limiters = [self.sign_ins, self.sign_ups, self.edits, self.uploads, self.talk, self.taps, self.daily, self.pairs, self.codes, self.starts]
        self.misses, self.playing, self.here, self.online, self.counted = {}, {}, {}, 0, 0
        self.levels, self.touched, self.shelves = {}, set(), {}
        self.stars, self.runs, self.boards = collections.Counter(), {}, {}
        self.duels, self.hosted, self.seekers = {}, {}, {}
        self.blocks = {}
        o = Obj()
        try:
            o = read_json(s.read_text("blocked.json") or "{}")
        except ValueError:
            pass
        for k in o:
            self.blocks[k] = dict(until=o.sub(k).long("until"), why=o.sub(k).str("why", ""), at=o.sub(k).long("at"))
        self.learn_words()
        self.songs, self.music, self.offers = {}, {}, {}         # the library by file; by sound; and songs about to be sent
        self.uses = collections.defaultdict(set)     # the levels that use each song
        self.racks = {}
        self.sending, self.getting = {}, collections.Counter()
        self.song_tries, self.song_mb = Limiter(20, 1 / 30), Limiter(300, 1 / 30)      # uploads by player, and MB by address
        self.song_gets, self.clip_gets, self.get_mb = Limiter(12, 1 / 30), Limiter(40, 1), Limiter(500, 1)
        self.limiters += [self.song_tries, self.song_mb, self.song_gets, self.clip_gets, self.get_mb]
        self.audio_pool = concurrent.futures.ThreadPoolExecutor(2, "audio")
        try:
            self.song_blocks = [b for b in read_json(s.read_text("songs-blocked.json") or "[]") if isinstance(b, Obj)]
        except ValueError:
            self.song_blocks = []
        files = {}
        for f in sorted(os.listdir(s.path("songs"))):
            sha, kind, old = (f.split(".") + ["", ""])[:3]
            if kind in ("mp3", "ogg", "wav") and SHA.fullmatch(sha) and old in ("", "old"):
                files[sha] = f
            else:
                os.remove(s.path("songs", f))        # half a song, from when the server was stopped
        for sha, o in read_records(s.path("tracks")):
            t = Track.read(sha, o)
            if files.get(sha, "").startswith(sha + "." + t.type) and os.path.getsize(s.path("songs", files[sha])) == t.bytes and not self.song_blocked(sha, t.song, t.music):
                if t.owner not in s.accounts:
                    t.owner, t.listed = "", False
                self.add_track(t)
            else:
                s.drop(os.path.join("tracks", sha + ".json"))
        self.binned = self.songs_in_bin()
        for id, o in read_records(s.path("levels")):
            l = Level.read(id, o, s.accounts)
            if RECORD.fullmatch("levels/%s.json" % id) and l.owner in s.accounts and os.path.exists(s.path("levels", id + ".level")):
                if l.songFile in files and l.songFile not in self.songs:
                    self.adopt(l, files[l.songFile])
                self.add_level(l)
        for sha, f in files.items():                 # a restored backup may lack songs that came later: they wait 30 days, in case it is undone
            p = s.path("songs", f)
            if sha in self.songs:
                if f.endswith(".old"):
                    os.replace(p, p[:-4])
            elif not f.endswith(".old"):
                os.utime(p)
                os.replace(p, p + ".old")
        for sha in list(self.songs):
            self.settle(sha)                         # deletes what nothing uses
        self.door = self.admin = None
        self.after = None                            # what to do once stopped: "restart" or "stop"
        self.done = asyncio.Event()

    # ------------------------------------------------------- start and stop
    async def start(self):
        loop = asyncio.get_running_loop()
        await loop.run_in_executor(self.heavy_pool, Passwords.tune)
        ctx, self.fingerprint = certificate(self.store)
        await self.new_numbers()
        await self.new_arrows()
        s = self.set
        self.door = Door("0.0.0.0" if s.openToInternet else "127.0.0.1", s.port, self.handle, ctx, True, s.trustProxy, self.song_arrives, self.log, self.blocked, self.event)
        self.admin = Door("127.0.0.1", s.adminPort, self.handle_admin, None, False, log=self.log)
        for d, k in ((self.door, "port"), (self.admin, "adminPort")):
            try:
                await d.start()
            except OverflowError:
                raise SystemExit("The setting %s must be 1 to 65535." % k)
            except OSError as e:
                if e.errno == 13:
                    raise SystemExit("This computer does not allow port %d. Pick another %s in settings.json." % (d.port, k))
                raise SystemExit("Port %d is already in use, so the server cannot open.\n"
                                 "  - If an old copy of the game is open: update it, or turn off RUN MY SERVER HERE in SERVERS.\n"
                                 "  - Or this server is already running in another window.\n"
                                 "  - Or change \"%s\" in %s" % (d.port, k, self.store.path("settings.json")))
        self.clock = asyncio.ensure_future(self.beat())
        self.log("%s is open on port %d%s" % (s.name, s.port, " to the internet" if s.openToInternet else " (this computer only)"))

    async def stop(self):
        self.clock.cancel()
        await asyncio.gather(self.door.stop(), self.admin.stop())
        self.keep_touched()
        await self.flush()
        self.heavy_pool.shutdown(wait=False)

    def finish(self, how):
        self.after = how
        self.done.set()

    def log(self, words):
        line = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S") + "  " + words
        self.recent.append(line)
        self.store.lines.append(line)
        self.say(words)

    def event(self, kind, address="", what=""):
        """Something the security page shows. The same thing over and over is one row with a count."""
        if self.events and (self.events[-1]["kind"], self.events[-1]["address"], self.events[-1]["what"]) == (kind, address, what):
            self.events[-1].update(at=now(), times=self.events[-1]["times"] + 1)
        else:
            self.events.append(dict(kind=kind, address=address, what=what, at=now(), times=1))

    async def flush(self):
        async with self.flushing():
            job = self.store.begin_flush()
            if any(job):
                left = await asyncio.get_running_loop().run_in_executor(self.disk_pool, self.store.do_flush, job)
                self.store.end_flush(left)
                if left:
                    self.log("ERROR saving %d files. Is the disk full?" % len(left))

    def flushing(self):
        if not hasattr(self, "flush_lock"):
            self.flush_lock = asyncio.Lock()
        return self.flush_lock

    async def beat(self):
        beats = 0
        while True:
            await asyncio.sleep(1)
            beats += 1
            try:
                self.duel_beat()
                if beats % 10 == 0:
                    self.keep_touched()
                    self.count_players(True)
                    seen = (self.door.answered, self.door.refused)
                    self.history.append(dict(at=now(), online=self.online, asks=seen[0] - self.last_counts[0], refused=seen[1] - self.last_counts[1]))
                    self.last_counts = seen
                await self.flush()
                if beats % 30 == 0:
                    t = now()
                    for l in self.limiters:
                        l.sweep()
                    self.door.sweep()
                    self.playing = {k: p for k, p in self.playing.items() if p[0] > t - 45000}
                    self.runs = {k: p for k, p in self.runs.items() if p[1] > t - DAY}
                    for k in [k for k, b in self.blocks.items() if b["until"] < t]:
                        del self.blocks[k]
                if beats % 600 == 30:
                    self.empty_trash()
                    if self.set.autoBackup and self.store.accounts and not any(b["at"] > now() - DAY for b in self.store.backups()):
                        self.log("daily backup: " + await self.backup("auto"))
            except Exception:
                self.log("ERROR in the clock: " + traceback.format_exc())

    async def backup(self, kind="backup"):
        self.keep_touched()
        await self.flush()
        return await asyncio.get_running_loop().run_in_executor(self.disk_pool, self.store.backup, kind)

    def empty_trash(self):
        for f in os.listdir(self.store.path("trash")):
            p = self.store.path("trash", f)
            if os.path.getmtime(p) < time.time() - 30 * 86400:
                os.remove(p)
        for f in glob.glob(glob.escape(self.store.path("songs")) + "/*.old"):
            if os.path.getmtime(f) < time.time() - 30 * 86400:
                os.remove(f)
        self.binned = self.songs_in_bin()
        for sha in list(self.songs):
            self.settle(sha)

    # -------------------------------------------------------------- blocks
    def blocked(self, who):
        b = self.blocks.get(who)
        return b is not None and b["until"] > now()

    def learn_words(self):
        words = [re.escape(w) for w in (clean(x, 30) for x in self.set.words) if w]
        self.bad_words = re.compile("(?<![A-Z0-9])(" + "|".join(words) + ")(?![A-Z0-9])") if words else None

    def polite(self, *texts):
        if self.bad_words and any(self.bad_words.search(t) for t in texts):
            raise ApiError(400, "blocked_word", "THIS SERVER DOES NOT ALLOW ONE OF THOSE WORDS.")

    # -------------------------------------------------------------- routes
    def gate(self, r, p):
        if version(self.game_of(r)) is None:
            raise ApiError(400, "bad_version", "THAT GAME VERSION MAKES NO SENSE.")
        if self.set.maintenance and p not in ("/v1/info", "/v1/login"):
            a = self.who(r, False)
            if not (a and a.staff):
                raise ApiError(503, "maintenance", "THIS SERVER IS BEING WORKED ON. COME BACK SOON.")

    async def handle(self, r):
        p = r.path.rstrip("/")
        self.gate(r, p)
        if p == "/v1/levels" or p.startswith("/v1/levels/"):
            return self.handle_levels(r, p)
        if p == "/v1/songs" or p.startswith("/v1/songs/"):
            return self.handle_songs(r, p)
        if p.startswith("/v1/duel/"):
            return self.handle_duels(r, p[9:])
        if r.method == "GET":
            if p == "/v1/info":
                return self.info()
            if p == "/v1/me":
                return self.me(self.who(r))
            if p == "/v1/stars":
                return self.board(None, r)
            if p.startswith("/v1/users/"):
                return self.profile(p[10:])
            if p == "/v1/owner/players":
                self.staff(r)
                return self.staff_players(r)
            if p == "/v1/owner/settings":
                self.owner(r)
                return self.show_settings()
        elif r.method == "POST":
            if p == "/v1/register":
                return await self.register(r)
            if p == "/v1/login":
                return await self.login(r)
            if p == "/v1/ping":
                return self.ping(r)
            if p == "/v1/owner/settings":
                return self.change_settings(self.owner(r), r)
            if p == "/v1/owner/player":
                return self.change_player(self.staff(r), r)
            mine = {"/v1/logout": self.logout, "/v1/logout-all": self.logout_all, "/v1/me": self.edit, "/v1/2fa/confirm": self.confirm_2fa}
            slow = {"/v1/password": self.new_password, "/v1/2fa/start": self.start_2fa, "/v1/2fa/off": self.off_2fa, "/v1/delete-account": self.delete_account}
            if p in mine:
                return mine[p](self.who(r), r)
            if p in slow:
                return await slow[p](self.who(r), r)
        raise not_found()

    # ----------------------------------------------------------- who is it
    def who(self, r, must=True):
        a = None
        if r.token:
            h = digest(r.token)
            a = self.store.by_token.get(h)
            if a and a.tokens.get(h, 0) < now():
                self.forget_token(a, h)
                self.store.keep(a)
                a = None
        if a is None:
            if must:
                raise ApiError(401, "sign_in", "PLEASE SIGN IN.")
            return None
        if a.banned:
            raise ban_error(a)
        return a

    def staff(self, r):
        a = self.who(r)
        if not a.staff:
            raise ApiError(403, "not_allowed", "THAT IS NOT FOR YOU.")
        self.needs_2fa(a)
        return a

    def needs_2fa(self, a):
        if self.set.ownerNeeds2fa and not a.two_step:
            raise ApiError(403, "need_2fa", "TURN ON 2FA FIRST. STAFF TOOLS NEED IT.")

    def owner(self, r):
        a = self.staff(r)
        if not a.owner:
            raise ApiError(403, "not_allowed", "ONLY THE OWNER CAN DO THAT.")
        return a

    def forget_token(self, a, h):
        a.tokens.pop(h, None)
        self.store.by_token.pop(h, None)

    def forget_tokens(self, a, but=None):
        for h in [h for h in a.tokens if h != but]:
            self.forget_token(a, h)

    async def heavy(self, work, *args):
        """Password work is slow on purpose, so only a few run at once and a crowd is turned away."""
        if self.heavy_waiting >= self.workers * 10:
            raise ApiError(503, "busy", "THE SERVER IS BUSY. TRY AGAIN SOON.")
        self.heavy_waiting += 1
        try:
            return await asyncio.get_running_loop().run_in_executor(self.heavy_pool, work, *args)
        finally:
            self.heavy_waiting -= 1

    def limit(self, limiter, who, words=SLOW, cost=1):
        if not limiter.take(who, cost):
            raise ApiError(429, "slow_down", words)

    # ------------------------------------------------------------ accounts
    async def register(self, r):
        s = self.store
        name = good_name(r.body.str("name"))
        password, code = good_password(r.body.str("password"), name), r.body.str("ownerCode")
        if not r.body.yes("terms"):
            raise ApiError(400, "terms", "PLEASE ACCEPT THE TERMS FIRST.")
        self.polite(name)
        owner = bool(code)
        if owner:
            self.limit(self.sign_ins, "setup " + r.address, "TOO MANY TRIES. WAIT A MINUTE.", 2)
            if not s.setup_code or not same(code.strip(), s.setup_code):
                self.event("wrong owner code", r.address, name)
                raise ApiError(403, "bad_code", "THAT OWNER CODE IS WRONG.")
        elif not self.set.signUps:
            raise ApiError(403, "closed", "THIS SERVER IS NOT TAKING NEW PLAYERS.")
        taken = ApiError(409, "name_taken", "THAT NAME IS TAKEN.")
        if len(s.accounts) >= self.set.maxAccounts:
            raise ApiError(403, "full", "THIS SERVER IS FULL.")
        if name in s.by_name:
            raise taken
        if not owner:
            self.limit(self.sign_ups, r.address, "TOO MANY NEW ACCOUNTS FROM HERE. TRY LATER.")
        password = await self.heavy(Passwords.hash, password)
        if name in s.by_name:
            raise taken
        if owner and not s.setup_code:
            raise ApiError(403, "bad_code", "THAT OWNER CODE IS WRONG.")
        a = Account(id=new_id(), name=name, password=password, made=now(), seen=now(), role="owner" if owner else "player", verified=owner)
        s.accounts[a.id] = s.by_name[name] = a
        if owner:
            s.check_setup_code()
            s.log(name, "became the owner")
        self.log("new %s: %s" % (a.role, name))
        self.event("new account", r.address, name)
        return self.sign_in(a)

    def sign_in(self, a):
        if a.banned:
            raise ban_error(a)
        good = sorted((h for h, t in a.tokens.items() if t >= now()), key=lambda h: -a.tokens[h])[:9]
        for h in [h for h in a.tokens if h not in good]:
            self.forget_token(a, h)
        t = new_token()
        a.tokens[digest(t)] = now() + STAY
        self.store.by_token[digest(t)] = a
        a.seen = now()
        self.store.keep(a)
        return {"token": t, "me": self.me(a)}

    @staticmethod
    def code_of(r):
        return up((r.body.str("code") or "").replace(" ", ""))

    async def login(self, r):
        name, password, code = up((r.body.str("name") or "").strip()), r.body.str("password") or "", self.code_of(r)
        self.limit(self.sign_ins, r.address, "TOO MANY TRIES. WAIT A MINUTE.")
        if len(password) > 128 or len(name) > 15:
            raise wrong()
        a = self.store.by_name.get(name)
        stored, key = a.password if a else None, self.miss_key(name, a, r.address)
        self.wait(key)
        ok = await self.heavy(Passwords.check, password, stored)
        if not ok or a.id not in self.store.accounts or a.password != stored:
            self.failed(key, r.address, name)
            raise wrong()
        if a.two_step:                               # only asked once the password is right
            if not code:
                raise ApiError(401, "need_code", "TYPE THE 6 DIGITS FROM YOUR 2FA APP.")
            self.wait(key)
            if not self.check_code(a, code):
                self.failed(key, r.address, name)
                raise ApiError(401, "bad_code", "THAT CODE IS WRONG OR ALREADY USED.")
        if a.banned:
            raise ban_error(a)
        self.misses.pop(name, None)
        self.misses.pop(key, None)
        home = digest(a.id + r.address)
        a.homes = [home] + [h for h in a.homes if h != home][:4]
        return self.sign_in(a)

    # Guessing slows down for the name being guessed, whether or not it exists, wherever the guesses come from.
    # Places the player has signed in from are counted apart, so a stranger cannot lock them out.
    @staticmethod
    def miss_key(name, a, address):
        return name + " " + address if a and digest(a.id + address) in a.homes else name

    def wait(self, key):
        n, at = self.misses.get(key, (0, 0))
        if n < 6:
            return
        pause = min(900000, 5000 * 2 ** min(20, n - 6)) - (now() - at)
        if pause > 0:
            raise ApiError(429, "locked", "TOO MANY WRONG TRIES. WAIT %d SECONDS." % (pause // 1000 + 1))

    def failed(self, key, address, name):
        self.event("wrong password", address, name)
        if len(self.misses) > 20000:
            self.misses = {k: m for k, m in self.misses.items() if m[1] > now() - 3600000}
        if len(self.misses) > 40000:
            self.misses.clear()
        n, at = self.misses.get(key, (0, 0))
        self.misses[key] = (1 if now() - at > 3600000 else n + 1, now())

    def check_code(self, a, code):
        """Six digits from the app, or one of the recovery codes, which each work once."""
        step = find_step(a.secret, code, a.lastStep) if len(code) == 6 else 0
        if step:
            a.lastStep = step
        elif len(code) == 10 and digest(code) in a.recovery:
            a.recovery.remove(digest(code))
        else:
            return False
        self.store.keep(a)
        return True

    def logout(self, a, r):
        self.forget_token(a, digest(r.token))
        self.store.keep(a)
        return {"ok": True}

    def logout_all(self, a, r):
        self.forget_tokens(a)
        self.store.keep(a)
        return {"ok": True}

    async def prove(self, a, r):
        """Anything that could lock the real player out asks for the password again, and the 2FA code if there is one."""
        password, code, stored, key = r.body.str("password") or "", self.code_of(r), a.password, self.miss_key(a.name, a, r.address)
        self.limit(self.sign_ins, r.address, "TOO MANY TRIES. WAIT A MINUTE.")
        self.wait(key)
        ok = len(password) <= 128 and await self.heavy(Passwords.check, password, stored)
        self.who(r)                                  # still signed in and not banned, after the slow work
        if not ok or a.password != stored:
            self.failed(key, r.address, a.name)
            raise ApiError(401, "wrong", "WRONG PASSWORD.")
        if a.two_step and not code:
            raise ApiError(401, "need_code", "TYPE THE 6 DIGITS FROM YOUR 2FA APP.")
        if a.two_step and not self.check_code(a, code):
            self.failed(key, r.address, a.name)
            raise ApiError(401, "bad_code", "THAT CODE IS WRONG OR ALREADY USED.")
        self.misses.pop(key, None)

    async def new_password(self, a, r):
        next = good_password(r.body.str("next"), a.name)
        await self.prove(a, r)
        password = await self.heavy(Passwords.hash, next)
        self.who(r)
        a.password = password
        self.forget_tokens(a)                        # every other device must sign in again
        return self.sign_in(a)

    async def start_2fa(self, a, r):
        if a.two_step:
            raise ApiError(409, "already_on", "2FA IS ALREADY ON.")
        await self.prove(a, r)
        a.pending = base64.b32encode(secrets.token_bytes(20)).decode()
        self.store.keep(a)
        return {"secret": a.pending, "uri": "otpauth://totp/Arrowythm:" + urllib.parse.quote(a.name, safe="") + "?secret=" + a.pending + "&issuer=Arrowythm"}

    def confirm_2fa(self, a, r):
        self.limit(self.sign_ins, r.address, "TOO MANY TRIES. WAIT A MINUTE.")
        if a.pending is None:
            raise ApiError(409, "not_started", "START 2FA SETUP AGAIN.")
        step = find_step(a.pending, self.code_of(r), 0)
        if not step:
            raise ApiError(401, "bad_code", "THAT CODE IS WRONG. CHECK YOUR PHONE'S CLOCK.")
        codes = [base64.b32encode(secrets.token_bytes(7)).decode()[:10] for _ in range(8)]
        a.secret, a.pending, a.lastStep, a.recovery = a.pending, None, step, [digest(c) for c in codes]
        self.forget_tokens(a, digest(r.token))
        self.store.keep(a)
        return {"recovery": codes}

    async def off_2fa(self, a, r):
        if not a.two_step:
            raise ApiError(409, "already_off", "2FA IS ALREADY OFF.")
        await self.prove(a, r)
        a.secret, a.pending, a.recovery = None, None, []
        self.store.keep(a)
        return {"ok": True}

    async def delete_account(self, a, r):
        if a.owner:
            raise ApiError(403, "owner", "THE OWNER'S ACCOUNT CANNOT BE DELETED.")
        await self.prove(a, r)
        self.erase(a)
        return {"ok": True}

    def erase(self, a):
        """A deleted account takes its levels, comments, likes and votes with it."""
        self.forget_tokens(a)
        for l in list(self.levels.values()):
            if l.owner == a.id:
                self.remove_level(l)
                continue
            before = (len(l.likes), len(l.faces), len(l.best), len(l.comments), sum(len(c["likes"]) for c in l.comments))
            for d in (l.likes, l.faces, l.best):
                d.pop(a.id, None)
            l.comments = [c for c in l.comments if c["who"] != a.id]
            for c in l.comments:
                if a.id in c["likes"]:
                    c["likes"].remove(a.id)
            if before != (len(l.likes), len(l.faces), len(l.best), len(l.comments), sum(len(c["likes"]) for c in l.comments)):
                l.count()
                self.touched.add(l)
        for t in [t for t in self.songs.values() if t.owner == a.id]:
            self.hand_over(t, "")                         # levels of others that use it keep working
            t.listed = False
            self.keep_track(t)
            self.settle(t.sha)
        for d in (self.store.used, self.stars, self.runs):
            d.pop(a.id, None)
        self.playing.pop("a" + a.id, None)
        self.boards.clear()
        del self.store.accounts[a.id], self.store.by_name[a.name]
        self.store.drop(os.path.join("accounts", a.id + ".json"))
        self.store.check_setup_code()

    def edit(self, a, r):
        self.limit(self.edits, a.id)
        if "status" in r.body:
            s = clean(r.body.str("status"), 40)
            if s and s != a.status:
                self.not_muted(a)
                self.polite(s)
            a.status = s
        a.look, a.tint = max(0, min(99, r.body.int("look", a.look))), max(0, min(99, r.body.int("tint", a.tint)))
        self.store.keep(a)
        return self.me(a)

    @staticmethod
    def not_muted(a):
        if a.muted:
            raise ApiError(403, "muted", "YOU CANNOT WRITE FOR %d MORE HOURS." % max(1, (a.muteUntil - now()) // 3600000) if a.muteUntil < now() + 3650 * DAY else "YOU CANNOT WRITE ON THIS SERVER.")

    # ------------------------------------------------------------- showing
    def limit_of(self, a):
        return a.limit if a.limit >= 0 else self.set.playerMb * 1048576

    def is_online(self, a):
        p = self.playing.get("a" + a.id)
        return p is not None and p[0] > now() - 45000

    def card(self, a):
        return dict(name=a.name, status=a.status, role=a.role, verified=a.verified, look=a.look, tint=a.tint, made=a.made, rating=a.rating,
                    wins=a.wins, losses=a.losses, stars=self.stars.get(a.id, 0), online=self.is_online(a))

    def me(self, a):
        return dict(self.card(a), twoStep=a.two_step, recoveryLeft=len(a.recovery), devices=len(a.tokens), used=self.store.used.get(a.id, 0), limit=self.limit_of(a))

    def profile(self, name):
        a = self.store.by_name.get(up(urllib.parse.unquote(name)))
        if a is None:
            raise ApiError(404, "no_player", "NO PLAYER HAS THAT NAME.")
        return dict(self.card(a), levels=sum(l.owner == a.id and not l.hidden for l in self.levels.values()))

    def info(self):
        self.count_players()
        s = self.set
        return {"game": "arrowythm", "api": API, "name": s.name, "message": s.message, "online": self.online, "players": len(self.store.accounts),
                "signUps": s.signUps, "songs": s.songs, "songMb": SONG_MOST >> 20, "needsOwner": self.store.setup_code is not None}

    def count_players(self, fresh=False):
        """Counted at most once a second, so a crowd stays cheap."""
        if not fresh and now() - self.counted < 1000:
            return
        self.counted = now()
        live = [p for p in self.playing.values() if p[0] > now() - 45000]
        self.online, self.here = len(live), collections.Counter(p[1] for p in live)

    def ping(self, r):
        """Sent every 20 seconds while the game is open. Says who is here, and on which level."""
        a = self.who(r, False)
        level, guest = clean(r.body.str("level"), 16), r.body.str("guest") or ""
        front = "g" + r.address + " "
        key = "a" + a.id if a else front + ("" if len(guest) > 24 else guest)
        # one address cannot pretend to be a crowd
        if a or key in self.playing or len(self.playing) < 20000 and sum(k.startswith(front) for k in self.playing) < 6:
            self.playing[key] = (now(), level, r.address)
        self.count_players()
        return {"online": self.online, "level": self.here.get(level, 0) if level else 0}

    # --------------------------------------------------- staff, in the game
    def show_settings(self):
        s = self.set
        return dict(name=s.name, message=s.message, signUps=s.signUps, uploads=s.uploads, serverMb=s.serverMb, playerMb=s.playerMb, used=self.store.used_total, players=len(self.store.accounts))

    def change_settings(self, a, r):
        self.apply_settings(a.name, r.body, ("name", "message", "signUps", "uploads", "serverMb", "playerMb"))
        return self.show_settings()

    def apply_settings(self, by, b, may):
        s, changed = self.set, []
        for k in may:
            if k not in b:
                continue
            old = getattr(s, k)
            if k == "name":
                v = (b.str("name") or "").strip()
                if not 3 <= len(v) <= 40 or any(up(c) not in TEXT for c in v):
                    raise ApiError(400, "bad_name", "THAT SERVER NAME WILL NOT WORK.")
            elif k == "message":
                v = clean(b.str(k), 100)
            elif k == "words":
                v = sorted({w for w in (clean(x, 30) for x in b.list(k)[:500] if isinstance(x, str)) if w})
            elif isinstance(old, bool):
                v = b.yes(k, old)
            else:
                low, high = {"serverMb": (1, 1048576 * 16), "playerMb": (0, 1048576), "maxAccounts": (1, 10000000)}.get(k, (1024, 65535))
                v = max(low, min(high, b.long(k, old)))
            if v != old:
                changed.append(k)
                setattr(s, k, v)
        self.learn_words()
        self.store.save_settings()
        if changed:
            self.store.log(by, "changed settings: " + ", ".join(k if k == "words" else "%s = %s" % (k, getattr(s, k)) for k in changed))
        return changed

    def staff_players(self, r):
        q = up(r.query.get("q", ""))
        hits = sorted((x for x in self.store.accounts.values() if q in x.name), key=lambda x: -x.seen)
        page = page_of(r)
        return {"total": len(hits), "players": [dict(self.card(x), used=self.store.used.get(x.id, 0), limit=self.limit_of(x), banned=x.banned) for x in hits[page * 10:page * 10 + 10]]}

    def change_player(self, a, r):
        b = r.body
        x = self.store.by_name.get(up(b.str("name")))
        if x is None:
            raise ApiError(404, "no_player", "NO PLAYER HAS THAT NAME.")
        if x is a or x.owner or x.staff and not a.owner:
            raise ApiError(403, "not_allowed", "YOU CANNOT CHANGE THAT PLAYER.")
        what = b.str("do")
        if not a.owner and what not in ("ban", "unban"):
            raise ApiError(403, "not_allowed", "ONLY THE OWNER CAN DO THAT.")
        if what not in ("ban", "unban", "verify", "unverify", "moderator", "player", "limit"):
            raise ApiError(400, "bad_request", "DO WHAT?")
        self.player_act(a.name, x, what, b)
        return self.card(x)

    def player_act(self, by, x, what, b):
        """Everything that can be done to a player at once. The caller has checked that it is allowed."""
        more = ""
        if what == "ban":
            x.banUntil, x.banWhy = now() + int(max(1, min(FOREVER, b.num("hours", 24))) * 3600000), clean(b.str("why"), 60)
            self.forget_tokens(x)
            self.playing.pop("a" + x.id, None)
            self.boards.clear()
            more = " until %s %s" % (day(x.banUntil), x.banWhy)
        elif what == "unban":
            x.banUntil, x.banWhy = 0, ""
            self.boards.clear()
        elif what == "mute":
            x.muteUntil = now() + int(max(1, min(FOREVER, b.num("hours", 24))) * 3600000)
            more = " until " + day(x.muteUntil)
        elif what == "unmute":
            x.muteUntil = 0
        elif what == "kick":
            self.forget_tokens(x)
            self.playing.pop("a" + x.id, None)
        elif what in ("verify", "unverify"):
            x.verified = what == "verify"
        elif what in ("moderator", "player", "owner"):
            x.role = what
            if what == "owner":
                x.verified = True
            self.store.check_setup_code()
        elif what == "limit":
            mb = b.long("mb", -1)
            x.limit = -1 if mb < 0 else min(1048576, mb) * 1048576
            more = " " + ("usual" if mb < 0 else "%d MB" % mb)
        elif what == "clearstatus":
            x.status = ""
        elif what == "resetrating":
            x.rating, x.wins, x.losses = 1000, 0, 0
        elif what == "off2fa":
            x.secret, x.pending, x.recovery = None, None, []
            self.forget_tokens(x)
        elif what == "clearcomments":
            n = 0
            for l in self.levels.values():
                k = len(l.comments)
                l.comments = [c for c in l.comments if c["who"] != x.id]
                if len(l.comments) != k:
                    self.touched.add(l)
                    n += k - len(l.comments)
            more = " (%d)" % n
        else:
            raise ApiError(400, "bad_request", "DO WHAT?")
        self.store.keep(x)
        self.store.log(by, what + " " + x.name + more)

    # -------------------------------------------------------------- levels
    @staticmethod
    def game_of(r):
        """The version of the game that asks. Games from before versions existed say nothing."""
        return r.head.get("x-arrowythm-version", OLDEST)

    def new_enough(self, l, r):
        """A level made in a newer game may hold things an older one cannot play."""
        if version(l.version) > version(self.game_of(r)):
            raise ApiError(403, "need_update", "UNPLAYABLE. YOU NEED TO UPDATE THE GAME TO %s." % l.version)

    def add_level(self, l):
        self.levels[l.id] = l
        self.pay(l, 1)
        self.fill(l.owner, l.bytes)
        if l.songFile and (l.songFile not in self.songs or self.song_blocked(l.songFile, l.song)):
            l.songFile = ""                          # removed since
        if l.songFile:
            self.uses[l.songFile].add(l)
        self.shelves.clear()

    async def new_numbers(self):
        """Writes down the new version of levels from before the game was renumbered, once, after a backup."""
        new = [l for l in self.levels.values() if l.renumbered]
        if new:
            name = await self.backup("before-numbers")
            for l in new:
                l.renumbered = False
                self.keep_level(l)
            self.log("%d level%s now say%s version %s; the old numbers are in the backup %s" % (len(new), "" if len(new) == 1 else "s", "s" if len(new) == 1 else "", OLDEST, name))
            await self.flush()

    async def new_arrows(self):
        """Rewrites stored levels whose arrows left the game, once, after a backup. Only the arrows change."""
        if self.set.arrows >= LevelData.ARROWS and not self.store.fresh:
            return
        new = {}
        for l in self.levels.values():
            try:
                old = self.store.read_text(self.data_file(l))
                d = LevelData(old)
                if d.old:
                    new[l] = d.write()
            except (ValueError, TypeError):
                continue                             # it never opened anyway
        trash = {}
        for id, o in read_records(self.store.path("trash")):
            try:
                d = LevelData(o.str("data") or "")
                if d.old:
                    o["data"] = d.write()
                    o.sub("meta")["bytes"] = len(o["data"]) + 512
                    trash[id] = o
            except (ValueError, TypeError):
                continue
        if new or trash:
            name = await self.backup("before-arrows")
            for l, text in new.items():
                self.fill(l.owner, len(text) + 512 - l.bytes)
                l.bytes = len(text) + 512
                self.store.keep_text(self.data_file(l), text)
                self.keep_level(l)
            for id, o in trash.items():
                self.store.keep_text(os.path.join("trash", id + ".json"), write_json(o))
            self.log("%d level%s had arrows that left the game and got new ones; the old ones are in the backup %s" % (len(new), "" if len(new) == 1 else "s", name))
        self.set.arrows = LevelData.ARROWS
        self.store.save_settings()
        await self.flush()

    def fill(self, who, bytes):
        self.store.used[who] = max(0, self.store.used.get(who, 0) + bytes)
        self.store.used_total = max(0, self.store.used_total + bytes)

    def keep_level(self, l):
        self.store.keep_text(os.path.join("levels", l.id + ".json"), write_json(l.dump()))

    def keep_touched(self):
        """Likes and plays come in crowds, so they are written together every ten seconds."""
        for l in self.touched:
            if self.levels.get(l.id) is l:           # not one that was deleted, or brought back since
                self.keep_level(l)
        self.touched.clear()

    @staticmethod
    def data_file(l):
        return os.path.join("levels", l.id + ".level")

    def handle_levels(self, r, p):
        if r.method not in ("GET", "POST"):
            raise not_found()
        if p == "/v1/levels":
            return self.shelf(r) if r.method == "GET" else self.publish(self.who(r), r)
        part = p[len("/v1/levels/"):].split("/")
        l = self.levels.get(part[0]) if len(part) <= 2 else None
        if l is None or l.hidden and not self.may_see(l, self.who(r, False)):
            raise ApiError(404, "no_level", "THAT LEVEL IS GONE.")
        what = part[1] if len(part) == 2 else ""
        if r.method == "GET":
            does = {"": self.open_level, "data": self.download, "comments": self.comments, "board": self.board, "song": self.song_get}.get(what)
            if does is None:
                raise not_found()
            return does(l, r)
        if what == "feature":
            a = self.staff(r)
            self.feature(a.name, l, r.body.yes("on"))
            return self.level_card(l)
        if what == "rate":
            a = self.owner(r)
            self.rate(a.name, l, r.body.int("face", -2))
            return self.open_level(l, r)
        a = self.who(r)
        does = {"start": self.start_run, "likecomment": self.like_comment, "like": self.like, "face": self.vote, "score": self.score,
                "comment": self.comment, "uncomment": self.uncomment, "delete": self.delete_level, "song": self.attach_song, "unsong": self.song_off}.get(what)
        if does is None:
            raise not_found()
        return does(a, l, r)

    @staticmethod
    def may_see(l, a):
        return a is not None and (a.staff or a.id == l.owner)

    def level_card(self, l):
        self.count_players()
        by = self.store.accounts[l.owner]
        return dict(id=l.id, name=l.name, about=l.about, by=by.name, verified=by.verified, songName=l.songName, artist=l.artist, tune=l.tune, song=l.song,
                    notes=l.notes, length=l.length, look=l.look, rate=l.rate, dual=l.dual > 0, version=l.version, downloads=l.downloads, up=l.up, down=l.down, face=l.face, suggest=l.suggest, rated=l.rated >= 0,
                    stars=l.stars, votes=l.votes, comments=len(l.comments), featured=l.featured > 0, made=l.made, changed=l.changed,
                    playing=self.here.get("L" + l.id.upper(), 0), bytes=l.bytes,
                    file=dict(sha=l.songFile, bytes=self.songs[l.songFile].bytes, type=self.songs[l.songFile].type) if l.songFile in self.songs else None)

    ORDERS = {"featured": lambda l: -l.featured, "downloads": lambda l: (-l.downloads, -l.made), "likes": lambda l: (l.down - l.up, -l.up), "recent": lambda l: -l.made}

    def shelf(self, r):
        tab, q, by = r.query.get("tab"), clean(r.query.get("q"), 30), clean(r.query.get("by"), 15)
        if tab not in self.ORDERS:
            tab = "recent"
        key = (tab, q, by)
        at, rows = self.shelves.get(key, (0, None))
        if at < now() - 3000 or rows is None:        # sorted once for everyone who asks at the same time
            if q or by:
                self.limit(self.taps, "s" + r.address)
            if len(self.shelves) > 40:
                self.shelves.clear()
            rows = [l for l in self.levels.values() if not l.hidden]
            if by:
                maker = self.store.by_name.get(by)
                rows = [l for l in rows if maker and l.owner == maker.id]
            if q:
                rows = [l for l in rows if up(l.id) == q or q in l.name or q in l.songName or self.store.accounts[l.owner].name == q]
            if tab == "featured":
                rows = [l for l in rows if l.featured > 0]
            rows.sort(key=self.ORDERS[tab])
            self.shelves[key] = (now(), rows)
        page = page_of(r)
        return {"total": len(rows), "size": self.PAGE, "levels": [self.level_card(l) for l in rows[page * self.PAGE:(page + 1) * self.PAGE]]}

    def open_level(self, l, r):
        a, o = self.who(r, False), dict(self.level_card(l), hits=self.hits_of(l))
        if a:
            o.update(myLike=l.likes.get(a.id, 0), myBest=l.best.get(a.id, {}).get("percent", 0), myFace=l.faces.get(a.id, -1), mine=l.owner == a.id)
        return o

    def download(self, l, r):
        self.new_enough(l, r)
        self.limit(self.taps, "d" + r.address)
        text = self.store.read_text(self.data_file(l))
        if text is None:
            raise ApiError(404, "no_level", "THAT LEVEL IS GONE.")
        if self.daily.take(l.id + r.address):        # one address counts once a day
            l.downloads += 1
            self.touched.add(l)
        return {"data": text, "changed": l.changed}

    @staticmethod
    def same_to_play(old, d):
        try:
            return old is not None and LevelData(old).write(False) == d.write(False)
        except ValueError:
            return False

    def publish(self, a, r):
        if not self.set.uploads and not a.staff:
            raise ApiError(403, "closed", "THIS SERVER IS NOT TAKING LEVELS RIGHT NOW.")
        self.limit(self.uploads, a.id, "YOU HAVE UPLOADED A LOT. TRY AGAIN IN 5 MINUTES.")
        name, about, id = clean(r.body.str("name"), 24), clean(r.body.str("about"), 140), r.body.str("id") or ""
        if len(name) < 3:
            raise ApiError(400, "bad_name", "GIVE YOUR LEVEL A NAME.")
        self.polite(name, about)
        suggest = r.body.get("suggest")
        if suggest is not None and (type(suggest) is not int or not -1 <= suggest <= 5):
            raise ApiError(400, "bad_request", "PICK A FACE.")
        try:
            d = LevelData(r.body.str("data") or "")
        except ValueError as e:
            raise ApiError(400, "bad_level", "THAT LEVEL WILL NOT WORK: " + clean(str(e), 60) + ".")
        if len(d.notes) < 10:
            raise ApiError(400, "bad_level", "A LEVEL NEEDS AT LEAST 10 ARROWS.")
        track = None
        if d.sha:
            track = self.may_use(a, d.sha, self.levels.get(id))
            d.song_name, d.artist = track.title, track.artist      # always its real title
        text = d.write()
        size = len(text) + 512                       # and a little for its card
        l, fresh = None, False
        if id:
            l = self.levels.get(id)
            if l is None or l.owner != a.id:
                raise ApiError(403, "not_allowed", "THAT IS NOT YOUR LEVEL.")
            if not self.same_to_play(self.store.read_text(self.data_file(l)), d):      # a different level needs a fresh leaderboard, and stars must not be won on an easier one
                if l.rated >= 0:
                    raise ApiError(403, "rated", "THE OWNER RATED THIS LEVEL, SO ITS ARROWS CANNOT CHANGE. PUBLISH A NEW ONE INSTEAD.")
                fresh = True
        more = size - (l.bytes if l else 0)
        if more > 0 and self.store.used.get(a.id, 0) + more > self.limit_of(a):
            raise ApiError(403, "no_room", "YOUR STORAGE IS FULL. DELETE A LEVEL OR A SONG TO MAKE ROOM.")
        if more > 0 and self.store.used_total + more > self.set.serverMb * 1048576:
            raise ApiError(403, "server_full", "THIS SERVER'S STORAGE IS FULL.")
        if l is None:
            id = new_id()
            while id in self.levels or os.path.exists(self.store.path("trash", id + ".json")):
                id = new_id()
            l = self.levels[id] = Level(id, a.id)
            l.made = now()
            self.log("new level: %s by %s" % (name, a.name))
        self.fill(a.id, more)
        if fresh:
            self.clear_board(l)
        own = not d.tune
        l.version = self.game_of(r)
        if track or l.songFile and (not own or d.song != l.song):
            self.set_song(l, track)
        if suggest is not None:
            l.suggest = suggest
        l.name, l.about, l.tune, l.song = name, about, d.tune, d.song if own else 0
        l.songName, l.artist = (d.song_name, d.artist) if own else ("", "")
        l.notes, l.length, l.look, l.rate, l.bytes, l.changed = len(d.notes), math.ceil(d.end), d.look, d.rate, size, now()
        l.hits, l.dual = d.hits, int(bool(d.duals))
        self.store.keep_text(self.data_file(l), text)
        self.keep_level(l)
        self.shelves.clear()
        return self.level_card(l)

    def clear_board(self, l):
        self.pay(l, -1)
        l.best.clear()
        self.boards.clear()
        self.runs = {k: x for k, x in self.runs.items() if x[0] != l.id}

    def delete_level(self, a, l, r):
        if l.owner != a.id:
            if not a.staff:
                raise ApiError(403, "not_allowed", "THAT IS NOT YOUR LEVEL.")
            self.needs_2fa(a)
            self.trash_level(a.name, l)
        else:
            self.remove_level(l)
        return {"ok": True}

    def trash_level(self, by, l):
        """Staff can make mistakes, so what they delete can be brought back for 30 days."""
        if l.songFile:
            self.binned.add(l.songFile)
        self.store.log(by, "deleted level %s %s by %s" % (l.id, l.name, self.store.accounts[l.owner].name))
        self.store.keep_text(os.path.join("trash", l.id + ".json"), write_json(dict(at=now(), by=by, meta=l.dump(), data=self.store.read_text(self.data_file(l)))))
        self.remove_level(l)

    def remove_level(self, l):
        self.pay(l, -1)
        self.boards.clear()
        self.shelves.clear()
        self.levels.pop(l.id, None)
        self.fill(l.owner, -l.bytes)
        self.uses[l.songFile].discard(l)
        self.settle(l.songFile)
        self.racks.clear()
        self.store.drop(os.path.join("levels", l.id + ".json"))
        self.store.drop(self.data_file(l))

    def feature(self, by, l, on):
        l.featured = now() if on else 0
        self.store.log(by, ("featured " if on else "unfeatured ") + l.id + " " + l.name)
        self.keep_level(l)
        self.shelves.clear()

    # --------------------------------------------------------------- songs
    # Each song is stored once and counts for the player who uploaded it, and for nobody else. If they delete it while levels still use it,
    # it leaves the browser but stays, and keeps counting for them, until the last of those levels is gone. So no level ever breaks.
    def song_path(self, t):
        return self.store.path("songs", t.sha + "." + t.type)

    def songs_in_bin(self):
        return {o.sub("meta").str("songFile") for _, o in read_records(self.store.path("trash"))} - {None, ""}

    def add_track(self, t):
        self.songs[t.sha] = self.music[t.music] = t
        self.fill(t.owner, t.bytes)
        self.racks.clear()

    def keep_track(self, t):
        self.racks.clear()
        self.store.keep_text(os.path.join("tracks", t.sha + ".json"), write_json(t.dump()))

    def hand_over(self, t, owner):
        self.fill(t.owner, -t.bytes)
        self.fill(owner, t.bytes)
        t.owner = owner

    def adopt(self, l, file):
        """A song that an earlier server kept with one level. It was allowed for that level only, so it stays out of the browser."""
        kind, p = file.split(".")[1], self.store.path("songs", file)
        try:
            t = Track(l.songFile, type=kind, bytes=os.path.getsize(p), title=l.songName or "?", artist=l.artist or "?", song=l.song, owner=l.owner, listed=False,
                      rights=l.rights.str("rights", ""), note=l.rights.str("note", ""), at=l.rights.long("at"), **Audio.check(p, kind))
        except (ValueError, OSError):
            return
        self.add_track(t)
        self.keep_track(t)

    def settle(self, sha):
        """Call when a level stops using a song, or it leaves the browser: deletes it when nobody needs it."""
        t = self.songs.get(sha)
        if t and not t.listed and not self.uses.get(sha) and sha not in self.binned:
            self.forget_song(t)

    def forget_song(self, t):
        try:
            os.remove(self.song_path(t))
        except OSError:
            pass
        self.fill(t.owner, -t.bytes)
        self.uses.pop(t.sha, None)
        self.songs.pop(t.sha, None)
        self.racks.clear()
        if self.music.get(t.music) is t:
            del self.music[t.music]
        self.store.drop(os.path.join("tracks", t.sha + ".json"))

    def set_song(self, l, t):
        old, l.songFile = l.songFile, t.sha if t else ""
        self.uses[old].discard(l)
        if t:
            self.uses[t.sha].add(l)
        if old != l.songFile:
            self.settle(old)
        self.racks.clear()
        self.keep_level(l)

    def song_blocked(self, sha, song, music=None):
        return any(b.str("sha") == sha or music and b.str("music") == music or b.int("song") and b.int("song") == song for b in self.song_blocks)

    def may_use(self, a, sha, l=None):
        t = self.songs.get(sha)
        if not t or not (t.listed or t.owner == a.id or l and l.songFile == sha):
            raise ApiError(404, "no_song", "THAT SONG IS NOT ON THE SERVER ANY MORE.")
        return t

    def attach_song(self, a, l, r):
        """Adds a song from the library to a level that uses a Newgrounds song."""
        if l.owner != a.id:
            raise ApiError(403, "not_allowed", "THAT IS NOT YOUR LEVEL.")
        if not l.song:
            raise ApiError(400, "bad_song", "PUBLISH THE LEVEL AGAIN TO CHANGE ITS SONG.")
        self.limit(self.taps, a.id)
        t = self.may_use(a, r.body.str("sha") or "", l)
        if self.song_blocked(t.sha, l.song):
            raise ApiError(403, "song_blocked", "THIS SONG MAY NOT BE SHARED HERE.")
        self.set_song(l, t)
        return self.level_card(l)

    def song_off(self, a, l, r):
        if l.owner != a.id:
            if not a.staff:
                raise ApiError(403, "not_allowed", "THAT IS NOT YOUR LEVEL.")
            self.needs_2fa(a)
            self.store.log(a.name, "took the song off %s %s" % (l.id, l.name))
        elif not l.song:
            raise ApiError(400, "bad_song", "PUBLISH THE LEVEL AGAIN TO CHANGE ITS SONG.")
        if l.songFile:
            self.set_song(l, None)
        return self.level_card(l)

    # ------------------------------------------------------ the song library
    def song_points(self, t):
        """One for each player with a level that uses the song, however many levels they made."""
        return len({l.owner for l in self.uses.get(t.sha, ()) if not l.hidden})

    def track_card(self, t):
        a = self.store.accounts.get(t.owner)
        return dict(sha=t.sha, title=t.title, artist=t.artist, type=t.type, bytes=t.bytes, seconds=t.seconds, by=a.name if a else "", points=self.song_points(t), uses=len(self.uses.get(t.sha, ())), made=t.at, song=t.song,
                    rights=t.rights, credit=t.note if t.rights == "licence" else "", listed=t.listed)

    def handle_songs(self, r, p):
        if p == "/v1/songs":
            if r.method == "GET":
                return self.browse(r)
            if r.method == "POST":
                return self.song_offer(self.who(r), r)
            raise not_found()
        part = p[len("/v1/songs/"):].split("/")
        t = self.songs.get(part[0]) if len(part) <= 2 else None
        a = self.who(r, False)
        if t is None or not (t.listed or a and (a.staff or a.id == t.owner)):
            raise ApiError(404, "no_song", "THIS SONG IS NOT ON THE SERVER.")
        what = (r.method, part[1] if len(part) == 2 else "")
        if what == ("GET", ""):
            used = sorted((l for l in self.uses.get(t.sha, ()) if not l.hidden), key=lambda l: -l.downloads)
            return dict(self.track_card(t), mine=a is not None and a.id == t.owner, levels=[dict(id=l.id, name=l.name, by=self.store.accounts[l.owner].name) for l in used[:10]])
        if what == ("GET", "file"):
            return self.send_song(t, r)
        if what == ("GET", "clip"):
            return self.send_song(t, r, True)
        if what == ("POST", "delete"):
            return self.delete_song(self.who(r), t)
        raise not_found()

    def browse(self, r):
        tab, q, by = r.query.get("tab"), clean(r.query.get("q"), 40), clean(r.query.get("by"), 15)
        page = page_of(r)
        a = self.who(r) if tab == "mine" else None
        key = (a and a.id, tab == "used", q, by)
        at, rows = self.racks.get(key, (0, None))
        if at < now() - 3000 or rows is None:
            if q or by or a:
                self.limit(self.taps, "s" + r.address)
            if len(self.racks) > 40:
                self.racks.clear()
            maker = self.store.by_name.get(by)
            rows = [t for t in self.songs.values() if (t.owner == a.id if a else t.listed) and (not by or maker and t.owner == maker.id)]
            if q:
                rows = [t for t in rows if q in t.title or q in t.artist or q == str(t.song) or up(t.sha) == q or t.owner in self.store.accounts and self.store.accounts[t.owner].name == q]
            rows.sort(key=lambda t: (-self.song_points(t) if q or tab == "used" else 0, -t.at, t.sha))
            self.racks[key] = (now(), rows)
        return {"total": len(rows), "size": self.SONGS, "songs": [self.track_card(t) for t in rows[page * self.SONGS:(page + 1) * self.SONGS]]}

    def delete_song(self, a, t):
        if t.owner != a.id:
            if not a.staff:
                raise ApiError(403, "not_allowed", "THAT IS NOT YOUR SONG.")
            self.needs_2fa(a)
            self.store.log(a.name, "took the song %s by %s out of the browser" % (t.title, t.artist))
        t.listed, n = False, len(self.uses.get(t.sha, ()))
        self.keep_track(t)
        self.settle(t.sha)
        return {"ok": True, "levels": n}

    def song_room(self, a, o, charge=True):
        """Everything that must be true before a song is taken, and again once it has arrived."""
        s = self.set
        if a.id not in self.store.accounts:
            raise ApiError(401, "sign_in", "PLEASE SIGN IN.")
        if not s.songs and not a.staff:
            raise ApiError(403, "songs_closed", "THIS SERVER IS NOT TAKING SONGS.")
        if self.song_blocked(o["sha"], o["song"], o.get("music")):
            raise ApiError(403, "song_blocked", "THIS SONG MAY NOT BE SHARED HERE.")
        if not charge:
            return
        if o["bytes"] > SONG_MOST:
            raise ApiError(413, "too_big", "A SONG CAN BE %d MB AT MOST." % (SONG_MOST >> 20))
        left = max(0, self.limit_of(a) - self.store.used.get(a.id, 0))
        if o["bytes"] > left:
            raise ApiError(403, "no_room", "THIS SONG IS %.1f MB, AND YOU HAVE %.1f MB LEFT." % (math.ceil(o["bytes"] / 104857.6) / 10, math.floor(left / 104857.6) / 10))
        if self.store.used_total + o["bytes"] + sum(x[0] for k, x in self.sending.items() if k != a.id) > s.serverMb * 1048576 * 0.9:      # the rest is for levels
            raise ApiError(403, "server_full", "THIS SERVER HAS NO ROOM FOR MORE SONGS.")

    def claim(self, a, t, o):
        """The same song is here already. It is not stored or counted again."""
        if t.listed:
            self.song_room(a, o, False)
        else:                                        # its uploader took it out of the browser: now it is this player's
            self.song_room(a, dict(o, bytes=t.bytes), t.owner != a.id)
            if t.owner != a.id:
                self.hand_over(t, a.id)
            t.listed, t.title, t.artist, t.song, t.rights, t.note, t.at = True, o["title"], o["artist"], o["song"], o["rights"], o["note"], now()
            self.keep_track(t)
        return {"have": True, "song": self.track_card(t)}

    def song_offer(self, a, r):
        b = r.body
        o = dict(sha=b.str("sha") or "", bytes=b.int("bytes"), type=b.str("type"), title=clean(b.str("title"), 40), artist=clean(b.str("artist"), 30), song=b.int("song"),
                 rights=b.str("rights") or "publisher", note=clean(b.str("note"), 100), at=now())
        if not SHA.fullmatch(o["sha"]) or o["bytes"] < 1000 or o["type"] not in ("mp3", "ogg", "wav"):
            raise ApiError(400, "bad_song", "ONLY MP3, OGG AND WAV SONGS CAN BE SHARED.")
        if len(o["title"]) < 2 or not o["artist"] or not 0 <= o["song"] <= 99999999:
            raise ApiError(400, "bad_title", "GIVE THE SONG A TITLE AND AN ARTIST.")
        if o["rights"] not in ("publisher", "artist", "licence", "own") or len(o["note"]) < 3 and o["rights"] in ("artist", "licence"):      # publisher: confirmed by publishing, under the terms
            raise ApiError(400, "bad_rights", "SAY WHO ALLOWED YOU TO SHARE THIS SONG.")
        self.not_muted(a)
        self.polite(o["title"], o["artist"], o["note"])
        self.limit(self.taps, a.id)
        t = self.songs.get(o["sha"])
        if t:
            if (t.type, t.bytes) != (o["type"], o["bytes"]):
                raise ApiError(400, "bad_song", "THAT IS NOT THE SONG IT SAYS IT IS.")
            return self.claim(a, t, dict(o, music=t.music))
        self.song_room(a, o)
        self.limit(self.song_tries, a.id, "YOU HAVE UPLOADED A LOT OF SONGS. TRY AGAIN IN A MINUTE.")
        self.offers = {k: x for k, x in self.offers.items() if x["at"] > now() - 600000}
        self.offers[a.id] = o
        return {"send": True}

    def song_arrives(self, r, size):
        """The song itself is at the door. Decides before a single byte is read."""
        self.gate(r, r.path)
        a = self.who(r)
        o = self.offers.get(a.id)
        if not o or o["at"] < now() - 600000:
            raise ApiError(403, "not_asked", "ASK FIRST, THEN SEND THE SONG.")
        if size != o["bytes"]:
            raise ApiError(400, "bad_song", "THAT IS NOT THE SONG IT SAYS IT IS.")
        self.song_room(a, o)
        if a.id in self.sending or len(self.sending) >= 12 or sum(x[1] == r.address for x in self.sending.values()) >= 3:
            raise ApiError(503, "busy", "THE SERVER IS TAKING OTHER SONGS. TRY AGAIN SOON.")
        if shutil.disk_usage(self.store.dir).free < sum(x[0] for x in self.sending.values()) + size + (200 << 20):
            raise ApiError(403, "server_full", "THIS SERVER'S DISK IS FULL.")
        self.limit(self.song_mb, r.address, "TOO MANY SONGS FROM YOUR CONNECTION. TRY AGAIN IN HALF AN HOUR.", size / 1048576)
        del self.offers[a.id]
        return SongJob(self, a, o, r.address)

    def song_get(self, l, r):
        self.new_enough(l, r)
        if l.songFile not in self.songs:
            raise ApiError(404, "no_song", "THIS SONG IS NOT ON THE SERVER.")
        return self.send_song(self.songs[l.songFile], r)

    def send_song(self, t, r, clip=False):
        head, at, to = t.clip if clip else ("", 0, t.bytes)
        if self.getting[r.address] >= 3 or sum(self.getting.values()) >= 60:
            raise ApiError(503, "busy", "THE SERVER IS SENDING MANY SONGS. TRY AGAIN SOON.")
        for limiter, cost in ((self.clip_gets if clip else self.song_gets, 1), (self.get_mb, (to - at) / 1048576)):
            self.limit(limiter, r.address, "TOO MANY SONGS AT ONCE. WAIT A MINUTE.", cost)
        self.getting[r.address] += 1

        def done():
            self.getting[r.address] -= 1
            self.getting += collections.Counter()    # drops the zeros
        return FileAnswer(self.song_path(t), at, to, done, bytes.fromhex(head))

    # ------------------------------------------------------------ opinions
    def like(self, a, l, r):
        self.limit(self.taps, a.id)
        v = r.body.int("v")
        if l.owner == a.id:
            raise ApiError(403, "own_level", "YOU CANNOT LIKE YOUR OWN LEVEL.")
        if v:
            l.likes[a.id] = 1 if v > 0 else -1
        else:
            l.likes.pop(a.id, None)
        l.count()
        self.touched.add(l)
        return self.open_level(l, r)

    def vote(self, a, l, r):
        self.limit(self.taps, a.id)
        f = r.body.int("face", -1)
        if not 0 <= f <= 5:
            raise ApiError(400, "bad_request", "PICK A FACE.")
        if l.owner == a.id:
            raise ApiError(403, "own_level", "OTHER PLAYERS DECIDE HOW HARD YOUR LEVEL IS.")
        if a.id not in l.best:
            raise ApiError(403, "play_first", "PLAY IT FIRST, THEN SAY HOW HARD IT IS.")
        l.faces[a.id] = f
        l.count()
        self.touched.add(l)
        return self.open_level(l, r)

    def comment(self, a, l, r):
        text = clean(r.body.str("text"), 100)
        if not text:
            raise ApiError(400, "empty", "WRITE SOMETHING FIRST.")
        self.not_muted(a)
        self.polite(text)
        self.limit(self.talk, a.id, "ONE COMMENT AT A TIME. WAIT A FEW SECONDS.")
        l.talked += 1
        l.comments.append(dict(id=l.talked, who=a.id, text=text, percent=l.best.get(a.id, {}).get("percent", -1), at=now(), likes=[]))
        if len(l.comments) > self.TALK:
            l.comments.remove(min(l.comments[:self.TALK], key=lambda c: len(c["likes"])))      # the oldest of the least liked makes room
        self.touched.add(l)
        return self.comments(l, r)

    @staticmethod
    def find_comment(l, id):
        for c in l.comments:
            if c["id"] == id:
                return c
        raise ApiError(404, "gone", "THAT COMMENT IS GONE.")

    def like_comment(self, a, l, r):
        self.limit(self.taps, a.id)
        c = self.find_comment(l, r.body.int("comment"))
        if c["who"] == a.id:
            raise ApiError(403, "own_comment", "YOU CANNOT LIKE YOUR OWN COMMENT.")
        on, had = r.body.yes("on"), a.id in c["likes"]
        if on and not had:
            c["likes"].append(a.id)
        if had and not on:
            c["likes"].remove(a.id)
        self.touched.add(l)
        return {"id": c["id"], "likes": len(c["likes"]), "liked": on}

    def uncomment(self, a, l, r):
        c = self.find_comment(l, r.body.int("comment"))
        staff = a.staff and (a.two_step or not self.set.ownerNeeds2fa)
        if a.id not in (c["who"], l.owner):
            if not staff:
                raise ApiError(403, "not_allowed", "THAT IS NOT YOUR COMMENT.")
            self.store.log(a.name, "deleted a comment on " + l.id + ": " + c["text"])
        l.comments.remove(c)
        self.touched.add(l)
        return self.comments(l, r)

    def comments(self, l, r):
        a, page = self.who(r, False), min(1000, page_of(r))
        every = a is not None and (l.owner == a.id or a.staff)
        rows = l.comments[::-1]
        if r.query.get("sort") == "likes":
            rows.sort(key=lambda c: -len(c["likes"]))
        out = []
        for c in rows[page * self.PAGE:(page + 1) * self.PAGE]:
            by = self.store.accounts[c["who"]]
            own = a is not None and c["who"] == a.id
            out.append(dict(id=c["id"], by=by.name, verified=by.verified, role=by.role, look=by.look, tint=by.tint, text=c["text"], percent=c["percent"], at=c["at"],
                            likes=len(c["likes"]), liked=a is not None and a.id in c["likes"], own=own, creator=c["who"] == l.owner, mine=every or own))
        return {"total": len(l.comments), "comments": out}

    # ------------------------------------------------- leaderboards and stars
    def pay(self, l, sign):
        """Adds (sign 1) or takes back (sign -1) what a level gives to everyone who has beaten it."""
        if l.stars:
            for id, b in l.best.items():
                if b["percent"] == 100:
                    self.give(id, sign * l.stars)

    def give(self, id, n):
        self.stars[id] += n
        if self.stars[id] <= 0:
            del self.stars[id]

    def rate(self, by, l, face):
        if not -1 <= face <= 5:
            raise ApiError(400, "bad_request", "PICK A FACE.")
        self.pay(l, -1)
        l.rated = face
        self.pay(l, 1)
        self.store.log(by, ("unrated " if face < 0 else "rated %s " % FACES[face]) + l.id + " " + l.name)
        self.keep_level(l)
        self.shelves.clear()
        self.boards.clear()

    def start_run(self, a, l, r):
        """A run begins. Its result is only believed once enough time has passed to have played that far."""
        self.new_enough(l, r)
        self.limit(self.taps, a.id)
        self.runs[a.id] = (l.id, now())
        return {"ok": True}

    def score(self, a, l, r):
        self.limit(self.taps, a.id)
        p, earned = max(0, min(100, r.body.int("percent"))), 0
        left = r.body.get("hitsLeft")
        if left is not None and (isinstance(left, bool) or not isinstance(left, (int, float)) or left != left or not 0 <= left <= self.hits_of(l) or left != int(left)):
            raise ApiError(400, "bad_score", "THAT LEVEL DOES NOT ALLOW SO MANY HITS.")
        run = self.runs.get(a.id)
        if run is None or run[0] != l.id:
            raise ApiError(403, "no_run", "THAT RUN WAS NOT COUNTED.")
        if (now() - run[1]) / 1000 + self.HURRY < l.length * p / 100:
            raise ApiError(403, "too_fast", "THAT RUN WAS TOO FAST TO BE TRUE.")
        del self.runs[a.id]
        score = max(0, min(l.notes * 1500, r.body.int("score")))      # no arrow is worth more than that
        old = l.best.get(a.id)
        best = dict(percent=p, score=score, hitsLeft=-1 if left is None else int(left), at=now())
        if old is None or self.run_order(best) > self.run_order(old):
            if p == 100 and (old is None or old["percent"] != 100) and l.stars:
                earned = l.stars
                self.give(a.id, earned)
                self.boards.pop("", None)
            l.best[a.id] = best
            self.touched.add(l)
            self.boards.pop(l.id, None)
        who = self.ranked(l)
        return dict(self.open_level(l, r), earned=earned, myStars=self.stars.get(a.id, 0), myRank=who.index(a.id) + 1 if a.id in who else 0)

    def hits_of(self, l):
        """How many hits the level allows. Older levels say it only in their data."""
        if not l.hits:
            try:
                l.hits = LevelData(self.store.read_text(self.data_file(l)) or "").hits
                self.touched.add(l)
            except ValueError:
                return 0
        return l.hits

    @staticmethod
    def run_order(b):
        """Higher is better: how far, then hits left, then score. -1 hits left is a run from a game that did not say."""
        return b["percent"], b["hitsLeft"], b["score"]

    def ranked(self, l):
        """Everyone in order, sorted at most every two seconds however many people ask. None is the star board."""
        key, people = l.id if l else "", self.store.accounts
        at, who = self.boards.get(key, (0, None))
        if who is not None and at > now() - 2000:
            return who
        if len(self.boards) > 200:
            self.boards.clear()

        def shown(id):
            return id in people and not people[id].banned
        if l is None:
            who = sorted((i for i in self.stars if shown(i)), key=lambda i: (-self.stars[i], people[i].made, i))
        else:
            who = sorted((i for i, b in l.best.items() if b["percent"] > 0 and shown(i)), key=lambda i: (*(-x for x in self.run_order(l.best[i])), l.best[i]["at"], i))
        self.boards[key] = (now(), who)
        return who

    def board_row(self, l, i, id, a=None):
        p = self.store.accounts[id]
        o = dict(rank=i + 1, name=p.name, look=p.look, tint=p.tint, verified=p.verified, role=p.role, stars=self.stars.get(id, 0), me=p is a)
        if l is not None and id in l.best:
            o.update(l.best[id])
        return o

    def board(self, l, r):
        self.limit(self.taps, "b" + r.address)
        page, a = page_of(r), self.who(r, False)
        who = self.ranked(l)
        rows = [self.board_row(l, i, who[i], a) for i in range(page * self.ROWS, min(len(who), (page + 1) * self.ROWS)) if who[i] in self.store.accounts]
        return {**({"hits": self.hits_of(l)} if l else {}), "total": len(who), "size": self.ROWS, "rows": rows, "mine": self.board_row(l, who.index(a.id), a.id, a) if a and a.id in who else None}

    # --------------------------------------------------------------- duels
    def handle_duels(self, r, what):
        if r.method != "POST":
            raise not_found()
        a = self.who(r)
        does = {"find": self.duel_find, "host": self.duel_host, "join": self.duel_join, "state": self.duel_state, "leave": self.duel_leave}.get(what)
        if does is None:
            raise not_found()
        return does(a, r)

    def current(self, a):
        """The duel this player must go back to, if any. One that is only waiting for a friend is closed."""
        d = self.duels.get(a)
        if d is None or d.over:
            return None
        if d.b is not None:
            return d
        self.unhost(d)
        return None

    def unhost(self, d):
        self.hosted.pop(d.code, None)
        if self.duels.get(d.a.who) is d:
            del self.duels[d.a.who]

    def duel_find(self, a, r):
        d = self.current(a)
        if d:
            return self.duel_view(d, a)
        t = now()
        if a not in self.seekers:
            self.limit(self.starts, a.id)
        since = self.seekers.get(a, (t, t))[0]
        # someone about as good as you; the longer either of you waits, the less it matters
        foe, near = None, math.inf
        for x, (began, seen) in self.seekers.items():
            if x is a or seen < t - self.QUIET:
                continue
            gap = abs(x.rating - a.rating)
            if gap <= 100 + 40 * max(t - since, t - began) / 1000 and gap < near:
                foe, near = x, gap
        if foe is None:
            self.seekers[a] = (since, t)
            return {"phase": "seek", "seeking": sum(s[1] >= t - self.QUIET for s in self.seekers.values()), "waited": (t - since) // 1000}
        self.seekers.pop(a, None)
        del self.seekers[foe]
        d = self.duels[foe] = Duel(foe)
        d.rated = True
        self.pair(d, a)
        return self.duel_view(d, a)

    def pair(self, d, b):
        d.b, d.a.seen, d.made = Fighter(b), now(), now()
        self.duels[b] = d

    def duel_host(self, a, r):
        d = self.current(a)
        if d:
            return self.duel_view(d, a)
        self.limit(self.starts, a.id)
        self.seekers.pop(a, None)
        level, l = r.body.str("level") or "", None
        if level:
            l = self.levels.get(level)
            if l is None or l.hidden and not self.may_see(l, a):
                raise ApiError(404, "no_level", "THAT LEVEL IS GONE.")
            if not l.tune:
                raise ApiError(400, "bad_song", "DUELS NEED A LEVEL WITH A BUILT-IN SONG.")
            self.new_enough(l, r)
        d = self.duels[a] = Duel(a)
        if l:
            d.level, d.least = l.id, max(1, l.length - 1)
        while not d.code or d.code in self.hosted:
            d.code = new_id(6, "ABCDEFGHJKMNPQRSTUVWXYZ23456789")
        self.hosted[d.code] = d
        return self.duel_view(d, a)

    def duel_join(self, a, r):
        if not self.codes.take(a.id) or not self.codes.take(r.address):
            raise ApiError(429, "slow_down", "TOO MANY TRIES. WAIT A MINUTE.")
        d = self.hosted.get(up((r.body.str("code") or "").strip()))
        if d is None or d.a.seen < now() - self.QUIET:
            raise ApiError(404, "no_duel", "NOBODY IS WAITING WITH THAT CODE.")
        if d.a.who is a:
            raise ApiError(400, "own_duel", "THAT IS YOUR OWN CODE. GIVE IT TO A FRIEND.")
        if d.level in self.levels:
            self.new_enough(self.levels[d.level], r)
        mine = self.current(a)
        if mine:
            return self.duel_view(mine, a)
        self.seekers.pop(a, None)
        del self.hosted[d.code]
        self.pair(d, a)
        return self.duel_view(d, a)

    def duel_state(self, a, r):
        d = self.duels.get(a)
        if d is None:
            raise ApiError(404, "no_duel", "THAT DUEL IS OVER.")
        me, b = d.of(a), r.body
        me.seen = now()
        if not d.over and d.b is not None:
            me.ready = me.ready or b.yes("ready")
            if not d.start and d.a.ready and d.b.ready:
                d.start = now() + self.COUNTDOWN
            gone = (now() - d.start) / 1000 if d.start else -1
            if gone > 0 and not me.dead and not me.done:      # believe nothing that could not have happened yet, or that goes backwards
                me.at = max(me.at, min(gone + 1, b.num("at")))
                me.hp = max(0, min(100, b.int("hp", me.hp)))
                me.score = max(me.score, min(int(gone + 1) * 24 * 1500, b.int("score")))
                me.combo = max(0, min(LevelData.MOST * 3, b.int("combo")))
                if b.yes("dead"):
                    me.dead, me.hp = True, 0
                elif b.yes("done") and gone >= d.least:
                    me.done = True
            self.judge(d)
        return self.duel_view(d, a)

    def duel_leave(self, a, r=None):
        self.seekers.pop(a, None)
        d = self.duels.get(a)
        if d is not None:
            if not d.over:
                if d.b is None:
                    self.unhost(d)
                else:
                    d.of(a).left = True
                    self.judge(d)
            self.duels.pop(a, None)
        return {"ok": True}

    def judge(self, d):
        if d.over:
            return
        a, b = d.a, d.b
        if a.left or b.left:
            if not d.start:
                self.end(d, None, "THE DUEL NEVER STARTED")
            elif a.left and b.left:
                self.end(d, None, "BOTH PLAYERS LEFT")
            else:
                self.end(d, b if a.left else a, "THE OTHER PLAYER LEFT")
        elif a.dead and b.dead:
            if abs(a.at - b.at) > 0.05:
                self.end(d, a if a.at > b.at else b, "LAST LIGHT STANDING")
            else:
                self.points(d)
        elif a.dead and b.at >= a.at:                # only once the other has lived longer than that
            self.end(d, b, "THE OTHER LIGHT WENT OUT")
        elif b.dead and a.at >= b.at:
            self.end(d, a, "THE OTHER LIGHT WENT OUT")
        elif a.done and b.done:
            if a.hp != b.hp:
                self.end(d, a if a.hp > b.hp else b, "MORE FLAME LEFT AT THE END")
            else:
                self.points(d)

    def points(self, d):
        if d.a.score != d.b.score:
            self.end(d, d.a if d.a.score > d.b.score else d.b, "SAME FLAME, HIGHER SCORE")
        else:
            self.end(d, None, "EXACTLY EVEN")

    def end(self, d, winner, why):
        d.over, d.winner, d.why = now(), winner, why
        if winner is None:
            return
        w, l = winner.who, d.against(winner).who
        # the same two players only count three times, and then once every four hours
        if not d.rated or not self.pairs.take("".join(sorted((w.id, l.id)))):
            return
        gain = max(1, round(32 * (1 - 1 / (1 + 10 ** ((l.rating - w.rating) / 400)))))
        winner.change, d.against(winner).change = gain, -min(gain, l.rating)
        w.rating, l.rating = w.rating + gain, max(0, l.rating - gain)
        w.wins, l.losses = w.wins + 1, l.losses + 1
        self.store.keep(w)
        self.store.keep(l)

    def duel_beat(self):
        """Once a second: players who went quiet lose, and old duels are tidied away."""
        t = now()
        for x in [x for x, s in self.seekers.items() if s[1] < t - self.QUIET or x.banned or x.id not in self.store.accounts]:
            del self.seekers[x]
        for d in set(self.duels.values()):
            if d.b is None:
                if d.a.seen < t - self.QUIET or d.made < t - 900000 or d.a.who.banned:
                    self.unhost(d)
            elif not d.over:
                for f in (d.a, d.b):
                    if f.seen < t - self.QUIET or f.who.id not in self.store.accounts or f.who.banned:
                        f.left = True
                if not d.start and d.made < t - self.LOADING:
                    self.end(d, None, "THE DUEL NEVER STARTED")
                elif d.start and t - d.start > (LevelData.LONGEST + 30) * 1000:
                    self.end(d, None, "TIME RAN OUT")
                else:
                    self.judge(d)
            elif d.over < t - self.LINGER:
                for f in (d.a, d.b):
                    if self.duels.get(f.who) is d:
                        del self.duels[f.who]

    def duel_view(self, d, a):
        me = d.of(a)
        o = dict(phase="over" if d.over else "host" if d.b is None else "go" if d.start else "ready", id=d.id, code=d.code, seed=d.seed, level=d.level, rated=d.rated,
                 startIn=d.start - now() if d.start else 0)
        if d.b is not None:
            foe = d.against(me)
            o.update(foe=self.card(foe.who), at=foe.at, hp=foe.hp, score=foe.score, combo=foe.combo, dead=foe.dead, done=foe.done)
        if d.over:
            o.update(result=0 if d.winner is None else 1 if d.winner is me else -1, why=d.why, change=me.change, rating=a.rating)
        return o


def day(ms):
    if ms > now() + 3650 * DAY:
        return "forever"
    return datetime.datetime.fromtimestamp(ms / 1000).strftime("%Y-%m-%d %H:%M")


# ---------------------------------------------------------------- the control hub's side
class Hub:
    """Everything the control hub and the > prompt can do. Only someone who holds the panel key, or sits at this window, gets here."""
    ROWS = 20

    def __init__(self, server):
        self.g, self.store = server, server.store

    async def handle(self, r):
        if r.method != "POST" or r.path != "/hub" or not r.token or not same(r.token, self.store.panel_key):
            raise ApiError(403, "not_allowed", "no")
        return await self.do(r.body, "HUB")

    async def do(self, b, by):
        what = b.str("do") or ""
        f = getattr(self, "do_" + what, None) if re.fullmatch("[a-z_]+", what) else None
        if f is None:
            raise ApiError(400, "bad_request", "DO WHAT?")
        out = f(b, by)
        return await out if asyncio.iscoroutine(out) else out

    def player(self, name):
        a = self.store.by_name.get(up(name or "").strip())
        if a is None:
            raise ApiError(404, "no_player", "No player is called %s." % (name or "that"))
        return a

    def level(self, id):
        id = (id or "").strip()
        l = self.g.levels.get(id.lower())
        if l is None:
            hits = [x for x in self.g.levels.values() if x.name == up(id)]
            if len(hits) > 1:
                raise ApiError(409, "many", "%d levels have that name. Use the id: %s" % (len(hits), ", ".join(x.id for x in hits[:8])))
            l = hits[0] if hits else None
        if l is None:
            raise ApiError(404, "no_level", "There is no level %s." % (id or "like that"))
        return l

    def page(self, rows, b, show):
        n = max(0, b.int("page"))
        return dict(total=len(rows), size=self.ROWS, rows=[show(x) for x in rows[n * self.ROWS:(n + 1) * self.ROWS]])

    # ------------------------------------------------------------- looking
    def do_overview(self, b, by):
        g, s, t = self.g, self.store, now()
        g.count_players(True)
        people = s.accounts.values()
        today = datetime.date.today()
        days = {(today - datetime.timedelta(d)).isoformat(): [0, 0] for d in range(13, -1, -1)}
        for i, things in enumerate((people, g.levels.values())):
            for x in things:
                d = datetime.date.fromtimestamp(x.made / 1000).isoformat() if 0 < x.made < 4e12 else ""
                if d in days:
                    days[d][i] += 1
        backups = s.backups()
        todo = []
        if s.setup_code:
            todo.append("There is no owner yet. Make an account in the game, then make it the owner on the Players page.")
        for a in people:
            if a.owner and not a.two_step:
                todo.append("%s is an owner without 2FA. Turn it on in the game, under the account menu." % a.name)
        if s.used_total > g.set.serverMb * 1048576 * 0.85:
            todo.append("The server's storage is almost full.")
        if s.accounts and not any(k["at"] > t - 7 * DAY for k in backups):
            todo.append("There is no backup from the last 7 days.")
        if g.door.tunnel > t - DAY:
            todo.append("Players are arriving through a tunnel, and they all share one limit. Turn on the setting Behind a tunnel (trustProxy), then restart.")
        if g.set.maintenance:
            todo.append("Maintenance is on, so only staff can play online.")
        return dict(name=g.set.name, message=g.set.message, version=VERSION, started=g.started, at=t, online=g.online, players=len(people), levels=len(g.levels),
                    comments=sum(len(l.comments) for l in g.levels.values()), duels=sum(1 for d in set(g.duels.values()) if d.b and not d.over), used=s.used_total,
                    room=g.set.serverMb * 1048576, banned=sum(a.banned for a in people), port=g.set.port, internet=g.set.openToInternet, secure=bool(g.fingerprint),
                    maintenance=g.set.maintenance, signUps=g.set.signUps, uploads=g.set.uploads, history=list(g.history),
                    days=[dict(day=d, players=v[0], levels=v[1]) for d, v in days.items()], todo=todo, backup=backups[0]["at"] if backups else 0,
                    staff=s.tail("staff-log.txt", 6)[::-1])

    def show_player(self, a):
        p = self.g.playing.get("a" + a.id) if self.g.is_online(a) else None
        return dict(self.g.card(a), id=a.id, seen=a.seen, used=self.store.used.get(a.id, 0), limit=self.g.limit_of(a), ownLimit=a.limit >= 0, banned=a.banned, banUntil=a.banUntil,
                    banWhy=a.banWhy, muted=a.muted, muteUntil=a.muteUntil, twoStep=a.two_step, devices=len(a.tokens), playing=p[1] if p else "", address=p[2] if p else "")

    PLAYER_FILTERS = {"online": lambda g, a: g.is_online(a), "banned": lambda g, a: a.banned, "muted": lambda g, a: a.muted, "staff": lambda g, a: a.staff, "verified": lambda g, a: a.verified}
    PLAYER_SORTS = {"seen": lambda g, a: -a.seen, "new": lambda g, a: -a.made, "name": lambda g, a: a.name, "stars": lambda g, a: -g.stars.get(a.id, 0),
                    "rating": lambda g, a: -a.rating, "storage": lambda g, a: -g.store.used.get(a.id, 0)}

    def do_players(self, b, by):
        g, q = self.g, up(b.str("q")).strip()
        keep, order = self.PLAYER_FILTERS.get(b.str("filter")), self.PLAYER_SORTS.get(b.str("sort"), self.PLAYER_SORTS["seen"])
        rows = sorted((a for a in self.store.accounts.values() if q in a.name and (keep is None or keep(g, a))), key=lambda a: order(g, a))
        return self.page(rows, b, self.show_player)

    def do_player(self, b, by):
        a = self.player(b.str("name"))
        said = [self.show_comment(l, c) for l in self.g.levels.values() for c in l.comments if c["who"] == a.id]
        return dict(self.show_player(a), levels=[self.show_level(l) for l in sorted(self.g.levels.values(), key=lambda l: -l.made) if l.owner == a.id][:50],
                    comments=sorted(said, key=lambda c: -c["at"])[:30])

    def show_level(self, l):
        t = self.g.songs.get(l.songFile)
        return dict(self.g.level_card(l), hidden=l.hidden, ratedFace=l.rated, songRights=t.rights if t else "", songNote=t.note if t else "")

    LEVEL_FILTERS = {"featured": lambda l: l.featured > 0, "hidden": lambda l: l.hidden, "rated": lambda l: l.rated >= 0, "unrated": lambda l: l.rated < 0}
    LEVEL_SORTS = dict(GameServer.ORDERS, name=lambda l: l.name, size=lambda l: -l.bytes, disliked=lambda l: (l.up - l.down, -l.down))

    def do_levels(self, b, by):
        q, names = up(b.str("q")).strip(), self.store.accounts
        keep, order = self.LEVEL_FILTERS.get(b.str("filter")), self.LEVEL_SORTS.get(b.str("sort"), self.LEVEL_SORTS["recent"])
        rows = sorted((l for l in self.g.levels.values() if (keep is None or keep(l)) and (q in l.name or q == up(l.id) or q in names[l.owner].name or q in l.songName)), key=order)
        return self.page(rows, b, self.show_level)

    def do_level(self, b, by):
        l = self.level(b.str("id"))
        shape, bpm = [0] * 60, 0
        try:
            d = LevelData(self.store.read_text(self.g.data_file(l)) or "")
            for n in d.notes:
                shape[min(59, int(d.time(n[0]) / max(0.001, d.end) * 60))] += 1
            bpm = d.bpm
        except ValueError:
            pass
        who = self.g.ranked(l)
        return dict(self.show_level(l), shape=shape, bpm=bpm, board=[self.g.board_row(l, i, x) for i, x in enumerate(who[:20])],
                    talk=[self.show_comment(l, c) for c in l.comments[::-1]][:100])

    def show_comment(self, l, c):
        by = self.store.accounts[c["who"]]
        return dict(id=c["id"], level=l.id, levelName=l.name, by=by.name, banned=by.banned, muted=by.muted, text=c["text"], percent=c["percent"], at=c["at"], likes=len(c["likes"]))

    def do_comments(self, b, by):
        q, names = up(b.str("q")).strip(), self.store.accounts
        rows = [(c["at"], l, c) for l in self.g.levels.values() for c in l.comments if q in c["text"] or q == names[c["who"]].name or q in l.name]
        rows.sort(key=lambda x: -x[0])
        return self.page(rows, b, lambda x: self.show_comment(x[1], x[2]))

    def do_songs(self, b, by):
        g, q, rows = self.g, up(b.str("q")).strip(), []
        for t in g.songs.values():
            row = dict(g.track_card(t), note=t.note, at=t.at, levels=[dict(id=x.id, name=x.name, by=self.store.accounts[x.owner].name) for x in sorted(g.uses.get(t.sha, ()), key=lambda l: -l.downloads)])
            if any(q in x for x in (t.title, t.artist, str(t.song), t.note, row["by"], *(x["by"] for x in row["levels"]))) or q == up(t.sha):
                rows.append(row)
        rows.sort(key=lambda x: (-x["points"] if q or b.str("sort") == "points" else 0, -x["at"]))
        return dict(self.page(rows, b, lambda x: x), blocks=sorted(g.song_blocks, key=lambda x: -x.long("at")), stored=sum(t.bytes for t in g.songs.values()), on=g.set.songs)

    def do_act_song(self, b, by):
        """Takes a song off the server and off every level. With block, neither the file, the same sound with other tags, nor its Newgrounds number can come back."""
        g, t = self.g, self.g.songs.get(b.str("sha") or "")
        if not t:
            raise ApiError(404, "no_song", "That song is not on the server.")
        gone = {t.sha}
        if b.yes("block"):
            for song in {t.song} | {l.song for l in g.uses.get(t.sha, ()) if l.song}:
                g.song_blocks.append(Obj(id=new_id(), sha=t.sha, music=t.music, song=song, title=t.title, artist=t.artist, why=clean(b.str("why"), 100), at=now()))
            self.store.keep_text("songs-blocked.json", write_json(g.song_blocks))
            gone |= {x.sha for x in g.songs.values() if g.song_blocked(x.sha, x.song, x.music)}      # other files of the same song
        levels = [l for sha in gone for l in g.uses.get(sha, ())]
        g.binned -= gone                             # a level brought back from the bin comes without it
        for sha in gone:
            g.songs[sha].listed = False
        for l in levels:
            g.set_song(l, None)
        for sha in gone:
            g.settle(sha)
        self.store.log(by, "%s the song %s by %s" % ("removed and blocked" if b.yes("block") else "removed", t.title, t.artist))
        return dict(ok=True, levels=len(levels))

    def do_unblock_song(self, b, by):
        for x in self.g.song_blocks:
            if x.str("id") == b.str("id"):
                self.g.song_blocks.remove(x)
                self.store.keep_text("songs-blocked.json", write_json(self.g.song_blocks))
                self.store.log(by, "unblocked the song %s (%d)" % (x.str("title"), x.int("song")))
                return dict(ok=True)
        raise ApiError(404, "no_song", "That song is not blocked.")

    def do_live(self, b, by):
        g, t = self.g, now()
        people, where = self.store.accounts, {"L" + l.id.upper(): l.name for l in g.levels.values()}
        rows = [dict(name=people[k[1:]].name if k[0] == "a" and k[1:] in people else "", at=p[0], where=where.get(p[1], p[1]), address=p[2])
                for k, p in g.playing.items() if p[0] > t - 45000]
        rows.sort(key=lambda r: (r["name"] == "", r["name"]))
        duels = [dict(id=d.id, a=d.a.who.name, b=d.b.who.name if d.b else "", rated=d.rated, level=g.levels[d.level].name if d.level in g.levels else "", code="" if d.b else d.code,
                      phase="over" if d.over else "waiting" if not d.b else "playing" if d.start else "loading", hpA=d.a.hp, hpB=d.b.hp if d.b else 0,
                      scoreA=d.a.score, scoreB=d.b.score if d.b else 0, since=d.start or d.made, winner=d.winner.who.name if d.winner else "") for d in set(g.duels.values())]
        return dict(online=rows[:200], total=len(rows), duels=sorted(duels, key=lambda d: d["since"]), seeking=[a.name for a in g.seekers])

    def do_security(self, b, by):
        g, t = self.g, now()
        return dict(blocks=[dict(address=k, **v) for k, v in sorted(g.blocks.items(), key=lambda x: -x[1]["at"])], shut=[dict(address=k, until=u) for k, u in g.door.jail.items() if u > t],
                    events=list(g.events)[::-1], answered=g.door.answered, refused=g.door.refused, open=g.door.total, words=g.set.words, internet=g.set.openToInternet, fingerprint=g.fingerprint)

    async def do_log(self, b, by):
        await self.g.flush()
        return dict(staff=self.store.tail("staff-log.txt", 200)[::-1], server=list(self.g.recent)[::-1])

    def do_settings(self, b, by):
        s = self.g.set.dump()
        for k in ("certificate", "certificatePassword", "words"):
            s.pop(k)
        return dict(s, folder=self.store.dir, fingerprint=self.g.fingerprint, used=self.store.used_total)

    def do_backups(self, b, by):
        trash = []
        for id, o in read_records(self.store.path("trash")):
            a = self.store.accounts.get(o.sub("meta").str("owner"))
            trash.append(dict(id=id, name=o.sub("meta").str("name", "?"), by=a.name if a else "", at=o.long("at"), deletedBy=o.str("by", ""), can=a is not None))
        return dict(backups=self.store.backups(), trash=sorted(trash, key=lambda x: -x["at"]), auto=self.g.set.autoBackup)

    # ------------------------------------------------------------ changing
    LIVE = ("name", "message", "signUps", "uploads", "songs", "ownerNeeds2fa", "serverMb", "playerMb", "maxAccounts", "maintenance", "autoBackup", "openPanel", "words")
    LATER = ("port", "panelPort", "adminPort", "openToInternet", "trustProxy")      # these need a restart

    def do_set(self, b, by):
        v = b.sub("values")
        s = self.g.set
        ports = [v.long(k, getattr(s, k)) for k in ("port", "panelPort", "adminPort")]
        if len(set(ports)) < 3 or not all(1024 <= p <= 65535 for p in ports):
            raise ApiError(400, "bad_port", "The three ports must be different, and from 1024 to 65535.")
        changed = self.g.apply_settings(by, v, self.LIVE + self.LATER)
        return dict(changed=changed, restart=any(k in self.LATER for k in changed))

    def do_act_player(self, b, by):
        """b: name, act, and hours, why or mb."""
        a, act = self.player(b.str("name")), b.str("act")
        if a.owner and act in ("ban", "delete", "mute"):
            raise ApiError(403, "owner", "%s is an owner. Make them a normal player first." % a.name)
        if act == "delete":
            self.g.erase(a)
            self.store.log(by, "deleted the account " + a.name)
            return dict(gone=True)
        self.g.player_act(by, a, act, b)
        return self.show_player(a)

    def do_rename(self, b, by):
        a, name = self.player(b.str("name")), good_name(b.str("to"))
        if name != a.name and name in self.store.by_name:
            raise ApiError(409, "name_taken", "That name is taken.")
        self.store.log(by, "renamed %s to %s" % (a.name, name))
        del self.store.by_name[a.name]
        a.name = name
        self.store.by_name[name] = a
        self.store.keep(a)
        self.g.shelves.clear()
        return self.show_player(a)

    async def do_reset_password(self, b, by):
        a, new = self.player(b.str("name")), new_id(12)
        hashed = await self.g.heavy(Passwords.hash, new)
        if a.id not in self.store.accounts:
            raise ApiError(404, "no_player", "That account was just deleted.")
        a.password = hashed
        self.g.forget_tokens(a)
        self.g.misses.pop(a.name, None)
        self.store.keep(a)
        self.store.log(by, "reset the password of " + a.name)
        return dict(name=a.name, password=new)

    def do_act_level(self, b, by):
        """b: id, act, and face, comment or player."""
        g, l, act = self.g, self.level(b.str("id")), b.str("act")
        if act in ("feature", "unfeature"):
            g.feature(by, l, act == "feature")
        elif act == "rate":
            g.rate(by, l, b.int("face", -2))
        elif act in ("hide", "show"):
            l.hidden = act == "hide"
        elif act == "delete":
            g.trash_level(by, l)
            return dict(gone=True)
        elif act == "resetboard":
            g.clear_board(l)
        elif act == "clearvotes":
            l.likes, l.faces = {}, {}
            l.count()
        elif act == "removerun":
            a = self.player(b.str("player"))
            if a.id in l.best:
                g.pay(l, -1)
                del l.best[a.id]
                g.pay(l, 1)
                g.boards.clear()
            act += " of " + a.name
        elif act == "uncomment":
            c = g.find_comment(l, b.int("comment"))
            l.comments.remove(c)
            act = "deleted a comment (%s) on" % c["text"]
        else:
            raise ApiError(400, "bad_request", "DO WHAT?")
        if act not in ("feature", "unfeature", "rate"):
            self.store.log(by, "%s %s %s" % (act, l.id, l.name))
        g.keep_level(l)
        g.shelves.clear()
        return self.show_level(l)

    async def do_undelete(self, b, by):
        id = b.str("id") or ""
        await self.g.flush()
        for x, o in read_records(self.store.path("trash")):
            if x != id or x in self.g.levels:
                continue
            l = Level.read(x, o.sub("meta"), self.store.accounts)
            if l.owner not in self.store.accounts or not o.str("data"):
                raise ApiError(409, "no_owner", "The player who made that level is gone, so it cannot come back.")
            self.g.add_level(l)
            self.store.keep_text(self.g.data_file(l), o.str("data"))
            self.g.keep_level(l)
            self.store.drop(os.path.join("trash", x + ".json"))
            await self.g.flush()
            self.g.binned = self.g.songs_in_bin()
            self.store.log(by, "brought back level %s %s" % (l.id, l.name))
            return self.show_level(l)
        raise ApiError(404, "no_level", "That level is not in the bin.")

    def do_end_duel(self, b, by):
        for d in set(self.g.duels.values()):
            if d.id == b.str("id") and not d.over:
                self.store.log(by, "ended a duel")
                if d.b:
                    self.g.end(d, None, "STOPPED BY THE SERVER")
                else:
                    self.g.unhost(d)
        return dict(ok=True)

    def do_block(self, b, by):
        try:
            who = shorten((b.str("address") or "").strip().split("/")[0])
        except ValueError:
            raise ApiError(400, "bad_address", "That is not an address. It looks like 203.0.113.7.")
        if ipaddress.ip_address(who.split("/")[0]).is_loopback:
            raise ApiError(400, "bad_address", "That is this computer itself, so it cannot be blocked.")
        self.g.blocks[who] = dict(until=now() + int(max(1, min(FOREVER, b.num("hours", FOREVER))) * 3600000), why=clean(b.str("why"), 60), at=now())
        self.g.playing = {k: p for k, p in self.g.playing.items() if p[2] != who}
        return self.save_blocks(by, "blocked the address " + who)

    def do_unblock(self, b, by):
        who = (b.str("address") or "").strip()
        if self.g.blocks.pop(who, None) is None and self.g.door.jail.pop(who, None) is None:
            raise ApiError(404, "no_address", "That address is not blocked.")
        return self.save_blocks(by, "unblocked the address " + who)

    def save_blocks(self, by, what):
        self.store.keep_text("blocked.json", write_json(self.g.blocks))
        self.store.log(by, what)
        return dict(ok=True)

    async def do_backup(self, b, by):
        name = await self.g.backup()
        self.store.log(by, "made a backup " + name)
        return dict(name=name)

    def backup_name(self, b):
        name = b.str("name") or ""
        if not BACKUP.fullmatch(name) or not os.path.exists(self.store.path("backups", name)):
            raise ApiError(404, "no_backup", "There is no backup with that name.")
        return name

    def do_delete_backup(self, b, by):
        name = self.backup_name(b)
        os.remove(self.store.path("backups", name))
        self.store.log(by, "deleted the backup " + name)
        return dict(ok=True)

    async def do_restore(self, b, by):
        name = self.backup_name(b)
        await self.g.backup("before-restore")
        self.store.log(by, "restored the backup " + name)
        await self.g.flush()
        try:
            await asyncio.get_running_loop().run_in_executor(None, self.store.stage_backup, name)
        except (OSError, zipfile.BadZipFile) as e:
            raise ApiError(500, "bad_backup", "That backup could not be opened: %s" % e)
        return self.do_restart(b, by)

    async def bring_in(self, folder, by):
        if self.store.accounts:
            await self.g.backup("before-import")
        await self.g.flush()
        self.store.stage_folder(folder)
        self.g.finish("restart")

    def do_restart(self, b, by):
        asyncio.get_running_loop().call_later(0.4, self.g.finish, "restart")
        return dict(ok=True)

    def do_stop(self, b, by):
        asyncio.get_running_loop().call_later(0.4, self.g.finish, "stop")
        return dict(ok=True)


# ---------------------------------------------------------------- the > prompt
class Look:
    on = False

    @classmethod
    def paint(cls, code, s):
        return "\033[%sm%s\033[0m" % (code, s) if cls.on else str(s)


def bold(s): return Look.paint("1", s)
def dim(s): return Look.paint("2", s)
def orange(s): return Look.paint("38;5;208", s)
def green(s): return Look.paint("32", s)
def red(s): return Look.paint("31", s)


def size_of(n):
    for unit in ("B", "KB", "MB", "GB"):
        if n < 1024 or unit == "GB":
            return ("%d %s" if unit == "B" or n >= 100 else "%.1f %s") % (n, unit)
        n /= 1024


class Console:
    PROMPT = "> "
    GROUPS = [
        ("Control hub", [
            ("showpanel", "", "open the control hub in your browser"),
            ("hidepanel", "", "close the control hub"),
            ("lockpanel", "", "sign every browser out of the control hub")]),
        ("Server", [
            ("status", "", "who is online, storage, address"),
            ("message", "TEXT", "the welcome message in the game"),
            ("maintenance", "on|off", "only staff can play online while it is on"),
            ("signups", "on|off", "allow new accounts"),
            ("uploads", "on|off", "allow new levels"),
            ("songs", "on|off|[WORD]", "allow new songs, or list the uploaded ones"),
            ("settings", "", "show every setting"),
            ("set", "NAME VALUE", "change a setting"),
            ("log", "[staff]", "the last lines of the server log, or the staff log"),
            ("restart", "", "stop and start again"),
            ("stop", "", "save everything and close")]),
        ("Players", [
            ("players", "[WORD]", "list players"),
            ("player", "NAME", "everything about one player"),
            ("ban", "NAME [HOURS|forever] [REASON]", "ban a player (24 hours if you give no time)"),
            ("unban", "NAME", ""),
            ("mute", "NAME [HOURS|forever]", "stop a player from writing"),
            ("unmute", "NAME", ""),
            ("kick", "NAME", "sign a player out everywhere"),
            ("verify", "NAME", "give the verified mark (unverify takes it back)"),
            ("moderator", "NAME", "let a player ban, delete and feature"),
            ("normal", "NAME", "make staff a normal player again"),
            ("makeowner", "NAME", "make a player an owner"),
            ("limit", "NAME MB|usual", "how much a player may store"),
            ("rename", "NAME NEW", ""),
            ("resetpassword", "NAME", "give a player a new password"),
            ("reset2fa", "NAME", "turn off 2FA for a player who lost their phone"),
            ("deleteplayer", "NAME", "delete an account and its levels for good")]),
        ("Levels", [
            ("levels", "[WORD]", "list levels"),
            ("level", "ID", "everything about one level"),
            ("feature", "ID", "put a level on the featured tab (unfeature takes it off)"),
            ("rate", "ID easy|normal|hard|harder|insane|demon|votes", "set the difficulty"),
            ("hide", "ID", "hide a level from everyone but its maker (unhide shows it)"),
            ("deletelevel", "ID", "delete a level; it stays in the bin for 30 days"),
            ("undelete", "ID", "bring a level back from the bin"),
            ("removesong", "SONG [block] [REASON]", "take a song off the server; block keeps it out for good"),
            ("comments", "[WORD]", "the newest comments"),
            ("deletecomment", "LEVEL NUMBER", "")]),
        ("Safety", [
            ("block", "ADDRESS [HOURS] [REASON]", "keep an internet address out"),
            ("unblock", "ADDRESS", ""),
            ("blocks", "", "blocked addresses"),
            ("backup", "", "save a copy of everything now"),
            ("backups", "", "list the copies"),
            ("restore", "NAME", "go back to a copy"),
            ("import", "[FOLDER]", "bring in the data of the old server inside the game")]),
    ]
    ALSO = {"exit": "stop", "quit": "stop", "?": "help", "panel": "showpanel", "owner": "makeowner", "mod": "moderator", "unmod": "normal", "show": "unhide", "unmaintenance": "maintenance"}

    def __init__(self, server, loop, panel):
        self.g, self.hub, self.loop, self.panel = server, server.hub, loop, panel
        self.lock, self.asking = threading.Lock(), False
        self.typed = lambda: ""
        self.prompt = self.PROMPT
        if sys.stdin and sys.stdin.isatty():
            try:
                import readline
                names = sorted(n for n in dir(self) if n.startswith("c_"))
                readline.set_completer(lambda t, i: ([n[2:] + " " for n in names if n[2:].startswith(t)] + [None])[i] if readline.get_begidx() == 0 else None)
                readline.parse_and_bind("bind ^I rl_complete" if "libedit" in (readline.__doc__ or "") else "tab: complete")
                self.typed = readline.get_line_buffer
            except ImportError:
                pass

    def say(self, *lines):
        """Prints above the prompt, and puts back whatever is being typed."""
        with self.lock:
            again = self.asking and Look.on
            sys.stdout.write(("\r\033[K" if again else "") + "\n".join(str(l) for l in lines) + "\n" + (self.prompt + self.typed() if again else ""))
            sys.stdout.flush()

    def ask(self, prompt):
        self.prompt, self.asking = prompt, True
        try:
            return input(prompt)
        finally:
            self.asking = False

    def sure(self, question):
        return self.ask(question + " Type yes: ").strip().lower() in ("yes", "y")

    def wait_for(self, thing, seconds=120):
        async def run():
            r = thing() if callable(thing) else thing
            return await r if asyncio.iscoroutine(r) else r
        return asyncio.run_coroutine_threadsafe(run(), self.loop).result(seconds)

    def do(self, what, **kw):
        return self.wait_for(lambda: self.hub.do(Obj(kw, do=what), "CONSOLE"))

    def run(self, line):
        words = line.split()
        if not words:
            return
        name = words[0].lower().lstrip(">/")
        name = self.ALSO.get(name, name)
        f = getattr(self, "c_" + name, None) if name.isalnum() else None
        if f is None:
            close = [n for _, rows in self.GROUPS for n, _, _ in rows if name and (n.startswith(name[:3]) or name in n)]
            self.say(red("There is no command called " + name + ".") + (" Did you mean " + " or ".join(close[:3]) + "?" if close else "") + " Type help to see them all.")
            return
        try:
            f(*words[1:])
        except ApiError as e:
            self.say(red(e.words if any(c.islower() for c in e.words) else e.words.capitalize()))
        except TypeError as e:
            if "positional argument" not in str(e):
                raise
            use = [(n, a) for _, rows in self.GROUPS for n, a, _ in rows if n == name]
            self.say("Use it like this: " + bold(" ".join((use[0] if use else (name, "NAME")))))

    # ------------------------------------------------------------ commands
    def c_help(self, *_):
        for title, rows in self.GROUPS:
            self.say("", orange(title))
            for n, a, about in rows:
                self.say("  %s %s" % (bold(n) + " " + a + " " * max(1, 40 - len(n) - len(a)), dim(about)))
        self.say("")

    def c_showpanel(self):
        self.say(self.panel.open())

    def c_hidepanel(self):
        self.panel.stop()
        self.say("The control hub is closed. Type showpanel to open it again.")

    def c_lockpanel(self):
        self.panel.stop()
        s = self.g.store
        os.remove(s.path("panel-key.txt"))
        s.panel_key = s.keep_secret("panel-key.txt", new_token)
        self.say("Every browser is signed out of the control hub. Type showpanel to open it again.")

    def c_status(self):
        o = self.do("overview")
        up_for = (o["at"] - o["started"]) // 1000
        self.say(bold(o["name"]) + ("  " + red("MAINTENANCE") if o["maintenance"] else ""),
                 "  address    port %d, %s" % (o["port"], "open to the internet, encrypted" if o["internet"] else "this computer only"),
                 "  running    %dd %dh %dm" % (up_for // 86400, up_for // 3600 % 24, up_for // 60 % 60),
                 "  online     %d players, %d duels" % (o["online"], o["duels"]),
                 "  accounts   %d (%d banned)" % (o["players"], o["banned"]),
                 "  levels     %d, %d comments" % (o["levels"], o["comments"]),
                 "  storage    %s of %s" % (size_of(o["used"]), size_of(o["room"])),
                 "  data       " + self.g.store.dir)
        for t in o["todo"]:
            self.say("  " + orange("! ") + t)

    def switch(self, key, name, value):
        if value.lower() not in ("on", "off"):
            raise ApiError(400, "", "Say on or off.")
        self.do("set", values=Obj({key: value.lower() == "on"}))
        self.say("%s: %s" % (name, green("on") if value.lower() == "on" else red("off")))

    def c_maintenance(self, on): self.switch("maintenance", "Maintenance", on)
    def c_signups(self, on): self.switch("signUps", "New accounts", on)
    def c_uploads(self, on): self.switch("uploads", "New levels", on)

    def c_songs(self, *q):
        if len(q) == 1 and q[0].lower() in ("on", "off"):
            return self.switch("songs", "New songs", q[0])
        self.listing(self.do("songs", q=" ".join(q)), lambda x: "  %-8s  %-28s %-20s %8s  %3d points  by %s%s" % (x["sha"][:8], x["title"], x["artist"], size_of(x["bytes"]), x["points"], x["by"], ": " + x["note"] if x["note"] else ""), "add a word to search, or use the control hub")

    def c_removesong(self, song, *rest):
        found = [t for t in self.g.songs.values() if len(song) >= 6 and t.sha.startswith(song.lower())]
        if len(found) != 1:
            raise ApiError(404, "", "No song starts with %s. Type songs to see the code of each one." % song)
        t, block = found[0], bool(rest) and rest[0].lower() == "block"
        n = len(self.g.uses.get(t.sha, ()))
        if self.sure("Delete %s by %s%s? %d level%s." % (t.title, t.artist, " and block it" if block else "", n, " uses it" if n == 1 else "s use it")):
            self.do("act_song", sha=t.sha, block=block, why=" ".join(rest[1:]))
            self.say("Done.")

    def c_message(self, *words):
        self.do("set", values=Obj(message=" ".join(words)))
        self.say("The message is now: " + (self.g.set.message or "(nothing)"))

    def c_settings(self):
        for k, v in self.do("settings").items():
            if k in Hub.LIVE + Hub.LATER:
                self.say("  %-16s %-32s %s" % (k, {True: "on", False: "off"}.get(v, v) if isinstance(v, bool) else v, dim("after a restart") if k in Hub.LATER else ""))
        self.say("  %-16s %s" % ("words", ", ".join(self.g.set.words) or "(no blocked words)"))

    def c_set(self, key, *words):
        known = {k.lower(): k for k in Hub.LIVE + Hub.LATER}
        k, text = known.get(key.lower()), " ".join(words)
        if k is None:
            raise ApiError(400, "", "There is no setting called %s. Type settings to see them." % key)
        old = getattr(self.g.set, k)
        if isinstance(old, bool):
            if text.lower() not in ("on", "off", "true", "false", "yes", "no"):
                raise ApiError(400, "", "Say on or off.")
            v = text.lower() in ("on", "true", "yes")
        elif isinstance(old, int):
            if not text.isdigit():
                raise ApiError(400, "", "That must be a whole number.")
            v = int(text)
        else:
            v = [w.strip() for w in text.split(",")] if isinstance(old, list) else text
        if k == "openToInternet" and v and not self.sure("Anyone who knows your address could then reach this server."):
            return
        o = self.do("set", values=Obj({k: v}))
        self.say("%s is now %s.%s" % (k, getattr(self.g.set, k), " Type restart to use it." if o["restart"] else ""))

    def c_log(self, which="server"):
        self.say(*(self.do("log")["staff" if which == "staff" else "server"][:25][::-1] or ["Nothing yet."]))

    def c_restart(self):
        self.g.loop_finish("restart")
        time.sleep(3600)                             # the program is replaced while this waits

    def c_stop(self):
        self.g.loop_finish("stop")
        time.sleep(3600)

    def player_row(self, a):
        marks = [m for m, on in (("online", a["online"]), (a["role"], a["role"] != "player"), ("verified", a["verified"]), ("BANNED", a["banned"]), ("muted", a["muted"])) if on]
        return "  %-16s %5d stars  %5d rating  seen %s  %s" % (a["name"], a["stars"], a["rating"], day(a["seen"]), " ".join(marks))

    def listing(self, o, show, more):
        if not o["rows"]:
            self.say("Nothing found.")
        for r in o["rows"]:
            self.say(show(r))
        if o["total"] > len(o["rows"]):
            self.say(dim("  and %d more; %s" % (o["total"] - len(o["rows"]), more)))

    def c_players(self, *q):
        self.listing(self.do("players", q=" ".join(q)), self.player_row, "add a word to search, or use the control hub")

    def c_player(self, name):
        a = self.do("player", name=name)
        self.say(self.player_row(a), "  joined %s, 2FA %s, signed in on %d devices, uses %s of %s" % (day(a["made"]), "on" if a["twoStep"] else "off", a["devices"], size_of(a["used"]), size_of(a["limit"])))
        if a["banned"]:
            self.say(red("  banned until %s %s" % (day(a["banUntil"]), a["banWhy"])))
        for l in a["levels"]:
            self.say(self.level_row(l))

    def act(self, name, act, words, **kw):
        a = self.do("act_player", name=name, act=act, **kw)
        self.say("%s %s." % (a["name"] if "name" in a else up(name), words))

    @staticmethod
    def hours(rest, usual):
        if rest and rest[0].lower() == "forever":
            return FOREVER, " ".join(rest[1:])
        if rest and re.fullmatch(r"\d{1,7}", rest[0]):
            return int(rest[0]), " ".join(rest[1:])
        return usual, " ".join(rest)

    def c_ban(self, name, *rest):
        hours, why = self.hours(rest, 24)
        self.act(name, "ban", "is banned %s" % ("forever" if hours >= FOREVER else "for %d hours" % hours), hours=hours, why=why)

    def c_mute(self, name, *rest):
        hours, _ = self.hours(rest, 24)
        self.act(name, "mute", "cannot write %s" % ("any more" if hours >= FOREVER else "for %d hours" % hours), hours=hours)

    def c_unban(self, name): self.act(name, "unban", "is not banned any more")
    def c_unmute(self, name): self.act(name, "unmute", "can write again")
    def c_kick(self, name): self.act(name, "kick", "is signed out everywhere")
    def c_verify(self, name): self.act(name, "verify", "is verified")
    def c_unverify(self, name): self.act(name, "unverify", "is not verified any more")
    def c_moderator(self, name): self.act(name, "moderator", "is a moderator. The tools in the game open once they turn on 2FA")
    def c_normal(self, name): self.act(name, "player", "is a normal player")
    def c_reset2fa(self, name): self.act(name, "off2fa", "has no 2FA now, and must sign in again")

    def c_makeowner(self, name):
        a = self.do("player", name=name)
        if self.sure("Let %s control everything from inside the game?" % a["name"]):
            self.act(name, "owner", "is an owner. The tools in the game open once they turn on 2FA")

    def c_limit(self, name, mb):
        if mb != "usual" and not mb.isdigit():
            raise ApiError(400, "", "Give a number of MB, or usual.")
        self.act(name, "limit", "may store " + ("the usual amount" if mb == "usual" else mb + " MB"), mb=-1 if mb == "usual" else int(mb))

    def c_rename(self, name, to):
        self.say("Done. The new name is " + self.do("rename", name=name, to=to)["name"] + ".")

    def c_resetpassword(self, name):
        o = self.do("reset_password", name=name)
        self.say("The new password of %s is %s" % (o["name"], bold(o["password"])), "Give it to them privately. They can change it in the game.")

    def c_deleteplayer(self, name):
        a = self.do("player", name=name)
        if self.sure("Delete %s, %d levels and all their comments for good?" % (a["name"], len(a["levels"]))):
            self.act(name, "delete", "is deleted")

    def level_row(self, l):
        marks = [m for m, on in (("featured", l["featured"]), ("HIDDEN", l["hidden"]), ("rated", l["rated"])) if on]
        return "  %s  %-24s by %-15s %-7s %4d plays  +%d -%d  %s" % (l["id"], l["name"], l["by"], FACES[l["face"]] if l["face"] >= 0 else FACES[l["suggest"]].lower() + "?" if l["suggest"] >= 0 else "-", l["downloads"], l["up"], l["down"], " ".join(marks))

    def c_levels(self, *q):
        self.listing(self.do("levels", q=" ".join(q)), self.level_row, "add a word to search, or use the control hub")

    def c_level(self, *id):
        l = self.do("level", id=" ".join(id))
        self.say(self.level_row(l), "  %d arrows, %d:%02d, %s, made in game version %s" % (l["notes"], l["length"] // 60, l["length"] % 60, l["songName"] or l["tune"], l["version"]))
        for c in l["talk"][:10]:
            self.say(self.comment_row(c))

    def act_level(self, id, act, words, **kw):
        l = self.do("act_level", id=" ".join(id), act=act, **kw)
        self.say("%s %s." % (l.get("name", " ".join(id)), words))

    def c_feature(self, *id): self.act_level(id, "feature", "is featured")
    def c_unfeature(self, *id): self.act_level(id, "unfeature", "is not featured any more")
    def c_hide(self, *id): self.act_level(id, "hide", "is hidden")
    def c_unhide(self, *id): self.act_level(id, "show", "is shown again")

    def c_rate(self, *words):
        face = words[-1].upper() if words else ""
        if len(words) < 2 or face not in FACES + ["VOTES"]:
            raise ApiError(400, "", "Use it like this: rate ID easy|normal|hard|harder|insane|demon|votes")
        self.act_level(words[:-1], "rate", "is decided by votes" if face == "VOTES" else "is now " + face, face=FACES.index(face) if face in FACES else -1)

    def c_deletelevel(self, *id):
        l = self.do("level", id=" ".join(id))
        if self.sure("Delete %s by %s?" % (l["name"], l["by"])):
            self.do("act_level", id=l["id"], act="delete")
            self.say("Deleted. To bring it back within 30 days: undelete " + l["id"])

    def c_undelete(self, id):
        self.say(self.do("undelete", id=id)["name"] + " is back.")

    def comment_row(self, c):
        return "  %s #%-4d %-15s %s  %s" % (c["level"], c["id"], c["by"], c["text"], dim("on " + c["levelName"]))

    def c_comments(self, *q):
        self.listing(self.do("comments", q=" ".join(q)), self.comment_row, "add a word to search, or use the control hub")

    def c_deletecomment(self, level, number):
        self.do("act_level", id=level, act="uncomment", comment=int(number.lstrip("#")) if number.lstrip("#").isdigit() else -1)
        self.say("Deleted.")

    def c_block(self, address, *rest):
        hours, why = self.hours(rest, FOREVER)
        self.do("block", address=address, hours=hours, why=why)
        self.say(address + " is blocked.")

    def c_unblock(self, address):
        self.do("unblock", address=address)
        self.say(address + " may visit again.")

    def c_blocks(self):
        self.say(*(["  %-24s until %s  %s" % (b["address"], day(b["until"]), b["why"]) for b in self.do("security")["blocks"]] or ["No address is blocked."]))

    def c_backup(self):
        self.say("Saved: " + self.g.store.path("backups", self.do("backup")["name"]))

    def c_backups(self):
        self.say(*(["  %-38s %s  %s" % (b["name"], day(b["at"]), size_of(b["bytes"])) for b in self.do("backups")["backups"]] or ["No backups yet. Type backup to make one."]))

    def c_restore(self, name):
        if self.sure("Go back to %s? Accounts and levels made since then disappear (a copy of now is saved first)." % name):
            self.do("restore", name=name)
            time.sleep(3600)

    def c_import(self, *folder):
        found = [f for f, _, _ in game_servers()] if not folder else [os.path.abspath(os.path.expanduser(" ".join(folder)))]
        if not found or not os.path.isdir(os.path.join(found[0], "accounts")):
            raise ApiError(404, "", "No data from the server inside the game was found." + ("" if folder else " If you know the folder, type import FOLDER."))
        n, l = len(glob.glob(glob.escape(found[0]) + "/accounts/*.json")), len(glob.glob(glob.escape(found[0]) + "/levels/*.level"))
        self.say("Found %d accounts and %d levels in %s" % (n, l, found[0]))
        have = len(self.g.store.accounts)
        if self.sure("Bring them in?" + (" They REPLACE the %d accounts here (a copy is saved first)." % have if have else "")):
            self.wait_for(self.hub.bring_in(found[0], "CONSOLE"))
            time.sleep(3600)


class Panel:
    """Starts and stops panel.py, the control hub. It is its own program, and it only listens on this computer."""

    def __init__(self, server, say):
        self.g, self.say, self.p = server, say, None

    @property
    def running(self):
        return self.p is not None and self.p.poll() is None

    def start(self):
        if self.running:
            return True
        file = os.path.join(HERE, "panel.py")
        if not os.path.exists(file):
            return False
        self.p = subprocess.Popen([sys.executable, file, "--data", self.g.store.dir, "--child"], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
        return self.p.stdout.readline().strip() == b"ready"

    def stop(self):
        if self.running:
            self.p.stdin.close()                     # its sign to leave
            try:
                self.p.wait(3)
            except subprocess.TimeoutExpired:
                self.p.kill()
        self.p = None

    def link(self):
        """Works once, for two minutes. After that the browser stays signed in for 12 hours."""
        body = "link.%d.%s" % (now() + 120000, secrets.token_urlsafe(12))
        return "http://127.0.0.1:%d/enter?%s.%s" % (self.g.set.panelPort, body, hmac.new(self.g.store.panel_key.encode(), body.encode(), hashlib.sha256).hexdigest())

    def open(self):
        if not self.start():
            self.stop()
            return red("The control hub could not start.") + (" Is another program using port %d?" % self.g.set.panelPort if os.path.exists(os.path.join(HERE, "panel.py")) else " panel.py must be in the same folder as server.py.")
        link = self.link()
        far = "SSH_CONNECTION" in os.environ
        if not far and (sys.platform in ("darwin", "win32") or os.environ.get("DISPLAY") or os.environ.get("WAYLAND_DISPLAY")) and webbrowser.open(link):
            return "The control hub is opening in your browser. If it does not, open this link within 2 minutes:\n  " + link
        port = self.g.set.panelPort
        return "Open this link within 2 minutes:\n  " + link + ("\nFrom another computer, first run this there:\n  ssh -L %d:127.0.0.1:%d YOU@THIS-SERVER" % (port, port) if far else "")


# ---------------------------------------------------------------- start
BANNER = r"""
     _                              _   _
    / \   _ __ _ __ _____      ___ _| |_| |__  _ __ ___
   / _ \ | '__| '__/ _ \ \ /\ / / | | __| '_ \| '_ ` _ \
  / ___ \| |  | | | (_) \ V  V /| |_| |_| | | | | | | | |
 /_/   \_\_|  |_|  \___/ \_/\_/  \__, |\__|_| |_|_| |_| |_|
                                 |___/   server """


def welcome(server, console):
    s, g = server.set, server
    console.say(orange(BANNER) + dim(VERSION), "",
                "  " + bold(s.name) + (" is " + green("open") + " on port %d, %s" % (s.port, "to the internet (encrypted)" if s.openToInternet else "for this computer only")),
                "  %d accounts, %d levels, %s stored" % (len(g.store.accounts), len(g.levels), size_of(g.store.used_total)),
                dim("  data: " + g.store.dir), "",
                "  " + orange("What you can do here"),
                "    Players   ban, mute, kick, verify, make moderators, storage limits, reset passwords",
                "    Levels    feature, rate, hide, delete, bring back, remove comments",
                "    Safety    block addresses, blocked words, backups, logs of everything staff do",
                "    Server    live players and duels, maintenance, settings, restart, stop", "",
                "  Type " + bold("showpanel") + " for the control hub, " + bold("help") + " for every command, " + bold("stop") + " to close.")
    if g.fingerprint:
        console.say("  Key fingerprint: " + g.fingerprint[:16])
    if g.store.setup_code:
        console.say("", "  " + orange("No owner yet.") + " Make your account in the game with this owner code: " + bold(g.store.setup_code),
                    "  Or make a normal account, then type " + bold("makeowner NAME") + " here.")
    console.say("")


def offer_import(folder):
    """The first time only: the accounts made on the server inside the game can come along."""
    if glob.glob(glob.escape(folder) + "/accounts/*.json") or not sys.stdin.isatty():
        return
    for src, a, l in game_servers():
        print("The server inside your game has %d accounts and %d levels:\n  %s" % (a, l, src))
        if input("Bring them into this server? The originals are not changed. Type yes: ").strip().lower() in ("yes", "y"):
            Store(folder).stage_folder(src)
            return


def lock_folder(folder):
    """Two servers on the same data would ruin it."""
    f = open(os.path.join(folder, "lock"), "a+")
    try:
        if os.name == "posix":
            import fcntl
            fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
        else:
            import msvcrt
            f.seek(0)
            msvcrt.locking(f.fileno(), msvcrt.LK_NBLCK, 1)
    except OSError:
        raise SystemExit("This server is already running in another window.")
    return f


def main():
    p = argparse.ArgumentParser(description="Arrowythm server", epilog="Type help at the > prompt to see what it can do.")
    p.add_argument("--data", default=os.path.join(os.path.expanduser("~"), "ArrowythmServerData"), metavar="FOLDER", help="where the data is kept (usually %(default)s)")
    p.add_argument("--no-panel", action="store_true", help="do not open the control hub at the start")
    args = p.parse_args()
    if os.name == "posix":
        os.umask(0o077)                              # every file is for this user alone
    folder = os.path.abspath(os.path.expanduser(args.data))
    os.makedirs(folder, exist_ok=True)
    tty = bool(sys.stdin and sys.stdin.isatty())
    Look.on = sys.stdout.isatty() and "NO_COLOR" not in os.environ and os.environ.get("TERM") != "dumb"
    if os.name == "nt" and Look.on:
        os.system("")                                # lets old Windows windows show colours
    before = None
    if tty and os.name == "posix":
        import termios
        before = termios.tcgetattr(0)
    held = lock_folder(folder)
    offer_import(folder)

    out = {"say": lambda s: print(s, flush=True)}
    loop = asyncio.new_event_loop()
    asyncio.set_event_loop(loop)
    try:
        server = GameServer(folder, lambda s: out["say"](s))
        server.hub = Hub(server)
        server.handle_admin = server.hub.handle
        server.loop_finish = lambda how: loop.call_soon_threadsafe(server.finish, how)
        out["say"] = lambda s: None                  # the welcome says it better
        loop.run_until_complete(server.start())
    except SystemExit as e:
        print(red(str(e)), flush=True)
        os._exit(1)
    panel = Panel(server, None)
    console = Console(server, loop, panel)
    out["say"] = lambda s: console.say(dim(datetime.datetime.now().strftime("%H:%M ")) + (red(s) if s.startswith("ERROR") else s))

    def typing():
        welcome(server, console)
        again = os.environ.pop("ARROWYTHM_RESTARTED", None)
        if again:
            if again == "panel":
                panel.start()                        # the browser is still there and finds it again
        elif args.no_panel or not server.set.openPanel:
            pass
        else:
            console.say(panel.open(), "")
        while True:
            try:
                console.run(console.ask(Console.PROMPT))
            except EOFError:
                if not tty:
                    return                           # nobody at the keyboard: keep serving
                console.say("")
                server.loop_finish("stop")
                return
            except Exception as e:
                console.say(red("That did not work: %s" % (e or type(e).__name__)))

    for s in (signal.SIGINT, signal.SIGTERM):
        try:
            loop.add_signal_handler(s, server.finish, "stop")
        except (NotImplementedError, RuntimeError):
            signal.signal(s, lambda *_: server.loop_finish("stop"))
    threading.Thread(target=typing, daemon=True).start()
    loop.run_until_complete(server.done.wait())
    how = server.after
    print("\n" + ("Restarting..." if how == "restart" else "Saving and closing..."), flush=True)
    had_panel = panel.running
    panel.stop()
    loop.run_until_complete(server.stop())
    if before is not None:
        import termios
        termios.tcsetattr(0, termios.TCSANOW, before)
    held.close()
    if how == "restart":
        os.environ["ARROWYTHM_RESTARTED"] = "panel" if had_panel else "no"
        command = [sys.executable, os.path.abspath(__file__)] + sys.argv[1:]
        if os.name == "posix":
            os.execv(sys.executable, command)
        os._exit(subprocess.call(command))
    print("Everything is saved. Bye!", flush=True)
    os._exit(0)


if __name__ == "__main__":
    main()
