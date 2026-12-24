// The director of a film shot in the game: run with --film=<shots.json> under Godot's movie writer (tools/film.sh does it)
// and every shot in the file is set up, filmed frame by frame and marked in the log ("[film] shot NAME from to", frames of the
// recording), whatever the machine manages. The camera flies a smooth curve through the shot's keys; everything else
// is done by the game's own tools (MCP), so what is seen is the game.
//   { "shots": [ {
//       "name": "city", "seconds": 8, "settle": 2,      // settle: seconds let go by before, not part of the shot
//       "space": "city" | "hold" | "world" | "player",  // the frame of the camera's keys (player: about where they stand, facing -z;
//                                                       //  who:NAME goes along with a resident, softly; at:NAME is where they are at first; who:me the player)
//       "before": [["halls", {"go": "plaza"}], ["wait", {"seconds": 2}]],
//       "during": [[3.0, "hold", {"knock": true}]],     // after so many seconds
//       "keys": [ { "t": 0, "from": [x,y,z], "at": [x,y,z], "fov": 50, "roll": 0 }, ... ],
//       "ease": true,                                   // starts and ends at rest (else it is in motion at both ends)
//       "focus": 6, "blur": 0.06,                       // what is so far off is sharp, the rest soft (0: all sharp)
//       "ui": false, "labels": false, "player": true } ] }
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.UI;
using Hearthwick.Villagers;

namespace Hearthwick.World
{
    [GameFeature("film", 990)]
    public sealed partial class FilmFeature : Node, IGameFeature
    {
        readonly record struct Key(float T, Vector3 From, Vector3 At, float Fov, float Roll);

        GameWorld world;
        List<Key> keys;
        float time, length, focus, blur;
        bool ease, labels, shown, rolling;
        Transform3D space = Transform3D.Identity;
        Node3D along;
        static double clock = -1;

        /// <summary>Seconds for what flickers and sways: the clock on the wall, but while a film is shot the film's own (a frame takes
        /// as long to make as it takes).</summary>
        public static double Seconds => clock >= 0 ? clock : Time.GetTicksMsec() * 0.001;

        public void Init(GameWorld world)
        {
            this.world = world;
            string file = Args.Get("film");
            SetProcess(false);
            if (string.IsNullOrEmpty(file)) return;
            // (after everything else has moved)
            ProcessPriority = 1000;
            world.AfterStart(() => _ = Shoot(JsonNode.Parse(File.ReadAllText(file)).AsObject()));
        }

        async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        async Task Pass(double seconds)
        {
            for (double left = seconds; left > 0; left -= Math.Max(GetProcessDeltaTime(), 0.001)) await Frame();
        }

        async Task Do(string tool, JsonObject args)
        {
            var t = McpHost.Registry?.Find(tool);
            if (t == null) { GD.PrintErr($"[film] no tool '{tool}'"); return; }
            try
            {
                var r = await t.Run(new McpCtx(CancellationToken.None), new McpArgs(args.DeepClone().AsObject()));
                if (r?.IsError == true) GD.PrintErr($"[film] {tool} {args.ToJsonString()}: {string.Join(" ", r.Content.Select(c => c["text"]?.ToString()))}");
            }
            catch (Exception e) { GD.PrintErr($"[film] {tool} {args.ToJsonString()}: {e.Message}"); }
        }

        async Task Shoot(JsonObject film)
        {
            clock = 0;
            SetProcess(true);
            await Pass(1.0);
            foreach (var node in film["shots"].AsArray())
            {
                var s = node.AsObject();
                string name = s["name"].ToString();
                keys = null; rolling = false; focus = 0f;
                float Num(string k, float d) => s[k] is { } n ? (float)n.GetValue<double>() : d;
                bool Is(string k, bool d) => s[k]?.GetValue<bool>() ?? d;
                shown = Is("ui", false); labels = Is("labels", false); ease = Is("ease", false);
                foreach (var b in s["before"]?.AsArray() ?? new JsonArray()) await Do(b[0].ToString(), b[1].AsObject());
                world.Player.Visible = Is("player", true);
                space = (s["space"]?.ToString() ?? "world") switch
                {
                    "city" => Frame(HallsPlan.Current is { } p ? p.ToWorld(0f, 0f) : default, HallsPlan.Current?.Yaw ?? 0f, HallsPlan.Current?.Floor ?? 0f, HallsPlan.Current?.In ?? default),
                    "hold" => Frame(WorldLayout.Hold.ToWorld(0f, 0f), 0f, WorldLayout.Hold.Ground, WorldLayout.Hold.In),
                    "player" => new Transform3D(new Basis(Vector3.Up, world.Player.Rig.GlobalRotation.Y), world.Player.GlobalPosition),
                    _ => Transform3D.Identity,
                };
                along = null;
                if (s["space"]?.ToString().Split(':') is [var how, var who] && world.Feature<ResidentsFeature>().All.Find(r => r.ResidentName == who) is { } them)
                {
                    space = new Transform3D(new Basis(Vector3.Up, them.Yaw), them.GlobalPosition);
                    if (how == "who") along = them;
                }
                else if (s["space"]?.ToString() == "who:me")
                {
                    space = new Transform3D(new Basis(Vector3.Up, world.Player.Rig.GlobalRotation.Y), world.Player.GlobalPosition);
                    along = world.Player.Rig;
                }
                Vector3 V(JsonNode n) => new Vector3((float)n[0].GetValue<double>(), (float)n[1].GetValue<double>(), (float)n[2].GetValue<double>());
                float F(JsonNode n, string k, float d) => n[k] is { } x ? (float)x.GetValue<double>() : d;
                length = Num("seconds", 5f);
                if (s["keys"] is JsonArray ks) keys = ks.Select(k => new Key(F(k, "t", 0f), V(k["from"]), V(k["at"]), F(k, "fov", 50f), F(k, "roll", 0f))).ToList();
                focus = Num("focus", 0f); blur = Num("blur", 0.05f);
                time = 0f;
                await Pass(Num("settle", 1.5f));
                var due = (s["during"]?.AsArray() ?? new JsonArray()).Select(d => (At: (float)d[0].GetValue<double>(), Tool: d[1].ToString(), Args: d[2].AsObject())).OrderBy(d => d.At).ToList();
                int first = Engine.GetFramesDrawn();
                rolling = true;
                int next = 0;
                while (time < length)
                {
                    while (next < due.Count && due[next].At <= time) { var d = due[next++]; _ = Do(d.Tool, d.Args); }
                    await Frame();
                }
                rolling = false;
                GD.Print($"[film] shot {name} {first} {Engine.GetFramesDrawn()}");
            }
            GD.Print("[film] done");
            GetTree().Quit();
        }

