namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Feedback report actions: the validation messages that are not shared with other pages (the date messages are AIUsageMessages, the kind of customer is
    /// AICustomerMessages.TenantTypeInvalid, the portal is AISecurityMessages.PortalInvalid). Sentence case.
    /// </summary>
    public static class AIFeedbackMessages
    {
        /// <summary>The rating filter is not 1 or 2.</summary>
        public const string RatingInvalid = "Select a valid rating.";

        /// <summary>The learning status filter is not 1, 2 or 3.</summary>
        public const string StatusInvalid = "Select a valid status.";
    }

    /// <summary>
    /// Log templates written by the AI Feedback service and by the learning from a rating. None of them carries chat text.
    /// </summary>
    public static class AIFeedbackLogMessages
    {
        /// <summary>Reading the AI Feedback summary failed; the argument is the user.</summary>
        public const string GetSummaryFailed = "Reading the AI feedback summary failed for user {UserId}.";

        /// <summary>Reading the AI Feedback list failed; the argument is the user.</summary>
        public const string GetListFailed = "Reading the AI feedback list failed for user {UserId}.";

        /// <summary>Reading the AI Feedback question list failed; the argument is the user.</summary>
        public const string GetQuestionListFailed = "Reading the AI feedback question list failed for user {UserId}.";

        /// <summary>The question behind a rated answer was not found (no user message before it, or not the user's own answer), so the statistics did not move; the rating was saved. The arguments are the message and the user.</summary>
        public const string QuestionNotFound = "The question behind the rated message {MessageId} was not found for user {UserId}; the rating was saved.";

        /// <summary>Recording a rating in the question statistics failed; the rating itself was saved. The arguments are the user and the message.</summary>
        public const string RecordLearningFailed = "Recording the rating of message {MessageId} in the question statistics failed for user {UserId}; the rating was saved.";
    }
}
