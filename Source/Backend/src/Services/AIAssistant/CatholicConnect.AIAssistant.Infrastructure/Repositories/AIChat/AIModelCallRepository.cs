namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIChat
{
    /// <summary>
    /// Dapper implementation of IAIModelCallRepository. Calls AIAssistant.usp_Access_ResolveAccount, usp_ApiCredential_Manage (ActionIds 4 and 2), usp_Usage_Manage (ActionId 1) and
    /// QueryText.AIKeyTestModel. No try/catch, no logging, no SQL text, procedure name or parameter name written here.
    /// </summary>
    public class AIModelCallRepository(IDapperHandler dapperHandler): IAIModelCallRepository
    {
        #region GET Methods

        /// <summary>
        /// Resolves the access chain of one AI account with no user check by AIAssistant.usp_Access_ResolveAccount.
        /// </summary>
        /// <param name="accountId">The AI account.</param>
        /// <returns>The first row, or null when there is none.</returns>
        public async Task<AIChatAccessResult?> ResolveAccountAccessAsync(int accountId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            var resolved = await dapperHandler.QueryFirstOrDefaultAsync<AIChatAccessResult>(StoredProcedure.AccessResolveAccount, parameters, CommandType.StoredProcedure);
            return resolved;
        }

        /// <summary>
        /// Reads one key for use by the service, including its cipher text, by AIAssistant.usp_ApiCredential_Manage ActionId 4 (the only read that returns the cipher text).
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <returns>The key, or null when there is none.</returns>
        public async Task<AIChatKeyUseResult?> GetKeyForUseAsync(int keyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, keyId, DbType.Int32);
            var key = await dapperHandler.QueryFirstOrDefaultAsync<AIChatKeyUseResult>(StoredProcedure.ApiCredentialManage, parameters, CommandType.StoredProcedure);
            return key;
        }

        /// <summary>
        /// Finds the model a connection test of a key uses (QueryText.AIKeyTestModel).
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <param name="providerId">The provider of the key.</param>
        /// <returns>The model, or null when the provider has no usable model.</returns>
        public async Task<AIKeyTestModelResult?> GetKeyTestModelAsync(int keyId, int providerId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Id, keyId, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, providerId, DbType.Int32);
            var model = await dapperHandler.QueryFirstOrDefaultAsync<AIKeyTestModelResult>(QueryText.AIKeyTestModel, parameters);
            return model;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records one model call and debits the budgets by AIAssistant.usp_Usage_Manage ActionId 1; the weights and the cost are computed in SQL, never taken from the caller.
        /// </summary>
        /// <param name="input">The call.</param>
        /// <returns>The first row (the usage row, the weighted tokens and the cost), or null.</returns>
        public async Task<AIChatUsageSavedResult?> RecordUsageAsync(AIChatUsageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.CredentialId, input.CredentialId, DbType.Int32);
            parameters.Add(Params.AIChat.KeySource, input.KeySource, DbType.Byte);
            parameters.Add(Params.Common.ProviderId, input.ProviderId, DbType.Int32);
            parameters.Add(Params.Common.ModelId, input.ModelId, DbType.Int32);
            parameters.Add(Params.AIChat.InputTokens, input.InputTokens, DbType.Int64);
            parameters.Add(Params.AIChat.OutputTokens, input.OutputTokens, DbType.Int64);
            parameters.Add(Params.AIChat.CacheReadTokens, input.CacheReadTokens, DbType.Int64);
            parameters.Add(Params.AIChat.CacheWriteTokens, input.CacheWriteTokens, DbType.Int64);
            parameters.Add(Params.Common.LatencyMs, input.LatencyMs, DbType.Int32);
            parameters.Add(Params.Common.Outcome, input.Outcome, DbType.Byte);
            parameters.Add(Params.AIChat.ErrorCode, input.ErrorCode, DbType.String, size: AIChatLimits.ErrorCodeMaxLength);
            var saved = await dapperHandler.QueryFirstOrDefaultAsync<AIChatUsageSavedResult>(StoredProcedure.UsageManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a key after a connection test or a provider refusal by AIAssistant.usp_ApiCredential_Manage ActionId 2 with IsTest = 1 (the validation time is stamped).
        /// </summary>
        /// <param name="input">The key, the status and the staff user, or null for the system.</param>
        /// <returns>The rows changed.</returns>
        public async Task<AIRowsAffectedResult> SetKeyTestStatusAsync(AIKeyTestStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AICustomerKey.Status, input.Status, DbType.Byte);
            parameters.Add(Params.AICustomerKey.IsTest, true, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, input.UpdatedBy, DbType.Int32);
            var changed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.ApiCredentialManage, parameters, CommandType.StoredProcedure);
            return changed;
        }

        #endregion PUT Methods
    }
}
