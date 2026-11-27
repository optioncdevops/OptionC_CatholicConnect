namespace CatholicConnect.DPCommon.Application.Tests.Services.LegacySync
{
    /// <summary>
    /// Tests for <see cref="LegacySyncService"/> of the DPCommon library (owner decisions O16 to O18): the outcome of every diocese, parish and delete copy (Done,
    /// Skipped, Failed) that decides whether the background worker ends or retries a queue row, the per-account legacy login (create, update, refusal, no
    /// fallback for a refusal), the sweep of removed accounts, and no method throwing.
    /// </summary>
    public class LegacySyncServiceTests
    {
        private readonly FakeLegacySyncRepository _repository = new();
        private readonly FakeLegacyDioceseSyncClient _client = new();

        private LegacySyncService Service()
        {
            return new LegacySyncService(_repository, _client, NullLogger<LegacySyncService>.Instance);
        }

        private static LegacySyncDioceseResult Diocese(int id = 7, int? legacyDioceseId = null)
        {
            return new LegacySyncDioceseResult { Id = id, Name = "E2E Diocese", AddressLine1 = "1 Square", City = "Town", StateCode = "DE", StateName = "Delaware", ZipCode = "19801", CountryName = "United States", Phone = "5550001", AdminFirstName = "Ada", AdminLastName = "Admin", AdminEmail = "ada@e2e.local", LegacyDioceseId = legacyDioceseId };
        }

        private static LegacySyncParishResult Parish(int id = 11, int? legacyDioceseId = 501, int? legacyParishId = null)
        {
            return new LegacySyncParishResult { Id = id, DioceseId = 7, Code = "P11", Name = "E2E Parish", City = "Town", StateCode = "DE", LegacyDioceseId = legacyDioceseId, LegacyParishId = legacyParishId };
        }

        private static LegacySyncUserResult User(int id = 21, int? linkedLegacyDioceseId = null, int? siteLoginId = null)
        {
            return new LegacySyncUserResult { Id = id, DioceseId = 7, Email = "bea@e2e.local", FirstName = "Bea", LastName = "Brown", IsUsable = true, LegacyDioceseId = 501, LinkedLegacyDioceseId = linkedLegacyDioceseId, LegacySiteLoginId = siteLoginId };
        }

        [Fact]
        public async Task SyncDioceseAsync_Linked_UpdatesTheLegacyDioceseAndQueuesItsPendingParishes()
        {
            var diocese = Diocese(7, 501);
            diocese.IsClosed = true;
            diocese.StateCode = null;
            _repository.Dioceses[7] = diocese;

            Assert.Equal(LegacySyncOutcome.Done, await Service().SyncDioceseAsync(7));

            var request = Assert.Single(_client.DioceseUpdates);
            Assert.Equal(501, request.LegacyDioceseId);
            Assert.Equal("Delaware", request.State);
            Assert.True(request.IsClosed);
            Assert.Empty(_client.DioceseRequests);
            Assert.Equal(7, Assert.Single(_repository.PendingParishDioceses));
        }

        [Fact]
        public async Task SyncDioceseAsync_LinkedUpdateRefused_FailsSoTheRowIsRetried()
        {
            _repository.Dioceses[7] = Diocese(7, 501);
            _client.UpdateResult = false;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncDioceseAsync(7));
            Assert.Empty(_repository.PendingParishDioceses);
        }

        [Fact]
        public async Task SyncDioceseAsync_Unlinked_CreatesWithARandomPasswordStoresTheLinkAndQueuesTheParishes()
        {
            _repository.Dioceses[7] = Diocese();

            Assert.Equal(LegacySyncOutcome.Done, await Service().SyncDioceseAsync(7));

            var request = Assert.Single(_client.DioceseRequests);
            Assert.Equal(LegacySyncLimits.RandomPasswordLength, request.Password.Length);
            Assert.Equal("ada@e2e.local", request.AdminEmail);
            var (dioceseId, link) = Assert.Single(_repository.SavedDioceseLinks);
            Assert.Equal(7, dioceseId);
            Assert.Equal(601, link.LegacySiteLoginId);
            Assert.Equal(7, Assert.Single(_repository.PendingParishDioceses));
        }

        [Fact]
        public async Task SyncDioceseAsync_CreateFailsOrLinkNotStored_Fails()
        {
            _repository.Dioceses[7] = Diocese();
            _client.DioceseLink = null;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncDioceseAsync(7));
            Assert.Empty(_repository.SavedDioceseLinks);

            _client.DioceseLink = new LegacyDioceseLink { LegacyDioceseId = 501, LegacySiteLoginId = 601 };
            _repository.DioceseLinkResult = -1;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncDioceseAsync(7));
            Assert.Empty(_repository.PendingParishDioceses);
        }

        [Fact]
        public async Task SyncDioceseAsync_DeletedUnknownOrNoAdministrator_IsSkippedWithoutACall()
        {
            var deleted = Diocese(8);
            deleted.IsDeleted = true;
            _repository.Dioceses[8] = deleted;
            var noAdmin = Diocese(9);
            noAdmin.AdminEmail = null;
            _repository.Dioceses[9] = noAdmin;

            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncDioceseAsync(8));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncDioceseAsync(9));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncDioceseAsync(404));
            Assert.Empty(_client.DioceseRequests);
            Assert.Empty(_client.DioceseUpdates);
        }

        [Fact]
        public async Task SyncParishAsync_Linked_UpdatesTheLegacyParish()
        {
            _repository.Parishes[11] = Parish(11, 501, -5);

            Assert.Equal(LegacySyncOutcome.Done, await Service().SyncParishAsync(11));

            var update = Assert.Single(_client.ParishUpdates);
            Assert.Equal(-5, update.LegacyParishId);
            Assert.Equal("P11", update.Code);
            Assert.Empty(_client.ParishRequests);
        }

        [Fact]
        public async Task SyncParishAsync_LinkedUpdateRefused_Fails()
        {
            _repository.Parishes[11] = Parish(11, 501, -5);
            _client.UpdateResult = false;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncParishAsync(11));
        }

        [Fact]
        public async Task SyncParishAsync_UnlinkedOfALinkedDiocese_CreatesAndStoresTheLegacyParish()
        {
            _repository.Parishes[11] = Parish();

            Assert.Equal(LegacySyncOutcome.Done, await Service().SyncParishAsync(11));

            Assert.Equal(501, Assert.Single(_client.ParishRequests).LegacyDioceseId);
            Assert.Equal((11, -701), Assert.Single(_repository.SavedParishLinks));
        }

        [Fact]
        public async Task SyncParishAsync_CreateFailsOrLinkNotStored_Fails()
        {
            _repository.Parishes[11] = Parish();
            _client.ParishId = null;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncParishAsync(11));

            _client.ParishId = -701;
            _repository.ParishLinkResult = -1;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncParishAsync(11));
        }

        [Fact]
        public async Task SyncParishAsync_DioceseNotLinkedMissionDeletedOrUnknown_IsSkippedWithoutACall()
        {
            _repository.Parishes[11] = Parish(11, null);
            var mission = Parish(12);
            mission.MainParishId = 11;
            _repository.Parishes[12] = mission;
            var deleted = Parish(13, 501, -5);
            deleted.IsDeleted = true;
            _repository.Parishes[13] = deleted;

            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncParishAsync(11));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncParishAsync(12));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncParishAsync(13));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().SyncParishAsync(404));
            Assert.Empty(_client.ParishRequests);
            Assert.Empty(_client.ParishUpdates);
        }

        [Fact]
        public async Task DeleteDioceseAsync_LinkedNotLinkedOrRefused_GivesTheMatchingOutcome()
        {
            _repository.Dioceses[7] = Diocese(7, 501);
            _repository.Dioceses[8] = Diocese(8);

            Assert.Equal(LegacySyncOutcome.Done, await Service().DeleteDioceseAsync(7));
            Assert.Equal("Diocese:501", Assert.Single(_client.Deletes));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().DeleteDioceseAsync(8));

            _client.DeleteResult = false;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().DeleteDioceseAsync(7));
        }

        [Fact]
        public async Task DeleteParishAsync_LinkedNotLinkedOrRefused_GivesTheMatchingOutcome()
        {
            _repository.Parishes[11] = Parish(11, 501, -5);
            _repository.Parishes[12] = Parish(12);

            Assert.Equal(LegacySyncOutcome.Done, await Service().DeleteParishAsync(11));
            Assert.Equal("Parish:501:-5", Assert.Single(_client.Deletes));
            Assert.Equal(LegacySyncOutcome.Skipped, await Service().DeleteParishAsync(12));

            _client.DeleteResult = false;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().DeleteParishAsync(11));
        }

        [Fact]
        public async Task SyncUserAsync_AccountWithoutLogin_CreatesAndStoresItsOwnLogin()
        {
            _repository.Users[21] = User();

            Assert.Equal(801, await Service().SyncUserAsync(21));

            var request = Assert.Single(_client.UserRequests);
            Assert.Equal(501, request.LegacyDioceseId);
            Assert.Equal(0, request.LegacySiteLoginId);
            Assert.Equal("bea@e2e.local", request.Email);
            Assert.False(request.ReEnable);
            var (userId, legacyDioceseId, link) = Assert.Single(_repository.SavedUserLinks);
            Assert.Equal((21, 501, 801, 901), (userId, legacyDioceseId, link.LegacySiteLoginId, link.LegacyUserId));
        }

        [Fact]
        public async Task SyncUserAsync_LoginOfTheSameLegacyDiocese_IsSentAndReEnabledOnlyWhenCatholicConnectDisabledIt()
        {
            _repository.Users[21] = User(linkedLegacyDioceseId: 501, siteLoginId: 777);
            var disabled = User(22, 501, 778);
            disabled.IsDisabled = true;
            _repository.Users[22] = disabled;

            _ = await Service().SyncUserAsync(21);
            _ = await Service().SyncUserAsync(22);

            Assert.Equal((777, false), (_client.UserRequests[0].LegacySiteLoginId, _client.UserRequests[0].ReEnable));
            Assert.Equal((778, true), (_client.UserRequests[1].LegacySiteLoginId, _client.UserRequests[1].ReEnable));
        }

        [Fact]
        public async Task SyncUserAsync_AccountMovedToAnotherLegacyDiocese_AsksForANewLogin()
        {
            _repository.Users[21] = User(linkedLegacyDioceseId: 499, siteLoginId: 777);

            _ = await Service().SyncUserAsync(21);

            Assert.Equal(0, Assert.Single(_client.UserRequests).LegacySiteLoginId);
        }

        [Fact]
        public async Task SyncUserAsync_LegacyRefusesOrLoginHeldByAnother_AnswersNoLogin()
        {
            _client.UserLink = new LegacyUserLink();
            _repository.Users[21] = User(linkedLegacyDioceseId: 501, siteLoginId: 777);

            Assert.Equal(0, await Service().SyncUserAsync(21));
            Assert.Empty(_repository.SavedUserLinks);

            _client.UserLink = new LegacyUserLink { LegacySiteLoginId = 801 };
            _repository.UserLinkResult = -1;

            Assert.Equal(0, await Service().SyncUserAsync(21));
        }

        [Fact]
        public async Task SyncUserAsync_LegacyUnreachableOrNotConfigured_AnswersNull()
        {
            _repository.Users[21] = User(linkedLegacyDioceseId: 501, siteLoginId: 777);
            _client.UserLink = null;

            Assert.Null(await Service().SyncUserAsync(21));

            _client.IsConfigured = false;

            Assert.Null(await Service().SyncUserAsync(21));
        }

        [Fact]
        public async Task SyncUserAsync_NotUsableUnknownOrDioceseNotLinked_AnswersNoLoginWithoutACall()
        {
            var inactive = User(21);
            inactive.IsUsable = false;
            _repository.Users[21] = inactive;
            var unlinked = User(22);
            unlinked.LegacyDioceseId = null;
            _repository.Users[22] = unlinked;
            var noEmail = User(23);
            noEmail.Email = null;
            _repository.Users[23] = noEmail;

            Assert.Equal(0, await Service().SyncUserAsync(21));
            Assert.Equal(0, await Service().SyncUserAsync(22));
            Assert.Equal(0, await Service().SyncUserAsync(23));
            Assert.Equal(0, await Service().SyncUserAsync(404));
            Assert.Empty(_client.UserRequests);
        }

        [Fact]
        public async Task DisableRemovedUsersAsync_ConfirmedLogins_AreMarkedDisabled()
        {
            _repository.RemovedUsers = [new LegacySyncRemovedUserResult { UserId = 31, LegacyDioceseId = 501, LegacySiteLoginId = 811 }, new LegacySyncRemovedUserResult { UserId = 32, LegacyDioceseId = 502, LegacySiteLoginId = 812 }];

            Assert.Equal(2, await Service().DisableRemovedUsersAsync());

            Assert.Equal(["501:811", "502:812"], _client.Disables);
            Assert.Equal(["31:811", "32:812"], _repository.DisabledUsers);
        }

        [Fact]
        public async Task DisableRemovedUsersAsync_LegacyRefuses_StopsAtTheFirstFailure()
        {
            _client.DisableResult = false;
            _repository.RemovedUsers = [new LegacySyncRemovedUserResult { UserId = 31, LegacyDioceseId = 501, LegacySiteLoginId = 811 }, new LegacySyncRemovedUserResult { UserId = 32, LegacyDioceseId = 501, LegacySiteLoginId = 812 }];

            Assert.Equal(0, await Service().DisableRemovedUsersAsync());
            Assert.Equal("501:811", Assert.Single(_client.Disables));
            Assert.Empty(_repository.DisabledUsers);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_FailsWithoutThrowing()
        {
            _repository.Throw = true;

            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncDioceseAsync(7));
            Assert.Equal(LegacySyncOutcome.Failed, await Service().SyncParishAsync(11));
            Assert.Equal(LegacySyncOutcome.Failed, await Service().DeleteDioceseAsync(7));
            Assert.Equal(LegacySyncOutcome.Failed, await Service().DeleteParishAsync(11));
            Assert.Null(await Service().SyncUserAsync(21));
            Assert.Equal(0, await Service().DisableRemovedUsersAsync());
        }
    }
}
