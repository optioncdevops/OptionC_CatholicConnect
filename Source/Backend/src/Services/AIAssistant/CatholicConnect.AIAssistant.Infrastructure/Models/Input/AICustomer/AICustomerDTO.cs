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
        /// Gets or sets the obsolete "apply to child parishes" flag. It is accepted so the contract stays stable and is IGNORED: a parish user is served only by the account of their own parish and a diocese user only by the diocese account; the value is never sent to the database.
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
        /// Gets or sets the old single-key switch (1 platform key, 2 client key). OBSOLETE and IGNORED since script 051: it is still accepted so an older client does not break, but it changes nothing:
        /// a customer now holds many keys (its own client keys and linked platform keys, see AICustomerController.GetAIAccountKeyList) and the key is chosen per model.
        /// </summary>
        public int KeyMode { get; set; } = AIAssistantKeyMode.Platform;

        /// <summary>
        /// Gets or sets the old single platform key of the customer. OBSOLETE and IGNORED since script 051: link a platform key with AICustomerController.AddAIAccountPlatformKey instead.
        /// </summary>
        public int? PlatformCredentialId { get; set; }

        /// <summary>
        /// Gets or sets the old "use the platform key when the client key fails" switch. OBSOLETE and IGNORED since script 051: a customer simply has every usable key, and for a provider that has both an own key and a platform key the own key is used.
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

        /// <summary>
        /// Gets or sets the models this customer may use. Null leaves the saved models as they are (an older client that does not send the field changes nothing); an empty list means ALL: every active model
        /// of every provider the customer has a usable key for; ids restrict the customer to exactly those models. A model must be active; when the customer already has a usable key, a model must be of a provider it has a
        /// usable key for (otherwise 422); when it has no key yet the models are accepted as they are (the Add page saves models and keys in one visit) and checked again at chat time.
        /// </summary>
        public int[]? ModelIds { get; set; }

        /// <summary>
        /// Gets or sets the default model of the customer: one of <see cref="ModelIds"/>. Null marks none, and the platform picks the default (the setting DefaultModelCode, else the smallest size).
        /// It is only used together with a non-empty list of models.
        /// </summary>
        public int? DefaultModelId { get; set; }
    }

    /// <summary>
    /// Query DTO of the model picker of the AI Customers form. Bound from the query string of AICustomerController.GetAIAccountModelOptionList.
    /// </summary>
    public class AIAccountModelOptionQueryDTO
    {
        /// <summary>
        /// Gets or sets the AI customer whose key providers decide the models listed (the providers of its usable keys, own and platform); null when the account does not exist yet. Ignored when a provider or a provider list is given.
        /// </summary>
        public int? AccountId { get; set; }

        /// <summary>
        /// Gets or sets the provider whose active models are listed; null lists the models of ProviderIds, else of the providers of the account's keys, or of every provider when no account is given either. Wins over ProviderIds.
        /// </summary>
        public int? ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the providers whose active models are listed, as a comma separated list of ids (at most 20, for example "2,5"), so the screen can list the models of several providers at once; null or empty means no provider list.
        /// </summary>
        public string? ProviderIds { get; set; }
    }

    /// <summary>
    /// Query DTO of the key list of one AI customer. Bound from the query string of AICustomerController.GetAIAccountKeyList.
    /// </summary>
    public class AIAccountKeyQueryDTO
    {
        /// <summary>
        /// Gets or sets the AI customer account whose keys are listed (AIAssistant.TenantAiAccount.Id); required.
        /// </summary>
        public int AccountId { get; set; }
    }

    /// <summary>
    /// Input DTO to link a platform key to an AI customer: a platform key is shared by customers, so each customer needs its own assignment. Bound from the JSON body of AICustomerController.AddAIAccountPlatformKey.
    /// The signed-in staff user is the creator, never a value of the request. Only a platform key (Source 1) that is Active, with an active provider, can be linked.
    /// </summary>
    public class AIAccountPlatformKeyDTO
    {
        /// <summary>
        /// Gets or sets the AI customer account the key is linked to (AIAssistant.TenantAiAccount.Id).
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the platform key to link (AIAssistant.ApiCredential.Id of a Source 1 credential).
        /// </summary>
        public int CredentialId { get; set; }
    }

    /// <summary>
    /// Input DTO to switch the link of a platform key on or off for an AI customer (unlinking never deletes the link row). Bound from the JSON body of AICustomerController.UpdateAIAccountPlatformKey.
    /// </summary>
    public class AIAccountPlatformKeyUpdateDTO: AIAccountPlatformKeyDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the link is active: true switches it on (the key must still be Active), false unlinks the key from the customer.
        /// </summary>
        public bool IsActive { get; set; }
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
