// The evening's fireworks over their stand (Model/FireworksShow.cs says what goes up and when): each shell climbs from its mortar, opens and
// burns out, all of it worked out by its shader from how long ago that was (Shaders/firework.gdshader), so any game that looks sees the
// same, whenever it begins to look. The bang comes later the farther off one stands. The wheels on the stand turn and throw sparks.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Projects.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    public sealed partial class FireworksNode : Node3D
    {
        /// <summary>So many shells are drawn at once, and from how far they are seen.</summary>
        const int Most = FireworksShow.Slots;
        const float Seen = 2200f;
        static readonly bool Plain = GraphicsFeature.Started.PlainShapes;

        static readonly Color[] Hues = { Palette.Hex("#ffc04a"), Palette.Hex("#ff4664"), Palette.Hex("#ff8a30"), Palette.Hex("#58e070"), Palette.Hex("#46d8e8"), Palette.Hex("#5a86ff"), Palette.Hex("#b46aff"), Palette.Hex("#fff0d8") };

        sealed class Slot
        {
            public MeshInstance3D Star, Tail;
            public ShaderMaterial StarMat, TailMat;
            public int Shell = -1;
            public bool Open;
        }

        readonly List<Slot> slots = new();
        readonly OmniLight3D[] flash = new OmniLight3D[2];
        readonly List<(double At, int Which, float Db, Vector3 From)> due = new();
        readonly List<AudioStreamPlayer3D> voices = new();
        static readonly Dictionary<string, Mesh> meshes = new();
        static readonly Task<AudioStreamWav>[] bangs = new Task<AudioStreamWav>[3];
        static Task<AudioStreamWav> lift, crackle;
        FireworksShow show;
        int from;
        double was = -1;
        float quiet;

        /// <summary>Seconds into the show (below 0 or over its length: none).</summary>
        public bool Playing => show != null;

        public void Begin(FireworksShow s) { show = s; from = 0; was = -1; due.Clear(); }

        public void End()
        {
            show = null;
            foreach (var s in slots) Free(s);
            foreach (var l in flash) if (l != null) l.Visible = false;
            due.Clear();
        }

        static void Free(Slot s) { s.Shell = -1; s.Star.Visible = s.Tail.Visible = false; s.Open = false; }

        Slot Take()
        {
            foreach (var s in slots) if (s.Shell < 0) return s;
            if (slots.Count >= Most) return null;
            ShaderMaterial Mat(float climb)
            {
                var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/firework.gdshader"), RenderPriority = 3 };
                m.SetShaderParameter(Names.Of("climb"), climb);
                return m;
            }
            var n = new Slot { StarMat = Mat(0f), TailMat = Mat(1f) };
            MeshInstance3D Put(ShaderMaterial m) { var mi = new MeshInstance3D { MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, CustomAabb = new Aabb(new Vector3(-60, -80, -60), new Vector3(120, 220, 120)) }; AddChild(mi); return mi; }
            n.Star = Put(n.StarMat); n.Tail = Put(n.TailMat);
            n.Tail.Mesh = Of("tail");
            slots.Add(n);
            return n;
        }

        // ------------------------------------------------------------------ the shapes of stars

        static Mesh Of(string what)
        {
            if (meshes.TryGetValue(what, out var had)) return had;
            var dirs = new List<(Vector3 D, float Dice)>();
            float H(int a, int b) => Faceted.H(a, b);
            int n = Plain ? 60 : 130;
            void Ball(int m, float lo, float hi, int seed) { for (int i = 0; i < m; i++) { float y = 1f - 2f * (i + 0.5f) / m, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f; dirs.Add((new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * Mathf.Lerp(lo, hi, H(seed, i)), H(seed + 1, i))); } }
            switch (what)
            {
                case "tail": for (int i = 0; i < (Plain ? 10 : 22); i++) dirs.Add((Vector3.Zero, i / 22f)); break;
                case "ball": Ball(n, 0.92f, 1.03f, 3); Ball(n / 3, 0.45f, 0.55f, 5); break;
                case "full": Ball(n + n / 3, 0.6f, 1.05f, 7); break;
                case "few": Ball(Plain ? 50 : 96, 0.55f, 1f, 9); break;
                case "ring": for (int i = 0; i < (Plain ? 36 : 64); i++) { float a = Mathf.Tau * i / (Plain ? 36 : 64); dirs.Add((new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (0.98f + 0.04f * H(1, i)), H(2, i))); } Ball(n / 5, 0.35f, 0.42f, 13); break;
                case "palm": for (int k = 0; k < 11; k++) { float y = k == 10 ? 1f : 0.15f + 0.55f * H(3, k), r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = Mathf.Tau * (k + 0.3f * H(4, k)) / 10f; for (int i = 0; i < 9; i++) dirs.Add(((new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) + new Vector3(H(5, k * 9 + i) - 0.5f, H(6, k * 9 + i) - 0.5f, H(7, k * 9 + i) - 0.5f) * 0.09f) * (0.72f + 0.035f * i), H(8, k * 9 + i))); } break;
                case "heart": for (int i = 0; i < 72; i++) { float t = Mathf.Tau * i / 72f, s = Mathf.Sin(t); dirs.Add((new Vector3(16f * s * s * s, 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2 * t) - 2f * Mathf.Cos(3 * t) - Mathf.Cos(4 * t) + 2.5f, 0) / 17f, H(9, i))); } break;
            }
            int c = dirs.Count + (what == "tail" ? 0 : 1);
            Vector3[] v = new Vector3[c * 4]; Vector2[] uv = new Vector2[c * 4], uv2 = new Vector2[c * 4]; var ix = new int[c * 6];
            for (int i = 0; i < c; i++)
            {
                var (d, dice) = i < dirs.Count ? dirs[i] : (Vector3.Zero, 0f);
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = d; uv[i * 4 + k] = new Vector2(k is 1 or 2 ? 1 : -1, k >= 2 ? 1 : 0); uv2[i * 4 + k] = new Vector2(dice, i < dirs.Count ? 0 : 1); }
                int o = i * 4, t = i * 6;
                ix[t] = o; ix[t + 1] = o + 1; ix[t + 2] = o + 2; ix[t + 3] = o; ix[t + 4] = o + 2; ix[t + 5] = o + 3;
            }
            using var arr = new Godot.Collections.Array();
            arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.TexUV2] = uv2; arr[(int)Mesh.ArrayType.Index] = ix;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            GC.KeepAlive(arr);
            return meshes[what] = mesh;
        }

        static (string Mesh, float Drag, float Weight, float Trail, float Wide, float Sparkle, float Power) Way(Burst b) => b switch
        {
            Burst.Peony => ("ball", 2.4f, 1.6f, 0.07f, 0.36f, 0f, 1.1f),
            Burst.Chrysanthemum => ("full", 2.2f, 1.7f, 0.24f, 0.26f, 0f, 1f),
            Burst.Willow => ("few", 1.5f, 5.2f, 0.5f, 0.22f, 0.5f, 1f),
            Burst.Ring => ("ring", 2.2f, 1.6f, 0.07f, 0.4f, 0f, 1.2f),
            Burst.Palm => ("palm", 1.9f, 3.6f, 0.4f, 0.34f, 0f, 1.05f),
            Burst.Crackle => ("full", 2.8f, 1.4f, 0.06f, 0.3f, 1f, 1.2f),
            _ => ("heart", 2.6f, 0.8f, 0.07f, 0.46f, 0f, 1.4f),
        };

        // ------------------------------------------------------------------ every frame

        /// <summary>now: seconds into the show.</summary>
        public void Step(double now, float dt, Node3D[] wheels, Camera3D cam)
        {
            quiet += dt;
            Sounds(dt);
            if (show == null) return;
            var eye = cam?.GlobalPosition ?? Vector3.Zero;
            bool near = cam != null && eye.DistanceTo(GlobalPosition) < Seen && !Caves.Caverns.InHalls(eye.X, eye.Y, eye.Z);
            // (the clock was moved: begin looking again)
            if (now < was - 0.5 || now > was + 5.0) { from = 0; foreach (var s in slots) Free(s); due.Clear(); }
            bool heard = was >= 0 && now - was < 1.0;
            var shells = show.Shells;
            while (from < shells.Count && shells[from].Ends < now) from++;
            float glow0 = 0f, glow1 = 0f;
            if (near)
                for (int i = from; i < shells.Count && shells[i].At <= now; i++)
                {
                    var sh = shells[i];
                    var root = Mouth(sh.Slot);
                    var top = new Vector3(sh.LeanX, sh.High, sh.LeanZ);
                    if (heard && sh.At > was) Hear(0, GlobalTransform * root, eye, -8f);
                    if (heard && sh.Opens > was && sh.Opens <= now)
                    {
                        var at = GlobalTransform * (root + top);
                        Hear(1 + sh.Seed % 3, at, eye, sh.Size > 15f ? 5f : 1f);
                        if (sh.Kind is Burst.Crackle or Burst.Willow) Hear(4, at, eye, sh.Kind == Burst.Crackle ? 0f : -9f, sh.Life * 0.45);
                    }
                    if (sh.Ends < now) continue;
                    var s = slots.Find(q => q.Shell == i) ?? Start(i, sh, root, top);
                    if (s == null) continue;
                    float age = (float)(now - sh.Opens);
                    s.Tail.Visible = age < 0.24f;
                    if (s.Tail.Visible) s.TailMat.SetShaderParameter(Names.Of("age"), (float)((now - sh.At) / sh.Rise));
                    bool open = age >= 0f;
                    if (open != s.Open) { s.Open = open; s.Star.Visible = open; if (open && sh.Kind == Burst.Heart) Turn(s.Star, eye); }
                    if (!open) continue;
                    s.StarMat.SetShaderParameter(Names.Of("age"), age);
                    float g = Mathf.Exp(-age * 2.4f) * sh.Size / 15f;
                    if (g > glow0) { glow1 = glow0; if (flash[1] != null && flash[0] != null) { flash[1].Position = flash[0].Position; flash[1].LightColor = flash[0].LightColor; } glow0 = g; Light(0, root + top, Hues[sh.Hue]); }
                    else if (g > glow1) { glow1 = g; Light(1, root + top, Hues[sh.Hue]); }
                }
            foreach (var s in slots) if (s.Shell >= 0 && (!near || shells[s.Shell].Ends < now || shells[s.Shell].At > now)) Free(s);
            for (int i = 0; i < 2; i++) if (flash[i] != null) { float g = i == 0 ? glow0 : glow1; flash[i].Visible = g > 0.02f; flash[i].LightEnergy = 3.2f * g; }
            // the wheels: they run up, turn, and run down
            if (show.Wheels && wheels != null)
                for (int i = 0; i < wheels.Length; i++)
                    if (wheels[i] != null) wheels[i].Rotation = new Vector3(0, 0, (i == 1 ? -1f : 1f) * (float)WheelTurn(now, i));
            was = now;
        }

        static Vector3 Mouth(int slot) => ProjectMeshes.Mouth(slot);

        /// <summary>How far round a wheel is so many seconds into the show.</summary>
        double WheelTurn(double t, int i)
        {
            double a = 2 + 3 * i, b = show.Length * 0.75, full = 7.5 - 1.5 * i;
            if (t < a) return 0;
            double up = Math.Min(t - a, 4), run = Math.Clamp(t - a - 4, 0, b), down = Math.Clamp(t - a - 4 - b, 0, 6);
            return full * (up * up / 8 + run + down - down * down / 12);
        }

        void Turn(Node3D n, Vector3 eye) { var d = ToLocal(eye) - n.Position; n.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Z), 0); }

        void Light(int i, Vector3 at, Color c)
        {
            if (flash[i] == null) AddChild(flash[i] = new OmniLight3D { OmniRange = 130f, OmniAttenuation = 0.8f, ShadowEnabled = false, LightSpecular = 0.2f });
            flash[i].Position = at; flash[i].LightColor = c;
        }

        Slot Start(int i, Shell sh, Vector3 root, Vector3 top)
        {
            if (Take() is not { } s) return null;
            s.Shell = i;
            s.Open = false;
            var (mesh, drag, weight, trail, wide, sparkle, power) = Way(sh.Kind);
            s.Star.Mesh = Of(mesh);
            var rnd = new Random(sh.Seed);
            s.Star.Position = root + top;
            s.Star.Rotation = sh.Kind == Burst.Ring ? new Vector3((float)rnd.NextDouble() * 2.4f - 1.2f, (float)rnd.NextDouble() * 6f, 0) : new Vector3(0, (float)rnd.NextDouble() * 6f, 0);
            s.Tail.Position = root;
            var m = s.StarMat;
            m.SetShaderParameter(Names.Of("life"), sh.Life); m.SetShaderParameter(Names.Of("size"), sh.Size); m.SetShaderParameter(Names.Of("drag"), drag); m.SetShaderParameter(Names.Of("weight"), weight);
            m.SetShaderParameter(Names.Of("trail"), trail); m.SetShaderParameter(Names.Of("wide"), wide); m.SetShaderParameter(Names.Of("sparkle"), sparkle); m.SetShaderParameter(Names.Of("power"), power);
            m.SetShaderParameter(Names.Of("hue"), Hues[sh.Hue]); m.SetShaderParameter(Names.Of("hue2"), sh.Kind is Burst.Willow or Burst.Palm ? Hues[sh.Hue].Darkened(0.35f) : Hues[sh.Hue2]);
            s.TailMat.SetShaderParameter(Names.Of("top"), top);
            return s;
        }

        // ------------------------------------------------------------------ the bangs

        void Hear(int which, Vector3 at, Vector3 eye, float db, double later = 0) { if (due.Count < 60) due.Add((quiet + later + at.DistanceTo(eye) / 340.0, which, db, at)); }

        static AudioStreamWav Sound(int which) => which switch { 0 => SeaSound.Get(ref lift, ProjectSounds.RenderLift), 4 => SeaSound.Get(ref crackle, ProjectSounds.RenderCrackle), _ => SeaSound.Get(ref bangs[which - 1], () => ProjectSounds.RenderBang(which - 1)) };

        /// <summary>Makes the sounds before the first of them is needed.</summary>
        public static void Warm() { for (int i = 0; i < 5; i++) Sound(i); foreach (var m in new[] { "tail", "ball", "full", "few", "ring", "palm", "heart" }) Of(m); }

        void Sounds(float dt)
        {
            for (int i = due.Count - 1; i >= 0; i--)
            {
                var (at, which, db, p) = due[i];
                if (at > quiet) continue;
                due.RemoveAt(i);
                if (Sound(which) is not { } wav) continue;
                var v = voices.Find(x => !x.Playing);
                if (v == null)
                {
                    if (voices.Count >= 14) continue;
                    AddChild(v = new AudioStreamPlayer3D { UnitSize = 55f, MaxDistance = 1500f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, AttenuationFilterCutoffHz = 3500f });
                    voices.Add(v);
                }
                v.GlobalPosition = p; v.Stream = wav; v.VolumeDb = db; v.PitchScale = 0.92f + 0.16f * GD.Randf();
                v.Play();
            }
        }
    }
}
