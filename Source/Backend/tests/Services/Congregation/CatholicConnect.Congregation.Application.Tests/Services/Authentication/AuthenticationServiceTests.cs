namespace CatholicConnect.Congregation.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService"/>: the sign-in answers (unknown, wrong password, inactive, locked, success with the token and the sign-in record), the
    /// profile, the fresh access check (inactive, stale token, Local Superior on a Provincial action, success), the password change and the forgot / reset flow (neutral answer,
    /// only the hash stored, the link mailed to the congregation reset page).
    /// </summary>
    public partial class AuthenticationServiceTests
    {
        private const string ResetUrl = "http://localhost:5187/reset-password";

        private readonly FakeCongregationAuthenticationRepository _repository = new();
        private readonly FakeCongregationTokenGenerator _tokens = new();
        private readonly FakeSmtpMailService _mail = new();
        private readonly FixedResetSettingMonitor _settings = new(ResetUrl);

        [System.Text.RegularExpressions.GeneratedRegex("token=([0-9a-f]{64})")]
        private static partial System.Text.RegularExpressions.Regex TokenInMail { get; }

        private static AccountCredentialResult Account(int role = 2, bool active = true, bool locked = false, bool matches = true)
        {
            return new AccountCredentialResult { UserId = 41, FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", Role = role, CongregationId = 9, CongregationName = "Sisters", CongregationType = 2, ProvinceId = 5, ProvinceName = "East", HouseId = role == 2 ? 17 : null, HouseName = role == 2 ? "Convent" : null, IsActive = active, IsLocked = locked, PasswordMatches = matches };
        }

        private static UserContextData Signed(int role = 2, int congregation = 9, int province = 5, int house = 17)
        {
            return new UserContextData { UserId = 41, CongregationId = congregation, ProvinceId = province, HouseId = house, PortalRole = role };
        }

        private AuthenticationService Service(UserContextData? user = null)
        {
            return new AuthenticationService(_repository, _tokens, _mail, _settings, user ?? new UserContextData(), NullLogger<AuthenticationService>.Instance);
        }

        [Fact]
        public async Task SignInAsync_UnknownEmail_Answers401WithTheNeutralText()
        {
            var result = await Service().SignInAsync(new SignInDTO { Email = " nobody@example.org ", Password = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(CongregationMessages.SignInFailed, result.StatusMessage);
            Assert.Equal("nobody@example.org", _repository.LookedUpEmail);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_Answers401AndNeverTellsTheState()
        {
            _repository.Account = Account(active: false, matches: false);

            var result = await Service().SignInAsync(new SignInDTO { Email = "anna@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(CongregationMessages.SignInFailed, result.StatusMessage);
            Assert.Null(_tokens.SignedAccount);
        }

        [Fact]
        public async Task SignInAsync_Inactive_Answers403Disabled()
        {
            _repository.Account = Account(active: false);

            var result = await Service().SignInAsync(new SignInDTO { Email = "anna@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(CongregationMessages.AccountDisabled, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_Locked_Answers403Locked()
        {
            _repository.Account = Account(locked: true);

            var result = await Service().SignInAsync(new SignInDTO { Email = "anna@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(CongregationMessages.AccountLocked, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_Success_AnswersTheTokenAndTheUserAndRecordsTheSignIn()
        {
            _repository.Account = Account();

            var result = await Service().SignInAsync(new SignInDTO { Email = "anna@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(CongregationMessages.SignedInSuccessfully, result.StatusMessage);
            var answer = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("congregation-token", answer.Token);
            Assert.Equal(2, answer.User.RoleId);
            Assert.Equal(CongregationMessages.LocalSuperiorRoleName, answer.User.RoleName);
            Assert.Equal([2], answer.Roles.Select(role => role.RoleId));
            Assert.Same(_repository.Menu, answer.Menu);
            Assert.Equal(9, answer.User.CongregationId);
            Assert.Equal("Sisters", answer.User.CongregationName);
            Assert.Equal(2, answer.User.CongregationType);
            Assert.Equal(5, answer.User.ProvinceId);
            Assert.Equal(17, answer.User.HouseId);
            Assert.Equal("Convent", answer.User.HouseName);
            Assert.Equal("Sisters", answer.User.DioceseName);
            Assert.IsNotType<AccountCredentialResult>(_tokens.SignedAccount);
            Assert.Equal(answer.User.UserId, _tokens.SignedAccount!.UserId);
            Assert.Equal(answer.User.HouseId, _tokens.SignedAccount.HouseId);
            Assert.Contains(nameof(IAuthenticationRepository.RecordSignInAsync), _repository.Calls);
        }

        [Fact]
        public async Task SignInAsync_RepositoryThrows_Answers500()
        {
            _repository.Throws = true;

            var result = await Service().SignInAsync(new SignInDTO { Email = "anna@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetProfileAsync_StaffOrAnonymousContext_Answers401WithoutReading()
        {
            var result = await Service(new UserContextData { UserId = 7, DioceseId = 3, RoleId = 1 }).GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetProfileAsync_ActiveAccount_AnswersTheAccountOfTheToken()
        {
            _repository.Account = Account();

            var result = await Service(Signed()).GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var account = Assert.IsType<AccountResult>(result.ResultData);
            Assert.Equal(41, account.UserId);
            Assert.Equal(41, _repository.LookedUpUserId);
        }

        [Fact]
        public async Task GetProfileAsync_DeactivatedAccount_Answers401()
        {
            _repository.Account = Account(active: false);

            var result = await Service(Signed()).GetProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_MatchingAccount_AnswersSuccess()
        {
            _repository.Account = Account();

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Houses });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_LocalSuperiorOnAProvincialAction_Answers403()
        {
            _repository.Account = Account(role: 2);

            var result = await Service(Signed(role: 2)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Members, RequiresWrite = true, ProvincialOnly = true });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(CongregationMessages.ProvincialOnly, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_ProvincialOnAProvincialAction_AnswersSuccess()
        {
            _repository.Account = Account(role: 1);

            var result = await Service(Signed(role: 1, house: 0)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Members, RequiresWrite = true, ProvincialOnly = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_DeactivatedAccount_Answers401()
        {
            _repository.Account = Account(active: false);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Houses });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Theory]
        [InlineData(8, 5, 17, 2)]
        [InlineData(9, 6, 17, 2)]
        [InlineData(9, 5, 18, 2)]
        [InlineData(9, 5, 17, 1)]
        public async Task CheckFeatureAccessAsync_TokenNoLongerMatchesTheAccount_Answers401SignInAgain(int congregation, int province, int house, int role)
        {
            _repository.Account = Account(role: 2);

            var result = await Service(Signed(role, congregation, province, house)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Houses });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(CongregationMessages.SessionOutdated, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_StaffToken_Answers401WithoutReading()
        {
            var result = await Service(new UserContextData { UserId = 7, DioceseId = 3, RoleId = 1 }).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Houses });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_RepositoryThrows_Answers500()
        {
            _repository.Throws = true;

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Houses });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, false, true)]
        [InlineData(1, true, true)]
        [InlineData(2, false, true)]
        [InlineData(2, true, false)]
        [InlineData(0, false, false)]
        [InlineData(0, true, false)]
        public async Task CheckFeatureAccessAsync_TheRoleRight_DecidesByVerb(int right, bool write, bool allowed)
        {
            _repository.Account = Account(role: 2);
            _repository.AccessRight = right;

            var result = await Service(Signed(role: 2)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Assignments, RequiresWrite = write });

            Assert.Equal(allowed ? ErrorCodes.Success : ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal((int)CongregationFeature.Assignments, _repository.CheckedFeatureId);
            if (!allowed)
            {
                Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            }
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_ProvincialOnlyRefusal_ComesBeforeTheRightLookUp()
        {
            _repository.Account = Account(role: 2);

            await Service(Signed(role: 2)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = CongregationFeature.Members, RequiresWrite = true, ProvincialOnly = true });

            Assert.DoesNotContain(nameof(IAuthenticationRepository.GetAccessRightAsync), _repository.Calls);
        }

        [Fact]
        public async Task GetSessionAsync_ActiveAccount_AnswersTheUserTheRoleAndTheMenu()
        {
            _repository.Account = Account(role: 1);

            var result = await Service(Signed(role: 1, house: 0)).GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var session = Assert.IsType<SessionResult>(result.ResultData);
            Assert.Equal(1, session.User.RoleId);
            Assert.Equal(CongregationMessages.ProvincialRoleName, session.User.RoleName);
            Assert.Equal("Sisters", session.User.CongregationName);
            Assert.Equal("Sisters", session.User.DioceseName);
            Assert.Equal([1], session.Roles.Select(role => role.RoleId));
            Assert.Same(_repository.Menu, session.Menu);
        }

        [Fact]
        public async Task GetSessionAsync_StaffTokenOrDeactivatedAccount_Answers401()
        {
            var staff = await Service(new UserContextData { UserId = 7, DioceseId = 3, RoleId = 1 }).GetSessionAsync();
            _repository.Account = Account(active: false);
            var inactive = await Service(Signed()).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, staff.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, inactive.StatusCode);
        }

        [Theory]
        [InlineData(1, 200, CongregationMessages.PasswordChanged)]
        [InlineData(0, 422, CongregationMessages.CurrentPasswordIncorrect)]
        public async Task ChangePasswordAsync_MapsTheRows(int rows, long status, string message)
        {
            _repository.Account = Account();
            _repository.ChangeRows = rows;

            var result = await Service(Signed()).ChangePasswordAsync(new ChangePasswordDTO { CurrentPassword = "a", NewPassword = "b", ConfirmPassword = "b" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ChangePasswordAsync_NoCongregationToken_Answers401()
        {
            var result = await Service().ChangePasswordAsync(new ChangePasswordDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task ForgotPasswordAsync_ExistingAccount_StoresOnlyTheHashAndMailsTheCongregationLink()
        {
            _repository.ResetUser = new ResetUserResult { UserId = 41, FirstName = "Anna", Email = "anna@example.org" };

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(CongregationMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Empty(_settings.Names);
            Assert.Contains(ResetUrl + "?token=", _mail.Body, StringComparison.Ordinal);
            string token = TokenInMail.Match(_mail.Body!).Groups[1].Value;
            Assert.Equal(HashEncryption.Sha256Hex(token), _repository.LastTokenHash);
        }

        [Fact]
        public async Task ForgotPasswordAsync_UnknownEmail_SameAnswerAndNoMail()
        {
            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "nobody@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(CongregationMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task ForgotPasswordAsync_MailOff_StillTheNeutralAnswer()
        {
            _repository.ResetUser = new ResetUserResult { UserId = 41, FirstName = "Anna", Email = "anna@example.org" };
            _mail.Sent = false;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "anna@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(1, 200, CongregationMessages.PasswordResetSuccessful)]
        [InlineData(0, 422, CongregationMessages.ResetLinkInvalid)]
        public async Task ResetPasswordAsync_MapsTheRowsAndSendsOnlyTheHash(int rows, long status, string message)
        {
            _repository.ResetRows = rows;

            var result = await Service().ResetPasswordAsync(new ResetPasswordDTO { Token = "abc", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(HashEncryption.Sha256Hex("abc"), _repository.LastTokenHash);
        }
    }
}
