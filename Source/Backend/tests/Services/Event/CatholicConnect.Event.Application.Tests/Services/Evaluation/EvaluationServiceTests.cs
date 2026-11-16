namespace CatholicConnect.Event.Application.Tests.Services.Evaluation
{
    /// <summary>
    /// Tests for <see cref="EvaluationService"/>: every outcome of every method to its exact status code and message, the evaluation form and results of an event, the
    /// first save and the update of the user's own answers, the unauthenticated refusal and the exception path.
    /// </summary>
    public class EvaluationServiceTests
    {
        private readonly FakeSurveyRepository _repository = new();

        private EvaluationService Service(UserContextData? user = null)
        {
            return new EvaluationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<EvaluationService>.Instance);
        }

        private static EvaluationAnswersDTO Answers()
        {
            return new EvaluationAnswersDTO { SurveyId = 4, Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = "Good" }] };
        }

        [Fact]
        public async Task GetEvaluationListAsync_SignedIn_ReturnsThePage()
        {
            var query = new EvaluationQueryDTO { PageNumber = 2 };

            var result = await Service().GetEvaluationListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.IsType<PagedResult<EvaluationRowResult>>(result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetEvaluationListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEvaluationListAsync(new EvaluationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetEvaluationListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEvaluationListAsync(new EvaluationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetEvaluationFormAsync_FormPublished_ReturnsTheFormWithTheEventNameAndTheUsersAnswers()
        {
            var result = await Service().GetEvaluationFormAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var form = Assert.IsType<EvaluationFormResult>(result.ResultData);
            Assert.Equal("Retreat", form.EventName);
            Assert.NotNull(_repository.Form);
            Assert.Same(_repository.Form.Survey, form.Survey);
            Assert.Equal("Good", Assert.Single(form.Answers).AnswerText);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetEvaluationFormAsync_NoForm_ReturnsNotFoundWithTheFormMessage()
        {
            _repository.Form = null;

            var result = await Service().GetEvaluationFormAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(EventMessages.SurveyNoEvaluationForm, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetEvaluationFormAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEvaluationFormAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetEvaluationFormAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEvaluationFormAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetEventEvaluationAsync_FormPublished_ReturnsTheResultsAndTheRespondents()
        {
            _repository.Report = new SurveyReportResult { SurveyId = 4, Title = "Feedback", EventId = 3, ResponseCount = 2, Questions = [new SurveyReportQuestionResult { Id = 1 }] };
            _repository.Respondents = [new SurveyRespondentResult { Name = "Ann Admin", Email = "ann@example.com", SubmittedAt = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc) }];

            var result = await Service().GetEventEvaluationAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var report = Assert.IsType<EvaluationReportResult>(result.ResultData);
            Assert.Equal((4, "Feedback", 2), (report.SurveyId, report.Title, report.ResponseCount));
            Assert.Single(report.Questions);
            var respondent = Assert.Single(report.Respondents);
            Assert.Equal("Ann Admin", respondent.Name);
            Assert.Equal([nameof(ISurveyRepository.GetEvaluationFormAsync), nameof(ISurveyRepository.GetSurveyResultsAsync), nameof(ISurveyRepository.GetSurveyRespondentsAsync)], _repository.CallNames);
            var query = Assert.IsType<SurveyRespondentQueryDTO>(_repository.ReceivedArgument);
            Assert.Equal((4, 3, Constant.Paging.MaxPageSize), (query.Id, query.EventId, query.PageSize));
        }

        [Fact]
        public async Task GetEventEvaluationAsync_NoForm_ReturnsNotFoundAndReadsNoResults()
        {
            _repository.Form = null;

            var result = await Service().GetEventEvaluationAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(EventMessages.SurveyNoEvaluationForm, result.StatusMessage);
            Assert.Equal([nameof(ISurveyRepository.GetEvaluationFormAsync)], _repository.CallNames);
        }

        [Fact]
        public async Task GetEventEvaluationAsync_ResultsMissing_ReturnsNotFound()
        {
            _repository.Report = null;

            var result = await Service().GetEventEvaluationAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(EventMessages.SurveyNoEvaluationForm, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventEvaluationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventEvaluationAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetEventEvaluationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventEvaluationAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveEvaluationAsync_FirstSave_ReturnsSavedSuccessfully()
        {
            _repository.ResponseOutcome = new SurveyResponseSaveResult { Result = 9, IsUpdate = false };
            var input = Answers();

            var result = await Service().SaveEvaluationAsync(3, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedEventId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SaveEvaluationAsync_AgainByTheSameUser_ReturnsUpdatedSuccessfully()
        {
            _repository.ResponseOutcome = new SurveyResponseSaveResult { Result = 9, IsUpdate = true };

            var result = await Service().SaveEvaluationAsync(3, Answers());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-30, ErrorCodes.Conflict, EventMessages.SurveyNotOpen)]
        [InlineData(-29, ErrorCodes.UnprocessableEntity, EventMessages.SurveyRequiredUnanswered)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.SurveyAnswerNotAllowed)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveEvaluationAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.ResponseOutcome = new SurveyResponseSaveResult { Result = outcome };

            var result = await Service().SaveEvaluationAsync(3, Answers());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveEvaluationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SaveEvaluationAsync(3, Answers());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SaveEvaluationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveEvaluationAsync(3, Answers());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
