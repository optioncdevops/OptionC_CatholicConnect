namespace CatholicConnect.Parish.Application.Tests.Services.Survey
{
    /// <summary>
    /// Tests for <see cref="SurveyService"/>: the reads (found, not found, a non-positive id without a database call, the questions of a survey), the adds with
    /// the new id, the update and delete outcomes, every outcome of MapSurveyRefusal and MapQuestionRefusal (a name or question that exists 409, options that do
    /// not fit 422), the unauthenticated refusal without a database call, the logged exception paths with their templates and the null inputs.
    /// </summary>
    public class SurveyServiceTests
    {
        private readonly FakeSurveyRepository _repository = new();
        private readonly RecordingLogger<SurveyService> _logger = new();

        /// <summary>Gets every refusal of Parish.usp_Survey_Manage with the status code and message MapSurveyRefusal gives it.</summary>
        public static TheoryData<SurveySaveStatus, int, string> SurveyRefusals { get; } = new()
        {
            { SurveySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { SurveySaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.SurveyNameExists }
        };

        /// <summary>Gets every refusal of Parish.usp_SurveyQuestion_Manage with the status code and message MapQuestionRefusal gives it.</summary>
        public static TheoryData<SurveySaveStatus, int, string> QuestionRefusals { get; } = new()
        {
            { SurveySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { SurveySaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.SurveyQuestionExists },
            { SurveySaveStatus.OptionsMisfit, ErrorCodes.UnprocessableEntity, ParishMessages.SurveyOptionsMisfit }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private SurveyService Service(UserContextData? user = null)
        {
            return new SurveyService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A valid question.</summary>
        /// <returns>The form.</returns>
        private static SurveyQuestionDTO Question()
        {
            return new SurveyQuestionDTO { SurveyId = 4, QuestionText = "How Often?", FieldType = SurveyFieldType.SingleChoice, Options = ["Weekly", "Monthly"] };
        }

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSurveysAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new SurveyQueryDTO { Search = "Par" };

            var result = await Service().GetSurveysAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(ISurveyRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The survey and question reads answer the row, or NotFound when it is not of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSurveyAndQuestion_FoundAndNotFound_ReturnTheirStatus()
        {
            var survey = _repository.Survey;
            var question = _repository.Question;
            var foundSurvey = await Service().GetSurveyAsync(4);
            var foundQuestion = await Service().GetQuestionAsync(9);
            _repository.Survey = null;
            _repository.Question = null;
            ResultArgs[] missing = [await Service().GetSurveyAsync(4), await Service().GetQuestionAsync(9)];

            Assert.Equal(ErrorCodes.Success, foundSurvey.StatusCode);
            Assert.Same(survey, foundSurvey.ResultData);
            Assert.Equal(ErrorCodes.Success, foundQuestion.StatusCode);
            Assert.Same(question, foundQuestion.ResultData);
            Assert.All(missing, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(missing, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(missing, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    nameof(ISurveyRepository.GetByIdAsync), nameof(ISurveyRepository.GetQuestionByIdAsync), nameof(ISurveyRepository.GetByIdAsync),
                    nameof(ISurveyRepository.GetQuestionByIdAsync)
                ],
                _repository.Calls);
        }

        /// <summary>The questions read answers the questions of the survey; a non-positive survey answers an empty list without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetQuestionsAsync_Survey_ReturnsTheQuestions()
        {
            var result = await Service().GetQuestionsAsync(4);
            var none = await Service().GetQuestionsAsync(0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Questions, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal(ErrorCodes.Success, none.StatusCode);
            Assert.Empty(Assert.IsType<List<SurveyQuestionListResult>>(none.ResultData));
            Assert.Equal([nameof(ISurveyRepository.GetQuestionsAsync)], _repository.Calls);
        }

        /// <summary>The results answer the survey's counts, or NotFound when it is not a survey of the parish; a non-positive id is not read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResultsAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var results = _repository.Results;
            var found = await Service().GetResultsAsync(4);
            _repository.Results = null;
            var missing = await Service().GetResultsAsync(4);
            var none = await Service().GetResultsAsync(0);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(results, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal([nameof(ISurveyRepository.GetResultsAsync), nameof(ISurveyRepository.GetResultsAsync)], _repository.Calls);
        }

        /// <summary>The text answers pass the query on and answer the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTextAnswersAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new SurveyTextAnswerQueryDTO { QuestionId = 9 };

            var result = await Service().GetTextAnswersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.TextAnswers, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the reads and the deletes.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetAndDelete_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetSurveyAsync(id), await service.GetQuestionAsync(id), await service.DeleteSurveyAsync(id), await service.DeleteQuestionAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved survey or question answers Created with the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Adds_Saved_ReturnCreatedWithTheId()
        {
            _repository.Outcome = new SurveySaveResult { Result = 12 };
            var survey = new SurveyDTO { Name = "Parish Life" };
            var question = Question();

            var savedSurvey = await Service().AddSurveyAsync(survey);
            Assert.Same(survey, _repository.ReceivedArgument);
            var savedQuestion = await Service().AddQuestionAsync(question);
            Assert.Same(question, _repository.ReceivedArgument);

            Assert.All([savedSurvey, savedQuestion], result => Assert.Equal(ErrorCodes.Created, result.StatusCode));
            Assert.All([savedSurvey, savedQuestion], result => Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage));
            Assert.All([savedSurvey, savedQuestion], result => Assert.Equal(12, result.ResultData));
            Assert.Equal([nameof(ISurveyRepository.AddAsync), nameof(ISurveyRepository.AddQuestionAsync)], _repository.Calls);
        }

        /// <summary>A refused survey add, update or delete answers the status and message of MapSurveyRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(SurveyRefusals))]
        public async Task SurveyWrites_Refused_ReturnTheStatusAndMessage(SurveySaveStatus status, int code, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = (int)status };
            var service = Service();

            ResultArgs[] results = [await service.AddSurveyAsync(new SurveyDTO()), await service.UpdateSurveyAsync(new SurveyUpdateDTO { Id = 4 }), await service.DeleteSurveyAsync(4)];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A refused question add, update or delete answers the status and message of MapQuestionRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(QuestionRefusals))]
        public async Task QuestionWrites_Refused_ReturnTheStatusAndMessage(SurveySaveStatus status, int code, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = (int)status };
            var service = Service();

            ResultArgs[] results = [await service.AddQuestionAsync(Question()), await service.UpdateQuestionAsync(new SurveyQuestionUpdateDTO { Id = 9 }), await service.DeleteQuestionAsync(9)];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
        }

        /// <summary>A done update answers Success with "Updated Successfully." and a done delete "Deleted Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdatesAndDeletes_Done_ReturnTheirMessages()
        {
            var survey = new SurveyUpdateDTO { Id = 4, Name = "Parish Life" };
            var question = new SurveyQuestionUpdateDTO { Id = 9, SurveyId = 4, QuestionText = "Why?", FieldType = SurveyFieldType.Text };
            var service = Service();

            ResultArgs[] updates = [await service.UpdateSurveyAsync(survey), await service.UpdateQuestionAsync(question)];
            Assert.Same(question, _repository.ReceivedArgument);
            ResultArgs[] deletes = [await service.DeleteSurveyAsync(4), await service.DeleteQuestionAsync(9)];

            Assert.All(updates, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All(updates, result => Assert.Equal("Updated Successfully.", result.StatusMessage));
            Assert.All(deletes, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All(deletes, result => Assert.Equal("Deleted Successfully.", result.StatusMessage));
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal(
                [
                    nameof(ISurveyRepository.UpdateAsync), nameof(ISurveyRepository.UpdateQuestionAsync), nameof(ISurveyRepository.DeleteAsync),
                    nameof(ISurveyRepository.DeleteQuestionAsync)
                ],
                _repository.Calls);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetSurveysAsync(new SurveyQueryDTO()), await service.GetSurveyAsync(4), await service.AddSurveyAsync(new SurveyDTO()),
                await service.UpdateSurveyAsync(new SurveyUpdateDTO { Id = 4 }), await service.DeleteSurveyAsync(4), await service.GetQuestionsAsync(4),
                await service.GetQuestionAsync(9), await service.AddQuestionAsync(Question()), await service.UpdateQuestionAsync(new SurveyQuestionUpdateDTO { Id = 9 }),
                await service.DeleteQuestionAsync(9), await service.GetResultsAsync(4), await service.GetTextAnswersAsync(new SurveyTextAnswerQueryDTO { QuestionId = 9 })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetSurveysAsync(new SurveyQueryDTO()), await service.GetSurveyAsync(4), await service.AddSurveyAsync(new SurveyDTO()),
                await service.UpdateSurveyAsync(new SurveyUpdateDTO { Id = 4 }), await service.DeleteSurveyAsync(4), await service.GetQuestionsAsync(4),
                await service.GetQuestionAsync(9), await service.AddQuestionAsync(Question()), await service.UpdateQuestionAsync(new SurveyQuestionUpdateDTO { Id = 9 }),
                await service.DeleteQuestionAsync(9), await service.GetResultsAsync(4), await service.GetTextAnswersAsync(new SurveyTextAnswerQueryDTO { QuestionId = 9 })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetSurveysFailed, ParishLogMessages.GetSurveysFailed, ParishLogMessages.SaveSurveyFailed, ParishLogMessages.SaveSurveyFailed,
                    ParishLogMessages.DeleteSurveyFailed, ParishLogMessages.GetSurveysFailed, ParishLogMessages.GetSurveysFailed, ParishLogMessages.SaveSurveyQuestionFailed,
                    ParishLogMessages.SaveSurveyQuestionFailed, ParishLogMessages.DeleteSurveyQuestionFailed, ParishLogMessages.GetSurveyResultsFailed,
                    ParishLogMessages.GetSurveyResultsFailed
                ],
                _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSurveysAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddSurveyAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateSurveyAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddQuestionAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateQuestionAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetTextAnswersAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>MapSurveyRefusal maps every refusal to its status and message; Done, a misfit and an unknown outcome are a failed save.</summary>
        [Fact]
        public void MapSurveyRefusal_EveryOutcome_MapsToItsStatus()
        {
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), SurveyService.MapSurveyRefusal(SurveySaveStatus.NotFound));
            Assert.Equal((ErrorCodes.Conflict, ParishMessages.SurveyNameExists), SurveyService.MapSurveyRefusal(SurveySaveStatus.Exists));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SurveyService.MapSurveyRefusal(SurveySaveStatus.OptionsMisfit));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SurveyService.MapSurveyRefusal(SurveySaveStatus.Done));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SurveyService.MapSurveyRefusal((SurveySaveStatus)(-50)));
        }

        /// <summary>MapQuestionRefusal maps every refusal to its status and message; Done and an unknown outcome are a failed save.</summary>
        [Fact]
        public void MapQuestionRefusal_EveryOutcome_MapsToItsStatus()
        {
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), SurveyService.MapQuestionRefusal(SurveySaveStatus.NotFound));
            Assert.Equal((ErrorCodes.Conflict, ParishMessages.SurveyQuestionExists), SurveyService.MapQuestionRefusal(SurveySaveStatus.Exists));
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.SurveyOptionsMisfit), SurveyService.MapQuestionRefusal(SurveySaveStatus.OptionsMisfit));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SurveyService.MapQuestionRefusal(SurveySaveStatus.Done));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SurveyService.MapQuestionRefusal((SurveySaveStatus)(-50)));
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("Survey Name Already Exists.", ParishMessages.SurveyNameExists);
            Assert.Equal("This Question Already Exists In The Survey.", ParishMessages.SurveyQuestionExists);
            Assert.Equal("The Options Do Not Fit The Field Type.", ParishMessages.SurveyOptionsMisfit);
        }
    }
}
