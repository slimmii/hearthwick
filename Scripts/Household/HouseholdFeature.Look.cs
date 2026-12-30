// How using the furniture looks and sounds, for whoever does it: the book, mug, watering can and hammer in the hands (they follow from
// the rig's pose, so nothing is sent), drops from the can, sparks over the fires that burn in the houses, a puff of steam where one is
// put out, and what is written on the chalkboards.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Household.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;

namespace Hearthwick.Household
{
    public sealed partial class HouseholdFeature
    {
        const int Motes = 110;
        /// <summary>Fires this near the camera throw sparks (metres), the writing on a board is seen from that far.</summary>
        const float SparksWithin = 13f, BoardSeen = 30f;

        enum Noise { Light, Out, Page, Clank, Rummage, Pour, Sip, Found, Chalk }
        static readonly Func<float[]>[] renders =
        {
            HomeSounds.RenderLight, HomeSounds.RenderOut, HomeSounds.RenderPage, HomeSounds.RenderClank, HomeSounds.RenderRummage, HomeSounds.RenderPour, HomeSounds.RenderSip, HomeSounds.RenderFound, HomeSounds.RenderChalk,
        };
        static readonly Task<AudioStreamWav>[] noises = new Task<AudioStreamWav>[renders.Length];
        readonly AudioStreamPlayer3D[] voices = new AudioStreamPlayer3D[4];
        int voiceAt;

        enum MoteKind { Spark, Drop, Steam }
        sealed class Mote { public MoteKind Kind; public Vector3 P, V; public float T, Life, Size; public bool Alive; }
        readonly Mote[] motes = new Mote[Motes];
        Swarm swarm;
        readonly Random rnd = new();
        List<Hearth> burning = new();
        float burnT;
        readonly Dictionary<Hearth, float> due = new();

        void BuildLook()
        {
            for (int i = 0; i < Motes; i++) motes[i] = new Mote();
            if (DisplayServer.GetName() == "headless") return;
            var b = new MeshBuilder();
            b.Lump(Vector3.Zero, 1f, Colors.White, 5, 1, 0.08f);
            swarm = new Swarm("HomeMotes", b.ToMesh(), new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 }, Motes);
            AddChild(swarm.Node);
            swarm.Node.Visible = false;
            for (int i = 0; i < voices.Length; i++) AddChild(voices[i] = new AudioStreamPlayer3D { UnitSize = 4f, MaxDistance = 30f });
            world.AfterStart(() =>
            {
                _ = HouseholdMeshes.Book; _ = HouseholdMeshes.Mug; _ = HouseholdMeshes.Can; _ = HouseholdMeshes.Hammer; _ = HouseholdMeshes.Axe; _ = HouseholdMeshes.Sword;
                for (int i = 0; i < noises.Length; i++) SeaSound.Get(ref noises[i], renders[i]);
            });
        }

        void Play(Noise what, Vector3 at, float pitch, float loud)
        {
            if (swarm == null || SeaSound.Get(ref noises[(int)what], renders[(int)what]) is not { } made) return;
            var v = voices[voiceAt++ % voices.Length];
            v.Stream = made; v.GlobalPosition = at; v.PitchScale = pitch; v.VolumeDb = Mathf.LinearToDb(loud);
            v.Play();
        }

        static Noise NoiseOf(UseSpot s) => s.Use.Pose switch
        {
            UsePose.Read => Noise.Page, UsePose.Hammer => Noise.Clank, UsePose.Drink => Noise.Sip, UsePose.Water => Noise.Pour,
            _ when s.Use.Kind == UseKind.Board => Noise.Chalk,
            _ when s.Use.Kind == UseKind.Letter => Noise.Page,
            _ when s.Prop.Id is "washtub" or "trough" => Noise.Pour,
            _ => Noise.Rummage,
        };

        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        void Emit(MoteKind kind, Vector3 p, Vector3 v, float life, float size)
        {
            foreach (var m in motes)
            {
                if (m.Alive) continue;
                (m.Kind, m.P, m.V, m.T, m.Life, m.Size, m.Alive) = (kind, p, v, 0f, life, size, true);
                return;
            }
        }

        /// <summary>A fire is put out: a hiss and a cloud of steam; a lamp only goes dark.</summary>
        void Hiss(UseSpot s)
        {
            var at = s.At * (PropMeshes.Light(s.Prop.Id)?.Offset ?? new Vector3(0f, 0.6f, 0f));
            if (s.Use.Kind != UseKind.Fire) { Play(Noise.Out, at, 2.2f, 0.12f); return; }
            Play(Noise.Out, at, 1f, 0.6f);
            for (int i = 0; i < 26; i++) Emit(MoteKind.Steam, at + new Vector3(R(-0.3f, 0.3f), R(-0.2f, 0.1f), R(-0.3f, 0.3f)), new Vector3(R(-0.25f, 0.25f), R(0.4f, 1.1f), R(-0.25f, 0.25f)), R(0.9f, 1.9f), R(0.05f, 0.1f));
        }

