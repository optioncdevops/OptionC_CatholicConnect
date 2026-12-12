namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIAssistant
{
    /// <summary>
    /// Repository interface of the portal side of the assistant (the Diocese and Parish users).
    /// Repository Responsibility:
    /// - Declares the SQL Server calls used by AIAssistantService.
    /// </summary>
    public interface IAIAssistantRepository
    {
        #region GET Methods

        /// <summary>
        /// Asks the database whether a portal user may use the assistant now.
        /// </summary>
        /// <param name="access">The diocese, parish and user of the signed-in portal user.</param>
        /// <returns>The reason code and the account texts, or null when the procedure returned no row.</returns>
        Task<AIAssistantResult?> ResolveAccessAsync(AIAssistantDTO access);

        #endregion GET Methods
    }
}
