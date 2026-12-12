namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AICustomer
{
    /// <summary>
    /// The columns every AI Customer output shows: the identifier, who the customer is and the switch.
    /// </summary>
    public class AICustomerBaseResult
    {
        /// <summary>
        /// Gets or sets the account identifier (AIAssistant.TenantAiAccount.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the kind of customer: 1 diocese, 2 parish.
        /// </summary>
        public int TenantType { get; set; }

        /// <summary>
        /// Gets or sets the diocese (dbo.Diocese.Id).
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish of a parish account; null for a diocese account.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish name; null for a diocese account.
        /// </summary>
        public string? ParishName { get; set; }

        /// <summary>
        /// Gets or sets the name shown for the customer: the parish name, or the diocese name for a diocese account.
        /// </summary>
        public string TenantName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the assistant is switched on.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets the obsolete "apply to child parishes" flag; always false. Nothing reads it any more: a parish is served only by its own account and a diocese only by its own account.
        /// </summary>
        public bool ApplyToChildParishes { get; set; }

        /// <summary>
        /// Gets or sets the old single-key switch (1 platform key, 2 client key). OBSOLETE since script 051: it is kept for compatibility (2 when the customer has an own key) and no rule reads it; see the Keys of the detail.
        /// </summary>
        public int KeyMode { get; set; }
    }

    /// <summary>
    /// The columns of an AI Customer output that carry its derived status: the status, the reason behind it and the reason as text written by the API.
    /// </summary>
    public class AICustomerStatusResult: AICustomerBaseResult
    {
        /// <summary>
        /// Gets or sets the derived status: 1 Active, 2 Warning, 3 Blocked, 4 Disabled.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets why the account is Blocked or Disabled (AICustomerStatusReason): 0 none, 1 retired (never returned), 2 no usable key, 3 no allowed model, 4 the token limit of the key is reached, 5 disabled.
        /// </summary>
        public int StatusReason { get; set; }

        /// <summary>
        /// Gets or sets the reason as a sentence, written by the API from the message catalog (for example "No usable key."); empty for an Active or Warning account.
        /// </summary>
        public string StatusReasonText { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the AI Customers list. Mapped by Dapper from AIAssistant.usp_TenantAccount_Manage (ActionId 5).
    /// </summary>
    public class AICustomerItemResult: AICustomerStatusResult
    {
        /// <summary>
        /// Gets or sets the tokens left under the token limit of the key that serves the default model; null when that key has no limit.
        /// </summary>
        public long? BalanceTokens { get; set; }

        /// <summary>
        /// Gets or sets the token limit of that key in the current period; null when that key has no limit.
        /// </summary>
        public long? PeriodGrantedTokens { get; set; }

        /// <summary>
        /// Gets or sets the percentage of the period's tokens already used; null when nothing was granted.
        /// </summary>
        public decimal? UsedPercent { get; set; }

        /// <summary>
        /// Gets or sets when the account was last changed; null when it never was.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets how many users are allowed to use the assistant.
        /// </summary>
        public int AllowedUserCount { get; set; }

        /// <summary>
        /// Gets or sets the provider of the customer's own key; null when it has none.
        /// </summary>
        public string? ClientProviderName { get; set; }
    }

    /// <summary>
    /// The account of the edit form (first result set of ActionId 4): the shared columns, the derived status and its reason, the assistant text and the creation date.
    /// </summary>
    public class AICustomerAccountResult: AICustomerStatusResult
    {
        /// <summary>
        /// Gets or sets the default language: en, es or auto.
        /// </summary>
        public string DefaultLanguage { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name the assistant shows.
        /// </summary>
        public string? AssistantName { get; set; }

        /// <summary>
        /// Gets or sets the greeting text.
        /// </summary>
        public string? Greeting { get; set; }

        /// <summary>
        /// Gets or sets the tone of the answers.
        /// </summary>
        public string? Tone { get; set; }

        /// <summary>
        /// Gets or sets the "contact OptionC" text in English.
        /// </summary>
        public string? SupportContactTextEn { get; set; }

        /// <summary>
        /// Gets or sets the "contact OptionC" text in Spanish.
        /// </summary>
        public string? SupportContactTextEs { get; set; }

        /// <summary>
        /// Gets or sets the old single platform key of the account. OBSOLETE since script 051 (the migration turned it into a link, see Keys); it is kept for compatibility and no rule reads it.
        /// </summary>
        public int? PlatformCredentialId { get; set; }

        /// <summary>
        /// Gets or sets the old "platform key as a fallback" switch. OBSOLETE since script 051 and ignored.
        /// </summary>
        public bool FallbackToPlatform { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether every user of the scope may use the assistant.
        /// </summary>
        public bool AllowAllUsers { get; set; }

        /// <summary>
        /// Gets or sets when the account was added.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets when the account was last changed.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// The latest consent record of an AI Customer (second result set of ActionId 4).
    /// </summary>
    public class AICustomerConsentResult
    {
        /// <summary>
        /// Gets or sets the consent identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the data policy version accepted.
        /// </summary>
        public string DataPolicyVersion { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the provider the consent names.
        /// </summary>
        public int? ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string? ProviderName { get; set; }

        /// <summary>
        /// Gets or sets who accepted the policy.
        /// </summary>
        public string AcceptedByName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date it was accepted.
        /// </summary>
        public DateTime AcceptedOn { get; set; }

        /// <summary>
        /// Gets or sets the reference of the written consent.
        /// </summary>
        public string? Reference { get; set; }
    }

    /// <summary>
    /// One key of an AI Customer (the third result set of ActionId 4 and the rows of ActionId 7): an own client key or a linked platform key. The key value is never part of it, only its last four characters.
    /// </summary>
    public class AIAccountKeyResult: AIKeyLimitResult
    {
        /// <summary>
        /// Gets or sets the key identifier (AIAssistant.ApiCredential.Id).
        /// </summary>
        public int KeyId { get; set; }

        /// <summary>
        /// Gets or sets where the key comes from: 1 platform key (linked to the customer), 2 the customer's own client key.
        /// </summary>
        public int Source { get; set; }

        /// <summary>
        /// Gets or sets the provider of the key.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the provider kind: 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAI compatible.
        /// </summary>
        public int ProviderKind { get; set; }

        /// <summary>
        /// Gets or sets the label of the key.
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// Gets or sets the last four characters of the key, for recognition.
        /// </summary>
        public string? Last4 { get; set; }

        /// <summary>
        /// Gets or sets the status of the credential itself: 1 Active, 2 Invalid, 3 Disabled.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the key is switched on for the customer: always true for an own key, the link flag for a platform key (unlinking sets it to false and keeps the row).
        /// </summary>
        public bool IsLinkActive { get; set; }

        /// <summary>
        /// Gets or sets when the key expires.
        /// </summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>
        /// Gets or sets when the key was last checked with the provider.
        /// </summary>
        public DateTime? LastValidatedOn { get; set; }

        /// <summary>
        /// Gets or sets when the key was added.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets how many models the key itself is restricted to; 0 means every model of the provider.
        /// </summary>
        public int ModelCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this is the key used for its provider: when a provider has both an own key and a platform key the own key is used.
        /// </summary>
        public bool UsedForProvider { get; set; }
    }

    /// <summary>
    /// The token limit (the budget of the key itself) of a key of an AI Customer (fourth result set of ActionId 4); the rows are internal budgets of the keys, never created by hand.
    /// </summary>
    public class AICustomerBudgetResult
    {
        /// <summary>
        /// Gets or sets the budget identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets what the budget covers: 1 a key, 2 a parish, 3 a diocese.
        /// </summary>
        public int ScopeType { get; set; }

        /// <summary>
        /// Gets or sets the key, parish or diocese the budget covers.
        /// </summary>
        public int ScopeId { get; set; }

        /// <summary>
        /// Gets or sets which key source the budget counts: 1 platform, 2 client, 3 all.
        /// </summary>
        public int CountsKeySource { get; set; }

        /// <summary>
        /// Gets or sets the period type of the budget.
        /// </summary>
        public int PeriodType { get; set; }

        /// <summary>
        /// Gets or sets the tokens granted every month; null when the budget is prepaid only.
        /// </summary>
        public long? MonthlyAllowance { get; set; }

        /// <summary>
        /// Gets or sets the percentage at which the warning shows.
        /// </summary>
        public int WarnAtPercent { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the assistant stops when the balance is used.
        /// </summary>
        public bool HardStop { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the budget is in force.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the tokens left.
        /// </summary>
        public long BalanceTokens { get; set; }

        /// <summary>
        /// Gets or sets the tokens granted in the current period.
        /// </summary>
        public long PeriodGrantedTokens { get; set; }

        /// <summary>
        /// Gets or sets when the prepaid tokens expire.
        /// </summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>
        /// Gets or sets when the next monthly reset happens.
        /// </summary>
        public DateTime? NextResetOn { get; set; }

        /// <summary>
        /// Gets or sets the percentage of the period's tokens already used.
        /// </summary>
        public decimal? UsedPercent { get; set; }
    }

    /// <summary>
    /// One AI Customer for the edit form: the account, the latest consent, the keys, the budgets and how many users are allowed. Built by the repository from the
    /// six result sets of AIAssistant.usp_TenantAccount_Manage ActionId 4 (the last is the models of the account).
    /// </summary>
    public class AICustomerDetailResult
    {
        /// <summary>
        /// Gets or sets the account.
        /// </summary>
        public AICustomerAccountResult Account { get; set; } = new();

        /// <summary>
        /// Gets or sets the latest consent record; null when none was saved.
        /// </summary>
        public AICustomerConsentResult? Consent { get; set; }

        /// <summary>
        /// Gets or sets the keys of the account: its own client keys (history included) and the platform keys linked to it, the rows of GetAIAccountKeyList.
        /// </summary>
        public List<AIAccountKeyResult> Keys { get; set; } = [];

        /// <summary>
        /// Gets or sets the key limits (budgets) that apply to the account's usable keys.
        /// </summary>
        public List<AICustomerBudgetResult> Budgets { get; set; } = [];

        /// <summary>
        /// Gets or sets how many users are allowed to use the assistant.
        /// </summary>
        public int AllowedUserCount { get; set; }

        /// <summary>
        /// Gets or sets the models staff allowed for the account. An EMPTY list means ALL: every active model of the provider of the account's key.
        /// </summary>
        public List<AICustomerModelResult> Models { get; set; } = [];
    }

    /// <summary>
    /// One model staff allowed for an AI Customer, as the edit form shows it.
    /// </summary>
    public class AICustomerModelResult
    {
        /// <summary>
        /// Gets or sets the model identifier.
        /// </summary>
        public int ModelId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the model.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code the provider API knows the model by.
        /// </summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size: 1 Small, 2 Medium, 3 Large; null when not classified.
        /// </summary>
        public int? SizeTier { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether staff marked this model as the default of the customer.
        /// </summary>
        public bool IsDefault { get; set; }

        /// <summary>
        /// Gets or sets the provider of the model.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the provider.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the model is still active; an inactive model is not used by the chat.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the model is STALE: the customer has a key and the model belongs to a provider the customer has no key for (the key moved to another provider).
        /// A stale model never matches, so it changes nothing in the chat; staff should remove it.
        /// </summary>
        public bool IsStale { get; set; }
    }

    /// <summary>
    /// One active model of the picker of the AI Customers form (AIAssistant.usp_Model_Manage ActionId 6).
    /// </summary>
    public class AIAccountModelOptionResult
    {
        /// <summary>
        /// Gets or sets the model identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the display name of the model.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code the provider API knows the model by.
        /// </summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size: 1 Small, 2 Medium, 3 Large; null when not classified.
        /// </summary>
        public int? SizeTier { get; set; }

        /// <summary>
        /// Gets or sets the provider of the model.
        /// </summary>
        public int ProviderId { get; set; }
    }

    /// <summary>
    /// The negative outcomes of AIAssistant.usp_TenantAccount_Manage ActionId 1 and 2 (the Id of the add result, the RowsAffected of the update result). The old -2 and -5 of the add and -1 of the update
    /// (a chosen platform key that is not a platform key, a model of another provider than the key) are retired with script 051 and never answered; the numbers are not reused.
    /// </summary>
    public static class AICustomerOutcome
    {
        /// <summary>Add: the diocese, or the parish of a parish account, does not exist or is deleted.</summary>
        public const int CustomerNotFound = -1;

        /// <summary>Add: the diocese or parish already has an account (checked inside the insert transaction).</summary>
        public const int AddAlreadyExists = -3;

        /// <summary>Add: a chosen model does not exist or is not active.</summary>
        public const int AddModelInvalid = -4;

        /// <summary>Add: the default model is not one of the chosen models.</summary>
        public const int AddDefaultModelInvalid = -6;

        /// <summary>Update: a chosen model does not exist or is not active.</summary>
        public const int UpdateModelInvalid = -2;

        /// <summary>Update: the account has a usable key and a chosen model is of a provider it has no usable key for.</summary>
        public const int UpdateModelWrongProvider = -3;

        /// <summary>Update: the default model is not one of the chosen models.</summary>
        public const int UpdateDefaultModelInvalid = -4;
    }

    /// <summary>
    /// The outcomes of linking a platform key to an AI customer, switching the link on or off (AIAssistant.usp_TenantAccount_Manage ActionId 8 and 9, the RowsAffected of the result).
    /// A positive value is a success (1 done, 0 nothing to change on a link request); a negative value is a refusal.
    /// </summary>
    public static class AIAccountKeyOutcome
    {
        /// <summary>Link: the platform key was already linked and active (idempotent, nothing written); switch: no such link.</summary>
        public const int Unchanged = 0;

        /// <summary>The account does not exist.</summary>
        public const int AccountNotFound = -1;

        /// <summary>Link: the credential does not exist or is not a platform key (a client key, or one that belongs to an account).</summary>
        public const int NotPlatformKey = -2;

        /// <summary>Link or switch on: the platform key is not Active.</summary>
        public const int KeyNotActive = -3;

        /// <summary>Link or switch on: the provider of the platform key is not active.</summary>
        public const int ProviderNotActive = -4;
    }

    /// <summary>
    /// The reasons behind the status of an AI Customer (the StatusReason column of AIAssistant.usp_TenantAccount_Manage ActionId 4 and 5); the first that applies wins in the order 5, 2, 3, 4. Code 1 (no token budget) is RETIRED: SQL never returns it and the number is not reused.
    /// </summary>
    public static class AICustomerStatusReason
    {
        /// <summary>The account is Active or Warning: no reason.</summary>
        public const int None = 0;

        // 1 is RETIRED (no token budget): SQL never returns it and the number is never reused, so there is no constant for it.

        /// <summary>The account has no usable key (no active own key and no active link to an Active platform key).</summary>
        public const int NoUsableKey = 2;

        /// <summary>The account has usable keys but no allowed active model.</summary>
        public const int NoAllowedModel = 3;

        /// <summary>The token limit of the key that serves the account's default model is used up (the balance of the key limit is below the reserve).</summary>
        public const int KeyLimitReached = 4;

        /// <summary>The account is switched off.</summary>
        public const int Disabled = 5;
    }

    /// <summary>
    /// The outcome of adding an AI Customer: the new identifier, or -1 when the diocese or parish does not exist or is deleted. Mapped by Dapper from
    /// AIAssistant.usp_TenantAccount_Manage (ActionId 1).
    /// </summary>
    public class AICustomerSaveResult
    {
        /// <summary>
        /// Gets or sets the new account identifier, or -1 when the customer does not exist.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The outcome of updating an AI Customer: how many rows changed (0 when the account does not exist). Mapped by Dapper from
    /// AIAssistant.usp_TenantAccount_Manage (ActionId 2).
    /// </summary>
    public class AICustomerUpdateResult
    {
        /// <summary>
        /// Gets or sets the number of rows changed.
        /// </summary>
        public int RowsAffected { get; set; }
    }

    /// <summary>
    /// One candidate user of an AI Customer: a user in the customer's scope and whether they are allowed. Mapped by Dapper from
    /// AIAssistant.usp_TenantUser_Manage (ActionId 5).
    /// </summary>
    public class AICustomerUserResult
    {
        /// <summary>
        /// Gets or sets the user identifier (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the full name of the user.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the email of the user.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the user.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets the parish of the user; null for a diocese user.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string? ParishName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user may use the assistant.
        /// </summary>
        public bool IsAllowed { get; set; }

        /// <summary>
        /// Gets or sets the language the user chats in; null uses the account default.
        /// </summary>
        public string? Language { get; set; }
    }
}
