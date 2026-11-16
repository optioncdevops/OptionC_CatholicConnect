namespace CatholicConnect.Parish.Infrastructure.Models.Output.Survey
{
    /// <summary>
    /// One row of the survey grid (Parish.usp_Survey_Manage ActionId 5): the columns of the survey and its number of live questions.
    /// </summary>
    public class SurveyListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the survey is open for answers.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets when the survey was added (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the number of live questions.</summary>
        public int QuestionCount { get; set; }

        /// <summary>Gets or sets the number of responses (since script 103).</summary>
        public int ResponseCount { get; set; }
    }

    /// <summary>
    /// One survey for the form (Parish.usp_Survey_Manage ActionId 4): the grid columns. It is its own type on purpose: Dapper caches a query by procedure,
    /// result type and parameter type, and the grid read of ActionId 5 (QueryMultipleAsync) caches the same key without a parameter reader, so reading the
    /// grid's type again with QueryFirstOrDefaultAsync would send the procedure no parameters.
    /// </summary>
    public class SurveyResult: SurveyListResult
    {
    }

    /// <summary>
    /// The columns every read of a survey question shares (Parish.usp_SurveyQuestion_Manage ActionIds 4 and 5).
    /// </summary>
    public class SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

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
    /// One row of the question list of a survey (Parish.usp_SurveyQuestion_Manage ActionId 5): the question and its option texts joined.
    /// </summary>
    public class SurveyQuestionListResult: SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets the option texts in their order, joined by ", ", or null for a text question.</summary>
        public string? Options { get; set; }
    }

    /// <summary>
    /// One question for the form (Parish.usp_SurveyQuestion_Manage ActionId 4): the question and its live options.
    /// </summary>
    public class SurveyQuestionResult: SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets the live options in their order.</summary>
        public List<SurveyQuestionOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// One option of a choice question (the second result set of Parish.usp_SurveyQuestion_Manage ActionId 4).
    /// </summary>
    public class SurveyQuestionOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the option text.</summary>
        public string OptionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the order within the question.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_Survey_Manage and Parish.usp_SurveyQuestion_Manage.
    /// </summary>
    public class SurveySaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a SurveySaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Survey_Manage and Parish.usp_SurveyQuestion_Manage.
    /// </summary>
    public enum SurveySaveStatus
    {
        /// <summary>The survey name exists in the parish, or the question text exists in the survey.</summary>
        Exists = -99,

        /// <summary>The options do not fit the field type (a choice question needs two or more different options, a text question none).</summary>
        OptionsMisfit = -6,

        /// <summary>Not found (the parish is gone, or the row is not a live one of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
