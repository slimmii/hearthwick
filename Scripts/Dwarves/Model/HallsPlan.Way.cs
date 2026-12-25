// The way from one place in the halls to another, for who finds their way there (Agents/Navigator.cs): along the streets, bridges and
// flights the people of the city stroll (Stops), and down the way in from the gate. Engine-free; Tests/ModelTest walks it.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.Dwarves.Model
{
    public sealed partial class HallsPlan
    {
        /// <summary>Before the gate, where one knocks; off on the court, where one is out of it; a place behind it (the world).</summary>
        public (float X, float Y, float Z) Knock { get { var q = Hold.ToWorld(0f, 1f); return (q.X, Hold.Ground, q.Z); } }
        public (float X, float Y, float Z) GateOut { get { var q = Hold.ToWorld(0f, -4f); return (q.X, Hold.Ground, q.Z); } }
        public (float X, float Y, float Z) GateIn { get { var q = Hold.ToWorld(0f, 8f); return (q.X, Floor + HubY, q.Z); } }

        List<(float X, float Y, float Z, List<int> Next)> net;

        List<(float X, float Y, float Z, List<int> Next)> Net()
        {
            if (net != null) return net;
            var l = Stops.Select(s => (s.X, s.Y, s.Z, new List<int>(s.Next))).ToList();
            var g = Local(GateIn.X, GateIn.Z);
            int last = -1;
            void Then(float x, float y, float z)
            {
                l.Add((x, y, z, new List<int>()));
                int i = l.Count - 1;
                if (last >= 0) { l[i].Item4.Add(last); l[last].Item4.Add(i); }
                last = i;
            }
            Then(g.X, HubY, g.Z);
            Then(0f, HubY, HubZ);
            Then(0f, HubY, HubZ + HubR + 1f);
            Then(0f, LandY, LandFrom - 1f);
            Then(0f, LandY, LandTo);
            Then(0f, 0f, StairTo);
            foreach (var s in Stops) if (s.Y == 0f && s.Z == 14f && MathF.Abs(s.X) < 6f) { l[last].Item4.Add(s.Index); l[s.Index].Item4.Add(last); }
            // at the foot of the stair to either side: the mine's yard (its forge, its overseer, the lift), the stall across the hall
            int foot = last;
            void From(params (float X, float Z)[] line) { last = foot; Then(0f, 0f, 9f); foreach (var (x, z) in line) Then(x, 0f, z); }
            From((-14f, 9f), (MinePlan.SmithX - 0.8f, MinePlan.SmithZ + 4.5f), (MinePlan.OverseerX - 0.8f, MinePlan.OverseerZ + 2.6f), (MinePlan.LiftX, MinePlan.LiftZ + 3.2f), (MinePlan.LiftX, MinePlan.LiftZ));
            From((14f, 9f), (MinePlan.DealerX, MinePlan.DealerZ + 3.4f));
            return net = l;
        }

        /// <summary>The way between two points of the halls (the world, both on the floor), the points themselves its ends.</summary>
        public List<(float X, float Y, float Z)> Way((float X, float Y, float Z) from, (float X, float Y, float Z) to)
        {
            var nodes = Net();
            // where one comes onto the net: the nearest point of any of its lines, what lies on another street counted as far
            (int A, int B, float X, float Y, float Z) On((float X, float Y, float Z) w)
            {
                var (x, z) = Local(w.X, w.Z);
                float y = w.Y - Floor, least = float.MaxValue;
                (int, int, float, float, float) best = default;
                for (int a = 0; a < nodes.Count; a++)
                    foreach (int b in nodes[a].Next)
                    {
                        if (b < a) continue;
                        var (p, q) = (nodes[a], nodes[b]);
                        float dx = q.X - p.X, dz = q.Z - p.Z, l2 = dx * dx + dz * dz;
                        float t = l2 < 1e-4f ? 0f : Math.Clamp(((x - p.X) * dx + (z - p.Z) * dz) / l2, 0f, 1f);
                        float ox = p.X + dx * t, oy = p.Y + (q.Y - p.Y) * t, oz = p.Z + dz * t;
                        float d = (ox - x) * (ox - x) + (oz - z) * (oz - z) + 36f * (oy - y) * (oy - y);
                        if (d < least) { least = d; best = (a, b, ox, oy, oz); }
                    }
                return best;
            }
            var s = On(from);
            var e = On(to);
            var way = new List<(float X, float Y, float Z)> { from };
            void Add(float x, float y, float z) { var p = ToWorld(x, z); way.Add((p.X, Floor + y, p.Z)); }
            Add(s.X, s.Y, s.Z);
            if (s.A != e.A || s.B != e.B)
            {
                float Far(int i, (int A, int B, float X, float Y, float Z) o) => MathF.Sqrt((nodes[i].X - o.X) * (nodes[i].X - o.X) + (nodes[i].Y - o.Y) * (nodes[i].Y - o.Y) + (nodes[i].Z - o.Z) * (nodes[i].Z - o.Z));
                var dist = new Dictionary<int, float> { [s.A] = Far(s.A, s), [s.B] = Far(s.B, s) };
                var came = new Dictionary<int, int>();
                var open = new PriorityQueue<int, float>();
                foreach (int i in new[] { s.A, s.B }) open.Enqueue(i, dist[i]);
                var done = new HashSet<int>();
                while (open.TryDequeue(out int i, out _))
                {
                    if (!done.Add(i)) continue;
                    foreach (int n in nodes[i].Next)
                    {
                        float d = dist[i] + Far(n, (0, 0, nodes[i].X, nodes[i].Y, nodes[i].Z));
                        if (dist.TryGetValue(n, out float had) && had <= d) continue;
                        dist[n] = d; came[n] = i;
                        open.Enqueue(n, d);
                    }
                }
                float Total(int i) => dist.TryGetValue(i, out float d) ? d + Far(i, e) : float.MaxValue;
                int at = Total(e.A) <= Total(e.B) ? e.A : e.B;
                var back = new List<int> { at };
                while (came.TryGetValue(at, out int p)) back.Add(at = p);
                back.Reverse();
                foreach (int i in back) Add(nodes[i].X, nodes[i].Y, nodes[i].Z);
            }
            Add(e.X, e.Y, e.Z);
            way.Add(to);
            return way;
        }
    }
}
