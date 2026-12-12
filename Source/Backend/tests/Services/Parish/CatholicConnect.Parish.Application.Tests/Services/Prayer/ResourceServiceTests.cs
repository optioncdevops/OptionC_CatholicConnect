namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="ResourceService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, otherwise the resources with the standard message; the file of a
    /// resource is served inline by its stored extension, and a missing row or file answers 404.
    /// </summary>
    public class ResourceServiceTests
    {
        private readonly FakePrayerDayRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<ResourceService> _logger = new();

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResources_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await new ResourceService(_repository, _files, TestUsers.Anonymous(), _logger).GetResourcesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A repository failure answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResources_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await new ResourceService(_repository, _files, TestUsers.SignedIn(), _logger).GetResourcesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A signed-in caller gets the resources with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResources_ReturnsTheResources()
        {
            var result = await new ResourceService(_repository, _files, TestUsers.SignedIn(), _logger).GetResourcesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<ResourcesResult>(result.ResultData).ParishResources);
        }

        /// <summary>The file types served by the stored extension.</summary>
        public static TheoryData<string, string> ContentTypes { get; } = new() { { "a.pdf", "application/pdf" }, { "b.png", "image/png" }, { "c.jpg", "image/jpeg" } };

        /// <summary>A stored file is returned inline (no download name) with the content type of its stored extension.</summary>
        /// <param name="storedName">The stored name.</param>
        /// <param name="contentType">The content type expected.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContentTypes))]
        public async Task GetResourceFile_StoredFile_ReturnsItInline(string storedName, string contentType)
        {
            _repository.ResourceFile = new ResourceFileResult { OriginalFileName = "Bulletin.pdf", StoredFileName = storedName };
            _files.Files[$"{ParishFilePaths.ResourceFolder}/{storedName}"] = [1, 2, 3];

            var result = await new ResourceService(_repository, _files, TestUsers.SignedIn(), _logger).GetResourceFileAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([1, 2, 3], file.Content);
            Assert.True(string.IsNullOrEmpty(file.FileName));
        }

        /// <summary>A resource that is not the parish's or has no file answers 404; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResourceFile_NoRow_Answers404()
        {
            var service = new ResourceService(_repository, _files, TestUsers.SignedIn(), _logger);
            var none = await service.GetResourceFileAsync(5);
            _repository.Calls.Clear();
            var invalid = await service.GetResourceFileAsync(0);

            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceFileNotFound, none.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, invalid.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing from the folder answers 404 and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResourceFile_MissingFile_Answers404AndWarns()
        {
            _repository.ResourceFile = new ResourceFileResult { OriginalFileName = "Bulletin.pdf", StoredFileName = "gone.pdf" };

            var result = await new ResourceService(_repository, _files, TestUsers.SignedIn(), _logger).GetResourceFileAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceFileNotFound, result.StatusMessage);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        /// <summary>Without a user the file is refused and no data is touched; a repository failure answers 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResourceFile_WithoutAUserOrOnFailure_IsRefused()
        {
            var anonymous = await new ResourceService(_repository, _files, TestUsers.Anonymous(), _logger).GetResourceFileAsync(5);
            Assert.Empty(_repository.Calls);
            _repository.Throws = true;
            var failed = await new ResourceService(_repository, _files, TestUsers.SignedIn(), _logger).GetResourceFileAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, anonymous.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
            Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);
        }
    }
}
