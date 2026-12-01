namespace CatholicConnect.Donor.Infrastructure.Models.Output.Survey
{
    /// <summary>
    /// The header columns of a survey card or page (scripts 029 to 031): the survey, its event and whether it has an image (read through
    /// Survey/GetImage; the stored name never leaves the server).
    /// </summary>
    public class SurveyHeaderResult
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string SurveyTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the event (0 for the default survey without an event).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name, or null.</summary>
        public string? EventName { get; set; }

        /// <summary>Gets or sets a value indicating whether the survey has an image name.</summary>
        public bool HasImage { get; set; }
    }

    /// <summary>
    /// One event survey card of Survey Details (Donor.usp_Survey_Manage ActionId 5).
    /// </summary>
    public class SurveyListResult: SurveyHeaderResult
    {
        /// <summary>Gets or sets the number of live questions.</summary>
        public int QuestionCount { get; set; }

        /// <summary>Gets or sets the number of respondents (distinct donor and event; the legacy counted answer rows).</summary>
        public int AnsweredCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the survey may be deleted (no answer).</summary>
        public bool CanDelete { get; set; }
    }

    /// <summary>
    /// One card of the Default Survey tab (ActionId 8): an event of the organisation with answers to the default survey.
    /// </summary>
    public class DefaultSurveyEventResult: SurveyHeaderResult
    {
        /// <summary>Gets or sets the number of donors who answered for the event.</summary>
        public int RespondentCount { get; set; }
    }

    /// <summary>
    /// One event of a survey event picker (ActionId 6).
    /// </summary>
    public class SurveyEventResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One option of a question (Donor.SurveyOption).
    /// </summary>
    public class SurveyOptionResult
    {
        /// <summary>Gets or sets the option.</summary>
        public int OptionId { get; set; }

        /// <summary>Gets or sets the question it belongs to.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the option text.</summary>
        public string OptionText { get; set; } = string.Empty;
    }

    /// <summary>
    /// One option of the editor (ActionId 4), with its position.
    /// </summary>
    public class SurveyEditorOptionResult: SurveyOptionResult
    {
        /// <summary>Gets or sets the position (1 to 4).</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The columns every question shows.
    /// </summary>
    public class SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets the question.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the question text.</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the type: 1 Textbox, 2 Single Choice, 3 Multiple Choice.</summary>
        public int QuestionType { get; set; }
    }

    /// <summary>
    /// One question of the editor (ActionId 4) with its options.
    /// </summary>
    public class SurveyEditorQuestionResult: SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets the display order.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the question has answers (a change makes a new question).</summary>
        public bool HasAnswers { get; set; }

        /// <summary>Gets or sets the options, in order.</summary>
        public List<SurveyEditorOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// A survey for the editor (ActionId 4): the header and the live questions with their options.
    /// </summary>
    public class SurveyDetailResult: SurveyHeaderResult
    {
        /// <summary>Gets or sets a value indicating whether it is the default survey.</summary>
        public bool IsDefault { get; set; }

        /// <summary>Gets or sets the questions, in order.</summary>
        public List<SurveyEditorQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// One question of a survey to answer or of the donor's read-only answers (script 030) with its options.
    /// </summary>
    public class SurveyAnswerQuestionResult: SurveyQuestionBaseResult
    {
        /// <summary>Gets or sets a value indicating whether the question was removed after it was answered.</summary>
        public bool IsRemoved { get; set; }

        /// <summary>Gets or sets the options, in order.</summary>
        public List<SurveyOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// One answer row as the procedures return it: a text answer, or one chosen option of a choice answer.
    /// </summary>
    public class SurveyAnswerRowResult
    {
        /// <summary>Gets or sets the question.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the text of a Textbox answer, or null.</summary>
        public string? AnswerText { get; set; }

        /// <summary>Gets or sets the chosen option, or null.</summary>
        public int? OptionId { get; set; }
    }

    /// <summary>
    /// The answer to one question: the text, or the chosen options.
    /// </summary>
    public class SurveyGivenAnswerResult
    {
        /// <summary>Gets or sets the question.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the text of a Textbox answer, or null.</summary>
        public string? AnswerText { get; set; }

        /// <summary>Gets or sets the chosen options.</summary>
        public List<int> OptionIds { get; set; } = [];
    }

    /// <summary>
    /// A survey to answer (script 030 ActionId 1) or the donor's answers of one survey and event (ActionId 4).
    /// </summary>
    public class SurveyToAnswerResult: SurveyHeaderResult
    {
        /// <summary>Gets or sets the questions, in order.</summary>
        public List<SurveyAnswerQuestionResult> Questions { get; set; } = [];

        /// <summary>Gets or sets the donor's answers (empty for a survey to answer).</summary>
        public List<SurveyGivenAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// The answer of Survey/GetForEvent before the service maps it: the event when the caller may see it, and the survey offered, if any.
    /// </summary>
    public class SurveyOfferResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the survey offered, or null when nothing is offered.</summary>
        public SurveyToAnswerResult? Survey { get; set; }
    }

    /// <summary>
    /// The id of the organisation's own default survey (ActionId 7; 0 when none).
    /// </summary>
    public class DefaultSurveyResult
    {
        /// <summary>Gets or sets the default survey, or 0 when none exists.</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// The outcome of a survey create (ActionId 1).
    /// </summary>
    public class SurveySaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the new survey, or 0.</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// The outcome of an image name change (ActionId 9): the previous name, which the service deletes. Never sent to the client.
    /// </summary>
    public class SurveyImageSetResult: OutcomeResult
    {
        /// <summary>Gets or sets the previous stored image name, or null.</summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// The organisation's Survey Settings (Donor.usp_SurveySetting_Manage ActionId 1).
    /// </summary>
    public class SurveySettingResult
    {
        /// <summary>Gets or sets a value indicating whether the default survey is offered.</summary>
        public bool IsDefaultEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the event surveys are offered.</summary>
        public bool IsEventEnabled { get; set; }
    }
}
