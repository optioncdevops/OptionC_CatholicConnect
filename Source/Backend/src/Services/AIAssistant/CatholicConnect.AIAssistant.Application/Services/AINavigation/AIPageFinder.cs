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
        /// The words (comparable form) of a how-to question that say what the user wants to DO, not which page: "How do I add a new parish" is about the parish. They are never subject words of the related-page ranking;
        /// a page title that holds one ("Add Parish") only gets a small bonus.
        /// </summary>
        public static readonly IReadOnlySet<string> HowToWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "add", "new", "create", "edit", "update", "change", "delete", "remove", "register", "manage", "list", "make", "set", "setup", "upload", "import", "export", "print", "send", "enter", "fill", "save", "search", "check", "use", "work", "step", "process", "start", "begin", "assign", "approve", "schedule", "record", "track", "read", "write", "access", "detail", "details", "information", "info", "explain", "help", "overview", "describe", "description", "meaning", "purpose", "learn", "know", "understand", "guide", "instruction", "instructions", "feature", "function", "functionality", "found", "cant", "cannot", "problem", "issue",
            "agregar", "agrega", "agrego", "nuevo", "nueva", "crear", "crea", "creo", "editar", "edita", "edito", "actualizar", "actualizo", "cambiar", "cambio", "eliminar", "elimino", "borrar", "borro", "registrar", "registro", "gestionar", "administrar", "lista", "hacer", "hago", "subir", "subo", "importar", "exportar", "imprimir", "enviar", "envio", "ingresar", "ingreso", "guardar", "guardo", "usar", "uso", "paso", "proceso", "asignar", "aprobar", "programar", "detalle", "detalles", "informacion", "ayuda", "explica", "explicame", "significa", "sirve", "funciona", "funcion", "describe", "entender", "conocer", "aprender"
        };

        /// <summary>The words of a question that a user writes in short form, and the word the page titles use ("stats" for the "Family Statistics" page).</summary>
        private static readonly Dictionary<string, string> _relatedSynonyms = new(StringComparer.Ordinal)
        {
            ["stat"] = "statistic",
            ["stats"] = "statistic",
            ["bday"] = "birthday"
        };

        /// <summary>
        /// Ranks the pages of the Published catalog against the topic words of a QUESTION and returns the routes of the pages whose help the model should also see, for a question about a page other than the one the user is on
        /// ("How do I view the Diocese Calendar?", "How do I add a parish?"). It is lenient where <see cref="Rank"/> is strict: a page needs only one subject word in its title (English or Spanish), and the pages are scored.
        /// Subject words are the words of the message without the stop, locate, page and how-to words (<see cref="HowToWords"/>), in the singular form. Score of a page: for each subject word in its title the rarity weight of the word
        /// (the fewer titles hold it, the more it says; the word that names the portal itself, "diocese" on the Diocese portal, counts <see cref="AINavigationLimits.RelatedPortalWordWeight"/> of that), a word found only in the route or the
        /// parent title counts a third of that, plus <see cref="AINavigationLimits.RelatedActionWordBonus"/> for each how-to word of the message in the title, minus <see cref="AINavigationLimits.RelatedExtraWordPenalty"/> for each title word the
        /// message does not name, plus <see cref="AINavigationLimits.RelatedNamedTitleBonus"/> when the message names the whole title of several words in order. Pages that are not available, have a route that is not a plain address (a ":" parameter) or are the page the user is on are skipped. Pure and deterministic (ties: the shorter route, then the route text).
        /// </summary>
        /// <param name="pages">The pages of the Published catalog of the portal.</param>
        /// <param name="message">The user's message.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="currentRoute">The route the user is on (its help is already in the prompt); null or empty for none.</param>
        /// <param name="maxPages">The most routes to return.</param>
        /// <returns>At most <paramref name="maxPages"/> routes, best first; empty when the message holds no subject word or no page names one.</returns>
        public static IReadOnlyList<string> RankRelated(IEnumerable<AIChatFinderPageResult> pages, string? message, string language, string portal, string? currentRoute, int maxPages)
        {
            ArgumentNullException.ThrowIfNull(pages);
            ArgumentNullException.ThrowIfNull(portal);
            if (maxPages <= 0)
            {
                return [];
            }

            string[] words = GetWords(message);
            var subject = words
                .Where(word => word.Length > 1 && !StopWords.Contains(word) && !LocateWords.Contains(word) && !PageWords.Contains(word) && !IsHowToWord(word))
                .Select(ToSingular)
                .Select(word => _relatedSynonyms.TryGetValue(word, out string? canonical) ? canonical : word)
                .Distinct(StringComparer.Ordinal)
                .Take(AINavigationLimits.RelatedMaxTerms)
                .ToList();
            // a page whose whole title is made of how-to words ("Overview", "Details", "Add") is found only by its exact title
            var titleOnlyWords = subject.Count == 0
                ? words.Where(word => word.Length > 1 && !StopWords.Contains(word) && !PageWords.Contains(word)).Select(ToSingular).Distinct(StringComparer.Ordinal).ToList()
                : [];
            if (subject.Count == 0 && titleOnlyWords.Count == 0)
            {
                return [];
            }

            var actions = words.Where(IsHowToWord).Select(ToSingular).Distinct(StringComparer.Ordinal).ToList();
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            var portalWords = portal == AIChatLimits.DiocesePortal ? new HashSet<string>(["diocese", "diocesis"], StringComparer.Ordinal) : new HashSet<string>(["parish", "parroquia"], StringComparer.Ordinal);
            var candidates = pages
                .Where(page => IsAvailable(page) && !page.RoutePath.Contains(':', StringComparison.Ordinal))
                .Select(page => (Page: page, TitleEn: GetWords(page.TitleEn), TitleEs: GetWords(page.TitleEs)))
                .ToList();
            if (candidates.Count == 0)
            {
                return [];
            }

            // the rarity weight of a subject word: ln(1 + pages / (1 + pages whose title holds it)); a word of no title weighs most but can only count in a route or a parent title
            if (subject.Count == 0)
            {
                subject = titleOnlyWords.Take(AINavigationLimits.RelatedMaxTerms).ToList();
                actions = [];
                candidates = [.. candidates.Where(item => (item.TitleEn.Length > 0 && item.TitleEn.All(word => subject.Any(term => IsSameWord(term, word)))) || (item.TitleEs.Length > 0 && item.TitleEs.All(word => subject.Any(term => IsSameWord(term, word)))))];
                if (candidates.Count == 0)
                {
                    return [];
                }
            }

            var weight = subject.ToDictionary(
                term => term,
                term =>
                {
                    double rarity = Math.Log(1 + (candidates.Count / (1.0 + candidates.Count(item => item.TitleEn.Concat(item.TitleEs).Any(word => IsSameWord(term, word))))));
                    return portalWords.Contains(term) ? rarity * AINavigationLimits.RelatedPortalWordWeight : rarity;
                },
                StringComparer.Ordinal);
            var scored = new List<(string Route, double Score)>();
            foreach (var (page, titleEn, titleEs) in candidates)
            {
                string route = page.RoutePath.Trim();
                if (!string.IsNullOrEmpty(currentRoute) && string.Equals(route, currentRoute.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var titleWords = titleEn.Concat(titleEs).ToList();
                var routeWords = GetWords(page.RoutePath).ToList();
                var parentWords = GetWords(page.ParentTitleEn).Concat(GetWords(page.ParentTitleEs)).ToList();
                var inTitle = subject.Where(term => titleWords.Any(word => IsSameWord(term, word))).ToList();
                // the route is the name the page goes by in the portal and in the old system ("/vicariates" is the page titled "Deanery"), so a word of the route names the page almost as well as its title
                var inRoute = subject.Except(inTitle, StringComparer.Ordinal).Where(term => routeWords.Any(word => IsSameWord(term, word))).ToList();
                if (inTitle.Count == 0 && inRoute.Count == 0)
                {
                    continue;
                }

                double score = inTitle.Sum(term => weight[term]) + (inRoute.Sum(term => weight[term]) * AINavigationLimits.RelatedRouteWordWeight);
                score += subject.Except(inTitle, StringComparer.Ordinal).Except(inRoute, StringComparer.Ordinal).Where(term => parentWords.Any(word => IsSameWord(term, word))).Sum(term => weight[term] / 3);
                score += actions.Count(action => titleWords.Any(word => IsSameHowToWord(action, word))) * AINavigationLimits.RelatedActionWordBonus;
                string[] shownTitle = spanish && titleEs.Length > 0 ? titleEs : titleEn;
                int extra = shownTitle.Count(word => !subject.Any(term => IsSameWord(term, word)) && !actions.Any(action => IsSameHowToWord(action, word)));
                score -= extra * AINavigationLimits.RelatedExtraWordPenalty;
                // a title of several words that the message names whole and in order ("My Household") ranks above the list and form pages of the same topic
                bool titleNamed = new[] { titleEn, titleEs }.Any(title => title.Length >= AINavigationLimits.RelatedNamedTitleMinWords && title.Length <= words.Length && Enumerable.Range(0, words.Length - title.Length + 1).Any(start => title.Select((word, offset) => IsSameWord(words[start + offset], word)).All(same => same)));
                if (titleNamed)
                {
                    score += AINavigationLimits.RelatedNamedTitleBonus;
                }

                // a form page (add, edit, import ...) answers a question about that task; for any other question the list page of the topic is the better answer
                score *= IsFormPageForOtherTask(route, words) ? AINavigationLimits.RelatedFormPageFactor : 1.0;
                scored.Add((route, score));
            }

            if (scored.Count == 0)
            {
                // No title names the question: the description and the columns of a page (its purpose text) may ("where do I see the patron saint" is a column of the Parish list). Only words that few pages mention are used, so a word
                // every page has ("name") adds nothing, and the match needs every such word; it keeps the page's own help out of a question that has nothing to do with the portal.
                var purposeWords = candidates.Select(item => (item.Page, Words: new HashSet<string>(GetWords(item.Page.PurposeEn).Select(ToSingular), StringComparer.Ordinal))).ToList();
                var usable = subject.Where(term => purposeWords.Count(item => item.Words.Any(word => IsSameWord(term, word))) <= purposeWords.Count * AINavigationLimits.RelatedPurposeCommonShare).ToList();
                if (usable.Count == 0 || usable.Count < Math.Min(subject.Count, 2))
                {
                    return [];
                }

                foreach (var (page, wordSet) in purposeWords)
                {
                    string route = page.RoutePath.Trim();
                    if ((!string.IsNullOrEmpty(currentRoute) && string.Equals(route, currentRoute.Trim(), StringComparison.OrdinalIgnoreCase)) || !usable.All(term => wordSet.Any(word => IsSameWord(term, word))))
                    {
                        continue;
                    }

                    scored.Add((route, usable.Sum(term => 1.0 / (1 + purposeWords.Count(item => item.Words.Any(word => IsSameWord(term, word)))))));
                }

                if (scored.Count == 0)
                {
                    return [];
                }
            }

            var ordered = scored.OrderByDescending(item => item.Score).ThenBy(item => item.Route.Length).ThenBy(item => item.Route, StringComparer.Ordinal).ToList();
            double floor = ordered[0].Score * AINavigationLimits.RelatedMinScoreShare;
            return [.. ordered.Where(item => item.Score >= floor).Select(item => item.Route).Distinct(StringComparer.OrdinalIgnoreCase).Take(maxPages)];
        }

        /// <summary>The verbs of the question that ask for the task a form page does, by the start of the route of the form page ("/add-parish" is the task "add").</summary>
        private static readonly Dictionary<string, string[]> _formTaskWords = new(StringComparer.Ordinal)
        {
            ["/add-"] = ["add", "new", "create", "register", "agregar", "agrega", "agrego", "nuevo", "nueva", "crear", "crea", "creo", "registrar", "registro"],
            ["/edit-"] = ["edit", "update", "change", "modify", "editar", "edita", "edito", "actualizar", "actualizo", "cambiar", "cambio"],
            ["/import-"] = ["import", "upload", "importar", "subir", "subo"],
            ["/clone-"] = ["clone", "copy", "duplicate", "copiar", "duplicar"],
            ["/print-"] = ["print", "imprimir", "imprime"]
        };

        /// <summary>
        /// Tells whether a word of the message is a how-to word (<see cref="HowToWords"/>), also in its plural form ("lists", "steps"); "news" is the word of the News page and is never read as the plural of "new".
        /// </summary>
        /// <param name="word">One word of the matching text.</param>
        /// <returns>True when the word is a how-to word.</returns>
        private static bool IsHowToWord(string word)
        {
            return HowToWords.Contains(word) || (!string.Equals(word, "news", StringComparison.Ordinal) && HowToWords.Contains(ToSingular(word)));
        }

        /// <summary>
        /// Tells whether a route is a form page (add, edit, import, clone or print) of a task the message does NOT ask for.
        /// </summary>
        /// <param name="route">The route of the page.</param>
        /// <param name="words">The words of the message, in the comparable form.</param>
        /// <returns>True when the page is a form page and no word of the message names its task.</returns>
        private static bool IsFormPageForOtherTask(string route, string[] words)
        {
            foreach (var (prefix, taskWords) in _formTaskWords)
            {
                if (route.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return !words.Any(word => taskWords.Contains(word) || taskWords.Contains(ToSingular(word)));
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether two how-to words are the same: the same word (<see cref="IsSameWord"/>) or, for words of five letters or more, the same first five letters, so the "agrego" of a question and the "agregar" of a title
        /// (or "creating" and "create") count as one action.
        /// </summary>
        /// <param name="first">One word of the matching text.</param>
        /// <param name="second">Another word of the matching text.</param>
        /// <returns>True when the words name the same action.</returns>
        private static bool IsSameHowToWord(string first, string second)
        {
            return IsSameWord(first, second) || (first.Length >= 5 && second.Length >= 5 && string.CompareOrdinal(first, 0, second, 0, 5) == 0);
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

        /// <summary>The words (comparable form) that name the whole system in an overview question: "overview of the system", "resumen del portal".</summary>
        public static readonly IReadOnlySet<string> SystemWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "system", "portal", "application", "app", "platform", "software", "everything", "whole", "entire", "sistema", "aplicacion", "plataforma", "todo", "completo"
        };

        /// <summary>The words (comparable form) that ask for an overview, a summary or an explanation of something large.</summary>
        public static readonly IReadOnlySet<string> OverviewWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "overview", "summary", "summarize", "summarise", "explain", "describe", "introduction", "tour", "features", "modules", "capabilities", "resumen", "resumir", "resume", "explica", "explicar", "describe", "describir", "funciones", "modulos", "general"
        };

        /// <summary>The short questions (comparable form, between spaces) that ask what the portal does or where to start: "what can I do", "what is this", "getting started", "que puedo hacer".</summary>
        public static readonly IReadOnlyList<string> OverviewPhrases =
        [
            " what can i do ", " what can i do here ", " what can this do ", " what does this do ", " what is this ", " what is this system ", " what is this portal ", " what is this app ", " get started ", " getting started ", " where do i start ", " where do i begin ",
            " what are the features ", " what are the modules ", " what are the menus ", " what are the pages ", " what options are there ", " que puedo hacer ", " que puedo hacer aqui ", " que es esto ", " que hace esto ", " que hace este sistema ", " por donde empiezo ", " como empiezo ", " cuales son los modulos ", " cuales son las funciones "
        ];

        /// <summary>
        /// Tells whether a message asks for an overview of the whole system, not of one page: an overview, summary or explanation word with a word that names the system ("give me an overview of the system", "explique el portal"),
        /// or one of the short questions of <see cref="OverviewPhrases"/> ("what can I do", "getting started"). Never for a message that names a page (a page word: "Summarize what I can do on the Parish page" is about that page), never for
        /// a message that asks for a change, and never for a message of more than <see cref="AINavigationLimits.FinderMaxWords"/> words.
        /// </summary>
        /// <param name="message">The user's message.</param>
        /// <returns>True when the message is an overview request.</returns>
        public static bool IsOverviewRequest(string? message)
        {
            string[] words = GetWords(message);
            if (words.Length == 0 || words.Length > AINavigationLimits.FinderMaxWords || words.Any(PageWords.Contains) || AIAccessNotice.AsksForChange([message]))
            {
                return false;
            }

            string spaced = $" {string.Join(' ', words)} ";
            return (words.Any(SystemWords.Contains) && words.Any(OverviewWords.Contains)) || OverviewPhrases.Any(phrase => spaced.Contains(phrase, StringComparison.Ordinal));
        }

        /// <summary>
        /// Gives the titles of pages by their routes, in the chat language (the English title when the other is empty). A route with a parameter segment in the catalog ("/communication-center/:tab?") is also found by its base route
        /// ("/communication-center"), unless a page of that exact route exists.
        /// </summary>
        /// <param name="pages">The pages of the Published catalog.</param>
        /// <param name="routes">The routes (lower case) whose titles are wanted.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>The title of each route that has one, by route.</returns>
        public static IReadOnlyDictionary<string, string> TitlesOf(IEnumerable<AIChatFinderPageResult> pages, IReadOnlyList<string> routes, string language)
        {
            ArgumentNullException.ThrowIfNull(pages);
            ArgumentNullException.ThrowIfNull(routes);
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            var byRoute = new Dictionary<string, string>(StringComparer.Ordinal);
            var byBaseRoute = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var page in pages)
            {
                string title = spanish && !string.IsNullOrWhiteSpace(page.TitleEs) ? page.TitleEs : page.TitleEn;
                string route = page.RoutePath.Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(title) || route.Length == 0)
                {
                    continue;
                }

                byRoute.TryAdd(route, title.Trim());
                int parameter = route.IndexOf("/:", StringComparison.Ordinal);
                if (parameter > 0)
                {
                    byBaseRoute.TryAdd(route[..parameter], title.Trim());
                }
            }

            var titles = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string route in routes)
            {
                if (byRoute.TryGetValue(route, out string? title) || byBaseRoute.TryGetValue(route, out title))
                {
                    titles[route] = title;
                }
            }

            return titles;
        }

        /// <summary>
        /// Builds the map of the portal menu for an overview answer: the pages of the Published catalog that a user opens from the menu (no add, edit, import, view, clone or print page, no page with a parameter, none that is not
        /// available yet), grouped by the title of their parent, titles only, in the chat language. At most <see cref="AINavigationLimits.OverviewMaxTitlesPerGroup"/> titles in a group and <see cref="AINavigationLimits.OverviewMaxGroups"/> groups.
        /// </summary>
        /// <param name="pages">The pages of the Published catalog.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>One line per group ("Group: Title, Title"); empty when the catalog has no such page.</returns>
        public static string BuildPortalMap(IEnumerable<AIChatFinderPageResult> pages, string language)
        {
            ArgumentNullException.ThrowIfNull(pages);
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            var groups = new List<(string Group, List<string> Titles)>();
            foreach (var page in pages)
            {
                string route = page.RoutePath.Trim().ToLowerInvariant();
                string title = (spanish && !string.IsNullOrWhiteSpace(page.TitleEs) ? page.TitleEs : page.TitleEn).Trim();
                if (title.Length == 0 || route.Contains(':', StringComparison.Ordinal) || !IsAvailable(page) || AINavigationLimits.OverviewSkippedRoutePrefixes.Any(prefix => route.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    continue;
                }

                string group = (spanish && !string.IsNullOrWhiteSpace(page.ParentTitleEs) ? page.ParentTitleEs : page.ParentTitleEn)?.Trim() ?? string.Empty;
                int index = groups.FindIndex(item => string.Equals(item.Group, group, StringComparison.OrdinalIgnoreCase));
                if (index < 0)
                {
                    groups.Add((group, [title]));
                }
                else if (!groups[index].Titles.Contains(title, StringComparer.OrdinalIgnoreCase))
                {
                    groups[index].Titles.Add(title);
                }
            }

            return string.Join('\n', groups
                .Take(AINavigationLimits.OverviewMaxGroups)
                .Select(item => item.Group.Length == 0 ? string.Join(", ", item.Titles.Take(AINavigationLimits.OverviewMaxTitlesPerGroup)) : $"{item.Group}: {string.Join(", ", item.Titles.Take(AINavigationLimits.OverviewMaxTitlesPerGroup))}"));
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
