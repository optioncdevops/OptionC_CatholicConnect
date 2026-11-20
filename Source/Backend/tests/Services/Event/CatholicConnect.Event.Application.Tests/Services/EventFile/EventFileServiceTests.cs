namespace CatholicConnect.Event.Application.Tests.Services.EventFile
{
    /// <summary>
    /// Tests for <see cref="EventFileService"/>: serving, uploading and deleting images and logos with the exact status code and message of every outcome, the
    /// order row-first file-second, the cleanup of a failed save, the unauthenticated refusal and the exception path.
    /// </summary>
    public class EventFileServiceTests
    {
        private readonly FakeEventFileRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private EventFileService Service(UserContextData? user = null)
        {
            return new EventFileService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<EventFileService>.Instance);
        }

        private static FormFile File(string name)
        {
            return new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "files", name);
        }

        [Fact]
        public async Task GetEventImageAsync_FileExists_ReturnsTheFileWithItsContentType()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "a1.png" };
            _files.Files["Events/Images/a1.png"] = [9, 9];

            var result = await Service().GetEventImageAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(EventFilePaths.PngContentType, file.ContentType);
            Assert.Equal([9, 9], file.Content);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedImageId));
        }

        [Fact]
        public async Task GetEventImageAsync_GifExtension_ReturnsGifContentType()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "a1.gif" };
            _files.Files["Events/Images/a1.gif"] = [1];

            var result = await Service().GetEventImageAsync(3, 4);

            Assert.Equal(EventFilePaths.GifContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetEventImageAsync_JpegExtension_ReturnsJpegContentType()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "a1.jpg" };
            _files.Files["Events/Images/a1.jpg"] = [1];

            var result = await Service().GetEventImageAsync(3, 4);

            Assert.Equal(EventFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetEventImageAsync_NoRowOrOtherParish_ReturnsNotFound()
        {
            _repository.Outcome = new EventFileResult { Result = 0 };

            var result = await Service().GetEventImageAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventImageAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "gone.png" };

            var result = await Service().GetEventImageAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventImageAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventImageAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetEventImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventImageAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizerLogoAsync_FileExists_ReturnsTheFile()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "l.jpeg" };
            _files.Files["Events/Logos/l.jpeg"] = [5];

            var result = await Service().GetOrganizerLogoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetOrganizerLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.Outcome = new EventFileResult { Result = 0 };

            var result = await Service().GetOrganizerLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizerLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizerLogoAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetOrganizerLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizerLogoAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadEventImagesAsync_TwoFiles_SavesRowsFirstAndFilesUnderServerNames()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.AddRange([new EventFileResult { Result = 11 }, new EventFileResult { Result = 12 }]);

            var result = await Service().UploadEventImagesAsync(5, new EventImagesDTO { Files = [File("../../evil.PNG"), File("b.jpg")] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal([11, 12], Assert.IsType<List<int>>(result.ResultData));
            Assert.Equal(2, _files.Files.Count);
            Assert.All(_repository.FileNames, name => Assert.Matches(@"^[0-9a-f]{32}\.(png|jpg)$", name!));
            Assert.DoesNotContain(_repository.FileNames, name => name!.Contains("evil", StringComparison.Ordinal));
            Assert.All(_files.Files.Keys, key => Assert.StartsWith(EventFilePaths.ImageFolder + "/", key, StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(EventSaveStatus.ImageLimit, ErrorCodes.UnprocessableEntity, EventMessages.EventImageLimit)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadEventImagesAsync_RowRefused_MapsTheStatusAndSavesNoFile(EventSaveStatus status, int code, string message)
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.Add(new EventFileResult { Result = (int)status });

            var result = await Service().UploadEventImagesAsync(5, new EventImagesDTO { Files = [File("a.png")] });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadEventImagesAsync_LimitHitOnTheSecondFile_StopsAndKeepsTheFirst()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.AddRange([new EventFileResult { Result = 11 }, new EventFileResult { Result = (int)EventSaveStatus.ImageLimit }]);

            var result = await Service().UploadEventImagesAsync(5, new EventImagesDTO { Files = [File("a.png"), File("b.png"), File("c.png")] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.EventImageLimit, result.StatusMessage);
            Assert.Single(_files.Files);
            Assert.Equal(2, _repository.FileNames.Count);
        }

        [Fact]
        public async Task UploadEventImagesAsync_FileSaveFails_RemovesTheRowAndReturnsInternalServerError()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.Add(new EventFileResult { Result = 11 });
            _files.SaveThrows = true;

            var result = await Service().UploadEventImagesAsync(5, new EventImagesDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([nameof(IEventFileRepository.AddImageAsync), nameof(IEventFileRepository.DeleteImageAsync)], _repository.CallNames);
            Assert.Equal(11, _repository.ReceivedImageId);
        }

        [Fact]
        public async Task UploadEventImagesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadEventImagesAsync(5, new EventImagesDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadEventImagesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UploadEventImagesAsync(5, new EventImagesDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_NewLogo_SavesTheFileAndRemovesThePreviousOne()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "old.png" };
            _files.Files["Events/Logos/old.png"] = [1];

            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(["Events/Logos/old.png"], _files.Deleted);
            Assert.Single(_files.Files);
            Assert.Matches(@"^[0-9a-f]{32}\.png$", _repository.FileNames.Single());
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_FirstLogo_DeletesNothing()
        {
            _repository.Outcome = new EventFileResult { Result = 1 };

            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.jpg") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadOrganizerLogoAsync_RowRefused_MapsTheStatusAndSavesNoFile(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = new EventFileResult { Result = (int)status };

            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.EventLogoRequired, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_FileSaveFails_RestoresThePreviousLogo()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "old.png" };
            _files.SaveThrows = true;

            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal([nameof(IEventFileRepository.SetLogoAsync), nameof(IEventFileRepository.SetLogoAsync)], _repository.CallNames);
            Assert.Equal("old.png", _repository.FileNames[^1]);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_PreviousFileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task UploadOrganizerLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UploadOrganizerLogoAsync(5, new EventLogoDTO { File = File("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteEventImageAsync_Done_DeletesTheRowThenTheFile()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "a1.png" };
            _files.Files["Events/Images/a1.png"] = [1];

            var result = await Service().DeleteEventImageAsync(5, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(["Events/Images/a1.png"], _files.Deleted);
            Assert.Empty(_files.Files);
            Assert.Equal((5, 7), (_repository.ReceivedEventId, _repository.ReceivedImageId));
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteEventImageAsync_Refused_MapsTheStatusAndKeepsTheFile(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = new EventFileResult { Result = (int)status, FileName = "a1.png" };

            var result = await Service().DeleteEventImageAsync(5, 7);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteEventImageAsync_FileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new EventFileResult { Result = 1, FileName = "a1.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteEventImageAsync(5, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteEventImageAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteEventImageAsync(5, 7);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteEventImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteEventImageAsync(5, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
