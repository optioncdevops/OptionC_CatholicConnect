namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the usage report actions of the AI Usage page: the validation messages. Sentence case.
    /// </summary>
    public static class AIUsageMessages
    {
        /// <summary>The first day is after the last day.</summary>
        public const string DateRangeInvalid = "The start date must not be after the end date.";

        /// <summary>The summary needs both the start and the end date.</summary>
        public const string DateRangeRequired = "Select the start and end dates.";

        /// <summary>The date range is longer than the limit.</summary>
        public const string DateRangeTooLong = "The date range is too long.";

        /// <summary>A date is outside the years the report accepts.</summary>
        public const string DateOutOfRange = "The date is out of range.";

        /// <summary>The status filter is not 1, 2 or 3.</summary>
        public const string StatusInvalid = "Select a valid status.";

        /// <summary>An identifier filter is not positive.</summary>
        public const string FilterIdInvalid = "The filter is not valid.";
    }

    /// <summary>
    /// Log templates written by the usage service. None of them carries chat text.
    /// </summary>
    public static class AIUsageLogMessages
    {
        /// <summary>Reading the usage list failed; the argument is the user.</summary>
        public const string GetUsageFailed = "Reading the AI usage list failed for user {UserId}.";

        /// <summary>Reading the usage summary failed; the argument is the user.</summary>
        public const string GetSummaryFailed = "Reading the AI usage summary failed for user {UserId}.";
    }
}
