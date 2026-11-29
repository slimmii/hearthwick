# Hearthwick

A cozy medieval village builder in Godot 4.7 (C#). Make a chunky, big-headed villager, roam a big open valley, ride
horses, chat with the neighbours, and build homes on the village's lots: draw rooms and get walls, doors, windows,
furniture and roofs, or start from a ready-made house and change anything.

Everything you see is generated in code (no imported models or textures): characters, horses, houses, furniture,
trees and the terrain are built from rounded shapes with a soft toon shader.

## Playing

| | |
|---|---|
| WASD / arrows | move (runs; Shift sprints, Ctrl walks) |
| Space | jump |
| E | interact: build at a lot's sign, ride a horse, talk |
| H | whistle for your horse |
| G | wave |
| C | change your look |
| Right-drag, Q / Z, wheel | camera |
| Esc | pause menu (camera mode, save, quit) |
| F1 | controls help |

**Riding:** W / S speed up and slow down, A / D steer, Shift gallops, Space jumps, E gets off.

**Build mode** (press E at a lot's sign):
- **Houses** places a ready-made building.
- **Rooms** drags out rooms: the walls, a front door, connecting doors and windows appear by themselves.
- **Erase**, **Door**, **Window** and **Remove** edit what you built.
- **Furniture** places props from the catalogue (R rotates).
- **Walls** and **Floors** paint styles and colours.
- **Furnish** fills a room to suit its type.
- **Roof** sets its shape, material and colour.
- **+ / -** (or PgUp / PgDn) switch floors. Upper floors go on top of rooms; stairs open the floor above.
- Ctrl+Z / Ctrl+Y undo and redo, and Esc leaves build mode.

The game autosaves every two minutes and when you leave build mode (`user://save.json`).

## Running

```bash
tools/run.sh                          # the game (finds the desktop display, also over SSH)
tools/run.sh -- --new --hour=19       # straight into a new game at sunset (flags: Scripts/Core/Main.cs)
tools/stream.sh start                 # remote play in a browser (below)
tools/dev.sh start                    # a local test session with the MCP server (port 8768)
tools/ci.sh [--render]                # build + tests [+ an in-game screenshot and MCP play session]
```

Needs Godot 4.7.2 mono (`godot-mono`) and the .NET 8 SDK (`~/.dotnet`).

## Playing over the local network (browser stream)

`tools/stream.sh start` runs the game on this machine's display and streams its window to a web page that takes your
mouse and keyboard: **https://192.168.129.18:8790/?token=…** (`tools/stream.sh url` prints it; it uses this
machine's LAN address). It is only on the LAN, not published anywhere.

- **Certificate:** the page is HTTPS with a self-signed certificate made at each start, because browsers only decode
  the video on secure pages. The first visit after a start shows a warning: choose Advanced > Proceed.
- **Using it:** click the picture to give it the keyboard; full screen also locks Escape for the game.
- **Other commands:** `stop`, `restart`, `status`, `log`.
- **Firewall:** if another device can't connect, allow the port with
  `sudo ufw allow from 192.168.128.0/23 to any port 8790 proto tcp`.
- **Encoder:** it needs an `ffmpeg` (`HW_FFMPEG`, else the PATH). Without a system ffmpeg it falls back to the
  ffmpeg binary already on this machine; `sudo apt install ffmpeg` makes it independent.

## Play-testing with Claude Code (MCP)

With `--mcp` (on by default in `stream.sh` and `dev.sh`), the game runs an MCP server on `127.0.0.1:8767`.
`.mcp.json` registers it as `hearthwick`, so Claude Code can look (`get_screenshot`), move (`input_hold`,
`player_teleport`), ride (`horse_mount`), build (`build_room`, `build_template`, `build_pointer` with the real
tools, …), change the time and click any UI button (`ui_list` / `ui_click`). `tools/mcp_call.py` calls the same
tools from a shell.

## Extending

The world is built from **features**: a class with `[GameFeature("id", order)]` that implements `IGameFeature`
(`Scripts/Core/Features.cs`). The world finds it by reflection and calls `Init`, `NewGame`, `Save` / `Load`, `Tick`
and `RegisterMcp`. A new system (fishing, farming, seasons, quests…) is one new file; `--disable=a,b` turns
features off. Features talk through `Events` and offer things to press E on through `IInteractable`.

Content lives in **registries**, so menus pick new entries up automatically:

| add | where |
|---|---|
| hair, eyes, mouths, hats, outfits, accessories | `Scripts/Characters/CharacterParts*.cs` (`.Hair`, `.Face`, `.Outfits`, `.Limbs`; head geometry in `CharacterGeo.cs`) |
| furniture / decorations | `Scripts/Building/Model/PropInfos.cs` (footprint, rules) + `Scripts/Building/PropMeshes.cs` (mesh) |
| room types and what furnishes them | `Scripts/Building/Model/RoomTypes.cs` |
| wall / floor / roof styles | `Styles` in `RoomTypes.cs`, patterns in `Scripts/Art/ProcTex.cs` |
| ready-made houses | `Scripts/Building/Model/Templates.cs` |
| lots, roads, river, lake, fields and set-piece sites | `Scripts/World/WorldLayout.cs` |
| village clutter, fences, crops, set pieces (windmill, barn, docks...) | `Scripts/World/WorldPlan*.cs` (where) + `WorldDecor.cs` (drawing) |
| plants and nature | `Scripts/World/Vegetation.cs`, meshes in `NatureMeshes.cs` |
| animals and flying critters | `Scripts/Ambient/` |
| MCP tools | a feature's `RegisterMcp`, or `Scripts/Mcp/CoreTools.cs` |

## Layout

| folder | |
|---|---|
| `Scripts/Core` | entry (`Main`), world, features, input, save |
| `Scripts/Art` | `MeshBuilder` (all geometry), materials, procedural textures, palette |
| `Scripts/World` | layout, terrain generation, terrain meshes and water, sky, clouds and day / night, vegetation, village dressing and decor |
| `Scripts/Ambient` | chickens, ducks, sheep, cows, butterflies, fireflies, bees, birds |
| `Scripts/Characters` | appearance data, the part registries, the rig and its procedural animation |
| `Scripts/Player` | player controller, camera |
| `Scripts/Building` | the lot model (engine-free, `Model/`), mesher, lots, build mode, props |
| `Scripts/Horses`, `Scripts/Villagers` | creatures |
| `Scripts/UI` | theme, HUD, title, creator, pause |
| `Scripts/Mcp`, `Scripts/Stream` | the MCP server and the browser stream |
| `Shaders` | toon, terrain, water, sky and clouds, foliage (wind sway), critters |
| `Tests/ModelTest` | engine-free tests (building model, furnisher, templates, world generation) |
| `tools` | run / stream / dev / ci scripts, MCP client and smoke test |
