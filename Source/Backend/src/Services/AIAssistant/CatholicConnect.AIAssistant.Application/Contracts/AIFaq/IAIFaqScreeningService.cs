namespace CatholicConnect.AIAssistant.Application.Contracts.AIFaq
{
    /// <summary>
    /// Screens the text of a FAQ answer with the pure checks of the rule engine of the chat (AIChatRuleEngine.ScreenReply) plus a personal data check. Used when staff save or activate an entry and when
    /// the chat is about to give the answer, so the two sides apply the same rules.
    /// </summary>
    public interface IAIFaqScreeningService
    {
        #region GET Methods

        /// <summary>
        /// Screens an answer text.
        /// </summary>
        /// <param name="request">The answer, the portal and, for an answer given to a user, the user's diocese and parish.</param>
        /// <returns>The verdict: allowed, or the rule that refused it.</returns>
        Task<AIFaqScreenResult> ScreenAnswerAsync(AIFaqScreenRequest request);

        #endregion GET Methods
    }
}
