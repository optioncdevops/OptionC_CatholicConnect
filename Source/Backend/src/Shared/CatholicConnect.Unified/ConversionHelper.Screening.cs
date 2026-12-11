namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversion of a text into the one plain form a safety screen reads: compatibility forms folded, invisible characters removed and every decimal digit written as 0 to 9.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Turns a text into the form a safety screen (pattern checks for secrets, card numbers and instruction-override phrases) must read, so that spelling tricks cannot hide a match:
        /// Unicode compatibility normalization (NFKC: fullwidth and styled letters and digits become plain ones), every format character (Unicode category Cf: zero-width space, zero-width
        /// joiner, word joiner, soft hyphen, byte order mark, bidirectional controls, tag characters) and every nonspacing combining mark is dropped, and every decimal digit of any script
        /// (Arabic-Indic, fullwidth, Devanagari and so on) becomes the ASCII digit 0 to 9. A lone surrogate becomes U+FFFD instead of throwing. The result is for screening only: it is never stored and never
        /// shown, and it is not meant to be read by a person.
        /// </summary>
        /// <param name="value">The text to convert; null gives an empty text.</param>
        /// <param name="separateInvisible">False drops an invisible character, so a word split by one is joined ("ig&#x200B;nore" becomes "ignore"); true puts a space in its place, so two words that are
        /// separated only by an invisible character stay two words ("ignore&#x200B;previous" becomes "ignore previous"). A screen reads both forms.</param>
        /// <returns>The plain text.</returns>
        public static string ToScreeningText(string? value, bool separateInvisible = false)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            string folded = string.Concat(value.EnumerateRunes()).Normalize(NormalizationForm.FormKC);
            var builder = new StringBuilder(folded.Length);
            foreach (var rune in folded.EnumerateRunes())
            {
                var category = Rune.GetUnicodeCategory(rune);
                if (category == UnicodeCategory.Format)
                {
                    if (separateInvisible)
                    {
                        builder.Append(' ');
                    }
                }
                else if (category == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }
                else if (category == UnicodeCategory.DecimalDigitNumber)
                {
                    builder.Append((char)('0' + (int)Rune.GetNumericValue(rune)));
                }
                else
                {
                    builder.Append(rune.ToString());
                }
            }

            return builder.ToString();
        }
    }
}
