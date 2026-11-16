namespace CatholicConnect.Parish.Infrastructure.Models.Input.Survey
{
    /// <summary>
    /// Input DTO to add a survey: the name (unique in the parish), the description and the active flag. The parish is the token's. Bound from the JSON body of
    /// SurveyController.SaveSurvey.
    /// </summary>
    public class SurveyDTO
    {
        /// <summary>Gets or sets the name (required, at most 100 characters).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description (at most 500 characters), or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the survey is open for answers.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to update a survey: the columns of the add and the identifier. Bound from the JSON body of SurveyController.UpdateSurvey.
    /// </summary>
    public class SurveyUpdateDTO: SurveyDTO
    {
        /// <summary>Gets or sets the identifier of the survey to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the survey list: the shared paging, search (prefix of the name) and sort (name, the default, status or createdAt). Bound from the query string
    /// of SurveyController.GetSurveys.
    /// </summary>
    public class SurveyQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO to add a question to a survey: the survey, the text (unique in the survey), the field type, whether an answer is required, the order (the next
    /// of the survey when null) and the options of a choice question. Bound from the JSON body of SurveyController.SaveSurveyQuestion.
    /// </summary>
    public class SurveyQuestionDTO
    {
        /// <summary>Gets or sets the survey (a live survey of the parish).</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the question text (required, at most 200 characters).</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the field type (1 Text, 2 Single Choice, 3 Multiple Choice).</summary>
        public SurveyFieldType FieldType { get; set; }

        /// <summary>Gets or sets a value indicating whether an answer is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets the order within the survey (a positive number), or null for the next one.</summary>
        public int? SortOrder { get; set; }

        /// <summary>Gets or sets the options, in their order: none for a text question, 2 to 20 different texts of at most 50 characters for a choice question.</summary>
        public List<string> Options { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to update a question: the columns of the add and the identifier (the survey is taken from the stored row). Bound from the JSON body of
    /// SurveyController.UpdateSurveyQuestion.
    /// </summary>
    public class SurveyQuestionUpdateDTO: SurveyQuestionDTO
    {
        /// <summary>Gets or sets the identifier of the question to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The field types of a survey question (the legacy Survey_FieldTypes; Parish.SurveyQuestion.FieldType).
    /// </summary>
    public enum SurveyFieldType
    {
        /// <summary>A free text answer.</summary>
        Text = 1,

        /// <summary>One option of the list.</summary>
        SingleChoice = 2,

        /// <summary>Any options of the list.</summary>
        MultipleChoice = 3
    }
}
