// Photographs of the city and the mine for the map (HallsFeature.Sheet.cs, MineFeature.Tools.cs; laid into the rock by MapPicture.cs): what
// stands there, seen straight from above by a second camera with everything over a height cut away. A photograph is a frame of the
// game's own: what is not drawn at the time (the city while one is in the mine, the insides of the homes) is put in for the three
// frames it takes, and people are left out by a layer of their own. One at a time, and only while the map asks for one.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.World;

namespace Hearthwick.Dwarves
{
    public sealed partial class HallsFeature
    {
        sealed class Shot { public Rect2 Shows; public float Px, Top, Deep; public TaskCompletionSource<Image> Done; }
        readonly Queue<Shot> shots = new();
        SubViewport booth;
        Camera3D above;
        int pose;

        /// <summary>Is a photograph being taken (the city, the homes' insides and the mine are drawn then, whoever is where)?</summary>
        public bool Posing => pose > 0;
        /// <summary>Is there something to photograph?</summary>
        public bool Pictured => !unseen && Built;

        /// <summary>What lies in a stretch of the city's frame (X along the hall, Y across it) under a height over its floor, so many pixels a
        /// metre, the way the map lies, and so far down. Where there is nothing it is see-through.</summary>
        internal Task<Image> Photograph(Rect2 shows, float px, float top, float deep)
        {
            var s = new Shot { Shows = shows, Px = px, Top = top, Deep = deep, Done = new TaskCompletionSource<Image>(TaskCreationOptions.RunContinuationsAsynchronously) };
            shots.Enqueue(s);
            return s.Done.Task;
        }

        /// <summary>A frame for it to be put in, one to draw it, one to fetch it.</summary>
        void StepPhoto()
        {
            if (pose == 0)
            {
                if (shots.Count == 0 || !Pictured) return;
                Pose(true);
                pose = 1;
                Aim(shots.Peek());
                return;
            }
            if (pose == 1) { booth.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; pose = 2; return; }
            Fetch(shots.Dequeue());
            if (shots.Count > 0) { Aim(shots.Peek()); booth.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; return; }
            pose = 0;
            Pose(false);
        }

        /// <summary>Brings it over from the graphics card, without waiting for it where the renderer can do so.</summary>
        void Fetch(Shot s)
        {
            var size = booth.Size;
            var tex = booth.GetTexture();
            if (RenderingServer.GetRenderingDevice() is { } card && RenderingServer.TextureGetRdTexture(tex.GetRid()) is { IsValid: true } rid)
                using (var form = card.TextureGetFormat(rid))
                    if (form.Format == RenderingDevice.DataFormat.R8G8B8A8Unorm && form.Width == size.X && form.Height == size.Y
                        && card.TextureGetDataAsync(rid, 0, Callable.From((byte[] px) => s.Done.TrySetResult(Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgba8, px)))) == Error.Ok) return;
            var img = tex.GetImage();
            img.Convert(Image.Format.Rgba8);
            s.Done.TrySetResult(img);
        }

        /// <summary>What only the main camera sees while a photograph is taken.</summary>
        const uint People = 1u << 14;
        readonly List<(VisualInstance3D Node, uint Layers)> aside = new();

        void Aim(Shot s)
        {
            if (booth == null)
            {
                booth = new SubViewport { Name = "Booth", TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = GetViewport().Msaa3D };
                AddChild(booth);
                booth.AddChild(above = new Camera3D
                {
                    Projection = Camera3D.ProjectionType.Orthogonal, Near = 0.05f, Current = true, CullMask = ~People & 0xFFFFF,
                    Environment = new Godot.Environment
                    {
                        BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Palette.Hex("#f4f1f6"), AmbientLightEnergy = 0.8f,
                        TonemapMode = Godot.Environment.ToneMapper.Filmic, FogEnabled = false,
                    },
                });
            }
            booth.Size = new Vector2I(Mathf.RoundToInt(s.Shows.Size.X * s.Px), Mathf.RoundToInt(s.Shows.Size.Y * s.Px));
            above.Size = s.Shows.Size.Y;
            above.Far = s.Deep;
            var mid = s.Shows.GetCenter();
            above.GlobalTransform = City * new Transform3D(new Basis(new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f)), new Vector3(mid.Y, s.Top, mid.X));
        }

        void Pose(bool on)
        {
            foreach (var l in Rooms) l.Pose(on);
            // (what was taken away over a home laid open)
            foreach (var (node, _) in taken) if (node != null && IsInstanceValid(node)) node.Visible = on;
            if (cut != null && laid != null) cut.Visible = !on;
            if (!on)
            {
                foreach (var (n, was) in aside) if (IsInstanceValid(n)) n.Layers = was;
                aside.Clear();
                return;
            }
            void Aside(Node n)
            {
                if (n is VisualInstance3D v) { aside.Add((v, v.Layers)); v.Layers = People; }
                for (int i = 0, c = n.GetChildCount(); i < c; i++) Aside(n.GetChild(i));
            }
            foreach (var r in GetTree().GetNodesInGroup(CharacterRig.Group)) if (r is CharacterRig { Visible: true } rig && In(rig.GlobalPosition, 1f)) Aside(rig);
        }
    }
}
