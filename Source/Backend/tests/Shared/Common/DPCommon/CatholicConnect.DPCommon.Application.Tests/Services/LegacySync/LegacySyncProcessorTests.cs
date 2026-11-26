namespace CatholicConnect.DPCommon.Application.Tests.Services.LegacySync
{
    /// <summary>
    /// Tests for <see cref="LegacySyncProcessor"/> (owner decision O18): one round claims the batch with the configured size and the lock of LegacySyncLimits,
    /// runs each row's kind, ends Done and Skipped rows, schedules Failed rows after 1, 5, 30 and 60 minutes and gives them up after the configured attempts,
    /// does nothing when the sync is not configured, never throws, and the sweep disables removed accounts' logins.
    /// </summary>
    public class LegacySyncProcessorTests
    {
        private readonly FakeLegacySyncRepository _repository = new();
        private readonly FakeLegacySyncService _sync = new();
        private readonly FakeLegacyDioceseSyncClient _client = new();
        private readonly LegacyDioceseApiSetting _setting = new() { QueueBatchSize = 5, QueueMaxAttempts = 4 };

        private LegacySyncProcessor Processor()
        {
            return new LegacySyncProcessor(_repository, _sync, _client, Options.Create(_setting), NullLogger<LegacySyncProcessor>.Instance);
        }

        private static LegacySyncQueueItemResult Item(long id, LegacySyncKind kind, int entityId, int attempts = 0)
        {
            return new LegacySyncQueueItemResult { Id = id, Kind = kind, EntityId = entityId, Version = 3, Attempts = attempts };
        }

        [Fact]
        public async Task ProcessDueAsync_RunsEachKindAndEndsTheDoneRows()
        {
            _repository.DueItems = [Item(1, LegacySyncKind.Diocese, 7), Item(2, LegacySyncKind.Parish, 11), Item(3, LegacySyncKind.DioceseDelete, 8), Item(4, LegacySyncKind.ParishDelete, 12)];

            Assert.Equal(4, await Processor().ProcessDueAsync());

            Assert.Equal(["SyncDioceseAsync:7", "SyncParishAsync:11", "DeleteDioceseAsync:8", "DeleteParishAsync:12"], _sync.Calls);
            Assert.Equal(["1:3", "2:3", "3:3", "4:3"], _repository.Completed);
            Assert.Empty(_repository.Failures);
            Assert.Equal((5, LegacySyncLimits.QueueLockSeconds), _repository.LastClaim);
        }

        [Fact]
        public async Task ProcessDueAsync_SkippedRow_IsEndedToo()
        {
            _sync.Outcome = LegacySyncOutcome.Skipped;
            _repository.DueItems = [Item(1, LegacySyncKind.Parish, 11)];

            _ = await Processor().ProcessDueAsync();

            Assert.Equal("1:3", Assert.Single(_repository.Completed));
        }

        [Theory]
        [InlineData(0, LegacySyncLimits.FirstRetryMinutes, false)]
        [InlineData(1, LegacySyncLimits.SecondRetryMinutes, false)]
        [InlineData(2, LegacySyncLimits.ThirdRetryMinutes, false)]
        [InlineData(3, LegacySyncLimits.LaterRetryMinutes, true)]
        public async Task ProcessDueAsync_FailedRow_IsScheduledAgainOrGivenUp(int attempts, int expectedDelay, bool expectedGiveUp)
        {
            _sync.Outcome = LegacySyncOutcome.Failed;
            _repository.DueItems = [Item(9, LegacySyncKind.Parish, 11, attempts)];

            _ = await Processor().ProcessDueAsync();

            var failure = Assert.Single(_repository.Failures);
            Assert.Equal((9L, 3, expectedDelay, expectedGiveUp), (failure.Id, failure.Version, failure.DelayMinutes, failure.GiveUp));
            Assert.Equal(DPCommonLogMessages.LegacyQueueFailedReason, failure.Reason);
            Assert.Empty(_repository.Completed);
        }

        [Fact]
        public async Task ProcessDueAsync_NotConfigured_ClaimsNothing()
        {
            _client.IsConfigured = false;
            _repository.DueItems = [Item(1, LegacySyncKind.Parish, 11)];

            Assert.Equal(0, await Processor().ProcessDueAsync());
            Assert.Null(_repository.LastClaim);
            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task ProcessDueAsync_OneRowThrows_TheRestOfTheBatchStillRuns()
        {
            _repository.DueItems = [Item(1, LegacySyncKind.Diocese, 7), Item(2, LegacySyncKind.Parish, 11), Item(3, LegacySyncKind.ParishDelete, 12)];
            _repository.ThrowOnCompleteId = 2;

            Assert.Equal(2, await Processor().ProcessDueAsync());

            Assert.Equal(["SyncDioceseAsync:7", "SyncParishAsync:11", "DeleteParishAsync:12"], _sync.Calls);
            Assert.Equal(["1:3", "3:3"], _repository.Completed);
        }

        [Fact]
        public async Task ProcessDueAsync_RepositoryThrows_AnswersZeroWithoutThrowing()
        {
            _repository.Throw = true;

            Assert.Equal(0, await Processor().ProcessDueAsync());
        }

        [Fact]
        public async Task SweepRemovedUsersAsync_ConfiguredOrNot()
        {
            Assert.Equal(3, await Processor().SweepRemovedUsersAsync());
            Assert.Equal("DisableRemovedUsersAsync", Assert.Single(_sync.Calls));

            _client.IsConfigured = false;

            Assert.Equal(0, await Processor().SweepRemovedUsersAsync());
            Assert.Single(_sync.Calls);
        }
    }
}
