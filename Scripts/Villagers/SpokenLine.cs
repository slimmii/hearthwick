// What a villager or a resident says, kept as its English template and what goes into it, so that every game shows it in
// its own language (Loc) while what is sent (the net's resident_say / villager_say, Events.Spoke, the AI agents' inbox)
// stays English. Packed into one string for Say and the net: the parts joined by \u001f (a greeting's name, the
// template, its arguments). A plain text (no \u001f) is a fixed line, as BecomeFeature's.
using System;
using System.Globalization;

namespace Hearthwick.Villagers
{
    public readonly struct SpokenLine
    {
        const char Sep = '\u001f';
        /// <summary>An argument that starts with this is a thing's name: translated, and written in lower case.</summary>
        public const char Thing = '\u0001';

        /// <summary>The name of whoever is greeted first ("Oh, hello Ann! ..."), or null.</summary>
        public readonly string Greet;
        public readonly string Template;
        public readonly string[] Args;

        public SpokenLine(string greet, string template, params string[] args)
        {
            Greet = string.IsNullOrEmpty(greet) ? null : greet;
            Template = template ?? "";
            Args = args ?? Array.Empty<string>();
        }

        /// <summary>A packed line (or a plain one): what Say is given and the net carries.</summary>
        public static string Pack(string greet, string template, params string[] args)
        {
            if (greet == null && (args == null || args.Length == 0)) return template;
            return (greet ?? "") + Sep + template + (args is { Length: > 0 } ? Sep + string.Join(Sep, args) : "");
        }

        public static SpokenLine Unpack(string packed)
        {
            if (string.IsNullOrEmpty(packed) || packed.IndexOf(Sep) < 0) return new SpokenLine(null, packed ?? "");
            var parts = packed.Split(Sep);
            return new SpokenLine(parts[0], parts[1], parts[2..]);
        }

        /// <summary>In English (what is sent and what the agents read).</summary>
        public string English => Make(false);

        /// <summary>In the language now (what the speech bubble shows).</summary>
        public string Shown => Make(true);

        string Make(bool local)
        {
            string line;
            if (Args.Length == 0) line = local ? Loc.T(Template) : Template;
            else
            {
                var a = new object[Args.Length];
                for (int i = 0; i < a.Length; i++)
                {
                    string s = Args[i] ?? "";
                    if (s.Length > 0 && s[0] == Thing) { s = s[1..]; a[i] = (local ? Loc.T(s) : s).ToLowerInvariant(); }
                    else a[i] = s;
                }
                try { line = local ? Loc.F(Template, a) : string.Format(CultureInfo.InvariantCulture, Template, a); }
                catch (FormatException) { line = Template; }
            }
            if (Greet == null) return line;
            return local ? Loc.F("Oh, hello {0}! {1}", Greet, line) : $"Oh, hello {Greet}! {line}";
        }
    }
}
