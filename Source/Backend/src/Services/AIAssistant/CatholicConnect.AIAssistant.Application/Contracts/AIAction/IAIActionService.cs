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
    /// What the chat may answer to a how-to question: the action it is about (the role may change its page) and whether the in-chat form may also be offered.
    /// </summary>
    public sealed class AIHowToOffer
    {
        /// <summary>Gets the action the question is about and what it asks.</summary>
        public required AIHowToTarget Target { get; init; }

        /// <summary>Gets a value indicating whether the in-chat form may be offered: AIChat:ActionsEnabled is on and the portal API address is configured.</summary>
        public bool FormAvailable { get; init; }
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
        /// Returns the access notice when the message asks to add or change something on a page where the signed-in user's role has no Read/Write right; null otherwise. It needs neither the setting ActionsEnabled nor the portal API address.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>The notice text; null when the message asks for no known change, the role may make it, the token is incomplete or the rights read fails (the chat then goes on as before and the portal API stays the final authority).</returns>
        Task<string?> GetAccessNoticeAsync(string portal, string message, string language);

        /// <summary>
        /// Returns the in-chat form a short "add a new ..." message asks for, when the signed-in user's role may use it; null otherwise. It needs the setting ActionsEnabled and the portal API address, as the Forms menu does.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The form; null when the message asks for no form, the actions are off, the token is incomplete, the role has no Read/Write right or the rights read fails (the chat then goes on to the model as before).</returns>
        Task<AIActionFormResult?> GetFormOpenAsync(string portal, string message);

        /// <summary>
        /// Returns the action a "how do I add or change ..." question is about, when the signed-in user's role may change its page; null otherwise. It needs neither the setting ActionsEnabled nor the portal API address for the steps
        /// (they are read only); the offer says whether the in-chat form may also be offered.
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The offer; null when the message is not a how-to question that names exactly one catalog action, the role has no Read/Write right on its page, the token is incomplete or the rights read fails (the chat then goes on to the model as before).</returns>
        Task<AIHowToOffer?> GetHowToOfferAsync(string portal, string message);

        /// <summary>
        /// Returns the approval cards of a conversation of the signed-in user, oldest first.
        /// </summary>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="accountId">The account the conversation belongs to.</param>
        /// <returns>The cards; empty when none or when the read fails (the chat never fails because of the cards).</returns>
        Task<List<AIActionCardResult>> GetCardsAsync(long conversationId, int accountId);

        /// <summary>
        /// Returns the in-chat forms the signed-in user's role may fill in, and the ones it may not.
        /// </summary>
        /// <returns>ResultArgs containing an AIActionFormListResult; empty lists when the actions are off or no action has a form.</returns>
        Task<ResultArgs> GetAIChatActionFormListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Checks the values of an in-chat form and stores them as a Pending approval card of the signed-in user.
        /// </summary>
        /// <param name="input">The conversation (or none), the action code and the values.</param>
        /// <returns>ResultArgs containing an AIActionPrepareResult: the card, or the values that cannot be used.</returns>
        Task<ResultArgs> PrepareAIChatActionAsync(AIChatActionPrepareDTO input);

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
