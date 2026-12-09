// The running world: terrain, time of day, camera, player, the features (found by reflection, Features.cs) and the
// things the player can interact with. Modes: Title (the camera turns over the village), Creator (the character
// creator), Play (walking / riding), Build (a lot's build mode) and Plot (marking out a new plot from above).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Core
{
    public enum GameMode { Title, Creator, Play, Build, Plot }

    /// <summary>Something the player can use with the interact key when close: a lot sign, a horse, a villager...</summary>
    public interface IInteractable
    {
        Vector3 InteractPoint { get; }
        float InteractRadius => 2.2f;
        string InteractPrompt { get; }
        bool CanInteract(PlayerCharacter p) => true;
        void Interact(PlayerCharacter p);
        /// <summary>Usable while riding (e.g. dismount spots); most things are not.</summary>
        bool WhileRiding => false;
        /// <summary>Where the HUD's marker floats over it (UI/Hud.cs): a little over the interact point unless told.</summary>
        Vector3 MarkerPoint => InteractPoint + Vector3.Up * 0.9f;
    }

    public sealed partial class GameWorld : Node3D
    {
        public static GameWorld Current { get; private set; }

        public Heightfield HF { get; private set; }
        public Terrain Terrain { get; private set; }
        public DayNight Time { get; private set; }
        public PlayerCharacter Player { get; private set; }
        public CameraDirector Cam { get; private set; }
        public readonly List<IGameFeature> Features = new();
        public readonly List<IInteractable> Interactables = new();
        public IInteractable Focus { get; private set; }
        /// <summary>Everything the interact key could use now, the best first (Focus is one of them: the best, or the one
        /// picked with the cycle key, Tab).</summary>
        public IReadOnlyList<IInteractable> InReach => inReach;
        readonly List<IInteractable> inReach = new();
        readonly List<(float Score, IInteractable It)> scored = new();
        IInteractable picked;
        /// <summary>A feature's Tick already acted on this frame's interact key press (getting off a horse): it must not also
        /// use whatever comes into focus as a result (the horse, to get straight back on).</summary>
        public bool InteractUsed;
        public GameMode Mode { get; private set; } = GameMode.Title;
        public bool Ready { get; private set; }

        public T Feature<T>() where T : class
        {
            // (asked every frame all over: kept per type, so no iterator is made; looked up again when the list grew)
            if (ReferenceEquals(Found<T>.World, this) && Found<T>.Count == Features.Count) return Found<T>.Value;
            T v = null;
            foreach (var f in Features) if (f is T t) { v = t; break; }
            Found<T>.Value = v; Found<T>.Count = Features.Count; Found<T>.World = this;
            return v;
        }

        static class Found<T> where T : class
        {
            public static GameWorld World;
            public static int Count;
            public static T Value;
        }

        public override void _EnterTree() { Current = this; }

        public override void _ExitTree()
        {
            if (Current == this) Current = null;
            Events.Clear();
        }

        /// <summary>Builds everything (terrain, sky, player, features). Takes a second or two.</summary>
        public void Generate()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            HF = WorldGen.Generate();
            long tGen = sw.ElapsedMilliseconds;
            Terrain = new Terrain { Name = "Terrain" };
            AddChild(Terrain);
            Terrain.Build(HF);
            long tTerrain = sw.ElapsedMilliseconds;
            Time = new DayNight { Name = "DayNight" };
            AddChild(Time);
            Cam = new CameraDirector { Name = "CameraDirector" };
            AddChild(Cam);
            Player = new PlayerCharacter { Name = "Player" };
            AddChild(Player);
            Player.Teleport(SpawnPoint(), 0f);
            Cam.Target = Player;

            var disabled = FeatureCatalog.Disabled;
            foreach (var e in FeatureCatalog.All)
            {
                if (disabled.Contains(e.Id)) { GD.Print($"[world] feature {e.Id} disabled"); continue; }
                var f = (IGameFeature)Activator.CreateInstance(e.Type);
                if (f is Node n) { n.Name = e.Type.Name; AddChild(n); }
                Features.Add(f);
            }
            foreach (var f in Features)
            {
                try { f.Prepare(this); }
                catch (Exception ex) { GD.PrintErr($"[world] feature {f.GetType().Name} failed to prepare: {ex}"); }
            }
            foreach (var f in Features)
            {
                var t0 = sw.ElapsedMilliseconds;
                try { f.Init(this); }
                catch (Exception ex) { GD.PrintErr($"[world] feature {f.GetType().Name} failed to init: {ex}"); }
                long ms = sw.ElapsedMilliseconds - t0;
                if (ms > 50) GD.Print($"[world] {f.GetType().Name} init {ms} ms");
            }
            Ready = true;
            GD.Print($"[world] generated in {sw.ElapsedMilliseconds} ms (heights {tGen} ms, terrain {tTerrain - tGen} ms), {Features.Count} features: {string.Join(", ", FeatureCatalog.All.Where(x => !disabled.Contains(x.Id)).Select(x => x.Id))}");
        }

        public Vector3 SpawnPoint() => Terrain.OnGround(WorldLayout.Spawn.X, WorldLayout.Spawn.Z) + Vector3.Up * 0.1f;

        public void SetMode(GameMode m)
        {
            var old = Mode;
            Mode = m;
            Player.ControlsEnabled = m == GameMode.Play;
            switch (m)
            {
                case GameMode.Title:
                    Cam.Mode = CamMode.Orbit;
                    Cam.OrbitCenter = Terrain.OnGround(0, 0) + Vector3.Up * 2f;
                    Cam.OrbitPan = Vector2.Zero;
                    Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
                    Cam.Distance = 70f; Cam.Pitch = 0.42f; Cam.OrbitSpin = 0.04f;
                    Cam.Snap();
                    GameInput.SetPointerLock(false);
                    break;
                case GameMode.Creator:
                    Cam.Mode = CamMode.Creator;
                    Cam.Target = Player;
                    Cam.OrbitSpin = 0;
                    Cam.Snap();
                    GameInput.SetPointerLock(false);
                    break;
                case GameMode.Play:
                    Cam.Mode = CamMode.Follow;
                    Cam.OrbitSpin = 0;
                    Cam.Target = Player.Riding ?? Player;
                    Cam.TargetHeight = Player.Riding != null ? 2.0f : 1.25f;
                    if (old != GameMode.Play) { Cam.Yaw = Player.Facing; Cam.Distance = Player.Riding != null ? 8.5f : 6.5f; Cam.Pitch = 0.3f; Cam.Snap(); }
                    GameInput.SetPointerLock(Cam.MouseLook);
                    break;
                case GameMode.Build:
                case GameMode.Plot:
                    Cam.Mode = CamMode.Orbit;
                    Cam.OrbitSpin = 0;
                    GameInput.SetPointerLock(false);
                    break;
            }
            if (old != m) Events.Emit(Events.ModeChanged, m);
        }

        public override void _Process(double delta)
        {
            if (!Ready) return;
            float dt = (float)delta;
            InteractUsed = false;
            bool timed = TickTimes.On;   // world_perf times the ticks (Core/TickTimes.cs)
            if (timed) TickTimes.Frame();
            foreach (var f in Features)
            {
                long t0 = timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                try { f.Tick(dt); }
                catch (Exception ex) { GD.PrintErr($"[world] {f.GetType().Name}.Tick: {ex.Message}"); }
                if (timed) TickTimes.Add(f, t0);
            }
            long tf = timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            UpdateFocus();
            if (timed) TickTimes.Add("(focus)", tf);
            if (Mode == GameMode.Play && Focus != null && !InteractUsed && GameInput.JustPressed(GameInput.Interact)) Interact(Focus);
        }

        void UpdateFocus()
        {
            Focus = null;
            inReach.Clear();
            scored.Clear();
            if (Mode != GameMode.Play || Player.Fainted || SharedWorld.LocalAbsent) { picked = null; return; }
            var p = Player.GlobalPosition;
            bool riding = Player.Riding != null;
            if (riding) p = Player.Riding.GlobalPosition;
            foreach (var it in Interactables)
            {
                if (riding && !it.WhileRiding) continue;
                var ip = it.InteractPoint;
                float d = new Vector2(ip.X - p.X, ip.Z - p.Z).Length();
                if (d > it.InteractRadius + (riding ? 1.5f : 0f) || Mathf.Abs(ip.Y - p.Y) > 3f) continue;
                // prefer things in front of the player
                var to = new Vector3(ip.X - p.X, 0, ip.Z - p.Z).Normalized();
                float score = d - to.Dot(Player.FacingDir) * 0.8f;
                if (it.CanInteract(Player)) scored.Add((score, it));
            }
            scored.Sort((a, b) => a.Score.CompareTo(b.Score));
            foreach (var s in scored) inReach.Add(s.It);
            if (inReach.Count == 0) { picked = null; return; }
            // the one picked with the cycle key stays picked while it is in reach
            if (picked != null && !inReach.Contains(picked)) picked = null;
            Focus = picked ?? inReach[0];
            if (inReach.Count > 1 && GameInput.JustPressed(GameInput.CycleFocus))
                Focus = picked = inReach[(inReach.IndexOf(Focus) + 1) % inReach.Count];
        }

        public void Interact(IInteractable it)
        {
            try { it.Interact(Player); }
            catch (Exception ex) { GD.PrintErr($"[world] interact: {ex}"); }
        }

        public void Toast(string msg) => Events.Emit(Events.Toast, msg);

        // ---- new game / save / load

        public void NewGame(Appearance a)
        {
            Player.SetAppearance(a);
            Player.Teleport(SpawnPoint(), 0f);
            Time.SetHour(9f);
            Time.Day = 1;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var f in Features)
            {
                long t0 = sw.ElapsedMilliseconds;
                try { f.NewGame(); }
                catch (Exception ex) { GD.PrintErr($"[world] {f.GetType().Name}.NewGame: {ex}"); }
                if (sw.ElapsedMilliseconds - t0 > 50) GD.Print($"[world] {f.GetType().Name} new game {sw.ElapsedMilliseconds - t0} ms");
            }
        }

        public JsonObject SaveState()
        {
            var feats = new JsonObject();
            foreach (var f in Features)
            {
                var id = FeatureCatalog.All.FirstOrDefault(e => e.Type == f.GetType())?.Id ?? f.GetType().Name;
                try { var n = f.Save(); if (n != null) feats[id] = n; }
                catch (Exception ex) { GD.PrintErr($"[world] {id}.Save: {ex}"); }
            }
            var pp = Player.GlobalPosition;
            return new JsonObject
            {
                ["version"] = 1,
                ["game"] = GameInfo.Title,
                ["world_seed"] = WorldLayout.Seed,
                ["saved_at"] = DateTime.Now.ToString("s"),
                ["player"] = new JsonObject
                {
                    ["appearance"] = Player.Appearance.ToJson(),
                    ["position"] = new JsonArray(pp.X, pp.Y, pp.Z),
                    ["facing"] = Player.Facing,
                },
                ["time"] = new JsonObject { ["hour"] = Time.Hour, ["day"] = Time.Day },
                ["features"] = feats,
            };
        }

        public void LoadState(JsonObject s)
        {
            if ((int?)s["world_seed"] is int ws && ws != WorldLayout.Seed)
                GD.PrintErr($"[world] this save was made in world {ws}, this is world {WorldLayout.Seed} (start with --world-seed={ws}); unknown lots are left out");
            var p = s["player"] as JsonObject;
            if (p != null)
            {
                Player.SetAppearance(Appearance.FromJson(p["appearance"]));
                if (p["position"] is JsonArray a && a.Count == 3)
                {
                    var pos = new Vector3((float)a[0], (float)a[1], (float)a[2]);
                    float g = Terrain.HeightAt(pos);
                    if (pos.Y < g && Caves.Caverns.At(pos.X, pos.Y + 0.9f, pos.Z) == null) pos.Y = g + 0.1f;   // (unless in a cave)
                    Player.Teleport(pos, (float?)p["facing"] ?? 0f);
                }
            }
            if (s["time"] is JsonObject t) { Time.SetHour((float?)t["hour"] ?? 9f); Time.Day = (int?)t["day"] ?? 1; }
            var feats = s["features"] as JsonObject ?? new JsonObject();
            foreach (var f in Features)
            {
                var id = FeatureCatalog.All.FirstOrDefault(e => e.Type == f.GetType())?.Id ?? f.GetType().Name;
                long t0 = System.Environment.TickCount64;
                try
                {
                    if (feats[id] != null) f.Load(feats[id]);
                    else f.NewGame();
                }
                catch (Exception ex) { GD.PrintErr($"[world] {id}.Load: {ex}"); }
                if (System.Environment.TickCount64 - t0 > 50) GD.Print($"[world] {id} load {System.Environment.TickCount64 - t0} ms");
            }
        }
    }
}
