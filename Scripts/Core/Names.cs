// StringNames made once. A C# string handed to Godot where it wants a StringName (a shader parameter, a global one, an
// input action) is turned into a new StringName at every call: a native string, a weak reference to it, an entry in the
// engine's list of disposables and a finalizer. Called every frame by a hundred fish or a cloud's dozen parameters, that is
// tens of thousands a second, and each garbage collection has to go through all of them: that is what made its pauses
// long (World/Hitches.cs reports them). Whatever is called every frame passes its names through Names.Of.
using System.Collections.Generic;
using Godot;

namespace Hearthwick
{
    public static class Names
    {
        static readonly Dictionary<string, StringName> made = new();

        /// <summary>The engine has one list of actions and keys held for the whole program. Where several games run in one (Core/Copies.cs)
        /// each calls its actions by names of its own, or one player's step forward would be everybody's: from here on Of(action)
        /// is that name (GameInput.Define says so for every action there is).</summary>
        public static StringName Own(string action)
        {
            if (Core.Copies.Name is not { } copy) return Of(action);
            lock (made) return made[action] = new StringName(copy + ":" + action);
        }

        /// <summary>The StringName of s, made the first time it is asked for and kept.</summary>
        public static StringName Of(string s)
        {
            if (s == null) return null;
            lock (made)
            {
                if (!made.TryGetValue(s, out var n)) made[s] = n = new StringName(s);
                return n;
            }
        }

        /// <summary>(One that is a StringName already stays what it is.)</summary>
        public static StringName Of(StringName s) => s;
    }
}
