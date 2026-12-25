// A lot in the rock of the dwarves' halls (LotSite.Halls; what is built there: Model/RockStyle.cs, BuildingMesher.Rock.cs).
// It is a lot like any other (saved, sent, built on, lived in), but it lies under the mountain where nobody may ever come: until
// somebody nears the hold's gate it sleeps, a model and nothing else (no node, no mesh, no collision, no step). The halls
// wake it (Dwarves/HallsFeature.Homes.cs). What lies over it, and what is seen round it when one looks down into it, is the
// halls' too. For a sign it has a tablet of stone by its door.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed partial class LotNode
    {
        /// <summary>Not made yet: there is only its model.</summary>
        public bool Asleep => far == null;
        /// <summary>Meshes made off the main thread for the next Rebuild.</summary>
        BuildingMeshes ready;

        /// <summary>Makes a sleeping lot. meshes: what BuildingMesher.Begin made of its model already (null: they are made now).</summary>
        public void Wake(BuildingMeshes meshes = null)
        {
            if (!Asleep) return;
            MakeNodes();
            ready = meshes;
            Rebuild();
        }

        /// <summary>Does anybody see into it: the player inside, somebody building, or a door that is not shut?</summary>
        bool Open => PlayerInside || Editing || ajar;
        bool was;

        /// <summary>May it be given back: an empty plot of land; in the rock a hollow with nothing in it.</summary>
        public bool Bare => Model.IsEmpty || Rock && Model.Props.Count == 0 && Model.Residents.Count == 0;

        /// <summary>The floor one looks down into, while the player is inside or somebody builds here.</summary>
        public int ShownLevel => Editing ? Math.Min(ViewLevel, RockStyle.Floors - 1) : insideLevel;
        public bool Laid => !Asleep && (Editing || PlayerInside);

        /// <summary>Taken out of the picture (a neighbour in the rock is laid open), and what one bumps into of it lets the camera through.</summary>
        public bool Ghosted { get; private set; }

        public void Ghost(bool on)
        {
            if (Ghosted == on || Asleep) return;
            Ghosted = on;
            near.Visible = !on;
            ApplyView();
        }

        bool posed;
        float insideReach;
        /// <summary>Shown as a photograph from above wants it: its insides drawn, whoever sees in (Dwarves/HallsFeature.Photo.cs).</summary>
        public void Pose(bool on)
        {
            if (posed == on || Asleep) return;
            posed = on;
            near.Visible = on || !Ghosted;
            // (the camera hangs over the middle of the city: what is far from it is wanted as well)
            var (_, _, f, p, _) = levelMeshes[0];
            if (on) insideReach = f.VisibilityRangeEnd;
            f.VisibilityRangeEnd = p.VisibilityRangeEnd = on ? 0f : insideReach;
            ApplyView();
        }

        // ---- the curtain: the camera stays on the street when a door stands open, or it would go in under the ceilings, where only
        // half of what is there is drawn, and lose who it follows behind the front

        StaticBody3D curtain;

        void MakeCurtain()
        {
            AddChild(curtain = new StaticBody3D { Name = "Curtain", CollisionLayer = 0, CollisionMask = 0 });
            curtain.AddChild(new CollisionShape3D
            {
                Shape = new BoxShape3D { Size = new Vector3(Model.W * Tile, HoldMeshes.FrontTop, 0.3f) },
                Position = new Vector3(Model.W * Tile / 2f, HoldMeshes.FrontTop / 2f, 0f),
            });
        }

        // ---- the tablet: at the left end of the front, off the wall

        Vector3 TabletLocal => new(0.86f, 0.04f, -1.12f);
        const float TabletY = 0.86f;
        static readonly Color Gilt = Palette.Hex("#f2c766");

        void BuildTablet()
        {
            var b = new MeshBuilder();
            HoldMeshes.Furnish(b, () => HoldMeshes.HomeTablet(b));
            var sign = b.ToInstance("Sign");
            sign.Position = TabletLocal;
            near.AddChild(sign);
            float Wide(string s) => SignFont.GetStringSize(s, HorizontalAlignment.Left, -1, TitlePx).X * LetterSize;
            float textW = Wide(Site.Name), word = 0.01f;
            foreach (var part in Site.Name.Split(' ')) word = Math.Max(word, Wide(part));
            const float room = 0.8f;
            titleLabel = Lettering(SignFont, Math.Min(Mathf.Clamp((int)(TitlePx * room * 1.5f / Mathf.Max(textW, 0.01f)), 44, 78), (int)(TitlePx * room * 0.76f / word)), Gilt);
            titleLabel.Text = Site.Name;
            titleLabel.Width = room / LetterSize;
            titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            titleLabel.LineSpacing = -10;
            titleLabel.Position = TabletLocal + new Vector3(0f, TabletY, -0.125f);
            titleLabel.VisibilityRangeEnd = 45f;
            near.AddChild(titleLabel);
        }
    }
}
