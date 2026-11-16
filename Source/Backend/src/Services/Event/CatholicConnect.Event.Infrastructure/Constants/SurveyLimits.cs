namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the surveys and the event evaluations (decisions P9-3, P9-4, P9-8, P9-9 and P9-13), shared by the validators and the repositories; they equal the
    /// column sizes of script 102 and the limits the procedures check.
    /// </summary>
    public static class SurveyLimits
    {
        /// <summary>The longest survey title (dbo.Survey.Title nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The fewest questions of a survey.</summary>
        public const int QuestionsMin = 1;

        /// <summary>The most questions of a survey.</summary>
        public const int QuestionsMax = 50;

        /// <summary>The longest question text (dbo.SurveyQuestion.Text nvarchar(200)).</summary>
        public const int QuestionTextMaxLength = 200;

        /// <summary>The fewest options of a choice question.</summary>
        public const int OptionsMin = 2;

        /// <summary>The most options of a choice question.</summary>
        public const int OptionsMax = 20;

        /// <summary>The longest option text (dbo.SurveyOption.Text nvarchar(100)).</summary>
        public const int OptionTextMaxLength = 100;

        /// <summary>The longest text answer (dbo.SurveyAnswer.AnswerText nvarchar(1000)).</summary>
        public const int AnswerTextMaxLength = 1000;

        /// <summary>The most answers one response may carry (one per question).</summary>
        public const int AnswersMax = 50;

        /// <summary>The audience Participants (an event survey answered in the participant portal).</summary>
        public const int AudienceParticipants = 1;

        /// <summary>The audience Donors (Donor phase 5; refused by the Event service).</summary>
        public const int AudienceDonors = 2;

        /// <summary>The audience Staff evaluation (the post-event evaluation of the staff).</summary>
        public const int AudienceStaff = 3;

        /// <summary>The status Draft.</summary>
        public const int StatusDraft = 1;

        /// <summary>The status Published.</summary>
        public const int StatusPublished = 2;

        /// <summary>The status Closed (the last one).</summary>
        public const int StatusClosed = 3;

        /// <summary>The question type Text.</summary>
        public const int QuestionText = 1;

        /// <summary>The question type Single Choice.</summary>
        public const int QuestionSingleChoice = 2;

        /// <summary>The question type Multiple Choice (the last one).</summary>
        public const int QuestionMultipleChoice = 3;

        /// <summary>The list tab Event Surveys.</summary>
        public const int ScopeEvent = 1;

        /// <summary>The list tab Default Surveys (the last one).</summary>
        public const int ScopeDefault = 2;

        /// <summary>The largest cover image in bytes (1 MB, as the organizer logo).</summary>
        public const long ImageMaxBytes = 1024 * 1024;

        /// <summary>The fewest attendees of one share.</summary>
        public const int ShareAttendeesMin = 1;

        /// <summary>The most attendees of one share.</summary>
        public const int ShareAttendeesMax = 200;

        /// <summary>The longest share subject (Event.SurveyInvitation.Subject nvarchar(150)).</summary>
        public const int SubjectMaxLength = 150;

        /// <summary>The longest share message (Event.SurveyInvitation.Message nvarchar(2000)).</summary>
        public const int MessageMaxLength = 2000;

        /// <summary>The status text of a recorded share while mail is off (Event.SurveyInvitation.Status 1).</summary>
        public const string ShareStatusNotSent = "Not Sent";
    }
}
