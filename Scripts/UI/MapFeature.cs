// The world map (M): the whole world painted from the heights (water, hills, roads, fields, the houses, and in the north
// the mountains: snow on the ledges, rock on the cliffs), the railway with its stations, the names of the towns, the range
// and its peaks, where the train is and where you are, and the features' marks (IMapMarks: the other players in a game are
// Net/NetFeature.Map.cs). Painted off the main thread, again after a plot came or went. In the dwarves' halls it opens on a plan
// of the city instead, a page a street and one for the mine: MapFeature.Halls.cs.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.UI
{
    /// <summary>What a mark looks like: a pet's paw, a little house, a twinkle, another player.</summary>
    public enum MapSign { Paw, House, Twinkle, Sunken, Wagon, Shop, Rune, RuneHint, Hold, Player, Palace, Clock, Springs, Rocket, Wheel, Gate, Cup, Ring, Target, Wing, Sled }

    /// <summary>Something a feature marks on the map (a pet: Pets/PetsFeature.cs); Id is what MapFeature.Show rings.
    /// Area: the mark only says it is somewhere within that many metres (the map draws a dashed ring of it).
    /// Yaw: the way it faces (a tick on the sign's rim), NaN for none. Tint: the sign's own colour (a player's clothes).</summary>
    public readonly record struct MapMark(Vector3 At, string Label, string Id, MapSign Sign = MapSign.Paw, float Area = 0f,
        float Yaw = float.NaN, Color? Tint = null);

    /// <summary>A feature with marks on the map, asked whenever the map is drawn.</summary>
    public interface IMapMarks
    {
        IEnumerable<MapMark> MapMarks(GameWorld w);
    }

    [GameFeature("map", 330)]
    public sealed partial class MapFeature : Node, IGameFeature, IActionSource
    {
        GameWorld world;
        MapScreen screen;

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            yield return PlayerAction.Page(GameInput.Map, Loc.T("Map"), "map", 10);
        }

        public void Init(GameWorld w)
        {
            world = w;
            // a plot came or went: paint the map again next time it opens
            Events.On(Events.GroundChanged, _ => screen?.Invalidate());
        }

        public void Tick(double dt)
        {
            if (UiRoot.Instance == null) return;
            if (screen == null)
            {
                screen = new MapScreen { Name = "Map", Visible = false, World = world };
                // (the painted map lies under it, and is always there: clear while the page is shut)
                UiRoot.Instance.AddScreen(screen.Board);
                UiRoot.Instance.AddScreen(screen);
            }
            if (GameInput.JustPressed(GameInput.Map) && (world.Mode == GameMode.Play || screen.Visible))
            {
                screen.Highlight = null;
                screen.Toggle();
            }
            if (screen.Visible && world.Mode != GameMode.Play) screen.Visible = false;
        }

        /// <summary>The map's painted sheet (2 m a pixel, x from -HalfSize, z from MinZ), or null before the map exists.</summary>
        public Texture2D Sheet => screen?.Sheet();

        /// <summary>The sheet as it is, without waiting for a new one to be painted (the minimap: UI/Minimap.cs).</summary>
        public Texture2D Glance => screen?.Glance();

        /// <summary>Opens the map with one mark ringed (its MapMark.Id).</summary>
        public void Show(string highlight)
        {
            if (screen == null) return;
            screen.Highlight = highlight;
            if (!screen.Visible) screen.Toggle();
            screen.TurnTo(world.Feature<Dwarves.HallsFeature>()?.PageOfMark(highlight) ?? MapScreen.Valley);
        }
    }

    public sealed partial class MapScreen : Control, IPage
    {
        public GameWorld World;
        ImageTexture tex;
        const int Px = 1024;
        /// <summary>The map is drawn as one sheet: height lines over all the land, valley and mountains alike, one every
        /// so many metres and every fifth of them heavier. Where the ground is too steep for the fine ones to be told
        /// apart they are left out and the heavy ones carry on, as on a printed map, so the gentle valley and the
        /// mountains come out about as densely lined.</summary>
        public const float ContourEvery = 5f;
        const int ContourIndex = 5;
        static readonly Color ContourInk = new("#75553a");
        /// <summary>The sheet's paper (the frame's colour): what shows where the storm hides the world.</summary>
        static readonly Color Paper = UiTheme.Cream;
        /// <summary>The world is taller than it is wide (the mountains, the open sea): rows of the painting, and its height over its width.</summary>
        static readonly int PxZ = (int)MathF.Round(Px * Aspect);
        public const float Aspect = (WorldLayout.MaxZ - WorldLayout.MinZ) / (2 * WorldLayout.HalfSize);
        MapCanvas canvas;

        /// <summary>The ground changed: the sheet is painted again, in the background; the map and the minimap show the old one
        /// till then.</summary>
        public void Invalidate() { dirty = true; gen++; }
        bool dirty = true;
        int gen;
        System.Threading.Tasks.Task<Image> painting;
        int paintingGen;
        /// <summary>The mark ringed (MapMark.Id), or null.</summary>
        public string Highlight;

        public void Toggle()
        {
            if (!Visible) TurnTo(HerePage);
            Visible = !Visible;
            if (Visible) canvas.Opened();
        }

        /// <summary>What is painted: the map's layers over the darkened world. Not a child of the page's, which is hidden while it is shut: what
        /// was hidden is painted anew when it shows again, some hundreds of buffers at every opening. It is made clear instead.</summary>
        public readonly Control Board = new() { Name = "MapBoard", Modulate = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore };

        public MapScreen()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            Board.AddChild(dim);
            canvas = new MapCanvas { Screen = this, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
            canvas.SetAnchorsPreset(LayoutPreset.FullRect);
            Board.AddChild(canvas);
            VisibilityChanged += () => Board.Modulate = Visible ? Colors.White : Colors.Transparent;
        }

        public override void _Ready() => MakeTabs();

        public override void _UnhandledInput(InputEvent e)
        {
            if (Visible && e.IsActionPressed(Names.Of(GameInput.Cancel)) && !e.IsEcho()) { Visible = false; GetViewport().SetInputAsHandled(); }
        }

        public override void _Process(double delta)
        {
            if (Visible) { StepPages(); canvas.Step(delta); } else canvas.Ahead();
            // (a sheet painted in the background is done)
            if (painting != null && painting.IsCompleted)
            {
                var t = painting; painting = null;
                if (t.IsCompletedSuccessfully && paintingGen == gen) Finish(t.Result, 0);
            }
        }

        public Texture2D Texture => tex;

        /// <summary>The painted sheet, painting it first if it is not yet (the Pets page's little map).</summary>
        public Texture2D Sheet() { if (dirty) Paint(); return tex; }

        /// <summary>The sheet as it is (null before the first one is done), painting a new one in the background when it is
        /// out of date: the map and the minimap, which must not hold the game up.</summary>
        public Texture2D Glance()
        {
            if (dirty && painting == null)
            {
                paintingGen = gen;
                // (the ground may change under it, a plot being stamped: then it fails or comes out stale, and is painted again)
                painting = System.Threading.Tasks.Task.Run(Painted);
            }
            return tex;
        }

        /// <summary>Water by how deep it is, in bands like a sea chart's: the shallows, the shelf, the deep behind the drop-off,
        /// the trench.</summary>
        static Color Water(float deep)
        {
            var c = new Color("#7cc7d9").Lerp(new Color("#4f9cc6"), Mathf.Clamp(deep / 6f, 0f, 1f));
            foreach (var (from, to, tint) in new[] { (15f, 19f, "#3a7fb0"), (29f, 33f, "#2f6c9e"), (52f, 58f, "#24517f") }) c = c.Lerp(new Color(tint), Mathf.SmoothStep(from, to, deep));
            return c;
        }

        void Paint()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (painting != null) { try { painting.Wait(); } catch (Exception) { } painting = null; }
            Finish(Painted(), sw.ElapsedMilliseconds);
        }

        /// <summary>The painted sheet as a picture with its smaller versions; safe off the main thread.</summary>
        Image Painted()
        {
            var img = Image.CreateFromData(Px, PxZ, false, Image.Format.Rgb8, Pixels());
            // (--map-png=<file>: the painted sheet as it is, to look at outside the game)
            if (Args.Get("map-png") is string file && file.Length > 0) img.SavePng(file);
            img.GenerateMipmaps();
            return img;
        }

        /// <summary>The painted sheet made a texture (on the main thread).</summary>
        void Finish(Image img, long ms)
        {
            dirty = false;
            tex = ImageTexture.CreateFromImage(img);
            GD.Print(ms > 0 ? $"[map] {Px} x {PxZ} painted in {ms} ms" : $"[map] {Px} x {PxZ} painted in the background");
        }

        /// <summary>The sheet's pixels (RGB, row 0 in the north), from the heights and the layout; safe off the main thread.</summary>
        byte[] Pixels()
        {
            var hf = World.HF;
            var px = new byte[Px * PxZ * 3];
            float scale = 2 * WorldLayout.HalfSize / Px;
            System.Threading.Tasks.Parallel.For(0, PxZ, y =>
            {
                for (int x = 0; x < Px; x++)
                {
                    float wx = -WorldLayout.HalfSize + (x + 0.5f) * scale, wz = WorldLayout.MinZ + (y + 0.5f) * scale;
                    float h = hf.Height(wx, wz);
                    var p = new P2(wx, wz);
                    Color c;
                    float water = hf.WaterAt(wx, wz);
                    if (!float.IsNaN(water)) c = Water(water - h);
                    else
                    {
                        float t = Mathf.Clamp(h / 70f, 0f, 1f);
                        c = new Color("#a8d47a").Lerp(new Color("#7fb35a"), Mathf.Clamp(t * 2f, 0f, 1f)).Lerp(new Color("#c9c0a8"), Mathf.Clamp((t - 0.45f) * 2.2f, 0f, 1f));
                        if (h > 70f) c = c.Lerp(new Color("#f4f2ea"), Mathf.Clamp((h - 70f) / 15f, 0f, 1f));
                        if (h < 2.2f && WorldLayout.CoastDist(wx, wz) < 50f) c = new Color("#eedfae");
                        // the snowy north: white (its fields too, lying fallow)
                        float snow = WorldLayout.Snow(wx, wz);
                        c = c.Lerp(new Color("#eef2f6"), snow);
                        // the mountains: bare rock where it is too steep for snow to lie (the cliffs one climbs), and the
                        // snow a shade bluer the higher it lies, so the range has a body under its lines
                        float mnt = WorldLayout.Mountains(wx, wz);
                        if (mnt > 0f)
                        {
                            c = c.Lerp(new Color("#dfe7f0"), mnt * 0.7f * Mathf.SmoothStep(60f, 300f, h));
                            c = c.Lerp(new Color("#b4ada3"), mnt * 0.8f * Mathf.SmoothStep(38f, 56f, hf.Steepness(wx, wz)));
                        }
                        // the nereids' island out at sea: pale rock, its court and its wards paved
                        if (WorldLayout.Palace is NereidPalace palace && palace.Near(wx, wz))
                        {
                            var (lx, lz) = palace.Local(wx, wz);
                            c = NereidPalace.OffLevel(lx, lz) <= 0f && lz < 0f ? new Color("#d9d2c2") : NereidPalace.InWard(lx, lz) ? new Color("#cfc8b6") : c.Lerp(new Color("#d8d0bd"), 0.8f);
                        }
                        // the same light on all of it, soft enough that a cliff's shadow side stays paper
                        var n = hf.Normal(wx, wz);
                        float shade = Mathf.Clamp(0.82f + 0.5f * (-n.X * 0.55f + n.Y * 0.35f - n.Z * 0.55f), 0.8f, 1.1f);
                        c = new Color(c.R * shade, c.G * shade, c.B * shade);
                        // the height lines: how many pixels from here to the nearest one, by the ground's rise per pixel
                        {
                            float gx = hf.Height(wx + scale, wz) - h, gz = hf.Height(wx, wz + scale) - h;
                            float rise = MathF.Max(MathF.Sqrt(gx * gx + gz * gz), 1e-3f);
                            // (a line of this spacing: left out where its neighbours come nearer than `apart` pixels)
                            float Line(float every, float width, float apart)
                            {
                                float off = MathF.Abs(h - MathF.Round(h / every) * every) / rise;
                                return (1f - Mathf.SmoothStep(width * 0.5f, width * 0.5f + 1f, off)) * Mathf.SmoothStep(apart, apart * 1.8f, every / rise);
                            }
                            float ink = MathF.Max(Line(ContourEvery, 1.5f, 4.5f) * 0.36f, Line(ContourEvery * ContourIndex, 2.4f, 2f) * 0.62f);
                            // (a cliff: the heavy lines run together into a band of their own)
                            ink = MathF.Max(ink, 0.5f * Mathf.SmoothStep(2.2f, 5f, rise));
                            // (no line round the beaches: the shore is drawn by the water)
                            ink *= Mathf.SmoothStep(1.5f, 3.5f, h);
                            c = c.Lerp(ContourInk, ink);
                        }
                        if (WorldLayout.FieldAt(p, 0) != null) c = new Color("#e2c66e").Lerp(new Color("#dfe3e2"), snow);
                        if (WorldLayout.RoadEdgeDist(p) < 0.8f) c = new Color("#b98a55");
                        if (WorldLayout.PlazaEdgeDist(p, out _) < 0) c = new Color("#d9d2c2");
                        if (WorldLayout.NearLot(p, 0.01f)) c = new Color("#c0573f");
                        // (a town's wall: a dark line with its towers, open where a road goes through)
                        if (TownWall.All.Count > 0 && TownWall.Near(p, 2f, false) < 0.5f) c = new Color("#6b5138");
                    }
                    // the storm at the world's end: the sheet goes blank there, the paper showing through in billows with a
                    // pencilled edge, so the map ends where the known world does and not along a ruler
                    float storm = WorldLayout.Storm(wx, wz);
                    if (storm > 0f)
                    {
                        float billow = Hearthwick.World.Noise.Fbm(wx / 46f, wz / 46f, WorldLayout.Seed + 331, 3);
                        float veil = Mathf.SmoothStep(0.22f, 0.62f, storm + billow * 0.42f * Mathf.SmoothStep(0f, 0.25f, storm));
                        c = c.Lerp(ContourInk, 0.3f * Mathf.Clamp(1f - Mathf.Abs(veil - 0.5f) * 5f, 0f, 1f));
                        c = c.Lerp(Paper, veil);
                    }
                    int o = (y * Px + x) * 3;
                    px[o] = (byte)(Mathf.Clamp(c.R, 0, 1) * 255); px[o + 1] = (byte)(Mathf.Clamp(c.G, 0, 1) * 255); px[o + 2] = (byte)(Mathf.Clamp(c.B, 0, 1) * 255);
                }
            });
            return px;
        }
    }

    public sealed partial class MapCanvas : Control
    {
        public MapScreen Screen;

        /// <summary>The tick behind a sign's disc: the way (one long) somebody faces on the screen.</summary>
        public static void DrawFacing(CanvasItem ci, Vector2 m, Vector2 f, float k)
        {
            var side = new Vector2(-f.Y, f.X);
            ci.DrawColoredPolygon(new[] { m + f * 15f * k, m + f * 8f * k + side * 4.4f * k, m + f * 8f * k - side * 4.4f * k }, UiTheme.Brown);
        }

        /// <summary>A mark's sign: a cream disc with the sign on it, 10 px across at k = 1 (the map; the minimap draws them smaller).
        /// tint: its own colour (a player's clothes); facing: the way it faces on the screen, a tick out of the disc's rim.</summary>
        public static void DrawSign(CanvasItem ci, Vector2 m, MapSign sign, float k = 1f, Color? tint = null, Vector2? facing = null)
        {
            // (under the disc, so only its point shows past the rim)
            if (facing is Vector2 f && f.LengthSquared() > 1e-6f) DrawFacing(ci, m, f.Normalized(), k);
            ci.DrawCircle(m, 10f * k, UiTheme.Cream);
            ci.DrawArc(m, 10f * k, 0, Mathf.Tau, 32, UiTheme.Brown, 2f * k, true);
            switch (sign)
            {
                case MapSign.Player:
                {
                    // (a little figure in their clothes' colour: shoulders and a head)
                    var cloth = tint ?? UiTheme.Accent;
                    var body = new Vector2[14];
                    for (int i = 0; i < 13; i++)
                    {
                        float a = Mathf.Pi + i * Mathf.Pi / 12f;
                        body[i] = m + k * new Vector2(Mathf.Cos(a) * 5.4f, 6.4f + Mathf.Sin(a) * 6.6f);
                    }
                    body[13] = body[0];
                    ci.DrawColoredPolygon(body[..13], cloth);
                    ci.DrawPolyline(body, UiTheme.Brown, 1.2f * k, true);
                    ci.DrawCircle(m + k * new Vector2(0f, -3.9f), 2.9f * k, cloth);
                    ci.DrawArc(m + k * new Vector2(0f, -3.9f), 2.9f * k, 0, Mathf.Tau, 16, UiTheme.Brown, 1.2f * k, true);
                    break;
                }
                case MapSign.House:
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(-6f, 0f), m + k * new Vector2(-3f, -4.5f), m + k * new Vector2(3f, -4.5f), m + k * new Vector2(6f, 0f) }, new Color("#3f8f95"));
                    ci.DrawRect(new Rect2(m + k * new Vector2(-4f, 0.5f), k * new Vector2(8f, 5f)), UiTheme.Brown);
                    break;
                case MapSign.Wagon:
                    // (a striped canvas over a box on two wheels)
                    for (int i = 0; i < 4; i++) ci.DrawRect(new Rect2(m + k * new Vector2(-6f + 3f * i, -6f), k * new Vector2(3f, 4f)), i % 2 == 0 ? UiTheme.Accent : UiTheme.Cream);
                    ci.DrawRect(new Rect2(m + k * new Vector2(-5f, -2f), k * new Vector2(10f, 4.5f)), UiTheme.Brown);
                    foreach (float wx in new[] { -3f, 3f }) ci.DrawCircle(m + k * new Vector2(wx, 3.6f), 2f * k, UiTheme.Ink);
                    break;
                case MapSign.Wheel:
                    // (a carriage's wheel)
                    ci.DrawArc(m, 6.2f * k, 0, Mathf.Tau, 24, UiTheme.Brown, 1.9f * k, true);
                    for (int i = 0; i < 4; i++) { var d = Vector2.FromAngle(Mathf.Pi * i / 4f + 0.2f) * 5.6f * k; ci.DrawLine(m - d, m + d, UiTheme.Brown, 1.1f * k, true); }
                    ci.DrawCircle(m, 2.1f * k, new Color("#e3a52e"));
                    break;
                case MapSign.Shop:
                    // (a gift box with a ribbon and a bow)
                    ci.DrawRect(new Rect2(m + k * new Vector2(-5.5f, -2.5f), k * new Vector2(11f, 8f)), new Color("#e46f8a"));
                    ci.DrawRect(new Rect2(m + k * new Vector2(-6.2f, -4.6f), k * new Vector2(12.4f, 2.6f)), new Color("#d4506e"));
                    ci.DrawRect(new Rect2(m + k * new Vector2(-1.1f, -4.6f), k * new Vector2(2.2f, 10.1f)), UiTheme.Cream);
                    foreach (int sd in new[] { -1, 1 }) ci.DrawCircle(m + k * new Vector2(sd * 2.4f, -5.8f), 1.8f * k, new Color("#f2b640"));
                    break;
                case MapSign.Clock:
                {
                    // (a dial at ten past ten under a pointed roof)
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(-4.6f, -2.6f), m + k * new Vector2(0f, -8f), m + k * new Vector2(4.6f, -2.6f) }, new Color("#b9563f"));
                    ci.DrawCircle(m + k * new Vector2(0f, 1.6f), 4.8f * k, new Color("#f2c763"));
                    ci.DrawArc(m + k * new Vector2(0f, 1.6f), 4.8f * k, 0, Mathf.Tau, 24, UiTheme.Brown, 1.3f * k, true);
                    foreach (var h in new[] { new Vector2(-2.6f, -1.6f), new Vector2(3f, -1.4f) }) ci.DrawLine(m + k * new Vector2(0f, 1.6f), m + k * (new Vector2(0f, 1.6f) + h), UiTheme.Ink, 1.3f * k, true);
                    break;
                }
                case MapSign.Gate:
                    // (a gate between two towers)
                    foreach (float x in new[] { -4.4f, 4.4f })
                    {
                        ci.DrawRect(new Rect2(m + k * new Vector2(x - 1.6f, -3f), k * new Vector2(3.2f, 8f)), new Color("#d3b27e"));
                        ci.DrawColoredPolygon(new[] { m + k * new Vector2(x - 2.3f, -2.8f), m + k * new Vector2(x, -7.4f), m + k * new Vector2(x + 2.3f, -2.8f) }, new Color("#cf5a40"));
                    }
                    ci.DrawRect(new Rect2(m + k * new Vector2(-3f, -1.6f), k * new Vector2(6f, 2.4f)), new Color("#d3b27e"));
                    foreach (float x in new[] { -2.4f, 2.4f }) ci.DrawLine(m + k * new Vector2(x, 0.8f), m + k * new Vector2(x, 5f), UiTheme.Brown, 1.1f * k, true);
                    ci.DrawArc(m + k * new Vector2(0f, 1.6f), 2.4f * k, Mathf.Pi, Mathf.Tau, 12, UiTheme.Brown, 1.1f * k, true);
                    break;
                case MapSign.Cup:
                    // (a cup with two ears on its foot)
                    foreach (float x in new[] { -4f, 4f }) ci.DrawArc(m + k * new Vector2(x, -3f), 2.3f * k, 0, Mathf.Tau, 14, new Color("#c98a1e"), 1.4f * k, true);
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(-4.4f, -6.4f), m + k * new Vector2(4.4f, -6.4f), m + k * new Vector2(3.6f, -1.6f), m + k * new Vector2(1.2f, 1f), m + k * new Vector2(-1.2f, 1f), m + k * new Vector2(-3.6f, -1.6f) }, new Color("#f0b73a"));
                    ci.DrawRect(new Rect2(m + k * new Vector2(-0.8f, 0.8f), k * new Vector2(1.6f, 2.6f)), new Color("#c98a1e"));
                    ci.DrawRect(new Rect2(m + k * new Vector2(-3.2f, 3.2f), k * new Vector2(6.4f, 2.2f)), UiTheme.Brown);
                    break;
                case MapSign.Target:
                    // (a target, red and white, an arrow in it)
                    for (int i = 0; i < 4; i++) ci.DrawCircle(m, (6.6f - 1.7f * i + (i == 0 ? 0.4f : 0f)) * k, i == 0 ? UiTheme.Brown : i == 2 ? new Color("#cf3d34") : i == 1 ? Colors.White : new Color("#f2b632"), antialiased: true);
                    ci.DrawLine(m, m + k * new Vector2(6.6f, -6.6f), UiTheme.Ink, 1.5f * k, true);
                    break;
                case MapSign.Sled:
                    // (a red sled seen from its side, its runners curled up at the front)
                    ci.DrawLine(m + k * new Vector2(-7f, 4f), m + k * new Vector2(4.5f, 4f), UiTheme.Brown, 2f * k, true);
                    ci.DrawPolyline(new[] { m + k * new Vector2(4.5f, 4f), m + k * new Vector2(7.4f, 2.4f), m + k * new Vector2(8f, -1f), m + k * new Vector2(6.2f, -2.6f) }, UiTheme.Brown, 2f * k, true);
                    foreach (float x in new[] { -4.6f, 2.4f }) ci.DrawLine(m + k * new Vector2(x, 4f), m + k * new Vector2(x, -0.5f), UiTheme.Brown, 1.6f * k, true);
                    ci.DrawRect(new Rect2(m + k * new Vector2(-7.4f, -3.4f), k * new Vector2(12.6f, 3.6f)), UiTheme.Brown);
                    ci.DrawRect(new Rect2(m + k * new Vector2(-6.4f, -2.5f), k * new Vector2(10.6f, 1.8f)), new Color("#d9503f"));
                    break;
                case MapSign.Wing:
                    // (a wing seen from below, red, a pale band along its back)
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(0f, -5.4f), m + k * new Vector2(8.2f, 2.6f), m + k * new Vector2(0f, 1.4f), m + k * new Vector2(-8.2f, 2.6f) }, UiTheme.Brown);
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(0f, -3.8f), m + k * new Vector2(6f, 1.3f), m + k * new Vector2(0f, 0.3f), m + k * new Vector2(-6f, 1.3f) }, new Color("#d9503f"));
                    ci.DrawLine(m + k * new Vector2(0f, -4f), m + k * new Vector2(0f, 5.2f), UiTheme.Brown, 1.4f * k, true);
                    ci.DrawLine(m + k * new Vector2(-2.2f, 5.2f), m + k * new Vector2(2.2f, 5.2f), UiTheme.Brown, 1.4f * k, true);
                    break;
                case MapSign.Ring:
                    // (a golden ring)
                    ci.DrawArc(m, 5.2f * k, 0, Mathf.Tau, 28, UiTheme.Brown, 4.2f * k, true);
                    ci.DrawArc(m, 5.2f * k, 0, Mathf.Tau, 28, new Color("#ffc64a"), 2.6f * k, true);
                    break;
                case MapSign.Springs:
                    // (a pool, and three wisps of steam over it)
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(-6f, 1.6f), m + k * new Vector2(6f, 1.6f), m + k * new Vector2(4.4f, 5.4f), m + k * new Vector2(-4.4f, 5.4f) }, new Color("#46a8c0"));
                    foreach (float x in new[] { -3.4f, 0f, 3.4f }) ci.DrawPolyline(new[] { m + k * new Vector2(x, -0.4f), m + k * new Vector2(x - 1.2f, -2.2f), m + k * new Vector2(x + 1f, -4.2f), m + k * new Vector2(x, -6.2f) }, UiTheme.Brown, 1.4f * k, true);
                    break;
                case MapSign.Rocket:
                    // (a burst of stars)
                    for (int i = 0; i < 8; i++)
                    {
                        var d = Vector2.FromAngle(Mathf.Tau * i / 8f + 0.2f);
                        var c = new Color(i % 2 == 0 ? "#e8593f" : "#f2b640");
                        ci.DrawLine(m + k * d * 2.2f, m + k * d * 5.2f, c, 1.4f * k, true);
                        ci.DrawCircle(m + k * d * 6.6f, 1.2f * k, c);
                    }
                    break;
                case MapSign.Twinkle:
                {
                    var star = new Vector2[8];
                    for (int i = 0; i < 8; i++) star[i] = m + k * Vector2.FromAngle(Mathf.Pi / 4f * i) * (i % 2 == 0 ? 7.5f : 2.4f);
                    ci.DrawColoredPolygon(star, new Color("#2a9fb8"));
                    break;
                }
                case MapSign.Rune:
                case MapSign.RuneHint:
                {
                    // (a standing stone; woken, a golden rune on it, else a question mark)
                    bool woke = sign == MapSign.Rune;
                    var stone = new[] { m + k * new Vector2(-4f, 6.5f), m + k * new Vector2(-4.6f, -1f), m + k * new Vector2(-2.6f, -6.8f), m + k * new Vector2(1.2f, -7.6f), m + k * new Vector2(4f, -3.8f), m + k * new Vector2(4.4f, 6.5f) };
                    ci.DrawColoredPolygon(stone, woke ? new Color("#8d8577") : new Color("#bdb5a6"));
                    ci.DrawPolyline(new[] { stone[0], stone[1], stone[2], stone[3], stone[4], stone[5], stone[0] }, UiTheme.Brown, 1.2f * k, true);
                    if (woke)
                    {
                        var gold = new Color("#ffd24a");
                        ci.DrawLine(m + k * new Vector2(0f, -4.8f), m + k * new Vector2(0f, 4.6f), gold, 1.6f * k, true);
                        ci.DrawLine(m + k * new Vector2(0f, -1.6f), m + k * new Vector2(2.4f, -4f), gold, 1.4f * k, true);
                        ci.DrawLine(m + k * new Vector2(0f, 1.2f), m + k * new Vector2(-2.4f, -1.2f), gold, 1.4f * k, true);
                    }
                    else
                    {
                        ci.DrawArc(m + k * new Vector2(0f, -2.6f), 2.1f * k, -Mathf.Pi, Mathf.Pi * 0.5f, 14, UiTheme.Brown, 1.5f * k, true);
                        ci.DrawLine(m + k * new Vector2(0f, -0.5f), m + k * new Vector2(0f, 1.6f), UiTheme.Brown, 1.5f * k, true);
                        ci.DrawCircle(m + k * new Vector2(0f, 3.8f), 0.95f * k, UiTheme.Brown);
                    }
                    break;
                }
                case MapSign.Sunken:
                    // (an anchor)
                    ci.DrawArc(m + k * new Vector2(0f, -4.6f), 1.8f * k, 0f, Mathf.Tau, 12, UiTheme.Brown, 1.4f * k, true);
                    ci.DrawLine(m + k * new Vector2(0f, -2.8f), m + k * new Vector2(0f, 6f), UiTheme.Brown, 1.8f * k, true);
                    ci.DrawLine(m + k * new Vector2(-3f, -0.8f), m + k * new Vector2(3f, -0.8f), UiTheme.Brown, 1.6f * k, true);
                    ci.DrawArc(m + k * new Vector2(0f, 0.8f), 5.2f * k, 0.25f, Mathf.Pi - 0.25f, 16, UiTheme.Brown, 1.8f * k, true);
                    break;
                case MapSign.Hold:
                {
                    // (a gatehouse between two towers, a fire in its arch)
                    var stone = new Color("#8d8079");
                    foreach (int sd in new[] { -1, 1 })
                    {
                        ci.DrawRect(new Rect2(m + k * new Vector2(sd * 4.7f - 1.6f, -4.5f), k * new Vector2(3.2f, 10f)), stone);
                        ci.DrawRect(new Rect2(m + k * new Vector2(sd * 4.7f - 2f, -6.4f), k * new Vector2(4f, 2.2f)), UiTheme.Brown);
                    }
                    ci.DrawRect(new Rect2(m + k * new Vector2(-3.4f, -2.6f), k * new Vector2(6.8f, 8.1f)), stone);
                    ci.DrawRect(new Rect2(m + k * new Vector2(-1.9f, 1.4f), k * new Vector2(3.8f, 4.1f)), new Color("#e08a2e"));
                    ci.DrawCircle(m + k * new Vector2(0f, 1.4f), 1.9f * k, new Color("#e08a2e"));
                    break;
                }
                case MapSign.Palace:
                {
                    // (a gold trident standing out of the waves, a pearl before its crossbar)
                    var gold = new Color("#c99a2e");
                    ci.DrawLine(m + k * new Vector2(0f, 6f), m + k * new Vector2(0f, -7.5f), gold, 1.8f * k, true);
                    ci.DrawArc(m + k * new Vector2(0f, -6.4f), 4.2f * k, 0.1f, Mathf.Pi - 0.1f, 12, gold, 1.7f * k, true);
                    foreach (int sd in new[] { -1, 1 })
                    {
                        ci.DrawLine(m + k * new Vector2(sd * 4.2f, -5.8f), m + k * new Vector2(sd * 4.4f, -10f), gold, 1.6f * k, true);
                        ci.DrawColoredPolygon(new[] { m + k * new Vector2(sd * 4.4f - 1.3f, -9.4f), m + k * new Vector2(sd * 4.4f, -12f), m + k * new Vector2(sd * 4.4f + 1.3f, -9.4f) }, gold);
                    }
                    ci.DrawColoredPolygon(new[] { m + k * new Vector2(-1.5f, -10.6f), m + k * new Vector2(0f, -13.6f), m + k * new Vector2(1.5f, -10.6f) }, gold);
                    ci.DrawCircle(m + k * new Vector2(0f, -3.6f), 1.5f * k, new Color("#fdf8f0"));
                    ci.DrawArc(m + k * new Vector2(0f, -3.6f), 1.5f * k, 0f, Mathf.Tau, 10, new Color("#4fb5b3"), 0.8f * k, true);
                    foreach (float x in new[] { -3f, 3f }) ci.DrawArc(m + k * new Vector2(x, 9.2f), 3f * k, Mathf.Pi * 1.15f, Mathf.Pi * 1.85f, 8, new Color("#2f7fa8"), 1.8f * k, true);
                    break;
                }
                default:
                    ci.DrawCircle(m + k * new Vector2(0, 2.4f), 3.4f * k, UiTheme.Brown);
                    foreach (var toe in new[] { new Vector2(-4f, -1.6f), new Vector2(-1.4f, -4.2f), new Vector2(1.4f, -4.2f), new Vector2(4f, -1.6f) })
                        ci.DrawCircle(m + k * toe, 1.7f * k, UiTheme.Brown);
                    break;
            }
        }

        // What the map is put together from, one on top of the other, as the minimap is: every layer is drawn once, and again only
        // when what is on it changes; what moves (the train, you) is a layer of its own that is moved. To the graphics card each
        // circle, line and letter painted this frame is made anew, and the railway, the signs and the names painted all over every
        // frame took 6 ms of the processor on a fast computer.
        // All of it at once is still some hundred pieces for the card, so while the map is shut it is painted ahead, a piece or two a
        // frame (Ahead), and opening it only shows it.
        MinimapPiece sheetLayer, railLayer, peaksLayer, cavesLayer, train, ring, marksLayer, you, legend;
        Node2D valley;
        Pool<MinimapMark> signs;
        Pool<MapRing> rings;
        /// <summary>Layers to be painted again.</summary>
        readonly List<MinimapPiece> stale = new();
        /// <summary>Of the valley's signs, so many are put there by now (Ahead).</summary>
        int ahead;
        /// <summary>How often the features are asked for their marks (seconds): the valley is small on the sheet, a plan is not.</summary>
        const double ValleyEvery = 0.25, PlanEvery = 0.05;
        double since = double.MaxValue;
        (Vector2 Window, float Unit, string Lang, int Page, bool Tabs, int Seed, Texture2D Sheet) laid;
        int marked;
        // (the valley's sheet: its corner, its width and height on the screen; and the frame round it)
        Vector2 origin; float side, tall; Rect2 sheet;
        readonly List<(Vector2 At, string Name, int Size, Rect2 Box)> townNames = new();
        readonly List<(Vector2 At, List<string> Names, bool Ringed, MapSign Sign, Color? Tint, Vector2? Facing)> marks = new();
        readonly List<(Vector2 At, float R)> areas = new();
        /// <summary>Where you are on the sheet as the names were last laid out round it; where the ringed mark is.</summary>
        Vector2 youAt, ringAt;
        bool ringing;
        string said;
        readonly List<string> legendRows = new();
        float legendFoot;
        Font font;

        Vector2 ToMap(float x, float z) => origin + new Vector2((x + WorldLayout.HalfSize) / (2 * WorldLayout.HalfSize), (z - WorldLayout.MinZ) / (2 * WorldLayout.HalfSize)) * side;

        public override void _Ready()
        {
            font = GetThemeDefaultFont();
            MinimapPiece Add(Action<MinimapPiece> paint)
            {
                var p = new MinimapPiece { Paint = paint };
                AddChild(p);
                return p;
            }
            sheetLayer = Add(ci => { if (side <= 0f) return; if (Screen.Page == MapScreen.Valley) PaintSheet(ci); else PaintPlan(ci); });
            // (the valley's own, clear while one of the halls' pages is open)
            AddChild(valley = new Node2D());
            MinimapPiece Valley(Action<MinimapPiece> paint) { var p = new MinimapPiece { Paint = ci => { if (side > 0f) paint(ci); } }; valley.AddChild(p); return p; }
            railLayer = Valley(PaintWays);
            peaksLayer = Valley(PaintNames);
            cavesLayer = Valley(PaintCaves);
            train = Add(ci => { ci.DrawCircle(Vector2.Zero, 7f, new Color("#3b3330")); ci.DrawCircle(Vector2.Zero, 5f, new Color("#d9553f")); });
            ring = Add(ci => ci.DrawArc(Vector2.Zero, 15f, 0, Mathf.Tau, 40, UiTheme.Accent, 3f, true));
            rings = new Pool<MapRing>(this); signs = new Pool<MinimapMark>(this);
            marksLayer = Add(ci => { if (Screen.Page == MapScreen.Valley) PaintMarks(ci); else PaintPeople(ci); });
            you = Add(ci =>
            {
                // (pointing up; a little larger on a plan)
                float k = Screen.Page == MapScreen.Valley ? 1f : 1.13f;
                var arrow = new[] { k * new Vector2(0f, -13f), k * new Vector2(8f, 8f), k * new Vector2(0f, 4f), k * new Vector2(-8f, 8f) };
                ci.DrawColoredPolygon(arrow, Colors.White);
                ci.DrawPolyline(new[] { arrow[0], arrow[1], arrow[2], arrow[3], arrow[0] }, UiTheme.Ink, 2f, true);
            });
            legend = Add(PaintLegend);
        }

        /// <summary>The map opens: everything is looked up at once.</summary>
        public void Opened() { since = double.MaxValue; Step(0); }

        void Again(MinimapPiece p) { if (!stale.Contains(p)) stale.Add(p); }

        /// <summary>A frame with the map shut: what it would show is painted, a little at a time, so that it need not all be painted as it opens.</summary>
        public void Ahead()
        {
            var w = Screen.World;
            if (w.Mode != GameMode.Play || w.Loading || PlainMeshes.Unseen || Screen.HerePage != MapScreen.Valley || Screen.Glance() is not { } tex) return;
            Screen.TurnTo(MapScreen.Valley);
            LayValley(tex);
            if (stale.Count > 0) { stale[0].QueueRedraw(); stale.RemoveAt(0); return; }
            if (ahead < 0) return;
            if (ahead == 0) Gather();
            ahead += 2;
            PutSigns(ahead);
            if (ahead < marks.Count + areas.Count) return;
            ahead = -1;
            Marked();
        }

        /// <summary>A frame with the map open: what moves is moved, the rest drawn again where it changed.</summary>
        public void Step(double dt)
        {
            since += dt;
            if (Screen.Page == MapScreen.Valley) StepValley(); else StepPlan();
            ring.Modulate = ringing ? Colors.White : Colors.Transparent;
            if (ringing) { ring.Position = ringAt; ring.Scale = Vector2.One * (1f + 0.2f * Mathf.Sin(Time.GetTicksMsec() * 0.006f)); }
            foreach (var p in stale) p.QueueRedraw();
            stale.Clear();
        }

        /// <summary>The window, the page or the sheet is another one: all of it is drawn again, and the marks are asked for.</summary>
        bool Relaid(Texture2D tex)
        {
            var now = (GetViewportRect().Size, UiScale.Unit, Loc.Lang, Screen.Page, Screen.HerePage != MapScreen.Valley, WorldLayout.Seed, Sheet: tex);
            if (now == laid) return false;
            // (another sheet of the same world: all that is written over it stays as it is)
            bool same = now with { Sheet = null } == laid with { Sheet = null } && now.Page == MapScreen.Valley;
            laid = now;
            since = double.MaxValue;
            Again(sheetLayer);
            if (same) return false;
            bool onValley = now.Page == MapScreen.Valley;
            valley.Modulate = onValley ? Colors.White : Colors.Transparent;
            if (!onValley) { signs.Done(); rings.Done(); }
            marked = 0; said = null; ahead = 0;
            you.QueueRedraw();
            return true;
        }

        /// <summary>Lays the valley's page out for the window as it is.</summary>
        void LayValley(Texture2D tex)
        {
            if (Relaid(tex))
            {
                Again(railLayer); Again(peaksLayer); Again(cavesLayer);
                var vp = GetViewportRect().Size;
                // (side: the map's width on screen; it is taller than wide)
                side = Mathf.Min(vp.X - 90f, (vp.Y - 150f) / MapScreen.Aspect); tall = side * MapScreen.Aspect;
                // (under the halls' tabs, while they are there)
                origin = new Vector2((vp.X - side) * 0.5f, (vp.Y - tall) * 0.5f - (Screen.HerePage == MapScreen.Valley ? 14f : 6f));
                sheet = new Rect2(origin - new Vector2(10, 10), new Vector2(side + 20, tall + 20));
                townNames.Clear();
                foreach (var t in WorldLayout.Towns)
                {
                    var m = ToMap(t.Center.X, t.Center.Z) + new Vector2(0, -t.Radius / (2 * WorldLayout.HalfSize) * side - 8f);
                    string name = t.Port ? Loc.F("{0} (port)", t.Name) : t.Name;
                    int size = t.Authored ? 20 : 17;
                    float wide = font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X;
                    townNames.Add((m - new Vector2(wide * 0.5f, 0), name, size, new Rect2(m.X - wide * 0.5f, m.Y - size, wide, size + 4f)));
                }
            }
        }

        void StepValley()
        {
            LayValley(Screen.Glance());
            // the train, and you (an arrow the way you face)
            var cars = Screen.World.Feature<Trains.RailwayFeature>()?.Train?.Cars;
            train.Modulate = cars != null ? Colors.White : Colors.Transparent;
            if (cars != null) { var tp = cars[0].GlobalPosition; train.Position = ToMap(tp.X, tp.Z); }
            var pl = Screen.World.Player;
            var pp = (pl.Riding ?? (Node3D)pl).GlobalPosition;
            var pm = ToMap(pp.X, pp.Z);
            you.Modulate = Colors.White;
            you.Transform = MinimapPiece.Toward(new Vector2(-Mathf.Sin(pl.Facing), -Mathf.Cos(pl.Facing)), pm);

            if (since < ValleyEvery) return;
            since = 0;
            Gather();
            PutSigns(int.MaxValue);
            ahead = -1;
            Marked();
        }

        /// <summary>The signs and the rings round where something is to be, each a piece of its own, painted once (at most so many of them).</summary>
        void PutSigns(int most)
        {
            foreach (var (at, r) in areas) { if (most-- <= 0) break; rings.Next((int)MathF.Round(r * 4f)).Put(at, r); }
            foreach (var (at, _, _, sign, tint, facing) in marks)
            {
                if (most-- <= 0) break;
                var m = signs.Next(HashCode.Combine(MinimapMark.Key(sign, tint), facing != null));
                m.Size = 1f;
                if (facing is Vector2 f && f.LengthSquared() > 1e-6f) m.Put(at, sign, tint, MinimapMark.Point.Faces, f.Normalized()); else m.Put(at, sign, tint);
            }
            rings.Done(); signs.Done();
        }

        /// <summary>The names beside the signs, where they have changed, and what the signs mean.</summary>
        void Marked()
        {
            var pl = Screen.World.Player;
            var pp = (pl.Riding ?? (Node3D)pl).GlobalPosition;
            var pm = ToMap(pp.X, pp.Z);
            var hash = new HashCode();
            foreach (var (at, names, _, _, _, _) in marks) { Near(ref hash, at, 2f); foreach (var n in names) hash.Add(n); }
            // (the names keep off you: laid out again once you have gone some way)
            Near(ref hash, pm, 0.25f);
            hash.Add(Screen.Highlight);
            if (Another(hash.ToHashCode())) youAt = pm;
            bool Any(MapSign s) => marks.Exists(x => x.Sign == s);
            // (under the sheet, as wide as the window has room for; only the signs there are)
            Legend(new[] { Loc.T("M / Esc close"), Loc.T("You: arrow"), Any(MapSign.Player) ? Loc.T("Other players: figures") : null, Any(MapSign.Paw) ? Loc.T("Your pets: paws") : null, Any(MapSign.Clock) || Any(MapSign.Springs) || Any(MapSign.Rocket) || Any(MapSign.Gate) ? Loc.T("Built together: a dial, a pool, a burst of stars, a gate") : null, Any(MapSign.Wagon) ? Loc.T("Traders: wagons") : null, Any(MapSign.Shop) ? Loc.T("Gift shops: parcels") : null, Any(MapSign.Wheel) ? Loc.T("The cartwright, your carriages: wheels") : null, Any(MapSign.Cup) ? Loc.T("The record keeper: a cup") : null, Any(MapSign.Target) ? Loc.T("The archery range: a target") : null, Any(MapSign.Wing) ? Loc.T("The gliding contest: a wing") : null, Any(MapSign.Sled) ? Loc.T("The sled run: a sled") : null, Any(MapSign.Ring) ? Loc.T("Rings to ride through: gold rings") : null, Any(MapSign.Sunken) ? Loc.T("Sunken places: anchors") : null, Any(MapSign.Twinkle) ? Loc.T("Something to find: stars") : null, Any(MapSign.Rune) ? Loc.T("Rune stones: standing stones") : null, Any(MapSign.RuneHint) ? Loc.T("A rune stone somewhere here: ?") : null, Loc.T("Train: red dot"), Loc.T("Stations: white squares"), Loc.T("Cable car: dashed line"), Loc.T("Peaks: triangles"), Loc.T("Caves: dark arches"), Loc.F("Height lines: every {0:0} m", MapScreen.ContourEvery), Loc.T("Blank: the storm at the world's end") }, origin.Y + tall + 34f);
        }

        /// <summary>A place as far as it matters to what is painted: to so many parts of a pixel.</summary>
        static void Near(ref HashCode hash, Vector2 at, float parts) { hash.Add((int)MathF.Round(at.X * parts)); hash.Add((int)MathF.Round(at.Y * parts)); }

        /// <summary>The marks are others than those painted: they are painted again.</summary>
        bool Another(int now)
        {
            if (now == marked) return false;
            marked = now;
            Again(marksLayer);
            return true;
        }

        /// <summary>What the signs mean, in lines as wide as the window has room for, the first with its foot here.</summary>
        void Legend(IEnumerable<string> parts, float foot)
        {
            string all = string.Join("\n", System.Linq.Enumerable.Where(parts, x => x != null));
            if (all == said && foot == legendFoot) return;
            said = all; legendFoot = foot;
            legendRows.Clear();
            float room = GetViewportRect().Size.X - 80f;
            foreach (var part in all.Split('\n'))
            {
                string longer = legendRows.Count == 0 ? part : legendRows[^1] + "      " + part;
                if (legendRows.Count > 0 && font.GetStringSize(longer, HorizontalAlignment.Left, -1, 16).X <= room) legendRows[^1] = longer;
                else legendRows.Add(part);
            }
            Again(legend);
        }

        void PaintLegend(CanvasItem ci)
        {
            float middle = GetViewportRect().Size.X * 0.5f;
            for (int i = 0; i < legendRows.Count; i++)
            {
                var at = new Vector2(middle - font.GetStringSize(legendRows[i], HorizontalAlignment.Left, -1, 16).X * 0.5f, legendFoot + i * 22f);
                ci.DrawStringOutline(font, at, legendRows[i], HorizontalAlignment.Left, -1, 16, 6, UiTheme.Ink);
                ci.DrawString(font, at, legendRows[i], HorizontalAlignment.Left, -1, 16, UiTheme.Cream);
            }
        }

        /// <summary>The valley's sheet with all on it that stays where it is: the railway, the cable car, the names, the peaks, the caves.</summary>
        void PaintSheet(CanvasItem ci)
        {
            // a frame, the painted world (bare paper till it is painted for the first time)
            ci.DrawRect(sheet, UiTheme.Cream);
            ci.DrawRect(sheet, UiTheme.Brown, false, 3f);
            if (laid.Sheet is Texture2D tex) ci.DrawTextureRect(tex, new Rect2(origin, new Vector2(side, tall)), false);
        }

        void PaintWays(CanvasItem ci)
        {
            // the railway (sleepers and rails), its stations
            var rail = WorldLayout.Rail;
            var hf = Screen.World.HF;
            if (rail.Points.Count > 2)
            {
                var pts = new List<Vector2>();
                for (float s = 0; s <= rail.Length; s += 6f) { var p = rail.At(s); pts.Add(ToMap(p.X, p.Z)); }
                pts.Add(pts[0]);
                ci.DrawPolyline(pts.ToArray(), new Color("#3b3330"), 4f, true);
                ci.DrawPolyline(pts.ToArray(), new Color("#f4eee0"), 1.4f, true);
                foreach (var (a, b) in hf.RailBridges)
                {
                    var bp = new List<Vector2>();
                    for (float s = a; s <= b; s += 3f) { var p = rail.At(s); bp.Add(ToMap(p.X, p.Z)); }
                    if (bp.Count > 1) ci.DrawPolyline(bp.ToArray(), new Color("#8a7f73"), 6f, true);
                }
                foreach (var st in rail.Stations)
                {
                    var m = ToMap(st.Center.X, st.Center.Z);
                    ci.DrawRect(new Rect2(m - new Vector2(6, 6), new Vector2(12, 12)), Colors.White);
                    ci.DrawRect(new Rect2(m - new Vector2(6, 6), new Vector2(12, 12)), new Color("#3b3330"), false, 2f);
                }
            }
            // the cable car: a dashed line up to the summit, a ring at each station
            if (Screen.World.Feature<CableCar.CableCarFeature>()?.Line is CableCar.CableLine cable)
            {
                Vector2 a = ToMap(cable.Bottom.X, cable.Bottom.Z), b = ToMap(cable.Top.X, cable.Top.Z);
                ci.DrawLine(a, b, new Color("#f4eee0"), 4f, true);
                ci.DrawDashedLine(a, b, new Color("#3b3330"), 2f, 6f);
                foreach (var m in new[] { a, b })
                {
                    ci.DrawCircle(m, 6f, new Color("#3b3330"));
                    ci.DrawCircle(m, 4f, new Color("#3b8f8a"));
                }
            }
        }

        void Label(CanvasItem ci, Vector2 at, string text, int size, Color ink)
        {
            var sz = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
            ci.DrawStringOutline(font, at - new Vector2(sz.X * 0.5f, 0), text, HorizontalAlignment.Left, -1, size, 6, new Color("#fbf3e0"));
            ci.DrawString(font, at - new Vector2(sz.X * 0.5f, 0), text, HorizontalAlignment.Left, -1, size, ink);
        }

        void PaintNames(CanvasItem ci)
        {
            // town names
            foreach (var (at, name, size, _) in townNames)
            {
                ci.DrawStringOutline(font, at, name, HorizontalAlignment.Left, -1, size, 6, new Color("#fbf3e0"));
                ci.DrawString(font, at, name, HorizontalAlignment.Left, -1, size, UiTheme.Ink);
            }
            // the mountains: the range's name along its foot, a little triangle on every peak with its name and height
            {
                Label(ci, ToMap(0, WorldLayout.MountainFront(0f) - 60f), Loc.T(WorldLayout.MountainsName), 19, new Color("#5b5f6b"));
                foreach (var pk in WorldLayout.Peaks)
                {
                    var m = ToMap(pk.At.X, pk.At.Z);
                    var tri = new[] { m + new Vector2(0, -8), m + new Vector2(7, 5), m + new Vector2(-7, 5) };
                    ci.DrawColoredPolygon(tri, pk.Index == 0 ? new Color("#d9553f") : new Color("#6b6f7b"));
                    ci.DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, UiTheme.Ink, 1.5f, true);
                    Label(ci, m + new Vector2(0, -12), $"{pk.Name}  {pk.Height:0} m", 14, UiTheme.Ink);
                }
            }
        }

        void PaintCaves(CanvasItem ci)
        {
            // the caves: a dark arch at each mouth, with its name
            if (Screen.World.Feature<Caves.CavesFeature>()?.Layout is Caves.CaveLayout caves)
                foreach (var cv in caves.Caves)
                {
                    var m = ToMap(cv.Foot.X, cv.Foot.Z);
                    // (each corner once: with one twice over the engine cannot always fill it)
                    var arch = new List<Vector2>();
                    for (int i = 0; i <= 8; i++) { float a = Mathf.Pi + i * Mathf.Pi / 8f; arch.Add(m + new Vector2(Mathf.Cos(a) * 6f, 4f + Mathf.Sin(a) * 8f)); }
                    ci.DrawColoredPolygon(arch.ToArray(), new Color("#2f3340"));
                    arch.Add(arch[0]);
                    ci.DrawPolyline(arch.ToArray(), new Color("#fbf3e0"), 1.5f, true);
                    Label(ci, m + new Vector2(0, 18), cv.Name, 12, new Color("#3b3f4b"));
                }
        }

        /// <summary>The features' marks (the pets' paws, Nerissa's shack, the other players), the one asked for ringed; marks of a
        /// kind that stand together share a sign and a label (but not players: each keeps their own colour and name).</summary>
        void Gather()
        {
            marks.Clear(); areas.Clear();
            float perMetre = side / (2f * WorldLayout.HalfSize);
            var halls = Screen.World.Feature<Dwarves.HallsFeature>();
            foreach (var f in Screen.World.Features)
                if (f is IMapMarks mm)
                    foreach (var mk in mm.MapMarks(Screen.World))
                    {
                        // (what stands in the dwarves' city is on its own pages; here it is all under one sign)
                        if (mk.Sign is not (MapSign.Player or MapSign.Hold) && halls?.In(mk.At) == true) continue;
                        var m = ToMap(mk.At.X, mk.At.Z);
                        // (somewhere within a ring: dashed round it)
                        if (mk.Area > 0f) areas.Add((m, Mathf.Max(mk.Area * perMetre, 15f)));   // (never lost behind the sign)
                        bool ringed = mk.Id != null && mk.Id == Screen.Highlight;
                        Vector2? facing = float.IsNaN(mk.Yaw) ? null : new Vector2(-Mathf.Sin(mk.Yaw), -Mathf.Cos(mk.Yaw));
                        int k = mk.Sign == MapSign.Player ? -1 : marks.FindIndex(x => x.Sign == mk.Sign && x.At.DistanceTo(m) < 16f);
                        if (k < 0) marks.Add((m, new List<string> { mk.Label }, ringed, mk.Sign, mk.Tint, facing));
                        else { if (!marks[k].Names.Contains(mk.Label)) marks[k].Names.Add(mk.Label); if (ringed) marks[k] = marks[k] with { Ringed = true }; }
                    }
            ringing = false;
            foreach (var x in marks) if (x.Ringed) { ringing = true; ringAt = x.At; }
        }

        /// <summary>The names beside the signs.</summary>
        void PaintMarks(CanvasItem ci)
        {
            var taken = new List<Rect2>();       // what the marks' labels keep off: the towns' names, the signs, each other
            foreach (var t in townNames) taken.Add(t.Box);
            foreach (var (m, _, _, _, _, _) in marks) taken.Add(new Rect2(m - new Vector2(11f, 11f), new Vector2(22f, 22f)));
            taken.Add(new Rect2(youAt - new Vector2(11f, 11f), new Vector2(22f, 22f)));
            // a name goes where there is room for it: the first of these places that is free, or else the freest
            void Name(string text, int size, Color ink, Color? edge, IEnumerable<Vector2> middles)
            {
                var sz = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
                float best = float.MaxValue; var at = new Rect2();
                foreach (var mid in middles)
                {
                    var r = new Rect2(mid - new Vector2(sz.X * 0.5f, size * 0.6f), new Vector2(sz.X, size * 1.2f));
                    // (rather over something than off the sheet)
                    float over = sheet.Encloses(r) ? 0f : 500f;
                    foreach (var t in taken) { var x = t.Intersection(r); over += x.Size.X * x.Size.Y; }
                    if (over < best) { best = over; at = r; }
                    if (over <= 0f) break;
                }
                taken.Add(at);
                var foot = at.Position + new Vector2(0f, size * 0.96f);
                if (edge is Color e) ci.DrawStringOutline(font, foot, text, HorizontalAlignment.Left, -1, size, 6, e);
                ci.DrawString(font, foot, text, HorizontalAlignment.Left, -1, size, ink);
            }
            foreach (var (m, names, ringed, _, _, _) in marks)
            {
                string label = string.Join(" · ", names.FindAll(n => !string.IsNullOrEmpty(n)));
                if (label.Length == 0) continue;
                int ls = ringed ? 15 : 12;
                float half = font.GetStringSize(label, HorizontalAlignment.Left, -1, ls).X * 0.5f;
                Name(label, ls, UiTheme.Ink, new Color("#fbf3e0"), new[] { m + new Vector2(0f, 20f), m + new Vector2(half + 15f, 0f), m - new Vector2(half + 15f, 0f), m - new Vector2(0f, 20f) });
            }
            // the coast's name, out at sea where nothing lies in its way
            {
                var along = new List<Vector2>();
                foreach (float x in new[] { 0f, -120f, 120f, -240f, 240f, -360f, 360f, -480f, 480f, -600f, 600f }) along.Add(ToMap(x, WorldLayout.CoastZ(x) + 125f));
                Name(WorldLayout.ShowRegion(WorldLayout.CoastName), 17, new Color("#eaf6fb"), null, along);
            }
        }
    }

    /// <summary>A dashed ring: something is somewhere within it.</summary>
    internal sealed partial class MapRing : Node2D
    {
        float r;
        public void Put(Vector2 at, float radius) { Position = at; if (radius != r) { r = radius; QueueRedraw(); } }
        public override void _Draw() { for (int d = 0; d < 24; d += 2) DrawArc(Vector2.Zero, r, Mathf.Tau * d / 24f, Mathf.Tau * (d + 1) / 24f, 4, new Color(UiTheme.Brown, 0.75f), 1.6f, true); }
    }
}
