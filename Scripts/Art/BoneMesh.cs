// A mesh bent by bones that are placed by whoever moves it (a horse's frame, an animal's legs), without a Skeleton3D node: the
// places go straight to the renderer, one call a bone, and only in the frames it is posed. The mesh says for each vertex which
// bones it goes along with (MeshBuilder.Skin); a bone is where its joint is now and how it is turned from how it stands.
using System;
using Godot;

namespace Hearthwick.Art
{
    public sealed partial class BoneMesh : MeshInstance3D
    {
        Rid skeleton;
        Transform3D[] back;     // from how it stands to the bone's own frame

        /// <summary>rest: where the joints are in the mesh as it stands. box: all it ever gets to (it is not drawn beyond that).</summary>
        public BoneMesh Setup(Mesh mesh, ReadOnlySpan<Vector3> rest, Aabb box)
        {
            Mesh = mesh;
            CustomAabb = box;
            back = new Transform3D[rest.Length];
            for (int i = 0; i < rest.Length; i++) back[i] = new Transform3D(Basis.Identity, -rest[i]);
            Free_();
            skeleton = RenderingServer.SkeletonCreate();
            RenderingServer.SkeletonAllocateData(skeleton, rest.Length);
            for (int i = 0; i < rest.Length; i++) RenderingServer.SkeletonBoneSetTransform(skeleton, i, Transform3D.Identity);
            Attach();
            return this;
        }

        public void Place(int bone, in Transform3D at) { if (!PlainMeshes.Unseen) RenderingServer.SkeletonBoneSetTransform(skeleton, bone, at * back[bone]); }

        // (a MeshInstance3D without a Skeleton3D takes the renderer's skeleton off again whenever it enters the tree)
        void Attach() { if (skeleton.IsValid) RenderingServer.InstanceAttachSkeleton(GetInstance(), skeleton); }

        public override void _Notification(int what)
        {
            if (what == NotificationEnterTree) Attach();
            else if (what == NotificationPredelete) Free_();
        }

        void Free_()
        {
            if (!skeleton.IsValid) return;
            RenderingServer.FreeRid(skeleton);
            skeleton = default;
        }
    }
}