        /// <summary>The frame whose z runs along a direction in the world and whose x is to its right as the plans have it.</summary>
        static Transform3D Frame(P2 at, float _, float y, P2 into) => new(new Basis(new Vector3(into.Z, 0f, -into.X), Vector3.Up, new Vector3(into.X, 0f, into.Z)), new Vector3(at.X, y, at.Z));

        public override void _Process(double delta)
        {
            clock += delta;
            if (rolling) time += (float)delta;
            if (along != null && IsInstanceValid(along))
            {
                float dt = (float)delta;
                space = new Transform3D(new Basis(Vector3.Up, Mathf.LerpAngle(space.Basis.GetEuler().Y, along is Resident r ? r.Yaw : along.GlobalRotation.Y, 1f - Mathf.Exp(-1.2f * dt))), space.Origin.Lerp(along.GlobalPosition, 1f - Mathf.Exp(-6f * dt)));
            }
            if (UiRoot.Instance is { } ui && ui.Visible != shown) ui.Visible = shown;
            if (!labels) Hush(world);
            if (keys == null) return;
            float t = Mathf.Clamp(time, 0f, length);
            if (ease) { float u = t / length; t = length * u * u * (3f - 2f * u); }
            int i = 0;
            while (i < keys.Count - 2 && t > keys[i + 1].T) i++;
            Key a = keys[i], b = keys[Math.Min(i + 1, keys.Count - 1)], z = keys[Math.Max(0, i - 1)], c = keys[Math.Min(i + 2, keys.Count - 1)];
            float span = Math.Max(0.001f, b.T - a.T), k = Mathf.Clamp((t - a.T) / span, 0f, 1f);
            // (a cubic whose slopes go by the keys' times, so the speed does not jump at a key)
            float Mix(float p0, float p1, float p2, float p3)
            {
                float m1 = i > 0 ? (p2 - p0) / Math.Max(0.001f, b.T - z.T) * span : p2 - p1, m2 = i + 2 < keys.Count ? (p3 - p1) / Math.Max(0.001f, c.T - a.T) * span : p2 - p1;
                float k2 = k * k, k3 = k2 * k;
                return (2f * k3 - 3f * k2 + 1f) * p1 + (k3 - 2f * k2 + k) * m1 + (3f * k2 - 2f * k3) * p2 + (k3 - k2) * m2;
            }
            Vector3 Mix3(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) => new(Mix(p0.X, p1.X, p2.X, p3.X), Mix(p0.Y, p1.Y, p2.Y, p3.Y), Mix(p0.Z, p1.Z, p2.Z, p3.Z));
            var cam = world.Cam.Camera;
            var from = space * Mix3(z.From, a.From, b.From, c.From);
            world.Cam.Shot(from, space * Mix3(z.At, a.At, b.At, c.At));
            cam.HOffset = 0f;
            cam.Fov = Mix(z.Fov, a.Fov, b.Fov, c.Fov);
            float roll = Mix(z.Roll, a.Roll, b.Roll, c.Roll);
            if (roll != 0f) cam.RotateObjectLocal(Vector3.Back, Mathf.DegToRad(roll));
            if (focus <= 0f) { cam.Attributes = null; return; }
            if (cam.Attributes is not CameraAttributesPractical lens) cam.Attributes = lens = new CameraAttributesPractical();
            lens.DofBlurAmount = blur;
            lens.DofBlurFarEnabled = true; lens.DofBlurFarDistance = focus * 1.25f; lens.DofBlurFarTransition = focus * 1.5f;
            lens.DofBlurNearEnabled = focus > 1.5f; lens.DofBlurNearDistance = focus * 0.6f; lens.DofBlurNearTransition = focus * 0.4f;
        }

        /// <summary>No names over people's heads and no speech bubbles (they are the interface's, though they hang in the world).</summary>
        static void Hush(Node n)
        {
            foreach (var l in n.GetTree().GetNodesInGroup("film_hushed")) if (l is Node3D q) q.Visible = false;
            if (Engine.GetFramesDrawn() % 15 == 0) Find(n);
            static void Find(Node n)
            {
                foreach (var ch in n.GetChildren(true))
                {
                    if (ch is Label3D or Sprite3D && !ch.IsInGroup("film_hushed") && ch is GeometryInstance3D { } g && (ch is Label3D { Billboard: not BaseMaterial3D.BillboardModeEnum.Disabled } or Sprite3D { Billboard: not BaseMaterial3D.BillboardModeEnum.Disabled })) { ch.AddToGroup("film_hushed"); g.Visible = false; }
                    if (ch.GetChildCount(true) > 0) Find(ch);
                }
            }
        }
    }
}
