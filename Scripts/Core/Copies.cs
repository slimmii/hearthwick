// Several games in one program (docs/agents.md): AI players share one, a game each, where each used to be a program of its own.
// The game was written for one player to a program: its features, its world and its settings are static. So each further game
// gets its own load of the game's code (an AssemblyLoadContext): every static field is there again, and no feature has to know that it is
// not alone. Godot's own C# library stays the one of the program, so all of them talk to the same engine; what that has only one
// of is kept apart here and in a few places that ask:
//  - the physics and the cameras: each game lives in a viewport with a World3D of its own (Top; ask Root(tree), not tree.Root);
//  - keys held and actions: each calls them by names of its own (Names.Own), and an event goes to its own viewport (GameInput.Feed);
//  - what does not change once the ground is made and is large is made once for all of them (World/Solids.cs).
// Only for games nobody looks at (Agents/AgentFeature.cs: agent_another): they share the frame rate, and the program ends for all of them at once.
// A game that is done is not taken down (a load of code is never let go of): its player leaves and the next one has it (AgentGateway).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Godot;

namespace Hearthwick.Core
{
    public static class Copies
    {
        /// <summary>What this game is called among those of its program (null: it is the first, or the only one), and where it lives.</summary>
        public static string Name { get; private set; }
        public static Viewport Top { get; private set; }

        /// <summary>The top of this game's tree: the program's window, or its own viewport in it.</summary>
        public static Viewport Root(SceneTree tree) => Top ?? tree.Root;

        sealed class Own : AssemblyLoadContext
        {
            readonly AssemblyLoadContext outside;
            public Own(string name, AssemblyLoadContext outside) : base(name) { this.outside = outside; }
            // (everything but the game itself: Godot's library above all, or its objects would be strangers to each other)
            protected override Assembly Load(AssemblyName n) => outside.LoadFromAssemblyName(n);
        }

        static int opened;

        /// <summary>The file this game was loaded from. (Godot loads it from memory, so it does not say.)</summary>
        static string Dll()
        {
            var mine = typeof(Copies).Assembly;
            string file = mine.GetName().Name + ".dll";
            return new[]
            {
                mine.Location, Path.Combine(AppContext.BaseDirectory, file),
                OS.HasFeature("template") ? "" : ProjectSettings.GlobalizePath("res://.godot/mono/temp/bin/Debug/" + file),
            }.FirstOrDefault(f => !string.IsNullOrEmpty(f) && File.Exists(f));
        }

        /// <summary>Starts another game in this program, with this one's flags but for those given (main thread; only the first game does). It builds
        /// its world a step a frame, as any does. Null, or why not.</summary>
        public static string Open(SceneTree tree, IReadOnlyDictionary<string, string> flags)
        {
            if (Name != null) return "only the first game of a program opens another";
            if (!Art.PlainMeshes.Unseen) return "only games nobody looks at share a program";
            var dll = Dll();
            if (dll == null) return "the game's own file is nowhere to be found";
            string name = "game" + (++opened + 1);
            var asm = new Own(name, AssemblyLoadContext.GetLoadContext(typeof(Copies).Assembly)).LoadFromAssemblyPath(dll);
            // (built anew since this one started: the two would not understand each other)
            if (asm.ManifestModule.ModuleVersionId != typeof(Copies).Module.ModuleVersionId) return "the game has been built anew since this one started";

            var args = Args.All.ToDictionary(kv => kv.Key, kv => kv.Value);
            foreach (var (k, v) in flags) args[k] = v;
            var top = new SubViewport
            {
                Name = name, OwnWorld3D = true, Size = new Vector2I(1600, 900), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = true,
            };
            asm.GetType(typeof(Copies).FullName).GetMethod(nameof(Settle), BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { name, top, args });
            var main = (Node)Activator.CreateInstance(asm.GetType(typeof(Main).FullName));
            main.Name = "Main";
            top.AddChild(main);
            tree.Root.AddChild(top);
            GD.Print($"[copies] {name} starts in this program ({dll})");
            return null;
        }

        /// <summary>Called in the new game's own code, before anything else of it runs.</summary>
        static void Settle(string name, Viewport top, IReadOnlyDictionary<string, string> args)
        {
            (Name, Top) = (name, top);
            Args.Use(args);
        }
    }
}
