namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of the survey procedures (column Outcome, scripts 029 to 032: Donor.usp_Survey_Manage, Donor.usp_SurveySetting_Manage,
    /// Donor.usp_SurveyAnswer_Manage, Donor.usp_SurveyShare_Manage). The values are written by the procedures and never change; the survey
    /// services map them to a status and a message.
    /// </summary>
    public enum SurveyOutcome
    {
        /// <summary>The write was done.</summary>
        Done = 1,

        /// <summary>The survey, event, question, option, donor or group is not in the caller's scope.</summary>
        NotFound = 2,

        /// <summary>Another live survey of the organisation has the title.</summary>
        TitleExists = 3,

        /// <summary>The event has a live survey already.</summary>
        EventHasSurvey = 4,

        /// <summary>The default survey exists already.</summary>
        DefaultExists = 5,

        /// <summary>The survey has answers, so it cannot be deleted.</summary>
        HasAnswers = 6,

        /// <summary>The donor answered the survey for the event already.</summary>
        AlreadyAnswered = 7,

        /// <summary>An answer does not fit its question type (text without text or with options, a choice without an option or with text).</summary>
        AnswerMismatch = 8,

        /// <summary>A Single Choice question was answered with more than one option.</summary>
        SingleChoiceMany = 9
    }
}
