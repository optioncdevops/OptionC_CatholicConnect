namespace CatholicConnect.Diocese.Application.Tests.Services.Parish
{
    /// <summary>
    /// Tests for the parish logo of <see cref="ParishService"/> (the Add/Edit Parish form): every outcome of the read, the upload and the removal with its exact
    /// status code and message, the file life cycle in Parishes/Logos (stored before the save, the previous file removed after a replacement or removal, the new
    /// file removed when the parish is not found or the save fails), the unauthenticated and invalid-parish refusals and the exception path.
    /// </summary>
    public class ParishServiceLogoTests
    {
        /// <summary>A small PNG body.</summary>
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        /// <summary>The repository fake.</summary>
        private readonly FakeParishRepository _repository = new();

        /// <summary>The legacy sync queue fake.</summary>
        private readonly FakeLegacySyncQueueService _sync = new();

        /// <summary>The file handler fake.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>Creates the service under test.</summary>
        /// <param name="user">The signed-in user, or null for the default one.</param>
        /// <returns>The service.</returns>
        private ParishService Service(UserContextData? user = null)
        {
            return new ParishService(_repository, _files, user ?? TestUsers.SignedIn(), _sync, NullLogger<ParishService>.Instance);
        }

        /// <summary>A logo upload of parish 5.</summary>
        /// <param name="name">The client file name.</param>
        /// <returns>The input.</returns>
        private static ParishLogoDTO Logo(string name = "logo.PNG")
        {
            return new ParishLogoDTO { Id = 5, Image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name) };
        }

        /// <summary>The relative path of a stored logo file.</summary>
        /// <param name="name">The stored name.</param>
        /// <returns>The path under Parishes/Logos.</returns>
        private static string Stored(string name)
        {
            return $"{DioceseFilePaths.ParishLogoFolder}/{name}";
        }

        [Fact]
        public async Task GetParishLogoAsync_StoredPng_ReturnsThePngFile()
        {
            _repository.LogoFile = new ParishLogoFileResult { LogoFileName = "l.png" };
            _files.Files[Stored("l.png")] = _png;

            var result = await Service().GetParishLogoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DioceseFilePaths.PngContentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(5, _repository.ReceivedLogoParishId);
        }

        [Fact]
        public async Task GetParishLogoAsync_StoredJpeg_ReturnsTheJpegContentType()
        {
            _repository.LogoFile = new ParishLogoFileResult { LogoFileName = "l.jpg" };
            _files.Files[Stored("l.jpg")] = _png;

            var result = await Service().GetParishLogoAsync(5);

            Assert.Equal(DioceseFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetParishLogoAsync_ParishNotFound_ReturnsNotFound()
        {
            var result = await Service().GetParishLogoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.LogoFile = new ParishLogoFileResult();

            var result = await Service().GetParishLogoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishLogoAsync_FileMissing_ReturnsNotFound()
        {
            _repository.LogoFile = new ParishLogoFileResult { LogoFileName = "gone.png" };

            var result = await Service().GetParishLogoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public async Task GetParishLogoAsync_InvalidParish_ReturnsBadRequestWithoutReadingData(int id)
        {
            var result = await Service().GetParishLogoAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ParishIdRequired, result.StatusMessage);
            Assert.Equal(0, _repository.LogoCalls);
        }

        [Fact]
        public async Task GetParishLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishLogoAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.LogoCalls);
        }

        [Fact]
        public async Task GetParishLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishLogoAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveParishLogoAsync_Done_StoresTheFileAndRemovesThePreviousOne()
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.LogoOutcome = new ParishLogoOutcomeResult { Result = (int)ParishSaveStatus.Done, PreviousFileName = "old.png" };

            var result = await Service().SaveParishLogoAsync(Logo());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ParishLogoUploaded, result.StatusMessage);
            string stored = Assert.IsType<string>(_repository.ReceivedLogoFileName);
            Assert.EndsWith(".png", stored, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey(Stored(stored)));
            Assert.Equal([Stored("old.png")], _files.Deleted);
            Assert.Equal(5, _repository.ReceivedLogoParishId);
        }

        [Fact]
        public async Task SaveParishLogoAsync_ParishNotFound_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.LogoOutcome = new ParishLogoOutcomeResult { Result = (int)ParishSaveStatus.NotFound };

            var result = await Service().SaveParishLogoAsync(Logo());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task SaveParishLogoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().SaveParishLogoAsync(Logo());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task SaveParishLogoAsync_SaveThrows_ReturnsInternalServerErrorWithoutCallingTheRepository()
        {
            _files.SaveThrows = true;

            var result = await Service().SaveParishLogoAsync(Logo());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository.LogoCalls);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task SaveParishLogoAsync_CleanupThrows_KeepsTheAnswer()
        {
            _files.DeleteThrows = true;
            _repository.LogoOutcome = new ParishLogoOutcomeResult { Result = (int)ParishSaveStatus.Done, PreviousFileName = "old.png" };

            var result = await Service().SaveParishLogoAsync(Logo());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ParishLogoUploaded, result.StatusMessage);
        }

        [Fact]
        public async Task SaveParishLogoAsync_NoImage_ReturnsBadRequestWithImageRequired()
        {
            var result = await Service().SaveParishLogoAsync(new ParishLogoDTO { Id = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
            Assert.Equal(0, _repository.LogoCalls);
        }

        [Fact]
        public async Task SaveParishLogoAsync_NoUser_ReturnsUnAuthorizedWithoutStoringAFile()
        {
            var result = await Service(TestUsers.Anonymous()).SaveParishLogoAsync(Logo());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.LogoCalls);
        }

        [Fact]
        public async Task SaveParishLogoAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveParishLogoAsync(null!));
        }

        [Fact]
        public async Task DeleteParishLogoAsync_Done_ReturnsRemovedAndRemovesTheFile()
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.LogoOutcome = new ParishLogoOutcomeResult { Result = (int)ParishSaveStatus.Done, PreviousFileName = "old.png" };

            var result = await Service().DeleteParishLogoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ParishLogoRemoved, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored("old.png")], _files.Deleted);
            Assert.Equal(5, _repository.ReceivedLogoParishId);
        }

        [Fact]
        public async Task DeleteParishLogoAsync_NoLogo_ReturnsNotFoundWithoutRemovingAFile()
        {
            var result = await Service().DeleteParishLogoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteParishLogoAsync_ParishNotFound_ReturnsNotFound()
        {
            _repository.LogoOutcome = new ParishLogoOutcomeResult { Result = (int)ParishSaveStatus.NotFound, PreviousFileName = "old.png" };

            var result = await Service().DeleteParishLogoAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteParishLogoAsync_CleanupThrows_KeepsTheAnswer()
        {
            _files.DeleteThrows = true;
            _repository.LogoOutcome = new ParishLogoOutcomeResult { Result = (int)ParishSaveStatus.Done, PreviousFileName = "old.png" };

            var result = await Service().DeleteParishLogoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ParishLogoRemoved, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public async Task DeleteParishLogoAsync_InvalidParish_ReturnsBadRequest(int id)
        {
            var result = await Service().DeleteParishLogoAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ParishIdRequired, result.StatusMessage);
            Assert.Equal(0, _repository.LogoCalls);
        }

        [Fact]
        public async Task DeleteParishLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteParishLogoAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.LogoCalls);
        }

        [Fact]
        public async Task DeleteParishLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteParishLogoAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }
    }
}
