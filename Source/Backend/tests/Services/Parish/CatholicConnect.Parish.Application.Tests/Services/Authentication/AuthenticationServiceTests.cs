namespace CatholicConnect.Parish.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService"/>: sign-in, role switch, session, access check and password change, with the exact
    /// status code and message of every outcome.
    /// </summary>
    public class AuthenticationServiceTests
    {
        private const string Password = "Corr3ct!Password";

        private readonly FakeAuthenticationRepository _repository = new() { AccountPassword = Password };
        private readonly FakeJwtTokenGenerator _tokens = new();

        private AuthenticationService Service(UserContextData? user = null)
        {
            return new AuthenticationService(_repository, _tokens, user ?? TestUsers.SignedIn(), NullLogger<AuthenticationService>.Instance);
        }

        private static AccountLookupResult Account(bool isActive = true, bool isLocked = false, int roleId = 1, int parishId = 12)
        {
            return new AccountLookupResult
            {
                Account = new AccountCredentialResult { UserId = 7, DioceseId = 1, DioceseName = "Diocese", ParishId = parishId, ParishName = "Parish", Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = roleId, RoleName = "Admin", IsActive = isActive, IsLocked = isLocked },
                Roles = [new RoleResult { RoleId = 1, RoleName = "Admin" }, new RoleResult { RoleId = 4, RoleName = "Bishop" }],
                Menu = [new MenuFeatureResult { FeatureId = 5, Title = "Families", RoutePath = "/families", AccessRight = 1 }]
            };
        }

        [Fact]
        public async Task SignInAsync_UnknownEmail_ReturnsUnAuthorizedWithSignInFailed()
        {
            var result = await Service().SignInAsync(new SignInDTO { Email = "nobody@example.org", Password = Password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_ReturnsTheSameMessageAsAnUnknownEmail()
        {
            _repository.Lookup = Account();

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ParishMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_AccountWithoutPassword_ReturnsUnAuthorized()
        {
            _repository.Lookup = Account();
            _repository.AccountPassword = null;

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task SignInAsync_DisabledAccount_ReturnsForbiddenWithAccountDisabled()
        {
            _repository.Lookup = Account(isActive: false);

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.AccountDisabled, result.StatusMessage);
        }

        /// <summary>A member under 18 (not active for the sign-in, with IsUnderAge) is told the reason and gets no token.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SignInAsync_MemberUnder18_ReturnsForbiddenWithAccountUnderAge()
        {
            _repository.Lookup = Account(isActive: false);
            _repository.Lookup.Account!.IsUnderAge = true;

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.AccountUnderAge, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SignInAsync_LockedAccount_ReturnsForbiddenWithAccountLocked()
        {
            _repository.Lookup = Account(isLocked: true);

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.AccountLocked, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentials_ReturnsTokenAndSessionWithoutThePasswordCheck()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = " user@example.org ", Password = Password });

            Assert.Equal(Password, _repository.SignInPassword);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("token", data.Token);
            Assert.IsNotType<AccountCredentialResult>(data.User);
            Assert.Equal(1, data.User.DioceseId);
            Assert.Equal(12, data.User.ParishId);
            Assert.Equal(2, data.Roles.Count);
            Assert.Single(data.Menu);
            Assert.Same(data.User, _tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>A locked address is refused before the password is checked, with the time left in minutes, even with the right password.</summary>
        /// <param name="seconds">The seconds left.</param>
        /// <param name="text">The time in the message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(900, "15 minutes")]
        [InlineData(61, "2 minutes")]
        public async Task SignInAsync_LockedAddress_ReturnsForbiddenWithoutCheckingThePassword(int seconds, string text)
        {
            _repository.Lookup = Account();
            _repository.LockSeconds = seconds;

            var result = await Service().SignInAsync(new SignInDTO { Email = " user@example.org ", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal($"Too many failed sign-in attempts. Try again in {text}.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.SignInPassword);
            Assert.Equal([("attempt", "user@example.org")], _repository.ThrottleCalls);
        }

        /// <summary>A wrong password and an unknown e-mail are both counted as an attempt of the address.</summary>
        /// <param name="known">True when the address has an account.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task SignInAsync_WrongPasswordOrUnknownEmail_CountsTheFailure(bool known)
        {
            _repository.Lookup = known ? Account() : new AccountLookupResult();

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal([("attempt", "user@example.org"), ("read", "user@example.org")], _repository.ThrottleCalls);
        }

        /// <summary>The failure that reaches the limit already answers the lock.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SignInAsync_FailureReachesTheLimit_ReturnsForbiddenWithTheTimeLeft()
        {
            _repository.Lookup = Account();
            _repository.LockSecondsAfterFailure = 900;

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal("Too many failed sign-in attempts. Try again in 15 minutes.", result.StatusMessage);
        }

        /// <summary>A successful sign-in forgets the failures; a disabled account does not.</summary>
        /// <param name="isActive">True when the account is active.</param>
        /// <param name="lastCall">The last call of the sign-in limit.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(true, "clear")]
        [InlineData(false, "attempt")]
        public async Task SignInAsync_RightPassword_ClearsTheFailuresOnlyWhenSignedIn(bool isActive, string lastCall)
        {
            _repository.Lookup = Account(isActive: isActive);

            await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(lastCall, _repository.ThrottleCalls[^1].Call);
        }

        /// <summary>The three repository calls of the sign-in limit send their ActionId and the address; only the attempt sends the limits.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SignInLimit_SendsTheActionTheAddressAndTheLimits()
        {
            var handler = new RecordingDapperHandler();
            var repository = new AuthenticationRepository(handler, TestUsers.Anonymous());

            await repository.BeginSignInAttemptAsync("user@example.org");
            await repository.GetSignInLockSecondsAsync("user@example.org");
            await repository.ClearSignInFailuresAsync("user@example.org");

            Assert.Equal([1, 2, 3], handler.Calls.Select(call => call.Parameters.Get<int>(Params.Common.ActionId)));
            Assert.All(handler.Calls, call => Assert.Equal("user@example.org", call.Parameters.Get<string>(Params.Common.Email)));
            Assert.Equal(AuthenticationLimits.SignInMaxFailures, handler.Calls[0].Parameters.Get<int>(Params.Authentication.MaxFailures));
            Assert.Equal(AuthenticationLimits.SignInWindowMinutes, handler.Calls[0].Parameters.Get<int>(Params.Authentication.WindowMinutes));
            Assert.Equal(AuthenticationLimits.SignInLockMinutes, handler.Calls[0].Parameters.Get<int>(Params.Authentication.LockMinutes));
        }

        [Fact]
        public async Task SwitchRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SwitchRoleAsync(new SwitchRoleDTO { RoleId = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task SwitchRoleAsync_RoleNotHeld_ReturnsForbiddenWithRoleNotHeld()
        {
            _repository.Lookup = Account(roleId: 1);

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 9 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.RoleNotHeld, result.StatusMessage);
            Assert.Equal(9, _repository.RequestedRoleId);
        }

        [Fact]
        public async Task SwitchRoleAsync_HeldRole_ReturnsANewTokenForThatRole()
        {
            _repository.Lookup = Account(roleId: 4);

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.RoleChanged, result.StatusMessage);
            Assert.Equal(4, Assert.IsType<SignInResult>(result.ResultData).User.RoleId);
        }

        [Fact]
        public async Task SwitchRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SwitchRoleAsync_StaysInTheTokensParish()
        {
            _repository.Lookup = Account(roleId: 4);

            await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 4 });

            Assert.Equal(12, _repository.RequestedParishId);
        }

        [Fact]
        public async Task SwitchParishAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheAccount()
        {
            var result = await Service(TestUsers.Anonymous()).SwitchParishAsync(new SwitchParishDTO { ParishId = 15 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.RequestedParishId);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task SwitchParishAsync_DisabledOrLockedAccount_ReturnsUnAuthorized(bool isActive, bool isLocked)
        {
            _repository.Lookup = Account(isActive, isLocked, parishId: 15);

            var result = await Service().SwitchParishAsync(new SwitchParishDTO { ParishId = 15 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task SwitchParishAsync_ParishOutsideTheCluster_ReturnsForbiddenWithoutAToken()
        {
            _repository.Lookup = Account(parishId: 12);

            var result = await Service().SwitchParishAsync(new SwitchParishDTO { ParishId = 99 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.ParishNotInCluster, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(99, _repository.RequestedParishId);
        }

        [Fact]
        public async Task SwitchParishAsync_ParishOfTheCluster_ReturnsANewTokenForThatParishKeepingTheRole()
        {
            _repository.Lookup = Account(parishId: 15);

            var result = await Service().SwitchParishAsync(new SwitchParishDTO { ParishId = 15 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ParishChanged, result.StatusMessage);
            var session = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal(15, session.User.ParishId);
            Assert.False(string.IsNullOrEmpty(session.Token));
            Assert.Equal(1, _repository.RequestedRoleId);
            Assert.Equal(7, _repository.RequestedUserId);
        }

        [Fact]
        public async Task SwitchParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SwitchParishAsync(new SwitchParishDTO { ParishId = 15 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSessionAsync_TokensParishNoLongerAllowed_ReturnsUnAuthorized()
        {
            _repository.Lookup = Account(parishId: 12);

            var result = await Service(new UserContextData { UserId = 7, DioceseId = 1, ParishId = 15, RoleId = 1 }).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(15, _repository.RequestedParishId);
        }

        [Fact]
        public async Task GetSessionAsync_ActiveAccount_ReturnsTheSession()
        {
            _repository.Lookup = Account();

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.IsType<SessionResult>(result.ResultData);
            Assert.Equal(1, _repository.RequestedRoleId);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task GetSessionAsync_DisabledOrLockedAccount_ReturnsUnAuthorized(bool isActive, bool isLocked)
        {
            _repository.Lookup = Account(isActive, isLocked);

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetSessionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, false, ErrorCodes.Success)]
        [InlineData(1, true, ErrorCodes.Success)]
        [InlineData(2, false, ErrorCodes.Success)]
        [InlineData(2, true, ErrorCodes.Forbidden)]
        [InlineData(0, false, ErrorCodes.Forbidden)]
        public async Task CheckFeatureAccessAsync_Right_AllowsOrForbids(int accessRight, bool requiresWrite, int expected)
        {
            _repository.AccessRight = accessRight;

            var result = await Service().CheckFeatureAccessAsync(ParishFeature.Families, requiresWrite);

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(expected == ErrorCodes.Success ? ErrorMessages.Success : ErrorMessages.Forbidden, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).CheckFeatureAccessAsync(ParishFeature.Families, false);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckFeatureAccessAsync(ParishFeature.Families, false);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "Wrong!Passw0rd", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.CurrentPasswordIncorrect, result.StatusMessage);
            Assert.Equal(Password, _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_AccountWithoutPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();
            _repository.AccountPassword = null;

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.CurrentPasswordIncorrect, result.StatusMessage);
        }

        [Fact]
        public async Task ChangePasswordAsync_CorrectCurrentPassword_PassesBothPasswordsToTheDatabase()
        {
            _repository.Lookup = Account();
            var input = new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };

            var result = await Service().ChangePasswordAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.PasswordChanged, result.StatusMessage);
            Assert.Same(input, _repository.PasswordChange);
            Assert.Equal("N3w!Password", _repository.AccountPassword);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task ChangePasswordAsync_DisabledOrLockedAccount_ReturnsUnAuthorizedWithoutChanging(bool isActive, bool isLocked)
        {
            _repository.Lookup = Account(isActive, isLocked);

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.PasswordChange);
        }

        [Fact]
        public async Task ChangePasswordAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task ChangePasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
