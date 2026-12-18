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

        /// <summary>
        /// Words that are never cut by <see cref="Stem"/> because the cut would give another word (or a word of a family): "news" would become "new". Lower case, normalized.
        /// </summary>
        public static readonly IReadOnlySet<string> UnstemmedWords = new HashSet<string>(StringComparer.Ordinal) { "news", "series", "species", "analysis", "status", "bus", "gas", "lens" };

        /// <summary>
        /// The words of the same meaning that the comparison treats as ONE word (<see cref="Fold"/>): each row is the word the family is folded to, then the words (English and Spanish, any form: the stemmer is applied
        /// to every one, so "creating" and "created" need no row of their own) that become it. The actions (add, edit, delete, view) are the families the match guard works on (<see cref="ActionWords"/>). A word may
        /// belong to one family only (a test checks it). The how-to question words are fillers, not families (<see cref="FillerWords"/>).
        /// </summary>
        public static readonly IReadOnlyList<(string Target, string[] Words)> WordFamilySource =
        [
            ("add", ["add", "create", "new", "register", "make", "made", "making", "put", "insert", "schedule", "agregar", "agrego", "agrega", "agregue", "añadir", "añado", "añade", "añada", "crear", "creo", "crea", "cree", "nuevo", "nueva", "nuevos", "nuevas", "registrar", "registra", "programar", "programo"]),
            ("edit", ["edit", "modify", "change", "update", "correct", "fix", "editar", "edito", "edita", "edite", "modificar", "modifico", "modifica", "cambiar", "cambio", "cambia", "actualizar", "actualizo", "actualiza", "corregir", "corrijo"]),
            ("delete", ["delete", "remove", "erase", "eliminar", "elimino", "elimina", "borrar", "borro", "borra", "quitar", "quito", "quita"]),
            ("view", ["view", "see", "show", "display", "find", "search", "look", "locate", "ver", "veo", "mostrar", "muestro", "muestra", "consultar", "consulto", "visualizar", "visualizo", "buscar", "busco", "busca", "encontrar", "encuentro", "encuentra", "localizar"])
        ];

        /// <summary>
        /// The words that say what the person wants to do with a thing and not what the thing is, dropped from both sides of the comparison: "I want to create an activity" and "how do I create an activity" are
        /// the same question. The how-to question words (how, where, como, donde) are here too: they only frame the question as a how-to, and the answer of "how do I add" also says where the button is, so "add activity" and "where do I add an activity" are the same question. Never a word that can change the meaning: negations, the other question words (what, when, who, why, which) and the action words are not here.
        /// </summary>
        public static readonly IReadOnlySet<string> FillerWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "want", "need", "like", "wish", "try", "help", "know", "tell", "explain", "possible", "able", "way", "step", "guide", "instruction", "quiero", "necesito", "quisiera", "gustaria", "ayuda", "ayudame", "saber", "dime", "explicar", "paso", "pasos", "manera", "forma", "how", "where", "como", "donde"
        };

        /// <summary>
        /// The action families the match guard compares: two questions that each name an action and have none in common (add against edit, delete against view) are never the same question, whatever else they share.
        /// </summary>
        public static readonly IReadOnlySet<string> ActionWords = new HashSet<string>(StringComparer.Ordinal) { "add", "edit", "delete", "view" };

        /// <summary>
        /// The negations (English and Spanish, normalized: the apostrophe is dropped, so "don't" is "dont"). A question with a negation and a candidate without one (or the other way round) are never the same question, however many other
        /// words they share: "how do I add an activity" and "how do I not add an activity" must not match when the threshold is below 1. Never stop words.
        /// </summary>
        public static readonly IReadOnlySet<string> NegationWords = new HashSet<string>(StringComparer.Ordinal) { "no", "not", "never", "dont", "doesnt", "didnt", "cant", "cannot", "wont", "isnt", "arent", "without", "sin", "nunca", "ni", "nada", "nadie", "tampoco", "ningun", "ninguna" };

        private static readonly Dictionary<string, string> _familyOf = WordFamilySource.SelectMany(family => family.Words.Select(word => (Stem: Stem(Normalize(word)), family.Target))).GroupBy(item => item.Stem, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Target, StringComparer.Ordinal);

        private static readonly HashSet<string> _fillerStems = FillerWords.Select(word => Stem(Normalize(word))).ToHashSet(StringComparer.Ordinal);

        private static readonly HashSet<string> _negationStems = NegationWords.Select(word => Stem(Normalize(word))).ToHashSet(StringComparer.Ordinal);

        [GeneratedRegex(@"\S@\S", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex EmailRegex { get; }

        /// <summary>
        /// Cuts a normalized word to its stem with a few conservative rules, so "activities", "activity" and "Activity's" meet, and so do "create", "creates", "created" and "creating". It is not a full stemmer: a word of
        /// three letters or fewer is never cut, a word in <see cref="UnstemmedWords"/> is never cut, and the stem of a word is only used to compare, never shown or stored. Order: the plural ("ies" to "y"; "sses",
        /// "xes", "zes", "ches", "shes" lose "es"; the Spanish "iones", "ades" and "ores" lose "es"; any other word loses a final "s" unless it ends in "ss", "us" or "is"), then "ing" or "ed" (the base keeps at least three
        /// letters; a doubled last consonant is cut to one, except l, s and z, and only above three letters, so "added" and "adding" give "add" and "stopped" gives "stop"), then a final "e" of a word longer than four
        /// letters ("create" gives "creat", "page" stays "page": a short word keeps its "e" so "note" can never become the negation "not").
        /// </summary>
        /// <param name="word">One normalized word (lower case, no accents, see <see cref="Normalize"/>).</param>
        /// <returns>The stem; the word itself when no rule applies.</returns>
        public static string Stem(string word)
        {
            ArgumentNullException.ThrowIfNull(word);
            if (word.Length <= 3 || UnstemmedWords.Contains(word))
            {
                return word;
            }

            string stem = word;
            if (stem.EndsWith("ies", StringComparison.Ordinal) && stem.Length > 4)
            {
                stem = stem[..^3] + "y";
            }
            else if (stem.EndsWith("sses", StringComparison.Ordinal) || stem.EndsWith("xes", StringComparison.Ordinal) || stem.EndsWith("zes", StringComparison.Ordinal) || stem.EndsWith("ches", StringComparison.Ordinal) || stem.EndsWith("shes", StringComparison.Ordinal)
                || stem.EndsWith("iones", StringComparison.Ordinal) || stem.EndsWith("ades", StringComparison.Ordinal) || stem.EndsWith("ores", StringComparison.Ordinal))
            {
                stem = stem[..^2];
            }
            else if (stem.EndsWith('s') && !stem.EndsWith("ss", StringComparison.Ordinal) && !stem.EndsWith("us", StringComparison.Ordinal) && !stem.EndsWith("is", StringComparison.Ordinal))
            {
                stem = stem[..^1];
            }

            bool verbEnding = (stem.EndsWith("ing", StringComparison.Ordinal) && stem.Length >= 6) || (stem.EndsWith("ed", StringComparison.Ordinal) && !stem.EndsWith("eed", StringComparison.Ordinal) && stem.Length >= 5);
            if (verbEnding)
            {
                stem = stem.EndsWith("ing", StringComparison.Ordinal) ? stem[..^3] : stem[..^2];
                if (stem.Length > 3 && stem[^1] == stem[^2] && !"lsz".Contains(stem[^1]))
                {
                    stem = stem[..^1];
                }
            }
            else if (stem.Length > 4 && stem.EndsWith('e'))
            {
                stem = stem[..^1];
            }

            return stem;
        }

        /// <summary>
        /// Folds one normalized word of a keyword set to the form the comparison uses: its <see cref="Stem"/>, then the word of its family (<see cref="WordFamilySource"/>: "create", "new" and "agrego" all become "add"),
        /// or an empty text for a filler word (<see cref="FillerWords"/>).
        /// </summary>
        /// <param name="word">One normalized word.</param>
        /// <returns>The folded word; empty when the word is a filler and is left out of the comparison.</returns>
        public static string Fold(string word)
        {
            string stem = Stem(word);
            return _fillerStems.Contains(stem) ? string.Empty : _familyOf.TryGetValue(stem, out string? target) ? target : stem;
        }

        /// <summary>
        /// Folds a keyword set (see <see cref="TokenSet"/>) into the set of words the tolerant comparison works on: every word folded (<see cref="Fold"/>), fillers left out, each word once. The stored keyword sets are
        /// not changed: this is computed when two sets are compared, so a rule change needs no migration of the saved phrases.
        /// </summary>
        /// <param name="tokenSet">A keyword set as TokenSet returns it, or null.</param>
        /// <returns>The folded words; empty for an empty set or a set of fillers only.</returns>
        public static IReadOnlySet<string> FoldedWordSet(string? tokenSet)
        {
            return (tokenSet ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Fold).Where(word => word.Length > 0).ToHashSet(StringComparer.Ordinal);
        }

        /// <summary>
        /// Computes the tolerant similarity of two folded keyword sets (see <see cref="FoldedWordSet"/>): the Jaccard overlap, except that it is 0 when both sets name an action (<see cref="ActionWords"/>) and share none,
        /// so "how do I add an activity" and "how do I delete an activity" never match however many other words they share, and 0 when only ONE of the two sets holds a negation (<see cref="NegationWords"/>),
        /// so "how do I add an activity" and "how do I not add an activity" never match.
        /// </summary>
        /// <param name="first">The folded words of the first set.</param>
        /// <param name="second">The folded words of the other set.</param>
        /// <returns>A number from 0 to 1; 0 when either set is empty, the actions differ or only one set is negated.</returns>
        public static double FoldedSimilarity(IReadOnlySet<string> first, IReadOnlySet<string> second)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(second);
            if (first.Count == 0 || second.Count == 0)
            {
                return 0;
            }

            var firstActions = first.Where(ActionWords.Contains).ToList();
            if (firstActions.Count > 0 && second.Any(ActionWords.Contains) && !firstActions.Any(second.Contains))
            {
                return 0;
            }

            if (first.Any(_negationStems.Contains) != second.Any(_negationStems.Contains))
            {
                return 0;
            }

            int shared = first.Count(second.Contains);
            return (double)shared / (first.Count + second.Count - shared);
        }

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
        /// Picks the best candidate phrase for the keyword set of a question: the one with the highest TOLERANT similarity (<see cref="FoldedSimilarity"/> of the folded keyword sets: stems, word families such as
        /// add, create and new, fillers left out, and never two different actions) that reaches the threshold. A question with fewer keywords than the minimum, and a candidate with fewer keywords than the minimum
        /// (before or after folding), never match by overlap (they can only match exactly). On equal tolerant similarity the one with the higher plain overlap (<see cref="Similarity(IReadOnlySet{string}, string?)"/>)
        /// wins, then a candidate of a page over one of every page, then the earlier one in the list (the database lists the more used entries first).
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

            // The comparison is tolerant: both sides are folded (stems, word families, no fillers, see FoldedWordSet) and a question or a candidate that is left with fewer than the minimum keywords after folding
            // cannot match by overlap, exactly like one that had too few before. The raw (unfolded) similarity only breaks a tie, so a candidate with the very same keywords beats one that matches after folding.
            var foldedQuestion = FoldedWordSet(tokenSet);
            if (foldedQuestion.Count < minTokens)
            {
                return null;
            }

            AIFaqCandidateResult? best = null;
            double bestSimilarity = 0;
            double bestRaw = 0;
            var questionWords = ToWordSet(tokenSet);
            foreach (var candidate in candidates)
            {
                if (CountTokens(candidate.TokenSet) < minTokens)
                {
                    continue;
                }

                var foldedCandidate = FoldedWordSet(candidate.TokenSet);
                if (foldedCandidate.Count < minTokens)
                {
                    continue;
                }

                double similarity = FoldedSimilarity(foldedQuestion, foldedCandidate);
                if (similarity < threshold)
                {
                    continue;
                }

                double raw = Similarity(questionWords, candidate.TokenSet);
                bool better = best is null || similarity > bestSimilarity || (similarity == bestSimilarity && (raw > bestRaw || (raw == bestRaw && best.RoutePath is null && candidate.RoutePath is not null)));
                if (better)
                {
                    best = candidate;
                    bestSimilarity = similarity;
                    bestRaw = raw;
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
