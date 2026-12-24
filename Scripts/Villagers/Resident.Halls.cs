// The dwarves in the homes of Emberhold's halls (Dwarves/, a lot in the rock: LotNode.Rock) are residents like any other: the same
// day, the same beds and chairs. What is different is down here. Their rig is only made once somebody comes to the halls
// (Waits, Rise: ResidentsFeature.Halls.cs makes the parts off the main thread), they live only while a player is in there, and they
// stroll along the city's streets, over its bridges and up its flights (HallsPlan.Stops) in place of a town's waypoints.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.World;

namespace Hearthwick.Villagers
{
    public sealed partial class Resident
    {
        /// <summary>Not made yet: nobody has come to the halls.</summary>
        public bool Waits { get; private set; }
        /// <summary>They came while the game ran: they arrive at the front and walk in.</summary>
        public bool Newcomer;
        bool Rock => IsInstanceValid(Lot) && Lot.Rock;

        /// <summary>Makes one that waited, of parts made off the main thread.</summary>
        public void Rise(Dictionary<string, MeshBuilder> parts, ResidentsFeature feature)
        {
            if (!Waits) return;
            Waits = false;
            MakeBody(parts);
            Place(feature, Newcomer && !SharedWorld.Follower);
            Newcomer = false;
        }

        // ---- strolling

        static HallsPlan City => HallsPlan.Get(GameWorld.Current.HF);
        /// <summary>The stop they are at or on their way to, the one before; the legs of the way still to go (the world).</summary>
        int stop = -1, stopWas = -1;
        readonly Queue<Vector3> legs = new();
        /// <summary>On past the next stop without a pause.</summary>
        bool passing;

        /// <summary>A point of the city's frame in the world, each walking a little beside the others.</summary>
        Vector3 Beside(HallsPlan c, float x, float y, float z)
        {
            var p = c.ToWorld(x + ((Key & 7) - 3.5f) * 0.12f, z + ((Key >> 3 & 7) - 3.5f) * 0.12f);
            return new Vector3(p.X, c.Floor + y, p.Z);
        }

        Vector3 Beside(HallsPlan c, int i) { var s = c.Stops[i]; return Beside(c, s.X, s.Y, s.Z); }

        /// <summary>The street before their home: the point of its middle line straight out from the door, and the stop next to that.</summary>
        (Vector3 At, int Stop) Street(HallsPlan c)
        {
            var front = HomeFront;
            var (x, z) = c.Local(front.X, front.Z);
            int t = Math.Clamp(Mathf.RoundToInt((front.Y - c.Floor) / HallsPlan.Rise), 0, HallsPlan.Terraces - 1);
            float row = MathF.Sign(x) * (t == 0 ? 19f : HallsPlan.Face(t) - 6f);
            var near = c.Stops.Where(s => Mathf.Abs(s.X - row) < 0.1f && Mathf.Abs(s.Y - HallsPlan.Street(t)) < 0.1f).OrderBy(s => Mathf.Abs(s.Z - z)).First();
            return (Beside(c, row, HallsPlan.Street(t), z), near.Index);
        }

        /// <summary>The next leg through the city.</summary>
        void NextLeg()
        {
            var c = City;
            if (!homeward && (hops <= 0 || Evening(Hour))) GoHome(c);
            if (!homeward && legs.Count == 0)
            {
                if (stop < 0) { var (at, s) = Street(c); legs.Enqueue(at); legs.Enqueue(Beside(c, s)); stop = s; }
                else
                {
                    hops--;
                    var next = c.Stops[stop].Next;
                    var on = next.Count > 1 ? next.Where(n => n != stopWas).ToList() : next;
                    stopWas = stop;
                    stop = on[rnd.Next(on.Count)];
                    legs.Enqueue(Beside(c, stop));
                }
            }
            passing = homeward || legs.Count > 1 || rnd.NextDouble() < 0.72;
            strollTo = legs.Count > 0 ? legs.Dequeue() : HomeFront;
        }

