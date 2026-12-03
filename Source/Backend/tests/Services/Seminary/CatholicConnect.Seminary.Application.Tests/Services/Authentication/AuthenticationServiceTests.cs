namespace CatholicConnect.Seminary.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationService"/>: the sign-in answers (unknown, wrong password, inactive, locked, no seminary, one seminary entered at once, two seminaries
    /// waiting for a choice), the seminary choice (anonymous, not linked, success), the session (outdated token, no seminary yet) and the fresh access check (no seminary, outdated
    /// token, denied right, read-only write, permission groups, success, failure).
    /// </summary>
    public class AuthenticationServiceTests
    {
        private const int UserId = 41;
        private const int SeminaryA = 3;
        private const int SeminaryB = 4;
        private const int StaffIdA = 70;

        private readonly FakeAuthenticationRepository _repository = new();
        private readonly FakeTokenGenerator _tokens = new();

        private static AccountCredentialResult Account(bool active = true, bool locked = false, bool matches = true, int memberships = 1)
        {
            return new AccountCredentialResult { UserId = UserId, FirstName = "John", LastName = "Kent", Email = "john@example.org", IsActive = active, IsLocked = locked, PasswordMatches = matches, MembershipCount = memberships };
        }

        private static SeminaryChoiceResult Choice(int seminaryId)
        {
            return new SeminaryChoiceResult { SeminaryId = seminaryId, SeminaryName = "St. Mary " + seminaryId, PortalRole = 1, StaffId = StaffIdA };
        }

        private static MembershipAccessResult Staff(int seminaryId = SeminaryA, byte right = 1, bool admin = false, bool administration = false, bool decisions = false)
        {
            return new MembershipAccessResult { SeminaryId = seminaryId, SeminaryName = "St. Mary", PortalRole = 1, StaffId = StaffIdA, IsAdmin = admin, IsFormator = !admin, HasAdministration = administration, HasFormationDecisions = decisions, AccessRight = right };
        }

        private static UserContextData Signed(int seminaryId = SeminaryA, int staffId = StaffIdA)
        {
            return new UserContextData { UserId = UserId, SeminaryId = seminaryId, StaffId = staffId, PortalRole = seminaryId > 0 ? 1 : 0 };
        }

        private AuthenticationService Service(UserContextData? user = null)
        {
            return new AuthenticationService(_repository, _tokens, user ?? new UserContextData(), NullLogger<AuthenticationService>.Instance);
        }

        [Fact]
        public async Task SignInAsync_UnknownEmail_Answers401WithTheNeutralText()
        {
            var result = await Service().SignInAsync(new SignInDTO { Email = " nobody@example.org ", Password = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(SeminaryMessages.SignInFailed, result.StatusMessage);
            Assert.Equal("nobody@example.org", _repository.LookedUpEmail);
        }

        [Fact]
        public async Task SignInAsync_WrongPassword_Answers401AndNeverTellsTheState()
        {
            _repository.Account = Account(active: false, matches: false);

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(SeminaryMessages.SignInFailed, result.StatusMessage);
            Assert.Null(_tokens.SignedUser);
        }

        [Fact]
        public async Task SignInAsync_Inactive_Answers403Disabled()
        {
            _repository.Account = Account(active: false);

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.AccountDisabled, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_Locked_Answers403Locked()
        {
            _repository.Account = Account(locked: true);

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.AccountLocked, result.StatusMessage);
        }

        [Fact]
        public async Task SignInAsync_NoSeminary_Answers403AndIssuesNoToken()
        {
            _repository.Account = Account(memberships: 0);

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.NoSeminaryAccess, result.StatusMessage);
            Assert.Null(_tokens.SignedUser);
        }

        [Fact]
        public async Task SignInAsync_OneSeminary_EntersItRecordsTheSignInAndSendsTheMenu()
        {
            _repository.Account = Account();
            _repository.Seminaries = [Choice(SeminaryA)];
            _repository.Access[SeminaryA] = Staff(admin: true, administration: true);
            _repository.Menu = [new MenuEntryResult { FeatureId = 1, Title = "Dashboard", Kind = 1, AccessRight = 1 }];

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(SeminaryMessages.SignedIn, result.StatusMessage);
            var answer = Assert.IsType<SignInResult>(result.ResultData);
            Assert.False(answer.NeedsChoice);
            Assert.Equal(FakeTokenGenerator.Token, answer.Token);
            Assert.Single(answer.Menu);
            Assert.Equal(SeminaryA, _tokens.SignedUser?.SeminaryId);
            Assert.Equal(StaffIdA, _tokens.SignedUser?.StaffId);
            Assert.Equal([SeminaryMessages.AdminRoleName], answer.User.RoleNames);
            Assert.Equal([SeminaryMessages.AdministrationGroupName], answer.User.PermissionGroups);
            Assert.Equal([SeminaryA], _repository.RecordedSignIns);
        }

        [Fact]
        public async Task SignInAsync_TwoSeminaries_IssuesATokenWithoutASeminaryAndAsksForAChoice()
        {
            _repository.Account = Account(memberships: 2);
            _repository.Seminaries = [Choice(SeminaryA), Choice(SeminaryB)];

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var answer = Assert.IsType<SignInResult>(result.ResultData);
            Assert.True(answer.NeedsChoice);
            Assert.Empty(answer.Menu);
            Assert.Equal(2, answer.Seminaries.Count);
            Assert.Equal(0, _tokens.SignedUser?.SeminaryId);
            Assert.Empty(_repository.RecordedSignIns);
        }

        [Fact]
        public async Task SignInAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().SignInAsync(new SignInDTO { Email = "john@example.org", Password = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ChooseSeminaryAsync_Anonymous_Answers401()
        {
            var result = await Service().ChooseSeminaryAsync(new ChooseSeminaryDTO { SeminaryId = SeminaryA });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task ChooseSeminaryAsync_NotLinked_Answers403AndIssuesNoToken()
        {
            _repository.Account = Account();

            var result = await Service(Signed(seminaryId: 0, staffId: 0)).ChooseSeminaryAsync(new ChooseSeminaryDTO { SeminaryId = SeminaryB });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.NotLinkedToSeminary, result.StatusMessage);
            Assert.Null(_tokens.SignedUser);
        }

        [Fact]
        public async Task ChooseSeminaryAsync_Linked_IssuesATokenForTheSeminary()
        {
            _repository.Account = Account(memberships: 2);
            _repository.Seminaries = [Choice(SeminaryA), Choice(SeminaryB)];
            _repository.Access[SeminaryB] = Staff(seminaryId: SeminaryB);

            var result = await Service(Signed(seminaryId: 0, staffId: 0)).ChooseSeminaryAsync(new ChooseSeminaryDTO { SeminaryId = SeminaryB });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(SeminaryMessages.SeminaryChanged, result.StatusMessage);
            Assert.Equal(SeminaryB, _tokens.SignedUser?.SeminaryId);
            Assert.Equal([SeminaryB], _repository.RecordedSignIns);
        }

        [Fact]
        public async Task GetSessionAsync_MembershipGone_Answers401Outdated()
        {
            _repository.Account = Account();

            var result = await Service(Signed()).GetSessionAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(SeminaryMessages.SessionOutdated, result.StatusMessage);
        }

        [Fact]
        public async Task GetSessionAsync_NoSeminaryYet_NeedsAChoiceAndHasNoMenu()
        {
            _repository.Account = Account(memberships: 2);
            _repository.Seminaries = [Choice(SeminaryA), Choice(SeminaryB)];

            var result = await Service(Signed(seminaryId: 0, staffId: 0)).GetSessionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var session = Assert.IsType<SessionResult>(result.ResultData);
            Assert.True(session.NeedsChoice);
            Assert.Empty(session.Menu);
        }

        [Fact]
        public async Task GetMySeminariesAsync_Inactive_Answers401()
        {
            _repository.Account = Account(active: false);

            var result = await Service(Signed()).GetMySeminariesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_NoSeminaryChosen_Answers403ChooseFirst()
        {
            _repository.Account = Account();

            var result = await Service(Signed(seminaryId: 0, staffId: 0)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Dashboard });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.ChooseSeminaryFirst, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_StaffRowChanged_Answers401Outdated()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff();

            var result = await Service(Signed(staffId: 99)).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Dashboard });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(SeminaryMessages.SessionOutdated, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_Deny_Answers403AndAsksForTheFeature()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff(right: 0);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Admissions });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal((int)SeminaryFeature.Admissions, _repository.AskedFeature);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_ReadOnlyOnAWrite_Answers403()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff(right: 2);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Seminarians, RequiresWrite = true });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_ReadOnlyOnARead_Allows()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff(right: 2);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Seminarians });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_FormationDecisionsMissing_Answers403WithTheGroupMessage()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff(admin: true, administration: true);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Admissions, RequiresWrite = true, Group = PermissionGroup.FormationDecisions });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.FormationDecisionsGroupRequired, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_AdministrationMissing_Answers403WithTheGroupMessage()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff(admin: true, decisions: true);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Settings, RequiresWrite = true, Group = PermissionGroup.Administration });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.AdministrationGroupRequired, result.StatusMessage);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_FormatorOnAGroupAction_Answers403()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff();

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Formation, RequiresWrite = true, Group = PermissionGroup.FormationDecisions });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_ReadWriteAndGroupHeld_Allows()
        {
            _repository.Account = Account();
            _repository.Access[SeminaryA] = Staff(admin: true, decisions: true);

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Admissions, RequiresWrite = true, Group = PermissionGroup.FormationDecisions });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task CheckFeatureAccessAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service(Signed()).CheckFeatureAccessAsync(new FeatureAccessRequest { Feature = SeminaryFeature.Dashboard });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void ToSessionUser_Seminarian_HasOnlyTheSeminarianRole()
        {
            var user = AuthenticationService.ToSessionUser(Account(), new MembershipAccessResult { SeminaryId = SeminaryA, PortalRole = 2, SeminarianId = 12, IsAdmin = true, HasAdministration = true });

            Assert.Equal([SeminaryMessages.SeminarianRoleName], user.RoleNames);
            Assert.Empty(user.PermissionGroups);
            Assert.Equal(12, user.SeminarianId);
            Assert.Equal(0, user.StaffId);
        }
    }
}
