namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AICustomerKey
{
    /// <summary>
    /// Dapper implementation of IAICustomerKeyRepository: the active providers by QueryText, the platform keys by AIAssistant.usp_ApiCredential_Manage ActionId 5 and the add by
    /// AIAssistant.usp_CustomerKey_Add. The creator is the signed-in staff user (UserContextData), never a value of the request. It receives only cipher text.
    /// </summary>
    public class AICustomerKeyRepository(IDapperHandler dapperHandler, UserContextData userContext): IAICustomerKeyRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the active providers by QueryText.AIProviderListActive (a bounded reference list).
        /// </summary>
        /// <returns>The active providers ordered by name.</returns>
        public async Task<List<AIProviderResult>> GetAIProviderListAsync()
        {
            var providers = await dapperHandler.QueryAsync<AIProviderResult>(QueryText.AIProviderListActive);
            return [.. providers];
        }

        /// <summary>
        /// Returns the platform keys by AIAssistant.usp_ApiCredential_Manage ActionId 5 with no account; the Result holds no key value and no settings entry name.
        /// </summary>
        /// <returns>The platform keys.</returns>
        public async Task<List<AIPlatformKeyResult>> GetAIPlatformKeyListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            var keys = await dapperHandler.QueryMultipleAsync(StoredProcedure.ApiCredentialManage, parameters, async grid =>
            {
                var rows = (await grid.ReadAsync<AIPlatformKeyResult>()).ToList();
                var models = (await grid.ReadAsync<AIKeyModelResult>()).ToList();
                rows.ForEach(row => row.Models = [.. models.Where(model => model.KeyId == row.Id)]);
                return rows;
            }, CommandType.StoredProcedure);
            return keys;
        }

        /// <summary>
        /// Returns one page of all keys and the total count by AIAssistant.usp_ApiCredential_Manage ActionId 6 (one round trip); the Result holds no key value, cipher text or master key id.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIKeyItemResult>> GetAIKeyListAsync(AIKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, query.AccountId, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, query.ProviderId, DbType.Int32);
            parameters.Add(Params.AICustomerKey.Source, query.Source, DbType.Byte);
            parameters.Add(Params.AICustomerKey.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ApiCredentialManage, parameters, async grid =>
            {
                var items = (await grid.ReadAsync<AIKeyItemResult>()).ToList();
                int total = await grid.ReadSingleAsync<int>();
                var models = (await grid.ReadAsync<AIKeyModelResult>()).ToList();
                items.ForEach(item => item.Models = [.. models.Where(model => model.KeyId == item.Id)]);
                return new PagedResult<AIKeyItemResult> { Items = items, TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the header of one key for the edit by AIAssistant.usp_ApiCredential_Manage ActionId 9; the Result holds no cipher text, key value or master key id.
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <returns>The header, or null when the key does not exist.</returns>
        public async Task<AIKeyEditTargetResult?> GetAIKeyEditTargetAsync(int keyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.Id, keyId, DbType.Int32);
            var target = await dapperHandler.QueryFirstOrDefaultAsync<AIKeyEditTargetResult>(StoredProcedure.ApiCredentialManage, parameters, CommandType.StoredProcedure);
            return target;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds the client key by AIAssistant.usp_CustomerKey_Add (CreatedBy is the signed-in staff user; the procedure adds the key through usp_ApiCredential_Manage ActionId 1,
        /// replaces ONLY the account's active client key of the SAME provider (its keys of other providers stay) and sets the account KeyMode to 2, in one transaction).
        /// </summary>
        /// <param name="input">The account, provider, label, cipher text, master key id and last four characters.</param>
        /// <returns>The outcome: the new key id and the key it replaced (ReplacedKeyId, null when none), or -1 account not found, -2 provider not active, -3 a chosen model is not valid for the provider, -4 the token limit or its period is not valid.</returns>
        public async Task<AICustomerApiKeySaveResult> AddAICustomerKeyAsync(AICustomerApiKeyStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, input.ProviderId, DbType.Int32);
            parameters.Add(Params.AICustomerKey.Label, input.Label, DbType.String, size: AICustomerApiKeyLimits.LabelMaxLength);
            parameters.Add(Params.AICustomerKey.CipherText, input.CipherText, DbType.Binary, size: -1);
            parameters.Add(Params.AICustomerKey.MasterKeyId, input.MasterKeyId, DbType.String, size: AICustomerApiKeyLimits.MasterKeyIdMaxLength);
            parameters.Add(Params.AICustomerKey.Last4, input.Last4, DbType.String, size: AICustomerApiKeyLimits.Last4Length);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.AICustomerKey.TokenLimit, input.TokenLimit, DbType.Int64);
            parameters.Add(Params.AICustomerKey.LimitPeriod, input.LimitPeriod, DbType.Byte);
            parameters.Add(Params.Common.ModelIds, input.ModelIds is { Length: > 0 } ? ConversionHelper.ToCommaList(input.ModelIds) : null, DbType.String, size: -1);
            parameters.Add(Params.AICustomerKey.NewModelCodes, input.NewModelCodes is { Length: > 0 } ? ConversionHelper.ToCommaList(input.NewModelCodes) : null, DbType.String, size: -1);
            var saved = await dapperHandler.QuerySingleAsync<AICustomerApiKeySaveResult>(StoredProcedure.CustomerKeyAdd, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Adds a platform key by AIAssistant.usp_ApiCredential_Manage ActionId 7 (CreatedBy is the signed-in staff user; the row has no account and no settings entry name). It receives only cipher text.
        /// </summary>
        /// <param name="input">The provider, label, cipher text, master key id and last four characters.</param>
        /// <returns>The outcome: the new key id, or -1 the provider is not active, -2 the label already exists for the provider, -3 a chosen model is invalid, -4 the limit is invalid.</returns>
        public async Task<AICustomerApiKeySaveResult> AddAIPlatformKeyAsync(AIPlatformKeyStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, input.ProviderId, DbType.Int32);
            parameters.Add(Params.AICustomerKey.Label, input.Label, DbType.String, size: AIPlatformKeyLimits.LabelMaxLength);
            parameters.Add(Params.AICustomerKey.CipherText, input.CipherText, DbType.Binary, size: -1);
            parameters.Add(Params.AICustomerKey.MasterKeyId, input.MasterKeyId, DbType.String, size: AICustomerApiKeyLimits.MasterKeyIdMaxLength);
            parameters.Add(Params.AICustomerKey.Last4, input.Last4, DbType.String, size: AICustomerApiKeyLimits.Last4Length);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.AICustomerKey.TokenLimit, input.TokenLimit, DbType.Int64);
            parameters.Add(Params.AICustomerKey.LimitPeriod, input.LimitPeriod, DbType.Byte);
            parameters.Add(Params.Common.ModelIds, input.ModelIds is { Length: > 0 } ? ConversionHelper.ToCommaList(input.ModelIds) : null, DbType.String, size: -1);
            parameters.Add(Params.AICustomerKey.NewModelCodes, input.NewModelCodes is { Length: > 0 } ? ConversionHelper.ToCommaList(input.NewModelCodes) : null, DbType.String, size: -1);
            var saved = await dapperHandler.QuerySingleAsync<AICustomerApiKeySaveResult>(StoredProcedure.ApiCredentialManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Enables or disables a key by AIAssistant.usp_ApiCredential_Manage ActionId 2 with IsTest = 0: a staff action, so no validation time is stamped and the event is Enabled or Disabled.
        /// UpdatedBy is the signed-in staff user, never a value of the request.
        /// </summary>
        /// <param name="input">The key and the new status, 1 Active or 3 Disabled.</param>
        /// <returns>The number of rows changed: 0 when the key does not exist.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIKeyStatusAsync(AIKeyStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AICustomerKey.Status, input.Status, DbType.Byte);
            parameters.Add(Params.AICustomerKey.IsTest, false, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var changed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.ApiCredentialManage, parameters, CommandType.StoredProcedure);
            return changed;
        }

        /// <summary>
        /// Edits a key by AIAssistant.usp_ApiCredential_Manage ActionId 8, in one transaction: the label (NULL keeps it), the new key value as cipher text with its master key id and last characters (NULL keeps the key;
        /// the procedure clears the validation time and turns an Invalid key Active again), the token limit (NULL removes it) and the model set as a full replacement (a new model code is created in the same transaction).
        /// UpdatedBy is the signed-in staff user, never a value of the request. It receives only cipher text.
        /// </summary>
        /// <param name="input">The key, the label, the optional new cipher text, master key id and last characters, the limit and period, the chosen model ids and the optional new model codes.</param>
        /// <returns>RowsAffected: 1 done, 0 the key does not exist, -2 a platform key of the provider has the label, -3 a model is invalid, -4 the limit is invalid, -5 the label is blank, -6 the key value is incomplete.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIKeyAsync(AIKeyUpdateStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.AICustomerKey.Label, input.Label, DbType.String, size: AICustomerApiKeyLimits.LabelMaxLength);
            parameters.Add(Params.AICustomerKey.CipherText, input.CipherText, DbType.Binary, size: -1);
            parameters.Add(Params.AICustomerKey.MasterKeyId, input.MasterKeyId, DbType.String, size: AICustomerApiKeyLimits.MasterKeyIdMaxLength);
            parameters.Add(Params.AICustomerKey.Last4, input.Last4, DbType.String, size: AICustomerApiKeyLimits.Last4Length);
            parameters.Add(Params.AICustomerKey.TokenLimit, input.TokenLimit, DbType.Int64);
            parameters.Add(Params.AICustomerKey.LimitPeriod, input.LimitPeriod, DbType.Byte);
            parameters.Add(Params.Common.ModelIds, input.ModelIds is { Length: > 0 } ? ConversionHelper.ToCommaList(input.ModelIds) : null, DbType.String, size: -1);
            parameters.Add(Params.AICustomerKey.NewModelCodes, input.NewModelCodes is { Length: > 0 } ? ConversionHelper.ToCommaList(input.NewModelCodes) : null, DbType.String, size: -1);
            var changed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.ApiCredentialManage, parameters, CommandType.StoredProcedure);
            return changed;
        }

        #endregion PUT Methods
    }
}
