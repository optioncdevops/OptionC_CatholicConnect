namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Diocese
{
    /// <summary>
    /// Tests for <see cref="DioceseService"/>: every outcome of the list, read, options, users, logo, add, update and delete operations with its exact
    /// status code and message, the password passed to the database (only when a password was typed), the logo files and the exception path.
    /// </summary>
    public class DioceseServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private readonly FakeDioceseRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly FakeLegacySyncService _sync = new();

        private DioceseService Service(UserContextData? user = null)
        {
            return new DioceseService(_repository, _files, user ?? TestUsers.SignedIn(), _sync, NullLogger<DioceseService>.Instance);
        }

        private static FormFile Logo(string name = "crest.png")
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "logo", name);
        }

        [Fact]
        public async Task GetDioceseListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<DioceseListResult> { Items = [new DioceseListResult { Id = 3 }], TotalCount = 1 };

            var result = await Service().GetDioceseListAsync(new DioceseQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetDioceseListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseListAsync(new DioceseQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDioceseListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseListAsync(new DioceseQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Diocese = new DioceseResult { Id = 3 };

            var result = await Service().GetDioceseByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Diocese, result.ResultData);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetDioceseByIdAsync_NotFound_ReturnsNotFoundWithNoRecordFound()
        {
            var result = await Service().GetDioceseByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDioceseByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetDioceseByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            _repository.Options = new DioceseOptionsResult { Countries = [new CountryResult { CountryId = 1 }], States = [new DioceseStateOptionResult { StateId = 5, CountryId = 1 }] };

            var result = await Service().GetDioceseOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetDioceseOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDioceseOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetDioceseUsersAsync_Found_ReturnsSuccessWithThePage()
        {
            _repository.UserPage = new DioceseUserPageResult { DioceseName = "Test", Items = [new DioceseUserResult { UserId = 4 }], TotalCount = 1 };
            var query = new DioceseUserQueryDTO { Id = 3 };

            var result = await Service().GetDioceseUsersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.UserPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedUserQuery);
        }

        [Fact]
        public async Task GetDioceseUsersAsync_UnknownDiocese_ReturnsNotFound()
        {
            var result = await Service().GetDioceseUsersAsync(new DioceseUserQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDioceseUsersAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseUsersAsync(new DioceseUserQueryDTO { Id = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDioceseUsersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseUsersAsync(new DioceseUserQueryDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseLogoAsync_PngLogo_ReturnsTheFileWithItsContentType()
        {
            _repository.LogoFileName = "abc.png";
            _files.Files["Dioceses/Logos/abc.png"] = _png;

            var result = await Service().GetDioceseLogoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(_png, file.Content);
            Assert.Equal(UserFilePaths.PngContentType, file.ContentType);
        }

        [Fact]
        public async Task GetDioceseLogoAsync_JpegLogo_ReturnsImageJpeg()
        {
            _repository.LogoFileName = "abc.jpg";
            _files.Files["Dioceses/Logos/abc.jpg"] = [0xFF, 0xD8, 0xFF];

            var result = await Service().GetDioceseLogoAsync(3);

            Assert.Equal(UserFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetDioceseLogoAsync_NoLogoName_ReturnsNotFound()
        {
            var result = await Service().GetDioceseLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseLogoAsync_FileMissingFromTheFolder_ReturnsNotFound()
        {
            _repository.LogoFileName = "gone.png";

            var result = await Service().GetDioceseLogoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseLogoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseLogoAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetDioceseLogoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseLogoAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddDioceseAsync_Saved_ReturnsCreatedWithTheNewIdAndPassesThePasswordToTheDatabase()
        {
            _repository.Outcome = new DioceseSaveResult { Result = 12 };

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Equal("Str0ng!Pass", _repository.ReceivedPassword);
            Assert.Null(_repository.ReceivedLogoFileName);
        }

        [Fact]
        public async Task AddDioceseAsync_WithLogo_StoresTheFileUnderAServerChosenName()
        {
            _repository.Outcome = new DioceseSaveResult { Result = 12 };

            await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass", Logo = Logo("My Crest.PNG") });

            string name = Assert.IsType<string>(_repository.ReceivedLogoFileName);
            Assert.EndsWith(".png", name, StringComparison.Ordinal);
            Assert.DoesNotContain("Crest", name, StringComparison.Ordinal);
            Assert.Equal(_png, _files.Files[$"{DioceseFilePaths.LogoFolder}/{name}"]);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(DioceseSaveStatus.CodeExists, ErrorCodes.Conflict, ParishAcutisMessages.DioceseCodeExists)]
        [InlineData(DioceseSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.DioceseNameExists)]
        [InlineData(DioceseSaveStatus.AdminEmailExists, ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists)]
        [InlineData(DioceseSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData(DioceseSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData(DioceseSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired)]
        public async Task AddDioceseAsync_Refused_ReturnsTheRuleAndRemovesTheStoredLogo(DioceseSaveStatus status, int code, string message)
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)status };

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddDioceseAsync_NoUser_ReturnsUnAuthorizedAndStoresNothing()
        {
            var result = await Service(TestUsers.Anonymous()).AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddDioceseAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheStoredLogo()
        {
            _repository.Throws = true;

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddDioceseAsync_FileStoreThrows_ReturnsInternalServerErrorWithoutCallingTheRepository()
        {
            _files.SaveThrows = true;

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddDioceseAsync_LogoCleanupFails_StillReportsTheRefusal()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.CodeExists };
            _files.DeleteThrows = true;

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass", Logo = Logo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task UpdateDioceseAsync_DoneWithLogo_ReturnsUpdatedSuccessfullyAndRemovesTheReplacedLogo()
        {
            _files.Files["Dioceses/Logos/old.png"] = _png;
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done, PreviousLogoFileName = "old.png" };

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(["Dioceses/Logos/old.png"], _files.Deleted);
            Assert.Single(_files.Files);
            Assert.NotNull(_repository.ReceivedLogoFileName);
        }

        [Fact]
        public async Task UpdateDioceseAsync_DoneWithoutLogoChange_RemovesNothing()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done };

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
            Assert.Null(_repository.ReceivedLogoFileName);
        }

        [Fact]
        public async Task UpdateDioceseAsync_Done_SendsNoAdministratorPasswordToTheDatabase()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done };

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
            Assert.Null(_repository.ReceivedPassword);
        }

        [Fact]
        public void UpdateDioceseInput_CarriesNoAdministratorAccount()
        {
            string[] names = [.. typeof(DioceseUpdateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.StartsWith("Admin", StringComparison.Ordinal) || name.Contains("Password", StringComparison.Ordinal));
            Assert.Contains(nameof(DioceseDTO.AdminEmail), typeof(DioceseDTO).GetProperties().Select(property => property.Name));
        }

        [Theory]
        [InlineData(DioceseSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DioceseSaveStatus.CodeExists, ErrorCodes.Conflict, ParishAcutisMessages.DioceseCodeExists)]
        [InlineData(DioceseSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.DioceseNameExists)]
        [InlineData(DioceseSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData(DioceseSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData(DioceseSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired)]
        [InlineData(DioceseSaveStatus.AdminEmailExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(DioceseSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateDioceseAsync_Refused_ReturnsTheRuleAndRemovesTheNewLogo(DioceseSaveStatus status, int code, string message)
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)status, PreviousLogoFileName = "old.png" };

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.DoesNotContain("Dioceses/Logos/old.png", _files.Deleted);
        }

        [Fact]
        public async Task UpdateDioceseAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateDioceseAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewLogo()
        {
            _repository.Throws = true;

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3, Logo = Logo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateDioceseAsync_LogoCleanupFails_StillReportsTheUpdate()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done, PreviousLogoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteDioceseAsync_Done_ReturnsDeletedSuccessfullyAndRemovesTheLogo()
        {
            _files.Files["Dioceses/Logos/old.png"] = _png;
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done, PreviousLogoFileName = "old.png" };

            var result = await Service().DeleteDioceseAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(["Dioceses/Logos/old.png"], _files.Deleted);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(DioceseSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DioceseSaveStatus.InUse, ErrorCodes.Conflict, ParishAcutisMessages.DioceseInUse)]
        [InlineData(DioceseSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteDioceseAsync_Refused_ReturnsTheTruthAndRemovesNothing(DioceseSaveStatus status, int code, string message)
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)status, PreviousLogoFileName = "old.png" };

            var result = await Service().DeleteDioceseAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteDioceseAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteDioceseAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteDioceseAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteDioceseAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteDioceseAsync_LogoCleanupFails_StillReportsTheDelete()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done, PreviousLogoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteDioceseAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task AddDioceseAsync_Saved_LinksTheNewDioceseToTheLegacySystemWithTheTypedPassword()
        {
            _repository.Outcome = new DioceseSaveResult { Result = 42 };

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("SyncDioceseAsync:42:Str0ng!Pass", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task AddDioceseAsync_LegacyFailure_StillReturnsCreated()
        {
            _repository.Outcome = new DioceseSaveResult { Result = 42 };
            _sync.Result = false;

            var result = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Fact]
        public async Task AddDioceseAsync_Refused_DoesNotCallTheLegacySystem()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.NameExists };

            _ = await Service().AddDioceseAsync(new DioceseDTO { Password = "Str0ng!Pass" });

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task UpdateDioceseAsync_Done_QueuesTheLegacyCopyWithoutAPassword()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done };

            var result = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("SyncDioceseAsync:5:", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task UpdateDioceseAsync_NotFound_DoesNotCallTheLegacySystem()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.NotFound };

            _ = await Service().UpdateDioceseAsync(new DioceseUpdateDTO { Id = 5 });

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task DeleteDioceseAsync_Done_DeletesTheLegacyDioceseAndAFailureKeepsTheAnswer()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.Done };
            _sync.Result = false;

            var result = await Service().DeleteDioceseAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("QueueAsync:DioceseDelete:5", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task DeleteDioceseAsync_InUse_DoesNotCallTheLegacySystem()
        {
            _repository.Outcome = new DioceseSaveResult { Result = (int)DioceseSaveStatus.InUse };

            _ = await Service().DeleteDioceseAsync(5);

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetDioceseListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetDioceseUsersAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddDioceseAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateDioceseAsync(null!));
            Assert.Empty(_sync.Calls);
        }
    }
}
