namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Customer Report actions: the validation messages that are not shared with the AI Usage report (the date messages are AIUsageMessages, the kind of customer is
    /// AICustomerMessages.TenantTypeInvalid). Sentence case.
    /// </summary>
    public static class AICustomerReportMessages
    {
        /// <summary>The usage filter is not 1 or 2.</summary>
        public const string UsageInvalid = "Select a valid usage filter.";
    }

    /// <summary>
    /// Log templates written by the AI Customer Report service. None of them carries chat text.
    /// </summary>
    public static class AICustomerReportLogMessages
    {
        /// <summary>Reading the AI Customer Report failed; the argument is the user.</summary>
        public const string GetReportFailed = "Reading the AI customer report failed for user {UserId}.";
    }
}
