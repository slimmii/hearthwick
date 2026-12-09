// Pets: one page (L, or the pause menu's "Pets") with every animal that is the player's own and comes when called, the
// tame dogs and the horse: where each is and what it is doing, and calling it, telling it to stay, whistling for it,
// renaming it, showing it on the map or letting it go, from anywhere. The animals' features say which pets there are
// and what can be done with them (IPetSource); this feature owns the page (PetsScreen), its key, the paws on the map
// (IMapMarks) and the MCP tools. Nothing of its own is sent or saved: every button is the animal's own request.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.UI;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Pets
{
    [GameFeature("pets", 352)]
    public sealed partial class PetsFeature : Node, IGameFeature, IActionSource, IMcpState, IMapMarks
    {
        public const string Action = "pets";
        GameWorld world;
        PetsScreen screen;
        bool controlsWere = true, pointerWas;

        public void Init(GameWorld w)
        {
            world = w;
            GameInput.Define(Action, Key.L);
        }

        /// <summary>Every pet of this game's player's, by kind (dogs, then horses), then as their keepers list them.</summary>
        public List<Pet> Collect()
        {
            var all = new List<Pet>();
            if (world?.Player == null) return all;
            foreach (var f in world.Features)
                if (f is IPetSource s)
                {
                    try { all.AddRange(s.Pets(world)); }
                    catch (Exception e) { GD.PrintErr($"[pets] {f.GetType().Name}: {e.Message}"); }
                }
            return all.Select((p, i) => (p, i)).OrderBy(t => t.p.GroupOrder).ThenBy(t => t.i).Select(t => t.p).ToList();
        }

        public bool IsOpen => screen != null && screen.Visible;

        public void Tick(double dt)
        {
            if (UiRoot.Instance == null) return;
            if (screen == null)
            {
                screen = new PetsScreen { Name = "Pets", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            if (IsOpen && world.Mode != GameMode.Play) Toggle(false);
            if (GameInput.JustPressed(Action) && (world.Mode == GameMode.Play || IsOpen)) Toggle(!IsOpen);
            // (E presses the page's first button, and turns no door handle nor talks to anyone behind it)
            if (IsOpen) world.InteractUsed = true;
        }

        /// <summary>Opens or shuts the page (the player stands still while it is open; the pointer is free).</summary>
        public void Toggle(bool open, string select = null)
        {
            if (screen == null || open == IsOpen) { if (open && select != null) screen?.Select(select); return; }
            if (open)
            {
                controlsWere = world.Player.ControlsEnabled;
                world.Player.ControlsEnabled = false;
                pointerWas = GameInput.WantsPointerLock;
                GameInput.SetPointerLock(false);
                screen.Open(select);
            }
            else
            {
                screen.Close();
                world.Player.ControlsEnabled = controlsWere;
                if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
            }
        }

        /// <summary>The map's sheet, for the little map on a pet's page.</summary>
        public Texture2D Sheet => world.Feature<MapFeature>()?.Sheet;

        /// <summary>Shuts the page and opens the map with the pet's paw ringed.</summary>
        public void ShowOnMap(string id)
        {
            Toggle(false);
            world.Feature<MapFeature>()?.Show(id);
        }

        public void Actions(GameWorld w, List<PlayerAction> into)
        {
            if (w.Player.Fainted) return;
            // (asked every frame: only whether there are any, which the dogs and horses know cheaply)
            bool any = w.Feature<Ambient.DogsFeature>()?.AnyMine ?? false;
            if (!any && w.Feature<Horses.HorsesFeature>() is { } hf) foreach (var h in hf.Horses) if (h.Owned) { any = true; break; }
            into.Add(PlayerAction.Key(Action, Loc.T("Pets"), ActionSlot.Global, 12, any ? null : Loc.T("No pets yet: tame a wild dog")));
        }

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var p in Collect())
                if (p.Body != null && GodotObject.IsInstanceValid(p.Body)) yield return new MapMark(p.Body.GlobalPosition, p.Name, p.Id);
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "pets";
        public JsonNode McpState() => new JsonObject { ["open"] = IsOpen, ["selected"] = IsOpen ? screen.Selected : null, ["count"] = Collect().Count };

        static JsonObject Describe(Pet p, Vector3 me) => new()
        {
            ["id"] = p.Id, ["name"] = p.Name, ["kind"] = p.Kind, ["mood"] = p.Mood.ToString(), ["status"] = p.Status,
            ["position"] = p.Body != null ? McpCtx.V3(p.Body.GlobalPosition) : null,
            ["distance"] = p.Body != null ? Math.Round(p.Body.GlobalPosition.DistanceTo(me), 1) : null,
            ["staying"] = p.Stay != null ? p.Staying : null,
            ["buttons"] = new JsonArray(p.Buttons.Select(b => (JsonNode)b.Id).Append("map").ToArray()),
            ["renamable"] = p.Rename != null,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("pets_list", "This player's pets (tame dogs, own horses), as the Pets page (L) lists them: id, name, kind, mood " +
                "(WithYou, Staying, Waiting, Away), status, where, how far, and the buttons on its page.", S.Object(), (c, a) =>
            {
                var me = c.W.Player.GlobalPosition;
                return McpToolResult.Json(new JsonObject { ["pets"] = new JsonArray(Collect().Select(p => (JsonNode)Describe(p, me)).ToArray()), ["open"] = IsOpen });
            });

            r.AddSync("pets_open", "Opens the Pets page (L) as a player would (open=false shuts it); select picks a pet by id.", S.Object(
                ("open", S.Bool("Open (default) or shut.")), ("select", S.Str("A pet's id (pets_list)."))), (c, a) =>
            {
                Toggle(a.Bool("open", true), a.Has("select") ? a.Str("select") : null);
                return McpToolResult.Json(McpState());
            });

            r.AddSync("pet_do", "Presses a button on a pet's page, from anywhere: do = one of its buttons from pets_list (call, stay, whistle, " +
                "release: press it twice, as on the page, or pass confirm=true), map (shows it on the map), or rename with name.", S.Object(
                ("id", S.Str("The pet's id (pets_list).")), ("do", S.Str("call | stay | whistle | release | map | rename")),
                ("name", S.Str("The new name, for rename.")), ("confirm", S.Bool("Release at once."))), (c, a) =>
            {
                var p = Collect().FirstOrDefault(x => x.Id == a.Str("id")) ?? throw new McpToolException("no such pet (pets_list)");
                string what = a.Str("do");
                if (what == "map") { ShowOnMap(p.Id); return McpToolResult.Json(new JsonObject { ["shown"] = p.Id }); }
                if (what == "rename")
                {
                    if (p.Rename == null) throw new McpToolException($"{p.Name} cannot be renamed here");
                    p.Rename(a.Str("name") ?? throw new McpToolException("name is needed"));
                    return McpToolResult.Json(new JsonObject { ["renamed"] = p.Id });
                }
                var b = p.Buttons.FirstOrDefault(x => x.Id == what) ?? throw new McpToolException($"{p.Name} has no {what}: {string.Join(", ", p.Buttons.Select(x => x.Id))}");
                if (b.Confirm != null && !a.Bool("confirm", false)) throw new McpToolException($"{b.Confirm} Pass confirm=true.");
                b.Do();
                return McpToolResult.Json(new JsonObject { ["done"] = what, ["pet"] = p.Name });
            });
        }
    }
}
