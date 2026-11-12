namespace CatholicConnect.Parish.Application.Tests.Services.ParishSetting
{
    /// <summary>
    /// Tests for <see cref="ParishSettingService"/>: every outcome of the read, save, banner read, upload and delete operations with its exact status code and
    /// message, the files stored under server-chosen names and removed when a row is refused or deleted, the unauthenticated refusal and the exception path.
    /// </summary>
    public class ParishSettingServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeParishSettingRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private ParishSettingService Service(UserContextData? user = null)
        {
            return new ParishSettingService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<ParishSettingService>.Instance);
        }

        private static FormFile Image(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name);
        }

        [Fact]
        public async Task GetSettingAsync_Found_ReturnsSuccessWithTheSettings()
        {
            _repository.Detail = new ParishSettingDetailResult { Setting = new ParishSettingResult { ParishId = 12, IsAutomaticCode = true }, Banners = [new BannerImageResult { Id = 1, OriginalFileName = "a.png", SortOrder = 1 }] };

            var result = await Service().GetSettingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Fact]
        public async Task GetSettingAsync_ParishGone_ReturnsNotFound()
        {
            var result = await Service().GetSettingAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetSettingAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetSettingAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSettingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSettingAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData("stored.png", "image/png")]
        [InlineData("stored.jpg", "image/jpeg")]
        [InlineData("stored.jpeg", "image/jpeg")]
        public async Task GetBannerAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.BannerFile = new BannerFileResult { StoredFileName = storedName, OriginalFileName = "banner.png" };
            _files.Files[$"{ParishFilePaths.BannerFolder}/{storedName}"] = _png;

            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(4, _repository.ReceivedBannerId);
        }

        [Fact]
        public async Task GetBannerAsync_NoSuchBanner_ReturnsNotFound()
        {
            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetBannerAsync_RowWithoutAFile_ReturnsNotFound()
        {
            _repository.BannerFile = new BannerFileResult { StoredFileName = "missing.png", OriginalFileName = "banner.png" };

            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetBannerAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetBannerAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBannerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddBannerAsync_NewBanner_StoresTheFileUnderAServerNameAndReturnsCreated()
        {
            _repository.Outcome = new ParishSettingSaveResult { Result = 41 };

            var result = await Service().AddBannerAsync(new BannerDTO { Image = Image("My Banner.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Equal("My Banner.PNG", _repository.ReceivedOriginalFileName);
            Assert.NotNull(_repository.ReceivedStoredFileName);
            Assert.EndsWith(".png", _repository.ReceivedStoredFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("My Banner", _repository.ReceivedStoredFileName, StringComparison.Ordinal);
            Assert.Single(_files.Files, pair => pair.Key == $"{ParishFilePaths.BannerFolder}/{_repository.ReceivedStoredFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddBannerAsync_TooManyBanners_ReturnsConflictAndRemovesTheFile()
        {
            _repository.Outcome = new ParishSettingSaveResult { Result = (int)ParishSettingSaveStatus.TooManyBanners };

            var result = await Service().AddBannerAsync(new BannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.BannerLimitReached, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddBannerAsync_ParishGone_ReturnsNotFoundAndRemovesTheFile()
        {
            _repository.Outcome = new ParishSettingSaveResult { Result = (int)ParishSettingSaveStatus.NotFound };

            var result = await Service().AddBannerAsync(new BannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddBannerAsync_NoImage_ReturnsBadRequestWithoutWriting()
        {
            var result = await Service().AddBannerAsync(new BannerDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.BannerRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddBannerAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddBannerAsync(new BannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddBannerAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheFile()
        {
            _repository.Throws = true;

            var result = await Service().AddBannerAsync(new BannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddBannerAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new ParishSettingSaveResult { Result = (int)ParishSettingSaveStatus.TooManyBanners };
            _files.DeleteThrows = true;

            var result = await Service().AddBannerAsync(new BannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task SaveSettingAsync_Saved_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new ParishSettingDTO { IsAutomaticCode = true, FamilyCodePrefix = "SM/FC/" };

            var result = await Service().SaveSettingAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedSetting);
        }

        [Fact]
        public async Task SaveSettingAsync_ParishGone_ReturnsNotFound()
        {
            _repository.Outcome = new ParishSettingSaveResult { Result = (int)ParishSettingSaveStatus.NotFound };

            var result = await Service().SaveSettingAsync(new ParishSettingDTO());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task SaveSettingAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = new ParishSettingSaveResult { Result = (int)ParishSettingSaveStatus.TooManyBanners };

            var result = await Service().SaveSettingAsync(new ParishSettingDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveSettingAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).SaveSettingAsync(new ParishSettingDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSettingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveSettingAsync(new ParishSettingDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteBannerAsync_Deleted_ReturnsSuccessAndRemovesTheFile()
        {
            _files.Files[$"{ParishFilePaths.BannerFolder}/old.png"] = _png;

            var result = await Service().DeleteBannerAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedBannerId);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{ParishFilePaths.BannerFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteBannerAsync_NotFound_ReturnsNotFoundAndRemovesNothing()
        {
            _repository.DeleteOutcome = new BannerDeleteResult { Result = (int)ParishSettingSaveStatus.NotFound };

            var result = await Service().DeleteBannerAsync(9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteBannerAsync_FileCannotBeRemoved_StillAnswersSuccess()
        {
            _files.DeleteThrows = true;

            var result = await Service().DeleteBannerAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteBannerAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteBannerAsync(9);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteBannerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteBannerAsync(9);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
