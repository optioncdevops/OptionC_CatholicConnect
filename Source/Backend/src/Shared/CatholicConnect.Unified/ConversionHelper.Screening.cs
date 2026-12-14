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

        /// <summary>
        /// Turns a text into the form that reads through two spelling tricks used to hide an instruction from a pattern screen: letters spread apart by single spaces ("i g n o r e") are joined, and a
        /// look-alike digit or symbol inside a word is read as the letter it imitates ("ign0re", "prev1ous", "r3v3al", "p@ssword"). It starts from <see cref="ToScreeningText"/>. A run of at least three
        /// one-letter words separated by the same white space (one space, two spaces or a tab) is joined into one word, and a different gap starts the next word; in a word of two or more letters, 0 becomes o, 1 becomes i, 3 becomes e, 4 becomes a, 5 becomes s, 7 becomes t, "@" becomes
        /// a and "$" becomes s. A number, a word without letters and any other text stay as they are. The result is for screening only: it is never stored and never shown, and a screen reads it
        /// in addition to the plain form, never instead of it.
        /// </summary>
        /// <param name="value">The text to convert; null gives an empty text.</param>
        /// <returns>The text with spaced-out letters joined and look-alike characters read as letters.</returns>
        public static string ToDeobfuscatedText(string? value)
        {
            string plain = ToScreeningText(value);
            if (plain.Length == 0)
            {
                return string.Empty;
            }

            var words = new List<string>();
            var gaps = new List<int>();
            int position = 0;
            while (position < plain.Length)
            {
                while (position < plain.Length && char.IsWhiteSpace(plain[position]))
                {
                    position++;
                }

                int wordStart = position;
                while (position < plain.Length && !char.IsWhiteSpace(plain[position]))
                {
                    position++;
                }

                if (position > wordStart)
                {
                    words.Add(plain[wordStart..position]);
                    int gapStart = position;
                    while (position < plain.Length && char.IsWhiteSpace(plain[position]))
                    {
                        position++;
                    }

                    gaps.Add(position - gapStart);
                }
            }

            var output = new List<string>();
            int index = 0;
            while (index < words.Count)
            {
                int end = index;
                while (end + 1 < words.Count && words[end].Length == 1 && char.IsLetter(words[end][0]) && words[end + 1].Length == 1 && char.IsLetter(words[end + 1][0]) && gaps[end] == gaps[index])
                {
                    end++;
                }

                if (end - index >= 2)
                {
                    output.Add(string.Concat(words.GetRange(index, end - index + 1)));
                    index = end + 1;
                    continue;
                }

                string word = words[index];
                if (word.Count(char.IsLetter) >= 2)
                {
                    word = string.Concat(word.Select(character => character switch { '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '7' => 't', '@' => 'a', '$' => 's', _ => character }));
                }

                output.Add(word);
                index++;
            }

            return string.Join(' ', output);
        }
    }
}
