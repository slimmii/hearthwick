// Where somebody who comes to this player is put down (their AI players, Agents/CrewFeature.cs): beside them, on the floor they stand on,
// with no wall in between; else the nearest place to stand (WayOut: from a boat the bank, from the train the ground by the track); in
// open water beside them in it; and with none of that (high in the air, on the rope of the cable car) where they last stood.
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        Vector3? stoodAt;

        /// <summary>To be called now and then: remembers where one last stood on one's own feet.</summary>
        public void NoteStand()
        {
            if (Riding == null && Spirit == null && Carried == null && !Fainted && !Swimming && IsOnFloor()) stoodAt = GlobalPosition;
        }

        /// <summary>A place for somebody else by this player, and the way they face there (toward them); null where there is none. taken: somebody
        /// stands there. (Rays and shapes: not for every frame.)</summary>
        public (Vector3 At, float Yaw)? Company(Func<Vector3, bool> taken)
        {
            if (GameWorld.Current?.Terrain is not { } ground || Fainted) return null;
            var p = Here;
            bool under = UnderGround(p), afloat = Spirit == null && (Swimming || Diving || Riding is Boats.Boat);
            // (what carries them along is no place to put anybody down: a train, a cabin)
            bool firm = !afloat && !Gliding && !OnCliff && Riding is null or Horses.Horse or Carriages.Carriage;
            var at = (firm ? Near(p, taken) : null) ?? WayOut(p, Riding != null ? 3.2f : 0.6f, offTrack: true);
            if (at == null && afloat && !under && ground.WaterAt(p.X, p.Z) is var water && !float.IsNaN(water))
                for (int i = 0; i < 8 && at == null; i++)
                {
                    var q = p + new Vector3(Mathf.Cos(i * Mathf.Pi / 4f), 0f, Mathf.Sin(i * Mathf.Pi / 4f)) * 2.2f;
                    q.Y = water - FloatDepth;
                    if (ground.HeightAt(q) < q.Y && !taken(q) && !WorldLayout.Lost(q.X, q.Z)) at = q;
                }
            if (at == null && !under) { var down = new Vector3(p.X, ground.HeightAt(p), p.Z); if (down.Y < p.Y - 2f) at = WayOut(down, offTrack: true); }
            if (at == null && stoodAt is { } last && !WorldLayout.Lost(last.X, last.Z)) at = Near(last, taken) ?? last;
            if (at is not { } to) return null;
            var d = p - to;
            return (to, d.X * d.X + d.Z * d.Z > 0.01f ? Mathf.Atan2(-d.X, -d.Z) : Facing);
        }

        /// <summary>Where a train would run one over.</summary>
        static bool OnTrack(Vector3 p) => WorldLayout.RailDist(new P2(p.X, p.Z)) < 1.9f;

        /// <summary>Room for one more a step or two from p, on the same floor and in sight: before one rather than behind.</summary>
        Vector3? Near(Vector3 p, Func<Vector3, bool> taken)
        {
            var space = GetWorld3D().DirectSpaceState;
            using var q = new PhysicsShapeQueryParameters3D { Shape = capsule, CollisionMask = CollisionMask | Terrain.LayerCreature, Margin = 0.02f, Exclude = new Godot.Collections.Array<Rid> { GetRid() } };
            for (float r = 1.5f; r < 4.5f; r += 0.7f)
                for (int i = 0; i < 12; i++)
                {
                    // (straight ahead would be in the way: a little to one side, then to the other, and so on round)
                    float a = Facing + (i / 2 + 0.8f) * (Mathf.Pi / 6.3f) * (i % 2 == 0 ? 1f : -1f);
                    var s = p + new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a)) * r;
                    if (!WorldLayout.Inside(s.X, s.Z, WorldLayout.EdgeMargin) || !UnderGround(p) && (WorldLayout.Lost(s.X, s.Z) || OnTrack(s))) continue;
                    if (!Rays.Hit(space, s + Vector3.Up * 1.3f, s + Vector3.Down * 1.3f, FloorMask, out var hit, out var normal) || normal.Y < 0.72f) continue;
                    if (Rays.Hit(space, p + Vector3.Up * 1f, hit + Vector3.Up * 1f, FloorMask, out _) || taken(hit)) continue;
                    if (!UnderGround(p) && GameWorld.Current.Terrain.WaterAt(hit.X, hit.Z) - hit.Y > 0.5f) continue;
                    var stand = hit + Vector3.Up * 0.06f;
                    q.Transform = new Transform3D(Basis.Identity, stand + Vector3.Up * 0.675f);
                    if (space.IntersectShape(q, 1).Count == 0) return stand;
                }
            return null;
        }
    }
}
