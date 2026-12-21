// The living world between games (Core/SharedWorld.cs): the game that simulates it writes the train, the cable car, the horses, the rowboats, the farm
// animals, the dogs and the villagers near the other players as entity records (Net/Shared/Protocol.cs EntityRecord: kind, index,
// x, z and a few bytes of its own), only the ones that changed (and all of them now and then); the server passes each
// on to the players near it (a tame dog to everyone: it goes wherever its person goes), and their games hand them to the
// copies, which follow (Train.Follow, Horse.NetTo,
// Animal.NetTo, DogsFeature.NetDog, Villager.NetTo, Resident.NetTo). Things are found by their place in their feature's list, the same in every
// game: they all load the same world (the residents of the houses by their lot and uid, ResidentsFeature.KeyOf).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Trains;
using Hearthwick.Villagers;
using Hearthwick.World;

namespace Hearthwick.Net
{
    public sealed class EntitySync
    {
        readonly GameWorld world;
        readonly NetWriter pw = new();
        readonly Dictionary<long, (float X, float Z, byte[] Data, bool Everywhere)> last = new();
        readonly List<EntityRecord> outbox = new();
        readonly List<Vector3> near = new();

        public EntitySync(GameWorld w) { world = w; }

        /// <summary>Forget what was sent (a new game, or the others' games start over).</summary>
        public void Reset() => last.Clear();

        // ---- the game that simulates: out

        /// <summary>The records to send: everything near another player that changed since it was last sent (all: all of
        /// it), and the train.</summary>
        public List<EntityRecord> Collect(IEnumerable<Vector3> players, bool all)
        {
            outbox.Clear();
            near.Clear();
            near.AddRange(players);
            if (near.Count == 0) return outbox;

            if (world.Feature<RailwayFeature>()?.Train is Train t)
            {
                var stations = WorldLayout.Rail.Stations;
                var loco = t.Cars.Count > 0 ? t.Cars[0].GlobalPosition : Vector3.Zero;
                pw.Clear().Float(t.S).Half(t.Speed).Byte((byte)t.State).Half((float)Math.Min(t.Dwell, 600))
                    .Byte(Station(stations.IndexOf(t.AtStation))).Byte(Station(stations.IndexOf(t.NextStop)))
                    .Byte((byte)(t.Driven ? 1 : 0)).Int(t.DriverId);
                Add(EntityKind.Train, 0, loco, all);
            }
            // the cable car: where its timetable stands, and its cabins while someone drives them (CableCarFeature.Drive.cs)
            if (world.Feature<CableCar.CableCarFeature>() is CableCar.CableCarFeature cc && cc.Line != null)
            {
                cc.NetWrite(pw.Clear());
                Add(EntityKind.CableCar, 0, new Vector3(cc.Line.Bottom.X, 0, cc.Line.Bottom.Z), all);
            }
            if (world.Feature<HorsesFeature>() is HorsesFeature hf)
                for (int i = 0; i < hf.Horses.Count; i++)
                {
                    var h = hf.Horses[i];
                    var p = h.GlobalPosition;
                    if (h.Hopper != null || !Near(p)) continue;
                    pw.Clear().Float(p.Y).Half(Mathf.Wrap(h.Yaw, -Mathf.Pi, Mathf.Pi)).Half(h.Speed).Byte((byte)h.State);
                    Add(EntityKind.Horse, i, p, all);
                }
            // the rowboats nobody is in (one rowed goes with its rower's state: Net/RemotePlayer.cs)
            if (world.Feature<Boats.BoatsFeature>() is Boats.BoatsFeature bf)
                for (int i = 0; i < bf.Boats.Count; i++)
                {
                    var b = bf.Boats[i];
                    var p = b.GlobalPosition;
                    if (b.Rider != null || b.Puppet || !Near(p)) continue;
                    pw.Clear().Float(p.Y).Half(Mathf.Wrap(b.Yaw, -Mathf.Pi, Mathf.Pi)).Half(b.MoveSpeed);
                    Add(EntityKind.Boat, i, p, all);
                }
            if (world.Feature<AmbientFeature>() is AmbientFeature af)
                for (int i = 0; i < af.Animals.Count; i++)
                {
                    var a = af.Animals[i];
                    var p = a.Position;
                    // (one a player is in goes with their state: Hopping/)
                    if (a.Hopper != null || !Near(p)) continue;
                    pw.Clear().Float(p.Y).Half(Mathf.Wrap(a.Yaw, -Mathf.Pi, Mathf.Pi)).Half(a.Speed).Byte((byte)a.State)
                        .Int(a.LedBy?.NetId ?? 0).Byte((byte)(a.Away ? 1 : 0));
                    Add(EntityKind.Animal, i, p, all);
                }
            // (a tame one to every player, wherever it is: it goes along with its person, and a copy that only heard of it
            // near its player would sit where it was last seen, or where the world they joined put it)
            if (world.Feature<DogsFeature>() is DogsFeature df)
                for (int i = 0; i < df.Dogs.Count; i++)
                {
                    var d = df.Dogs[i];
                    var p = d.GlobalPosition;
                    if (d.Hopper != null || !(d.Tamed || Near(p))) continue;
                    pw.Clear().Float(p.Y).Half(Mathf.Wrap(d.Yaw, -Mathf.Pi, Mathf.Pi)).Half(d.Speed).Byte((byte)d.Pose).Byte(d.NetFlags)
                        .Int(d.Person?.NetId ?? 0);
                    Add(EntityKind.Dog, i, p, all, d.Tamed);
                }
            if (world.Feature<VillagersFeature>() is VillagersFeature vf)
                for (int i = 0; i < vf.All.Count; i++)
                {
                    var v = vf.All[i];
                    var p = v.GlobalPosition;
                    if (!Near(p)) continue;
                    pw.Clear().Float(p.Y).Half(Mathf.Wrap(v.Yaw, -Mathf.Pi, Mathf.Pi)).Half(v.Speed).Byte((byte)(v.Rig?.Pose ?? RigPose.Normal))
                        .Byte((byte)(v.AtHome ? 1 : 0));
                    Add(EntityKind.Villager, i, p, all);
                }
            if (world.Feature<ResidentsFeature>() is ResidentsFeature rf)
                foreach (var r in rf.All)
                {
                    var p = r.GlobalPosition;
                    if (r.Rig == null || !Near(p)) continue;
                    pw.Clear().Float(p.Y).Half(Mathf.Wrap(r.Yaw, -Mathf.Pi, Mathf.Pi)).Half(r.Speed).Byte((byte)r.Rig.Pose);
                    Add(EntityKind.Resident, r.Key, p, all);
                }
            return outbox;
        }

