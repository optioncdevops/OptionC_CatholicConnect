namespace CatholicConnect.Donor.Infrastructure.Models.Output.SurveyReport
{
    /// <summary>
    /// One survey of the report picker (Donor.usp_SurveyReport_Manage ActionId 1).
    /// </summary>
    public class SurveyReportSurveyResult
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string SurveyTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is the default survey.</summary>
        public bool IsDefault { get; set; }
    }

    /// <summary>
    /// One option of a report question with its count and percentage (ActionIds 2 and 4).
    /// </summary>
    public class SurveyReportOptionResult: SurveyOptionResult
    {
        /// <summary>Gets or sets the number of respondents (distinct donor and event) who chose it.</summary>
        public int AnsweredCount { get; set; }

        /// <summary>Gets or sets the count / the question's answered count x 100, rounded to 2 decimals.</summary>
        public decimal Percentage { get; set; }
    }

    /// <summary>
    /// One question of a report with its answered count and its options (ActionIds 2 and 4).
    /// </summary>
    public class SurveyReportQuestionResult: SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets a value indicating whether the question was removed after it was answered.</summary>
        public bool IsRemoved { get; set; }

        /// <summary>Gets or sets the number of respondents (distinct donor and event) who answered it.</summary>
        public int AnsweredCount { get; set; }

        /// <summary>Gets or sets the options, in order.</summary>
        public List<SurveyReportOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// The summary of a survey (ActionId 2): the header, the events with answers and the questions.
    /// </summary>
    public class SurveyReportSummaryResult
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string SurveyTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the events with answers in scope (the Events filter).</summary>
        public List<SurveyEventResult> Events { get; set; } = [];

        /// <summary>Gets or sets the questions, live ones first.</summary>
        public List<SurveyReportQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// One respondent of a survey: a donor for one event, with his answers (ActionIds 3 and 4).
    /// </summary>
    public class SurveyRespondentResult
    {
        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the donor's name.</summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name, or null.</summary>
        public string? EventName { get; set; }

        /// <summary>Gets or sets the answers, one per question.</summary>
        public List<SurveyGivenAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// One answer row of a respondent as the procedure returns it.
    /// </summary>
    public class SurveyRespondentAnswerRowResult: SurveyAnswerRowResult
    {
        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// The rows of the Excel export (ActionId 4): the summary and every respondent (at most 10,000).
    /// </summary>
    public class SurveyReportExportResult: SurveyReportSummaryResult
    {
        /// <summary>Gets or sets the respondents, by name.</summary>
        public List<SurveyRespondentResult> Respondents { get; set; } = [];
    }

    /// <summary>
    /// The survey row that confirms a respondents read is in scope (ActionId 3, result set 1).
    /// </summary>
    public class SurveyReportKeyResult
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }
    }
}
