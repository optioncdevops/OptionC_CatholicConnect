namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISurveyService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeSurveyService: FakeTicketingService, ISurveyService
    {
        /// <summary>Gets the last event identifier (or nullable event filter) received by a call that takes one.</summary>
        public int? LastOptionalEventId { get; private set; }

        /// <summary>Records GetSurveyListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyListAsync(SurveyQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetSurveyListAsync), 0, 0);
        }

        /// <summary>Records GetSurveyByIdAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyByIdAsync(int id)
        {
            return Record(nameof(GetSurveyByIdAsync), 0, id);
        }

        /// <summary>Records GetSurveyImageAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyImageAsync(int id)
        {
            return Record(nameof(GetSurveyImageAsync), 0, id);
        }

        /// <summary>Records GetSurveyResultsAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyResultsAsync(int id, int? eventId)
        {
            LastOptionalEventId = eventId;
            return Record(nameof(GetSurveyResultsAsync), 0, id);
        }

        /// <summary>Records GetSurveyTextAnswersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetSurveyTextAnswersAsync), 0, 0);
        }

        /// <summary>Records GetSurveyRespondentsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyRespondentsAsync(SurveyRespondentQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetSurveyRespondentsAsync), 0, 0);
        }

        /// <summary>Records AddSurveyAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSurveyAsync(SurveyDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddSurveyAsync), 0, 0);
        }

        /// <summary>Records UploadSurveyImageAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadSurveyImageAsync(int id, SurveyImageDTO input)
        {
            LastArgument = input;
            return Record(nameof(UploadSurveyImageAsync), 0, id);
        }

        /// <summary>Records ShareSurveyAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ShareSurveyAsync(int id, int eventId, SurveyShareDTO input)
        {
            LastArgument = input;
            return Record(nameof(ShareSurveyAsync), eventId, id);
        }

        /// <summary>Records GetSurveyPendingAsync.</summary>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSurveyPendingAsync(SurveyPendingQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetSurveyPendingAsync), 0, 0);
        }

        /// <summary>Records DeleteSurveyQuestionAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSurveyQuestionAsync(int id, int questionId)
        {
            return Record(nameof(DeleteSurveyQuestionAsync), questionId, id);
        }

        /// <summary>Records UpdateSurveyAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSurveyAsync(int id, SurveyDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateSurveyAsync), 0, id);
        }

        /// <summary>Records SetSurveyStatusAsync.</summary>
        /// <param name="input">The survey and the status.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetSurveyStatusAsync(SurveyStatusDTO input)
        {
            LastArgument = input;
            return Record(nameof(SetSurveyStatusAsync), 0, 0);
        }

        /// <summary>Records DeleteSurveyAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSurveyAsync(int id)
        {
            return Record(nameof(DeleteSurveyAsync), 0, id);
        }

        /// <summary>Records DeleteSurveyImageAsync.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSurveyImageAsync(int id)
        {
            return Record(nameof(DeleteSurveyImageAsync), 0, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IEvaluationService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeEvaluationService: FakeTicketingService, IEvaluationService
    {
        /// <summary>Records GetEvaluationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEvaluationListAsync(EvaluationQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetEvaluationListAsync), 0, 0);
        }

        /// <summary>Records GetEventEvaluationAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventEvaluationAsync(int eventId)
        {
            return Record(nameof(GetEventEvaluationAsync), eventId, 0);
        }

        /// <summary>Records GetEvaluationFormAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEvaluationFormAsync(int eventId)
        {
            return Record(nameof(GetEvaluationFormAsync), eventId, 0);
        }

        /// <summary>Records SaveEvaluationAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveEvaluationAsync(int eventId, EvaluationAnswersDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveEvaluationAsync), eventId, 0);
        }
    }

    /// <summary>
    /// Hand-written fake of IParticipantSurveyService: every method answers with the same configured ResultArgs and records its name and arguments (the booking is
    /// recorded as the event identifier of the base class, the survey as the row identifier).
    /// </summary>
    public sealed class FakeParticipantSurveyService: FakeTicketingService, IParticipantSurveyService
    {
        /// <summary>Records GetMySurveyListAsync.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMySurveyListAsync(int bookingId)
        {
            return Record(nameof(GetMySurveyListAsync), bookingId, 0);
        }

        /// <summary>Records GetMySurveyAsync.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMySurveyAsync(int bookingId, int surveyId)
        {
            return Record(nameof(GetMySurveyAsync), bookingId, surveyId);
        }

        /// <summary>Records GetMySurveyImageAsync.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMySurveyImageAsync(int bookingId, int surveyId)
        {
            return Record(nameof(GetMySurveyImageAsync), bookingId, surveyId);
        }

        /// <summary>Records SaveMySurveyAsync.</summary>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveMySurveyAsync(int bookingId, int surveyId, SurveyAnswersDTO input)
        {
            LastArgument = input;
            return Record(nameof(SaveMySurveyAsync), bookingId, surveyId);
        }
    }
}
