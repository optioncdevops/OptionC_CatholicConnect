namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AICustomer
{
    /// <summary>
    /// Dapper implementation of IAICustomerRepository: every call is AIAssistant.usp_TenantAccount_Manage with an ActionId from DefaultNumber. The creator and the
    /// updater are the signed-in user (UserContextData), never a value of the request.
    /// </summary>
    public class AICustomerRepository(IDapperHandler dapperHandler, UserContextData userContext): IAICustomerRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI Customers and the total count by AIAssistant.usp_TenantAccount_Manage ActionId 5 (page and count in one call).
        /// </summary>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AICustomerItemResult>> GetAICustomerListAsync(AICustomerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.AICustomer.TenantType, query.TenantType, DbType.Byte);
            parameters.Add(Params.AICustomer.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.AICustomer.IsEnabled, query.IsEnabled, DbType.Boolean);
            parameters.Add(Params.AICustomer.StatusFilter, query.Status, DbType.Byte);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.TenantAccountManage, parameters, async grid => new PagedResult<AICustomerItemResult>
            {
                Items = [.. await grid.ReadAsync<AICustomerItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 4 (account, latest consent, keys, budgets and the allowed-user count).
        /// </summary>
        /// <param name="key">The account identifier.</param>
        /// <returns>The customer, or null when the account does not exist.</returns>
        public async Task<AICustomerDetailResult?> GetAICustomerByIdAsync(AICustomerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.AICustomer.Id, key.Id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.TenantAccountManage, parameters, async grid =>
            {
                var account = await grid.ReadFirstOrDefaultAsync<AICustomerAccountResult>();
                var consent = await grid.ReadFirstOrDefaultAsync<AICustomerConsentResult>();
                var keys = await grid.ReadAsync<AICustomerKeyResult>();
                var budgets = await grid.ReadAsync<AICustomerBudgetResult>();
                int allowed = await grid.ReadSingleAsync<int>();
                return account is null ? null : new AICustomerDetailResult { Account = account, Consent = consent, Keys = [.. keys], Budgets = [.. budgets], AllowedUserCount = allowed };
            }, CommandType.StoredProcedure);
            return detail;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 1 (CreatedBy is the signed-in user; the history and audit rows are written by the procedure).
        /// </summary>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>The outcome: the new id, or a negative AICustomerOutcome (-1 diocese or parish missing, -2 invalid platform key, -3 already has an account).</returns>
        public async Task<AICustomerSaveResult> AddAICustomerAsync(AICustomerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AICustomer.TenantType, input.TenantType, DbType.Byte);
            parameters.Add(Params.AICustomer.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.AICustomer.IsEnabled, input.IsEnabled, DbType.Boolean);
            parameters.Add(Params.AICustomer.ApplyToChildParishes, input.ApplyToChildParishes, DbType.Boolean);
            parameters.Add(Params.AICustomer.DefaultLanguage, input.DefaultLanguage, DbType.String, size: AICustomerLimits.LanguageMaxLength);
            parameters.Add(Params.AICustomer.AssistantName, input.AssistantName, DbType.String, size: AICustomerLimits.AssistantNameMaxLength);
            parameters.Add(Params.AICustomer.Greeting, input.Greeting, DbType.String, size: AICustomerLimits.GreetingMaxLength);
            parameters.Add(Params.AICustomer.Tone, input.Tone, DbType.String, size: AICustomerLimits.ToneMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEn, input.SupportContactTextEn, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEs, input.SupportContactTextEs, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.KeyMode, input.KeyMode, DbType.Byte);
            parameters.Add(Params.AICustomer.PlatformCredentialId, input.PlatformCredentialId, DbType.Int32);
            parameters.Add(Params.AICustomer.FallbackToPlatform, input.FallbackToPlatform, DbType.Boolean);
            parameters.Add(Params.AICustomer.AllowAllUsers, input.AllowAllUsers, DbType.Boolean);
            parameters.Add(Params.AICustomer.DataPolicyVersion, input.DataPolicyVersion, DbType.String, size: AICustomerLimits.DataPolicyVersionMaxLength);
            parameters.Add(Params.AICustomer.ConsentProviderId, input.ConsentProviderId, DbType.Int32);
            parameters.Add(Params.AICustomer.AcceptedByName, input.AcceptedByName, DbType.String, size: AICustomerLimits.AcceptedByNameMaxLength);
            parameters.Add(Params.AICustomer.AcceptedOn, input.AcceptedOn, DbType.Date);
            parameters.Add(Params.AICustomer.ConsentReference, input.ConsentReference, DbType.String, size: AICustomerLimits.ConsentReferenceMaxLength);
            parameters.Add(Params.AICustomer.CreatedBy, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AICustomerSaveResult>(StoredProcedure.TenantAccountManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 2 (UpdatedBy is the signed-in user; who the customer is never changes).
        /// </summary>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>The outcome: how many rows changed (0 when the account does not exist).</returns>
        public async Task<AICustomerUpdateResult> UpdateAICustomerAsync(AICustomerUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.AICustomer.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AICustomer.IsEnabled, input.IsEnabled, DbType.Boolean);
            parameters.Add(Params.AICustomer.ApplyToChildParishes, input.ApplyToChildParishes, DbType.Boolean);
            parameters.Add(Params.AICustomer.DefaultLanguage, input.DefaultLanguage, DbType.String, size: AICustomerLimits.LanguageMaxLength);
            parameters.Add(Params.AICustomer.AssistantName, input.AssistantName, DbType.String, size: AICustomerLimits.AssistantNameMaxLength);
            parameters.Add(Params.AICustomer.Greeting, input.Greeting, DbType.String, size: AICustomerLimits.GreetingMaxLength);
            parameters.Add(Params.AICustomer.Tone, input.Tone, DbType.String, size: AICustomerLimits.ToneMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEn, input.SupportContactTextEn, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEs, input.SupportContactTextEs, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.KeyMode, input.KeyMode, DbType.Byte);
            parameters.Add(Params.AICustomer.PlatformCredentialId, input.PlatformCredentialId, DbType.Int32);
            parameters.Add(Params.AICustomer.FallbackToPlatform, input.FallbackToPlatform, DbType.Boolean);
            parameters.Add(Params.AICustomer.AllowAllUsers, input.AllowAllUsers, DbType.Boolean);
            parameters.Add(Params.AICustomer.DataPolicyVersion, input.DataPolicyVersion, DbType.String, size: AICustomerLimits.DataPolicyVersionMaxLength);
            parameters.Add(Params.AICustomer.ConsentProviderId, input.ConsentProviderId, DbType.Int32);
            parameters.Add(Params.AICustomer.AcceptedByName, input.AcceptedByName, DbType.String, size: AICustomerLimits.AcceptedByNameMaxLength);
            parameters.Add(Params.AICustomer.AcceptedOn, input.AcceptedOn, DbType.Date);
            parameters.Add(Params.AICustomer.ConsentReference, input.ConsentReference, DbType.String, size: AICustomerLimits.ConsentReferenceMaxLength);
            parameters.Add(Params.AICustomer.UpdatedBy, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AICustomerUpdateResult>(StoredProcedure.TenantAccountManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        #endregion PUT Methods
    }
}
