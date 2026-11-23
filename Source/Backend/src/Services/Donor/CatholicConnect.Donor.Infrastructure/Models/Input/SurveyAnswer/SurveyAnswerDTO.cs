namespace CatholicConnect.Donor.Infrastructure.Models.Input.SurveyAnswer
{
    /// <summary>
    /// The event whose survey a donor asks for after a donation (legacy fetch-admin-survey with the UserId from the browser, defect 1).
    /// </summary>
    public class SurveyEventDTO
    {
        /// <summary>Gets or sets the event (Donor.Event.EventId); the caller must be allowed to see it.</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// The survey and event of a donor's answers (the read-only view of the Survey page).
    /// </summary>
    public class SurveyAnswerKeyDTO: SurveyEventDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// One answer of a save: the text of a Textbox question, or the chosen options of a choice question (legacy: the 1-based positions joined
    /// with '$', defect 7).
    /// </summary>
    public class SurveyAnswerItemDTO
    {
        /// <summary>Gets or sets the question.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the text of a Textbox answer (at most 100 characters), or null.</summary>
        public string? AnswerText { get; set; }

        /// <summary>Gets or sets the chosen options of a choice answer (one for Single Choice, one or more for Multiple Choice).</summary>
        public List<int> OptionIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of a donor's answers (legacy save-donor-survey: the donor from the browser, no check, duplicates, defects 1 and 8). The donor is
    /// the token's user.
    /// </summary>
    public class SurveyAnswerSaveDTO: SurveyAnswerKeyDTO
    {
        /// <summary>Gets or sets the answered questions (at least one; each question once).</summary>
        public List<SurveyAnswerItemDTO> Answers { get; set; } = [];
    }
}
