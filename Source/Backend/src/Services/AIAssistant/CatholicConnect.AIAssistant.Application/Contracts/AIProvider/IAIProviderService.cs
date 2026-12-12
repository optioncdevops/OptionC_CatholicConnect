namespace CatholicConnect.AIAssistant.Application.Contracts.AIProvider
{
    /// <summary>
    /// Service contract of the AI Providers and Models page of the Acutis portal: the provider catalogue, the models (no prices) and the token weights. Acts as the
    /// business-logic layer between AIProviderController and IAIProviderRepository. Nothing is deleted: a provider or a model is made inactive. Staff can add an OpenAI compatible provider.
    /// </summary>
    public interface IAIProviderService
    {
        #region GET Methods

        /// <summary>
        /// Returns the provider catalogue with the model counts.
        /// </summary>
        /// <returns>ResultArgs containing the list of AIProviderCatalogResult.</returns>
        Task<ResultArgs> GetAIProviderCatalogListAsync();

        /// <summary>
        /// Returns the models of a provider, or of every provider.
        /// </summary>
        /// <param name="query">The provider filter.</param>
        /// <returns>ResultArgs containing the list of AIModelResult.</returns>
        Task<ResultArgs> GetAIModelListAsync(AIModelQueryDTO query);

        /// <summary>
        /// Returns the token weights: the default row and the model overrides.
        /// </summary>
        /// <returns>ResultArgs containing the list of AITokenWeightResult.</returns>
        Task<ResultArgs> GetAITokenWeightListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an OpenAI compatible provider (xAI Grok, Groq, Mistral, DeepSeek, OpenRouter, Together and the like).
        /// </summary>
        /// <param name="input">The name, code and base URL.</param>
        /// <returns>ResultArgs with the new provider identifier, or the refusal.</returns>
        Task<ResultArgs> AddAIProviderAsync(AIProviderAddDTO input);
        /// <summary>
        /// Adds a model to a provider.
        /// </summary>
        /// <param name="input">The provider, code, display name, flags and limits.</param>
        /// <returns>ResultArgs with the new model identifier, or the refusal.</returns>
        Task<ResultArgs> SaveAIModelAsync(AIModelDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the display name, base URL and active flag of a provider; the base URL is checked against the provider kind.
        /// </summary>
        /// <param name="input">The provider and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAIProviderAsync(AIProviderUpdateDTO input);

        /// <summary>
        /// Changes the display name, flags, limits and active flag of a model.
        /// </summary>
        /// <param name="input">The model and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAIModelAsync(AIModelUpdateDTO input);

        /// <summary>
        /// Saves the token weights of the default row or of one model.
        /// </summary>
        /// <param name="input">The model (null for the default row) and the four weights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAITokenWeightAsync(AITokenWeightDTO input);

        #endregion PUT Methods
    }
}
