# Multiplayer

How playing together works, and where to change it. For how to play it, see the README.

## The shape of it

```
 host's game (Godot)                          guest's game (Godot)
 ┌──────────────────────────┐                 ┌──────────────────────┐
 │ NetFeature ── Loopback ──┼─► GameServer ◄──┼── UDP ── NetFeature  │
 │   (a client like others) │   (a thread)    │  (LiteNetLib)        │
 └──────────────────────────┘                 └──────────────────────┘
                     Server/ (console): the same GameServer, no game
          a headless game with --dedicated: a host whose own player is hidden
```

- **`Scripts/Net/Shared/`** is engine-free (no Godot types): `Protocol.cs` (message ids, `PlayerState`, the binary
  writer / reader), `Transport.cs` (`IClientLink`: `LoopbackLink`, `LiteNetClientLink`; the server's UDP listener),
  `GameServer.cs`, `WorldDoc.cs`. `Server/Hearthwick.Server.csproj` and `Tests/NetTest` compile these files without
  Godot, so CI fails if one picks up an engine type.
- **`Scripts/Net/NetFeature.cs`** (`[GameFeature("net", 900)]`) translates between the world and the server: world
  events go out as messages, messages are applied with `applying` set so they do not echo back.
- **The host is a normal client.** It only talks to the server through messages. Anything only the host may do is the
  connection's *admin* flag, not "the first player".
- **One game simulates the living world** (the train, the horses, the farm animals, the villagers and the residents of the
  players' houses): the *authority*.
  The server picks it (`GameServer.PickAuthority`): the admin when there is one, else the player who has been there
  longest, and tells everyone (`Msg.Authority`) when it changes. The authority may also move the clock and refresh the
  world copy (`MaySetWorld`).

- **A dedicated host** (`Net/DedicatedFeature.cs`, `--dedicated`, run with Godot's `--headless`; `tools/server.sh`)
  is a host's game without a player: it loads its world file (`--world`, a save) or makes a new world there, hosts it
  (`NetFeature.Host(port, name, hidden: true, …)`), saves it every two minutes and on SIGTERM / Ctrl+C. Its link is
  *hidden* (`LoopbackLink(server, admin, hidden)`, `GameServer`'s `Player.Hidden`): it is the admin and the authority
  and hears of everyone (every state, at any distance), but nobody hears of it (no `Joined`, no `Left`, no states, on
  no roster, its name free, not counted as a player). Its game sends no state and parks its player frozen up in the
  massif; `SharedWorld.LocalAbsent` leaves it out of `Everyone` / `Nearest`, so the living world goes by the real
  players only. It leaves out what is only for the eye, as an agent's game does (`AgentMode.Unneeded`).
- **Finding games** (`Shared/LanDiscovery.cs`): the join panel calls out ("HEARTHWICK?1", a LiteNetLib unconnected
  message) every 1.5 s to the game port at 255.255.255.255, each network's own broadcast address, 127.0.0.1 and the
  last address joined; every server's UDP listener answers with a `LanGame` (`GameServer.Advert`: name, players,
  max, world seed, protocol, dedicated). The panel lists them (a game of another protocol cannot be joined) and drops
  one that stops answering for 5 s. A server one can play streamed at says so there too (`PlayPort`, `Playing`: docs/streaming.md). So does one that only draws (`DrawPort`, `DrawProtocol`; no world to join). The console server answers too (`ServerOptions.Dedicated`).

## Who owns what

| state | owner | how |
|---|---|---|
| a player's movement, rig, riding | their own game | `Msg.State` 20 times a second (twice a second standing still), unreliable-sequenced; others draw it ~110 ms in the past and blend (`RemotePlayer.cs`); the map and the minimap mark them from it (`NetFeature.Map.cs`), those over 500 m off updated once a second |
| what is built on a lot | server | a client sends the whole lot after each edit (`Msg.LotSet`, from `Events.LotChanged`); the server checks it parses as a `LotModel` and passes it on |
| who builds where | server | `Msg.LotLock` when build mode opens or closes; a second builder gets `LockDenied` and the lot back |
| gates | server | `Events.GateChanged` → `Msg.GateSet` |
| plots | server | `Events.PlotAdded` / `PlotRemoved`; in a multiplayer game plot ids are random (`plot_3fa2c1`) so two players never pick the same |
| the clock | server | it runs the clock and sends it every second; the authority's jumps (train skips, `time_set`) go to everyone, the others' are put back. Skipping time (T on the train or in the cable car, waiting for the train, ringing for a cabin) is only allowed to a player alone in the game (`SharedWorld.MaySkipTime`): checked at the key and again by the authority, which tells the one who asked |
| sleeping (a bed, a campfire) | the authority | everyone must agree (`Player/SleepFeature.cs`): a player who sleeps asks `sleep` (`bed`, `fire <id>`, `off` on getting up); the authority counts the present players and tells everyone `sleepers` (how many sleep, who is awake); once all sleep it sends `sleep_dark`, waits a second, stokes the fires slept by, moves the clock (which goes to everyone as any jump of the authority's) and sends `slept`. Nothing is saved |
| who lives in a house (its residents) | server | part of the lot (`LotModel.Residents`), so `Msg.LotSet` carries them |
| the train, horses nobody rides, rowboats nobody rows, farm animals (and who leads which), villagers, residents walking about | the authority | below |
| a horse being ridden | its rider's game | the rider's state names the horse; the others' copies follow the rider (`Horse.Puppet`) |
| a rowboat being rowed | its rower's game | as a horse: the rower's state names the boat (`boatN` in the horse's place); the others' copies follow the rower (`Boat.Puppet`); one sent home by the storm is asked of the authority (`boat_home`) |
| a seat on the train | the passenger's game | `StateFlags.OnTrain` with the car and seat; the others seat them in their own copy of the train, so they never lag behind it |
| carriages (`Carriages/`) | the authority keeps who owns which and which horse draws it | buying, bringing, selling, hitching and unhitching are asked for (`carriage_do`); the authority answers whoever asked (`carriage_did`, granted or why not; coins come back if refused) and tells everyone (`carriages`: the whole book, also to a newcomer; saved with the world). Whoever drives goes as the horse's rider, whoever rides along as on the train (`StateFlags.OnTrain`, car 100 plus the carriage's number, the seat). Where a hitched carriage is, is not sent: every game draws it behind its own copy of the horse, and whoever sits in it on that |
| who of the players are AIs (`Agents/CrewFeature.cs`) | the host's game | nobody asks; the host tells every game and a newcomer (`crew`, a list of names), for the list of players and the page of F3 |
| one's own world, drawn elsewhere (`Stream/OwnWorld.cs`; docs/streaming.md) | the world's game on the player's computer, a hidden host and the authority | the guest that shows the world's key (`own_hello`) is its owner: they alone may ask `own_save` and `own_open` (1, 0), and are told how it stands (`own_state`); their AI players are run there: `crew_do` (`do`: book, look, sign_in, cancel, whisper, here, place) asks, `crew_desk` (how they all stand) and `crew_look` tell, `crew_arrive` asks where there is room beside the player. From anybody else these are not listened to |
| records (`Records/`) | the authority keeps the book | whoever finishes a ride hands in the time (`record_do`, asked again till it is answered); the authority writes it down and answers them alone (`record_did`: their place, the coins), tells everyone the book (`records`, also to a newcomer; saved with the world) and of a new record the news (`record_news`). The time is added up by the racer's own game, so nobody loses by a slow line; one no horse could ride is refused. The steed is the racer's own: the rider's state names it (`steed:<net id>` in the horse's place) and the others make one of their own for it. Rings are only in the racer's game. Whoever has now ridden every race gets the prize horse: the authority puts it there (one to a person, by the key of their bag) and tells everyone (`horse_prize`: the horse as it is saved; a newcomer gets them all before the horses' names, since horses go by their place in the list); it is saved with the horses and carries only whoever won it |
| archery (`Archery/`) | the authority keeps the book | everybody shoots a round of their own, against the two regulars of their own game; whoever ends one hands it in (`archery_do`, asked again till it is answered), the authority writes it down and answers them alone (`archery_did`), tells everyone the book (`archery`, also to a newcomer; saved with the world) and a new best (`archery_news`). An arrow is sent as it leaves the string (`archery_shot`: from where, how fast, the wind) and every game flies its own; the bow shows by the pose. Coins, bow and arrows are in each player's own bag |
| gliding contest (`Soaring/`) | the authority keeps the book | everybody flies against the Falka of their own game: she, her flight and the rising air follow from the seed, the trade day and the moment of the leap, and nothing of them is sent; the others see the player fly by the pose, as with any paraglider. Whoever lands hands it in (`soar_do`, asked again till it is answered), the authority writes it down and answers them alone (`soar_did`), tells everyone the book (`soar`, also to a newcomer; saved with the world) and a new farthest (`soar_news`). Coins are in each player's own bag |
| sled races (`Sledding/`) | the authority keeps who races and the book | whoever calls a race asks (`sled_do` `call`; `join`, `leave`, `go`); the authority waits a while for others, tells everyone how a race stands (`sled_race`, also to a newcomer), and once everybody's own game has brought them to the start (`ready`) or ten seconds are over it starts them: each game counts down from the moment it hears so. Everybody rides their own sled (the others see the pose, `RigPose.Sled`, `SledFlat`, and put a sled under it; how it lies follows from the ground) and hands in their own time (`done`, asked again till it is answered); the authority says the place by the times of all of them (`sled_did`), keeps the book (`sled`, saved with the world) and tells a new fastest (`sled_news`). Ansgar and Liv ride the same way in every game: their rides follow from the race's number, the seed and the day, worked out by each game. One race is on the run at a time. Coins are in each player's own bag |
| a fishing line: the rod, the float, the fish on it | the angler's game | `StateFlags.Fishing` with where the float is, the phase and the fish (`FishPhase`, `FishCode`, `FishKind`, `FishCm`); the others draw the rod, the float, the bite and the catch from it (`FishingFeature.Remote`), and their own float leaves that fish alone |
| playing the guitar by a campfire | the player's game | the pose (`RigPose.Guitar`); every game puts a guitar in the hands of whoever sits in it and plays the tune from it (`Campfire/GuitarFeature.cs`), so nothing else is sent |
| cooking and eating | the player's game | the pose (`RigPose.Cook`, `RigPose.Eat`); every game puts a pan or a bowl in the hands of whoever stands so. Which dish it is, what is in the bag and what a meal does stay with the player's own game |
| campfires | the authority | the whole list (where, whose, when lit) as the event `fires` on every change and to every newcomer; how a fire burns now follows from the shared clock (`Campfire/Model/Campfires.cs`); saved with the world |
| the fish in the water | nobody: every game works them out | which fish swims where is a function of the seed and the shared clock (`Fishing/Model/FishSchool.cs`), so everyone sees the same fish and nothing is sent. One that was held up and never went back (the angler's phase goes from `Show` to `None`) was kept: every game leaves it out till the next part of the day |
| the sunken places and what lives in the sea | nobody: every game works them out | a function of the seed and the shared clock (`SeaLife/Model/`), so everyone meets the same whale in the same place. Only the chapel's bell is told: the request `sea_bell` to the authority and the event of that name to everyone |
| the journal | each player's own game | not shared and not in the world's save: a file next to the player's own save (`Journal/JournalFeature.cs`), written also while a guest |
| the bag, and the Crystal of the Sea | each player's own game | not shared and not in the world's save: a file next to the player's own save (`Bag/BagFeature.cs`), kept while a guest, with their coins; a trade with another player (below) moves things between bags, but each game takes out and puts in its own. The crystal lies in the same place in every game (from the seed), for whoever does not have it in their bag, and is never traded (`BagItem.Bound`) |
| what one finds and sells: crops, berries, shells, crystals... (`Trade/HarvestFeature.cs`) | the authority | what lies where is a function of the seed and the day, so only what was taken is told. Whoever wants one asks (`harvest_take`: the day and its number); the first gets it (event `harvest_took` with who, and their own game puts it in their bag), a later one hears `harvest_gone`. The whole day (event `harvest`) goes out on a new day, when there are more players and to a newcomer; saved with the world |
| the traders, the coins and what one sold today | each player's own game | the wagons stand in the same place in every game (from the seed); every player has their own purse and their own bagful at double price, in their bag's file, so nothing is sent; what is wanted most today (the notice boards) follows from the seed and the day |
| what is in the chests and on the showpieces (`Storage/`) | the authority | whoever puts something in or takes it out asks (`store_do`); the authority answers them alone (`store_did`, granted or why not) and tells everyone what that piece now holds (event `store`; `store_shown` when something new is on show); a newcomer gets all of it (`stores`). What is put in leaves the bag when asked and comes back if refused; what is taken goes into the bag only when granted, so of two who grab the last one, one gets it. A chest's lock goes the same way (`store_do` with `fit`, `lock`, `unlock`; `store` with the key `lock|...`): the authority refuses whoever it keeps out. Coins and things owed to somebody who is away wait for them. Saved with the world |
| which fires and lamps in the houses are out, what the chalkboards say (`Household/`) | the authority | whoever puts one out, lights it or writes asks (`home_do`); the authority tells everyone how that lot now stands (event `home`); a newcomer gets all of it (`homes`). What stands no more is forgotten. Saved with the world. What somebody holds while they use a thing follows from their pose, and what it gives them is their own game's |
| what the valley builds together (`Projects/`) | the authority | founding, giving, giving up and "this evening" are asked for (`project_do`); the authority answers whoever asked (`project_did`, granted or why not) and tells everyone how that project now stands (event `project`: all of it, or that it is gone; `project_news` for the toasts); a newcomer gets all of them (`projects`). Coins leave the purse when asked and come back if refused. Which pieces stand follows from the share that is paid, the ground is levelled by each game itself, and the fireworks from the seed, the day and what was in the pot, on the shared clock, so nothing of a show is sent. A town's own project (Hearthwick's wall) is asked for without a place: the authority works out the line off its main thread and answers when it has it; the line goes along with the project (its towers and gates as points) and is never worked out anew, for later plots would move it. When one is given up each giver's coins go back, and wait in the world for whoever is away (`StorageFeature.Repay`). Saved with the world |
| a trade between two players (`PlayerTrade/`) | server | `GameServer.Trades.cs`: E on another player asks (`TradeOpen`); the server opens a trade (an id, both sides, a version) if both are free and within `NetInfo.TradeReach`, and sends both its `TradeState`. Each side sends what it puts in as text (`TradeOffer`: `coins;id=n;...`, `TradeOffer.Pack`); any change bumps the version and takes both agreements back. `TradeAgree` names the version agreed to, so one agreeing while the other changes agrees to nothing; once both agree to the same, the server ends the trade and sends both `TradeDone` with the two offers, and each game swaps its own bag (`TradeOffer.Swap`), even if its window was just shut. `TradeClose` (and walking `TradeKeep` apart, leaving, a game that is busy when asked) ends it for both (`TradeClosed`, with why). Nothing of it is saved |
| being a mermaid | the player's game | `StateFlags.Mermaid`; the tail itself is part of their look. The others' copies grow it with a puff (`MermaidFeature.Puff`) |
| Nerissa and her shack | every game | the same spot in every game (from the seed); she only talks to the player of this game, so nothing is sent. Having met her is in that player's journal |
| birds, butterflies, bees, fireflies | every game | decoration, each game its own |

## The living world

`Core/SharedWorld.cs` is what the features see; they never touch the net code.

- **`SharedWorld.Follower`**: another game simulates. The features skip their own logic and their copies follow:
  `Train.Follow` / `Coast` (the distance along the loop eased, stopping and leaving a station still fire `Arrived` /
  `Departed`), `Horse.NetTo`, `Animal.NetTo` / `FollowNet`, `DogsFeature.NetDog` (`Dog.NetTo` / `FollowNet`), `Villager.NetTo` / `FollowNet`, `Resident.NetTo` / `FollowNet` (`NetFollow`: ease
  toward the last state, carried on by its speed, snap after a jump). Residents are found by their lot and uid
  (`ResidentsFeature.KeyOf`) rather than a list index: every game makes them from its own copy of the lots.
- **The authority simulates for everyone**: animals step when *any* player is near and shy from the nearest
  (`SharedWorld.Nearest`), villagers keep their distance from every player and face whoever talks to them, herding
  keeps a trail per leader. The dogs likewise: a wild dog greets the nearest player, and a tame one follows the trail
  of its person, whichever player that is, and waits outside when *they* are indoors. Whose dog it is goes by the
  player's name (the record carries their id while they are in the game), so it is theirs again when they rejoin.
- **`Net/EntitySync.cs`** writes the records (`EntityRecord`: kind, index in its feature's list, x, z, a few bytes of
  its own), ten times a second, only what is within `NetInfo.EntityRange` (250 m) of another player and has changed,
  everything once a second. A tame dog is written wherever it is and marked `Everywhere` (the kind's top bit on the
  wire): it goes where its person goes, so another player's copy must not stay where it was last heard of. The server
  keeps the latest of each and sends each player what is near them (the train, the cable car and what is marked
  `Everywhere` to everyone, `NetInfo.Everywhere`), what changed and everything every two seconds, in messages under `NetInfo.EntityPacket` bytes (an
  unreliable message must fit one packet; `LiteNetListener.SendTo` sends a bigger one reliably rather than fail).
- **Requests**: a follower's player does something to the living world: `SharedWorld.Ask(verb, arg)` returns true and
  sends it (`Msg.Request`, forwarded to the authority as `PeerRequest` with who asked); alone it returns false and the
  feature does it itself. The authority's handlers are registered with `SharedWorld.On`:
  `train_skip`, `train_call`, `train_hold` (MCP `train_board`), `whistle`, `lead`, `lead_fetch`, `unlead`, `unlead_all`,
  `talk`, `villager_look` (a player became a villager: it takes their old look; Player/BecomeFeature.cs), `dog_tame`,
  `dog_fetch` (MCP `dog_tame` with `fetch`), `dog_pet`, `dog_treat`, `dog_stay` (index|1 or 0), `dog_release`, `fire_make`, `fire_toggle`, `sleep` (`bed`, `fire <id>`, `off`: Player/SleepFeature.cs, the night passes once everyone sleeps).
- **Events**: the authority tells one player or everyone (`SharedWorld.Tell` → `Msg.Event` → `PeerEvent`, handlers
  with `SharedWorld.OnEvent`): `toast` (the rope went on, slipped off...), `villager_say`, `villager_look` (the authority
  keeps the swapped looks and saves them with the villagers; a resident's is in its lot, so `Msg.LotSet` carries it),
  `dog_love` (hearts over a dog that was tamed or petted), `dog_treat` (index|giver: the treat in the hand, the snap and
  the hearts; the munching itself is `Dog.FlagMunch` in the dog's record), `fires` (the campfires, the whole list).
- **The authority leaves** (dedicated server): the next game becomes the authority from its copies as they are. Herding
  adopts the ropes it knows of and keeps animals that stand in a pen or far from their yard where they are. The dogs
  carry on from where they stand; a tame one finds its person again by name.

Joining sends the guest the whole world as a save document (Brotli JSON): the host's world without the host's player
(`WorldDoc.ForServer`), with the server's lots, plots and clock, and the guest's own look and remembered position. The
guest loads it with `GameWorld.LoadState`, the same code that loads a save, and `SaveSystem.Suspended` keeps the
guest's own save untouched until they leave.

## Adding something shared

For something that moves by itself (a creature, a cart), use the living world above instead: skip its logic when
`SharedWorld.Follower`, add an `EntityKind` and its record in `EntitySync`, and route what players do to it through
`Ask` / `On`. For something a player holds or does that the others should only see (a fishing line, a seat on the
train), let it ride on `PlayerState` behind a `StateFlags` bit: `NetFeature.SendState` fills it in, `RemotePlayer` hands
it to the feature that draws it (`FishingFeature.Remote`), and the server passes it on without looking. For a change
the server keeps:

1. Raise an event where the world changes (`Events` in `Scripts/Core/Features.cs`), as `GateChanged` does.
2. Add a message pair to `Msg` (client → server, server → client) and bump `NetInfo.ProtocolVersion`.
3. In `GameServer.Handle`: check it, keep it (and put it in `Compose` if joiners need it), pass it on.
4. In `NetFeature`: send it from the event (skip when `applying`), apply it in `Handle` with `applying` set.
5. Add a check to `Tests/NetTest/Program.cs`.

## Testing

- `tools/ci.sh` builds `Server/` and runs `Tests/NetTest` (loopback and real UDP on localhost).
- Two games side by side on test ports (never the stream's 8767):
  ```bash
  DEV_NAME=host MCP_PORT=8771 tools/dev.sh start --new --save=memory --host=7781
  DEV_NAME=guest MCP_PORT=8772 tools/dev.sh start --new --save=memory --look-seed=8
  tools/mcp_call.py --port 8772 net_join '{"address": "127.0.0.1:7781"}'
  tools/mcp_call.py --port 8771 net_state
  ```
  MCP: `net_host`, `net_join`, `net_leave`, `net_state`, `net_chat`. A chat line holds 500 characters (`ChatText.Max`); `net_chat`
  sends more as several lines, and refuses over 2000.
- The dedicated server: `tools/server.sh start --world=/tmp/w.json --port=7790 [--mcp=8796]` (the headless game;
  `--console` the console one), join it the same way; its MCP's `net_state` shows the host's view (`players` lists
  only the guests). `Tests/NetTest` checks the hidden host and discovery (a server found on a UDP port, and joined).
- On the development machine a broadcast it sends does not come back to itself (not even to a plain UDP socket; most
  likely its firewall), so there discovery finds a game through 127.0.0.1 or the last address joined. The broadcast
  path is checked from a second machine (or with 127.255.255.255, which stays on the loopback).

- The game's own AI players (docs/agents.md) join through a second port that listens on this computer alone (`GameServer.LocalPort`), so a game can
  have them without being open to anybody: `NetFeature.Host(open: false)` hosts for them only, `OpenPort` / `ClosePort` let others in and out again while they
  play on (`NetFeature.OpenToOthers`).
- AI agents (docs/agents.md) are guests too: each is a headless game joining over the loopback address, so the server
  does not know them from people. `Tests/AgentTest` checks the gateway that starts them.

## Not done yet

- A thing is found by its place in its feature's list, the same in every game because they all load the same world;
  a feature that adds creatures at runtime would need ids instead.
- Copies out of a player's range (250 m) stand still where they were last seen, or where the world they joined put
  them (the host's world as it was when it was opened, or at most a minute old), until the player comes near again.
  That is wrong for anything that travels far while nobody else is near: the tame dogs are sent everywhere for that
  reason. Horses, farm animals and villagers mostly stay near where they are; one taken far off can still be seen
  where it was.
- Requests trust the asker (a guest could ask for any animal by index): fine among friends.
- A trade trusts each game with its own bag: the server never sees a bag, so a game that lies could offer what it does
  not have. Fine among friends, as the bag's file is the player's own anyway.
- No accounts or encryption: anyone on the network who can reach the port can join under any name. Fine at home, not
  for a public server.
- No finding games on the network by itself: the guest types the address.
- Lots are sent whole after each edit (a few KB); fine at home, edits as small operations would be lighter.
