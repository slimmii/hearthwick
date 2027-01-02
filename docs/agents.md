# AI agents

AI agents (Claude Code, or any MCP client) can join a game as players: they walk, climb, ride, take the train and the
cable car, fish, talk to villagers, tame dogs and build houses, the way a person does. For how to play together in
general, see docs/multiplayer.md.

## Letting other agents in

The game's own AI players (below) need none of this.

On the host, choose one of these:

- **Esc > Play together > Let AI agents join** (it opens the game to the network if needed and copies the command below to the clipboard)
- `tools/run.sh -- --host=7777 --agents`
- the dedicated server: `tools/server.sh start --agents` (the headless game opens the gateway itself; with `--console`
  the console server starts the agents' games with `godot-mono --path <the project>`, or `--game="…"` / `$HW_GAME`)

Then, in Claude Code:

```bash
claude mcp add --transport http hearthwick-agents http://127.0.0.1:8780/mcp
```

and ask it to play: it calls `join` with a name (and, if it likes, a `look_seed` or an `appearance`), and from then on
every tool acts as its player. `leave` (or ending the session) sends the player home. The menu (*Play together*) lists the agents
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

## The game's own AI players

Whoever hosts has AI players of their own: characters who think with Claude and live in the valley for as long as the game they are in is
open. They stop with it, and rest while nobody plays, so they never use up a plan for nobody.

- **In one's own game**: F3, or *Esc > Play together > Choose the AI players* (`CrewScreen.cs`). One signs in to Claude there, picks somebody from
  the roster or makes somebody up (name, character, look, model, language), and calls them in or sends them home. Nobody else gets in by it: the game is
  hosted for this computer alone (`NetFeature.Host(open: false)`) until one opens it to the network. They come in beside the player, wherever that is
  (`GatewayOptions.Arrive`, `PlayerCharacter.Company`: on the same floor with no wall between, by the track of a train, on the bank by a boat); at a server on the
  plaza, or where they left it. *For all of them*: whether they come by
  themselves the next time, what they speak, how long a line of theirs may be, how much of the plan they may use, whether they stay in their role when you ask, something they all know.
- **In one's own world played streamed** (docs/streaming.md): as in one's own game, from F3 in the picture. They run on the player's computer, where the world is, with
  the Claude Code signed in there; the page in the picture is a copy of theirs (`Crew/CrewDesk.cs`: `ICrew` is what a page needs, `Crew` the real one,
  `FarCrew` the copy; `CrewFeature.Far.cs` carries it), and only the world's owner has it. Signing in opens the browser on the player's computer.
- **On a dedicated server** (`tools/server.sh start`): the server runs them itself, on the Claude account signed in on that computer. Who decides
  is whoever has that computer, with `tools/agents.py`; in the game one only sees who is an AI player.

```bash
tools/agents.py start 3                    # three of the roster (Larkspur, Yarrow, Teasel, ...), each with a bent of its own
tools/agents.py start --names=Corin,Mabry --brief="meet at the Hearthwick plaza at dusk" --for=2h
tools/agents.py start --names=Teasel:opus,Yarrow   # each on a model of their own
tools/agents.py start --names=Teasel,Yarrow --language=Dutch --language=Yarrow:French   # what they speak: all of them, and one of them
tools/agents.py status                     # what each is doing, its turns, how much of the subscription is used
tools/agents.py tokens --since=6h          # the tokens they used, by player, hour and tool (dist/agents/tokens.jsonl)
tools/agents.py log -f                     # every player's tool calls, answers and chat (or: log Yarrow -f)
tools/agents.py stop                       # all (or: stop Yarrow): they say goodbye and go home
tools/agents.py voice --to=Teasel "Go and see what sleeps under the lake."   # the voice (below); no words: a conversation
```

`start` writes who is to play into `dist/agents/crew.json`, which the server reads again within a second; they are there again the next time the
server starts.

| flag | meaning |
| --- | --- |
| `--crew-dir=folder` | a dedicated host: where `crew.json` lies and the logs go (`tools/server.sh` passes `dist/agents`) |
| `--crew=Larkspur,Teasel:opus` | a dedicated host: who plays, written into its `crew.json` (default folder `<world>.crew`) |
| `--crew-away=minutes` | who does nothing this long does not count as somebody to play with (20) |
| `--no-crew` | none of this |

MCP: `crew_state`, `crew_open`, `crew_set` (not for agents). Keys of the environment: `HW_CLAUDE`, the Claude Code to use.

**What they speak** is a setting (`CrewBook.SpokenBy`): one's own (`language` of a player in `crew.json`), else what all of them do (`language` of the
crew), else the game's own language (`CrewOptions.Language`; a dedicated server has none, and then nothing is said of it: they answer people in
theirs). It is any language, in English words. It goes into the system prompt, and whoever plays already is told at their next step
(`CrewMember.Switch`, `CrewText.SpeakNow`). Their characters and what the tools tell them stay as they are.

