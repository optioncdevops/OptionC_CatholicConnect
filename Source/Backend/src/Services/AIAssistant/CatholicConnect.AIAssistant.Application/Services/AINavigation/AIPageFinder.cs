namespace CatholicConnect.AIAssistant.Application.Services.AINavigation
{
    /// <summary>
    /// The page finder of the portal chat: it answers "find me the Pastor Transfer page" with the navigation card of the page, with no model call and no tokens. The model only sees the help of the page the user is
    /// on, so it cannot find another page; the Published knowledge catalog knows every page, so the finder reads the message and ranks the catalog itself. Opening a page is not doing what the page does (the user still
    /// works on the page and the portal checks the rights), so a page about a restricted activity is found like any other. Pure functions (no database, no clock, no state): the service reads the pages, this class reads
    /// the message and ranks the pages. The matching text of a message and of a title is <see cref="ConversionHelper.ToMatchingText"/> (lower case, accents removed, the n with tilde kept, words of letters and digits).
    /// </summary>
    public static class AIPageFinder
    {
        /// <summary>The words (comparable form) that ask to be taken to something: with a page word they make a find request, and they are never search terms.</summary>
        public static readonly IReadOnlySet<string> LocateWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "find", "finding", "locate", "open", "go", "goto", "take", "navigate", "navigation", "where", "show", "give", "get", "bring", "link", "direct", "directly", "route", "url", "visit", "see", "view", "look", "looking", "need", "want",
            "buscar", "busca", "busque", "buscame", "encontrar", "encuentra", "encuentro", "abrir", "abre", "abra", "donde", "llevame", "lleveme", "llevar", "ir", "ve", "enlace", "vinculo", "muestrame", "muestreme", "mostrar", "muestra", "dame", "deme", "necesito", "quiero", "ver", "acceder", "ruta"
        };

        /// <summary>
        /// The words (comparable form) that ask to open or run a report: with a report word ("How do I open the Parish Details report?", "How do I print the Pastor Transfer report?") they make a find request, and they are
        /// optional search terms (a page does not have to name them, but a title that holds one, "Custom Report Print", still ranks higher). A report is a page of the portal, so the question is answered with its card.
        /// </summary>
        public static readonly IReadOnlySet<string> ReportActionWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "find", "locate", "open", "go", "goto", "take", "navigate", "visit", "link", "run", "print", "generate", "export", "download", "access",
            "buscar", "busca", "encontrar", "encuentra", "abrir", "abre", "abra", "llevame", "ir", "imprimir", "imprime", "ejecutar", "ejecuta", "generar", "genera", "exportar", "descargar", "acceder"
        };

        /// <summary>The words (comparable form) that name a report: the one page word that is also a word of the titles, so it stays a search term.</summary>
        public static readonly IReadOnlySet<string> ReportWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "report", "reports", "informe", "informes", "reporte", "reportes"
        };

        /// <summary>The words (comparable form) that name a page: a find request needs one of them unless it is a "where is" question, and they are never search terms.</summary>
        public static readonly IReadOnlySet<string> PageWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "page", "pages", "screen", "screens", "menu", "link", "route", "url",
            "pagina", "paginas", "pantalla", "pantallas", "enlace", "ruta"
        };

        /// <summary>The words (comparable form) that never name a page: articles, pronouns, polite words and question words of English and Spanish.</summary>
        public static readonly IReadOnlySet<string> StopWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "a", "an", "the", "to", "of", "for", "in", "on", "at", "and", "or", "me", "my", "i", "we", "you", "your", "our", "us", "it", "its", "is", "are", "was", "be", "do", "does", "did", "can", "could", "would", "should", "will", "please", "pls",
            "this", "that", "these", "those", "there", "here", "with", "about", "from", "by", "as", "how", "what", "which", "who", "some", "any", "one", "tell", "portal", "thanks", "thank", "later", "also", "again", "now",
            "el", "la", "los", "las", "un", "una", "unos", "unas", "de", "del", "al", "para", "por", "en", "y", "o", "que", "como", "cual", "cuales", "mi", "mis", "tu", "su", "se", "lo", "le", "nos", "favor", "puede", "puedes", "podria", "podrias", "esta", "este", "esto", "esa", "ese", "eso", "hay", "con", "sobre", "gracias", "tambien"
        };

        /// <summary>The words (comparable form) that, after "where" or "donde", make a question for the place of something: "where is", "where do I find", "donde esta".</summary>
        public static readonly IReadOnlySet<string> WhereQuestionWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "is", "are", "do", "does", "can", "could", "would", "should", "will", "might",
            "esta", "estan", "puedo", "puedes", "encuentro", "encuentra", "queda", "quedan", "se", "hallo"
        };

        /// <summary>
        /// Splits a text into the words of its matching text (lower case, accents removed, the n with tilde kept; punctuation, "/" and "-" separate words).
        /// </summary>
        /// <param name="text">The text; null or blank gives no word.</param>
        /// <returns>The words.</returns>
        public static string[] GetWords(string? text)
        {
            return ConversionHelper.ToMatchingText(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// Tells whether a message asks to be taken to a page: a locate word and a page word ("find me the transfer page", "abrir la pagina de parroquias"), or a question for the place of something ("where is the transfer",
        /// "donde esta el calendario"). Never for a message of more than <see cref="AINavigationLimits.FinderMaxWords"/> words, and never for a message that asks for a change (an add, edit, delete ... word: those go to the
        /// access notice, the in-chat form and the model, which have the rights and the actions), so "show me the announcements", "how many parishes" and "add a new announcement" are not find requests.
        /// </summary>
        /// <param name="message">The user's message.</param>
        /// <returns>True when the message is a request to find a page.</returns>
        public static bool IsFindRequest(string? message)
        {
            string[] words = GetWords(message);
            if (words.Length == 0 || words.Length > AINavigationLimits.FinderMaxWords || AIAccessNotice.AsksForChange([message]))
            {
                return false;
            }

            bool whereQuestion = words.Length > 1 && (words[0] == "where" || words[0] == "donde") && WhereQuestionWords.Contains(words[1]);
            bool reportQuestion = words.Any(ReportActionWords.Contains) && words.Any(ReportWords.Contains);
            return whereQuestion || reportQuestion || (words.Any(LocateWords.Contains) && words.Any(PageWords.Contains));
        }

        /// <summary>
        /// Returns the singular form of a word by the simple rules of English and Spanish plurals: "parishes" and "ministries" become "parish" and "ministry", "reports" becomes "report", "congregaciones" becomes "congregacion";
        /// a word of three letters or fewer, and a word that ends in "ss", "us" or "is", stay as they are.
        /// </summary>
        /// <param name="word">One word of the matching text.</param>
        /// <returns>The singular form.</returns>
        public static string ToSingular(string word)
        {
            ArgumentNullException.ThrowIfNull(word);
            if (word.Length <= 3)
            {
                return word;
            }

            if (word.EndsWith("ies", StringComparison.Ordinal))
            {
                return $"{word[..^3]}y";
            }

            if (word.EndsWith("sses", StringComparison.Ordinal) || word.EndsWith("shes", StringComparison.Ordinal) || word.EndsWith("ches", StringComparison.Ordinal) || word.EndsWith("xes", StringComparison.Ordinal)
                || word.EndsWith("zes", StringComparison.Ordinal) || word.EndsWith("iones", StringComparison.Ordinal))
            {
                return word[..^2];
            }

            return word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) && !word.EndsWith("us", StringComparison.Ordinal) && !word.EndsWith("is", StringComparison.Ordinal) ? word[..^1] : word;
        }

        /// <summary>
        /// Returns the forms under which a word is compared: the word itself and, for a word of more than three letters that looks like a plural, the word without its "s", without its "es" and with "ies" turned to "y".
        /// Two words are the same word when their forms share one ("parishes" and "parish", "congregaciones" and "congregacion", "males" and "male"), so no rule has to be exact in both directions.
        /// </summary>
        /// <param name="word">One word of the matching text.</param>
        /// <returns>The forms, the word first.</returns>
        public static IReadOnlyList<string> GetForms(string word)
        {
            ArgumentNullException.ThrowIfNull(word);
            var forms = new List<string> { word };
            if (word.Length > 3 && word.EndsWith('s'))
            {
                forms.Add(word[..^1]);
                if (word.EndsWith("es", StringComparison.Ordinal))
                {
                    forms.Add(word[..^2]);
                }

                if (word.EndsWith("ies", StringComparison.Ordinal))
                {
                    forms.Add($"{word[..^3]}y");
                }
            }

            return forms;
        }

        /// <summary>
        /// Tells whether two words are the same word (equal, or one plural form of the other, see <see cref="GetForms"/>).
        /// </summary>
        /// <param name="first">One word of the matching text.</param>
        /// <param name="second">Another word of the matching text.</param>
        /// <returns>True when the words are the same.</returns>
        public static bool IsSameWord(string first, string second)
        {
            return GetForms(first).Intersect(GetForms(second), StringComparer.Ordinal).Any();
        }

        /// <summary>
        /// Says whether a page may be pointed to: its purpose text does not say that it is not available in the portal yet (<see cref="AINavigationLimits.UnavailableMarks"/>).
        /// </summary>
        /// <param name="page">The page of the Published catalog.</param>
        /// <returns>True when the page is available.</returns>
        public static bool IsAvailable(AIChatFinderPageResult page)
        {
            ArgumentNullException.ThrowIfNull(page);
            return !string.IsNullOrWhiteSpace(page.RoutePath) && (string.IsNullOrWhiteSpace(page.PurposeEn) || !AINavigationLimits.UnavailableMarks.Any(mark => page.PurposeEn.Contains(mark, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Takes the search terms out of a find request: the words of the matching text without the stop, locate and page words, in the singular form (<see cref="ToSingular"/>), each once, at most
        /// <see cref="AINavigationLimits.FinderMaxTerms"/>, in the order of the message. "Can you find the Pastor Transfer page" gives "pastor" and "transfer".
        /// </summary>
        /// <param name="message">The user's message.</param>
        /// <returns>The terms; empty when the message holds no word that can name a page.</returns>
        public static IReadOnlyList<string> ExtractTerms(string? message)
        {
            return [.. GetWords(message)
                .Where(word => word.Length > 1 && !StopWords.Contains(word) && !LocateWords.Contains(word) && !PageWords.Contains(word))
                .Select(ToSingular)
                .Distinct(StringComparer.Ordinal)
                .Take(AINavigationLimits.FinderMaxTerms)];
        }

        /// <summary>
        /// Ranks the pages of the Published catalog against the terms of a find request and returns the routes of the best ones. A page qualifies when it is available (<see cref="IsAvailable"/>) and EVERY term is a word of
        /// its title (English or Spanish), of its route ("/reports/pastor-transfer" has the words reports, pastor and transfer) or of its parent's title, with at least one term in a title. Order: the most terms in one
        /// title, then a title that is exactly the terms ("Transfer" for "transfer"), then the fewest words in the title that the terms do not name, then the shorter route, then the route text (so the order is the same every time).
        /// A page is judged by the title (English or Spanish) that names the most terms, the title in the chat language when both name as many. A route is never returned twice.
        /// </summary>
        /// <param name="pages">The pages of the Published catalog of the portal.</param>
        /// <param name="terms">The search terms, see <see cref="ExtractTerms"/>.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>At most <see cref="AINavigationLimits.MaxPages"/> routes, best first; empty when no page qualifies.</returns>
        public static IReadOnlyList<string> Rank(IEnumerable<AIChatFinderPageResult> pages, IReadOnlyList<string> terms, string language)
        {
            ArgumentNullException.ThrowIfNull(pages);
            ArgumentNullException.ThrowIfNull(terms);
            if (terms.Count == 0)
            {
                return [];
            }

            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            var ranked = new List<(string Route, int Hits, bool Exact, int Extra)>();
            foreach (var page in pages)
            {
                if (!IsAvailable(page))
                {
                    continue;
                }

                string[] titleEn = GetWords(page.TitleEn);
                string[] titleEs = GetWords(page.TitleEs);
                string[][] titles = spanish ? [titleEs, titleEn] : [titleEn, titleEs];
                var poolWords = GetWords(page.RoutePath).Concat(GetWords(page.ParentTitleEn)).Concat(GetWords(page.ParentTitleEs)).Concat(titleEn).Concat(titleEs).ToList();
                if (!terms.Where(term => !ReportActionWords.Contains(term)).All(term => poolWords.Any(word => IsSameWord(term, word))))
                {
                    continue;
                }

                // The title that names the most terms is the one the page is judged by; when both titles name the same number the title in the chat language is used (it comes first and only a larger number replaces it)
                int bestHits = 0;
                bool bestExact = false;
                int bestExtra = 0;
                foreach (string[] title in titles)
                {
                    int hits = terms.Count(term => title.Any(word => IsSameWord(term, word)));
                    if (hits > bestHits)
                    {
                        bestHits = hits;
                        bestExtra = title.Count(word => !terms.Any(term => IsSameWord(term, word)));
                        bestExact = hits == terms.Count && bestExtra == 0;
                    }
                }

                if (bestHits > 0)
                {
                    ranked.Add((page.RoutePath.Trim(), bestHits, bestExact, bestExtra));
                }
            }

            return [.. ranked
                .OrderByDescending(item => item.Hits)
                .ThenByDescending(item => item.Exact)
                .ThenBy(item => item.Extra)
                .ThenBy(item => item.Route.Length)
                .ThenBy(item => item.Route, StringComparer.Ordinal)
                .Select(item => item.Route)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(AINavigationLimits.MaxPages)];
        }
    }
}
