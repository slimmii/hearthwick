// The game's settings, a row each: a name and its choices side by side. The pause menu's Settings and the title screen draw
// them from this one list, so a new setting is one Add (a feature can add its own when it starts). The many settings of the
// graphics have a screen of their own (GraphicsScreen), behind the last row.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed class GameSetting : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        /// <summary>What it does, small under it (null: it speaks for itself).</summary>
        public string Hint { get; init; }
        /// <summary>What there is to choose, which is in force, and what choosing it does (it is kept by whoever owns it).</summary>
        public Func<IEnumerable<(string Text, bool On, Action Pick)>> Choices { get; init; }
        /// <summary>Only while playing (it is about the world one is in).</summary>
        public bool InGame { get; init; }
    }

    public static class GameSettings
    {
        public static readonly Registry<GameSetting> All = new();

        static GameSettings()
        {
            All.Add(new GameSetting
            {
                Id = "language", Name = Loc.N("Language"),
                Choices = () => Loc.Languages.Select(l => (l.Name, l.Code == Loc.Lang, (Action)(() => Language.Choose(l.Code)))),
            });
            All.Add(new GameSetting
            {
                Id = "ui_scale", Name = Loc.N("Interface size"),
                Choices = () => UiScale.Choices.Select(c => (Loc.T(c.Name), Mathf.IsEqualApprox(c.Times, UiScale.Chosen), (Action)(() => UiScale.Choose(c.Times)))),
            });
            All.Add(new GameSetting
            {
                Id = "camera", Name = Loc.N("Camera"), Hint = Loc.N("How the mouse turns the view while walking about."), InGame = true,
                Choices = () => new[] { false, true }.Select(look => (Loc.T(look ? "Mouse look" : "Right-drag"), GameWorld.Current?.Cam.MouseLook == look, (Action)(() => GameWorld.Current?.Cam.ChooseMouseLook(look)))),
            });
            All.Add(new GameSetting
            {
                Id = "minimap", Name = Loc.N("Minimap"), InGame = true,
                Choices = () => new[] { Loc.N("Near"), Loc.N("Far"), Loc.N("Off") }.Select((n, i) => (Loc.T(n), Map?.Mode == i, (Action)(() => Map?.Choose(i)))),
            });
            All.Add(new GameSetting
            {
                Id = "weather_sounds", Name = Loc.N("Weather sounds"), Hint = Loc.N("The rain and the thunder."), InGame = true,
                Choices = () => new[] { true, false }.Select(on => (Loc.T(on ? "On" : "Off"), Skies.Rain.Sounds == on, (Action)(() => Skies.Rain.Sounds = on))),
            });
        }

        static MinimapFeature Map => GameWorld.Current?.Feature<MinimapFeature>();

        /// <summary>Puts the rows in a column, and the way to the graphics. again: what draws them anew after a choice; graphics:
        /// what opens the graphics screen from here.</summary>
        public static void Fill(Container into, bool inGame, Action again, Action graphics)
        {
            foreach (var s in All.All)
                if (inGame || !s.InGame) into.AddChild(Row(Loc.T(s.Name), s.Hint == null ? null : Loc.T(s.Hint), UiTheme.Choices(16, s.Choices().Select(c => (c.Text, c.On, (Action)(() => { c.Pick(); again(); }))).ToArray())));
            var b = UiTheme.Button("screen", Loc.T("Graphics"), graphics, UiTheme.ButtonLook.Plain, 16, new Vector2(0, 38));
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            into.AddChild(Row(Loc.T("Picture"), Loc.T("Quality, full screen, vertical sync, frames a second."), b));
        }

        /// <summary>A name (with a word on it under it) and what belongs to it beside it.</summary>
        public static Control Row(string name, string hint, Control with)
        {
            var h = UiTheme.HBox(14);
            var col = UiTheme.VBox(-1);
            col.CustomMinimumSize = new Vector2(190, 0);
            col.Alignment = BoxContainer.AlignmentMode.Center;
            col.AddChild(UiTheme.Label(name, 17));
            if (hint != null) col.AddChild(UiTheme.Wrapped(hint, 190, 12));
            h.AddChild(col);
            with.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            with.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            h.AddChild(with);
            return h;
        }
    }
}
