namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISurveyService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSurveyService: ISurveyService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSurveysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveysAsync(SurveyQueryDTO query)
        {
            return Record(nameof(GetSurveysAsync), query);
        }

        /// <summary>Records GetSurveyAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyAsync(int id)
        {
            return Record(nameof(GetSurveyAsync), id);
        }

        /// <summary>Records AddSurveyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSurveyAsync(SurveyDTO input)
        {
            return Record(nameof(AddSurveyAsync), input);
        }

        /// <summary>Records UpdateSurveyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSurveyAsync(SurveyUpdateDTO input)
        {
            return Record(nameof(UpdateSurveyAsync), input);
        }

        /// <summary>Records DeleteSurveyAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSurveyAsync(int id)
        {
            return Record(nameof(DeleteSurveyAsync), id);
        }

        /// <summary>Records GetQuestionsAsync.</summary>
        /// <param name="surveyId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetQuestionsAsync(int surveyId)
        {
            return Record(nameof(GetQuestionsAsync), surveyId);
        }

        /// <summary>Records GetQuestionAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetQuestionAsync(int id)
        {
            return Record(nameof(GetQuestionAsync), id);
        }

        /// <summary>Records AddQuestionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddQuestionAsync(SurveyQuestionDTO input)
        {
            return Record(nameof(AddQuestionAsync), input);
        }

        /// <summary>Records UpdateQuestionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateQuestionAsync(SurveyQuestionUpdateDTO input)
        {
            return Record(nameof(UpdateQuestionAsync), input);
        }

        /// <summary>Records DeleteQuestionAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteQuestionAsync(int id)
        {
            return Record(nameof(DeleteQuestionAsync), id);
        }

        /// <summary>Records GetResultsAsync.</summary>
        /// <param name="surveyId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetResultsAsync(int surveyId)
        {
            return Record(nameof(GetResultsAsync), surveyId);
        }

        /// <summary>Records GetTextAnswersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            return Record(nameof(GetTextAnswersAsync), query);
        }
    }

    /// <summary>
    /// Hand-written fake of ISurveyResponseService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSurveyResponseService: ISurveyResponseService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetOpenSurveysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOpenSurveysAsync(OpenSurveyQueryDTO query)
        {
            return Record(nameof(GetOpenSurveysAsync), query);
        }

        /// <summary>Records GetFormAsync.</summary>
        /// <param name="surveyId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormAsync(int surveyId)
        {
            return Record(nameof(GetFormAsync), surveyId);
        }

        /// <summary>Records SaveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAsync(SurveyResponseDTO input)
        {
            return Record(nameof(SaveAsync), input);
        }
    }
}
