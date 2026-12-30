// Up and down the stairs of a house: the rest of the way finder knows one floor at a time (it asks what the ground of a place is like, and
// under a bedroom there is a kitchen). When one stands on an upper floor, or is to go to one, the way is the one its residents take
// (Building/Model/HomeNav.cs: room by room, by the doors and the stairs), walked with its heights as the dwarves' city is. It goes in
// legs: over the ground to the street before the house, then in and up; out of an upper floor down to the street, and on from there. A
// ladder on the way ends a leg too: into it, up or down it with the same key, and on from its end.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Villagers;
using Hearthwick.World;

namespace Hearthwick.Agents
{
    public sealed partial class Navigator
    {
        /// <summary>Where this leg of the way ends (null: at the goal).</summary>
        Vector3? legTo;
        /// <summary>The ladder at this leg's end, and whether one goes down it; how long one has been at it.</summary>
        Ladder ladder;
        bool ladderDown, ladderOn;
        float ladderT;
        int legs, drops;
        bool dropping;   // (let go of a ladder it had no business on: on from where it lands)
        bool home;   // (the way goes through a house, by its floors)
        const int MostLegs = 8;

        Vector3 Aim => legTo ?? Goal;

        /// <summary>The house with an upper floor under a point, or null.</summary>
        LotNode Upstairs(Vector3 p)
        {
            if (world.Feature<LotsFeature>() is not { } lots) return null;
            var at = new P2(p.X, p.Z);
            foreach (var l in lots.Lots)
                if (!l.Sea && !l.Asleep && WorldLayout.LotDist(at, l.Site) <= 0f && l.LevelAt(p) >= 1) return l;
            return null;
        }

        /// <summary>Plans a way that has to do with an upper floor. True: it is laid; false: over the ground (as far as the next leg goes).</summary>
        bool PlanHome()
        {
            legTo = null; ladder = null; ladderOn = home = false; ladderT = 0f;
            var from = Upstairs(Me);
            var lot = from ?? Upstairs(Goal);
            if (lot == null || world.Feature<ResidentsFeature>() is not { } residents) return false;
            if (++legs > MostLegs) { Finish(NavState.Failed, $"no way found through the house {lot.Site.Name}"); return true; }
            var nav = residents.NavOf(lot);
            int Node(Vector3 w) { var p = lot.WorldToLocal(w); return Nearest(nav, p); }
            Vector3 At(int n) { var p = nav.Pos(n); return lot.LocalToWorld(new Vector3(p.X, p.Y, p.Z)); }
            var goal = new P2(Goal.X, Goal.Z);
            if (from == null && WorldLayout.LotDist(new P2(Me.X, Me.Z), lot.Site) > 2.5f)
            {
                // (to the street before it, from wherever one comes)
                int door = Node(Goal);
                var s = nav.Search(door);
                int best = -1;
                foreach (int n in nav.Street) if (s.Cost[n] < float.MaxValue && (best < 0 || s.Cost[n] < s.Cost[best])) best = n;
                if (best < 0) { Finish(NavState.Failed, $"no stairs or no door leads there in {lot.Site.Name}"); return true; }
                legTo = At(best);
                return false;
            }
            string shut = $"no way there through the house {lot.Site.Name}: no stairs, or something stands before the door or the stairs";
            bool within = WorldLayout.LotDist(goal, lot.Site) <= 0f && Mathf.Abs(Goal.Y - lot.GroundY) < LotModel.MaxLevels * HomeNav.StoryH + 1f;
            // (from and to a place the rest of the house can be walked to from: between the furniture the net has pockets that one squeezes
            // into and out of, but it does not)
            var open = nav.Search(nav.Street[0]);
            bool On(int n, Vector3 p) => Mathf.Abs(At(n).Y - p.Y) < 1.2f;
            int start = Nearest(nav, lot.WorldToLocal(Me), n => open.Cost[n] < float.MaxValue && On(n, Me));
            if (start < 0) start = Nearest(nav, lot.WorldToLocal(Me), n => On(n, Me));
            if (start < 0) { Finish(NavState.Failed, shut); return true; }
            if (from == null && Flat(At(start) - Me) > 1.1f) { legTo = At(start); return false; }
            var way = nav.Search(start);
            int to = -1;
            bool pocket = false;
            if (within)
            {
                to = Nearest(nav, lot.WorldToLocal(Goal), n => way.Cost[n] < float.MaxValue && On(n, Goal));
                float off = to < 0 ? float.MaxValue : Flat(At(to) - Goal);
                // (downstairs the rest is for the grid, which knows what one can squeeze past)
                pocket = off > 1.1f && Goal.Y - lot.GroundY < 1.2f;
                if (off > 3f && !pocket || to < 0) { Finish(NavState.Failed, shut); return true; }
            }
            if (!within)
                foreach (int n in nav.Street)
                    if (way.Cost[n] < float.MaxValue && (to < 0 || way.Cost[n] + (At(n) - Goal).Length() < way.Cost[to] + (At(to) - Goal).Length())) to = n;
            var path = HomeNav.PathTo(way, to);
            if (path == null) { Finish(NavState.Failed, shut); return true; }
            var pts = path.ConvertAll(At);
            int rung = path.FindIndex(n => nav.Kind(n) == NavKind.Ladder);
            if (rung >= 0)
            {
                ladder = Ladders.All.Where(l => ReferenceEquals(l.Owner, lot)).OrderBy(l => Mathf.Min(l.Foot.DistanceTo(pts[rung]), l.Top.DistanceTo(pts[rung]))).FirstOrDefault();
                if (ladder == null) { Finish(NavState.Failed, "the ladder there cannot be climbed"); return true; }
                ladderDown = ladder.Top.DistanceTo(pts[rung]) < ladder.Foot.DistanceTo(pts[rung]);
                pts = pts.Take(rung).ToList();
                legTo = pts.Count > 0 ? pts[^1] : Me;
            }
            else if (!within || pocket) legTo = pts[^1];
            coarse = new List<P2> { new(Me.X, Me.Z) };
            heights = new List<float> { Me.Y };
            void Add(Vector3 p) { coarse.Add(new P2(p.X, p.Z)); heights.Add(p.Y); }
            foreach (var p in pts) Add(p);
            if (legTo == null) Add(Goal);
            if (coarse.Count < 2) Add(Me);
            coarseReached = home = true; planning = null;
            return true;
        }

