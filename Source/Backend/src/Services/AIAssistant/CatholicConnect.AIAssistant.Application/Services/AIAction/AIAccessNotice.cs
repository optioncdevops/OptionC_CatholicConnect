namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The access notice of the portal chat: when a user asks to add or change something on a page where their role has no Read/Write right, the chat answers with a fixed text that names the page and says whom to ask for
    /// access, with no model call and no model tokens. Pure functions (no database, no clock): the service reads the rights, this class reads the message and writes the text.
    /// </summary>
    public static class AIAccessNotice
    {
        /// <summary>The words (comparable form: lower case, accents removed, the n with tilde kept) that say the user wants to add or change something. A message with none of them is never judged, so "show the announcements" is not blocked.</summary>
        public static readonly IReadOnlySet<string> ChangeWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "add", "create", "post", "publish", "register", "edit", "update", "change", "modify", "delete", "remove",
            "agregar", "añadir", "crear", "publicar", "registrar", "editar", "actualizar", "cambiar", "modificar", "eliminar", "borrar"
        };

        /// <summary>The words (comparable form) that say the user wants to create something new: the only change words that open a form straight away (an edit needs the record to be found first).</summary>
        public static readonly IReadOnlySet<string> CreateWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "add", "create", "post", "publish", "register",
            "agregar", "añadir", "crear", "publicar", "registrar"
        };

        /// <summary>The first words (comparable form) of a question: "how do I add an announcement" is a how-to question for the FAQ or the model, never a request to open a form.</summary>
        public static readonly IReadOnlySet<string> QuestionWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "how", "what", "where", "why", "when", "which", "who", "whose", "is", "are", "does", "do",
            "como", "que", "donde", "por", "cuando", "cual", "cuales", "quien", "es", "son"
        };

        /// <summary>How many of the user's earlier messages are read, with the current one, to decide that a change is being asked for (a change is often built over two or three messages).</summary>
        public const int ChangeContextMessages = 2;

        /// <summary>
        /// Returns whether any of the texts holds a change word (add, create, update ...). Used to send the actions block to the model only while the user is asking for a change: it is the largest fixed part of the prompt.
        /// </summary>
        /// <param name="texts">The current message and the user's earlier messages.</param>
        /// <returns>True when a text holds a change word.</returns>
        public static bool AsksForChange(IEnumerable<string?> texts)
        {
            ArgumentNullException.ThrowIfNull(texts);
            return texts.Any(text => ConversionHelper.ToMatchingText(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(ChangeWords.Contains));
        }

        /// <summary>The most words a message may have to open a form with no model call: a longer message may carry values (a title, dates) that the model reads and the form is then opened for the rest.</summary>
        public const int FormRequestMaxWords = 8;

        /// <summary>
        /// Finds the action whose in-chat form a short message asks for: a request to create something (a create word and no other change word, not a question) that names exactly one catalog action with a form, for example
        /// "add a new announcement". A message that names an action with no form (people, an edit), two forms or nothing returns null and goes on to the model as before.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The action to open the form of; null when the message is not such a request.</returns>
        public static AIActionDefinition? FindFormAction(string? portal, string? message)
        {
            string[] list = ConversionHelper.ToMatchingText(message).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (list.Length == 0 || list.Length > FormRequestMaxWords || QuestionWords.Contains(list[0]))
            {
                return null;
            }

            var words = list.ToHashSet(StringComparer.Ordinal);
            string padded = $" {string.Join(' ', list)} ";
            if (!words.Overlaps(CreateWords) || words.Overlaps(ChangeWords.Except(CreateWords)))
            {
                return null;
            }

            var named = AIActionCatalog.ForPortal(portal).Where(action => action.Nouns.Any(noun => padded.Contains($" {noun} ", StringComparison.Ordinal))).ToList();
            var forms = named.Where(action => action.HasForm()).ToList();
            return forms.Count == 1 && named.All(action => action.HasForm() || action.Edit is not null) ? forms[0] : null;
        }

        /// <summary>
        /// Finds the actions a message asks for: the message holds a change word and a word the catalog uses for what the action changes. One action is returned per page (feature), so two kinds on one page are named once.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The matching actions, one per page; empty when the message asks for no change the catalog knows.</returns>
        public static IReadOnlyList<AIActionDefinition> FindRequestedActions(string? portal, string? message)
        {
            string[] list = ConversionHelper.ToMatchingText(message).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var words = list.ToHashSet(StringComparer.Ordinal);
            string padded = $" {string.Join(' ', list)} ";
            if (words.Count == 0 || !words.Overlaps(ChangeWords))
            {
                return [];
            }

            return [.. AIActionCatalog.ForPortal(portal).Where(action => action.Nouns.Any(noun => padded.Contains($" {noun} ", StringComparison.Ordinal))).DistinctBy(action => action.FeatureId)];
        }

        /// <summary>
        /// Finds the pages a message asks to change: the pages of the catalog actions the message asks for (see <see cref="FindRequestedActions"/>) and, only when it asks for none, the one page of
        /// <see cref="AIPageAccessCatalog"/> whose words the message holds. Several pages matching is an unclear request and judges none: "a news item for the parishes" is not read as a change on the Parish page. A word
        /// that is part of a longer matched phrase of another page ("parish" in "mission parish") does not count for its own page. A catalog action always wins over a listed page, so "an announcement for the parish" is
        /// judged on Announcements only.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The pages to judge, one per feature; empty when the message asks for no change on a page that is known.</returns>
        public static IReadOnlyList<AIAccessPage> FindRequestedPages(string? portal, string? message)
        {
            var actions = FindRequestedActions(portal, message);
            if (actions.Count > 0)
            {
                return [.. actions.Select(action => new AIAccessPage { Portal = action.Portal, FeatureId = action.FeatureId, PageTitle = action.PageTitle, Nouns = action.Nouns })];
            }

            string text = ConversionHelper.ToMatchingText(message);
            if (text.Length == 0 || !text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal).Overlaps(ChangeWords))
            {
                return [];
            }

            string padded = $" {text} ";
            var matches = AIPageAccessCatalog.ForPortal(portal).SelectMany(page => page.Nouns.Where(noun => padded.Contains($" {noun} ", StringComparison.Ordinal)).Select(noun => (Page: page, Noun: noun))).ToList();
            var kept = matches.Where(match => !matches.Any(other => other.Page.FeatureId != match.Page.FeatureId && other.Noun.Length > match.Noun.Length && $" {other.Noun} ".Contains($" {match.Noun} ", StringComparison.Ordinal))).Select(match => match.Page).DistinctBy(page => page.FeatureId).ToList();
            return kept.Count == 1 ? kept : [];
        }

        /// <summary>
        /// Builds the notice text for the pages the role may not change.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="language">The chat language: en or es (anything else is English).</param>
        /// <param name="denied">The actions whose page the role may not change; at least one.</param>
        /// <returns>The notice: the page names and the person to ask for access.</returns>
        public static string BuildText(string? portal, string language, IReadOnlyList<AIActionDefinition> denied)
        {
            ArgumentNullException.ThrowIfNull(denied);
            return BuildPagesText(portal, language, [.. denied.Select(action => new AIAccessPage { Portal = action.Portal, FeatureId = action.FeatureId, PageTitle = action.PageTitle, Nouns = action.Nouns })]);
        }

        /// <summary>
        /// Builds the notice text for the pages the role may not change.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="language">The chat language: en or es (anything else is English).</param>
        /// <param name="denied">The pages the role may not change; at least one.</param>
        /// <returns>The notice: the page names and the person to ask for access.</returns>
        public static string BuildPagesText(string? portal, string language, IReadOnlyList<AIAccessPage> denied)
        {
            ArgumentNullException.ThrowIfNull(denied);
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            bool parish = string.Equals(portal, AIChatLimits.ParishPortal, StringComparison.Ordinal);
            string who = parish ? (spanish ? AIActionTexts.ParishAdministratorEs : AIActionTexts.ParishAdministratorEn) : spanish ? AIActionTexts.DioceseAdministratorEs : AIActionTexts.DioceseAdministratorEn;
            string pages = string.Join(", ", denied.Select(page => $"\"{page.PageTitle}\"").Distinct(StringComparer.Ordinal));
            return AIActionTexts.Get(AIActionText.AccessDenied, language).Replace("{pages}", pages, StringComparison.Ordinal).Replace("{who}", who, StringComparison.Ordinal);
        }
    }
}
