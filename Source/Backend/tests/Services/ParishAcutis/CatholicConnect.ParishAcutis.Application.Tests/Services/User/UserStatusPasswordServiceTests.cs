namespace CatholicConnect.ParishAcutis.Application.Tests.Services.User
{
    /// <summary>
    /// Tests for the status and password operations of <see cref="UserService"/>: every procedure outcome with its exact status code and message, the
    /// values passed to the repository, the signed-in check and the exception path.
    /// </summary>
    public class UserStatusPasswordServiceTests
    {
        private readonly FakeUserRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private UserService Service(UserContextData? user = null)
        {
            return new UserService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<UserService>.Instance);
        }

        [Theory]
        [InlineData(true, ParishAcutisMessages.UserActivated)]
        [InlineData(false, ParishAcutisMessages.UserDeactivated)]
        public async Task UpdateUserStatusAsync_Done_ReturnsTheStateMessageAndPassesTheValues(bool isActive, string message)
        {
            var result = await Service().UpdateUserStatusAsync(new UserStatusDTO { Id = 3, IsActive = isActive });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedId);
            Assert.Equal(isActive, _repository.ReceivedIsActive);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(UserSaveStatus.OwnStatusChange, ErrorCodes.Conflict, ParishAcutisMessages.UserOwnStatusChange)]
        [InlineData(UserSaveStatus.LastAdministrator, ErrorCodes.Conflict, ParishAcutisMessages.LastAdministrator)]
        [InlineData(UserSaveStatus.AdminRoleRestricted, ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted)]
        [InlineData(UserSaveStatus.EmailExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateUserStatusAsync_Refused_ReturnsTheTruth(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new UserSaveResult { Result = (int)status };

            var result = await Service().UpdateUserStatusAsync(new UserStatusDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_NoUser_ReturnsUnAuthorizedWithoutCallingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateUserStatusAsync(new UserStatusDTO { Id = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateUserStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateUserStatusAsync(new UserStatusDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ResetUserPasswordAsync_Done_ReturnsPasswordChangedAndPassesTheValues()
        {
            var result = await Service().ResetUserPasswordAsync(new UserPasswordDTO { Id = 3, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.UserPasswordChanged, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedId);
            Assert.Equal("N3w!Password", _repository.ReceivedPassword);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(UserSaveStatus.OwnPasswordReset, ErrorCodes.Conflict, ParishAcutisMessages.UserOwnPasswordReset)]
        [InlineData(UserSaveStatus.AdminRoleRestricted, ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted)]
        [InlineData(UserSaveStatus.LastAdministrator, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ResetUserPasswordAsync_Refused_ReturnsTheTruth(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new UserSaveResult { Result = (int)status };

            var result = await Service().ResetUserPasswordAsync(new UserPasswordDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ResetUserPasswordAsync_NoUser_ReturnsUnAuthorizedWithoutCallingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).ResetUserPasswordAsync(new UserPasswordDTO { Id = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ResetUserPasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ResetUserPasswordAsync(new UserPasswordDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateUserStatusAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ResetUserPasswordAsync(null!));
        }
    }
}
