namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISurveyRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSurveyRepository: ISurveyRepository
    {
        /// <summary>Gets or sets the page answered by the list methods.</summary>
        public int PageTotal { get; set; } = 1;

        /// <summary>Gets or sets the form answered by GetSurveyByIdAsync.</summary>
        public SurveyEditResult Edit { get; set; } = new() { Survey = new SurveyDetailResult { Id = 4 } };

        /// <summary>Gets or sets the outcome answered by the write methods and GetSurveyImageFileNameAsync.</summary>
        public SurveySaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by SetSurveyImageAsync when it differs from Outcome (null: Outcome).</summary>
        public SurveySaveResult? ImageOutcome { get; set; }

        /// <summary>Gets or sets the results answered by GetSurveyResultsAsync (null: not of the parish).</summary>
        public SurveyReportResult? Report { get; set; } = new() { SurveyId = 4, Title = "Feedback", ResponseCount = 2 };

        /// <summary>Gets or sets the form answered by GetEvaluationFormAsync (null: no form).</summary>
        public SurveyFormResult? Form { get; set; } = new() { Survey = new SurveyDetailResult { Id = 4, EventName = "Retreat" }, Answers = [new SurveyAnswerResult { QuestionId = 1, AnswerText = "Good" }] };

        /// <summary>Gets or sets the outcome answered by SaveEvaluationAsync.</summary>
        public SurveyResponseSaveResult ResponseOutcome { get; set; } = new() { Result = 9 };

        /// <summary>Gets or sets the respondents answered by GetSurveyRespondentsAsync.</summary>
        public List<SurveyRespondentResult> Respondents { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last argument (a body or a query) received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last survey identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int? ReceivedEventId { get; private set; }

        /// <summary>Gets the last image file name received (null: cleared).</summary>
        public string? ReceivedFileName { get; private set; }

        /// <summary>Gets the file names passed to SetSurveyImageAsync, in order.</summary>
        public List<string?> FileNames { get; } = [];

        /// <summary>Records the query and returns a page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SurveyRowResult>> GetSurveyListAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            CallNames.Add(nameof(GetSurveyListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<SurveyRowResult> { Items = [new SurveyRowResult { Id = 4 }], TotalCount = PageTotal, PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the identifier and returns the configured form.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<SurveyEditResult> GetSurveyByIdAsync(int id)
        {
            CallNames.Add(nameof(GetSurveyByIdAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Edit);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> GetSurveyImageFileNameAsync(int id)
        {
            CallNames.Add(nameof(GetSurveyImageFileNameAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured results.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event, or null.</param>
        /// <returns>The configured results.</returns>
        public Task<SurveyReportResult?> GetSurveyResultsAsync(int id, int? eventId)
        {
            CallNames.Add(nameof(GetSurveyResultsAsync));
            (ReceivedId, ReceivedEventId) = (id, eventId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Report);
        }

        /// <summary>Records the query and returns a page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SurveyTextAnswerResult>> GetSurveyTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            CallNames.Add(nameof(GetSurveyTextAnswersAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<SurveyTextAnswerResult> { Items = [new SurveyTextAnswerResult { AnswerText = "Fine" }], TotalCount = PageTotal });
        }

        /// <summary>Records the query and returns a page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SurveyRespondentResult>> GetSurveyRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            CallNames.Add(nameof(GetSurveyRespondentsAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<SurveyRespondentResult> { Items = Respondents, TotalCount = Respondents.Count });
        }

        /// <summary>Records the query and returns a page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<EvaluationRowResult>> GetEvaluationListAsync(EvaluationQueryDTO query)
        {
            CallNames.Add(nameof(GetEvaluationListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<EvaluationRowResult> { Items = [new EvaluationRowResult { EventId = 3 }], TotalCount = PageTotal });
        }

        /// <summary>Records the event and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<SurveyFormResult?> GetEvaluationFormAsync(int eventId)
        {
            CallNames.Add(nameof(GetEvaluationFormAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The survey.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> AddSurveyAsync(SurveyDTO input)
        {
            CallNames.Add(nameof(AddSurveyAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and file name and returns the configured outcome.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="fileName">The file name, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> SetSurveyImageAsync(int id, string? fileName)
        {
            CallNames.Add(nameof(SetSurveyImageAsync));
            ReceivedId = id;
            ReceivedFileName = fileName;
            FileNames.Add(fileName);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ImageOutcome ?? Outcome);
        }

        /// <summary>Records the event and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveyResponseSaveResult> SaveEvaluationAsync(int eventId, EvaluationAnswersDTO input)
        {
            CallNames.Add(nameof(SaveEvaluationAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResponseOutcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The survey.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> UpdateSurveyAsync(int id, SurveyDTO input)
        {
            CallNames.Add(nameof(UpdateSurveyAsync));
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The survey and the status.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> SetSurveyStatusAsync(SurveyStatusDTO input)
        {
            CallNames.Add(nameof(SetSurveyStatusAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> DeleteSurveyAsync(int id)
        {
            CallNames.Add(nameof(DeleteSurveyAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IEventSurveyRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeEventSurveyRepository: IEventSurveyRepository
    {
        /// <summary>Gets or sets the list answered by GetMySurveyListAsync (null: not a Confirmed booking of the participant).</summary>
        public MySurveyListResult? List { get; set; } = new() { EventName = "Retreat", Items = [new MySurveyItemResult { SurveyId = 4 }] };

        /// <summary>Gets or sets the form answered by GetMySurveyAsync (null: no such open or answered survey).</summary>
        public SurveyFormResult? Form { get; set; } = new() { Survey = new SurveyDetailResult { Id = 4 } };

        /// <summary>Gets or sets the outcome answered by the share and the image file name.</summary>
        public SurveySaveResult Outcome { get; set; } = new() { Result = 2 };

        /// <summary>Gets or sets the outcome answered by SaveMySurveyAsync.</summary>
        public SurveyResponseSaveResult ResponseOutcome { get; set; } = new() { Result = 9 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last booking identifier (or survey identifier of a share) received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the last survey (or event of a share) identifier received.</summary>
        public int ReceivedSecondId { get; private set; }

        /// <summary>Records the booking and returns the configured list.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The configured list.</returns>
        public Task<MySurveyListResult?> GetMySurveyListAsync(int bookingId)
        {
            CallNames.Add(nameof(GetMySurveyListAsync));
            ReceivedId = bookingId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(List);
        }

        /// <summary>Records the identifiers and returns the configured form.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<SurveyFormResult?> GetMySurveyAsync(int bookingId, int surveyId)
        {
            CallNames.Add(nameof(GetMySurveyAsync));
            (ReceivedId, ReceivedSecondId) = (bookingId, surveyId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> GetMySurveyImageFileNameAsync(int bookingId, int surveyId)
        {
            CallNames.Add(nameof(GetMySurveyImageFileNameAsync));
            (ReceivedId, ReceivedSecondId) = (bookingId, surveyId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendees, subject and message.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> ShareSurveyAsync(int id, int eventId, SurveyShareDTO input)
        {
            CallNames.Add(nameof(ShareSurveyAsync));
            (ReceivedId, ReceivedSecondId) = (id, eventId);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Gets or sets the page the fake returns for the not-answered list.</summary>
        public PagedResult<SurveyPendingResult> PendingPage { get; set; } = new PagedResult<SurveyPendingResult>();

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SurveyPendingResult>> GetSurveyPendingAsync(SurveyPendingQueryDTO query)
        {
            CallNames.Add(nameof(GetSurveyPendingAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PendingPage);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveySaveResult> DeleteSurveyQuestionAsync(int id, int questionId)
        {
            CallNames.Add(nameof(DeleteSurveyQuestionAsync));
            (ReceivedId, ReceivedSecondId) = (id, questionId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The answers.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SurveyResponseSaveResult> SaveMySurveyAsync(int bookingId, int surveyId, SurveyAnswersDTO input)
        {
            CallNames.Add(nameof(SaveMySurveyAsync));
            (ReceivedId, ReceivedSecondId) = (bookingId, surveyId);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ResponseOutcome);
        }
    }
}
