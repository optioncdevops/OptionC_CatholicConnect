namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// What a follow-up suggestion needs to be chosen: the portal, the language, what ran, which tools the role may read and the question just asked.
    /// </summary>
    public sealed class AIFollowUpRequest
    {
        /// <summary>Gets the portal from the token: diocese or parish.</summary>
        public required string Portal { get; init; }

        /// <summary>Gets the language of the chat: en or es.</summary>
        public required string Language { get; init; }

        /// <summary>Gets what ran for the answer, in order: the codes of the data tools that succeeded, or <see cref="AIFollowUpCatalog.HowToTrigger"/> or <see cref="AIFollowUpCatalog.PageFinderTrigger"/>.</summary>
        public required IReadOnlyList<string> Ran { get; init; }

        /// <summary>Gets the codes of the data tools the signed-in role may read (the offered tools of the message): a suggestion for any other tool is never made.</summary>
        public required IReadOnlyCollection<string> OfferedTools { get; init; }

        /// <summary>Gets the question the user just asked; a suggestion that says the same is never made.</summary>
        public string? Question { get; init; }
    }

    /// <summary>
    /// What the follow-up suggestions of an ordinary answer (no data tool ran) need: the language, the names of the pages of the navigation card, the question just asked and whether it is the first message of the chat.
    /// </summary>
    public sealed class AIPageFollowUpRequest
    {
        /// <summary>Gets the language of the chat: en or es.</summary>
        public required string Language { get; init; }

        /// <summary>Gets the names of the pages the answer's navigation card shows, in order; empty when the answer has no card.</summary>
        public required IReadOnlyList<string> PageTitles { get; init; }

        /// <summary>Gets the question the user just asked; a suggestion that says the same is never made.</summary>
        public string? Question { get; init; }

        /// <summary>Gets a value indicating whether the question is the first message of its conversation (the overview is suggested then).</summary>
        public bool IsFirstTurn { get; init; }
    }

    /// <summary>
    /// The closed list of the follow-up questions the chat suggests under an answer, chosen by the server from what ran (the data tool codes of the portal, a how-to answer or the page finder), never by the model. A suggestion
    /// is made only when the role may read the tool that answers it, it is not the question just asked and its own tool did not just run; at most <see cref="MaxFollowUps"/> are returned, in the language of the chat.
    /// A how-to answer and a page-finder answer suggest nothing. Choosing a suggestion sends its text as the next message, with every check of one. Pure functions, no state.
    /// </summary>
    public static class AIFollowUpCatalog
    {
        /// <summary>The most follow-ups one answer carries.</summary>
        public const int MaxFollowUps = 3;

        /// <summary>The trigger of a how-to answer (the steps to add or change something): no follow-up is suggested.</summary>
        public const string HowToTrigger = "HowTo";

        /// <summary>The trigger of a page-finder answer (the card of a page): no follow-up is suggested.</summary>
        public const string PageFinderTrigger = "PageFinder";

        /// <summary>The most characters of a page name used inside a suggested question (a longer name is not suggested).</summary>
        public const int MaxTitleCharacters = 60;

        private const string Events = "GetUpcomingEvents";

        private const string Announcements = "GetRecentAnnouncements";

        /// <summary>The question that asks for what a tool gives, by portal and tool code: English first, then Spanish.</summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, (string English, string Spanish)>> Questions = new Dictionary<string, IReadOnlyDictionary<string, (string English, string Spanish)>>(StringComparer.Ordinal)
        {
            [AIChatLimits.DiocesePortal] = new Dictionary<string, (string English, string Spanish)>(StringComparer.Ordinal)
            {
                [Events] = ("Show the upcoming events", "Muestra los próximos eventos"),
                [Announcements] = ("Show the recent announcements", "Muestra los anuncios recientes"),
                ["GetBirthdays"] = ("Show the birthdays this month", "Muestra los cumpleaños de este mes"),
                ["GetDioceseOverview"] = ("Show the diocese overview", "Muestra el resumen de la diócesis"),
                ["GetBishopMessage"] = ("Show the message of the bishop", "Muestra el mensaje del obispo")
            },
            [AIChatLimits.ParishPortal] = new Dictionary<string, (string English, string Spanish)>(StringComparer.Ordinal)
            {
                [Events] = ("Show the upcoming events", "Muestra los próximos eventos"),
                [Announcements] = ("Show the recent announcements", "Muestra los anuncios recientes"),
                ["GetMemberBirthdays"] = ("Show the birthdays this month", "Muestra los cumpleaños de este mes"),
                ["GetParishOverview"] = ("Show the parish overview", "Muestra el resumen de la parroquia"),
                ["GetMassSchedule"] = ("Show the Mass schedule", "Muestra el horario de misas"),
                ["GetPastorMessage"] = ("Show the message of the pastor", "Muestra el mensaje del párroco"),
                ["GetFamilyStatistics"] = ("Show the family statistics", "Muestra las estadísticas de familias"),
                ["GetMemberStatistics"] = ("Show the member statistics", "Muestra las estadísticas de miembros")
            }
        };

        /// <summary>What to suggest after each tool, by portal and tool code: the tool codes whose question is suggested, best first.</summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string[]>> After = new Dictionary<string, IReadOnlyDictionary<string, string[]>>(StringComparer.Ordinal)
        {
            [AIChatLimits.DiocesePortal] = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["GetDioceseOverview"] = [Events, Announcements, "GetBirthdays"],
                [Announcements] = [Events, "GetDioceseOverview", "GetBirthdays"],
                [Events] = [Announcements, "GetDioceseOverview", "GetBirthdays"],
                ["GetBirthdays"] = [Events, Announcements, "GetDioceseOverview"],
                ["FindParish"] = ["GetDioceseOverview", Events, Announcements],
                ["GetBishopMessage"] = [Announcements, Events, "GetDioceseOverview"],
                [HowToTrigger] = [],
                [PageFinderTrigger] = []
            },
            [AIChatLimits.ParishPortal] = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["GetParishOverview"] = ["GetFamilyStatistics", "GetMemberStatistics", Events],
                ["GetFamilyStatistics"] = ["GetMemberStatistics", "GetParishOverview", Events],
                ["GetMemberStatistics"] = ["GetFamilyStatistics", "GetMemberBirthdays", "GetParishOverview"],
                [Announcements] = [Events, "GetMassSchedule", "GetParishOverview"],
                [Events] = [Announcements, "GetMassSchedule", "GetParishOverview"],
                ["GetMemberBirthdays"] = [Events, Announcements, "GetParishOverview"],
                ["GetMassSchedule"] = [Events, Announcements, "GetParishOverview"],
                ["GetStaffList"] = ["GetParishOverview", Events, Announcements],
                ["GetPastorMessage"] = [Announcements, Events, "GetMassSchedule"],
                [HowToTrigger] = [],
                [PageFinderTrigger] = []
            }
        };

        /// <summary>
        /// Chooses the follow-up questions of an ordinary answer (no data tool ran): what the user can do on the page the answer named, the same for a second page, and the overview of the system on the first message. Only the
        /// questions the portal answers with no new rule: a page question goes to the model with the page help, the overview question to the overview block. A name that is too long is not used. Pure function.
        /// </summary>
        /// <param name="request">The language, the page names of the card, the question just asked and whether it is the first message.</param>
        /// <returns>At most <see cref="MaxFollowUps"/> questions, best first, in the language of the chat.</returns>
        public static IReadOnlyList<string> GetForPages(AIPageFollowUpRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            bool spanish = AIChatMessages.Spanish.Equals(request.Language, StringComparison.OrdinalIgnoreCase);
            var suggestions = new List<string>();
            foreach (string title in request.PageTitles.Where(name => !string.IsNullOrWhiteSpace(name) && name.Length <= MaxTitleCharacters).Take(2))
            {
                suggestions.Add(spanish ? $"¿Qué puedo hacer en la página {title.Trim()}?" : $"What can I do on the {title.Trim()} page?");
            }

            if (request.PageTitles.Count == 0)
            {
                suggestions.Add(spanish ? "¿Qué puedo hacer en esta página?" : "What can I do on this page?");
            }

            if (request.IsFirstTurn)
            {
                suggestions.Add(spanish ? "Dame un resumen del sistema" : "Give me an overview of the system");
            }

            string asked = ConversionHelper.ToMatchingText(request.Question);
            return [.. suggestions.Where(text => ConversionHelper.ToMatchingText(text) != asked).Distinct(StringComparer.Ordinal).Take(MaxFollowUps)];
        }

        /// <summary>
        /// Chooses the follow-up questions of an answer.
        /// </summary>
        /// <param name="request">The portal, the language, what ran, the tools the role may read and the question just asked.</param>
        /// <returns>At most <see cref="MaxFollowUps"/> questions, best first, in the language of the chat; empty when nothing fits.</returns>
        public static IReadOnlyList<string> Get(AIFollowUpRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!After.TryGetValue(request.Portal, out var after) || !Questions.TryGetValue(request.Portal, out var questions))
            {
                return [];
            }

            bool spanish = AIChatMessages.Spanish.Equals(request.Language, StringComparison.OrdinalIgnoreCase);
            string asked = ConversionHelper.ToMatchingText(request.Question);
            return [.. request.Ran
                .SelectMany(code => after.TryGetValue(code, out string[]? next) ? next : [])
                .Distinct(StringComparer.Ordinal)
                .Where(code => !request.Ran.Contains(code, StringComparer.Ordinal) && request.OfferedTools.Contains(code) && questions.ContainsKey(code))
                .Select(code => spanish ? questions[code].Spanish : questions[code].English)
                .Where(text => ConversionHelper.ToMatchingText(text) != asked)
                .Take(MaxFollowUps)];
        }
    }
}
