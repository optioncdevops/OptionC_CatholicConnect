namespace CatholicConnect.Event.Infrastructure.Models.Output.Survey
{
    /// <summary>
    /// The result codes of the survey procedures (scripts 102 and 103); the numbers are the codes the procedures return in their Result column.
    /// </summary>
    public enum SurveySaveStatus
    {
        /// <summary>No survey, event, booking or attendee of the parish matched (also: nothing to read).</summary>
        NotFound = 0,

        /// <summary>The write succeeded.</summary>
        Done = 1,

        /// <summary>Another live survey of the parish and audience has this title, or the respondent already answered.</summary>
        Exists = -1,

        /// <summary>A reference is not valid: the event is not of the parish, an id is not of the survey, an option is not of its question, an attendee is not of the event.</summary>
        InvalidReference = -2,

        /// <summary>None of the selected attendees has an e-mail address.</summary>
        NoRecipient = -3,

        /// <summary>The parish already has 200 live surveys of the audience.</summary>
        Limit = -8,

        /// <summary>The survey has responses and its questions, options, event or audience would change.</summary>
        Locked = -28,

        /// <summary>A required question is not answered.</summary>
        RequiredUnanswered = -29,

        /// <summary>The survey is not Published (or not of the respondent's audience).</summary>
        NotPublished = -30
    }

    /// <summary>
    /// The outcome row of a survey procedure: the result (a new id, a number, 1, or a SurveySaveStatus) and a file name when the action returns one (the previous or
    /// the current image).
    /// </summary>
    public class SurveySaveResult
    {
        /// <summary>
        /// Gets or sets the result: a new identifier after an add (positive), a number recorded, 1 after another success, or a SurveySaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen image file name the action returns, or null.
        /// </summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// The outcome row of the save of a response: the response identifier (or a SurveySaveStatus) and whether an earlier response of the respondent was replaced.
    /// </summary>
    public class SurveyResponseSaveResult
    {
        /// <summary>
        /// Gets or sets the response identifier (positive), or a SurveySaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether an earlier response was replaced (only the staff evaluation can be changed).
        /// </summary>
        public bool IsUpdate { get; set; }
    }

    /// <summary>
    /// The answer of the share of a survey: the number of attendees recorded and the status of the recorded invitations.
    /// </summary>
    public class SurveyShareResult
    {
        /// <summary>
        /// Gets or sets the number of attendees recorded (attendees without an e-mail address are skipped).
        /// </summary>
        public int Recorded { get; set; }

        /// <summary>
        /// Gets or sets the status of the recorded invitations: "Not Sent" while mail is off.
        /// </summary>
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// One option of a choice question.
    /// </summary>
    public class SurveyOptionResult
    {
        /// <summary>
        /// Gets or sets the option identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the question the option belongs to.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the option text.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the position of the option in its question.
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// One question of a survey with its options.
    /// </summary>
    public class SurveyQuestionResult
    {
        /// <summary>
        /// Gets or sets the question identifier.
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
        public bool IsRequired { get; set; }

        /// <summary>
        /// Gets or sets the position of the question in the survey.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the options of a choice question; empty for a text question.
        /// </summary>
        public List<SurveyOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// One survey as a list shows it.
    /// </summary>
    public class SurveyRowResult
    {
        /// <summary>
        /// Gets or sets the survey identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the survey title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the event of an event survey, or null for a default survey.
        /// </summary>
        public int? EventId { get; set; }

        /// <summary>
        /// Gets or sets the name of the event, or null.
        /// </summary>
        public string? EventName { get; set; }

        /// <summary>
        /// Gets or sets the audience: 1 Participants, 2 Donors, 3 Staff evaluation.
        /// </summary>
        public int Audience { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Draft, 2 Published, 3 Closed.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the survey has a cover image.
        /// </summary>
        public bool HasImage { get; set; }

        /// <summary>
        /// Gets or sets the number of questions.
        /// </summary>
        public int QuestionCount { get; set; }

        /// <summary>
        /// Gets or sets the number of responses.
        /// </summary>
        public int ResponseCount { get; set; }

        /// <summary>
        /// Gets or sets when the survey was created (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One survey with its questions and options (the edit form, the answer form).
    /// </summary>
    public class SurveyDetailResult: SurveyRowResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether a response exists, so that only the title, the status and the image may change.
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Gets or sets the questions in the order shown.
        /// </summary>
        public List<SurveyQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// The survey form: the survey (null for the blank add form) and the events of the parish for the event picker.
    /// </summary>
    public class SurveyEditResult
    {
        /// <summary>
        /// Gets or sets the survey, or null for the blank add form.
        /// </summary>
        public SurveyDetailResult? Survey { get; set; }

        /// <summary>
        /// Gets or sets the events of the parish (at most 500, newest first).
        /// </summary>
        public List<EventLookupResult> Events { get; set; } = [];
    }

    /// <summary>
    /// The answer of a respondent to one question: the chosen options of a choice question or the text of a text question.
    /// </summary>
    public class SurveyAnswerResult
    {
        /// <summary>
        /// Gets or sets the question identifier.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the chosen option identifiers; empty for a text question.
        /// </summary>
        public List<int> OptionIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the text answer, or null.
        /// </summary>
        public string? AnswerText { get; set; }
    }

    /// <summary>
    /// One stored answer row as the procedure returns it (one row per chosen option or per text answer).
    /// </summary>
    public class SurveyAnswerRowResult
    {
        /// <summary>
        /// Gets or sets the question identifier.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the chosen option identifier, or null for a text answer.
        /// </summary>
        public int? OptionId { get; set; }

        /// <summary>
        /// Gets or sets the text answer, or null for a choice answer.
        /// </summary>
        public string? AnswerText { get; set; }
    }

    /// <summary>
    /// The form a respondent answers: the survey and the respondent's own answers (empty before the first save).
    /// </summary>
    public class SurveyFormResult
    {
        /// <summary>
        /// Gets or sets the survey with its questions and options.
        /// </summary>
        public SurveyDetailResult Survey { get; set; } = new();

        /// <summary>
        /// Gets or sets the respondent's answers, one per answered question.
        /// </summary>
        public List<SurveyAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// The evaluation form of an event: the event name, the survey and the signed-in user's own answers.
    /// </summary>
    public class EvaluationFormResult: SurveyFormResult
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The count of one option in the results of a survey.
    /// </summary>
    public class SurveyReportOptionResult
    {
        /// <summary>
        /// Gets or sets the option identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the question the option belongs to.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the option text.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the position of the option in its question.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the number of answers that chose the option.
        /// </summary>
        public int Count { get; set; }
    }

    /// <summary>
    /// One question in the results of a survey with the number of responses that answered it and the option counts.
    /// </summary>
    public class SurveyReportQuestionResult
    {
        /// <summary>
        /// Gets or sets the question identifier.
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
        /// Gets or sets the position of the question in the survey.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the number of responses that answered the question.
        /// </summary>
        public int AnswerCount { get; set; }

        /// <summary>
        /// Gets or sets the options with their counts; empty for a text question.
        /// </summary>
        public List<SurveyReportOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// The results of a survey: the header and the questions with their counts.
    /// </summary>
    public class SurveyReportResult
    {
        /// <summary>
        /// Gets or sets the survey identifier.
        /// </summary>
        public int SurveyId { get; set; }

        /// <summary>
        /// Gets or sets the survey title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the event the results are of, or null for every event of a default survey.
        /// </summary>
        public int? EventId { get; set; }

        /// <summary>
        /// Gets or sets the number of responses.
        /// </summary>
        public int ResponseCount { get; set; }

        /// <summary>
        /// Gets or sets the questions with their counts.
        /// </summary>
        public List<SurveyReportQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// One user who evaluated the event.
    /// </summary>
    public class EvaluationRespondentResult
    {
        /// <summary>
        /// Gets or sets the name of the user.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the evaluation was first submitted (UTC).
        /// </summary>
        public DateTime SubmittedAt { get; set; }
    }

    /// <summary>
    /// The results of the evaluation of an event: the results of its form and the staff who answered.
    /// </summary>
    public class EvaluationReportResult: SurveyReportResult
    {
        /// <summary>
        /// Gets or sets the staff who answered (at most 100, newest first).
        /// </summary>
        public List<EvaluationRespondentResult> Respondents { get; set; } = [];
    }

    /// <summary>
    /// One text answer in the paged text answers of a question.
    /// </summary>
    public class SurveyTextAnswerResult
    {
        /// <summary>
        /// Gets or sets the answer text.
        /// </summary>
        public string AnswerText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the response was submitted (UTC).
        /// </summary>
        public DateTime SubmittedAt { get; set; }
    }

    /// <summary>
    /// One attendee who was sent a survey and has not answered it (the pending list of the survey results page).
    /// </summary>
    public class SurveyPendingResult
    {
        /// <summary>
        /// Gets or sets the attendee identifier.
        /// </summary>
        public int AttendeeId { get; set; }

        /// <summary>
        /// Gets or sets the attendee name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the attendee e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the name of the event of the invitation.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time of the latest invitation (UTC).
        /// </summary>
        public DateTime InvitedAt { get; set; }
    }

    /// <summary>
    /// One respondent in the paged respondents of a survey.
    /// </summary>
    public class SurveyRespondentResult
    {
        /// <summary>
        /// Gets or sets the response identifier.
        /// </summary>
        public int ResponseId { get; set; }

        /// <summary>
        /// Gets or sets the respondent's name as it was when the response was saved.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the respondent's e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the name of the event the response is for.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the response was submitted (UTC).
        /// </summary>
        public DateTime SubmittedAt { get; set; }
    }

    /// <summary>
    /// One event of the evaluation list with the number of staff evaluations and the signed-in user's own.
    /// </summary>
    public class EvaluationRowResult
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the event name.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start of the event, local to its time zone.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the number of staff evaluations of the event.
        /// </summary>
        public int EvaluationCount { get; set; }

        /// <summary>
        /// Gets or sets when the signed-in user last evaluated the event (UTC), or null.
        /// </summary>
        public DateTime? MyEvaluationAt { get; set; }
    }

    /// <summary>
    /// One survey in the list of a participant's booking.
    /// </summary>
    public class MySurveyItemResult
    {
        /// <summary>
        /// Gets or sets the survey identifier.
        /// </summary>
        public int SurveyId { get; set; }

        /// <summary>
        /// Gets or sets the survey title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the survey has a cover image.
        /// </summary>
        public bool HasImage { get; set; }

        /// <summary>
        /// Gets or sets the number of questions.
        /// </summary>
        public int QuestionCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the participant answered the survey for this event.
        /// </summary>
        public bool IsAnswered { get; set; }

        /// <summary>
        /// Gets or sets when the participant answered (UTC), or null.
        /// </summary>
        public DateTime? AnsweredAt { get; set; }
    }

    /// <summary>
    /// The surveys a participant may answer for a Confirmed booking.
    /// </summary>
    public class MySurveyListResult
    {
        /// <summary>
        /// Gets or sets the name of the event of the booking.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the surveys (at most 200).
        /// </summary>
        public List<MySurveyItemResult> Items { get; set; } = [];
    }
}
