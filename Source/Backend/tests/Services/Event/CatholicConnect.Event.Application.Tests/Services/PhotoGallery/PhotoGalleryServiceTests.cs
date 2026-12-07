namespace CatholicConnect.Event.Application.Tests.Services.PhotoGallery
{
    /// <summary>
    /// Tests for <see cref="PhotoGalleryService"/>: the list and its not-found answer, serving a photo, the upload (row first, file second, server names, the stop
    /// on a refusal, the removal of the row when the file save fails), the delete (row, then file), every status code and message, the unauthenticated refusal and
    /// the exception path.
    /// </summary>
    public class PhotoGalleryServiceTests
    {
        private readonly FakePhotoGalleryRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private PhotoGalleryService Service(UserContextData? user = null)
        {
            return new PhotoGalleryService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<PhotoGalleryService>.Instance);
        }

        private static FormFile File(string name)
        {
            return new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "files", name);
        }

        [Fact]
        public async Task GetPhotoListAsync_EventOfTheParish_ReturnsThePage()
        {
            _repository.Page = new EventContentPage<EventPhotoResult> { EventName = "Retreat", Items = [new EventPhotoResult { Id = 5 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetPhotoListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetPhotoListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetPhotoListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetPhotoListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData("p.png", EventFilePaths.PngContentType)]
        [InlineData("p.jpeg", EventFilePaths.JpegContentType)]
        [InlineData("p.gif", EventFilePaths.GifContentType)]
        public async Task GetPhotoAsync_FileExists_ReturnsTheFileWithItsContentType(string name, string contentType)
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = name };
            _files.Files[$"{EventFilePaths.GalleryFolder}/{name}"] = [4, 2];

            var result = await Service().GetPhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([4, 2], file.Content);
            Assert.Equal((3, 5), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetPhotoAsync_NoRowOrOtherParish_ReturnsNotFound()
        {
            _repository.Outcome = new ContentSaveResult { Result = 0 };

            var result = await Service().GetPhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "gone.png" };

            var result = await Service().GetPhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadPhotosAsync_TwoFiles_SavesRowsFirstAndFilesUnderServerNames()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.AddRange([new ContentSaveResult { Result = 31 }, new ContentSaveResult { Result = 32 }]);

            var result = await Service().UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("../../evil.PNG"), File("b.jpg")] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal([31, 32], Assert.IsType<List<int>>(result.ResultData));
            Assert.Equal(2, _files.Files.Count);
            Assert.All(_repository.FileNames, name => Assert.Matches(@"^[0-9a-f]{32}\.(png|jpg)$", name));
            Assert.All(_files.Files.Keys, key => Assert.StartsWith(EventFilePaths.GalleryFolder + "/", key, StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.PhotoGalleryDisabled)]
        [InlineData(ContentSaveStatus.PhotoLimit, ErrorCodes.UnprocessableEntity, EventMessages.PhotoLimit)]
        [InlineData(ContentSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UploadPhotosAsync_RowRefused_MapsTheStatusAndSavesNoFile(ContentSaveStatus status, int code, string message)
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.Add(new ContentSaveResult { Result = (int)status });

            var result = await Service().UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("a.png")] });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadPhotosAsync_LimitHitOnTheSecondFile_StopsAndKeepsTheFirst()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.AddRange([new ContentSaveResult { Result = 31 }, new ContentSaveResult { Result = (int)ContentSaveStatus.PhotoLimit }]);

            var result = await Service().UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("a.png"), File("b.png"), File("c.png")] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.PhotoLimit, result.StatusMessage);
            Assert.Equal([31], Assert.IsType<List<int>>(result.ResultData));
            Assert.Single(_files.Files);
            Assert.Equal(2, _repository.FileNames.Count);
        }

        [Fact]
        public async Task UploadPhotosAsync_FileSaveFails_RemovesTheRowAndNamesTheCause()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.Add(new ContentSaveResult { Result = 31 });
            _files.SaveThrows = true;

            var result = await Service().UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(EventMessages.PhotoSaveFailed, result.StatusMessage);
            Assert.Equal([nameof(IPhotoGalleryRepository.AddPhotoAsync), nameof(IPhotoGalleryRepository.DeletePhotoAsync)], _repository.CallNames);
            Assert.Equal(31, _repository.ReceivedId);
        }

        [Fact]
        public async Task UploadPhotosAsync_StorageNotConfigured_RemovesTheRowAndSaysSo()
        {
            _repository.AddOutcomes.Clear();
            _repository.AddOutcomes.Add(new ContentSaveResult { Result = 31 });
            _files.SaveThrowsNotConfigured = true;

            var result = await Service().UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(EventMessages.PhotoStorageNotConfigured, result.StatusMessage);
            Assert.Equal([nameof(IPhotoGalleryRepository.AddPhotoAsync), nameof(IPhotoGalleryRepository.DeletePhotoAsync)], _repository.CallNames);
        }

        [Fact]
        public async Task UploadPhotosAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UploadPhotosAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UploadPhotosAsync(3, new EventPhotosDTO { Files = [File("a.png")] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_Deleted_RemovesTheRowThenTheFile()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "p.jpg" };
            _files.Files[$"{EventFilePaths.GalleryFolder}/p.jpg"] = [1];

            var result = await Service().DeletePhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{EventFilePaths.GalleryFolder}/p.jpg"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Theory]
        [InlineData(ContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ContentSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(ContentSaveStatus.ModuleDisabled, ErrorCodes.Conflict, EventMessages.PhotoGalleryDisabled)]
        [InlineData(ContentSaveStatus.PhotoLimit, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeletePhotoAsync_Refused_MapsTheStatusAndRemovesNoFile(ContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status, FileName = "p.jpg" };

            var result = await Service().DeletePhotoAsync(3, 5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeletePhotoAsync_FileCannotBeRemoved_StillSucceeds()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1, FileName = "p.jpg" };
            _files.DeleteThrows = true;

            var result = await Service().DeletePhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeletePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeletePhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeletePhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeletePhotoAsync(3, 5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
