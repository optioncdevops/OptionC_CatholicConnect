namespace CatholicConnect.Donor.Application.Tests.Services.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationService"/>: every outcome of the organisation procedure with its exact status and message, the logo
    /// store and download under the service file root (server-generated name, old file deleted after the new one is recorded, the new file
    /// deleted when the organisation is unknown), and the exception paths.
    /// </summary>
    public class OrganizationServiceTests
    {
        private readonly FakeOrganizationRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private OrganizationService Service()
        {
            return new OrganizationService(_repository, _files, NullLogger<OrganizationService>.Instance);
        }

        private static OrganizationCreateDTO Form()
        {
            return new OrganizationCreateDTO { OrganizationName = "Org", Email = "org@example.org", AdminPassword = "N3w!Password" };
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsIt()
        {
            var query = new OrganizationQueryDTO { Search = "St" };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<PagedResult<OrganizationListResult>>(result.ResultData).TotalCount);
            Assert.Same(query, _repository.LastInput);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Known_ReturnsIt()
        {
            _repository.Organization = new OrganizationDetailResult { OrganizationId = 1104 };

            var result = await Service().GetByIdAsync(1104);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1104, Assert.IsType<OrganizationDetailResult>(result.ResultData).OrganizationId);
        }

        [Fact]
        public async Task GetByIdAsync_EventAccess_ReturnsIt()
        {
            _repository.Organization = new OrganizationDetailResult { OrganizationId = 1104, IsDmsAccess = true, IsEventAccess = true };

            var result = await Service().GetByIdAsync(1104);

            Assert.True(Assert.IsType<OrganizationDetailResult>(result.ResultData).IsEventAccess);
        }

        [Fact]
        public async Task GetByIdAsync_Unknown_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(1);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetByIdAsync(1);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetAccessRightsAsync_Page_ReturnsIt()
        {
            var result = await Service().GetAccessRightsAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<OrganizationBaseResult>>(result.ResultData);
        }

        [Fact]
        public async Task GetAccessRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAccessRightsAsync(new OrganizationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(DirectoryOutcome.EmailInUse, ErrorCodes.Conflict, DonorMessages.OrganizationEmailInUse)]
        [InlineData(DirectoryOutcome.LookupInvalid, ErrorCodes.UnprocessableEntity, DonorMessages.LookupInvalid)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var form = Form();

            var result = await Service().CreateAsync(form);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(form, _repository.LastInput);
        }

        [Fact]
        public async Task CreateAsync_Created_ReturnsTheNewIdAndNoPassword()
        {
            var result = await Service().CreateAsync(Form());

            var saved = Assert.IsType<OrganizationSaveResult>(result.ResultData);
            Assert.Equal(1200, saved.OrganizationId);
            Assert.Null(saved.GetType().GetProperty("Password"));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CreateAsync_EventAccess_ReachesTheRepository(bool isEventAccess)
        {
            var form = Form();
            form.IsEventAccess = isEventAccess;

            await Service().CreateAsync(form);

            Assert.Equal(isEventAccess, Assert.IsType<OrganizationCreateDTO>(_repository.LastInput).IsEventAccess);
        }

        [Fact]
        public async Task CreateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CreateAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(DirectoryOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DirectoryOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DirectoryOutcome.LookupInvalid, ErrorCodes.UnprocessableEntity, DonorMessages.LookupInvalid)]
        [InlineData(DirectoryOutcome.EmailInUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAsync_Outcome_ReturnsItsStatusAndMessage(DirectoryOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateAsync(new OrganizationUpdateDTO { OrganizationId = 1104 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task UpdateAsync_EventAccess_ReachesTheRepository(bool isEventAccess)
        {
            var result = await Service().UpdateAsync(new OrganizationUpdateDTO { OrganizationId = 1104, IsEventAccess = isEventAccess });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(isEventAccess, Assert.IsType<OrganizationUpdateDTO>(_repository.LastInput).IsEventAccess);
        }

        [Fact]
        public async Task UpdateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAsync(new OrganizationUpdateDTO { OrganizationId = 1104 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveAccessRightsAsync_Rows_ReturnsUpdated()
        {
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1104, IsDmsAccess = true, IsEventAccess = true }] };

            var result = await Service().SaveAccessRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        [Fact]
        public async Task SaveAccessRightsAsync_EventAccess_ReachesTheRepositoryPerRow()
        {
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1104, IsDmsAccess = true, IsEventAccess = true }, new OrganizationAccessItemDTO { OrganizationId = 1105, IsDmsAccess = true }] };

            var result = await Service().SaveAccessRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([true, false], Assert.IsType<OrganizationAccessDTO>(_repository.LastInput).Items.Select(item => item.IsEventAccess));
        }

        [Fact]
        public async Task SaveAccessRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveAccessRightsAsync(new OrganizationAccessDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadLogoAsync_Saved_StoresAServerNameAndDeletesTheOldFile()
        {
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/old.png"] = [1];
            _repository.PreviousFileName = "old.png";

            var result = await Service().UploadLogoAsync(new OrganizationLogoDTO { OrganizationId = 1104, File = TestFiles.Png("../../evil name.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Matches("^1104_[0-9a-f]{32}\\.png$", _repository.SavedFileName);
            Assert.True(_files.Files.ContainsKey($"{DonorFilePaths.OrganizationLogoFolder}/{_repository.SavedFileName}"));
            Assert.Equal([$"{DonorFilePaths.OrganizationLogoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task UploadLogoAsync_UnknownOrganization_ReturnsNotFoundAndDeletesTheNewFile()
        {
            _repository.Outcome = (int)DirectoryOutcome.NotFound;

            var result = await Service().UploadLogoAsync(new OrganizationLogoDTO { OrganizationId = 1, File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UploadLogoAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadLogoAsync(new OrganizationLogoDTO { OrganizationId = 1 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task UploadLogoAsync_RepositoryThrows_ReturnsInternalServerErrorAndDeletesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadLogoAsync(new OrganizationLogoDTO { OrganizationId = 1104, File = TestFiles.Png() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task GetLogoAsync_StoredFile_ReturnsItWithItsMediaType()
        {
            _files.Files[$"{DonorFilePaths.OrganizationLogoFolder}/1104_a.gif"] = [7, 8];
            _repository.StoredFile = new StoredFileResult { FileName = "1104_a.gif" };

            var result = await Service().GetLogoAsync(1104);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DonorFilePaths.GifContentType, file.ContentType);
            Assert.Equal([7, 8], file.Content);
        }

        [Theory]
        [InlineData(false, null)]
        [InlineData(true, null)]
        [InlineData(true, "legacy_name.jpg")]
        public async Task GetLogoAsync_NoOrganizationNoLogoOrMissingFile_ReturnsNotFound(bool known, string? fileName)
        {
            _repository.StoredFile = known ? new StoredFileResult { FileName = fileName } : null;

            var result = await Service().GetLogoAsync(1104);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetLogoAsync(1104);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
