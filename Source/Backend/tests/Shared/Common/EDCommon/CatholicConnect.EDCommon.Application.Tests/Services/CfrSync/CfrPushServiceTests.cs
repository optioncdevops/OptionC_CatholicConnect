namespace CatholicConnect.EDCommon.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrPushService"/>: every push goes to both CFR products (Event, then Donor) with one audit row per product; the body of the organisation and user
    /// requests (no password, the administrator role), the create-then-update rule of a user, the combined row (Success only when both products accept, the refusing product named
    /// in the message), and that a refusal, an exception or a failed audit write never throws.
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
            Assert.Equal([(HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath, EDApp.Event), (HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath, EDApp.Donor)], _client.Requests.Select(sent => (sent.Method, sent.Path, sent.Product)));
            Assert.Equal(_client.Requests[0].Body, _client.Requests[1].Body);
            var request = _client.Requests[0];
            Assert.Contains("\"productOrgId\":12", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"orgName\":\"Org\"", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"city\":\"Austin\"", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"contactPerson\":\"Ann Lee\"", request.Body, StringComparison.Ordinal);
            Assert.Equal([(int)EDApp.Event, (int)EDApp.Donor], _repository.Audit.Select(audit => audit.ProductId));
            Assert.All(_repository.Audit, audit => Assert.Equal((12, runId, CfrSyncConstants.OrganizationEntity, "12", "Org", true, "Created"), (audit.OrganizationId, audit.RunId, audit.EntityType, audit.Identifier, audit.DisplayName, audit.Success, audit.Outcome)));
        }

        [Fact]
        public async Task PushOrganizationAsync_RefusedByOneProduct_StillSendsTheOtherAndNamesTheRefusingProduct()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 422, ErrorBody = "invalid" });

            var row = await Service().PushOrganizationAsync(Organization(), null, Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal("Event: CFR refused the request. Status 422: invalid", row.ErrorMessage);
            Assert.Equal(2, _client.Requests.Count);
            Assert.Equal([(EDApp.Event, false, "CFR refused the request. Status 422: invalid"), (EDApp.Donor, true, null)], _repository.Audit.Select(audit => ((EDApp)audit.ProductId, audit.Success, audit.ErrorMessage)));
        }

        [Fact]
        public async Task PushOrganizationAsync_RefusedByBothProducts_ListsBothMessages()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 422, ErrorBody = "invalid" });
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 500, ErrorBody = "down" });

            var row = await Service().PushOrganizationAsync(Organization(), null, Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal("Event: CFR refused the request. Status 422: invalid | Donor: CFR refused the request. Status 500: down", row.ErrorMessage);
        }

        [Fact]
        public async Task PushOrganizationAsync_ClientThrows_ReturnsAFailedRowWithTheCatalogMessage()
        {
            _client.Throws = true;

            var row = await Service().PushOrganizationAsync(Organization(), null, Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal($"Event: {EDCommonMessages.CfrSyncRequestFailed} | Donor: {EDCommonMessages.CfrSyncRequestFailed}", row.ErrorMessage);
            Assert.Equal(2, _repository.Audit.Count);
            Assert.All(_repository.Audit, audit => Assert.Equal((false, EDCommonMessages.CfrSyncRequestFailed), (audit.Success, audit.ErrorMessage)));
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
            Assert.Equal([(HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Event), (HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Donor)], _client.Requests.Select(sent => (sent.Method, sent.Path, sent.Product)));
            var request = _client.Requests[1];
            Assert.Contains("\"externalUserId\":\"34\"", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"productOrgId\":12", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"email\":\"ann@example.org\"", request.Body, StringComparison.Ordinal);
            Assert.Contains($"\"roleId\":{CfrSyncConstants.AdministratorRoleId}", request.Body, StringComparison.Ordinal);
            Assert.Contains("\"password\":\"Secret#123\"", request.Body, StringComparison.Ordinal);
            Assert.Equal([((int)EDApp.Event, true), ((int)EDApp.Donor, true)], _repository.Audit.Select(audit => (audit.ProductId, audit.Success)));
        }

        [Fact]
        public async Task PushUserAsync_CfrAlreadyHasTheUser_SendsTheUpdateWithTheSameBody()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = (int)HttpStatusCode.Conflict });
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = true, StatusCode = 200, Outcome = "Updated" });

            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.True(row.Success);
            Assert.Equal("Updated", row.Outcome);
            Assert.Equal([(HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Event), (HttpMethod.Put, CfrSyncConstants.UpdateUserPath + "34", EDApp.Event), (HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Donor)], _client.Requests.Select(request => (request.Method, request.Path, request.Product)));
            Assert.Equal(_client.Requests[0].Body, _client.Requests[1].Body);
        }

        [Fact]
        public async Task PushUserAsync_UpdateRefused_ReturnsTheReason()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = (int)HttpStatusCode.Conflict });
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 500, ErrorBody = "down" });

            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal("Event: CFR refused the request. Status 500: down", row.ErrorMessage);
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
            Assert.Equal([(int)EDApp.Event, (int)EDApp.Donor], _repository.Audit.Select(audit => audit.ProductId));
            Assert.All(_repository.Audit, audit => Assert.Equal((false, EDCommonMessages.CfrSyncUserNameRequired), (audit.Success, audit.ErrorMessage)));
        }

        [Fact]
        public async Task PushUserAsync_ClientThrows_ReturnsAFailedRowWithTheCatalogMessage()
        {
            _client.Throws = true;

            var row = await Service().PushUserAsync(User(), Guid.NewGuid());

            Assert.False(row.Success);
            Assert.Equal($"Event: {EDCommonMessages.CfrSyncRequestFailed} | Donor: {EDCommonMessages.CfrSyncRequestFailed}", row.ErrorMessage);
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
