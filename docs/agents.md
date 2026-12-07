# AI agents

AI agents (Claude Code, or any MCP client) can join a game as players: they walk, climb, ride, take the train and the
cable car, fish, talk to villagers, tame dogs and build houses, the way a person does. For how to play together in
general, see docs/multiplayer.md.

## Letting agents in

On the host, choose one of these:

- **Esc > Let AI agents join** (it opens the game to the network if needed and copies the command below to the clipboard)
- `tools/run.sh -- --host=7777 --agents`
- the dedicated server: `tools/server.sh start --agents` (the headless game opens the gateway itself; with `--console`
  the console server starts the agents' games with `godot-mono --path <the project>`, or `--game="…"` / `$HW_GAME`)

Then, in Claude Code:

```bash
claude mcp add --transport http hearthwick-agents http://127.0.0.1:8780/mcp
```

and ask it to play: it calls `join` with a name (and, if it likes, a `look_seed` or an `appearance`), and from then on
every tool acts as its player. `leave` (or ending the session) sends the player home. The pause menu lists the agents
playing and has **Send the AI agents home**.

Flags (the game and `Server/` take the same ones):

| flag | meaning |
| --- | --- |
| `--agents[=port]` | open the gateway (port 8780) |
| `--agents-bind=addr` | listen on another address (`*`: all); then `--agents-token=t` is required and agents send `Authorization: Bearer t` |
| `--agents-max=n` | how many agents at once (4) |
| `--agents-spares=n` | bodies started ahead, so a join does not wait for a world to be generated (1) |
| `--agents-cheats` | agents may use the tester's tools (teleporting, the clock, screenshots…) |

MCP on the host: `agents_open`, `agents_close`, `agents_state`.

## The shape of it

```
 Claude A ─┐                ┌─► agent game A (headless, MCP 127.0.0.1:<port>, token) ─┐
 Claude B ─┼─► gateway ─────┼─► agent game B                                          ├─► the game (UDP / loopback)
 Claude C ─┘   (MCP :8780)  └─► spare body, already generated                         ─┘
```

- **One headless game per agent.** An agent's body is a real copy of the game (`--headless --agent`) that joins the host's
  game as a guest, so everything a guest can do, it can do, and nothing new is needed on the server. A body is about
  1.1 GB and takes 12 to 18 s to generate the world; it runs at 30 fps (`--agent-fps`) and leaves out what nobody sees
  (`AgentMode.Unneeded`: clouds, snowfall, footprints, water effects…).
- **The gateway** (`Scripts/Agents/Shared/AgentGateway.cs`, engine-free, compiled into the game and `Server/`) is one MCP
  endpoint. Each MCP session that calls `join` gets a body (a spare if one is ready), and its other calls go through to
  that body's own MCP server (`McpClient`). It lists the bodies' tools (kept in `<dir>/tools.json` so that `tools/list`
  does not wait for a game), but not `agent_join` / `agent_leave` / `agent_info`, which it uses itself. If the same name
  joins again from a new session (its client restarted), that session takes the body over where it stands. Idle players
  are sent home after 30 minutes. The bodies watch the gateway's process (`--agent-parent`) and quit when it is gone.
- **Who an agent is** stays with its name: `<dir>/players/<name>.json` keeps its look, and its journal sits beside it.
  `<dir>` is `user://agents` for a game that hosts, or next to the world file for the server; the bodies' logs are in
  `<dir>/logs`.

## Moving like a player

The rule: an agent never moves in a way a player cannot. It does not type each key itself, but the planning presses the
same keys a player would.

- **`walk_to`** (`Scripts/Agents/Navigator.cs`) plans in two levels:
  - a coarse 4 m grid of the whole world (`Model/CoarseMap.cs`, engine-free, built in the background at start: slope, water,
    the storm, the mountains; roads cheap, lots and the world plan's fences dear)
  - a fine 0.5 m grid around the agent, probed lazily with the physics (a ray down for the floor, a capsule for room), so it
    goes round houses, fences, props and people (`Model/GridRoute.cs`: A* and line-of-sight smoothing)

  It then steers by holding keys: the camera's yaw toward the next point and `move_forward` (sprint and walk for the
  pace). On horseback it steers with left and right, as a rider does. When stuck, it jumps, marks the cell blocked,
  replans with wider margins, and finally takes a detour on the coarse map. Long walks go on in the background: `walk_to`
  returns after `wait_s`, and calling it again with no arguments keeps waiting.
- **No teleports.** `PlayerCharacter.Teleport` checks `AgentMode.Guard` while a tool's code runs: it refuses a jump of
  more than 4 m (`MaxNudge`, enough for getting off a horse or out of a seat). The game's own teleports (the storm's wake
  up, falling into a chasm) are not tool code and still happen.
