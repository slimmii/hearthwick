// Who stands at the mine's head and across the hall from it: Gruvar, the overseer, who lets nobody down with bare hands; Tinna, the
// toolsmith, who makes the pickaxe; Kaupi, the provisioner, who buys what does not grow under a mountain (Trade/Model/Market.cs has what
// he pays, TraderFolk.cs his looks and lines). They are the same in every game and talk to its own player; nothing is sent. They are
// made off the main thread the first time somebody is in the city.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Player;
using Hearthwick.Trade;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    /// <summary>A dwarf who stands at the mine.</summary>
    public sealed partial class Miner : Stander
    {
        public Appearance Look;
        public string Trade;
        public Func<string> Verb, Prompt;
        public Action Talk;
        protected override Appearance Looks => Look;
        public override string Called => Look.Name;
        protected override string Over => $"{Look.Name}, {Loc.T(Trade)}";
        public override float InteractRadius => 3.2f;
        public override string InteractVerb => Verb?.Invoke() ?? Loc.T("Talk");
        public override string InteractPrompt => Prompt?.Invoke() ?? base.InteractPrompt;
        public override void Interact(PlayerCharacter p) => Talk();
    }

    public sealed partial class MineFeature
    {
        public const string Overseer = "Gruvar", Toolsmith = "Tinna";

        static readonly Appearance GruvarLook = new()
        {
            Name = Overseer, Kin = "dwarf_m", Trade = "miner", Beard = "fork", Skin = 2, HairColor = 5, EyeColor = 3, Eyes = "ovals", Mouth = "smile", Nose = "none", Blush = true,
            OutfitColor = 6, OutfitColor2 = 1, PantsColor = 14, ShoeColor = 12, Hat = "miner", Extra = "none", Outfit = "tunic", Hair = "bob", Height = 1.05f, Build = 1f, HeadSize = 1f,
        };
        static readonly Appearance TinnaLook = new()
        {
            Name = Toolsmith, Kin = "dwarf_f", Trade = "smith", Beard = "bun", Skin = 1, HairColor = 3, EyeColor = 2, Eyes = "lashes", Mouth = "smile", Nose = "none", Blush = true,
            OutfitColor = 0, OutfitColor2 = 11, PantsColor = 10, ShoeColor = 12, Hat = "kerchief", Extra = "none", Outfit = "tunic", Hair = "bob", Height = 1f, Build = 1f, HeadSize = 1f,
        };

        Miner gruvar, tinna, kaupi;
        Task<Dictionary<string, MeshBuilder>>[] baking;
        int folkPut;
        bool warned;
        int chatG, chatT;

        void InitFolk()
        {
            gruvar = new Miner { Name = "Gruvar", Look = GruvarLook, Trade = Loc.N("the mine's overseer"), Talk = TalkGruvar };
            tinna = new Miner { Name = "Tinna", Look = TinnaLook, Trade = Loc.N("the toolsmith"), Talk = TalkTinna, Verb = () => HasPick ? Loc.T("Talk") : Loc.T("Ask for a pickaxe"), Prompt = () => HasPick ? Loc.F("Talk to {0}", Toolsmith) : Loc.F("Ask {0} for a pickaxe", Toolsmith) };
            var traders = world.Feature<TradersFeature>();
            var t = Market.Traders.Get(Market.Provisioner);
            kaupi = new Miner { Name = "Kaupi", Look = TraderFolk.Of(Market.Provisioner).Looks, Trade = t.Trade };
            kaupi.Verb = () => Loc.T("Sell"); kaupi.Prompt = () => Loc.F("Sell to {0}", t.Name);
            float into = halls.Plan.Yaw + Mathf.Pi;
            var buyer = new Buyer
            {
                Trader = t, Who = kaupi, Place = "his stall in the Halls of Emberhold, the dwarves' city", Front = At(MP.DealerX, 0.05f, MP.DealerZ + 3.1f), Yaw = into + Mathf.Pi, Known = () => halls.Been,
                Shown = () => Loc.F("{0} in {1}", t.Name, Loc.T(HallsPlan.Name)),
            };
            kaupi.Talk = () => traders?.Open(buyer);
            if (traders != null) traders.Add(buyer);
            void Place(Miner m, float x, float y, float z) { m.Rest = into; m.Position = At(x, y, z); }
            // (behind the counters; the frames of forge and stall look down the hall)
            Place(gruvar, MP.OverseerX, 0f, MP.OverseerZ);
            Vector3 a = HoldMeshes.SmithStep, b = HoldMeshes.DealerStep;
            Place(tinna, MP.SmithX - a.X, a.Y + HoldMeshes.StepUp, MP.SmithZ - a.Z);
            Place(kaupi, MP.DealerX - b.X, b.Y + HoldMeshes.StepUp, MP.DealerZ - b.Z);
        }
        Miner[] Folk => new[] { gruvar, tinna, kaupi };

        void NewFolk() { warned = false; chatG = chatT = 0; foreach (var m in Folk) if (m.IsInsideTree()) m.Hush(); }

        void StepFolk(float dt)
        {
            if (folkPut < 3)
            {
                // (without a screen there is nothing to bake: they are built where they stand)
                baking ??= System.Array.ConvertAll(Folk, m => CharacterRig.Bake(m.Look));
                if (!baking[folkPut].IsCompleted) return;
                if (!baking[folkPut].IsFaulted && !CharacterRig.MakeSome(baking[folkPut].Result)) return;
                var who = Folk[folkPut];
                if (!baking[folkPut].IsFaulted) who.Baked = baking[folkPut].Result;
                AddChild(who);
                world.Interactables.Add(who);
                var body = new StaticBody3D { Name = who.Name + "Body", CollisionLayer = Terrain.LayerProp, CollisionMask = 0, Position = who.Position + Vector3.Up * 0.7f };
                body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.32f, Height = 1.4f } });
                AddChild(body);
                folkPut++;
                return;
            }
            bool show = halls.Shown || unseen;
            var me = world.Player.GlobalPosition;
            foreach (var m in Folk)
            {
                if (m.Visible != show) m.Visible = show;
                if (!halls.PlayerIn) continue;
                m.Rig.Animate = show;
                m.Step(dt, world);
            }
            // (whoever walks up to the lift with bare hands is told)
            if (!warned && !HasPick && world.Mode == GameMode.Play && halls.PlayerIn && gruvar.Position.DistanceTo(me) < 7f) { warned = true; TalkGruvar(); }
        }

        void TalkGruvar()
        {
            gruvar.Wave();
            if (!HasPick)
            {
                gruvar.Say(chatG++ % 2 == 0 ? Loc.N("Hold it! Nobody goes down my shaft with bare hands. {0} makes the pickaxes, at the forge right here beside the lift. Ask her for one, then come back.")
                    : Loc.N("Still no pickaxe? You can't scratch gems out with your fingernails. Believe me. {0}, at the forge, she'll fix you up."), Toolsmith);
                return;
            }
            gruvar.Say((chatG++ % 6) switch
            {
                0 => Loc.N("Now that's a pickaxe. Into the cage with you, and pull the lever. Mind your beard. Well, mind your head."),
                1 => Loc.N("Rose quartz and amethyst lie high up, in the grey stone. The deeper the gallery, the harder the rock, and the dearer what's in it."),
                2 => Loc.N("Look for little crystals poking out of the stone. Where there are small ones, the big one is next door."),
                3 => Loc.N("Every morning at six the mountain closes up again. New rock, new gems. When you hear the bell, finish up: half a minute later we haul everybody out."),
                4 => Loc.N("Right at the bottom the stone is black and warm. That's emberstone. If you ever see an opal down there, sit down first."),
                _ => Loc.N("Never carry what you can cart. The rails lay themselves behind you, don't ask me how, and a cart rolls along: hop in and it takes you back to the lift."),
            });
        }

        /// <summary>Gruvar will not have it: down with bare hands.</summary>
        void Refuse()
        {
            if (gruvar.IsInsideTree()) { chatG = 0; TalkGruvar(); }
            world.Toast(Loc.F("You need a pickaxe first: {0}, the toolsmith, makes them, at the forge beside the lift.", Toolsmith));
        }

        void TalkTinna()
        {
            tinna.Wave();
            if (!HasPick)
            {
                if (Bag == null || Bag.Bag.Room(BagItems.Pickaxe) <= 0) return;
                tinna.Say(Loc.N("{0} sent you, didn't he? Hold out your arm. Hmm. There: ash wood, good steel, and a rune for luck. It's yours. Bring it back in one piece, or at least in few."), Overseer);
                FlyTo(BagItems.Pickaxe, tinna.GlobalPosition + Vector3.Up * 1.1f, world.Player);
                Bag.Put(BagItems.Pickaxe);
                Journal?.Deed("pickaxe");
                return;
            }
            tinna.Say((chatT++ % 5) switch
            {
                0 => Loc.N("Let the weight of it do the work. You only have to be stubborn."),
                1 => Loc.N("Greystone gives after two good blows. Slate takes three, granite four, emberstone five. I counted."),
                2 => Loc.N("Blunt? One of mine? Go and hit something harder, then we'll talk."),
                3 => Loc.N("I'm a toolsmith. Swords are for people who can't make a hinge."),
                _ => Loc.N("Sell your gems up in the towns, not down here. We've got shelves full of them, and nobody to sell them to but each other."),
            });
        }

        /// <summary>Down in the station for the first time.</summary>
        void Arrived()
        {
            if (Dug > 0) return;
            world.Toast(Loc.F("Hold {0} or the left mouse button to break the block before you. Little crystals in the rock mean a gem is near.", GameInput.KeyName(GameInput.Interact)));
        }

        /// <summary>For the minimap; on the map they are the pages' own (HallsFeature.Places).</summary>
        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (plan == null || !halls.PlayerIn) yield break;
            foreach (var p in PlayerIn ? PlacesBelow() : PlacesAbove())
                if (p.Sign is MapSign sign) yield return new MapMark(At(p.At.Y, PlayerIn ? MP.StationY : 0f, p.At.X), p.Label, p.Id, sign);
        }

        /// <summary>What of the mine stands in the city, and what is down there (HallsFeature.Places).</summary>
        public IEnumerable<HallsFeature.Place> PlacesAbove()
        {
            if (plan == null) yield break;
            yield return new(new Vector2(MP.LiftZ, MP.LiftX), Loc.T("The mine's lift"), MapSign.Twinkle, "mine_lift");
            if (tinna != null) yield return new(new Vector2(MP.SmithZ, MP.SmithX), $"{Toolsmith}, {Loc.T(tinna.Trade)}", MapSign.Shop, "mine_smith");
            if (kaupi != null) yield return new(new Vector2(MP.DealerZ, MP.DealerX), $"{kaupi.Look.Name}, {Loc.T(kaupi.Trade)}", MapSign.Wagon, TradersFeature.MarkOf(Market.Traders.Get(Market.Provisioner)));
        }
        public IEnumerable<HallsFeature.Place> PlacesBelow()
        {
            if (plan != null) yield return new(new Vector2(MP.LiftZ, MP.LiftX), Loc.T("The mine's lift"), MapSign.Twinkle, "mine_lift");
        }
    }
}
