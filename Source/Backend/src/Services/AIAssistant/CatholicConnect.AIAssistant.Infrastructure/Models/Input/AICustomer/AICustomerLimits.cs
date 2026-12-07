namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomer
{
    /// <summary>
    /// The column lengths of AIAssistant.TenantAiAccount and AIAssistant.TenantConsent: the validators refuse a longer value and the repository sizes its parameters with them.
    /// </summary>
    public static class AICustomerLimits
    {
        /// <summary>The longest default language text (en, es or auto).</summary>
        public const int LanguageMaxLength = 10;

        /// <summary>The longest assistant name.</summary>
        public const int AssistantNameMaxLength = 100;

        /// <summary>The longest greeting.</summary>
        public const int GreetingMaxLength = 500;

        /// <summary>The longest tone text.</summary>
        public const int ToneMaxLength = 50;

        /// <summary>The longest "contact OptionC" text, English or Spanish.</summary>
        public const int SupportTextMaxLength = 500;

        /// <summary>The longest data policy version.</summary>
        public const int DataPolicyVersionMaxLength = 50;

        /// <summary>The longest name of the person who accepted the policy.</summary>
        public const int AcceptedByNameMaxLength = 200;

        /// <summary>The longest consent reference.</summary>
        public const int ConsentReferenceMaxLength = 200;

        /// <summary>The lowest status of the list filter (1 Active).</summary>
        public const int StatusMin = 1;

        /// <summary>The highest status of the list filter (4 Disabled).</summary>
        public const int StatusMax = 4;

        /// <summary>The longest list of user ids one request may send to replace the allowed set.</summary>
        public const int MaxUsersPerRequest = 5000;
    }
}
