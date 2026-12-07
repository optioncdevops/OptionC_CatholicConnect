namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomer
{
    /// <summary>
    /// The key of one AI Customer account: the identifier only. Bound from the query string of AICustomerController.GetAICustomerById.
    /// </summary>
    public class AICustomerKeyDTO
    {
        /// <summary>
        /// Gets or sets the account identifier (AIAssistant.TenantAiAccount.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The settings of an AI Customer that the add and the edit form share: the switch, the assistant text, the key mode and the consent record.
    /// The creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    public class AICustomerBaseDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the assistant is switched on for the customer.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a diocese account also serves the parishes of the diocese that have no account of their own (ignored for a parish account).
        /// </summary>
        public bool ApplyToChildParishes { get; set; }

        /// <summary>
        /// Gets or sets the default language: en, es or auto.
        /// </summary>
        public string DefaultLanguage { get; set; } = AIAssistantLanguage.Auto;

        /// <summary>
        /// Gets or sets the name the assistant shows; empty uses the default name.
        /// </summary>
        public string? AssistantName { get; set; }

        /// <summary>
        /// Gets or sets the greeting text; empty uses the default greeting.
        /// </summary>
        public string? Greeting { get; set; }

        /// <summary>
        /// Gets or sets the tone of the answers; empty uses the default tone.
        /// </summary>
        public string? Tone { get; set; }

        /// <summary>
        /// Gets or sets the "contact OptionC" text shown in English when a limit blocks the assistant.
        /// </summary>
        public string? SupportContactTextEn { get; set; }

        /// <summary>
        /// Gets or sets the "contact OptionC" text shown in Spanish when a limit blocks the assistant.
        /// </summary>
        public string? SupportContactTextEs { get; set; }

        /// <summary>
        /// Gets or sets which key the account uses: 1 platform key (bought by OptionC), 2 client key (given by the customer).
        /// </summary>
        public int KeyMode { get; set; } = AIAssistantKeyMode.Platform;

        /// <summary>
        /// Gets or sets the platform key the account uses (AIAssistant.ApiCredential.Id); null for a client key.
        /// </summary>
        public int? PlatformCredentialId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the platform key is used when the client key fails.
        /// </summary>
        public bool FallbackToPlatform { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether every user of the scope may use the assistant (otherwise only the users picked on the Users page).
        /// </summary>
        public bool AllowAllUsers { get; set; }

        /// <summary>
        /// Gets or sets the version of the data policy the customer accepted; the three consent fields are saved together or not at all.
        /// </summary>
        public string? DataPolicyVersion { get; set; }

        /// <summary>
        /// Gets or sets the provider the consent names (AIAssistant.Provider.Id).
        /// </summary>
        public int? ConsentProviderId { get; set; }

        /// <summary>
        /// Gets or sets the name of the person who accepted the data policy for the customer.
        /// </summary>
        public string? AcceptedByName { get; set; }

        /// <summary>
        /// Gets or sets the date the data policy was accepted.
        /// </summary>
        public DateTime? AcceptedOn { get; set; }

        /// <summary>
        /// Gets or sets the reference of the written consent (a letter or ticket number).
        /// </summary>
        public string? ConsentReference { get; set; }
    }

    /// <summary>
    /// Input DTO to add an AI Customer: the shared settings plus who the customer is. Bound from the JSON body of AICustomerController.SaveAICustomer.
    /// A parish account takes its diocese from the parish (the procedure), so DioceseId is used only for a diocese account.
    /// </summary>
    public class AICustomerDTO: AICustomerBaseDTO
    {
        /// <summary>
        /// Gets or sets the kind of customer: 1 diocese, 2 parish.
        /// </summary>
        public int TenantType { get; set; }

        /// <summary>
        /// Gets or sets the diocese of a diocese account (dbo.Diocese.Id).
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the parish of a parish account (dbo.Parish.Id).
        /// </summary>
        public int? ParishId { get; set; }
    }

    /// <summary>
    /// Input DTO to update an AI Customer: the shared settings plus the identifier. Bound from the JSON body of AICustomerController.UpdateAICustomer.
    /// Who the customer is (diocese or parish) never changes.
    /// </summary>
    public class AICustomerUpdateDTO: AICustomerBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the account to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the AI Customers list: paging, search (the start of the diocese or parish name), sort (TenantName, BalanceTokens, UpdatedAt) and filters.
    /// Bound from the query string of AICustomerController.GetAICustomerList.
    /// </summary>
    public class AICustomerQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind filter: 1 diocese, 2 parish; null for both.
        /// </summary>
        public int? TenantType { get; set; }

        /// <summary>
        /// Gets or sets the diocese filter; null for every diocese.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the switch filter; null for both.
        /// </summary>
        public bool? IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets the status filter: 1 Active, 2 Warning, 3 Blocked, 4 Disabled; null for all.
        /// </summary>
        public int? Status { get; set; }
    }

    /// <summary>
    /// The values the AI Customer forms may take for a language (the DefaultLanguage column).
    /// </summary>
    public static class AIAssistantLanguage
    {
        /// <summary>English.</summary>
        public const string English = "en";

        /// <summary>Spanish.</summary>
        public const string Spanish = "es";

        /// <summary>The language of the user's browser or profile.</summary>
        public const string Auto = "auto";
    }

    /// <summary>
    /// The values of the KeyMode column of an AI Customer.
    /// </summary>
    public static class AIAssistantKeyMode
    {
        /// <summary>The platform key, bought by OptionC.</summary>
        public const int Platform = 1;

        /// <summary>The client key, given by the customer.</summary>
        public const int Client = 2;
    }

    /// <summary>
    /// The values of the TenantType column of an AI Customer.
    /// </summary>
    public static class AIAssistantTenantType
    {
        /// <summary>A diocese account.</summary>
        public const int Diocese = 1;

        /// <summary>A parish account.</summary>
        public const int Parish = 2;
    }
}
