namespace CatholicConnect.Event.Application.Tests.Services.Speaker
{
    /// <summary>
    /// Tests for <see cref="SpeakerService"/>: every outcome of every method to its exact status code and message, the event header page and its not-found answer,
    /// the logo files (row first, file second, server names, the previous file removed, the restore after a failed save), the unauthenticated refusal and the
    /// exception path.
    /// </summary>
    public class SpeakerServiceTests
    {
        private readonly FakeSpeakerRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private SpeakerService Service(UserContextData? user = null)
        {
            return new SpeakerService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<SpeakerService>.Instance);
        }

        private static FormFile File(string name)
        {
            return new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "file", name);
        }

        private static SpeakerDTO Typed()
        {
            return new SpeakerDTO { FirstName = "Ann", LastName = "Alpha", Email = "ann@example.org" };
        }

        [Fact]
        public async Task GetSpeakerListAsync_EventOfTheParish_ReturnsThePageWithItsHeader()
        {
            _repository.Page = new EventContentPage<SpeakerResult> { EventName = "Retreat", IsModuleEnabled = true, Items = [new SpeakerResult { Id = 4 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetSpeakerListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSpeakerListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetSpeakerListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSpeakerListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSpeakerListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSpeakerListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSpeakerListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSpeakerByIdAsync_Found_ReturnsTheSpeaker()
        {
            _repository.Row = new SpeakerResult { Id = 4, FirstName = "Ann" };

            var result = await Service().GetSpeakerByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetSpeakerByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetSpeakerByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSpeakerByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSpeakerByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSpeakerByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSpeakerByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetExistingUserListAsync_Success_ReturnsThePage()
        {
            _repository.Users = new PagedResult<SpeakerUserResult> { Items = [new SpeakerUserResult { Id = 9, IsSpeaker = true }], TotalCount = 1 };

            var result = await Service().GetExistingUserListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Users, result.ResultData);
        }

        [Fact]
        public async Task GetExistingUserListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetExistingUserListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetExistingUserListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetExistingUserListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("l.png", EventFilePaths.PngContentType)]
        [InlineData("l.jpg", EventFilePaths.JpegContentType)]
        [InlineData("l.gif", EventFilePaths.GifContentType)]
        public async Task GetSpeakerLogoAsync_FileExists_ReturnsTheFileWithItsContentType(string name, string contentType)
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = name };
            _files.Files[$"{EventFilePaths.SpeakerLogoFolder}/{name}"] = [7, 7];

            var result = await Service().GetSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([7, 7], file.Content);
        }

        [Fact]
        public async Task GetSpeakerLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.Outcome = new ContentSaveResult { Result = 0 };

            var result = await Service().GetSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSpeakerLogoAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "gone.png" };

            var result = await Service().GetSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetSpeakerLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSpeakerLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddSpeakerAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 21 };
            var input = Typed();

            var result = await Service().AddSpeakerAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.Conflict, EventMessages.SpeakerExists)]
        [InlineData(ContentSaveStatus.UserInvalid, ErrorCodes.UnprocessableEntity, EventMessages.SpeakerUserNotValid)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SpeakersDisabled)]
        [InlineData(ContentSaveStatus.PhotoLimit, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddSpeakerAsync_Refused_MapsTheStatus(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().AddSpeakerAsync(3, Typed());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddSpeakerAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddSpeakerAsync(3, Typed());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddSpeakerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddSpeakerAsync(3, Typed());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSpeakerAsync_Updated_ReturnsSuccess()
        {
            var result = await Service().UpdateSpeakerAsync(3, 4, Typed());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.Conflict, EventMessages.SpeakerExists)]
        [InlineData(ContentSaveStatus.UserInvalid, ErrorCodes.UnprocessableEntity, EventMessages.SpeakerUserNotValid)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SpeakersDisabled)]
        [InlineData(ContentSaveStatus.PhotoLimit, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateSpeakerAsync_Refused_MapsTheStatus(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().UpdateSpeakerAsync(3, 4, Typed());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSpeakerAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateSpeakerAsync(3, 4, Typed());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateSpeakerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateSpeakerAsync(3, 4, Typed());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSpeakerAsync_Deleted_ReturnsSuccessAndRemovesNoFile()
        {
            var result = await Service().DeleteSpeakerAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SpeakersDisabled)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSpeakerAsync_Refused_MapsTheStatus(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().DeleteSpeakerAsync(3, 4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSpeakerAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSpeakerAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteSpeakerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSpeakerAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadSpeakerLogoAsync_NewLogo_SavesUnderAServerNameAndRemovesThePreviousFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.png" };
            _files.Files[$"{EventFilePaths.SpeakerLogoFolder}/old.png"] = [1];

            var result = await Service().UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = File("../../evil.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Matches(@"^[0-9a-f]{32}\.png$", _repository.FileNames.Single()!);
            Assert.Equal([$"{EventFilePaths.SpeakerLogoFolder}/old.png"], _files.Deleted);
            Assert.StartsWith(EventFilePaths.SpeakerLogoFolder + "/", Assert.Single(_files.Files.Keys), StringComparison.Ordinal);
        }

        [Fact]
        public async Task UploadSpeakerLogoAsync_FirstLogo_DeletesNothing()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1 };

            var result = await Service().UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = File("logo.jpg") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SpeakersDisabled)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadSpeakerLogoAsync_Refused_MapsTheStatusAndSavesNoFile(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadSpeakerLogoAsync_FileSaveFails_RestoresThePreviousLogo()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.png" };
            _files.SaveThrows = true;

            var result = await Service().UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(2, _repository.FileNames.Count);
            Assert.Equal("old.png", _repository.FileNames[1]);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadSpeakerLogoAsync_EmptyFile_ReturnsBadRequest()
        {
            var result = await Service().UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = new FormFile(new MemoryStream(), 0, 0, "file", "a.png") });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.EventLogoRequired, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadSpeakerLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadSpeakerLogoAsync_PreviousFileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UploadSpeakerLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSpeakerLogoAsync_LogoPresent_ClearsTheRowThenRemovesTheFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.jpg" };
            _files.Files[$"{EventFilePaths.SpeakerLogoFolder}/old.jpg"] = [1];

            var result = await Service().DeleteSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Null(_repository.FileNames.Single());
            Assert.Equal([$"{EventFilePaths.SpeakerLogoFolder}/old.jpg"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteSpeakerLogoAsync_NoLogo_SucceedsAndRemovesNothing()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1 };

            var result = await Service().DeleteSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SpeakersDisabled)]
        [InlineData(ContentSaveStatus.UserInvalid, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSpeakerLogoAsync_Refused_MapsTheStatusAndRemovesNothing(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status, FileName = "x.png" };

            var result = await Service().DeleteSpeakerLogoAsync(3, 4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteSpeakerLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteSpeakerLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSpeakerLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