        /// <summary>The shortest way home along the stops.</summary>
        void GoHome(HallsPlan c)
        {
            homeward = true;
            Doing = "heading home";
            legs.Clear();
            var (front, door) = Street(c);
            if (stop >= 0)
            {
                var from = new Dictionary<int, int> { [stop] = -1 };
                var open = new Queue<int>(new[] { stop });
                while (open.Count > 0 && !from.ContainsKey(door))
                {
                    int s = open.Dequeue();
                    foreach (int n in c.Stops[s].Next) if (from.TryAdd(n, s)) open.Enqueue(n);
                }
                var way = new List<int>();
                for (int s = from.ContainsKey(door) ? door : -1; s >= 0; s = from[s]) way.Add(s);
                way.Reverse();
                foreach (int s in way) legs.Enqueue(Beside(c, s));
            }
            legs.Enqueue(front);
            stop = stopWas = -1;
        }

        /// <summary>By day most of them are out and about when somebody comes to the city.</summary>
        bool PlaceOut()
        {
            if (!Rock || Evening(Hour) || Hour < WakeTime + 0.5f || rnd.NextDouble() > 0.62) return false;
            var c = City;
            legs.Clear();
            stopWas = rnd.Next(c.Stops.Count);
            stop = c.Stops[stopWas].Next[rnd.Next(c.Stops[stopWas].Next.Count)];
            Away = true;
            homeward = false;
            hops = 6 + rnd.Next(18);
            Act = ResidentAct.Stroll;
            Doing = "out for a stroll";
            strollTo = Beside(c, stop);
            GlobalPosition = Beside(c, stopWas).Lerp(strollTo, (float)rnd.NextDouble());
            Yaw = Mathf.Atan2(GlobalPosition.X - strollTo.X, GlobalPosition.Z - strollTo.Z);
            strollWaiting = false;
            Rig.Rotation = new Vector3(0, Yaw, 0);
            return true;
        }

        /// <summary>The ground under them on a stroll.</summary>
        float Ground(Vector3 p)
        {
            if (!Rock) return GameWorld.Current.Terrain.HeightAt(p);
            float y = City.FloorAt(p.X, p.Y, p.Z);
            return float.IsNaN(y) ? p.Y : y;
        }

        // ---- what they say (SpokenLine: a template and what goes into it)

        static readonly string[] SaidAtHome =
        {
            Loc.N("Welcome to {0}! Mind the soot."), Loc.N("My grandmother carved that wall. You can still see her chisel marks."), Loc.N("Solid rock over your head: the best roof there is."),
            Loc.N("Sit, sit! There's stew on the fire."), Loc.N("Too warm? Put your hand on the wall: cool as a cellar, all year round."),
        };
        static readonly string[] SaidOut =
        {
            Loc.N("Just stretching my legs. {0} is my home, you know!"), Loc.N("Mind the river. It's hotter than it looks."), Loc.N("There's free rock along the streets. Carve yourself a home!"),
            Loc.N("The big bridge is new. Only three hundred years old."), Loc.N("Have you really been out there, with nothing over your head? Brr!"), Loc.N("The gates open again! We hadn't had a visitor in ages."),
        };
        static readonly Dictionary<string, string[]> SaidOfTrade = new()
        {
            ["smith"] = new[] { Loc.N("Iron waits for nobody. Well, for a good mug it does."), Loc.N("Hear that? That's my hammer you'll be hearing tomorrow.") },
            ["brewer"] = new[] { Loc.N("The first barrel is for tasting. So is the second."), Loc.N("The secret of a good brew? Mushrooms. Don't tell anybody.") },
            ["miner"] = new[] { Loc.N("Tap the rock and listen: it tells you where to dig."), Loc.N("Found a crystal as big as my head today. Left it there. It looked happy.") },
            ["elder"] = new[] { Loc.N("I remember when this street was a crack in the rock."), Loc.N("The two founders dug the first hall by candlelight. Then they argued about the stairs.") },
            ["warden"] = new[] { Loc.N("All quiet on the streets. Just how I like it."), Loc.N("I keep the gate. It's mostly holding it open for people.") },
            ["baker"] = new[] { Loc.N("Stone-baked, every loaf. What else would we bake on?"), Loc.N("Fresh from the oven! The crust will see you through a winter.") },
        };

        List<(string, string)> SaidInHalls()
        {
            var l = (Away ? SaidOut : SaidAtHome).Select(s => (s, s.Contains("{0}") ? Lot.Site.Name : null)).ToList();
            if (Look.Dwarf && SaidOfTrade.TryGetValue(Look.Trade ?? "", out var own)) l.AddRange(own.Select(s => (s, (string)null)));
            return l;
        }
    }
}
