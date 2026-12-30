# Strontythm
A rhythm game inspired by Undyne the Undying in Undertale


## The game

A pixel shield-rhythm prototype. You are a small flame in a lantern, and a haunted weathervane is shooting arrows at you in time with the music.

```
python3 -m pip install -r requirements.txt
python3 strontythm.py
```

| Arrow | How to block it |
| --- | --- |
| White | Face it |
| Yellow | Swings a quarter turn clockwise when close, so face the next side round |
| Blue | Turn your back: shield faces the opposite way |
| Curved | Lands on a straight side or a corner, so watch the bend. Hold two keys for a corner. Corners block no other arrow |
| Green (rare) | Keep the shield there until the tail ends |
| Gold (rare) | Fast. Block it to heal; missing it does no harm |
| Black (rare) | Stops, waits, then rushes in |
| Spiral (rare) | Circles you before it strikes |
| Rainbow (rare) | Follow the rule of its last colour |

20 levels, each with its own foe and a full song. Levels 10 and 20 are bosses: the song plays twice, harder the second time.

Modes (title screen, or Tab on the level screen): **Normal**, **Mirror** (left and right swapped) and **Duet** (two players: WASD against arrow keys. Last flame standing wins, then most HP, then score).

Keys: arrows or WASD turn the shield, Z/Enter confirms, X/Esc goes back or pauses, F is fullscreen.

A playable tutorial with an endless flame starts the first time you press Play. Replay it any time from the main menu.

### Saves

Scores, settings and your last level save automatically:

- macOS: `~/Library/Application Support/Strontythm/save.json`
- Windows: `%APPDATA%\Strontythm\save.json`
- Linux: `~/.local/share/Strontythm/save.json`

### Music

No commercial songs are included. The game looks for your own copies in this folder, the folder above it, `~/Downloads` and `~/Music`: a file with "hopes" and "dreams" in its name for levels 11-20, and one with "death" and "glamo" for levels 1-10. Without them it plays a built-in original tune.

### Admin panel

Type `admin` on the title screen to change your starting HP, up to 999 or infinite. Runs with changed HP do not save best scores.

### Tuning

All difficulty numbers come from `difficulty(n)` near the top of `strontythm.py`, which works up to level 100. No two arrows land closer than `MIN_GAP` (0.1 s).
