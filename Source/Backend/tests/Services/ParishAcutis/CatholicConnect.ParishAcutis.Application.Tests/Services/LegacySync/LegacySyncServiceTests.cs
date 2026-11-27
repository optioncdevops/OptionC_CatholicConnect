namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LegacySync
{
    /// <summary>
    /// Tests for <see cref="LegacySyncService"/> of the ParishAcutis API (owner decisions O16 to O18): a new diocese with a typed password is created in the
    /// legacy system inline (its link stored, its parishes queued); every other diocese save (linked, no password, not configured, inline failure) and every
    /// parish or delete copy is queued for the background worker; nothing throws.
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

        [Fact]
        public async Task SyncDioceseAsync_NewDioceseWithPassword_CreatesInlineStoresTheLinkAndQueuesTheParishes()
        {
            _repository.Dioceses[7] = Diocese();

            Assert.True(await Service().SyncDioceseAsync(7, "Typed1!pass"));

            var request = Assert.Single(_client.DioceseRequests);
            Assert.Equal("Typed1!pass", request.Password);
            Assert.Equal("ada@e2e.local", request.AdminEmail);
            Assert.Equal("DE", request.State);
            var (dioceseId, link) = Assert.Single(_repository.SavedDioceseLinks);
            Assert.Equal((7, 501, 601, 602), (dioceseId, link.LegacyDioceseId, link.LegacySiteLoginId, link.LegacyUserId));
            Assert.Equal(7, Assert.Single(_repository.PendingParishDioceses));
            Assert.Empty(_repository.Enqueued);
        }

        [Fact]
        public async Task SyncDioceseAsync_NoStateCode_SendsTheStateName()
        {
            var diocese = Diocese();
            diocese.StateCode = null;
            _repository.Dioceses[7] = diocese;

            _ = await Service().SyncDioceseAsync(7, "Typed1!pass");

            Assert.Equal("Delaware", Assert.Single(_client.DioceseRequests).State);
        }

        [Fact]
        public async Task SyncDioceseAsync_InlineCreateFailsOrLinkNotStored_QueuesTheDiocese()
        {
            _repository.Dioceses[7] = Diocese();
            _client.DioceseLink = null;

            Assert.True(await Service().SyncDioceseAsync(7, "Typed1!pass"));
            Assert.Equal("Diocese:7", Assert.Single(_repository.Enqueued));

            _client.DioceseLink = new LegacyDioceseLink { LegacyDioceseId = 501, LegacySiteLoginId = 601 };
            _repository.DioceseLinkResult = -1;

            Assert.True(await Service().SyncDioceseAsync(7, "Typed1!pass"));
            Assert.Equal(2, _repository.Enqueued.Count);
            Assert.Empty(_repository.PendingParishDioceses);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task SyncDioceseAsync_NoPassword_QueuesWithoutACall(string? password)
        {
            _repository.Dioceses[7] = Diocese();

            Assert.True(await Service().SyncDioceseAsync(7, password));

            Assert.Empty(_client.DioceseRequests);
            Assert.Equal("Diocese:7", Assert.Single(_repository.Enqueued));
        }

        [Fact]
        public async Task SyncDioceseAsync_LinkedDeletedNoAdministratorOrNotConfigured_QueuesWithoutACall()
        {
            _repository.Dioceses[7] = Diocese(7, 501);
            var deleted = Diocese(8);
            deleted.IsDeleted = true;
            _repository.Dioceses[8] = deleted;
            var noAdmin = Diocese(9);
            noAdmin.AdminEmail = " ";
            _repository.Dioceses[9] = noAdmin;

            Assert.True(await Service().SyncDioceseAsync(7, "Typed1!pass"));
            Assert.True(await Service().SyncDioceseAsync(8, "Typed1!pass"));
            Assert.True(await Service().SyncDioceseAsync(9, "Typed1!pass"));
            _client.IsConfigured = false;
            _repository.Dioceses[10] = Diocese(10);
            Assert.True(await Service().SyncDioceseAsync(10, "Typed1!pass"));

            Assert.Empty(_client.DioceseRequests);
            Assert.Equal(["Diocese:7", "Diocese:8", "Diocese:9", "Diocese:10"], _repository.Enqueued);
        }

        [Theory]
        [InlineData(LegacySyncKind.Parish, 11, "Parish:11")]
        [InlineData(LegacySyncKind.ParishDelete, 11, "ParishDelete:11")]
        [InlineData(LegacySyncKind.DioceseDelete, 7, "DioceseDelete:7")]
        public async Task QueueAsync_StoresTheRequestWithoutALegacyCall(LegacySyncKind kind, int entityId, string expected)
        {
            Assert.True(await Service().QueueAsync(kind, entityId));

            Assert.Equal(expected, Assert.Single(_repository.Enqueued));
            Assert.Empty(_client.DioceseRequests);
            Assert.Empty(_client.ParishRequests);
            Assert.Empty(_client.Deletes);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersFalseWithoutThrowing()
        {
            _repository.Throw = true;

            Assert.False(await Service().SyncDioceseAsync(7, "Typed1!pass"));
            Assert.False(await Service().QueueAsync(LegacySyncKind.Parish, 11));
        }

        [Fact]
        public async Task QueueAsync_RepositoryThrows_ReturnsFalseAndQueuesNothing()
        {
            _repository.Throw = true;

            Assert.False(await Service().QueueAsync(LegacySyncKind.ParishDelete, 12));

            Assert.Empty(_repository.Enqueued);
        }

        [Fact]
        public async Task SyncDioceseAsync_NullPasswordAndRepositoryThrows_ReturnsFalse()
        {
            _repository.Throw = true;

            Assert.False(await Service().SyncDioceseAsync(7, null));

            Assert.Empty(_client.DioceseRequests);
        }
    }
}
