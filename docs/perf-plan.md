# Performance plan

Measured on 2026-12-09 at commit `8c6486d`: RTX 2060, 1600x900, the dev build (`Optimize=true`), vsync off, hour 10
frozen, a new game on seed 1207. The goal is more speed with the picture and the play unchanged. Every task below is
written to be handed to one subagent as it stands.

## What the measurements say

| Where the time goes | Now | Cause |
|---|---|---|
| Frame at spawn | 12.6 ms (78 fps) | main thread: 8.1 ms scripts + 3.8 ms draw submission; the GPU needs only 6.4 ms |
| of which `LotNode._Process` | 6.3 ms | 56 lots, every door, every frame: `GetNodesInGroup("door_openers")` |
| Frame at spawn with that off | 7.0 ms (143 fps) | then GPU-bound (6.7 ms) with 2.1 ms scripts + 4.4 ms draw |
| Worst views (shore looking north, mountain foot looking south) | 14 to 15 ms | 12 to 13 M triangles, 2900 to 3500 draw calls, GPU 7.8 to 9.4 ms, draw 5.6 to 6.1 ms |
| Hitch | 15 to 20 ms every ~2.2 s | a gen1 GC with ~48,000 finalizable Godot wrappers each time (44 to 52 KB allocated per frame) |
| Dedicated server, nobody playing | 59% of a core (main thread 15.2 ms per 30 fps frame) | the same `LotNode` code: 11 ms of the 15.2 |
| Launch to playable | 17.4 s | world 13.3 s (terrain collision alone 3.6 s) + 4.1 s rebuilding 40 lots one by one |
| Creating or removing a plot | 3.5 s freeze | the whole terrain collision shape is rebuilt (`[terrain] collision updated in 3471 ms`) |

Triangles per frame at spawn are 9 M, half of them in the sun's four shadow cascades. By source (delta when hidden):
lots 3.0 M, `WorldDressing/Props` 1.7 M, villagers 1.2 M, decor 1.2 M, vegetation 1.2 M, clouds 0.5 M, terrain 0.5 M.
Halving the resolution only takes the GPU from 6.4 to 4.1 ms, so most GPU time is geometry, not pixels.

Managed time per frame after the lots, from a sampling profile: features' `Tick` 0.85 ms (ambient 0.29, villagers
0.25, decor 0.09), `CharacterRig._Process` ~0.55 ms (38 rigs), `Hud._Process` ~0.5 ms, `Horse` ~0.3 ms.

Allocations by source: `LotNode.NearCreature` 55%, `Hud._Process` 25% (`PlayerActions.Collect`, `GameInput.KeyName`),
features 6%, `Clouds.Place` 6%, `PlayerCharacter._PhysicsProcess` 3%, `CameraDirector` 2%, `DayNight.Apply` 1%. The
expensive kinds are `Godot.Collections.Array`, its enumerator and `StringName` made from a string literal: each one
is finalizable and registers a weak reference, which is what makes the collections slow.

