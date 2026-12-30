// A piece of furniture one can do something with (Household/HouseholdFeature.cs; what: Model/Uses.cs).
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Household.Model;
using Hearthwick.Player;

namespace Hearthwick.Household
{
    public sealed class UseSpot : IInteractable
    {
        public readonly HouseholdFeature Feature;
        public readonly LotNode Lot;
        public readonly Prop Prop;
        public readonly PropInfo Info;
        public readonly Use Use;
        /// <summary>The furniture's place in the world (its frame, on the floor; its front looks along -Z).</summary>
        public readonly Transform3D At;
        readonly HashSet<int> rooms;

        public UseSpot(HouseholdFeature f, LotNode lot, Prop p, Use u)
        {
            Feature = f; Lot = lot; Prop = p; Use = u;
            Info = PropInfos.Get(p.Id);
            var local = BuildingMesher.PropTransform(lot.Model, p);
            At = new Transform3D(new Basis(Vector3.Up, lot.GlobalRotation.Y) * local.Basis, lot.LocalToWorld(local.Origin));
            rooms = lot.Model.FootprintTiles(p).Select(t => lot.Model.RoomAt(p.Level, t.X, t.Z)).ToHashSet();
        }

        public string LotId => Lot.Site.Id;
        public string Key => LotId + ":" + Prop.Uid;
        public string Name => Loc.T(Info.Name);
        /// <summary>Lies on the floor: only offered when nothing that stands is.</summary>
        public bool Low => Info.Flat && !Info.Sea || Prop.Id == "sand_dollar_rug";
        public bool Out => Feature.State.IsOut(LotId, Prop.Uid);
        /// <summary>What the key does now (English).</summary>
        public string Does => Use.Kind switch
        {
            UseKind.Fire when Out => Loc.N("Light the fire"),
            UseKind.Lamp when Out => Loc.N("Light it"),
            _ => Use.Verb,
        };

        public Vector3 InteractPoint => At.Origin + Vector3.Up * 0.3f;
        public Vector3 MarkerPoint => At.Origin + Vector3.Up * (Mathf.Min(Info.Height, 2.1f) + 0.4f);
        public float InteractRadius => Low ? 1.1f : Info.W > 1 || Info.D > 1 ? 2.1f : 1.6f;
        public string InteractPrompt => $"{Name}: {Loc.T(Does)}";
        public string InteractTitle => Name;
        public string InteractVerb => Loc.T(Does);
        public bool WhileRiding => Use.Kind == UseKind.Fodder;
        public bool CanInteract(PlayerCharacter p) => Feature.Offers(this, p);
        public void Interact(PlayerCharacter p) { if (Feature.Begin(this) is string why) GameWorld.Current.Toast(Loc.T(why)); }

        /// <summary>Where somebody who comes from a place stands to use it: before it, else beside or behind it, on the side one can get to
        /// (Building/Model/HomeNav.cs), in the same room; a rug: on it. Null: nowhere.</summary>
        public Vector3? Stand(HomeNav nav, Vector3 from)
        {
            if (Low) return At.Origin + Vector3.Up * 0.05f;
            var here = Lot.WorldToLocal(from);
            var reached = nav.Search(nav.Nearest(here.X, here.Y, here.Z));
            // (from between the furniture, where the net has a pocket: as from the street)
            if (reached.Cost[nav.Street[0]] >= float.MaxValue) reached = nav.Search(nav.Street[0]);
            Vector3? any = null;
            for (int i = 0; i < 4; i++)
            {
                var turn = new Basis(Vector3.Up, new[] { 0f, 1f, -1f, 2f }[i] * Mathf.Pi / 2f);
                bool side = i is 1 or 2;
                float deep = (side ? Info.W : Info.D) * BuildingDims.Tile * 0.5f;
                int wide = side ? Info.D : Info.W;
                // (tile by tile along that side, the middle ones first)
                for (int k = 0; k < wide; k++)
                {
                    int step = (k + 1) / 2 * (k % 2 == 0 ? 1 : -1);
                    float along = (step + (wide % 2 == 0 ? 0.5f : 0f)) * BuildingDims.Tile;
                    if (Mathf.Abs(along) > wide * BuildingDims.Tile * 0.5f) continue;
                    var tile = At * (turn * new Vector3(along, 0f, -deep - BuildingDims.Tile * 0.5f));
                    if (!InRoom(tile + Vector3.Up * 0.1f)) continue;
                    var (x, z) = Lot.TileAt(tile);
                    int node = nav.TileNode(Prop.Level, x, z);
                    if (node < 0) continue;
                    var at = At * (turn * new Vector3(along * 0.6f, 0.05f, -deep - 0.45f));
                    if (new Vector2(at.X - At.Origin.X, at.Z - At.Origin.Z).Length() > InteractRadius - 0.1f) continue;
                    any ??= at;
                    if (reached.Cost[node] < float.MaxValue) return at;
                }
            }
            // (a chair stands before the desk: from beside it, a step in past it and reaching over)
            Vector3? near = null;
            float nd = InteractRadius + 0.75f, arm = InteractRadius - 0.3f;
            for (int n = 0; n < nav.Count; n++)
            {
                if (reached.Cost[n] >= float.MaxValue || nav.Kind(n) is NavKind.Ladder or NavKind.Stair) continue;
                var q = nav.Pos(n);
                if (q.Level != Prop.Level) continue;
                var at = Lot.LocalToWorld(new Vector3(q.X, q.Y, q.Z)) + Vector3.Up * 0.05f;
                float d = new Vector2(at.X - At.Origin.X, at.Z - At.Origin.Z).Length();
                if (d < nd && InRoom(at + Vector3.Up * 0.1f)) { nd = d; near = d <= arm ? at : at.Lerp(new Vector3(At.Origin.X, at.Y, At.Origin.Z), 1f - arm / d); }
            }
            return near ?? any;
        }

        /// <summary>Is a point in the room it stands in (or, out in the open, in no room)? Nobody reaches through a wall.</summary>
        public bool InRoom(Vector3 at)
        {
            int level = Lot.LevelAt(at);
            if (level < 0) return Prop.Level == 0 && rooms.Contains(0);
            var (x, z) = Lot.TileAt(at);
            return level == Prop.Level && rooms.Contains(Lot.Model.RoomAt(level, x, z));
        }
    }
}
