namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversion of a text into the one comparable form that two texts are matched on (a question and a stored phrase, a name and a sentence): lower case, accents removed, words of letters and
    /// digits separated by single spaces.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>The code point of the combining tilde (U+0303), the mark that turns an "n" into an "ñ" after Unicode decomposition.</summary>
        public const int CombiningTildeCodePoint = 0x0303;

        /// <summary>The code point of the left single quotation mark (U+2018), dropped like an apostrophe.</summary>
        public const int LeftSingleQuoteCodePoint = 0x2018;

        /// <summary>The code point of the right single quotation mark (U+2019, the typographic apostrophe), dropped like an apostrophe.</summary>
        public const int RightSingleQuoteCodePoint = 0x2019;

        /// <summary>
        /// Turns a text into its comparable form: the plain screening form (<see cref="ToScreeningText"/>: NFKC, invisible characters dropped, every script's digits as 0 to 9), lower case (invariant),
        /// the accents removed (Unicode decomposition, every combining mark dropped) EXCEPT the tilde of the letter n: "ñ" stays "ñ" because it makes a different word ("año" is a year, "ano" is not),
        /// while "é", "ü" and "á" become "e", "u" and "a" (accents are often missing in typed Spanish). Apostrophes (the straight one and the two typographic ones) are dropped without a space
        /// ("don't" becomes "dont"); every other character that is not a letter or a digit (punctuation, "¿", "?", symbols, any space) separates words; separators collapse to one space; the text is trimmed.
        /// </summary>
        /// <param name="text">The text; null, empty or white space gives an empty text.</param>
        /// <returns>The comparable text: lower case, no accents (the ñ stays), words of letters and digits separated by single spaces.</returns>
        public static string ToMatchingText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string decomposed = ToScreeningText(text).ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            bool pendingSpace = false;
            foreach (var rune in decomposed.EnumerateRunes())
            {
                if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark)
                {
                    if (rune.Value == CombiningTildeCodePoint && !pendingSpace && builder.Length > 0 && builder[^1] == 'n')
                    {
                        builder[^1] = 'ñ';
                    }

                    continue;
                }

                if (Rune.IsLetterOrDigit(rune))
                {
                    if (pendingSpace && builder.Length > 0)
                    {
                        builder.Append(' ');
                    }

                    pendingSpace = false;
                    builder.Append(rune.ToString());
                }
                else if (rune.Value is '\'' or LeftSingleQuoteCodePoint or RightSingleQuoteCodePoint)
                {
                    continue;
                }
                else
                {
                    pendingSpace = true;
                }
            }

            return builder.ToString();
        }
    }
}
