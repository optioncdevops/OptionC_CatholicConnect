namespace CatholicConnect.Diocese.Application.Tests.Services.DioceseSetting
{
    /// <summary>
    /// Tests for <see cref="DioceseSettingService"/>: every outcome of the read, save, banner read, upload and delete operations with its exact status code and
    /// message, the files stored under server-chosen names and removed when a row is refused or deleted, the unauthenticated refusal and the exception path.
    /// </summary>
    public class DioceseSettingServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeDioceseSettingRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private DioceseSettingService Service(UserContextData? user = null)
        {
            return new DioceseSettingService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<DioceseSettingService>.Instance);
        }

        private static FormFile Image(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name);
        }

        [Fact]
        public async Task GetSettingAsync_Found_ReturnsSuccessWithTheSettings()
        {
            _repository.Detail = new DioceseSettingDetailResult { Setting = new DioceseSettingResult { DioceseId = 12, IsAutoCode = true }, Banners = [new BannerImageResult { Id = 1, OriginalFileName = "a.png", SortOrder = 1 }] };

            var result = await Service().GetSettingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Fact]
        public async Task GetSettingAsync_DioceseGone_ReturnsNotFound()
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
        [InlineData("logo.png", "image/png")]
        [InlineData("logo.jpg", "image/jpeg")]
        public async Task GetBrandingAsync_LogoAndBanners_ReturnsTheLogoBytesAndTheBannerList(string storedName, string contentType)
        {
            List<BannerImageResult> banners = [new BannerImageResult { Id = 3, OriginalFileName = "front.png", SortOrder = 1 }];
            _repository.Detail = new DioceseSettingDetailResult { Setting = new DioceseSettingResult { DioceseId = 12, HasLogo = true }, Banners = banners };
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = storedName, SignatureFileName = "sign.png" };
            _files.Files[$"{DioceseFilePaths.LogoFolder}/{storedName}"] = _png;

            var result = await Service().GetBrandingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var branding = Assert.IsType<DioceseBrandingResult>(result.ResultData);
            Assert.Equal(_png, branding.Logo);
            Assert.Equal(contentType, branding.LogoContentType);
            Assert.Same(banners, branding.Banners);
        }

        [Fact]
        public async Task GetBrandingAsync_NoLogo_ReturnsNoLogoWithoutReadingTheFileNames()
        {
            _repository.Detail = new DioceseSettingDetailResult { Setting = new DioceseSettingResult { DioceseId = 12, HasLogo = false } };
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = "stale.png" };

            var result = await Service().GetBrandingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var branding = Assert.IsType<DioceseBrandingResult>(result.ResultData);
            Assert.Null(branding.Logo);
            Assert.Null(branding.LogoContentType);
            Assert.Empty(branding.Banners);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task GetBrandingAsync_LogoFileMissing_ReturnsSuccessWithoutTheLogo()
        {
            _repository.Detail = new DioceseSettingDetailResult { Setting = new DioceseSettingResult { DioceseId = 12, HasLogo = true } };
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = "missing.png" };

            var result = await Service().GetBrandingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var branding = Assert.IsType<DioceseBrandingResult>(result.ResultData);
            Assert.Null(branding.Logo);
            Assert.Null(branding.LogoContentType);
        }

        [Fact]
        public async Task GetBrandingAsync_DioceseGone_ReturnsNotFound()
        {
            var result = await Service().GetBrandingAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetBrandingAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetBrandingAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBrandingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBrandingAsync();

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
            _files.Files[$"{DioceseFilePaths.BannerFolder}/{storedName}"] = _png;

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
            _repository.Outcome = new DioceseSettingSaveResult { Result = 41 };

            var result = await Service().AddBannerAsync(new DioceseBannerDTO { Image = Image("My Banner.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Equal("My Banner.PNG", _repository.ReceivedOriginalFileName);
            Assert.NotNull(_repository.ReceivedStoredFileName);
            Assert.EndsWith(".png", _repository.ReceivedStoredFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("My Banner", _repository.ReceivedStoredFileName, StringComparison.Ordinal);
            Assert.Single(_files.Files, pair => pair.Key == $"{DioceseFilePaths.BannerFolder}/{_repository.ReceivedStoredFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddBannerAsync_TooManyBanners_ReturnsConflictAndRemovesTheFile()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = (int)DioceseSettingSaveStatus.TooManyBanners };

            var result = await Service().AddBannerAsync(new DioceseBannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.BannerLimitReached, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddBannerAsync_DioceseGone_ReturnsNotFoundAndRemovesTheFile()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = (int)DioceseSettingSaveStatus.NotFound };

            var result = await Service().AddBannerAsync(new DioceseBannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddBannerAsync_NoImage_ReturnsBadRequestWithoutWriting()
        {
            var result = await Service().AddBannerAsync(new DioceseBannerDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddBannerAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddBannerAsync(new DioceseBannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddBannerAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheFile()
        {
            _repository.Throws = true;

            var result = await Service().AddBannerAsync(new DioceseBannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddBannerAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = (int)DioceseSettingSaveStatus.TooManyBanners };
            _files.DeleteThrows = true;

            var result = await Service().AddBannerAsync(new DioceseBannerDTO { Image = Image("banner.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task SaveSettingAsync_Saved_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new DioceseSettingDTO { IsAutoCode = true, VicariatePrefix = "VIC" };

            var result = await Service().SaveSettingAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedSetting);
        }

        [Fact]
        public async Task SaveSettingAsync_DioceseGone_ReturnsNotFound()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = (int)DioceseSettingSaveStatus.NotFound };

            var result = await Service().SaveSettingAsync(new DioceseSettingDTO());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task SaveSettingAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = (int)DioceseSettingSaveStatus.TooManyBanners };

            var result = await Service().SaveSettingAsync(new DioceseSettingDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveSettingAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).SaveSettingAsync(new DioceseSettingDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveSettingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveSettingAsync(new DioceseSettingDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteBannerAsync_Deleted_ReturnsSuccessAndRemovesTheFile()
        {
            _files.Files[$"{DioceseFilePaths.BannerFolder}/old.png"] = _png;

            var result = await Service().DeleteBannerAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedBannerId);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{DioceseFilePaths.BannerFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteBannerAsync_NotFound_ReturnsNotFoundAndRemovesNothing()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.NotFound };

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

        [Theory]
        [InlineData("logo.png", "image/png")]
        [InlineData("logo.jpg", "image/jpeg")]
        public async Task GetLogoAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = storedName };
            _files.Files[$"{DioceseFilePaths.LogoFolder}/{storedName}"] = _png;

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.ImageFiles = new DioceseImageFilesResult { SignatureFileName = "sign.png" };

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetLogoAsync_NoSettingsRow_ReturnsNotFound()
        {
            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_RowWithoutAFile_ReturnsNotFound()
        {
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = "missing.png" };

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetLogoAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetLogoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSignatureAsync_FileStored_ReturnsTheSignatureNotTheLogo()
        {
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = "logo.png", SignatureFileName = "sign.jpeg" };
            _files.Files[$"{DioceseFilePaths.LogoFolder}/logo.png"] = [9];
            _files.Files[$"{DioceseFilePaths.SignatureFolder}/sign.jpeg"] = _png;

            var result = await Service().GetSignatureAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetSignatureAsync_NoSignature_ReturnsNotFound()
        {
            _repository.ImageFiles = new DioceseImageFilesResult { LogoFileName = "logo.png" };

            var result = await Service().GetSignatureAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSignatureAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetSignatureAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSignatureAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveLogoAsync_FirstLogo_StoresTheFileAndReturnsUpdatedSuccessfully()
        {
            var result = await Service().SaveLogoAsync(new DioceseLogoDTO { Image = Image("My Logo.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.NotNull(_repository.ReceivedLogoFileName);
            Assert.EndsWith(".png", _repository.ReceivedLogoFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("My Logo", _repository.ReceivedLogoFileName, StringComparison.Ordinal);
            Assert.Single(_files.Files, pair => pair.Key == $"{DioceseFilePaths.LogoFolder}/{_repository.ReceivedLogoFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task SaveLogoAsync_ReplacesALogo_RemovesThePreviousFile()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = 1, StoredFileName = "previous.png" };
            _files.Files[$"{DioceseFilePaths.LogoFolder}/previous.png"] = _png;

            var result = await Service().SaveLogoAsync(new DioceseLogoDTO { Image = Image("logo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([$"{DioceseFilePaths.LogoFolder}/previous.png"], _files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task SaveLogoAsync_DioceseGone_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.NotFound };

            var result = await Service().SaveLogoAsync(new DioceseLogoDTO { Image = Image("logo.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task SaveLogoAsync_UnexpectedStatus_ReturnsSaveFailedAndRemovesTheNewFile()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.TooManyBanners };

            var result = await Service().SaveLogoAsync(new DioceseLogoDTO { Image = Image("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveLogoAsync_NoImage_ReturnsBadRequestWithoutWriting()
        {
            var result = await Service().SaveLogoAsync(new DioceseLogoDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveLogoAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).SaveLogoAsync(new DioceseLogoDTO { Image = Image("logo.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveLogoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().SaveLogoAsync(new DioceseLogoDTO { Image = Image("logo.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveLogoAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = 1, StoredFileName = "previous.png" };
            _files.DeleteThrows = true;

            var result = await Service().SaveLogoAsync(new DioceseLogoDTO { Image = Image("logo.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task SaveSignatureAsync_FirstSignature_StoresTheFileInTheSignatureFolder()
        {
            var result = await Service().SaveSignatureAsync(new DioceseSignatureDTO { Image = Image("sign.jpg") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.NotNull(_repository.ReceivedSignatureFileName);
            Assert.Single(_files.Files, pair => pair.Key == $"{DioceseFilePaths.SignatureFolder}/{_repository.ReceivedSignatureFileName}");
        }

        [Fact]
        public async Task SaveSignatureAsync_ReplacesASignature_RemovesThePreviousFile()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = 1, StoredFileName = "oldsign.png" };
            _files.Files[$"{DioceseFilePaths.SignatureFolder}/oldsign.png"] = _png;

            var result = await Service().SaveSignatureAsync(new DioceseSignatureDTO { Image = Image("sign.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([$"{DioceseFilePaths.SignatureFolder}/oldsign.png"], _files.Deleted);
        }

        [Fact]
        public async Task SaveSignatureAsync_DioceseGone_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.NotFound };

            var result = await Service().SaveSignatureAsync(new DioceseSignatureDTO { Image = Image("sign.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveSignatureAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.ImageOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.TooManyBanners };

            var result = await Service().SaveSignatureAsync(new DioceseSignatureDTO { Image = Image("sign.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveSignatureAsync_NoImage_ReturnsBadRequest()
        {
            var result = await Service().SaveSignatureAsync(new DioceseSignatureDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task SaveSignatureAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SaveSignatureAsync(new DioceseSignatureDTO { Image = Image("sign.png") });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveSignatureAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().SaveSignatureAsync(new DioceseSignatureDTO { Image = Image("sign.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task GetTimeZoneAsync_Configured_ReturnsTheZone()
        {
            _repository.Zone = new DioceseTimeZoneResult { TimeZoneId = "America/Chicago" };

            var result = await Service().GetTimeZoneAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("America/Chicago", ((DioceseTimeZoneResult)result.ResultData!).TimeZoneId);
        }

        [Fact]
        public async Task GetTimeZoneAsync_NotConfigured_ReturnsSuccessWithNullZone()
        {
            var result = await Service().GetTimeZoneAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(((DioceseTimeZoneResult)result.ResultData!).TimeZoneId);
        }

        [Fact]
        public async Task GetTimeZoneAsync_DioceseGone_ReturnsNotFound()
        {
            _repository.Zone = null;

            var result = await Service().GetTimeZoneAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTimeZoneAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetTimeZoneAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTimeZoneAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTimeZoneAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveTimeZoneAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().SaveTimeZoneAsync(new DioceseTimeZoneDTO { TimeZoneId = "America/Denver" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("America/Denver", _repository.ReceivedZone!.TimeZoneId);
        }

        [Fact]
        public async Task SaveTimeZoneAsync_DioceseGone_ReturnsNotFound()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = 0 };

            var result = await Service().SaveTimeZoneAsync(new DioceseTimeZoneDTO { TimeZoneId = "America/Denver" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task SaveTimeZoneAsync_ProcedureRefusesTheZone_ReturnsSaveFailed()
        {
            _repository.Outcome = new DioceseSettingSaveResult { Result = 2 };

            var result = await Service().SaveTimeZoneAsync(new DioceseTimeZoneDTO { TimeZoneId = "America/Denver" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveTimeZoneAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SaveTimeZoneAsync(new DioceseTimeZoneDTO { TimeZoneId = "America/Denver" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Null(_repository.ReceivedZone);
        }

        [Fact]
        public async Task SaveTimeZoneAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveTimeZoneAsync(new DioceseTimeZoneDTO { TimeZoneId = "America/Denver" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteLogoAsync_Removed_ReturnsSuccessAndDeletesTheFile()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.Done, StoredFileName = "logo.png" };
            _files.Files[$"{DioceseFilePaths.LogoFolder}/logo.png"] = _png;

            var result = await Service().DeleteLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(1, _repository.DeleteLogoCalls);
            Assert.Equal([$"{DioceseFilePaths.LogoFolder}/logo.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteLogoAsync_NoLogo_ReturnsNotFoundAndDeletesNoFile()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.Done, StoredFileName = null };

            var result = await Service().DeleteLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteLogoAsync_DioceseNotFound_ReturnsNotFound()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.NotFound };

            var result = await Service().DeleteLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteLogoAsync_UnexpectedOutcome_ReturnsInternalServerErrorWithDeleteFailed()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = 99, StoredFileName = "logo.png" };

            var result = await Service().DeleteLogoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteLogoAsync_FileCannotBeRemoved_StillAnswersSuccess()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.Done, StoredFileName = "logo.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteLogoAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteLogoAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteLogoAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSignatureAsync_Removed_ReturnsSuccessAndDeletesTheFile()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.Done, StoredFileName = "sign.png" };
            _files.Files[$"{DioceseFilePaths.SignatureFolder}/sign.png"] = _png;

            var result = await Service().DeleteSignatureAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(1, _repository.DeleteSignatureCalls);
            Assert.Equal([$"{DioceseFilePaths.SignatureFolder}/sign.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteSignatureAsync_NoSignature_ReturnsNotFoundAndDeletesNoFile()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.Done, StoredFileName = null };

            var result = await Service().DeleteSignatureAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteSignatureAsync_DioceseNotFound_ReturnsNotFound()
        {
            _repository.DeleteOutcome = new DioceseFileOutcomeResult { Result = (int)DioceseSettingSaveStatus.NotFound };

            var result = await Service().DeleteSignatureAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSignatureAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSignatureAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteSignatureAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSignatureAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
