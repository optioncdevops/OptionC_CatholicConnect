namespace CatholicConnect.AIAssistant.Application.Services.AICustomer
{
    /// <summary>
    /// The sentence that explains the status of an AI Customer: the API writes it from the message catalog, the screen shows it unchanged. Used by the list and by the detail.
    /// </summary>
    public static class AICustomerStatusReasonTexts
    {
        /// <summary>
        /// Returns the sentence for a status reason code.
        /// </summary>
        /// <param name="statusReason">The StatusReason column (AICustomerStatusReason): 0 none, 1 retired (never returned), 2 no usable key, 3 no allowed model, 4 the token limit of the key is reached, 5 disabled.</param>
        /// <returns>The sentence in sentence case; an empty text for 0 (an Active or Warning account) or an unknown code.</returns>
        public static string GetText(int statusReason)
        {
            return statusReason switch
            {
                AICustomerStatusReason.NoUsableKey => AICustomerMessages.StatusReasonNoUsableKey,
                AICustomerStatusReason.NoAllowedModel => AICustomerMessages.StatusReasonNoAllowedModel,
                AICustomerStatusReason.KeyLimitReached => AICustomerMessages.StatusReasonKeyLimitReached,
                AICustomerStatusReason.Disabled => AICustomerMessages.StatusReasonDisabled,
                _ => string.Empty
            };
        }
    }
}
