// Playing the guitar by a campfire: sitting on a log of a burning fire, G (the emote key, which waves when standing)
// brings out a guitar and plays the campfire tune on it (Model/GuitarSong.cs: made here, string by string, once, off the
// main thread, at start); G again, or getting up, puts it away. The rig sits with it on the lap and its hands find the
// neck and the strings (Characters/CharacterRig.Guitar.cs), picking to the notes and sliding to the chords.
//
// The tune comes from the guitar, wherever it is (a 3D sound: heard from round the fire, gone a few dozen metres off),
// and from anyone's: whoever is in the guitar pose gets a guitar and plays, so another player's comes with their pose
// (PlayerState.Pose, RigPose.Guitar) and nothing else is sent. Each guitar plays from the start of the tune when it is
// brought out, and fades in and out.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Campfire.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Campfire
{
    [GameFeature("guitar", 331)]
    public sealed partial class GuitarFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>Seconds a guitar takes to come up to full volume, and to die away when it is put down.</summary>
        const float FadeIn = 1.5f, FadeOut = 0.9f;
        /// <summary>How loud (dB), how far the sound carries (metres to half loudness, and to nothing).</summary>
        const float Volume = 3f, Unit = 5f, Reach = 45f;
        /// <summary>Playing this long by a fire writes the deed.</summary>
        const float DeedAfter = 20f;

        GameWorld world;
        CampfireFeature fires;
        Task<AudioStreamWav> rendering;
        AudioStreamWav song;
        readonly Dictionary<IAvatar, Player> playing = new();
        float played;

        /// <summary>A guitar someone plays: the instrument and the sound coming out of it.</summary>
        sealed class Player
        {
            public MeshInstance3D Guitar;
            public AudioStreamPlayer3D Sound;
            public float Level, Clock;   // 0..1 how loud now; seconds into the tune (while there is no sound yet)
            public bool Away;            // put away: fading out
        }

        public void Init(GameWorld w)
        {
            world = w;
            fires = w.Feature<CampfireFeature>();
            Name = "Guitars";
            // (the tune is made once, a few hundred milliseconds, off the main thread)
            rendering = Task.Run(Make);
        }

        static AudioStreamWav Make()
        {
            var s = GuitarSong.Render();
            var data = new byte[s.Length * 2];
            for (int i = 0; i < s.Length; i++)
            {
                short v = (short)Math.Clamp((int)MathF.Round(s[i] * 32767f), short.MinValue, short.MaxValue);
                data[2 * i] = (byte)(v & 0xff); data[2 * i + 1] = (byte)((v >> 8) & 0xff);
            }
            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = GuitarSong.Rate, Stereo = false, Data = data,
                LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = s.Length,
            };
        }

        AudioStreamWav Song
        {
            get
            {
                if (song == null && rendering is { IsCompleted: true })
                {
                    if (rendering.IsCompletedSuccessfully) song = rendering.Result;
                    else { GD.PrintErr("[guitar] the tune failed: " + rendering.Exception?.GetBaseException().Message); rendering = null; }
                }
                return song;
            }
        }

        /// <summary>Whether the player can bring out the guitar here (on a log of a burning fire), or why not.</summary>
        public string Problem()
        {
            var p = world.Player;
            // (in a rowboat, adrift: Boats/BoatsFeature.cs lets it drift when the guitar comes out)
            // (or in a carriage, its driver too: the horse knows the way, Carriages/CarriagesFeature.cs)
            if (p.Riding is Boats.Boat || InCarriage) return p.Fainted ? Loc.N("Not now.") : null;
            if (fires?.SeatFire(p) is not Fire f || !p.Sitting) return Loc.N("Sit down by a campfire, in a boat or in a carriage to play.");
            if (!f.Lit(fires.Now)) return Loc.N("Light the fire first.");
            return null;
        }

        bool InCarriage => world.Feature<Carriages.CarriagesFeature>()?.Aboard != null;

        public void Play(bool on)
        {
            var p = world.Player;
            if (on == p.Strumming) return;
            if (on && Problem() is string why) { world.Toast(Loc.T(why)); return; }
            p.Strumming = on;
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            var p = world.Player;
            bool boat = p.Riding is Boats.Boat, carriage = InCarriage;
            if (world.Mode == GameMode.Play && !GameInput.Typing && GameInput.JustPressed(GameInput.Emote) && (boat || carriage || fires?.SeatFire(p) != null))
                Play(!p.Strumming);
            if (p.Strumming && !p.Sitting && !boat && !carriage) p.Strumming = false;
            if (p.Strumming)
            {
                played += dt;
                // (in a carriage it is a deed of its own: CarriagesFeature.Deeds)
                if (played > DeedAfter && !carriage) world.Feature<Journal.JournalFeature>()?.Deed(boat ? "boat_song" : "campfire_song");
            }
            else played = 0f;

            // a guitar for whoever plays, put away when they stop
            Tend(p, dt);
            foreach (var o in SharedWorld.Others) Tend(o, dt);
            List<IAvatar> gone = null;
            foreach (var (who, g) in playing)
            {
                if (who != p && !SharedWorld.Others.Contains(who)) g.Away = true;
                if (!g.Away) continue;
                g.Guitar.Visible = false;
                g.Level = Mathf.MoveToward(g.Level, 0f, dt / FadeOut);
                Loudness(g);
                if (g.Level <= 0f) (gone ??= new()).Add(who);
            }
            if (gone != null)
                foreach (var who in gone)
                {
                    var g = playing[who];
                    g.Guitar.QueueFree(); g.Sound.QueueFree();
                    playing.Remove(who);
                }
        }

        void Tend(IAvatar who, float dt)
        {
            var rig = who.Present ? who.Rig : null;
            bool on = rig != null && GodotObject.IsInstanceValid(rig) && rig.Pose == RigPose.Guitar;
            playing.TryGetValue(who, out var g);
            if (!on) { if (g != null) g.Away = true; return; }
            if (g == null || g.Away)
            {
                if (g != null) { g.Guitar.QueueFree(); g.Sound.QueueFree(); }
                g = new Player
                {
                    Guitar = new MeshInstance3D { Name = "Guitar", Mesh = GuitarMeshes.Guitar },
                    Sound = new AudioStreamPlayer3D
                    {
                        Name = "Tune", UnitSize = Unit, MaxDistance = Reach, VolumeDb = -80f,
                        AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                    },
                };
                AddChild(g.Guitar); AddChild(g.Sound);
                playing[who] = g;
            }
            Settle(rig, g);
            g.Guitar.Visible = true;
            if (!g.Sound.Playing && Song is AudioStreamWav s) { g.Sound.Stream = s; g.Sound.Play(0f); }
            g.Level = Mathf.MoveToward(g.Level, 1f, dt / FadeIn);
            Loudness(g);
            // the hands go with the tune: a pluck at each note, the left hand along the neck with the chord
            double t = g.Sound.Playing ? g.Sound.GetPlaybackPosition() : (g.Clock += dt);
            var (since, str) = GuitarSong.LastPluck(t);
            rig.GuitarPick = Mathf.Exp(-(float)since * 14f);
            rig.GuitarString = str;
            float fret = GuitarSong.ChordAt(t + 0.15) switch { "Em7" => 0.2f, "G" => 0.35f, "Cadd9" => 0.5f, "Am7" => 0.6f, _ => 0.75f };
            rig.GuitarFret = Mathf.MoveToward(rig.GuitarFret, fret, dt * 2.5f);
        }

        /// <summary>The guitar on the lap, the sound from its middle.</summary>
        static void Settle(CharacterRig rig, Player g)
        {
            var at = rig.BodyTransform * CharacterRig.GuitarAt;
            g.Guitar.GlobalTransform = at;
            g.Sound.GlobalPosition = at.Origin;
        }

        /// <summary>Whoever plays was moved since (they ride in a carriage): their guitars go along.</summary>
        public void Settle()
        {
            foreach (var (who, g) in playing) if (!g.Away && who.Present && GodotObject.IsInstanceValid(who.Rig)) Settle(who.Rig, g);
        }

        static void Loudness(Player g) => g.Sound.VolumeDb = g.Level <= 0.001f ? -80f : Volume + Mathf.LinearToDb(g.Level);

        // ---- MCP

        public string StateKey => "guitar";
        public JsonNode McpState()
        {
            var arr = new JsonArray();
            foreach (var (who, g) in playing)
                arr.Add(new JsonObject
                {
                    ["who"] = who.DisplayName, ["me"] = who == world.Player, ["away"] = g.Away, ["level"] = Math.Round(g.Level, 2),
                    ["sound_playing"] = g.Sound.Playing, ["at_s"] = g.Sound.Playing ? Math.Round(g.Sound.GetPlaybackPosition(), 2) : null,
                    ["chord"] = g.Sound.Playing ? GuitarSong.ChordAt(g.Sound.GetPlaybackPosition()) : null,
                });
            return new JsonObject
            {
                ["tune_ready"] = Song != null, ["tune_seconds"] = Math.Round(GuitarSong.Length, 1), ["strumming"] = world.Player.Strumming,
                ["can_play"] = Problem() == null, ["why_not"] = Problem(), ["guitars"] = arr,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("guitar_play", "Brings out the guitar and plays the campfire tune (as G sitting on a log of a burning fire, in a boat or in a carriage), or puts it away " +
                "(on=false). sit=true first sits the player on a free log of the nearest burning fire. `hold` tries another place for the guitar " +
                "on the lap (the hips' frame: x, y, z, yaw, roll, tilt, and size) until the game restarts. Returns the guitar state (as game_state.guitar).",
                S.Object(("on", S.Bool("Play (default true) or put it away.")), ("sit", S.Bool("Sit by the nearest burning fire first (teleports).")),
                    ("hold", S.Arr("Try the guitar here: [x, y, z, yaw, roll, tilt, size].", S.Num("x y z yaw roll tilt size")))), async (c, a) =>
                {
                    bool on = a.Bool("on", true);
                    if (on && a.Bool("sit", false) && fires?.SeatFire(world.Player) == null) await fires.SitByFire(c);
                    if (a.Has("hold") && a.Node("hold") is JsonArray h && h.Count >= 6)
                    {
                        float F(int i) => (float)h[i].GetValue<double>();
                        CharacterRig.GuitarAt = CharacterRig.GuitarHold(new Vector3(F(0), F(1), F(2)), F(3), F(4), F(5), h.Count > 6 ? F(6) : 1f);
                    }
                    if (on && Problem() is string why) throw new McpToolException(why);
                    Play(on);
                    await c.WaitUntil(() => !on || Song != null, 10, "the tune to be made");
                    await c.Frames(3);
                    return McpToolResult.Json(McpState());
                }, mutates: true);
        }
    }
}
