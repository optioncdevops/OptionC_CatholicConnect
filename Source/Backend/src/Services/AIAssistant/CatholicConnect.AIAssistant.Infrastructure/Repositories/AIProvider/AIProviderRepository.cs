namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIProvider
{
    /// <summary>
    /// Dapper implementation of IAIProviderRepository: AIAssistant.usp_Provider_Manage (1, 2, 4, 5), usp_Model_Manage (1, 2, 5; 6 is the customer picker, read by the AI Customers repository), and usp_TokenWeight_Manage (1, 5).
    /// The staff user who adds or changes a row is the signed-in user (UserContextData), never a value of the request. Every change writes its audit row and bumps ConfigVersion in the procedure.
    /// </summary>
    public class AIProviderRepository(IDapperHandler dapperHandler, UserContextData userContext): IAIProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the provider catalogue by AIAssistant.usp_Provider_Manage ActionId 5 (a bounded reference list).
        /// </summary>
        /// <returns>The providers with their model counts.</returns>
        public async Task<List<AIProviderCatalogResult>> GetAIProviderCatalogListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            var providers = await dapperHandler.QueryAsync<AIProviderCatalogResult>(StoredProcedure.ProviderManage, parameters, CommandType.StoredProcedure);
            return [.. providers];
        }

        /// <summary>
        /// Returns one provider by AIAssistant.usp_Provider_Manage ActionId 4.
        /// </summary>
        /// <param name="id">The provider identifier.</param>
        /// <returns>The provider, or null when it does not exist.</returns>
        public async Task<AIProviderBaseResult?> GetAIProviderByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var provider = await dapperHandler.QueryFirstOrDefaultAsync<AIProviderBaseResult>(StoredProcedure.ProviderManage, parameters, CommandType.StoredProcedure);
            return provider;
        }

        /// <summary>
        /// Returns the models of a provider, or of every provider, by AIAssistant.usp_Model_Manage ActionId 5 (a bounded reference list).
        /// </summary>
        /// <param name="query">The provider filter.</param>
        /// <returns>The models.</returns>
        public async Task<List<AIModelResult>> GetAIModelListAsync(AIModelQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, query.ProviderId, DbType.Int32);
            var models = await dapperHandler.QueryAsync<AIModelResult>(StoredProcedure.ModelManage, parameters, CommandType.StoredProcedure);
            return [.. models];
        }

        /// <summary>
        /// Returns the token weights by AIAssistant.usp_TokenWeight_Manage ActionId 5 (the default row and the model overrides: a bounded list).
        /// </summary>
        /// <returns>The weights.</returns>
        public async Task<List<AITokenWeightResult>> GetAITokenWeightListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            var weights = await dapperHandler.QueryAsync<AITokenWeightResult>(StoredProcedure.TokenWeightManage, parameters, CommandType.StoredProcedure);
            return [.. weights];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a model by AIAssistant.usp_Model_Manage ActionId 1 (CreatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The provider, code, display name, flags and limits.</param>
        /// <returns>The new model identifier, or -1 provider not found, -2 the code already exists for the provider.</returns>
        public async Task<AIIdResult> SaveAIModelAsync(AIModelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ProviderId, input.ProviderId, DbType.Int32);
            parameters.Add(Params.AIProvider.ModelCode, input.ModelCode, DbType.String, size: AIProviderLimits.ModelCodeMaxLength);
            parameters.Add(Params.AIProvider.DisplayName, input.DisplayName, DbType.String, size: AIProviderLimits.ModelNameMaxLength);
            parameters.Add(Params.AIProvider.SupportsTools, input.SupportsTools, DbType.Boolean);
            parameters.Add(Params.AIProvider.SupportsStreaming, input.SupportsStreaming, DbType.Boolean);
            parameters.Add(Params.AIProvider.SupportsCaching, input.SupportsCaching, DbType.Boolean);
            parameters.Add(Params.AIProvider.SupportsThinking, input.SupportsThinking, DbType.Boolean);
            parameters.Add(Params.AIProvider.ContextWindow, input.ContextWindow, DbType.Int32);
            parameters.Add(Params.AIProvider.MaxOutputTokens, input.MaxOutputTokens, DbType.Int32);
            parameters.Add(Params.AIProvider.SizeTier, input.SizeTier, DbType.Byte);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AIIdResult>(StoredProcedure.ModelManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Adds an OpenAI compatible provider by AIAssistant.usp_Provider_Manage ActionId 1 (CreatedBy is the signed-in staff user; the kind is always OpenAI compatible and never comes from the request).
        /// </summary>
        /// <param name="input">The name, code and base URL.</param>
        /// <returns>The new provider identifier, or -1 the code already exists, -2 the kind, code, name or base URL is not acceptable.</returns>
        public async Task<AIIdResult> AddAIProviderAsync(AIProviderAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AIProvider.Name, input.Name, DbType.String, size: AIProviderLimits.ProviderNameMaxLength);
            parameters.Add(Params.AIProvider.Code, input.Code, DbType.String, size: AIProviderLimits.ProviderCodeMaxLength);
            parameters.Add(Params.AIProvider.Kind, AIProviderKind.OpenAICompatible, DbType.Byte);
            parameters.Add(Params.AIProvider.BaseUrl, input.BaseUrl, DbType.String, size: AIProviderLimits.BaseUrlMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var added = await dapperHandler.QuerySingleAsync<AIIdResult>(StoredProcedure.ProviderManage, parameters, CommandType.StoredProcedure);
            return added;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a provider by AIAssistant.usp_Provider_Manage ActionId 2 (UpdatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The provider and its new values.</param>
        /// <returns>The number of rows changed: 0 when the provider does not exist.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIProviderAsync(AIProviderUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AIProvider.Name, input.Name, DbType.String, size: AIProviderLimits.ProviderNameMaxLength);
            parameters.Add(Params.AIProvider.BaseUrl, input.BaseUrl, DbType.String, size: AIProviderLimits.BaseUrlMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var changed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.ProviderManage, parameters, CommandType.StoredProcedure);
            return changed;
        }

        /// <summary>
        /// Changes a model by AIAssistant.usp_Model_Manage ActionId 2 (UpdatedBy is the signed-in staff user; the code is fixed).
        /// </summary>
        /// <param name="input">The model and its new values.</param>
        /// <returns>The number of rows changed: 0 when the model does not exist.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIModelAsync(AIModelUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AIProvider.DisplayName, input.DisplayName, DbType.String, size: AIProviderLimits.ModelNameMaxLength);
            parameters.Add(Params.AIProvider.SupportsTools, input.SupportsTools, DbType.Boolean);
            parameters.Add(Params.AIProvider.SupportsStreaming, input.SupportsStreaming, DbType.Boolean);
            parameters.Add(Params.AIProvider.SupportsCaching, input.SupportsCaching, DbType.Boolean);
            parameters.Add(Params.AIProvider.SupportsThinking, input.SupportsThinking, DbType.Boolean);
            parameters.Add(Params.AIProvider.ContextWindow, input.ContextWindow, DbType.Int32);
            parameters.Add(Params.AIProvider.MaxOutputTokens, input.MaxOutputTokens, DbType.Int32);
            parameters.Add(Params.AIProvider.SizeTier, input.SizeTier, DbType.Byte);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var changed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.ModelManage, parameters, CommandType.StoredProcedure);
            return changed;
        }

        /// <summary>
        /// Saves the token weights by AIAssistant.usp_TokenWeight_Manage ActionId 1 (UpdatedBy is the signed-in staff user; a null model changes the default row).
        /// </summary>
        /// <param name="input">The model and the four weights.</param>
        /// <returns>The row identifier, or -1 when the model does not exist.</returns>
        public async Task<AIIdResult> UpdateAITokenWeightAsync(AITokenWeightDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ModelId, input.ModelId, DbType.Int32);
            parameters.Add(Params.AIProvider.InputWeight, input.InputWeight, DbType.Decimal, precision: AIProviderLimits.WeightPrecision, scale: AIProviderLimits.WeightScale);
            parameters.Add(Params.AIProvider.OutputWeight, input.OutputWeight, DbType.Decimal, precision: AIProviderLimits.WeightPrecision, scale: AIProviderLimits.WeightScale);
            parameters.Add(Params.AIProvider.CacheWriteWeight, input.CacheWriteWeight, DbType.Decimal, precision: AIProviderLimits.WeightPrecision, scale: AIProviderLimits.WeightScale);
            parameters.Add(Params.AIProvider.CacheReadWeight, input.CacheReadWeight, DbType.Decimal, precision: AIProviderLimits.WeightPrecision, scale: AIProviderLimits.WeightScale);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AIIdResult>(StoredProcedure.TokenWeightManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion PUT Methods
    }
}
