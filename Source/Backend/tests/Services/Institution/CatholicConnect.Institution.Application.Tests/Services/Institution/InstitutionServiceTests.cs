namespace CatholicConnect.Institution.Application.Tests.Services.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionService"/> (Institution Profile, IN22): every outcome with its exact status code and message, the logo file handling (stored under a
    /// server name, the old one removed after a save, the new one removed after a refusal or failure, a non-image refused before storing) and the token guard.
    /// </summary>
    public class InstitutionServiceTests
    {
        private readonly FakeInstitutionRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private InstitutionService Service(UserContextData? user = null)
        {
            return new InstitutionService(_repository, _files, user ?? TestData.Token(14, 1), NullLogger<InstitutionService>.Instance);
        }

        [Fact]
        public async Task GetProfile_Found_AnswersTheProfile()
        {
            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        [Fact]
        public async Task GetProfile_OtherOrDeletedInstitution_AnswersNotFound()
        {
            _repository.Profile = null;

            var result = await Service().GetProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptions_AnswersTheLists()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<InstitutionOptionsResult>(result.ResultData);
        }

        [Theory]
        [InlineData(0, 14)]
        [InlineData(52, 0)]
        public async Task EveryMethod_NoAccountOrChoiceToken_AnswersUnAuthorizedWithoutReadingData(int userId, int institutionId)
        {
            var service = Service(new UserContextData { UserId = userId, InstitutionId = institutionId, PortalRole = 1 });

            var results = new[] { await service.GetProfileAsync(), await service.GetOptionsAsync(), await service.GetLogoAsync(), await service.UpdateProfileAsync(new InstitutionDTO()) };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetLogo_Stored_AnswersThePngImage()
        {
            _files.Files[Path.Combine(InstitutionFilePaths.LogoFolder, "logo.png")] = [1, 2, 3];

            var result = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([1, 2, 3], file.Content);
        }

        [Fact]
        public async Task GetLogo_NoLogoOrMissingFile_AnswersNotFound()
        {
            var missing = await Service().GetLogoAsync();
            _repository.LogoFileName = null;
            var none = await Service().GetLogoAsync();

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, none.StatusMessage);
        }

        [Fact]
        public async Task UpdateProfile_NewLogo_StoresItUnderAServerNameAndRemovesTheOldOne()
        {
            _repository.Saved = new InstitutionSaveResult { Result = 1, PreviousLogoFileName = "old.png" };

            var result = await Service().UpdateProfileAsync(new InstitutionDTO { Logo = UploadFiles.File("../../my logo.PNG", UploadFiles.Png) });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            string stored = Assert.Single(_repository.SavedLogos)!;
            Assert.Matches("^[0-9a-f]{32}\\.png$", stored);
            Assert.Equal([Path.Combine(InstitutionFilePaths.LogoFolder, "old.png")], _files.Deleted);
        }

        [Fact]
        public async Task UpdateProfile_NoLogo_KeepsTheFiles()
        {
            var result = await Service().UpdateProfileAsync(new InstitutionDTO { City = "Austin" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(Assert.Single(_repository.SavedLogos));
            Assert.Empty(_files.Saved);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UpdateProfile_NotAnImage_IsBadRequestAndNothingIsStored()
        {
            var result = await Service().UpdateProfileAsync(new InstitutionDTO { Logo = UploadFiles.File("logo.png", UploadFiles.Pdf) });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(InstitutionProfileMessages.LogoInvalidType, result.StatusMessage);
            Assert.Empty(_files.Saved);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, InstitutionProfileMessages.CountryInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, InstitutionProfileMessages.StateNotInCountry)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, InstitutionProfileMessages.StateRequired)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateProfile_Refused_AnswersTheOutcomeAndRemovesTheNewLogo(int outcome, int status, string message)
        {
            _repository.Saved = new InstitutionSaveResult { Result = outcome };

            var result = await Service().UpdateProfileAsync(new InstitutionDTO { Logo = UploadFiles.File("logo.png", UploadFiles.Png) });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(_files.Saved, _files.Deleted);
        }

        [Fact]
        public async Task UpdateProfile_RepositoryThrows_AnswersInternalServerErrorAndRemovesTheNewLogo()
        {
            _repository.Throws = true;

            var result = await Service().UpdateProfileAsync(new InstitutionDTO { Logo = UploadFiles.File("logo.png", UploadFiles.Png) });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task Reads_RepositoryThrows_AnswerInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetProfileAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetOptionsAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetLogoAsync()).StatusCode);
        }
    }
}
