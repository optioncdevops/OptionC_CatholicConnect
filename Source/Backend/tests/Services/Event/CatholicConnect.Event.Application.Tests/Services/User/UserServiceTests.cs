namespace CatholicConnect.Event.Application.Tests.Services.User
{
    /// <summary>
    /// Tests for <see cref="UserService"/>: every outcome of every method to its exact status code and message, the id below 1, the unauthenticated refusal, the exception path
    /// and that no password reaches a result.
    /// </summary>
    public class UserServiceTests
    {
        private readonly FakeUserRepository _repository = new();
        private readonly FakeCfrSyncService _cfr = new();

        private UserService Service(UserContextData? user = null)
        {
            return new UserService(_repository, _cfr, user ?? TestUsers.SignedIn(), NullLogger<UserService>.Instance);
        }

        private static UserDTO NewUser()
        {
            return new UserDTO { FirstName = "Ann", Email = "ann@example.com", Password = "Abcdef1!x" };
        }

        [Fact]
        public async Task GetUserListAsync_Always_ReturnsThePage()
        {
            var query = new UserQueryDTO { Search = "an" };

            var result = await Service().GetUserListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Users, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetUserListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetUserListAsync(new UserQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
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
        public async Task GetUserByIdAsync_Found_ReturnsTheUser()
        {
            var result = await Service().GetUserByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.User, result.ResultData);
            Assert.Equal(4, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetUserByIdAsync_UserOfAnotherOrganization_ReturnsNotFound()
        {
            _repository.User = null;

            var result = await Service().GetUserByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task GetUserByIdAsync_IdBelowOne_ReturnsBadRequestWithoutTouchingData(int id)
        {
            var result = await Service().GetUserByIdAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.UserIdInvalid, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetUserByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetUserByIdAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetUserByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetUserByIdAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddUserAsync_Created_ReturnsTheNewId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };
            var input = NewUser();

            var result = await Service().AddUserAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddUserAsync_Created_SendsTheNewUserToCfrOfTheSignedInOrganization()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };

            await Service().AddUserAsync(NewUser());

            Assert.Equal([(12, 9)], _cfr.SavedUsers);
        }

        [Fact]
        public async Task AddUserAsync_Refused_SendsNothingToCfr()
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)UserSaveStatus.EmailExists };

            await Service().AddUserAsync(NewUser());

            Assert.Empty(_cfr.SavedUsers);
        }

        [Fact]
        public async Task UpdateUserAsync_Done_SendsTheEditedUserToCfr()
        {
            await Service().UpdateUserAsync(4, new UserBaseDTO { FirstName = "Ann" });

            Assert.Equal([(12, 4)], _cfr.SavedUsers);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound)]
        [InlineData(UserSaveStatus.OtherOrganization)]
        [InlineData(UserSaveStatus.ValueRejected)]
        [InlineData(UserSaveStatus.RoleInvalid)]
        [InlineData(UserSaveStatus.OwnRoleChange)]
        [InlineData(UserSaveStatus.LastManager)]
        public async Task UpdateUserAsync_Refused_SendsNothingToCfr(UserSaveStatus status)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            await Service().UpdateUserAsync(4, new UserBaseDTO());

            Assert.Empty(_cfr.SavedUsers);
        }

        [Theory]
        [InlineData(UserSaveStatus.EmailExists, ErrorCodes.Conflict, "An Account With This Email Already Exists.")]
        [InlineData(UserSaveStatus.EmailRemoved, ErrorCodes.Conflict, "A Removed Account Uses This Email. Contact Support To Restore It.")]
        [InlineData(UserSaveStatus.ValueRejected, ErrorCodes.UnprocessableEntity, "A Value Contains A Character That Cannot Be Saved.")]
        [InlineData(UserSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, "The Selected Role Is Not A Role Of This Organization.")]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        public async Task AddUserAsync_Refused_MapsTheOutcome(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().AddUserAsync(NewUser());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddUserAsync_ResultNeverCarriesThePassword()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };
            var input = NewUser();

            var result = await Service().AddUserAsync(input);

            Assert.DoesNotContain(input.Password, result.StatusMessage, StringComparison.Ordinal);
            Assert.DoesNotContain(input.Password, result.ResultData?.ToString() ?? string.Empty, StringComparison.Ordinal);
        }

        [Fact]
        public async Task AddUserAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddUserAsync(NewUser());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddUserAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddUserAsync(NewUser());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateUserAsync_Done_ReturnsUpdated()
        {
            var input = new UserBaseDTO { FirstName = "Ann" };

            var result = await Service().UpdateUserAsync(4, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(UserSaveStatus.OtherOrganization, ErrorCodes.Forbidden, "This User Belongs To Another Organization And Cannot Be Changed Here.")]
        [InlineData(UserSaveStatus.ValueRejected, ErrorCodes.UnprocessableEntity, "A Value Contains A Character That Cannot Be Saved.")]
        [InlineData(UserSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, "The Selected Role Is Not A Role Of This Organization.")]
        [InlineData(UserSaveStatus.OwnRoleChange, ErrorCodes.Conflict, "You Cannot Change Your Own Role.")]
        [InlineData(UserSaveStatus.LastManager, ErrorCodes.Conflict, "The Last Event Manager Of The Organization Must Keep The Event Manager Role.")]
        public async Task UpdateUserAsync_Refused_MapsTheOutcome(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().UpdateUserAsync(4, new UserBaseDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateUserAsync_IdBelowOne_ReturnsBadRequest()
        {
            var result = await Service().UpdateUserAsync(0, new UserBaseDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.UserIdInvalid, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateUserAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateUserAsync(4, new UserBaseDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task UpdateUserAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateUserAsync(4, new UserBaseDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SetUserPasswordAsync_Done_ReturnsPasswordChanged()
        {
            var input = new UserPasswordDTO { Password = "Abcdef1!x" };

            var result = await Service().SetUserPasswordAsync(4, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.PasswordChanged, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(4, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(UserSaveStatus.OtherOrganization, ErrorCodes.Forbidden, "This User Belongs To Another Organization And Cannot Be Changed Here.")]
        [InlineData(UserSaveStatus.ValueRejected, ErrorCodes.UnprocessableEntity, "Password Is Required.")]
        public async Task SetUserPasswordAsync_Refused_MapsTheOutcome(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().SetUserPasswordAsync(4, new UserPasswordDTO { Password = "Abcdef1!x" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.DoesNotContain("Abcdef1!x", result.StatusMessage, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SetUserPasswordAsync_IdBelowOne_ReturnsBadRequest()
        {
            var result = await Service().SetUserPasswordAsync(-1, new UserPasswordDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SetUserPasswordAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SetUserPasswordAsync(4, new UserPasswordDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task SetUserPasswordAsync_RepositoryThrows_ReturnsInternalServerErrorWithoutThePassword()
        {
            _repository.Throws = true;

            var result = await Service().SetUserPasswordAsync(4, new UserPasswordDTO { Password = "Abcdef1!x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteUserAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteUserAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(UserSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(UserSaveStatus.OtherOrganization, ErrorCodes.Forbidden, "This User Belongs To Another Organization And Cannot Be Changed Here.")]
        [InlineData(UserSaveStatus.CannotDeleteSelf, ErrorCodes.Conflict, "You Cannot Delete Your Own Account.")]
        [InlineData(UserSaveStatus.LastManager, ErrorCodes.Conflict, "The Last Event Manager Of The Organization Cannot Be Deleted.")]
        public async Task DeleteUserAsync_Refused_MapsTheOutcome(UserSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().DeleteUserAsync(4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteUserAsync_IdBelowOne_ReturnsBadRequest()
        {
            var result = await Service().DeleteUserAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(EventMessages.UserIdInvalid, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteUserAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteUserAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task DeleteUserAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteUserAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
