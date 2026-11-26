namespace CatholicConnect.Parish.Application.Tests.Services.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffService"/>: every outcome of the lists, the read, the options, the photo, the add, the update, the archive, the restore and
    /// the delete with its exact status code and message, the photo file life cycle (stored before the save, the previous file removed after a replacement,
    /// the new file removed after a refusal or failure), the unauthenticated refusal and the exception path.
    /// </summary>
    public class StaffServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeStaffRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private StaffService Service(UserContextData? user = null)
        {
            return new StaffService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<StaffService>.Instance);
        }

        private static StaffSaveResult Outcome(StaffSaveStatus status)
        {
            return new StaffSaveResult { Result = (int)status };
        }

        private static FormFile Photo(string name = "photo.png")
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", name);
        }

        [Fact]
        public async Task GetStaffListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<StaffBaseResult> { Items = [new StaffBaseResult { Id = 3, FirstName = "Ann", LastName = "Smith" }], TotalCount = 1 };
            var query = new StaffQueryDTO();

            var result = await Service().GetStaffListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetStaffListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetStaffListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetStaffListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetStaffListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetArchivedListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.ArchivedPage = new PagedResult<ArchivedStaffResult> { Items = [new ArchivedStaffResult { Id = 3 }], TotalCount = 1 };
            var query = new StaffQueryDTO();

            var result = await Service().GetArchivedListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.ArchivedPage, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetStaffByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Staff = new StaffDetailResult();

            var result = await Service().GetStaffByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Staff, result.ResultData);
        }

        [Fact]
        public async Task GetStaffByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetStaffByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetPhotoAsync_StaffWithoutAPhoto_ReturnsNotFound()
        {
            var result = await Service().GetPhotoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_FileMissingOnDisk_ReturnsNotFound()
        {
            _repository.PhotoFileName = "gone.png";

            var result = await Service().GetPhotoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Theory]
        [InlineData("stored.png", "image/png")]
        [InlineData("stored.jpg", "image/jpeg")]
        public async Task GetPhotoAsync_StoredFile_ReturnsTheFileWithItsContentType(string fileName, string contentType)
        {
            _repository.PhotoFileName = fileName;
            _files.Files[$"{ParishFilePaths.PhotoFolder}/{fileName}"] = [1, 2, 3];

            var result = await Service().GetPhotoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([1, 2, 3], file.Content);
        }

        [Fact]
        public async Task AddStaffAsync_WithoutAPhoto_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new StaffSaveResult { Result = 8 };
            var input = new StaffDTO { FirstName = "Ann" };

            var result = await Service().AddStaffAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(8, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(_repository.ReceivedPhotoFileName);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddStaffAsync_WithAPhoto_StoresItBeforeTheSaveUnderAServerChosenName()
        {
            _repository.Outcome = new StaffSaveResult { Result = 8 };

            var result = await Service().AddStaffAsync(new StaffDTO { Photo = Photo("My Photo.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            string stored = Assert.Single(_files.Files.Keys);
            Assert.StartsWith($"{ParishFilePaths.PhotoFolder}/", stored, StringComparison.Ordinal);
            Assert.EndsWith(".png", stored, StringComparison.Ordinal);
            Assert.DoesNotContain("My Photo", stored, StringComparison.Ordinal);
            Assert.Equal(stored, $"{ParishFilePaths.PhotoFolder}/{_repository.ReceivedPhotoFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddStaffAsync_Refused_RemovesTheStoredPhoto()
        {
            _repository.Outcome = Outcome(StaffSaveStatus.CodeExists);

            var result = await Service().AddStaffAsync(new StaffDTO { Photo = Photo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.StaffCodeExists, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Theory]
        [InlineData(StaffSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.StaffCodeExists)]
        [InlineData(StaffSaveStatus.LoginEmailExists, ErrorCodes.Conflict, ParishMessages.LoginEmailExists)]
        [InlineData(StaffSaveStatus.MissionParishInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid)]
        [InlineData(StaffSaveStatus.PasswordRequired, ErrorCodes.UnprocessableEntity, ParishMessages.PasswordRequired)]
        [InlineData(StaffSaveStatus.AdminProtected, ErrorCodes.UnprocessableEntity, ParishMessages.StaffAdminProtected)]
        [InlineData(StaffSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StaffCodeRequired)]
        [InlineData(StaffSaveStatus.MailingCountryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.CountryInvalid)]
        [InlineData(StaffSaveStatus.PhysicalCountryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.CountryInvalid)]
        [InlineData(StaffSaveStatus.MailingStateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(StaffSaveStatus.PhysicalStateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(StaffSaveStatus.MailingStateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(StaffSaveStatus.PhysicalStateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(StaffSaveStatus.OwnAccount, ErrorCodes.UnprocessableEntity, ParishMessages.StaffOwnAccount)]
        [InlineData(StaffSaveStatus.RoleNotAllowed, ErrorCodes.UnprocessableEntity, ParishMessages.StaffRoleNotAllowed)]
        [InlineData((StaffSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(StaffSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddStaffAsync_Refused_ReturnsTheStatusAndMessage(StaffSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddStaffAsync(new StaffDTO { FirstName = "Ann" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddStaffAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddStaffAsync(new StaffDTO { Photo = Photo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateStaffAsync_PhotoReplaced_RemovesThePreviousFile()
        {
            _repository.Outcome = new StaffSaveResult { Result = (int)StaffSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.Files[$"{ParishFilePaths.PhotoFolder}/old.png"] = [9];

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 8, Photo = Photo() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            string stored = Assert.Single(_files.Files.Keys);
            Assert.DoesNotContain("old.png", stored, StringComparison.Ordinal);
            Assert.Equal($"{ParishFilePaths.PhotoFolder}/old.png", Assert.Single(_files.Deleted));
        }

        [Fact]
        public async Task UpdateStaffAsync_Refused_RemovesTheNewFileAndKeepsTheOldOne()
        {
            _repository.Outcome = Outcome(StaffSaveStatus.LoginEmailExists);
            _files.Files[$"{ParishFilePaths.PhotoFolder}/old.png"] = [9];

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 8, Photo = Photo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal($"{ParishFilePaths.PhotoFolder}/old.png", Assert.Single(_files.Files.Keys));
        }

        [Fact]
        public async Task UpdateStaffAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 8, Photo = Photo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateStaffAsync_CleanupFails_StillReturnsSuccess()
        {
            _repository.Outcome = new StaffSaveResult { Result = (int)StaffSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(StaffSaveStatus.Done, ErrorCodes.Success, ParishMessages.ArchivedSuccessfully)]
        [InlineData(StaffSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(StaffSaveStatus.OwnAccount, ErrorCodes.UnprocessableEntity, ParishMessages.StaffOwnAccount)]
        [InlineData(StaffSaveStatus.AdminProtected, ErrorCodes.UnprocessableEntity, ParishMessages.StaffAdminProtected)]
        public async Task ArchiveStaffAsync_Outcome_ReturnsTheStatusAndMessage(StaffSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().ArchiveStaffAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(StaffSaveStatus.Done, ErrorCodes.Success, ParishMessages.RestoredSuccessfully)]
        [InlineData(StaffSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(StaffSaveStatus.AdminProtected, ErrorCodes.UnprocessableEntity, ParishMessages.StaffAdminProtected)]
        public async Task RestoreStaffAsync_Outcome_ReturnsTheStatusAndMessage(StaffSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().RestoreStaffAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(StaffSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(StaffSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(StaffSaveStatus.OwnAccount, ErrorCodes.UnprocessableEntity, ParishMessages.StaffOwnAccount)]
        [InlineData(StaffSaveStatus.AdminProtected, ErrorCodes.UnprocessableEntity, ParishMessages.StaffAdminProtected)]
        [InlineData((StaffSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteStaffAsync_Outcome_ReturnsTheStatusAndMessage(StaffSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteStaffAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteStaffAsync_Deleted_RemovesThePhotoFile()
        {
            _repository.Outcome = new StaffSaveResult { Result = (int)StaffSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.Files[$"{ParishFilePaths.PhotoFolder}/old.png"] = [9];

            var result = await Service().DeleteStaffAsync(8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteStaffAsync_Refused_KeepsThePhotoFile()
        {
            _repository.Outcome = new StaffSaveResult { Result = (int)StaffSaveStatus.OwnAccount, PreviousPhotoFileName = "old.png" };
            _files.Files[$"{ParishFilePaths.PhotoFolder}/old.png"] = [9];

            await Service().DeleteStaffAsync(8);

            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task DeleteStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteStaffAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetArchivedListAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetArchivedListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetArchivedListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetArchivedListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetStaffByIdAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetStaffByIdAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetStaffByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetStaffByIdAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetPhotoAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPhotoAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateStaffAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateStaffAsync(new StaffUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ArchiveStaffAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).ArchiveStaffAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ArchiveStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ArchiveStaffAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task RestoreStaffAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).RestoreStaffAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RestoreStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RestoreStaffAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddStaffAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteStaffAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteStaffAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }
    }
}
