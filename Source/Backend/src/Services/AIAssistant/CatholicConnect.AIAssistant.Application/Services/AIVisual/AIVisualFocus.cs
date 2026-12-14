namespace CatholicConnect.AIAssistant.Application.Services.AIVisual
{
    /// <summary>
    /// Decides which figures of an overview the user's question is about, so the card shows only those ("How many parishes are in the diocese?" shows the Parishes figure, not the whole Dashboard). The question is matched,
    /// word by word, against the English and Spanish wording of the figures of <see cref="AIVisualCatalog.Figures"/> (singular or plural); the check is done by the server on the user's own message and the model is never asked.
    /// A question that asks for the whole picture (an overview, a summary, a chart ...) or names no figure keeps the full card. Pure functions, no state, no database.
    /// </summary>
    public static class AIVisualFocus
    {
        /// <summary>The words (comparable form: lower case, accents removed) that ask for the whole picture, in English and Spanish: the full card is shown, never a single figure.</summary>
        public static readonly IReadOnlySet<string> FullCardWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "overview", "summary", "summaries", "summarize", "summarise", "dashboard", "statistics", "statistic", "stats", "breakdown", "distribution", "everything", "snapshot", "chart", "charts", "graph", "graphs",
            "resumen", "resumir", "resumame", "panel", "tablero", "estadisticas", "estadistica", "vistazo", "desglose", "distribucion", "grafico", "graficos", "grafica", "graficas"
        };

        /// <summary>The phrases (comparable form, a space at each end) that ask for the whole picture and are not one word.</summary>
        public static readonly IReadOnlyList<string> FullCardPhrases = [" at a glance ", " all figures ", " all the figures ", " vision general ", " de un vistazo ", " a simple vista ", " todas las cifras "];

        /// <summary>
        /// The extra wording of a figure, by the label the tool gives: a longer phrase that names the same figure ("staff members" is the Staff figure, which keeps "members" from also naming the Members figure).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string[]> Synonyms = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Staff"] = ["staff members", "personal de la diocesis"]
        };

        /// <summary>
        /// The short wording of a figure whose label is long, by the label the tool gives: "families" for "Families in the parishes". A short wording names the figure only when no figure is named by its exact label in
        /// the same place of the question, so the exact label the tool returned always wins.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string[]> Aliases = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Families in the parishes"] = ["families", "familias"],
            ["Members in the parishes"] = ["members", "miembros"]
        };

        /// <summary>The most filler words (articles, "are", "there" ...: the stop words of the page finder) that may stand between two words of a wording in the question.</summary>
        public const int MaxFillerWords = 2;

        /// <summary>One place where the question names a figure.</summary>
        /// <param name="Label">The label of the figure, as the tool gives it.</param>
        /// <param name="Start">The index of the first word of the question that names it.</param>
        /// <param name="Length">The number of words that name it.</param>
        /// <param name="IsAlias">True when the short wording of the figure named it.</param>
        private sealed record Match(string Label, int Start, int Length, bool IsAlias);

        /// <summary>
        /// Tells whether the question asks for the whole picture: it holds a word such as overview, summary, dashboard, statistics, breakdown, distribution, everything, or a chart request (chart, graph ...), in English or
        /// Spanish. A chart request always keeps the full card with its charts.
        /// </summary>
        /// <param name="question">The user's message; may be null or empty.</param>
        /// <returns>True when the full card is wanted.</returns>
        public static bool WantsFullCard(string? question)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return false;
            }

            if (AIVisualRequest.WantsChart(question))
            {
                return true;
            }

            string text = ConversionHelper.ToMatchingText(question);
            return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(FullCardWords.Contains) || FullCardPhrases.Any(phrase => $" {text} ".Contains(phrase, StringComparison.Ordinal));
        }

        /// <summary>
        /// Finds the figures the question names. A figure is named when a word group of the question is the label of the figure, its English or Spanish wording, or a synonym, each word the same word as the question's (equal, or
        /// one plural form of the other). Where one named group lies inside a longer one of another figure ("parishes" inside "mission parishes" or "families in the parishes") only the longer one counts. A figure with
        /// a short wording ("families") is named by it only when no other figure is named by its exact label in the same place.
        /// </summary>
        /// <param name="question">The user's message; may be null or empty.</param>
        /// <param name="labels">The labels of the figures the card can show (the figures the tool returned that the role may read); labels that are not in the catalog are ignored.</param>
        /// <returns>The labels of the figures the question names, in the order of the question, each once; empty when none is named (or the question asks for the whole picture).</returns>
        public static IReadOnlyList<string> FindFigures(string? question, IEnumerable<string> labels)
        {
            ArgumentNullException.ThrowIfNull(labels);
            string[] words = AIPageFinder.GetWords(question);
            if (words.Length == 0 || WantsFullCard(question))
            {
                return [];
            }

            var matches = new List<Match>();
            foreach (string label in labels.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!AIVisualCatalog.Figures.TryGetValue(label, out var figure))
                {
                    continue;
                }

                var exact = new[] { label, figure.English, figure.Spanish }.Concat(Synonyms.TryGetValue(label, out string[]? synonyms) ? synonyms : []).Select(AIPageFinder.GetWords).Where(phrase => phrase.Length > 0);
                var shortWording = (Aliases.TryGetValue(label, out string[]? aliases) ? aliases : []).Select(AIPageFinder.GetWords).Where(phrase => phrase.Length > 0);
                foreach (var (phrase, isAlias) in exact.Select(phrase => (phrase, false)).Concat(shortWording.Select(phrase => (phrase, true))))
                {
                    for (int start = 0; start < words.Length; start++)
                    {
                        // Each word of the wording must be the next word of the question; up to MaxFillerWords filler words ("are", "there") may stand between two of them ("families are in the parishes")
                        int next = start;
                        bool found = true;
                        for (int index = 0; index < phrase.Length && found; index++)
                        {
                            int skipped = 0;
                            while (index > 0 && next < words.Length && skipped < MaxFillerWords && !AIPageFinder.IsSameWord(words[next], phrase[index]) && AIPageFinder.StopWords.Contains(words[next]))
                            {
                                next++;
                                skipped++;
                            }

                            found = next < words.Length && AIPageFinder.IsSameWord(words[next], phrase[index]);
                            next++;
                        }

                        if (found)
                        {
                            matches.Add(new Match(label, start, next - start, isAlias));
                        }
                    }
                }
            }

            var kept = matches.Where(match => !matches.Any(other => !string.Equals(other.Label, match.Label, StringComparison.OrdinalIgnoreCase)
                && ((other.Start <= match.Start && other.Start + other.Length >= match.Start + match.Length && other.Length > match.Length)
                    || (match.IsAlias && !other.IsAlias && other.Start == match.Start && other.Length == match.Length)))).ToList();
            return [.. kept.OrderBy(match => match.Start).Select(match => match.Label).Distinct(StringComparer.OrdinalIgnoreCase)];
        }
    }
}
