// The railway (WorldLayout.Rail): the track round the loop (rails on sleepers on a gravel bed, merged into chunk meshes;
// the sleepers instanced), bridges where it crosses water or a dip (stone piers, iron girders, a walkable deck), a
// station at every town (a raised platform with a stone edge, the station house with its canopy and clock, name boards,
// benches, lamps), level crossings where roads cross it, and the train that runs round it.
//
// Riding: at a station, walk up to the train while it waits and press E to board (you sit in a carriage, the camera
// follows the train). It stops at every station; press E there to get off, or T to skip ahead to the next stop. At a
// platform with no train, E on the station house's timetable waits for it (the clock moves on and the train pulls in).
//
// Driving: E at the locomotive's cab while the train stands still puts the player in the cab, and the train goes as they
// drive it (RailwayFeature.Drive.cs, Train.Drive).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Trains
{
    [GameFeature("railway", 120)]
    public sealed partial class RailwayFeature : Node3D, IGameFeature, IMcpState
    {
        GameWorld world;
        Railway rail;
        Heightfield hf;
        public Train Train { get; private set; }
        StaticShapes shapes;
        readonly Instancer inst = new();
        readonly List<OmniLight3D> lamps = new();
        int seatRow, seatSide;
        public int CrossingCount { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            rail = WorldLayout.Rail;
            hf = w.HF;
            if (rail.Points.Count < 8 || hf.RailTop.Length == 0) { GD.Print("[railway] no railway in this world"); return; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            shapes = new StaticShapes(GetWorld3D()) { Batching = true };
            Track();
            Bridges();
            // (the station houses' meshes worked out on worker threads first)
            Mat.Warm();
            var houses = new MeshData[rail.Stations.Count];
            System.Threading.Tasks.Parallel.For(0, houses.Length, i =>
            {
                var (_, depth, seed, snow) = HouseOf(rail.Stations[i]);
                houses[i] = TrainMeshes.StationHouseData(depth, seed, snow);
            });
            for (int i = 0; i < houses.Length; i++) Station(rail.Stations[i], houses[i]);
            Crossings();
            shapes.EndBatch();
            int nodes = inst.Build(this, "rail_");
            Train = new Train();
            AddChild(Train);
            Train.Setup(hf);
            Train.Arrived += OnArrived;
            Train.Departed += OnDeparted;
            for (int i = 2; i < Train.Cars.Count; i++) w.Interactables.Add(new BoardPoint(this, Train.Cars[i]));
            // in a multiplayer game one game runs the train: the others ask it to skip or to come
            // (only when one plays alone: the clock is everyone's; refused, the one who asked is told)
            SharedWorld.On("train_skip", (who, _) => { if (!SkipToNextStop()) SharedWorld.Tell(who, "toast", NoSkipWhy); });
            SharedWorld.On("train_call", (who, id) =>
            {
                var st = rail.Stations.FirstOrDefault(x => x.Id == id);
                if (st != null && !CallTrain(st)) SharedWorld.Tell(who, "toast", NoSkipWhy);
            });
            // (train_board, for testing: the train waits at that station now)
            SharedWorld.On("train_hold", (_, id) =>
            {
                var st = rail.Stations.FirstOrDefault(x => x.Id == id);
                if (st != null && !Train.Driven && !(Train.State == TrainState.Dwelling && Train.AtStation == st)) Train.StopAtStation(st, Train.DwellTime);
            });
            InitDrive(w);
            w.Interactables.Add(new AlightPoint(this));
            foreach (var st in rail.Stations) w.Interactables.Add(new TimetablePoint(this, st));
            Train.StopAtStation(rail.Stations[0], 40);
            Train.Place(0, w);
            GD.Print($"[railway] {rail.Length:0} m of track, {rail.Stations.Count} stations, {hf.RailBridges.Count} bridges, {CrossingCount} level crossings, {nodes} multimeshes in {sw.ElapsedMilliseconds} ms");
        }

        public override void _ExitTree() { shapes?.Free(); Seats.RemoveOf(this); }

        Vector3 P(float s) { var p = rail.At(s); return new Vector3(p.X, hf.RailAt(s), p.Z); }
        Vector3 Side(float s) { var d = rail.DirAt(s).Right; return new Vector3(d.X, 0, d.Z); }
        Vector3 Fwd(float s) { var d = rail.DirAt(s); return new Vector3(d.X, 0, d.Z); }

        // ------------------------------------------------------------------ the track

        static readonly Color RailCol = Palette.Hex("#5a5c64"), RailTop = Palette.Hex("#a9abb2"), Gravel = Palette.Hex("#9d927f"), Sleeper = Palette.Hex("#6e5038");

        void Track()
        {
            var sleeper = new InstKind { Id = "sleeper", Mesh = SleeperMesh(), VisibleTo = 240f, Chunk = 64f, Shadow = false };
            const float chunk = 64f;
            int chunks = (int)MathF.Ceiling(rail.Length / chunk);
            // (each 64 m of track worked out on a worker thread, put in the world here in order)
            var made = new (MeshData Mesh, List<Transform3D> Sleepers)[chunks];
            System.Threading.Tasks.Parallel.For(0, chunks, k =>
            {
                var b = new MeshBuilder();
                float s0 = k * chunk, s1 = MathF.Min(rail.Length, (k + 1) * chunk);
                for (float s = s0; s < s1 - 0.01f; s += 2f)
                {
                    float sn = MathF.Min(s + 2f, s1);
                    var a = P(s); var c = P(sn);
                    var ra = Side(s); var rc = Side(sn);
                    // the rails: a dark web, a bright head
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var o0 = ra * (side * Railway.Gauge * 0.5f); var o1 = rc * (side * Railway.Gauge * 0.5f);
                        b.Beam(a + o0 + Vector3.Down * 0.07f, c + o1 + Vector3.Down * 0.07f, 0.06f, 0.08f, RailCol);
                        b.Beam(a + o0 + Vector3.Down * 0.015f, c + o1 + Vector3.Down * 0.015f, 0.08f, 0.03f, RailTop);
                    }
                    // the gravel bed (a low trapezoid; the ground under it is graded) except on bridges
                    bool bridge = hf.OnRailBridge(s) || hf.OnRailBridge(sn);
                    if (!bridge && WorldGen.StationAt(s, rail) == null)
                    {
                        float yt = -0.19f, yb = -0.6f, wt = 1.3f, wb = 2.25f;
                        var g = Gravel.Lerp(Gravel.Darkened(0.1f), ((int)(s * 0.37f) % 3) * 0.3f);
                        b.Quad(a + ra * -wt + Vector3.Up * yt, c + rc * -wt + Vector3.Up * yt, c + rc * wt + Vector3.Up * yt, a + ra * wt + Vector3.Up * yt, g, Vector3.Up);
                        foreach (float side in new[] { -1f, 1f })
                        {
                            var n = (ra * side + Vector3.Up * 0.9f).Normalized();
                            b.Quad(a + ra * (side * wt) + Vector3.Up * yt, c + rc * (side * wt) + Vector3.Up * yt, c + rc * (side * wb) + Vector3.Up * yb, a + ra * (side * wb) + Vector3.Up * yb, g.Darkened(0.06f), n);
                        }
                    }
                }
                var sleepers = new List<Transform3D>();
                for (float s = s0 + 0.3f; s < s1; s += 0.68f)
                {
                    var p = P(s); var f = Fwd(s);
                    sleepers.Add(new Transform3D(Basis.LookingAt(f, Vector3.Up), p + Vector3.Down * 0.155f));
                }
                made[k] = (b.IsEmpty ? null : b.ToData(), sleepers);
            });
            for (int k = 0; k < chunks; k++)
            {
                foreach (var t in made[k].Sleepers) inst.Add(sleeper, t);
                if (made[k].Mesh == null) continue;
                var mi = new MeshInstance3D { Mesh = made[k].Mesh.ToMesh(), Name = $"Track_{k}", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                mi.VisibilityRangeEnd = 520f; mi.VisibilityRangeEndMargin = 40f;
                AddChild(mi);
            }
        }

        static Mesh SleeperMesh()
        {
            var b = new MeshBuilder();
            b.Box(Vector3.Zero, new Vector3(1.95f, 0.12f, 0.24f), Sleeper);
            foreach (float sx in new[] { -1f, 1f })
                b.Box(new Vector3(sx * Railway.Gauge * 0.5f, 0.065f, 0), new Vector3(0.16f, 0.02f, 0.2f), Palette.Iron);
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ bridges

        void Bridges()
        {
            int idx = 0;
            foreach (var (from, to) in hf.RailBridges)
            {
                var b = new MeshBuilder();
                float span = to - from;
                if (span < 1f) continue;
                float maxDrop = 0;
                for (float s = from; s <= to; s += 2f)
                {
                    var p = P(s);
                    maxDrop = MathF.Max(maxDrop, p.Y - world.Terrain.HeightAt(p));
                }
                bool stone = maxDrop > 7f;
                var deckCol = stone ? Palette.Stone : Palette.WoodDark;
                for (float s = from; s < to - 0.01f; s += 2f)
                {
                    float sn = MathF.Min(s + 2f, to);
                    var a = P(s); var c = P(sn);
                    var ra = Side(s); var rc = Side(sn);
                    var mid = (a + c) * 0.5f;
                    var fwd = (c - a).Normalized();
                    var basis = Basis.LookingAt(fwd, Vector3.Up);
                    float seg = a.DistanceTo(c);
                    using (b.PushXf(new Transform3D(basis, mid)))
                    {
                        if (stone) { b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone"); }
                        else { b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks"); }
                        b.Box(new Vector3(0, -0.45f, 0), new Vector3(3.1f, 0.5f, seg + 0.02f), deckCol);
                        b.Use(Mat.Toon); b.UvScale = 1f;
                        // side girders (iron) or a stone parapet
                        foreach (float sx in new[] { -1f, 1f })
                        {
                            if (stone) b.Box(new Vector3(sx * 1.48f, 0.0f, 0), new Vector3(0.22f, 0.45f, seg + 0.02f), Palette.Stone.Lightened(0.06f));
                            else
                            {
                                b.Box(new Vector3(sx * 1.48f, -0.32f, 0), new Vector3(0.12f, 0.9f, seg + 0.02f), TrainMeshes.LocoDark);
                                b.Box(new Vector3(sx * 1.48f, 0.15f, 0), new Vector3(0.22f, 0.06f, seg + 0.02f), TrainMeshes.LocoDark.Lightened(0.08f));
                            }
                        }
                    }
                    // railings
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        var r0 = a + ra * (sx * 1.62f); var r1 = c + rc * (sx * 1.62f);
                        b.Cylinder(r0 + Vector3.Up * 0.05f, r0 + Vector3.Up * 1.0f, 0.04f, 0.04f, Palette.Iron, 6);
                        b.Beam(r0 + Vector3.Up * 0.98f, r1 + Vector3.Up * 0.98f, 0.06f, 0.06f, Palette.Iron);
                        b.Beam(r0 + Vector3.Up * 0.55f, r1 + Vector3.Up * 0.55f, 0.04f, 0.04f, Palette.Iron);
                        shapes.Box(new Transform3D(basis, (r0 + r1) * 0.5f + Vector3.Up * 0.55f), new Vector3(0.12f, 1.1f, seg));
                    }
                    shapes.Box(new Transform3D(basis, mid + Vector3.Down * 0.45f), new Vector3(3.1f, 0.5f, seg));
                }
                // piers down to the ground every ~10 m, abutments at the ends
                int piers = Math.Max(1, (int)MathF.Round(span / 10f));
                for (int i = 0; i <= piers; i++)
                {
                    float s = from + span * i / piers;
                    var p = P(s);
                    float ground = world.Terrain.HeightAt(p) - 1.2f;
                    float top = p.Y - 0.7f;
                    if (top - ground < 0.4f) continue;
                    bool end = i == 0 || i == piers;
                    var basis = Basis.LookingAt(Fwd(s), Vector3.Up);
                    using (b.PushXf(new Transform3D(basis, new Vector3(p.X, (top + ground) * 0.5f, p.Z))))
                    {
                        b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
                        float h = top - ground;
                        if (end) b.Box(Vector3.Zero, new Vector3(3.6f, h, 2.4f), Palette.Stone);
                        else
                        {
                            b.Box(new Vector3(0, -h * 0.25f, 0), new Vector3(3.2f, h * 0.5f, 1.9f), Palette.Stone.Darkened(0.04f));
                            b.Box(new Vector3(0, h * 0.25f, 0), new Vector3(2.8f, h * 0.5f, 1.5f), Palette.Stone);
                        }
                        b.Use(Mat.Toon); b.UvScale = 1f;
                    }
                }
                var mi = b.ToInstance($"RailBridge_{idx++}");
                mi.VisibilityRangeEnd = 900f;
                AddChild(mi);
            }
        }

        // ------------------------------------------------------------------ stations

        /// <summary>Where a station's house stands (behind the middle of the platform) and what StationHouse makes it of.</summary>
        (Vector3 At, float Depth, int Seed, bool Snow) HouseOf(StationSite st)
        {
            float platY = hf.RailAt(st.Along) + Heightfield.PlatformRise;
            float back = StationSite.EdgeOffset + StationSite.PlatformWidth;
            var mp = P(st.Along); var mr = Side(st.Along) * st.Side;
            float houseD = back + 0.6f;
            var houseAt = new Vector3(mp.X, platY - 0.06f, mp.Z) + mr * houseD;
            return (houseAt, houseD - StationSite.EdgeOffset - 0.75f, st.Town.Seed + 3, WorldLayout.Snowy(new P2(houseAt.X, houseAt.Z)));
        }

        void Station(StationSite st, MeshData houseMesh)
        {
            var b = new MeshBuilder();
            float half = StationSite.PlatformLength * 0.5f;
            float side = st.Side;
            float top = hf.RailAt(st.Along);
            float platY = top + Heightfield.PlatformRise;
            float back = StationSite.EdgeOffset + StationSite.PlatformWidth;
            // the platform: a stone edge wall with a white edge line, paving on top (walkable)
            for (float s = st.Along - half; s < st.Along + half - 0.01f; s += 2f)
            {
                var a = P(s); var c = P(s + 2f);
                var mid = (a + c) * 0.5f;
                var f = Fwd(s); var r = Side(s) * side;
                var basis = Basis.LookingAt(f, Vector3.Up);
                var center = new Vector3(mid.X, platY, mid.Z) + r * ((StationSite.EdgeOffset + back) * 0.5f);
                using (b.PushXf(new Transform3D(basis, new Vector3(mid.X, 0, mid.Z))))
                {
                    float x0 = side * StationSite.EdgeOffset, xb = side * back;
                    b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
                    b.Box(new Vector3(side * (StationSite.EdgeOffset + 0.18f), (top - 0.5f + platY) * 0.5f, 0), new Vector3(0.36f, platY - top + 0.5f, 2.02f), Palette.Stone);
                    b.Use(Mat.Pattern("cobble")); b.UvScale = ProcTex.Metres("cobble");
                    b.Box(new Vector3((x0 + xb) * 0.5f + side * 0.2f, platY - 0.05f, 0), new Vector3(StationSite.PlatformWidth - 0.4f, 0.1f, 2.02f), Palette.Hex("#d6ccb8"));
                    b.Use(Mat.Toon); b.UvScale = 1f;
                    b.Box(new Vector3(side * (StationSite.EdgeOffset + 0.12f), platY + 0.005f, 0), new Vector3(0.16f, 0.02f, 2.02f), Palette.White);
                }
                shapes.Box(new Transform3D(basis, center + Vector3.Down * 0.3f), new Vector3(StationSite.PlatformWidth, 0.6f, 2f));
            }
            // the station house behind the middle of the platform, facing the track, its canopy over the platform
            var mp = P(st.Along); var mr = Side(st.Along) * side; var mf = Fwd(st.Along);
            float houseD = back + 0.6f;
            var houseAt = new Vector3(mp.X, platY - 0.06f, mp.Z) + mr * houseD;
            var houseBasis = Basis.LookingAt(-mr, Vector3.Up);
            var house = new MeshInstance3D { Mesh = houseMesh.ToMesh(), Name = "StationHouse_" + st.Id, Transform = new Transform3D(houseBasis, houseAt) };
            house.VisibilityRangeEnd = 900f;
            AddChild(house);
            shapes.Box(new Transform3D(houseBasis, houseAt + houseBasis * new Vector3(0, 2.1f, 2.5f)), new Vector3(8.6f, 4.2f, 5.2f));
            AddChild(new Label3D
            {
                Text = st.Name, Position = houseAt + houseBasis * new Vector3(0, 4.62f, -0.62f), Rotation = (houseBasis * new Basis(Vector3.Up, Mathf.Pi)).GetEuler(), PixelSize = 0.008f, FontSize = 56,
                OutlineSize = 12, Modulate = Palette.Hex("#fff6e0"), OutlineModulate = Palette.Hex("#3b2a1c"), VisibilityRangeEnd = 120f,
            });
            // name boards at both ends, facing the track; benches, lamps, flower pots, luggage
            foreach (float e in new[] { -1f, 1f })
            {
                float s = st.Along + e * (half - 4f);
                var p = P(s); var r = Side(s) * side;
                var at = new Vector3(p.X, platY, p.Z) + r * (back - 0.7f);
                var bb = Basis.LookingAt(-r, Vector3.Up);
                using (b.PushXf(new Transform3D(bb, at))) TrainMeshes.NameBoard(b);
                AddChild(new Label3D
                {
                    Text = st.Name, Position = at + bb * new Vector3(0, 2.15f, -0.07f), Rotation = (bb * new Basis(Vector3.Up, Mathf.Pi)).GetEuler(), PixelSize = 0.006f, FontSize = 48,
                    Modulate = Palette.Hex("#2b3a2f"), OutlineSize = 0, VisibilityRangeEnd = 90f,
                });
            }
            void PropAt(string id, float along, float d, float yawExtra = 0f, float scale = 1f)
            {
                var p = P(along); var r = Side(along) * side;
                var at = new Vector3(p.X, platY, p.Z) + r * d;
                var xf = new Transform3D(Basis.LookingAt(-r, Vector3.Up).Rotated(Vector3.Up, Mathf.DegToRad(yawExtra)).Scaled(Vector3.One * scale), at);
                using (b.PushXf(xf)) PropMeshes.Build(b, id, -1, (int)(along * 7));
                b.Use(Mat.Toon); b.UvScale = 1f;
                // the platform's benches can be sat on (World/Seats.cs)
                Seats.AddProp(this, id, -1, xf);
                var light = PropMeshes.Light(id);
                if (light != null)
                {
                    var l = new OmniLight3D { Position = xf * light.Offset, LightColor = light.Color, LightEnergy = light.Energy * 1.2f, OmniRange = light.Range * 1.4f, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 100f, DistanceFadeLength = 25f };
                    AddChild(l);
                    lamps.Add(l);
                }
            }
            float bd = back - 0.75f;
            PropAt("bench", st.Along - 11f, bd);
            PropAt("bench", st.Along + 11f, bd);
            PropAt("lamp_post", st.Along - 17f, StationSite.EdgeOffset + 1.1f);
            PropAt("lamp_post", st.Along + 17f, StationSite.EdgeOffset + 1.1f);
            PropAt("lamp_post", st.Along - 5.5f, bd + 0.1f);
            PropAt("lamp_post", st.Along + 5.5f, bd + 0.1f);
            PropAt("flower_pot", st.Along - 2.4f, houseD - 0.6f);
            PropAt("flower_pot", st.Along + 2.4f, houseD - 0.6f);
            PropAt("crate_stack", st.Along + 7.6f, houseD - 0.9f, 90f, 0.8f);
            PropAt("sacks", st.Along - 7.4f, houseD - 0.8f, 20f);
            PropAt("planter_box", st.Along - 20f, bd, 0f);
            PropAt("planter_box", st.Along + 20f, bd, 0f);
            foreach (float s in new[] { -11f, 11f }) shapes.Box(new Transform3D(Basis.LookingAt(-mr, Vector3.Up), new Vector3(P(st.Along + s).X, platY + 0.3f, P(st.Along + s).Z) + mr * bd), new Vector3(2.3f, 0.6f, 0.6f));
            var mi = b.ToInstance("Station_" + st.Id);
            mi.VisibilityRangeEnd = 700f;
            AddChild(mi);
        }

        // ------------------------------------------------------------------ level crossings

        void Crossings()
        {
            var b = new MeshBuilder();
            foreach (var road in WorldLayout.Roads)
                for (int i = 0; i + 1 < road.Points.Count; i++)
                {
                    var a = road.Points[i]; var c = road.Points[i + 1];
                    for (float t = 0; t < 1f; t += 0.5f / Math.Max(0.5f, (c - a).Length))
                    {
                        var p = a + (c - a) * t;
                        if (WorldLayout.RailDist(p, out float along) > 0.35f) continue;
                        if (hf.OnRailBridge(along) || WorldGen.StationAt(along, rail) != null) break;
                        Crossing(b, road, (c - a).Normalized, along);
                        t += 6f / Math.Max(0.5f, (c - a).Length);
                    }
                }
            if (b.IsEmpty) return;
            var mi = b.ToInstance("LevelCrossings");
            mi.VisibilityRangeEnd = 400f;
            AddChild(mi);
        }

        void Crossing(MeshBuilder b, Road road, P2 roadDir, float along)
        {
            CrossingCount++;
            var p = P(along); var f = Fwd(along); var r = Side(along);
            float sin = MathF.Max(0.35f, MathF.Abs(new P2(f.X, f.Z).Right.Dot(roadDir)));
            float len = road.Width / sin + 1.2f;
            using (b.PushXf(new Transform3D(Basis.LookingAt(f, Vector3.Up), p)))
            {
                b.Use(Mat.Pattern("boards")); b.UvScale = ProcTex.Metres("boards");
                b.Box(new Vector3(0, -0.04f, 0), new Vector3(Railway.Gauge - 0.16f, 0.07f, len), Palette.WoodLight);
                foreach (float sx in new[] { -1f, 1f })
                    b.Box(new Vector3(sx * (Railway.Gauge * 0.5f + 0.5f), -0.04f, 0), new Vector3(0.84f, 0.07f, len), Palette.WoodLight);
                b.Use(Mat.Toon); b.UvScale = 1f;
            }
            // warning signs at the road side, both ways
            var rd = new Vector3(roadDir.X, 0, roadDir.Z);
            var rr = new Vector3(-roadDir.Z, 0, roadDir.X);
            foreach (float e in new[] { -1f, 1f })
            {
                var at = p + rd * (e * (Railway.BedHalfWidth + 2.2f)) + rr * (e * (road.Width * 0.5f + 0.9f));
                at.Y = world.Terrain.HeightAt(at);
                using (b.PushXf(new Transform3D(Basis.LookingAt(-rd * e, Vector3.Up), at))) TrainMeshes.Crossbuck(b);
            }
        }

        // ------------------------------------------------------------------ riding

        /// <summary>The player sits in a carriage (in the cab they drive: Driving).</summary>
        public bool Riding => world.Player.Riding is TrainCar { Index: >= 2 };
        /// <summary>Where the player sits: row * 2 + side.</summary>
        public int SeatIndex => seatRow * 2 + seatSide;
        /// <summary>Multiplayer: is this seat of this car taken by another player? (Set by the net feature.)</summary>
        public Func<int, int, bool> SeatTaken;

        /// <summary>A seat of a car (row * 2 + side), where the hips go, or null.</summary>
        public Transform3D? SeatTransform(int car, int seat)
        {
            if (Train == null || car < 0 || car >= Train.Cars.Count) return null;
            if (car == 0) return Train.Cars[0].CabStand;
            if (car < 2 || seat < 0 || seat >= TrainMeshes.SeatRows.Length * 2) return null;
            return Train.Cars[car].Seat(seat / 2, seat % 2);
        }

        public void Board(TrainCar car)
        {
            var p = world.Player;
            if (p.Riding != null || Train == null) return;
            // a seat by the aisle near the front, or the first one nobody else sits in
            int want = 2 + car.Index % 2, seats = TrainMeshes.SeatRows.Length * 2;
            for (int k = 0; k < seats; k++)
            {
                int i = (want + k) % seats;
                if (SeatTaken != null && SeatTaken(car.Index, i)) continue;
                want = i;
                break;
            }
            seatRow = want / 2; seatSide = want % 2;
            p.Riding = car;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Rig.Pose = Characters.RigPose.Sit;
            p.Rig.Speed = 0;
            p.Rig.Grounded = true;
            world.SetMode(GameMode.Play);
            world.Cam.Target = car;
            world.Cam.TargetHeight = 1.8f;
            world.Cam.Distance = 10.5f;
            world.Cam.Yaw = car.Heading;
            world.Cam.Pitch = 0.22f;
            world.Cam.Snap();
            SeatPlayer();
            var next = Train.State == TrainState.Dwelling ? NextAfterHere() : Train.NextStop;
            world.Toast(Loc.F("All aboard! Next stop: {0}. E gets you off at a stop, T skips ahead.", next?.Name));
        }

        StationSite NextAfterHere()
        {
            int i = rail.Stations.IndexOf(Train.AtStation);
            return i < 0 ? Train.NextStop : rail.Stations[(i + 1) % rail.Stations.Count];
        }

        public void Alight()
        {
            var p = world.Player;
            if (p.Riding is not TrainCar car || car.Index < 2) return;
            var st = Train.AtStation;
            p.Riding = null;
            p.Rig.Pose = Characters.RigPose.Normal;
            p.CollisionLayer = Terrain.LayerPlayer;
            p.CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            // out onto the platform beside the carriage (or beside the track, if somebody pulled the brake out in the wild)
            int side = st != null ? st.Side : 1;
            float s = Train.S - car.Offset;
            var r = Side(s) * side;
            var spot = car.GlobalPosition + r * (StationSite.EdgeOffset + 1.4f);
            spot.Y = MathF.Max(world.Terrain.HeightAt(spot), car.GlobalPosition.Y + (st != null ? Heightfield.PlatformRise : -0.4f)) + 0.15f;
            float face = Mathf.Atan2(r.X, r.Z);
            p.Teleport(spot, face);
            world.Cam.Target = p;
            world.Cam.TargetHeight = 1.25f;
            world.Cam.Distance = 6.5f;
            world.Cam.Yaw = face;
            world.Cam.Snap();
            if (st != null) world.Toast(Loc.F("Welcome to {0}!", st.Name));
        }

        void SeatPlayer()
        {
            var p = world.Player;
            if (p.Riding is not TrainCar car) return;
            var seat = car.Seat(seatRow, seatSide);
            p.GlobalPosition = seat.Origin + Vector3.Down * p.Rig.SitDrop;
            p.Rig.SitReach = TrainMeshes.SeatReach;
            p.Facing = car.Rotation.Y;
            p.Rig.Rotation = new Vector3(0, car.Rotation.Y, 0);
        }

        void OnArrived(StationSite st)
        {
            if (Driving)
            {
                Main.Instance?.Ui?.Hud?.ShowBanner(st.Name);
                world.Toast(Loc.F("{0}. Passengers can get on and off while you stand here; W drives on, E leaves the cab.", st.Name));
                return;
            }
            if (!Riding) return;
            Main.Instance?.Ui?.Hud?.ShowBanner(st.Name);
            world.Toast(Loc.F("{0}! Press E to get off, or stay on for {1}.", st.Name, NextAfterHere()?.Name));
        }

        void OnDeparted(StationSite from)
        {
            if (Riding) world.Toast(Loc.F("Next stop: {0}", Train.NextStop?.Name));
        }

        /// <summary>Skips ahead: the train arrives at its next stop (the clock moves on by the time the ride takes). False
        /// when time may not be skipped (others are playing).</summary>
        public bool SkipToNextStop()
        {
            if (Train == null) return true;
            if (!SharedWorld.MaySkipTime || Train.Driven) return false;
            var st = Train.State == TrainState.Dwelling ? NextAfterHere() : Train.NextStop;
            float d = Train.State == TrainState.Dwelling ? rail.Wrap(Train.StopAt(st) - Train.S) : Train.DistanceTo(st);
            AdvanceClock(d / 11f + (Train.State == TrainState.Dwelling ? (float)Train.Dwell : 0f));
            Train.Approach(st, 60f);
            return true;
        }

        /// <summary>The train comes to this station now (the clock moves on by about as long as you would have waited).
        /// False when time may not be skipped (others are playing).</summary>
        public bool CallTrain(StationSite st)
        {
            if (Train == null) return true;
            float d = Train.DistanceTo(st);
            if (Train.State == TrainState.Dwelling && Train.AtStation == st) return true;
            if (!SharedWorld.MaySkipTime || Train.Driven) return false;
            AdvanceClock(MathF.Max(0f, d - 230f) / 11f);
            Train.Approach(st);
            return true;
        }

        void AdvanceClock(float seconds)
        {
            var t = world.Time;
            if (t.Frozen || seconds <= 0) return;
            float h = t.Hour + seconds / (60f * t.MinutesPerHour);
            while (h >= 24f) { h -= 24f; t.Day++; }
            t.SetHour(h);
        }

        /// <summary>When the train next stops at a station (seconds, roughly).</summary>
        public float Eta(StationSite st)
        {
            if (Train.State == TrainState.Dwelling && Train.AtStation == st) return 0;
            float d = Train.DistanceTo(st);
            int stops = 0;
            foreach (var o in rail.Stations) if (o != st && Train.DistanceTo(o) < d) stops++;
            return d / 11f + stops * Train.DwellTime + (Train.State == TrainState.Dwelling ? (float)Train.Dwell : 0f);
        }

        public void Tick(double dt)
        {
            if (Train == null) return;
            DriveTick(dt);
            if (SharedWorld.Follower) Train.Coast((float)dt);
            else
            {
                // (in steps of a thirtieth of a second at most: a dedicated host with nobody in it runs at a few frames
                // a second, and the train must stop at the platforms and keep its timetable as at full rate)
                int n = Math.Max(1, (int)Math.Ceiling(dt * 30.0 - 1e-6));
                for (int i = 0; i < n; i++) Train.Advance((float)(dt / n));
            }
            Train.Place((float)dt, world);
            StandDriver();
            if (Riding)
            {
                SeatPlayer();
                if (world.Mode == GameMode.Play && GameInput.JustPressed(GameInput.Skip))
                {
                    if (!SharedWorld.MaySkipTime || Train.Driven) world.Toast(Loc.T(NoSkipWhy));
                    else if (!SharedWorld.Ask("train_skip")) SkipToNextStop();
                }
                if (world.Mode == GameMode.Play && GameInput.JustPressed(GameInput.Interact) && Train.State != TrainState.Dwelling && world.Focus == null)
                    world.Toast(SharedWorld.MaySkipTime && !Train.Driven ? Loc.F("The train is moving! Wait for {0}, or press T to skip ahead.", Train.NextStop?.Name) : Loc.F("The train is moving! Wait for {0}.", Train.NextStop?.Name));
            }
            bool night = world.Time.Night > 0.35f;
            if (lamps.Count > 0 && lamps[0].Visible != night) foreach (var l in lamps) l.Visible = night;
        }

        // ------------------------------------------------------------------ the things to press E on

        sealed class BoardPoint : IInteractable
        {
            readonly RailwayFeature f; readonly TrainCar car;
            public BoardPoint(RailwayFeature f, TrainCar car) { this.f = f; this.car = car; }
            public Vector3 InteractPoint
            {
                get
                {
                    var t = f.Train;
                    int side = t.AtStation?.Side ?? 1;
                    return car.GlobalPosition + f.Side(t.S - car.Offset) * (side * 2.2f) + Vector3.Up * 1f;
                }
            }
            public float InteractRadius => 3.4f;
            public string InteractPrompt => Loc.F("Board the train to {0}", f.NextAfterHere()?.Name);
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && f.Train.State == TrainState.Dwelling && f.Train.AtStation != null;
            public void Interact(PlayerCharacter p) => f.Board(car);
        }

        sealed class AlightPoint : IInteractable
        {
            readonly RailwayFeature f;
            public AlightPoint(RailwayFeature f) { this.f = f; }
            public Vector3 InteractPoint => f.world.Player.Riding?.GlobalPosition ?? new Vector3(0, -1000, 0);
            public float InteractRadius => 50f;
            public bool WhileRiding => true;
            public string InteractPrompt => Loc.F("Get off at {0}", f.Train.AtStation?.Name);
            public bool CanInteract(PlayerCharacter p) => p.Riding is TrainCar { Index: >= 2 } && f.Train.State == TrainState.Dwelling && f.Train.AtStation != null;
            public void Interact(PlayerCharacter p) => f.Alight();
        }

        sealed class TimetablePoint : IInteractable
        {
            readonly RailwayFeature f; readonly StationSite st;
            public TimetablePoint(RailwayFeature f, StationSite st) { this.f = f; this.st = st; }
            public Vector3 InteractPoint
            {
                get
                {
                    var p = f.P(st.Along);
                    return p + f.Side(st.Along) * (st.Side * (StationSite.EdgeOffset + StationSite.PlatformWidth - 0.4f)) + Vector3.Up * 1.2f;
                }
            }
            public float InteractRadius => 2.6f;
            public string InteractPrompt
            {
                get
                {
                    float eta = f.Eta(st);
                    return eta > 50f ? Loc.F("Wait for the train (due in about {0} min)", Mathf.CeilToInt(eta / 60f)) : Loc.T("The train is almost here");
                }
            }
            // (waiting skips time: only for a player alone in the game)
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && !f.Train.Driven && !(f.Train.State == TrainState.Dwelling && f.Train.AtStation == st) && f.Eta(st) > 25f && SharedWorld.MaySkipTime;
            public void Interact(PlayerCharacter p)
            {
                if (!SharedWorld.Ask("train_call", st.Id)) f.CallTrain(st);
                f.world.Toast(Loc.F("You wait on the platform... here comes the train to {0}!", st.Name));
            }
        }

        // ------------------------------------------------------------------ new game / save / load

        public void NewGame()
        {
            if (Train == null) return;
            if (Riding) Alight();
            if (Driving) LeaveCab(true);
            Train.Release();
            Train.StopAtStation(rail.Stations[0], 40);
        }

        public JsonNode Save() => Train == null ? null : new JsonObject
        {
            ["s"] = Train.S, ["speed"] = Train.Speed, ["dwelling"] = Train.State == TrainState.Dwelling, ["dwell"] = Train.Dwell,
            ["at"] = Train.AtStation?.Id, ["next"] = Train.NextStop?.Id,
            ["riding"] = Riding ? (world.Player.Riding as TrainCar)?.Index : null,
            ["driving"] = Driving,
        };

        public void Load(JsonNode data)
        {
            if (Train == null) return;
            if (Riding) Alight();
            if (Driving) LeaveCab(true);
            Train.Release();
            Train.S = rail.Wrap((float?)data?["s"] ?? 0f);
            Train.Speed = (float?)data?["speed"] ?? 0f;
            Train.State = (bool?)data?["dwelling"] == true ? TrainState.Dwelling : TrainState.Running;
            Train.Dwell = (double?)data?["dwell"] ?? 10;
            Train.AtStation = rail.Stations.FirstOrDefault(s => s.Id == (string)data?["at"]);
            Train.NextStop = rail.Stations.FirstOrDefault(s => s.Id == (string)data?["next"]);
            if (Train.State == TrainState.Dwelling && Train.AtStation == null) Train.State = TrainState.Running;
            Train.Place(0, world);
            if (data?["riding"] is JsonNode r && (int)r >= 2 && (int)r < Train.Cars.Count) CallDeferred(MethodName.BoardDeferred, (int)r);
            else if ((bool?)data?["driving"] == true) CallDeferred(MethodName.CabDeferred);
        }

        void CabDeferred() => EnterCab();

        void BoardDeferred(int car) => Board(Train.Cars[car]);

        // ------------------------------------------------------------------ MCP

        public string StateKey => "railway";

        public JsonNode McpState() => Train == null ? null : new JsonObject
        {
            ["train"] = Train.State == TrainState.Dwelling ? $"waiting at {Train.AtStation?.Name}" : $"running to {Train.NextStop?.Name}",
            ["riding"] = Riding,
            ["driving"] = Driving,
            ["driven"] = Train.Driven,
            ["speed"] = Math.Round(Train.Speed, 2),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("railway_info", "The railway: its length, the stations (name, town, distance along the loop, platform position, when the " +
                "train is due there), the bridges, and the train (where, how fast, waiting or running, next stop, whether the player rides).", S.Object(), (c, a) =>
            {
                if (Train == null) throw new McpToolException("this world has no railway");
                var sts = new JsonArray();
                foreach (var st in rail.Stations)
                {
                    var pc = st.PlatformCenter;
                    sts.Add(new JsonObject
                    {
                        ["id"] = st.Id, ["name"] = st.Name, ["along"] = Math.Round(st.Along, 1),
                        ["platform"] = new JsonArray(Math.Round(pc.X, 1), Math.Round(hf.RailAt(st.Along) + 0.2f, 1), Math.Round(pc.Z, 1)),
                        ["eta_seconds"] = Math.Round(Eta(st)),
                    });
                }
                var loco = Train.Cars[0].GlobalPosition;
                return McpToolResult.Json(new JsonObject
                {
                    ["length"] = Math.Round(rail.Length), ["stations"] = sts,
                    ["bridges"] = new JsonArray(hf.RailBridges.Select(bb => (JsonNode)new JsonArray(Math.Round(bb.From), Math.Round(bb.To))).ToArray()),
                    ["level_crossings"] = CrossingCount,
                    ["train"] = new JsonObject
                    {
                        ["s"] = Math.Round(Train.S, 1), ["speed"] = Math.Round(Train.Speed, 2), ["state"] = Train.State.ToString(),
                        ["at"] = Train.AtStation?.Name, ["next"] = Train.NextStop?.Name, ["position"] = McpCtx.V3(loco),
                        ["dwell_left"] = Train.State == TrainState.Dwelling ? Math.Round(Train.Dwell, 1) : null,
                        ["driven"] = Train.Driven,
                    },
                    ["riding"] = Riding,
                    ["driving"] = Driving,
                });
            });
            r.Add("train_board", "Takes the player to a station's platform (station id or name; default the nearest), calls the train there " +
                "if it is not already waiting, and boards it.", S.Object(("station", S.Str("Station id or name (railway_info)."))), async (c, a) =>
            {
                if (Train == null) throw new McpToolException("this world has no railway");
                if (world.Player.Riding is Horses.Horse) world.Feature<Horses.HorsesFeature>()?.Dismount();
                if (Riding) Alight();
                if (Driving) LeaveCab(true);
                if (Train.Driven) throw new McpToolException("someone is driving the train: it stops where they stop it");
                var want = a.Str("station");
                var st = want != null
                    ? rail.Stations.FirstOrDefault(x => string.Equals(x.Id, want, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Name, want, StringComparison.OrdinalIgnoreCase))
                      ?? throw new McpToolException($"no station '{want}' (railway_info)")
                    : rail.Stations.OrderBy(x => (x.PlatformCenter - new P2(world.Player.GlobalPosition.X, world.Player.GlobalPosition.Z)).Length).First();
                var pc = st.PlatformCenter;
                world.Player.Teleport(new Vector3(pc.X, hf.RailAt(st.Along) + 0.4f, pc.Z));
                bool there() => Train.State == TrainState.Dwelling && Train.AtStation == st;
                if (!there())
                {
                    if (SharedWorld.Ask("train_hold", st.Id)) await c.WaitUntil(there, 5, "the train (another game runs it)");
                    else Train.StopAtStation(st, Train.DwellTime);
                }
                Train.Place(0, world);
                await c.Frames(2);
                Board(Train.Carriage(1));
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["boarded"] = Riding, ["at"] = st.Name, ["next"] = NextAfterHere()?.Name });
            }, mutates: true);
            r.Add("train_alight", "Gets off the train (only while it waits at a station; set force=true to stop wherever it is).", S.Object(("force", S.Bool("Get off anywhere."))), async (c, a) =>
            {
                if (!Riding) throw new McpToolException("not on the train");
                if (Train.State != TrainState.Dwelling && !a.Bool("force", false)) throw new McpToolException($"the train is moving (next stop {Train.NextStop?.Name}); train_skip first");
                Alight();
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(world.Player.GlobalPosition) });
            }, mutates: true);
            RegisterDriveMcp(r);
            r.Add("train_skip", "Skips ahead: the train pulls into its next stop (as pressing T while riding).", S.Object(), async (c, a) =>
            {
                if (Train == null) throw new McpToolException("this world has no railway");
                if (Train.Driven) throw new McpToolException(NoSkipWhy);
                if (!SharedWorld.MaySkipTime) throw new McpToolException($"others are playing: time can only be skipped alone (the train is {Math.Round(Train.DistanceTo(Train.NextStop))} m from {Train.NextStop?.Name})");
                if (SharedWorld.Ask("train_skip")) await c.Frames(30);
                else SkipToNextStop();
                await c.Frames(2);
                return McpToolResult.Json(new JsonObject { ["next"] = Train.NextStop?.Name, ["metres_to_go"] = Math.Round(Train.DistanceTo(Train.NextStop)) });
            }, mutates: true);
        }
    }
}
