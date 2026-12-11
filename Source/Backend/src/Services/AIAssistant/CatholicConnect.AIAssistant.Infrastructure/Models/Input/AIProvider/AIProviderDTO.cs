namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIProvider
{
    /// <summary>
    /// Input DTO to change a provider of the catalogue: its display name, base URL and active flag. Bound from the JSON body of AIProviderController.UpdateAIProvider. The kind and the
    /// code of a provider are fixed; the updater is the signed-in staff user, never a value of the request.
    /// </summary>
    public class AIProviderUpdateDTO
    {
        /// <summary>
        /// Gets or sets the provider identifier (AIAssistant.Provider.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the base URL; null or empty means the public endpoint of the provider. It must be https and not a private or loopback address, unless the provider is a local kind
        /// (OpenAI compatible), and it is required for an OpenAI compatible provider.
        /// </summary>
        public string? BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the provider is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Input DTO to add an OpenAI compatible provider (xAI Grok, Groq, Mistral, DeepSeek, OpenRouter, Together and the like). Bound from the JSON body of AIProviderController.AddAIProvider. Only the kind
    /// OpenAI compatible can be added (the service already has the adapter): the kind is not a field, and the creator is the signed-in staff user, never a value of the request.
    /// </summary>
    public class AIProviderAddDTO
    {
        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code of the provider: lower case letters, digits and hyphens (for example xai or deep-seek). It is fixed once saved.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the https base URL of the provider's API including its version path, for example https://api.x.ai/v1; the adapter appends /chat/completions.
        /// </summary>
        public string BaseUrl { get; set; } = string.Empty;
    }
    /// <summary>
    /// Query DTO of the model list. Bound from the query string of AIProviderController.GetAIModelList.
    /// </summary>
    public class AIModelQueryDTO
    {
        /// <summary>
        /// Gets or sets the provider whose models are listed; null lists the models of every provider.
        /// </summary>
        public int? ProviderId { get; set; }
    }

    /// <summary>
    /// The columns every model input names: the display name, the capability flags, the limits and the active flag.
    /// </summary>
    public class AIModelBaseDTO
    {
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
        /// Gets or sets the largest answer in tokens; null when unknown. It must not exceed the context window.
        /// </summary>
        public int? MaxOutputTokens { get; set; }

        /// <summary>
        /// Gets or sets the size of the model: 1 Small, 2 Medium, 3 Large; null when it is not classified.
        /// </summary>
        public int? SizeTier { get; set; }
        /// <summary>
        /// Gets or sets a value indicating whether the model may be used.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to add a model to a provider. Bound from the JSON body of AIProviderController.SaveAIModel. The creator is the signed-in staff user.
    /// </summary>
    public class AIModelDTO: AIModelBaseDTO
    {
        /// <summary>
        /// Gets or sets the provider the model belongs to (AIAssistant.Provider.Id).
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the code the provider API knows the model by. It is fixed once saved.
        /// </summary>
        public string ModelCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to change a model: its display name, flags, limits and active flag; the code is fixed. Bound from the JSON body of AIProviderController.UpdateAIModel.
    /// The updater is the signed-in staff user.
    /// </summary>
    public class AIModelUpdateDTO: AIModelBaseDTO
    {
        /// <summary>
        /// Gets or sets the model identifier (AIAssistant.Model.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to change the token weights of the default row or of one model. Bound from the JSON body of AIProviderController.UpdateAITokenWeight. The updater is the signed-in staff user.
    /// </summary>
    public class AITokenWeightDTO
    {
        /// <summary>
        /// Gets or sets the model the weights override; null changes the default row that applies to every model without a row of its own.
        /// </summary>
        public int? ModelId { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one input token costs, 0 to 10.
        /// </summary>
        public decimal InputWeight { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one output token costs, 0 to 10.
        /// </summary>
        public decimal OutputWeight { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one cache write token costs, 0 to 10.
        /// </summary>
        public decimal CacheWriteWeight { get; set; }

        /// <summary>
        /// Gets or sets the budget tokens one cache read token costs, 0 to 10.
        /// </summary>
        public decimal CacheReadWeight { get; set; }
    }

    /// <summary>
    /// The provider kinds (the Kind column of AIAssistant.Provider).
    /// </summary>
    public static class AIProviderKind
    {
        /// <summary>Anthropic.</summary>
        public const int Anthropic = 1;

        /// <summary>OpenAI.</summary>
        public const int OpenAI = 2;

        /// <summary>Google Gemini.</summary>
        public const int Gemini = 3;

        /// <summary>Any provider with an OpenAI compatible API, including a model server on a local network. This is the only kind allowed a local base URL.</summary>
        public const int OpenAICompatible = 4;
    }

    /// <summary>
    /// The column sizes and bounds of the provider, model and weight inputs: the validators refuse values outside them and the repository sizes its parameters with them.
    /// </summary>
    public static class AIProviderLimits
    {
        /// <summary>The longest provider display name (AIAssistant.Provider.Name).</summary>
        public const int ProviderNameMaxLength = 100;

        /// <summary>The longest provider code (AIAssistant.Provider.Code).</summary>
        public const int ProviderCodeMaxLength = 50;

        /// <summary>The characters a provider code may hold: lower case letters, digits and hyphens.</summary>
        public const string ProviderCodePattern = @"^[a-z0-9-]+$";

        /// <summary>The smallest model size tier (Small).</summary>
        public const int SizeTierMin = 1;

        /// <summary>The largest model size tier (Large).</summary>
        public const int SizeTierMax = 3;
        /// <summary>The longest base URL (AIAssistant.Provider.BaseUrl).</summary>
        public const int BaseUrlMaxLength = 500;

        /// <summary>The longest model code (AIAssistant.Model.ModelCode).</summary>
        public const int ModelCodeMaxLength = 100;

        /// <summary>The longest model display name (AIAssistant.Model.DisplayName).</summary>
        public const int ModelNameMaxLength = 100;

        /// <summary>The characters a model code may hold: letters, digits and . _ - : /</summary>
        public const string ModelCodePattern = @"^[A-Za-z0-9][A-Za-z0-9._:/\-]*$";

        /// <summary>The smallest context window or output limit.</summary>
        public const int TokenLimitMin = 1;

        /// <summary>The largest context window or output limit (ten million tokens).</summary>
        public const int TokenLimitMax = 10_000_000;

        /// <summary>The precision of a weight column (AIAssistant.TokenWeight is decimal(9, 4)).</summary>
        public const byte WeightPrecision = 9;

        /// <summary>The lowest token weight.</summary>
        public const decimal WeightMin = 0m;

        /// <summary>The highest token weight.</summary>
        public const decimal WeightMax = 10m;

        /// <summary>How many decimals a weight keeps (AIAssistant.TokenWeight is decimal(9, 4)).</summary>
        public const int WeightScale = 4;
    }
}
