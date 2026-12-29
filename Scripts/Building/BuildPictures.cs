// The pictures on build mode's cards: every piece of furniture, kind of room, ready-made house, wall, floor, roof and fence
// as it is, in the colour picked, and the residents' faces. Each is built as in the game, stood in a little world of its own
// with the light of the pets' portraits (PetPortraits.Light), photographed once and kept. They are taken one after the other while
// the panel is open, each built off the main thread (a ready-made house takes a fifth of a second), so a page is there at once and its pictures come in after it. (Without a screen there are none.)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Characters;
using Hearthwick.Pets;
using Hearthwick.UI;

namespace Hearthwick.Building
{
    public sealed partial class BuildPictures : Node
    {
        /// <summary>What a picture is of: the thing (made off the main thread, but for what it gives back, which stands it there on the main one), from where it is looked at (a direction from it), how much of the frame it
        /// fills, and the box it is framed on (null: the meshes' own, or the Part of that).</summary>
        sealed record Shot(Func<Func<Node3D>> Make, Vector3 From, float Fill = 1f, Aabb? On = null, float Fov = 28f, Func<Aabb, Aabb> Part = null);

        static BuildPictures studio;
        static readonly Dictionary<string, ImageTexture> made = new();
        static readonly List<(string Key, Shot Shot)> queue = new();
        const int W = 256, H = 192;
        /// <summary>How high up the studio stands in its own world: over any sea's surface, or the shaders light a picture as
        /// if it hung under water while the camera is there.</summary>
        const float Up = 400f;

        SubViewport view;
        Camera3D cam;
        Node3D model;
        string taking;
        /// <summary>The next one, while it is being made.</summary>
        (string Key, Shot Shot, Task<Func<Node3D>> Made)? making;
        int wait;

        static readonly bool none = DisplayServer.GetName() == "headless";

        static Texture2D Get(string key, Func<Shot> shot)
        {
            if (none) return null;
            if (made.TryGetValue(key, out var t)) return t;
            // (an empty picture of the right size till it is taken: the card keeps its place)
            t = ImageTexture.CreateFromImage(Image.CreateEmpty(W, H, false, Image.Format.Rgba8));
            made[key] = t;
            queue.Add((key, shot()));
            return t;
        }

        public override void _EnterTree() => studio = this;
        public override void _ExitTree() { if (studio == this) studio = null; }

