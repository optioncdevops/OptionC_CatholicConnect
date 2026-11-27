namespace CatholicConnect.Donor.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService"/>: sign-in, organisation choice, role switch, session, role check and password change,
    /// with the exact status code and message of every outcome.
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
            return new AuthenticationService(_repository, _tokens, _launch, _router, user ?? TestUsers.Admin(), NullLogger<AuthenticationService>.Instance);
        }

        private static AccountLookupResult Account(int roleId = 2, int organizationId = 1047, bool isDeactivated = false, bool canSignIn = true, bool requiresOrganization = false)
        {
            return new AccountLookupResult
            {
                Account = new AccountCredentialResult { UserId = 7, Email = "user@example.org", FirstName = "First", LastName = "Last", RoleId = roleId, RoleName = "Admin", OrganizationId = organizationId, OrganizationName = "Organization", IsDeactivated = isDeactivated, CanSignIn = canSignIn, RequiresOrganization = requiresOrganization },
                Roles = [new RoleResult { RoleId = 2, RoleName = "Admin" }, new RoleResult { RoleId = 3, RoleName = "Donor" }],
                Organizations = requiresOrganization ? [new OrganizationResult { OrganizationId = 1047, OrganizationName = "One" }, new OrganizationResult { OrganizationId = 1048, OrganizationName = "Two" }] : [],
                Menu = requiresOrganization ? [] : [new MenuFeatureResult { FeatureId = 201, Title = "Home", Kind = 1, RoutePath = "/dashboard", AccessRight = 2 }]
            };
        }

        [Fact]
        public async Task SignInAsync_UnknownEmail_ReturnsUnAuthorizedWithSignInFailed()
        {
            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "nobody@example.org", Password = Password });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(DonorMessages.SignInFailed, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_ReturnsTheSameMessageAsAnUnknownEmail()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = "Wrong!Passw0rd" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(DonorMessages.SignInFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_DeactivatedAccountRightPassword_ReturnsForbiddenWithTheLegacyText()
        {
            _repository.Lookup = Account(isDeactivated: true, canSignIn: false);

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.AccountDeactivated, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_NoActiveLicence_ReturnsForbiddenWithLicenceInactive()
        {
            _repository.Lookup = Account(roleId: 0, organizationId: 0, canSignIn: false);

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.LicenceInactive, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_ValidCredentials_ReturnsTokenAndSessionWithoutThePasswordCheck()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = " user@example.org ", Password = Password });

            Assert.Equal("user@example.org", _repository.SignInEmail);
            Assert.Equal(Password, _repository.SignInPassword);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("token", data.Token);
            Assert.IsNotType<AccountCredentialResult>(data.User);
            Assert.Equal(1047, data.User.OrganizationId);
            Assert.Equal(2, data.Roles.Count);
            Assert.Single(data.Menu);
            Assert.Empty(data.Organizations);
            Assert.False(data.RequiresOrganization);
            Assert.Same(data.User, _tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_AdminOfSeveralOrganizations_ReturnsTheChooserAndATokenWithoutOrganization()
        {
            _repository.Lookup = Account(organizationId: 0, requiresOrganization: true);

            var result = await Service(TestUsers.Anonymous()).SignInAsync(new SignInDTO { Email = "user@example.org", Password = Password });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.ChooseOrganization, result.StatusMessage);
            var data = Assert.IsType<SignInResult>(result.ResultData);
            Assert.True(data.RequiresOrganization);
            Assert.Equal(2, data.Organizations.Count);
            Assert.Empty(data.Menu);
            Assert.Equal(0, Assert.IsType<AccountBaseResult>(_tokens.SignedAccount).OrganizationId);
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
        public async Task SelectOrganizationAsync_AdminOrganization_ReturnsANewTokenForIt()
        {
            _repository.Lookup = Account(organizationId: 1048);

            var result = await Service(new UserContextData { UserId = 7, RoleId = 2 }).SelectOrganizationAsync(new SelectOrganizationDTO { OrganizationId = 1048 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.OrganizationSelected, result.StatusMessage);
            Assert.Equal(1048, _repository.RequestedOrganizationId);
            Assert.Equal((int)DonorRole.Admin, _repository.RequestedRoleId);
            Assert.Equal(1048, Assert.IsType<AccountBaseResult>(_tokens.SignedAccount).OrganizationId);
        }

        [Fact]
        public async Task SelectOrganizationAsync_NotAnAdminOrganization_ReturnsForbidden()
        {
            _repository.Lookup = Account(organizationId: 1047);

            var result = await Service().SelectOrganizationAsync(new SelectOrganizationDTO { OrganizationId = 9999 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.OrganizationNotAllowed, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SelectOrganizationAsync_UserIsOnlyADonor_ReturnsForbidden()
        {
            _repository.Lookup = Account(roleId: 3, organizationId: 1047);

            var result = await Service().SelectOrganizationAsync(new SelectOrganizationDTO { OrganizationId = 1047 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.OrganizationNotAllowed, result.StatusMessage);
        }

        [Fact]
        public async Task SelectOrganizationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SelectOrganizationAsync(new SelectOrganizationDTO { OrganizationId = 1047 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task SelectOrganizationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SelectOrganizationAsync(new SelectOrganizationDTO { OrganizationId = 1047 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SwitchRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SwitchRoleAsync(new SwitchRoleDTO { RoleId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task SwitchRoleAsync_RoleNotHeld_ReturnsForbiddenWithRoleNotHeld()
        {
            _repository.Lookup = Account(roleId: 2);

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 1 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.RoleNotHeld, result.StatusMessage);
            Assert.Equal(1, _repository.RequestedRoleId);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SwitchRoleAsync_HeldRole_ReturnsANewTokenForThatRoleAndKeepsTheTokenOrganization()
        {
            _repository.Lookup = Account(roleId: 3);

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.RoleChanged, result.StatusMessage);
            Assert.Equal(1047, _repository.RequestedOrganizationId);
            Assert.Equal(3, Assert.IsType<SignInResult>(result.ResultData).User.RoleId);
        }

        [Fact]
        public async Task SwitchRoleAsync_DeactivatedAccount_ReturnsUnAuthorized()
        {
            _repository.Lookup = Account(isDeactivated: true);

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task SwitchRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SwitchRoleAsync(new SwitchRoleDTO { RoleId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetSessionAsync_ActiveAccountSameRoleAndOrganization_ReturnsTheSession()
        {
            _repository.Lookup = Account();

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var session = Assert.IsType<SessionResult>(result.ResultData);
            Assert.Single(session.Menu);
            Assert.Equal(2, _repository.RequestedRoleId);
            Assert.Equal(1047, _repository.RequestedOrganizationId);
        }

        [Theory]
        [InlineData(2, 1048, false, true)]
        [InlineData(3, 1047, false, true)]
        [InlineData(2, 1047, true, true)]
        [InlineData(2, 1047, false, false)]
        public async Task GetSessionAsync_AccountNoLongerMatchesTheToken_ReturnsUnAuthorized(int roleId, int organizationId, bool isDeactivated, bool canSignIn)
        {
            _repository.Lookup = Account(roleId, organizationId, isDeactivated, canSignIn);

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetSessionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSessionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task CheckRoleAccessAsync_AllowedRoleConfirmedByTheDatabase_ReturnsSuccess()
        {
            _repository.HasAccess = true;

            var result = await Service().CheckRoleAccessAsync([DonorRole.Admin]);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
            Assert.Equal(1, _repository.AccessChecks);
        }

        [Fact]
        public async Task CheckRoleAccessAsync_RoleNotAllowed_ReturnsForbiddenWithoutAskingTheDatabase()
        {
            _repository.HasAccess = true;

            var result = await Service().CheckRoleAccessAsync([DonorRole.SuperAdmin]);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.AccessChecks);
        }

        [Fact]
        public async Task CheckRoleAccessAsync_DatabaseRefuses_ReturnsForbidden()
        {
            _repository.HasAccess = false;

            var result = await Service().CheckRoleAccessAsync([DonorRole.Admin, DonorRole.Donor]);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
        }

        [Fact]
        public async Task CheckRoleAccessAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).CheckRoleAccessAsync([DonorRole.Admin]);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task CheckRoleAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CheckRoleAccessAsync([DonorRole.Admin]);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsUnprocessableEntity()
        {
            _repository.Lookup = Account();

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "Wrong!Passw0rd", NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.CurrentPasswordIncorrect, result.StatusMessage);
            Assert.Equal(Password, _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_CorrectCurrentPassword_ChangesThePassword()
        {
            _repository.Lookup = Account();
            var input = new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password" };

            var result = await Service().ChangePasswordAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.PasswordChanged, result.StatusMessage);
            Assert.Same(input, _repository.PasswordChange);
            Assert.Equal("N3w!Password", _repository.AccountPassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_DeactivatedAccount_ReturnsUnAuthorizedWithoutChanging()
        {
            _repository.Lookup = Account(isDeactivated: true);

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.PasswordChange);
        }

        [Fact]
        public async Task ChangePasswordAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task ChangePasswordAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = Password, NewPassword = "N3w!Password" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_CodeRefusedByCfr_ReturnsUnAuthorizedWithLaunchFailed()
        {
            _launch.Answer = null;

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "bad" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(DonorMessages.LaunchFailed, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoAccountForTheCfrEmail_ReturnsNotFound()
        {
            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(DonorMessages.LaunchAccountNotFound, result.StatusMessage);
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

        [Fact]
        public async Task AuthenticateLaunchAsync_DeactivatedAccount_ReturnsForbiddenWithAccountDeactivated()
        {
            _repository.Lookup = Account(isDeactivated: true, canSignIn: false);

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.AccountDeactivated, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoActiveLicence_ReturnsForbiddenWithLicenceInactive()
        {
            _repository.Lookup = Account(canSignIn: false);

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.LicenceInactive, result.StatusMessage);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_MatchingAccount_ReturnsTokenSessionAndCfrValuesWithoutAPassword()
        {
            _repository.Lookup = Account();

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = " code " });

            Assert.Equal("code", Assert.Single(_launch.Codes));
            Assert.Equal("user@example.org", _repository.SignInEmail);
            Assert.Equal(string.Empty, _repository.SignInPassword);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.SignedInSuccessfully, result.StatusMessage);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("token", data.Token);
            Assert.Single(data.Menu);
            Assert.Equal(_launch.Answer!.CfrUserId, data.CfrUserId);
            Assert.Equal("cfr-token", data.CfrLaunchToken);
            Assert.Equal(_launch.Answer.ProductId, data.CfrProductId);
            Assert.Same(data.User, _tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_AdminOfSeveralOrganizations_ReturnsTheOrganizationChoice()
        {
            _repository.Lookup = Account(requiresOrganization: true);

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.ChooseOrganization, result.StatusMessage);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.True(data.RequiresOrganization);
            Assert.Equal(2, data.Organizations.Count);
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
            Assert.Equal(EDApp.Donor, app);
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

            Assert.Equal((7, EDApp.Donor), Assert.Single(_router.Recorded));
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
            Assert.Equal((7, EDApp.Donor), Assert.Single(_router.Recorded));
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
            Assert.Equal(DonorMessages.LaunchFailed, result.StatusMessage);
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
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public async Task AuthenticateLaunchAsync_NoDonorAccessButTheOtherAppHasOne_HandsOverInsteadOfRefusing(int kind)
        {
            _repository.Lookup = kind == 0 ? new AccountLookupResult() : kind == 1 ? Account(isDeactivated: true, canSignIn: false) : Account(canSignIn: false);
            _router.HandOver = "https://event.example.org/sso/authorization?transfer=abc";

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var data = Assert.IsType<LaunchSignInResult>(result.ResultData);
            Assert.Equal("https://event.example.org/sso/authorization?transfer=abc", data.RedirectUrl);
            Assert.Equal(EDApp.Donor, Assert.Single(_router.HandOvers));
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_NoDonorAccessAndNoHandOver_StillRefuses()
        {
            _repository.Lookup = Account(isDeactivated: true, canSignIn: false);

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DonorMessages.AccountDeactivated, result.StatusMessage);
        }

        [Fact]
        public async Task AuthenticateLaunchAsync_TransferWithoutAccessHere_IsRefusedAndNeverHandedBack()
        {
            _repository.Lookup = Account(isDeactivated: true, canSignIn: false);
            _router.HandOver = "https://event.example.org/sso/authorization?transfer=abc";

            var result = await Service(TestUsers.Anonymous()).AuthenticateLaunchAsync(new CfrLaunchDTO { Transfer = "hand-over" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Empty(_router.HandOvers);
        }
    }
}
