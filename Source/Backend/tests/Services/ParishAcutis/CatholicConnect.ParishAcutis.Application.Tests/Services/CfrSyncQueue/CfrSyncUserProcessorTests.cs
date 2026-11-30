namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSyncQueue
{
    /// <summary>
    /// Tests for <see cref="CfrSyncUserProcessor"/>: a kind that is not configured is not read, a new or changed user is pushed as one row of its own kind and its result is recorded with the delay of its attempt,
    /// a push that is not accepted is recorded as a failure, a user without rows is left alone, one user that throws does not stop the others and a cancelled round answers what it handled.
    /// </summary>
    public class CfrSyncUserProcessorTests
    {
        private readonly FakeCfrSyncUserRepository _users = new();
        private readonly FakeCfrSyncRepository _source = new();
        private readonly FakeCfrPushService _push = new();
        private readonly FakeCfrDataSyncClient _client = new();
        private readonly CapturingLogger<CfrSyncUserProcessor> _logger = new();

        private CfrSyncUserProcessor Processor()
        {
            return new CfrSyncUserProcessor(_users, _source, _push, _client, _logger);
        }

        private static CfrSyncUserItemResult Item(string entityType, int entityId, int attempts = 0)
        {
            return new CfrSyncUserItemResult { EntityType = entityType, EntityId = entityId, Attempts = attempts };
        }

        [Fact]
        public async Task ProcessPendingAsync_NoKindConfigured_ReadsNothing()
        {
            _client.DioceseConfigured = false;
            _client.ParishConfigured = false;
            _users.DiocesePending.Add(Item("DioceseUser", 7));

            int handled = await Processor().ProcessPendingAsync();

            Assert.Equal(0, handled);
            Assert.Empty(_users.Queries);
            Assert.Equal(0, _push.BatchCalls);
        }

        [Fact]
        public async Task ProcessPendingAsync_OnlyTheParishKindConfigured_ReadsOnlyTheParishUsers()
        {
            _client.DioceseConfigured = false;

            _ = await Processor().ProcessPendingAsync();

            var query = Assert.Single(_users.Queries);
            Assert.Equal(CfrSyncKind.Parish, query.Kind);
            Assert.Equal(CfrSyncUserLimits.RowsPerRound, query.BatchSize);
            Assert.Equal(CfrSyncUserLimits.MaxAttempts, query.MaxAttempts);
        }

        [Fact]
        public async Task ProcessPendingAsync_NewDioceseUser_IsPushedAsOneRowOfItsKindAndRecordedAsAccepted()
        {
            _users.DiocesePending.Add(Item("DioceseUser", 7));
            _source.Source = [CfrSyncRows.DioceseUser(7, 12)];

            int handled = await Processor().ProcessPendingAsync();

            Assert.Equal(1, handled);
            var query = Assert.Single(_source.SourceQueries);
            Assert.Equal(CfrSyncKind.Diocese, query.Kind);
            Assert.Equal(CfrSyncScope.Row, query.Scope);
            Assert.Equal(CfrSyncEntityType.DioceseUser, query.EntityType);
            Assert.Equal(7, query.EntityId);
            Assert.False(_push.Batch!.DryRun);
            var saved = Assert.Single(_users.Saved);
            Assert.Equal((CfrSyncEntityType.DioceseUser, 7, true, 0), (saved.EntityType, saved.EntityId, saved.Success, saved.Attempts));
        }

        [Fact]
        public async Task ProcessPendingAsync_ParishUserWithAChangedEmail_IsPushedAgainForTheParishKind()
        {
            _users.ParishPending.Add(Item("ParishUser", 903));
            _source.Source = [CfrSyncRows.ParishUser(903, 40, 5)];

            _ = await Processor().ProcessPendingAsync();

            var query = Assert.Single(_source.SourceQueries);
            Assert.Equal(CfrSyncKind.Parish, query.Kind);
            Assert.Equal(CfrSyncEntityType.ParishUser, query.EntityType);
            Assert.True(Assert.Single(_users.Saved).Success);
        }

        [Theory]
        [InlineData(0, CfrSyncQueueLimits.FirstRetryMinutes)]
        [InlineData(1, CfrSyncQueueLimits.SecondRetryMinutes)]
        [InlineData(2, CfrSyncQueueLimits.ThirdRetryMinutes)]
        [InlineData(5, CfrSyncQueueLimits.LaterRetryMinutes)]
        public async Task ProcessPendingAsync_PushNotAccepted_IsRecordedAsAFailureWithTheDelayOfItsAttempt(int attempts, int expectedDelay)
        {
            _users.DiocesePending.Add(Item("DioceseUser", 7, attempts));
            _source.Source = [CfrSyncRows.DioceseUser(7, 12)];
            _push.Results = [new CfrSyncRowResult { EntityType = nameof(CfrSyncEntityType.DioceseUser), EntityId = 7, Status = CfrSyncConstants.StatusFailed }];

            _ = await Processor().ProcessPendingAsync();

            var saved = Assert.Single(_users.Saved);
            Assert.False(saved.Success);
            Assert.Equal(attempts, saved.Attempts);
            Assert.Equal(expectedDelay, saved.DelayMinutes);
        }

        [Fact]
        public async Task ProcessPendingAsync_RowSkippedByThePush_IsRecordedAsAFailure()
        {
            _users.DiocesePending.Add(Item("DioceseUser", 7));
            _source.Source = [CfrSyncRows.DioceseUser(7, 12)];
            _push.Results = [new CfrSyncRowResult { EntityType = nameof(CfrSyncEntityType.DioceseUser), EntityId = 7, Status = CfrSyncConstants.StatusSkipped }];

            _ = await Processor().ProcessPendingAsync();

            Assert.False(Assert.Single(_users.Saved).Success);
        }

        [Fact]
        public async Task ProcessPendingAsync_UserWithoutRows_IsNotPushedAndNotRecorded()
        {
            _users.DiocesePending.Add(Item("DioceseUser", 7));

            int handled = await Processor().ProcessPendingAsync();

            Assert.Equal(0, handled);
            Assert.Equal(0, _push.BatchCalls);
            Assert.Empty(_users.Saved);
        }

        [Fact]
        public async Task ProcessPendingAsync_UnknownEntityType_IsIgnored()
        {
            _users.DiocesePending.Add(Item("Teacher", 7));

            int handled = await Processor().ProcessPendingAsync();

            Assert.Equal(0, handled);
            Assert.Empty(_source.SourceQueries);
        }

        [Fact]
        public async Task ProcessPendingAsync_OneUserThatThrows_DoesNotStopTheNextOne()
        {
            _users.DiocesePending.Add(Item("DioceseUser", 7));
            _users.DiocesePending.Add(Item("DioceseUser", 8));
            _source.Source = [CfrSyncRows.DioceseUser(7, 12)];
            _users.SaveThrows = true;

            int handled = await Processor().ProcessPendingAsync();

            Assert.Equal(1, handled);
            Assert.Equal(8, Assert.Single(_users.Saved).EntityId);
        }

        [Fact]
        public async Task ProcessPendingAsync_CancelledRound_AnswersWhatItHandled()
        {
            _users.DiocesePending.Add(Item("DioceseUser", 7));
            _source.Source = [CfrSyncRows.DioceseUser(7, 12)];
            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();

            int handled = await Processor().ProcessPendingAsync(cancelled.Token);

            Assert.Equal(0, handled);
            Assert.Empty(_users.Saved);
        }
    }
}