        public override void _Ready()
        {
            if (none) return;
            view = new SubViewport { OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(W, H), Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
            AddChild(view);
            PetPortraits.Light(view, UiTheme.Cream, clear: true);
            cam = new Camera3D { Current = true, Near = 0.05f, Far = 200f };
            view.AddChild(cam);
        }

        public override void _Process(double delta)
        {
            if (view == null) return;
            if (taking != null)
            {
                if (--wait > 0) return;
                using var img = view.GetTexture().GetImage();
                if (img != null && !img.IsEmpty() && BuildPictures.made.TryGetValue(taking, out var t))
                {
                    img.Convert(Image.Format.Rgba8);
                    t.Update(img);
                }
                taking = null;
                model?.QueueFree();
                model = null;
            }
            if (making == null)
            {
                if (queue.Count == 0 || GetParent() is Control { Visible: false }) return;
                // (the last asked for first: the page one is looking at)
                var (k, s) = queue[^1];
                queue.RemoveAt(queue.Count - 1);
                making = (k, s, Task.Run(s.Make));
            }
            var (key, shot, made) = making.Value;
            if (!made.IsCompleted) return;
            making = null;
            try { Stand(shot, made.GetAwaiter().GetResult()()); }
            catch (Exception e) { GD.PrintErr($"[pictures] {key}: {e.Message}"); model?.QueueFree(); model = null; return; }
            taking = key;
            wait = 2;
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }

        void Stand(Shot shot, Node3D thing)
        {
            model = thing;
            view.AddChild(model);
            var box = shot.On ?? Box(model);
            if (shot.Part != null) box = shot.Part(box);
            model.Position += Vector3.Up * Up;
            var mid = box.GetCenter() + Vector3.Up * Up;
            var dir = shot.From.Normalized();
            cam.Fov = shot.Fov;
            cam.LookAtFromPosition(mid + dir * 10f, mid, Vector3.Up);
            // as near as its corners stay in the frame
            var right = cam.GlobalBasis.X; var up = cam.GlobalBasis.Y;
            float tan = Mathf.Tan(Mathf.DegToRad(shot.Fov) * 0.5f), far = 0.5f;
            for (int i = 0; i < 8; i++)
            {
                var p = box.GetEndpoint(i) - box.GetCenter();
                float along = p.Dot(dir);
                far = Mathf.Max(far, along + Mathf.Abs(p.Dot(up)) / tan);
                far = Mathf.Max(far, along + Mathf.Abs(p.Dot(right)) / (tan * W / H));
            }
            cam.Position = mid + dir * far / shot.Fill;
        }

        static Aabb Box(Node n)
        {
            Aabb? all = null;
            void Walk(Node x, Transform3D at)
            {
                if (x is Node3D d) at *= d.Transform;
                if (x is MeshInstance3D { Mesh: not null } mi) { var a = at * mi.Mesh.GetAabb(); all = all is Aabb b ? b.Merge(a) : a; }
                foreach (var ch in x.GetChildren()) Walk(ch, at);
            }
            Walk(n, Transform3D.Identity);
            return all ?? new Aabb(-Vector3.One * 0.5f, Vector3.One);
        }

        // ---- what they are of

        /// <summary>Parts of a building, put together as LotNode does.</summary>
        static Func<Node3D> Stage(LotModel m, bool walls, bool cut, bool props, bool roof, bool snow = false)
        {
            var parts = new List<(Func<Mesh> Mesh, Transform3D At)>();
            var made = BuildingMesher.Staged(m, walls, cut, props, roof, snow, parts);
            return () =>
            {
                made.Finish();
                var n = new Node3D();
                foreach (var (mesh, at) in parts) n.AddChild(new MeshInstance3D { Mesh = mesh(), Transform = at });
                return n;
            };
        }

        public static Texture2D Prop(string id, int color) => Get($"prop|{id}|{color}", () => new Shot(() =>
        {
            var b = new MeshBuilder();
            PropMeshes.UnderSea = PropInfos.Get(id)?.Sea == true;
            PropMeshes.Build(b, id, color, 1);
            PropMeshes.UnderSea = false;
            Mesh mesh = null;
            var made = new BuildingMeshes();
            made.Later(b, x => mesh = x);
            made.Prepare();
            return () => { made.Finish(); return new MeshInstance3D { Mesh = mesh }; };
        }, new Vector3(0.62f, 0.62f, -1f), 0.94f, Part: PropInfos.Get(id)?.Ladder != true ? null : all =>
            // (all of a ladder is a thread on a card: the top of it)
            new Aabb(all.Position + Vector3.Up * all.Size.Y * 0.5f, all.Size * new Vector3(1, 0.5f, 1))));

        public static Texture2D Room(RoomType t) => Get($"room|{t.Id}", () => new Shot(() =>
        {
            var m = new LotModel(6, 5) { Sea = t.Sea, Rock = t.Rock };
            int id = m.AddRoom(0, new Rect(1, t.Rock ? 0 : 1, 4, 3), t.Id);   // (in the rock a room opens onto the street alone)
            Furnisher.Furnish(m, id, 11);
            return Stage(m, true, true, true, false);
        }, new Vector3(0.35f, 1.25f, -1f), 1.02f));

        public static Texture2D House(Template t, LotNode lot)
        {
            int w = lot.Model.W, d = lot.Model.D;
            bool sea = lot.Sea, snow = lot.Snowy, rock = lot.Rock;
            float over = lot.Model.WaterOver;
            Aabb on = default;
            return Get($"house|{t.Id}|{w}x{d}|{sea}|{snow}", () => new Shot(() =>
            {
                var m = new LotModel(w, d) { Sea = sea, WaterOver = over, Rock = rock };
                Templates.Apply(m, t.Id, 7);
                // (framed on the house, its garden running out of the picture; what stands inside is not seen)
                var tiles = Enumerable.Range(0, LotModel.MaxLevels).SelectMany(l => m.Rooms.Keys.SelectMany(r => m.TilesOf(r, l))).ToList();
                if (tiles.Count > 0)
                    on = new Aabb(new Vector3(tiles.Min(x => x.X), 0, tiles.Min(x => x.Z)) * BuildingDims.Tile, Vector3.Zero)
                        .Expand(new Vector3((tiles.Max(x => x.X) + 1) * BuildingDims.Tile, rock ? Dwarves.HoldMeshes.FrontTop : BuildingDims.FloorY(m.TopLevel + 1) + 1.6f, (tiles.Max(x => x.Z) + 1) * BuildingDims.Tile));
                m.Props.RemoveAll(p => m.RoomAt(p.Level, p.X, p.Z) != 0);
                return Stage(m, true, false, true, true, snow);
            }, new Vector3(0.55f, 0.5f, -1f), 1.1f, Part: all => on.Size == Vector3.Zero ? all : on));
        }

        /// <summary>A corner of a house to show a wall or a roof on.</summary>
        static LotModel Sample(bool sea, string wall, int color, bool door = true, bool rock = false)
        {
            var m = new LotModel(5, 4) { Sea = sea, Rock = rock };
            int z = rock ? 0 : 1;
            int id = m.AddRoom(0, new Rect(1, z, 3, 2), sea ? SeaStyle.Room : rock ? RockStyle.Room : "living", autoOpenings: false);
            var r = m.Rooms[id];
            if (wall != null) (r.WallStyle, r.WallColor) = (wall, color);
            if (door) m.SetOpening(new Edge(0, 2, z, false), "door");
            m.SetOpening(new Edge(0, 3, z, false), "window");
            return m;
        }

        public static Texture2D Wall(string style, int color, LotNode lot)
        {
            bool sea = lot.Sea;
            // (a stretch of bare wall and a window: a door's hood would hide what the wall is of)
            return Get($"wall|{style}|{color}", () => new Shot(() => Stage(Sample(sea, style, color, door: false, rock: lot.Rock), true, false, false, false), new Vector3(-0.45f, 0.28f, -1f), 1.18f,
                new Aabb(new Vector3(1.7f, 0.1f, lot.Rock ? -0.1f : 1.4f), new Vector3(4f, 2.7f, 0.4f))));
        }

        public static Texture2D Opening(string kind, int color, LotNode lot)
        {
            bool sea = lot.Sea;
            bool rock = lot.Rock;
            return Get($"opening|{kind}|{color}|{sea}|{rock}", () => new Shot(() =>
            {
                var m = Sample(sea, null, 0, rock: rock);
                m.Openings.Clear();
                m.SetOpening(new Edge(0, 2, rock ? 0 : 1, false), kind, null, color);
                return Stage(m, true, false, false, false);
            }, new Vector3(-0.3f, 0.2f, -1f), 1.02f, new Aabb(new Vector3(2.7f, 0.1f, rock ? -0.3f : 1.2f), new Vector3(2.1f, 2.75f, 0.5f))));
        }

        public static Texture2D Inside(string style, int color) => Get($"inside|{style}|{color}", () => new Shot(() =>
        {
            var m = new LotModel(5, 5) { Sea = Styles.ForSea(style) };
            int id = m.AddRoom(0, new Rect(1, 1, 3, 3), m.Sea ? SeaStyle.Room : "living", autoOpenings: false);
            var r = m.Rooms[id];
            r.InteriorStyle = style;
            if (color >= 0) r.InteriorColor = color;
            return Stage(m, true, false, false, false);
        }, new Vector3(0.6f, 0.12f, -1f), 1f, new Aabb(new Vector3(2.4f, 0.5f, 5.1f), new Vector3(1.6f, 1.9f, 0.3f)), 62f));

        public static Texture2D Floor(string style, int color) => Get($"floor|{style}|{color}", () => new Shot(() =>
        {
            var m = new LotModel(5, 5) { Sea = Styles.ForSea(style) };
            int id = m.AddRoom(0, new Rect(1, 1, 3, 3), m.Sea ? SeaStyle.Room : "living", autoOpenings: false);
            (m.Rooms[id].FloorStyle, m.Rooms[id].FloorColor) = (style, color);
            return Stage(m, false, false, false, false);
        }, new Vector3(0.3f, 1.3f, -0.8f), 1.5f, new Aabb(new Vector3(1.6f, 0.2f, 1.6f), new Vector3(4.3f, 0.05f, 4.3f))));

        /// <summary>close: the front slope from nearby, for what it is made of.</summary>
        public static Texture2D Roof(string shape, string material, int color, LotNode lot, bool close = false)
        {
            bool sea = lot.Sea;
            return Get($"roof|{shape}|{material}|{color}|{sea}|{close}", () => new Shot(() =>
            {
                var m = Sample(sea, null, 0);
                (m.RoofShape, m.RoofMaterial, m.RoofColor) = (shape, material, color);
                return Stage(m, true, false, false, true);
            }, new Vector3(0.7f, 0.75f, -1f), close ? 1.3f : 1.02f, Part: b => close ? new Aabb(new Vector3(b.GetCenter().X - 0.2f, BuildingDims.FloorY(1) - 0.2f, b.Position.Z), new Vector3(b.Size.X * 0.4f, 1.3f, b.Size.Z * 0.4f)) : b));
        }

        /// <summary>A run of fence or hedge, or a gate in one ("gate").</summary>
        public static Texture2D Fence(string kind, int color) => Get($"fence|{kind}|{color}", () => new Shot(() =>
        {
            var m = new LotModel(5, 3);
            for (int x = 1; x < 4; x++) m.SetFence(new Edge(0, x, 1, false), kind == "gate" && x == 2, color, kind == "hedge" ? "hedge" : "fence");
            return Stage(m, false, false, true, false);
        }, new Vector3(0.35f, 0.45f, -1f), 1.1f));

        public static Texture2D Face(Appearance look)
        {
            string json = look.ToJson().ToJsonString();
            return Get($"face|{json}", () => new Shot(() =>
            {
                var parts = CharacterRig.Bake(look).GetAwaiter().GetResult();
                return () =>
                {
                    // (in a room of its own; it is put together once it is in the tree)
                    var n = new Node3D();
                    var rig = new CharacterRig { Still = true };
                    rig.Ready += () => rig.Build(look, parts);
                    n.AddChild(rig);
                    return n;
                };
            }, new Vector3(0.3f, 0.06f, -1f), 1f, Part: b => new Aabb(new Vector3(-0.3f, b.End.Y - 0.72f, -0.25f), new Vector3(0.6f, 0.74f, 0.5f))));
        }
    }
}
