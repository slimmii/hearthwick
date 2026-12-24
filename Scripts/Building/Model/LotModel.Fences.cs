// Fences on a lot, engine-free: a fence piece (or a gate) stands on a tile edge of the ground level, outside, where no
// wall is. A pen is a patch of open ground closed in all round by fences, gates and house walls; the animals the player
// leads into one stay there (Ambient/HerdingFeature.cs). Whether a gate stands open is kept here too, so it is saved with
// the lot.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public sealed class Fence
    {
        public bool Gate;
        /// <summary>A gate standing open (the player opens and closes it in the game).</summary>
        public bool Open;
        public int Color = -1;         // paint (Palette.Fabric), -1 = natural wood / leaf green
        /// <summary>"fence" (the picket fence) or "hedge". A gate is a picket gate in either.</summary>
        public string Style = "fence";
    }

    /// <summary>Open ground closed in by fences and walls.</summary>
    public sealed class Pen
    {
        public readonly HashSet<(int X, int Z)> Tiles = new();
        public readonly List<Edge> Gates = new();
    }

    public sealed partial class LotModel
    {
        public readonly Dictionary<Edge, Fence> Fences = new();

        /// <summary>Is this an edge of the ground level's grid (the lot's outline included)?</summary>
        public bool EdgeInGrid(Edge e) => e.Level == 0 && (e.Vertical
            ? e.X >= 0 && e.X <= W && e.Z >= 0 && e.Z < D
            : e.X >= 0 && e.X < W && e.Z >= 0 && e.Z <= D);

        /// <summary>A fence can stand on an edge of the ground level with open ground on both sides.</summary>
        public bool CanFence(Edge e)
        {
            if (!EdgeInGrid(e) || Rock) return false;
            var (a, b) = Sides(e);
            return a == 0 && b == 0;
        }

        public bool SetFence(Edge e, bool gate = false, int color = -1, string style = null)
        {
            if (!CanFence(e)) return false;
            if (Fences.TryGetValue(e, out var f)) { f.Gate = gate; if (!gate) f.Open = false; if (color >= -1) f.Color = color; if (style != null) f.Style = style; }
            else Fences[e] = new Fence { Gate = gate, Color = color, Style = style ?? "fence" };
            return true;
        }

        public bool RemoveFence(Edge e) => Fences.Remove(e);

        /// <summary>The four edges round a tile: front, back, left, right.</summary>
        public static IEnumerable<Edge> EdgesOf(int x, int z)
        {
            yield return new Edge(0, x, z, false);
            yield return new Edge(0, x, z + 1, false);
            yield return new Edge(0, x, z, true);
            yield return new Edge(0, x + 1, z, true);
        }

        /// <summary>The edges inside a rectangle of tiles (between two of its tiles) and the ones round it, each with the tile
        /// just outside.</summary>
        static (List<Edge> Inside, List<(Edge E, int X, int Z)> Round) RectEdges(Rect r)
        {
            var inside = new List<Edge>();
            var round = new List<(Edge, int, int)>();
            for (int z = r.Z; z < r.Z + r.D; z++)
                for (int x = r.X; x <= r.X + r.W; x++)
                {
                    var e = new Edge(0, x, z, true);
                    if (x == r.X) round.Add((e, x - 1, z)); else if (x == r.X + r.W) round.Add((e, x, z)); else inside.Add(e);
                }
            for (int z = r.Z; z <= r.Z + r.D; z++)
                for (int x = r.X; x < r.X + r.W; x++)
                {
                    var e = new Edge(0, x, z, false);
                    if (z == r.Z) round.Add((e, x, z - 1)); else if (z == r.Z + r.D) round.Add((e, x, z)); else inside.Add(e);
                }
            return (inside, round);
        }

        HashSet<(int X, int Z)> PenTiles()
        {
            var set = new HashSet<(int, int)>();
            foreach (var p in Pens()) set.UnionWith(p.Tiles);
            return set;
        }

        /// <summary>Draws a pen like a room: a fence round a rectangle of tiles (house walls close a pen as well). Where the
        /// rectangle overlaps or touches a pen that is there already the two become one: the fences between them go. A rectangle drawn
        /// wholly inside a pen divides it instead. Returns how many pieces were put up or taken away.</summary>
        public int FenceRect(Rect r, int color = -1, string style = null)
        {
            var pens = PenTiles();
            var (inside, round) = RectEdges(r);
            int n = 0;
            // drawn wholly inside a pen it divides it: a pen within the pen, fenced all round
            bool within = true;
            for (int z = r.Z; z < r.Z + r.D && within; z++)
                for (int x = r.X; x < r.X + r.W; x++)
                    if (!pens.Contains((x, z))) { within = false; break; }
            foreach (var e in inside) if (Fences.Remove(e)) n++;
            foreach (var (e, x, z) in round)
            {
                if (!within && pens.Contains((x, z))) { if (Fences.Remove(e)) n++; }
                else if (!Fences.ContainsKey(e) && SetFence(e, false, color, style)) n++;
            }
            return n;
        }

        /// <summary>Does this edge stop an animal: a wall, a fence, a gate (an open one only when openGatesPass is false)?</summary>
        public bool Barrier(Edge e, bool openGatesPass = true)
        {
            if (Fences.TryGetValue(e, out var f)) return !(f.Gate && f.Open && openGatesPass);
            return IsWall(e);
        }

        /// <summary>Every pen of the lot: the patches of open ground you cannot leave without crossing a fence, a gate or a wall.</summary>
        public List<Pen> Pens()
        {
            var pens = new List<Pen>();
            if (Fences.Count == 0) return pens;
            var seen = new bool[W * D];
            var queue = new Queue<(int X, int Z)>();
            for (int sz = 0; sz < D; sz++)
                for (int sx = 0; sx < W; sx++)
                {
                    if (seen[sz * W + sx] || RoomAt(0, sx, sz) != 0) continue;
                    var pen = new Pen();
                    bool closed = true, fenced = false;
                    seen[sz * W + sx] = true;
                    queue.Enqueue((sx, sz));
                    while (queue.Count > 0)
                    {
                        var (x, z) = queue.Dequeue();
                        pen.Tiles.Add((x, z));
                        foreach (var (e, nx, nz) in new[] { (new Edge(0, x, z, false), x, z - 1), (new Edge(0, x, z + 1, false), x, z + 1), (new Edge(0, x, z, true), x - 1, z), (new Edge(0, x + 1, z, true), x + 1, z) })
                        {
                            if (Fences.TryGetValue(e, out var f)) { fenced = true; if (f.Gate && !pen.Gates.Contains(e)) pen.Gates.Add(e); continue; }
                            if (IsWall(e)) continue;
                            if (!InBounds(nx, nz)) { closed = false; continue; }
                            if (seen[nz * W + nx]) continue;
                            seen[nz * W + nx] = true;
                            queue.Enqueue((nx, nz));
                        }
                    }
                    if (closed && fenced) pens.Add(pen);
                }
            return pens;
        }

        public Pen PenAt(int x, int z) => Pens().FirstOrDefault(p => p.Tiles.Contains((x, z)));

        /// <summary>Does something solid stand on this ground tile (a trough, a tree in a pot)?</summary>
        public bool SolidPropAt(int x, int z)
        {
            var p = PropAt(0, x, z, includeFlat: false);
            return p != null && PropInfos.Get(p.Id)?.Solid == true;
        }

        void CleanupFences()
        {
            foreach (var e in Fences.Keys.ToList()) if (!CanFence(e)) Fences.Remove(e);
        }

        /// <summary>Takes a rectangle out of the fences: the pieces in and round it go, and what is left of a pen it cut
        /// into is closed again along the cut.</summary>
        void EraseFences(Rect r)
        {
            var pens = PenTiles();
            var (inside, round) = RectEdges(r);
            foreach (var e in inside) Fences.Remove(e);
            foreach (var (e, x, z) in round)
            {
                if (pens.Contains((x, z)) && !r.Contains(x, z)) { if (!Fences.ContainsKey(e)) SetFence(e); }
                else Fences.Remove(e);
            }
        }
    }
}
