namespace CatholicConnect.Event.Application.Tests.Services.Survey
{
    /// <summary>
    /// Tests for <see cref="SurveyService"/>: every outcome of every method to its exact status code and message, the cover image files kept under the service file root,
    /// the share, the unauthenticated refusal and the exception path.
    /// </summary>
    public class SurveyServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 1, 2];

        private readonly FakeSurveyRepository _repository = new();
        private readonly FakeEventSurveyRepository _eventRepository = new();
        private readonly FakeFileHandler _files = new();

        private SurveyService Service(UserContextData? user = null)
        {
            return new SurveyService(_repository, _eventRepository, _files, user ?? TestUsers.SignedIn(), NullLogger<SurveyService>.Instance);
        }

        private static SurveyDTO Survey()
        {
            return new SurveyDTO { Title = "Feedback", Audience = SurveyLimits.AudienceParticipants, Status = SurveyLimits.StatusDraft, Questions = [new SurveyQuestionDTO { Text = "How was it?", QuestionType = SurveyLimits.QuestionText }] };
        }

        private static SurveyImageDTO Image(string name = "cover.PNG")
        {
            return new SurveyImageDTO { File = new FormFile(new MemoryStream(_png), 0, _png.Length, "file", name) };
        }

        [Fact]
        public async Task GetSurveyListAsync_SignedIn_ReturnsThePage()
        {
            var query = new SurveyQueryDTO { EventScope = SurveyLimits.ScopeDefault, PageNumber = 2 };

            var result = await Service().GetSurveyListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<PagedResult<SurveyRowResult>>(result.ResultData).PageNumber);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSurveyListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyListAsync(new SurveyQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSurveyListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSurveyListAsync(new SurveyQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSurveyByIdAsync_Found_ReturnsTheForm()
        {
            var result = await Service().GetSurveyByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Edit, result.ResultData);
            Assert.Equal(4, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetSurveyByIdAsync_IdZero_ReturnsTheBlankFormWithTheEvents()
        {
            _repository.Edit = new SurveyEditResult { Survey = null, Events = [new EventLookupResult { Id = 3, Name = "Retreat" }] };

            var result = await Service().GetSurveyByIdAsync(0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Edit, result.ResultData);
        }

        [Fact]
        public async Task GetSurveyByIdAsync_UnknownSurvey_ReturnsNotFound()
        {
            _repository.Edit = new SurveyEditResult { Survey = null };

            var result = await Service().GetSurveyByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetSurveyByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyByIdAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSurveyByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSurveyByIdAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("a.png", EventFilePaths.PngContentType)]
        [InlineData("a.PNG", EventFilePaths.PngContentType)]
        [InlineData("a.jpg", EventFilePaths.JpegContentType)]
        [InlineData("a.jpeg", EventFilePaths.JpegContentType)]
        public async Task GetSurveyImageAsync_FileExists_ReturnsTheFileWithItsContentType(string name, string contentType)
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = name };
            _files.Files[$"{EventFilePaths.SurveyFolder}/{name}"] = [7, 7];

            var result = await Service().GetSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([7, 7], file.Content);
        }

        [Fact]
        public async Task GetSurveyImageAsync_NoImage_ReturnsNotFound()
        {
            _repository.Outcome = new SurveySaveResult { Result = 0 };

            var result = await Service().GetSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSurveyImageAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "gone.png" };

            var result = await Service().GetSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetSurveyImageAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSurveyImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetSurveyResultsAsync_Found_ReturnsTheResultsAndPassesTheEvent()
        {
            var result = await Service().GetSurveyResultsAsync(4, 3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Report, result.ResultData);
            Assert.Equal((4, 3), (_repository.ReceivedId, _repository.ReceivedEventId));
        }

        [Fact]
        public async Task GetSurveyResultsAsync_NotOfTheParish_ReturnsNotFound()
        {
            _repository.Report = null;

            var result = await Service().GetSurveyResultsAsync(4, null);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSurveyResultsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyResultsAsync(4, null);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetSurveyResultsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSurveyResultsAsync(4, null);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetSurveyTextAnswersAsync_SignedIn_ReturnsThePage()
        {
            var query = new SurveyTextAnswerQueryDTO { Id = 4, QuestionId = 7 };

            var result = await Service().GetSurveyTextAnswersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.IsType<PagedResult<SurveyTextAnswerResult>>(result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSurveyTextAnswersAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyTextAnswersAsync(new SurveyTextAnswerQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSurveyTextAnswersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSurveyTextAnswersAsync(new SurveyTextAnswerQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetSurveyRespondentsAsync_SignedIn_ReturnsThePage()
        {
            var query = new SurveyRespondentQueryDTO { Id = 4 };

            var result = await Service().GetSurveyRespondentsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<SurveyRespondentResult>>(result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSurveyRespondentsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyRespondentsAsync(new SurveyRespondentQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetSurveyRespondentsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSurveyRespondentsAsync(new SurveyRespondentQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddSurveyAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new SurveySaveResult { Result = 9 };
            var input = Survey();

            var result = await Service().AddSurveyAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.SurveyTitleExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.SurveyEventInvalid)]
        [InlineData(-8, ErrorCodes.Conflict, EventMessages.SurveyLimit)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddSurveyAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = outcome };

            var result = await Service().AddSurveyAsync(Survey());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddSurveyAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddSurveyAsync(Survey());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddSurveyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddSurveyAsync(Survey());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_NewImage_SavesUnderAServerNameAndRemovesThePreviousFile()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "old.png" };
            _files.Files[$"{EventFilePaths.SurveyFolder}/old.png"] = [1];

            var result = await Service().UploadSurveyImageAsync(4, Image("../../evil.PNG"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            string saved = Assert.Single(_files.Files.Keys, key => !key.EndsWith("old.png", StringComparison.Ordinal));
            Assert.StartsWith($"{EventFilePaths.SurveyFolder}/", saved, StringComparison.Ordinal);
            Assert.EndsWith(".png", saved, StringComparison.Ordinal);
            Assert.DoesNotContain("evil", saved, StringComparison.Ordinal);
            Assert.Equal(_repository.ReceivedFileName, Path.GetFileName(saved));
            Assert.Equal([$"{EventFilePaths.SurveyFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_FirstImage_DeletesNothing()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1 };

            var result = await Service().UploadSurveyImageAsync(4, Image("cover.jpg"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadSurveyImageAsync_Refused_MapsTheStatusAndSavesNoFile(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = outcome };

            var result = await Service().UploadSurveyImageAsync(4, Image());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_FileSaveFails_RestoresThePreviousImage()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "old.png" };
            _files.SaveThrows = true;

            var result = await Service().UploadSurveyImageAsync(4, Image());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("old.png", _repository.FileNames[^1]);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_EmptyFile_ReturnsBadRequest()
        {
            var result = await Service().UploadSurveyImageAsync(4, new SurveyImageDTO { File = new FormFile(new MemoryStream(), 0, 0, "file", "a.png") });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.SurveyImageRequired, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadSurveyImageAsync(4, Image());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_PreviousFileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UploadSurveyImageAsync(4, Image());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task UploadSurveyImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UploadSurveyImageAsync(4, Image());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ShareSurveyAsync_Recorded_ReturnsTheCountAndTheNotSentStatus()
        {
            _eventRepository.Outcome = new SurveySaveResult { Result = 2 };
            var input = new SurveyShareDTO { AttendeeIds = [1, 2], Subject = "Please answer", Message = "Thanks" };

            var result = await Service().ShareSurveyAsync(4, 3, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            var shared = Assert.IsType<SurveyShareResult>(result.ResultData);
            Assert.Equal(2, shared.Recorded);
            Assert.Equal("Not Sent", shared.Status);
            Assert.Equal((4, 3), (_eventRepository.ReceivedId, _eventRepository.ReceivedSecondId));
            Assert.Same(input, _eventRepository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.SurveyShareAttendeesNotOfEvent)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, EventMessages.SurveyShareNoRecipient)]
        [InlineData(-30, ErrorCodes.Conflict, EventMessages.SurveyShareNotPublished)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ShareSurveyAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _eventRepository.Outcome = new SurveySaveResult { Result = outcome };

            var result = await Service().ShareSurveyAsync(4, 3, new SurveyShareDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ShareSurveyAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).ShareSurveyAsync(4, 3, new SurveyShareDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_eventRepository.CallNames);
        }

        [Fact]
        public async Task ShareSurveyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _eventRepository.Throws = true;

            var result = await Service().ShareSurveyAsync(4, 3, new SurveyShareDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.SurveyTitleExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.SurveyEventInvalid)]
        [InlineData(-28, ErrorCodes.Conflict, EventMessages.SurveyLocked)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateSurveyAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = outcome };
            var input = Survey();

            var result = await Service().UpdateSurveyAsync(4, input);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateSurveyAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateSurveyAsync(4, Survey());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateSurveyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateSurveyAsync(4, Survey());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetSurveyStatusAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = outcome };
            var input = new SurveyStatusDTO { Id = 4, Status = SurveyLimits.StatusPublished };

            var result = await Service().SetSurveyStatusAsync(input);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SetSurveyStatusAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SetSurveyStatusAsync(new SurveyStatusDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SetSurveyStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetSurveyStatusAsync(new SurveyStatusDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSurveyAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = outcome };

            var result = await Service().DeleteSurveyAsync(4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetSurveyPendingAsync_SignedIn_ReturnsThePageAndPassesTheQuery()
        {
            var query = new SurveyPendingQueryDTO { Id = 4, EventId = 3 };
            _eventRepository.PendingPage = new PagedResult<SurveyPendingResult> { Items = [new SurveyPendingResult { AttendeeId = 9, Name = "Maria Santos" }], TotalCount = 1 };

            var result = await Service().GetSurveyPendingAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_eventRepository.PendingPage, result.ResultData);
            Assert.Same(query, _eventRepository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSurveyPendingAsync_NoUser_ReturnsUnAuthorizedAndReadsNothing()
        {
            var result = await Service(TestUsers.Anonymous()).GetSurveyPendingAsync(new SurveyPendingQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_eventRepository.CallNames);
        }

        [Fact]
        public async Task GetSurveyPendingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _eventRepository.Throws = true;

            var result = await Service().GetSurveyPendingAsync(new SurveyPendingQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-28, ErrorCodes.Conflict, EventMessages.SurveyLocked)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.SurveyQuestionLast)]
        [InlineData(-30, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSurveyQuestionAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _eventRepository.Outcome = new SurveySaveResult { Result = outcome };

            var result = await Service().DeleteSurveyQuestionAsync(4, 11);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((4, 11), (_eventRepository.ReceivedId, _eventRepository.ReceivedSecondId));
        }

        [Fact]
        public async Task DeleteSurveyQuestionAsync_NoUser_ReturnsUnAuthorizedAndDeletesNothing()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSurveyQuestionAsync(4, 11);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_eventRepository.CallNames);
        }

        [Fact]
        public async Task DeleteSurveyQuestionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _eventRepository.Throws = true;

            var result = await Service().DeleteSurveyQuestionAsync(4, 11);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSurveyAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSurveyAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteSurveyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSurveyAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSurveyImageAsync_HasImage_ClearsTheRowAndRemovesTheFile()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "old.png" };

            var result = await Service().DeleteSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Null(_repository.ReceivedFileName);
            Assert.Equal([$"{EventFilePaths.SurveyFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteSurveyImageAsync_NoImage_StillSucceedsAndDeletesNoFile()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1 };

            var result = await Service().DeleteSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-30, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSurveyImageAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new SurveySaveResult { Result = outcome, FileName = "old.png" };

            var result = await Service().DeleteSurveyImageAsync(4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteSurveyImageAsync_FileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSurveyImageAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteSurveyImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSurveyImageAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
