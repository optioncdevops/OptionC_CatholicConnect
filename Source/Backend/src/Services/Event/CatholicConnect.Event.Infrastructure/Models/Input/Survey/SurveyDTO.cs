namespace CatholicConnect.Event.Infrastructure.Models.Input.Survey
{
    /// <summary>
    /// Input of one option of a choice question of a survey (the options are sent with the whole survey).
    /// </summary>
    public class SurveyOptionDTO
    {
        /// <summary>
        /// Gets or sets the option identifier, or 0 for a new option.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the option text.
        /// </summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input of one question of a survey (the questions are sent with the whole survey, in the order shown).
    /// </summary>
    public class SurveyQuestionDTO
    {
        /// <summary>
        /// Gets or sets the question identifier, or 0 for a new question.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the question text.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the question type: 1 Text, 2 Single Choice, 3 Multiple Choice.
        /// </summary>
        public int QuestionType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the question must be answered.
        /// </summary>
        public bool IsRequired { get; set; } = true;

        /// <summary>
        /// Gets or sets the options of a choice question; empty for a text question.
        /// </summary>
        public List<SurveyOptionDTO> Options { get; set; } = [];
    }

    /// <summary>
    /// Input of a survey (add and update): the title, the event (null for a default survey of the parish), the audience, the status and the whole list of questions.
    /// The parish and the user are not part of it.
    /// </summary>
    public class SurveyDTO
    {
        /// <summary>
        /// Gets or sets the survey title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the event of an event survey, or null for a default survey of the parish.
        /// </summary>
        public int? EventId { get; set; }

        /// <summary>
        /// Gets or sets the audience: 1 Participants, 3 Staff evaluation (2 Donors is refused by the Event service).
        /// </summary>
        public int Audience { get; set; } = SurveyLimits.AudienceParticipants;

        /// <summary>
        /// Gets or sets the status: 1 Draft, 2 Published, 3 Closed.
        /// </summary>
        public int Status { get; set; } = SurveyLimits.StatusDraft;

        /// <summary>
        /// Gets or sets the questions in the order shown.
        /// </summary>
        public List<SurveyQuestionDTO> Questions { get; set; } = [];
    }

    /// <summary>
    /// Input of a status change of a survey (the survey and the new status are the query string).
    /// </summary>
    public class SurveyStatusDTO
    {
        /// <summary>
        /// Gets or sets the survey identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the new status: 1 Draft, 2 Published, 3 Closed.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// Input of the survey cover image upload: one image file (the multipart part "file"). The survey is the id of the query string.
    /// </summary>
    public class SurveyImageDTO
    {
        /// <summary>
        /// Gets or sets the uploaded file (PNG or JPEG, at most 1 MB), or null when none was sent.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input of the share of a survey with attendees of an event: the attendees, a subject and a message. The e-mail addresses are resolved by the server.
    /// </summary>
    public class SurveyShareDTO
    {
        /// <summary>
        /// Gets or sets the attendees (Event.Attendee ids of the event), each once.
        /// </summary>
        public List<int> AttendeeIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the subject.
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message.
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input of one answer: the question and either the chosen options (a choice question) or the text (a text question).
    /// </summary>
    public class SurveyAnswerDTO
    {
        /// <summary>
        /// Gets or sets the question identifier.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the chosen option identifiers of a choice question (one for a single choice).
        /// </summary>
        public List<int> OptionIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the text of a text question, or null.
        /// </summary>
        public string? AnswerText { get; set; }
    }

    /// <summary>
    /// Input of the answers of a survey (a participant survey or an evaluation).
    /// </summary>
    public class SurveyAnswersDTO
    {
        /// <summary>
        /// Gets or sets the answers, one per answered question.
        /// </summary>
        public List<SurveyAnswerDTO> Answers { get; set; } = [];
    }

    /// <summary>
    /// Input of the staff evaluation of an event: the survey (the evaluation form that was shown) and the answers.
    /// </summary>
    public class EvaluationAnswersDTO: SurveyAnswersDTO
    {
        /// <summary>
        /// Gets or sets the evaluation form (a Staff evaluation survey) the answers belong to.
        /// </summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// The query of the survey list (one tab): the shared paging, search and sort values plus the tab, the audience and the optional event filter.
    /// </summary>
    public class SurveyQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the tab: 1 Event Surveys, 2 Default Surveys.
        /// </summary>
        public int EventScope { get; set; } = SurveyLimits.ScopeEvent;

        /// <summary>
        /// Gets or sets the audience of the surveys: 1 Participants, 3 Staff evaluation.
        /// </summary>
        public int Audience { get; set; } = SurveyLimits.AudienceParticipants;

        /// <summary>
        /// Gets or sets the event filter of the Event Surveys tab, or null for every event.
        /// </summary>
        public int? EventId { get; set; }
    }

    /// <summary>
    /// The query of a list that belongs to one survey: the survey and the optional event (a default survey is read per event or for all events).
    /// </summary>
    public class SurveyScopeQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the survey identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the event, or null for every event of a default survey.
        /// </summary>
        public int? EventId { get; set; }
    }

    /// <summary>
    /// The query of the paged text answers of one question of a survey.
    /// </summary>
    public class SurveyTextAnswerQueryDTO: SurveyScopeQueryDTO
    {
        /// <summary>
        /// Gets or sets the question identifier.
        /// </summary>
        public int QuestionId { get; set; }
    }

    /// <summary>
    /// The query of the paged respondents of a survey.
    /// </summary>
    public class SurveyRespondentQueryDTO: SurveyScopeQueryDTO
    {
    }

    /// <summary>
    /// The query of the paged list of the attendees who were sent a survey and have not answered it: the survey, the optional event and the paging.
    /// </summary>
    public class SurveyPendingQueryDTO: SurveyScopeQueryDTO
    {
    }

    /// <summary>
    /// The query of the paged event list of the evaluations: the shared paging, search and sort values.
    /// </summary>
    public class EvaluationQueryDTO: PagedQueryDTO
    {
    }
}
