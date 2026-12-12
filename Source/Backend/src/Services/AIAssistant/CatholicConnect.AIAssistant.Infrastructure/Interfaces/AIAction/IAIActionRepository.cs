namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIAction
{
    /// <summary>
    /// Data access of the proposed changes of the chat (AIAssistant.PendingAction, script 078) and of the write-right read.
    /// </summary>
    public interface IAIActionRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the features, among a comma list, on which the user's role holds the write right.
        /// </summary>
        /// <param name="input">The portal, the scope of the token and the feature list.</param>
        /// <returns>The feature ids; empty when none.</returns>
        Task<List<int>> GetActionWritableFeatureListAsync(AIActionRightsDTO input);

        /// <summary>
        /// Returns one proposal of an owner; a Pending proposal past its time is Expired first.
        /// </summary>
        /// <param name="input">The proposal and its owner.</param>
        /// <returns>The proposal, or null when it is not the owner's.</returns>
        Task<AIPendingActionResult?> GetPendingActionAsync(AIPendingActionKeyDTO input);

        /// <summary>
        /// Returns the latest proposals of a conversation of an owner, oldest first.
        /// </summary>
        /// <param name="input">The conversation and its owner.</param>
        /// <returns>The proposals; empty when none or when the conversation is not the owner's.</returns>
        Task<List<AIPendingActionResult>> GetPendingActionListAsync(AIPendingActionListDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new proposal (any other waiting proposal of the conversation expires).
        /// </summary>
        /// <param name="input">The frozen proposal.</param>
        /// <returns>The stored proposal, or null when the conversation is not the owner's.</returns>
        Task<AIPendingActionResult?> AddPendingActionAsync(AIPendingActionCreateDTO input);

        /// <summary>
        /// Claims a Pending proposal for execution in one conditional update (at most once).
        /// </summary>
        /// <param name="input">The proposal, its owner and the portal.</param>
        /// <returns>The proposal with Changed true for the single call that moved it; null when it is not the owner's.</returns>
        Task<AIPendingActionResult?> ClaimPendingActionAsync(AIPendingActionClaimDTO input);

        /// <summary>
        /// Records the outcome of an Executing proposal.
        /// </summary>
        /// <param name="input">The outcome.</param>
        /// <returns>The proposal with Changed true when it moved; null when it is not the owner's.</returns>
        Task<AIPendingActionResult?> CompletePendingActionAsync(AIPendingActionCompleteDTO input);

        /// <summary>
        /// Rejects a Pending proposal.
        /// </summary>
        /// <param name="input">The proposal and its owner.</param>
        /// <returns>The proposal with Changed true when it moved; null when it is not the owner's.</returns>
        Task<AIPendingActionResult?> RejectPendingActionAsync(AIPendingActionKeyDTO input);

        /// <summary>
        /// Closes every Pending proposal past its time (housekeeping).
        /// </summary>
        /// <returns>How many proposals were closed.</returns>
        Task<int> ExpirePendingActionsAsync();

        #endregion POST Methods
    }
}
