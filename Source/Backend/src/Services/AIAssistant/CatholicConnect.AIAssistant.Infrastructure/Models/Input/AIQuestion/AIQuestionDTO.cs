namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIQuestion
{
    /// <summary>
    /// Query DTO of the top questions list. Bound from the query string of AIQuestionController.GetAIQuestionList. The search text is a prefix of the sample question. Sort columns: AskCount (the
    /// default, highest first), LastAskedAt, FaqHitCount and ModelAnswerCount. Dismissed rows are hidden unless IncludeDismissed is true.
    /// </summary>
    public class AIQuestionQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the portal filter (diocese, parish, ...); null for all.
        /// </summary>
        public string? PortalCode { get; set; }

        /// <summary>
        /// Gets or sets the page filter (the questions asked on exactly this route); null for all.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the language filter, en or es; null for all.
        /// </summary>
        public string? Language { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the questions with no FAQ entry made from them are listed; null or false lists all.
        /// </summary>
        public bool? NotPromoted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the dismissed questions are listed too; null or false hides them.
        /// </summary>
        public bool? IncludeDismissed { get; set; }
    }

    /// <summary>
    /// The identifier of one asked question. Bound from the query string of AIQuestionController.GetAIQuestionById and from the JSON body of PromoteAIQuestion.
    /// </summary>
    public class AIQuestionIdDTO
    {
        /// <summary>
        /// Gets or sets the question statistic identifier.
        /// </summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// Input DTO to hide an asked question from the top list, or show it again. Bound from the JSON body of AIQuestionController.DismissAIQuestion. Nothing is deleted.
    /// </summary>
    public class AIQuestionDismissDTO: AIQuestionIdDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the question is hidden (true, the default) or shown again (false).
        /// </summary>
        public bool IsDismissed { get; set; } = true;
    }

    /// <summary>
    /// Repository input to record one asked question (usp_QuestionStat_Manage ActionId 1). It holds no user, account or organization.
    /// </summary>
    public class AIQuestionRecordDTO
    {
        /// <summary>Gets or sets the portal code of the chat user, diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page the user is on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language the chat answered in, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 of the normalized question, 64 hex characters.</summary>
        public string QuestionKeyHex { get; set; } = string.Empty;

        /// <summary>Gets or sets the screened sample question, or null when no sample may be kept.</summary>
        public string? SampleQuestion { get; set; }

        /// <summary>Gets or sets the allowed model answer to keep as a sample, or null.</summary>
        public string? SampleAnswer { get; set; }

        /// <summary>Gets or sets the keywords of the sample question, or null.</summary>
        public string? SampleTokenSet { get; set; }

        /// <summary>Gets or sets who answered: 1 the model, 2 the FAQ.</summary>
        public int AnswerSource { get; set; }
    }

    /// <summary>
    /// Repository input of the automatic FAQ job read (QueryText.AIQuestionAutoLearnCandidates): the fewest asks and the most rows. Both come from the AIChat settings, which normalise them. It holds no user.
    /// </summary>
    public class AIQuestionAutoLearnQueryDTO
    {
        /// <summary>Gets or sets the fewest times a question must have been asked.</summary>
        public long MinAskCount { get; set; }

        /// <summary>Gets or sets the fewest thumbs up that make a question a candidate on thumbs alone (the thumbs up must also outnumber the thumbs down).</summary>
        public long MinThumbsUp { get; set; }

        /// <summary>Gets or sets the most questions to return.</summary>
        public int BatchSize { get; set; }
    }

    /// <summary>
    /// Repository input to record the rating of one answer (usp_QuestionStat_Manage ActionId 7): the question statistic it belongs to, the FAQ entry it came from, and the rating the user had and has. It
    /// holds no user, account or organization.
    /// </summary>
    public class AIQuestionFeedbackDTO
    {
        /// <summary>Gets or sets the portal code of the question statistic, or null when only the FAQ entry is to be changed.</summary>
        public string? PortalCode { get; set; }

        /// <summary>Gets or sets the route of the page the question was asked on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the language of the question, en or es, or null when only the FAQ entry is to be changed.</summary>
        public string? Language { get; set; }

        /// <summary>Gets or sets the question key (the SHA-256 of the normalized question as 64 hex characters), or null when the statistic is not to be changed.</summary>
        public string? QuestionKeyHex { get; set; }

        /// <summary>Gets or sets the FAQ entry the rated answer came from, or null for a model answer.</summary>
        public int? FeedbackFaqId { get; set; }

        /// <summary>Gets or sets the rating the user had before: 0 none, 1 up, 2 down.</summary>
        public int PreviousRating { get; set; }

        /// <summary>Gets or sets the rating the user has now: 0 removed, 1 up, 2 down.</summary>
        public int Rating { get; set; }
    }

    /// <summary>
    /// Who answered an asked question (the @AnswerSource of usp_QuestionStat_Manage ActionId 1).
    /// </summary>
    public static class AIQuestionAnswerSource
    {
        /// <summary>The model answered.</summary>
        public const int Model = 1;

        /// <summary>The FAQ answered, with no model call.</summary>
        public const int Faq = 2;
    }

    /// <summary>
    /// The outcomes of a promote (usp_QuestionStat_Manage ActionId 6, the Id of an AIIdResult) that the service maps to a status code.
    /// </summary>
    public static class AIQuestionOutcome
    {
        /// <summary>The statistic row does not exist.</summary>
        public const int NotFound = -1;

        /// <summary>A FAQ entry was already made from this row.</summary>
        public const int AlreadyPromoted = -2;

        /// <summary>No sample question is held (the retention job cleared it, or it was never kept).</summary>
        public const int NoSample = -3;

        /// <summary>A FAQ entry for this question already exists in the same portal, page and language.</summary>
        public const int Duplicate = -4;

        /// <summary>The question is already a phrase of another entry of the same scope.</summary>
        public const int PhraseInUse = -5;

        /// <summary>Dismiss: nothing was written because the row already was in that state.</summary>
        public const int NoChange = 0;
    }

    /// <summary>
    /// The allowed values of the question statistics lists.
    /// </summary>
    public static class AIQuestionLimits
    {
        /// <summary>The sort columns of the top questions list (the whitelist of usp_QuestionStat_Manage ActionId 5).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["AskCount", "LastAskedAt", "FaqHitCount", "ModelAnswerCount"];
    }
}
