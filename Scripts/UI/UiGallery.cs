// A debug view of what the screens are put together from (UiKit.cs, Icons.cs): run with --ui-gallery and every icon with its
// name, the buttons in each look, cards, choices, an action bar as it is and one with something wrong lie on one sheet.
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    [GameFeature("ui_gallery", 901)]
    public sealed partial class UiGallery : Node, IGameFeature
    {
        bool shown;

        public void Init(GameWorld world) { }

        public void Tick(double dt)
        {
            if (shown || !Args.Has("ui-gallery") || UiRoot.Instance == null) return;
            shown = true;
            var col = UiTheme.VBox(12);
            col.AddChild(UiTheme.Section("Icons"));
            var icons = new HFlowContainer { CustomMinimumSize = new Vector2(1120, 0) };
            foreach (var id in Icons.Ids)
            {
                var one = UiTheme.VBox(0);
                one.CustomMinimumSize = new Vector2(74, 56);
                one.AddChild(UiTheme.Icon(id, 32));
                var l = UiTheme.Label(id, 12, UiTheme.Brown);
                l.HorizontalAlignment = HorizontalAlignment.Center;
                one.AddChild(l);
                icons.AddChild(one);
            }
            col.AddChild(icons);
            col.AddChild(UiTheme.Section("Buttons: plain, chosen, main, quiet, danger, not now"));
            var row = UiTheme.HBox(8);
            foreach (var look in System.Enum.GetValues<UiTheme.ButtonLook>()) row.AddChild(UiTheme.Button("hammer", look.ToString(), null, look));
            var off = UiTheme.Button("hammer", "Not now", null);
            off.Disabled = true;
            row.AddChild(off);
            foreach (var on in new[] { false, true }) row.AddChild(UiTheme.IconButton("rotate", "Turn it", null, 40, on));
            col.AddChild(row);
            col.AddChild(UiTheme.Choices(16, ("One", true, () => { }), ("Two", false, () => { }), ("Three", false, () => { })));
            var acts = new[] { PlayerAction.Key(GameInput.Interact, "Talk", ActionSlot.Focus), PlayerAction.Key(GameInput.Rotate, "Give a gift", ActionSlot.Focus, blocked: "Nothing in your bag to give"), PlayerAction.Key(GameInput.Emote, "Wave") };
            foreach (var wrong in new[] { null, "Something stands there already" })
            {
                var bar = new ActionBar();
                col.AddChild(bar);
                bar.Set("Basil", acts, "1/3", wrong);
            }
            var panel = UiTheme.Panel(col, UiTheme.Float());
            panel.Position = new Vector2(20, 20);
            panel.ZIndex = 100;
            UiRoot.Instance.Root.AddChild(panel);
        }
    }
}
