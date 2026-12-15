namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIFeedback
{
    /// <summary>
    /// The thumbs of one portal in the AI Feedback summary. Mapped by Dapper from AIAssistant.usp_Feedback_Manage (ActionId 1, second result set).
    /// </summary>
    public class AIFeedbackPortalResult
    {
        /// <summary>Gets or sets the portal: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the thumbs up of that portal in the range.</summary>
        public long ThumbsUp { get; set; }

        /// <summary>Gets or sets the thumbs down of that portal in the range.</summary>
        public long ThumbsDown { get; set; }
    }

    /// <summary>
    /// The AI Feedback summary: the ratings of a date range and what the feedback taught the FAQ. Mapped by Dapper from AIAssistant.usp_Feedback_Manage (ActionId 1, first result set), with the portals
    /// read from the second.
    /// </summary>
    public class AIFeedbackSummaryResult
    {
        /// <summary>Gets or sets the number of ratings in the range.</summary>
        public long TotalRatings { get; set; }

        /// <summary>Gets or sets the thumbs up.</summary>
        public long ThumbsUp { get; set; }

        /// <summary>Gets or sets the thumbs down.</summary>
        public long ThumbsDown { get; set; }

        /// <summary>Gets or sets the share of thumbs up, between 0 and 1; null when there is no rating.</summary>
        public decimal? HelpfulRatio { get; set; }

        /// <summary>Gets or sets the number of ratings that carry a typed reason.</summary>
        public long WithCommentCount { get; set; }

        /// <summary>Gets or sets the number of questions already made a FAQ entry that hold at least one thumbs up (the current state, not limited by the range).</summary>
        public long LearnedFromFeedbackCount { get; set; }

        /// <summary>Gets or sets the number of FAQ entries a thumbs down moved to Needs Review and that are still there (the current state, not limited by the range).</summary>
        public long FlaggedFaqCount { get; set; }

        /// <summary>Gets or sets the thumbs of each portal that has ratings.</summary>
        public List<AIFeedbackPortalResult> ByPortal { get; set; } = [];
    }

    /// <summary>
    /// One rating of the AI Feedback list. Mapped by Dapper from AIAssistant.usp_Feedback_Manage (ActionId 2). It never holds the question or the answer of the chat: the comment is the plain reason the user
    /// typed with a thumbs down.
    /// </summary>
    public class AIFeedbackListResult
    {
        /// <summary>Gets or sets the rating identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets when the rating was first given (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the current rating: 1 thumbs up, 2 thumbs down.</summary>
        public int Rating { get; set; }

        /// <summary>Gets or sets the reason the user typed with a thumbs down; null when none.</summary>
        public string? Comment { get; set; }

        /// <summary>Gets or sets the portal of the customer: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the page the answer was given on; null when not known.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the kind of customer: 1 diocese, 2 parish.</summary>
        public int TenantType { get; set; }

        /// <summary>Gets or sets the name of the customer.</summary>
        public string? CustomerName { get; set; }

        /// <summary>Gets or sets the name of the user who rated.</summary>
        public string? UserName { get; set; }

        /// <summary>Gets or sets where the answer came from: 1 a model call, 2 the FAQ.</summary>
        public int AnswerSource { get; set; }

        /// <summary>Gets or sets the FAQ entry the answer came from; null for a model answer.</summary>
        public int? FaqEntryId { get; set; }
    }

    /// <summary>
    /// One question the thumbs touched. Mapped by Dapper from AIAssistant.usp_Feedback_Manage (ActionId 3). The samples are the screened, tenant-agnostic texts of the question statistic (cleared by the
    /// retention job).
    /// </summary>
    public class AIFeedbackQuestionResult
    {
        /// <summary>Gets or sets the question statistic identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the portal: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the page the question was asked on; null for no page.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language: en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the screened sample question; null once the retention job cleared it.</summary>
        public string? SampleQuestion { get; set; }

        /// <summary>Gets or sets the latest allowed sample answer; null once the retention job cleared it.</summary>
        public string? SampleAnswer { get; set; }

        /// <summary>Gets or sets the number of times the question was asked.</summary>
        public long AskCount { get; set; }

        /// <summary>Gets or sets the thumbs up of the question's answers.</summary>
        public long ThumbsUpCount { get; set; }

        /// <summary>Gets or sets the thumbs down of the question's answers.</summary>
        public long ThumbsDownCount { get; set; }

        /// <summary>Gets or sets the learning status: 1 learned, 2 blocked, 3 waiting.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the FAQ entry made from the question; null when none.</summary>
        public int? PromotedFaqId { get; set; }

        /// <summary>Gets or sets when the question was last asked (UTC).</summary>
        public DateTime LastAskedAt { get; set; }
    }
}