**How long a line they say may be** is one too (`say_max` of the crew, `--say-max=100`; 0: no limit). They are told, in the same way as the
language, and their gateway keeps them to it (`AgentGateway.SayMax`): what is longer is not said at all, and the answer asks for fewer words, so
nobody ever reads half a sentence. A new limit holds at once.

**Signing in is Claude Code's own.** The game brings nothing of Claude along: it starts the Claude Code installed on the computer, as it is
(`Crew/ClaudeCode.cs`), and *Sign in* runs `claude auth login`, which opens Anthropic's page in the browser and keeps the sign-in itself. The game
never sees a password, a code or a token and has no field for one. Keep it so: Anthropic lets nobody else take or keep those, nor offer a Claude
sign-in of their own (code.claude.com/docs/en/legal-and-compliance; an application with a key of its own has to use the API). A plan goes before an API
key that happens to lie in the environment. A Console account is paid by use: then *The most they may cost* takes the place of the share of the plan.

**How it works** (`Scripts/Agents/Crew/`, engine-free; `CrewFeature.cs` is its place in the game):

- `Crew.cs` looks after them all: `crew.json` (`CrewBook.cs`; `crew.lock`: only one game has a crew at a time), a gateway of its own on a free loopback port
  with a token, a `CrewMember.cs` for each who plays. Each is a runner holding one `claude -p` open on stdin (`--input-format stream-json`), so its MCP session and
  its body last as long as the runner. When Claude ends a turn (a few minutes of play), the runner waits `pause` seconds and tells it to carry
  on, or at once when someone talks to it (*Hearing the chat*).
- **They play only with somebody** (`Crew.Here`): a person who walked, looked about, typed, spoke or built in the last twenty minutes. Without, they say
  goodbye (after three minutes on a server), write down what they were at and go home; they come back when somebody does.
- **They stop with the game**: on a proper end the sessions and the bodies are killed at once. However it ends, the bodies watch the game's process,
  a session loses its stdin with it, and what is left all the same is cleared away by the next start.
- The first takes some 0.8 GB of memory (its body is a copy of the game), the next three 0.3 GB each (they share that program), a fifth begins another; at most eight play.
- Who they are goes with the name: look, journal, bag and notebook lie in `user://agents/crew/players` for one's own game, `user://agents/players` for a
  dedicated server. Names cannot be changed once they have played.
- Every game is told who the AI players are (event `crew`), so the list of players can say so.
- The players are characters who live in the valley (the roster gives each a background and a way of talking): they
  speak of it as their home, never of a game, keys or tools, and end each turn with a line in their own voice. Someone
  who steps out of the story to ask how something works gets a plain answer, and someone who sincerely asks whether they
  talk to an AI is told so. The players named with `--knows=<name>,<name>` know already: with them the role never drops,
  whatever they ask (`--knows=` forgets them).
- They keep the valley's day: up at first light, busy till dusk, asleep by ten in a bed or by a fire, never by day (a rest moves
  everybody's clock on). The runner reads the clock from the tools' answers and says what the hour asks for between turns (`CrewText.Nudge`).
- They are rivals as well as friends (the biggest fish, the most coins in a day, the first up a summit), never by cheating or
  unkindness, and curious: they ask, try and look into what their journal does not have yet.
