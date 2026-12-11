namespace CatholicConnect.DPCommon.Application.Tests.Services.InstitutionInvitation
{
    /// <summary>
    /// Tests for <see cref="InstitutionInvitationService"/> (Institutions phase IN2): a new account gets the set-password link with a token whose hash is what the repository stored, an
    /// existing account gets the sign-in link and no token, nothing to invite sends nothing, an empty URL setting or a mail failure keeps the outcome, and any exception answers
    /// Failed without throwing. The owner-side revoke and replace (security review, IN2): every outcome with its status and message, a request without a user or a scope is
    /// refused without reaching the database, a replace invites the new Admin only after the procedure saved it, and an exception answers 500.
    /// </summary>
    public class InstitutionInvitationServiceTests
    {
        private readonly FakeInstitutionInvitationRepository _repository = new();
        private readonly FakeInvitationMailService _mail = new();
        private readonly InstitutionPortalSetting _setting = new() { SetPasswordUrl = "https://example.org/set-password", SignInUrl = "https://example.org/login" };

        private InstitutionInvitationService Service(UserContextData? user = null)
        {
            return new InstitutionInvitationService(_repository, _mail, new StaticOptionsMonitor<InstitutionPortalSetting>(_setting), user ?? TestUsers.SignedIn(), NullLogger<InstitutionInvitationService>.Instance);
        }

        private static InstitutionAdministratorReplaceDTO NewAdmin()
        {
            return new InstitutionAdministratorReplaceDTO { InstitutionId = 12, AdminFirstName = "Cy", AdminLastName = "New", AdminEmail = "cy@example.org" };
        }

        /// <summary>Gets the users the owner-side actions must refuse: no user, and a user with neither a diocese nor a congregation.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        /// <summary>Gets the refusals of revoke and their status and message.</summary>
        public static TheoryData<int, int, string> RevokeRefusals { get; } = new()
        {
            { (int)InstitutionOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)InstitutionOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned },
            { (int)InstitutionOutcome.NoPortalAccess, ErrorCodes.Conflict, DPCommonMessages.InstitutionAdminNoAccess }
        };

        /// <summary>Gets the refusals of replace and their status and message.</summary>
        public static TheoryData<int, int, string> ReplaceRefusals { get; } = new()
        {
            { (int)InstitutionOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)InstitutionOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned },
            { (int)InstitutionOutcome.CloseStateInvalid, ErrorCodes.Conflict, DPCommonMessages.InstitutionAdminInstitutionClosed },
            { (int)InstitutionOutcome.AdminNameMissing, ErrorCodes.BadRequest, DPCommonMessages.InstitutionAdminRequired },
            { (int)InstitutionOutcome.AdminIsStaff, ErrorCodes.Conflict, DPCommonMessages.InstitutionAdminIsStaff }
        };

        private static InstitutionInvitationResult Row(bool isNew)
        {
            return new InstitutionInvitationResult { UserId = 40, StaffId = 5, FirstName = "Ada", Email = "ada@example.org", InstitutionName = "St Mary School", IsNewAccount = isNew };
        }

        [Fact]
        public async Task InviteAdminAsync_NewAccount_MailsTheSetPasswordLinkOfTheStoredToken()
        {
            _repository.Row = Row(true);

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.Invited, outcome);
            var input = Assert.Single(_repository.Inputs);
            Assert.Equal(12, input.InstitutionId);
            Assert.Null(input.StaffId);
            Assert.Equal(InstitutionInvitationLimits.InvitePasswordLength, input.Password.Length);
            Assert.Equal(InstitutionInvitationLimits.TokenHashLength, input.TokenHash.Length);
            var (subject, body, to) = Assert.Single(_mail.Sent);
            Assert.Equal(MailContents.InstitutionInvitationSubject, subject);
            Assert.Equal("ada@example.org", to);
            int start = body.IndexOf("token=", StringComparison.Ordinal) + "token=".Length;
            string token = body.Substring(start, InstitutionInvitationLimits.TokenByteLength * 2);
            Assert.Equal(input.TokenHash, HashEncryption.Sha256Hex(token));
            Assert.Contains("https://example.org/set-password?token=", body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task InviteStaffAsync_StaffRow_PassesTheStaffRowAndMailsTheInvitation()
        {
            _repository.Row = Row(true);

            var outcome = await Service().InviteStaffAsync(12, 77);

            Assert.Equal(InstitutionInvitationOutcome.Invited, outcome);
            var input = Assert.Single(_repository.Inputs);
            Assert.Equal(12, input.InstitutionId);
            Assert.Equal(77, input.StaffId);
            Assert.Single(_mail.Sent);
        }

        [Fact]
        public async Task InviteStaffAsync_RepositoryThrows_AnswersFailedWithoutThrowing()
        {
            _repository.Throws = true;

            var outcome = await Service().InviteStaffAsync(12, 77);

            Assert.Equal(InstitutionInvitationOutcome.Failed, outcome);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task InviteAdminAsync_ExistingAccount_MailsTheSignInLinkWithoutAToken()
        {
            _repository.Row = Row(false);

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.AccessGranted, outcome);
            var (subject, body, _) = Assert.Single(_mail.Sent);
            Assert.Equal(MailContents.InstitutionAccessSubject, subject);
            Assert.Contains("https://example.org/login", body, StringComparison.Ordinal);
            Assert.DoesNotContain("token=", body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task InviteAdminAsync_NothingToInvite_SendsNoMail()
        {
            _repository.Row = null;

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.NothingToInvite, outcome);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task InviteAdminAsync_SetPasswordUrlEmpty_KeepsTheInvitationAndSendsNoMail()
        {
            _repository.Row = Row(true);
            _setting.SetPasswordUrl = string.Empty;

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.Invited, outcome);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task InviteAdminAsync_SignInUrlEmpty_KeepsTheAccessAndSendsNoMail()
        {
            _repository.Row = Row(false);
            _setting.SignInUrl = string.Empty;

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.AccessGranted, outcome);
            Assert.Empty(_mail.Sent);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public async Task InviteAdminAsync_MailNotSentOrThrows_KeepsTheOutcome(bool result, bool throws)
        {
            _repository.Row = Row(true);
            _mail.Result = result;
            _mail.Throws = throws;

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.Invited, outcome);
        }

        [Fact]
        public async Task InviteAdminAsync_RepositoryThrows_AnswersFailedWithoutThrowing()
        {
            _repository.Throws = true;

            var outcome = await Service().InviteAdminAsync(12);

            Assert.Equal(InstitutionInvitationOutcome.Failed, outcome);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task RevokeAdminAsync_Revoked_AnswersSuccessWithTheCatalogMessage()
        {
            _repository.AdministratorResult = 1;
            var input = new InstitutionAdministratorRevokeDTO { InstitutionId = 12, StaffId = 5 };

            var result = await Service().RevokeAdminAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.InstitutionAdminRevoked, result.StatusMessage);
            Assert.Same(input, Assert.Single(_repository.AdministratorInputs));
        }

        [Theory]
        [MemberData(nameof(RevokeRefusals))]
        public async Task RevokeAdminAsync_Refused_MapsTheOutcome(int outcome, int status, string message)
        {
            _repository.AdministratorResult = outcome;

            var result = await Service().RevokeAdminAsync(new InstitutionAdministratorRevokeDTO { InstitutionId = 12 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task OwnerActions_NoUserOrNoScope_AnswerUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var user = new UserContextData { UserId = userId, DioceseId = dioceseId };

            var revoke = await Service(user).RevokeAdminAsync(new InstitutionAdministratorRevokeDTO { InstitutionId = 12 });
            var replace = await Service(user).ReplaceAdminAsync(NewAdmin());

            Assert.Equal(ErrorCodes.UnAuthorized, revoke.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, replace.StatusCode);
            Assert.Empty(_repository.AdministratorInputs);
            Assert.Empty(_repository.Inputs);
        }

        [Fact]
        public async Task OwnerActions_CongregationUser_ReachTheRepository()
        {
            var user = new UserContextData { UserId = 7, CongregationId = 3 };

            var result = await Service(user).RevokeAdminAsync(new InstitutionAdministratorRevokeDTO { InstitutionId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(_repository.AdministratorInputs);
        }

        [Fact]
        public async Task ReplaceAdminAsync_Saved_InvitesTheNewAdminAndAnswersUpdated()
        {
            _repository.AdministratorResult = 31;
            _repository.Row = Row(true);

            var result = await Service().ReplaceAdminAsync(NewAdmin());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            var invite = Assert.Single(_repository.Inputs);
            Assert.Equal(12, invite.InstitutionId);
            Assert.Null(invite.StaffId);
            Assert.Equal(MailContents.InstitutionInvitationSubject, Assert.Single(_mail.Sent).Subject);
        }

        [Fact]
        public async Task ReplaceAdminAsync_SavedButTheMailFails_StillAnswersUpdated()
        {
            _repository.AdministratorResult = 31;
            _repository.Row = Row(true);
            _mail.Throws = true;

            var result = await Service().ReplaceAdminAsync(NewAdmin());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReplaceRefusals))]
        public async Task ReplaceAdminAsync_Refused_MapsTheOutcomeAndInvitesNobody(int outcome, int status, string message)
        {
            _repository.AdministratorResult = outcome;

            var result = await Service().ReplaceAdminAsync(NewAdmin());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_repository.Inputs);
            Assert.Empty(_mail.Sent);
        }

        [Fact]
        public async Task OwnerActions_RepositoryThrows_AnswerInternalServerError()
        {
            _repository.Throws = true;

            var revoke = await Service().RevokeAdminAsync(new InstitutionAdministratorRevokeDTO { InstitutionId = 12 });
            var replace = await Service().ReplaceAdminAsync(NewAdmin());

            Assert.Equal(ErrorCodes.InternalServerError, revoke.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, revoke.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, replace.StatusCode);
        }

        [Fact]
        public async Task Repository_Revoke_SendsActionTwoTheTokenScopeAndTheEditor()
        {
            var handler = new RecordingDapperHandler();
            var repository = new InstitutionInvitationRepository(handler, new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12 });

            await repository.RevokeAsync(new InstitutionAdministratorRevokeDTO { InstitutionId = 40, StaffId = 5 });

            var call = Assert.Single(handler.Calls);
            Assert.Equal(StoredProcedure.InstitutionInvitationManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)DefaultNumber.Two, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(40, call.Parameters.Get<int>(Params.InstitutionInvitation.InstitutionId));
            Assert.Equal(5, call.Parameters.Get<int?>(Params.InstitutionInvitation.StaffId));
            Assert.Equal(1, call.Parameters.Get<int?>(Params.Common.DioceseId));
            Assert.Equal(12, call.Parameters.Get<int?>(Params.Common.ParishId));
            Assert.Null(call.Parameters.Get<int?>(Params.Common.CongregationId));
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.UpdatedBy));
        }

        [Fact]
        public async Task Repository_Replace_SendsActionThreeAndTheNewAdmin()
        {
            var handler = new RecordingDapperHandler();
            var repository = new InstitutionInvitationRepository(handler, new UserContextData { UserId = 7, CongregationId = 3, ProvinceId = 4 });

            await repository.ReplaceAsync(NewAdmin());

            var call = Assert.Single(handler.Calls);
            Assert.Equal((int)DefaultNumber.Three, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(3, call.Parameters.Get<int?>(Params.Common.CongregationId));
            Assert.Equal(4, call.Parameters.Get<int?>(Params.Common.ProvinceId));
            Assert.Null(call.Parameters.Get<int?>(Params.Common.DioceseId));
            Assert.Equal("cy@example.org", call.Parameters.Get<string>(Params.InstitutionInvitation.AdminEmail));
            Assert.Equal("New", call.Parameters.Get<string>(Params.InstitutionInvitation.AdminLastName));
        }
    }
}
