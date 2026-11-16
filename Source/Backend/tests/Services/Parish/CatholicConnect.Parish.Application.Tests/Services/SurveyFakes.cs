namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISurveyRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeSurveyRepository: ISurveyRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<SurveyListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the survey answered by GetByIdAsync.</summary>
        public SurveyResult? Survey { get; set; } = new() { Id = 4, Name = "Parish Life", IsActive = true, QuestionCount = 2 };

        /// <summary>Gets or sets the questions answered by GetQuestionsAsync.</summary>
        public List<SurveyQuestionListResult> Questions { get; set; } = [new SurveyQuestionListResult { Id = 9, SurveyId = 4, QuestionText = "Why?", FieldType = 1 }];

        /// <summary>Gets or sets the question answered by GetQuestionByIdAsync.</summary>
        public SurveyQuestionResult? Question { get; set; } = new() { Id = 9, SurveyId = 4, QuestionText = "Why?", FieldType = 1 };

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SurveySaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SurveyListResult>> GetListAsync(SurveyQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured survey.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured survey.</returns>
        public Task<SurveyResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Survey);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> AddAsync(SurveyDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> UpdateAsync(SurveyUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the survey and returns the configured questions.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured questions.</returns>
        public Task<List<SurveyQuestionListResult>> GetQuestionsAsync(int surveyId)
        {
            Record(nameof(GetQuestionsAsync), surveyId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Questions);
        }

        /// <summary>Records the identifier and returns the configured question.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured question.</returns>
        public Task<SurveyQuestionResult?> GetQuestionByIdAsync(int id)
        {
            Record(nameof(GetQuestionByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Question);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> AddQuestionAsync(SurveyQuestionDTO input)
        {
            Record(nameof(AddQuestionAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> UpdateQuestionAsync(SurveyQuestionUpdateDTO input)
        {
            Record(nameof(UpdateQuestionAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> DeleteQuestionAsync(int id)
        {
            Record(nameof(DeleteQuestionAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Gets or sets the results answered by GetResultsAsync.</summary>
        public SurveyResultsResult? Results { get; set; } = new() { Id = 4, Name = "Parish Life", ResponseCount = 2 };

        /// <summary>Gets or sets the page answered by GetTextAnswersAsync.</summary>
        public PagedResult<SurveyTextAnswerResult> TextAnswers { get; set; } = new();

        /// <summary>Records the survey and returns the configured results.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured results.</returns>
        public Task<SurveyResultsResult?> GetResultsAsync(int surveyId)
        {
            Record(nameof(GetResultsAsync), surveyId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Results);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SurveyTextAnswerResult>> GetTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            Record(nameof(GetTextAnswersAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(TextAnswers);
        }
        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
    /// <summary>
    /// Hand-written fake of ISurveyResponseRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeSurveyResponseRepository: ISurveyResponseRepository
    {
        /// <summary>Gets or sets the page answered by GetOpenAsync.</summary>
        public PagedResult<OpenSurveyResult> Page { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetFormAsync.</summary>
        public SurveyFormResult? Form { get; set; } = new() { Id = 4, Name = "Parish Life" };

        /// <summary>Gets or sets the outcome answered by SaveAsync.</summary>
        public SurveySaveResult Outcome { get; set; } = new() { Result = 12 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<OpenSurveyResult>> GetOpenAsync(OpenSurveyQueryDTO query)
        {
            Record(nameof(GetOpenAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the survey and returns the configured form.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<SurveyFormResult?> GetFormAsync(int surveyId)
        {
            Record(nameof(GetFormAsync), surveyId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the response and returns the configured outcome.</summary>
        /// <param name="input">The response.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> SaveAsync(SurveyResponseDTO input)
        {
            Record(nameof(SaveAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
    /// <summary>
    /// Hand-written fake of IAuditReportRepository: a configured answer, a throw switch and the last query received.
    /// </summary>
    public sealed class FakeAuditReportRepository: IAuditReportRepository
    {
        /// <summary>Gets or sets the rows answered by GetYearlyAsync.</summary>
        public List<AuditReportYearResult> Rows { get; set; } = [new AuditReportYearResult { Year = 2024, Families = 1, Baptisms = 2, Confirmations = 0, Matrimonies = 0 }];

        /// <summary>Gets or sets a value indicating whether the call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last query received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured rows.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured rows.</returns>
        public Task<List<AuditReportYearResult>> GetYearlyAsync(AuditReportQueryDTO query)
        {
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Rows);
        }
    }
}