        // ---------------------------------------------------------------- what is held

        sealed class Held { public MeshInstance3D Node; public Mesh Tool; public float Drip; }
        readonly Dictionary<IAvatar, Held> held = new();

        /// <summary>What somebody who strikes away at something there has in the hand: it goes by what stands next to them.</summary>
        Mesh ToolAt(Vector3 at)
        {
            string id = Spots.Where(s => s.Use.Pose == UsePose.Hammer && s.At.Origin.DistanceTo(at) < 3f).OrderBy(s => s.At.Origin.DistanceTo(at)).FirstOrDefault()?.Prop.Id;
            return id switch { "weapon_rack" or "dwarf_rack" => HouseholdMeshes.Sword, "chopping_block" => HouseholdMeshes.Axe, _ => HouseholdMeshes.Hammer };
        }

        void Tend(IAvatar who, float dt)
        {
            var rig = who.Present ? who.Rig : null;
            bool valid = rig != null && IsInstanceValid(rig) && rig.IsInsideTree();
            var mesh = !valid ? null : rig.Pose switch
            {
                RigPose.Read => HouseholdMeshes.Book, RigPose.Drink => HouseholdMeshes.Mug, RigPose.Water => HouseholdMeshes.Can, RigPose.Hammer => held.GetValueOrDefault(who)?.Tool ?? ToolAt(who.Ground), _ => null,
            };
            if (!held.TryGetValue(who, out var h))
            {
                if (mesh == null) return;
                h = held[who] = new Held { Node = new MeshInstance3D { Name = "InHand" } };
                AddChild(h.Node);
            }
            h.Tool = rig is { Pose: RigPose.Hammer } ? mesh : null;
            if (h.Node.Visible != (mesh != null)) h.Node.Visible = mesh != null;
            if (mesh == null) return;
            if (h.Node.Mesh != mesh) h.Node.Mesh = mesh;
            var at = rig.Pose switch { RigPose.Read => rig.BookNow(), RigPose.Drink => rig.MugNow(), RigPose.Water => rig.CanNow(), _ => rig.HammerNow() };
            h.Node.GlobalTransform = at;
            if (rig.Pose != RigPose.Water) return;
            for (h.Drip += dt * 34f; h.Drip >= 1f; h.Drip -= 1f)
            {
                var way = -at.Basis.Z.Normalized();
                Emit(MoteKind.Drop, at * (HouseholdMeshes.Rose + new Vector3(R(-0.02f, 0.02f), R(-0.02f, 0.02f), 0f)), way * R(0.5f, 0.8f) + new Vector3(R(-0.1f, 0.1f), R(0f, 0.25f), R(-0.1f, 0.1f)), 0.55f, R(0.006f, 0.01f));
            }
        }

        // ---------------------------------------------------------------- every frame

        void Draw(Player.PlayerCharacter p, float dt)
        {
            if (swarm == null) return;
            Tend(p, dt);
            foreach (var o in SharedWorld.Others) Tend(o, dt);
            List<IAvatar> gone = null;
            foreach (var who in held.Keys) if (!ReferenceEquals(who, p) && !SharedWorld.Others.Contains(who)) (gone ??= new()).Add(who);
            if (gone != null) foreach (var who in gone) { held[who].Node.QueueFree(); held.Remove(who); }

            var eye = world.Cam?.Camera?.GlobalPosition ?? p.GlobalPosition;
            burnT -= dt;
            if (burnT <= 0f)
            {
                burnT = 0.5f;
                // (a player's campfire has sparks of its own, a brazier's stand under its own flames)
                burning = world.Time.Submerged > 0f ? new() : Hearths.Within(eye, SparksWithin).Where(h => h.Owner is LotNode).ToList();
                foreach (var h in due.Keys.Where(h => !burning.Contains(h)).ToList()) due.Remove(h);
                DrawBoards(eye);
            }
            foreach (var h in burning)
            {
                float n = due.GetValueOrDefault(h) + dt * (h.Kind is "stove" or "dwarf_stove" ? 0.8f : h.Kind is "forge" or "dwarf_forge" ? 6f : 3.2f);
                for (; n >= 1f; n -= 1f) Emit(MoteKind.Spark, h.At + new Vector3(R(-0.2f, 0.2f), R(-0.1f, 0.15f), R(-0.12f, 0.12f)), new Vector3(R(-0.2f, 0.2f), R(0.5f, 1.2f), R(-0.2f, 0.2f)), R(0.4f, 0.95f), R(0.006f, 0.011f));
                due[h] = n;
            }
            StepMotes(dt);
        }

        static readonly Color Hot = Palette.Hex("#ffd45a"), Warm = Palette.Hex("#ff7a2a"), Water = Palette.Hex("#9fd6ee"), Steam = Palette.Hex("#e8e4de");

