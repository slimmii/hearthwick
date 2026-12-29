// A lot that changed while one plays (somebody's edit, here or in another game of the same world): its meshes are made off the main
// thread, handed to the card a few a frame, and only then does what stands there change, all at once. Made on the main thread, as
// a game that is loading may, a furnished house stops the game for 0.2 to 0.6 s, for everybody in the world and wherever they
// are, and a row of edits (somebody furnishing a room) held it at some 5 frames a second.
// Edits that come in meanwhile wait for the next round and are made in one go. The model is the new one at once, so whoever goes
// by the model (previews, what fits, what is saved and sent) sees no difference; who needs what is built of it (collision, seats)
// hears Events.LotBuilt. A paint or a piece of furniture tried on in build mode (ShowLook, HideProp) is made the same way.
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;

namespace Hearthwick.Building
{
    public sealed partial class LotNode
    {
        /// <summary>The meshes under way for the next Rebuild (null: none), and whether the model has changed since they were begun.</summary>
        Task<BuildingMeshes> making;
        bool changedSince, handed;

        /// <summary>Draws the lot as its model is now, as soon as that has been made: Rebuild without the stall.</summary>
        public void RebuildSoon()
        {
            Revision++;
            if (Asleep) return;
            KeepLook();
            if (making != null) { changedSince = true; return; }
            Make();
        }

        void Make()
        {
            changedSince = handed = false;
            // (the model goes on changing meanwhile)
            var of = Model.Clone();
            bool snowy = Snowy;
            bool away = Away;
            making = Task.Run(() => BuildingMesher.Begin(of, snowy).Prepare(leavesOnly: away));
        }

        /// <summary>Every frame: puts what is ready there, and stops handing meshes over at `until` (Stopwatch's time).</summary>
        public void StepSoon(long until)
        {
            StepLook(until);
            if (making == null || !making.IsCompleted) return;
            if (making.IsFaulted)
            {
                GD.PrintErr($"[lot] {Site.Id}: mesher failed: {making.Exception?.InnerException}");
                spoilt = fetching;
                EndMaking();
            }
            else
            {
                var made = making.Result;
                if (!handed && (fetching || !Away))
                {
                    while (!(handed = made.FinishNext()))
                        if (Stopwatch.GetTimestamp() > until) return;
                    return;   // (the rest has a frame of its own)
                }
                bool more = changedSince;
                if (fetching) { EndMaking(); Fetched(made); }
                else
                {
                    Rebuild(made);
                    Events.Emit(Events.LotBuilt, this);
                }
                changedSince = more;
            }
            if (changedSince) Make();
        }

        // ---- looks tried on

        /// <summary>A look under way: what is made of it, off the main thread, and what puts it there.</summary>
        Task<BuildingMeshes> lookMaking;
        Action<BuildingMeshes> lookPut;
        /// <summary>The look that was ended last, and in which frame: an edit in that same frame makes it true, so it stays till it is built.</summary>
        (Mesh Walls, Mesh Cut, Mesh Floor, Mesh Props, Mesh Roof)[] endedLook;
        ulong endedAt;

        void MakeLook(Func<BuildingMeshes> make, Action<BuildingMeshes> put) => (lookMaking, lookPut) = (Task.Run(make), put);

        void StepLook(long until)
        {
            if (lookMaking is not { IsCompleted: true } done) return;
            if (done.IsFaulted) GD.PrintErr($"[lot] {Site.Id}: mesher failed on a look: {done.Exception?.InnerException}");
            else
                while (!done.Result.FinishNext())
                    if (Stopwatch.GetTimestamp() > until) return;
            var put = lookPut;
            DropLook();
            if (!done.IsFaulted) put(done.Result);
        }

        void DropLook() { lookMaking = null; lookPut = null; }

        (Mesh, Mesh, Mesh, Mesh, Mesh)[] Shown() => levelMeshes.Select(t => (t.Walls.Mesh, t.Cut.Mesh, t.Floor.Mesh, t.Props.Mesh, t.Roof.Mesh)).ToArray();

        void Show((Mesh Walls, Mesh Cut, Mesh Floor, Mesh Props, Mesh Roof)[] look)
        {
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var (w, c, f, p, r) = levelMeshes[l];
                (w.Mesh, c.Mesh, f.Mesh, p.Mesh, r.Mesh) = look[l];
            }
        }

        /// <summary>The look on it is (nearly) how it will be: it stays until the edit is built.</summary>
        void KeepLook()
        {
            DropLook();
            var had = Held();
            if (endedLook != null && endedAt == Engine.GetProcessFrames()) Show(endedLook);
            endedLook = null;
            ownLook = null;
            hidden = 0;
            LetGo(had);
        }
    }
}