Tried and dropped: a separate render thread (`rendering/driver/threads/thread_model=2`) gave no gain (7.02 against
7.04 ms: the main thread then waits inside the features' rendering calls) and logged an exception. Turning off SSAO
(0.45 ms), glow (0.3), MSAA (1.0), debanding (0.35) or fog (0.4) changes the picture, so they stay.

## Rules for every task

- Read `CLAUDE.md` first. In particular: features and registries, not `GameWorld` or `Main`; followers in
  multiplayer (`SharedWorld.Follower`); `WorldLayout.Inside` rather than `HalfSize` on z; texts through `Loc`.
- The picture and the play must not change. Where a task could change either, it says how to prove it did not.
- `tools/ci.sh` must pass, and `Tests/ModelTest -- --layout-hash` must print the same fingerprint as before.
- Each agent works in its own git worktree with its own session: `DEV_NAME=<task> MCP_PORT=877x tools/dev.sh start`
  (8771 to 8779). Never 8767 (the stream session) and never the running dedicated server (`dist/server.pid`). A
  fresh worktree needs `godot-mono --headless --path . --import` once, then
  `PATH=$HOME/.dotnet:$PATH dotnet build Hearthwick.csproj`.
- Several games running at once make fps and GPU time noisy. While working, trust counters that do not depend on
  the load: draw calls, primitives, KB allocated per frame, GC count, stopwatch time of the code changed. The final
  frame times are measured by one session alone, after the merge.
- Report: what changed, the before and after numbers from the bench, and anything left undone.

## Task 0: the measuring kit (first, alone; everything else uses it)

The instrumentation used for this plan is kept in `dist/perf/` (gitignored, on this machine only):
`perf-instrumentation.patch` (rough code against `8c6486d`), `exp.py` with `e_places.py`, `e_hide.py`,
`e_noprocess.py` (drivers), `speedscope_top.py` and `alloc/` (a `dotnet-trace` allocation analyser; the sources end
in `.txt` so the game project does not compile them).

Turn that into something that stays:

1. `world_perf` (`Scripts/World/WorldPerf.cs`) also reports: p50 / p95 / p99 / max frame time over `frames`; the
   phases of a frame (process: `SceneTree.ProcessFrame` to `RenderingServer.FramePreDraw`; draw: to `FramePostDraw`;
   rest; physics); time per feature `Tick` (a hook in `GameWorld._Process` that costs nothing when off); KB
   allocated per frame (`GC.GetTotalAllocatedBytes`), gen0 / gen1 / gen2 counts and the frames over 20 ms with their
   phases; node, visible geometry and light counts. Keep the temporary tools of the patch (`perf_set`,
   `perf_census`, `perf_tris`, `perf_hm`) only if they are tidy; `hide` should also reach `Terrain`.
2. `tools/perf_bench.py [--label x] [--port n]`: starts nothing itself, drives a running session through these
   views (teleport, `camera_set` yaw, hour 10 frozen, 300 frames each, vsync off) and writes
   `dist/perf/<label>/bench.json` plus a screenshot per view: spawn (2.5, 4.5, `WorldLayout.Spawn`; at (0, 0) the
   camera is pulled in against a prop) yaw 0 and 180; spawn at hour 23;
   Crowcross (75, -560); the north woods (-150, -640); the mountain foot (0, -900) yaw 0 and 180; the west range
   (-770, 150) yaw 90; the shore (0, 700) yaw 0. `--compare a b` prints the two side by side.
3. `tools/perf_bench.py --server`: starts a headless dedicated copy on its own port with a copy of
   `dist/server/world.json`, reads the main thread's CPU time from `/proc/<pid>/task/<pid>/stat` over 10 s and
   prints ms per frame. (`world_perf` is in `AgentMode.Unneeded`, so it is not there in a headless game.)
4. Startup: print one line with the stages of `Terrain.Build` (arrays, meshes, collision, water) and the total of
   the lots' rebuilds, next to the existing `[world] generated in` line.
5. Run the bench on the untouched game and keep it as `dist/perf/baseline/`.

Done when the baseline reproduces the table above within 10%.

## Wave 1: the main thread, the hitches, the start (parallel after task 0)

### Task 1: lots that sleep (`Scripts/Building/LotNode.cs`, `Scripts/World/WorldDecor.Windmill.cs`)

Worth 6.3 ms a frame in the game and 11 of the server's 15 ms. `LotNode._Process` (line 215) runs for all 56 lots:
per door it calls `NearCreature` (line 259), which asks the tree for the group again, and then writes the hinge's
`Transform` and every light's `Visible` whether or not anything changed. The windmill does the same (line 493).

- One list of door openers for the whole world, kept by those who join the group today (`RemotePlayer`, `Resident`,
  `Horse`, `Villager`: `AddToGroup("door_openers")`) or snapshotted once per frame; no per-lot group query.
- A lot does nothing in a frame unless an opener or the player is within its bounds plus a margin, a door or gate
  is still swinging, or night / a level's visibility flipped. Prefer one loop in `LotsFeature.Tick` with a cheap
  distance test over 56 `_Process` calls; lots with nothing to do have processing off.
- Write a transform or `Visible` only when its value changes.
- Headless (`DisplayServer.GetName() == "headless"`): check whether a door's angle matters to anything but the eye
  (collision, `HomeNav`); if not, skip doors there.

Keep: doors open for the player, remote players, villagers, residents and horses at the same distances; gates
swing; roofs come off when the player is inside; lamps follow the night.

Done when `LotNode` costs under 0.1 ms a frame at spawn, the server's main thread is under 5 ms a frame with nobody
playing, and a session shows a door opening for the player and for a villager (teleport, screenshots).

### Task 2: no garbage per frame (after task 1 is merged; it owns the files below)

Target: under 2 KB allocated per frame standing at spawn, no finalizable Godot object made per frame, and no frame
over 20 ms in a 60 s run with vsync on.

- `StringName`: every string literal handed to Godot in per-frame code makes one. Cache them as
  `static readonly StringName` (there are 59 `SetShaderParameter("...")`, 6 `SetInstanceShaderParameter`, 2
  `GlobalShaderParameterSet`; only the ones called per frame matter: `Clouds.Place` lines 98 and 107 to 111,
  `DayNight.Apply` / `PushSky`, `MapFeature.Tick`, `PlayerCharacter._PhysicsProcess`). `GameInput.JustPressed` and
  friends take a `string` action: keep one `StringName` per action in `GameInput`.
- `GameInput.KeyName` (line 87) asks `InputMap.ActionGetEvents` each call: cache per action, dropped when the
  bindings or the language change.
- `Hud._Process` (line 110) and `PlayerActions.Collect` / `Ask`: reuse lists, no LINQ, no `ToList`, build the
  signature without a `StringBuilder` per frame; `PageOpen` walks the children each frame.
- `Clouds.Place`: set an instance's `fade` and the material's colours only when they changed.
- `CameraDirector.Follow`: reuse the `PhysicsRayQueryParameters3D`.
- Then run the allocation analyser in `dist/perf/alloc/` again and take whatever is still over 2% of the rest.

Done when the bench shows it, and the HUD still updates the same frame a key's meaning changes (`game_state.actions`
against the screen in three situations: on foot, riding, by a fire).

