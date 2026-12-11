namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions that fit text into a limited field: a value cut to a length and two parts joined into one line (an address, a name).
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>The mark <see cref="ToClippedText"/> puts at the end of a shortened text: the horizontal ellipsis.</summary>
        public const string ClipEllipsis = "…";

        /// <summary>
        /// Trims a text and cuts it to a maximum length.
        /// </summary>
        /// <param name="value">The text; null or blank gives null.</param>
        /// <param name="maxLength">The longest length to keep; the text is cut at this length and trimmed again, so the result never ends with a space.</param>
        /// <returns>The trimmed text of at most maxLength characters, or null when nothing is left.</returns>
        public static string? LimitText(string? value, int maxLength)
        {
            string text = (value ?? string.Empty).Trim();
            if (text.Length > maxLength)
            {
                text = text[..Math.Max(maxLength, 0)].TrimEnd();
            }

            return text.Length == 0 ? null : text;
        }

        /// <summary>
        /// Trims a text and gives null when nothing is left; the length is NOT changed (the validator of the request is the one that refuses a value that is too long).
        /// </summary>
        /// <param name="value">The text; null or blank gives null.</param>
        /// <returns>The trimmed text, or null when it is null or blank.</returns>
        public static string? TrimToNull(string? value)
        {
            string text = (value ?? string.Empty).Trim();
            return text.Length == 0 ? null : text;
        }

        /// <summary>
        /// Trims every text of a list, leaves out the ones that are blank and keeps the first of each text that repeats (the comparison ignores letter case); the length of a text is NOT changed (the validator of the
        /// request is the one that refuses a value that is too long or repeated).
        /// </summary>
        /// <param name="values">The texts; null gives null.</param>
        /// <returns>The trimmed, distinct, non-blank texts in their original order, or null when the list is null or nothing is left.</returns>
        public static string[]? ToTrimmedDistinctTexts(IEnumerable<string?>? values)
        {
            if (values is null)
            {
                return null;
            }

            string[] texts = [.. values.Select(TrimToNull).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];
            return texts.Length == 0 ? null : texts;
        }

        /// <summary>
        /// Shortens a text to at most a maximum length for a place that only needs the gist (an older chat message sent to a model): the cut is made at the last word boundary, a mark is added
        /// to show that text is missing, and a surrogate pair (an emoji, a rare character) is never split.
        /// </summary>
        /// <param name="value">The text; null or blank gives an empty text.</param>
        /// <param name="maxLength">The longest length of the result, the mark included; a value below 1 gives an empty text.</param>
        /// <returns>The trimmed text when it fits; otherwise the beginning of the text up to the last word boundary (or a hard cut when the only space is very early), without trailing white space,
        /// followed by the ellipsis mark, never longer than maxLength.</returns>
        public static string ToClippedText(string? value, int maxLength)
        {
            string text = (value ?? string.Empty).Trim();
            if (maxLength < 1 || text.Length == 0)
            {
                return string.Empty;
            }

            if (text.Length <= maxLength)
            {
                return text;
            }

            int end = maxLength - ClipEllipsis.Length;
            if (end > 0 && char.IsHighSurrogate(text[end - 1]))
            {
                end--;
            }

            int boundary = end > 0 ? text.LastIndexOfAny([' ', '\t', '\r', '\n'], end) : -1;
            if (boundary >= end / 2 && boundary > 0)
            {
                end = boundary;
            }

            string kept = text[..Math.Max(end, 0)].TrimEnd();
            return kept + ClipEllipsis;
        }

        /// <summary>
        /// Trims tab, line feed, carriage return and space from both ends of a text: the characters a stored procedure trims with
        /// TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM ...), so the API and SQL Server agree on what is left (string.Trim also removes other Unicode
        /// white space, which SQL Server keeps).
        /// </summary>
        /// <param name="value">The text, or null.</param>
        /// <returns>The trimmed text (empty when nothing is left), or null for null.</returns>
        public static string? TrimSqlWhitespace(string? value)
        {
            return value?.Trim('\t', '\n', '\r', ' ');
        }

        /// <summary>
        /// Joins two optional parts into one line, leaving out a part that is blank.
        /// </summary>
        /// <param name="first">The first part, for example the first address line.</param>
        /// <param name="second">The second part, for example the second address line.</param>
        /// <param name="separator">The text written between the two parts when both are present, for example ", ".</param>
        /// <returns>The trimmed parts joined with the separator, or null when both are blank.</returns>
        public static string? JoinText(string? first, string? second, string separator)
        {
            string head = (first ?? string.Empty).Trim();
            string tail = (second ?? string.Empty).Trim();
            if (head.Length == 0 && tail.Length == 0)
            {
                return null;
            }

            return head.Length == 0 ? tail : tail.Length == 0 ? head : head + separator + tail;
        }
    }
}
