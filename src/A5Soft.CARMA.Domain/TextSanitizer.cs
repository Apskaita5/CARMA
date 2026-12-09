using System;
using System.Globalization;
using System.Text;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Sanitizes untrusted text, as <see cref="TextSanitizing"/> tells: for the string property setters, and for any
    /// other code that takes text from users or imports (e.g. a criteria DTO, a file).
    /// </summary>
    /// <remarks>
    /// <para>Removed: control characters (C0 and C1; a single line keeps none, several lines keep tabs and line
    /// breaks), unpaired surrogates, and the invisible formatting characters that make a text look like another one:
    /// zero width space, word joiner, soft hyphen, byte order mark, and the bidirectional marks, embeddings, overrides
    /// and isolates (U+061C, U+200E, U+200F, U+202A to U+202E, U+2066 to U+2069). The zero width (non-)joiners are
    /// kept: some scripts and emoji need them.</para>
    /// <para>Line breaks are CR LF, LF, CR, NEL (U+0085), the line separator (U+2028) and the paragraph separator
    /// (U+2029). Odd spaces are the Unicode space separators (e.g. the non-breaking space).</para>
    /// <para>The result is composed (<see cref="NormalizationForm.FormC"/>): a letter typed as a base letter and a
    /// combining mark (e.g. "e" and a dot above) equals the same letter typed as one character ("ė").</para>
    /// <para>Composing needs the platform's Unicode data: a process in globalization invariant mode
    /// (<c>InvariantGlobalization</c>, <c>DOTNET_SYSTEM_GLOBALIZATION_INVARIANT</c>) leaves a decomposed letter as it
    /// is; everything else is done the same.</para>
    /// <para>Sanitizing is idempotent: a sanitized text sanitized again is the same text.</para>
    /// </remarks>
    public static class TextSanitizer
    {
        /// <summary>
        /// The line break of a sanitized multi-line text (<see cref="TextSanitizing.MultiLine"/>): CR LF, the same on
        /// every platform, so that a text sanitized on a client and again on a server is the same text.
        /// </summary>
        public const string LineBreak = "\r\n";

        // a line break while scanning, before the lines are joined
        private const char LineBreakMark = '\n';

        /// <summary>
        /// Sanitizes a text.
        /// </summary>
        /// <param name="value">the text to sanitize</param>
        /// <param name="sanitizing">how to sanitize it</param>
        /// <returns>the sanitized text; an empty string for null (the text as given, or empty for null, if
        /// <paramref name="sanitizing"/> is <see cref="TextSanitizing.None"/>)</returns>
        /// <exception cref="ArgumentOutOfRangeException">the sanitizing is not a value of
        /// <see cref="TextSanitizing"/></exception>
        public static string Sanitize(string value, TextSanitizing sanitizing)
        {
            switch (sanitizing)
            {
                case TextSanitizing.None:
                    return value ?? string.Empty;
                case TextSanitizing.SingleLine:
                    return SanitizeSingleLine(value);
                case TextSanitizing.MultiLine:
                    return SanitizeMultiLine(value);
                default:
                    throw new ArgumentOutOfRangeException(nameof(sanitizing), sanitizing,
                        "Not a value of TextSanitizing.");
            }
        }

        private static string SanitizeSingleLine(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var cleaned = Clean(value, false);

            // runs of spaces made one, trimmed
            var result = new StringBuilder(cleaned.Length);
            foreach (var c in cleaned)
            {
                if (c == ' ' && (result.Length < 1 || result[result.Length - 1] == ' ')) continue;
                result.Append(c);
            }
            if (result.Length > 0 && result[result.Length - 1] == ' ') result.Length -= 1;

            return Compose(result.ToString());
        }

        private static string SanitizeMultiLine(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var lines = Clean(value, true).Split(LineBreakMark);

            // each line's trailing spaces removed; the leading and trailing blank lines removed, and the first line's
            // leading spaces (the text trimmed)
            for (var i = 0; i < lines.Length; i++) lines[i] = lines[i].TrimEnd(' ', '\t');
            var first = 0;
            while (first < lines.Length && lines[first].Length < 1) first++;
            var last = lines.Length - 1;
            while (last >= first && lines[last].Length < 1) last--;
            if (first > last) return string.Empty;
            lines[first] = lines[first].TrimStart(' ', '\t');

            return Compose(string.Join(LineBreak, lines, first, last - first + 1));
        }

        // removes what is never meant (control and invisible formatting characters, unpaired surrogates), makes odd
        // spaces spaces, and line breaks (and tabs) spaces in a single line or the line break mark in several lines
        private static string Clean(string value, bool multiLine)
        {
            var result = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];

                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                    {
                        result.Append(c).Append(value[i + 1]);
                        i++;
                    }
                    continue;
                }
                if (char.IsLowSurrogate(c)) continue;

                if (c == '\r' || c == '\n' || c == '\u0085' || c == '\u2028' || c == '\u2029')
                {
                    // CR LF is one line break
                    if (c == '\r' && i + 1 < value.Length && value[i + 1] == '\n') i++;
                    result.Append(multiLine ? LineBreakMark : ' ');
                    continue;
                }
                if (c == '\t')
                {
                    result.Append(multiLine ? '\t' : ' ');
                    continue;
                }
                if (char.IsControl(c) || IsInvisibleFormat(c)) continue;
                if (char.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator)
                {
                    result.Append(' ');
                    continue;
                }

                result.Append(c);
            }

            return result.ToString();
        }

        private static bool IsInvisibleFormat(char c)
        {
            switch (c)
            {
                case '\u00AD':  // soft hyphen
                case '\u061C':  // Arabic letter mark
                case '\u200B':  // zero width space
                case '\u200E':  // left-to-right mark
                case '\u200F':  // right-to-left mark
                case '\u2060':  // word joiner
                case '\uFEFF':  // byte order mark, zero width no-break space
                    return true;
                default:
                    // bidirectional embeddings and overrides, and isolates
                    return (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069');
            }
        }

        private static string Compose(string value)
            => value.IsNormalized(NormalizationForm.FormC) ? value : value.Normalize(NormalizationForm.FormC);
    }
}
