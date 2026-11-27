namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationService"/>: every outcome of the list, read, options, logo, add, update and delete operations with its exact status code and
    /// message, the logo files kept under the service root (stored, replaced, removed, cleaned up) and the exception path (phase RC0 cases T2 to T4 and T7).
    /// </summary>
    public class CongregationServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private readonly FakeCongregationRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private CongregationService Service(UserContextData? user = null)
        {
            return new CongregationService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<CongregationService>.Instance);
        }

        private static CongregationLogoDTO Logo(string name = "crest.png")
        {
            return new CongregationLogoDTO { Id = 3, Image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name) };
        }

        [Fact]
        public async Task GetCongregationListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<CongregationListResult> { Items = [new CongregationListResult { Id = 3 }], TotalCount = 1 };

            var result = await Service().GetCongregationListAsync(new CongregationQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetCongregationListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetCongregationListAsync(new CongregationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCongregationListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCongregationListAsync(new CongregationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCongregationByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Congregation = new CongregationResult { Id = 3 };

            var result = await Service().GetCongregationByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Congregation, result.ResultData);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetCongregationByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetCongregationByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetCongregationByIdAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetCongregationByIdAsync(3)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetCongregationByIdAsync(3)).StatusCode);
        }

        [Fact]
        public async Task GetCongregationOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            _repository.Options = new CongregationOptionsResult { Congregations = [new CongregationBaseResult { Id = 3 }], Dioceses = [new CongregationDioceseOptionResult { Id = 5 }] };

            var result = await Service().GetCongregationOptionsAsync(new CongregationOptionQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetCongregationOptionsAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetCongregationOptionsAsync(new CongregationOptionQueryDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetCongregationOptionsAsync(new CongregationOptionQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetCongregationLogoAsync_StoredPng_ReturnsTheFile()
        {
            _repository.LogoFileName = "a.png";
            _files.Files[$"{CongregationFilePaths.LogoFolder}/a.png"] = _png;

            var result = await Service().GetCongregationLogoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(UserFilePaths.PngContentType, file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetCongregationLogoAsync_StoredJpeg_ReturnsTheJpegType()
        {
            _repository.LogoFileName = "a.jpg";
            _files.Files[$"{CongregationFilePaths.LogoFolder}/a.jpg"] = _png;

            var result = await Service().GetCongregationLogoAsync(3);

            Assert.Equal(UserFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetCongregationLogoAsync_NoLogoOrMissingFile_ReturnsNotFound()
        {
            var none = await Service().GetCongregationLogoAsync(3);
            _repository.LogoFileName = "gone.png";
            var missing = await Service().GetCongregationLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, none.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        [Fact]
        public async Task GetCongregationLogoAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetCongregationLogoAsync(3)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetCongregationLogoAsync(3)).StatusCode);
        }

        [Fact]
        public async Task AddCongregationAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 12 };
            var input = new CongregationDTO { Name = "Society" };

            var result = await Service().AddCongregationAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedInput);
        }

        [Theory]
        [InlineData((int)CongregationSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.CongregationNameExists)]
        [InlineData((int)CongregationSaveStatus.InvalidHomeDiocese, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.HomeDioceseInvalid)]
        [InlineData((int)CongregationSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData((int)CongregationSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddCongregationAsync_Refused_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = new CongregationSaveResult { Result = outcome };

            var result = await Service().AddCongregationAsync(new CongregationDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddCongregationAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AddCongregationAsync(new CongregationDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var result = await Service().AddCongregationAsync(new CongregationDTO());
            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)CongregationSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)CongregationSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.CongregationNameExists)]
        [InlineData((int)CongregationSaveStatus.TypeLocked, ErrorCodes.Conflict, ParishAcutisMessages.CongregationTypeLocked)]
        [InlineData((int)CongregationSaveStatus.InvalidHomeDiocese, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.HomeDioceseInvalid)]
        [InlineData((int)CongregationSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData((int)CongregationSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateCongregationAsync_Outcome_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = new CongregationSaveResult { Result = outcome };

            var result = await Service().UpdateCongregationAsync(new CongregationUpdateDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateCongregationAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateCongregationAsync(new CongregationUpdateDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateCongregationAsync(new CongregationUpdateDTO())).StatusCode);
        }

        [Fact]
        public async Task SaveCongregationLogoAsync_Stored_ReturnsUpdatedAndRemovesTheReplacedFile()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 1, PreviousLogoFileName = "old.png" };

            var result = await Service().SaveCongregationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedId);
            Assert.EndsWith(".png", _repository.ReceivedLogoFileName, StringComparison.Ordinal);
            Assert.NotEqual("crest.png", _repository.ReceivedLogoFileName);
            Assert.Contains($"{CongregationFilePaths.LogoFolder}/{_repository.ReceivedLogoFileName}", _files.Files.Keys);
            Assert.Equal([$"{CongregationFilePaths.LogoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task SaveCongregationLogoAsync_NotFound_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 0 };

            var result = await Service().SaveCongregationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal([$"{CongregationFilePaths.LogoFolder}/{_repository.ReceivedLogoFileName}"], _files.Deleted);
        }

        [Fact]
        public async Task SaveCongregationLogoAsync_NoImage_ReturnsBadRequestWithoutStoring()
        {
            var result = await Service().SaveCongregationLogoAsync(new CongregationLogoDTO { Id = 3 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.LogoRequired, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveCongregationLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SaveCongregationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveCongregationLogoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().SaveCongregationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_files.Deleted);
        }

        [Theory]
        [InlineData((int)CongregationSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData((int)CongregationSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationSaveStatus.InUse, ErrorCodes.Conflict, ParishAcutisMessages.CongregationInUse)]
        [InlineData((int)CongregationSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteCongregationAsync_Outcome_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = new CongregationSaveResult { Result = outcome };

            var result = await Service().DeleteCongregationAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteCongregationAsync_DeletedWithALogo_RemovesTheFile()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 1, PreviousLogoFileName = "a.png" };

            await Service().DeleteCongregationAsync(3);

            Assert.Equal([$"{CongregationFilePaths.LogoFolder}/a.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteCongregationAsync_InUse_KeepsTheFiles()
        {
            _repository.Outcome = new CongregationSaveResult { Result = (int)CongregationSaveStatus.InUse };

            await Service().DeleteCongregationAsync(3);

            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteCongregationAsync_InUse_MessageNamesEveryUseTheProcedureChecks()
        {
            _repository.Outcome = new CongregationSaveResult { Result = (int)CongregationSaveStatus.InUse };

            var result = await Service().DeleteCongregationAsync(3);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Congregation Cannot Be Deleted Because It Still Has Dioceses, Provinces Or Active Portal Users.", result.StatusMessage);
        }

        [Fact]
        public async Task UpdateCongregationAsync_TypeLocked_MessageNamesPresencesAndPortalUsers()
        {
            _repository.Outcome = new CongregationSaveResult { Result = (int)CongregationSaveStatus.TypeLocked };

            var result = await Service().UpdateCongregationAsync(new CongregationUpdateDTO { Id = 3, CongregationType = 2, Name = "Sisters", CanonicalRight = 1, InstituteForm = 1 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("The Type Cannot Change While The Congregation Is Present In A Diocese Or Has Portal Users.", result.StatusMessage);
        }

        [Fact]
        public async Task DeleteCongregationAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteCongregationAsync(3)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteCongregationAsync(3)).StatusCode);
        }

        [Fact]
        public async Task DeleteCongregationLogoAsync_Cleared_ReturnsDeletedAndRemovesTheFile()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 1, PreviousLogoFileName = "a.png" };

            var result = await Service().DeleteCongregationLogoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{CongregationFilePaths.LogoFolder}/a.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteCongregationLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 0 };

            var result = await Service().DeleteCongregationLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteCongregationLogoAsync_CleanupFails_StillReturnsDeleted()
        {
            _repository.Outcome = new CongregationSaveResult { Result = 1, PreviousLogoFileName = "a.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteCongregationLogoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteCongregationLogoAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteCongregationLogoAsync(3)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteCongregationLogoAsync(3)).StatusCode);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCongregationListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCongregationOptionsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddCongregationAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateCongregationAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveCongregationLogoAsync(null!));
        }
    }
}
