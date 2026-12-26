// How long a chat line may be, and what becomes of a longer one: never a word lost on the way. Whoever says more than a
// line holds says it in several (Lines, in the game that sends it), broken between sentences or words; what still comes in
// too long (a game that does not know the limit) the server shortens so that everybody can see it (Fit). Engine-free.
using System.Collections.Generic;

namespace Hearthwick.Net
{
    public static class ChatText
    {
        /// <summary>The longest line of chat (characters).</summary>
        public const int Max = 500;
        /// <summary>The most one says at once, over several lines.</summary>
        public const int MaxSaid = 2000;

        /// <summary>The text as lines of at most `max` characters, broken at the end of a sentence if there is one in the
        /// line's second half, else between words, and only within a word where it is longer than a line.</summary>
        public static List<string> Lines(string text, int max = Max)
        {
            var l = new List<string>();
            text = (text ?? "").Trim();
            while (text.Length > max)
            {
                int at = Break(text, max);
                l.Add(text[..at].TrimEnd());
                text = text[at..].TrimStart();
            }
            if (text.Length > 0) l.Add(text);
            return l;
        }

        /// <summary>The text as one line: a longer one ends between two words, with an ellipsis.</summary>
        public static string Fit(string text, int max = Max)
        {
            text = (text ?? "").Trim();
            return text.Length <= max ? text : text[..Break(text, max - 1, sentences: false)].TrimEnd() + "…";
        }

        /// <summary>Where to break a text longer than `max`: 1 to `max` characters in.</summary>
        static int Break(string text, int max, bool sentences = true)
        {
            int word = 0;
            for (int i = max; i > max / 2; i--)
            {
                if (!char.IsWhiteSpace(text[i])) continue;
                if (word == 0) word = i;
                if (!sentences) break;
                if (text[i - 1] is '.' or '!' or '?' or '…' or '\n' || text[i] == '\n') return i;
            }
            if (word > 0) return word;
            // (never between the two halves of an emoji)
            return char.IsHighSurrogate(text[max - 1]) && max > 1 ? max - 1 : max;
        }
    }
}
