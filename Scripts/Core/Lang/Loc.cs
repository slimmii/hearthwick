// The languages the game speaks. Text is written in English in the code and passed through Loc where it is shown:
// Loc.T("Save game") gives the current language's version of it, Loc.F("Pets ({0})", n) a template filled in. The
// English text is the key, so a string without a translation stays English. Engine-free (the tests and the server
// compile it): Core/Language.cs picks the language at start and saves the choice.
//
// A language's table is spread over files of its own (nl.*.cs here, one per part of the game), each a static field of
// this class named after the language (Nl...) holding (English, translation) pairs; Set gathers them by reflection, so
// a new file needs no line anywhere else. tools/lang_check.py says what is shown through Loc and has no translation.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace Hearthwick
{
    public static partial class Loc
    {
        /// <summary>The languages there are: code and own name.</summary>
        public static readonly (string Code, string Name)[] Languages = { ("en", "English"), ("nl", "Nederlands") };

        /// <summary>The language now ("en", "nl").</summary>
        public static string Lang { get; private set; } = "en";

        public static bool English => Lang == "en";

        /// <summary>Raised after the language changed.</summary>
        public static event Action Changed;

        static Dictionary<string, string> table;
        static IFormatProvider numbers = CultureInfo.InvariantCulture;

        /// <summary>The own name of the language now.</summary>
        public static string Name => Array.Find(Languages, l => l.Code == Lang).Name ?? Lang;

        public static bool Known(string code) => Array.Exists(Languages, l => l.Code == code);

        /// <summary>Speaks another language (an unknown code: English).</summary>
        public static void Set(string code)
        {
            code = (code ?? "en").Trim().ToLowerInvariant();
            if (code.Length > 2) code = code[..2];
            if (!Known(code)) code = "en";
            Lang = code;
            table = code == "en" ? null : Gather(code);
            numbers = code == "en" ? CultureInfo.InvariantCulture
                : new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = ".", PercentDecimalSeparator = ",", PercentGroupSeparator = "." };
            Changed?.Invoke();
        }

        /// <summary>The language after this one (for a button that goes round them).</summary>
        public static string Next()
        {
            int i = Array.FindIndex(Languages, l => l.Code == Lang);
            return Languages[(i + 1) % Languages.Length].Code;
        }

        /// <summary>The text in the language now (the English text when it has no translation).</summary>
        public static string T(string english)
        {
            if (english == null || table == null) return english;
            return table.TryGetValue(english, out var s) ? s : english;
        }

        /// <summary>Marks a text to be translated where it is shown later (in a table of texts, say), and gives it back
        /// as it is: tools/lang_check.py looks for these as for T and F.</summary>
        public static string N(string english) => english;

        /// <summary>A template in the language now, filled in ({0}, {1:0.0}...). Numbers are written the language's way.</summary>
        public static string F(string english, params object[] args)
        {
            string t = T(english);
            try { return string.Format(numbers, t, args); }
            catch (FormatException) { return string.Format(CultureInfo.InvariantCulture, english, args); }
        }

        /// <summary>F with one text filled in. Remembers the last text it made from each template, and gives that back
        /// while the text filled in is the same: prompts and labels are asked every frame, and make no garbage then.</summary>
        public static string F(string english, string a0) => Memo(english, a0, null, 1);

        /// <summary>F with two texts filled in, remembered like F(english, a0).</summary>
        public static string F(string english, string a0, string a1) => Memo(english, a0, a1, 2);

        sealed class Made { public string Lang, A0, A1, Text; }
        static readonly Dictionary<string, Made> made = new(StringComparer.Ordinal);

        static string Memo(string english, string a0, string a1, int n)
        {
            if (english == null) return null;
            lock (made)
                if (made.TryGetValue(english, out var m) && m.Lang == Lang && m.A0 == a0 && m.A1 == a1) return m.Text;
            string text = n == 1 ? F(english, new object[] { a0 }) : F(english, new object[] { a0, a1 });
            lock (made)
            {
                if (!made.TryGetValue(english, out var m)) made[english] = m = new Made();
                m.Lang = Lang; m.A0 = a0; m.A1 = a1; m.Text = text;
            }
            return text;
        }

        /// <summary>Whether a text has a translation in the language now.</summary>
        public static bool Has(string english) => table == null || (english != null && table.ContainsKey(english));

        /// <summary>Every (English, translation) pair of a language, as its files give them.</summary>
        public static Dictionary<string, string> Gather(string code)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            string prefix = char.ToUpperInvariant(code[0]) + code[1..];
            var fields = typeof(Loc).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Array.Sort(fields, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (var f in fields)
            {
                if (!f.Name.StartsWith(prefix, StringComparison.Ordinal) || f.FieldType != typeof((string, string)[])) continue;
                foreach (var (en, tr) in (ValueTuple<string, string>[])f.GetValue(null))
                    if (!string.IsNullOrEmpty(en) && tr != null) d[en] = tr;
            }
            return d;
        }
    }
}
