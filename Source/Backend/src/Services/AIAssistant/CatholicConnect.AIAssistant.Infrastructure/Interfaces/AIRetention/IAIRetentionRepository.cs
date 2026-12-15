namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIRetention
{
    /// <summary>
    /// Data access of the retention job: AIAssistant.usp_Retention_Manage through Dapper. It has no signed-in user: the job runs inside the service. It returns counts only.
    /// </summary>
    public interface IAIRetentionRepository
    {
        #region POST Methods

        /// <summary>
        /// Deletes the chat text older than the retention days, in batches (usp_Retention_Manage ActionId 1). Usage, ledger and audit rows are kept.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        Task<AIChatRetentionResult> PurgeAIChatTextAsync(AIRetentionBatchDTO input);

        /// <summary>
        /// Deletes the key event, account event and audit rows older than the history retention years, in batches (usp_Retention_Manage ActionId 2). Usage and ledger rows are never deleted.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        Task<AIHistoryRetentionResult> PurgeAIHistoryAsync(AIRetentionBatchDTO input);

        /// <summary>
        /// Clears the sample question, sample answer and keywords of the question statistics older than the chat text retention days, in batches (usp_Retention_Manage ActionId 4). The counts of the rows stay.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        Task<AIQuestionRetentionResult> PurgeAIQuestionSamplesAsync(AIRetentionBatchDTO input);

        /// <summary>
        /// Clears the answer and the phrases of the Draft FAQ entries that were made from a top question (promote) and never edited or activated since, older than the chat text retention days, in batches
        /// (usp_Retention_Manage ActionId 5). The entry shell stays; a Draft with no answer cannot be activated.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        Task<AIPromotedDraftRetentionResult> PurgeAIPromotedDraftsAsync(AIRetentionBatchDTO input);

        /// <summary>
        /// Deletes the question statistic rows that were asked once, hold no sample, were not promoted or dismissed and are older than the singleton purge days, in batches (usp_Retention_Manage ActionId 6).
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        Task<AIQuestionSingletonRetentionResult> PurgeAIQuestionSingletonsAsync(AIRetentionBatchDTO input);

        /// <summary>
        /// Deletes the security events older than the security event retention days, in batches (usp_Retention_Manage ActionId 7).
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        Task<AISecurityEventRetentionResult> PurgeAISecurityEventsAsync(AIRetentionBatchDTO input);

        #endregion POST Methods
    }
}
