namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIProvider
{
    /// <summary>
    /// The columns every provider output shows: the identifier, code, name, kind, base URL, whether an adapter exists and the active flag.
    /// </summary>
    public class AIProviderBaseResult
    {
        /// <summary>
        /// Gets or sets the provider identifier (AIAssistant.Provider.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the provider code, for example anthropic.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAI compatible.
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the base URL; null means the public endpoint of the provider.
        /// </summary>
        public string? BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the service has an adapter for this provider (only Anthropic in Phase 1).
        /// </summary>
        public bool HasAdapter { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the provider is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One provider of the catalogue with its number of models. Mapped by Dapper from AIAssistant.usp_Provider_Manage (ActionId 5).
    /// </summary>
    public class AIProviderCatalogResult: AIProviderBaseResult
    {
        /// <summary>
        /// Gets or sets the number of models of the provider.
        /// </summary>
        public int ModelCount { get; set; }

        /// <summary>
        /// Gets or sets the number of active models of the provider.
        /// </summary>
        public int ActiveModelCount { get; set; }

        /// <summary>
        /// Gets or sets when the provider was last changed (UTC); null when never.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// One model of a provider. Mapped by Dapper from AIAssistant.usp_Model_Manage (ActionId 5).
    /// </summary>
    public class AIModelResult
    {
        /// <summary>
        /// Gets or sets the model identifier (AIAssistant.Model.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the provider identifier.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code the provider API knows the model by.
        /// </summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the model supports tool calls.
        /// </summary>
        public bool SupportsTools { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the model supports streaming.
        /// </summary>
        public bool SupportsStreaming { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the model supports prompt caching.
        /// </summary>
        public bool SupportsCaching { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the model supports extended thinking.
        /// </summary>
        public bool SupportsThinking { get; set; }

        /// <summary>
        /// Gets or sets the context window in tokens; null when unknown.
        /// </summary>
        public int? ContextWindow { get; set; }

        /// <summary>
        /// Gets or sets the largest answer in tokens; null when unknown.
        /// </summary>
        public int? MaxOutputTokens { get; set; }

        /// <summary>
        /// Gets or sets the tool chat evaluation: 0 untested, 1 passed, 2 failed (set by the evaluation, not by this page).
        /// </summary>
        public int ToolChatStatus { get; set; }
        /// <summary>
        /// Gets or sets the size of the model: 1 Small, 2 Medium, 3 Large; null when it is not classified.
        /// </summary>
        public int? SizeTier { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the model may be used.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets when the model was last changed (UTC); null when never.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// One row of the token weights: the default row (no model) or the override of a model. Mapped by Dapper from AIAssistant.usp_TokenWeight_Manage (ActionId 5).
    /// </summary>
    public class AITokenWeightResult
    {
        /// <summary>
        /// Gets or sets the row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the model the row overrides; null for the default row.
        /// </summary>
        public int? ModelId { get; set; }

        /// <summary>
        /// Gets or sets the model code; null for the default row.
        /// </summary>
        public string? ModelCode { get; set; }

        /// <summary>
        /// Gets or sets the model display name; null for the default row.
        /// </summary>
        public string? ModelName { get; set; }

        /// <summary>
        /// Gets or sets the provider name; null for the default row.
        /// </summary>
        public string? ProviderName { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one input token costs.
        /// </summary>
        public decimal InputWeight { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one output token costs.
        /// </summary>
        public decimal OutputWeight { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one cache write token costs.
        /// </summary>
        public decimal CacheWriteWeight { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one cache read token costs.
        /// </summary>
        public decimal CacheReadWeight { get; set; }

        /// <summary>
        /// Gets or sets when the weights were last changed (UTC).
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// The outcome of a procedure that adds a row: the new identifier, or a negative outcome code, or null/0 when the row it hangs on is missing. Shared by the model and
    /// weight saves.
    /// </summary>
    public class AIIdResult
    {
        /// <summary>
        /// Gets or sets the new identifier, or a negative code the procedure documents (-1 the parent row does not exist, -2 a duplicate or an earlier date); null when the procedure returned NULL.
        /// </summary>
        public int? Id { get; set; }
    }

    /// <summary>
    /// The outcome of a procedure that changes a row: how many rows changed (0 when the row does not exist). Shared by the key status, provider and model updates.
    /// </summary>
    public class AIRowsAffectedResult
    {
        /// <summary>
        /// Gets or sets the number of rows changed.
        /// </summary>
        public int RowsAffected { get; set; }
    }

    /// <summary>
    /// The negative outcomes of adding a provider (AIAssistant.usp_Provider_Manage ActionId 1, the Id of an AIIdResult).
    /// </summary>
    public static class AIProviderAddOutcome
    {
        /// <summary>A provider with this code already exists.</summary>
        public const int CodeExists = -1;

        /// <summary>The kind is not OpenAI compatible, or the code, name or base URL is not acceptable.</summary>
        public const int Invalid = -2;
    }

    /// <summary>
    /// The negative outcomes of the provider, model and weight procedures (the Id of an AIIdResult).
    /// </summary>
    public static class AIOutcome
    {
        /// <summary>The row the new row hangs on (a provider, a model, a scope) does not exist.</summary>
        public const int ParentNotFound = -1;

        /// <summary>The new row duplicates an existing one (a model code of the provider).</summary>
        public const int Conflict = -2;
    }
}
