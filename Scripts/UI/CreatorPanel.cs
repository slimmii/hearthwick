// The character creator: a parchment panel on the left with tabs (Body, Face, Hair, Outfit, Extras); every change
// rebuilds the player's rig at once, framed by the creator camera. Drag on the character (or A / D) to turn it.
// Rows are built from the part registries, so new styles appear without touching this file.
// OpenFor dresses someone else (a resident of a house, from build mode): then the character stands in a dressing room
// of its own (CreatorStage) behind the panel, and Done / Cancel (Esc) hand the look back to whoever asked. OpenTail does
// the same for the player's look as a mermaid (the mirror in Nerissa's shack, Shack/ShackFeature.cs): tabs of its own, and
// the dressing room under water.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public sealed partial class CreatorPanel : Control
    {
        Appearance a = new();
        Appearance original;
        bool editing;
        string tab = "Body";
        VBoxContainer rows;
        LineEdit nameEdit;
        Label heading;
        HBoxContainer tabs, bottom;
        bool dragging, typing;
        readonly Random rnd = new();
        CreatorStage stage;
        /// <summary>Dressing someone other than the player: what Done does with the look (and Cancel).</summary>
        Action<Appearance> doneFor;
        Action cancelFor;
        bool Other => doneFor != null;

        // (ids of the tabs, and their labels: shown through Loc.T)
        static readonly string[] Tabs = { Loc.N("Body"), Loc.N("Face"), Loc.N("Hair"), Loc.N("Outfit"), Loc.N("Extras") };
        /// <summary>Somebody who is a dwarf (by becoming one) has a dwarf's choices.</summary>
        static readonly string[] DwarfTabs = { Loc.N("Body"), Loc.N("Hair"), Loc.N("Outfit") };
        static readonly string[] TailTabs = { Loc.N("Tail"), Loc.N("Top and crown") };
        /// <summary>Choosing a mermaid's tail (OpenTail): the rest of the look stays.</summary>
        bool tail;
        string tailTab = "Tail";
        Label nameLabel, hint;
        HBoxContainer nameRow;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            stage = new CreatorStage { Name = "Stage", Visible = false };
            AddChild(stage);
            var col = UiTheme.VBox(10);
            col.CustomMinimumSize = new Vector2(470, 0);
            var panel = UiTheme.Panel(col, UiTheme.Box(new Color(UiTheme.Cream, 0.97f), UiTheme.Brown, 3, 18, 20, 8));
            panel.SetAnchorsPreset(LayoutPreset.CenterLeft);
            panel.Position = new Vector2(40, -390);
            panel.CustomMinimumSize = new Vector2(510, 780);
            AddChild(panel);

            heading = UiTheme.Title(Loc.T("Create your villager"), 28);
            heading.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(heading);
            nameRow = UiTheme.HBox(10);
            nameLabel = UiTheme.Label(Loc.T("Name"), 20);
            nameRow.AddChild(nameLabel);
            nameEdit = new LineEdit { PlaceholderText = Loc.T("Your name"), SizeFlagsHorizontal = SizeFlags.ExpandFill, MaxLength = 20 };
            nameEdit.AddThemeFontSizeOverride("font_size", 20);
            nameEdit.TextChanged += t => a.Name = t;
            // (keys typed into the name are not for turning the character, nor for the game behind)
            nameEdit.FocusEntered += () => { if (!GameInput.Typing) { GameInput.Typing = typing = true; } };
            nameEdit.FocusExited += StopTyping;
            nameRow.AddChild(nameEdit);
            col.AddChild(nameRow);

            tabs = UiTheme.HBox(4);
            col.AddChild(tabs);
            var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            rows = UiTheme.VBox(12);
            rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            scroll.AddChild(rows);
            col.AddChild(scroll);
            bottom = UiTheme.HBox(10);
            bottom.Alignment = BoxContainer.AlignmentMode.Center;
            col.AddChild(bottom);

            hint = UiTheme.Label(Loc.T("Drag the character to turn around"), 16, Colors.White, outline: true);
            hint.SetAnchorsPreset(LayoutPreset.CenterBottom);
            hint.GrowHorizontal = GrowDirection.Both;
            hint.GrowVertical = GrowDirection.Begin;
            hint.Position = new Vector2(250, -40);
            AddChild(hint);
        }

        public void Open(Appearance start, bool isEditing)
        {
            doneFor = null; cancelFor = null;
            stage.Visible = false;
            SetTail(false);
            editing = isEditing;
            original = start.Clone();
            a = start.Clone();
            nameEdit.Text = a.Name;
            Relabel();
            heading.Text = editing ? Loc.T("Change your look") : Loc.T("Create your villager");
            UiTheme.Clear(bottom);
            bottom.AddChild(UiTheme.Button("dice", Loc.T("Randomize"), Randomize, UiTheme.ButtonLook.Plain, 18, new Vector2(0, 46)));
            if (editing) bottom.AddChild(UiTheme.Button("close", Loc.T("Cancel"), () => { a = original.Clone(); Apply(); Main.Instance.CloseCreator(a, editing); }, UiTheme.ButtonLook.Plain, 18, new Vector2(0, 46)));
            bottom.AddChild(UiTheme.Button("check", editing ? Loc.T("Done") : Loc.T("Start!"), () => Main.Instance.CloseCreator(a, editing), UiTheme.ButtonLook.Main, 20, new Vector2(140, 46)));
            Visible = true;
            ShowTab(tail ? tailTab : tab);
        }

        /// <summary>Dresses someone else (a resident): the look and name start as given, the character stands in the
        /// dressing room, and Done hands the look (its Name the name typed) to done; Cancel or Esc calls cancelled.</summary>
        public void OpenFor(Appearance start, string title, Action<Appearance> done, Action cancelled = null)
        {
            SetTail(false);
            OpenOther(start, title, done, cancelled);
        }

        /// <summary>The player's tail, top and headpiece as a mermaid; done gets the whole look, only those changed.</summary>
        public void OpenTail(Appearance start, Action<Appearance> done, Action cancelled = null)
        {
            SetTail(true);
            OpenOther(start, Loc.T("Your tail"), done, cancelled);
        }

        void SetTail(bool on)
        {
            tail = on;
            nameRow.Visible = !on;
            stage.Sea(on);
        }

        void OpenOther(Appearance start, string title, Action<Appearance> done, Action cancelled)
        {
            doneFor = done;
            cancelFor = cancelled;
            editing = true;
            original = start.Clone();
            a = start.Clone();
            nameEdit.Text = a.Name;
            Relabel();
            heading.Text = title;
            UiTheme.Clear(bottom);
            bottom.AddChild(UiTheme.Button("dice", Loc.T("Randomize"), Randomize, UiTheme.ButtonLook.Plain, 18, new Vector2(0, 46)));
            bottom.AddChild(UiTheme.Button("close", Loc.T("Cancel"), CancelOther, UiTheme.ButtonLook.Plain, 18, new Vector2(0, 46)));
            bottom.AddChild(UiTheme.Button("check", Loc.T("Done"), FinishOther, UiTheme.ButtonLook.Main, 20, new Vector2(140, 46)));
            stage.Reset();
            stage.Visible = true;
            Visible = true;
            Apply();
            ShowTab(tail ? tailTab : tab);
        }

        /// <summary>The texts made once in _Ready, in the language now (it may have changed since).</summary>
        void Relabel()
        {
            nameLabel.Text = Loc.T("Name");
            nameEdit.PlaceholderText = Loc.T("Your name");
            hint.Text = Loc.T("Drag the character to turn around");
        }

        void FinishOther()
        {
            var done = doneFor;
            var look = a.Clone();
            if (string.IsNullOrWhiteSpace(look.Name)) look.Name = original.Name;
            look.Name = look.Name.Trim();
            Close();
            done?.Invoke(look);
        }

        void CancelOther()
        {
            var cancel = cancelFor;
            Close();
            cancel?.Invoke();
        }

        public void Close()
        {
            StopTyping();
            nameEdit?.ReleaseFocus();
            Visible = false;
            if (stage != null) stage.Visible = false;
            doneFor = null; cancelFor = null;
        }

        void StopTyping()
        {
            if (!typing) return;
            typing = false;
            GameInput.Typing = false;
        }

        public Appearance Current => a;
        /// <summary>Dressing someone other than the player (a resident).</summary>
        public bool DressingOther => Visible && Other;

        void Randomize()
        {
            if (tail) a.RandomTail(rnd);
            else
            {
                var old = a;
                a = old.Another(rnd);
                // (who they are, and the tail they chose, stay)
                if (editing) { a.Name = old.Name; a.CopyTail(old); }
            }
            nameEdit.Text = a.Name;
            Apply();
            ShowTab(tail ? tailTab : tab);
        }

        void Apply()
        {
            if (Other) stage.Show(a);
            else GameWorld.Current?.Player.SetAppearance(a);
        }

        public void ShowTab(string t)
        {
            if (!tail && a.Dwarf && Array.IndexOf(DwarfTabs, t) < 0) t = DwarfTabs[0];
            if (tail) tailTab = t; else tab = t;
            UiTheme.Clear(tabs);
            foreach (var name in tail ? TailTabs : a.Dwarf ? DwarfTabs : Tabs)
            {
                var n = name;
                var b = UiTheme.Button(Loc.T(n), () => ShowTab(n), 17);
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                UiTheme.Look(b, n == t ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Quiet, 10, 6);
                tabs.AddChild(b);
            }
            UiTheme.Clear(rows);
            if (!tail && a.Dwarf) { DwarfRows(t); return; }
            switch (t)
            {
                case "Tail":
                    StyleRow(Loc.T("Tail fin"), CharacterParts.Tails.Ids, id => CharacterParts.Tails.Get(id)?.Name, () => a.Tail, v => a.Tail = v);
                    StyleRow(Loc.T("Pattern"), CharacterParts.TailPatterns.Ids, id => CharacterParts.TailPatterns.Get(id)?.Name, () => a.TailPattern, v => a.TailPattern = v);
                    ColorRow(Loc.T("Scales"), Palette.Sea, () => a.TailColor, v => a.TailColor = v);
                    ColorRow(Loc.T("Second colour"), Palette.Sea, () => a.TailColor2, v => a.TailColor2 = v);
                    ColorRow(Loc.T("Fins"), Palette.Sea, () => a.FinColor, v => a.FinColor = v);
                    break;
                case "Top and crown":
                    StyleRow(Loc.T("Top"), CharacterParts.MerTops.Ids, id => CharacterParts.MerTops.Get(id)?.Name, () => a.MerTop, v => a.MerTop = v);
                    ColorRow(Loc.T("Top colour"), Palette.Sea, () => a.MerTopColor, v => a.MerTopColor = v);
                    StyleRow(Loc.T("In your hair"), CharacterParts.MerHeads.Ids, id => CharacterParts.MerHeads.Get(id)?.Name, () => a.MerHead, v => a.MerHead = v);
                    ColorRow(Loc.T("Its colour"), Palette.Sea, () => a.MerHeadColor, v => a.MerHeadColor = v);
                    break;
                case "Body":
                    ColorRow(Loc.T("Skin"), Palette.Skin, () => a.Skin, v => a.Skin = v);
                    SliderRow(Loc.T("Height"), 0.9f, 1.1f, () => a.Height, v => a.Height = v);
                    SliderRow(Loc.T("Build"), 0.85f, 1.2f, () => a.Build, v => a.Build = v);
                    SliderRow(Loc.T("Head size"), 0.9f, 1.15f, () => a.HeadSize, v => a.HeadSize = v);
                    break;
                case "Face":
                    StyleRow(Loc.T("Eyes"), CharacterParts.Eyes.Ids, id => CharacterParts.Eyes.Get(id)?.Name, () => a.Eyes, v => a.Eyes = v);
                    ColorRow(Loc.T("Eye colour"), Palette.Eyes, () => a.EyeColor, v => a.EyeColor = v);
                    StyleRow(Loc.T("Eyebrows"), CharacterParts.Brows.Ids, id => CharacterParts.Brows.Get(id)?.Name, () => a.Brows, v => a.Brows = v);
                    StyleRow(Loc.T("Mouth"), CharacterParts.Mouths.Ids, id => CharacterParts.Mouths.Get(id)?.Name, () => a.Mouth, v => a.Mouth = v);
                    StyleRow(Loc.T("Nose"), CharacterParts.Noses.Ids, id => CharacterParts.Noses.Get(id)?.Name, () => a.Nose, v => a.Nose = v);
                    ToggleRow(Loc.T("Rosy cheeks"), () => a.Blush, v => a.Blush = v);
                    break;
                case "Hair":
                    StyleRow(Loc.T("Hairstyle"), CharacterParts.Hair.Ids, id => CharacterParts.Hair.Get(id)?.Name, () => a.Hair, v => a.Hair = v);
                    ColorRow(Loc.T("Hair colour"), Palette.Hair, () => a.HairColor, v => a.HairColor = v);
                    break;
                case "Outfit":
                    StyleRow(Loc.T("Outfit"), CharacterParts.Outfits.Ids, id => CharacterParts.Outfits.Get(id)?.Name, () => a.Outfit, v => a.Outfit = v);
                    ColorRow(Loc.T("Main colour"), Palette.Fabric, () => a.OutfitColor, v => a.OutfitColor = v);
                    ColorRow(Loc.T("Accent colour"), Palette.Fabric, () => a.OutfitColor2, v => a.OutfitColor2 = v);
                    ColorRow(Loc.T("Legs"), Palette.Fabric, () => a.PantsColor, v => a.PantsColor = v);
                    ColorRow(Loc.T("Shoes"), Palette.Fabric, () => a.ShoeColor, v => a.ShoeColor = v);
                    break;
                case "Extras":
                    StyleRow(Loc.T("Hat"), CharacterParts.Hats.Ids, id => CharacterParts.Hats.Get(id)?.Name, () => a.Hat, v => a.Hat = v);
                    ColorRow(Loc.T("Hat colour"), Palette.Fabric, () => a.HatColor, v => a.HatColor = v);
                    StyleRow(Loc.T("Accessory"), CharacterParts.Extras.Ids, id => CharacterParts.Extras.Get(id)?.Name, () => a.Extra, v => a.Extra = v);
                    ColorRow(Loc.T("Accessory colour"), Palette.Fabric, () => a.ExtraColor, v => a.ExtraColor = v);
                    break;
            }
        }

        void DwarfRows(string t)
        {
            void Pick(string label, (string Id, string Name)[] of, Func<string> get, Action<string> set) =>
                StyleRow(label, Array.ConvertAll(of, x => x.Id), id => Array.Find(of, x => x.Id == id).Name, get, set);
            switch (t)
            {
                case "Body":
                    ColorRow(Loc.T("Skin"), Palette.Skin, () => a.Skin, v => a.Skin = v);
                    ColorRow(Loc.T("Eye colour"), Palette.Eyes, () => a.EyeColor, v => a.EyeColor = v);
                    SliderRow(Loc.T("Height"), 0.9f, 1.1f, () => a.Height, v => a.Height = v);
                    break;
                case "Hair":
                    if (a.Woman) Pick(Loc.T("Hairstyle"), CharacterParts.DwarfDos, () => a.Beard, v => a.Beard = v);
                    else Pick(Loc.T("Beard"), CharacterParts.Beards, () => a.Beard, v => a.Beard = v);
                    ColorRow(Loc.T("Hair colour"), Palette.DwarfHair, () => a.HairColor, v => a.HairColor = v);
                    break;
                case "Outfit":
                    Pick(Loc.T("Trade"), CharacterParts.TradeNames, () => a.Trade, v => { CharacterParts.TakeUp(a, v); });
                    ColorRow(Loc.T("Main colour"), Palette.DwarfCloth, () => a.OutfitColor, v => a.OutfitColor = v);
                    ColorRow(Loc.T("Accent colour"), Palette.DwarfCloth, () => a.OutfitColor2, v => a.OutfitColor2 = v);
                    break;
            }
        }

        // ---- rows

        void StyleRow(string label, string[] ids, Func<string, string> nameOf, Func<string> get, Action<string> set)
        {
            var box = UiTheme.VBox(4);
            box.AddChild(UiTheme.Section(label));
            var h = UiTheme.HBox(8);
            var value = UiTheme.Label(Loc.T(nameOf(get()) ?? get()), 20);
            value.HorizontalAlignment = HorizontalAlignment.Center;
            value.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            void Step(int d)
            {
                int i = Array.IndexOf(ids, get());
                i = ((i < 0 ? 0 : i + d) % ids.Length + ids.Length) % ids.Length;
                set(ids[i]);
                value.Text = Loc.T(nameOf(ids[i]) ?? ids[i]);
                Apply();
            }
            h.AddChild(Arrow("left", "<", () => Step(-1)));
            h.AddChild(value);
            h.AddChild(Arrow("right", ">", () => Step(1)));
            box.AddChild(h);
            rows.AddChild(box);
        }

        static Button Arrow(string icon, string name, Action press)
        {
            var b = UiTheme.IconButton(icon, name, press, 40);
            b.TooltipText = "";
            return b;
        }

        void ColorRow(string label, Color[] palette, Func<int> get, Action<int> set)
        {
            var box = UiTheme.VBox(4);
            box.AddChild(UiTheme.Section(label));
            var grid = new GridContainer { Columns = 10 };
            grid.AddThemeConstantOverride("h_separation", 6);
            grid.AddThemeConstantOverride("v_separation", 6);
            void Fill()
            {
                UiTheme.Clear(grid);
                for (int i = 0; i < palette.Length; i++)
                {
                    int idx = i;
                    grid.AddChild(UiTheme.Swatch(palette[i], () => { set(idx); Apply(); Fill(); }, get() == i, 34));
                }
            }
            Fill();
            box.AddChild(grid);
            rows.AddChild(box);
        }

        void SliderRow(string label, float min, float max, Func<float> get, Action<float> set)
        {
            var box = UiTheme.VBox(4);
            box.AddChild(UiTheme.Section(label));
            var s = new HSlider { MinValue = min, MaxValue = max, Step = 0.01, Value = get(), CustomMinimumSize = new Vector2(0, 30), FocusMode = FocusModeEnum.None };
            s.ValueChanged += v => { set((float)v); Apply(); };
            box.AddChild(s);
            rows.AddChild(box);
        }

        void ToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            var c = new CheckBox { Text = label, ButtonPressed = get(), FocusMode = FocusModeEnum.None };
            c.AddThemeFontSizeOverride("font_size", 19);
            c.Toggled += v => { set(v); Apply(); };
            rows.AddChild(c);
        }

        // ---- turning the character

        public override void _Input(InputEvent e)
        {
            // dressing someone else, Esc is Cancel (before the dressing room's viewport or build mode see it)
            if (Visible && Other && e.IsActionPressed(Names.Of(GameInput.Cancel)) && !e.IsEcho()) { CancelOther(); GetViewport().SetInputAsHandled(); }
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || Other) return;   // (the dressing room turns its own character)
            var p = GameWorld.Current?.Player;
            if (p == null) return;
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left) dragging = mb.Pressed;
            if (e is InputEventMouseMotion mm && dragging) p.Facing += mm.Relative.X * 0.01f;
        }

        public override void _Process(double delta)
        {
            if (!Visible || Other) return;
            var p = GameWorld.Current?.Player;
            if (p == null) return;
            if (Input.IsActionPressed(Names.Of(GameInput.Left))) p.Facing -= (float)delta * 2f;
            if (Input.IsActionPressed(Names.Of(GameInput.Right))) p.Facing += (float)delta * 2f;
        }
    }
}
