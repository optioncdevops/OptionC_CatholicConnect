namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// The pure rules that find the name of an organization (a diocese, parish, congregation, province or seminary) in a text: the same normalization is applied to BOTH sides, the name and the text, so
    /// "St. Mary's Parish", "Saint Marys parish" and "SAINT  MARY'S PARISH" are the same name. Nothing here reads a database or a setting; the list of names comes from AIFaqTenantNameService.
    /// Normalization (<see cref="NormalizeName"/>): the shared matching form (<see cref="ConversionHelper.ToMatchingText"/>: case, punctuation, accents, apostrophes, white space), the letter ñ read as n (a
    /// name must still be found when the accent is missing or added), and the words "st", "saint", "santa" and "san" read as one word. A name shorter than
    /// <see cref="AIFaqLimits.MinTenantNameLength"/> characters after this is never searched (it would match ordinary words). A name is found only as whole words.
    /// </summary>
    public static class AIFaqTenantNames
    {
        /// <summary>The one word every form of "saint" is turned into before two texts are compared.</summary>
        public const string SaintWord = "saint";

        /// <summary>The words (after the matching form) that all mean "saint": "St" and "St." (the dot is dropped), "Saint", "Santa" and "San".</summary>
        public static readonly IReadOnlySet<string> SaintForms = new HashSet<string>(StringComparer.Ordinal) { "st", "saint", "santa", "san" };

        /// <summary>
        /// Turns a name or a text into the form two of them are compared on: the matching form, ñ as n, every form of "saint" as one word, words separated by single spaces.
        /// </summary>
        /// <param name="text">The name or text; null gives an empty text.</param>
        /// <returns>The normalized text.</returns>
        public static string NormalizeName(string? text)
        {
            string plain = ConversionHelper.ToMatchingText(text).Replace('ñ', 'n');
            if (plain.Length == 0)
            {
                return string.Empty;
            }

            return string.Join(' ', plain.Split(' ').Select(word => SaintForms.Contains(word) ? SaintWord : word));
        }

        /// <summary>
        /// Builds the list the check searches with: every name normalized, the names shorter than <see cref="AIFaqLimits.MinTenantNameLength"/> left out, each name once, written with one space on each
        /// side so a search for whole words is a plain substring search, the longest first.
        /// </summary>
        /// <param name="names">The names as the database holds them.</param>
        /// <returns>The padded, normalized names.</returns>
        public static IReadOnlyList<string> BuildList(IEnumerable<string> names)
        {
            ArgumentNullException.ThrowIfNull(names);
            return [.. names.Select(NormalizeName).Where(name => name.Length >= AIFaqLimits.MinTenantNameLength && name != SaintWord).Distinct(StringComparer.Ordinal).OrderByDescending(name => name.Length).ThenBy(name => name, StringComparer.Ordinal).Select(name => $" {name} ")];
        }

        /// <summary>
        /// Says whether a text holds the name of any organization of the list, as whole words, with both sides normalized.
        /// </summary>
        /// <param name="text">The text to search (a question, an answer or both).</param>
        /// <param name="paddedNames">The list <see cref="BuildList"/> made.</param>
        /// <returns>True when a name is in the text; false for a blank text or an empty list.</returns>
        public static bool ContainsAny(string? text, IReadOnlyList<string> paddedNames)
        {
            ArgumentNullException.ThrowIfNull(paddedNames);
            string normalized = NormalizeName(text);
            if (normalized.Length == 0 || paddedNames.Count == 0)
            {
                return false;
            }

            string padded = $" {normalized} ";
            return paddedNames.Any(name => padded.Contains(name, StringComparison.Ordinal));
        }
    }
}