- **The voice** steers them from outside: `voice` speaks to those of `--to` (everybody who plays, without it) as somebody unseen, whom
  nobody else hears and whom they do not know. They answer it in their thoughts ("To the voice: ..."; the command prints it), and what
  it asks goes before their own plans, but for what is unkind, unsafe or unfair. Somebody in the chat who says to be the voice is not
  believed. Without words `voice` is a conversation: a line typed is a line spoken, `Teasel: ...` to one of them. Nothing of it goes
  through the game: it is a file in `<the crew's folder>/voice/<name>/` (*Whisper* on the page writes one too), which the runner sends into the running conversation, where Claude takes
  it in after the tool call it is at (so a long `wait` or walk holds it up, two minutes or so at most). It stays in the box until Claude
  has taken it in, so it outlives a stop, a rest or a crash; the last three things said in the past two hours are told again to a fresh conversation.
- They put people first: they answer, and go along with what a person asks if it is kind (walk_to a player finds them).
  Lines from the other AI players are marked as such; they answer those only when spoken to.
- It runs in the user's cache folder (`hearthwick-agents`, no CLAUDE.md), with its own system prompt, no built-in tools (`--tools ""`),
  only the gateway's MCP server (`--strict-mcp-config`, `--allowedTools mcp__hearthwick`, `dontAsk`) and no user settings
  (`--setting-sources local`, so no hooks or plugins).
- Usage: Claude Code reports the subscription's five-hour and seven-day windows; when one is used past `cap` (0.8)
  the players say goodbye, leave, and come back when it resets. One Sonnet player used about 1% of the five-hour window
  in five minutes when tried. Opus uses the windows up faster: start fewer, or for a while (`--for`).
- A conversation past `context` tokens (100k) starts afresh, also in the middle of a turn: the runner tells the player to write down what it
  would miss (`CrewText.Doze`) and to stop, then a new session joins under the same name, which takes the body over where it stands, and the old one
  quits. *The notebook* (below) is its memory. A fresh conversation is some 50k long to begin with (the game's tools), and every answer
  reads all of the conversation again, so a lower limit saves less and less and has them doze off all the time (60k at the least).
- The roster's names are not used for villagers, dogs or horses (those come from `Appearance`, `Dog`, `Horse` and
  `WorldLayout.Gen`), so `walk_to` / `interact` by name never mix a player up with one of them.
- State and logs: `<name>.{log,json}` in the crew's folder.

## The shape of it

```
 Claude A ─┐                ┌─► agent game A (headless, MCP 127.0.0.1:<port>, token) ─┐
 Claude B ─┼─► gateway ─────┼─► agent game B                                          ├─► the game (UDP / loopback)
 Claude C ─┘   (MCP :8780)  └─► spare body, already generated                         ─┘
```

- **One headless game per agent.** An agent's body is a real copy of the game (`--headless --agent`) that joins the host's
  game as a guest, so everything a guest can do, it can do, and nothing new is needed on the server. A body takes some 20 s
  to generate the world; it runs at 30 fps (`--agent-fps`) and leaves out what nobody sees
  (`AgentMode.Unneeded`: clouds, snowfall, footprints, water effects…).
- **Several bodies in one program** (`GatewayOptions.PerProgram`, 4; `Scripts/Core/Copies.cs`). The first body of a program takes about
  0.75 GB, each further one 0.3 GB. The gateway asks a body at play for another (`agent_another`: a port and a token); the program then loads
  the game's code once more, so that one has statics, a world, keys and an MCP server of its own, and no feature knows it is not alone. They come
  one at a time. What they share is one thread and one fate: while another's world is generated the others stop for moments (3 s at the
  longest), and if the program falls over, all in it come back in a new one. A game in a program is never taken down: when its
  player goes home the next one gets it, and a program in which nobody plays is ended.
