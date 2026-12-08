// The Pets page (L, or the pause menu): every pet of the player's in a list on the left (a portrait, the name, how it is
// doing), the one picked on the right with a bigger portrait, its name to change, and its buttons (call it, tell it to
// stay, whistle, show it on the map, let it go). "Everyone come / stay" over the top. W / S (or the arrows) pick, E
// presses the first button, V tells a dog to stay or come, L or Esc closes. The player stands still while it is open;
// the pets go on living (it does not pause the game).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Pets
{
    public sealed partial class PetsScreen : Control, IPage
    {
        public PetsFeature Feature;
        public string Selected { get; private set; }
        List<Pet> pets = new();
        VBoxContainer list, detail;
        Label sub;
        HBoxContainer everyone, foot;
        PetPortraits portraits;
        LineEdit nameEdit;
        string listSig, detailSig, confirming;
        double refreshT;

        static readonly Color Line = Color.FromHtml("#e2cfa9"), Paper = Color.FromHtml("#fffaf0"), Pick = Color.FromHtml("#ffe9b8");

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            portraits = new PetPortraits { Name = "Portraits" };
            AddChild(portraits);

            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(center);
            var col = UiTheme.VBox(12);
            var panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 18, 8));
            panel.CustomMinimumSize = new Vector2(880, 540);
            center.AddChild(panel);

            var head = UiTheme.HBox(12);
            var title = UiTheme.Label(Loc.T("Pets"), 32);
            title.AddThemeFontOverride("font", UiTheme.Bold);
            head.AddChild(title);
            sub = UiTheme.Label("", 16, UiTheme.Brown);
            sub.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(sub);
            head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            everyone = UiTheme.HBox(8);
            everyone.AddChild(UiTheme.Button(Loc.T("Everyone come"), () => Everyone(false), 16));
            everyone.AddChild(UiTheme.Button(Loc.T("Everyone stay"), () => Everyone(true), 16));
            head.AddChild(everyone);
            col.AddChild(head);

            var body = UiTheme.HBox(16);
            body.SizeFlagsVertical = SizeFlags.ExpandFill;
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(360, 420), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            list = UiTheme.VBox(6);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            scroll.AddChild(list);
            body.AddChild(scroll);
            detail = UiTheme.VBox(12);
            var detailPanel = UiTheme.Panel(detail, UiTheme.Box(Paper, Line, 2, 14, 14, 0));
            detailPanel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            detailPanel.CustomMinimumSize = new Vector2(440, 0);
            body.AddChild(detailPanel);
            col.AddChild(body);

            foot = UiTheme.HBox(16);
            col.AddChild(foot);
            Visible = false;
        }

        public void Open(string select = null)
        {
            if (select != null) Selected = select;
            confirming = null;
            listSig = detailSig = null;
            Visible = true;
            Refresh();
            Hints();
        }

        public void Close()
        {
            Visible = false;
            nameEdit?.ReleaseFocus();
            confirming = null;
        }

        public IReadOnlyList<Pet> Shown => pets;

        public override void _Process(double delta)
        {
            if (!Visible) return;
            refreshT -= delta;
            if (refreshT <= 0) Refresh();
            if (GameInput.Typing) return;
            int i = pets.FindIndex(p => p.Id == Selected);
            if (pets.Count > 0 && GameInput.JustPressed(GameInput.Forward)) Select(pets[Math.Max(0, i - 1)].Id);
            else if (pets.Count > 0 && GameInput.JustPressed(GameInput.Back)) Select(pets[Math.Min(pets.Count - 1, i + 1)].Id);
            else if (GameInput.JustPressed(GameInput.Interact) && Current?.Buttons.FirstOrDefault() is PetButton b) Press(Current, b);
            else if (GameInput.JustPressed(Ambient.DogsFeature.StayAction) && Current?.Stay is { } stay) { stay(!Current.Staying); refreshT = 0.15; }
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho()) return;
            // R renames (typed into the name field, the letter stays there: the field has it first)
            if (e is InputEventKey { Keycode: Key.R } && Current?.Rename != null && !GameInput.Typing)
            {
                StartRename();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (e.IsActionPressed(GameInput.Cancel))
            {
                if (nameEdit != null && nameEdit.HasFocus()) nameEdit.ReleaseFocus();
                else Feature.Toggle(false);
                GetViewport().SetInputAsHandled();
            }
        }

        Pet Current => pets.FirstOrDefault(p => p.Id == Selected);

        public void Select(string id)
        {
            if (Selected == id) return;
            Selected = id;
            confirming = null;
            listSig = detailSig = null;
            Refresh();
        }

        /// <summary>Asks the pets how they are doing again, and redraws what changed.</summary>
        public void Refresh()
        {
            refreshT = 0.4;
            pets = Feature.Collect();
            if (pets.Count > 0 && Current == null) Selected = pets[0].Id;
            portraits.Keep(pets.Select(p => p.Id));
            int dogs = pets.Count(p => p.Group == "Dogs"), horses = pets.Count(p => p.Group == "Horses");
            var parts = new List<string>();
            if (dogs > 0) parts.Add(dogs == 1 ? Loc.T("1 dog") : Loc.F("{0} dogs", dogs));
            if (horses > 0) parts.Add(horses == 1 ? Loc.T("1 horse") : Loc.F("{0} horses", horses));
            sub.Text = string.Join(" · ", parts);
            everyone.Visible = pets.Count(p => p.Stay != null) > 1;

            string ls = string.Join("\n", pets.Select(p => $"{p.Id}|{p.Name}|{p.Kind}|{p.Mood}|{p.Status}|{p.ModelKey}")) + "#" + Selected;
            if (ls != listSig) { listSig = ls; BuildList(); }
            var c = Current;
            string ds = c == null ? "none" : $"{c.Id}|{c.Name}|{c.Mood}|{c.Status}|{c.ModelKey}|{string.Join(",", c.Buttons.Select(b => b.Label))}|{confirming}";
            // (not while its name is being typed: that would throw the typing away)
            if (ds != detailSig && !(nameEdit != null && IsInstanceValid(nameEdit) && nameEdit.HasFocus())) { detailSig = ds; BuildDetail(); }
        }

        // ---- the list

        void BuildList()
        {
            UiTheme.Clear(list);
            if (pets.Count == 0)
            {
                var none = UiTheme.Label(Loc.T("No pets yet.\n\nWild dogs roam all over the valley: walk up to one and press E to tame it."), 17, UiTheme.Brown);
                none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                none.CustomMinimumSize = new Vector2(330, 0);
                list.AddChild(none);
                return;
            }
            string group = null;
            foreach (var p in pets)
            {
                if (p.Group != group)
                {
                    group = p.Group;
                    var g = UiTheme.Label(Loc.T(group).ToUpperInvariant(), 13, UiTheme.Brown);
                    g.AddThemeFontOverride("font", UiTheme.Bold);
                    list.AddChild(g);
                }
                list.AddChild(Row(p));
            }
        }

        Control Row(Pet p)
        {
            bool on = p.Id == Selected;
            var h = UiTheme.HBox(12);
            h.MouseFilter = MouseFilterEnum.Ignore;
            h.AddChild(Portrait(p, 56, true));
            var v = UiTheme.VBox(3);
            v.MouseFilter = MouseFilterEnum.Ignore;
            v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var nm = UiTheme.HBox(6);
            nm.MouseFilter = MouseFilterEnum.Ignore;
            var name = UiTheme.Label(p.Name, 18);
            name.AddThemeFontOverride("font", UiTheme.Bold);
            nm.AddChild(name);
            if (p.Kind == "puppy") nm.AddChild(UiTheme.Label(Loc.T("puppy"), 13, UiTheme.Mute));
            v.AddChild(nm);
            v.AddChild(Pill(p, 13));
            h.AddChild(v);
            var row = UiTheme.Panel(h, UiTheme.Box(on ? Pick : new Color(0, 0, 0, 0), on ? UiTheme.Brown : new Color(0, 0, 0, 0), 2, 12, 8, 0));
            row.MouseFilter = MouseFilterEnum.Stop;
            row.MouseDefaultCursorShape = CursorShape.PointingHand;
            string id = p.Id;
            row.GuiInput += e => { if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left) Select(id); };
            return row;
        }

        /// <summary>How it is doing, in its mood's colours.</summary>
        static Control Pill(Pet p, int size)
        {
            var (bg, ink) = p.Mood switch
            {
                PetMood.WithYou => ("#e3f1dc", "#3f7a33"),
                PetMood.Staying => ("#fbe6c4", "#9a5a12"),
                PetMood.Waiting => ("#dfe9f3", "#3d6488"),
                _ => ("#efe5d6", "#7a5a40"),
            };
            var l = UiTheme.Label(p.Status, size, Color.FromHtml(ink));
            l.AddThemeFontOverride("font", UiTheme.Bold);
            l.MouseFilter = MouseFilterEnum.Ignore;
            var box = UiTheme.Box(Color.FromHtml(bg), Color.FromHtml(bg), 0, 10, 8, 0);
            box.ContentMarginTop = 2; box.ContentMarginBottom = 2;
            var pill = UiTheme.Panel(l, box);
            pill.MouseFilter = MouseFilterEnum.Ignore;
            pill.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            return pill;
        }

        /// <summary>The pet's portrait in a frame, round in the list, a rounded square on its page.</summary>
        Control Portrait(Pet p, int size, bool round)
        {
            int r = round ? size / 2 : 16;
            var inner = new PanelContainer { ClipChildren = ClipChildrenMode.AndDraw, MouseFilter = MouseFilterEnum.Ignore };
            inner.AddThemeStyleboxOverride("panel", UiTheme.Box(PetPortraits.Backdrop, PetPortraits.Backdrop, 0, r - 2, 0, 0));
            inner.AddChild(new TextureRect
            {
                Texture = portraits.Of(p), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                CustomMinimumSize = new Vector2(size - 6, size - 6), MouseFilter = MouseFilterEnum.Ignore,
            });
            var frame = UiTheme.Box(UiTheme.Brown, UiTheme.Brown, 0, r, 0, 0);
            frame.ContentMarginLeft = frame.ContentMarginRight = frame.ContentMarginTop = frame.ContentMarginBottom = round ? 2 : 3;
            var outer = UiTheme.Panel(inner, frame);
            outer.MouseFilter = MouseFilterEnum.Ignore;
            outer.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            return outer;
        }

        // ---- the pet's page

        void BuildDetail()
        {
            UiTheme.Clear(detail);
            nameEdit = null;
            var p = Current;
            if (p == null) return;
            var top = UiTheme.HBox(16);
            top.AddChild(Portrait(p, 168, false));
            var v = UiTheme.VBox(8);
            v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            if (p.Rename != null)
            {
                nameEdit = new LineEdit { Text = p.Name, MaxLength = 20, Flat = true, CaretBlink = true, TooltipText = Loc.T("Type a new name and press Enter") };
                nameEdit.AddThemeFontSizeOverride("font_size", 28);
                nameEdit.AddThemeFontOverride("font", UiTheme.Bold);
                var under = UiTheme.Box(new Color(0, 0, 0, 0), Line, 0, 0, 2, 0);
                under.BorderWidthBottom = 2;
                nameEdit.AddThemeStyleboxOverride("normal", under);
                var underOn = UiTheme.Box(Colors.White, UiTheme.Accent, 0, 6, 4, 0);
                underOn.BorderWidthBottom = 2;
                nameEdit.AddThemeStyleboxOverride("focus", underOn);
                var pet = p;
                nameEdit.TextSubmitted += t => { pet.Rename(t); nameEdit?.ReleaseFocus(); detailSig = null; refreshT = 0.3; };
                v.AddChild(nameEdit);
                v.AddChild(UiTheme.Label(Loc.T("type a new name and press Enter"), 12, UiTheme.Mute));
            }
            else
            {
                var name = UiTheme.Label(p.Name, 28);
                name.AddThemeFontOverride("font", UiTheme.Bold);
                v.AddChild(name);
            }
            v.AddChild(Pill(p, 15));
            top.AddChild(v);
            detail.AddChild(top);

            // where it is: a piece of the map round it and you
            if (p.Body != null && Feature.Sheet is Texture2D sheet)
            {
                var inset = new PetMapInset { Pet = p.Body, Sheet = sheet, CustomMinimumSize = new Vector2(0, 170), MouseFilter = MouseFilterEnum.Ignore };
                var clip = new PanelContainer { ClipChildren = ClipChildrenMode.AndDraw, MouseFilter = MouseFilterEnum.Ignore };
                clip.AddThemeStyleboxOverride("panel", UiTheme.Box(UiTheme.Cream, UiTheme.Cream, 0, 12, 0, 0));
                clip.AddChild(inset);
                var frame = UiTheme.Box(Line, Line, 0, 14, 0, 0);
                frame.ContentMarginLeft = frame.ContentMarginRight = frame.ContentMarginTop = frame.ContentMarginBottom = 2;
                detail.AddChild(UiTheme.Panel(clip, frame));
            }

            var buttons = new HFlowContainer();
            buttons.AddThemeConstantOverride("h_separation", 8);
            buttons.AddThemeConstantOverride("v_separation", 8);
            foreach (var b in p.Buttons)
            {
                var pb = b;
                string label = b.Confirm != null && confirming == b.Id ? b.Confirm : b.Label;
                var btn = UiTheme.Button(label, () => Press(p, pb), 17);
                if (b.Primary) btn.AddThemeStyleboxOverride("normal", UiTheme.Box(Pick, UiTheme.Brown, 2, 10, 10, 3));
                if (b.Confirm != null) btn.AddThemeColorOverride("font_color", Color.FromHtml("#b5523e"));
                buttons.AddChild(btn);
            }
            if (p.Rename != null) buttons.AddChild(UiTheme.Button(Loc.T("Rename"), StartRename, 17));
            if (p.Body != null)
            {
                string id = p.Id;
                buttons.AddChild(UiTheme.Button(Loc.T("Show on map"), () => Feature.ShowOnMap(id), 17));
            }
            detail.AddChild(buttons);
            if (confirming != null)
                detail.AddChild(UiTheme.Label(Loc.T("Press it again to let go: it goes back to the wild, and keeps its name."), 13, UiTheme.Mute));
        }

        /// <summary>Puts the caret in the name field with the old name selected, so typing replaces it.</summary>
        void StartRename()
        {
            if (nameEdit == null || !IsInstanceValid(nameEdit)) return;
            nameEdit.GrabFocus();
            nameEdit.SelectAll();
            nameEdit.CaretColumn = nameEdit.Text.Length;
        }

        void Press(Pet p, PetButton b)
        {
            if (b.Confirm != null && confirming != b.Id) { confirming = b.Id; detailSig = null; Refresh(); return; }
            confirming = null;
            b.Do?.Invoke();
            listSig = detailSig = null;
            refreshT = 0.15;
        }

        void Everyone(bool stay)
        {
            foreach (var p in pets)
                if (p.Stay != null && p.Staying != stay) p.Stay(stay);
            refreshT = 0.15;
        }

        void Hints()
        {
            UiTheme.Clear(foot);
            void Hint(string text, params string[] inputs)
            {
                var h = UiTheme.HBox(5);
                foreach (var i in inputs) h.AddChild(UiTheme.KeyCap(PlayerAction.CapText(i), 13));
                var l = UiTheme.Label(text, 14, UiTheme.Brown);
                l.AddThemeFontOverride("font", UiTheme.Bold);
                h.AddChild(l);
                foot.AddChild(h);
            }
            Hint(Loc.T("choose"), GameInput.Forward, GameInput.Back);
            Hint(Loc.T("first button"), GameInput.Interact);
            Hint(Loc.T("stay / come"), Ambient.DogsFeature.StayAction);
            Hint(Loc.T("rename"), "=R");
            Hint(Loc.T("close"), PetsFeature.Action);
        }
    }
}
