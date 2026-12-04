namespace CatholicConnect.Event.Application.Tests.Services.Authentication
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
        private readonly FakeCfrLaunchClient _launch = new();
        private readonly FakeCfrLaunchRouter _router = new();

        private AuthenticationService Service(UserContextData? user = null)
        {
            return new AuthenticationService(_repository, _tokens, _launch, _router, user ?? TestUsers.SignedIn(), NullLogger<AuthenticationService>.Instance);
        }

        private static AccountLookupResult Account(bool isActive = true, bool isLocked = false, int roleId = 1)
        {
            return new AccountLookupResult
            {
                Account = new AccountCredentialResult { UserId = 7, DioceseId = 1, DioceseName = "Diocese", ParishId = 12, ParishName = "Parish", Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = roleId, RoleName = "Admin", IsActive = isActive, IsLocked = isLocked },
                Roles = [new RoleResult { RoleId = 1, RoleName = "Admin" }, new RoleResult { RoleId = 4, RoleName = "Pastor" }],
                Menu = [new MenuFeatureResult { FeatureId = 5, Title = "Events", RoutePath = "/events", AccessRight = 1 }]
            };
        }

        [Fact]
        public async Task SignInAsync_FiveWrongPasswords_LocksTheAddressEvenForTheRightPassword()
        {
            _repository.Lookup = Account();
            var service = Service(TestUsers.Anonymous());
            for (int attempt = 1; attempt < AuthenticationLimits.SignInMaxFailures; attempt++)
            {
                var failed = await service.SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });
                Assert.Equal(ErrorCodes.UnAuthorized, failed.StatusCode);
                Assert.Equal(EventMessages.SignInFailed, failed.StatusMessage);
            }

            var locking = await service.SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });
            var afterLock = await service.SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            string expected = string.Format(System.Globalization.CultureInfo.InvariantCulture, EventMessages.SignInLockedOut, "15 minutes");
            Assert.Equal(ErrorCodes.Forbidden, locking.StatusCode);
            Assert.Equal(expected, locking.StatusMessage);
            Assert.Equal(ErrorCodes.Forbidden, afterLock.StatusCode);
            Assert.Equal(expected, afterLock.StatusMessage);
            Assert.Null(afterLock.ResultData);
        }

        [Fact]
        public async Task SignInAsync_LockedUnknownEmail_AnswersLikeALockedAccountWithoutLookingTheAccountUp()
        {
            _repository.LockSeconds = 61;

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "nobody@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(string.Format(System.Globalization.CultureInfo.InvariantCulture, EventMessages.SignInLockedOut, "2 minutes"), result.StatusMessage);
            Assert.Null(_repository.SignInPassword);
        }

        [Fact]
        public async Task SignInAsync_RightPasswordAfterSomeFailures_ClearsTheCount()
        {
            _repository.Lookup = Account();
            var service = Service(TestUsers.Anonymous());
            await service.SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            var result = await service.SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(_repository.FailuresCleared);
            Assert.Equal(0, _repository.FailureCount);
        }

        [Fact]
        public async Task SignInAsync_UnknownEmail_ReturnsUnAuthorizedWithSignInFailed()
        {
            var result = await Service().SignInAsync(new SignInDTO { Email = "nobody@example.org", Password = Password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(EventMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_ReturnsTheSameMessageAsAnUnknownEmail()
        {
            _repository.Lookup = Account();

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(EventMessages.SignInFailed, result.StatusMessage);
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
            Assert.Equal(EventMessages.AccountDisabled, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_LockedAccount_ReturnsForbiddenWithAccountLocked()
        {
            _repository.Lookup = Account(isLocked: true);

            var result = await Service().SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(EventMessages.AccountLocked, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentials_ReturnsTokenAndSessionWithoutThePasswordCheck()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = " user@example.org ", Password = Password });

            Assert.Equal(Password, _repository.SignInPassword);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.SignedInSuccessfully, result.StatusMessage);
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
            Assert.Equal(EventMessages.RoleNotHeld, result.StatusMessage);
            Assert.Equal(9, _repository.RequestedRoleId);
        }

        [Fact]
        public async Task SwitchRoleAsync_HeldRole_ReturnsANewTokenForThatRole()
        {
            _repository.Lookup = Account(roleId: 4);

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.RoleChanged, result.StatusMessage);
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

            var result = await Service().CheckFeatureAccessAsync(EventFeature.Events, requiresWrite);

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(expected == ErrorCodes.Success ? ErrorMessages.Success : ErrorMessages.Forbidden, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).CheckFeatureAccessAsync(EventFeature.Events, false);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckFeatureAccessAsync(EventFeature.Events, false);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "Wrong!Passw0rd", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.CurrentPasswordIncorrect, result.StatusMessage);
            Assert.Equal(Password, _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_AccountWithoutPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();
            _repository.AccountPassword = null;

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.CurrentPasswordIncorrect, result.StatusMessage);
        }

        [Fact]
        public async Task ChangePasswordAsync_CorrectCurrentPassword_PassesBothPasswordsToTheDatabase()
        {
            _repository.Lookup = Account();
            var input = new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };

            var result = await Service().ChangePasswordAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.PasswordChanged, result.StatusMessage);
            Assert.Same(input, _repository.PasswordChange);
            Assert.Equal("N3w!Password", _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_Changed_EndsOlderTokensAndReturnsAFreshToken()
        {
            _repository.Lookup = Account();
            var before = DateTime.UtcNow.AddSeconds(-1);

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.NotNull(_repository.TokenCutoff);
            Assert.True(_repository.TokenCutoff >= before);
            Assert.Equal(0, _repository.TokenCutoff.Value.Ticks % TimeSpan.TicksPerSecond);
            var session = Assert.IsType<SignInResult>(result.ResultData);
            Assert.False(string.IsNullOrEmpty(session.Token));
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPassword_LeavesTheTokensAlone()
        {
            _repository.Lookup = Account();

            await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "Wrong!Passw0rd", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Null(_repository.TokenCutoff);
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

        [Fact]
        public async Task AuthenticateLaunchAsync_CodeRefusedByCfr_ReturnsUnAuthorizedWithLaunchFailed()
        {
            _launch.Answer = null;

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "bad" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(EventMessages.LaunchFailed, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoAccountForTheCfrEmail_ReturnsNotFound()
        {
            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(EventMessages.LaunchAccountNotFound, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_EmailLongerThanTheColumn_ReturnsNotFoundWithoutReadingTheDatabase()
        {
            _repository.Lookup = Account();
            _launch.Answer = new CfrLaunchExchangeResult { CfrUserId = Guid.NewGuid(), Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org", Token = "t", ProductId = Guid.NewGuid() };

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(_repository.SignInPassword);
        }

        [Theory]
        [InlineData(false, false, ErrorCodes.Forbidden)]
        [InlineData(true, true, ErrorCodes.Forbidden)]
        public async Task AuthenticateLaunchAsync_DisabledOrLockedAccount_ReturnsForbidden(bool isActive, bool isLocked, int expected)
        {
            _repository.Lookup = Account(isActive, isLocked);

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(isActive ? EventMessages.AccountLocked : EventMessages.AccountDisabled, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_MatchingAccount_ReturnsTokenSessionAndCfrValuesWithoutAPassword()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = " code " });

            Assert.Equal("code", Assert.Single(_launch.Codes));
            Assert.Equal(string.Empty, _repository.SignInPassword);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("token", data.Token);
            Assert.Equal(12, data.User.ParishId);
            Assert.Equal(2, data.Roles.Count);
            Assert.Single(data.Menu);
            Assert.Equal(_launch.Answer!.CfrUserId, data.CfrUserId);
            Assert.Equal("user@example.org", data.CfrEmail);
            Assert.Equal("cfr-token", data.CfrLaunchToken);
            Assert.Equal(_launch.Answer.ProductId, data.CfrProductId);
            Assert.Same(data.User, _tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_CfrExchangeThrows_ReturnsInternalServerError()
        {
            _launch.Throws = true;

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_MatchingAccount_AsksTheRouterWhereThePersonBelongsWithTheCfrToken()
        {
            _repository.Lookup = Account();

            await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            var (userId, app, exchange) = Assert.Single(_router.Launches);
            Assert.Equal(7, userId);
            Assert.Equal(EDApp.Event, app);
            Assert.Equal("cfr-token", exchange.Token);
            Assert.Equal("user@example.org", exchange.Email);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_PersonBelongsInTheOtherApp_ReturnsTheRedirectAndIssuesNothing()
        {
            _repository.Lookup = Account();
            _router.Redirect = "https://other.example.org/sso/authorization?code=next";

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("https://other.example.org/sso/authorization?code=next", data.RedirectUrl);
            Assert.Equal(string.Empty, data.Token);
            Assert.Null(_tokens.SignedAccount);
            Assert.Equal("cfr-token", data.CfrLaunchToken);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_PersonStays_ReturnsNoRedirect()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Null(Assert.IsType<LaunchSignInResult>(result.ResultData).RedirectUrl);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentials_RecordsTheAppForTheNextLaunch()
        {
            _repository.Lookup = Account();

            await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal((7, EDApp.Event), Assert.Single(_router.Recorded));
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_RecordsNothing()
        {
            _repository.Lookup = Account();

            await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Empty(_router.Recorded);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_TransferFromTheOtherApp_SignsInWithoutCfrAndRecordsThisApp()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Transfer = " hand-over " });

            Assert.Equal("hand-over", Assert.Single(_router.Redeemed));
            Assert.Empty(_launch.Codes);
            Assert.Empty(_router.Launches);
            Assert.Equal((7, EDApp.Event), Assert.Single(_router.Recorded));
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("token", data.Token);
            Assert.Null(data.RedirectUrl);
            Assert.Equal("cfr-token", data.CfrLaunchToken);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_TransferUnknownUsedOrExpired_ReturnsUnAuthorizedWithLaunchFailed()
        {
            _router.TransferAnswer = null;

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Transfer = "old" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(EventMessages.LaunchFailed, result.StatusMessage);
            Assert.Empty(_router.Recorded);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_TransferForAnAccountWithoutAccessHere_ReturnsNotFound()
        {
            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Transfer = "hand-over" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_router.Recorded);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AuthenticateLaunchAsync_NoEventAccessButTheOtherAppHasOne_HandsOverInsteadOfRefusing(bool accountMissing)
        {
            _repository.Lookup = accountMissing ? new AccountLookupResult() : Account(isActive: false);
            _router.HandOver = "https://donor.example.org/sso/authorization?transfer=abc";

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("https://donor.example.org/sso/authorization?transfer=abc", data.RedirectUrl);
            Assert.Equal(EDApp.Event, Assert.Single(_router.HandOvers));
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoEventAccessAndNoHandOver_StillRefuses()
        {
            _repository.Lookup = Account(isActive: false);

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(EventMessages.AccountDisabled, result.StatusMessage);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_TransferWithoutAccessHere_IsRefusedAndNeverHandedBack()
        {
            _repository.Lookup = Account(isActive: false);
            _router.HandOver = "https://donor.example.org/sso/authorization?transfer=abc";

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Transfer = "hand-over" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Empty(_router.HandOvers);
        }
    }
}
