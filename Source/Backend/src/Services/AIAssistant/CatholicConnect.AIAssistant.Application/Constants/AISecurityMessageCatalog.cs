namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Security page (the blocked chat requests): the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AISecurityMessages
    {
        /// <summary>The security event identifier is missing or not positive.</summary>
        public const string IdRequired = "Select the blocked request.";

        /// <summary>The portal is not diocese or parish.</summary>
        public const string PortalInvalid = "Select a valid portal.";

        /// <summary>The category is not one of the categories of a blocked request.</summary>
        public const string CategoryInvalid = "Select a valid category.";

        /// <summary>The severity is not Low, Medium or High.</summary>
        public const string SeverityInvalid = "Select a valid severity.";

        /// <summary>The first day of the range is after the last day.</summary>
        public const string DateRangeInvalid = "The first date must not be after the last date.";

        /// <summary>The review note is longer than the column.</summary>
        public const string NoteTooLong = "The note must not be longer than 300 characters.";

        /// <summary>The security event does not exist.</summary>
        public const string EventNotFound = "The blocked request was not found.";

        /// <summary>The review wrote nothing because the event already was in that state with the same note.</summary>
        public const string NoChange = "The blocked request is already in this state.";
    }

    /// <summary>
    /// Log templates written by the security event services (the staff page and the retention job). None of them carries message text.
    /// </summary>
    public static class AISecurityLogMessages
    {
        /// <summary>Reading the blocked request list failed; the argument is the user.</summary>
        public const string GetEventsFailed = "Reading the AI blocked requests failed for user {UserId}.";

        /// <summary>Reading the blocked request summary failed; the argument is the user.</summary>
        public const string GetSummaryFailed = "Reading the AI blocked request summary failed for user {UserId}.";

        /// <summary>Reviewing a blocked request failed; the arguments are the event and the user.</summary>
        public const string ReviewFailed = "Reviewing AI security event {EventId} failed for user {UserId}.";
    }
}
