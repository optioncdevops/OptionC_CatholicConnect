namespace CatholicConnect.Event.Application.Tests.Services.Sponsor
{
    /// <summary>
    /// Tests for <see cref="SponsorService"/>: every outcome of every method to its exact status code and message, the event header page and its not-found answer,
    /// the logo files (row first, file second, server names, the previous file removed, the restore after a failed save), the unauthenticated refusal and the
    /// exception path.
    /// </summary>
    public class SponsorServiceTests
    {
        private readonly FakeSponsorRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private SponsorService Service(UserContextData? user = null)
        {
            return new SponsorService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<SponsorService>.Instance);
        }

        private static FormFile File(string name)
        {
            return new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "file", name);
        }

        private static SponsorDTO Typed()
        {
            return new SponsorDTO { Name = "Acme", SponsorshipType = 1, DonationType = 1, Amount = 100m };
        }

        [Fact]
        public async Task GetSponsorListAsync_EventOfTheParish_ReturnsThePageWithItsHeader()
        {
            _repository.Page = new EventContentPage<SponsorResult> { EventName = "Retreat", IsModuleEnabled = true, Items = [new SponsorResult { Id = 4 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetSponsorListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSponsorListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetSponsorListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSponsorListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSponsorListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSponsorListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSponsorListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSponsorByIdAsync_Found_ReturnsTheSponsor()
        {
            _repository.Row = new SponsorResult { Id = 4, Name = "Acme" };

            var result = await Service().GetSponsorByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetSponsorshipTypesAsync_Success_ReturnsTheList()
        {
            _repository.Types = [new EventLookupResult { Id = 7, Name = "Title Sponsor" }];

            var result = await Service().GetSponsorshipTypesAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Types, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetSponsorshipTypesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSponsorshipTypesAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetSponsorshipTypesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSponsorshipTypesAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetSponsorByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetSponsorByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSponsorByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSponsorByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSponsorByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSponsorByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData("l.png", EventFilePaths.PngContentType)]
        [InlineData("l.jpg", EventFilePaths.JpegContentType)]
        [InlineData("l.gif", EventFilePaths.GifContentType)]
        public async Task GetSponsorLogoAsync_FileExists_ReturnsTheFileWithItsContentType(string name, string contentType)
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = name };
            _files.Files[$"{EventFilePaths.SponsorLogoFolder}/{name}"] = [7, 7];

            var result = await Service().GetSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([7, 7], file.Content);
        }

        [Fact]
        public async Task GetSponsorLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.Outcome = new ContentSaveResult { Result = 0 };

            var result = await Service().GetSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSponsorLogoAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "gone.png" };

            var result = await Service().GetSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetSponsorLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetSponsorLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddSponsorAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 21 };
            var input = Typed();

            var result = await Service().AddSponsorAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ContentSaveStatus.UserInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SponsorsDisabled)]
        [InlineData(ContentSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, EventMessages.SponsorshipTypeInvalid)]
        [InlineData(ContentSaveStatus.PhotoLimit, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddSponsorAsync_Refused_MapsTheStatus(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().AddSponsorAsync(3, Typed());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddSponsorAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddSponsorAsync(3, Typed());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddSponsorAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddSponsorAsync(3, Typed());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSponsorAsync_Updated_ReturnsSuccess()
        {
            var result = await Service().UpdateSponsorAsync(3, 4, Typed());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ContentSaveStatus.UserInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SponsorsDisabled)]
        [InlineData(ContentSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, EventMessages.SponsorshipTypeInvalid)]
        [InlineData(ContentSaveStatus.PhotoLimit, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateSponsorAsync_Refused_MapsTheStatus(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().UpdateSponsorAsync(3, 4, Typed());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSponsorAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateSponsorAsync(3, 4, Typed());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateSponsorAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateSponsorAsync(3, 4, Typed());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSponsorAsync_Deleted_ReturnsSuccessAndRemovesNoFile()
        {
            var result = await Service().DeleteSponsorAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SponsorsDisabled)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSponsorAsync_Refused_MapsTheStatus(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().DeleteSponsorAsync(3, 4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSponsorAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSponsorAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteSponsorAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSponsorAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadSponsorLogoAsync_NewLogo_SavesUnderAServerNameAndRemovesThePreviousFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.png" };
            _files.Files[$"{EventFilePaths.SponsorLogoFolder}/old.png"] = [1];

            var result = await Service().UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = File("../../evil.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Matches(@"^[0-9a-f]{32}\.png$", _repository.FileNames.Single()!);
            Assert.Equal([$"{EventFilePaths.SponsorLogoFolder}/old.png"], _files.Deleted);
            Assert.StartsWith(EventFilePaths.SponsorLogoFolder + "/", Assert.Single(_files.Files.Keys), StringComparison.Ordinal);
        }

        [Fact]
        public async Task UploadSponsorLogoAsync_FirstLogo_DeletesNothing()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1 };

            var result = await Service().UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = File("logo.jpg") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SponsorsDisabled)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadSponsorLogoAsync_Refused_MapsTheStatusAndSavesNoFile(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadSponsorLogoAsync_FileSaveFails_RestoresThePreviousLogo()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.png" };
            _files.SaveThrows = true;

            var result = await Service().UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(2, _repository.FileNames.Count);
            Assert.Equal("old.png", _repository.FileNames[1]);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadSponsorLogoAsync_EmptyFile_ReturnsBadRequest()
        {
            var result = await Service().UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = new FormFile(new MemoryStream(), 0, 0, "file", "a.png") });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.EventLogoRequired, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadSponsorLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadSponsorLogoAsync_PreviousFileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UploadSponsorLogoAsync(3, 4, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSponsorLogoAsync_LogoPresent_ClearsTheRowThenRemovesTheFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "old.jpg" };
            _files.Files[$"{EventFilePaths.SponsorLogoFolder}/old.jpg"] = [1];

            var result = await Service().DeleteSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Null(_repository.FileNames.Single());
            Assert.Equal([$"{EventFilePaths.SponsorLogoFolder}/old.jpg"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteSponsorLogoAsync_NoLogo_SucceedsAndRemovesNothing()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1 };

            var result = await Service().DeleteSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.SponsorsDisabled)]
        [InlineData(ContentSaveStatus.UserInvalid, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteSponsorLogoAsync_Refused_MapsTheStatusAndRemovesNothing(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status, FileName = "x.png" };

            var result = await Service().DeleteSponsorLogoAsync(3, 4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteSponsorLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteSponsorLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSponsorLogoAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
