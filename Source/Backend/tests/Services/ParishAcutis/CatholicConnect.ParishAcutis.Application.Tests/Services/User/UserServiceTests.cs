namespace CatholicConnect.ParishAcutis.Application.Tests.Services.User
{
    /// <summary>
    /// Tests for <see cref="UserService"/>: every outcome of the list, read, add, update, delete, role and photo operations with its exact status
    /// code and message, the password passed to the database, the photo files and the exception path.
    /// </summary>
    public class UserServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private readonly FakeUserRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private UserService Service(UserContextData? user = null)
        {
            return new UserService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<UserService>.Instance);
        }

        private static FormFile Photo(string name = "me.png")
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", name);
        }

        [Fact]
        public async Task GetUserListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<UserBaseResult> { Items = [new UserBaseResult { UserId = 3 }], TotalCount = 1 };

            var result = await Service().GetUserListAsync(new UserQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetUserListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetUserListAsync(new UserQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetUserListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetUserListAsync(new UserQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetUserByIdAsync_Found_ReturnsSuccess()
        {
            _repository.User = new UserResult { UserId = 3 };

            var result = await Service().GetUserByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.User, result.ResultData);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetUserByIdAsync_NotFound_ReturnsNotFoundWithNoRecordFound()
        {
            var result = await Service().GetUserByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetUserByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetUserByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetUserByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetUserByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRoleListAsync_Roles_ReturnsSuccessWithTheRoles()
        {
            _repository.Roles = [new RoleResult { RoleId = 36, RoleName = "Acutis Admin" }];

            var result = await Service().GetRoleListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Roles, result.ResultData);
        }

        [Fact]
        public async Task GetRoleListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetRoleListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetUserPhotoAsync_PngPhoto_ReturnsTheFileWithItsContentType()
        {
            _repository.PhotoFileName = "abc.png";
            _files.Files["Users/Photos/abc.png"] = _png;

            var result = await Service().GetUserPhotoAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(_png, file.Content);
            Assert.Equal(UserFilePaths.PngContentType, file.ContentType);
        }

        [Fact]
        public async Task GetUserPhotoAsync_JpegPhoto_ReturnsImageJpeg()
        {
            _repository.PhotoFileName = "abc.jpg";
            _files.Files["Users/Photos/abc.jpg"] = [0xFF, 0xD8, 0xFF];

            var result = await Service().GetUserPhotoAsync(3);

            Assert.Equal(UserFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetUserPhotoAsync_NoPhotoName_ReturnsNotFound()
        {
            var result = await Service().GetUserPhotoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetUserPhotoAsync_FileMissingFromTheFolder_ReturnsNotFound()
        {
            _repository.PhotoFileName = "gone.png";

            var result = await Service().GetUserPhotoAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetUserPhotoAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetUserPhotoAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetUserPhotoAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetUserPhotoAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddUserAsync_Saved_ReturnsCreatedWithTheNewIdAndPassesThePasswordToTheDatabase()
        {
            _repository.Outcome = new UserSaveResult { Result = 12 };

            var result = await Service().AddUserAsync(new UserDTO { Password = "Str0ng!Pass" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Equal("Str0ng!Pass", _repository.ReceivedPassword);
            Assert.Null(_repository.ReceivedPhotoFileName);
        }

        [Fact]
        public async Task AddUserAsync_WithPhoto_StoresTheFileUnderAServerChosenName()
        {
            _repository.Outcome = new UserSaveResult { Result = 12 };

            await Service().AddUserAsync(new UserDTO { Password = "Str0ng!Pass", Photo = Photo("My Holiday.PNG") });

            string name = Assert.IsType<string>(_repository.ReceivedPhotoFileName);
            Assert.EndsWith(".png", name, StringComparison.Ordinal);
            Assert.DoesNotContain("Holiday", name, StringComparison.Ordinal);
            Assert.Equal(_png, _files.Files[$"{UserFilePaths.PhotoFolder}/{name}"]);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(UserSaveStatus.EmailExists, ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists)]
        [InlineData(UserSaveStatus.InvalidRole, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.UserRoleInvalid)]
        [InlineData(UserSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData(UserSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData(UserSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired)]
        [InlineData(UserSaveStatus.AdminRoleRestricted, ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted)]
        public async Task AddUserAsync_Refused_ReturnsTheRuleAndRemovesTheStoredPhoto(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new UserSaveResult { Result = (int)status };

            var result = await Service().AddUserAsync(new UserDTO { Password = "Str0ng!Pass", Photo = Photo() });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddUserAsync_NoUser_ReturnsUnAuthorizedAndStoresNothing()
        {
            var result = await Service(TestUsers.Anonymous()).AddUserAsync(new UserDTO { Password = "Str0ng!Pass", Photo = Photo() });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddUserAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheStoredPhoto()
        {
            _repository.Throws = true;

            var result = await Service().AddUserAsync(new UserDTO { Password = "Str0ng!Pass", Photo = Photo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddUserAsync_FileStoreThrows_ReturnsInternalServerErrorWithoutCallingTheRepository()
        {
            _files.SaveThrows = true;

            var result = await Service().AddUserAsync(new UserDTO { Password = "Str0ng!Pass", Photo = Photo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddUserAsync_PhotoCleanupFails_StillReportsTheRefusal()
        {
            _repository.Outcome = new UserSaveResult { Result = (int)UserSaveStatus.EmailExists };
            _files.DeleteThrows = true;

            var result = await Service().AddUserAsync(new UserDTO { Password = "Str0ng!Pass", Photo = Photo() });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task UpdateUserAsync_Done_ReturnsUpdatedSuccessfullyAndRemovesTheReplacedPhoto()
        {
            _files.Files["Users/Photos/old.png"] = _png;
            _repository.Outcome = new UserSaveResult { Result = (int)UserSaveStatus.Done, PreviousPhotoFileName = "old.png" };

            var result = await Service().UpdateUserAsync(new UserUpdateDTO { Id = 3, Photo = Photo() });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(["Users/Photos/old.png"], _files.Deleted);
            Assert.Single(_files.Files);
            Assert.NotNull(_repository.ReceivedPhotoFileName);
        }

        [Fact]
        public async Task UpdateUserAsync_DoneWithoutPhotoChange_RemovesNothing()
        {
            _repository.Outcome = new UserSaveResult { Result = (int)UserSaveStatus.Done };

            var result = await Service().UpdateUserAsync(new UserUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
            Assert.Null(_repository.ReceivedPhotoFileName);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(UserSaveStatus.EmailExists, ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists)]
        [InlineData(UserSaveStatus.LastAdministrator, ErrorCodes.Conflict, ParishAcutisMessages.LastAdministrator)]
        [InlineData(UserSaveStatus.InvalidRole, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.UserRoleInvalid)]
        [InlineData(UserSaveStatus.InvalidCountry, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid)]
        [InlineData(UserSaveStatus.InvalidState, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry)]
        [InlineData(UserSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired)]
        [InlineData(UserSaveStatus.SelfDelete, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(UserSaveStatus.AdminRoleRestricted, ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted)]
        [InlineData(UserSaveStatus.OwnRoleChange, ErrorCodes.Forbidden, ParishAcutisMessages.OwnRoleChangeForbidden)]
        public async Task UpdateUserAsync_Refused_ReturnsTheRuleAndRemovesTheNewPhoto(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new UserSaveResult { Result = (int)status, PreviousPhotoFileName = "old.png" };

            var result = await Service().UpdateUserAsync(new UserUpdateDTO { Id = 3, Photo = Photo() });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.DoesNotContain("Users/Photos/old.png", _files.Deleted);
        }

        [Fact]
        public async Task UpdateUserAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateUserAsync(new UserUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateUserAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewPhoto()
        {
            _repository.Throws = true;

            var result = await Service().UpdateUserAsync(new UserUpdateDTO { Id = 3, Photo = Photo() });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteUserAsync_Done_ReturnsDeletedSuccessfullyAndRemovesThePhoto()
        {
            _files.Files["Users/Photos/old.png"] = _png;
            _repository.Outcome = new UserSaveResult { Result = (int)UserSaveStatus.Done, PreviousPhotoFileName = "old.png" };

            var result = await Service().DeleteUserAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(UserSaveStatus.SelfDelete, ErrorCodes.Conflict, ParishAcutisMessages.UserSelfDelete)]
        [InlineData(UserSaveStatus.AdminRoleRestricted, ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted)]
        [InlineData(UserSaveStatus.LastAdministrator, ErrorCodes.Conflict, ParishAcutisMessages.LastAdministrator)]
        [InlineData(UserSaveStatus.EmailExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteUserAsync_Refused_ReturnsTheTruthAndKeepsThePhoto(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new UserSaveResult { Result = (int)status, PreviousPhotoFileName = "old.png" };

            var result = await Service().DeleteUserAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteUserAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteUserAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteUserAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteUserAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteUserAsync_PhotoCleanupFails_StillReportsTheDelete()
        {
            _repository.Outcome = new UserSaveResult { Result = (int)UserSaveStatus.Done, PreviousPhotoFileName = "old.png" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteUserAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetUserListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddUserAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateUserAsync(null!));
        }
    }
}
