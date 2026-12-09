// The rig's parts get their meshes from RigMeshes: shared, and for the big ones with LODs made on worker threads. Until
// those are ready a part shows the plain mesh (the LODs' first level); SwapLods puts them in as they come.
// The eyes are small: past EyesRange they are less than a pixel at 1080p (the main camera's 60 degrees), so they are
// left out there (a draw call less per figure); the creator's and the portraits' cameras are always close.
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        /// <summary>Parts still showing their plain mesh, and the task that gives the one with LODs.</summary>
        readonly List<(MeshInstance3D Part, Task<ArrayMesh> Lods)> lodsDue = new();

        /// <summary>The parts' LOD bias: a coarser level only where it is off by under half a pixel (at the viewport's
        /// threshold of one), so even close-ups stay as they were to the pixel but for a few edges.</summary>
        const float PartLodBias = 2f;

        /// <summary>How far the eyes show (metres; with EyesMargin of hysteresis), at Scale 1. An eye is about 5 cm.</summary>
        const float EyesRange = 75f, EyesMargin = 5f;

        void SwapLods()
        {
            for (int i = lodsDue.Count - 1; i >= 0; i--)
            {
                var (part, task) = lodsDue[i];
                if (!task.IsCompleted) continue;
                lodsDue.RemoveAt(i);
                if (task.IsCompletedSuccessfully && task.Result != null && IsInstanceValid(part)) part.Mesh = task.Result;
            }
        }
    }
}