### Task 3: rigs nobody sees (`Scripts/Characters/CharacterRig.cs`, `Villagers/`, `Horses/Horse.cs`)

About 0.9 ms. Rigs animate whenever `Animate` is set (villagers within 120 m, residents within 100 m), also behind
the camera and in a headless game. Skip the pose work when the rig is not on screen (keep the gait cycle and
`Stepped` going so footprints and remote copies stay right) and in headless games. Check `Villager.Step` and
`Horse._Process` / `_PhysicsProcess` for work that can wait while far from every player (`SharedWorld.Nearest`).

Done when the three together cost under 0.4 ms at spawn and `--character-gallery=poses` looks the same.

### Task 4: terrain collision in tiles (`Scripts/World/Terrain.cs`)

Worth 3.5 s at every start and turns a 3.5 s freeze on every plot edit into milliseconds. Measured with one
`HeightMapShape3D` on a body: 1025 x 1409 samples takes 3460 ms to build and again on every `MapData` write; 1025 x
1025 takes 72 ms, 513 x 513 19 ms, 129 x 129 1 ms. A map that is not square is built as a triangle mesh by the
physics engine; the world stopped being square when the mountains came. Rays cost the same either way (2.6 to 3.0
microseconds).

- `BuildCollision` (line 405): square tiles (129 x 129 samples gives 8 x 11) that share their border samples, each
  its own shape. Mind that the object initialiser `{ MapWidth, MapDepth, MapData }` builds the shape three times:
  measure, and set the data once.
- `Refresh` / `CommitCollision` (lines 71, 92): rebuild only the tiles a change touches.
- Keep: the uniform scale of 2 (heights halved), the NaN samples over the caves' mouths (`Caves.Marked`), layer and
  mask, and whatever reads `Terrain.Body` (grep; give it a way to recognise any tile).

Done when collision takes under 150 ms at start, `plot_create` and `plot_remove` return in under 200 ms, and a
session shows: an agent `walk_to` across several tile seams on foot and on a horse without a bump, a ray straight
down on a seam hits, a cave mouth is still open (`cave_go`, walk in), climbing still works (`cliff_find`).

### Task 5: a faster start (after tasks 1 and 4; `Building/LotsFeature.cs`, `LotNode.Rebuild`, feature inits)

From 17.4 s to under 9 s. Profile with stopwatches first, then:

- Lots: `LotsFeature.NewGame` / `Load` call `lot.Rebuild()` 40 times in a row (4.1 s, 30 to 190 ms each). Compute
  the meshes' data for all lots on worker threads and hand them to the engine on the main thread; check
  `BuildingMesher`, `MeshBuilder` and `PropMeshes` for shared state first. Same building, same seed, same result.