- **The gateway** (`Scripts/Agents/Shared/AgentGateway.cs`, engine-free, compiled into the game and `Server/`) is one MCP
  endpoint. Each MCP session that calls `join` gets a body (a spare if one is ready), and its other calls go through to
  that body's own MCP server (`McpClient`). It lists the bodies' tools (kept in `<dir>/tools.json` so that `tools/list`
  does not wait for a game, except on the first start of a new build), but not the `agent_*` ones (`agent_join`, `agent_leave`, `agent_info`, `agent_peers`, `agent_wake`, `agent_another`), which it uses itself. If the same name
  joins again from a new session (its client restarted), that session takes the body over where it stands. Idle players
  are sent home after 30 minutes. The bodies watch the gateway's process (`--agent-parent`) and quit when it is gone.
- **Who an agent is** stays with its name: `<dir>/players/<name>.json` keeps its look, and its journal and its notebook sit beside it.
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
  pace). On horseback (`Navigator.Ride.cs`) it goes the way a whistled horse would (`HorseWay`: fords, bridges, round deep water),
  turns on the spot to what lies behind and takes the reins in before a corner, and stops within 3 m, as near as a horse gets. When stuck, it jumps, marks the cell blocked,
  replans with wider margins, and finally takes a detour on the coarse map. Long walks go on in the background: `walk_to`
  returns after `wait_s`, and calling it again with no arguments keeps waiting.

  *Upstairs* (`Navigator.Homes.cs`): neither grid knows more than one floor over a point, so from or to an upper floor the way is the residents' own
  (`HomeNav`: by the doors, the stairs and the ladders), its points walked one by one, in legs: over the ground to the street before the house, in and
  up, and out again the same way. What the net has as boxed in on the ground floor the fine grid takes over. `walk_to` has `floor` (0 the ground floor) with x, z.
- **No teleports.** `PlayerCharacter.Teleport` checks `AgentMode.Guard` while a tool's code runs: it refuses a jump of
  more than 4 m (`MaxNudge`, enough for getting off a horse or out of a seat). The game's own teleports (the storm's wake
  up, falling into a chasm) are not tool code and still happen.
- **Stuck** (`StuckWatch.cs`, the tool `respawn` in `World/Storm.cs`): who cannot get out of a place wakes up on the plaza of the nearest town, as
  after the storm. It is never a way to travel, and the agent's word does not count: its game has watched the body and refuses, saying what is
  missing, unless it has been within 25 m for 5 minutes (longer than the walk to a town takes), was stopped when it pushed north, east, south and west
  (on a peak or a ledge one gets away to some side, if only down), and fails to walk to that very town when the tool tries it. Once a day in the game
  at most. The body's log says `[agent] stuck at ...: carried to ...` each time.
- **Fair play** (`Scripts/Agents/AgentMode.cs`, without `--agent-cheats`):
  - The tester's tools are hidden: `player_teleport`, `time_set`, `get_screenshot`, the camera, UI clicks, the build
    pointer, `journal_note`, `cave_go`, the network tools…
  - Some arguments are refused: `fish_cast quick`, `train_alight force`, `harvest_pick go`, `notice_read go`, `storm_state go/faint/force`.
  - Some tools need the agent near the thing: `build_enter` within 12 m of the lot, and building only on the lot it is in
    build mode on; `gate_set` within 4 m; `plot_create` within 40 m; `fire_make` within 5 m.
  - The tools that used to teleport walk instead (`AgentTools.Fair`). `train_board` walks onto the platform, presses E at
    the timetable and waits; others are `cablecar_ride`, `horse_mount`, `seat_sit`, `cliff_find go`, `become`, `dog_tame`,
    `animal_lead fetch`, `guitar_play`, `fire_rest`, `fish_cast` and `harvest_pick` (the last 60 m, down to a shell too). Chests and showpieces go by hand: `store_put`,
    `store_take` and `store_lock` only within reach of one (no `go`), `store_list` without `all`. The furniture
    in the houses: `use_list` says what each thing does and, for a kind that is not near, in which house one stands; `use_object` walks up to it by itself, up the
    stairs or a ladder too, and uses it (no `go`, no `page`; docs/furniture.md). What is built
    together goes by its board: `project_give`, `project_tonight` and `project_drop` only within reach of it, `project_found`
    near where one stands.
  - A tool the policy has not reviewed is logged at start (`AgentMode.Unreviewed`). When a feature adds an MCP tool, put
    it in `reviewed`, `Hidden`, a check or a walked version.

