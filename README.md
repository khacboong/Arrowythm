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
| Yellow | Swings 45 or 90 degrees when close, either way, different every run. The hook points the way: long for 90 (a side), short for 45 (a corner) |
| Blue | Turn your back: shield faces the opposite way |
| Curved | Lands on a straight side or a corner, so watch the bend. Hold two keys for a corner. A corner never covers the sides next to it |
| Green | Keep the shield there until the tail ends |
| Gold (rare) | Fast. Block it to heal; missing it does no harm |
| Black (rare) | Stops, waits, then rushes in |
| Spiral (rare) | Circles you before it strikes |
| Rainbow (rare) | Follow the rule of its last colour |

50 maps in five chapters, each with its own foe and a full song. Every tenth map is a boss: the song repeats, harder each time. Map 50 has three rounds and an ending. Beat a map to open the next one.

### Flame level

Clearing maps earns XP, up to level 20. Each level adds 4 HP (20 HP at level 1, 96 at level 20). Clearing all 50 maps once brings you to level 15; a second full run reaches 20 (replays give 85% XP). Duet uses your HP but earns no XP.

Modes (title screen, or Tab on the map screen): **Normal**, **Mirror** (left and right swapped) and **Duet** (two players: WASD against arrow keys. Last flame standing wins, then most HP, then score).

Keys: arrows or WASD turn the shield, Z/Enter confirms, X/Esc goes back or pauses, F is fullscreen.

A playable tutorial with an endless flame starts the first time you press Play. Replay it any time from the main menu.

### Saves

Scores, XP, opened maps, settings and your last map save automatically:

- macOS: `~/Library/Application Support/Strontythm/save.json`
- Windows: `%APPDATA%\Strontythm\save.json`
- Linux: `~/.local/share/Strontythm/save.json`

### Music

No commercial songs are included. The game looks for your own copies in this folder, the folder above it, `~/Downloads` and `~/Music`, by words in the file name:

| Maps | Words |
| --- | --- |
| 1-10 | death, glamo |
| 11-20 | hopes, dreams |
| 21-30 | true, hero |
| 31-40 | megalovania |
| 41-49 | asgore |
| 50 | finale |

If a song has no beat map yet, the game works out its beat the first time you play it. Missing songs are replaced by original built-in tunes.

### Admin panel

Type `admin` on the title screen to change your HP, up to 999 or infinite, or to open every map. Runs with changed HP, or on maps you have not reached, save no scores, XP or progress.

### Tuning

All difficulty numbers come from `difficulty(n)` near the top of `strontythm.py`, which works up to level 100. No two arrows land closer than `MIN_GAP` (0.2 s). Arrow speed depends on the attack: see `ATTACKS` and the `Attacks` class.