        void StepMotes(float dt)
        {
            bool any = false;
            for (int i = 0; i < Motes; i++)
            {
                var m = motes[i];
                if (!m.Alive) { swarm.Hide(i); continue; }
                m.T += dt;
                if (m.T >= m.Life) { m.Alive = false; swarm.Hide(i); continue; }
                any = true;
                float k = m.T / m.Life, s = m.Size;
                Color c;
                switch (m.Kind)
                {
                    case MoteKind.Spark:
                        m.V += new Vector3(Mathf.Sin(m.T * 9f + i) * 1.2f, -0.3f, Mathf.Cos(m.T * 7f + i) * 1.2f) * dt;
                        s *= 1f - 0.6f * k; c = Hot.Lerp(Warm, k); c.A = 1f - Mathf.SmoothStep(0.6f, 1f, k);
                        break;
                    case MoteKind.Drop:
                        m.V += Vector3.Down * 6f * dt;
                        c = Water.Darkened(world.Time.Night * 0.4f); c.A = 0.85f;
                        break;
                    default:
                        m.V *= 1f - 0.9f * dt;
                        s *= 0.6f + 2.2f * k; c = Steam.Darkened(world.Time.Night * 0.4f); c.A = 0.3f * Mathf.Min(1f, k * 6f) * (1f - k);
                        break;
                }
                m.P += m.V * dt;
                swarm.Set(i, new Transform3D(new Basis(Vector3.Up, i * 1.3f).Scaled(new Vector3(s, m.Kind == MoteKind.Steam ? s : s * 1.8f, s)), m.P), c, default);
            }
            if (swarm.Node.Visible != any) swarm.Node.Visible = any;
            swarm.Commit();
        }

        // ---------------------------------------------------------------- the chalkboards

        readonly Dictionary<string, (Node3D Node, UseSpot Spot, string Text)> boards = new();
        static readonly Color SlateClean = Palette.Hex("#3a5147"), ChalkWhite = Palette.Hex("#f2f4ea");
        static Mesh clean;

        /// <summary>A wiped slate over the drawings of the ones that are written on, and the line in chalk.</summary>
        void DrawBoards(Vector3 eye)
        {
            foreach (var key in boards.Keys.ToList())
            {
                var (node, spot, text) = boards[key];
                if (spots.TryGetValue(spot.Lot, out var s) && s.Spots.Contains(spot) && State.Text(spot.LotId, spot.Prop.Uid) == text) continue;
                node.QueueFree();
                boards.Remove(key);
            }
            foreach (var (lot, uid, text) in State.Texts)
            {
                if (boards.ContainsKey(lot + ":" + uid) || Spots.FirstOrDefault(x => x.LotId == lot && x.Prop.Uid == uid) is not UseSpot s) continue;
                boards[s.Key] = (Written(s, text), s, text);
            }
            foreach (var (node, spot, _) in boards.Values)
                node.Visible = spot.Lot.LevelShown(spot.Prop.Level) && !spot.Lot.Editing && node.GlobalPosition.DistanceTo(eye) < BoardSeen;
        }

        Node3D Written(UseSpot s, string text)
        {
            var (middle, w, h) = PropMeshes.Board;
            if (clean == null) { var b = new MeshBuilder(); b.Box(Vector3.Zero, new Vector3(w, h, 0.006f), SlateClean); clean = b.ToMesh(); }
            var node = new Node3D { Name = "Written" };
            AddChild(node);
            node.GlobalTransform = s.At * new Transform3D(Basis.Identity, middle + new Vector3(0f, 0f, -0.018f));
            node.AddChild(new MeshInstance3D { Mesh = clean, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            // as large as it fits, on up to three lines
            const int px = 96;
            var font = LotNode.SignFont;
            float room = w * 0.88f, scale = 0f;
            int lines = 1;
            for (int n = 1; n <= 3; n++)
            {
                float wide = font.GetStringSize(text, HorizontalAlignment.Left, -1, px).X / n * (n > 1 ? 1.25f : 1f);
                float fit = Mathf.Min(room / Mathf.Max(wide, 1f), h * 0.84f / (n * px * 1.25f));
                if (fit > scale) (scale, lines) = (fit, n);
            }
            scale = Mathf.Min(scale, 0.0032f);
            node.AddChild(new Label3D
            {
                Text = text, Font = font, FontSize = px, PixelSize = scale, Modulate = ChalkWhite, OutlineSize = 0, Shaded = true, DoubleSided = false, Width = lines > 1 ? room / scale : 0f,
                AutowrapMode = lines > 1 ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off, AlphaCut = Label3D.AlphaCutMode.OpaquePrepass,
                Position = new Vector3(0f, 0f, -0.006f), RotationDegrees = new Vector3(0f, 180f, 0f), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            });
            return node;
        }
    }
}
