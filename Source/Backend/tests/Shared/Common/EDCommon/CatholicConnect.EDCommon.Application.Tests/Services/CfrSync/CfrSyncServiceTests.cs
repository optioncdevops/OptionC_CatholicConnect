namespace CatholicConnect.EDCommon.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncService"/>: every outcome of the status, list, Enable CFR and Sync Users operations with its exact status code and message, the order and the
    /// content of the pushes (each to both CFR products, Event then Donor; owner 2026-12-03) (the organisation without a password, a user with its password), the audit rows, the batch, the automatic sync of a saved user (only for a migrated organisation and an eligible user, never throwing),
    /// the unauthenticated refusal and the exception paths.
    /// </summary>
    public class CfrSyncServiceTests
    {
        private readonly FakeCfrSyncRepository _repository = new();
        private readonly FakeCfrSyncClient _client = new();

        private CfrSyncService Service(UserContextData? user = null)
        {
            var push = new CfrPushService(_repository, _client, NullLogger<CfrPushService>.Instance);
            return new CfrSyncService(_repository, push, _client, user ?? TestUsers.SuperAdmin(), NullLogger<CfrSyncService>.Instance);
        }

        private static CfrSyncAuditResult Row(string entity, bool success, EDApp product)
        {
            return new CfrSyncAuditResult { EntityType = entity, Identifier = "1", Success = success, ProductId = (int)product };
        }

        private static List<CfrSyncAuditResult> Rows(string entity, bool success)
        {
            return [Row(entity, success, EDApp.Event), Row(entity, success, EDApp.Donor)];
        }

        private static CfrUserSourceResult User(int id)
        {
            return new CfrUserSourceResult { UserId = id, OrganizationId = 12, FirstName = "User", LastName = id.ToString(System.Globalization.CultureInfo.InvariantCulture), LoginEmail = $"user{id}@example.org" };
        }

        #region GetCfrSyncStatusAsync

        [Fact]
        public async Task GetCfrSyncStatusAsync_NothingPushed_ReturnsNotSynced()
        {
            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(CfrSyncConstants.NotSyncedStatus, Assert.IsType<CfrSyncOverviewResult>(result.ResultData).Status);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_OrganizationAndAdminAccepted_ReturnsSuccess()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Overview.Audit = [.. Rows(CfrSyncConstants.OrganizationEntity, true), .. Rows(CfrSyncConstants.UserEntity, true)];

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(CfrSyncConstants.SuccessStatus, Assert.IsType<CfrSyncOverviewResult>(result.ResultData).Status);
        }

        [Theory]
        [InlineData(EDApp.Event)]
        [InlineData(EDApp.Donor)]
        public async Task GetCfrSyncStatusAsync_AdminAcceptedByOnlyOneProduct_ReturnsNotSynced(EDApp product)
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Overview.Audit = [.. Rows(CfrSyncConstants.OrganizationEntity, true), Row(CfrSyncConstants.UserEntity, true, product)];

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(CfrSyncConstants.NotSyncedStatus, Assert.IsType<CfrSyncOverviewResult>(result.ResultData).Status);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_OrganizationAcceptedAndNoAdmin_ReturnsSuccess()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Overview.HasPrimaryAdmin = false;

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(CfrSyncConstants.SuccessStatus, Assert.IsType<CfrSyncOverviewResult>(result.ResultData).Status);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_AnyRowFailed_ReturnsFailed()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Overview.FailedCount = 1;

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(CfrSyncConstants.FailedStatus, Assert.IsType<CfrSyncOverviewResult>(result.ResultData).Status);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_OrganizationGone_ReturnsNotFound()
        {
            _repository.Overview = null;

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion GetCfrSyncStatusAsync

        #region GetCfrSyncListAsync

        [Fact]
        public async Task GetCfrSyncListAsync_Page_ReturnsItAndPassesTheQuery()
        {
            var query = new CfrSyncListQueryDTO { OrganizationId = 12, Search = "an" };

            var result = await Service().GetCfrSyncListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, Assert.Single(_repository.ListQueries));
        }

        [Fact]
        public async Task GetCfrSyncListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncListAsync(new CfrSyncListQueryDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.ListQueries);
        }

        [Fact]
        public async Task GetCfrSyncListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncListAsync(new CfrSyncListQueryDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCfrSyncListAsync_StatusTab_PassesTheStatusOnToTheRepository()
        {
            var query = new CfrSyncListQueryDTO { OrganizationId = 12, Status = CfrSyncStatusFilter.Failed };

            var result = await Service().GetCfrSyncListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(CfrSyncStatusFilter.Failed, Assert.Single(_repository.ListQueries).Status);
        }

        #endregion GetCfrSyncListAsync

        #region UpdateCfrEnabledAsync

        [Fact]
        public async Task UpdateCfrEnabledAsync_TurnedOn_SendsTheOrganizationThenThePrimaryAdminWithItsPassword()
        {
            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncCompleted, result.StatusMessage);
            Assert.Equal([(HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath, EDApp.Event), (HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath, EDApp.Donor), (HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Event), (HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Donor)], _client.Requests.Select(request => (request.Method, request.Path, request.Product)));
            Assert.DoesNotContain("password", _client.Requests[0].Body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"password\":", _client.Requests[2].Body, StringComparison.Ordinal);
            Assert.Contains("\"contactPerson\":\"Ann Lee\"", _client.Requests[0].Body, StringComparison.Ordinal);
            Assert.Contains($"\"roleId\":{CfrSyncConstants.AdministratorRoleId}", _client.Requests[2].Body, StringComparison.Ordinal);
            Assert.Equal([(CfrSyncConstants.OrganizationEntity, 1), (CfrSyncConstants.OrganizationEntity, 2), (CfrSyncConstants.UserEntity, 1), (CfrSyncConstants.UserEntity, 2)], _repository.Audit.Select(audit => (audit.EntityType, audit.ProductId)));
            Assert.All(_repository.Audit, audit => Assert.True(audit.Success));
            Assert.Equal([true], _repository.Saved.Select(saved => saved.IsEnabled));
            Assert.Equal(2, Assert.IsType<CfrSyncRunResult>(result.ResultData).Rows.Count);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_TurnedOff_SavesWithoutPushing()
        {
            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = false });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Empty(_client.Requests);
            Assert.Equal([false], _repository.Saved.Select(saved => saved.IsEnabled));
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_OrganizationAlreadySynced_SendsOnlyThePrimaryAdminThatIsMissing()
        {
            _repository.Overview!.HasBeenMigrated = true;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([(CfrSyncConstants.CreateUserPath, EDApp.Event), (CfrSyncConstants.CreateUserPath, EDApp.Donor)], _client.Requests.Select(request => (request.Path, request.Product)));
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_EverythingAlreadySynced_ReportsAlreadySynced()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Overview.Audit = Rows(CfrSyncConstants.UserEntity, true);

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncAlreadySynced, result.StatusMessage);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_NoPrimaryAdmin_ReturnsUnprocessableAndSavesNothing()
        {
            _repository.Overview!.HasPrimaryAdmin = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncAdminRequired, result.StatusMessage);
            Assert.Empty(_repository.Saved);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_NotConfigured_ReturnsPreconditionFailedAndSavesNothing()
        {
            _client.Configured = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.PreconditionFailed, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncNotConfigured, result.StatusMessage);
            Assert.Empty(_repository.Saved);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_OrganizationGone_ReturnsNotFound()
        {
            _repository.Overview = null;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_ProcedureAnswersOrganizationNotFound_ReturnsNotFound()
        {
            _repository.Outcome = new CfrSyncSaveResult { Result = (int)CfrSyncSaveStatus.OrganizationNotFound };

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_OrganizationRefused_KeepsTheSaveAndReportsIt()
        {
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 400, ErrorBody = "bad" });

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncSavedIncomplete, result.StatusMessage);
            Assert.Single(_repository.Saved);
            Assert.Equal([(CfrSyncConstants.UpsertOrganizationPath, EDApp.Event), (CfrSyncConstants.UpsertOrganizationPath, EDApp.Donor)], _client.Requests.Select(request => (request.Path, request.Product)));
            Assert.Equal([((int)EDApp.Event, false, "CFR refused the request. Status 400: bad"), ((int)EDApp.Donor, true, null)], _repository.Audit.Select(audit => (audit.ProductId, audit.Success, audit.ErrorMessage)));
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Saved);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_EventWithoutEventAccess_IsRefusedAndNothingIsSaved()
        {
            _repository.Overview!.HasEventAccess = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true, ProductId = (int)EDApp.Event });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncEventAccessRequired, result.StatusMessage);
            Assert.Empty(_repository.Saved);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_DonorWithoutDmsAccess_IsRefusedAndNothingIsSaved()
        {
            _repository.Overview!.HasDonorAccess = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true, ProductId = (int)EDApp.Donor });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncDonorAccessRequired, result.StatusMessage);
            Assert.Empty(_repository.Saved);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_BothProductsAndOneAccessMissing_IsRefused()
        {
            _repository.Overview!.HasDonorAccess = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncDonorAccessRequired, result.StatusMessage);
            Assert.Empty(_repository.Saved);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_EventWithEventAccessAndNoDmsAccess_IsAllowed()
        {
            _repository.Overview!.HasDonorAccess = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true, ProductId = (int)EDApp.Event });

            Assert.NotEqual(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Single(_repository.Saved);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_TurnedOffWithoutAccess_IsAllowed()
        {
            _repository.Overview!.HasEventAccess = false;

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = false, ProductId = (int)EDApp.Event });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        #endregion UpdateCfrEnabledAsync

        #region RunCfrSyncAsync

        [Fact]
        public async Task RunCfrSyncAsync_EnabledAndMigrated_SendsTheUsersNotSyncedYet()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [User(1), User(2), User(3)];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncCompleted, result.StatusMessage);
            Assert.Equal(3, _client.Requests.Count(request => request.Path == CfrSyncConstants.CreateUserPath && request.Product == EDApp.Event));
            Assert.Equal(3, _client.Requests.Count(request => request.Path == CfrSyncConstants.CreateUserPath && request.Product == EDApp.Donor));
            Assert.DoesNotContain(_client.Requests, request => request.Path == CfrSyncConstants.UpsertOrganizationPath);
            Assert.Equal(CfrSyncConstants.SyncBatchSize, Assert.Single(_repository.SourceQueries).BatchSize);
            Assert.Equal(["1", "1", "2", "2", "3", "3"], _repository.Audit.Select(audit => audit.Identifier));
        }

        [Fact]
        public async Task RunCfrSyncAsync_OrganizationNotSynced_SendsItBeforeTheUsers()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Users = [User(1)];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([CfrSyncConstants.UpsertOrganizationPath, CfrSyncConstants.UpsertOrganizationPath, CfrSyncConstants.CreateUserPath, CfrSyncConstants.CreateUserPath], _client.Requests.Select(request => request.Path));
        }

        [Fact]
        public async Task RunCfrSyncAsync_OrganizationRefused_SendsNoUser()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Users = [User(1)];
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 500, ErrorBody = "down" });

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncIncomplete, result.StatusMessage);
            Assert.DoesNotContain(_client.Requests, request => request.Path == CfrSyncConstants.CreateUserPath);
            Assert.Equal(2, _client.Requests.Count);
        }

        [Fact]
        public async Task RunCfrSyncAsync_ChosenUsers_SendsOnlyThoseAndWarnsAboutTheOnesNotEligible()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [User(1), User(2)];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12, UserIds = [2, 99, 2] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncIncomplete, result.StatusMessage);
            var run = Assert.IsType<CfrSyncRunResult>(result.ResultData);
            Assert.Equal(["2"], run.Rows.Select(row => row.Identifier));
            Assert.Equal(["1 of the selected users cannot be sent to CFR."], run.Warnings);
        }

        [Fact]
        public async Task RunCfrSyncAsync_UserAlreadyInCfr_UpdatesInsteadOfCreating()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [User(5)];
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = (int)HttpStatusCode.Conflict });
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = true, StatusCode = 200, Outcome = "Updated" });

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12, UserIds = [5] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([(HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Event), (HttpMethod.Put, CfrSyncConstants.UpdateUserPath + "5", EDApp.Event), (HttpMethod.Post, CfrSyncConstants.CreateUserPath, EDApp.Donor)], _client.Requests.Select(request => (request.Method, request.Path, request.Product)));
            Assert.Equal(["Updated", "Created"], _repository.Audit.Select(audit => audit.Outcome));
        }

        [Fact]
        public async Task RunCfrSyncAsync_NothingToSend_ReportsAlreadySynced()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncAlreadySynced, result.StatusMessage);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task RunCfrSyncAsync_UsersLeftAfterTheRun_ReportsHowManyRemain()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Overview.YetToSyncCount = 7;
            _repository.Overview.FailedCount = 1;
            _repository.Users = [User(1)];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(8, Assert.IsType<CfrSyncRunResult>(result.ResultData).RemainingToSync);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NotEnabled_ReturnsUnprocessable()
        {
            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncNotEnabled, result.StatusMessage);
            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NotConfigured_ReturnsPreconditionFailed()
        {
            _repository.Overview!.IsEnabled = true;
            _client.Configured = false;

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.PreconditionFailed, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncNotConfigured, result.StatusMessage);
        }

        [Fact]
        public async Task RunCfrSyncAsync_OrganizationGone_ReturnsNotFound()
        {
            _repository.Overview = null;

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task RunCfrSyncAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task RunCfrSyncAsync_ClientThrows_RecordsAFailedRowAndAnswersUnprocessable()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [User(1)];
            _client.Throws = true;

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(2, _repository.Audit.Count);
            Assert.All(_repository.Audit, audit => Assert.Equal((false, EDCommonMessages.CfrSyncRequestFailed), (audit.Success, audit.ErrorMessage)));
        }

        [Fact]
        public async Task RunCfrSyncAsync_AuditWriteFails_StillReportsTheRun()
        {
            _repository.Overview!.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [User(1)];
            _repository.AuditThrows = true;

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EDCommonMessages.CfrSyncCompleted, result.StatusMessage);
        }

        #endregion RunCfrSyncAsync

        #region SyncSavedUserAsync

        [Fact]
        public async Task SyncSavedUserAsync_MigratedOrganizationAndEligibleUser_SendsTheUser()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Users = [User(34)];

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.True(Assert.IsType<bool>(result.ResultData));
            Assert.Equal([EDApp.Event, EDApp.Donor], _client.Requests.Select(sent => sent.Product));
            var request = _client.Requests[0];
            Assert.Equal((HttpMethod.Post, CfrSyncConstants.CreateUserPath), (request.Method, request.Path));
            Assert.Contains("\"password\":", request.Body, StringComparison.Ordinal);
            Assert.Equal([(int)EDApp.Event, (int)EDApp.Donor], _repository.Audit.Select(audit => audit.ProductId));
            Assert.All(_repository.Audit, audit => Assert.Equal((12, CfrSyncConstants.UserEntity, "34", true), (audit.OrganizationId, audit.EntityType, audit.Identifier, audit.Success)));
            var query = Assert.Single(_repository.SourceQueries);
            Assert.Equal(34, query.UserId);
        }

        [Fact]
        public async Task SyncSavedUserAsync_OrganizationNotMigrated_SendsNothing()
        {
            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.Null(result.ResultData);
            Assert.Empty(_client.Requests);
            Assert.Empty(_repository.Audit);
        }

        [Fact]
        public async Task SyncSavedUserAsync_OrganizationUnknown_SendsNothing()
        {
            _repository.Overview = null;

            await Service().SyncSavedUserAsync(12, 34);

            Assert.Empty(_client.Requests);
        }

        [Fact]
        public async Task SyncSavedUserAsync_UserNotEligible_SendsNothing()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Users = [User(1)];

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.Null(result.ResultData);
            Assert.Empty(_client.Requests);
            Assert.Empty(_repository.Audit);
        }

        [Fact]
        public async Task SyncSavedUserAsync_NotConfigured_SendsNothingAndReadsNothing()
        {
            _client.Configured = false;
            _repository.Overview!.HasBeenMigrated = true;

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.Null(result.ResultData);
            Assert.Empty(_client.Requests);
            Assert.Empty(_repository.SourceQueries);
        }

        [Theory]
        [InlineData(0, 34)]
        [InlineData(12, 0)]
        [InlineData(-1, -1)]
        public async Task SyncSavedUserAsync_IdsNotPositive_DoesNothing(int organizationId, int userId)
        {
            var result = await Service().SyncSavedUserAsync(organizationId, userId);

            Assert.Null(result.ResultData);
            Assert.Empty(_client.Requests);
            Assert.Empty(_repository.SourceQueries);
        }

        [Fact]
        public async Task SyncSavedUserAsync_CfrRefusesTheUser_ReturnsFalseAndAuditsTheFailure()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Users = [User(34)];
            _client.Answers.Enqueue(new CfrSyncHttpResult { Success = false, StatusCode = 400, ErrorBody = "no" });

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.False(Assert.IsType<bool>(result.ResultData));
            Assert.Equal([((int)EDApp.Event, false), ((int)EDApp.Donor, true)], _repository.Audit.Select(audit => (audit.ProductId, audit.Success)));
        }

        [Fact]
        public async Task SyncSavedUserAsync_ClientThrows_NeverThrowsAndAuditsAFailure()
        {
            _repository.Overview!.HasBeenMigrated = true;
            _repository.Users = [User(34)];
            _client.Throws = true;

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.False(Assert.IsType<bool>(result.ResultData));
            Assert.Equal([EDCommonMessages.CfrSyncRequestFailed, EDCommonMessages.CfrSyncRequestFailed], _repository.Audit.Select(audit => audit.ErrorMessage));
        }

        [Fact]
        public async Task SyncSavedUserAsync_RepositoryThrows_NeverThrows()
        {
            _repository.Throws = true;

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.Null(result.ResultData);
            Assert.Empty(_client.Requests);
        }

        #endregion SyncSavedUserAsync

        #region Per product (script Optionccom_ed/080)

        [Fact]
        public async Task UpdateCfrEnabledAsync_EnablingOnlyDonor_SendsTheOrganizationAndTheAdminToDonorOnly()
        {
            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true, ProductId = (int)EDApp.Donor });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([(CfrSyncConstants.UpsertOrganizationPath, EDApp.Donor), (CfrSyncConstants.CreateUserPath, EDApp.Donor)], _client.Requests.Select(request => (request.Path, request.Product)));
            Assert.Equal([(int)EDApp.Donor], _repository.Audit.Select(audit => audit.ProductId).Distinct());
            Assert.Equal((int)EDApp.Donor, _repository.Saved.Single().ProductId);
        }

        [Fact]
        public async Task UpdateCfrEnabledAsync_EnablingEventAfterDonor_SendsOnlyToEventAndNotAgainToDonor()
        {
            _repository.Overview!.IsDonorEnabled = true;
            _repository.Overview.DonorMigrated = true;
            _repository.Users = [new CfrUserSourceResult { UserId = 34, OrganizationId = 12, FirstName = "Ann", LastName = "Lee", LoginEmail = "ann@example.org", IsPrimaryAdmin = true, DonorSynced = true }];
            _repository.Overview.Audit = [Row(CfrSyncConstants.UserEntity, true, EDApp.Donor)];

            var result = await Service().UpdateCfrEnabledAsync(new CfrEnableDTO { OrganizationId = 12, IsEnabled = true, ProductId = (int)EDApp.Event });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([(CfrSyncConstants.UpsertOrganizationPath, EDApp.Event), (CfrSyncConstants.CreateUserPath, EDApp.Event)], _client.Requests.Select(request => (request.Path, request.Product)));
        }

        [Fact]
        public async Task RunCfrSyncAsync_BothEnabled_SendsEachUserOnlyToTheProductsItIsNotSyncedTo()
        {
            _repository.Overview!.IsEventEnabled = true;
            _repository.Overview.IsDonorEnabled = true;
            _repository.Overview.IsEnabled = true;
            _repository.Overview.EventMigrated = true;
            _repository.Overview.DonorMigrated = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [new CfrUserSourceResult { UserId = 1, OrganizationId = 12, FirstName = "A", LastName = "One", LoginEmail = "a@example.org", DonorSynced = true }, new CfrUserSourceResult { UserId = 2, OrganizationId = 12, FirstName = "B", LastName = "Two", LoginEmail = "b@example.org", EventSynced = true, DonorSynced = true }];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([(CfrSyncConstants.CreateUserPath, EDApp.Event)], _client.Requests.Select(request => (request.Path, request.Product)));
        }

        [Fact]
        public async Task RunCfrSyncAsync_ChosenUser_IsSentToEveryEnabledProduct()
        {
            _repository.Overview!.IsDonorEnabled = true;
            _repository.Overview.DonorMigrated = true;
            _repository.Overview.IsEnabled = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Users = [User(2)];

            var result = await Service().RunCfrSyncAsync(new CfrSyncRunDTO { OrganizationId = 12, UserIds = [2] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([EDApp.Donor], _client.Requests.Select(request => request.Product));
        }

        [Fact]
        public async Task SyncSavedUserAsync_OnlyDonorEnabledAndMigrated_SendsTheUserToDonorOnly()
        {
            _repository.Overview!.IsDonorEnabled = true;
            _repository.Overview.DonorMigrated = true;
            _repository.Users = [User(34)];

            var result = await Service().SyncSavedUserAsync(12, 34);

            Assert.True(Assert.IsType<bool>(result.ResultData));
            Assert.Equal([EDApp.Donor], _client.Requests.Select(request => request.Product));
        }

        [Fact]
        public async Task SyncSavedUserAsync_EventEnabledButNotYetMigrated_SendsNothingToEvent()
        {
            _repository.Overview!.IsEventEnabled = true;
            _repository.Overview.IsDonorEnabled = true;
            _repository.Overview.DonorMigrated = true;
            _repository.Users = [User(34)];

            await Service().SyncSavedUserAsync(12, 34);

            Assert.Equal([EDApp.Donor], _client.Requests.Select(request => request.Product));
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_OnlyDonorEnabledAndItsAdminSynced_ReturnsSuccess()
        {
            _repository.Overview!.IsDonorEnabled = true;
            _repository.Overview.DonorMigrated = true;
            _repository.Overview.HasBeenMigrated = true;
            _repository.Overview.Audit = [Row(CfrSyncConstants.UserEntity, true, EDApp.Donor)];

            var result = await Service().GetCfrSyncStatusAsync(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(CfrSyncConstants.SuccessStatus, Assert.IsType<CfrSyncOverviewResult>(result.ResultData).Status);
        }

        #endregion Per product (script Optionccom_ed/080)
    }
}
