# Arrowythm server

- `server.py` is the server. It keeps the accounts, levels, comments, leaderboards and duels.
- `panel.py` is the control hub, a page in your browser. The server opens it for you.

Needs Python 3.9 or newer. Nothing to install.

## Start

1. In a terminal, go to this folder and type `python3 server.py`.
2. The first time, if it finds accounts and levels from the old server inside the game, it offers to bring them in. Type `yes`. The old data is only copied.
3. If there is no owner yet, it shows an owner code. In the game, choose MAKE AN ACCOUNT and enter that code.
4. Play. The game looks for the server on this computer (localhost, port 7777).

Type `help` at the `>` prompt for every command. The main ones: `showpanel`, `status`, `restart`, `stop`.

## Good to know

- The data is in `ArrowythmServerData` in your home folder. It is private: do not put it in Git or share it. `--data FOLDER` uses another place.
- The control hub only opens on the computer that runs the server, through a link that works once. `lockpanel` signs every browser out.
- A deleted level can come back for 30 days. A deleted account cannot, except from a backup.
- A backup is made every day, and the last 7 are kept.
- Songs: players can upload songs they are allowed to share, and pick from the ones already here. Each song is stored once and counts only for the player who uploaded it. A player has 50 MB for levels and songs together; change it in Settings, or for one player on their page.
- If a player deletes a song that levels still use, it leaves the browser but stays, and keeps counting for them, until no level uses it.
- If an artist complains, open Songs in the control hub and choose Remove and block. Levels with that song cannot be played until their creator picks another one, unless they also have a Newgrounds song.
- Backups do not hold the song files. If you restore on another computer, copy the `songs` folder too.
- Behind a tunnel such as Cloudflare Tunnel: keep "Open to the internet" off, turn "Behind a tunnel" on, and restart. Without it, all players share one limit.
- To open it straight to the internet: turn "Open to the internet" on. The connection is then encrypted with the server's own key.

`tests/` holds the checks: `python3 tests/attack.py` and `python3 tests/prompt.py`. They use their own temporary data, never yours. `tests/parity.py` and one part of `attack.py` compare with the old server inside the game, and need a copy of it.
