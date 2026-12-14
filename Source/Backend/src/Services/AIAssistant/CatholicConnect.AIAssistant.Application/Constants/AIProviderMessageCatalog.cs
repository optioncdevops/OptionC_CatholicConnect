namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Providers and Models page: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AIProviderMessages
    {
        /// <summary>An identifier is missing or not positive.</summary>
        public const string IdRequired = "Select the provider.";

        /// <summary>The model identifier is missing or not positive.</summary>
        public const string ModelIdRequired = "Select the model.";

        /// <summary>The provider name is empty.</summary>
        public const string NameRequired = "Enter the name.";

        /// <summary>The provider name is longer than the column.</summary>
        public const string NameTooLong = "The name is too long.";

        /// <summary>The base URL is longer than the column.</summary>
        public const string BaseUrlTooLong = "The base URL is too long.";

        /// <summary>The base URL is not a full web address.</summary>
        public const string BaseUrlNotAbsolute = "Enter a full web address, for example https://api.example.com.";

        /// <summary>The base URL scheme is not http or https.</summary>
        public const string BaseUrlUnsupportedScheme = "The base URL must start with https://.";

        /// <summary>The base URL does not use https and the provider is not a local kind.</summary>
        public const string BaseUrlNotHttps = "The base URL must use https.";

        /// <summary>The base URL holds a user name or password.</summary>
        public const string BaseUrlHasCredentials = "The base URL must not contain a user name or password.";

        /// <summary>The base URL holds a query string or a fragment.</summary>
        public const string BaseUrlHasQueryOrFragment = "The base URL must not contain a query string or a fragment.";

        /// <summary>The base URL points to a private, loopback or local address and the provider is not a local kind.</summary>
        public const string BaseUrlNotPublic = "The base URL must be a public address.";

        /// <summary>The base URL points to an address that is never allowed (link-local, metadata, unspecified).</summary>
        public const string BaseUrlForbidden = "This address is not allowed.";

        /// <summary>The base URL is empty and the provider is an OpenAI compatible one, which has no public endpoint.</summary>
        public const string BaseUrlRequired = "Enter the base URL of the provider.";

        /// <summary>The base URL host is not the official host of the provider kind nor one the settings add (the provider's stored key would be sent there).</summary>
        public const string BaseUrlHostNotAllowed = "This provider can only use its official address. Ask the administrator to allow another host in the settings.";

        /// <summary>The provider does not exist.</summary>
        public const string ProviderNotFound = "The provider was not found.";

        /// <summary>The model does not exist.</summary>
        public const string ModelNotFound = "The model was not found.";

        /// <summary>The model code is empty.</summary>
        public const string ModelCodeRequired = "Enter the model code.";

        /// <summary>The model code is longer than the column.</summary>
        public const string ModelCodeTooLong = "The model code is too long.";

        /// <summary>The model code holds a character a model code never has.</summary>
        public const string ModelCodeInvalid = "The model code may hold letters, digits and . _ - : / only.";

        /// <summary>The model display name is empty.</summary>
        public const string ModelNameRequired = "Enter the display name.";

        /// <summary>The model display name is longer than the column.</summary>
        public const string ModelNameTooLong = "The display name is too long.";

        /// <summary>The context window or the output limit is not a positive number within the maximum.</summary>
        public const string TokenLimitOutOfRange = "The token limit is out of range.";

        /// <summary>The output limit is larger than the context window.</summary>
        public const string MaxOutputExceedsContext = "The output limit must not be larger than the context window.";

        /// <summary>The model code already exists for the provider.</summary>
        public const string ModelCodeExists = "This model code already exists for the provider.";

        /// <summary>A token weight is not between 0 and 10.</summary>
        public const string WeightOutOfRange = "A weight must be between 0 and 10.";

        /// <summary>A token weight has more decimals than the column keeps.</summary>
        public const string WeightTooPrecise = "A weight may have at most four decimals.";

        /// <summary>The model of a token weight row is not a positive identifier.</summary>
        public const string WeightModelInvalid = "Select a valid model, or none for the default weights.";

        /// <summary>The provider code is empty.</summary>
        public const string CodeRequired = "Enter the provider code.";

        /// <summary>The provider code is longer than the column.</summary>
        public const string CodeTooLong = "The provider code is too long.";

        /// <summary>The provider code holds a character other than a-z, 0-9 and a hyphen.</summary>
        public const string CodeInvalid = "The provider code may hold lower case letters, digits and hyphens only.";

        /// <summary>A provider with this code already exists.</summary>
        public const string CodeExists = "A provider with this code already exists.";

        /// <summary>The procedure refused the new provider (the kind, code, name or base URL is not acceptable).</summary>
        public const string ProviderNotAcceptable = "The provider details are not valid.";

        /// <summary>The model size is not 1 to 3.</summary>
        public const string SizeTierInvalid = "Select small, medium or large.";
    }

    /// <summary>
    /// Maps the outcome of the base URL policy (OutboundUrlPolicy) to the message the page shows. Used by the validator and by the service so both say the same.
    /// </summary>
    public static class AIProviderUrlMessage
    {
        /// <summary>
        /// Gives the message of a base URL problem.
        /// </summary>
        /// <param name="problem">The problem OutboundUrlPolicy.Evaluate found.</param>
        /// <returns>The sentence the page shows; an empty text for no problem.</returns>
        public static string For(OutboundUrlProblem problem)
        {
            return problem switch
            {
                OutboundUrlProblem.None => string.Empty,
                OutboundUrlProblem.Missing => AIProviderMessages.BaseUrlRequired,
                OutboundUrlProblem.NotAbsolute => AIProviderMessages.BaseUrlNotAbsolute,
                OutboundUrlProblem.UnsupportedScheme => AIProviderMessages.BaseUrlUnsupportedScheme,
                OutboundUrlProblem.NotHttps => AIProviderMessages.BaseUrlNotHttps,
                OutboundUrlProblem.HasCredentials => AIProviderMessages.BaseUrlHasCredentials,
                OutboundUrlProblem.HasQueryOrFragment => AIProviderMessages.BaseUrlHasQueryOrFragment,
                OutboundUrlProblem.NotPublicAddress => AIProviderMessages.BaseUrlNotPublic,
                OutboundUrlProblem.ForbiddenAddress => AIProviderMessages.BaseUrlForbidden,
                _ => AIProviderMessages.BaseUrlForbidden
            };
        }
    }

    /// <summary>
    /// Log templates written by the provider service. None of them carries a key or a URL with credentials.
    /// </summary>
    public static class AIProviderLogMessages
    {
        /// <summary>Reading the provider catalogue failed; the argument is the user.</summary>
        public const string GetCatalogFailed = "Reading the AI provider catalogue failed for user {UserId}.";

        /// <summary>Reading the models failed; the argument is the user.</summary>
        public const string GetModelsFailed = "Reading the AI models failed for user {UserId}.";

        /// <summary>Reading the token weights failed; the argument is the user.</summary>
        public const string GetWeightsFailed = "Reading the AI token weights failed for user {UserId}.";

        /// <summary>Updating a provider failed; the arguments are the provider and the user.</summary>
        public const string UpdateProviderFailed = "Updating AI provider {ProviderId} failed for user {UserId}.";

        /// <summary>A provider base URL was refused because its host is not pinned for the provider kind; the arguments are the provider and the user.</summary>
        public const string HostNotAllowed = "The base URL of AI provider {ProviderId} was refused for user {UserId}: its host is not allowed for the provider kind.";

        /// <summary>Saving a model failed; the arguments are the provider and the user.</summary>
        public const string SaveModelFailed = "Saving a model of AI provider {ProviderId} failed for user {UserId}.";

        /// <summary>Updating a model failed; the arguments are the model and the user.</summary>
        public const string UpdateModelFailed = "Updating AI model {ModelId} failed for user {UserId}.";

        /// <summary>Saving the token weights failed; the argument is the user.</summary>
        public const string SaveWeightFailed = "Saving the AI token weights failed for user {UserId}.";

        /// <summary>Adding a provider failed; the argument is the user.</summary>
        public const string AddProviderFailed = "Adding an AI provider failed for user {UserId}.";
    }
}
