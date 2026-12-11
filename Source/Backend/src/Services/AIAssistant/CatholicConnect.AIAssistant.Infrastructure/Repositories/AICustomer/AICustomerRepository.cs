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
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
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
        /// Returns one AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 4 (account with its status reason, latest consent, the keys, budgets, the allowed-user count and the models of the account).
        /// </summary>
        /// <param name="key">The account identifier.</param>
        /// <returns>The customer, or null when the account does not exist.</returns>
        public async Task<AICustomerDetailResult?> GetAICustomerByIdAsync(AICustomerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.TenantAccountManage, parameters, async grid =>
            {
                var account = await grid.ReadFirstOrDefaultAsync<AICustomerAccountResult>();
                var consent = await grid.ReadFirstOrDefaultAsync<AICustomerConsentResult>();
                var keys = (await grid.ReadAsync<AIAccountKeyResult>()).ToList();
                var budgets = await grid.ReadAsync<AICustomerBudgetResult>();
                int allowed = await grid.ReadSingleAsync<int>();
                var models = await grid.ReadAsync<AICustomerModelResult>();
                var keyModels = (await grid.ReadAsync<AIKeyModelResult>()).ToList();
                keys.ForEach(key => key.Models = [.. keyModels.Where(model => model.KeyId == key.KeyId)]);
                return account is null ? null : new AICustomerDetailResult { Account = account, Consent = consent, Keys = keys, Budgets = [.. budgets], AllowedUserCount = allowed, Models = [.. models] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Returns the active models staff can pick for a customer by AIAssistant.usp_Model_Manage ActionId 6 (a bounded reference list: a handful of models per provider).
        /// </summary>
        /// <param name="query">The provider, or the account whose key providers decide the models.</param>
        /// <returns>The active models, smallest first.</returns>
        public async Task<List<AIAccountModelOptionResult>> GetAIAccountModelOptionListAsync(AIAccountModelOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, query.AccountId, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, query.ProviderId, DbType.Int32);
            parameters.Add(Params.AICustomer.ProviderIds, query.ProviderIds, DbType.String, size: AICustomerLimits.ProviderIdsMaxLength);
            var models = await dapperHandler.QueryAsync<AIAccountModelOptionResult>(StoredProcedure.ModelManage, parameters, CommandType.StoredProcedure);
            return [.. models];
        }

        /// <summary>
        /// Returns the keys of one AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 7: its own client keys (history included) and the platform keys linked to it, never a key value (a bounded list: a customer holds a handful of keys).
        /// </summary>
        /// <param name="query">The account whose keys are listed.</param>
        /// <returns>The keys ordered by provider name, own keys before platform keys, newest first.</returns>
        public async Task<List<AIAccountKeyResult>> GetAIAccountKeyListAsync(AIAccountKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.Id, query.AccountId, DbType.Int32);
            var keys = await dapperHandler.QueryMultipleAsync(StoredProcedure.TenantAccountManage, parameters, async grid =>
            {
                var rows = (await grid.ReadAsync<AIAccountKeyResult>()).ToList();
                var models = (await grid.ReadAsync<AIKeyModelResult>()).ToList();
                rows.ForEach(row => row.Models = [.. models.Where(model => model.KeyId == row.KeyId)]);
                return rows;
            }, CommandType.StoredProcedure);
            return keys;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 1 (CreatedBy is the signed-in user; the history and audit rows are written by the procedure).
        /// </summary>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>The outcome: the new id, or a negative AICustomerOutcome (-1 diocese or parish missing, -3 already has an account, -4 a model is unknown or inactive, -6 the default is not among the models).</returns>
        public async Task<AICustomerSaveResult> AddAICustomerAsync(AICustomerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AICustomer.TenantType, input.TenantType, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.AICustomer.IsEnabled, input.IsEnabled, DbType.Boolean);
            parameters.Add(Params.AICustomer.DefaultLanguage, input.DefaultLanguage, DbType.String, size: AICustomerLimits.LanguageMaxLength);
            parameters.Add(Params.AICustomer.AssistantName, input.AssistantName, DbType.String, size: AICustomerLimits.AssistantNameMaxLength);
            parameters.Add(Params.AICustomer.Greeting, input.Greeting, DbType.String, size: AICustomerLimits.GreetingMaxLength);
            parameters.Add(Params.AICustomer.Tone, input.Tone, DbType.String, size: AICustomerLimits.ToneMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEn, input.SupportContactTextEn, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEs, input.SupportContactTextEs, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.AllowAllUsers, input.AllowAllUsers, DbType.Boolean);
            parameters.Add(Params.AICustomer.DataPolicyVersion, input.DataPolicyVersion, DbType.String, size: AICustomerLimits.DataPolicyVersionMaxLength);
            parameters.Add(Params.AICustomer.ConsentProviderId, input.ConsentProviderId, DbType.Int32);
            parameters.Add(Params.AICustomer.AcceptedByName, input.AcceptedByName, DbType.String, size: AICustomerLimits.AcceptedByNameMaxLength);
            parameters.Add(Params.AICustomer.AcceptedOn, input.AcceptedOn, DbType.Date);
            parameters.Add(Params.AICustomer.ConsentReference, input.ConsentReference, DbType.String, size: AICustomerLimits.ConsentReferenceMaxLength);
            parameters.Add(Params.Common.ModelIds, input.ModelIds is null ? null : ConversionHelper.ToCommaList(input.ModelIds), DbType.String, size: -1);
            parameters.Add(Params.AICustomer.DefaultModelId, input.DefaultModelId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AICustomerSaveResult>(StoredProcedure.TenantAccountManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Links a platform key to an AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 8 (CreatedBy is the signed-in staff user; the history, audit and version rows are written by the procedure).
        /// </summary>
        /// <param name="input">The account and the platform key.</param>
        /// <returns>The outcome: 1 linked, 0 already linked and active, -1 account not found, -2 not a platform key, -3 key not active, -4 provider not active.</returns>
        public async Task<AIRowsAffectedResult> AddAIAccountPlatformKeyAsync(AIAccountPlatformKeyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.Id, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.CredentialId, input.CredentialId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var linked = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.TenantAccountManage, parameters, CommandType.StoredProcedure);
            return linked;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer by AIAssistant.usp_TenantAccount_Manage ActionId 2 (UpdatedBy is the signed-in user; who the customer is never changes).
        /// </summary>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>The outcome: how many rows changed (0 when the account does not exist; -2 a model is unknown or inactive, -3 a model is of a provider the account has no usable key for, -4 the default is not among the models).</returns>
        public async Task<AICustomerUpdateResult> UpdateAICustomerAsync(AICustomerUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AICustomer.IsEnabled, input.IsEnabled, DbType.Boolean);
            parameters.Add(Params.AICustomer.DefaultLanguage, input.DefaultLanguage, DbType.String, size: AICustomerLimits.LanguageMaxLength);
            parameters.Add(Params.AICustomer.AssistantName, input.AssistantName, DbType.String, size: AICustomerLimits.AssistantNameMaxLength);
            parameters.Add(Params.AICustomer.Greeting, input.Greeting, DbType.String, size: AICustomerLimits.GreetingMaxLength);
            parameters.Add(Params.AICustomer.Tone, input.Tone, DbType.String, size: AICustomerLimits.ToneMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEn, input.SupportContactTextEn, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.SupportContactTextEs, input.SupportContactTextEs, DbType.String, size: AICustomerLimits.SupportTextMaxLength);
            parameters.Add(Params.AICustomer.AllowAllUsers, input.AllowAllUsers, DbType.Boolean);
            parameters.Add(Params.AICustomer.DataPolicyVersion, input.DataPolicyVersion, DbType.String, size: AICustomerLimits.DataPolicyVersionMaxLength);
            parameters.Add(Params.AICustomer.ConsentProviderId, input.ConsentProviderId, DbType.Int32);
            parameters.Add(Params.AICustomer.AcceptedByName, input.AcceptedByName, DbType.String, size: AICustomerLimits.AcceptedByNameMaxLength);
            parameters.Add(Params.AICustomer.AcceptedOn, input.AcceptedOn, DbType.Date);
            parameters.Add(Params.AICustomer.ConsentReference, input.ConsentReference, DbType.String, size: AICustomerLimits.ConsentReferenceMaxLength);
            parameters.Add(Params.Common.ModelIds, input.ModelIds is null ? null : ConversionHelper.ToCommaList(input.ModelIds), DbType.String, size: -1);
            parameters.Add(Params.AICustomer.DefaultModelId, input.DefaultModelId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AICustomerUpdateResult>(StoredProcedure.TenantAccountManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        /// <summary>
        /// Switches the link of a platform key on or off by AIAssistant.usp_TenantAccount_Manage ActionId 9 (UpdatedBy is the signed-in staff user; the link row is never deleted).
        /// </summary>
        /// <param name="input">The account, the platform key and the new value of the link.</param>
        /// <returns>The outcome: 1 done, 0 no such link, -1 account not found, -3 key not active, -4 provider not active (the last two only when switching on).</returns>
        public async Task<AIRowsAffectedResult> UpdateAIAccountPlatformKeyAsync(AIAccountPlatformKeyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.Id, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.CredentialId, input.CredentialId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var switched = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.TenantAccountManage, parameters, CommandType.StoredProcedure);
            return switched;
        }

        #endregion PUT Methods
    }
}