        /// <summary>In a house: at the height of a point on the way, not on the floor over or under it.</summary>
        bool OnFloorOf(Vector3 p, Vector3 me) => !home || Mathf.Abs(p.Y - me.Y) < 0.7f;

        /// <summary>The steps through a house are the points of the way themselves, from the one after where one is: its net already goes
        /// round what stands there, and a grid that knows one height for a place cannot tell a room from the one over it.</summary>
        void PlanSteps(Vector3 me)
        {
            fine.Clear(); fineIdx = 0;
            for (int i = NearestCoarse(me) + 1; i < coarse.Count; i++) fine.Add(new Vector3(coarse[i].X, heights[i], coarse[i].Z));
            fineFinal = fineReachedSub = subIsGoal = true;
        }

        /// <summary>The place in the house's net nearest to a point on its own floor, in the same room if it can be (on a ladder nobody stands).</summary>
        static int Nearest(HomeNav nav, Vector3 p, Func<int, bool> of = null)
        {
            int Room(float x, float z, int l)
            {
                int tx = Mathf.FloorToInt(x / HomeNav.Tile), tz = Mathf.FloorToInt(z / HomeNav.Tile);
                return nav.Model.InBounds(tx, tz) ? nav.Model.RoomAt(l, tx, tz) : 0;
            }
            int level = Mathf.Clamp(Mathf.RoundToInt(p.Y / HomeNav.StoryH), 0, LotModel.MaxLevels - 1), room = Room(p.X, p.Z, level);
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < nav.Count; i++)
            {
                if (nav.Kind(i) == NavKind.Ladder || of != null && !of(i)) continue;
                var q = nav.Pos(i);
                float d = (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z) + 9f * (q.Y - p.Y) * (q.Y - p.Y) + (Room(q.X, q.Z, q.Level) == room ? 0f : 9f);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>One got to where one was going: there, or at the end of a leg, from where the next begins.</summary>
        void Arrive(string why)
        {
            if (legTo == null) { Finish(NavState.Arrived, why); return; }
            fine.Clear(); fineIdx = 0;
            if (ladder == null) { probes.Clear(); Plan(); }
            else if (ladderT <= 0f) ladderT = 0.001f;   // (Climb takes over)
        }

        /// <summary>At a ladder: into it, and the same key till one is off it at its other end.</summary>
        bool Climb(float dt)
        {
            if (P.OnLadder != null && ladderT <= 0f)
            {
                // (caught a step early by the one it was going to: on with it; by another in passing: let go of it)
                if (ladder == P.OnLadder) ladderT = 0.001f;
                else
                {
                    if (++drops > 4) { Finish(NavState.Failed, "a ladder is in the way"); return true; }
                    Input.ActionPress(Names.Of(GameInput.Jump)); jumpHeld = dropping = true;
                    return true;
                }
            }
            if (dropping)
            {
                if (P.OnLadder == null && P.IsOnFloor()) { dropping = false; probes.Clear(); Plan(); }
                return true;
            }
            if (ladder == null || ladderT <= 0f) return false;
            ladderT += dt;
            if (P.OnLadder != null) ladderOn = true;
            else if (ladderOn && P.IsOnFloor()) { Release(); probes.Clear(); Plan(); return true; }
            if (ladderT > 14f) { Finish(NavState.Failed, "could not get up or down the ladder"); return true; }
            if (P.OnLadder == null)
            {
                var to = (ladderDown ? ladder.Top : ladder.Foot) - Me; to.Y = 0f;
                if (to.Length() < 0.35f && !ladderDown) to = ladder.Facing;
                if (to.Length() > 0.02f) world.Cam.Yaw = Mathf.Atan2(-to.X, -to.Z);
                Input.ActionPress(Names.Of(GameInput.Walk));
            }
            Input.ActionPress(Names.Of(GameInput.Forward));
            return true;
        }
    }
}
