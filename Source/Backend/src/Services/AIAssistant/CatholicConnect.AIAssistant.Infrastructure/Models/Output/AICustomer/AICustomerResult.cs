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
        /// Gets or sets a value indicating whether a diocese account also serves the parishes of the diocese that have no account of their own.
        /// </summary>
        public bool ApplyToChildParishes { get; set; }

        /// <summary>
        /// Gets or sets which key the account uses: 1 platform key, 2 client key.
        /// </summary>
        public int KeyMode { get; set; }
    }

    /// <summary>
    /// One row of the AI Customers list. Mapped by Dapper from AIAssistant.usp_TenantAccount_Manage (ActionId 5).
    /// </summary>
    public class AICustomerItemResult: AICustomerBaseResult
    {
        /// <summary>
        /// Gets or sets the token balance of the account's own budget; null when the account has no budget.
        /// </summary>
        public long? BalanceTokens { get; set; }

        /// <summary>
        /// Gets or sets the tokens granted in the current period; null when the account has no budget.
        /// </summary>
        public long? PeriodGrantedTokens { get; set; }

        /// <summary>
        /// Gets or sets the percentage of the period's tokens already used; null when nothing was granted.
        /// </summary>
        public decimal? UsedPercent { get; set; }

        /// <summary>
        /// Gets or sets the derived status: 1 Active, 2 Warning, 3 Blocked, 4 Disabled.
        /// </summary>
        public int Status { get; set; }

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
    /// The account of the edit form (first result set of ActionId 4): the shared columns plus the assistant text, the key and the creation date.
    /// </summary>
    public class AICustomerAccountResult: AICustomerBaseResult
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
        /// Gets or sets the platform key the account uses.
        /// </summary>
        public int? PlatformCredentialId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the platform key is used when the client key fails.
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
    /// One key of an AI Customer (third result set of ActionId 4); the key value is never part of it, only its last four characters.
    /// </summary>
    public class AICustomerKeyResult
    {
        /// <summary>
        /// Gets or sets the key identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the provider of the key.
        /// </summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets where the key comes from: 1 platform, 2 client.
        /// </summary>
        public int Source { get; set; }

        /// <summary>
        /// Gets or sets the label of the key.
        /// </summary>
        public string? Label { get; set; }

        /// <summary>
        /// Gets or sets the last four characters of the key, for recognition.
        /// </summary>
        public string? Last4 { get; set; }

        /// <summary>
        /// Gets or sets the base URL of an OpenAI-compatible provider.
        /// </summary>
        public string? BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets the status of the key.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets when the key was last checked with the provider.
        /// </summary>
        public DateTime? LastValidatedOn { get; set; }

        /// <summary>
        /// Gets or sets when the key expires.
        /// </summary>
        public DateTime? ExpiresOn { get; set; }
    }

    /// <summary>
    /// One token budget that applies to an AI Customer (fourth result set of ActionId 4).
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
    /// five result sets of AIAssistant.usp_TenantAccount_Manage ActionId 4.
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
        /// Gets or sets the keys of the account.
        /// </summary>
        public List<AICustomerKeyResult> Keys { get; set; } = [];

        /// <summary>
        /// Gets or sets the budgets that apply to the account.
        /// </summary>
        public List<AICustomerBudgetResult> Budgets { get; set; } = [];

        /// <summary>
        /// Gets or sets how many users are allowed to use the assistant.
        /// </summary>
        public int AllowedUserCount { get; set; }
    }

    /// <summary>
    /// The negative outcomes of AIAssistant.usp_TenantAccount_Manage ActionId 1 and 2 (the Id of the add result, the RowsAffected of the update result).
    /// </summary>
    public static class AICustomerOutcome
    {
        /// <summary>Add: the diocese, or the parish of a parish account, does not exist or is deleted.</summary>
        public const int CustomerNotFound = -1;

        /// <summary>Add: the chosen platform key is not a platform key (it is a client key of an account, or does not exist).</summary>
        public const int AddPlatformKeyInvalid = -2;

        /// <summary>Add: the diocese or parish already has an account (checked inside the insert transaction).</summary>
        public const int AddAlreadyExists = -3;

        /// <summary>Update: the chosen platform key is not a platform key.</summary>
        public const int UpdatePlatformKeyInvalid = -1;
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