        static byte Station(int i) => i < 0 || i > 254 ? (byte)255 : (byte)i;

        bool Near(Vector3 p)
        {
            const float R2 = NetInfo.EntityRange * NetInfo.EntityRange;
            foreach (var q in near)
            {
                float dx = p.X - q.X, dz = p.Z - q.Z;
                if (dx * dx + dz * dz < R2) return true;
            }
            return false;
        }

        void Add(EntityKind kind, int id, Vector3 p, bool all, bool everywhere = false)
        {
            var e = new EntityRecord { Kind = kind, Id = id, X = MathF.Round(p.X, 2), Z = MathF.Round(p.Z, 2), Data = pw.Bytes(), Everywhere = everywhere };
            if (!all && last.TryGetValue(e.Key, out var was) && was.X == e.X && was.Z == e.Z && was.Everywhere == everywhere
                && was.Data.AsSpan().SequenceEqual(e.Data)) return;
            last[e.Key] = (e.X, e.Z, e.Data, everywhere);
            outbox.Add(e);
        }

        /// <summary>The records as messages that fit a packet.</summary>
        public static IEnumerable<byte[]> Pack(NetWriter w, List<EntityRecord> recs)
        {
            int i = 0;
            while (i < recs.Count)
            {
                int start = i, size = 5;
                while (i < recs.Count && (i == start || size + recs[i].Size <= NetInfo.EntityPacket)) size += recs[i++].Size;
                w.Begin(Msg.Entities).Int(i - start);
                for (int k = start; k < i; k++) recs[k].Write(w);
                yield return w.Bytes();
            }
        }