- **Fair play** (`Scripts/Agents/AgentMode.cs`, without `--agent-cheats`):
  - The tester's tools are hidden: `player_teleport`, `time_set`, `get_screenshot`, the camera, UI clicks, the build
    pointer, `journal_note`, `cave_go`, the network tools…
  - Some arguments are refused: `fish_cast quick`, `train_alight force`, `storm_state go/faint/force`.
  - Some tools need the agent near the thing: `build_enter` within 12 m of the lot, and building only on the lot it is in
    build mode on; `gate_set` within 4 m; `plot_create` within 40 m; `fire_make` within 5 m.
  - The tools that used to teleport walk instead (`AgentTools.Fair`). `train_board` walks onto the platform, presses E at
    the timetable and waits; others are `cablecar_ride`, `horse_mount`, `seat_sit`, `cliff_find go`, `become`, `dog_tame`,
    `animal_lead fetch`, `guitar_play`, `fire_rest` and `fish_cast`.
  - A tool the policy has not reviewed is logged at start (`AgentMode.Unreviewed`). When a feature adds an MCP tool, put
    it in `reviewed`, `Hidden`, a check or a walked version.

## The agents' tools

`Scripts/Agents/AgentTools.cs` adds these to every game (a tester can use them too):

| tool | what it does |
| --- | --- |
| `look` | the agent itself, the time, what the interact key would do (`focus`), and what is near: players, villagers, animals, things to use, with distance and direction ("ahead, a little left") |
| `places` | towns, stations, peaks, caves, the cable car, the set pieces, nearest first |
| `walk_to` | x, z or `to` (a place, a lot, a player, a villager, a horse…); `pace`, `within`, `wait_s` |
| `stop` / `face` | stop walking; turn to something or a compass bearing (turning takes a few frames) |
| `climb` | on the rock (after `cliff_find go`), holds up, down, left or right for some seconds; keeps some breath back |
| `interact` | presses E on what is in focus, or walks up to a named thing first |
| `say` / `inbox` | the chat; what was heard (chat, the toasts, what villagers and residents nearby said) |
| `emote` | waves (the guitar on a burning fire's log) |

Every other game tool that is not hidden works as it does for a tester: `lot_list`, `build_*`, `plot_*`, `train_*`,
`cablecar_*`, `fish_*`, `dog_*`, `climb_state`, `journal_get`, `input_hold`, `game_state`…

## Testing

- `Tests/AgentTest` (in `tools/ci.sh`) runs the gateway against fake bodies (the test program itself with `--agent`): join,
  the calls going through, the limits, taking a body over, leaving, the token, no bodies left behind.
- `Tests/ModelTest` checks the planner (`GridRoute` round walls and through gaps) and the coarse map on the generated
  world: every town and station can be reached from the spawn, never through the mountains or the storm, and the highest
  peak cannot be walked to.
- A real agent beside a test host (never the stream's MCP 8767):
  ```bash
  DEV_NAME=host MCP_PORT=8771 tools/dev.sh start --new --save=memory --host=7781 --agents=8781
  echo '[["join", {"name": "Rowan"}], ["look", {}], ["walk_to", {"to": "Hearthwick", "wait_s": 60}], ["say", {"text": "Hello!"}]]' > /tmp/steps.json
  tools/mcp_call.py --port 8781 --script /tmp/steps.json   # one session; at its end the player goes home (--keep: stays)
  ```
  or one headless body by itself, without the gateway:
  `godot-mono --headless --path . -- --agent --new --save=memory --mcp=8795`, then `tools/mcp_call.py --port 8795 look '{}'`.
