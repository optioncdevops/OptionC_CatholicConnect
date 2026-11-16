namespace CatholicConnect.Parish.Application.Tests.Services.SurveyResponse
{
    /// <summary>
    /// Tests for <see cref="SurveyResponseService"/>: the open list, the form (found, not open, a non-positive id without a database call), the save with the
    /// new response id, every outcome of MapRefusal (not open 404, answered 409, the answer rules 422), the unauthenticated refusal without a database call, the
    /// logged exception paths with their templates and the null inputs.
    /// </summary>
    public class SurveyResponseServiceTests
    {
        private readonly FakeSurveyResponseRepository _repository = new();
        private readonly RecordingLogger<SurveyResponseService> _logger = new();

        /// <summary>Gets every refusal of the save with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<SurveyResponseSaveStatus, int, string> Refusals { get; } = new()
        {
            { SurveyResponseSaveStatus.NotOpen, ErrorCodes.NotFound, ParishMessages.SurveyNotOpen },
            { SurveyResponseSaveStatus.Answered, ErrorCodes.Conflict, ParishMessages.SurveyAlreadyAnswered },
            { SurveyResponseSaveStatus.AnswersMisfit, ErrorCodes.UnprocessableEntity, ParishMessages.SurveyAnswersMisfit },
            { SurveyResponseSaveStatus.RequiredMissing, ErrorCodes.UnprocessableEntity, ParishMessages.SurveyRequiredMissing },
            { SurveyResponseSaveStatus.NoAnswer, ErrorCodes.UnprocessableEntity, ParishMessages.SurveyNoAnswer }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private SurveyResponseService Service(UserContextData? user = null)
        {
            return new SurveyResponseService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A response with one chosen option.</summary>
        /// <returns>The response.</returns>
        private static SurveyResponseDTO Response()
        {
            return new SurveyResponseDTO { SurveyId = 4, Answers = [new SurveyAnswerDTO { QuestionId = 9, OptionId = 22 }] };
        }

        /// <summary>The open list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOpenSurveysAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new OpenSurveyQueryDTO { Search = "Par" };

            var result = await Service().GetOpenSurveysAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The form answers the open survey, or NotFound "This Survey Is Not Open For Answers." when it is not open.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFormAsync_OpenAndNotOpen_ReturnTheirStatus()
        {
            var form = _repository.Form;
            var open = await Service().GetFormAsync(4);
            _repository.Form = null;
            var closed = await Service().GetFormAsync(4);

            Assert.Equal(ErrorCodes.Success, open.StatusCode);
            Assert.Same(form, open.ResultData);
            Assert.Equal(ErrorCodes.NotFound, closed.StatusCode);
            Assert.Equal("This Survey Is Not Open For Answers.", closed.StatusMessage);
            Assert.Null(closed.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        /// <summary>A non-positive survey is not open without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetFormAsync_NonPositiveId_ReturnsNotOpenWithoutReading(int id)
        {
            var result = await Service().GetFormAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.SurveyNotOpen, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A saved response answers Created with the new response identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveAsync_Saved_ReturnsCreatedWithTheId()
        {
            var input = Response();

            var result = await Service().SaveAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISurveyResponseRepository.SaveAsync)], _repository.Calls);
        }

        /// <summary>A refused save answers the status and message of MapRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveAsync_Refused_ReturnsTheStatusAndMessage(SurveyResponseSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = (int)status };

            var result = await Service().SaveAsync(Response());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetOpenSurveysAsync(new OpenSurveyQueryDTO()), await service.GetFormAsync(4), await service.SaveAsync(Response())];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetOpenSurveysAsync(new OpenSurveyQueryDTO()), await service.GetFormAsync(4), await service.SaveAsync(Response())];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.Equal(
                [ParishLogMessages.GetSurveyFormFailed, ParishLogMessages.GetSurveyFormFailed, ParishLogMessages.SaveSurveyResponseFailed],
                _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetOpenSurveysAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>MapRefusal maps every refusal to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(SurveyResponseSaveStatus status, int code, string message)
        {
            Assert.Equal((code, message), SurveyResponseService.MapRefusal(status));
        }

        /// <summary>MapRefusal answers a failed save for an unknown outcome.</summary>
        [Fact]
        public void MapRefusal_Unknown_IsAFailedSave()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SurveyResponseService.MapRefusal((SurveyResponseSaveStatus)(-50)));
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("You Have Already Answered This Survey.", ParishMessages.SurveyAlreadyAnswered);
            Assert.Equal("Answer Every Required Question.", ParishMessages.SurveyRequiredMissing);
        }
    }
}
