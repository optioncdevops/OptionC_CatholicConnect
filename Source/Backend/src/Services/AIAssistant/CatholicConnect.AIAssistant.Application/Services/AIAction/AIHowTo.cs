namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The how-to answer of the portal chat: a question such as "How do I add a vicariate?" is answered with the fixed steps (the menu path, the button, the required fields, Save) and, when the role may use the in-chat form,
    /// a choice that opens that form here, with no model call and no model tokens. This class reads the message (is it a how-to question, which one catalog action and what it asks), writes the steps and builds the choice; the
    /// service reads the rights and the pages. It never grants anything: the role's Read/Write right on the page is read fresh by <see cref="IAIActionService.GetHowToOfferAsync"/> before the steps are given, and a question
    /// that cannot be resolved to exactly one action, one list page and one button is left to the model as before. Pure functions (no database, no clock, no state).
    /// </summary>
    public static class AIHowTo
    {
        /// <summary>The most words a how-to question may have: a longer message may carry values the model reads.</summary>
        public const int MaxWords = 16;

        /// <summary>The most term sets tried to find the list page of an action in the page catalog (the page title, then the nouns).</summary>
        public const int MaxPageAttempts = 4;

        /// <summary>The first words (comparable form) of a how-to question: how and where, in English and Spanish.</summary>
        public static readonly IReadOnlySet<string> Starters = new HashSet<string>(StringComparer.Ordinal) { "how", "where", "como", "donde" };

        /// <summary>The words (comparable form) that ask to add something, in English and Spanish, the conjugated forms people type included.</summary>
        public static readonly IReadOnlySet<string> AddVerbs = new HashSet<string>(StringComparer.Ordinal)
        {
            "add", "create", "register", "post", "publish",
            "agregar", "agrego", "añadir", "añado", "anadir", "anado", "crear", "creo", "registrar", "publicar"
        };

        /// <summary>The words (comparable form) that ask to change something that exists.</summary>
        public static readonly IReadOnlySet<string> EditVerbs = new HashSet<string>(StringComparer.Ordinal)
        {
            "edit", "change", "update", "modify",
            "editar", "edito", "cambiar", "cambio", "actualizar", "actualizo", "modificar", "modifico"
        };

        /// <summary>The words (comparable form) that ask to remove or switch off something: such a question is never answered with steps (the model and the rules of the chat answer it).</summary>
        public static readonly IReadOnlySet<string> RefusedWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "delete", "remove", "erase", "deactivate",
            "eliminar", "elimino", "borrar", "borro", "quitar", "quito", "desactivar", "desactivo"
        };

        /// <summary>The words (comparable form) of a question that is about people, accounts or rights rather than about a record of a page: the steps of a page would mislead, so the model answers.</summary>
        public static readonly IReadOnlySet<string> OtherSubjects = new HashSet<string>(StringComparer.Ordinal)
        {
            "member", "members", "miembro", "miembros", "person", "people", "persona", "personas", "user", "users", "usuario", "usuarios", "role", "roles", "rol", "permission", "permissions", "permiso", "permisos"
        };

        /// <summary>
        /// Tells what a message asks, when it is a how-to question: it starts with how, where, como or donde, is short, asks to add (or to change) something and neither asks to remove anything nor is about people or rights.
        /// A message with both an add word and a change word is unclear and is not read.
        /// </summary>
        /// <param name="message">The user's message; may be null or empty.</param>
        /// <returns>The kind of change the question asks about; null when the message is not such a question.</returns>
        public static AIHowToKind? GetKind(string? message)
        {
            string[] words = AIPageFinder.GetWords(message);
            if (words.Length < 3 || words.Length > MaxWords || !Starters.Contains(words[0]) || words.Any(word => RefusedWords.Contains(word) || OtherSubjects.Contains(word)))
            {
                return null;
            }

            bool add = words.Any(AddVerbs.Contains);
            bool edit = words.Any(EditVerbs.Contains);
            return add == edit ? null : add ? AIHowToKind.Add : AIHowToKind.Edit;
        }

        /// <summary>
        /// Finds the one catalog action a how-to question is about. The message must name, with a noun of the catalog, exactly one page (feature): a noun inside a longer noun of another page ("community" inside "base community") does
        /// not count, and two pages make an unclear question that is left to the model. For an add question the action is the create of the page; for a change question the action that changes an existing record. A page that has no
        /// action of the asked kind gives none.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The action and what is asked; null when the message is not a how-to question or names no single catalog action.</returns>
        public static AIHowToTarget? FindTarget(string? portal, string? message)
        {
            var kind = GetKind(message);
            if (kind is null)
            {
                return null;
            }

            string padded = $" {string.Join(' ', AIPageFinder.GetWords(message))} ";
            var named = AIActionCatalog.ForPortal(portal).Select(action => (Action: action, Nouns: action.Nouns.Where(noun => padded.Contains($" {noun} ", StringComparison.Ordinal)).ToList())).Where(item => item.Nouns.Count > 0).ToList();
            var features = named.Select(item => (item.Action.FeatureId, Longest: item.Nouns.MaxBy(noun => noun.Length)!)).DistinctBy(item => item.FeatureId).ToList();
            var kept = features.Where(item => !features.Any(other => other.FeatureId != item.FeatureId && other.Longest.Length > item.Longest.Length && $" {other.Longest} ".Contains($" {item.Longest} ", StringComparison.Ordinal))).ToList();
            if (kept.Count != 1)
            {
                return null;
            }

            var candidates = named.Where(item => item.Action.FeatureId == kept[0].FeatureId).ToList();
            var chosen = kind == AIHowToKind.Add ? candidates.FirstOrDefault(item => item.Action.Edit is null && item.Action.Method == AIPortalApiMethod.Post) : candidates.FirstOrDefault(item => item.Action.Edit is not null);
            return chosen.Action is null ? null : new AIHowToTarget { Action = chosen.Action, Kind = kind.Value, MatchedNouns = chosen.Nouns };
        }

        /// <summary>
        /// Lists the term sets the page finder is asked, in turn, to find the list page of an action in the Published page catalog: the words of the action's page title first, then the words of each of its nouns, each set once,
        /// at most <see cref="MaxPageAttempts"/> (the portal's own page may carry a name other than the action's, for example "Deanery" for the Vicariate page).
        /// </summary>
        /// <param name="action">The action the steps are for.</param>
        /// <returns>The term sets, best first; empty when the action names nothing a page can be found by.</returns>
        public static IReadOnlyList<IReadOnlyList<string>> BuildPageTermSets(AIActionDefinition action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return [.. new[] { action.PageTitle }.Concat(action.Nouns)
                .Select(AIPageFinder.ExtractTerms)
                .Where(terms => terms.Count > 0)
                .DistinctBy(terms => string.Join(' ', terms), StringComparer.Ordinal)
                .Take(MaxPageAttempts)];
        }

        /// <summary>
        /// Builds the answer to a how-to question from the card of the list page. For an add question the card (read with the add buttons) must show the button that adds this kind of record, which names step 2; a card without
        /// it, or with no page, gives no answer (the question then goes on to the model). The steps name the menu path from the card (the menu group to the page, after "Main Menu"), the button, the required fields of the action
        /// (not the ones the server fills in) and Save; a change question gets the steps of the row menu. When the form is available and the action has one, the answer also carries one choice whose text opens the in-chat form with
        /// no model call (it starts with "Fill The Form Here" and asks to add the record, and is checked against <see cref="AIAccessNotice.FindFormAction"/>).
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="target">The action and what is asked, from <see cref="FindTarget"/>.</param>
        /// <param name="formAvailable">True when the in-chat form may be offered (the actions are on, the role may change the page); false offers none.</param>
        /// <param name="card">The card of the list page of the action (for an add question, read with the add buttons).</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>The answer; null when the page or the button cannot be named.</returns>
        public static AIHowToReply? BuildReply(string? portal, AIHowToTarget target, bool formAvailable, AINavigationCardResult? card, string language)
        {
            ArgumentNullException.ThrowIfNull(target);
            var page = card?.Pages.FirstOrDefault();
            if (page is null || page.Path.Count == 0)
            {
                return null;
            }

            var action = target.Action;
            string path = string.Join(AIHowToTexts.PathSeparator, new[] { AIHowToTexts.Get(AIHowToText.MainMenu, language) }.Concat(page.Path));
            string text;
            if (target.Kind == AIHowToKind.Edit)
            {
                text = AIHowToTexts.Get(AIHowToText.EditSteps, language).Replace("{title}", action.Title, StringComparison.Ordinal).Replace("{path}", path, StringComparison.Ordinal);
            }
            else
            {
                var nounWords = action.Nouns.SelectMany(AIPageFinder.GetWords).Distinct(StringComparer.Ordinal).ToList();
                var button = page.Links.FirstOrDefault(link => AIPageFinder.GetWords(link.Label).Any(word => nounWords.Any(noun => AIPageFinder.IsSameWord(word, noun)))) ?? (page.Links.Count == 1 ? page.Links[0] : null);
                if (button is null)
                {
                    return null;
                }

                var required = action.Fields.Where(field => field.Required && !field.Derived && !field.NotSent).Select(field => $"**{field.Label}**").ToList();
                string fields = required.Count == 0 ? AIHowToTexts.Get(AIHowToText.NoRequiredFields, language) : AIHowToTexts.Get(AIHowToText.RequiredFields, language).Replace("{fields}", string.Join(", ", required), StringComparison.Ordinal);
                text = AIHowToTexts.Get(AIHowToText.AddSteps, language).Replace("{title}", action.Title, StringComparison.Ordinal).Replace("{path}", path, StringComparison.Ordinal).Replace("{button}", button.Label, StringComparison.Ordinal).Replace("{fields}", fields, StringComparison.Ordinal);
            }

            // The list page only, never the add page: the card is rebuilt with no button
            var navigation = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = page.Title, Path = [.. page.Path], Route = page.Route }] };
            AIChoiceSetResult? choices = null;
            if (formAvailable && target.Kind == AIHowToKind.Add && action.HasForm())
            {
                string lead = AIHowToTexts.Get(AIHowToText.FillHere, language);
                string addWord = AIHowToTexts.Get(AIHowToText.AddWord, language);
                string? chip = target.MatchedNouns.Concat(action.Nouns).Distinct(StringComparer.Ordinal).Select(noun => $"{lead}: {addWord} {noun}").FirstOrDefault(candidate => AIAccessNotice.FindFormAction(portal, candidate)?.Code == action.Code);
                if (chip is not null)
                {
                    text = $"{text}\n\n{AIHowToTexts.Get(AIHowToText.FormOffer, language)}";
                    choices = new AIChoiceSetResult
                    {
                        Question = AIHowToTexts.Get(AIHowToText.FormQuestion, language),
                        Options = [new AIChoiceOptionResult { Label = chip, Description = AIHowToTexts.Get(AIHowToText.FormHint, language), Recommended = true }]
                    };
                }
            }

            return new AIHowToReply { Text = text, Choices = choices, Navigation = navigation };
        }
    }
}
