namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationService"/>: every outcome of the list and read operations with its exact status code and message, the query and id passed on
    /// unchanged, no data read without a user, and the exception path (phase 11 cases T-1 to T-8).
    /// </summary>
    public class OrganizationServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private readonly FakeOrganizationRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private OrganizationService Service(UserContextData? user = null)
        {
            return new OrganizationService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<OrganizationService>.Instance);
        }

        private static OrganizationLogoDTO Logo(string name = "crest.png")
        {
            return new OrganizationLogoDTO { OrganizationId = 1005, Image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name) };
        }

        [Fact]
        public async Task GetOrganizationListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<OrganizationListResult> { Items = [new OrganizationListResult { OrganizationId = 1005 }], TotalCount = 1 };
            var query = new OrganizationQueryDTO { PageNumber = 2, PageSize = 25, Search = "dev", SortBy = "endDate", SortDescending = true };

            var result = await Service().GetOrganizationListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetOrganizationListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationListAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationListAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizationListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetOrganizationListAsync(null!));
        }

        [Fact]
        public async Task GetOrganizationByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Organization = new OrganizationResult { OrganizationId = 1005 };

            var result = await Service().GetOrganizationByIdAsync(1005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Organization, result.ResultData);
            Assert.Equal(1005, _repository.ReceivedId);
            Assert.False(_repository.Organization.HasLogo);
        }

        [Fact]
        public async Task GetOrganizationByIdAsync_StoredLogoFileName_SetsHasLogo()
        {
            _repository.Organization = new OrganizationResult { OrganizationId = 1005 };
            _repository.LogoFileName = "5f1e2d3c.png";

            var result = await Service().GetOrganizationByIdAsync(1005);

            Assert.True(Assert.IsType<OrganizationResult>(result.ResultData).HasLogo);
        }

        [Fact]
        public async Task GetOrganizationByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetOrganizationByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetOrganizationByIdAsync_NotPositiveId_ReturnsBadRequestWithoutReadingData(int organizationId)
        {
            var result = await Service().GetOrganizationByIdAsync(organizationId);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationByIdAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationByIdAsync(1005);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationByIdAsync(1005);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizationOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            _repository.Options = new OrganizationOptionsResult { States = [new OrganizationLookupResult { Code = "AL" }], Countries = [new OrganizationLookupResult { Name = "United States" }] };

            var result = await Service().GetOrganizationOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOrganizationOptionsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetAccessRightListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.AccessPage = new PagedResult<OrganizationAccessResult> { Items = [new OrganizationAccessResult { OrganizationId = 1005 }], TotalCount = 1 };
            var query = new OrganizationQueryDTO { Search = "Yes" };

            var result = await Service().GetAccessRightListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.AccessPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetAccessRightListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetAccessRightListAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAccessRightListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAccessRightListAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddOrganizationAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = (int)OrganizationSaveOutcome.Saved, OrganizationId = 2200 };
            var input = new OrganizationCreateDTO { OrganizationName = "New" };

            var result = await Service().AddOrganizationAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Outcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedInput);
        }

        [Fact]
        public async Task AddOrganizationAsync_EmailInUse_ReturnsConflictWithTheDonorText()
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = (int)OrganizationSaveOutcome.EmailInUse };

            var result = await Service().AddOrganizationAsync(new OrganizationCreateDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This Email Is Already Used By Another Organization.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddOrganizationAsync_LookupInvalid_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = (int)OrganizationSaveOutcome.LookupInvalid };

            var result = await Service().AddOrganizationAsync(new OrganizationCreateDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Select A Valid State And Country.", result.StatusMessage);
        }

        [Theory]
        [InlineData((int)OrganizationSaveOutcome.NotFound)]
        [InlineData(99)]
        public async Task AddOrganizationAsync_UnexpectedOutcome_ReturnsSaveFailed(int outcome)
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = outcome };

            var result = await Service().AddOrganizationAsync(new OrganizationCreateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddOrganizationAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddOrganizationAsync(new OrganizationCreateDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddOrganizationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddOrganizationAsync(new OrganizationCreateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateOrganizationAsync_Saved_ReturnsUpdatedSuccessfully()
        {
            var input = new OrganizationUpdateDTO { OrganizationId = 1005 };

            var result = await Service().UpdateOrganizationAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedInput);
        }

        [Fact]
        public async Task UpdateOrganizationAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = (int)OrganizationSaveOutcome.NotFound };

            var result = await Service().UpdateOrganizationAsync(new OrganizationUpdateDTO { OrganizationId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateOrganizationAsync_LookupInvalid_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = (int)OrganizationSaveOutcome.LookupInvalid };

            var result = await Service().UpdateOrganizationAsync(new OrganizationUpdateDTO { OrganizationId = 1005 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Select A Valid State And Country.", result.StatusMessage);
        }

        [Theory]
        [InlineData((int)OrganizationSaveOutcome.EmailInUse)]
        [InlineData(99)]
        public async Task UpdateOrganizationAsync_UnexpectedOutcome_ReturnsSaveFailed(int outcome)
        {
            _repository.Outcome = new OrganizationSaveResult { Outcome = outcome };

            var result = await Service().UpdateOrganizationAsync(new OrganizationUpdateDTO { OrganizationId = 1005 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateOrganizationAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateOrganizationAsync(new OrganizationUpdateDTO { OrganizationId = 1005 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateOrganizationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateOrganizationAsync(new OrganizationUpdateDTO { OrganizationId = 1005 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveAccessRightsAsync_Saved_ReturnsUpdatedSuccessfullyWithTheRowsChanged()
        {
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1005, IsDmsAccess = true }] };

            var result = await Service().SaveAccessRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.AccessOutcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedInput);
        }

        [Fact]
        public async Task SaveAccessRightsAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SaveAccessRightsAsync(new OrganizationAccessDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPublicOrganizationLogoAsync_StoredPng_ReturnsTheFileWithoutAUser()
        {
            _repository.LogoFileName = "a.png";
            _files.Files[$"{OrganizationFilePaths.LogoFolder}/a.png"] = _png;

            var result = await Service(TestUsers.Anonymous()).GetPublicOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(UserFilePaths.PngContentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(1005, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetPublicOrganizationLogoAsync_StoredJpeg_ReturnsTheJpegType()
        {
            _repository.LogoFileName = "a.jpg";
            _files.Files[$"{OrganizationFilePaths.LogoFolder}/a.jpg"] = _png;

            var result = await Service().GetPublicOrganizationLogoAsync(1005);

            Assert.Equal(UserFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetPublicOrganizationLogoAsync_NoLogo_ReturnsNotFound()
        {
            var result = await Service().GetPublicOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPublicOrganizationLogoAsync_MissingFile_ReturnsNotFound()
        {
            _repository.LogoFileName = "gone.png";

            var result = await Service().GetPublicOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPublicOrganizationLogoAsync_NotPositiveId_ReturnsBadRequestWithoutReadingData()
        {
            var result = await Service().GetPublicOrganizationLogoAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPublicOrganizationLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPublicOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizationLogoAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationLogoAsync_SignedIn_ReturnsTheFile()
        {
            _repository.LogoFileName = "a.png";
            _files.Files[$"{OrganizationFilePaths.LogoFolder}/a.png"] = _png;

            var result = await Service().GetOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<FileDownloadResult>(result.ResultData);
        }

        [Fact]
        public async Task SaveOrganizationLogoAsync_Stored_ReturnsUpdatedAndRemovesTheReplacedFile()
        {
            _repository.LogoOutcome = new OrganizationLogoSaveResult { Outcome = 1, PreviousFileName = "old.png" };

            var result = await Service().SaveOrganizationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(1005, _repository.ReceivedId);
            Assert.EndsWith(".png", _repository.ReceivedLogoFileName, StringComparison.Ordinal);
            Assert.NotEqual("crest.png", _repository.ReceivedLogoFileName);
            Assert.Contains($"{OrganizationFilePaths.LogoFolder}/{_repository.ReceivedLogoFileName}", _files.Files.Keys);
            Assert.Equal([$"{OrganizationFilePaths.LogoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task SaveOrganizationLogoAsync_UnknownOrganization_ReturnsNotFoundAndRemovesTheNewFile()
        {
            _repository.LogoOutcome = new OrganizationLogoSaveResult { Outcome = 2 };

            var result = await Service().SaveOrganizationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal([$"{OrganizationFilePaths.LogoFolder}/{_repository.ReceivedLogoFileName}"], _files.Deleted);
        }

        [Fact]
        public async Task SaveOrganizationLogoAsync_NoImage_ReturnsBadRequestWithoutStoring()
        {
            var result = await Service().SaveOrganizationLogoAsync(new OrganizationLogoDTO { OrganizationId = 1005 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.LogoRequired, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveOrganizationLogoAsync_NoUser_ReturnsUnAuthorizedWithoutStoring()
        {
            var result = await Service(TestUsers.Anonymous()).SaveOrganizationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveOrganizationLogoAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().SaveOrganizationLogoAsync(Logo());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task DeleteOrganizationLogoAsync_Cleared_ReturnsDeletedAndRemovesTheFile()
        {
            _repository.LogoOutcome = new OrganizationLogoSaveResult { Outcome = 1, PreviousFileName = "old.png" };

            var result = await Service().DeleteOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{OrganizationFilePaths.LogoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task DeleteOrganizationLogoAsync_NoLogo_ReturnsNotFound()
        {
            _repository.LogoOutcome = new OrganizationLogoSaveResult { Outcome = 2 };

            var result = await Service().DeleteOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteOrganizationLogoAsync_CleanupFails_StillReturnsDeleted()
        {
            _repository.LogoOutcome = new OrganizationLogoSaveResult { Outcome = 1, PreviousFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteOrganizationLogoAsync_NotPositiveId_ReturnsBadRequestWithoutReadingData()
        {
            var result = await Service().DeleteOrganizationLogoAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteOrganizationLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteOrganizationLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteOrganizationLogoAsync(1005);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveAccessRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveAccessRightsAsync(new OrganizationAccessDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
