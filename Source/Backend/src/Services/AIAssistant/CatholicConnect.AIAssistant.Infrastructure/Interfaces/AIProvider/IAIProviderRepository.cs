namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIProvider
{
    /// <summary>
    /// Data access of the AI Providers and Models page: AIAssistant.usp_Provider_Manage, usp_Model_Manage and usp_TokenWeight_Manage through Dapper. The staff
    /// user who adds or changes a row is the signed-in user (UserContextData), never a value of the request. Nothing is ever deleted: a provider or a model is made inactive.
    /// </summary>
    public interface IAIProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the provider catalogue with the model counts (usp_Provider_Manage ActionId 5).
        /// </summary>
        /// <returns>The providers.</returns>
        Task<List<AIProviderCatalogResult>> GetAIProviderCatalogListAsync();

        /// <summary>
        /// Returns one provider (usp_Provider_Manage ActionId 4); the service reads its kind to apply the base URL rule.
        /// </summary>
        /// <param name="id">The provider identifier.</param>
        /// <returns>The provider, or null when it does not exist.</returns>
        Task<AIProviderBaseResult?> GetAIProviderByIdAsync(int id);

        /// <summary>
        /// Returns the models of a provider, or of every provider (usp_Model_Manage ActionId 5).
        /// </summary>
        /// <param name="query">The provider filter.</param>
        /// <returns>The models.</returns>
        Task<List<AIModelResult>> GetAIModelListAsync(AIModelQueryDTO query);

        /// <summary>
        /// Returns the token weights: the default row and the model overrides (usp_TokenWeight_Manage ActionId 5).
        /// </summary>
        /// <returns>The weights.</returns>
        Task<List<AITokenWeightResult>> GetAITokenWeightListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a model to a provider (usp_Model_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The provider, code, display name, flags and limits.</param>
        /// <returns>The new model identifier, or -1 provider not found, -2 the code already exists for the provider.</returns>
        Task<AIIdResult> SaveAIModelAsync(AIModelDTO input);

        /// <summary>
        /// Adds an OpenAI compatible provider (AIAssistant.usp_Provider_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The name, code and base URL.</param>
        /// <returns>The new provider identifier, or -1 the code already exists, -2 not acceptable.</returns>
        Task<AIIdResult> AddAIProviderAsync(AIProviderAddDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the display name, base URL and active flag of a provider (usp_Provider_Manage ActionId 2).
        /// </summary>
        /// <param name="input">The provider and its new values.</param>
        /// <returns>The number of rows changed: 0 when the provider does not exist.</returns>
        Task<AIRowsAffectedResult> UpdateAIProviderAsync(AIProviderUpdateDTO input);

        /// <summary>
        /// Changes the display name, flags, limits and active flag of a model (usp_Model_Manage ActionId 2).
        /// </summary>
        /// <param name="input">The model and its new values.</param>
        /// <returns>The number of rows changed: 0 when the model does not exist.</returns>
        Task<AIRowsAffectedResult> UpdateAIModelAsync(AIModelUpdateDTO input);

        /// <summary>
        /// Saves the token weights of the default row or of one model (usp_TokenWeight_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The model (null for the default row) and the four weights.</param>
        /// <returns>The row identifier, or -1 when the model does not exist.</returns>
        Task<AIIdResult> UpdateAITokenWeightAsync(AITokenWeightDTO input);

        #endregion PUT Methods
    }
}
