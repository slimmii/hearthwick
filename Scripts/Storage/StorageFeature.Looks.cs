// What stands on the showpieces, and the names on their brass plates (and the padlocks on the chests, PropMeshes.Lock.cs): the things as they are in the bag (BagArt), as large as
// their place has room for, under the lot's floor they stand on (so they come and go with it). Made when the camera comes
// near, one a frame, and taken away when it is gone. In the glass case it turns round slowly.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Storage.Model;
using Hearthwick.World;

namespace Hearthwick.Storage
{
    public sealed partial class StorageFeature
    {
        const float MakeWithin = 60f, KeepWithin = 80f, PlatesWithin = 18f;
        /// <summary>How much larger than life at most: a pearl is to be seen from across the room.</summary>
        const float MostGrown = 2.2f;

        sealed class Shown
        {
            public StoreSpot Spot;
            public string What;       // (what it was made of)
            public int Seen;          // (and whether that still holds was looked at when so much had changed: Revision)
            public Node3D Node;
            public List<Node3D> Turning = new();
        }

        static readonly bool Unseen = DisplayServer.GetName() == "headless";
        readonly Dictionary<string, Shown> shown = new();
        double turned;

        /// <summary>What a showpiece's look goes by.</summary>
        string LookOf(StoreSpot s) => !s.Shows ? $"{s.Lot.Revision}|{s.Lock?.Shut}" : $"{s.Lot.Revision}|" + string.Join(";", Stores.In(s.Key).Select(t => $"{t.At}:{t.Id}:{t.By}"));

        /// <summary>Does it look as it was made? What is in the stores changes only with Revision.</summary>
        bool StillSo(Shown v)
        {
            if (v.Seen == Revision) return true;
            if (v.What != LookOf(v.Spot)) return false;
            v.Seen = Revision;
            return true;
        }

        void Draw(float dt)
        {
            if (Unseen || world.Cam?.Camera is not Camera3D cam) return;
            var eye = cam.GlobalPosition;
            foreach (var (key, v) in shown)
            {
                bool gone = !IsInstanceValid(v.Node) || !IsInstanceValid(v.Spot.Lot);
                if (!gone && v.Spot.At.Origin.DistanceTo(eye) < KeepWithin && StillSo(v) && spots.TryGetValue(v.Spot.Lot, out var of) && of.Spots.Contains(v.Spot)) continue;
                if (IsInstanceValid(v.Node)) v.Node.QueueFree();
                shown.Remove(key);
                break;   // (the others in the next frames)
            }
            foreach (var (lot, (_, here)) in spots)
                foreach (var s in here)
                {
                    if (shown.ContainsKey(s.Key) || s.At.Origin.DistanceTo(eye) > MakeWithin || (s.Shows ? Stores.Empty(s.Key) : s.Lock == null) || lot.LevelNode(s.Prop.Level) is not Node3D floor) continue;
                    shown[s.Key] = Make(s, floor);
                    goto made;   // (one a frame)
                }
            made:
            turned = (turned + dt * 0.5) % Mathf.Tau;
            foreach (var v in shown.Values)
            {
                if (!IsInstanceValid(v.Node)) continue;
                bool there = v.Spot.Lot.HeldProp != v.Spot.Prop.Uid;   // (build mode's hand has the furniture)
                if (v.Node.Visible != there) v.Node.Visible = there;
                if (v.Turning.Count == 0 || !there || !Sight.Sees(v.Spot.At.Origin, 1f, 2f)) continue;
                foreach (var t in v.Turning) t.Rotation = new Vector3(0, (float)turned, 0);
            }
        }

        Shown Make(StoreSpot s, Node3D floor)
        {
            var root = new Node3D { Name = "Shown" + s.Prop.Uid, Transform = BuildingMesher.PropTransform(s.Lot.Model, s.Prop) };
            var v = new Shown { Spot = s, What = LookOf(s), Seen = Revision, Node = root };
            floor.AddChild(root);
            if (!s.Shows)
            {
                if (s.Lock is ChestLock l && PropMeshes.LockSpots.TryGetValue(s.Prop.Id, out var hangs))
                    root.AddChild(new MeshInstance3D { Name = "Padlock", Mesh = PropMeshes.Padlock(l.Shut), Position = hangs, VisibilityRangeEnd = KeepWithin });
                return v;
            }
            var places = PropMeshes.ShowSpots[s.Prop.Id];
            foreach (var t in Stores.In(s.Key))
            {
                if (t.At >= places.Length || BagArt.Make(t.Id) is not Node3D thing) continue;
                var place = places[t.At];
                var box = Box(thing);
                float wide = Mathf.Max(box.Size.X, box.Size.Z), high = Mathf.Max(box.End.Y, 0.01f);
                float k = Mathf.Min(MostGrown, Mathf.Min(place.High / high, place.Wide / Mathf.Max(wide, 0.01f)));
                var stand = new Node3D { Position = place.At };
                // (on its own middle, its foot on the cushion)
                thing.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * k), new Vector3(-box.GetCenter().X, -box.Position.Y, -box.GetCenter().Z) * k) * thing.Transform;
                foreach (var m in Meshes(thing)) m.VisibilityRangeEnd = KeepWithin;
                stand.AddChild(thing);
                root.AddChild(stand);
                if (s.Prop.Id == "show_case") v.Turning.Add(stand);
            }
            var plates = PropMeshes.ShowPlates[s.Prop.Id];
            for (int i = 0; i < plates.Length; i++)
            {
                var names = Stores.In(s.Key).Where(t => t.At % plates.Length == i && !string.IsNullOrEmpty(t.By)).OrderBy(t => t.At).Select(t => t.By).Distinct().ToList();
                if (names.Count > 0) root.AddChild(Plate(string.Join(" & ", names), plates[i].At, plates[i].Wide));
            }
            return v;
        }

        /// <summary>A name on a brass plate, as large as it fits.</summary>
        static Label3D Plate(string name, Vector3 at, float wide)
        {
            const int px = 48;
            float w = LotNode.SignFont.GetStringSize(name, HorizontalAlignment.Left, -1, px).X;
            return new Label3D
            {
                Text = name, Font = LotNode.SignFont, FontSize = px, PixelSize = Mathf.Min(0.00075f, wide * 0.86f / Mathf.Max(w, 1f)), Modulate = Palette.Hex("#4a2a12"), OutlineSize = 0, Shaded = true, DoubleSided = false,
                AlphaCut = Label3D.AlphaCutMode.OpaquePrepass, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Position = at + new Vector3(0, 0, -0.004f), RotationDegrees = new Vector3(0, 180, 0), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, VisibilityRangeEnd = PlatesWithin,
            };
        }

        static IEnumerable<MeshInstance3D> Meshes(Node n)
        {
            if (n is MeshInstance3D { Mesh: not null } m) yield return m;
            foreach (var c in n.GetChildren()) foreach (var x in Meshes(c)) yield return x;
        }

        static Aabb Box(Node3D n)
        {
            Aabb? all = null;
            void Walk(Node x, Transform3D at)
            {
                if (x is Node3D d) at *= d.Transform;
                if (x is MeshInstance3D { Mesh: not null } mi) { var a = at * mi.Mesh.GetAabb(); all = all is Aabb b ? b.Merge(a) : a; }
                foreach (var c in x.GetChildren()) Walk(c, at);
            }
            Walk(n, Transform3D.Identity);
            return all ?? new Aabb(Vector3.Zero, Vector3.One * 0.2f);
        }
    }
}
