// What is wanted most today (Model/Market.cs: Wanted; one trader pays triple for one thing, a bagful per player, till six
// in the morning) hangs on the notice board of every town: a yellow sheet with the thing itself on it, one can see across
// the plaza what it is. E reads it (NoticeScreen.cs): who pays, how much, and what the others always pay double for. Once
// read, the bag, the map and the traders' prices say so too (TradersFeature.Heard, kept in the bag's file).
// It follows from the seed and the day, so nothing of it is sent or saved. The boards are the world plan's; one somebody
// puts in their garden has no news on it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Trade
{
    /// <summary>The sheet on one notice board.</summary>
    public sealed partial class NoticeSheet : Node3D, IInteractable
    {
        public NoticeFeature Feature;
        public PlanProp Prop;
        /// <summary>The town it hangs in (or null).</summary>
        public Town Town;
        Node3D thing;

        public P2 Spot => new(Prop.X, Prop.Z);
        /// <summary>Where one stands to read it.</summary>
        public Vector3 Front => GlobalPosition + new Vector3(-Mathf.Sin(Prop.Yaw), 0f, -Mathf.Cos(Prop.Yaw)) * 1.5f;
        // (nobody built over the board)
        public bool Here => Visible;

        public Vector3 InteractPoint => Front;
        public float InteractRadius => 2f;
        public Vector3 MarkerPoint => GlobalPosition + Vector3.Up * 1.05f;
        public string InteractPrompt => Loc.T("Read the notice board");
        public string InteractTitle => Loc.T("Notice board");
        public string InteractVerb => Loc.T("Read");
        public bool CanInteract(PlayerCharacter p) => Here && thing != null;
        public void Interact(PlayerCharacter p) => Feature.Read();

        /// <summary>Puts it where the board stands (the decor's own way: WorldDecor.PropXf).</summary>
        public void Lay(Heightfield hf)
        {
            Transform = new Transform3D(new Basis(Vector3.Up, Prop.Yaw).Scaled(Vector3.One * Prop.Scale), new Vector3(Prop.X, hf.Height(Prop.X, Prop.Z) + Prop.Lift - 0.02f, Prop.Z)) * TradeMeshes.NoticeHangs;
            Visible = !Plots.Covers(Spot, 0.4f);
        }

        public void Show(Notice n)
        {
            thing?.QueueFree();
            thing = n == null ? null : TradeMeshes.NoticeThing(n.Item.Id);
            foreach (var c in GetChildren()) if (c is MeshInstance3D sheet) sheet.Visible = n != null;
            if (thing == null) return;
            AddChild(thing);
            foreach (var m in thing.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()) { m.VisibilityRangeEnd = 60f; m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        }
    }

    [GameFeature("notices", 344)]
    public sealed partial class NoticeFeature : Node3D, IGameFeature
    {
        GameWorld world;
        readonly List<NoticeSheet> sheets = new();
        NoticeScreen screen;
        string shown;
        bool controlsWere = true, pointerWas;

        public TradersFeature Traders => world.Feature<TradersFeature>();
        public IReadOnlyList<NoticeSheet> Sheets => sheets;
        public bool IsOpen => screen != null && screen.Visible;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Notices";
            foreach (var p in WorldPlan.Get(w.HF).Props.Where(p => p.Id == "notice_board"))
            {
                var at = new P2(p.X, p.Z);
                var s = new NoticeSheet { Name = "Notice" + sheets.Count, Feature = this, Prop = p, Town = WorldLayout.Towns.FirstOrDefault(t => (at - t.Center).Length < t.Radius) };
                s.AddChild(new MeshInstance3D { Mesh = TradeMeshes.NoticeSheet, VisibilityRangeEnd = 110f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                AddChild(s);
                s.Lay(w.HF);
                sheets.Add(s);
                w.Interactables.Add(s);
            }
            Events.On(Events.GroundChanged, _ => { foreach (var s in sheets) s.Lay(world.HF); });
        }

        public void NewGame() => Relay();
        public void Load(JsonNode data) => Relay();
        // (plots of the game before are gone, others have come)
        void Relay() { shown = null; foreach (var s in sheets) s.Lay(world.HF); }

        public void Tick(double delta)
        {
            if (Traders is not TradersFeature t) return;
            if (screen == null && UiRoot.Instance != null)
            {
                screen = new NoticeScreen { Name = "Notice", Feature = this, Visible = false };
                UiRoot.Instance.AddScreen(screen);
            }
            if (shown != t.DayKey)
            {
                shown = t.DayKey;
                foreach (var s in sheets) s.Show(t.Today);
            }
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            // (the map, which ticks before this, has just opened itself: now with the trader ringed)
            else if (GameInput.JustPressed(GameInput.Map) && !GameInput.Typing) ShowOnMap();
            else world.InteractUsed = true;
        }

        public void Read()
        {
            if (Traders is not { Today: Notice n } t || IsOpen) return;
            t.Hear();
            // (the page is for the eye)
            if (AgentMode.Active) { world.Toast(Text(t, n)); return; }
            if (screen == null) return;
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Visible = false;
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }

        /// <summary>From the page to the map, whoever pays ringed.</summary>
        public void ShowOnMap()
        {
            if (Traders.Today is not Notice n) return;
            Close();
            world.Feature<MapFeature>()?.Show(TradersFeature.MarkOf(n.Trader));
        }

        static string Text(TradersFeature t, Notice n) =>
            $"The notice board: WANTED today: {n.Item.Name} ({n.Item.Id}). {n.Trader.Name}, {n.Trader.Trade}, {t.Find(n.Trader).Place}, pays triple: {Market.Price(n.Item, PriceKind.Triple)} coins each, for at most {n.Item.Max}, until six in the morning.";

        NoticeSheet Nearest => sheets.Where(s => s.Here).OrderBy(s => s.Front.DistanceTo(world.Player.GlobalPosition)).FirstOrDefault();

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("notice_read", "Reads the notice board of a town (one hangs on every plaza): the one thing a trader pays triple for today, who and where. Stand by a board (within 4 m), or it only says where the nearest one is. " +
                "open: the page as a player sees it; open=false shuts it. map: from the page to the map. go: puts the player in front of the nearest board first (for tests).", S.Object(
                ("go", S.Bool("Go to the nearest board first.")), ("open", S.Bool("Open the page (true) or shut it (false); default: only say what it says.")), ("map", S.Bool("Show whoever pays on the map."))), async (c, a) =>
            {
                if (a.Has("open") && !a.Bool("open", true)) Close();
                if (Nearest is not NoticeSheet s) throw new McpToolException("there is no notice board in this world");
                if (a.Bool("go", false))
                {
                    Close();
                    float yaw = s.Prop.Yaw + Mathf.Pi;
                    c.W.Player.Teleport(s.Front + Vector3.Up * 0.15f, yaw);
                    c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.15f; c.W.Cam.Snap();
                    await c.Frames(6);
                }
                float far = s.Front.DistanceTo(c.W.Player.GlobalPosition);
                var o = new JsonObject { ["board"] = new JsonObject { ["town"] = s.Town?.Name, ["x"] = Math.Round(s.Front.X, 1), ["z"] = Math.Round(s.Front.Z, 1), ["distance"] = Math.Round(far, 1) } };
                if (far > 4f) { o["read"] = false; o["wanted_today"] = Traders?.WantedJson(); return McpToolResult.Json(o); }
                Traders?.Hear();
                if (a.Bool("open", false)) Read();
                if (a.Bool("map", false)) ShowOnMap();
                await c.Frames(2);
                o["read"] = true; o["page"] = IsOpen; o["wanted_today"] = Traders?.WantedJson();
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
