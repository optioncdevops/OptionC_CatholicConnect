namespace CatholicConnect.Parish.Infrastructure.Models.Input.SurveyResponse
{
    /// <summary>
    /// Input DTO of the Survey Form: the caller's answers to one open survey (sent once; the user is the token's). Bound from the JSON body of
    /// SurveyResponseController.SaveSurveyResponse.
    /// </summary>
    public class SurveyResponseDTO
    {
        /// <summary>Gets or sets the survey answered (an open survey of the parish).</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the answers: one row per chosen option of a choice question, one row with the text of a text question.</summary>
        public List<SurveyAnswerDTO> Answers { get; set; } = [];
    }

    /// <summary>
    /// One answer of the Survey Form: an option of a choice question, or the text of a text question (never both).
    /// </summary>
    public class SurveyAnswerDTO
    {
        /// <summary>Gets or sets the question answered (a live question of the survey).</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the option chosen (a live option of the question), or null for a text answer.</summary>
        public int? OptionId { get; set; }

        /// <summary>Gets or sets the text of a text answer (at most 1,000 characters), or null for a chosen option.</summary>
        public string? AnswerText { get; set; }
    }

    /// <summary>
    /// Query of the open surveys of the Survey Form: the shared paging and search (prefix of the name); sorted by name. Bound from the query string of
    /// SurveyResponseController.GetOpenSurveys.
    /// </summary>
    public class OpenSurveyQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the text answers of one question of the results: the question and the shared paging (the latest first). Bound from the query string of
    /// SurveyController.GetSurveyTextAnswers.
    /// </summary>
    public class SurveyTextAnswerQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the text question (a live question of a survey of the parish).</summary>
        public int QuestionId { get; set; }
    }
}
