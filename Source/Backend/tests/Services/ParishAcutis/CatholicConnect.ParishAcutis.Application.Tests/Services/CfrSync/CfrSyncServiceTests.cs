namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncService"/>: every outcome of the overview, list, audit, run and retry operations with its exact status code and message, the 412 when CFR is not configured,
    /// the batch size and cursor passed to the repository, the counts, the remaining rows and the next cursor, the dry run, and the exception path.
    /// </summary>
    public class CfrSyncServiceTests
    {
        private readonly FakeCfrSyncRepository _repository = new();
        private readonly FakeCfrPushService _push = new();
        private readonly FakeCfrDataSyncClient _client = new();
        private readonly CapturingLogger<CfrSyncService> _logger = new();

        private CfrSyncService Service(UserContextData? user = null)
        {
            return new CfrSyncService(_repository, _push, _client, user ?? TestUsers.SignedIn(), _logger);
        }

        private static List<CfrSyncSourceResult> Rows(int count, int remaining)
        {
            var rows = new List<CfrSyncSourceResult>();
            for (int index = 1; index <= count; index++)
            {
                var row = CfrSyncRows.Parish(100 + index, 5);
                row.Remaining = remaining;
                rows.Add(row);
            }

            return rows;
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_Counts_ReturnsTheOverviewWithTheConfiguredFlagAndTheLastRun()
        {
            var early = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc);
            var late = new DateTime(2026, 11, 22, 9, 30, 0, DateTimeKind.Utc);
            _repository.Counts = [new CfrSyncEntityCountResult { EntityType = "Diocese", Total = 3, LastProcessedDate = early }, new CfrSyncEntityCountResult { EntityType = "User", Total = 9, LastProcessedDate = late }, new CfrSyncEntityCountResult { EntityType = "Parish" }];

            var result = await Service().GetCfrSyncStatusAsync(CfrSyncKind.Diocese);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var status = Assert.IsType<CfrSyncStatusResult>(result.ResultData);
            Assert.True(status.IsConfigured);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, status.BatchSize);
            Assert.Equal(late, status.LastRunDate);
            Assert.Equal(3, status.Entities.Count);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_NotConfigured_SaysSoWithoutAnySecret()
        {
            _client.DioceseConfigured = false;

            var status = Assert.IsType<CfrSyncStatusResult>((await Service().GetCfrSyncStatusAsync(CfrSyncKind.Diocese)).ResultData);

            Assert.False(status.IsConfigured);
            Assert.Null(status.LastRunDate);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncStatusAsync(CfrSyncKind.Diocese);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCfrSyncStatusAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncStatusAsync(CfrSyncKind.Diocese);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task GetCfrSyncListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<CfrSyncListResult> { Items = [new CfrSyncListResult { EntityId = 3 }], TotalCount = 1 };

            var result = await Service().GetCfrSyncListAsync(CfrSyncKind.Diocese, new CfrSyncQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetCfrSyncListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncListAsync(CfrSyncKind.Diocese, new CfrSyncQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCfrSyncListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncListAsync(CfrSyncKind.Diocese, new CfrSyncQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCfrSyncAuditAsync_History_ReturnsSuccessWithTheRows()
        {
            _repository.History = [new CfrSyncAuditResult { Id = 1 }, new CfrSyncAuditResult { Id = 2 }];

            var result = await Service().GetCfrSyncAuditAsync(CfrSyncKind.Diocese, new CfrSyncAuditQueryDTO { EntityType = CfrSyncEntityType.DioceseUser, EntityId = 9 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.History, result.ResultData);
        }

        [Fact]
        public async Task GetCfrSyncAuditAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncAuditAsync(CfrSyncKind.Diocese, new CfrSyncAuditQueryDTO { EntityType = CfrSyncEntityType.Diocese });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCfrSyncAuditAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncAuditAsync(CfrSyncKind.Diocese, new CfrSyncAuditQueryDTO { EntityType = CfrSyncEntityType.Diocese });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetCfrSyncHistoryAsync_Page_ReturnsSuccessWithThePageOfTheKind()
        {
            _repository.HistoryPage = new PagedResult<CfrSyncAuditResult> { Items = [new CfrSyncAuditResult { Id = 7 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };
            var query = new CfrSyncHistoryQueryDTO { EntityType = CfrSyncEntityType.ParishUser, Status = CfrSyncStatus.Failed };

            var result = await Service().GetCfrSyncHistoryAsync(CfrSyncKind.Parish, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.HistoryPage, result.ResultData);
            Assert.Equal(CfrSyncKind.Parish, _repository.LastKind);
            Assert.Same(query, _repository.LastHistoryQuery);
        }

        [Fact]
        public async Task GetCfrSyncHistoryAsync_EntityTypeOfTheOtherPage_ReturnsBadRequestAndReadsNothing()
        {
            var result = await Service().GetCfrSyncHistoryAsync(CfrSyncKind.Diocese, new CfrSyncHistoryQueryDTO { EntityType = CfrSyncEntityType.Mission });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncEntityTypeInvalid, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCfrSyncHistoryAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncHistoryAsync(CfrSyncKind.Diocese, new CfrSyncHistoryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCfrSyncHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncHistoryAsync(CfrSyncKind.Diocese, new CfrSyncHistoryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCfrSyncHistoryAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCfrSyncHistoryAsync(CfrSyncKind.Diocese, null!));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RunCfrSyncAsync_PendingOnly_IsPassedToTheSourceRead(bool pendingOnly)
        {
            _repository.Source = Rows(1, 0);

            await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.One, EntityId = 4, PendingOnly = pendingOnly });

            Assert.Equal(pendingOnly, Assert.Single(_repository.SourceQueries).PendingOnly);
        }

        [Fact]
        public async Task RunCfrSyncAsync_Token_IsPassedToThePushService()
        {
            _repository.Source = Rows(1, 0);
            using var source = new CancellationTokenSource();

            await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All }, source.Token);

            Assert.Equal(source.Token, _push.BatchToken);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NotConfigured_Returns412AndReadsNothing()
        {
            _client.DioceseConfigured = false;

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            Assert.Equal(ErrorCodes.PreconditionFailed, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncNotConfigured, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(0, _push.BatchCalls);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NotConfiguredButDryRun_RunsBecauseNothingIsSent()
        {
            _client.DioceseConfigured = false;
            _repository.Source = Rows(2, 0);

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All, DryRun = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncPreviewCompleted, result.StatusMessage);
            Assert.True(Assert.IsType<CfrSyncRunResult>(result.ResultData).DryRun);
            Assert.True(_push.Batch!.DryRun);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RunCfrSyncAsync_UsersOnly_PassesTheFlagToTheSourceQueryAndIsFalseByDefault()
        {
            _repository.Source = Rows(2, 40);

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Parish, new CfrSyncRunDTO { Scope = CfrSyncScope.All, UsersOnly = true });
            var normal = await Service().RunCfrSyncAsync(CfrSyncKind.Parish, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorCodes.Success, normal.StatusCode);
            Assert.Equal(2, _repository.SourceQueries.Count);
            Assert.True(_repository.SourceQueries[0].UsersOnly);
            Assert.False(_repository.SourceQueries[1].UsersOnly);
        }

        [Fact]
        public async Task RunCfrSyncAsync_FirstBatch_ReadsAtMostTheBatchSizeFromTheStartAndAnswersTheCountsAndTheNextCursor()
        {
            _repository.Source = Rows(CfrSyncLimits.RowsPerBatch, 40);
            _repository.Source[^1].Stage = 2;
            _repository.Source[^1].OrgId = 777;
            var run = Guid.NewGuid();

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.One, EntityId = 5, IncludeUsers = false, RunId = run });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncBatchCompleted, result.StatusMessage);
            var query = Assert.Single(_repository.SourceQueries);
            Assert.Equal(CfrSyncScope.One, query.Scope);
            Assert.Equal(5, query.EntityId);
            Assert.False(query.IncludeUsers);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, query.BatchSize);
            Assert.Null(query.AfterStage);
            Assert.Null(query.AfterOrgId);
            var run1 = Assert.IsType<CfrSyncRunResult>(result.ResultData);
            Assert.Equal(run, run1.RunId);
            Assert.False(run1.DryRun);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, run1.Processed);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, run1.Succeeded);
            Assert.Equal(0, run1.Failed);
            Assert.Equal(0, run1.Skipped);
            Assert.Equal(40, run1.Remaining);
            Assert.Equal("2:777:125", run1.NextCursor);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, run1.Rows.Count);
            Assert.Equal(run, _push.Batch!.RunId);
        }

        [Fact]
        public async Task RunCfrSyncAsync_WithACursor_PassesTheStageAndTheOrganisationToTheRepository()
        {
            _repository.Source = Rows(1, 0);

            await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All, Cursor = "3:1500:77" });

            var query = Assert.Single(_repository.SourceQueries);
            Assert.Equal(3, query.AfterStage);
            Assert.Equal(1500, query.AfterOrgId);
            Assert.Equal(77, query.AfterEntityId);
            Assert.True(query.IncludeUsers);
        }

        [Fact]
        public async Task RunCfrSyncAsync_LastBatch_HasNoRemainingAndNoCursor()
        {
            _repository.Source = Rows(3, 0);

            var run = Assert.IsType<CfrSyncRunResult>((await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All })).ResultData);

            Assert.Equal(0, run.Remaining);
            Assert.Null(run.NextCursor);
            Assert.NotEqual(Guid.Empty, run.RunId);
        }

        [Fact]
        public async Task RunCfrSyncAsync_NothingToDo_AnswersAnEmptyBatch()
        {
            var run = Assert.IsType<CfrSyncRunResult>((await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.FailedOnly })).ResultData);

            Assert.Equal(0, run.Processed);
            Assert.Equal(0, run.Remaining);
            Assert.Null(run.NextCursor);
            Assert.Empty(run.Rows);
        }

        [Fact]
        public async Task RunCfrSyncAsync_MixedResults_CountsSucceededFailedAndSkipped()
        {
            _repository.Source = Rows(5, 0);
            _push.Results =
            [
                new CfrSyncRowResult { Status = CfrSyncConstants.StatusSynced },
                new CfrSyncRowResult { Status = CfrSyncConstants.StatusSynced },
                new CfrSyncRowResult { Status = CfrSyncConstants.StatusFailed },
                new CfrSyncRowResult { Status = CfrSyncConstants.StatusSkipped },
                new CfrSyncRowResult { Status = CfrSyncConstants.StatusSkipped }
            ];

            var run = Assert.IsType<CfrSyncRunResult>((await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All })).ResultData);

            Assert.Equal(5, run.Processed);
            Assert.Equal(2, run.Succeeded);
            Assert.Equal(1, run.Failed);
            Assert.Equal(2, run.Skipped);
        }

        [Fact]
        public async Task RunCfrSyncAsync_DryRun_CountsWouldSendAsSucceeded()
        {
            _repository.Source = Rows(2, 0);
            _push.Results = [new CfrSyncRowResult { Status = CfrSyncConstants.StatusWouldSend }, new CfrSyncRowResult { Status = CfrSyncConstants.StatusFailed }];

            var run = Assert.IsType<CfrSyncRunResult>((await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All, DryRun = true })).ResultData);

            Assert.Equal(1, run.Succeeded);
            Assert.Equal(1, run.Failed);
            Assert.True(run.DryRun);
        }

        [Fact]
        public async Task RunCfrSyncAsync_ARowFailed_IsStillAnOkAnswerWithTheRows()
        {
            _repository.Source = Rows(1, 0);
            _push.Results = [new CfrSyncRowResult { Status = CfrSyncConstants.StatusFailed, ErrorCode = "X" }];

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("X", Assert.Single(Assert.IsType<CfrSyncRunResult>(result.ResultData).Rows).ErrorCode);
        }

        [Fact]
        public async Task RunCfrSyncAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task RunCfrSyncAsync_PushThrows_ReturnsInternalServerError()
        {
            _repository.Source = Rows(1, 0);
            _push.Throws = true;

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task RunCfrSyncAsync_ResultNeverCarriesAPasswordOrASecret()
        {
            var admin = CfrSyncRows.DioceseUser(900, 5);
            _repository.Source = [admin];

            var result = await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All });

            string json = System.Text.Json.JsonSerializer.Serialize(result);
            Assert.DoesNotContain(CfrSyncRows.Password, json, StringComparison.Ordinal);
            Assert.DoesNotContain("assword", json, StringComparison.Ordinal);
        }

        [Fact]
        public async Task RetryCfrSyncRowAsync_Row_ReadsTheRowScopeAndPushesIt()
        {
            _repository.Source = [CfrSyncRows.DioceseUser(900, 5)];

            var result = await Service().RetryCfrSyncRowAsync(CfrSyncKind.Diocese, new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.DioceseUser, EntityId = 900 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncRetryCompleted, result.StatusMessage);
            var query = Assert.Single(_repository.SourceQueries);
            Assert.Equal(CfrSyncKind.Diocese, query.Kind);
            Assert.Equal(CfrSyncScope.Row, query.Scope);
            Assert.Equal(CfrSyncEntityType.DioceseUser, query.EntityType);
            Assert.Equal(900, query.EntityId);
            Assert.True(query.IncludeUsers);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, query.BatchSize);
            var run = Assert.IsType<CfrSyncRunResult>(result.ResultData);
            Assert.Equal(1, run.Processed);
            Assert.Equal(1, run.Succeeded);
            Assert.Equal(0, run.Remaining);
            Assert.Null(run.NextCursor);
            Assert.False(_push.Batch!.DryRun);
        }

        [Fact]
        public async Task RetryCfrSyncRowAsync_UnknownEntity_ReturnsNotFound()
        {
            var result = await Service().RetryCfrSyncRowAsync(CfrSyncKind.Diocese, new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Diocese, EntityId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal(0, _push.BatchCalls);
        }

        [Fact]
        public async Task RetryCfrSyncRowAsync_NotConfigured_Returns412()
        {
            _client.DioceseConfigured = false;

            var result = await Service().RetryCfrSyncRowAsync(CfrSyncKind.Diocese, new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Diocese, EntityId = 4 });

            Assert.Equal(ErrorCodes.PreconditionFailed, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncNotConfigured, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RetryCfrSyncRowAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).RetryCfrSyncRowAsync(CfrSyncKind.Diocese, new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Diocese, EntityId = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task RetryCfrSyncRowAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RetryCfrSyncRowAsync(CfrSyncKind.Diocese, new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Diocese, EntityId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task Operations_ParishKind_UseTheParishIdentityAndTheParishKindInTheRepository()
        {
            _client.DioceseConfigured = false;
            _repository.Source = Rows(1, 0);

            var status = Assert.IsType<CfrSyncStatusResult>((await Service().GetCfrSyncStatusAsync(CfrSyncKind.Parish)).ResultData);
            var run = await Service().RunCfrSyncAsync(CfrSyncKind.Parish, new CfrSyncRunDTO { Scope = CfrSyncScope.One, EntityId = 4 });

            Assert.True(status.IsConfigured);
            Assert.Equal(CfrSyncKind.Parish, status.Kind);
            Assert.Equal(ErrorCodes.Success, run.StatusCode);
            Assert.Equal(CfrSyncKind.Parish, Assert.Single(_repository.SourceQueries).Kind);
            Assert.Equal(CfrSyncKind.Parish, _repository.LastKind);
        }

        [Fact]
        public async Task Operations_EachKindIsConfiguredOnItsOwn()
        {
            _client.ParishConfigured = false;

            Assert.True(Assert.IsType<CfrSyncStatusResult>((await Service().GetCfrSyncStatusAsync(CfrSyncKind.Diocese)).ResultData).IsConfigured);
            Assert.False(Assert.IsType<CfrSyncStatusResult>((await Service().GetCfrSyncStatusAsync(CfrSyncKind.Parish)).ResultData).IsConfigured);
            Assert.Equal(ErrorCodes.PreconditionFailed, (await Service().RunCfrSyncAsync(CfrSyncKind.Parish, new CfrSyncRunDTO { Scope = CfrSyncScope.All })).StatusCode);
            Assert.Equal(ErrorCodes.Success, (await Service().RunCfrSyncAsync(CfrSyncKind.Diocese, new CfrSyncRunDTO { Scope = CfrSyncScope.All })).StatusCode);
        }

        [Theory]
        [InlineData(CfrSyncKind.Diocese, CfrSyncEntityType.Parish)]
        [InlineData(CfrSyncKind.Diocese, CfrSyncEntityType.Mission)]
        [InlineData(CfrSyncKind.Diocese, CfrSyncEntityType.ParishUser)]
        [InlineData(CfrSyncKind.Parish, CfrSyncEntityType.Diocese)]
        [InlineData(CfrSyncKind.Parish, CfrSyncEntityType.DioceseUser)]
        public async Task Operations_EntityTypeOfTheOtherKind_AnswerBadRequestWithoutReadingData(CfrSyncKind kind, CfrSyncEntityType type)
        {
            var list = await Service().GetCfrSyncListAsync(kind, new CfrSyncQueryDTO { EntityType = type });
            var audit = await Service().GetCfrSyncAuditAsync(kind, new CfrSyncAuditQueryDTO { EntityType = type, EntityId = 1 });
            var retry = await Service().RetryCfrSyncRowAsync(kind, new CfrSyncRetryDTO { EntityType = type, EntityId = 1 });

            foreach (var answer in new[] { list, audit, retry })
            {
                Assert.Equal(ErrorCodes.BadRequest, answer.StatusCode);
                Assert.Equal(ParishAcutisMessages.CfrSyncEntityTypeInvalid, answer.StatusMessage);
            }

            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(CfrSyncKind.Diocese, CfrSyncEntityType.Diocese, true)]
        [InlineData(CfrSyncKind.Diocese, CfrSyncEntityType.DioceseUser, true)]
        [InlineData(CfrSyncKind.Parish, CfrSyncEntityType.Parish, true)]
        [InlineData(CfrSyncKind.Parish, CfrSyncEntityType.Mission, true)]
        [InlineData(CfrSyncKind.Parish, CfrSyncEntityType.ParishUser, true)]
        [InlineData(CfrSyncKind.Diocese, CfrSyncEntityType.Parish, false)]
        [InlineData(CfrSyncKind.Parish, CfrSyncEntityType.DioceseUser, false)]
        public void CfrSyncKinds_Includes_MatchesTheTwoPages(CfrSyncKind kind, CfrSyncEntityType type, bool expected)
        {
            Assert.Equal(expected, CfrSyncKinds.Includes(kind, type));
        }

        [Fact]
        public void CfrSyncKinds_OfStage_PicksTheIdentity()
        {
            Assert.Equal(CfrSyncKind.Diocese, CfrSyncKinds.OfStage((int)CfrSyncStage.Diocese));
            Assert.Equal(CfrSyncKind.Diocese, CfrSyncKinds.OfStage((int)CfrSyncStage.DioceseUser));
            Assert.Equal(CfrSyncKind.Parish, CfrSyncKinds.OfStage((int)CfrSyncStage.Parish));
            Assert.Equal(CfrSyncKind.Parish, CfrSyncKinds.OfStage((int)CfrSyncStage.Mission));
            Assert.Equal(CfrSyncKind.Parish, CfrSyncKinds.OfStage((int)CfrSyncStage.ParishUser));
        }

        [Fact]
        public async Task Operations_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCfrSyncListAsync(CfrSyncKind.Diocese, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCfrSyncAuditAsync(CfrSyncKind.Diocese, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RunCfrSyncAsync(CfrSyncKind.Diocese, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RetryCfrSyncRowAsync(CfrSyncKind.Diocese, null!));
        }
    }
}
