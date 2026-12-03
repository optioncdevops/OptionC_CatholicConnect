using CatholicConnect.Parish.Infrastructure.Repositories.Survey;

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

        /// <summary>A done update answers Success with "Updated successfully." and a done delete "Deleted successfully.".</summary>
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
            Assert.All(updates, result => Assert.Equal("Updated successfully.", result.StatusMessage));
            Assert.All(deletes, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All(deletes, result => Assert.Equal("Deleted successfully.", result.StatusMessage));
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

        #region Repository

        /// <summary>Creates the context of a user other than the default test user.</summary>
        /// <returns>The context.</returns>
        private static UserContextData OtherUser()
        {
            return new UserContextData { UserId = 31, DioceseId = 2, ParishId = 44, RoleId = 5 };
        }

        /// <summary>Asserts the procedure, the action and the parish and user of <see cref="OtherUser"/> of one recorded call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="procedure">The expected procedure.</param>
        /// <param name="action">The expected ActionId.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, string procedure, DefaultNumber action)
        {
            Assert.Equal(procedure, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Authentication.UserId));
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(SurveyRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(ISurveyRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The list sends the context with ActionId 5 and the paging, search and sort values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetList_SendsTheContextAndTheQuery()
        {
            var handler = new RecordingDapperHandler();
            var query = new SurveyQueryDTO { PageNumber = 2, PageSize = 25, Search = "Pa", SortBy = "name", SortDescending = true };

            await new SurveyRepository(handler, OtherUser()).GetListAsync(query);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, StoredProcedure.SurveyManage, DefaultNumber.Five);
            Assert.Equal(2, call.Parameters.Get<int>(Params.Common.PageNumber));
            Assert.Equal(25, call.Parameters.Get<int>(Params.Common.PageSize));
            Assert.Equal("Pa", call.Parameters.Get<string>(Params.Common.Search));
            Assert.Equal("name", call.Parameters.Get<string>(Params.Common.SortBy));
            Assert.True(call.Parameters.Get<bool>(Params.Common.SortDescending));
        }

        /// <summary>The reads send the context, their ActionId, their procedure and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Reads_SendTheContextAndTheIds()
        {
            var handler = new RecordingDapperHandler();
            var repository = new SurveyRepository(handler, OtherUser());

            await repository.GetByIdAsync(3);
            await repository.GetQuestionsAsync(4);
            await repository.GetQuestionByIdAsync(5);
            await repository.GetResultsAsync(6);

            Assert.Equal(4, handler.Calls.Count);
            AssertScope(handler.Calls[0], StoredProcedure.SurveyManage, DefaultNumber.Four);
            Assert.Equal(3, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[1], StoredProcedure.SurveyQuestionManage, DefaultNumber.Five);
            Assert.Equal(4, handler.Calls[1].Parameters.Get<int>(Params.Survey.SurveyId));
            AssertScope(handler.Calls[2], StoredProcedure.SurveyQuestionManage, DefaultNumber.Four);
            Assert.Equal(5, handler.Calls[2].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[3], StoredProcedure.SurveyResponseManage, DefaultNumber.Four);
            Assert.Equal(6, handler.Calls[3].Parameters.Get<int>(Params.Survey.SurveyId));
        }

        /// <summary>The text answers send the context, ActionId 5, the question and the paging values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetTextAnswers_SendsTheContextTheQuestionAndThePaging()
        {
            var handler = new RecordingDapperHandler();

            await new SurveyRepository(handler, OtherUser()).GetTextAnswersAsync(new SurveyTextAnswerQueryDTO { QuestionId = 9, PageNumber = 3, PageSize = 10 });

            var call = Assert.Single(handler.Calls);
            AssertScope(call, StoredProcedure.SurveyResponseManage, DefaultNumber.Five);
            Assert.Equal(9, call.Parameters.Get<int>(Params.Survey.QuestionId));
            Assert.Equal(3, call.Parameters.Get<int>(Params.Common.PageNumber));
            Assert.Equal(10, call.Parameters.Get<int>(Params.Common.PageSize));
        }

        /// <summary>The add sends the context with ActionId 1 and the form columns, and no identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Add_SendsTheContextAndTheForm()
        {
            var handler = new RecordingDapperHandler();

            await new SurveyRepository(handler, OtherUser()).AddAsync(new SurveyDTO { Name = "Parish Survey", Description = "Tell us.", IsActive = false });

            var call = Assert.Single(handler.Calls);
            AssertScope(call, StoredProcedure.SurveyManage, DefaultNumber.One);
            Assert.Equal("Parish Survey", call.Parameters.Get<string>(Params.Common.Name));
            Assert.Equal("Tell us.", call.Parameters.Get<string>(Params.Survey.Description));
            Assert.False(call.Parameters.Get<bool>(Params.Common.IsActive));
            Assert.DoesNotContain(Params.Common.Id.TrimStart('@'), call.Parameters.ParameterNames);
        }

        /// <summary>The question add sends the context with ActionId 1, the survey, the question columns and the option table.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_AddQuestion_SendsTheContextTheQuestionAndTheOptions()
        {
            var handler = new RecordingDapperHandler();
            var input = new SurveyQuestionDTO { SurveyId = 7, QuestionText = "Which Mass?", FieldType = SurveyFieldType.SingleChoice, IsRequired = true, SortOrder = 2, Options = ["Sat", "Sun"] };

            await new SurveyRepository(handler, OtherUser()).AddQuestionAsync(input);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, StoredProcedure.SurveyQuestionManage, DefaultNumber.One);
            Assert.Equal(7, call.Parameters.Get<int>(Params.Survey.SurveyId));
            Assert.Equal("Which Mass?", call.Parameters.Get<string>(Params.Survey.QuestionText));
            Assert.Equal((byte)SurveyFieldType.SingleChoice, call.Parameters.Get<byte>(Params.Survey.FieldType));
            Assert.True(call.Parameters.Get<bool>(Params.Survey.IsRequired));
            Assert.Equal(2, call.Parameters.Get<int?>(Params.Survey.SortOrder));
            Assert.Contains(Params.Survey.Options.TrimStart('@'), call.Parameters.ParameterNames);
            Assert.DoesNotContain(Params.Common.Id.TrimStart('@'), call.Parameters.ParameterNames);
        }

        /// <summary>The updates send the context with ActionId 2, the identifier and the form columns.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Updates_SendTheContextTheIdAndTheForm()
        {
            var handler = new RecordingDapperHandler();
            var repository = new SurveyRepository(handler, OtherUser());

            await repository.UpdateAsync(new SurveyUpdateDTO { Id = 3, Name = "Renamed", IsActive = true });
            await repository.UpdateQuestionAsync(new SurveyQuestionUpdateDTO { Id = 5, QuestionText = "Why?", FieldType = SurveyFieldType.Text });

            Assert.Equal(2, handler.Calls.Count);
            AssertScope(handler.Calls[0], StoredProcedure.SurveyManage, DefaultNumber.Two);
            Assert.Equal(3, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal("Renamed", handler.Calls[0].Parameters.Get<string>(Params.Common.Name));
            Assert.Null(handler.Calls[0].Parameters.Get<string>(Params.Survey.Description));
            AssertScope(handler.Calls[1], StoredProcedure.SurveyQuestionManage, DefaultNumber.Two);
            Assert.Equal(5, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal("Why?", handler.Calls[1].Parameters.Get<string>(Params.Survey.QuestionText));
        }

        /// <summary>The deletes send the context with ActionId 3 and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Deletes_SendTheContextAndTheId()
        {
            var handler = new RecordingDapperHandler();
            var repository = new SurveyRepository(handler, OtherUser());

            await repository.DeleteAsync(3);
            await repository.DeleteQuestionAsync(5);

            Assert.Equal(2, handler.Calls.Count);
            AssertScope(handler.Calls[0], StoredProcedure.SurveyManage, DefaultNumber.Three);
            Assert.Equal(3, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[1], StoredProcedure.SurveyQuestionManage, DefaultNumber.Three);
            Assert.Equal(5, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The option table numbers the options from 1 in the order given and is empty for no option.</summary>
        [Fact]
        public void Repository_OptionTable_NumbersTheOptionsInOrder()
        {
            using var table = SurveyRepository.ToOptionTable(["Sat", "Sun"]);
            using var empty = SurveyRepository.ToOptionTable([]);

            Assert.Equal([nameof(SurveyQuestionOptionResult.SortOrder), nameof(SurveyQuestionOptionResult.OptionText)], table.Columns.Cast<DataColumn>().Select(column => column.ColumnName));
            Assert.Equal([1, 2], table.Rows.Cast<DataRow>().Select(row => (int)row[0]));
            Assert.Equal(["Sat", "Sun"], table.Rows.Cast<DataRow>().Select(row => (string)row[1]));
            Assert.Empty(empty.Rows);
        }

        #endregion Repository
    }
}
