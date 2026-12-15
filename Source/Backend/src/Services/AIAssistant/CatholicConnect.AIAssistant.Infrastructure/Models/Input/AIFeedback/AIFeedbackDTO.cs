namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIFeedback
{
    /// <summary>
    /// Query DTO of the AI Feedback summary. Bound from the query string of AIFeedbackController.GetAIFeedbackSummary. Both days are required (the last day is included); the portal is diocese or parish.
    /// </summary>
    public class AIFeedbackSummaryQueryDTO
    {
        /// <summary>
        /// Gets or sets the first day of the range (inclusive).
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day of the range (inclusive).
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the kind of customer filter: 1 diocese, 2 parish; null for both.
        /// </summary>
        public int? TenantType { get; set; }

        /// <summary>
        /// Gets or sets the portal filter: diocese or parish; null for both.
        /// </summary>
        public string? Portal { get; set; }
    }

    /// <summary>
    /// Query DTO of the AI Feedback ratings list. Bound from the query string of AIFeedbackController.GetAIFeedbackList. The date range (both days required, the last day included) and the paging columns
    /// come from AIUsageRangeDTO. The search text is a prefix of the customer name. Sort columns: CreatedAt (the default, newest first), CustomerName and Rating.
    /// </summary>
    public class AIFeedbackListQueryDTO: AIUsageRangeDTO
    {
        /// <summary>
        /// Gets or sets the rating filter: 1 thumbs up, 2 thumbs down; null for both.
        /// </summary>
        public int? Rating { get; set; }

        /// <summary>
        /// Gets or sets the kind of customer filter: 1 diocese, 2 parish; null for both.
        /// </summary>
        public int? TenantType { get; set; }

        /// <summary>
        /// Gets or sets the portal filter: diocese or parish; null for both.
        /// </summary>
        public string? Portal { get; set; }

        /// <summary>
        /// Gets or sets the filter on the typed reason: true only the ratings with a reason, false only those without; null for all.
        /// </summary>
        public bool? WithComment { get; set; }
    }

    /// <summary>
    /// Query DTO of the AI Feedback question list (the questions the thumbs touched). Bound from the query string of AIFeedbackController.GetAIFeedbackQuestionList. The search text is a prefix of the
    /// sample question. Sort columns: LastAskedAt (the default, newest first), ThumbsDownCount, ThumbsUpCount and AskCount.
    /// </summary>
    public class AIFeedbackQuestionListQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the portal filter: diocese or parish; null for both.
        /// </summary>
        public string? Portal { get; set; }

        /// <summary>
        /// Gets or sets the learning status filter: 1 learned, 2 blocked, 3 waiting; null for all.
        /// </summary>
        public int? Status { get; set; }
    }

    /// <summary>
    /// The learning status of a question the thumbs touched.
    /// </summary>
    public static class AIFeedbackQuestionStatus
    {
        /// <summary>A FAQ entry was made from the question.</summary>
        public const int Learned = 1;

        /// <summary>Not learned, and more thumbs down than up: it is never learned by itself.</summary>
        public const int Blocked = 2;

        /// <summary>Not learned yet: it waits for more asks or more thumbs up.</summary>
        public const int Waiting = 3;
    }

    /// <summary>
    /// The rating values of an answer.
    /// </summary>
    public static class AIFeedbackRating
    {
        /// <summary>Helpful (thumbs up).</summary>
        public const int Up = 1;

        /// <summary>Not helpful (thumbs down).</summary>
        public const int Down = 2;
    }

    /// <summary>
    /// The limits of the AI Feedback queries.
    /// </summary>
    public static class AIFeedbackLimits
    {
        /// <summary>The sort columns of the ratings list (the whitelist of AIAssistant.usp_Feedback_Manage ActionId 2).</summary>
        public static readonly IReadOnlyCollection<string> ListSortColumns = ["CreatedAt", "CustomerName", "Rating"];

        /// <summary>The sort columns of the question list (the whitelist of AIAssistant.usp_Feedback_Manage ActionId 3).</summary>
        public static readonly IReadOnlyCollection<string> QuestionSortColumns = ["LastAskedAt", "ThumbsDownCount", "ThumbsUpCount", "AskCount"];
    }
}
