namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIRetention
{
    /// <summary>
    /// Dapper implementation of IAIRetentionRepository: AIAssistant.usp_Retention_Manage ActionId 1 (chat text) and 2 (history rows). The procedure reads the retention settings, clamps the
    /// batch parameters and returns counts only.
    /// </summary>
    public class AIRetentionRepository(IDapperHandler dapperHandler): IAIRetentionRepository
    {
        #region POST Methods

        /// <summary>
        /// Deletes the chat text older than the retention days by AIAssistant.usp_Retention_Manage ActionId 1.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        public async Task<AIChatRetentionResult> PurgeAIChatTextAsync(AIRetentionBatchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AIRetention.BatchSize, input.BatchSize, DbType.Int32);
            parameters.Add(Params.AIRetention.MaxBatches, input.MaxBatches, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AIChatRetentionResult>(StoredProcedure.RetentionManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        /// <summary>
        /// Deletes the key event, account event and audit rows older than the history retention years by AIAssistant.usp_Retention_Manage ActionId 2.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        public async Task<AIHistoryRetentionResult> PurgeAIHistoryAsync(AIRetentionBatchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.AIRetention.BatchSize, input.BatchSize, DbType.Int32);
            parameters.Add(Params.AIRetention.MaxBatches, input.MaxBatches, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AIHistoryRetentionResult>(StoredProcedure.RetentionManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        /// <summary>
        /// Clears the sample question, sample answer and keywords of the question statistics older than the chat text retention days by AIAssistant.usp_Retention_Manage ActionId 4. The counts of the rows stay.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        public async Task<AIQuestionRetentionResult> PurgeAIQuestionSamplesAsync(AIRetentionBatchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.AIRetention.BatchSize, input.BatchSize, DbType.Int32);
            parameters.Add(Params.AIRetention.MaxBatches, input.MaxBatches, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AIQuestionRetentionResult>(StoredProcedure.RetentionManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        /// <summary>
        /// Clears the answer and the phrases of the unedited Draft FAQ entries made from a top question, older than the chat text retention days, by AIAssistant.usp_Retention_Manage ActionId 5. The entry shell stays.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        public async Task<AIPromotedDraftRetentionResult> PurgeAIPromotedDraftsAsync(AIRetentionBatchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.AIRetention.BatchSize, input.BatchSize, DbType.Int32);
            parameters.Add(Params.AIRetention.MaxBatches, input.MaxBatches, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AIPromotedDraftRetentionResult>(StoredProcedure.RetentionManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        /// <summary>
        /// Deletes the question statistic rows asked once, with no sample, not promoted and not dismissed, older than the singleton purge days, by AIAssistant.usp_Retention_Manage ActionId 6.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        public async Task<AIQuestionSingletonRetentionResult> PurgeAIQuestionSingletonsAsync(AIRetentionBatchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.AIRetention.BatchSize, input.BatchSize, DbType.Int32);
            parameters.Add(Params.AIRetention.MaxBatches, input.MaxBatches, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AIQuestionSingletonRetentionResult>(StoredProcedure.RetentionManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        /// <summary>
        /// Deletes the security events older than the security event retention days by AIAssistant.usp_Retention_Manage ActionId 7.
        /// </summary>
        /// <param name="input">The batch size and the most batches of the step.</param>
        /// <returns>The counts of the step.</returns>
        public async Task<AISecurityEventRetentionResult> PurgeAISecurityEventsAsync(AIRetentionBatchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.AIRetention.BatchSize, input.BatchSize, DbType.Int32);
            parameters.Add(Params.AIRetention.MaxBatches, input.MaxBatches, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AISecurityEventRetentionResult>(StoredProcedure.RetentionManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        #endregion POST Methods
    }
}
