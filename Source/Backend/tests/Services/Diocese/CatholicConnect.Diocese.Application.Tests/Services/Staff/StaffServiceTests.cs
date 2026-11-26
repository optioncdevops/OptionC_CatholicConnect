namespace CatholicConnect.Diocese.Application.Tests.Services.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffService"/> and <see cref="StaffStatusMap"/>: every outcome of the Staff screens with its status code and message, the password handling, and the photo file.
    /// </summary>
    public class StaffServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        private readonly FakeStaffRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private StaffService Service(UserContextData? user = null)
        {
            return new StaffService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<StaffService>.Instance);
        }

        private static FormFile Image(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "image", name);
        }

        [Fact]
        public async Task GetStaffListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetStaffListAsync(new StaffQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<StaffSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
        }

        [Fact]
        public async Task GetStaffListAsync_DirectoryRows_ReturnsTheAdministratorAndStaffWithTheirRoles()
        {
            _repository.Items =
            [
                new StaffSummaryResult { Id = 10, FirstName = "Diocese", LastName = "Administrator", RoleName = "Admin", IsAdministrator = true, HasStaffRecord = false, Code = null },
                new StaffSummaryResult { Id = 11, FirstName = "Ann", LastName = "Staff", RoleName = "Staff", IsAdministrator = false, HasStaffRecord = true, Code = "S-1" },
                new StaffSummaryResult { Id = 12, FirstName = "Ben", RoleName = "Staff", IsAdministrator = false, HasStaffRecord = false, Code = null, Email = null }
            ];

            var result = await Service().GetStaffListAsync(new StaffQueryDTO { SortBy = "role" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var page = Assert.IsType<PagedResult<StaffSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.TotalCount);
            var admin = Assert.Single(page.Items, row => row.IsAdministrator);
            Assert.Equal("Admin", admin.RoleName);
            Assert.False(admin.HasStaffRecord);
            Assert.Null(admin.Code);
            Assert.Equal(["Admin", "Staff", "Staff"], page.Items.Select(row => row.RoleName));
            Assert.Equal([11], page.Items.Where(row => row.HasStaffRecord).Select(row => row.Id));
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
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetStaffByIdAsync_Found_ReturnsTheDetail()
        {
            _repository.Detail = new StaffDetailResult { Staff = new StaffResult { Id = 5 }, RoleIds = [7, 40] };

            var result = await Service().GetStaffByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var detail = Assert.IsType<StaffDetailResult>(result.ResultData);
            Assert.Equal([7, 40], detail.RoleIds);
        }

        [Fact]
        public async Task GetStaffByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetStaffByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetStaffByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetStaffByIdAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetStaffByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetStaffByIdAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetStaffOptionsAsync_SignedIn_ReturnsTheLists()
        {
            var result = await Service().GetStaffOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<StaffOptionsResult>(result.ResultData);
        }

        [Fact]
        public async Task GetStaffOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetStaffOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task GetStaffOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetStaffOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_FileStored_ReturnsTheFileFromTheStaffPhotoFolder()
        {
            _repository.FileName = new StaffFileNameResult { PhotoFileName = "p1.png" };
            _files.Files[$"{DioceseFilePaths.StaffPhotoFolder}/p1.png"] = _png;

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(_png, file.Content);
        }

        [Fact]
        public async Task GetPhotoAsync_JpegName_ReturnsJpegContentType()
        {
            _repository.FileName = new StaffFileNameResult { PhotoFileName = "p1.jpg" };
            _files.Files[$"{DioceseFilePaths.StaffPhotoFolder}/p1.jpg"] = _png;

            var result = await Service().GetPhotoAsync(5);

            Assert.Equal("image/jpeg", Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetPhotoAsync_NoPhoto_ReturnsNotFound()
        {
            _repository.FileName = new StaffFileNameResult();

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_StaffMemberNotFound_ReturnsNotFound()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_RecordedFileMissingFromTheFolder_ReturnsNotFound()
        {
            _repository.FileName = new StaffFileNameResult { PhotoFileName = "gone.png" };

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task AddStaffAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.AddResult = 41;
            var input = new StaffDTO { FirstName = "Ann", Password = "Passw0rd!x" };

            var result = await Service().AddStaffAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.LastAdd);
        }

        [Theory]
        [InlineData(-99, ErrorCodes.Conflict, DioceseMessages.StaffLoginEmailExists)]
        [InlineData(-98, ErrorCodes.Conflict, DioceseMessages.StaffCodeExists)]
        [InlineData(-97, ErrorCodes.Conflict, DioceseMessages.StaffContactEmailExists)]
        [InlineData(-11, ErrorCodes.UnprocessableEntity, DioceseMessages.StaffPasswordNeeded)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, DioceseMessages.StaffLoginMissing)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, DioceseMessages.StaffStateCountryMismatch)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DioceseMessages.StaffRoleInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DioceseMessages.StaffParishInvalid)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, DioceseMessages.StaffCodeRequired)]
        [InlineData(-2, ErrorCodes.Conflict, DioceseMessages.StaffOwnAccount)]
        public async Task AddStaffAsync_RuleCode_IsMappedToItsStatusAndMessage(int code, int statusCode, string message)
        {
            _repository.AddResult = code;

            var result = await Service().AddStaffAsync(new StaffDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddStaffAsync_UnknownCode_ReturnsInternalServerError()
        {
            _repository.AddResult = -50;

            var result = await Service().AddStaffAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddStaffAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddStaffAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AddStaffAsync(new StaffDTO())).StatusCode);
        }

        [Fact]
        public async Task UpdateStaffAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var input = new StaffUpdateDTO { Id = 4 };

            var result = await Service().UpdateStaffAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.LastUpdate);
        }

        [Fact]
        public async Task UpdateStaffAsync_NotFound_ReturnsNotFound()
        {
            _repository.Status = StaffSaveStatus.NotFound;

            var result = await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(StaffSaveStatus.LoginEmailExists, ErrorCodes.Conflict)]
        [InlineData(StaffSaveStatus.ContactEmailExists, ErrorCodes.Conflict)]
        [InlineData(StaffSaveStatus.OwnAccount, ErrorCodes.Conflict)]
        [InlineData(StaffSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(StaffSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(StaffSaveStatus.StateCountryMismatch, ErrorCodes.UnprocessableEntity)]
        public async Task UpdateStaffAsync_RuleCode_IsMappedToItsStatus(StaffSaveStatus status, int statusCode)
        {
            _repository.Status = status;

            Assert.Equal(statusCode, (await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 4 })).StatusCode);
        }

        [Fact]
        public async Task UpdateStaffAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateStaffAsync(new StaffUpdateDTO { Id = 4 })).StatusCode);
        }

        [Fact]
        public async Task UpdateStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateStaffAsync(new StaffUpdateDTO { Id = 4 })).StatusCode);
        }

        [Fact]
        public async Task DeleteStaffAsync_Done_ReturnsDeleteSuccess()
        {
            var result = await Service().DeleteStaffAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteStaffAsync_OwnAccount_ReturnsConflictWithTheOwnAccountMessage()
        {
            _repository.Status = StaffSaveStatus.OwnAccount;

            var result = await Service().DeleteStaffAsync(4);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.StaffOwnAccount, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteStaffAsync_NotFound_ReturnsNotFound()
        {
            _repository.Status = StaffSaveStatus.NotFound;

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteStaffAsync(4)).StatusCode);
        }

        [Fact]
        public async Task DeleteStaffAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteStaffAsync(4)).StatusCode);
        }

        [Fact]
        public async Task DeleteStaffAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteStaffAsync(4)).StatusCode);
        }

        [Fact]
        public async Task SavePhotoAsync_Saved_StoresTheFileUnderAServerNameAndRemovesTheReplacedOne()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 1, PreviousFileName = "old.png" };
            _files.Files[$"{DioceseFilePaths.StaffPhotoFolder}/old.png"] = _png;

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, Image = Image("My Photo.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.NotNull(_repository.LastStoredName);
            Assert.EndsWith(".png", _repository.LastStoredName, StringComparison.Ordinal);
            Assert.DoesNotContain("Photo", _repository.LastStoredName, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey($"{DioceseFilePaths.StaffPhotoFolder}/{_repository.LastStoredName}"));
            Assert.Equal([$"{DioceseFilePaths.StaffPhotoFolder}/old.png"], _files.Deleted);
        }

        [Fact]
        public async Task SavePhotoAsync_StaffMemberNotFound_RemovesTheNewFileAndReturnsNotFound()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 0 };

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task SavePhotoAsync_NoImage_ReturnsBadRequest()
        {
            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImageRequired, result.StatusMessage);
        }

        [Fact]
        public async Task SavePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SavePhotoAsync(new StaffPhotoDTO { Id = 5, Image = Image("p.png") })).StatusCode);
        }

        [Fact]
        public async Task SavePhotoAsync_RepositoryThrows_RemovesTheNewFileAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SavePhotoAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 1, PreviousFileName = "old.png" };
            _files.DeleteThrows = true;

            Assert.Equal(ErrorCodes.Success, (await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, Image = Image("p.png") })).StatusCode);
        }

        [Fact]
        public async Task SavePhotoAsync_FileStoreFails_ReturnsInternalServerError()
        {
            _files.SaveThrows = true;

            var result = await Service().SavePhotoAsync(new StaffPhotoDTO { Id = 5, Image = Image("p.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeletePhotoAsync_PhotoExists_ClearsItAndRemovesTheFile()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 1, PreviousFileName = "p.png" };
            _files.Files[$"{DioceseFilePaths.StaffPhotoFolder}/p.png"] = _png;

            var result = await Service().DeletePhotoAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeletePhotoAsync_NoPhoto_ReturnsNotFound()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 1 };

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_StaffMemberNotFound_ReturnsNotFound()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 0 };

            Assert.Equal(ErrorCodes.NotFound, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public async Task DeletePhotoAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.FileOutcome = new StaffFileOutcomeResult { Result = 1, PreviousFileName = "p.png" };
            _files.DeleteThrows = true;

            Assert.Equal(ErrorCodes.Success, (await Service().DeletePhotoAsync(5)).StatusCode);
        }

        [Fact]
        public void StatusMap_EveryStatus_HasAStatusAndAMessage()
        {
            foreach (var status in Enum.GetValues<StaffSaveStatus>())
            {
                var (statusCode, message) = StaffStatusMap.Describe(status, "Done.");

                Assert.NotEqual(ErrorCodes.InternalServerError, statusCode);
                Assert.False(string.IsNullOrWhiteSpace(message));
            }
        }
    }
}
