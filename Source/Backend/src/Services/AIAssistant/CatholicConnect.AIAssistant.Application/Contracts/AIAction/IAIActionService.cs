namespace CatholicConnect.AIAssistant.Application.Contracts.AIAction
{
    /// <summary>
    /// What the chat offers a user to prepare: the actions their role may make, and the ones it may not (so the model can say so).
    /// </summary>
    public sealed class AIActionOffer
    {
        /// <summary>Gets or sets the actions the user's role may make; empty when none (then the chat is exactly as before).</summary>
        public IReadOnlyList<AIActionDefinition> Offered { get; set; } = [];

        /// <summary>Gets or sets the actions of the portal the user's role may not make.</summary>
        public IReadOnlyList<AIActionDefinition> NotAllowed { get; set; } = [];
    }

    /// <summary>
    /// Service contract of the proposed changes of the portal chat: which actions are offered, storing a proposal as an approval card, and the approve and reject decisions that send the change to the real portal API with the
    /// user's own token. The diocese, parish, user and role come only from UserContextData (the verified token).
    /// </summary>
    public interface IAIActionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the actions the signed-in user's role may make on the portal (and the ones it may not).
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The offer; empty when the setting is off, no portal API address is configured, the token is incomplete, the role may change nothing or the read fails.</returns>
        Task<AIActionOffer> GetOfferedActionsAsync(string portal);

        /// <summary>
        /// Returns the approval cards of a conversation of the signed-in user, oldest first.
        /// </summary>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="accountId">The account the conversation belongs to.</param>
        /// <returns>The cards; empty when none or when the read fails (the chat never fails because of the cards).</returns>
        Task<List<AIActionCardResult>> GetCardsAsync(long conversationId, int accountId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a validated proposal as a Pending approval card of the signed-in user.
        /// </summary>
        /// <param name="request">The account, conversation, message, portal and the validated request.</param>
        /// <returns>The card; null when it could not be stored (logged).</returns>
        Task<AIActionCardResult?> CreateProposalAsync(AIActionProposalRequest request);

        /// <summary>
        /// Approves a proposal: claims it once, then sends the frozen change to the real portal API with the user's own token and records the outcome.
        /// </summary>
        /// <param name="key">The proposal.</param>
        /// <returns>ResultArgs containing the card; the status and message are the portal API's.</returns>
        Task<ResultArgs> ApproveAIChatActionAsync(AIChatActionKeyDTO key);

        /// <summary>
        /// Rejects a proposal: nothing is sent.
        /// </summary>
        /// <param name="key">The proposal.</param>
        /// <returns>ResultArgs containing the card.</returns>
        Task<ResultArgs> RejectAIChatActionAsync(AIChatActionKeyDTO key);

        #endregion POST Methods
    }
}
