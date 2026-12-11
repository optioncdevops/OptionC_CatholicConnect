namespace CatholicConnect.AIAssistant.Application.Contracts.AIAction
{
    /// <summary>
    /// Service contract of the resolve step of a proposal: before an approval card is made, the people the model named for a members field (and, for a change of an existing record, the record itself) are looked up in the portal
    /// with the user's own token, so the card shows real people and the frozen payload holds the portal's own ids. The model never writes an id.
    /// </summary>
    public interface IAIActionResolver
    {
        #region POST Methods

        /// <summary>
        /// Resolves a validated request: finds each person and role in the portal (exactly one match, else the model is told what to ask the user), and for an add-members action reads the record and its current members and
        /// composes the full list.
        /// </summary>
        /// <param name="request">The validated request.</param>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The resolved request, or the problems the model must hear about, or a failure to read the portal.</returns>
        Task<AIActionResolveResult> ResolveAsync(AIActionRequest request, string portal);

        #endregion POST Methods
    }
}
