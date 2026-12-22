// The sunken places off the coast (where: Model/SeaPlaces.cs, from the seed; their meshes: SeaRuinMeshes.cs): two wrecks,
// the drowned town of Underholm round its chapel, a lighthouse that stands up out of the deep, and the crystal grotto at
// the bottom of the trench. A place is made off the main thread when someone first comes near it, put in a part a frame,
// and drawn while the camera is under the water. One swims in at the doors and out at the broken roofs. The chapel's bell still rings (E): the authority is
// asked, and every game hears it; and it tolls by itself every few hours by the shared clock, for whoever is looking for
// the town. Nothing is saved.
//
// Being at one writes it into the journal (its chapter about the sea), with a toast of its name; SeaCreaturesFeature.cs
// does the same for what swims there. What was found is on the map, and what Nerissa told of (Shack/ShackFeature.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Diving.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.SeaLife.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.SeaLife
{
    /// <summary>The chapel's bell: it swings where it hangs, and rings.</summary>
    public sealed partial class SeaBell : Node3D, IInteractable
    {
        public SeaRuinsFeature Ruins;
        float swing, phase;
        AudioStreamPlayer3D sound;
        bool due;

        public override void _Ready()
        {
            var b = new MeshBuilder(SeaMat.Still);
            SeaRuinMeshes.Bell(b);
            AddChild(new MeshInstance3D { Mesh = b.ToMesh() });
            sound = new AudioStreamPlayer3D { Name = "Toll", UnitSize = 16f, MaxDistance = 240f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance };
            AddChild(sound);
            _ = SeaSound.Bell;
        }

        public bool Swinging => swing > 0.05f;
        /// <summary>(The ringer hears their own bell at once: it does not ring again when the word comes back.)</summary>
        public bool JustTolled => swing > 0.8f;

        public void Toll() { swing = 1f; phase = 0f; due = true; }

        public override void _Process(double delta)
        {
            if (due && SeaSound.Bell is AudioStreamWav s) { due = false; sound.Stream = s; sound.Play(); }
            if (swing <= 0f) return;
            float dt = (float)delta;
            phase += dt * 2.6f;
            swing = Mathf.Max(0f, swing - dt / 9f);
            Rotation = new Vector3(0.62f * swing * swing * Mathf.Sin(phase), 0f, 0f);
        }

        public Vector3 InteractPoint => GlobalPosition - GlobalBasis.Y * 0.6f;
        public float InteractRadius => 3f;
        public string InteractPrompt => Loc.T("Ring the bell");
        public Vector3 MarkerPoint => GlobalPosition + Vector3.Up * 0.1f;
        public bool CanInteract(PlayerCharacter p) => p.Riding == null && swing < 0.75f;
        public void Interact(PlayerCharacter p) => Ruins.Ring();
    }

    [GameFeature("sea_ruins", 340)]
    public sealed partial class SeaRuinsFeature : Node3D, IGameFeature, UI.IMapMarks
    {
        /// <summary>A place is built from this far off, and drawn from this near (metres from its edge).</summary>
        const float Build = 130f, Sight = 92f;
        /// <summary>The town is there from further off: its bell carries a long way (Toll's MaxDistance), and tolls every so many hours.</summary>
        const float BuildTown = 230f; const int TollHours = 3;

        sealed class Site
        {
            public SeaPlace Place;
            public Node3D Node;
            public int Built;
            /// <summary>The parts made off the main thread (Start), in order: null till each is there.</summary>
            public Made[] Ready;
            public System.Threading.Tasks.Task Making;
            public bool Done => Built >= Place.Parts.Count;
        }

        GameWorld world;
        readonly List<Site> sites = new();
        SeaBell bell;
        float pollIn;
        int tolled = -1;

        public IReadOnlyList<SeaPlace> Places { get; private set; } = Array.Empty<SeaPlace>();
        /// <summary>The sunken place the player is at, if any.</summary>
        public SeaPlace Here { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            Places = SeaPlaces.Get(w.HF);
            foreach (var p in Places) sites.Add(new Site { Place = p });
            SharedWorld.On("sea_bell", (who, _) => TollAll());
            SharedWorld.OnEvent("sea_bell", _ => { if (bell?.JustTolled == false) bell.Toll(); });
        }

        /// <summary>The player rings the bell: every game hears it.</summary>
        public void Ring()
        {
            world.Feature<JournalFeature>()?.Deed("sea_bell");
            bell?.Toll();
            if (!SharedWorld.Ask("sea_bell")) SharedWorld.Tell(null, "sea_bell", "");
        }

        void TollAll()
        {
            if (bell?.JustTolled == false) bell.Toll();
            SharedWorld.Tell(null, "sea_bell", "");
        }

        public void Tick(double delta)
        {
            var cam = world.Cam?.Camera;
            if (cam == null) return;
            var c = cam.GlobalPosition; var me = world.Player.GlobalPosition;
            bool under = world.Time.Submerged > 0f, building = false;
            foreach (var s in sites)
            {
                float far = MathF.Min(Off(s.Place, c), Off(s.Place, me));
                // (made off the main thread, put in a thing a frame: whoever swims this far has time)
                if (!s.Done && far < (s.Place.Kind == SeaPlaceKind.Town ? BuildTown : Build) && !building)
                {
                    if (s.Making == null && s.Ready == null) Start(s);
                    building = BuildNext(s);
                }
                if (s.Node != null) { bool show = under && far < Sight; if (s.Node.Visible != show) s.Node.Visible = show; }
            }
            // (the same hour in every game, so nothing is sent; only under the water one hears it)
            int hour = (int)world.Time.Hour;
            if (hour != tolled) { if (tolled >= 0 && hour % TollHours == 0 && under && bell?.JustTolled == false) bell.Toll(); tolled = hour; }
            pollIn -= (float)delta;
            if (pollIn > 0f) return;
            pollIn = 0.5f;
            Look();
        }

        static float Off(SeaPlace p, Vector3 at) => new Vector2(at.X - p.At.X, at.Z - p.At.Z).Length() - p.Radius;

        /// <summary>Where the player is: the sunken places go into the journal, and the bottom of the trench.</summary>
        void Look()
        {
            var p = world.Player;
            var g = p.GlobalPosition;
            Here = p.Diving && !p.Fainted ? SeaPlaces.At(world.HF, g.X, g.Y, g.Z) : null;
            if (world.Mode != GameMode.Play || !p.Diving || p.Fainted || world.Feature<JournalFeature>() is not JournalFeature book) return;
            if (p.DiveDepth > WorldLayout.TrenchDepth - 14f) book.Deed("trench");
            if (Here == null) return;
            if (book.Note(JournalFeature.Place, Here.JournalId, Here.Name, Here.Name).New)
            {
                world.Toast(Loc.T(Here.Name));
                if (Here.Kind is SeaPlaceKind.Wreck or SeaPlaceKind.DeepWreck) book.Deed("wreck");
                if (Places.All(q => book.Book.Has(JournalFeature.Place, q.JournalId))) book.Deed("every_sea_place");
            }
        }

        // ---------------------------------------------------------------- found, and told of

        bool Wrote(string id) => world.Feature<JournalFeature>()?.Book.Has(JournalFeature.Place, id) ?? false;

        /// <summary>The place to tell the player of, seen from there: the one they know of and have not found, else the nearest
        /// one they never heard of; null when they have been everywhere.</summary>
        public SeaPlace ToTell(P2 from) => Places.Where(q => !Wrote(q.JournalId)).OrderBy(q => Wrote(q.ToldId) ? 0 : 1).ThenBy(q => (q.At - from).Length).FirstOrDefault();

        /// <summary>The player heard of it: it is on their map from now on. True the first time.</summary>
        public bool Tell(SeaPlace p) => world.Feature<JournalFeature>()?.Note(JournalFeature.Place, p.ToldId, p.Name, p.Name).New ?? false;

        /// <summary>What the map calls it: only what it is (its name is in the journal).</summary>
        static string MapName(SeaPlaceKind k) => k switch { SeaPlaceKind.Town => Loc.T("Town"), SeaPlaceKind.Lighthouse => Loc.T("Lighthouse"), SeaPlaceKind.Grotto => Loc.T("Grotto"), _ => Loc.T("Wreck") };

        public IEnumerable<UI.MapMark> MapMarks(GameWorld w)
        {
            foreach (var p in Places)
            {
                bool been = Wrote(p.JournalId);
                if (been || Wrote(p.ToldId)) yield return new UI.MapMark(new Vector3(p.At.X, 0f, p.At.Z), been ? MapName(p.Kind) : null, p.JournalId, been ? UI.MapSign.Sunken : UI.MapSign.Twinkle);
            }
        }

        // ---------------------------------------------------------------- building

        /// <summary>What a part is made of, worked out off the main thread (Make): its meshes, their creases shaded, the moss
        /// grown on it and the faces one bumps into. Putting it in (Put) is all that is left for the main thread.</summary>
        sealed class Made
        {
            public SeaPart Part;
            public Transform3D Xf;
            public MeshBuilder Shown, Dress, Moss;
            public Vector3[] Faces;
        }

        /// <summary>Makes part i of a place (any thread: what it reads of the engine is passed in). moss: grow it too (only
        /// to look at: not without a screen).</summary>
        static Made Make(SeaPlace place, int i, Heightfield hf, bool plain, bool grow)
        {
            var part = place.Parts[i];
            var b = new MeshBuilder(SeaMat.Ruin) { Coarse = 1, Bevel = 0.022f };   // (one bumps into these very faces: alike at every graphics level)
            var d = new MeshBuilder(SeaMat.Ruin);                                  // what it is dressed with: only to look at
            MeshBuilder look = null;                                               // what one sees of it, where that is finer than what one bumps into
            float moss = 0f, cell = 0.7f, size = 0.55f;
            var turn = new Basis(Vector3.Up, part.Yaw);
            var at = new Vector3(part.At.X, part.Y, part.At.Z);
            switch (part.Kind)
            {
                case SeaPartKind.Wreck:
                    SeaRuinMeshes.Wreck(b, part.Seed); SeaRuinMeshes.WreckDress(d, part.Seed); moss = 0.12f; cell = 0.5f; size = 0.4f;
                    // (heeled over to the side her planks are gone from, or away from it)
                    turn *= new Basis(Vector3.Back, part.Seed == 0 ? -0.34f : 0.42f) * new Basis(Vector3.Right, part.Seed == 0 ? 0.05f : -0.07f);
                    break;
                case SeaPartKind.Barrel: SeaRuinMeshes.Barrel(b); if ((part.Seed & 1) == 0) { turn *= new Basis(Vector3.Right, Mathf.Pi / 2f); at.Y += 0.36f; } break;
                case SeaPartKind.Chest: SeaRuinMeshes.Chest(b); break;
                case SeaPartKind.Chapel: SeaRuinMeshes.Chapel(b); SeaRuinMeshes.ChapelDress(d); moss = 0.6f; cell = 0.52f; size = 0.4f; break;
                case SeaPartKind.House: SeaRuinMeshes.House(b, part.Seed); SeaRuinMeshes.HouseDress(d, part.Seed); moss = 0.6f; cell = 0.5f; size = 0.36f; break;
                case SeaPartKind.Fountain: SeaRuinMeshes.Fountain(b); SeaRuinMeshes.FountainDress(d); moss = 0.3f; cell = 0.45f; size = 0.32f; break;
                case SeaPartKind.Column: SeaRuinMeshes.Column(b, part.Seed); SeaRuinMeshes.ColumnDress(d, part.Seed); moss = 0.6f; cell = 0.34f; size = 0.3f; break;
                case SeaPartKind.Lighthouse: SeaRuinMeshes.Lighthouse(b); SeaRuinMeshes.LighthouseDress(d); moss = 0.55f; cell = 0.55f; size = 0.42f; break;
                case SeaPartKind.Grotto: SeaRuinMeshes.Grotto(b); if (!plain) SeaRuinMeshes.Grotto(look = new MeshBuilder(SeaMat.Ruin), true); SeaRuinMeshes.GrottoDress(d); moss = 0.8f; cell = 0.8f; size = 0.55f; break;
            }
            var xf = new Transform3D(turn, at);
            // (weathered and overgrown as Tidecoil is: the deeper the darker and greener)
            float up = at.Y - place.Surface;
            foreach (var m in new[] { b, d, look })
            {
                if (m == null) continue;
                m.Split(SeaMat.Ruin, SeaMat.Still, c => c.A < 0.4f);
                if (moss > 0f) Nagas.NagaMoss.Weather(m, SeaMat.Still, up, SeaRuinMeshes.Leaves);
            }
            MeshBuilder green = null;
            if (moss > 0f && grow)
            {
                bool Under(Vector3 p) { var q = xf * p; return q.Y < hf.Height(q.X, q.Z) - 0.15f; }
                green = Nagas.NagaMoss.Grow(b, SeaMat.Still, SeaMat.Still, 700 + part.Seed + (i + 1) * 13, new Nagas.NagaMoss.Growth(moss, cell, false, size), plain, Under, up);
                if (green.IsEmpty) green = null;
            }
            var made = new Made { Part = part, Xf = xf, Shown = look ?? b, Dress = d.IsEmpty ? null : d, Moss = green, Faces = b.Faces() };
            made.Shown.Prepare(); made.Dress?.Prepare(); made.Moss?.Prepare();
            return made;
        }

        /// <summary>Starts making a place's parts off the main thread, one after the other; Tick puts them in a frame each.</summary>
        void Start(Site s)
        {
            // (the materials are made here, on the main thread, before anything off it asks for them)
            _ = SeaMat.Ruin; _ = SeaMat.Still; _ = SeaRuinMeshes.Leaves;
            var hf = world.HF; bool plain = GraphicsFeature.Started.PlainShapes, grow = DisplayServer.GetName() != "headless";
            var place = s.Place; var ready = s.Ready = new Made[place.Parts.Count];
            s.Making = System.Threading.Tasks.Task.Run(() =>
            {
                for (int i = 0; i < ready.Length; i++) System.Threading.Volatile.Write(ref ready[i], Make(place, i, hf, plain, grow));
            });
        }

        /// <summary>Puts in the next part of a place: the one made off the main thread if it is there, else made now (the MCP
        /// tools build a place at once). False: it is not ready yet.</summary>
        bool BuildNext(Site s, bool wait = false)
        {
            var made = s.Ready == null ? null : System.Threading.Volatile.Read(ref s.Ready[s.Built]);
            if (made == null)
            {
                if (s.Making is { IsFaulted: true } t) { GD.PushError($"the sunken place {s.Place.Id} was not made: {t.Exception}"); s.Making = null; s.Ready = null; }
                if (s.Making != null && !wait) return false;
                if (s.Making != null) s.Making.Wait();
                made = s.Ready?[s.Built] ?? Make(s.Place, s.Built, world.HF, GraphicsFeature.Started.PlainShapes, DisplayServer.GetName() != "headless");
            }
            Put(s, made);
            return true;
        }

        void Put(Site s, Made made)
        {
            if (s.Node == null) { s.Node = new Node3D { Name = s.Place.Id, Visible = false }; AddChild(s.Node); }
            s.Built++;
            var part = made.Part;
            var node = new Node3D { Name = part.Kind.ToString(), Transform = made.Xf };
            node.AddChild(new MeshInstance3D { Mesh = made.Shown.ToMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            if (made.Dress != null) node.AddChild(new MeshInstance3D { Name = "Dress", Mesh = made.Dress.ToMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            if (made.Moss != null) node.AddChild(new MeshInstance3D { Name = "Moss", Mesh = made.Moss.ToMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            // (what one sees is what one bumps into)
            var body = new StaticBody3D { CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = made.Faces, BackfaceCollision = true } });
            node.AddChild(body);
            void Light(Vector3 p, string hex, float energy, float range) => node.AddChild(new OmniLight3D
            {
                Position = p, LightColor = Palette.Hex(hex), LightEnergy = energy, OmniRange = range, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 55f, DistanceFadeLength = 15f,
            });
            switch (part.Kind)
            {
                case SeaPartKind.Chapel:
                    Light(new(0f, 3.4f, 4.2f), "#ffd9a0", 1.5f, 9f);
                    Light(new(0f, 3.4f, -2.4f), "#8fd8f0", 1.6f, 9f);
                    Light(new(0f, 4.6f, -10.5f), "#ffe2b0", 5f, 16f);      // (the front, and the way up to the door)
                    bell = new SeaBell { Name = "Bell", Ruins = this, Position = SeaRuinMeshes.BellAt };
                    node.AddChild(bell);
                    world.Interactables.Add(bell);
                    break;
                case SeaPartKind.Column: Light(SeaRuinMeshes.LampAt(part.Seed) + Vector3.Up * 0.5f, (part.Seed & 1) == 0 ? "#8ff6ee" : "#ffdca0", 4f, 12f); break;
                case SeaPartKind.Fountain: Light(new(0.5f, 4f, -0.6f), "#8ff6ee", 4.5f, 16f); break;
                case SeaPartKind.Lighthouse: Light(new(0f, 2.4f, 0f), "#ffdc90", 3f, 14f);
                    Light(new(0f, 3.8f, -7.5f), "#ffe2b0", 2.8f, 13f);
                    Light(new(0f, 20.5f, 0f), "#ffdc90", 4f, 16f); break;
                case SeaPartKind.Chest: Light(new(0f, 1f, 0f), "#ffd070", 1.5f, 4.5f); break;
                case SeaPartKind.Grotto:
                    Light(new(0f, 4.6f, 0f), "#8ff0ea", 5f, 17f);
                    Light(new(-5f, 2.6f, 3.4f), "#c79bff", 3.5f, 10f);
                    Light(new(5f, 2.6f, 2.6f), "#ffa8dc", 3f, 10f);
                    Light(new(0f, 3f, -5.6f), "#8fb8ff", 3f, 10f);
                    Light(new(0f, 3.5f, -13.5f), "#8ff0ea", 3.5f, 12f);      // (what falls out of the way in)
                    break;
            }
            s.Node.AddChild(node);
        }

        // ---------------------------------------------------------------- MCP

        /// <summary>Where to swim up to a place from: outside it, level with its door (the lighthouse's, the chapel's), and the
        /// yaw that looks at it.</summary>
        public static (Vector3 At, float Yaw) Outside(Heightfield hf, SeaPlace p)
        {
            float yaw = p.Yaw, off = p.Kind switch { SeaPlaceKind.Town => 19f, SeaPlaceKind.Grotto => 15f, SeaPlaceKind.Lighthouse => 14f, _ => 13f };
            // (a wreck from the side, the others from the front)
            float side = p.Kind is SeaPlaceKind.Wreck or SeaPlaceKind.DeepWreck ? -Mathf.Pi / 2f : 0f;
            var fwd = new P2(-MathF.Sin(yaw + side), -MathF.Cos(yaw + side));
            var at = p.At + fwd * off;
            float floor = hf.Height(at.X, at.Z), y = MathF.Min(MathF.Max(floor + 2.2f, p.Ground + 3f), p.Surface - 2.5f);
            return (new Vector3(at.X, MathF.Max(y, floor + 1.2f), at.Z), yaw + side + Mathf.Pi);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("sea_places", "The sunken places off the coast (for tests): the wrecks, the drowned town with its chapel, the lighthouse and the grotto, " +
                "nearest first, how deep, which the player has found. go: one by id floats the player (diving, breath full) outside it, facing it; inside: " +
                "true puts them in the chapel, the lighthouse or the grotto. ring: rings the chapel's bell when in reach.", S.Object(
                    ("go", S.Str("a place's id", "marigold", "grey_heron", "underholm", "lighthouse", "grotto")), ("inside", S.Bool("inside it rather than outside (default false)")),
                    ("ring", S.Bool("ring the chapel's bell"))), async (c, a) =>
                {
                    var p = c.W.Player;
                    string go = a.Str("go", ""), problem = null;
                    if (go != "")
                    {
                        var pl = Places.FirstOrDefault(q => q.Id == go) ?? throw new McpToolException($"no place '{go}' in this sea: " + string.Join(", ", Places.Select(q => q.Id)));
                        var (at, yaw) = Outside(c.W.HF, pl);
                        if (a.Bool("inside", false))
                        {
                            var part = pl.Parts.First(q => q.Kind is SeaPartKind.Chapel or SeaPartKind.Lighthouse or SeaPartKind.Grotto or SeaPartKind.Wreck);
                            var (x, y, z) = part.Kind switch { SeaPartKind.Chapel => (0f, 1.6f, -4.6f), SeaPartKind.Lighthouse => (0f, 2.6f, -2f), SeaPartKind.Wreck => (0f, 3.6f, 2f), _ => (0f, 2f, -5f) };
                            var q2 = SeaPlaces.Put(part.At, part.Yaw, x, z);
                            at = new Vector3(q2.X, part.Y + y, q2.Z); yaw = part.Yaw + Mathf.Pi;
                        }
                        var site = sites.First(q => q.Place == pl);
                        while (!site.Done) BuildNext(site, true);
                        await DiveTo(c, at, yaw);
                    }
                    if (a.Bool("ring", false))
                    {
                        if (bell == null || bell.GlobalPosition.DistanceTo(p.GlobalPosition) > bell.InteractRadius + 2f) problem = "the bell is not in reach";
                        else { Ring(); await c.Frames(3); }
                    }
                    var arr = new JsonArray();
                    var book = c.W.Feature<JournalFeature>()?.Book;
                    foreach (var q in Places.OrderBy(q => Off(q, p.GlobalPosition)))
                        arr.Add(new JsonObject
                        {
                            ["id"] = q.Id, ["name"] = q.Name, ["at"] = new JsonArray(Math.Round(q.At.X, 1), Math.Round(q.At.Z, 1)), ["depth"] = Math.Round(q.Depth, 1), ["yaw_deg"] = Math.Round(Mathf.RadToDeg(q.Yaw)),
                            ["off_coast"] = Math.Round(q.At.Z - WorldLayout.CoastZ(q.At.X)), ["distance"] = Math.Round(Off(q, p.GlobalPosition) + q.Radius, 1), ["found"] = book?.Has(JournalFeature.Place, q.JournalId) ?? false,
                            ["parts"] = new JsonArray(q.Parts.Select(x => (JsonNode)new JsonArray(x.Kind.ToString(), Math.Round(x.At.X, 1), Math.Round(x.Y, 1), Math.Round(x.At.Z, 1))).ToArray()),
                        });
                    var o = new JsonObject { ["places"] = arr, ["here"] = Here?.Id, ["bell"] = bell == null ? null : new JsonObject { ["at"] = McpCtx.V3(bell.GlobalPosition), ["swinging"] = bell.Swinging } };
                    if (problem != null) o["problem"] = problem;
                    return McpToolResult.Json(o);
                }, mutates: true);
        }

        /// <summary>For the tests: the player there under the water, with a full breath, looking along yaw.</summary>
        public static async System.Threading.Tasks.Task DiveTo(McpCtx c, Vector3 at, float yaw)
        {
            var p = c.W.Player;
            p.Teleport(at, yaw);
            p.DiveNow();
            c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.1f; c.W.Cam.Snap();
            await c.Frames(8);
        }
    }
}
