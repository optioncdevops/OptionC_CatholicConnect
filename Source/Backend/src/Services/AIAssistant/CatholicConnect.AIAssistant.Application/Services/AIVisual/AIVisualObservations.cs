namespace CatholicConnect.AIAssistant.Application.Services.AIVisual
{
    /// <summary>
    /// Writes the short observations that go with a figure card: the largest figure of each chart (or of the card when it has no chart) and the figures with no records. Every sentence is a fixed template filled with the
    /// numbers and labels of the card itself (the server's own counts), in the language of the chat: no cause, no trend, no guess and no model. A card that shows fewer than
    /// <see cref="AIVisualLimits.MinFiguresForObservations"/> figures gets none. Pure functions, no state.
    /// </summary>
    public static class AIVisualObservations
    {
        /// <summary>
        /// Builds the observations of a card.
        /// </summary>
        /// <param name="card">The card: its figures are the KPIs and the bars of its charts (a label shown twice counts once).</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <returns>At most <see cref="AIVisualLimits.MaxObservations"/> sentences; empty when the card shows fewer than three figures.</returns>
        public static IReadOnlyList<string> Build(AIVisualCardResult card, string language)
        {
            ArgumentNullException.ThrowIfNull(card);
            var figures = card.Kpis.Select(kpi => (kpi.Label, kpi.Value)).Concat(card.Charts.SelectMany(chart => chart.Bars.Select(bar => (bar.Label, bar.Value)))).DistinctBy(figure => figure.Label, StringComparer.OrdinalIgnoreCase).ToList();
            if (figures.Count < AIVisualLimits.MinFiguresForObservations)
            {
                return [];
            }

            var sentences = new List<string>();
            var charts = card.Charts.Where(chart => chart.Bars.Count >= AIVisualLimits.MinBars).ToList();
            List<(string Title, List<(string Label, int Value)> Figures)> groups = charts.Count > 0
                ? [.. charts.Select(chart => (chart.Title, Figures: chart.Bars.Select(bar => (bar.Label, bar.Value)).ToList()))]
                : [(string.Empty, card.Kpis.Select(kpi => (kpi.Label, kpi.Value)).ToList())];
            foreach (var (title, groupFigures) in groups)
            {
                int top = groupFigures.Max(figure => figure.Value);
                var leaders = groupFigures.Where(figure => figure.Value == top).ToList();
                if (top > 0 && leaders.Count == 1)
                {
                    string sentence = AIVisualTexts.Get(title.Length == 0 ? AIVisualText.ObservationLargest : AIVisualText.ObservationLargestIn, language)
                        .Replace("{title}", title, StringComparison.Ordinal)
                        .Replace("{label}", leaders[0].Label, StringComparison.Ordinal)
                        .Replace("{value}", leaders[0].Value.ToString("N0", CultureInfo.InvariantCulture), StringComparison.Ordinal);
                    sentences.Add(sentence);
                }
            }

            var empty = figures.Where(figure => figure.Value == 0).Select(figure => figure.Label).ToList();
            if (empty.Count > 0)
            {
                string names = empty.Count == 1 ? empty[0] : $"{string.Join(", ", empty.Take(empty.Count - 1))} {AIVisualTexts.Get(AIVisualText.And, language)} {empty[^1]}";
                sentences.Add(AIVisualTexts.Get(empty.Count == 1 ? AIVisualText.ObservationNoRecordsOne : AIVisualText.ObservationNoRecordsMany, language).Replace("{labels}", names, StringComparison.Ordinal));
            }

            return [.. sentences.Take(AIVisualLimits.MaxObservations)];
        }
    }
}
