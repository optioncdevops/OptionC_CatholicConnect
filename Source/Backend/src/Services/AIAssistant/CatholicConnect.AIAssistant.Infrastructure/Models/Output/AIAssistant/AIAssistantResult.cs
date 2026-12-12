namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIAssistant
{
    /// <summary>
    /// The first result set of AIAssistant.usp_Access_Resolve that the status endpoint uses: the reason code and the texts of the account. The other columns of the row (account,
    /// key, provider, model) are not mapped, so nothing of them can reach a response.
    /// </summary>
    public class AIAssistantResult
    {
        /// <summary>
        /// Gets or sets the reason code: 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 retired (never returned), 8 NoModel.
        /// </summary>
        public int ReasonCode { get; set; }

        /// <summary>
        /// Gets or sets the name the assistant shows; null when the account has none.
        /// </summary>
        public string? AssistantName { get; set; }

        /// <summary>
        /// Gets or sets the greeting text; null when the account has none.
        /// </summary>
        public string? Greeting { get; set; }

        /// <summary>
        /// Gets or sets the default language of the account: en, es or auto; null when there is no account.
        /// </summary>
        public string? DefaultLanguage { get; set; }

        /// <summary>
        /// Gets or sets the language of the user; null uses the account default.
        /// </summary>
        public string? UserLanguage { get; set; }
    }

    /// <summary>
    /// The answer of the status endpoint: whether the assistant icon is shown and the texts for the chat panel. Nothing else of the account is part of it.
    /// </summary>
    public class AIAssistantStatusResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the assistant is available to the signed-in user: the account exists and is enabled, the user is allowed and a usable key exists
        /// (the limit being reached is still available; the chat then shows the limit message).
        /// </summary>
        public bool IsAvailable { get; set; }

        /// <summary>
        /// Gets or sets the name the assistant shows; empty when it is not available.
        /// </summary>
        public string AssistantName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the greeting text; empty when it is not available.
        /// </summary>
        public string Greeting { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the language of the chat: the user's language, else the account default, en when it is automatic; empty when it is not available.
        /// </summary>
        public string Language { get; set; } = string.Empty;
    }
}
