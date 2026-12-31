# Arrowythm
A rhythm game inspired by Undyne the Undying in Undertale


## The game

A pixel shield-rhythm prototype. You are a small flame in a lantern, and a haunted weathervane is shooting arrows at you in time with the music.

```
python3 -m pip install -r requirements.txt
python3 arrowythm.py
```

| Arrow | How to block it |
| --- | --- |
| White | Face it |
| Yellow | Always swings a quarter turn clockwise when close, so block the next side round |
| Blue | Turn your back: shield faces the opposite way |
| Curved | Lands on a straight side or a corner, so watch the bend. Hold two keys for a corner. A corner never covers the sides next to it |
| Green | Keep the shield there until the tail ends |
| Gold (rare) | Fast. Block it to heal; missing it does no harm |
| Black (rare) | Stops, waits, then rushes in |
| Spiral (rare) | Circles you before it strikes |
| Rainbow (rare) | Follow the rule of its last colour |

50 maps in five chapters, each with its own foe. Every tenth map is a boss that changes form as it loses HP, and map 50 has an ending.

### Fighting

A map ends when the foe runs out of HP. Guard for 15 seconds, then the song pauses and you choose:

- **Strike**: pick a foe, then stop the spark in the middle of the diagonal. Closer to the middle does more damage. No foe goes down in fewer than 4 hits.
- **Bag**: eat fruit you caught. Apple 10 HP, butterscotch 18, ice cream 30, golden apple all of it. Only apples grow at first: butterscotch starts on map 11, ice cream on 21, golden apples on 31. Fruit arrows never hurt. They are rare, land on the beat, and turn up somewhere new every run. The bag is saved and works on every map.

Nine maps (23, 26, 29, 33, 35, 38, 44, 47 and the boss on 40) have two foes. You guard two lanterns by yourself there: WASD for the left, arrow keys for the right, with a slower beat shared between them. When one of them falls, you go back to a single lantern: only the other foe's arrows keep coming, and the beats that belonged to the fallen one stay empty.

Blocks in a row build a combo, shown beside the ring once it passes 5. Your score multiplier grows with it, up to x3 at a 100 combo, and each block adds 0.5% strike damage (up to 50%). A miss breaks it.

After a hit you cannot be hurt for 1 second.

Every turn is one attack style with a set pattern of arrows (see `STYLES`), and every few turns there is a special attack (`SPECIALS`).
 Beat a map to open the next one.

### Flame level

Clearing maps earns XP, up to level 20. Each level adds 4 HP (20 HP at level 1, 96 at level 20). Clearing all 50 maps once brings you to level 15; a second full run reaches 20 (replays give 85% XP). Duet uses your HP but earns no XP.

Modes (title screen, or Tab on the map screen): **Normal**, **Mirror** (left and right swapped) and **Duet** (two players: WASD against arrow keys. Last flame standing wins, then most HP, then score).

Keys: arrows or WASD turn the shield in steps of 45 degrees. The mouse turns it to any angle: push it the way you want to face, or circle it to go round and round. With two lanterns the mouse has the right one. With the mouse, a block counts when the arrow touches the shield, and it is PERFECT near the middle. The cursor is hidden while the game runs.

Z/Enter confirms, X/Esc goes back or pauses, F is fullscreen.

A playable tutorial with an endless flame starts the first time you press Play. Replay it any time from the main menu.

### Terms

The first time the game opens you must read and accept the terms, safety notice and privacy notice ([TERMS.md](TERMS.md)). Read them again any time from Options.

### Saves

Scores, XP, opened maps, your fruit bag, settings and your last map save automatically:

- macOS: `~/Library/Application Support/Arrowythm/save.json`
- Windows: `%APPDATA%\Arrowythm\save.json`
- Linux: `~/.local/share/Arrowythm/save.json`

The game used to be called Strontythm. A save from that time is picked up by itself.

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

All difficulty numbers come from `difficulty(n)` near the top of `arrowythm.py`, which works up to level 100. Arrows land at least 0.3 s apart, or 0.2 s from map 40 on (`min_gap`). Special attacks may fire bursts 0.1 s apart, but only from one side. Arrow speed depends on the attack: see `ATTACKS` and the `Attacks` class.
