namespace CatholicConnect.AIAssistant.Application.Services.AIVisual
{
    /// <summary>
    /// Reads whether the user asked for a chart. The words are a closed list in English and Spanish and the check is done by the server on the user's own message: the model is never asked and never decides, so a chart
    /// is drawn only on request and no tokens are used to find out. Pure function, no state.
    /// </summary>
    public static partial class AIVisualRequest
    {
        /// <summary>The time a pattern match may take, in milliseconds.</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>A whole word that asks for a chart: chart, graph, diagram and visualize in English; gráfico, gráfica, diagrama and visualizar in Spanish (with or without the accent, singular or plural).</summary>
        [GeneratedRegex(@"(?<!\p{L})(charts?|graphs?|diagrams?|visuali[sz](e|ation|ations)|diagramas?|gr[aá]ficos?|gr[aá]ficas?|visualiza(r|me|ci[oó]n)?)(?!\p{L})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ChartWordRegex { get; }

        /// <summary>
        /// Tells whether a message of the user asks for a chart.
        /// </summary>
        /// <param name="text">The message of the user; may be null or empty.</param>
        /// <returns>True when the message holds a word that asks for a chart.</returns>
        public static bool WantsChart(string? text)
        {
            return !string.IsNullOrWhiteSpace(text) && ChartWordRegex.IsMatch(text);
        }
    }
}
