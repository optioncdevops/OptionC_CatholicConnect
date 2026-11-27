namespace CatholicConnect.Donor.Infrastructure.Models.Input.Survey
{
    /// <summary>
    /// The survey an action names (legacy delete-survey-details and fetch-admin-survey took the survey without an organisation check, defect 1);
    /// the procedure checks it against the token's scope.
    /// </summary>
    public class SurveyKeyDTO
    {
        /// <summary>Gets or sets the survey (Survey.SurveyDetails.SurveyId).</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// One option of a choice question in a survey save (2 to 4 per Single or Multiple Choice question, in display order).
    /// </summary>
    public class SurveyOptionInputDTO
    {
        /// <summary>Gets or sets the option text (1 to 100 characters, distinct within the question ignoring case).</summary>
        public string OptionText { get; set; } = string.Empty;
    }

    /// <summary>
    /// One question of a survey save, in display order (legacy: a JSON array turned into XML, with pipe-joined strings popped in a loop, defect 10).
    /// </summary>
    public class SurveyQuestionInputDTO
    {
        /// <summary>Gets or sets the saved question being kept or changed, or 0 for a new question.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the question text (1 to 200 characters).</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the type: 1 Textbox, 2 Single Choice, 3 Multiple Choice.</summary>
        public int QuestionType { get; set; }

        /// <summary>Gets or sets the options (2 to 4 for a choice question, none for a Textbox).</summary>
        public List<SurveyOptionInputDTO> Options { get; set; } = [];
    }

    /// <summary>
    /// The columns every survey save has: the title and the questions (1 to 50). The creator, the organisation and the default flag come from
    /// the token (legacy save-admin-survey took OrgId, CreatedBy and Isdefaultsurvey from the browser, defect 1).
    /// </summary>
    public class SurveyBaseDTO
    {
        /// <summary>Gets or sets the title (1 to 100 characters, unique among the organisation's live surveys).</summary>
        public string SurveyTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the questions, in display order.</summary>
        public List<SurveyQuestionInputDTO> Questions { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of Create Survey: an Admin's event survey (the event is required) or the SuperAdmin's default survey (no event).
    /// </summary>
    public class SurveyCreateDTO: SurveyBaseDTO
    {
        /// <summary>Gets or sets the event of an Admin's survey (from the event picker), or null for the default survey.</summary>
        public int? EventId { get; set; }
    }

    /// <summary>
    /// Input DTO of Edit Survey: the survey; the event of a survey never changes.
    /// </summary>
    public class SurveyUpdateDTO: SurveyBaseDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// Input DTO of a survey image upload (legacy SurveyImageUpload: an anonymous MVC action that kept the client's name, defect 3): the survey
    /// and a PNG, JPEG or GIF of at most 1 MB.
    /// </summary>
    public class SurveyImageDTO: ImageUploadDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// Query DTO of the survey lists (Survey Details, the Default Survey tab, the donor's answered surveys): paging, search and sort.
    /// </summary>
    public class SurveyQueryDTO: PagedQueryDTO
    {
    }
}
