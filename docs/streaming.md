# Streaming

Two ways to see a game that another computer draws. They share the part that captures, encodes and takes the input (`Scripts/Stream/StreamHost.cs`).

| | in a browser | *Play streamed*, in the game itself |
|---|---|---|
| started | `tools/stream.sh start` | `tools/server.sh start --play-streamed`, then *Join a game* > *Play streamed* |
| what is shown | that machine's own game window | a game started for whoever plays, joined to the server's world |
| line | HTTPS and a token, WebCodecs (`viewer.html`) | a plain WebSocket on the server's TCP port, on the home network |
| whose bag, journal, friends | that machine's | the player's own: they go along and come home |

## Play streamed

```
 the player's computer                      the server's machine
 ┌───────────────────────────┐   TCP 7777   ┌──────────────────────────────┐          ┌──────────────────────────────┐
 │ the game, --streamed      │◄── pictures ─┤ the dedicated host           │ loopback │ a game, --play-body          │
 │  PlayScreen (no world)    │    sound     │  PlayStreamedFeature         │◄────────►│  StreamHost + PlayBody       │
 │  PlayConnection, OwnFiles ├─── keys ────►│  PlayGateway, PlayProfile    │          │  draws on a screen of its own│
 └───────────────────────────┘    files     │  GameServer (UDP 7777) ◄─────┼── joins ─┤  joined as any guest         │
                                            └──────────────────────────────┘          └──────────────────────────────┘
```

- **The server** (`Scripts/Stream/PlayStreamedFeature.cs`; Linux): `--play-streamed[=port]` opens the gateway, by default on the game's port number
  over TCP, and `LanDiscovery`'s answer says so (`PlayPort`, `Playing`), so *Join a game* and the loading screen offer it. Open the port:
  `sudo ufw allow from 192.168.128.0/23 to any port 7777 proto tcp`. It needs an NVIDIA card (or an ffmpeg: slower) and, to draw where nobody
  sees it, Xvfb (`tools/get_xvfb.sh`, no root needed). One player at a time: a game takes about 4 GB of memory and 2 GB of the card's.
- **A line is plain**: meant for the network at home, as the game's own UDP is. Do not open the port to the internet.
- **The player's game** (`PlayStreamed.cs`, `PlayScreen.cs`) starts itself again with `--streamed=address`: no world is built. At once, without
  the server: the pointer, typing (a field of its own over the game's: `field`, `text`), F10 (picture, sound, stopping), F11, F12.
  A line that cannot carry what was chosen gets a lighter picture by itself (`Shared/PlayPace.cs`), and the finer one back later.
- **The game that draws** (`PlayBody.cs`) is the ordinary game. It shows nothing on its screen (`Unseen`): the stream takes every picture straight
  from the card, and putting it on Xvfb too cost 80 ms a picture. The pictures lie in a few buffers used over and over.
- **The player's own files** (`Shared/PlayProfile.cs`: bag, journal, friends, look) go along in the first message. What the game writes is sent home
  every 2 s and when it stops; the player's computer writes each file whole, keeps the ones from before as `*.before-stream`, and says which
  version it has. What did not get home waits at the server and comes first the next time, unless the player's own changed meanwhile: then theirs
  win, and the server's copy is put aside, never thrown away. Settings made while streaming stay at the server, per player.
- **A line that breaks**: the seat is kept for 60 s and the player's game tries again by itself. **Stopping**: the game says `written` once everything
  is on disk, the files go home, the player is told `over`; closing the world goes on after that, and is cut short after 6 s.
- **The video library** (`Native/video`, built by `tools/build_video_lib.sh`): H.264 to pictures for all platforms, and an NVIDIA card's encoder.

### What is said

The first message is the player's: `{"t":"play","proto":1,"id","name","lang","width","height","kbps","ui","files":{name:text}}`. `id` is a random
number the player's computer made up once (`user://streamed/id`).

| from the gateway (`type`) | |
|---|---|
| `seat` (`again`) | there is a game, or one is being started |
| `no` (`why`: taken, closing, version, failed; `by`) | there is not |
| `file` (`name`, `text`, `version`) | one of the player's own, answered with `got` (`name`, `version`) |
| `wait` | an answer to a `ping` while there is no game to give one |
| `over` (`why`: left, ended, failed, shut; `home`) | the end; `home`: every file was written down there |

| from the game (`type`), passed on | |
|---|---|
| `hello` (`description`: the avcC record, base64), binary 0 / 1 | the video: `[key][8 bytes: ms drawn][frame]` |
| binary 0x81 | the sound: `[rate: 4 bytes][int16 left, right...]` |
| `field` (`id`, 0: none; `open`, `x` `y` `w` `h` in shares of the picture, `px`, `text`, `hint`, `max`, `centre`, `keys`) | the text field that has the keyboard |
| `pointer` (`lock`), `cursor` (`shape`), `menu` (`open`) | what the pointer does, whether the menu is open |
| `bye` (`why`), `written` | it stops; all is written (`written` ends at the gateway) |
| `pong` (`c`, `s`) | |

| from the player (`t`) | |
|---|---|
| `gkey` (`d`, `k`, `p`, `u`, `s` `c` `a` `m`, `r`, `n`), `move`, `rel`, `btn`, `wheel`, `release` | keys and mouse (`StreamInput.cs`) |
| `text` (`id`, `v`, `caret`) | what is in the field now |
| `size` (`w`, `h`), `quality` (`kbps`), `keyboard` (`keys`: what is on which key there), `again` (a keyframe, and everything anew) | |
| `leave` | to the gateway: stop |
| `ping` (`c`) | every second |

### Trying it

- `Tests/StreamTest` (part of `tools/ci.sh`): the video library, the files with the line broken at every step, the gateway with a make-believe game,
  the pace. `--speed` times the encoder and the decoder.
- For real, on test ports and in data folders of their own: a server `--headless -- --dedicated --world=COPY.json --port=7791 --bind=127.0.0.1
  --play-streamed --play-flags="--mcp=8877"` (with MCP on the game that draws), and a player `-- --streamed=127.0.0.1:7791`, each with its own
  `XDG_DATA_HOME`. The server keeps the last ten games' logs in `user://play_streamed/logs`.
- Flags: `--streamed=address[:port]`, `--play-here` (whatever was chosen), `--play-streamed[=port]`, `--play-flags="..."`, `--play-body` (the server's own).
