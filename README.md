# Arrowythm

Version 0.0.3

A rhythm game made in Unity. You are a small flame in a lantern, and arrows fly at you in time with the music. Turn your shield to face them.

## Play

1. Install Unity 6000.3.8f1.
2. Open this folder as a project in Unity Hub.
3. Open `Assets/Arrowythm/Arrowythm.unity` and press Play.

- **Shield:** arrow keys, WASD, the mouse or a controller. Hold two keys for a corner.
- **Menus:** click, or Z / Enter to choose and X / Esc to go back.

## What is in it

- 6 main maps, one for each song, for a single player or 2 players. You have 10 hits on each. Between turns, stop the spark dead centre to do 20 damage. Every arrow is fixed: the charts are in `Assets/Arrowythm/Resources/Arrowythm/Charts`. If the song ends first, it starts again with harder arrows, which are fixed too.
- 9 arrows: White, Yellow, Curved, Green, Blue, Stepper, Slider, Double and U-Turn.
- A level editor with your own songs, song speed, backgrounds and Dual, where a second lantern joins in.
- Online levels with likes, comments, ratings, leaderboards and live duels.

No commercial songs are included. The game plays its own tunes when it does not find your copy of a song.

## Server

The game finds online levels through a server, which is a separate Python program in [ArrowythmServer](ArrowythmServer/README.md). It needs Python 3.9 or newer and nothing else:

```
cd ArrowythmServer
python3 server.py
```

It keeps accounts, levels and keys in `ArrowythmServerData` in your home folder. That folder is private: never put it in Git.

## Where things are

| Folder | What |
| --- | --- |
| `Assets/Arrowythm/Scripts` | The game's code |
| `ArrowythmServer` | The server and its control hub |
| `old-python-version` | The first version of the game, in Python. It is not updated any more |

The version number is in `Assets/Arrowythm/Scripts/Release.cs`.

## License

[MIT](LICENSE)
