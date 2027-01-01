// Command line arguments after "--": --name or --name=value. (Godot's own arguments come before "--".)
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Core
{
    public static class Args
    {
        static Dictionary<string, string> all;

        public static IReadOnlyDictionary<string, string> All
        {
            get
            {
                if (all != null) return all;
                all = new Dictionary<string, string>();
                foreach (var a in OS.GetCmdlineUserArgs())
                {
                    if (!a.StartsWith("--")) continue;
                    var s = a[2..];
                    int eq = s.IndexOf('=');
                    if (eq < 0) all[s] = "";
                    else all[s[..eq]] = s[(eq + 1)..];
                }
                return all;
            }
        }

        /// <summary>These instead of the command line's: a game that is one of several in its program (Copies).</summary>
        public static void Use(IReadOnlyDictionary<string, string> args) => all = new(args);

        public static bool Has(string name) => All.ContainsKey(name);
        public static string Get(string name, string def = null) => All.TryGetValue(name, out var v) ? v : def;
        public static float GetFloat(string name, float def) => All.TryGetValue(name, out var v) && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : def;
    }
}
