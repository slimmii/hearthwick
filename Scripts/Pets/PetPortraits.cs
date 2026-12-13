// The pets' portraits: each pet's stand-in (Pet.Model) in a little world of its own, lit warm like the character
// creator's dressing room, rendered once into a texture. A portrait is kept while the pet looks the same (Pet.ModelKey)
// and made again when it changes.
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.Pets
{
    public sealed partial class PetPortraits : Node
    {
        const int Px = 256;
        public static readonly Color Backdrop = Color.FromHtml("#ecdcb8");
        readonly Dictionary<string, (string Key, SubViewport View)> made = new();

        public Texture2D Of(Pet p)
        {
            if (made.TryGetValue(p.Id, out var m))
            {
                if (m.Key == p.ModelKey) return m.View.GetTexture();
                m.View.QueueFree();
            }
            var v = Build(p);
            made[p.Id] = (p.ModelKey, v);
            return v.GetTexture();
        }

        /// <summary>Lets go of the portraits of pets that are no longer there.</summary>
        public void Keep(IEnumerable<string> ids)
        {
            var keep = ids.ToHashSet();
            foreach (var id in made.Keys.Where(k => !keep.Contains(k)).ToList())
            {
                made[id].View.QueueFree();
                made.Remove(id);
            }
        }

        SubViewport Build(Pet p)
        {
            var v = new SubViewport
            {
                OwnWorld3D = true, Size = new Vector2I(Px, Px), Msaa3D = Viewport.Msaa.Msaa4X,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
            };
            AddChild(v);
            Light(v, Backdrop);
            // a floor of the backdrop's colour, so the shadow is all that shows of it
            v.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(200, 200), Material = new StandardMaterial3D { AlbedoColor = Backdrop, Roughness = 1f } } });
            if (p.Model?.Invoke() is Node3D model) v.AddChild(model);
            // (in front of the animal, which faces -Z, and off to its right; framed on its middle)
            float s = p.ModelSize;
            var at = new Vector3(0, 0.42f * s, 0);
            var cam = new Camera3D { Fov = 30f, Current = true };
            v.AddChild(cam);
            cam.Position = at + new Vector3(0.9f, 0.8f, -1.9f).Normalized() * 2.2f * s;
            cam.LookAt(at, Vector3.Up);
            return v;
        }

        /// <summary>The warm light of a portrait, in a little world of its own (the bag's things are lit by it too:
        /// Bag/BagScreen.cs). clear: nothing behind it, for a viewport with a transparent background.</summary>
        public static void Light(SubViewport v, Color backdrop, bool clear = false)
        {
            var env = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = clear ? new Color(backdrop, 0f) : backdrop,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Color.FromHtml("#fff1dc"), AmbientLightEnergy = 0.6f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
            };
            v.AddChild(new WorldEnvironment { Environment = env });
            var sun = new DirectionalLight3D { LightEnergy = 1.1f, LightColor = Color.FromHtml("#fff4e0"), ShadowEnabled = true };
            v.AddChild(sun);
            sun.RotationDegrees = new Vector3(-55f, 160f, 0f);
            var fill = new DirectionalLight3D { LightEnergy = 0.35f, LightColor = Color.FromHtml("#dbe6ff") };
            v.AddChild(fill);
            fill.RotationDegrees = new Vector3(-20f, -40f, 0f);
        }
    }
}