- About 1.4 s of `Terrain.Build` is outside its four stages (materials, `ProcTex`, the caves' layout): find it.
- Feature inits over 300 ms: vegetation 1.6 s (scatter 1.1 s), caves 1.5 s, villagers 1.0 s (36 characters built
  one by one), decor 0.8 s, clouds 0.4 s, dressing 0.3 s, railway 0.3 s. Parallelise the pure data, keep the order
  of every random draw.

Done when the world is identical (`--layout-hash`, and the bench screenshots match the baseline's) and the start is
under 9 s.

## Wave 2: triangles and draw calls (after wave 1; parallel)

Once task 1 is in, the frame is the larger of the GPU's time and scripts plus draw. These cut both. Each must show
before and after screenshots of the bench views and say what differs; nothing but things that move may differ.

### Task 6: `WorldDressing/Props` in pieces (`Scripts/World/WorldDressing.cs`, lines 19 to 32)

One mesh of 335,194 triangles and 6 surfaces for the whole world's dressing, with no range: it is always in view
and in every shadow cascade (1.7 M triangles a frame). Build it per grid cell (64 or 128 m) so the frustum and each
cascade take only their cells. That alone changes nothing visible. A `VisibilityRangeEnd` only where the same kind
of prop already has one elsewhere.

Done when hiding `WorldDressing` changes the frame's primitives by under 0.4 M at spawn.

### Task 7: buildings (`Scripts/Building/LotNode.cs`, `BuildingMesher*.cs`)

3.0 M triangles a frame at spawn, 7 M in the world: 987 instances, all casting shadows, none with a range; one
storey's walls are up to 103,628 triangles. In this order, measuring each:

1. What cannot be seen: with the roof on, a level's `Props` and `Floor`, the doors' leaves and the sign's
   `Label3D`s from far away. Give them a range beyond which they are under a pixel through a window, and find out
   whether interiors need to cast shadows while the roof is on.
2. Detail by distance for `Walls` and `Roof`: engine LODs (`ImporterMesh.GenerateLods`, or the `lods` argument of
   `ArrayMesh.AddSurfaceFromArrays`), made off the main thread so a rebuild gets no slower. Compare at 20, 60, 150
   and 400 m; vertex colours and the faceted look must hold. If the generated LODs smear colours, fall back to a
   plainer far mesh from the mesher behind a `VisibilityRangeBegin` (a new shape is sketched in Blender first).

Done when the lots' share at spawn is under 1.2 M triangles and the four distance shots match.

### Task 8: far terrain in big pieces (`Scripts/World/Terrain.cs`; after task 4)

1408 chunks, each a near and a far mesh; from a high or far viewpoint about 800 draw calls and 1.1 ms of draw time
are terrain. Past the distance where every chunk of a 4 x 4 block shows its far mesh, draw the block as one mesh of
the same vertices (Godot's `VisibilityParent` gives this without a seam). `Refresh` must redraw the block too.

Done when hiding `Terrain` changes draw calls by under 300 at the shore view and the picture is the same.

### Task 9: characters (`Scripts/Characters/`)

A head is about 20,000 triangles, a character about 38,000 in 13 to 15 separate meshes; 36 villagers are 1.2 M
triangles and about 480 draw calls a frame at spawn. LODs for the big parts (cached per mesh, so the start gets no
slower), no shadow casting for parts whose shadow is never seen (eyes, brows, mouths), and small parts hidden
beyond the distance where they are under a pixel.

Done when the villagers' share at spawn halves and `--character-gallery` close-ups are unchanged.

### Task 10: the cloud wall and a shadow audit (`Scripts/World/Clouds.Wall.cs`, shadow casters)

275 static banks of up to 9,028 triangles each are 275 instances; merge them into a handful of meshes by side of
the world. Then list every mesh kind that casts a shadow nobody can see and switch those off, with a shot each.

## Wave 3: the idle server (after task 1)

### Task 11: a dedicated host with nobody in it (`Scripts/Net/DedicatedFeature.cs`)

After task 1 measure what is left of its frame (about 4 ms at 30 fps, plus about 12% of a core in worker threads
that wake every frame). Skip what only the eye needs when headless, and with no player connected run the world at
a lower rate, as long as the clock, the train and the animals end up where they would have.

## For you to decide, not for an agent

Three shadow cascades instead of four would save about 400 draw calls and 0.7 ms of GPU time at spawn (measured
with two: 2.2 M triangles less). It is a visible setting, so it needs your eye on an A/B, not a counter.

## What to expect

Estimates, to be replaced by the bench: after wave 1 about 6.5 to 7 ms at spawn (GPU-bound), no periodic hitch, a
start under 9 s, plot edits without a freeze, the server under 20% of a core. After wave 2 about 5 ms at spawn and
9 to 10 ms in the worst views.
