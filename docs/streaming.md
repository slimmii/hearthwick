# Streaming

Two ways to see a game that another computer draws. They share the part that captures, encodes and takes the input (`Scripts/Stream/StreamHost.cs`).

| | in a browser | *Play streamed*, in the game itself |
|---|---|---|
| started | `tools/stream.sh start` | `tools/server.sh start --play-streamed` or `start --draw`, then *Join a game* > *Play streamed* |
| what is shown | that machine's own game window | a game started for whoever plays, joined to the server's world or to the player's own |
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

### One's own world

The player's own valley, drawn by the server: *Play streamed* > *In my own world*, or *My world, streamed* on the title screen. The world runs on the
player's computer, without a window, with the save, the clock, the living world and the AI players; the server gets none of it but a guest's copy.

```
 the player's computer                                        the server's machine
 ┌──────────────────────────────────────────────┐  TCP 7777   ┌─────────────────────────┐          ┌───────────────────────────┐
 │ PlayScreen ◄──────── pictures, sound ────────┼─────────────┤ PlayGateway             │◄────────►│ a game, --play-body       │
 │  │ starts, WorldLink       keys, files ──────┼────────────►│  (PlayStreamedFeature   │          │  --in-own-world           │
 │  ▼                                           │             │   or DrawServer)        │          │  draws; a guest, and the  │
 │ --dedicated --own-world-host ◄── PlayTunnel ─┼── packets ──┼─► a UDP port of its own ◄──── UDP ─┤  owner (own_hello)        │
 │  the save, the AI players (Claude Code)      │             └─────────────────────────┘          └───────────────────────────┘
 └──────────────────────────────────────────────┘
```

- **A server without a world**: `tools/server.sh start --draw` (the game with `--draw-server[=port]`, `DrawServer.cs`) only draws. It builds nothing and takes some
  250 MB till somebody comes; it answers the games that look on the network (`DrawPort`, `DrawProtocol`). It needs the card, Xvfb and the TCP port as above, not the
  UDP one from outside but for being found. A server with `--play-streamed` draws people's own worlds as well. One player at a time in either case. Both games must be able to
  join each other (`NetInfo.ProtocolVersion`), or the player is told which of the two is to be brought up to date.
- **The world** (`OwnWorld.cs`) is a dedicated host of the player's save, started once the server has given its seat. It takes about 1 GB of the player's memory and no
  graphics at all. Only its own computer can reach it (`GameServer.LocalPort`); nobody has to open a port at home. Who stands in the save is the player, where they are in
  the game elsewhere (`OwnerNow`), so the same save goes on in the ordinary way the next time. It saves every two minutes, when asked (Esc), and when it stops; it
  stops when the screen does, however that ends (`WorldLink.cs`: the line between them broke). `<save>.lock` keeps two of them off one save.
- **The way between them** (`Shared/PlayTunnel.cs`): the game that draws joins over UDP as any guest; its packets go through a second connection that the *player's*
  game makes to the gateway. When that breaks it is made again, and both games wait for each other meanwhile (`NetInfo.Patience`).
- **Whose it is**: the world has a key, made up at each start, that goes to the server with the first message and to the game that draws in its environment. Who
  shows it (`own_hello`) is the owner: they save, open the world to their network (others then join it directly, on the player's computer) and have the AI players' page. So
  *the server that draws is trusted with the world while it is drawn*: it could do there what its owner can. Let only a machine of your own or a friend's draw it.
- **The AI players** run where the world runs, with the Claude Code of the player's computer (docs/agents.md). F3 in the picture is a copy of their page
  (`Agents/Crew/CrewDesk.cs`, `CrewFeature.Far.cs`): what one does there is asked of the world. The server never sees a sign-in, only what the page shows.
- **What goes wrong** is said on the card: the world does not start or its save cannot be read (the save is left as it is), it stopped while one played, the server
  has no world of its own and was asked for that (`noworld`), the versions differ (`worldversion`). The world's log is `user://streamed/world.log`.

### What is said

The first message is the player's: `{"t":"play","proto":1,"id","name","lang","width","height","kbps","ui","files":{name:text}}`. `id` is a random
number the player's computer made up once (`user://streamed/id`). For one's own world `proto` is 2 (an older server refuses that, rather than put one into
its own world) and `"world":{"seed","key","protocol"}` goes along; `seat` then has the `tunnel`'s token, and the second connection begins with
`{"t":"tunnel","token"}` and carries the packets, one a message.

| from the gateway (`type`) | |
|---|---|
| `seat` (`again`, `tunnel`) | there is a game, or one is being started |
| `no` (`why`: taken, closing, version, noworld, worldversion, failed; `by`) | there is not |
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
  `XDG_DATA_HOME`. One's own world: `--streamed=127.0.0.1:7791 --my-world --save=COPY.json --world-flags="--mcp=8878 --port=7795"` (flags for the
  world's game: MCP there, and the port it is opened to others on), against the same server or `--headless -- --draw-server=7791 --bind=127.0.0.1 --play-flags=...`. Set
  `HW_CLAUDE` to a fake in the player's environment. The server keeps the last ten games' logs in `user://play_streamed/logs`.
- Flags: `--streamed=address[:port]`, `--my-world`, `--world-flags="..."`, `--draw-server[=port]`, `--own-world-host` and `--in-own-world` (the game's own), `--play-here` (whatever was chosen), `--play-streamed[=port]`, `--play-flags="..."`, `--play-body` (the server's own).
