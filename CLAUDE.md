# Hearthwick: notes for Claude

A cozy medieval village builder (think MySims, but medieval and more open world). It is its own git repository,
nested inside the dungeon-alchemist checkout but unrelated to it. Never take Dungeon Alchemist's art, assets or data
over, and never brand it as slopchemist. Its (decompiled) code may be read to learn how a feature works there; write
Hearthwick's own implementation rather than copying it. All art is procedural (`Scripts/Art/MeshBuilder.cs`).
README.md has the overview, controls and the extension points.

## The world
- The valley is 2048 m across (`WorldLayout.HalfSize` 1024), the sea in the south, mountains west, east and north. Hearthwick sits
  in the middle, authored in `WorldLayout.cs`; `WorldPlan.Places.cs` dresses it by hand. Everything else comes from the seed
  (`WorldLayout.Gen.cs`, default 1207, `--world-seed=N`): towns, rivers, roads, the railway loop, stations, farms, harbour.
- The world is not square: north of the valley come 768 m of mountains (`WorldLayout.MinZ` = -1792), south of it 640 m
  more of open sea (`SouthSize`, `WorldLayout.MaxZ` = 1664); x is ±1024, z runs from `MinZ` to `MaxZ`. The heights are
  `Heightfield.NX` by `NZ` samples (1025 x 1729, row 0 in the north: `SampleX`, `SampleZ`, `WorldX`, `WorldZ`), the
  terrain 32 x 54 chunks. Never assume ±`HalfSize` on z: ask `WorldLayout.Inside(x, z, margin)`. Everything the seed lays
  out stays in the valley's square, so a seed's towns, roads and rivers are what they were before the mountains and the
  open sea (`Tests/ModelTest -- --layout-hash` prints a fingerprint of the layout and of the ground under it to check
  that; `--coast-hash` one of what lies along the coast and in the sea off it, and of the ground there).
