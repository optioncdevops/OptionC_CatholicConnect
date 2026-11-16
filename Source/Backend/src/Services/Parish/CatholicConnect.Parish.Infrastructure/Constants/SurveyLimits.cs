namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the surveys and their questions (the columns of Parish.Survey, Parish.SurveyQuestion and Parish.SurveyQuestionOption, script 102).
    /// </summary>
    public static class SurveyLimits
    {
        /// <summary>The longest survey name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest description (nvarchar(500)).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The longest question text (nvarchar(200)).</summary>
        public const int QuestionTextMaxLength = 200;

        /// <summary>The longest option text (nvarchar(50)).</summary>
        public const int OptionTextMaxLength = 50;

        /// <summary>The fewest options of a choice question.</summary>
        public const int OptionsMin = 2;

        /// <summary>The most options of a question (a request bound).</summary>
        public const int OptionsMax = 20;

        /// <summary>The longest text answer (Parish.SurveyAnswer.AnswerText, nvarchar(1000), script 103).</summary>
        public const int AnswerTextMaxLength = 1000;

        /// <summary>The most answer rows of one response (a request bound: every option of many questions).</summary>
        public const int AnswersMax = 1000;
    }
}
