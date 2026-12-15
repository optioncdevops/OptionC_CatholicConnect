namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIQuestion
{
    /// <summary>
    /// The columns every asked-question output shows. Mapped by Dapper from AIAssistant.usp_QuestionStat_Manage (ActionId 4 and 5). The row holds no user, account or organization.
    /// </summary>
    public class AIQuestionBaseResult
    {
        /// <summary>
        /// Gets or sets the question statistic identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the portal the question was asked in.
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the page the question was asked on; null when it was asked on no page or on a page that is not in the Published catalog.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the language the question was asked in, en or es.
        /// </summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sample of the question as asked; null when none was kept or the retention job cleared it.
        /// </summary>
        public string? SampleQuestion { get; set; }

        /// <summary>
        /// Gets or sets how many times the question was asked (the model answers plus the FAQ answers).
        /// </summary>
        public long AskCount { get; set; }

        /// <summary>
        /// Gets or sets how many times the model answered it.
        /// </summary>
        public long ModelAnswerCount { get; set; }

        /// <summary>
        /// Gets or sets how many times the FAQ answered it, with no model call.
        /// </summary>
        public long FaqHitCount { get; set; }

        /// <summary>
        /// Gets or sets how many thumbs up the answers of this question received (one per user and answer).
        /// </summary>
        public long ThumbsUpCount { get; set; }

        /// <summary>
        /// Gets or sets how many thumbs down the answers of this question received (one per user and answer).
        /// </summary>
        public long ThumbsDownCount { get; set; }

        /// <summary>
        /// Gets or sets when it was first asked (UTC).
        /// </summary>
        public DateTime FirstAskedAt { get; set; }

        /// <summary>
        /// Gets or sets when it was last asked (UTC).
        /// </summary>
        public DateTime LastAskedAt { get; set; }

        /// <summary>
        /// Gets or sets the Draft FAQ entry made from the question; null when none was.
        /// </summary>
        public int? PromotedFaqId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether staff hid the question from the top list.
        /// </summary>
        public bool IsDismissed { get; set; }
    }

    /// <summary>
    /// One row of the top questions list: the columns a grid shows. Mapped by Dapper from AIAssistant.usp_QuestionStat_Manage (ActionId 5).
    /// </summary>
    public class AIQuestionListResult: AIQuestionBaseResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether a model answer is kept as a sample (read it with the detail).
        /// </summary>
        public bool HasSampleAnswer { get; set; }
    }

    /// <summary>
    /// One asked question with its sample answer. Mapped by Dapper from AIAssistant.usp_QuestionStat_Manage (ActionId 4).
    /// </summary>
    public class AIQuestionResult: AIQuestionBaseResult
    {
        /// <summary>
        /// Gets or sets the latest allowed model answer kept as a sample; null when none is kept or the retention job cleared it.
        /// </summary>
        public string? SampleAnswer { get; set; }

        /// <summary>
        /// Gets or sets the staff user who dismissed the question; null when it is not dismissed.
        /// </summary>
        public int? DismissedBy { get; set; }

        /// <summary>
        /// Gets or sets when the question was dismissed (UTC); null when it is not dismissed.
        /// </summary>
        public DateTime? DismissedAt { get; set; }
    }

    /// <summary>
    /// The statistic row that recorded an asked question (usp_QuestionStat_Manage ActionId 1).
    /// </summary>
    public class AIQuestionRecordResult
    {
        /// <summary>Gets or sets the statistic row, or -1 when the key was not valid and nothing was written.</summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// What the record of one rating changed (usp_QuestionStat_Manage ActionId 7).
    /// </summary>
    public class AIQuestionFeedbackResult
    {
        /// <summary>Gets or sets the number of question statistic rows whose counters moved (0 or 1; 0 when the question was not counted).</summary>
        public int StatRowsUpdated { get; set; }

        /// <summary>Gets or sets the number of FAQ entries whose counters moved (0 or 1).</summary>
        public int FaqRowsUpdated { get; set; }

        /// <summary>Gets or sets 1 when this call moved the FAQ entry to Needs Review because of a thumbs down.</summary>
        public int FaqFlagged { get; set; }
    }
}
