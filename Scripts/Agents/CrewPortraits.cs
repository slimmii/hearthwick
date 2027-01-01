// What the AI players look like, for their page (CrewScreen.cs): head and shoulders in a little world of their own, rendered once and kept
// while they look the same. The parts are made off the main thread, so a portrait comes a moment after it was asked for.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Pets;

namespace Hearthwick.Agents
{
    public sealed partial class CrewPortraits : Node
    {
        const int Px = 320;
        readonly Dictionary<string, (string Key, SubViewport View)> made = new();

        /// <summary>The portrait of whoever goes by this name and looks so.</summary>
        public Texture2D Of(string who, Appearance look)
        {
            string key = look.ToJson().ToJsonString();
            if (made.TryGetValue(who, out var m))
            {
                if (m.Key == key) return m.View.GetTexture();
                m.View.QueueFree();
            }
            var v = new SubViewport { OwnWorld3D = true, Size = new Vector2I(Px, Px), Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
            AddChild(v);
            PetPortraits.Light(v, PetPortraits.Backdrop);
            made[who] = (key, v);
            Draw(v, look.Clone());
            return v.GetTexture();
        }

        static async void Draw(SubViewport v, Appearance look)
        {
            var parts = await CharacterRig.Bake(look);
            if (!IsInstanceValid(v) || v.IsQueuedForDeletion()) return;
            var rig = new CharacterRig();
            v.AddChild(rig);
            rig.Build(look, parts);
            // (they face -Z; from in front and a little to the side, on the face)
            var cam = new Camera3D { Fov = 26f, Current = true };
            v.AddChild(cam);
            var at = new Vector3(0, 1.12f * rig.Scale.Y, 0);
            cam.Position = at + new Vector3(0.4f, 0.1f, -1f).Normalized() * 2.3f;
            cam.LookAt(at, Vector3.Up);
            v.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }

        public void Keep(IEnumerable<string> who)
        {
            var keep = who.ToHashSet();
            foreach (var id in made.Keys.Where(k => !keep.Contains(k)).ToList()) { made[id].View.QueueFree(); made.Remove(id); }
        }
    }
}
