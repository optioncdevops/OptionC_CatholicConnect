namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// The one rule set that turns a question into the forms the FAQ compares: pure, deterministic functions with no state, no setting and no database. The same functions build the keys and the
    /// keyword sets that the staff save with a FAQ entry and the ones the chat computes for a user message, so the two sides can only agree.
    /// Normalize: the plain screening form of the text (<see cref="ConversionHelper.ToScreeningText"/>: NFKC, invisible characters dropped, every script's digits as 0 to 9), lower case (invariant), the
    /// accents removed (Unicode decomposition, every combining mark dropped) EXCEPT the tilde of the letter n: "ñ" stays "ñ" because it makes a different word ("año" is a year, "ano" is not), while
    /// "é", "ü" and "á" become "e", "u" and "a" (accents are often missing in typed Spanish); apostrophes are dropped without a space ("don't" becomes "dont"); every other character that is not a letter or
    /// a digit (punctuation, "¿", "?", symbols, any space) separates words; separators collapse to one space; the text is trimmed.
    /// Key: the SHA-256 of the normalized FULL text, so two questions have the same key only when every word is the same. The stop words are NOT removed for the key because they can change the
    /// meaning of a question ("can I", "I can" are not the question), and an exact match must be exact; the keyword overlap (TokenSet) is the tolerant side.
    /// TokenSet: the normalized words without the stop words, distinct and sorted (ordinal), joined by one space. Similarity: the Jaccard overlap of two keyword sets. Negations ("no", "not", "never",
    /// "sin", "nunca") are never stop words, so "how do I add" and "how do I not add" do not match.
    /// </summary>
    public static partial class AIFaqMatcher
    {
        /// <summary>The time limit of one pattern match, in milliseconds.</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>The number of digits in a text from which it is treated as carrying a personal or account number (a phone number, an identifier, a card or account number).</summary>
        public const int PersonalDigitCount = 7;

        /// <summary>The rule code reported when a text looks like it holds personal data.</summary>
        public const string PersonalDataCode = "PERSONAL_DATA";

        /// <summary>
        /// The words (English and Spanish, lower case, accents removed) that are left out of the keyword set because they carry no meaning of their own: articles, pronouns, auxiliary verbs,
        /// prepositions, conjunctions and polite words. A word is dropped whatever the language of the text, so the list is kept short and has no word that is also a meaningful word of the other
        /// language in a parish setting. Question words (how, what, where, when, who, como, donde, cuando) and negations are kept.
        /// </summary>
        public static readonly IReadOnlySet<string> StopWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "a", "an", "the", "i", "me", "my", "mine", "we", "us", "our", "you", "your", "yours", "it", "its", "is", "are", "was", "were", "be", "been", "being", "am", "do", "does", "did", "to", "of",
            "in", "on", "at", "for", "with", "and", "or", "can", "could", "would", "should", "will", "shall", "may", "might", "please", "if", "as", "by", "from", "into", "about", "just", "so", "then",
            "el", "la", "lo", "los", "las", "un", "una", "unos", "unas", "de", "del", "al", "en", "y", "e", "o", "u", "por", "para", "con", "se", "mi", "mis", "tu", "tus", "su", "sus", "nos", "yo",
            "usted", "ustedes", "es", "ser", "este", "esta", "esto", "puedo", "puede", "puedes", "favor", "si"
        };

        [GeneratedRegex(@"\S@\S", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex EmailRegex { get; }

        /// <summary>
        /// Turns a text into its normalized form (see the class comment): the one text every key and keyword set is made from. The routine is the shared
        /// <see cref="ConversionHelper.ToMatchingText"/>; the FAQ-specific parts (stop words, keyword sets, the key, the personal data check) stay in this class.
        /// </summary>
        /// <param name="text">The text; null gives an empty text.</param>
        /// <returns>The normalized text: lower case, no accents (the ñ stays), words of letters and digits separated by single spaces.</returns>
        public static string Normalize(string? text)
        {
            return ConversionHelper.ToMatchingText(text);
        }

        /// <summary>
        /// Computes the key of a text: the SHA-256 of its normalized full text (stop words kept, see the class comment), as 64 lower-case hexadecimal characters. Two texts have the same key only when
        /// their normalized forms are equal.
        /// </summary>
        /// <param name="text">The text; null or a text with no letter or digit gives the key of the empty text.</param>
        /// <returns>The key, 64 hexadecimal characters.</returns>
        public static string Key(string? text)
        {
            return HashEncryption.Sha256Hex(Normalize(text));
        }

        /// <summary>
        /// Computes the keyword set of a text: the normalized words without the stop words, each once, in ordinal order, separated by one space.
        /// </summary>
        /// <param name="text">The text; null gives an empty set.</param>
        /// <returns>The keyword set; empty when the text has no word or only stop words.</returns>
        public static string TokenSet(string? text)
        {
            string normalized = Normalize(text);
            if (normalized.Length == 0)
            {
                return string.Empty;
            }

            return string.Join(' ', normalized.Split(' ').Where(word => !StopWords.Contains(word)).Distinct(StringComparer.Ordinal).OrderBy(word => word, StringComparer.Ordinal));
        }

        /// <summary>
        /// Counts the keywords of a keyword set.
        /// </summary>
        /// <param name="tokenSet">A keyword set as TokenSet returns it, or null.</param>
        /// <returns>The number of words; 0 for an empty set.</returns>
        public static int CountTokens(string? tokenSet)
        {
            return string.IsNullOrWhiteSpace(tokenSet) ? 0 : tokenSet.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        }

        /// <summary>
        /// Computes the Jaccard similarity of two keyword sets: the words they share divided by the words they hold together (1 for the same set, 0 for none in common).
        /// </summary>
        /// <param name="firstTokenSet">A keyword set as TokenSet returns it.</param>
        /// <param name="secondTokenSet">Another keyword set.</param>
        /// <returns>A number from 0 to 1; 0 when either set is empty.</returns>
        public static double Similarity(string? firstTokenSet, string? secondTokenSet)
        {
            return Similarity(ToWordSet(firstTokenSet), secondTokenSet);
        }

        /// <summary>
        /// Computes the Jaccard similarity of a keyword set that is already split into words and another keyword set. The chat splits the keywords of the user's question ONCE and compares that set with
        /// every candidate, instead of splitting the same text again for each candidate.
        /// </summary>
        /// <param name="first">The words of the first keyword set (see <see cref="ToWordSet"/>).</param>
        /// <param name="secondTokenSet">The other keyword set as TokenSet returns it.</param>
        /// <returns>A number from 0 to 1; 0 when either set is empty.</returns>
        public static double Similarity(IReadOnlySet<string> first, string? secondTokenSet)
        {
            ArgumentNullException.ThrowIfNull(first);
            var second = ToWordSet(secondTokenSet);
            if (first.Count == 0 || second.Count == 0)
            {
                return 0;
            }

            int shared = first.Count(second.Contains);
            return (double)shared / (first.Count + second.Count - shared);
        }

        /// <summary>
        /// Splits a keyword set into its words.
        /// </summary>
        /// <param name="tokenSet">A keyword set as TokenSet returns it, or null.</param>
        /// <returns>The distinct words (ordinal); empty for an empty set.</returns>
        public static IReadOnlySet<string> ToWordSet(string? tokenSet)
        {
            return (tokenSet ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        }

        /// <summary>
        /// Picks the best candidate phrase for the keyword set of a question: the one with the highest similarity that reaches the threshold. A question with fewer keywords than the minimum, and a
        /// candidate with fewer keywords than the minimum, never match by overlap (they can only match exactly). On equal similarity a candidate of a page wins over one of every page, then the
        /// earlier one in the list (the database lists the more used entries first).
        /// </summary>
        /// <param name="candidates">The Active phrases read from the database, in the order the database returned them.</param>
        /// <param name="tokenSet">The keyword set of the question.</param>
        /// <param name="threshold">The lowest similarity that counts (the setting AIChat:FaqSimilarityThreshold).</param>
        /// <param name="minTokens">The fewest keywords a question and a candidate need (the setting AIChat:FaqMinTokens).</param>
        /// <returns>The best candidate, or null when none reaches the threshold.</returns>
        public static AIFaqCandidateResult? FindBest(IEnumerable<AIFaqCandidateResult> candidates, string? tokenSet, double threshold, int minTokens)
        {
            ArgumentNullException.ThrowIfNull(candidates);
            if (CountTokens(tokenSet) < minTokens)
            {
                return null;
            }

            AIFaqCandidateResult? best = null;
            double bestSimilarity = 0;
            var questionWords = ToWordSet(tokenSet);
            foreach (var candidate in candidates)
            {
                if (CountTokens(candidate.TokenSet) < minTokens)
                {
                    continue;
                }

                double similarity = Similarity(questionWords, candidate.TokenSet);
                if (similarity < threshold)
                {
                    continue;
                }

                if (best is null || similarity > bestSimilarity || (similarity == bestSimilarity && best.RoutePath is null && candidate.RoutePath is not null))
                {
                    best = candidate;
                    bestSimilarity = similarity;
                }
            }

            return best;
        }

        /// <summary>
        /// Builds the phrase set of a FAQ entry: the canonical question first, then the other phrasings, each with its key and keyword set, and each key only once (a phrase that normalizes to the same
        /// words as an earlier one is dropped). A blank phrase, and a phrase with no letter or digit, is skipped.
        /// </summary>
        /// <param name="question">The canonical question.</param>
        /// <param name="phrases">The other phrasings; null is none.</param>
        /// <returns>The phrases to save, the canonical question first.</returns>
        public static List<AIFaqPhraseItem> BuildPhrases(string question, IEnumerable<string>? phrases)
        {
            ArgumentNullException.ThrowIfNull(question);
            var items = new List<AIFaqPhraseItem>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? phrase in new[] { question }.Concat(phrases ?? []))
            {
                string text = (phrase ?? string.Empty).Trim();
                string key = Key(text);
                if (Normalize(text).Length > 0 && seen.Add(key))
                {
                    items.Add(new AIFaqPhraseItem { PhraseText = text, PhraseKey = key, TokenSet = TokenSet(text) });
                }
            }

            return items;
        }

        /// <summary>
        /// Says whether a text holds the first or last name of a person (the signed-in user), with both sides normalized like an organization name (<see cref="AIFaqTenantNames.NormalizeName"/>: case,
        /// accents and punctuation ignored) and found as a part of the text, not only as a whole word, so "Anne's" and "ANNE" both hit the name "Anne". A name shorter than
        /// <see cref="AIFaqLimits.MinNameLengthForScreen"/> characters is not searched.
        /// </summary>
        /// <param name="text">The text to search.</param>
        /// <param name="names">The names to look for (a first name, a last name); null and blank entries are ignored.</param>
        /// <returns>True when a name is in the text.</returns>
        public static bool ContainsPersonName(string? text, IEnumerable<string?> names)
        {
            ArgumentNullException.ThrowIfNull(names);
            string normalized = AIFaqTenantNames.NormalizeName(text);
            return normalized.Length > 0 && names.Select(AIFaqTenantNames.NormalizeName).Any(name => name.Length >= AIFaqLimits.MinNameLengthForScreen && normalized.Contains(name, StringComparison.Ordinal));
        }

        /// <summary>
        /// Says whether a text looks like it carries personal data and so must not be kept as a FAQ phrase, a FAQ answer or a statistic sample, and never answered from the FAQ: an e-mail address (a "@"
        /// between two characters), a run of digits that adds up to <see cref="PersonalDigitCount"/> or more (a phone number, an identifier, an account or card number), a secret
        /// (<see cref="AIChatRuleEngine.ContainsSecret"/>) or restricted data (<see cref="AIChatRuleEngine.ContainsRestrictedData"/>). It is a heuristic: a name written as text cannot be detected here.
        /// The text is first turned into its plain screening form, so fullwidth digits or an invisible character inside a number do not hide it.
        /// </summary>
        /// <param name="text">The text to check.</param>
        /// <returns>True when personal data is suspected.</returns>
        public static bool LooksPersonal(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string plain = ConversionHelper.ToScreeningText(text);
            return EmailRegex.IsMatch(plain) || plain.Count(char.IsAsciiDigit) >= PersonalDigitCount || AIChatRuleEngine.ContainsSecret(text) || AIChatRuleEngine.ContainsRestrictedData(text);
        }
    }
}
