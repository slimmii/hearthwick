// The UI layer: the HUD (UI/Hud.cs: clock, what you can do, the region banner, toasts) and the screens
// (title, character creator, pause, plus whatever features add with AddScreen, e.g. the build panel).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class UiRoot : CanvasLayer
    {
        public static UiRoot Instance { get; private set; }
        public Control Root { get; private set; }
        public Hud Hud { get; private set; }
        public TitleScreen Title { get; private set; }
        public CreatorPanel Creator { get; private set; }
        public PauseMenu Pause { get; private set; }

        public override void _Ready()
        {
            Instance = this;
            Layer = 10;
            ProcessMode = ProcessModeEnum.Always;
            Root = new Control { Name = "Root", Theme = UiTheme.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
            Root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(Root);
            Hud = new Hud { Name = "Hud" };
            AddScreen(Hud);
            Title = new TitleScreen { Name = "Title", Visible = false };
            AddScreen(Title);
            Creator = new CreatorPanel { Name = "Creator", Visible = false };
            AddScreen(Creator);
            Pause = new PauseMenu { Name = "Pause", Visible = false };
            AddScreen(Pause);
        }

        /// <summary>Adds a full-rect screen (features add their own panels here).</summary>
        public void AddScreen(Control c)
        {
            c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            if (c.MouseFilter == Control.MouseFilterEnum.Stop) c.MouseFilter = Control.MouseFilterEnum.Ignore;
            Root.AddChild(c);
        }

        public override void _UnhandledInput(InputEvent e)
        {
            var w = GameWorld.Current;
            if (w == null) return;
            if (e.IsActionPressed(Names.Of(GameInput.Cancel)) && !e.IsEcho())
            {
                if (Pause.Visible) { Pause.Close(); GetViewport().SetInputAsHandled(); }
                else if (w.Mode == GameMode.Play) { Pause.Open(); GetViewport().SetInputAsHandled(); }
            }
            else if (GameInput.Typing && e is InputEventKey) return;   // (keys typed into a field are not shortcuts)
            else if (e.IsActionPressed(Names.Of(GameInput.ToggleHud)) && !e.IsEcho()) Hud.ToggleHelp();
            else if (e.IsActionPressed(Names.Of(GameInput.Customize)) && !e.IsEcho() && w.Mode == GameMode.Play && w.Player.Riding == null)
                Main.Instance.OpenCreator(editing: true);
        }
    }
}