- The mountains (`WorldLayout.Mountains.cs`, the ground in `WorldGen.Mountains`): a wall of rock along
  `WorldLayout.MountainFront(x)` (it winds in bays and spurs, never south of z = -906; the massif behind it is laid
  out from the straighter `MassifLine`, so the peaks do not move with it), a shelf on top of it, then terraces (a ledge and a cliff
  to a band) up to the `WorldLayout.Peaks` (named, each with a flat summit, the highest first). `InMountains(p)` /
  `Mountains(x, z)` say where they are; `RegionAt` names the range and the summits. The seed builds nothing there but the dwarves' castle (Emberhold, below), but a player
  may mark a plot on ground level enough (`Plots.WildProblem`: off the caves, the goats' ledges and the cairns). Nobody walks in: what is too steep to walk (over 48 degrees, `Cliffs.WalkAngle`) is climbed.
  The mountains go round the valley: a range runs down its west and its east side to the sea (`SideFront(z, east)`
  is the foot of its wall, `WorldGen.Sides` the ground: the same wall, shelf and terraces, lower, and green below the
  snow; no named peaks). `Into(x, z)` is how far past the wall's foot a point is, whichever wall (negative in the
  valley), and `InMountains` / `Mountains` go by it: ask those, never `MountainFront(x) - z`, unless it is about the
  north alone. Where a side range meets the sea it stands on a strand (`SideStrand`); behind the northern front it
  runs out, and the north is what it was from its own shelf on.
  What is up there comes from the seed too: mountain goats (`Ambient/Goat.cs`) in herds on level ledges (`Cliffs.Herds`,
  yards of kind `goats`; they are wild, stand on ground up to `Cliffs.GoatAngle` and tip with the slope), sparse
  plants up to a tree line (`Vegetation.Heights`: passes of their own, so the valley's plants stay where they were), a
  cairn with a pennant on every summit (`WorldDecor.Summits.cs`).
- The world's end (`WorldLayout.Edge.cs`, engine-free): nobody comes to the edge of the world. A storm stands all round
  it: `Storm(x, z)` is 0 where the weather is the valley's and 1 where it throws one down (`Lost`), thickening over
  `StormWidth`. It follows the world's outline (`EdgeDist`: the rectangle with its corners rounded off) `StormReach`
  in (22 to 150 m, by a noise, so its front winds), stands off the coast as well (`OffCoast`, 600 m), never on a summit and
  never within `StormClear` of anything the seed laid out (and `NereidPalace.StormKeep` off the nereids' palace's grounds). `World/Storm.cs` (`storm`) is what the player gets of it:
  mist (`DayNight.Mist`), driving snow, a wind that holds them back (`PlayerCharacter.Hindered`), and where they are
  `Lost` they faint (`Player/PlayerCharacter.Faint.cs`: `Faint`, `WakeUp`, `Down`; off their horse first, a led animal
  runs off) and wake up on the plaza of `NearestTown`, their horse brought after (`HorsesFeature.Bring`), with a deed
  in the journal (`storm`, at sea `adrift`). `EdgeMargin` is still the hard stop behind it (for horses too). Ask
  `Storm` before putting something where a player should get to: plots (`Plots.Problem`), the goats' ledges
  (`Cliffs.Ledge`) and `Cliffs.Explore` keep out of it. What the seed lays out along the coast and in the sea off it
  (moorings, beaches, the sunken places, the sea's routes and homes, the crystal, the shack, rune stones, finds, pods)
  asks `ShoreStorm` instead: the storm as it stood before the open sea (the south edge at `HalfSize`, `ShoreOffCoast`
  250 m off the coast), so it all stays where it was; `--coast-hash` checks that. Seen from afar the world ends in a wall of cloud
  (`Clouds.Wall.cs`: one ribbon round the world, real cloud marched behind it), the far sea lies only in the south (`Terrain.BuildWater`), and the map leaves the storm blank.
- The land does not end in straight lines either: the valley's rim (`RimOut`, read by `WorldGen.RimAt`), the
  mountains' front (`WindFront`: `MountainFront`, and `Bay` where the uplands stand back with it) and the side
  ranges' feet (`WindSides`: `SideWind`, spurs into the valley and bays out of it) wind in spurs and bays. They do so
  only once the seed has laid out the valley (`Build`: `Generate`, `MarkLaidOut`, `WindFront`, `WindSides`) and only
  away from what it laid out (`LaidOutDist`; a side range keeps `SideHold` from it, so by a town near the world's
  edge the range stands back or is not there): while the layout is generated the rim and the front are straight and
  there are no side ranges, and the ground under and around everything laid out stays what it was.
  `WorldLayout.StraightRim` builds a world that way, and `--layout-hash` and the world checks compare the two; a
  change to the rim, the front, the side ranges or the storm must keep them equal, and must keep every seed's peaks
  (the rim of rock round the mountains follows the storm, but is the plain one round a peak: `WorldGen.Mountains`).
  The rim's ramp begins just in front of a side range's wall and does not rise under the range (`SideShift`,
  `WorldGen.Rim`): a bare ramp is a steep slab of rock, which is what the valley's sides were before the ranges.
- The sea floor (`WorldLayout.Seabed.cs`, engine-free, asked by `WorldGen.Coast`): the first `Shallows` metres off the
  coast are what they were; out past them a shelf a few metres down, a drop-off (`DropOff`: its lip, metres off the
  coast) where the floor falls away (a wall, or off the sand a long slope) to a deep floor 30 to 50 m down; past
  `OpenSea` (300 m, where the shore's storm stood) it sinks slowly deeper, out to the storm `OffCoast` (600 m) off the
  coast (the edge's own storm is kept thin at sea). The coast comes in
  reaches of a kind (`SeaReaches`, `SeaFloorAt`: `SeaFloor` Reef, Kelp, Sand, Canyon; they blend where they meet), and
  one trench (`TrenchX`, `TrenchDepth`) runs out from the shelf. Like the winding rim it is shaped only once the valley
  is laid out (the layout reads the ground while it is made) and not within `SeaHold` of anything laid out, so
  `--layout-hash` stays as it was; `WorldLayout.PlainSea` builds the old sea for the tests.
  `Tests/ModelTest -- --sea` checks 30 seeds (nothing laid out or in the shallows moved, room before the mist, the deep
  reached, walls at the drop-off, every kind, the trench); run it, `--layout-hash` and `--boats` after touching the sea.
- **Where the rivers come from** (`World/Headwaters.cs`, engine-free; `World/BrooksFeature.cs`, feature `brooks`): every river has a brook
  (`RiverPath.Brook`, `Feeds` the river; a river of its own in `WorldLayout.Rivers`: skip it where only boats, bridges or the sea matter)
  that rises in a small lake high in the mountains, comes down them as a thread of water and widens only in the valley. **It is spring
  water, not a waterfall for tourists: thin threads, small steps, little spray, a quiet trickle, and in the snow mostly ice** (the user turned
  down anything grander); keep it so.
  - *The way*: laid last of all (`Lay`, at the end of `WorldGen.Generate`), round everything the seed laid out (`Keeps`), so no town, road, cave,
    find or saved plot moves: whoever adds something to the mountains adds it to `Keeps`. No brook runs over a cave or the
    dwarves' city: `WaterAt` knows no height, and whoever walks under one would be swimming (`HallsPlan.Get` is asked before the brooks are dug). `Climb` finds the way up from the river's first
    point, `Source` the lake; where no way leads into the mountains a river rises on a `Hillside`, or keeps the pond it had (some seeds, never the
    default one). `Steep` gives the brook a river's own steep first stretch (`RiverPath.Whole` is what it was; `Clear` gives it back). `Profile` is the water's
    level, with the falls (`Falls`: `BrookFall`) and the steps between them, `Dig` the bed: gentle beside the water, steep farther off, or it buries the
    ledges below. `Headwaters.Plain` builds the world without brooks: `--layout-hash` and `--coast-hash` do.
  - `Heightfield.WaterAt` knows no water in a fall. Horses ford brooks, nobody rows on one, fish swim only where it is wide enough (`FishSchool.KindAt`).
  - *The look*: `Terrain.BuildWater` makes the ribbons, broken at the falls; their colour says what is white water and what is ice (green 1 - white,
    blue 1 - ice: `water.gdshader`'s `white`, `icy`). `BrooksFeature` draws the falls: a thread down the rock as the heights have it, strands of ice
    beside it in the snow, spray only under drops over 7 m; made off the main thread. Stones along them: `Vegetation.Brooks`.
  - `Tests/ModelTest -- --springs` (`--seeds=a-b`) lays them out on 30 seeds and says what is wrong; run it, `--ford`, `--trade`, `--layout-hash` and `--caves` after
    touching the mountains, the rivers or the brooks. Sketched in `tools/blender_sketch/brookfall.py` (headless; views high, low, thaw).
- **Waves and currents** (`World/Waves.cs`, engine-free; `Shaders/water.gdshader`): a swell of four trains rolls in
  from the south (`Waves.Trains`, the shader's `WAVE` table: keep them in step), a lake only chops (`LakeChop`). `Build`
  bakes every 2 m (`NX` by `NZ`, the shader's `bake_map` says where) how big the waves are, the depth and how much is sea (the shader's `wave_tex`); in the shallows surf
  lines run up the beach (depth over slope, so they keep their gap and speed on any beach). They run on
  `Terrain.WaveClock` (game time, the global `hw_waves`), and `Waves.At` gives the same surface on the CPU: boats pitch
  and roll on it, swimmers float on it, `WaterFx` rings ride it; anything new afloat should too. The sea sheet is a grid
  that follows the camera (`Terrain.SheetMesh`, fine under it), and each train fades out where its vertices grow too
  sparse (`WAVE_FADE`). The rivers' ribbons carry their current (`Rowing.Current`) in UV with a red of 0, and the
  shader moves ripples and streaks of foam down them. Mind that the `noise` texture lies between 0.7 and 1.
- **Diving** (`Player/PlayerCharacter.Dive.cs`, `Diving/DivingFeature.cs`): afloat on water `DiveMin` deep (`DeepHere`),
  Ctrl goes under (`Diving`): the swimmer moves where the camera looks (levelled at `LevelPitch`), Space / Ctrl up and
  down, the capsule shortened. The breath (`Air`, `AirTime` 45 s, back in `AirBack`) is spent while `HoldingBreath`; out
  of it `DivingFeature` darkens the screen (a `StormVeil` tinted dark), faints the player and lays them on the nearest
  beach (`World/Beach.cs`, engine-free: `Near`, `Fits`, `FacingWater`; checked by the physics), deeds `deep_dive`,
  `washed_up`. Remote copies dive from their water line and speeds (`CharacterRig.Swim.cs`: `DiveFrame`, `Diving`), so
  nothing new is sent or saved. The look goes by the camera, not the player: `DayNight.Submerged` / `SubmergedDepth`
  (light, fog), the global `hw_sea` (surface height, strength) for the caustics and the depth's tint in the terrain and
  toon shaders (`Shaders/caustics.gdshaderinc`), `water.gdshader`'s underside (`!FRONT_FACING`), the clouds hidden;
  `CameraDirector.LowPitch` lets a diver's camera look up. MCP `dive_state`, `dive` (`go` shelf / deep / trench,
  `to_depth`, `air`).
- **The bag** (`Bag/`, I or the pause menu) is the player's own, as the journal is: a file next to the save
  (`*.bag.json`), kept as a guest, emptied by a real new game, never sent. `Model/Bag.cs` (engine-free) has the kinds of
  things (`BagItems.All`: a new one is an entry there and a line in `BagArt`) and the bag (`Put` / `Take` up to
  `BagItem.Max`; kinds this version does not know stay in the file, unshown). `BagFeature.Put(id)` puts one in from
  anywhere; a `Pickup` is one lying in the world (E, it flies to the taker), drawn and offered while `Here`. MCP
  `bag_list`, `bag_open`, `bag_put` (`take`, `coins`, `bag` 0..5).
  *Bigger bags*: `Model/BagSizes.cs` has the first bag and five bigger ones (`Bag.Size`, in the bag's file as `bag`), which hold 1.5 to 4 times as much and cost
  600 to 50,000 coins. Every town shop sells the next one up (`ShopsFeature.WaresOf`, `Ware`; one stands beside each stall). A bag is no `BagItem` of the registry.
  Ask `Bag.Holds(item)` / `Room(id)` for what fits: `BagItem.Max` is what the *first* bag holds and what a trader takes at the good price a day, and that
  must not grow with the bag, or it prints money. Looks: `BagMeshes.cs`, sketched in `tools/blender_sketch/baglook.py` (headless). Deed `strongpack`.
- **Trading** (`Trade/`): things to find each day (`BagItem.Price` > 0) and traders to sell them to. The purse (`Bag.Coins`)
  and what was sold today (`Bag.Sold`, per trader and thing, keyed by the seed and the trade day) are in the bag's file.
  `Model/` is engine-free. `Market.cs`: the traders (`Market.Traders`; `Lives` the area they stand in, `Wants`) and the
  prices: double for what they want, a bagful (`BagItem.Max`) per thing, player and day, then half; half for what comes
  from their own area (`BagItem.From`), else plain. Each day one trader is so short of one thing that they pay triple for a
  bagful (`Market.Wanted`, a `Notice` from the seed and the trade day: all come round before one returns): it hangs on every
  town's notice board (`NoticeFeature.cs`, `notices`: the sheet with the thing on it; E reads it, `NoticeScreen.cs`).
  Pass `TradersFeature.Today` to every `Market.Kind` / `Price` / `Total` / `Sell`; the bag, the map and `trader_list` speak of
  it only once the player has read it (`Heard`, `Bag.NewsOf`) or stands at that trader's. The trade day begins at six (`Market.Day`); never compare `Time.Day`.
  Every fish is a thing too (`BagItems.FishId(species)`, `FishSpecies.Price`; a bagful is worth about what a bagful of
  anything else is), and is wanted by kind. Nerissa buys once met (`Trader.Home`: no wagon; `NoFish`), with R, as the
  interact key talks to her; what she says may hint at what she is, never say it.
  `Harvest.cs`: what lies where on a day, from the seed, the day and the generated ground: crops between the rows of
  the fields that bear them, windfalls under the orchard's trees (`Orchard.Planted`, what `Vegetation` really planted),
  oysters in beds off the beaches. `Harvest.Wild.cs`: the rest (honey by the hives, bushes and mushrooms in the woods,
  winterberries, cockles, great clams, cave crystals, edelweiss): the places are fixed by the seed (`Places`), the day
  picks among them; `Vegetation.OnFind` keeps tall plants off them. A new find is appended to `Make` with dice of its own
  (ids are places in the day's list), and gets a line in `BagItems` (with `Where`, the journal's hint), `BagArt`, `HarvestFeature.ways` and `Doodles.Find`. It must be
  seen from afar between whatever grows there (colour and size, not only the glints). One player's share plus half as much again per further player (`Find.Players`).
  `TraderSpots.cs`: the wagons, in a snowy town (by the cable car where there is none), a farm town, Hearthwick, the
  harbour town and another green town; clear of the lamps (`World/RoadLamps.cs`, engine-free, as are the woods,
  `World/Woods.cs`); who stands there is in `TraderFolk.cs`. The world plan, the plots and the map go by it. A trader's name must be nobody else's (villagers, dogs, horses, houses:
  `walk_to` and players go by it).
  The finds are shared: the authority's `HarvestDay` (who asks first gets it: request `harvest_take`; events
  `harvest_took`, `harvest_gone`, `harvest` with the whole day) is saved with the world. Traders, prices and purses are
  each game's own, nothing of them is sent. Traders and Nerissa are `Villagers/Stander.cs` (one who stands, turns and
  talks). Sketched in `tools/blender_sketch/trade.py` (renders headless too, see its head). `Tests/ModelTest -- --trade`
  lays out finds and wagons on 30 seeds and says what is wrong; run it after touching fields, towns, beaches or the
  seabed. MCP: `harvest_list` (`item`), `harvest_pick` (`id` or `item`, `go`, `take`), `trader_list`, `trader_sell`
  (`item` or all, `count`), `trade_open` (`trader`, `go`, `open`, `select`), `notice_read` (`go`, `open`, `map`), `game_state.harvest`. A new day in a test:
  `time_set` 23.9, wait past midnight, `time_set` 6.05.
- **Friends and gifts** (`Friends/`): R in front of a villager or a house's resident (`IBefriendable`) opens the gift
  page (`GiftScreen.cs`): one thing from the bag per person per trade day. `Model/` is engine-free. `Gifts.cs`: six kinds
  (`GiftKind`), two gifts of each sold in the shops (`BagItem.Cost` > 0, `Price` 0: nobody buys them back), the finds and
  fish that count as a kind (half the points), and the present a friend gives at each new heart (`Present`). `Tastes.cs`:
  from a seed of the person's (a villager's look seed, a resident's key) a kind they love, like, don't care for (0 points)
  and a favourite gift. `Friendship.cs`: 100 points a heart, 5 hearts; a present owed (`Friend.Owed`) waits until there
  is room in the bag. Friendship is each player's own, as the bag is (`*.friends.json`, kept as a guest, emptied by a
  real new game, never sent), and goes by the person (`FriendId`: `v<index>`, `r<lot>:<uid>`), never the look or the name,
  so becoming someone takes no friends along. What they say about a gift everybody hears: request `friend_say` (a line
  of a fixed set) to the game that walks them. The town shops (`Model/Shops.cs`, after the wagons and the same way: on
  each plaza, in Hearthwick on Miller's Row; the world plan and plots keep off them) sell one of each kind's two, the next
  town the other (`Gifts.WaresFor`), and three of the six herbs one cooks with, the next town the other three; a keeper's name is in `Shops.Keepers`, nobody else's. `ShopsFeature` (the stall,
  `GiftMeshes.cs`, the keeper, `MapSign.Shop`), `ShopScreen.cs`. A new gift is an entry in `Gifts.Items`, a line in
  `BagArt` and a mesh in `GiftMeshes`. Sketched in `tools/blender_sketch/gifts.py` (renders headless). `Tests/ModelTest
  -- --friends` lays out the shops on 30 seeds. MCP: `friend_list`, `gift_give` (`to`, `item`, `go`, `open`), `friend_note`
  (`points`, `forget`, `clear`), `shop_list`, `shop_buy` (`item`, `count`), `shop_open` (`shop`, `go`, `open`, `select`),
  `game_state.friends`, `game_state.shop`.
- **Cooking** (`Cooking/`, Y): a herb from the town shops and one to three things to eat out of the bag, at any fire that
  burns, make a dish that does its eater good for a while. `Model/` is engine-free. `Recipes.cs`: the herbs (`Herb.Boost`
  is what a dish does), what a thing is to a cook (`FoodOf`: garden, sweet, catch; every fish but the goldfish), the
  seven dishes (one for each way the sorts go together; how many sorts is how many stars) and the 42 meals of them, all
  `BagItem`s made there (`meal_<herb>_<dish>`; as many helpings as things put in). `Meals.cs`: what is at work
  (`Gain(boost)`, by the stars; `Does` says it in words: the numbers are there and nowhere else), for `Lasts` seconds of
  play, longer when eaten by a fire, stretched up to an end by eating more. It is in the bag's file, so each player's own,
  never sent. Whoever does something faster for it asks `PlayerCharacter.Fed(Boost)`: walking, swimming, the breath, the
  climb, the float (`FishingFeature.Luck`), the pickaxe's swing, the oars.
  The fires are `World/Hearths.cs`: whoever puts one in the world registers a `Hearth` (`AddProp` for a prop with a fire
  in it) and takes it away again (`RemoveOf`), as with the seats; `Burns` says whether it does now. `CookingFeature.cs` is
  the pan (`RigPose.Cook`, `RigPose.Eat`: all the others get of it, and they draw a pan and a bowl from it), steam, sounds
  (`Model/CookSounds.cs`) and deeds `cook`, `meal`, `feast`, `every_herb`; what goes in is only taken once it is done, so
  walking off costs nothing. `CookingScreen.cs` is the page, `BoostChips.cs` what is at work, left of the plaque with the
  hour, `CookingMeshes.cs` how it all looks. A new herb is an entry in `Recipes.Herbs`, a mesh and its Dutch name
  (`nl.Cooking.cs` makes the 42 names); a new thing to eat a line in `Recipes.foods`. Sketched in
  `tools/blender_sketch/cooking.py` (headless; herbs, dishes, pan). `Tests/ModelTest` checks the recipes and the meals
  (`Cooking.cs`). MCP `cook_state`, `cook` (`herb`, `with`, `water`, `go`: to the nearest fire, `page`), `meal_eat` (`item`, `left`),
  `game_state.cooking`.
  *Water in it* (`Recipes.Waters`): one bottle of spring water goes in beside the food, makes no helping, and adds its `BagItem.Water` in stars
  (`Recipes.MostStars` 5; `Meals.Pick` has the numbers for each). Every dish is therefore there three times (`meal_<herb>_<dish>`, `_spring`,
  `_starlight`: 126 in all, one mesh for the three). Ask `Recipes.StarsOf(id)` how strong a meal is, never `Dish.Stars`, which knows no water. The empty bottle comes back.
- **Spring water** (`Springs/`, R): a glass bottle (`BagItems.GlassBottle`, in every town shop: `ShopsFeature.WaresOf`; nobody pays for an empty one what it cost) is
  filled at the lake a river rises in, high in the mountains. `Model/SpringWater.cs` (engine-free): where they are and where one stands (`Get`, `Near`; from
  `RiverPath.Spring`), and whether the stars touch the water: `Touched`, only while `WorldLayout.NorthernLights` stand over it (`Lit`), so every game agrees. Then a bottle
  becomes `BagItems.StarWater` instead of `SpringWater`: worth far more, on no notice (`Market.Notices`). Neither is a find of the day (`Harvest`): what counts those
  skips `BagItem.Water` and `Cost`. `SpringsFeature` (`springs`) is the filling (`RigPose.Offer`; the others see the bottle by the pose, nothing is sent or saved; walked off, nothing is lost) and
  the stars that twinkle on the water; `SpringMeshes.cs` the three bottles, sketched in `tools/blender_sketch/springwater.py`. Deeds `spring_water`, `star_water`. `Tests/ModelTest -- --springs`
  checks a place to stand at every spring and that it is climbed to (`--where` prints them). MCP `spring_list`, `spring_fill` (`count`, `go`, `spring`), `game_state.springs`;
  `sky_debug` `aurora` 1 at night makes star-touched water anywhere.
- **Using the furniture** (`Household/`, E): everything that can stand in a room has a use; `docs/furniture.md` lists them all. `Model/` is
  engine-free: `Uses.cs` is the table (`Use`: its `UseKind`, the verb, the pose, what it gives; a new piece of furniture needs a line there or
  `Uses.Elsewhere`, or `Tests/ModelTest` fails), `HomeState.cs` what is out and what the chalkboards say, by lot and `Prop` id. That state is
  shared: the authority's, saved with the world (request `home_do`; events `home`, `homes`: docs/multiplayer.md). All else is each player's own:
  what a group (`Use.Group`) gives once a trade day is noted in the bag as sold to nobody (`Bag.NoteSale` with `Uses.Home`), a boost is a meal
  of one star. `HouseholdFeature` keeps a `UseSpot` (an interactable) for all that stands within reach of the player's surroundings; what
  somebody holds (book, mug, can, hammer, axe, sword) every game draws from the pose (`RigPose.Read`, `Work`, `Drink`, `Water`, `Reach`,
  `Hammer`), a hammer's tool by what they stand at (`ToolAt`). `HomeScreen.cs` is the page. Deeds `at_home`, `letter`, `handy`. Sketched in
  `tools/blender_sketch/homeuse.py`. MCP `use_list` (`within`, `prop`, `limit`), `use_object` (`object`, `to`, `text`, `item`, `go`, `page`, `wait`),
  `game_state.household`. AI players walk up to it by themselves (`AgentTools.Fair`; `UseSpot.Stand` is where one stands), upstairs as well: `Agents/Navigator.Homes.cs`
  goes the residents' way (`HomeNav`) by stairs and ladders, and whoever adds a way between floors adds it to `HomeNav`.
- **Every fire moves**: a flame is made with `MeshBuilder.Flames` and `Mat.Fire` (`Shaders/fire.gdshader`: each tongue its own phase, moved by
  the shader alone, so nothing runs per flame), never a still cone; what only glows is `Mat.Shines`. A lot's fires and lamps can be out: `LotModel.Out`
  (in no lot's save), set by `LotNode.SetOut`, which furnishes that floor anew off the main thread; a mesh with a fire asks `MeshBuilder.Dark`.
  The light of a fire flickers near the camera (`LotNode.Flicker`).
- **Trading with players** (`PlayerTrade/`): E in front of another player (`PlayerTradeFeature`'s `TradeTarget`s in
  `Interactables`, "Trade with ...") opens a trade window for both (`TradeWindow.cs`: the bag on the left, a click puts
  one in, Shift+click all, a right-click takes one out; coins; what the other gives lights up when it changes; Agree,
  Space; Esc closes). The server keeps the trade (`Net/Shared/GameServer.Trades.cs`; docs/multiplayer.md): an id, a
  version that every change bumps and that takes both agreements back, and once both agree to the same version it sends
  both `TradeDone` and each game swaps its own bag (`Model/TradeOffer.cs`, engine-free: `Pack` / `Unpack` the offer's
  text, `Lacks`, `NoRoom`, `Swap`; six kinds at most). Nobody trades while busy (`BusyWith`: riding, swimming,
  climbing, fishing, a page open...) or out of `NetInfo.TradeReach`; walking `TradeKeep` apart ends it. A thing that
  stays with its finder is `BagItem.Bound` (the Crystal of the Sea). Deed `swap`. `Tests/NetTest` and `ModelTest`
  (`Swaps.cs`) check it. MCP `player_trade` (`with`, `go`), `player_trade_offer` (`item`, `count` more, `take`,
  `coins` in all), `player_trade_agree` (`yes`, `wait`), `player_trade_close`, `game_state.player_trade`.
  An AI agent hears of a trade as it hears the chat (`AgentFeature.HearTrade`), stops walking and turns to them.
- **Chests and showpieces** (`Storage/`): furniture that keeps things. A chest (`PropInfo.Holds` pockets: `chest`, `clam_chest`,
  `dwarf_chest`, 24) opens with E to anybody, a bagful (`BagItem.Max`) to a pocket. A showpiece (`PropInfo.Shows` places: the trophy
  board, the plinth, the shelf, the glass case, the cabinet) shows one thing a place under the name of who put it there, and only they
  take it off. Showpieces are the one furniture that costs coins (`PropInfo.Cost`; the plinth and the case are `Anywhere`: offered on land,
  at sea and in rock alike).
  *Locks*: a chest is everybody's till somebody buys a lock for it on its page (`Stores.LockCost`, a `ChestLock`: whose, what they paid,
  `Shut`), one to a chest, and only they turn it. While it is locked nobody else gets in (`Barred`, `ShutOut`) or sees what is in it, but
  whoever has things of their own in there still takes those out. The chest gone, the lock is paid back (`DropLock`); an empty one may be
  taken away by anybody. A lock is told and saved as a store of its own (`Stores.LockKey`), asked for with `store_do` (`fit`, `lock`,
  `unlock`). The padlock on the chest, shut or hanging open, is `PropMeshes.Lock.cs` (`LockSpots`: a new chest needs its own).
  What is `BagItem.Bound` goes into neither. `Model/Stores.cs` (engine-free) is what is in them all, by lot and `Prop` id.
  The authority keeps it, saved with the world (requests `store_do`; events `store_did` to who asked, `store`, `stores`, `store_shown`:
  docs/multiplayer.md): what is put in leaves the bag when asked and comes back if it is refused, what is taken goes into the bag
  only once granted, so there is never a second one. Buying is `LotsFeature.Settle`, asked for every edit a player makes (build
  mode, its undo, the MCP): it compares the furniture before and after, says no (a `Refusal`) without the coins or while a chest
  that would go has things in it, and pays. `Prop.Buyer` (a `Bag.Key`: people go by their bag here, not by their name) gets the
  coins back when a showpiece goes, whoever removes it, and what stood on it goes back to its owner; for somebody who is away both
  wait in the world (`Stores.Owed`, `Claim`). A new showpiece is an entry in `PropInfos`, a mesh in `PropMeshes.Show.cs` with its
  `ShowSpots` (and `ShowPlates` for the names; counted row by row from the top, from the viewer's left); a new chest needs `Holds` and a `LockSpots`.
  `StorageFeature.Looks.cs` stands the things there (`BagArt.Make`), `StoreScreen.cs` is the page. Deed `on_show`. Sketched in
  `tools/blender_sketch/showlook.py`. MCP: `store_list` (`within`, `lot`, `all`), `store_put` (`item`, `count`, `store`, `at`, `go`),
  `store_take`, `store_lock` (`buy`, `locked`, `go`), `store_open`, `game_state.storage`; `build_prop` with a showpiece needs `bag_put` `coins` first.
- **Building together** (`Projects/`, F2): large things everybody pays for, put down where a player says: a clock tower, hot springs, a
  fireworks night; and what is a town's own (`ProjectKind.Town`), whose place nobody picks: Hearthwick's wall. `Model/Projects.cs` (engine-free): `ProjectKinds.All` (cost, first stone, ground, and its `Piece`s: each stands while
  the share of the money that is in lies in `From` to `Until`, so the scaffold comes before its wall and goes again; a new kind is an
  entry there, a case in `ProjectMeshes.Build` and its icon and map sign) and `Commons` (all of them: found, give, give up, `Lit` / `Light` for
  the pot; one unfinished of a kind at a time, the next 1.5 times as dear). People go by their bag's key, as on the showpieces.
  - The authority keeps them, saved with the world (requests `project_do`; events `project_did`, `project`, `projects`, `project_news`:
    docs/multiplayer.md). Coins leave the purse when asked for and come back if refused; one given up pays everybody back
    (`StorageFeature.Repay`, also who is away).
  - *The place* is chosen in `SiteController.cs` (`GameMode.Plot`, a ghost of it on the ground; the page is `SitePanel.cs`) and is a
    `LotSite` with `Project` set: `PlotsFeature.AddGround` levels it as a plot is, so plots, plants and dogs keep off it as off any lot, but no
    `LotNode` stands there. Ask `l.Project` where a lot is to be built or lived on.
  - `ProjectNode.cs` is one in the world: pieces are built off the main thread, put up one after the other with dust and knocking (`Now()`:
    all at once), each a node with its own collision (`Work.Box`, `Bar`, `Ramp`), ladders and seats, a clustered stand-in from afar; the
    board (E: `GiveScreen.cs`), the hands and the bell, the steam. The scaffold's ladders are climbed for real, each from the planks of the
    lift below: after touching `Inner`, `LadderZs` or the gallery climb them all.
  - *Hearthwick's wall* (kind `town_wall`; every town is to get projects of its own, this is the first: whoever adds one sets `Town`). Its line is worked out once, when
    it is founded (`Model/WallRoute.cs`: a loop round every lot of the town that keeps off lots, plots, fields, water, the railway, set pieces; a gate where a road goes through; off
    the main thread, `ProjectsFeature.Lay` on the authority), and is then saved and sent with the project (`Project.Wall`), never worked out again: plots come from players, not from the seed.
    No ground is levelled. The line is `World/TownWall.cs` (engine-free: `Posts`, `Runs`, `Stairs`, its sizes; `Dist`, `Inside`, `Between`): while one stands it is in `TownWall.All`, and whoever puts
    something down asks `TownWall.Near` (plots do), whoever walks straight ahead `TownWall.Through` (villagers and residents: by a gate), whoever plans a way `CoarseMap`.
    `Model/WallPlan.cs` is what goes up when: a part per gate, tower and stretch, each with its stages (`GateStages`...), some 280 to 300 `Steps` in all, and the `Milestones` everybody hears of.
    `WallNode.cs` draws it: a part whose stage changes is made anew off the main thread (`ProjectMeshes.Wall(plan, part, stage, ...)`: `.WallSite` stakes and scaffolds, `.Wall` the stretches,
    `.WallTowers`, `.WallGates`), fine meshes only near the camera; the collision is hulls of its own (`Work.Hulls`) and is there wherever anybody is. The gates are never shut: keep it so. Its boards
    are several (`SiteNode.Boards`, one inside every gate); `SiteNode.cs` is what it has in common with `ProjectNode.cs`. Deed `wall_walk`. Sketched in `tools/blender_sketch/citywall.py`.
    `Tests/ModelTest -- --wall` (`--seeds=a-b`, `--live=save.json`, `--posts`, `--steps`) lays it out and says what is wrong; run it after touching Hearthwick, roads, rivers, fields or the route.
  - *The show* (`Model/FireworksShow.cs`, engine-free): the shells from the seed, the day and what was in the pot, at `Commons.ShowHour` on
    the shared clock, never more than `Slots` at once; `FireworksNode.cs` and `Shaders/firework.gdshader` draw it.
  - Soaking (`SoakTime` in a seat of the pool) is a meal's boost (`Boost.Walk`). Sounds in code (`Model/ProjectSounds.cs`). Deeds `first_stone`,
    `benefactor`, `gallery`, `soak`, `fireworks`. Sketched in `tools/blender_sketch/projectlook.py`. `Tests/ModelTest` checks the kinds, the pot and
    the show (`Projects.cs`). MCP `project_list`, `project_found` (`kind`, `x`, `z`, `turns`, `check`; `town_wall` takes no place, but one is to be in Hearthwick), `project_give` (`coins`, `go`), `project_tonight`,
    `project_drop`, `project_view` (tests: `go` board / side / gallery / pool / ladder, a wall's gate / inside / walk / tower / site / part with `part` `gate0`, `share`, `now`, `show`, `choose`), `game_state.projects`.
- **Rune stones** (`Runestones/`): twenty-four menhirs, each with a rune of its own (`Model/Runes.cs`, engine-free: `Runes.All`,
  strokes in the rune's units in the order they were cut and light; the name is the rune's own in every language, the
  meaning, `Where` and saying are English through `Loc`; the blender sketch's `RUNES` mirrors it). One per `RuneSetting`
  (a kind of place the meaning hints at: Hearthwick, a hilltop, a wood, a riverbank, the lake, a headland, a beach, a
  lonely road, the fields, the snow and its woods, the mountains' shelf, a summit by its cairn, a side range, a cave hall;
  under the sea, `Rune.UnderSea`, the deep floor, a reef, a kelp forest, the sandy flats, a gorge among the deep's tall
  rocks, by the wreck on the shelf, drowned Underholm, the trench, under jellyfish: the shelf's on their kind of seabed,
  `FloorOf`, where the coast has room, the others by the sea's places and homes; their notes go down from the root, lower
  the deeper, and `RuneMeshes.SeaDress` dresses them). `Model/RuneStones.cs` (engine-free) lays them out from the seed and
  the generated ground (`Get`, cached):
  level dry ground got to on foot or by climbing (or seabed, off the sunken places' parts), out of the storm, off everything laid out and off what other features
  put down (`Off`: the cable car, caves' mouths, the shack, wagons, shops, moorings, the finds' places, cairns), `Apart`
  from each other where it can be; `Stand` is where one stands to touch it (`StandOff` from the face). What lies or grows
  keeps off them (`RuneStones.Blocks`): the world plan, plots, plants (`Vegetation.OnFind`), the sea garden, a cave's
  decor, crystals and edelweiss. E (`StoneNode`, an interactable) lays the right palm on the face (`RigPose.Touch`, the
  hand by `CharacterRig.TouchAt` and the arm's IK; others see the pose and light the stone for them too, so nothing is
  sent): the light runs along the strokes (`Shaders/rune_glow.gdshader`: `lit`, `glow`, `sweep`, `shine`) to the
  hum and chimes (`Model/RuneSounds.cs`, rendered off the main thread: `RuneSound`), it flares and the rune is a journal
  entry (`JournalBook.Rune`, a rubbing: `Doodles.Runes.cs`), the chapter *Runes*; deeds `rune_first`, `rune_half`,
  `sea_runes`, `every_rune`. A first waking tells the nearest stone neither woken nor told yet (`ToTell`: a place `told:rune:<id>`
  in the journal; Hearthwick's counts as told), a "?" with a dashed ring of `HintRadius` on the map (`MapMark.Area`).
  Like the journal it is each player's own. Sketched in `tools/blender_sketch/runestones.py` (renders headless, see its
  head; `searow` the sea's). `Tests/ModelTest -- --runes` lays them out on 30 seeds and says what is wrong; run it after
  touching the mountains, the coast, the seabed, the sea's places, the caves or what they keep off. MCP `rune_list` (`all`), `rune_touch` (`id`, `go`, `wait`),
  `game_state.runes`; `journal_note` `kind: rune`.
- **The Crystal of the Sea** (`Diving/SeaCrystalFeature.cs`) lies in a giant clam on the shelf: `Model/CrystalSpot.cs`
  (engine-free, from the seed) finds level seabed 8 to 12 m down, out of the mist, `Off` what is laid out, `MaxSwim` of
  a beach at most (checked by `ModelTest --sea` on 30 seeds). It is there for whoever has none in their bag, so each
  player finds their own and nothing is sent; the clam shuts once it is gone. Its motes and the twinkle on the surface
  over it are functions of the clock, drawn larger from afar; `LightAt` keeps the shell from outshining it. Deed
  `sea_crystal`. Sketched in `tools/blender_sketch/seacrystal.py`. MCP `crystal_state` (`go`: above, beside, beach).
- **Mermaids** (`Diving/MermaidFeature.cs`, U): the crystal in the bag, used by hand while swimming in the sea deep enough
  for a tail (`Problem`), turns the player into one and back; never by itself, except back in the shallows, on land, riding
  or fainting (`Stay`). How one swims is `Player/PlayerCharacter.Mermaid.cs` (faster, no breath spent, no drift up, leaps
  at the surface: `LeapSpeed`, `Breach`), the rig `Characters/CharacterRig.Mermaid.cs` (`SetMermaid` builds it anew: one
  tail mesh bent by a `Skeleton3D`, whose vertices are bound through `MeshBuilder.Bind`; `TailRoom` curls it along the
  floor), the parts `CharacterParts.Mermaid.cs` (registries `Tails`, `TailPatterns`, `MerTops`, `MerHeads`; `own` is what
  they wear on land). The look is in `Appearance` (`tail` ... `mer_head_color`, colours of `Palette.Sea`), so it is saved
  and sent with it; being one is `StateFlags.Mermaid` (the flags are two bytes since protocol 7). `AsMermaid` is only set
  in the rig's copy. Sketched in `tools/blender_sketch/mermaid.py`; `--character-gallery=mermaids[:a|:b|:poses]` lines
  them up. Deed `mermaid`. MCP `mermaid` (`on`), `game_state.mermaid`.
  She sees about twice as far under water as a diver (`DayNight.SeaEyes`, eased by the feature; the shaders have it in
  `hw_sea.z`), and she glows (`Diving/MermaidGlow.cs`, `mermaid_glow`): a light and a halo in her tail's colours,
  stronger the darker it is, a tail that shines (`toon.gdshader`'s `sea_glow`), a trail of plankton
  (`plankton.gdshader`), and `hw_wake`, a map of the floor (a metre a texel, repeating every 128 m) of where mermaids
  were just now: what grows there lights up and fades (`sealife.gdshader`), the jellyfish by `Stir`. All of it follows
  from the rigs, for remote players too, so nothing is sent or saved. Keep a diver's water murky: the clear sea is the
  tail's reward. The surface seen from below takes the water's colour (`Terrain.Underside`), or a line shows at the horizon.
- **Nerissa's shack** (`Shack/`) stands on the beach: `Model/ShackSpot.cs` (engine-free, from the seed: level dry sand by
  the water, a walk (`Stroll`) from the crystal's beach, near a road, `Clear` of everything; checked by `ModelTest --sea`).
  The world plan, plots and dogs (`Inside`) keep off it. Nerissa is local to every game: she talks to its own player, and
  nothing is sent or saved. The first talk gives the hint at once (`ShackFeature.Hint`), writes the deed `nerissa` (which
  is how the game knows they met) and marks the place on the map (`MapMark` with a `MapSign`) until the crystal is in the
  bag; once the player has been a mermaid she tells where the sunken places are (`Tale`), one at a time, the next when
  that one is found (`SeaRuinsFeature.ToTell`, `Tell`: the place `told:sea:<id>` in the journal, a mark on the map). With
  the crystal she explains U, and her mirror opens the creator on the tail (`CreatorPanel.OpenTail`, the dressing room
  under water: `CreatorStage.Sea`). That she is a mermaid herself is hinted at, never said: keep it so. Sketched in
  `tools/blender_sketch/shack.py`. MCP `shack` (`go`: beach, porch, mirror; `talk`, `mirror`), `game_state.shack`.
  `--map` shades the water by its depth.
- **Building on the seabed**: the ordinary build system with one room type of its own, the sea room (`RoomTypes` `sea`,
  `RoomType.Sea`). A plot whose middle lies beyond the coast is at sea (`Plots.AtSea`; `SeaProblem`, `SeaLifeProblem`: at
  least `SeaDepth` of water, level enough, off the sunken places, the crystal, the sea horses and octopuses), only a
  mermaid marks one out (`PlotController.Recheck`) or builds there (`LotNode.NeedsTail`). `LotNode.Sea` sets
  `LotModel.Sea` on every model it is given (in no save): every room there is a sea room (`Model/SeaStyle.cs`: `NewRoom`,
  and `Dress` for templates and rolls, which refurnishes them; a roll stays under the surface, `Under`). Its materials
  are offered only at sea, the land's only on land (`Styles.ForSea`, `Offered`; each tool's `Suit`): walls of
  sea stones (`seastone`: `BuildingMesher.SeaWalls.cs`, pebbles in courses, a frieze of scallops, barnacles and
  starfish, twisted shell columns at the corners, rocks at the foot, portholes for windows, a door that is an arch
  under a scallop fan with a kelp curtain and no leaf), mother-of-pearl inside (`nacre`), a floor of shell sand
  (`shellsand`), a roof of shells (scallops, a snail shell for a tower's cone, a sponge for the chimney:
  `BuildingMesher.Sea.cs`; `Trim` is what the unpainted parts are made of). Its furniture is `PropInfo.Sea` and
  `PropMeshes.SeaRoom.cs` (a clam bed, a pearl lamp, a coral shelf, a clam chest, a rock table, a barrel sponge, a
  sand-dollar rug, a shell mirror, a jellyfish lantern; `PropMeshes.Sea.cs`: the sea garden's plants), with stairs and ladders the only
  land props let in. Ready-made buildings at sea are the templates with a `SeaName`. Random buildings and the stations
  never pick sea materials (`Styles.LandWalls`, `LandRoofs`, `Palette.LandWallPaints`), so seeds stay what they were.
  Fires burn sea-green, no seats, no residents, lamps by day below `DarkBelow`. Roofs are solid there
  (`BuildingMesher.SolidRoofs`: one swims in by the door, not up through the roof). While building the surface is taken
  away and the water is clear (`DivingFeature.SeabedView`, `DayNight.SeaClear`). Plants keep off plots, what swims rises
  over roofs (`SeaCreaturesFeature.Over`). Sketched in `tools/blender_sketch/searoom.py` (the room outside, inside and
  its furniture), `seahouse.py` (the roof of shells) and `searoomlook.py` (what they look like now); all render headless.
- **What lives and lies in the sea** (`SeaLife/`; all of it from the seed, the generated ground and the shared clock, so
  nothing is sent or saved; everything is drawn only while the camera is under water, `DayNight.Submerged`). The sunken
  places (`Model/SeaPlaces.cs`, engine-free: two wrecks, the town of Underholm, the lighthouse, the grotto in the trench,
  each a list of `SeaPart`s; `At` is where one is, `Taken` keeps plants and creatures off): `SeaRuinsFeature` builds one
  when somebody comes near, a part a frame, what one sees being what one bumps into; one swims in at the doors. The
  chapel's bell (`SeaBell`, E; request and event `sea_bell`) also tolls by itself every `TollHours`. Finding one is a
  place `sea:<id>` in the journal and on the map (`MapSign.Sunken`, called only what it is, "Wreck"; a `MapMark` without a label is just its sign, and `MapCanvas` puts the labels where there is room). The creatures (`Model/SeaRoutes.cs`, engine-free:
  `SeaRoute`s round which shoals, turtles, rays and the whale swim, `SeaHome`s of jellyfish, octopuses and sea horses;
  `SeaCreaturesFeature` draws them and writes who one met (`Meet`) as a `JournalBook.Sea` entry). The garden
  (`SeaGardenFeature`) is planted in cells round the camera: `Choose` says what grows where, by `WorldLayout.SeaFloorAt`
  and the depth. `Shaders/sealife.gdshader` does sway, swimming, glow and caustics (vertex alpha 0.5 takes the instance's
  tint, 0.25 shines: `SeaMat.Lit`); what is see-through down there needs a `RenderPriority` above the water's, or the
  surface paints over it. Sounds are made in code (`Model/SeaSounds.cs`). `ModelTest -- --sea` checks the places and the
  routes on 30 seeds. Deeds `wreck`, `sea_bell`, `trench`, `sea_friends`, `every_sea_place`. Sketched in
  `tools/blender_sketch/seagarden.py`, `searuins.py` and `seacreatures.py`. MCP `sea_places` (`go`: marigold, grey_heron,
  underholm, lighthouse, grotto; `inside`, `ring`), `sea_life` (`go`: a creature, `nth`, `sing`).
- `WorldLayout.Build(seed)` is explicit (`Ensure()` builds the default), not a static constructor: generation runs
  `Parallel.For`, and threads touching a type that is still initialising would deadlock.
- The lots' pads and the plazas (`WorldGen.PadGround`) pass into each other: never let the ground go by the nearest of several things alone
  (`NearestLot`), or it breaks off halfway between them, in the middle of a street (a step of metres in one 2 m cell, and
  what is steeper than 42 degrees the terrain's shader makes bare rock: a grey triangle on the road). Neighbouring lots
  and plazas are brought within `LotGrade` of each other first (`LevelNeighbours`). `Tests/ModelTest` checks the streets (`Streets`).
- Ask the spatial index (`RoadEdgeDist`, `RiverDist`, `RailSide`, `NearestLot`, `FieldAt`, `PlazaEdgeDist`...) instead
  of looping over `Roads` / `Lots` per sample. Polyline queries only see 48 m (rivers 96 m) and return
  `float.MaxValue` beyond that.
- The north is a biome of its own, the Frostlands (`WorldLayout.Biome.cs`): snow beyond a snow line that the seed
  places south of the northernmost town (never nearer Hearthwick than z = -400) and that bends round the towns, so a
  town is wholly white or wholly green. Ask `WorldLayout.Snow(x, z)` (0..1 cover, patchy at the border), `North` (the
  same, smooth) or `Snowy(point / town)` before putting something on the ground there: the terrain's colours, the
  plants (`Vegetation.cs`: spruce, snowy fir and pine, frosted birch, bare trees, no flowers), crops, insects, the
  roofs' snow (`BuildingMesher.Build(model, snow)`), the snowfall (`Snowfall.cs`: flakes that fall at their own speed, drift with `Snowfall.Wind` and settle
  and melt on a heightfield laid round the camera, `Shaders/snowflake.gdshader`), the footprints (`World/Footprints.cs`:
  every rig's heel strike, `CharacterRig.Stepped`, on open snow leaves a print that fills in again; MCP `footprints`)
  and the map all do. The northern
  lights (`sky.gdshader`, `DayNight.Aurora`) play on the nights `WorldLayout.NorthernLights(day, hour)` says, seen by
  `WorldLayout.Latitude`; both are functions of the seed and the shared clock, so every game sees the same.
- **The sky and the weather** (`Skies/`; the light, the fog and the sky's colours in `World/DayNight.cs`):
  - *The timeline* (`Model/Weather.cs`, engine-free): `Weather.At(seed, day, hour)`, a function of the seed and the shared clock, so
    every game has the same and nothing is sent or saved: spells of some five hours of a `SkyKind` (Sunny, Fair, Cloudy, Overcast,
    Fog, Drizzle, Rain, Thunder; how often is `Odds`), passing from one to the next over a while; the first day is fair, two wet
    spells are followed by the sun, mist lies on some mornings, the ground dries over `Drying` hours, and `Rainbow` is rain just gone by
    under clouds that break up. `Tests/ModelTest -- --weather` prints a week and the shares over 30 seeds.
  - The night of a full moon is always clear (`Weather.Moonlit`).
  - `WeatherFeature` (`weather`) turns it into what is over the camera (`Here`; the valley's is `Valley`, whatever is shown): in the
    snowy north the snowfall makes the sky (`Weather.Snowy`), it does not rain there. `DayNight.Weather` is where others read it. It
    is a look: nothing in play depends on it, so each player may turn it off (`GraphicsPreset.Weather`: off is always a fair sky,
    simple has fewer drops that do not splash). Anything that would matter to play must ask `Weather.At`, not `Here`.
  - *Clouds* (`CloudDome.cs`, `Shaders/cloud_dome.gdshader`): real volumes, marched through and painted into a panorama a strip a
    frame (`Fineness`, by `GraphicsPreset.Clouds`), so they cost the same at any resolution; `sky.gdshader` colours them for the
    hour and passes from one panorama to the next, moved along with the wind. The noise is made in code (`Model/CloudNoise.cs`,
    off the main thread); its map also casts the clouds' shadows on the ground (`sun_through`). The noise is read askew, and a ray
    starts anywhere within a whole stride: without either, far clouds show stripes. They are the sky's: nothing can fly
    into them, and mountains always stand before them. The wall at the world's end is of the same billows (`World/Clouds.Wall.cs`).
  - `Shaders/weather.gdshaderinc` is what the ground, plants, models and water know of it (`hw_weather`: wet, rain, shadows, cover;
    `hw_cloud`, `hw_cloud_map`): wet dark ground, puddles, rings on the water. A shader with a `light()` of its own should multiply the
    sun by `sun_through`.
  - *Rain* (`Rain.cs`): GPU particles in the world, stopped (and splashing) by a heightfield laid round the camera, so it is dry under
    a roof; none in a room, a cave or under water, a hint of it in build mode. Its sound and the thunder are made in code
    (`Model/RainSounds.cs`; *Weather sounds* in the menu's settings). *The rainbow* (`Rainbow.cs`) is a ring opposite the sun, in front of the mountains;
    seeing one is the deed `rainbow`. The plaque with the hour has an icon for the weather (`WeatherFeature.Icon`).
  - What is see-through is drawn in this order: the water (`RenderPriority` -2), the wall of cloud (-1), the rest (0 and up).
- **The moon and the water lilies** (`Moonlight/`): `Model/Moon.cs` (engine-free) is the moon's phase, a function of the shared clock
  (eight nights a round, one phase from dusk till dawn, full on a new world's third night), so nothing is sent or saved. Ask `Moon.Full`
  / `DayNight.MoonLit` for what goes by it. `DayNight` lights the night by it (brighter at full; at new moon darker, with more stars and,
  in `MermaidGlow`, brighter plankton), `sky.gdshader` shades the disc, the plaque has an icon a phase (`Icons.Moon`).
  Water lilies (`LilyMeshes.cs`; `Shaders/lily.gdshader`: one mesh bent between shut and open by the hour alone, its `opened` in step with
  `LilyNight.Open`) lie on the lily pads (`Vegetation.Pads`), and seven great ones, solid, in the lee of a bank of Mirror Lake
  (`Model/LilyGrove.cs`, engine-free, from the seed and the generated ground; the world plan keeps off its `Bank`, plants off both). They
  are shut except on the night of a full moon, when they open at midnight and seven elves dance (`Model/LilyNight.cs`: the timeline and
  every figure, a function of the hour, so all games see the same; the waltz is `Model/MoonWaltz.cs`, made in code). To have watched them is the
  deed `moon_dance`. The elves are ordinary rigs (`LilyElves.cs`, `RigPose.Dance`, `CharacterRig.Dance`) in petals: `Appearance.Elf` (an `ElfLook`,
  in no save and no registry; the parts in `CharacterParts.Elf.cs`). They are there only on such a night with the camera near, and their
  parts are built off the main thread: `CharacterRig.Bake(look)`, then `Build(look, parts)` (3 ms in place of 200; for anybody who turns
  up in play). A part of the figure is a case of `CharacterRig.BuildPart`. Sketched in `tools/blender_sketch/lilyelves.py`.
  `Tests/ModelTest -- --lilies` (`--seeds=a-b`) puts the grove down on 30 seeds; the default run checks the dance (nobody jumps or shares a
  lily). `--moon=0..7` holds the moon's look for a run, `--character-gallery=elves[:dance]`. MCP `moon` (`phase`: on to the next night with it,
  `hour`, `go`: the bank, `look`, `open`), `game_state.moon`.
- Player plots (`Plots.cs`, `Building/PlotsFeature.cs`) are lots added at runtime (`WorldLayout.AddLot`, `LotSite.Custom`).
  Their pads are stamped into the heights from `Heightfield.Pristine`, `Terrain.Refresh` redraws only the touched chunks,
  and `Events.GroundChanged` (a `GroundChange`) tells features to lift, lower or hide what they put on the ground
  (`Instancer.Adjust`, `StaticShapes.Adjust`). Anything new standing on the ground should listen to it.
  What takes long about it (the plants, the decor, the finds) is put in `GroundWork` (`World/GroundWork.cs`: an iterator, true after a part, false to wait for the next frame; some
  2.5 ms a frame in play, at once while loading), and whoever changes the ground calls `GroundWork.Finish()` first: that work goes by the heights as they are. Never read a
  `MultiMesh` back (`mm.Buffer`): the processor waits for the card each time; `Instancer` keeps what it put in.
  The ground's collision (`Terrain.Body`) is one body of square heightmaps (`TileCells`, 64 cells a side: the world must stay a
  whole number of them), of which only the touched ones are made again: the physics turns a heightmap that is not square into a
  mesh, and the whole world's took over four seconds for every plot.
- Look at a seed without the game: `cd Tests/ModelTest && dotnet run -c Release -- --world-only --seed=N --map=x.png`
  (`--sites` lists towns, set pieces, roads and bridges).

## Conventions
- **Coordinates:** world metres, x east, z south (north is -z), y up. Characters, horses and props face -Z at yaw 0.
  A yaw of y faces `(-sin y, 0, -cos y)`.
- **Building grid:** a tile is 1.5 m. Lot-local tiles have z = 0 at the lot's front edge, toward the road. Edge ids
  look like `H0:3,3` / `V0:3,4` (`Building/Model/LotModel.cs`). The model is engine-free: no Godot types in `Model/`.
- **A lot's nodes** (`Building/LotNode.cs`): `Near` holds all it draws (its floors, `Level0` and up, with the doors and the lamps on
  them; the sign, the stakes), `Far` is its simpler stand-in and hides `Near`. Whatever else a lot is to draw goes under `Near`.
  It has no `_Process`: `LotsFeature.Tick` steps every lot (`Step`), and one that nobody is near, with its doors shut, does no
  more than look at distances. Who swings doors open by coming near says so once (`DoorOpeners.Add`).
  *A lot that changes in play* is drawn anew with `RebuildSoon` (`LotNode.Soon.cs`), never `Rebuild` (0.2 to 0.6 s of the main thread, for everybody in the world):
  the model is the new one at once, what stands there follows once its meshes are made off the main thread, and then `Events.LotBuilt` is emitted, for whoever
  goes by the collision or the seats. A game that hears of a lot whose house is the same (a resident's name or look) builds nothing (`NetFeature.ApplyLot`).
  *A lot nobody is near* has no meshes on the card but its far stand-in's (`LotNode.Away.cs`: `Away`, `Fetch`): do not count on `levelMeshes` having any, and let go of
  a mesh one replaces with `Dispose`, or it stays on the card till the collector comes round.
- **Build mode** (`Building/`; the screen is `UI/ModeFrame.cs`, below) is made of lists, `BuildTools.cs`: the groups down the
  left (`BuildGroup`: hand, houses, rooms, furniture, paint, garden, residents, remove), the tools in them (a page's tabs)
  and the shelves furniture stands on (`PropShelf`, a `PropInfo.Category`; a category without one gets a shelf by itself).
  A tool is a `BuildTool` (`Tools/`): what pointing shows (`Hover`), what a click or drag does (`Press`, `Release`), why it
  cannot (`Wrong`, in the bar), what its page has to pick from (`Page`), its keys (`Actions`), buttons over what is chosen
  (`Quick`). A new tool is a class and one `Add`; the panel (`BuildPanel.cs`), the number keys, the MCP's `build_tool` and
  the help follow. `BuildController` holds the lot, the level, what is picked, undo and the pointer, and knows no tool by
  name; `BuildController.Pick.cs` finds the `BuildThing` under the pointer (furniture, a door, a fence, a room). The hand
  (`HandTool`) chooses and changes what stands there through `Model/LotModel.Edit.cs` (`MoveProp`, `TurnProp`,
  `ColorProp`, `ChangeOpening`): each says false and changes nothing where it does not fit; what is dragged is hidden
  (`LotNode.HideProp`) and shown where it would go, the model is the lot's own until it is put down. Pictures on the cards
  are rendered once from the real meshes (`BuildPictures.cs`). A tool's `Suit` swaps what it holds for what the lot takes
  (sea or land, snow). Plot mode (`PlotController.cs`, `PlotPanel.cs`) has the same frame.
- **Painting rooms** (the paint tools, `Building/Tools/PaintTools.cs`): a room's outside
  walls (`WallStyle`, `WallColor`), its inside walls (`InteriorStyle`, a finish of `Styles.Interiors`; `InteriorColor`)
  and its floor are separate. The room pointed at is shown painted before the click (`BuildController.TryOn`: a copy of the model,
  `LotNode.ShowLook` swaps in that floor's walls, floor and roofs from `BuildingMesher.Painted`; the lot's model,
  collision and save stay its own until the click, and a `Rebuild` ends the look). The plain finish is written into
  no save (no `interior` key), so lots saved before finishes read and write as they were.
- **Round rooms (towers):** a `Round` (`Building/Model/LotModel.Arcs.cs`) is a circle of a whole number of tiles around
  a grid point; its tiles are the ones with their centre inside. The circle is the wall (`BuildingMesher.Arcs.cs`), with
  doors and windows in slots (`A0:5,5:3` = level 0, centre (5, 5), slot 3; slot 0 faces the lot front, counting on toward
  +x). Each quarter of the circle stands by itself (`Round.Q`): where another room meets a quarter, or its tiles change,
  that quarter turns into plain tiles with straight walls and ordinary edge openings, and the rest stays round. So a
  tower joins a house on its corner or against its wall.
- **Igloos** (`Building/Model/LotModel.Igloo.cs`, `BuildingMesher.Igloo.cs`): a round room on the ground floor, all
  four quarters round, with snow-block walls (`Styles.SnowWall`, not one of `Styles.Walls`) and nothing built on it is
  an igloo (`LotModel.IsIgloo`): no round wall or cone but a dome of blocks (`Dome`: its profile, the tunnel's sizes), a
  tunnel at each door slot (no door leaf; `HomeNav` walks residents out to its mouth), ice panes at the windows. Its
  courses up to above the doors are the walls, the rest the roof (hidden when the player is inside). Props must clear
  the shell (`UnderDome`, in `PropFits`). Nothing new is saved: painting it timber gives a tower back. Snow blocks and
  the template `igloo` (`Template.NeedsSnow`) are offered and accepted only on a lot in the snow (`LotNode.Snowy`;
  MCP `build_template`, `room_set`, `lot_get` `snowy`). Its look (blocks, the ice arch, what stands at the mouth) is
  `BuildingMesher.IglooLook.cs`. Sketched in `tools/blender_sketch/igloo.py` (the shape) and `igloolook.py`.
- **Ladders** (`World/Ladders.cs`): whoever stands a ladder in the world registers a `Ladder` (the climber's feet at
  its foot and top, the yaw they face, where they step off) and takes it away again (`Ladders.RemoveOf`). The player gets
  on by walking into it or toward its hatch (`Player/PlayerCharacter.Ladder.cs`, `RigPose.Ladder`). In a lot a ladder is
  a prop that counts as stairs of one tile (`PropInfo.Ladder`: the hatch is its own tile, `LotModel.LadderExit` the tile
  one steps off onto; residents climb it along `HomeNav`'s `NavKind.Ladder` nodes). Stairs and ladders leave an opening in the floor above
  (`LotModel.Stairwell.cs`: `StairwellOf` gives it, the walls up there that cut it, what stands in it, where one steps
  off, and a `StairTrouble`): one a wall would cut or something stands in does not fit (`PropFits`), nothing goes in an
  opening, and build mode draws it on the hidden floor above with that floor's plan (`BuildController.Stairwells.cs`).
- **Climbing** (`World/Cliffs.cs`, engine-free: what a cliff is, what it costs; `Player/PlayerCharacter.Cliff.cs`): only
  the terrain is climbed, and there is no physics in it: the climber's feet are a point of the heights (`CliffAt`), moved
  up the gradient or along the contour, the body held `Cliffs.Hold` off the rock and tipped in against it (`CliffLean`,
  the rig's pitch; `RigPose.Cliff` turns with the way travelled, so remote copies climb the same; the lean is sent,
  `StateFlags.Leaning`). Breath is `Stamina` (`Cliffs.PerMetre`, `LeapCost`, `Regain`; `Winded` after running out).
  `Cliffs.Explore` walks and climbs the whole range cell by cell: `Tests/ModelTest` uses it to check that nobody walks
  into the mountains and that every summit is climbed on 70 of 100 breath between two ledges, on every seed. So after
  touching the mountains' shape or the costs, run it (`-- --climb` prints what share is reached on how much breath).
- **Wedged** (`Player/PlayerCharacter.Wedge.cs`): a gap too steep to stand in (behind a castle's walls, where the rock is not climbed) holds
  whoever falls into it, with no floor under them. Who gets nowhere in the air for a moment is `Wedged` and has a `Footing`: they jump and get
  their breath back as on the ground; who pushes on for 2.5 s scrambles to the nearest place with room to stand (`WayOut`). Ask `Footing`, not
  `IsOnFloor()`, for whether one can push off. MCP `wedge_check` (`x`, `z`, `radius`, `count`, `up`, `seed`; `World/WedgeCheck.cs`) lets hundreds of
  bodies slide down and lists the gaps with the way out of each: run it at Emberhold (`-835`, `-845`, `up` 30) after touching its walls or the
  mountains; `no_way_out` must be 0. `climb_state` has `wedged`.
- **Hollow walls** (`World/Hollow.cs`): Emberhold's walls are shells with room inside (a throne's arm is 16 m wide), and "there is room for a body" is
  true in there. Whatever is put down by code (a horse from afar, `HorsesFeature.Arrival`; a rider who gets off, `Beside`) must ask for the open sky
  (`Hollow.OpenSky`) or a free line from where it was, never for room alone. Who is shut in all the same (`Hollow.Holds`) counts as wedged and pushes their way out.
- **Stuck for good**: the menu's *I am stuck* (`PauseMenu.Stuck`) and MCP `respawn` carry one to the nearest town's plaza the way the storm does
  (`Storm.Rescue`, `RescueProblem`; no deed). For an agent `Agents/StuckWatch.cs` decides, from what its body did (`PlayerCharacter.Wish`: the way the keys
  push), never from what it says: 5 minutes in one place, stopped to all four sides, no way to walk there, once a day. Keep it dearer than walking.
- **The cable car** (`CableCar/`): a ropeway from the valley up to the highest peak (`WorldLayout.Peaks[0]`).
  `Model/CableLine.cs` (engine-free) lays it out from the seed and the generated ground (`Pristine`, not what plots
  stamped): the valley station on level ground in front of the wall, clear of what is laid out and as near a road as
  it can be while the line stays short, the summit station with its back door on the summit's flat top, and towers
  greedily wherever the cabins (hanging `Hang` under the rope, `Sag` between supports) would come within `Clear` of the
  ground. The world plan keeps off its `Footprints` and `Clearings` (a lane to the road), plots off its footprints. The
  cabins are a function of the shared clock (`CableLine.Cabin`, like the fish) plus `shift`, so all that is sent and
  saved is the shift (an `EntityKind.CableCar` record) and whether the player rides; the bell (`Call`) and T (`Skip`)
  move the clock on, through the authority when `Follower`. A rider goes over the net as on the train
  (`StateFlags.OnTrain`, car `CableCarFeature.NetCar` + the cabin). Ask `CabinNow(k)` / `Due(st)`, never
  `Line.Cabin(k, Clock)`: a player may run it (`CableCarFeature.Drive.cs`: `Driven`, the cabins `Manual`, both on one
  haul rope, braked by the rope into a station, `EndBrake`), and getting out at a station hands it back to the timetable
  (`HandBack` moves `shift` so both cabins have just come in); while driven the authority runs the cabins and the
  record carries them, and a driver who is gone leaves them to run in by themselves. Stations and
  cabins are indoors for the dogs. `Tests/ModelTest -- --cable` lays out the line on 30 seeds and says what is wrong
  with it; run it after touching the mountains' shape or the line. Sketched in `tools/blender_sketch/cablecar.py`.
- **The paraglider** (`Paragliding/`): a medieval hang glider (canvas on rope-lashed poles, a bar and two wooden
  wheels, `GliderMeshes.cs`, sketched in `tools/blender_sketch/paraglider.py`). `Model/Glider.cs` (engine-free) is the
  flight: a polar (trim, speed bar, brakes), turning, `Flight.Step`, and the only lift, a column of warm air over every
  burning campfire (`Glider.Lift`; shared fires, so the same in every game). The player flies it in
  `Player/PlayerCharacter.Glide.cs`: Space in the air with `Glider.MinClear` below (over a fire's heat `ThermalClear`)
  opens it in place of the flip (`GliderReady`, `GlideProblem`, `OpenGlider`), `StowGlider` on landing, in the water,
  head on into a wall, a teleport, a faint, a horse. The rig hangs in it (`RigPose.Glide`, `CharacterRig.GlideBank`
  from the yaw rate and `Speed`, the airspeed); `ParagliderFeature` (`paraglider`) draws a glider and harness for
  anyone in that pose, remote players too, so nothing new is sent or saved, pulls the camera back
  (`CameraDirector.Pull`) and writes the deeds `glider`, `long_glide`, `thermal`. `Tests/ModelTest` flies it off every
  summit (`-- --glide`: 30 seeds) and checks that one way comes out over the valley; run it after touching the
  mountains' shape or the polar. MCP: `glide` (`on`, `go`: off a summit's edge), `game_state.glide`.
- **Caves** (`Caves/`): five to seven cave systems in the mountains, from the seed and the generated ground. A cave is
  a distance field of its air (`Model/Cave.cs`: rooms are domes, tunnels arched tubes along a polyline, joined softly,
  lumpy walls over a flat floor; `Air`, `FloorAt`, `RoomAt`, `Route` along the tunnels). `Model/CaveLayout.cs` finds the
  sites (level ground in front of a high wall, from the valley or on a ledge, out of the storm, off the cable car),
  grows each cave (it stays `Cover` under the heights, its tunnels walkable) and makes the holes: the heightfield's
  cells over a mouth are left out of the terrain's mesh (`Hidden`) and its collision (`Marked` samples are NaN: holes
  in Jolt), and the cave's mesh (`Model/CaveMesher.cs`: surface nets of `max(ground, -air)`) brings the ground and the
  rock there. Ask `Caverns.At` / `Around` (in a cave, under the ground) and `Covered` (the ground at a mouth): the
  player's fall-through check, the camera's ground clamp, climbing (not on a cave's rock, nor over a mouth), the goats,
  the dogs (`NoDogs`, `Indoors`), the snowfall and the plants all do. `CavesFeature` (`caves`) draws them (the face
  round a mouth with the terrain's material, so the cliff runs on), puts in the decor and the crystals' lights, and
  sets `DayNight.Underground` by how far in the camera is (the dark) and the player's lantern. Nothing of a cave is
  sent or saved. The walls stand in beds (`Cave.Beds`: worn back under the hard ones, only ever more air, none near the mouth
  nor under a ceiling, where a ledge would be a flap of stone in the air). *Dripstone* (`Model/Dripstone.cs`, engine-free, from the
  cave's seed: `Cave.Dripstone`; `DripstoneMeshes.cs` its look): stalagmites in groups with the stalactites they drip from,
  columns, curtains along a crack, flowstone, basins, glow-worms, boulders; a bent per room, a tint per cave
  (`DripstoneMeshes.Of`), icy near the mouth. It keeps off the lines one walks (`Lane`), the rooms' middles, the chasms and the
  rune stone, and `Head` over the floor; `Holds` leaves out what came out wrong. What is `Solid` is bumped into (a body of its own on
  `Terrain.LayerProp`, so the camera passes through), the bears go round it (`Clear`) and the day's crystals lie off it (`Blocks`):
  ask those before putting something in a cave. Its lime runs over the rock round every root (`CavesFeature.Limes`), or it looks
  stuck on. The rock is `Shaders/cave.gdshader` (beds, wet runs, puddles, frost by 1 - vertex alpha), the crystals
  `crystal.gdshader`. Caves are worked out in parallel off the main thread (`Make`, then `Put`), and what is deep in one is hidden
  (`Inner`) unless the camera is in it or before its mouth. All that is deep in one (dripstone, crystals, pools, the den, their lights; some 15 MB of the
  card's memory a cave) is made only when the camera or the player comes within `FillFrom` of the mouth, off the main thread, and freed beyond `EmptyFrom`
  (`CavesFeature.Fill.cs`; `Decor(m, deep)`: new decor goes under `deep` unless it is at the mouth; run through the dice in both cases). The rock, the collision and the
  mouth's icicles and drifts are always there; without a window nothing is filled (`--build-unseen` does), a game loaded in a cave is filled behind the loading screen; `cave_list` has `filled`. Sketched in `tools/blender_sketch/cavelook.py` (headless; views room,
  kinds, wall, pool). The polar bears (`Ambient/PolarBear.cs`) are ambient animals in the den (`Cave.Den`; `Bears`, `Cubs`):
  their feet on `Cave.FloorAt`, walks along `Cave.Route`, `AnimalState.Rear` at a player within `NoticeRange`; synced
  like the other animals. Most caves have a chasm (`CaveLayout.AddChasm`, `RoomKind.Chasm`, the room's `Pit`: a `Chasm`):
  a straight tunnel into a long room, its floor cut away into a pit between two ledges (`Cave.PitAir`), pillars standing up
  out of it a running jump apart (`CaveLayout.MinGap` / `MaxGap`, narrower onto a higher top; the mesh bevels their rims
  by about a third of a metre), and a grotto beyond (`RoomKind.Hoard`). Nothing walks over it: the bears keep out of
  every room `Cave.PastChasm`, and the walking checks skip the pit (`PitAt`). Down past `Chasm.FallLine` the player
  blacks out and comes to outside the mouth (`CavesFeature.Chasm.cs`: `FallPhase`, the storm's veil tinted black, the
  player's `Faint` / `WakeUp`); deeds `leap` (the grotto beyond) and `tumble`. Sketched in `tools/blender_sketch/animals.py` (scene "PolarBear", `BEAR_ONLY = True`).
  `Tests/ModelTest -- --caves` lays out the caves on 30 seeds and checks the mouths, the floors and head room along
  every route, the chasms (every jump's gap and rise, a floor and head room on every pillar, the ledges, the pit), the den
  and the meshes' closure (`--no-mesh` skips that), and the dripstone (nothing in the way, too low or in the air, room for the bears);
  `--seeds=a-b`; run it after touching the mountains' shape or the caves.
- **Emberhold** (`Dwarves/`), the dwarves' castle in the north-west, where the northern wall and the western range meet and no
  town stands: a colossal king of stone, enthroned against the mountain, 140 m to the beacon on his crown. The gate stands
  shut between his boots under his plaited beard; his helmet carries a citadel; the throne is the fortress (its back a wall
  of windows between two pillars, its arms ramparts with a bastion at their ends, where his hands rest, one round the haft of
  a hammer, one under a bowl of fire, its wings terraces with a hall and a tower behind battlements). The court lies high
  over a gorge, a causeway climbs to it between six stone wardens, and molten metal runs out of the forges in the
  bastions into basins in the depths. He is a statue, never a giant: blocks and joints, cracks, runes and slits with the
  forge's light in them; keep it so. Its gate is shut till one knocks (E, `HoldGate`): horns answer, somebody
  calls out, the wheel turns and the leaves slide into the wall; it stays open while anybody is near and shuts by itself (whether it is
  open is the authority's: request `hold_knock`, events `hold_knock`, `hold_gate`; not saved). Behind it lie the Halls (below); in a
  world without them (`HallsPlan.Get` null, a straight rim) it never opens. The site and the rock are the world's:
  `World/WorldLayout.Hold.cs` (engine-free): `WorldLayout.Hold` (null with a straight rim: like the winding rim it is put
  down once the valley is laid out, `HoldClear` off everything laid out, so `--layout-hash` stays equal), a `DwarfHold` with
  its own frame (`ToWorld`, `Local`: the gate's threshold is the origin, x across, on the left hand of whoever faces the
  gate, z into the mountain, its front looks along -z, heights over the court), whose `Shape` is asked last by
  `WorldGen.BaseHeight`: the level court (`Raise`d over where it was put down), the `Gorge` round it with the pits for the
  basins, the way up, the `Wards` of the wings (the rock cut down to their level, what is lower built up under their walls;
  before them the mountain stands back, so they are seen), the crags. What is dug only once it has its place (`placed`)
  does not move it. `Dwarves/Model/HoldPlan.cs` (engine-free) says what stands where, its feet from the generated ground:
  the causeway (`Way`: from the court's edge down to the ground at its foot, with a `Ramp`), the wardens, the wings' walls,
  towers and halls, the basins (`Pours`: not where something laid out keeps the ground as it was), lantern posts,
  flagstones. Put nothing down within its `Grounds`: ask `DwarfHold.Near` (the world plan, plots, caves, goats, the cable
  car, rune stones do), `HoldPlan.Keeps` for what grows, `HoldPlan.Built` for climbing. What finds its places by scanning
  the mountains and was there before the hold scans `Heightfield.WithoutHold()` and then keeps off it, or the dice fall
  differently and a seed's caves move. `DwarfHoldFeature` (`hold`) draws it in parts (`HoldMeshes.cs`: masonry, the gate,
  the court, the causeway; `.King.cs`: the king; `.Throne.cs`: the fortress, the wardens, the metal, drawn by
  `Shaders/molten.gdshader`), each with a clustered far stand-in, flames in the bowls and on the crown, lamps after dark.
  `HoldSnow.cs` lays snow on whatever faces the open sky and hangs icicles under the ledges, over the triangles of the
  parts, off the main thread after the start (`Art/Crust.cs` is what it shares with the sea's moss and coral). It writes itself into
  the journal once somebody is at the court (a place `hold:emberhold`, from then on a `MapSign.Hold` on the map). Nothing is
  sent or saved. The knock is made in code (`Model/HoldSounds.cs`). Sketched in `tools/blender_sketch/dwarfhold.py` (renders
  headless, on the game's own ground: `--hold --ground=FILE`). `Tests/ModelTest -- --hold` (`--seeds=a-b`) puts it down on 30
  seeds and says what is wrong (the court level, the way walked, the causeway over the ground, the gorge, the basins, the
  terraces, the walls seen, the king not buried); run it after touching the mountains, the side ranges or the hold. MCP
  `hold` (`go`: way, causeway, court, gate; `knock`; `check`), `game_state.hold`.
- **The Halls of Emberhold** (`Dwarves/Halls*`), the dwarves' city in the mountain behind that gate: a passage to a round hall, a tunnel
  down to a landing, a grand stair, a hall 130 m long and 50 high with a plaza (the first anvil), two arms of molten metal under grates,
  pillars one can live in, a bridge, the great forge between the two founders (24 m, asleep on their feet: statues of the game's own dwarves,
  `CharacterParts.DwarfStatue`), and three streets over each other on either side with homes in the rock along them.
  - *The plan* (`Model/HallsPlan.cs`, engine-free, from the seed and the generated ground: `Get`, `Current`; null where it does not fit, `Why`):
    its own frame (`Local`, `ToWorld`: x across, z in along the hall, y over `Floor`), the terraces (`Face`, `Street`), bays of
    `BayTiles`, `Kinds` (what is in each; free is rock anybody may carve), what is its air (`Holds`), the floor (`FloorAt`), the dwarves' own
    lots (`Homes`), the net people stroll along (`Stops`) and the way from anywhere in it to anywhere (`HallsPlan.Way.cs`). It is
    placed after everything else and moves nothing. **The heightfield knows nothing of it**: ask `Caverns.InHalls`, `HallsFeature.In` or
    `HallsPlan.Holds` before going by `Terrain.HeightAt`, `RegionAt`, the snow or the storm for somebody who may be under the mountain.
    `GateCells` are left out of the terrain, as at a cave's mouth.
  - *It costs the valley nothing*, and must not: `HallsFeature` (`halls`) builds none of it before somebody nears the gate, then off the
    main thread, put in a part a frame, its collision by `Some` (3 ms a frame); nothing of it is drawn, lit or stepped
    while the camera is outside (but the passage through the open gate), and while it is in the city (`CameraDeep`) the whole valley is
    taken away (`ShowOutside`). A new part is an entry in `HoldMeshes.HallsParts` (`HoldMeshes.Halls.cs`; `Kit`: blocks, runes, rock; `Fronts`: the
    homes' faces). After changing one run `halls` `check` in MCP: what one sees is what one bumps into, the ceiling aside (nobody gets there).
  - *Carving*: a plot in the halls (P there; `PlotController.Halls.cs`, `HallsPlan.Problem`, `LotSite.Halls`) is a stretch of a street's face, 4 to
    16 tiles long, up to 7 deep. The dwarves take `DigTime` over it (dust, picks, a heap; nobody waits who goes in to build). It is a lot like any other
    (saved, sent, built on, lived in) with `LotModel.Rock` set (`Model/RockStyle.cs`, engine-free): rooms are hollows of the dwarves'
    kinds (`RoomType.Rock`), two floors at most, doors and windows on the street's edge alone, no roof, no garden, furniture `PropInfo.Rock`
    (`PropMeshes.Dwarf.cs`), templates and rolls of its own (`Styles`, `Offered`; as with the sea's, random buildings on land never pick
    them). `BuildingMesher.Rock.cs` draws it, `LotNode.Rock.cs` lets it sleep (`Asleep`: a model and nothing else) till `HallsFeature.Homes.cs`
    wakes it. While one is in a home or builds, that side's rock over it is taken away and a cut laid round it (`Laid`; neighbours `Ghosted`); the
    camera never goes in at an open door (`Terrain.LayerCurtain`, which only the camera stops at). The dwarves' own 24 homes are such lots, never in
    `WorldLayout.Lots`: look in `HallsFeature.Rooms` as well.
  - *The dwarves* (`CharacterParts.Dwarf.cs`): `Appearance.Kin` (`dwarf_m`, `dwarf_f`; with a `Trade` and a `Beard`), the ordinary rig at
    `DwarfScale` with their own body, heads as large as everybody's. They are in no registry: the creator offers a dwarf's own pages to who
    is one, and `Appearance.With` / `Another` never change anybody's kin. **A player is a dwarf only by becoming one** (B); keep it so. 42 of
    them live in the homes (`ResidentsFeature.Halls.cs`: `Settle`, `Roll`; who moves in on rock is one), are ordinary residents
    (friends, gifts, beds) and stroll the streets by day (`Resident.Halls.cs`). Their rigs are baked off the main thread, once somebody comes.
  - The minimap shows a plan of the street one is on (`HallsFeature.Sheet.cs`). In the halls M opens a plan too (`UI/MapFeature.Halls.cs`): tabs for the three streets, the mine (`MineFeature.MapPlan`:
    the level one stands on, what is hollow elsewhere behind it) and the valley. What has a name or a sign on a page is a `Place` (`HallsFeature.Places`; the mine's `PlacesAbove`, `PlacesBelow`, which the
    minimap has too); the valley's page leaves out what stands in the city, but for the players. The plans lie along the hall, the gate on the left, and are
    pictures: `HallsFeature.Photo.cs` photographs what really stands there from straight above, cut open at the height of the page (three frames in which the city, the homes' insides and the mine
    are drawn whoever is where, people left out by a layer of their own; asked for only by the open map, again when a home on the page or the mine's rock changes), `MapPicture.cs` lays that off the
    main thread into the cut rock with its shadows, walls and what lies deeper in the half-dark. What a page is to show must be true of `FloorOn` too, which says where the photograph shows and where rock
    is. Without a screen, or while the city is still being built, the plain drawing stands in (`Draw`, `DrawPage`; the minimap always has it). The city writes itself into the journal (place
    `JournalBook.HallsId`). An agent knocks, then `walk_to` finds its way by `HallsPlan.Way` (`Agents/Navigator.cs`: `heights`).
  - Sketched in `tools/blender_sketch/dwarfhalls.py` (`_scenes`, `_city`) and `dwarffolk.py`. `Tests/ModelTest -- --halls` (`--seeds=a-b`) lays it
    out on 30 seeds (rock over it, the homes, every way walked), `-- --carve` rolls homes in the rock; run both, `--hold` and `--caves`
    after touching the mountains or the plan. `--character-gallery=dwarves[:poses|:random|:trades]`. MCP `halls` (`go`: gate, hub, tunnel,
    landing, avenue, plaza, terrace1, terrace2, bridge, forge; `gate`; `check`), `plot_create` with `halls` (`side`, `terrace`, `along`, `tiles`,
    `deep`), `player_teleport` `lot`, `game_state.halls`.
- **The mine under Emberhold** (`Dwarves/Mine*`): in the left front corner of the city stands the head of a shaft. Gruvar, who minds it, lets nobody
  down with bare hands; Tinna, the toolsmith at the forge beside it, makes one a pickaxe (`BagItems.Pickaxe`, `Bound`, in the bag for good); the lift
  goes 36 m down to a station, and from there galleries run into rock that is mined block by block (1.5 m each) for nine kinds of gems.
  - *The plan* (`Model/MinePlan.cs`, engine-free, in the city's frame: `HallsPlan.Mine`): `NX` by `NY` by `NZ` blocks, what a block
    is made of by its depth (`MineStone`: greystone, slate, granite, emberstone; two to five `Blows`), veins by `Gems` (how likely each is in each stone: the dear
    ones deep) and `Rich` (how much there is), none in the open in the dwarves' galleries but a small one in either (`Picked`): gems are dug for, and the deeper, the better it pays (`Tests/ModelTest -- --mine`
    measures it: run it after touching prices, blows or veins), from the seed and the `Epoch` (the day the rock last closed). What was taken out is a bit per block (`Pack` / `Unpack`), the one thing sent and saved. The
    outermost blocks and what the timber stands on never go (`Fixed`). One digs along, never up or down: on three levels (`Floors`: `Level`, `Lower`, `Deep`), each two blocks high (`Worked`),
    with a ramp from one to the next (`Ramps`); everything between them is `Fixed` too, so nobody gets stuck in a hole, and `Aim` takes the nearest block ahead (the upper first, so a tunnel
    comes out two high). `MinePlan.Way.cs` is the way walked to anywhere in it.
  - *Rails and carts*: where the rails lie follows from what is dug (`Model/MinePlan.Rails.cs`, engine-free: `Rails`, a `MineRail` a block of a tunnel, none all over a wide room; `Home` the way along them to
    the lift, a `MineWay`; `DwarvenRails` those in the galleries), so every game lays the same and nothing is sent. `MineFeature.Rails.cs` drops the pieces in (`StepTrack`), lets a cart roll after everybody below
    (`Follow`) and carries who rides (`HopIn`, `PlayerCharacter.Carried`): T home to the lift, from there back to the dig, Space out. Another player in `RigPose.Sit` down there sits in a cart: put no seats in the mine.
    On a ramp the rails lie on its planks: keep those flat (`HoldMeshes.Mine.cs`, `Ramp`), and `MineWay`, rails and wheels at one height (`HoldMeshes.Rails.cs`).
  - *The rock* (`MineRock.cs`) is drawn in chunks off the main thread, a chunk anew when a block of it goes; one bumps into the plain grid. The marker and the cracks
    (`Shaders/mine_mark.gdshader`) lie on the rock, never over the player. The yard, smithy, stall, shaft, cage and station are parts (`HoldMeshes.Mine.cs`), so `halls`
    `check` holds for them too.
  - *Digging* (`MineFeature.Digging.cs`): E or the left mouse button held swings (`RigPose.Mine`, `RigHold.Pick`: others see it from the pose); the game that keeps the shared world breaks the block (request
    `mine_break`, events `mine_broke`, `mine_gone`, `mine` with all of it). Who breaks a gem's block has the gem; with a full bag the block stays. The rock closes, with new gems, at six in the
    morning (`Keep`): with somebody below a bell rings first (event `mine_bell`), and after `Notice` seconds each game brings its own player up (`mine_up`, said again till nobody is left), so nobody holds it up. The cage (`MineFeature.Lift.cs`) is run by each game itself from the event `mine_lift`: a bell at either end, a lever in it. `Rescue` takes
    whoever is in the shaft without the cage out of it: the cage's threshold is the shaft's as well, so it goes by the cage's height alone (it once threw out all who walked in).
  - It costs nothing while nobody is in the city; down there the city is not drawn, up there the mine is not. Whoever asks what is under or over somebody in the city must mind that the mine
    lies 36 m under it (`MineFeature.PlayerIn`).
  - Gems are `BagItem.Mined`: sold to the traders above (each is wanted by one of them), never on a notice, nor among the day's finds. **Kaupi**, the provisioner (`Market.Provisioner`, `Trader.Home`), has a
    stall in the city's other front corner and pays double for what cannot be had under a mountain (honey, pumpkins, blackberries, mother-of-pearl, cockles, mackerel, carp), half for gems.
    A new gem is an entry in `BagItems`, in `MinePlan.Gems`, in `BagArt`, `MineRock` and `Doodles.GemOf`, and a trader who wants it.
  - Deeds `pickaxe`, `first_gem`, `deep_mine`, `every_gem`. Sounds in code (`Model/MineSounds.cs`). Sketched in `tools/blender_sketch/dwarfmine.py` (headless, see its head). `Tests/ModelTest -- --halls` checks the mine on
    every seed too. MCP `mine_state` (`go`: yard, smith, overseer, stall, cage, station, gallery, crossing, lower, deep; `cart` says where one rides; the cart itself is `input_tap` skip; `pickaxe`, `renew`, `within`), `mine_lift` (`go`, `wait`), `mine_dig` (`block`,
    `gem`, `ahead`, `go`), `trade_open` with Kaupi, `game_state.mine`. Agents walk to the places `mine`, `mine_smith`, `mine_gallery`, `trader_provisioner`.
- **What one sees is what one bumps into**, at both castles (Emberhold and Pearlspire): their collision is built from the same code as their meshes,
  without what lies on them (`HoldMeshes.Solid`; for the nereids a `Part`'s own faces), always at `Coarse = 1`, and the gates
  are boxes as well as faces, thick enough that nobody gets through (they were once left out, and one swam in). After
  changing a mesh of theirs, or adding a part, run `check` of the MCP tools `hold` and `nereids` (`World/WallsCheck.cs`: so many
  rays, against what is drawn and against what is solid; it lists the holes and the invisible walls in the castle's own
  frame; the lids over the fire and the metal are the few walls it finds at Emberhold). `tools/mcp_smoke.py` runs it and
  runs at both gates.
- **Pearlspire** (`Nereids/`), the palace of the nereids (a mermaid-like folk) under the sea, in its south-east corner
  (Emberhold's opposite), some 500 m off the coast. It is built round a great trident of marble and gold standing out of
  the island's top, 128 m to its middle tip (`PalaceMeshes.Trident.cs`: a fluted shaft wound with sea-glass, a gold
  collar, a crescent crossbar, leaf blades, a scallop crest with the great pearl before it on either face), so that it is
  seen from far along the coast; its sea-glass (`Tide`) and the pearl shine at night, and it is drawn whole at any distance
  (not in the far stand-in: its inlays are too thin for the clusters). A keep steps up round its shaft on the high ward
  (`Keep`); two marble queens, 60 m of them, sit either side of it, a hand on the shaft, and pour the sea out of their
  shells; two colossi standing on piers in the sea bear the sea gate's arch on their heads, and one rows under it
  (`SeaGate`, along `PalacePlan.Arch`). The rest is far down: walled wards with domed towers and temples stepping down the
  island, an avenue of marble nereids holding pearls that shine, steps between two great nereids blowing conches on
  bastions, the court with a star of the sea in its paving and pearl lamps, and the gate of mother-of-pearl under a great
  scallop. Not scary and not childish: a classical palace of white marble, nacre, gold and glazed tiles under soft moss.
  The nereids are statues, never living folk, and **they are the game's own people in stone** (the large soft head, thick
  locks, a small sturdy body, hardly any anatomy), statelier, their eyes closed: the user turned down both realistic
  anatomy and a toy; keep it so. Emberhold's sister: its gate is shut too (`PalaceGate`: soft knocks, a shimmer of shell
  chimes, a gentle voice says they are not open yet; never a hiss), and nothing is behind it.
  - *The ground*: `World/WorldLayout.Palace.cs` (engine-free): `WorldLayout.Palace` (null with a straight rim; put down once
    the valley is laid out, as far into the south-east as its `Outline` keeps out of the storm along the world's edge, out
    past where the shore's storm stood and off the trench's `Core`), a `NereidPalace` with its own frame (`At` the gate's
    threshold, `In` into the rock: `ToWorld`, `Local`; x across, z into the rock, heights over the sea), whose `Shape` is
    asked by `WorldGen.BaseHeight`: a level court `Ground` (34.5 m) under the sea, steps down to a reef `ApronDepth` (40 m)
    down, a tongue of reef under the avenue, a moat dug to `MoatDepth` (54 m) round the reef that comes back up to the deep
    floor at the grounds' edge, the island (`Crags`, heights over the sea: the massif, its shoulders, the arms, a rock
    behind), the `Wards`: walled terraces stepping up from the court (`LowWard`, `MidWard`, `HighWard`), the rock cut down to
    each right to its edge and what is lower built up under its wall (a ward is level `Skirt` in from its edge; where a lower
    one runs on under a higher one's wall, up to `WardStep` from its face), a ledge beside the high ward for each queen's
    tail (`LedgeX`...) and a pool where her cascade comes down (`PoolX`..., 8 m deep: on some seeds it fell on rock). A diver
    gets to the gate and back on one breath; a mermaid easily.
  - *What stands where*: `Nereids/Model/PalacePlan.cs` (engine-free): the keep and the trident (`TridentZ`, `Cross`, `Tip`...),
    the queens (`QueenX`...), the wards' towers (`PalaceTower`), the walls in stretches (`PalaceWall`: only where the ground
    before a ward lies lower), the `Temples`, the guardians' bastions, the `Statues`, the sea gate and its bearers (`ColX`...),
    the avenue's flagstones; `Keeps` for what grows (plants, the sea garden), `Built` for climbing. Put nothing down within its
    `Grounds`: ask `NereidPalace.Near` (plots, rune stones, the storm, the map's rock colour and the insects do); `Pale(x, z)`
    is where the ground is the island's pale sand and white shell (`Terrain.GroundColor`; the cliffs pale limestone,
    `terrain.gdshader`'s `pale_isle`).
  - *The stone*: `NereidsFeature` (`nereids`) draws it in `Part`s (`PalaceMeshes.cs`: the gatehouse, gate, court, steps, towers,
    walls, temples, sea gate; `.Trident.cs`; the collision is their own faces, the gate, the court and the steps boxes), each
    with a clustered far stand-in from 320 m but the trident. `PalaceMeshes.Weather` is what the sea has done to it (greener
    on what faces up and the deeper it lies); `SeaLife/SeaMoss.cs` grows soft moss over it (`Growth` with `Soft`: clumps of
    downy domes, locks of weed with round ends, now and then a coral or an anemone; the sunken places have the ragged kind),
    over the triangles of whatever a part built, off the main thread after the start (`GrowMoss`; put in a part a frame, no
    shadows, none without a screen). A new part needs no growth of its own: `Add` it with a `Growth` (null: none).
  - *The nereids* are sculpted, not built of parts: `NereidSculpt.cs` is a field (pure arithmetic; body, fluke, head, hands and
    rock apart) for each `NereidPose` (`Lamp`, `Conch`, `Gate`, `Bearer`), `NereidCarving.cs` its skin (`Art/SurfaceNets.cs`),
    thinned to 46k triangles with three simpler versions inside (`Targets`; `Art/Quadrics.cs`: edges collapsed by quadric error, each
    point then drawn back onto the field), painted (veins, creases, scales, gilt, moss) and shared by all who sit so.
    `PalaceMeshes.Statues.cs` says who stands where (`Figures`) and what they hold (`Held`). It takes some 5 s of every core
    in the background at the first start, so the result is kept in `user://carved` by the build of the game; `Peopled` says
    when all of them stand (put up one a frame). With `PlainShapes` the finest version is left out, two for the avenue's.
    `--nereid-gallery[=lamp,conch,bearer,gate]` (`-view=front|face|back|side|hands`, `-version=0..3`) lines them up.
  - *The mood* (`Mood`; nothing of it in a headless game): within the grounds the water is clearer and bluer
    (`DayNight.Lagoon`, so the palace is seen across its grounds; elsewhere a diver's water stays murky), above it a thin
    pearly mist hangs round the island (`DayNight.Haze`). `PalaceShafts.cs` (`seashaft.gdshader`): shafts of daylight.
    `PalaceCascades.cs`: the queens' falling sheets (`cascade.gdshader`, UV.y is how long it has fallen), mist, spray and
    bubbles (`spray.gdshader`), their roar, and `hw_pour`, where the water's surface boils (`water.gdshader`). `PalaceMotes.cs`
    (`seamotes.gdshader`): specks round the camera, some aglow at night. `PalaceShoals.cs`: seven rings of fish round the towers,
    by the shared clock. Far voices sing in the water within `SongTo` of the gate. The windows, pearls, the trident's
    sea-glass and the lamps (`PalaceMeshes.Lamps`, the statues' pearls by `PearlOf`) are lit at night and whenever the camera
    is under water. All sounds are made in code (`Model/PalaceSounds.cs`: the knock and the chimes, `RenderFall`, `RenderSong`).
  - It names the region and writes it into the journal once somebody is in the court, on the paving or swimming over it (a
    place `hold:pearlspire`, then a `MapSign.Palace`, a trident; the map paves the court and the wards; a book that has
    `hold:tidecoil`, its old name, reads it as Pearlspire). Nothing is sent or saved. A diver floating at the door reaches the
    knocker.
  - Sketched in `tools/blender_sketch/nereids.py` (renders headless, on the game's own ground and plan: `--nereids
    --ground=FILE --plan=FILE`; views under the water and from the surface, `NEREID_NIGHT=1` by night; it execs `nagahold.py`
    for its helpers) and `nereidstatue.py` (the figures: `NereidSculpt.cs` mirrors it field for field).
  - `Tests/ModelTest -- --nereids` (`--seeds=a-b`) puts it down on 30 seeds and says what is wrong (the court, the wards, the
    keep and the temples level, the queens on their ledges, the walls on the ground, the towers neither floating nor buried,
    the sea gate's piers in the reef and room for a boat under it, the cascades clear of rock and into deep enough water, the
    trident clear of the rock, the island out of the sea, the moat); run it after touching the coast, the seabed, the storm or
    the palace. MCP `nereids` (`go`: surface, tower, avenue, steps, court, gate, ward: all but surface and tower dive the
    player in; `knock`; `check`, which waits till the statues stand; its triangles and how long building it took),
    `game_state.nereids`.
- **Seats** (`World/Seats.cs`, places from `Building/Model/Seating.cs`): every chair, stool, bench and picnic table
  someone puts in the world registers its places (`Seats.AddProp`, a lot's with `Seats.AddLot`; `Seats.RemoveOf` takes
  them away). One sitter per place, claimed by whoever sits (player, resident, a remote copy), so nobody sits on anyone.
  The rig sits at `Seat.RigAt(rig)` (the seat top less `CharacterRig.SitDrop`, which scales with the character) and
  `SitReach` (how far the seat runs in front of the hips) bends the legs, so they never go through the front edge. A
  new seat prop needs its places and its `Body` (collision, kept clear of the stand point) in `Seating`.
- **Beds and sleeping** (`Player/SleepFeature.cs`): a bed's places (`Seating.BedsInLot`, which `HomeNav` uses for the
  residents too) are seats with `Seat.Bed` (`At` the feet on the mattress, `Yaw` facing the foot, a `Twin` per side to
  get in from), so one sleeper per bed: residents claim theirs (`Resident.ClaimBed`) and wait up when a player lies in
  it. The player lies with the sit code (`PlayerCharacter.Lie`: the faint's tilt and lift, sent as the lean, so remote
  copies lie the same and claim the bed, `Seats.BedUnder`). T in bed or on a burning fire's log sleeps: the clock moves
  on (`CampfireFeature.RestHours`) once every present player sleeps (alone: at once), done by the authority (requests
  `sleep`, events `sleepers`, `sleep_dark`, `sleep_cancel`, `slept`, `sleep_no`); the fires slept by are stoked
  (`CampfireFeature.Stoke`). MCP: `sleep` (`bed: true` lies down in the nearest free bed first, `on: false` wakes),
  `sleep_state`, `seat_sit` with `bed`.
- **Dolphins** (`Ambient/Dolphin.cs`, `DolphinsFeature.cs`): pods in the sea off the coast, from the seed and the generated
  ground (`World/Sea.cs`, engine-free: `Sea.Pods`, a home `Near` to `Far` m off the coast, deep, and clear of the storm
  all round the water it roams; `Sea.Swims` is where one may swim). They are ambient animals (`AmbientFeature.Animals`,
  synced like the others): the first of a pod leads, the others keep its flanks (`Slot`) and leap when it leaps
  (`AnimalState.Leap`: an arc drawn from the state alone, so remote copies leap the same); someone in the water, on a
  low quay over it or in a rowboat gets a visit (`Dolphin.Visit`; they keep `HullGap` off a hull, `BoatsFeature.ByHull`). E pets one (from a boat too) (`DolphinsFeature`, requests `dolphin_pet`, event
  `dolphin_love`): it rears up happy (`AnimalState.Rear`), hearts rise (`Ambient/Hearts.cs`, shared with the dogs), then
  it leaps; the petter's journal gets the animal `dolphin` and the deed `dolphin_friend`. Nothing is saved. The water
  shader draws their submerged half as foam, as it does a swimmer. `Tests/ModelTest -- --dolphins` lays out the pods on
  30 seeds and says what is wrong with them. Sketched in `tools/blender_sketch/animals.py` (scene "Dolphin",
  `DOLPHIN_ONLY = True`); `--animal-gallery=dolphins` shows them at sea in their poses. MCP: `dolphin_list` (the pods,
  who visits, who is in reach), `dolphin_pet` (`go: true` teleports the player in beside one).
- **Hopping into animals** (`Hopping/`, B in front of one; `BecomeFeature` hands B over when an animal is the nearer
  focus, `FocusScore`): the player's spirit (`PlayerCharacter.Spirit`, a `HopBody`: a capsule moved by the animal's
  numbers, `Model/Critter.cs`, engine-free, one per kind) plays the animal while the body stands in `RigPose.Trance`
  where it was. Anything an animal kind is gets `IHoppable` (`Animals.Hop.cs`, `Dog.Hop.cs`, `Horse.Hop.cs`: `HopTo`
  places and animates it, `HopEnd` hands it back to its own life) and its feature an `IHopSource`. While hopping only the
  hop's keys work (`GameInput.Only`; `JustPressedAnyway` for the hop itself), only its actions show, nothing is in
  focus, and `PlayerCharacter.Here` / `IAvatar.Ground` are the animal (show ranges, the storm, the net's relevance):
  ask `Here`, not `GlobalPosition`, for where the player is looking from. Farm animals flee by `IAvatar.Fright` (the
  critter's; a dog's bark doubles it: deed `sheepdog`). Rooms are kept out (`DogsFeature.InRoom`); in the storm's `Lost`
  the spirit is thrown back. Nothing is saved (a load or new game snaps back); over the net the hopped animal goes in
  the hopper's `PlayerState` (`StateFlags.Hopping`, `Hop*` fields; `RemotePlayer.Hop` puppets it, `EntitySync` skips
  it). Deeds `hop`, `sheepdog`, `flutter`. Birds, butterflies and fish are not hoppable. MCP: `hop_list`, `hop` (`id` or
  `kind`, `teleport`), `hop_act` (`call`, `graze`, `rest`, `on`), `hop_back` (`now`), `game_state.hop`; then
  `input_hold` move_* walks it.
- **Carriages** (`Carriages/`): bought with coins from Axel, the cartwright, whose yard lies by the King's Road (E: `CarriageScreen.cs`), hitched to a
  horse of one's own (T by it), driven from the box; whoever likes gets in behind (E), and everybody in one may play the guitar on the way (G).
  - `Model/` is engine-free. `CarriageKinds.cs`: the three kinds (gig, wagon, landau: price, seats, wheels, `Cruise` / `Fast`) and the paints; a new
    kind is an entry there and a case in `CarriageMeshes`. `Towing.cs`: how the wheels go after the horse. `CarriageBook.cs`: who owns which (by a
    `Bag.Key`, `Each` 3, `Most` 100: the number goes over the net in a byte with `NetCar` 100, and is used again). `CarriageYard.cs`: the yard from the seed
    and the ground; the world plan, plants, plots and brooks keep off it.
  - *Who sits where*: whoever drives is the horse's rider (`p.Riding` the `Horse`, whose `Harness` is the carriage) and only sits on the box
    (`OnBox`), so reins, wading, auto-run and the net are the horse's. Whoever rides along has `p.Riding` the `Carriage`, and goes over the net as on the
    train (`StateFlags.OnTrain`, car `NetCar` + its number, the seat): ask `RemotePlayer.OnTrain`, `InCarriage`, `Rides`, never the bare flag. The owner drives,
    others while the owner sits in it (`MayDrive`).
  - The authority keeps the book, saved with the world (requests `carriage_do`: buy, bring, sell, hitch, unhitch; events `carriage_did` to who asked,
    `carriages` with all of it). Coins leave the purse when asked for and come back if refused. **Where a hitched one is nobody sends**: every game draws it after
    its own copy of the horse (`Carriage.Step`, in `_Process` once all have moved; `Pull` in the game that drives, where it bumps into things and other carriages).
  - A horse farther off walks up to be hitched and backs in; one that finds no way is put there. A teleport has the carriage behind the horse at once.
    Whatever carries the player off (train, cable car, storm, chasm, teleport) calls `CarriagesFeature.GetOut` first.
  - Looks: `CarriageMeshes.cs`, `.Four.cs`, `CartwrightMeshes.cs` (the workshop; its `Solid` boxes are what one bumps into). Sketched in
    `tools/blender_sketch/carriage.py` and `cartwright.py` (headless). Deeds `cartwright`, `carriage`, `carriage_ride`, `carriage_song`.
    `Tests/ModelTest -- --carriages` (`--seeds=a-b`) puts the yard down and drives every kind; run it after touching the roads by Hearthwick or the towing.
    AI players get in after whom they follow (`AgentJobs.Follow.cs`). MCP `carriage_list`, `carriage_buy` (`kind`, `paint`, `go`), `carriage_hitch` (`number`, `horse`,
    `off`), `carriage_board` (`number`, `drive`, `seat`), `carriage_leave`, `carriage_keep` (`do`: bring, sell), `carriage_open`, `game_state.carriages`.
- **Records** (`Records/`): people who keep a record anybody may take. The first is Osric in Hearthwick, with horse races on Argent, the steed he lends, against the clock: one to every other town (over at the
  ring there) and the Tour of the Towns (through a ring in every town and back to him). Getting off for whatever reason ends it (`RecordsFeature` sees that `p.Riding` is no longer the steed), so train, storm and teleport need no rule of their own.
  - `Model/` is engine-free. `RecordKinds.cs`: what can be taken (`Of(hf)`: a race a town, `to_<town id>`, from the seed, shortest first, then the tour, `towns`; each with its coins and rules; a record of another sort is an entry there, a `RecordRun` of its own and a keeper with a place). `RecordBook.cs`: names, best times, how often (people go by their `Bag.Key`) and
    what a try was (`RecordResult`; `RecordKind.Coins`: for finishing, more for one's own best, more for the record; a time no horse can ride is refused). `TownRide.cs`: the clock, the rings passed, the way back (none when `OneWay`; `RunPhase.Back`: after a race to a town one keeps Argent for a while to ride home on). `RecordSpot.cs` and
    `TownRings.cs`: where he and the rings stand, from the seed and the ground; the world plan, plants, plots and the town wall's route keep off his place.
  - The authority keeps the book, saved with the world (request `record_do`; events `record_did` to who asked, `records` with all of it, `record_news`: docs/multiplayer.md). The time is the racer's own game's, its physics steps added up.
  - *The steed* (`Horse.Steed`, id `steed:<net id>`) is nobody's: made for the ride (`SteedOf`), let go after it (`LetGo`), in no save, never owned, hitched, whistled for or fed. Whoever goes over all horses, or adds something one does to a horse,
    minds `Steed`. It canters at 12 m/s and gallops at 18: ask `h.Canter` / `h.Gallop`, never the constants. E asks twice before it ends a ride (`MayGetOff`). Argent in the pavilion is only a stand-in.
  - *The prize horse* (`Horses/HorsesFeature.Prize.cs`): whoever has every one of `RecordKinds.Of` in the book is given Oriel (`Award`, by the authority; event `horse_prize`, before the names to a newcomer), one to a person. It is a horse in the list
    and the save like any own one, but `Horse.PrizeOf` (a `Bag.Key`) is the only one it carries: ask `HorsesFeature.Mine(h)` / `Carries(h)`, never `h.Owned` alone, for whether this player may ride, name, whistle for or hitch it. Golden, in crimson with a
    garland (`AnimalMeshes.Noble.cs`, `HorseLook.Prize`), 11 and 16 m/s. Sketched in `tools/blender_sketch/prizelook.py`.
  - `RecordsFeature.Place.cs` is his place (tent, board, desk), `RingNode.cs` the rings with their light (`Shaders/record_light.gdshader`; only in the game of whoever rides), `RecordScreen.cs` his page, `RecordPanel.cs` the clock on screen,
    `AnimalMeshes.Noble.cs` Argent's tack. Sounds in code (`Model/RecordSounds.cs`). Deeds `record_try`, `record_race`, `record_tour`, `record_held`, `prize_horse`. Sketched in `tools/blender_sketch/steedlook.py` and `recordlook.py` (headless); `--gait-gallery=ridden#99@18` shows Argent, `ridden#98@16` Oriel.
  - `Tests/ModelTest -- --records` (`--seeds=a-b`, `--live=save.json`) puts him and the rings down and says what is wrong; run it after touching the towns, the plazas or what stands in Hearthwick. MCP `record_list`, `record_start` (`kind`: an id or a town, `go`),
    `record_leave`, `record_view` (tests: `go` keeper / board / tent / ring / finish, `kind`, `ring`, `back`, `open`, `enter`, `me`: as one's own time, `clear`, `clock`), `game_state.records`. Agents walk to `records` and `ring_<town>`.
- **The archery range** (`Archery/`): a clearing in the woods some 250 m outside Hearthwick, with a path to it from a signpost at the road. One buys a bow (90 coins, nine arrows with it) from Robyn at the
  booth there and shoots rounds of nine arrows, three each at 12, 20 and 30 m, against Corwin and Aldith. **What a hit is worth is coins, never points** (the user's word): gold 5, red 4, blue 3, black 2, white 1, and a
  purse on top for whoever hits the most; keep "points" out of every text.
  - `Model/` is engine-free. `ArcheryKinds.cs`: prices, the rounds (wind, sway, how good the two are, the purse, `After` which other one) and the `Target`. `ArrowFlight.cs`: the draw, the sway while one holds it (steadiest from 1.1 to 3.2 s), how an arrow
    flies and is pushed by the wind. `ArcheryMatch.cs`: a round and the two others' arrows. `ArcheryBook.cs`: best rounds (people go by their `Bag.Key`) and how often. `ArcherySpot.cs`: where it lies (`Get`, `Known`, `Near`, `Trodden`), from the seed and
    the ground, in a wood, off everything else; the world plan, plants, plots, the ground's paint, the map's region and the town wall's route go by it. Arrows that hit come back, those that miss are gone; after `FullADay` of a kind a trade day it pays half.
  - The authority keeps the book, saved with the world (requests `archery_do`, `archery_shot`; events `archery_did` to who asked, `archery` with all of it, `archery_news`, `archery_shot`: docs/multiplayer.md). Each shoots a round of their own; the others see
    the bow from the pose (`RigPose.Bow`, `BowDraw`; `CharacterRig.Bow.cs`, `ArcherGear.cs`) and the same arrow fly.
  - `ArcheryRound.cs` is a round being shot (the camera over the right shoulder, which steps aside as the bow is drawn without moving what one aims at; `GameInput.Only` is empty meanwhile), `ArcheryPanel.cs` what one sees of it, `ArcheryScreen.cs` Robyn's
    page (both made once and told what changed; their dots and targets are pictures, `ArcheryDots.cs`, never circles), `Archer.cs` Robyn and the two regulars, who practise whenever nobody shoots, `ArcheryArrows.cs` every arrow (they stick for `Stay`), `ArcheryFeature.Place.cs` what stands there. Sounds in code (`Model/ArcherySounds.cs`). Deeds `archery_bow`, `archery_round`,
    `archery_gold`, `archery_won`, `archery_master`. Sketched in `tools/blender_sketch/archerylook.py` (headless); `--character-gallery=poses:bow` (`bow_draw`, `bow_dress`).
  - `Tests/ModelTest -- --archery` (`--seeds=a-b`, `--live=save.json`) puts it down and says what is wrong; run it after touching the woods, roads, fields, plots or what keeps off them. MCP `archery_list`, `archery_buy` (`item`, `go`), `archery_start` (`kind`, `go`),
    `archery_shoot` (`right`, `up`, `hold`), `archery_leave`, `archery_view` (tests: `go` booth / line / targets / board / lanes / sign / path, `open`, `kind`, `enter`, `won`, `clear`, `gather`), `game_state.archery`. Agents walk to `archery`.
- **The gliding contest** (`Soaring/`): on the highest summit, beside the cable car's station, Falka keeps a platform out over the drop and challenges whoever comes by to fly the farthest. Both leap off with a racing wing,
  she first; whoever comes down the farthest from the platform's edge has won. Every 100 m is a coin, the winner takes a purse on top; coins, never points.
  - `Model/` is engine-free. `SoarKinds.cs`: the three flights (purse, how wide the columns are and how far they wander, `Share`: how well she flies; `After`: which one has to be won first). `SoarAir.cs`: the columns of rising air (`Updraft`), in bands along
    the way, from the seed, the trade day and the flight; each lifts one once (`SoarLift`). `SoarRival.cs`: her flight, flown through that air before she leaps (some fifty flights, off the main thread, the one nearest her `Share` of the farthest there is). `SoarBook.cs`: the farthest
    flights (people go by their `Bag.Key`) and how often. `SoarSpot.cs`: where the platform stands (`Get`, `Known`, `Near`), from the seed and the ground, clear of the cable car's station and the cairn; `Place` mirrors what stands on it (`Hand`). Plants, plots, the
    world plan and the map's region go by it. It moves nothing else.
  - The wing is the paraglider's own with a flatter and faster polar (`Glider.RaceSpeed`, `RaceSink`; `Flight.Racing`), lifted by `PlayerCharacter.Updraft`; `LaunchGlider` opens it, `GlideTo` steers it for the MCP. `ParagliderFeature.Fly` draws one for somebody who is no player.
  - The authority keeps the book, saved with the world (request `soar_do`; events `soar_did` to who asked, `soar` with all of it, `soar_news`: docs/multiplayer.md). Falka, her flight and the columns are each game's own: nothing of them is sent. After `FullADay` of a kind a trade day it pays half.
  - `SoarRun.cs` is a flight (count, run, air, down), `Falka.cs` she (a `Stander` that flies), `UpdraftNode.cs` and `Shaders/updraft.gdshader` the columns, `SoarPanel.cs` and `SoarScreen.cs` what one sees of it (made once, told what changed), `SoaringFeature.Place.cs` the platform. T (`Rise`) brings one back up after a
    flight, for `RiseFor` seconds near where one landed; never an agent. Whatever carries the player off in the air ends it. Sounds in code (`Model/SoarSounds.cs`). Deeds `soar_flight`, `soar_air`, `soar_won`, `soar_eagle`. Sketched in `tools/blender_sketch/glidelook.py` (headless).
  - `Tests/ModelTest -- --soaring` (`--seeds=a-b`) puts the platform down, flies an ordinary pilot against her and says what is wrong; run it after touching the mountains, the cable car, the glider's polar or the flights. MCP `soar_list`, `soar_start` (`kind`, `go`), `soar_fly` (`column`, or `bearing` with `seconds`; `fast`),
    `soar_leave`, `soar_view` (tests: `go` falka / platform / board / lip / summit / back, `open`, `kind`, `enter`, `won`, `clear`, `up`), `game_state.soaring`. Agents walk to `soaring`.
- **The sled run** (`Sledding/`): *The Long Slide*, a kilometre of packed snow in the mountains between banks, bends, wooden ramps and a wall of snow to fly over, down to the snowy end of the valley, where Signe keeps it. She lends a sled and brings one up; all
  start together, with Ansgar and Liv, and see each other ride. A pair of flags one goes between is a coin and a push, who is down first takes a purse, the second half of it; coins, never points. All three races are open to everybody.
  - `Model/` is engine-free. `SledRun.cs`: the way, its levels and what it does to the ground (`Lay`, last of all in `WorldGen.Generate`, after the brooks, round everything the seed laid out, so nothing moves for it; `Current`, null where none fits; `Off` builds a world without).
    Along it one goes by s (metres from the gate) and d (to the right): `At`, `Dir`, `Find`, `LevelAt`, `RampAt`. Ask `SledRun.Blocks(p, margin)` before putting something down in the north (plots, plants, the world plan, finds do) and `SledRun.Slips(x, z)` for who walks: nobody gets up it on foot
    (the player, horses, `Cliffs.Explore`, `CoarseMap` and `RockRoute` go by it). What was laid out on the mountains before it and has lost its ledge is taken away (`Cliffs.Dug`: the goats; `Harvest.Wild.cs`: edelweiss).
    `Sled.cs`: how a sled goes (`Step`), the same for everybody. `SledKinds.cs`: the races (`All`), the day's flags, what it pays (half after `FullADay` of a kind a trade day). `SledRival.cs`: Ansgar's and Liv's rides, worked out before the start and then played. `SledMeets.cs`: the races under way
    (waiting, going up, racing, over), one on the run at a time, six people at most.
  - The authority has the races and the book of best times, which is saved with the world (request `sled_do`; events `sled_did` to who asked, `sled_race`, `sled` with all of the book, `sled_news`: docs/multiplayer.md). Each game rides its own sled and takes its own time; the two others' rides follow from the seed, the day and
    the race. The others see a sled under whoever is in `RigPose.Sled` (`SledFlat`: lying down), so nothing else is sent.
  - `SledRace.cs` is one's own ride (`PlayerCharacter.Carried`, the camera), `SleddingFeature.Ride.cs` the flags, everybody's sleds and the sounds, `.Place.cs` what stands there, `.Snow.cs` the grooves and clods that make it look ridden (a sled cuts fresh ones: `Footprints.Runners`), `SledFolk.cs` the three, `SledPanel.cs` and `SledScreen.cs`
    what one sees of it (made once, told what changed). The packed snow's colour is `Terrain.GroundColor`'s (`SledRun.Packed`). Sounds in code (`Model/SledSounds.cs`). Deeds `sled_ride`, `sled_won`, `sled_flags`, `sled_together`, `sled_icicle`. Sketched in `tools/blender_sketch/sledlook.py` (headless); `--character-gallery=poses:sled+sled_hill+sled_flat+sled_dress`.
  - `Tests/ModelTest -- --sledding` (`--seeds=a-b`) lays the run out on 30 seeds, rides every race down it and says what is wrong; run it, `--trade`, `--springs` and `--layout-hash` after touching the mountains, the brooks or the run. MCP `sled_list`, `sled_start` (`kind`, `how`: careful / brisk / daring, `now`, `go`, `by_hand`), `sled_ride` (`how`,
    `wait`), `sled_leave`, `sled_view` (tests: `go` signe / shed / fire / board / finish / start / half / ramp / leap / along with `at`, `open`, `kind`, `enter`, `clear`), `game_state.sledding`. Agents walk to `sledding`.
- **Rowboats** (`Boats/`): one moored on each kind of water from the seed and the generated ground
  (`Model/Moorings.cs`, engine-free: the lake dock, the port's pier, a river or lake by each town, one across the lake,
  the coast every 260 m; each on deep enough water by a walkable bank, off roads, lots and sites, out of the storm), a
  post and a rope where there is no jetty. `Model/Rowing.cs` is the hull's numbers and the stroke (`Step`, `Stroke`,
  the oars' sweep and dip); `Boat.cs` a floating body on the creatures' layer that runs aground in the shallows (`Floats`),
  the rower on the thwart facing the stern (`RigPose.Row`; the hands reach the handles by the guitar's IK,
  `CharacterRig.ReachArm`, and each oar runs from the hand through its lock). E gets in, Space or E with nothing in
  focus gets out onto a landing in reach (`BoatsFeature.Landing`) or into the water. The rivers flow from their springs
  in the north to the sea (`Rowing.Current`, `Stream`, down each river's polyline): a boat being rowed or adrift is
  carried along, so rowing (`Cruise`, faster than a walk on still water) upstream is a walk and downstream a little more
  than a run; one whose rower rests on the oars or has a line out glides to a stop and stays, and so does an empty one. T lets it drift (`Drifting`: down a river with
  the stream, on still water slowly round about), G plays the guitar adrift (`GuitarFeature.Problem` allows a
  boat), and from a boat lying still one fishes (`FishingFeature.WhileRiding`, `Going`). Rowed into the storm the rower
  is thrown overboard (`Storm.Fall` → `BoatsFeature.Lost`) and the boat goes back to its mooring (`SendHome`, request
  `boat_home` to the authority). Where boats are is saved; in multiplayer a rower goes over the net as a rider does
  (`StateFlags.OnHorse` with the boat's id, `boatN`, for the horse's; `RemotePlayer.Ride` puppets that boat) and the
  unridden ones are `EntityKind.Boat` records. The hulls' floors lie under the waterline, so the water shader cuts the
  water away inside the four boats nearest the camera (`hw_boat0..3`, `water.gdshader`'s `HULL` table: keep it in step
  with the hull's shape). Deeds `rowboat`, `boat_fish`, `boat_song`. Sketched in `tools/blender_sketch/rowboat.py`.
  `Tests/ModelTest -- --boats` lays out the moorings on 30 seeds, checks the rivers' current and the speeds, and says what is wrong. MCP: `boat_list`,
  `boat_board` (`teleport`), `boat_row` (`forward`, `steer`, `fast`, `seconds`; `drift`), `boat_leave` (`water`),
  `boat_home`, `game_state.boats`.
- **Dogs** (`Ambient/DogsFeature.cs`, `Dog.cs`) never go indoors: `DogsFeature.NoDogs` says where that is (a room of
  a lot: `LotNode.LevelAt`; the windmill: `WorldDecor.InWindmill`), and `Indoors` whether a player is there, which is
  when their dog waits at the door. A new place one can walk into belongs in both. Whose dog it is goes by the
  player's name. Dogs are physics bodies on no layer (nothing bumps into them) that collide with the world, buildings
  and props. A person standing still with two or more dogs has them sit in an arc round them (`DogsFeature.Commands.cs`:
  `Spread`, `Dog.arc`); a dog told to stay (`Dog.Staying`, `FlagStay`, saved) keeps its place; a dog let go (`Dog.freed`,
  saved under `released`) is wild again but keeps its given name and roams where it was let go.
- **Pets** (`Pets/`, L or the pause menu): the page of the player's own animals that come when called (tame dogs, own
  horses; farm animals are not pets). The page knows no animal: each kind's feature yields its `Pet`s (`IPetSource`:
  `DogsFeature.Pets.cs`, `HorsesFeature.Pets.cs`) with a status, a stand-in for the portrait (`PetPortraits`: its own
  little world, rendered once) and buttons that are the animal's own requests, so nothing new is sent or saved. The map
  draws every feature's `IMapMarks` (the paws) and rings one with `MapFeature.Show(id)`. A new kind of pet is one more
  `IPetSource`. A pet's name is renamed through its own request (`Pet.Rename`): dogs `dog_name`, horses `horse_name`
  (`HorsesFeature.Names.cs`: any own horse, by the authority, sent to every game and a newcomer, saved with its look).
  MCP: `pets_list`, `pets_open`, `pet_do`, `horse_name`.
- **Horses** ford every river and keep out of deeper water (`Horses/Model/Wading.cs`, engine-free: `Wading.Limit`, in a
  river's channel as deep as it was dug, `Wading.Dug`, and a little more; in the lake, the sea and the ponds up to the
  chest), slowing to a walk the deeper it is, with rings round their legs (`Horse.Splash`, through `WaterFx`). The
  ridden one turns back only `Wading.Spare` deeper than a way is planned. `Tests/ModelTest -- --ford` checks on 30
  seeds that every river is forded all along; run it after touching the rivers' depth or the coast.
  They find their way when whistled for (`Horses/HorseWay.cs`): the agents' `CoarseMap` for the long way (round water
  too deep to wade, through a river or over a bridge: a road crosses a river only on one), then a stretch at a time on
  a half-metre grid probed with the physics for a horse-sized body, worked out a few ms a frame (`GridRoute.Search`).
  What they bump into is marked and planned round; with no way at all they stop as near as they get. Their collision
  box turns with them.
- **Running by oneself** (`Player/AutoRunFeature.cs`, feature `auto_run`; action `auto_run`, the key left of the 1): keeps the player or the
  ridden horse going, and on a road along it. Each player's own, nothing of it is sent or saved. The way is worked out engine-free:
  `World/Bridges.cs` (where the roads cross the rivers; the decks are straight, so the way goes over the deck, not along the road's middle),
  `Player/Model/RoadNet.cs` (the roads as lines with their `Join`s, and what stands on them to go round, `Round`: the plazas' wells, the
  statue; anything new put down on a road or in the middle of a plaza belongs there), `RoadRoute.cs` (the way laid out ahead a point a metre;
  `Target` to head for, `Pace` for the turns, `Next` / `Choice` / `Take` a fork: straight on of itself) and `AutoPace.cs` (the horse's reins).
  `PlayerCharacter` asks `Auto` for its keys and `Horse` for its reins, so all else (doors, wading, collisions) is as when one presses forward;
  nobody climbs a ladder or a cliff by it. `Tests/ModelTest -- --autorun` (`--seed=N`, `--seeds=a-b`) runs every road of a seed both ways with every turn, a
  runner and a horse, and says what is wrong; run it after touching roads, bridges, plazas or the horse's turning. MCP `input_tap` `auto_run`
  (then `move_left` / `move_right` at a fork, `sprint`), `game_state.auto_run`.
- **How everybody goes** (walking and running; the measure is that a foot on the ground stands still on it): the feet are put
  down first, from the speed, and the legs are bent to reach them. The engine-free part says where: `Characters/Model/Stride.cs`
  (people: a walk with one foot always down, from 1.6 m/s a run with both off it), `Ambient/Model/Gait.cs` (every four-legged animal:
  walk, trot, canter, gallop sliding into each other, all from V = speed / sqrt(g * leg), so a puppy trots where a cow walks;
  `LegChain` folds a leg of several bones by one number), `Horses/Model/HorseFrame.cs` (the horse's bones, its reins too:
  `LayReins`, to the rider's hands) and `Ambient/Model/BeastFrame.cs` (the others': a `BeastPlan` per kind says where its joints
  are). `Horse.Motion.cs`, `BeastRig.cs` (cow, sheep, pig, goat, bear, dog) and `CharacterRig` place them every frame, on the slope they are
  on, less often far away; all of it follows from place and speed, so nothing is sent or saved. What bends is one skin:
  `MeshBuilder.Skin` says which bones each point goes along with, `Art/BoneMesh.cs` sends the bones straight to the renderer (no
  `Skeleton3D`); the horse's skin is a field of its muscles (`AnimalMeshes.HorseSkin.cs`, meshed by `Art/SurfaceNets.cs`, as the nereids' marble is: `--gait` and `--nereid-gallery` after touching that), the
  others' legs are `AnimalMeshes.Limbs.cs`. A long skirt goes with the legs (`Characters/Model/SkirtDrape.cs`: four panels on
  hinges, pushed out by knees and heels; `Stride`'s `held` keeps the heels lower in one; an outfit has it by its `BuildSkirt`).
  A jump has its moments (off one leg, tucked, reaching for the ground, giving in the knees). Hand the rig how fast one
  really gets on, never how fast one wants to: what is up against a wall stands (`Horse.Speed`, `HopBody.Speed`).
  `Tests/ModelTest -- --gait` prints, for people and every animal, gait, step, how far a foot slips or goes under the ground, the worst snap
  from one speed to the next and what pokes through a skirt; the default run checks them. See it move: `--gait-gallery=horse@14,person@5.6,dog@0>3>8`
  (treadmills, planks a metre apart; the file's head has the rest: poses, looks, views, bends) and `tools/gait_film.sh OUT "WHO@SPEED"
  [SECS] [flags]` (an mp4 and a strip of frames). Sketched in `tools/blender_sketch/horserun.py` and `beastgait.py`.
- **Campfires** (`Campfire/`): K lights one in front of the player (`CampfireFeature.Problem` says where not). A fire is
  only where it is, whose and when it was lit on the shared clock (`Model/Campfires.cs`, engine-free): whether it
  burns, glows or lies as ash, how big the flames are, follows from the clock, so only the list is sent (event `fires`,
  whole, by the authority on every change and to a newcomer; requests `fire_make`, `fire_toggle`, `fire_rest`) and
  saved. Its two logs are seats (`camp_log` in `Seating`); T on one rests (`fire_rest`: the clock moves on, the fire is
  stoked; `Player/SleepFeature.cs`, the same sleep as in a bed, agreed on by every player). Tame dogs sit round their person's fire (`DogsFeature.ThinkTame` asks `RestingBy` / `PetSpot`). The flames
  are wobbled by `Shaders/flame.gdshader` (UV.x a tongue's phase, UV.y how far up it). Sketched in
  `tools/blender_sketch/campfire.py`. MCP: `fire_list`, `fire_make`, `fire_toggle`, `fire_rest` (`sit: true`).
  On a log of a burning fire G (the emote key) plays the guitar (`GuitarFeature`; `PlayerCharacter.Strumming`, the rig's
  `RigPose.Guitar`, which is all the others get): made in code as every sound here is (`Model/GuitarSong.cs`:
  a score and Karplus-Strong strings, a body, a reverb; rendered once off the main thread into a looping
  `AudioStreamWav`, played from each guitar as a 3D sound). The guitar sits at `CharacterRig.GuitarAt` in the hips'
  frame and the hands reach it by a small IK (`CharacterRig.Guitar.cs`). Sketched in `tools/blender_sketch/guitar.py`.
  MCP: `guitar_play` (`sit`, `on`, `hold` tries another place on the lap), `game_state.guitar`.
- **Snowmen** (`Snowmen/`): in the snowy north N starts a snowball and the player pushes it along (`RigHold.Push`); it
  grows over open snow (`Model/Snowballs.cs`, engine-free: `Rolled`, `MaxR`, `MaxCarry`, stacks of `MaxHigh`, `Fits`,
  `Pack` / `Unpack`) and presses a track that fills in again (`Footprints.Track`). E picks up a small one
  (`RigHold.Carry`, `PlayerCharacter.Burden` slows, `HandsFull` keeps the interact key on the piles:
  `IInteractable.WhileHandsFull`), puts it on top of another pile or sets it down; N by a stack decorates it from a
  seed (`SnowmanMeshes.Decor`, sketched in `tools/blender_sketch/snowman.py`). The piles are the authority's list (requests
  `snow_roll`, `snow_push`, `snow_take`, `snow_put`, `snow_stack`, `snow_hold`, `snow_decor`; event `snowmen`), saved
  with the world; a held ball is in the list with its holder's net id, every game draws it at the holder and grows it
  by how far they go, so nothing is sent while one rolls. Deeds `big_snowball`, `snowman`. MCP: `snowman_list`,
  `snowball_roll` (`seconds`, `radius`, `keep`), `snowball_carry`, `snowball_put` (`on`), `snowman_decorate`,
  `game_state.snowmen`.
- **Fish** (`Fishing/Model/`, engine-free) are never sent or saved: which fish swims in which cell of water is a
  function of the seed and the period of the day (`FishSchool.Make`), and where it is now of the shared clock
  (`SwimFish.At`), so every game sees the same ones. A fish under water would read as foam in `water.gdshader` (it looks
  at the depth behind the surface), so they are drawn as soft shapes just over the waves (`fish_shadow.gdshader`), like
  the ripples. Water that is not the heightfield's (the duck pond) is a `FishSchool.Pool`; ask `FishSchool.Surface` /
  `Depth` / `KindAt`, not `WaterAt`, when it is about fishing. Fishing is one key (E): `FishingFeature` is an
  interactable whose point is the cast spot, and with a line out a point under the player's nose so the key stays its
  own. R keeps the fish held up (`Keep`: into the bag, `kept` till the next period; the other games see it never went back). A new fish is one entry in `FishKinds.All`: its mesh and its drawing in the journal come from its numbers.
- **The journal** (`Journal/`, J) is the player's own, not the world's: a file next to the save (`*.journal.json`), read
  at start, written when the book changes, cleared by a real new game and kept as a guest. Write into it with
  `JournalFeature.Note` / `Deed(id)` (deeds: `Deeds.All`; `Deeds.Due` for those that follow from what the book holds,
  `JournalFeature.Poll` for those seen by looking at the world once a second). The trade's chapter (`JournalBook.Goods`: what
  one found to sell, by `Poll` from the bag; `JournalBook.Trader`: whom one met, `Count` the coins they paid, `Met` / `SoldTo`)
  has its drawings in `Doodles.Trade.cs`. Everything on its pages is drawn with a
  `Pencil` (`Scribble.cs`: wobbly strokes, hatching, its own single-stroke letters): what is drawn is counted in
  lead, and a limit on the lead is what scribbles a new entry in, so draw new page content through the pen, in the
  order it should appear.
- **How things are made to look made** (the art kit; the measure is the castles: carved detail, growth, wear, a silhouette of its
  own, never a bare box):
  - *Finishes* (`Art/Finish.cs`): a toon mesh says in each vertex's alpha what it is made of (wood, metal, cloth, fur, stone,
    straw...), and `Shaders/toon.gdshader` gives it its highlight, grain and share of the sky, all in one material and one draw
    call. The palette's colours know what they are of (their shades too); `using (b.Of(Finish.Cloth))` says it where a colour
    cannot, and must wherever the colours are mixed as one goes (mother-of-pearl): a shade that happens to be a palette colour's
    would show as a patch. What is as large as a hill (both castles: `HoldMeshes.Stone()`, `PalaceMeshes.Masonry()`) takes a coarser
    grain (`MeshBuilder.Grain`), or its repeats show as a grid; whoever paints a mesh over (`Recolour`) keeps each colour's
    alpha. Low and Lowest (`PlainSurfaces`) get the shader with
    `SURFACE_SIMPLE` defined (`Mat.Surface`): no grain, no faint highlights. `Shaders/shade.gdshaderinc` is the light all models share (toon, foliage, sealife, terrain): arithmetic only, no
    texture and nothing of the screen, so it costs little. `DayNight` sets its `hw_sky` and `hw_bounce`.
  - *Creases* (`Art/Occlusion.cs`) are shaded into the vertex colours as a mesh is made (`MeshBuilder.Shade`, `Ground`), so every
    level has them for free; light colours with nothing warm in them (snow, ice) are shaded blue (`Cold`). Boxes and rims are bevelled (`Bevel`; a `RoundBox` of one segment is a bevelled `Box`):
    0 for what nobody comes near, and a fixed one, never the level's, for a mesh one collides with.
    `Slab` is a box on a face, `Fan` a flat convex shape, `Split` sends triangles over to another material.
  - A mesh's surface is added with `PlainMeshes.AddSurface`, never `AddSurfaceFromArrays`: a Godot collection handed over in a
    call's last use may be freed by the collector while Godot reads it, only in an exported game (hold on to it: `GC.KeepAlive`).
  - *Never two faces in one plane* where they overlap, look the same way and differ in colour: the card cannot say which is in front,
    and they flicker as the camera moves. Give each a depth of its own, a few mm at least (a rail behind the posts it crosses, a floor's
    slabs over their bed, a panel's field before its frame); what repeats and overlaps goes by its number (`own` in `PalaceMeshes.Wall`).
    After adding or changing meshes run MCP `planes_check` there (`World/PlanesCheck.cs`; `radius`, `x`/`y`/`z`, `only`, `far`: the
    stand-ins): it lists the spots one can see, worst first. `--trace-faces=HoldMeshes,PropMeshes` (`Art/FaceTrace.cs`; slow, for a test
    run) adds the lines of code that drew them; with `--graphics=lowest` it sees that level's plain meshes. In a game without a window
    it needs `--build-unseen`, which makes the real meshes there, those of Emberhold's city and mine as well. Plants and what a
    shader moves (the water) it leaves out.
  - *Versions*: every mesh gets simpler versions of itself inside (`Art/PlainMeshes.cs`), whatever the level, so detail costs its
    triangles only from close by. What stands in its hundreds still stays at a few hundred triangles.
  - *Rich or plain*: fine work is built only where `Fittings.Rich` (`Rich`; `N(rich, plain)`), so not on Lowest (`PlainShapes`). What
    is plain there must still stand, be the same size and be bumped into the same: collision, footprints, seats' heights and light
    offsets never depend on it.
  - *Stock to build from*: `Art/Fittings.cs` (rivets, turned parts, arms, lanterns, ropes, valances), `Building/PropMeshes.Kit.cs`
    (carved flowers, panels, cushions, barrels, wheels, courses of stone, logs, blooms; `using static ...PropMeshes`),
    `BuildingMesher.Dress.cs` / `.Growth.cs` / `.Tiles.cs` / `.Small.cs` (field stones, windows, doors, climbing roses, tiles one
    by one, small roofs, icicles), `NatureMeshes.Leaves.cs` (trees of single leaves). A prop in the snow asks `InSnow` / `SnowC`.
  - *Where it is*: people `CharacterParts.Detail.cs`; animals `AnimalMeshes.Coat.cs` (fur, feathers, horns, hooves), `.Limbs.cs` (their legs), `.HorseSkin.cs` and `.Horse.cs` (its coat, mane and tack); the
    train `TrainMeshes.*.cs`, its bridges `RailBridgeMeshes.cs` (a viaduct where it is over 7 m high, else cast iron; the
    namespace is `Hearthwick.Trains`); the cable car's stations `CableCarMeshes.Station.cs`; what stands in the valley
    `DecorMeshes*.cs`, `WorldDecor.MillLook.cs`; fields `CropMeshes.cs`; the wild `WildMeshes.cs`; wagons `Vardo.cs`, stalls
    `GiftStall.cs`; the shack `ShackDress.cs`; stones `RuneCarving.cs`; the reef `SeaGardenMeshes.Reef.cs`; the sunken places
    `SeaRuinMeshes.Dress.cs` (to look at only: one bumps into `SeaRuinMeshes.cs`), overgrown by `SeaMoss`; the sea
    room's furniture `PropMeshes.SeaRoom.cs`, its roof's crest and pearls `BuildingMesher.Sea.cs`; igloos `BuildingMesher.IglooLook.cs`.
  - *The lawn* (`World/Lawn.cs`, `Shaders/lawn.gdshader`): short grass round the camera in the ground's own colour
    (`Terrain.GroundLook`), its density `GraphicsPreset.Lawn` (0 on Lowest), a row of its own on the graphics screen.
  - Sketches of this look are `tools/blender_sketch/*look.py` and `seafolk.py` (`blender -b --factory-startup --python <file> --
    OUT.png VIEW SAMPLES W H`; the views are in each file's head): `houselook`, `treelook`, `charlook`, `animallook`, `trainlook`,
    `cablelook`, `sealook`, `ruinlook`, `proplook`, `yardlook`, `decorlook`, `marketlook`, `shorelook`, `fieldlook`, `catchlook` (fish, the
    clam), `searoomlook`, `igloolook`, `cavelook` (dripstone). They run each other's heads (`marketlook` has all the helpers), and they, not the older sketches, are what the meshes
    look like now.
  - *Growth and weather* over the triangles of whatever was built (`Art/Crust.cs`): moss and coral (`SeaMoss`), snow and icicles (`HoldSnow`).
  - A prop or a part of a house that changes shape changes its picture in build mode too (`BuildPictures`: what each is framed on).
  - Look at it: `--prop-gallery[=ids]` (`--prop-gallery-color=n`, `--prop-gallery-snow`), `--nature-gallery[=prefixes]` (`crop_` lists the
    fields' plants), `--animal-gallery`, `--character-gallery`; then at `--graphics=lowest`, and `world_perf` (`creases_ms`,
    `versions_ms` are what making the meshes cost).
- **Colours** are authored in sRGB as vertex colours. The toon and terrain shaders convert them to linear, so keep
  that when writing a shader.
- **The minimap** (`UI/Minimap.cs`, O or the menu's settings: near, far, off, kept in `user://settings.cfg`): a round cut of the map's sheet
  under the plaque with the hour and the place, turned with the camera, with every `IMapMarks` mark (beyond its edge: on the rim with the distance),
  so a new kind of mark shows on both. A mark may face a way (`MapMark.Yaw`) and have a colour (`Tint`): the other
  players are `MapSign.Player` marks (`Net/NetFeature.Map.cs`), never merged with others standing by. It takes the sheet through `MapFeature.Glance`, which paints a new one off the
  main thread after `GroundChanged` and shows the old one till then. What is on it is painted once and from then on only moved,
  turned or hidden (`MinimapPiece`, kept in `Pool`s; the sheet is cut round and turned by `Shaders/minimap.gdshader`): to the
  renderer each circle and polygon painted this frame is a new mesh, and painting it all anew every frame took 1 to 2 ms. What
  else goes in the top right corner keeps under `MinimapView.Bottom`. MCP `game_state.minimap`.
  The map itself (`UI/MapFeature.cs`, the halls' plans `.Halls.cs`) is layers of the same pieces (`MapCanvas`): `Step` moves what moves (the train, you) and asks for the
  marks a few times a second; a layer is painted again only when what is on it changed (`Relaid`, `Another`, `Legend`; `Again(layer)`, never its `QueueRedraw`). The
  valley's page is painted ahead while the map is shut, a layer or two signs a frame (`Ahead`), on a `Board` that is always there and only made clear, so that opening it paints nothing; the signs are
  `MinimapMark`s of a `Pool`, as on the minimap. Never `QueueRedraw` it all every frame: that took 6 ms
  of the processor at 4K.
- **What the player can do** (`Core/PlayerActions.cs`, drawn by `UI/Hud*.cs`): every key's meaning here and now is a
  `PlayerAction` yielded by whoever owns it (`IActionSource`: a feature, the thing in focus, the thing ridden;
  `Player/PlayerMoves.cs` for walking, swimming, ladders, cliffs). The slot says where it shows: `Focus` / `Context` in the
  action bar at the bottom centre (greyed with `Blocked`, the reason), `Page` (`PlayerAction.Page`, with an icon and `News`,
  a count of new things) as a button in the dock at the bottom right and a tile in the menu, `Deed` (`PlayerAction.Deed`:
  anywhere, about nothing in particular) on the wheel (`UI/ActionWheel.cs`: Tab held, or tapped with one thing in reach) and in the menu,
  `Move` as keys at the bottom left for some seconds when the way one moves changes, `Global` only with F1, `Note` as
  words on the bar's ribbon. The interact key's own line is the focus's `InteractPrompt` ("Talk to Maple": the MCP and agents
  read it); give the thing an `InteractTitle` ("Maple", the ribbon) and an `InteractVerb` ("Talk"), and an action about it a
  `Short` and `About`, so the bar need not say the name on every key. The marker floats at its `MarkerPoint`, and Tab picks
  another of `GameWorld.InReach`. A new key gets an action there, never a line in the HUD. `Collect` runs every frame: keep
  a source cheap. MCP `game_state.actions` lists them.
- **Screens** are put together from one kit (`UI/UiTheme.cs`, `UI/UiKit.cs`: buttons with a look, cards, tiles, key caps, sections;
  `UI/Icons.cs`: every icon an svg drawing of a few strokes, a new one is one entry; `--ui-gallery` shows them all). What means the same looks
  the same: honey is chosen, green (`ButtonLook.Main`, one to a screen) the way on, red takes away, grey cannot be done now
  and says why. A screen makes no style boxes of its own. An icon button gets a name (`Called`) for `ui_click`.
  `ModeFrame` is the screen of a mode that looks down on the world (build, plots; a new one derives from it): the plaque
  with its way out, a page on the left filled through a `ModePage` (`Title`, `Section`, `Cards`, `Choices`, `Swatches`,
  `Field`, `Fact`, `Button`...), the action bar, `ShowQuick` buttons over a point of the world, the camera's keys;
  `CameraDirector.Aside` keeps what one works on in the middle of what the page leaves free. The menu (Esc,
  `UI/PauseMenu.cs`) is lists: `MenuTabs.All`, `GameSettings.All` (a setting is one entry, there and on the title screen;
  how pictures are drawn stays in `GraphicsOption.All`), `KeyHelp.Add` (keys that always mean the same; pages and deeds
  list themselves). It is all laid out for 1600 x 900 units and scaled to the window and the player's choice
  (`UI/UiScale.cs`, `--ui-scale=1.4`): the interface's units are not window pixels, so whoever injects a pointer goes
  through `UiScale.ToWindow`. Look at a change at `--resolution 1280x720`, at `--ui-scale=1.4` and with `--lang=nl`.
- **Nothing of the interface is drawn anew every frame** (`QueueRedraw` in `_Process`), nor all of it because one thing changed: every polyline, circle and polygon of a `_Draw` is a mesh of
  its own to the renderer, two buffers made and thrown away a frame. On the RTX 2060 that is a few ms; with a
  driver slowed down to 0.25 ms a buffer a slip of the journal (650 of them) came to 5.5 frames a second, as was seen on an AMD mini PC (never measured there). Paint a layer once (`MinimapPiece`), then move, turn, stretch, fade or hide it
  (the town's name: `Hud.Banner`), or let a shader show more and more of it (the journal's pencil: all strokes of a drawing are one mesh, `Pencil.Flush`,
  and `Shaders/pencil.gdshader` shows as much as the lead goes: `Inked`; a climber's or diver's breath: `UI/BreathRing.cs`, `breath.gdshader`). Godot
  draws a `Control` anew when it is turned or scaled, a `Node2D` (`MinimapPiece`) not: what turns is one of those. The same holds in the world: a mesh made every frame is
  two buffers too, so a led animal's rope is one mesh on bones (`HerdingFeature.NewRope`), a fishing line a ribbon its shader hangs (`fishing_line.gdshader`). What was hidden is painted anew when it is shown
  again, all of it: what comes and goes with every page is made clear instead (`MinimapView.On`), which the renderer skips. A page keeps its rows and tells them what changed
  (`ShopScreen.Row`), rather than put itself together anew at every press; a picture repeated on it (`CoinIcon`) is one texture, never circles. The lines of keys at the bottom left come in two a frame, a journal's slip
  has its strokes worked out in a `Task` (`Pencil.Take`, handed over by `Drawn.Hand`), the tour's rings are put up one a step. So do the dock (a button is made anew only when what it
  shows changes) and the minimap (a mark is asked for by what it looks like, `Pool.Next(key)`, and moved to its place in the row: one more mark leaves the others as they are). Lots that come near hand their meshes over one a frame (`LotNode.Fetch`, `gently`).
- **Languages** (docs/translation.md): the game speaks English and Dutch. Text is written in English and passed
  through `Loc` where it is shown (`Loc.T("...")`, templates `Loc.F("... {0}", x)`, `Loc.N("...")` to mark a text
  shown later through a variable); the Dutch is in `Scripts/Core/Lang/nl.<Part>.cs`. Ids, saves, network messages,
  MCP answers and what agents read stay English. After adding player-visible text, run `tools/lang_check.py`.
- **Keys while typing:** poll a one-shot key with `GameInput.JustPressed(action)`, never `Input.IsActionJustPressed`
  (Godot keeps that true for the frame even after `GameInput` lets go of the keys typed into a field). `GameInput.Typing`
  is true whenever an editable text field has the focus (or a panel sets it); held keys are let go while it is.
- **New systems** are features (`[GameFeature]`) and **new content** goes in registries. Don't grow GameWorld or Main
  for a feature.
- **No stalls in play** (`World/Hitches.cs`): a mesh made while one plays is built off the main thread (`Art/Baked.cs`, or a
  `Task` and `MeshBuilder.Prepare`, which shades the creases on that thread), only `ToMesh` and the nodes on it, a part a
  frame (`SeaRuinsFeature`, `SeaGardenFeature`, `SeaCreaturesFeature`); what a place needs is ready before one gets there.
  *Count what is handed to the card, not only the milliseconds*: a mesh surface is some four to eight buffers, and a slow driver takes its time over each. So a mesh goes over
  once, with its simpler versions in it (`MeshBuilder.PrepareAll` on the worker; else they follow, `PlainMeshes.Step`, a few a frame, never all at once while one plays); a mesh made on
  a worker is still handed over by the main thread, so make few a frame: `CharacterRig.MakeSome` for a person's parts, `MeshBuilder.MakeAhead` (made now, given by the next `ToMesh`) for the
  pieces of a thing, `HoldMeshes.CityPart` for a part of Emberhold's city.
  A string passed every frame where Godot wants a `StringName` (shader and instance parameters, input actions) goes
  through `Names.Of`: each conversion leaves a native object to finalise, and they made the collector stop the game
  for 20 ms every few seconds. So does what the engine answers with a Dictionary: a ray cast every frame goes through
  `Rays.Hit` (`World/Rays.cs`), or its answer is let go of at once (`using`). MCP `hitches` (`clear`, `threshold`,
  `worst`) lists the long frames since: what each phase took, how much of it on the CPU (little means waiting, often
  on another program), the features' ticks, the garbage, the pipelines compiled; `--hitches[=ms]` writes them to the
  log as well.
  Somebody's look changes with `CharacterRig.Dress` (baked off the main thread); a mesh may be made on a worker as a whole, as `BuildingMeshes.Prepare` does (not in a game
  without a window); a save in play writes its file there too (`SaveSystem.Save(w, later: true)`).
- **Little garbage** (what is thrown away stops the game when the collector comes for it): the lists meshes are made of are lent and given back.
  `MeshBuilder.Lent()` ... `Release()` for a builder whose meshes are made (never one somebody still holds); a `MeshClusters.Surface` holds
  borrowed arrays, *longer than what is in them*: go by `Verts` and `Indices`, never by `.Length` or `foreach`; `Free()` it, or `Kept()` for one that is
  held on to. `MeshClusters.Simplify` gives its surfaces back itself. What runs every frame makes no list, no LINQ and no closure (a lambda that reads a
  local of the method makes one each time the method runs, needed or not: put it in a method of its own); `PlayerActions.Collect` takes the list
  to fill; whether somebody is here is `SharedWorld.IsHere` / `KeepPresent`, not `Everyone.Any(...)`. `Main.CleanUp` collects everything once behind the loading
  screen, `Main.TidyUp` again beside the game (a few ms) once 750 MB have gathered. `hitches` `garbage` says who makes how much.
- **The card's memory** (`World/MeshMemory.cs`; MCP `graphics` `memory`: what the meshes take, by kind of node; `world_perf` `video_mb`): once the card is full, and another program
  on it is enough for that, the driver keeps part of the game's meshes in the computer's own memory *for as long as the game runs*, and 60 frames a second become 8 (`gpu_ms` 70 to 140,
  wherever one is). The game took 3 GB, half of it houses far away; it takes 1.5 to 1.8 now. So what is many megabytes and seen only from nearby is made when somebody comes and freed
  after. Look at `nvidia-smi` before starting a test game with a window beside one that somebody plays.
- **What nobody sees costs next to nothing** (`World/Sight.cs`): `Sight.Sees(at, radius, height)` says whether something is in
  the main camera's view (widened by 20 degrees, so it is ready before it comes into the picture) or throws its shadow into
  it, `Sight.Patience(..., speed)` how long it may go without a step before anybody could tell (till it has moved on by a
  pixel, a tenth of a second at most and out of sight); it is then stepped by all of the time it waited. People out of sight
  are not posed (`CharacterRig.Watched`): their time and their stride go on, so their footprints do, and come into sight they
  stand at once as they should by now. The player's own (`Always`), one in a viewport of its own and the poses whose hands are
  there for something (a rod, reins, oars, a guitar) always are: a new `RigPose` too, unless it is let into that list. Horses
  are worked out four times a second there, dogs and animals by their patience, villagers far from every player walk a few
  steps a second, butterflies and fireflies wait where they are. Only how it looks may wait: what another player's copy
  follows goes on every frame near them (`AmbientFeature.Tick`). In a game without a window nobody sees anything
  (`Sight.Blind`). Whatever is newly animated every frame should ask it.
  In a loop over hundreds ask the engine for nothing: an animal keeps its `Position` and `Visible` itself (so move and show it
  through those, never through the `Node3D`), and the cheap tests come first (`HopFeature.Nearest`).
- **Loading** (`UI/LoadingScreen.cs`, `GameWorld.GenerateSteps`, `Core/LoadStep.cs`): the world is built behind a loading
  screen a step a frame (each feature's `Init` is one; the layout, the heights and the terrain's data run off the main
  thread), with the world's node `Disabled` till it is `Ready`. So a frame passes between one feature's `Init` and the
  next: what an `Init` leaves for later goes through `world.AfterStart(...)` (after every feature and the UI), never
  `CallDeferred`. The bar goes by last start's times (`user://loading.cfg`).
  *A game is put into it* the same way (a new one, a saved one, the one joined): `Main.Behind` runs `GameWorld.NewGameParts` / `LoadParts`
  behind the loading screen, some 40 ms of it between two drawn frames, the tree paused and the world not drawn; without a window it
  all goes at once. A feature whose `Load` / `NewGame` takes longer than a frame writes `IGameFeature.Loading(data)` instead (null: a new game),
  which yields how far it is, and does its heavy work off the main thread meanwhile (`LotsFeature`: `LotNode.Begin`; `HorsesFeature.Bred`;
  `ProjectNode.Rising`). Between two parts the world is half there: messages from the net, MCP calls and saves wait (`GameWorld.Loading`,
  `Main.Busy`, `NetFeature.entering`), and what needs another feature loaded goes through `world.AfterLoad(...)`, never `CallDeferred`. The
  screen stays up till the first frames come evenly (`LoadingScreen.Settle`). A mesh with its simpler versions is handed to the card once when
  `MeshBuilder.PrepareAll` made them on the worker.
- **Multiplayer** (docs/multiplayer.md): the server (`Scripts/Net/Shared/`) never uses Godot types; `Server/` and
  `Tests/NetTest` compile it without the engine. The host's game is a normal client of it (loopback link), so never
  read server state from the game directly. A change to shared world state needs an event the net feature sends and a
  message it applies with `applying` set (no echo). Game port UDP 7777; tests use other ports (e.g. 7781).
  The living world (train, horses, farm animals, dogs, villagers) is simulated by one game, the authority
  (`Core/SharedWorld.cs`); in the others `SharedWorld.Follower` is set and their copies follow `Net/EntitySync.cs`.
  Anything new that moves on its own and matters to play goes the same way: skip its own logic when `Follower`, add an
  `EntityKind` record, and route what players do to it through `SharedWorld.Ask` / `On` (`Tell` for replies). Look for
  "near any player" (`SharedWorld.Nearest`), not `world.Player`.
  A dedicated host (`Net/DedicatedFeature.cs`, `--headless -- --dedicated --world=file`, `tools/server.sh`) is a host
  whose own player is hidden (`GameServer` `Player.Hidden`, `SharedWorld.LocalAbsent`): never let it show up to the
  others or count as a player. Servers answer games looking on the network (`Shared/LanDiscovery.cs`, the join panel).
- **Play streamed** (`Scripts/Stream/Play*.cs`, docs/streaming.md): a dedicated host with `--play-streamed` draws the game for one player at a time;
  the player's game shows pictures and sends keys (`PlayScreen`: no `GameWorld` there, so nothing it uses may need one). A server started with `tools/server.sh start --draw` has no world and only draws (`DrawServer.cs`). `Stream/Shared/` is
  engine-free (`PlayGateway` the server's seat, `PlayConnection` the player's line, `PlayProfile` the files, `PlayPace`, `VideoLib`), tested by
  `Tests/StreamTest`: run it after touching any of it. The game that draws (`PlayBody.Active`) is an ordinary guest: a feature that keeps something of the
  player's own in a file beside the save adds it to `PlayFiles.Names` and `OwnFiles`, or it stays behind at the server. Anything that quits, saves or goes to the
  title asks `PlayBody.Active` (`PlayBody.Leave`). It never puts its picture on a screen (`Unseen`). A text field is typed in at the player's side: a
  `LineEdit` works by itself, any other kind of editor has to be taught to `PlayBody.TellField`. `Native/video` is the video library (LGPL: its README and
  source go along with a release); after changing `hwvideo.c` run `tools/build_video_lib.sh` for all four platforms.
  *In one's own world* (`--my-world`; docs/streaming.md, One's own world): the world runs on the player's computer as a dedicated host of their save without a window (`OwnWorld.cs`,
  `OwnWorldFeature.Hosting`), started and ended by the screen (`Shared/WorldLink.cs`); the game that draws is a guest there (`PlayBody.InOwnWorld`), through `Shared/PlayTunnel.cs`, and the *owner* once it has shown the
  key (`OwnWorldFeature.Mine` in that game, `IsOwner(who)` in the world). So what belongs to whoever has the world (saving, opening it, the AI players) asks for the owner there, never for "this is the host", and whatever
  needs something of the player's computer (a browser, a file, Claude Code) is done by the world or the screen, not by the game that draws.
- **The chat** (`Net/ChatBox.cs`; Enter): the last lines fade on the world; open, it holds all said since joining and scrolls back
  (wheel, Page Up / Down, arrows; MCP `pointer` `wheel`), staying where one reads. Nothing said is cut: `Net/Shared/ChatText.cs`
  (engine-free) has the longest line (`Max`), a game sends more as several lines, the server ends what is still too long with "…".
  What a villager, resident, trader, keeper or gate answers this player is in it too, in a softer colour (`Speech.ToYou`; only in this game,
  nothing of it is sent); what folk mutter to themselves is not. The authority's lines do not say whom they answer: whoever lets the player speak to
  somebody calls `Conversation.Start(them)` (`Core/Features.cs`), and what they say in the next seconds counts as an answer.
- **Speech bubbles** (`UI/SpeechBubble.cs`): anybody who speaks in the world has a `SpeechBubble` node over their head and calls `Say(who, text)`,
  never a `Label3D`: the feature `speech` draws it as a card of the interface, so the letters are as sharp and as large near and far, beside each other
  and over the E marker. It stays up `SpeechBubble.ReadTime(text)` at least.
- **AI agents** (docs/agents.md, `Scripts/Agents/`): an agent's player is a headless game (`--agent`) that joins as a
  guest; the gateway (`Shared/AgentGateway.cs`, engine-free, in the game and `Server/`; `--agents[=8780]`, the pause
  menu's *Let AI agents join*, MCP `agents_open`) gives each MCP session that calls `join` a body of its own and passes
  its calls through. Agents move exactly as players do: `walk_to` (`Navigator.cs`: a coarse 4 m map of the world,
  `Model/CoarseMap.cs`, and a fine grid probed with the physics, `Model/GridRoute.cs`) holds the keys, and
  `PlayerCharacter.Teleport` refuses more than 4 m while a tool's code runs (`AgentMode.Guard`). `AgentMode.cs` is the
  fair-play policy: hidden tools, refused arguments, checks of how near the agent is, and the walked versions of tools
  that teleport (`AgentTools.Fair`). A new MCP tool belongs in one of those or in `reviewed` (unreviewed ones are
  logged at start). Something a player hears belongs in the agent's inbox (`Events.Spoke`, the toasts, the chat).
  The players' chat also goes along with every tool's answer (`AgentFeature.Attach`), and `walk_to` / `wait` stop
  waiting when a person (or another agent naming it: the gateway tells bodies their peers, `agent_peers`) speaks to it
  (`AgentFeature.Called`). **People always get an answer, at once** (the user's word): `Agents/Model/Hearing.cs` (engine-free) knows what the agent cannot have read yet (said while
  it was thinking, or while several calls of one go run) and what it read and passed over, which is brought up once more. So a tool that can take long waits through
  `AgentFeature.WaitFor` / `WalkTo` or asks `Called`, never by a line's number from when it began. Its notebook (`Agents/Model/Notebook.cs`, engine-free; `AgentFeature.Notes.cs`: tools `remember`, `recall`, `forget`, a file next to
  its journal) is what stays when its conversation starts afresh: the first page comes with `join`, what it wrote about somebody when they speak. Claude Code shows the model only `structuredContent` when a result has one, so anything added to an
  answer after it belongs in the structured object too (`McpToolResult.AddNote`), not only in a text block.
  *Four of them share a program* (`Core/Copies.cs`; docs/agents.md): each further game there is a load of `Hearthwick.dll` of its own, so statics need no care, but what the
  engine or the program has only one of does: ask `Copies.Root(tree)`, never `tree.Root`; name an action for the engine through `Names.Own` (or go by `GameInput`), put events in by `GameInput.Feed`; never
  quit the program for one of them. What is large, made once and never changed after may be shared (`World/Solids.cs`).
  *A game without a window has no meshes* (`PlainMeshes.Unseen`; the dedicated server too): every surface is one triangle as large as the real one, and no `Instancer` puts anything down. What one bumps into
  must never be read back from a mesh (`GetFaces`): make it from the `MeshBuilder`'s faces. `--build-unseen` makes the real ones, for `check` and `planes_check`.
- **The game's own AI players** (`Scripts/Agents/Crew/`, `CrewFeature.cs`; F3; docs/agents.md): whoever hosts has them, in one's own game on a page
  (`CrewScreen.cs`, portraits `CrewPortraits.cs`), on a dedicated server through `dist/agents/crew.json`. They stop with the game and go home while nobody plays.
  - `Crew/` is engine-free: `CrewText.cs` (the roster and all they are told: the system prompt `Life`), `CrewBook.cs` (`crew.json`), `ClaudeCode.cs` (finding Claude Code,
    who is signed in), `CrewMember.cs` (one player: a `claude -p` and its turns, tokens, breaks), `Crew.cs` (all of them, their gateway, `Here`, `Stop`). `CrewFeature` says whether anybody is there
    (`AnybodyThere`: people who did something lately), has them come in beside the player in one's own game (`Arrive`; `Player/PlayerCharacter.Company.cs` finds the spot: MCP `crew_state` `arrival`), hosts the game for them alone (`NetFeature.Host(open: false)`), and tells every game who they are (event `crew`, `CrewFeature.IsAi`).
  - The page knows them as an `ICrew` (`CrewDesk.cs`): `Crew` where they are run, `FarCrew` in a game that draws its player's own world, which is told how they stand and asks for what is
    done (`CrewFeature.Far.cs`). Whatever the page is to show or do more goes into `ICrew`, `CrewDesk.Write` and `FarCrew.Hear` / `Do`, or it is missing when streamed.
  - **The game never sees anything of a Claude sign-in**: it starts the player's own, unmodified Claude Code (`claude auth login` in the browser). No field for a key, a code or
    a token, no reading of its output, no Claude or Anthropic in the feature's name: those are Anthropic's rules (`ClaudeCode.cs`'s head).
  - *What they speak*: a player's own language, else the crew's, else the game's (`CrewBook.SpokenBy`); how long a line they say may be is the crew's (`SayMax`; `AgentGateway.SayMax` refuses what is longer).
    Both are a `CrewManner`; a change is said into the running conversation too (`CrewMember.Switch`).
  - A test never uses the real one: `HW_CLAUDE=<a fake>` (`Tests/AgentTest` is its own: `dotnet run -c Release -- --crew`, `FAKE_CLAUDE_DIR`); a real player costs tokens of whoever is signed in.
    MCP `crew_state`, `crew_open` (`select`, `dress`), `crew_set` (`name`, `come`, `whisper`, `language`, `say_max`, ...), `game_state.crew`.
  - `tools/agents.py start [n]` (`--names=Teasel:opus`, `--model`, `--for`, `--language=[Yarrow:]French`, `--say-max`), `stop`, `status`, `log -f`, `tokens` (what they used, by player, hour and tool) and `voice [--to=Teasel] "..."` (a voice only they
    hear) are the server's: they write and read its crew's folder.
- **Godot winding:** front faces are clockwise. `MeshBuilder.Tri` fixes the winding from the normals.

## Testing
- `tools/ci.sh` runs the build and `Tests/ModelTest`. `tools/ci.sh --render` adds a screenshot and
  `tools/mcp_smoke.py`, an MCP play session.
- `tools/export.sh [version]` exports the game and the launcher for Linux, Windows and macOS (ad-hoc signed with
  `rcodesign`, no Apple account: macOS 26 kills apps signed by Godot's built-in signer) into `dist/release/` with a `manifest.json` and the install scripts (`tools/install.sh`, `install.ps1`).
  `.github/workflows/release.yml` runs it on every push to main and publishes the result to the public
  `slimmii/hearthwick-releases`. The launcher (`Launcher/`, its own GDScript project) downloads the newest build and
  starts it; `godot-mono --path Launcher -- --releases=http://127.0.0.1:PORT` points it at a local copy of a release
  (`latest/download/manifest.json`, `download/<version>/<file>`), `--play` starts the game when ready. Godot needs `Hearthwick.sln` to export,
  so build the game with `dotnet build Hearthwick.csproj`, not a bare `dotnet build`.
- `tools/dev.sh start|stop` runs a test session with MCP on 8768 (the stream session, which someone may be playing, uses 8767: never drive that one for tests). Drive it with `tools/mcp_call.py <tool> '<json>'
  --out shot.png`, then Read the PNG. Kill sessions by PID (`dev.sh stop`), never with a `pkill -f` pattern: it can
  match your own shell.
- `tools/film.sh SHOTS.json OUTDIR [flags]` shoots footage in the game itself (`Scripts/World/FilmFeature.cs`, feature `film`,
  `--film=<file>`: its head says what a shots file holds; the MCP tools set a shot up): drawn frame by frame, so it runs smoothly
  at 1440p60 however slow the card, an mp4 a shot with the game's sound. `STRIP=1 EVERY=n FPS=8` gives strips of stills to try
  shots out. What flickers by the clock on the wall must go by `FilmFeature.Seconds`, or it races in a film. It writes an
  `override.cfg` in the checkout while it runs (gone after): never run it in a checkout somebody plays from.
- `tools/run.sh -- --new --save=memory --screenshot=<png> --screenshot-delay=5 --quit` takes a one-off screenshot.
  `--prop-gallery[=ids]` lays out every prop; `--character-gallery[=hair|hats|outfits|eyes|random:n|poses...]` lines up
  characters. `--disable=clouds,ambient,...` turns features off; `--plan-debug` prints decor the world plan dropped.
  `--nature-gallery[=ids]` lines up every wild plant with its triangle count (best with `--disable=vegetation,decor`).
  `--seat-gallery[=chair+stool+bench+...]` sits small, middling and big characters on every seat prop (`-view=deg`,
  `-size=0|1|2` for side close-ups): check it after touching seats or the sit pose.
  `--animal-gallery` stands a few of each farm animal, the mountain goats and the dogs in a row (`=dogs`: the dogs only, from close by). `--aurora[=0..1]` makes the northern lights play every
  night wherever you stand, `--snowfall[=0..1]` makes it snow there (the north starts around z = -450: try
  `--pos=-150,-640`, the snowy town Crowcross is at `--pos=75,-560`). `--storm[=0..1]` shows the storm of the world's
  end wherever you stand (its look only: the wind holds nobody back, and one faints only where the real one is), `--map-png=<file>` saves the map's sheet when it is painted. The world is drawn at the window's resolution up to the graphics level's budget of pixels and scaled up beyond (`World/RenderScale.cs`; `--render-scale=1` draws it at full size whatever the window). The graphics level (`World/Graphics.cs`: Auto, Lowest, Low, Medium, High; the graphics screen, `UI/GraphicsScreen.cs`, from the pause menu and the title screen, kept in `settings.cfg`, `--graphics=low` for one run) sets that budget, anti-aliasing, SSAO, glow, the sun's shadows, the water and how far small things are drawn (every visibility range ending within 500 m is brought in by `Reach`, a far stand-in's start with it); High is the game as it was, Auto is Low on integrated graphics or OpenGL, and Lowest on Intel's of 2012 to 2016 (`GraphicsFeature.OldIntel`). Lowest is for 30 frames a second on an Iris Pro 5200, where the triangles are what is slow and the card slows down to half when the laptop is hot. Each of these is a field of `GraphicsPreset` and a row of its own over the level (`World/GraphicsOptions.cs`: a new setting is one entry in `GraphicsOption.All`, its row under its `Group`, its key in the file and the MCP tool follow; choosing a level clears them), and nothing a level does may be without a row: never ask for `Level == Lowest`, ask for the field. What only Lowest has otherwise than High: `Mobile` (Godot's Mobile renderer, `World/Renderer.cs`: `user://renderer.cfg`, read at the start by `application/config/project_settings_override` and there only while Mobile is wanted; the first start on such graphics starts the game once more, with the same arguments), `PlainShapes` and `SimpleAfar` (`Art/PlainMeshes.cs`: fewer faces; simpler versions inside the meshes and nearer hand-overs), `HalfGrass`, `SmallShadows` off, `CoarseWaves`, no `DepthPrepass`, `MaxFps` 30, `Exclusive` full screen and `Pace` (`World/Pace.cs`: the resolution, and with `SimpleAfar` the simpler versions, down in steps while the card cannot keep up with the frame limit, 60 at most; `pace_step` in MCP `graphics`). Those that are baked into meshes, and the renderer, are only read when the game starts (`GraphicsOption.AtStart`): what is made asks `GraphicsFeature.Started` (without a screen always High's), never `Preset`, and the screen says "at the next start" (`Waiting`). A mesh one collides with by its faces sets `MeshBuilder.Coarse = 1`: physics never depends on a row. What the renderer at work cannot do (`GraphicsOption.Idle`: ambient occlusion and FSR on Mobile, FXAA, FSR and debanding on OpenGL, the prepass on either) is grey and says so. The water's *Simple* is `water.gdshader` with `WATER_SIMPLE` defined (`Terrain.DetailedWater`): it reads neither the screen nor the depth but the ground's heights, so anything new in that shader that reads `screen_tex` or `depth_tex` needs an `#ifdef`. `UI/FpsCounter.cs` shows the fps. MCP `graphics` (`level`; `option` and `value`; `waiting`, `no_effect`; `census` counts the triangles in range by kind of node). A lot is drawn from afar (`LotNode.FarFrom`, 180 m on High) as one simpler mesh of its walls, roofs, shut doors, sign and stakes (`Art/MeshClusters.cs`: vertex clustering on a 0.45 m grid, 0.55 with `SimpleAfar`, a finer one for what is small; off the main thread, not while building), the visibility parent of the node with all the rest; `--no-far-lots` leaves it out, `lot_get` gives `far_triangles`. `--faceted-characters` is a trial: characters and
  horses built chunky and faceted (`MeshBuilder.Sculpt`, `Coarse`, `Facet`).
- Wild trees and bushes have simpler versions from afar (`Vegetation.MakeKinds`). The far one lies inside the near one and
  is drawn from up close; past `FarTo` (480 m) a tree's distant one (`NatureMeshes.TreeDistant`, 25 to 42 triangles)
  takes over (260 m with `SimpleAfar`). Two that hand over at one distance must switch together, or there is a gap: no margins (`InstKind.EndMargin`,
  `BeginMargin` 0) and one box (`InstKind.Bounds`), and `FarTo` within `GraphicsFeature.ReachUpTo`, so a level brings both in alike.
  Single nodes have it simpler: the far one alone has a range (with a margin) and is the near one's `VisibilityParent`, so
  one of the two is always drawn (the terrain's chunks, `Terrain.Build`; the lots). `VisibilityParent` holds for all the
  nodes under one as well. Farther off still, at every level, the ground is drawn in blocks of 4 x 4 far chunks, one mesh each
  (`Terrain.Blocks.cs`): of the same vertices, so it looks the same, for a sixteenth of the draw calls. A block begins where
  the farthest of its chunks is a far one already, which hangs on the level's `Reach` in a way of its own: a node whose range
  the level is to leave alone says so with `GraphicsFeature.Keep`. What fills a hole in a near chunk (a cave's
  mouth) must be drawn farther than any near chunk is (`CavesFeature.MouthRange`).
- Plants are faceted (`Scripts/Art/Faceted.cs`: lumps, limbs, tiers, blades, petals), not smooth spheres. Sketch new
  shapes in Blender first: `tools/blender_sketch/vegetation.py` mirrors `NatureMeshes.cs` plant by plant and
  `animals.py` mirrors `Ambient/AnimalMeshes.cs` (but for the legs and the horse: `beastgait.py`, `horserun.py`; the dolphin in a scene of its own, "Dolphin", on sea-blue ground; the mountain goat in a scene of its own, "Goat", on white ground: set `GOAT_ONLY = True` before the exec to build only that) and `summit.py` the summit cairn of `World/WorldDecor.Summits.cs` and `cablecar.py` the cabin, towers and stations of `CableCar/CableCarMeshes.cs` and `tower.py` the round rooms of `BuildingMesher.Arcs.cs` and `igloo.py` the igloo of `BuildingMesher.Igloo.cs` (scene "Igloo", on white ground) and `house.py` the pudgy walls and roofs of `BuildingMesher.cs` / `BuildingMesher.Pudgy.cs` and `windmill.py` the walk-in windmill of `World/WorldDecor.Windmill.cs` and `ladder.py` the ladder prop and `school.py` / `practice.py` the classroom's and the doctor's practice's furniture of `Building/PropMeshes.School.cs` / `PropMeshes.Practice.cs` and `fishing.py` the rod, the float and the fish of `Fishing/FishMeshes.cs` and `campfire.py` the campfire of `Campfire/CampfireMeshes.cs` and `snowman.py` the snowball and the snowmen's decorations of
  `Snowmen/SnowmanMeshes.cs` (on white ground) and `paraglider.py` the glider of
  `Paragliding/GliderMeshes.cs` and `guitar.py` the guitar of `Campfire/GuitarMeshes.cs` and `rowboat.py` the rowboat, its oars and its mooring post of `Boats/BoatMeshes.cs` and `dwarfhold.py` the castle of `Dwarves/HoldMeshes*.cs` and `nereids.py` the palace of `Nereids/PalaceMeshes*.cs` and `footprints.py` the sole print of `World/Footprints.cs` (each
  builds its own scene; `faceted.py` is the shared shapes), then port them. What belongs to the snowy north is sketched
  on white ground in scenes of its own: "North" (`vegetation.py`), "HouseSnow" (`house.py`), "TowerSnow" (`tower.py`).
- Weather and sky: `--weather=rain` (any `SkyKind`) and `--rainbow[=0..1]` hold them for a run; MCP `weather` (`kind`, `auto` gives
  it back; `rainbow`; it lists the spells of today and tomorrow), `sky_debug` (`dome_file`, `wall_file`, `shader_file`:
  tries another version of the clouds', the wall's or the sky's shader while the game runs). A leap of the clock paints the sky anew at once.
- MCP extras for checking look and speed: `world_perf` (this window's GPU time, draw calls, triangles; other Godot
  instances share the GPU, so plain fps is noisy), `sky_debug` (`aurora`: 0..1 forces the northern lights, -1 gives them
  back to the night; it reports `aurora_tonight`), `snowfall` (`force`, and how snowy the camera's place is),
  `ambient_list`. Railway: `railway_info`, `train_board`
  (`{"station": "<name>"}` teleports there and boards), `train_skip`, `train_alight`. The train waits about 25 s of real
  time at each stop, so chain board / skip / alight in one `--script`. Driving (`Railway/RailwayFeature.Drive.cs`,
  `Train.Drive`: E at the locomotive's cab, `Train.Driven`, the follower's lever through `train_throttle`):
  `train_drive` (`on`, `teleport`, `throttle` + `seconds`, `stop`, `station`: drives there and stops at the platform;
  or `input_hold` move_forward / move_back). A driver goes over the net as a rider of car 0, stood in the cab.
  Pens and herding: `build_fence` (a rect makes a pen; an edge with `kind: gate`), `gate_set`, `animal_lead`
  (`fetch: true` brings the animal to the player; `release: true`), `herd_state`.
  Dogs: `dog_list` (nearest first; `tamed: true` only the tame ones; `waiting_outside`, `in_a_room`, and whether the
  player is indoors), `dog_tame` (`fetch: true` brings a wild dog to the player first; `name` renames it, and the tool skips
  the naming card a player gets), `dog_pet`, `dog_treat` (X: the player crouches, `RigPose.Offer`, the dog snaps up a
  biscuit and munches, `munching`, under a burst of hearts), `dog_stay` (V: `stay` true / false; `staying`), `dog_release`
  (back into the wild; the Pets page does both), `dog_name` (one's own dog: `name`, or `ask: true` opens the naming card).
  Residents: `resident_edit` (`name`, `set` appearance fields, `random`; `ui: true` opens the character creator on them,
  in build mode on their lot: `CreatorPanel.OpenFor`, the dressing room is `UI/CreatorStage.cs`).
  Ladders: `ladder_list` (every climbable ladder with its foot, top and yaw, and where the player is on one); to climb,
  teleport in front of the foot, `camera_set` the yaw to the ladder's and `input_hold` move_forward. In build mode,
  `build_tool` `Ladder` (or `build_prop` id `ladder`; `build_tool` picks any tool and what it holds, `build_pointer` clicks
  and drags with it in tiles, `Hand` chooses: `input_tap` rotate / delete then does what R and X do).
  Towers: `build_room` with `shape: round`; `build_opening` with `slot` (x, z = the tower's centre, from `lot_get`).
  Random buildings (`Building/Model/RandomBuilding.cs`, the Houses page's *Roll a random building*): `build_template` with
  `template: random` and a `seed` (the same seed on the same lot is the same building). `Tests/ModelTest` rolls hundreds
  on every lot size and walks them with `HomeNav`.
  Becoming someone (`Player/BecomeFeature.cs`, B in front of a villager or resident; anything `IBecomable` in the
  interactables): `become` (`name`, `teleport: true`) swaps bodies; the whoosh is `Player/BecomeFx.cs` (the rig's own
  `Whirl` / `Stretch`). Look at it in slow motion with `time_set` `time_scale` 0.3 and a fixed `camera_set` shot.
  Cable car: `cablecar_info` (stations, towers, the cabins, when one is due), `cablecar_ride` (`from`: valley or
  summit: onto the platform, rings for a cabin and gets in), `cablecar_skip` (to the end of the ride), `cablecar_alight`,
  `cablecar_drive` (`on` with `teleport` and `from`, `throttle` + `seconds`, `stop`, `to`: valley or summit).
  Seats: `seat_list` (places near the player, who sits where), `seat_sit` (`x`, `z`, `teleport: true`), `seat_stand`.
  Fishing: `fish_list` (the fish near the player: species, cm, where), `fish_cast` (`x`, `z` of a fish stands the player
  on the bank facing it; `quick: true` brings a fish at once, `auto: true` pulls and lets go by itself), `fish_pull` (the
  key: pull at the bite, let go while it is held up), `fish_keep` (R: into the bag; `fish_cast` with `auto` and `keep` does both). `game_state`'s `fishing.phase` goes cast, wait, nibble, bite,
  hooked, show, release. The duck pond (`x: -22, z: 53`) always has two goldfish; fish change with the hour (`time_set`).
  Journal: `journal_get` (`missing: true` lists what is not found yet), `journal_open` (`section` fish / animals / sea / trade / deeds,
  `page`; take the screenshot within a second to see the pencil writing), `journal_note` (writes a fish, an animal, a
  dog or a deed as if it had happened; `kind: everything` fills the book, `clear: true` empties it). The mountains write
  themselves in by looking (`JournalFeature.Poll`): a goat within a few metres, a cliff climbed, standing on a summit
  (a place `peak:<name>` each, like the towns; all of them is the deed `every_peak`).
  Climbing: `climb_state` (on the rock or not, breath, how steep the ground is, the peaks), `cliff_find` (the nearest
  place to start a climb; `go: true` stands the player there facing the rock: then `input_hold` move_forward climbs,
  move_left / move_right go along the rock, jump leaps, walk lets go). The mountains start around z = -925 (`--pos=0,-900`),
  the ranges on the valley's sides around |x| = 800 (`--pos=-770,150` on the default seed).
  `climb_state` lists the peaks (teleport onto one with `player_teleport`); `ambient_list` shows the nearest goats.
  Caves: `cave_list` (nearest first: the mouth, where to stand outside, the yaw facing in, the den, the bears; `full`
  lists the rooms), `cave_go` (`cave`: index or name; `where`: outside, mouth, den, room with `room`), `cave_state`
  (in which cave, how far in, the dark, the lantern, the nearest bear, the fall's phase, how high over a pit). Walking in:
  `cave_go` then `input_hold` move_forward. The chasm: `cave_list` gives its pillars (tops, gaps) and `cave_go` `where`
  chasm (the near ledge, facing across), pit (over it: one falls in) or beyond; a jump is `input_hold` move_forward for
  about 0.85 s with jump 0.2 s into it (held longer, they run off the far side of the pillar). `--animal-gallery=bears` shows the polar bears' poses.
  The world's end: `storm_state` (how thick the storm is here, the phase None / Falling / Out / Waking, the nearest
  town; `go: land` or `sea` stands the player where the storm begins, facing into it (`strength`: how thick there):
  then `input_hold` move_forward walks or swims in until it throws them down; `faint: true` throws them down on the
  spot; `force`: 0..1 shows the storm here, -1 gives it back). The fall and the waking take seconds: watch them with
  `time_set` `time_scale` 0.3 kept low the whole way. `Tests/ModelTest` checks that the storm stands all round the
  world and on nothing laid out, on every seed.
  `--character-gallery=poses:cliff` shows the climbing pose. `Tests/ModelTest -- --profile=x0,z0,x1,z1` prints the ground
  along a line.
  Multiplayer: two sessions (`DEV_NAME=host MCP_PORT=8771 ... --host=7781`, `DEV_NAME=guest MCP_PORT=8772`), then
  `net_join {"address": "127.0.0.1:7781"}` on the guest; `net_state`, `net_chat`, `net_leave`. A dedicated host:
  `tools/server.sh start --world=/tmp/w.json --port=7790 --mcp=8796` (stop it with `tools/server.sh stop`, which saves);
  the title's *Join a game* lists it (`ui_click` "Join a game", then the row's Join by its `path` from `ui_list`).
  AI agents: add `--agents=8781` to the host (or run one body alone: `--headless -- --agent --new --save=memory
  --mcp=8795`), then `tools/mcp_call.py --port 8781 --script steps.json` with `join` first (one session is one player).
  Agent tools: `look`, `places`, `walk_to`, `stop`, `face`, `climb`, `interact`, `say`, `inbox`, `emote`, `remember`, `recall`, `forget`, and the jobs `gather` (`items`, `count`,
  `sell_to`), `fish` (`count`, `species`, `x`, `z`, `boat`), `mine` (`count`, `level`, `up`), `follow_player` (`player`, `near`), `guide_player` (`to`, `player`), `climb_to` (`to`), `glide_to` (`to`, `bearing`), which go on after their tool has answered
  (`Agents/AgentJobs*.cs`; docs/agents.md, Jobs; the ways up and through the air are engine-free, `Agents/Model/RockRoute.cs`, `WingRoute.cs`: `Tests/ModelTest -- --wayup` after touching the mountains, climbing or gliding): any other tool that acts puts one down.
  `Tests/AgentTest` checks the gateway with fake bodies.
- **Display:** the desktop's X server is `:0` with GDM's Xauthority, and `tools/run.sh` sets both. The GPU is an
  RTX 2060 running Forward+.

## Playing over the LAN, and remotely
`tools/stream.sh start` streams to https://<LAN address>:8790/?token=… (`.stream-token`, gitignored). It binds to
the LAN address and uses a self-signed certificate made at each start.

For remote testing it is also published at https://fungeon.slimmii.be/?token=…: Cloudflare Access login -> Cloudflare
tunnel (`*.slimmii.be`) -> Traefik (`~/Git/traefik/dynamic/fungeon.yml`, outside this repository) -> the LAN address.
Keep both locks, the Access login and the token, and keep the MCP ports (8767, 8768) on loopback. Never use
172.23.0.1:8790 for this game: it is slopchemist's slot.
