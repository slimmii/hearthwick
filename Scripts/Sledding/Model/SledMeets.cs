// The races on the sled run as they are under way (engine-free): who is in one, whether they wait for others, are on their way up, race or are down. The
// game that keeps the living world has them (SleddingFeature.cs) and tells everybody what changes; the others have copies. Whoever calls a race with
// others about waits for them a while (Gather); then everybody is brought to the start, each by their own game, and says so (Ready); once all of them are
// there, or after WaitUp, they are counted down together (Run). Everyone rides their own sled and hands in their own time; the place is by the times of all
// of them, Ansgar's and Liv's too.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Core;

namespace Hearthwick.Sledding.Model
{
    public enum SledPhase { Gather, Up, Run, Over }

    public sealed class SledRider
    {
        public int Net;
        public string Key = "", Name = "";
        public bool Ready, Gone;
        /// <summary>Their time (hundredths; 0: not down yet), and the flags they took.</summary>
        public int Time, Flags;
        /// <summary>Of two with the same time the one who handed it in first comes first.</summary>
        public int Order;
        public bool In => !Gone && Time == 0;
    }

    public sealed class SledMeet
    {
        public int Id, By, Day;
        public string Kind = "";
        public SledPhase Phase;
        /// <summary>When this phase ends by itself (the keeper's clock), and how long that is from now (for the copies).</summary>
        public double Until;
        public double Left;
        public readonly List<SledRider> Riders = new();
        /// <summary>The times of the two who ride along (hundredths), as the first one down told them.</summary>
        public int[] Theirs = Array.Empty<int>();

        public SledRider Of(int net) { foreach (var r in Riders) if (r.Net == net && !r.Gone) return r; return null; }
        public int IndexOf(int net) => Riders.FindIndex(r => r.Net == net && !r.Gone);

        /// <summary>The place a time gives now (1: the first).</summary>
        public int PlaceOf(SledRider me) => 1 + Theirs.Count(t => t > 0 && t < me.Time) + Riders.Count(r => r != me && !r.Gone && r.Time > 0 && (r.Time < me.Time || r.Time == me.Time && r.Order < me.Order));

        public JsonObject ToJson(double now) => new()
        {
            ["id"] = Id, ["by"] = By, ["day"] = Day, ["kind"] = Kind, ["phase"] = (int)Phase, ["left"] = Math.Round(Math.Max(0.0, Until - now), 1), ["theirs"] = new JsonArray(Theirs.Select(t => (JsonNode)t).ToArray()),
            ["riders"] = new JsonArray(Riders.Select(r => (JsonNode)new JsonObject { ["net"] = r.Net, ["name"] = r.Name, ["ready"] = r.Ready, ["gone"] = r.Gone, ["time"] = r.Time, ["flags"] = r.Flags, ["order"] = r.Order }).ToArray()),
        };
        public static SledMeet Read(JsonNode o)
        {
            var m = new SledMeet { Id = (int)o["id"], By = (int)o["by"], Day = (int)o["day"], Kind = (string)o["kind"], Phase = (SledPhase)(int)o["phase"], Left = (double)o["left"], Theirs = ((JsonArray)o["theirs"]).Select(t => (int)t).ToArray() };
            foreach (var r in (JsonArray)o["riders"]) m.Riders.Add(new SledRider { Net = (int)r["net"], Name = (string)r["name"], Ready = (bool)r["ready"], Gone = (bool)r["gone"], Time = (int)r["time"], Flags = (int)r["flags"], Order = (int)r["order"] });
            return m;
        }
    }

    public sealed class SledMeets
    {
        /// <summary>So long somebody waits for others to join (s), so long for everybody to be at the start, so long a race lasts at most.</summary>
        public const double WaitFor = 20, WaitUp = 10, Longest = 200;
        /// <summary>A time no sled can come down in, in seconds: nobody is written down with it.</summary>
        public const float Fastest = 15f;

        public readonly List<SledMeet> All = new();
        /// <summary>A race changed (it is told to everybody), or begins now.</summary>
        public Action<SledMeet> Changed = _ => { };
        public Action<SledMeet> Started = _ => { };
        int next, order;

        public void Clear() => All.Clear();
        /// <summary>Is somebody still coming down? One race at a time: the next waits till the run is clear.</summary>
        public bool OnTheRun { get { foreach (var m in All) if (m.Phase is SledPhase.Up or SledPhase.Run) return true; return false; } }

        /// <summary>The race somebody is in and not down from yet, or null.</summary>
        public SledMeet Of(int net) { foreach (var m in All) if (m.Phase != SledPhase.Over && m.Of(net) is { Time: 0 }) return m; return null; }
        public SledMeet Gathering { get { foreach (var m in All) if (m.Phase == SledPhase.Gather) return m; return null; } }

