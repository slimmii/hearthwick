// The mine for who works in it by themselves for a while (Agents/AgentJobs.Mine.cs): where to dig next (MinePlan.Prospect), the pickaxe swung at one
// block till it is out, and the lift. It does what the keys do, from where the player stands.
using System;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Dwarves.Model;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public sealed partial class MineFeature
    {
        public static readonly string[] Levels = { "gallery", "lower", "deep" };

        /// <summary>The level (0 to 2) the player stands on or is on the way down to.</summary>
        public int LevelHere
        {
            get
            {
                float y = Local(world.Player.GlobalPosition).Y;
                int best = 0;
                for (int f = 1; f < MP.Floors.Length; f++) if (Mathf.Abs(y - MP.FloorY(f)) < Mathf.Abs(y - MP.FloorY(best))) best = f;
                return best;
            }
        }
        /// <summary>Does the player stand on the floor of a level (a ramp is none)?</summary>
        public bool OnLevel(int f) => PlayerIn && Mathf.Abs(Local(world.Player.GlobalPosition).Y - MP.FloorY(f)) < 0.7f;

        /// <summary>Is there room in the bag for what one sees in a block?</summary>
        public bool RoomFor(int at) => plan.GemAt(at) is not (>= 0 and int g) || Bag.Bag.Room(MP.Gems[g].Item) > 0;
        /// <summary>Is there room for any gem that lies on a level at all?</summary>
        public bool RoomOn(int f)
        {
            for (int at = MP.At(0, MP.Floors[f], 0); at < MP.At(0, MP.Floors[f] + 1, 0); at++)
                foreach (var g in MP.Gems) if (g.In(plan.StoneAt(at)) > 0f && Bag.Bag.Room(g.Item) > 0) return true;
            return false;
        }

        /// <summary>What to break next on a level, from where the player is.</summary>
        public MineStep? Next(int f, Func<int, bool> no)
        {
            var me = Local(world.Player.GlobalPosition);
            var (i, _, k) = MP.CellAt(me.X, me.Y, me.Z);
            // (a gem in a block nobody has laid bare is not known: only what one sees is held against the bag)
            return plan.Prospect(i, k, MP.Floors[f], at => no(at) || plan.Bare(at) && !RoomFor(at));
        }

        /// <summary>Where one stands in a cell of the floor (the world).</summary>
        public Vector3 StandIn(int cell) { var (i, j, k) = MP.Cell(cell); return At(MP.X0 + (i + 0.5f) * MP.B, MP.Y0 + j * MP.B, MP.Z0 + (k + 0.5f) * MP.B); }
        public Vector3 MiddleOf(int block) => StandIn(block) + Vector3.Up * MP.B * 0.5f;
        /// <summary>Near enough to hit it?</summary>
        public bool Reaches(int block) => Off(block, Local(world.Player.GlobalPosition) + Vector3.Up * Chest) < Reach;
        public bool ThereIs(int block) => plan.Breakable(block);
        /// <summary>The pickaxe goes at this block, if one stands near enough, till it is out (-1: it rests).</summary>
        public void DigAt(int block) => told = block;
        public string GemIn(int block) => plan.GemAt(block) is >= 0 and int g ? MP.Gems[g].Item : null;

        /// <summary>Is the player in the cage as it stands?</summary>
        public bool PlayerInCage => InCage(Local(world.Player.GlobalPosition));
        /// <summary>Whether somebody who stands here is in the lift's cage, wherever that is.</summary>
        public bool CageHolds(Vector3 at) => plan != null && halls?.Plan != null && InCage(Local(at));
        /// <summary>The player rings for the lift at an end, or pulls the lever in it. Null, or why not (English).</summary>
        public string RingFor(int end) => Call(end);
        public string PullLever() => Pull();
    }
}