        // ---- a game that follows: in

        public void Apply(in EntityRecord e)
        {
            var r = NetReader.Bare(e.Data);
            switch (e.Kind)
            {
                case EntityKind.Train:
                {
                    var t = world.Feature<RailwayFeature>()?.Train;
                    if (t == null) return;
                    float s = r.Float(), speed = r.Half();
                    var state = (TrainState)r.Byte();
                    float dwell = r.Half();
                    var stations = WorldLayout.Rail.Stations;
                    int at = r.Byte(), next = r.Byte();
                    bool driven = r.Byte() != 0;
                    int driver = r.Int();
                    t.Follow(s, speed, state, dwell, at < stations.Count ? stations[at] : null, next < stations.Count ? stations[next] : null, driven, driver);
                    break;
                }
                case EntityKind.CableCar:
                    world.Feature<CableCar.CableCarFeature>()?.NetRead(r);
                    break;
                case EntityKind.Horse:
                {
                    var hs = world.Feature<HorsesFeature>()?.Horses;
                    if (hs == null || e.Id < 0 || e.Id >= hs.Count || hs[e.Id].Hopper != null) return;
                    float y = r.Float(), yaw = r.Half(), spd = r.Half();
                    hs[e.Id].NetTo(new Vector3(e.X, y, e.Z), yaw, spd, (HorseState)r.Byte());
                    break;
                }
                case EntityKind.Boat:
                {
                    var bs = world.Feature<Boats.BoatsFeature>()?.Boats;
                    if (bs == null || e.Id < 0 || e.Id >= bs.Count) return;
                    float y = r.Float(), yaw = r.Half(), spd = r.Half();
                    if (bs[e.Id].Rider == null && !bs[e.Id].Puppet) bs[e.Id].NetTo(new Vector3(e.X, y, e.Z), yaw, spd);
                    break;
                }
                case EntityKind.Animal:
                {
                    var an = world.Feature<AmbientFeature>()?.Animals;
                    if (an == null || e.Id < 0 || e.Id >= an.Count) return;
                    var a = an[e.Id];
                    if (a.Hopper != null) return;   // (a player is in it: it goes with them)
                    float y = r.Float(), yaw = r.Half(), spd = r.Half();
                    var st = (AnimalState)r.Byte();
                    int leader = r.Int();
                    byte flags = r.Byte();
                    a.NetTo(new Vector3(e.X, y, e.Z), yaw, spd, st);
                    a.LedBy = SharedWorld.ById(world.Player, leader);
                    if (a.Away != ((flags & 1) != 0)) a.Away = (flags & 1) != 0;
                    break;
                }
                case EntityKind.Dog:
                {
                    var df = world.Feature<DogsFeature>();
                    if (df == null || e.Id < 0 || e.Id >= df.Dogs.Count || df.Dogs[e.Id].Hopper != null) return;
                    float y = r.Float(), yaw = r.Half(), spd = r.Half();
                    var pose = (DogPose)r.Byte();
                    byte flags = r.Byte();
                    df.NetDog(df.Dogs[e.Id], new Vector3(e.X, y, e.Z), yaw, spd, pose, flags, r.Int());
                    break;
                }
                case EntityKind.Villager:
                {
                    var vs = world.Feature<VillagersFeature>()?.All;
                    if (vs == null || e.Id < 0 || e.Id >= vs.Count) return;
                    float y = r.Float(), yaw = r.Half(), spd = r.Half();
                    var pose = (RigPose)r.Byte();
                    vs[e.Id].NetTo(new Vector3(e.X, y, e.Z), yaw, spd, pose, (r.Byte() & 1) != 0);
                    break;
                }
                case EntityKind.Resident:
                {
                    // (found by lot and uid; one whose lot has not arrived yet is skipped)
                    var res = world.Feature<ResidentsFeature>()?.ByKey(e.Id);
                    if (res == null) return;
                    float y = r.Float(), yaw = r.Half(), spd = r.Half();
                    res.NetTo(new Vector3(e.X, y, e.Z), yaw, spd, (RigPose)r.Byte());
                    break;
                }
            }
        }
    }
}