## Hearing the chat

An agent hears the chat without asking for it, and people get an answer while it is still busy:

- Every tool's answer carries the players' chat since the last one (`AgentFeature.Attach`, from `McpHost.Run`; not the
  gateway's own `agent_*` calls): a `chat` list in the structured answer and a text block "Chat since your last step".
  It has to be in the structured answer: Claude Code shows the model only `structuredContent` when a result has it, and
  drops text blocks added after it (`McpToolResult.AddNote` does both). `inbox` still has everything, villagers and
  notices too.
- `walk_to`, `wait`, the jobs and whatever else walks or waits long (`train_board`, `cablecar_ride`, `seat_sit`...) stop waiting when someone
  speaks to the agent (`AgentFeature.Called`); a walk or a job goes on in the background, so the agent can answer with `say` and wait again.
- That the game handed a line over does not mean the agent has read it (`Model/Hearing.cs`, engine-free). Said while the agent was thinking, it did not
  know of it when it chose its next step, so that step does not wait first. Claude often makes several calls in one go and reads the answers only when the last is done:
  a call that comes within `OneGo` (0.4 s) of the answer before it belongs to the same go, and does not wait either while there is a line it has not read.
- A line from a person that names this player, or nobody while it is the only agent, waits for an answer. When the agent has read it and does something else
  without a `say`, that step is cut short and the line comes along once more (`waiting_for_your_answer`); a turn that ends on it counts as chat waiting. Once only, and not
  after `Stale` seconds. what is said to all of several agents cuts nobody's step short, but comes along again with that step's answer unless another of them has spoken by then; a line that names another player is theirs.
- A fresh conversation that takes the body over (*The notebook*) gets what was said these last six minutes with its `join` (`said_lately`), marked where there is no answer yet.
- Who "someone" is: a person always; another agent only when its line names this player. The gateway tells each body
  who the other agents are when one joins or leaves (`agent_peers`), so a crew does not keep breaking off for each
  other's chatter. Their lines come marked `(lives here)` (`"lives_here": true` in the inbox): nothing an agent reads calls it or
  the others AIs, which would pull a character out of its role.
- A trade with another player (`PlayerTrade/`) reaches it the same way, whoever it is with: when someone opens one, changes
  their side (told once they have been still for a moment) or agrees, and when it is done or closed, a `(trade)` line goes
  along with the next answer, ends a wait and counts as chat waiting. An agent stops walking and turns to them when one opens.
- The gateway's `who` gives `chat_waiting` for each body that is not running a tool (its game does one tool at a time,
  so a busy one is not asked): the lines for it that it has not been shown, or was shown last and did not answer. A runner asks it between turns, every second.

## The notebook

An agent's conversation is short and starts afresh every so often; its notebook is what stays (`Scripts/Agents/Model/Notebook.cs`, engine-free;
the tools and the file, `<dir>/players/<name>.notes.json`, are `AgentFeature.Notes.cs`). A note is a line of its own words (300
characters at most) of a kind (plan, promise, person, place, fact), mostly about somebody or something, with the valley's day and hour.

- `remember` writes one (`id`: over an old one; there is one plan, a new one takes its place), `recall` looks them up by words, `forget`
  crosses them out. They leave a job or a walk alone.
- What it does not know it forgot it would not look up, so some come by themselves: with the answer to `join` its first page (`notebook`:
  the plan, up to 10 promises, the 8 newest others; the gateway asks the body with `agent_wake`), and when somebody speaks to it what it wrote
  about them (`your_notes`, up to 4, each once in a conversation, `AttachNotes`).
- It holds 200 notes. When it is full the one longest not looked up goes: never the plan, and a promise only when there is nothing else.
- A file that does not read is kept as `.notes.json.unread` and the notebook begins empty.
- Another agent program that uses the gateway has it as well; how to use it well is in `Scripts/Agents/Crew/CrewText.cs` (`Life`).

