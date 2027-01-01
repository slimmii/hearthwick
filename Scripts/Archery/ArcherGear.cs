// What an archer carries: the bow in the left hand, its string drawn back with the right one, an arrow on it, a quiver on the back. Drawn
// for anybody in RigPose.Bow or BowDraw (ArcheryFeature.cs keeps one for each), from where their rig has its hands.
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;

namespace Hearthwick.Archery
{
    public sealed partial class ArcherGear : Node3D
    {
        /// <summary>How far behind the grip the string hangs.</summary>
        public const float StringRest = ArcheryMeshes.StringAt;

        public CharacterRig Rig;
        /// <summary>Which feathers their arrows have (ArcheryMeshes.Feathers).</summary>
        public int Feathers;
        MeshInstance3D bow, up, down, arrow, quiver;
        static Mesh bowMesh, stringMesh, quiverMesh;
        static readonly Mesh[] arrows = new Mesh[4];
        public static Mesh ArrowMesh(int feathers) => arrows[feathers] ??= ArcheryMeshes.Arrow(ArcheryMeshes.Feathers[feathers]).ToMesh();

        public override void _Ready()
        {
            TopLevel = true;
            MeshInstance3D Put(string name, Mesh m) { var n = new MeshInstance3D { Name = name, Mesh = m, TopLevel = true }; AddChild(n); return n; }
            bow = Put("Bow", bowMesh ??= ArcheryMeshes.Bow().ToMesh());
            stringMesh ??= ArcheryMeshes.String().ToMesh();
            up = Put("Up", stringMesh); down = Put("Down", stringMesh);
            arrow = Put("Arrow", ArrowMesh(Feathers));
            quiver = Put("Quiver", quiverMesh ??= ArcheryMeshes.Quiver().ToMesh());
            Step();
        }

        /// <summary>Where the arrow leaves the string (its nock), or would.</summary>
        public Transform3D Nock { get; private set; }

        public void Step()
        {
            if (!IsInstanceValid(Rig) || !Rig.IsInsideTree()) { Visible = false; return; }
            bool show = Rig.IsVisibleInTree();
            bow.Visible = up.Visible = down.Visible = quiver.Visible = show;
            arrow.Visible = show && Rig.BowEmpty <= 0f;
            if (!show) return;
            var at = Rig.BowNow(out float pulled);
            bow.GlobalTransform = at;
            var held = at * new Vector3(0f, 0f, pulled);
            float thin = at.Basis.Scale.X;
            foreach (int s in new System.ReadOnlySpan<int>(ends))
            {
                var tip = at * new Vector3(0f, s * ArcheryMeshes.Tip.Y, ArcheryMeshes.Tip.Z);
                var y = held - tip;
                var x = at.Basis.X.Normalized();
                (s > 0 ? up : down).GlobalTransform = new Transform3D(new Basis(x * thin, y, x.Cross(y.Normalized()) * thin), tip);
            }
            Nock = new Transform3D(at.Basis, held + at.Basis.X * 0.012f);
            arrow.GlobalTransform = Nock;
            quiver.GlobalTransform = Rig.BackNow(new Vector3(0.05f, -0.02f, 0.11f), new Basis(Vector3.Back, -0.5f));
        }
        static readonly int[] ends = { 1, -1 };

        public override void _Process(double delta) => Step();

        /// <summary>For the gallery: one with a bow.</summary>
        internal static void Show(CharacterRig r) => r.AddChild(new ArcherGear { Rig = r });
    }
}
