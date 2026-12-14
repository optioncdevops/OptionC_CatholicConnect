namespace CatholicConnect.AIAssistant.Application.Services.AIVisual
{
    /// <summary>
    /// One group of figures that share a scale and so can be drawn as one bar chart (people with people, groups with groups).
    /// </summary>
    public sealed class AIVisualGroup
    {
        /// <summary>Gets the title of the chart in English (Title Case).</summary>
        public required string English { get; init; }

        /// <summary>Gets the title of the chart in Spanish (Title Case).</summary>
        public required string Spanish { get; init; }

        /// <summary>Gets the figures of the group, by the label the tool gives them.</summary>
        public required IReadOnlyList<string> Figures { get; init; }
    }

    /// <summary>
    /// How the figures of one overview tool are shown: the title of the card, the headline figures and the groups drawn as charts.
    /// </summary>
    public sealed class AIVisualOverviewPlan
    {
        /// <summary>Gets the title of the card in English (Title Case).</summary>
        public required string English { get; init; }

        /// <summary>Gets the title of the card in Spanish (Title Case).</summary>
        public required string Spanish { get; init; }

        /// <summary>Gets where the figures come from, in English (Title Case), shown on the card as its source.</summary>
        public required string SourceEnglish { get; init; }

        /// <summary>Gets where the figures come from, in Spanish (Title Case).</summary>
        public required string SourceSpanish { get; init; }

        /// <summary>Gets the headline figures, in order, by the label the tool gives them; one the role may not read is simply not there.</summary>
        public required IReadOnlyList<string> Headline { get; init; }

        /// <summary>Gets the groups drawn as charts.</summary>
        public required IReadOnlyList<AIVisualGroup> Groups { get; init; }
    }

    /// <summary>
    /// The closed registry of what the portal chat draws as figure cards and charts: the labels of the figures of the two overview tools with their wording in both languages, and how each overview is shown. A figure whose label is
    /// not here is never drawn, so nothing the database returns as free text reaches a card.
    /// </summary>
    public static class AIVisualCatalog
    {
        /// <summary>The tool code of the Diocese overview.</summary>
        public const string DioceseOverviewTool = "GetDioceseOverview";

        /// <summary>The tool code of the Parish overview.</summary>
        public const string ParishOverviewTool = "GetParishOverview";

        /// <summary>The tool code of the birthdays of the Diocese portal.</summary>
        public const string DioceseBirthdaysTool = "GetBirthdays";

        /// <summary>The tool code of the birthdays of the Parish portal.</summary>
        public const string ParishBirthdaysTool = "GetMemberBirthdays";

        /// <summary>The tool code of the upcoming events of both portals.</summary>
        public const string UpcomingEventsTool = "GetUpcomingEvents";

        /// <summary>The figures of the overview tools: the label the procedure gives, then its Title Case wording in English and in Spanish.</summary>
        public static IReadOnlyDictionary<string, (string English, string Spanish)> Figures { get; } = new Dictionary<string, (string English, string Spanish)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Parishes"] = ("Parishes", "Parroquias"),
            ["Mission parishes"] = ("Mission Parishes", "Parroquias Misioneras"),
            ["Vicariates"] = ("Vicariates", "Vicariatos"),
            ["Pastors"] = ("Pastors", "Párrocos"),
            ["Staff"] = ("Staff", "Personal"),
            ["Religious men"] = ("Religious Men", "Religiosos"),
            ["Religious women"] = ("Religious Women", "Religiosas"),
            ["Seminarians"] = ("Seminarians", "Seminaristas"),
            ["Institutes"] = ("Institutes", "Institutos"),
            ["Ministry bodies"] = ("Ministry Bodies", "Organismos Ministeriales"),
            ["Programs"] = ("Programs", "Programas"),
            ["Families in the parishes"] = ("Families In The Parishes", "Familias En Las Parroquias"),
            ["Members in the parishes"] = ("Members In The Parishes", "Miembros En Las Parroquias"),
            ["Congregations present"] = ("Congregations Present", "Congregaciones Presentes"),
            ["Families"] = ("Families", "Familias"),
            ["Members"] = ("Members", "Miembros"),
            ["Councils"] = ("Councils", "Consejos"),
            ["Associations"] = ("Associations", "Asociaciones"),
            ["Communities"] = ("Communities", "Comunidades"),
            ["Institutions"] = ("Institutions", "Instituciones")
        };

        /// <summary>How the overview of the Diocese portal is shown.</summary>
        public static AIVisualOverviewPlan DioceseOverview { get; } = new()
        {
            English = "Diocese Overview",
            Spanish = "Resumen De La Diócesis",
            SourceEnglish = "Diocese Dashboard",
            SourceSpanish = "Tablero De La Diócesis",
            Headline = ["Parishes", "Pastors", "Families in the parishes", "Members in the parishes"],
            Groups =
            [
                new AIVisualGroup { English = "People", Spanish = "Personas", Figures = ["Pastors", "Staff", "Religious men", "Religious women", "Seminarians"] },
                new AIVisualGroup { English = "Organizations", Spanish = "Organizaciones", Figures = ["Parishes", "Mission parishes", "Vicariates", "Institutes", "Ministry bodies", "Programs"] }
            ]
        };

        /// <summary>How the overview of the Parish portal is shown.</summary>
        public static AIVisualOverviewPlan ParishOverview { get; } = new()
        {
            English = "Parish Overview",
            Spanish = "Resumen De La Parroquia",
            SourceEnglish = "Parish Dashboard",
            SourceSpanish = "Tablero De La Parroquia",
            Headline = ["Families", "Members", "Councils", "Associations"],
            Groups = [new AIVisualGroup { English = "Groups", Spanish = "Grupos", Figures = ["Councils", "Associations", "Communities", "Institutions"] }]
        };
    }
}
