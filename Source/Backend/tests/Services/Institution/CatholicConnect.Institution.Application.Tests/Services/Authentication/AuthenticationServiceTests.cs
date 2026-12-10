namespace CatholicConnect.Institution.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService"/> (Institutions phase IN2): every outcome of the sign-in, the institution choice (IN19: one goes straight in, several answer the
    /// choice token, another institution's id is refused), the session and access check (anonymous, choice token, switched-off access, changed role, rights), the password change
    /// and the forgot / set password flow, with the exact status code and message, and the exception paths.
    /// </summary>
    public class AuthenticationServiceTests
    {
        private readonly FakeAuthenticationRepository _repository = new();
        private readonly FakeMenuRepository _menu = new();
        private readonly FakeTokenGenerator _tokens = new();
        private readonly FakeSmtpMailService _mail = new();
        private readonly InstitutionPortalSetting _setting = new() { SetPasswordUrl = "https://example.org/set-password", SignInUrl = "https://example.org/login" };

        private AuthenticationService Service(UserContextData? user = null)
        {
            return new AuthenticationService(_repository, _menu, _tokens, _mail, new StaticOptionsMonitor<InstitutionPortalSetting>(_setting), user ?? new UserContextData(), NullLogger<AuthenticationService>.Instance);
        }

        private void OneInstitution(int institutionId, int role)
        {
            _repository.Account = TestData.Account();
            _repository.Institutions.Add(TestData.Option(institutionId));
            _repository.Members[institutionId] = TestData.Member(institutionId, role);
        }

        [Fact]
        public async Task SignIn_UnknownEmailOrWrongPassword_AnswersTheNeutralUnAuthorized()
        {
            var unknown = await Service().SignInAsync(new SignInDTO { Email = "x@example.org", Password = "p" });
            _repository.Account = TestData.Account();
            _repository.Account.PasswordMatches = false;
            var wrong = await Service().SignInAsync(new SignInDTO { Email = "admin@example.org", Password = "p" });

            Assert.All([unknown, wrong], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All([unknown, wrong], result => Assert.Equal(InstitutionMessages.SignInFailed, result.StatusMessage));
            Assert.Empty(_tokens.Users);
        }

        [Theory]
        [InlineData(false, false, InstitutionMessages.AccountDisabled)]
        [InlineData(true, true, InstitutionMessages.AccountLocked)]
        public async Task SignIn_DisabledOrLocked_AnswersForbidden(bool isActive, bool isLocked, string message)
        {
            _repository.Account = TestData.Account();
            _repository.Account.IsActive = isActive;
            _repository.Account.IsLocked = isLocked;

            var result = await Service().SignInAsync(new SignInDTO { Email = "admin@example.org", Password = "p" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_tokens.Users);
        }

        [Fact]
        public async Task SignIn_OneInstitution_GoesStraightInWithTheInstitutionToken()
        {
            OneInstitution(14, 1);

            var result = await Service().SignInAsync(new SignInDTO { Email = " admin@example.org ", Password = "p" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(InstitutionMessages.SignedInSuccessfully, result.StatusMessage);
            var signIn = Assert.IsType<SignInResult>(result.ResultData);
            Assert.False(signIn.RequiresInstitutionChoice);
            Assert.Equal("token-52-14-1", signIn.Token);
            Assert.Equal(14, signIn.User.InstitutionId);
            Assert.Equal(InstitutionMessages.AdminRoleName, signIn.User.RoleName);
            Assert.Equal("Institution 14", signIn.User.DioceseName);
            Assert.Equal("Diocese Of Example", signIn.User.InstitutionDioceseName);
            Assert.Single(signIn.Roles);
            Assert.Same(_menu.Menu, signIn.Menu);
            Assert.Equal((52, 14), Assert.Single(_repository.SignIns));
            Assert.Equal(314, Assert.Single(_menu.Queries).InstitutionUserId);
        }

        [Fact]
        public async Task SignIn_SeveralInstitutions_AnswersTheChoiceTokenAndTheList()
        {
            OneInstitution(14, 1);
            _repository.Institutions.Add(TestData.Option(15));
            _repository.Members[15] = TestData.Member(15, 2);

            var result = await Service().SignInAsync(new SignInDTO { Email = "admin@example.org", Password = "p" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(InstitutionMessages.ChooseInstitution, result.StatusMessage);
            var signIn = Assert.IsType<SignInResult>(result.ResultData);
            Assert.True(signIn.RequiresInstitutionChoice);
            Assert.Equal(2, signIn.Institutions.Count);
            Assert.Equal("token-52-0-0", signIn.Token);
            Assert.Empty(signIn.Menu);
            Assert.Empty(_repository.SignIns);
        }

        [Fact]
        public async Task SignIn_NoActiveInstitution_AnswersForbidden()
        {
            _repository.Account = TestData.Account();

            var result = await Service().SignInAsync(new SignInDTO { Email = "admin@example.org", Password = "p" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(InstitutionMessages.NoInstitutionAccess, result.StatusMessage);
            Assert.Empty(_tokens.Users);
        }

        [Fact]
        public async Task SignIn_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SignInAsync(new SignInDTO { Email = "admin@example.org", Password = "p" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SelectInstitution_OneOfTheAccount_IssuesItsToken()
        {
            OneInstitution(14, 1);
            _repository.Institutions.Add(TestData.Option(15));
            _repository.Members[15] = TestData.Member(15, 2);

            var result = await Service(TestData.Token(0, 0)).SelectInstitutionAsync(new SelectInstitutionDTO { InstitutionId = 15 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var signIn = Assert.IsType<SignInResult>(result.ResultData);
            Assert.Equal("token-52-15-2", signIn.Token);
            Assert.Equal(InstitutionMessages.StaffRoleName, signIn.User.RoleName);
        }

        [Fact]
        public async Task SelectInstitution_AnotherInstitutionsId_IsRefused()
        {
            OneInstitution(14, 1);

            var result = await Service(TestData.Token(0, 0)).SelectInstitutionAsync(new SelectInstitutionDTO { InstitutionId = 99 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(InstitutionMessages.InstitutionAccessDenied, result.StatusMessage);
            Assert.Empty(_tokens.Users);
        }

        [Fact]
        public async Task SelectInstitution_RowSwitchedOff_IsRefused()
        {
            OneInstitution(14, 1);
            _repository.Members[14].IsActive = false;

            var result = await Service(TestData.Token(0, 0)).SelectInstitutionAsync(new SelectInstitutionDTO { InstitutionId = 14 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(InstitutionMessages.InstitutionAccessDenied, result.StatusMessage);
        }

        [Fact]
        public async Task SelectInstitution_Anonymous_AnswersUnAuthorized()
        {
            var result = await Service().SelectInstitutionAsync(new SelectInstitutionDTO { InstitutionId = 14 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task StartSession_NoAccount_AnswersUnAuthorized()
        {
            var result = await Service().StartSessionAsync(new SessionStartDTO { UserId = 52 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task StartSession_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().StartSessionAsync(new SessionStartDTO { UserId = 52 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetInstitutions_SignedIn_ListsTheInstitutions()
        {
            OneInstitution(14, 1);

            var result = await Service(TestData.Token(0, 0)).GetInstitutionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Institutions, result.ResultData);
        }

        [Fact]
        public async Task GetInstitutions_AnonymousOrInactive_AnswersUnAuthorized()
        {
            var anonymous = await Service().GetInstitutionsAsync();
            _repository.Account = TestData.Account();
            _repository.Account.IsActive = false;
            var inactive = await Service(TestData.Token(0, 0)).GetInstitutionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, inactive.StatusCode);
        }

        [Fact]
        public async Task GetSession_InstitutionToken_AnswersTheSession()
        {
            OneInstitution(14, 1);

            var result = await Service(TestData.Token(14, 1)).GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var session = Assert.IsType<SessionResult>(result.ResultData);
            Assert.Equal(14, session.User.InstitutionId);
            Assert.Same(_menu.Menu, session.Menu);
        }

        [Fact]
        public async Task GetSession_ChoiceToken_AnswersChooseFirst()
        {
            var result = await Service(TestData.Token(0, 0)).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(InstitutionMessages.InstitutionNotChosen, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetSession_RoleChanged_AnswersSessionOutdated()
        {
            OneInstitution(14, 2);

            var result = await Service(TestData.Token(14, 1)).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(InstitutionMessages.SessionOutdated, result.StatusMessage);
        }

        [Fact]
        public async Task GetSession_AnotherInstitutionOrSwitchedOff_AnswersUnAuthorized()
        {
            OneInstitution(14, 1);
            var other = await Service(TestData.Token(99, 1)).GetSessionAsync();
            _repository.Members[14].IsActive = false;
            var switchedOff = await Service(TestData.Token(14, 1)).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, other.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, other.StatusMessage);
            Assert.Equal(ErrorCodes.UnAuthorized, switchedOff.StatusCode);
        }

        [Fact]
        public async Task GetSession_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(TestData.Token(14, 1)).GetSessionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData((int)AccessRight.ReadWrite, false, ErrorCodes.Success)]
        [InlineData((int)AccessRight.ReadWrite, true, ErrorCodes.Success)]
        [InlineData((int)AccessRight.ReadOnly, false, ErrorCodes.Success)]
        [InlineData((int)AccessRight.ReadOnly, true, ErrorCodes.Forbidden)]
        [InlineData((int)AccessRight.Deny, false, ErrorCodes.Forbidden)]
        public async Task CheckFeatureAccess_FollowsTheRightAndTheVerb(int right, bool write, int status)
        {
            OneInstitution(14, 2);
            _menu.Right = right;

            var result = await Service(TestData.Token(14, 2)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = InstitutionFeature.Staff, RequiresWrite = write });

            Assert.Equal(status, result.StatusCode);
            var query = Assert.Single(_menu.Queries);
            Assert.Equal(14, query.InstitutionId);
            Assert.Equal(314, query.InstitutionUserId);
            Assert.Equal(2, query.PortalRole);
            Assert.Equal((int)InstitutionFeature.Staff, query.FeatureId);
        }

        [Fact]
        public async Task CheckFeatureAccess_AnonymousChoiceTokenOrChangedRole_AnswersUnAuthorized()
        {
            OneInstitution(14, 2);
            var anonymous = await Service().CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = InstitutionFeature.MyProfile });
            var choice = await Service(TestData.Token(0, 0)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = InstitutionFeature.MyProfile });
            var changed = await Service(TestData.Token(14, 1)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = InstitutionFeature.MyProfile });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, anonymous.StatusMessage);
            Assert.Equal(InstitutionMessages.InstitutionNotChosen, choice.StatusMessage);
            Assert.Equal(InstitutionMessages.SessionOutdated, changed.StatusMessage);
            Assert.Empty(_menu.Queries);
        }

        [Fact]
        public async Task CheckFeatureAccess_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(TestData.Token(14, 1)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = InstitutionFeature.MyProfile });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, InstitutionMessages.PasswordChanged)]
        [InlineData(0, ErrorCodes.UnprocessableEntity, InstitutionMessages.CurrentPasswordIncorrect)]
        public async Task ChangePassword_AnswersTheOutcome(int rows, int status, string message)
        {
            _repository.Account = TestData.Account();
            _repository.Rows = rows;

            var result = await Service(TestData.Token(14, 1)).ChangePasswordAsync(new ChangePasswordDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ChangePassword_AnonymousOrThrows()
        {
            var anonymous = await Service().ChangePasswordAsync(new ChangePasswordDTO());
            _repository.Throws = true;
            var thrown = await Service(TestData.Token(14, 1)).ChangePasswordAsync(new ChangePasswordDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, thrown.StatusCode);
        }

        [Fact]
        public async Task ForgotPassword_KnownAccount_MailsTheSetPasswordLinkOfTheStoredHash()
        {
            _repository.ResetUser = new ResetUserResult { UserId = 52, FirstName = "Ada", Email = "admin@example.org" };

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "admin@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(InstitutionMessages.ForgotPasswordNeutral, result.StatusMessage);
            var (subject, body, to) = Assert.Single(_mail.Sent);
            Assert.Equal(MailContents.PasswordResetSubject, subject);
            Assert.Equal("admin@example.org", to);
            int start = body.IndexOf("set-password?token=", StringComparison.Ordinal) + "set-password?token=".Length;
            Assert.Equal(Assert.Single(_repository.TokenHashes), HashEncryption.Sha256Hex(body.Substring(start, PasswordResetLimits.TokenByteLength * 2)));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ForgotPassword_UnknownEmail_AnswersTheSameNeutralMessageAndSendsNothing()
        {
            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "nobody@example.org" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(InstitutionMessages.ForgotPasswordNeutral, result.StatusMessage);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task ForgotPassword_UrlMissingOrMailFails_StillAnswersNeutral()
        {
            _repository.ResetUser = new ResetUserResult { UserId = 52, FirstName = "Ada", Email = "admin@example.org" };
            _setting.SetPasswordUrl = string.Empty;
            var noUrl = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "admin@example.org" });
            _setting.SetPasswordUrl = "https://example.org/set-password";
            _mail.Throws = true;
            var mailFails = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "admin@example.org" });

            Assert.Equal(InstitutionMessages.ForgotPasswordNeutral, noUrl.StatusMessage);
            Assert.Equal(InstitutionMessages.ForgotPasswordNeutral, mailFails.StatusMessage);
        }

        [Fact]
        public async Task ForgotPassword_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ForgotPasswordAsync(new ForgotPasswordDTO { Email = "admin@example.org" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, InstitutionMessages.PasswordSet)]
        [InlineData(0, ErrorCodes.UnprocessableEntity, InstitutionMessages.SetPasswordLinkInvalid)]
        public async Task SetPassword_HashesTheTokenAndAnswersTheOutcome(int rows, int status, string message)
        {
            _repository.Rows = rows;

            var result = await Service().SetPasswordAsync(new SetPasswordDTO { Token = " abc ", NewPassword = "Strong!Pass1", ConfirmPassword = "Strong!Pass1" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(HashEncryption.Sha256Hex("abc"), Assert.Single(_repository.TokenHashes));
        }

        [Fact]
        public async Task SetPassword_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetPasswordAsync(new SetPasswordDTO { Token = "abc" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void ToSessionUser_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => AuthenticationService.ToSessionUser(null!));
        }
    }
}
