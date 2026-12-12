namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The limits of the figure cards and charts of the portal chat.
    /// </summary>
    public static class AIVisualLimits
    {
        /// <summary>The most cards one answer shows (the last tool runs that gave figures).</summary>
        public const int MaxCards = 2;

        /// <summary>The fewest bars a chart needs to be worth drawing: one bar says nothing a card does not.</summary>
        public const int MinBars = 2;

        /// <summary>The longest period, in days, a timeline chart counts per day; a longer one counts per week.</summary>
        public const int MaxDayBars = 8;

        /// <summary>The number of days in a week bar of a timeline chart.</summary>
        public const int WeekDays = 7;

        /// <summary>The most observations one card carries.</summary>
        public const int MaxObservations = 3;

        /// <summary>The fewest figures a card must show before it carries observations: one or two figures need no comment.</summary>
        public const int MinFiguresForObservations = 3;
    }

    /// <summary>
    /// The words of the figure cards, by meaning. The wording is in <see cref="AIVisualTexts"/>, one English and one Spanish text per meaning (the Spanish is a first draft for a native speaker to review).
    /// </summary>
    public enum AIVisualText
    {
        /// <summary>The title of the card of the birthdays tools.</summary>
        BirthdaysTitle = 1,

        /// <summary>The figure: every birthday of the period.</summary>
        Birthdays = 2,

        /// <summary>The figure: the birthdays whose person is named in the answer.</summary>
        Named = 3,

        /// <summary>The figure: the birthdays that are only counted (under 18 or an implausible date of birth).</summary>
        NotNamed = 4,

        /// <summary>The title of the card of the upcoming events tool.</summary>
        EventsTitle = 5,

        /// <summary>The figure: the events of the period.</summary>
        Events = 6,

        /// <summary>The word between the first and the last day of a period.</summary>
        PeriodTo = 7,

        /// <summary>The subject of a timeline chart of birthdays when only the named ones are counted.</summary>
        NamedBirthdays = 8,

        /// <summary>The end of the title of a timeline chart that counts per day.</summary>
        ByDay = 9,

        /// <summary>The end of the title of a timeline chart that counts per week, the label of a bar being the first day of its week.</summary>
        ByWeek = 10,

        /// <summary>The note added to an answer when the user asked for a chart and none could be drawn.</summary>
        NoChart = 11,

        /// <summary>An observation about the largest figure of a chart; {title}, {label} and {value} are filled in.</summary>
        ObservationLargestIn = 12,

        /// <summary>An observation about the largest figure of a card with no chart; {label} and {value} are filled in.</summary>
        ObservationLargest = 13,

        /// <summary>An observation that one figure has no records; {labels} is filled in.</summary>
        ObservationNoRecordsOne = 14,

        /// <summary>An observation that several figures have no records; {labels} is filled in.</summary>
        ObservationNoRecordsMany = 15,

        /// <summary>The word that joins the last two names of a list.</summary>
        And = 16
    }

    /// <summary>
    /// The English and Spanish wording of <see cref="AIVisualText"/>, and its lookup.
    /// </summary>
    public static class AIVisualTexts
    {
        /// <summary>
        /// Returns the text of one meaning in the language of the chat.
        /// </summary>
        /// <param name="text">The meaning.</param>
        /// <param name="language">The language: en or es (anything else is English).</param>
        /// <returns>The text.</returns>
        public static string Get(AIVisualText text, string language)
        {
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            return text switch
            {
                AIVisualText.BirthdaysTitle => spanish ? "Cumpleaños" : "Birthdays",
                AIVisualText.Birthdays => spanish ? "Cumpleaños" : "Birthdays",
                AIVisualText.Named => spanish ? "Con Nombre" : "Named",
                AIVisualText.NotNamed => spanish ? "Solo Contados" : "Counted Only",
                AIVisualText.EventsTitle => spanish ? "Próximos Eventos" : "Upcoming Events",
                AIVisualText.Events => spanish ? "Eventos" : "Events",
                AIVisualText.PeriodTo => spanish ? "al" : "to",
                AIVisualText.NamedBirthdays => spanish ? "Cumpleaños Con Nombre" : "Named Birthdays",
                AIVisualText.ByDay => spanish ? "Por Día" : "By Day",
                AIVisualText.ByWeek => spanish ? "Por Semana Desde" : "By Week Starting",
                AIVisualText.NoChart => spanish ? "No pude dibujar un gráfico para esta respuesta." : "I could not draw a chart for this answer.",
                AIVisualText.ObservationLargestIn => spanish ? "Mayor en {title}: {label} ({value})." : "Largest in {title}: {label} ({value}).",
                AIVisualText.ObservationLargest => spanish ? "Cifra mayor: {label} ({value})." : "Largest figure: {label} ({value}).",
                AIVisualText.ObservationNoRecordsOne => spanish ? "{labels} no tiene registros." : "{labels} has no records.",
                AIVisualText.ObservationNoRecordsMany => spanish ? "{labels} no tienen registros." : "{labels} have no records.",
                AIVisualText.And => spanish ? "y" : "and",
                _ => spanish ? "al" : "to"
            };
        }
    }
}