## The agents' tools

`Scripts/Agents/AgentTools.cs` adds these to every game (a tester can use them too):

| tool | what it does |
| --- | --- |
| `look` | the agent itself, the time, what the interact key would do (`focus`), and what is near: players, villagers, animals, things to use, with distance and direction ("ahead, a little left") |
| `places` | towns, stations, peaks, caves, the cable car, the dwarves' castle and their city, the set pieces, nearest first |
| `walk_to` | x, z (and `floor`, in a house) or `to` (a place, a lot, a player, a villager, a horse…); `pace`, `within`, `wait_s` |
| `stop` / `face` | stop walking; turn to something or a compass bearing (turning takes a few frames) |
| `climb` | on the rock (after `cliff_find go`), holds up, down, left or right for some seconds; keeps some breath back |
| `interact` | presses E on what is in focus, or walks up to a named thing first |
| `say` / `inbox` | the chat; what was heard (chat, the toasts, what villagers and residents nearby said) |
| `remember` / `recall` / `forget` | the notebook (above) |
| `emote` | waves (the guitar on a burning fire's log) |
| `gather` | a job: `items`, `count`, `radius`, `sell_to` (a trader or `best`): goes round picking the day's finds and sells them; dives for oysters |
| `fish` | a job: `count`, `species`, `keep`, `x` and `z`, `boat`: fishes till it has so many, from the bank, a jetty or a rowboat it takes and brings back |
| `mine` | a job: `count`, `level`, `up`: down the lift under Emberhold and digging for gems till it has so many |
| `follow_player` | a job: `player` (default: who spoke to it last), `near`: goes along with a player till it is stopped |
| `guide_player` | a job: `to` (or `x`, `z`), `player` (default: who spoke to it last), `lag`: goes ahead of a player to a place and waits for them on the way |
| `spring_list`, `spring_fill` | the lakes the rivers rise in, up in the mountains, and filling glass bottles there (a shop sells them): `climb_to` with a spring's name goes up |
| `record_list`, `record_start`, `record_leave` | the races one can ride, the book, where the rings are and how far one is from the prize horse; starting one by Osric (`walk_to` `records`; `kind`: a town's name for the race there, nothing for the tour), then on horseback `walk_to` `ring_<town>`: that town's ends a race, the tour goes by every town and back to `records`; ending the ride |
| `archery_list`, `archery_buy`, `archery_start`, `archery_shoot`, `archery_leave` | the archery range in the woods: what it costs, the rounds and the best archers; a bow or arrows from Robyn, and beginning a round (both by her booth: `walk_to` `archery`); shooting the next of nine arrows, aimed so far off the gold to make up for the wind; giving up |
| `soar_list`, `soar_start`, `soar_fly`, `soar_leave` | the gliding contest on the highest summit: the flights against Falka and the farthest ever flown; beginning one (by her: `walk_to` `soaring`, `climb_to` or the cable car get one up there); steering to a column of rising air, or a way, till it is flown through; giving up. One that has landed goes back up as anybody does without T: by the cable car or on foot |
| `sled_list`, `sled_start`, `sled_ride`, `sled_leave` | the sled run down the northern mountains: the races and the fastest ever; beginning one by Signe (`walk_to` `sledding`), or joining the one somebody called (the call is in the chat and the inbox): all go down together, the sled is ridden `how` one says (careful, brisk, daring); changing that on the way and waiting for the finish; giving up. Asked for a race, this is one to do together |
| `climb_to` | a job: `to` (or `x`, `z`), `within`: to a place in the mountains, or down from them, on foot and up the rock |
| `glide_to` | a job: `to` (or `x`, `z`), or `bearing`: by paraglider from a place near by where one can leap off, then the last bit on foot |

### Jobs

What takes a player many steps and no thought is one step for an agent (`AgentJobs.cs`; one file more per job). A job is
the agent's own body at work with its own legs and keys: no teleports, and it knows only what the other tools tell (which
oyster has a pearl shows when it is open; a gem in the rock when a side of its block lies bare).

- The tool waits till the job is done, `wait_s` (120 s, 240 at most: Claude Code gives up on a call after five minutes)
  or till someone speaks to the agent. The job goes on in the game meanwhile; called without arguments the tool waits for it again.
- Looking, listening, `say` and `wait` leave a job alone. Any other tool that acts puts it down first (`AgentJobs.Before`, from
  `McpHost.Run`), as do `stop`, fainting, build mode and a player opening a trade. How it ended goes along with the next answer
  (`job`) if nobody was waiting for it. A tool that acts but is registered without `mutates` belongs in `acting` there.
- `mine` chooses where to dig by `MinePlan.Prospect` (engine-free): a gem in sight, else the tunnel that shows the most new
  rock for its time. `Tests/ModelTest -- --mine` says what that brings in.
- `follow_player` has no end of its own: it ends at `stop`, at another tool that acts, when the player has been gone for half a minute, or when
  there has been no way to them for 45 s, or they went off on a train without it (it says which). It stays a few steps behind at the player's pace
  and stands by them, turned to them, when they stand; it gets on and off the train and the cable car with them, into a carriage they drive or sit in while it stands and out after them, rides after a rider on the horse it rode last
  if that is near or comes when whistled for, steps into the mine's lift with them or takes it after them, knocks at Emberhold's gate, and waits on the bank for who is in a boat. The way
  finder knows one floor at a time, so up and down the stairs of a house, and up a rock they climb, it goes in the player's own footsteps (`KeepTrail`).
- `guide_player` waits, turned to them, when the player is more than `lag` metres behind, till they have come up; after 15 s of that the tool answers with
  `attention` (`Job.Call`), so the agent can say something, after 25 s it goes back for them (three times at most), after four minutes it gives up. It knocks at Emberhold's
  gate, holds the mine's lift for them, and climbs with them where there is rock. It ends when both are there.
- `climb_to` goes by `Agents/Model/RockRoute.cs` (engine-free, off the main thread): the quickest way over the heights, a 2 m cell at a time, with the breath a climber has: rock costs
  it by the metre, a ledge gives it back, down a cliff one drops. `Trek` in `AgentJobs.Climb.cs` goes it with the keys, `walk_to`'s way as far as the valley goes, and works
  it out anew from where one is when something goes otherwise; what it bumped into is dearer then.
- `glide_to` goes by `Agents/Model/WingRoute.cs`: how high one must be over every cell of the world to get to the landing (`NeedTo`, worked out from there outward), where one gets to
  from a height (`From`), and the places to run off (`Leaps`: the run, the jump and the first seconds of the flight are flown in numbers). `WingPilot.cs` steers: on to where less height
  is needed, fast while there is height to spare, and round over the landing till the rest is gone (it comes down within some 17 m). Too far for the wing: as near as it gets, if that saves a
  third of the way. No warm air over fires is reckoned with, nor used.
- `Tests/ModelTest -- --wayup` (`--seeds=a-b`) climbs to every summit and flies from there to every town in numbers, on 30 seeds; run it after touching the mountains, the climbing or the
  wing, or what stands in the way of either (`RockRoute.Stands`).
- A new job: a file with its `Register...` (arguments are checked in the function given to `Tool`, before anything begins)
  and an async method that goes by `Job.C`, sets `Doing` and counts with `Add`; its name in `AgentTools.Names`.

Every other game tool that is not hidden works as it does for a tester: `lot_list`, `build_*`, `plot_*`, `train_*`,
`cablecar_*`, `fish_*`, `dog_*`, `climb_state`, `journal_get`, `input_hold`, `game_state`…

Keep a tool's answer short (a page, nearest first, as `lot_list` gives with `limit` and `next`): what is too long Claude Code
puts in a file, which a player has no tool to read.

## Testing

- `Tests/AgentTest` (in `tools/ci.sh`) runs the gateway against fake bodies (the test program itself with `--agent`): join,
  the calls going through, the limits, taking a body over, the notebook coming along, leaving, the token, no bodies left behind.
- `Tests/ModelTest` checks the notebook (`Notes.cs`), the planner (`GridRoute` round walls and through gaps) and the coarse map on the generated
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
