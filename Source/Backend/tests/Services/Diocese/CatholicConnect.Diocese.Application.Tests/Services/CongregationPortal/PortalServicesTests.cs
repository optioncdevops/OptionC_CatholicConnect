namespace CatholicConnect.Diocese.Application.Tests.Services.CongregationPortal
{
    /// <summary>
    /// Tests for <see cref="PortalDashboardService"/>, <see cref="PortalPresenceService"/>, <see cref="PortalHouseService"/> and <see cref="PortalUserService"/>: a request without a
    /// congregation token (anonymous or staff) is refused before any read, a Local Superior is refused on every user action, every outcome has its status and exact message, the
    /// invite stores only the hash of its token and a random password and mails the link, and a failure is answered 500.
    /// </summary>
    public partial class PortalServicesTests
    {
        private const string ResetUrl = "http://localhost:5187/reset-password";

        private readonly FakeCongregationPortalRepository _portal = new();
        private readonly FakePortalUserRepository _users = new();
        private readonly FakeSmtpMailService _mail = new();

        [System.Text.RegularExpressions.GeneratedRegex("token=([0-9a-f]{64})")]
        private static partial System.Text.RegularExpressions.Regex TokenInMail { get; }

        private static UserContextData Provincial()
        {
            return new UserContextData { UserId = 40, CongregationId = 9, ProvinceId = 5, PortalRole = (int)CongregationPortalRole.Provincial };
        }

        private static UserContextData LocalSuperior()
        {
            return new UserContextData { UserId = 41, CongregationId = 9, ProvinceId = 5, HouseId = 17, PortalRole = (int)CongregationPortalRole.LocalSuperior };
        }

        private static UserContextData Staff()
        {
            return new UserContextData { UserId = 7, DioceseId = 3, RoleId = 1 };
        }

        private PortalUserService Users(UserContextData user, string resetUrl = ResetUrl)
        {
            return new PortalUserService(_users, _mail, new FixedResetSettingMonitor(resetUrl), user, NullLogger<PortalUserService>.Instance);
        }

        [Fact]
        public async Task Dashboard_CongregationAccount_AnswersTheCounts()
        {
            var result = await new PortalDashboardService(_portal, LocalSuperior(), NullLogger<PortalDashboardService>.Instance).GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<PortalDashboardResult>(result.ResultData).DioceseCount);
        }

        [Fact]
        public async Task ReadServices_StaffToken_Answer401WithoutReading()
        {
            var dashboard = await new PortalDashboardService(_portal, Staff(), NullLogger<PortalDashboardService>.Instance).GetDashboardAsync();
            var presences = await new PortalPresenceService(_portal, Staff(), NullLogger<PortalPresenceService>.Instance).GetPresenceListAsync(new PortalPresenceQueryDTO());
            var presence = await new PortalPresenceService(_portal, Staff(), NullLogger<PortalPresenceService>.Instance).GetPresenceByIdAsync(1);
            var houses = await new PortalHouseService(_portal, new FakePortalScreenRepository(), new UserContextData(), NullLogger<PortalHouseService>.Instance).GetHouseOptionsAsync(new PortalHouseOptionQueryDTO());

            Assert.All([dashboard, presences, presence, houses], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _portal.Calls);
        }

        [Fact]
        public async Task ReadServices_RepositoryThrows_Answer500()
        {
            _portal.Throws = true;

            var dashboard = await new PortalDashboardService(_portal, Provincial(), NullLogger<PortalDashboardService>.Instance).GetDashboardAsync();
            var presences = await new PortalPresenceService(_portal, Provincial(), NullLogger<PortalPresenceService>.Instance).GetPresenceListAsync(new PortalPresenceQueryDTO());
            var presence = await new PortalPresenceService(_portal, Provincial(), NullLogger<PortalPresenceService>.Instance).GetPresenceByIdAsync(1);
            var houses = await new PortalHouseService(_portal, new FakePortalScreenRepository(), Provincial(), NullLogger<PortalHouseService>.Instance).GetHouseOptionsAsync(new PortalHouseOptionQueryDTO());

            Assert.All([dashboard, presences, presence, houses], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }

        [Fact]
        public async Task Presence_OutsideTheScope_Answers404()
        {
            var result = await new PortalPresenceService(_portal, LocalSuperior(), NullLogger<PortalPresenceService>.Instance).GetPresenceByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task Presence_InScope_AnswersIt()
        {
            _portal.Presence = new PortalPresenceResult { Id = 4, DioceseName = "Diocese One" };

            var result = await new PortalPresenceService(_portal, Provincial(), NullLogger<PortalPresenceService>.Instance).GetPresenceByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_portal.Presence, result.ResultData);
        }

        [Fact]
        public async Task PresenceListAndHouseOptions_Provincial_AnswerData()
        {
            var list = await new PortalPresenceService(_portal, Provincial(), NullLogger<PortalPresenceService>.Instance).GetPresenceListAsync(new PortalPresenceQueryDTO { PageSize = 100 });
            var houses = await new PortalHouseService(_portal, new FakePortalScreenRepository(), Provincial(), NullLogger<PortalHouseService>.Instance).GetHouseOptionsAsync(new PortalHouseOptionQueryDTO());

            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.IsType<PagedResult<PortalPresenceListResult>>(list.ResultData);
            Assert.Equal(ErrorCodes.Success, houses.StatusCode);
            Assert.IsType<PortalHouseOptionsResult>(houses.ResultData);
        }

        [Fact]
        public async Task Users_LocalSuperior_IsRefusedOnEveryAction()
        {
            var service = Users(LocalSuperior());

            ResultArgs[] results =
            [
                await service.GetUserListAsync(new PortalUserQueryDTO()),
                await service.GetUserByIdAsync(1),
                await service.AddUserAsync(new PortalUserBaseDTO()),
                await service.UpdateUserAsync(new PortalUserDTO()),
                await service.DeactivateUserAsync(new PortalUserIdDTO { Id = 1 }),
                await service.ResetUserPasswordAsync(new PortalUserIdDTO { Id = 1 })
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
                Assert.Equal(CongregationPortalMessages.ProvincialOnly, result.StatusMessage);
            });
            Assert.Empty(_users.Calls);
        }

        [Fact]
        public async Task Users_StaffToken_IsRefused401()
        {
            var result = await Users(Staff()).GetUserListAsync(new PortalUserQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_users.Calls);
        }

        [Fact]
        public async Task GetUserList_Provincial_AnswersThePage()
        {
            var result = await Users(Provincial()).GetUserListAsync(new PortalUserQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task GetUser_AnotherCongregationsAccount_Answers404()
        {
            var result = await Users(Provincial()).GetUserByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task AddUser_Success_CreatesWithARandomPasswordAndMailsTheInviteWhoseHashIsStored()
        {
            _users.Outcome = 77;

            var result = await Users(Provincial()).AddUserAsync(new PortalUserBaseDTO { FirstName = "Anna", LastName = "Lee", Email = " anna@example.org ", HouseId = 17 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(77, result.ResultData);
            Assert.Equal(CongregationPortalLimits.InvitePasswordLength, _users.InvitePassword!.Length);
            Assert.Equal("anna@example.org", _mail.To);
            string token = TokenInMail.Match(_mail.Body!).Groups[1].Value;
            Assert.Equal(HashEncryption.Sha256Hex(token), _users.LastTokenHash);
            Assert.Contains(ResetUrl + "?token=", _mail.Body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task AddUser_NoResetPage_SavesWithoutMail()
        {
            _users.Outcome = 77;

            var result = await Users(Provincial(), string.Empty).AddUserAsync(new PortalUserBaseDTO { FirstName = "Anna", Email = "anna@example.org", HouseId = 17 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task AddUser_MailThrows_StillSaved()
        {
            _users.Outcome = 77;
            _mail.Throws = true;

            var result = await Users(Provincial()).AddUserAsync(new PortalUserBaseDTO { FirstName = "Anna", Email = "anna@example.org", HouseId = 17 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
        }

        [Theory]
        [InlineData((int)CongregationUserOutcome.EmailExists, 409, CongregationPortalMessages.EmailExists)]
        [InlineData((int)CongregationUserOutcome.HouseInvalid, 422, CongregationPortalMessages.HouseInvalid)]
        [InlineData((int)CongregationUserOutcome.ProvinceInvalid, 500, ErrorMessages.SaveFailed)]
        public async Task AddUser_Refused_MapsTheOutcomeAndSendsNoMail(int outcome, long status, string message)
        {
            _users.Outcome = outcome;

            var result = await Users(Provincial()).AddUserAsync(new PortalUserBaseDTO { Email = "anna@example.org" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(0, _mail.Mails);
        }

        [Theory]
        [InlineData((int)CongregationUserOutcome.Done, 200, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)CongregationUserOutcome.NotFound, 404, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationUserOutcome.EmailExists, 409, CongregationPortalMessages.EmailExists)]
        [InlineData((int)CongregationUserOutcome.HouseInvalid, 422, CongregationPortalMessages.HouseInvalid)]
        [InlineData((int)CongregationUserOutcome.CongregationNotFound, 500, ErrorMessages.SaveFailed)]
        public async Task UpdateUser_MapsTheOutcome(int outcome, long status, string message)
        {
            _users.Outcome = outcome;

            var result = await Users(Provincial()).UpdateUserAsync(new PortalUserDTO { Id = 7 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, 200, CongregationPortalMessages.UserDeactivated)]
        [InlineData(0, 404, ErrorMessages.NoRecordFound)]
        public async Task DeactivateUser_MapsTheOutcome(int outcome, long status, string message)
        {
            _users.Outcome = outcome;

            var result = await Users(Provincial()).DeactivateUserAsync(new PortalUserIdDTO { Id = 7 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ResetUserPassword_Success_MailsANewLinkWhoseHashIsStored()
        {
            _users.User = new PortalUserResult { Id = 7, FirstName = "Anna", Email = "anna@example.org" };

            var result = await Users(Provincial()).ResetUserPasswordAsync(new PortalUserIdDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(CongregationPortalMessages.ResetLinkSent, result.StatusMessage);
            Assert.Equal("anna@example.org", _mail.To);
            string token = TokenInMail.Match(_mail.Body!).Groups[1].Value;
            Assert.Equal(HashEncryption.Sha256Hex(token), _users.LastTokenHash);
        }

        [Fact]
        public async Task ResetUserPassword_NotInScope_Answers404AndSendsNothing()
        {
            _users.Outcome = 0;

            var result = await Users(Provincial()).ResetUserPasswordAsync(new PortalUserIdDTO { Id = 7 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal(0, _mail.Mails);
        }

        [Fact]
        public async Task UserActions_RepositoryThrows_Answer500()
        {
            _users.Throws = true;
            var service = Users(Provincial());

            ResultArgs[] results =
            [
                await service.GetUserListAsync(new PortalUserQueryDTO()),
                await service.GetUserByIdAsync(1),
                await service.AddUserAsync(new PortalUserBaseDTO()),
                await service.UpdateUserAsync(new PortalUserDTO()),
                await service.DeactivateUserAsync(new PortalUserIdDTO { Id = 1 }),
                await service.ResetUserPasswordAsync(new PortalUserIdDTO { Id = 1 })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }
    }
}
