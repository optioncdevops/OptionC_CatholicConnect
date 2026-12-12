namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// Business-logic implementation of IAIFaqScreeningService: the safety screen of a FAQ answer.
    /// Service Responsibility:
    /// - Runs the same pure engine the chat runs on a model answer (AIChatRuleEngine.ScreenReply: secrets, restricted data, another organization by id, a permanent deletion proposal, a claim to change
    ///   something, a right it cannot grant, a page that is not in the Published catalog, a link to a host that is not allowed), a personal data check (AIFaqMatcher.LooksPersonal) and the organization name
    ///   check (IAIFaqTenantNameService), and reports the first rule broken.
    /// - A FAQ answer is GLOBAL text, shown to every account, so the screen is the same for staff (save, activate, promote) and for the chat (serve): no organization name at all may be in it, not even the
    ///   name of the user's own diocese or parish (the model path, which answers one user, is the only place that lets a user's own organization be named). It reads the database only when a rule needs
    ///   it: the routes of the Published catalog when the answer names a path, and (through the in-memory list) the organization names. It does not catch: the caller decides what a failed screen means
    ///   (the staff page answers 500, the chat falls back to the model, which is failing closed).
    /// </summary>
    public class AIFaqScreeningService(IAIChatRepository chatRepository, IAIFaqTenantNameService tenantNames, IOptions<AIChatSetting> options): IAIFaqScreeningService
    {
        #region GET Methods

        /// <summary>
        /// Screens a FAQ answer text.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a FAQ answer that the chat could not give: when staff save, activate or promote an entry, and again at serve time, when the chat is about to give it.
        /// Request Flow: AIFaqService / AIQuestionService / AIFaqChatService -> AIFaqScreeningService.ScreenAnswerAsync() -> IAIFaqTenantNameService, AIChatRuleEngine.ScreenReply() and, when needed, IAIChatRepository.
        /// Validation Details: None; the caller passes a trimmed answer.
        /// Business Logic: 1) An answer that looks like it holds personal data is refused with the code PERSONAL_DATA. 2) An answer that holds the name of ANY organization (diocese, parish, congregation,
        /// province, seminary: normalized, whole words, from the in-memory list; the user's own included, because the answer is global text) is refused with TENANT_ISOLATION. 3) The routes of the Published
        /// catalog of the portal are read only when the answer holds a slash (a path), because a path that is not in the catalog breaks CATALOG_ONLY. 4) The engine screens the answer for an organization
        /// id (every id counts, none is the user's own), the other locked rules and the hosts of AIChat:AllowedReplyHosts. The serve-time check runs every time (the answer was checked when it was saved, and
        /// the list of organizations has changed since); it is cheap because the list is in memory.
        /// Repository Interaction: IAIFaqTenantNameService.ContainsTenantNameAsync() (one database read per cache period) and IAIChatRepository.GetPublishedRoutesAsync() (QueryText.AIChatPublishedRoutes).
        /// Response Details: The verdict; an exception (the list of names or the routes cannot be read) is not caught here: the caller fails closed.
        /// </remarks>
        /// <param name="request">The answer and the portal.</param>
        /// <returns>Allowed, or the first rule broken.</returns>
        public async Task<AIFaqScreenResult> ScreenAnswerAsync(AIFaqScreenRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (AIFaqMatcher.LooksPersonal(request.AnswerText))
            {
                return new AIFaqScreenResult { IsAllowed = false, RuleCode = AIFaqMatcher.PersonalDataCode };
            }

            if (await tenantNames.ContainsTenantNameAsync(request.AnswerText))
            {
                return new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.TenantIsolation };
            }

            var routes = request.AnswerText.Contains('/') ? await chatRepository.GetPublishedRoutesAsync(request.PortalCode) : new List<string>();
            var verdict = AIChatRuleEngine.ScreenReply(request.AnswerText, new AIChatRuleContext
            {
                OwnDioceseId = AIFaqLimits.NoTenantId,
                OwnParishId = AIFaqLimits.NoTenantId,
                PublishedRoutes = routes,
                AllowedUrlHosts = options.Value.AllowedReplyHosts
            });
            return new AIFaqScreenResult { IsAllowed = verdict.IsAllowed, RuleCode = verdict.IsAllowed ? null : verdict.Violations[0] };
        }

        #endregion GET Methods
    }
}
