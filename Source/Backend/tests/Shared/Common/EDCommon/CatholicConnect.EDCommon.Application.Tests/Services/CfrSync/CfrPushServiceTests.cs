namespace CatholicConnect.EDCommon.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrPushService"/>: the body of the organisation and user requests (no password, the administrator role), the create-then-update rule of a user, the audit
    /// row of every push, and that a refusal, an exception or a failed audit write never throws.
    /// </summary>
    public class CfrPushServiceTests
    {
        private readonly FakeCfrSyncRepository _repository = new();
        private readonly FakeCfrSyncClient _client = new();

        private CfrPushService Service()
        {
            return new CfrPushService(_repository, _client, NullLogger<CfrPushService>.Instance);
        }

        private static CfrOrganizationSourceResult Organization()
        {
            return new CfrOrganizationSourceResult { OrganizationId = 12, OrganizationName = "Org", OrgState = "TX", OrgCountry = "USA", OrgAddress = "1 Main St", OrgCity = "Austin", OrgPostalCode = "78701", OrgMainPhone = "5551234567", OrganizationEmail = "org@example.org" };
        }

        private static CfrUserSourceResult User()
        {
            return new CfrUserSourceResult { UserId = 34, OrganizationId = 12, FirstName = "Ann", LastName = "Lee", LoginEmail = "ann@example.org", Password = "Secret#123" };
        }

        [Fact]
        public async Task PushOrganizationAsync_Accepted_SendsTheUpsertAndAuditsSuccess()
        {
            var runId = Guid.NewGuid();

            var row = await Service().PushOrganizationAsync(Organization(), "Ann Lee", runId);

            Assert.True(row.Success);
            Assert.Equal("Created", row.Outcome);
            Assert.Null(row.ErrorMessage);
            var request = Assert.Single(_client.Requests);
            Assert.Equal((HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath), (request.Method, request.Path));
            Assert.Contains("\"productOrgId\":12", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"orgName\":\"Org\"", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"city\":\"Austin\"", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"contactPerson\":\"Ann Lee\"", request.Body, StringComparison.Ordinal);
            var audit = Assert.Single(_repository.Audit);
            Assert.Equal((12, runId, CfrSyncConstants.OrganizationEntity, "12", "Org", true, "Created"), (audit.OrganizationId, audit.RunId, audit.EntityType, audit.Identifier, audit.DisplayName, audit.Success, audit.Outcome));
        }

        [Fact]
        public async Task PushOrganizationAsync_Refused_ReturnsTheReasonAndAuditsFailure()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 422, ErrorBody = "invalid" });

            var row = await Service().PushOrganizationAsync(Organization(), null, Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal("CFR Refused The Request. Status 422: invalid", row.ErrorMessage);
            Assert.Equal(row.ErrorMessage, Assert.Single(_repository.Audit).ErrorMessage);
        }

        [Fact]
        public async Task PushOrganizationAsync_ClientThrows_ReturnsAFailedRowWithTheCatalogMessage()
        {
            _client.Throws = true;

            var row = await Service().PushOrganizationAsync(Organization(), null, Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal(EDCommonMessages.CfrSyncRequestFailed, row.ErrorMessage);
            Assert.False(Assert.Single(_repository.Audit).Success);
        }

        [Fact]
        public async Task PushOrganizationAsync_AuditWriteFails_StillReturnsTheRow()
        {
            _repository.AuditThrows = true;

            var row = await Service().PushOrganizationAsync(Organization(), null, Guid.NewGuid());

            Assert.True(row.Success);
        }

        [Fact]
        public async Task PushUserAsync_Accepted_SendsTheCreateWithTheAdministratorRoleAndThePassword()
        {
            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.True(row.Success);
            Assert.Equal((CfrSyncConstants.UserEntity, "34", "Ann Lee"), (row.EntityType, row.Identifier, row.DisplayName));
            var request = Assert.Single(_client.Requests);
            Assert.Equal((HttpMethod.Post, CfrSyncConstants.CreateUserPath), (request.Method, request.Path));
            Assert.Contains("\"externalUserId\":\"34\"", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"productOrgId\":12", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"email\":\"ann@example.org\"", request.Body, StringComparison.Ordinal);
            Assert.Contains($"\"roleId\":{CfrSyncConstants.AdministratorRoleId}", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"password\":\"Secret#123\"", request.Body, StringComparison.Ordinal);
            Assert.True(Assert.Single(_repository.Audit).Success);
        }

        [Fact]
        public async Task PushUserAsync_CfrAlreadyHasTheUser_SendsTheUpdateWithTheSameBody()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = (int)HttpStatusCode.Conflict });
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = true, StatusCode = 200, Outcome = "Updated" });

            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.True(row.Success);
            Assert.Equal("Updated", row.Outcome);
            Assert.Equal([(HttpMethod.Post, CfrSyncConstants.CreateUserPath), (HttpMethod.Put, CfrSyncConstants.UpdateUserPath + "34")], _client.Requests.Select(request => (request.Method, request.Path)));
            Assert.Equal(_client.Requests[0].Body, _client.Requests[1].Body);
        }

        [Fact]
        public async Task PushUserAsync_UpdateRefused_ReturnsTheReason()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = (int)HttpStatusCode.Conflict });
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 500, ErrorBody = "down" });

            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal("CFR Refused The Request. Status 500: down", row.ErrorMessage);
        }

        [Theory]
        [InlineData(null, "Lee")]
        [InlineData("Ann", null)]
        [InlineData("Ann", "  ")]
        [InlineData("", "Lee")]
        public async Task PushUserAsync_NameMissing_SendsNothingAndAuditsTheFailedRow(string? firstName, string? lastName)
        {
            var user = User();
            user.FirstName = firstName!;
            user.LastName = lastName!;

            var row = await Service().PushUserAsync(user, Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal(EDCommonMessages.CfrSyncUserNameRequired, row.ErrorMessage);
            Assert.Empty(_client.Requests);
            var audit = Assert.Single(_repository.Audit);
            Assert.False(audit.Success);
            Assert.Equal(EDCommonMessages.CfrSyncUserNameRequired, audit.ErrorMessage);
        }

        [Fact]
        public async Task PushUserAsync_ClientThrows_ReturnsAFailedRowWithTheCatalogMessage()
        {
            _client.Throws = true;

            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal(EDCommonMessages.CfrSyncRequestFailed, row.ErrorMessage);
        }

        [Fact]
        public async Task PushUserAsync_NullUser_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().PushUserAsync(null!, Guid.NewGuid()));
        }

        [Fact]
        public async Task PushOrganizationAsync_NullOrganization_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().PushOrganizationAsync(null!, null, Guid.NewGuid()));
        }
    }
}