        /// <summary>Somebody wants to go down. With others about it waits for them. Null, or why not (English).</summary>
        public string Call(string kind, int net, string key, string name, bool others, int day, double now)
        {
            if (SledKinds.Get(kind) == null) return Loc.N("Not now");
            if (Of(net) != null) return Loc.N("You are in a race already");
            if (Gathering is { } g) return g.Kind == kind ? Join(g.Id, net, key, name, now) : Loc.N("A race is about to start: join that one");
            var m = new SledMeet { Id = ++next, By = net, Day = day, Kind = kind, Phase = SledPhase.Gather, Until = now + (others ? WaitFor : 0) };
            m.Riders.Add(new SledRider { Net = net, Key = key, Name = name });
            All.Add(m);
            if (others || OnTheRun) Changed(m); else Up(m, now);
            return null;
        }

        public string Join(int id, int net, string key, string name, double now)
        {
            var m = All.Find(x => x.Id == id);
            if (m == null || m.Phase != SledPhase.Gather) return Loc.N("They are off already");
            if (Of(net) != null) return Loc.N("You are in a race already");
            if (m.Riders.Count(r => !r.Gone) >= SledKinds.Most) return Loc.N("There is no sled left");
            m.Riders.RemoveAll(r => r.Gone);
            m.Riders.Add(new SledRider { Net = net, Key = key, Name = name });
            // (whoever comes at the last moment is waited for a little)
            m.Until = Math.Max(m.Until, now + 4);
            Changed(m);
            return null;
        }

        /// <summary>Whoever called it does not wait any longer.</summary>
        public void Go(int net, double now) { if (Gathering is not { } m || m.By != net) return; if (OnTheRun) { m.Until = now; Changed(m); } else Up(m, now); }

        void Up(SledMeet m, double now) { m.Riders.RemoveAll(r => r.Gone); m.Phase = SledPhase.Up; m.Until = now + WaitUp; Changed(m); }

        public void Ready(int net, double now)
        {
            if (Of(net) is not { Phase: SledPhase.Up } m) return;
            m.Of(net).Ready = true;
            if (m.Riders.TrueForAll(r => r.Ready || r.Gone)) Begin(m, now);
        }

        void Begin(SledMeet m, double now)
        {
            foreach (var r in m.Riders) if (!r.Ready) r.Gone = true;
            m.Phase = SledPhase.Run; m.Until = now + Longest;
            if (m.Riders.TrueForAll(r => r.Gone)) { End(m, now); return; }
            Changed(m);
            Started(m);
        }

        /// <summary>Somebody gives up, falls off, is carried away or is not in the game any more.</summary>
        public void Leave(int net, double now)
        {
            if (Of(net) is not { } m) return;
            m.Of(net).Gone = true;
            if (m.Phase == SledPhase.Gather && m.By == net && m.Riders.Find(r => !r.Gone) is { } heir) m.By = heir.Net;
            if (m.Riders.TrueForAll(r => !r.In)) End(m, now);
            else if (m.Phase == SledPhase.Up && m.Riders.TrueForAll(r => r.Ready || r.Gone)) Begin(m, now);
            else Changed(m);
        }

        /// <summary>Somebody is down: their place, or 0 (they were in no race, or nobody can be that fast).</summary>
        public int Done(int net, int time, int flags, int[] theirs, double now, out SledMeet m)
        {
            m = Of(net);
            if (m is not { Phase: SledPhase.Run } || time < Fastest * 100f || time > Longest * 100) { m = null; return 0; }
            var r = m.Of(net);
            r.Time = time; r.Flags = Math.Clamp(flags, 0, 99); r.Order = ++order;
            if (m.Theirs.Length == 0 && theirs != null) m.Theirs = theirs.Take(SledKinds.Riders.Length).ToArray();
            int place = m.PlaceOf(r);
            if (m.Riders.TrueForAll(x => !x.In)) End(m, now); else Changed(m);
            return place;
        }

        void End(SledMeet m, double now) { m.Phase = SledPhase.Over; m.Until = now + 5; Changed(m); }

        /// <summary>Time goes on: waits end, races that lasted too long are over, those who left the game are out.</summary>
        public void Step(double now, Func<int, bool> here)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var m = All[i];
                if (m.Phase == SledPhase.Over) { if (now > m.Until) All.RemoveAt(i); continue; }
                foreach (var r in m.Riders) if (r.In && !here(r.Net)) { Leave(r.Net, now); break; }
                if (now <= m.Until || m.Phase == SledPhase.Over) continue;
                if (m.Phase == SledPhase.Gather) { if (!OnTheRun) Up(m, now); }
                else if (m.Phase == SledPhase.Up) Begin(m, now);
                else { foreach (var r in m.Riders) if (r.Time == 0) r.Gone = true; End(m, now); }
            }
        }
    }
}
