namespace CatholicConnect.Parish.Infrastructure.Models.Output.SurveyResponse
{
    /// <summary>
    /// The columns of a survey that the Survey Form and the results share.
    /// </summary>
    public class SurveySummaryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// The caller's state of an open survey: whether the caller answered it and when.
    /// </summary>
    public class SurveyAnsweredResult: SurveySummaryResult
    {
        /// <summary>Gets or sets a value indicating whether the caller answered the survey.</summary>
        public bool Answered { get; set; }

        /// <summary>Gets or sets when the caller sent the answers (UTC), or null.</summary>
        public DateTime? SubmittedAt { get; set; }
    }

    /// <summary>
    /// One row of the open surveys of the Survey Form (Parish.usp_SurveyResponse_Manage ActionId 1).
    /// </summary>
    public class OpenSurveyResult: SurveyAnsweredResult
    {
        /// <summary>Gets or sets the number of live questions.</summary>
        public int QuestionCount { get; set; }
    }

    /// <summary>
    /// The form of one open survey (Parish.usp_SurveyResponse_Manage ActionId 2): the survey with the caller's state, its questions and their options.
    /// </summary>
    public class SurveyFormResult: SurveyAnsweredResult
    {
        /// <summary>Gets or sets the live questions by order with their live options.</summary>
        public List<SurveyFormQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// The columns every read of a question for the form and the results shares.
    /// </summary>
    public class SurveyFormQuestionBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the question text.</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the field type (1 Text, 2 Single Choice, 3 Multiple Choice).</summary>
        public byte FieldType { get; set; }

        /// <summary>Gets or sets a value indicating whether an answer is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets the order within the survey.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// One question of the Survey Form with its options.
    /// </summary>
    public class SurveyFormQuestionResult: SurveyFormQuestionBaseResult
    {
        /// <summary>Gets or sets the live options by order (none for a text question).</summary>
        public List<SurveyFormOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// One option of a question of the Survey Form (the third result set of ActionId 2).
    /// </summary>
    public class SurveyFormOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the question of the option.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the option text.</summary>
        public string OptionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the order within the question.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The results of one survey (Parish.usp_SurveyResponse_Manage ActionId 4): the survey with its response count and its questions with their counts.
    /// </summary>
    public class SurveyResultsResult: SurveySummaryResult
    {
        /// <summary>Gets or sets a value indicating whether the survey is open for answers.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of responses.</summary>
        public int ResponseCount { get; set; }

        /// <summary>Gets or sets the live questions by order with their counts.</summary>
        public List<SurveyQuestionResultsResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// One question of the results: the number of responses that answered it and the times each option was chosen.
    /// </summary>
    public class SurveyQuestionResultsResult: SurveyFormQuestionBaseResult
    {
        /// <summary>Gets or sets the number of responses that answered the question.</summary>
        public int AnswerCount { get; set; }

        /// <summary>Gets or sets the options (live, then removed ones that were chosen) with their counts; none for a text question.</summary>
        public List<SurveyOptionCountResult> Options { get; set; } = [];
    }

    /// <summary>
    /// One option of the results with the times it was chosen (the third result set of ActionId 4).
    /// </summary>
    public class SurveyOptionCountResult: SurveyFormOptionResult
    {
        /// <summary>Gets or sets a value indicating whether the option was removed by an edit after it was chosen.</summary>
        public bool IsRemoved { get; set; }

        /// <summary>Gets or sets the times the option was chosen.</summary>
        public int AnswerCount { get; set; }
    }

    /// <summary>
    /// One text answer of the results (Parish.usp_SurveyResponse_Manage ActionId 5); the person who wrote it is not read.
    /// </summary>
    public class SurveyTextAnswerResult
    {
        /// <summary>Gets or sets the identifier of the answer.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the text.</summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>Gets or sets when the answers were sent (UTC).</summary>
        public DateTime SubmittedAt { get; set; }
    }

    /// <summary>
    /// The result codes of the save of Parish.usp_SurveyResponse_Manage (ActionId 3); a positive result is the new response identifier.
    /// </summary>
    public enum SurveyResponseSaveStatus
    {
        /// <summary>The caller answered the survey already.</summary>
        Answered = -99,

        /// <summary>No answer was sent.</summary>
        NoAnswer = -8,

        /// <summary>A required question has no answer.</summary>
        RequiredMissing = -7,

        /// <summary>The answers do not fit the questions (a question or option not of the survey, a text on a choice question, two options on a single choice ...).</summary>
        AnswersMisfit = -6,

        /// <summary>The survey is not open (not a live, active survey of the parish with a live question).</summary>
        NotOpen = 0
    }
}
