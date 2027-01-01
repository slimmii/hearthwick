// What a lot takes of the graphics card's memory: its floors as they are built (walls, furniture, roofs) are some 11 MB, 1.5 GB for all
// lots of a grown world, and beyond FarFrom nobody sees any of it, for the far stand-in is drawn there. So a lot nobody is near puts
// them away, and has them made anew, off the main thread, when somebody comes (LotsFeature.Tick: the nearest first), well before
// they are to be seen. Who is there at once (a teleport) sees the stand-in up close till they are done. Only the meshes go: the
// doors, the collision, the seats and the lamps stay.
// A card whose memory is full is what one must never come to: the driver then keeps meshes in the computer's own memory, for as long
// as the game runs, and 60 frames a second become 8 (World/MeshMemory.cs).
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Building.Model;

namespace Hearthwick.Building
{
    public sealed partial class LotNode
    {
        /// <summary>From how near a lot's meshes are made, and how far off it puts them away (metres, from its corners).</summary>
        static readonly float FetchFrom = FarFrom + 100f, AwayFrom = FarFrom + 170f;
        /// <summary>So many lots have theirs made at once, when one is as near as that (metres: somebody has been put down among them); else one.</summary>
        public const int FetchMost = 3;
        public static readonly float Hurry = FarFrom * 0.6f;
        public static int Fetches { get; private set; }

        /// <summary>Its floors have no meshes: they are made when somebody comes near.</summary>
        public bool Away { get; private set; }
        /// <summary>What is being made (making) are only the meshes of a lot that had put them away.</summary>
        bool fetching;
        /// <summary>That went wrong: the stand-in stays till the lot is built anew.</summary>
        bool spoilt;
        /// <summary>The far stand-in's mesh once more, for up close, while the lot is away.</summary>
        MeshInstance3D stand;

        /// <summary>A lot that is about to be built for the first time: it need not make its floors' meshes where nobody is near.</summary>
        public void StartAway(Vector3 eye)
        {
            if (NoFar || Rock || Asleep || Editing) return;
            Away = !Within(eye, AwayFrom);
        }

        /// <summary>Is it to have its meshes made now (somebody is near, or in it)?</summary>
        public bool Wanted(Vector3 eye) => Away && !spoilt && making == null && (Editing || interior || Within(eye, FetchFrom));
        public float DistanceTo(Vector3 eye) => new Vector2(eye.X - Site.Center.X, eye.Z - Site.Center.Z).Length();

        /// <summary>Has its meshes made; StepSoon puts them there.</summary>
        public void Fetch(bool gently = false)
        {
            var of = Model.Clone();
            bool snowy = Snowy;
            fetching = true;
            changedSince = handed = false;
            Fetches++;
            making = Task.Run(() => BuildingMesher.Begin(of, snowy).Prepare(gently: gently));
        }

        /// <summary>The making is over, or something newer takes its place.</summary>
        void EndMaking()
        {
            making = null;
            if (fetching) Fetches--;
            fetching = false;
        }

        void Fetched(BuildingMeshes made)
        {
            Away = false;
            Put(made);
            made.Release();   // (its stand-in is there already)
            stand.Visible = false;
        }

        /// <summary>Puts the meshes away once nobody is near.</summary>
        void StepAway(Vector3 eye)
        {
            if (Away || NoFar || Rock || !farReady || farStale || making != null || lookMaking != null || Editing || interior || Within(eye, AwayFrom)) return;
            Away = true;
            var had = Held();
            ownLook = endedLook = null;
            foreach (var (w, c, f, p, r) in levelMeshes) w.Mesh = c.Mesh = f.Mesh = p.Mesh = r.Mesh = null;
            LetGo(had);
            ShowStand();
        }

        void ShowStand()
        {
            if (!Away || !farReady) return;
            if (stand == null)
            {
                float reach = FarFrom * 1.08f;
                AddChild(stand = new MeshInstance3D { Name = "Stand", Visible = false, VisibilityRangeEnd = reach });
                World.GraphicsFeature.BringIn(stand);
            }
            stand.Mesh = far.Mesh;
            stand.Visible = true;
        }

        void Put(BuildingMeshes meshes)
        {
            for (int l = 0; l < LotModel.MaxLevels; l++)
            {
                var lm = meshes.Levels[l];
                var (w, c, f, p, r) = levelMeshes[l];
                w.Mesh = lm.Walls; c.Mesh = lm.WallsCut; f.Mesh = lm.Floor; p.Mesh = lm.Props; r.Mesh = lm.Roof;
            }
        }

        // ---- meshes let go of: at once. Left to the garbage collector they stay on the card till it comes round, and a row of edits
        // leaves hundreds of megabytes there.

        /// <summary>All meshes of its floors: those that show, and those a look stands in for.</summary>
        HashSet<Mesh> Held()
        {
            var all = new HashSet<Mesh>();
            foreach (var look in new[] { Shown(), ownLook, endedLook })
                if (look != null)
                    foreach (var (w, c, f, p, r) in look)
                        foreach (var m in new[] { w, c, f, p, r })
                            if (m != null) all.Add(m);
            return all;
        }

        /// <summary>Frees what it held and holds no longer.</summary>
        void LetGo(HashSet<Mesh> had)
        {
            had.ExceptWith(Held());
            foreach (var m in had) m.Dispose();
        }
    }
}
