namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSyncQueue
{
    /// <summary>
    /// Tests for <see cref="CfrSyncQueueProcessor"/>: nothing is claimed when CFR is not configured, a parish with nothing to push is ended, a failed or parent-skipped row is rescheduled with the delay of its attempt
    /// and given up at the last attempt, a row skipped for its own data is ended, the batches advance the cursor, one row that throws does not stop the others and a cancelled round answers 0.
    /// </summary>
    public class CfrSyncQueueProcessorTests
    {
        private readonly FakeCfrSyncQueueRepository _queue = new();
        private readonly FakeBatchedCfrSyncRepository _source = new();
        private readonly FakeCfrPushService _push = new();
        private readonly FakeCfrDataSyncClient _client = new();
        private readonly CapturingLogger<CfrSyncQueueProcessor> _logger = new();

        private CfrSyncQueueProcessor Processor()
        {
            return new CfrSyncQueueProcessor(_queue, _source, _push, _client, _logger);
        }

        private static CfrSyncQueueItemResult Item(long id, int parishId, int attempts = 0, int version = 1)
        {
            return new CfrSyncQueueItemResult { Id = id, ParishId = parishId, Attempts = attempts, Version = version };
        }

        private static List<CfrSyncSourceResult> OneRow(int parishId = 5)
        {
            return [CfrSyncRows.Parish(parishId, 2)];
        }

        [Fact]
        public async Task ProcessDueAsync_CfrNotConfigured_ClaimsNothing()
        {
            _client.ParishConfigured = false;
            _queue.Claimed = [Item(1, 5)];

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(0, handled);
            Assert.Empty(_queue.Claims);
            Assert.Equal(0, _push.BatchCalls);
        }

        [Fact]
        public async Task ProcessDueAsync_NothingDue_ReturnsZero()
        {
            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(0, handled);
            Assert.Equal((CfrSyncQueueLimits.RowsPerRound, CfrSyncQueueLimits.LockSeconds), Assert.Single(_queue.Claims));
            Assert.Empty(_queue.Completed);
        }

        [Fact]
        public async Task ProcessDueAsync_NoRowsToPush_CompletesTheRow()
        {
            _queue.Claimed = [Item(1, 5, 0, 3)];

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(1, handled);
            Assert.Equal((1L, 3), Assert.Single(_queue.Completed));
            Assert.Empty(_queue.Failures);
        }

        [Fact]
        public async Task ProcessDueAsync_Parish_ReadsTheParishScopeWithItsUsers()
        {
            _queue.Claimed = [Item(1, 5)];
            _source.Batches.Enqueue(OneRow());

            _ = await Processor().ProcessDueAsync();

            var query = Assert.Single(_source.SourceQueries);
            Assert.Equal(CfrSyncKind.Parish, query.Kind);
            Assert.Equal(CfrSyncScope.One, query.Scope);
            Assert.Equal(5, query.EntityId);
            Assert.True(query.IncludeUsers);
            Assert.Equal(CfrSyncLimits.RowsPerBatch, query.BatchSize);
            Assert.Null(query.AfterStage);
            Assert.False(_push.Batch!.DryRun);
        }

        [Fact]
        public async Task ProcessDueAsync_AllRowsSynced_CompletesTheRow()
        {
            _queue.Claimed = [Item(1, 5, 2, 4)];
            _source.Batches.Enqueue(OneRow());

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(1, handled);
            Assert.Equal((1L, 4), Assert.Single(_queue.Completed));
            Assert.Empty(_queue.Failures);
        }

        [Theory]
        [InlineData(0, 1, false)]
        [InlineData(1, 5, false)]
        [InlineData(2, 30, false)]
        [InlineData(3, 60, false)]
        [InlineData(4, 60, false)]
        [InlineData(5, 60, true)]
        [InlineData(9, 60, true)]
        public async Task ProcessDueAsync_FailedRow_IsRescheduledWithTheDelayOfItsAttemptAndGivenUpAtTheLast(int attempts, int delayMinutes, bool giveUp)
        {
            _queue.Claimed = [Item(8, 5, attempts, 6)];
            _source.Batches.Enqueue(OneRow());
            _push.Results = [new CfrSyncRowResult { Status = CfrSyncConstants.StatusFailed }];

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(1, handled);
            Assert.Empty(_queue.Completed);
            var failure = Assert.Single(_queue.Failures);
            Assert.Equal(8, failure.Id);
            Assert.Equal(6, failure.Version);
            Assert.Equal(delayMinutes, failure.DelayMinutes);
            Assert.Equal(giveUp, failure.GiveUp);
            Assert.Equal(ParishAcutisMessages.CfrSyncQueueFailedReason, failure.Reason);
            Assert.Equal(giveUp, _logger.Entries.Count == 1);
        }

        [Theory]
        [InlineData("Skipped: Diocese Not Synced.")]
        [InlineData("Skipped: Main Parish Not Synced.")]
        [InlineData("Skipped: Parish Not Synced.")]
        [InlineData("Skipped: Time Limit Reached, Run Again To Continue.")]
        public async Task ProcessDueAsync_RowSkippedBecauseAParentOrTheTimeLimit_IsRescheduled(string message)
        {
            _queue.Claimed = [Item(8, 5)];
            _source.Batches.Enqueue(OneRow());
            _push.Results = [new CfrSyncRowResult { Status = CfrSyncConstants.StatusSkipped, Message = message }];

            _ = await Processor().ProcessDueAsync();

            Assert.Empty(_queue.Completed);
            Assert.Single(_queue.Failures);
        }

        [Theory]
        [InlineData("Skipped: Email Is Missing.")]
        [InlineData("Skipped: First Name Is Missing.")]
        [InlineData("Skipped: Last Name Is Missing.")]
        public async Task ProcessDueAsync_RowSkippedForItsOwnData_CompletesTheRow(string message)
        {
            _queue.Claimed = [Item(8, 5)];
            _source.Batches.Enqueue(OneRow());
            _push.Results = [new CfrSyncRowResult { Status = CfrSyncConstants.StatusSkipped, Message = message }];

            _ = await Processor().ProcessDueAsync();

            Assert.Single(_queue.Completed);
            Assert.Empty(_queue.Failures);
        }

        [Fact]
        public async Task ProcessDueAsync_SeveralBatches_AdvancesTheCursorAndCompletesOnce()
        {
            _queue.Claimed = [Item(1, 5)];
            var first = new List<CfrSyncSourceResult> { CfrSyncRows.Parish(5, 2), CfrSyncRows.ParishUser(70, 5, 2) };
            first.ForEach(row => row.Remaining = 1);
            var second = new List<CfrSyncSourceResult> { CfrSyncRows.ParishUser(71, 5, 2) };
            second[0].Remaining = 0;
            _source.Batches.Enqueue(first);
            _source.Batches.Enqueue(second);

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(1, handled);
            Assert.Equal(2, _source.SourceQueries.Count);
            Assert.Null(_source.SourceQueries[0].AfterStage);
            Assert.Equal((int)CfrSyncStage.ParishUser, _source.SourceQueries[1].AfterStage);
            Assert.Equal(5, _source.SourceQueries[1].AfterOrgId);
            Assert.Equal(70, _source.SourceQueries[1].AfterEntityId);
            Assert.Equal(2, _push.BatchCalls);
            Assert.Single(_queue.Completed);
            Assert.Empty(_queue.Failures);
        }

        [Fact]
        public async Task ProcessDueAsync_ManyBatchesOfOneParish_UseOneRunId()
        {
            _queue.Claimed = [Item(1, 5)];
            var first = OneRow();
            first[0].Remaining = 1;
            _source.Batches.Enqueue(first);
            _source.Batches.Enqueue(OneRow(6));

            _ = await Processor().ProcessDueAsync();

            Assert.NotEqual(Guid.Empty, _push.Batch!.RunId);
            Assert.Equal(2, _push.BatchCalls);
        }

        [Fact]
        public async Task ProcessDueAsync_RowsStillRemainAfterTheBatchLimit_IsRescheduled()
        {
            _queue.Claimed = [Item(1, 5)];
            for (int index = 0; index < CfrSyncQueueLimits.MaxBatchesPerAttempt + 5; index++)
            {
                var batch = OneRow(100 + index);
                batch[0].Remaining = 1;
                _source.Batches.Enqueue(batch);
            }

            _ = await Processor().ProcessDueAsync();

            Assert.Equal(CfrSyncQueueLimits.MaxBatchesPerAttempt, _push.BatchCalls);
            Assert.Empty(_queue.Completed);
            Assert.Single(_queue.Failures);
        }

        [Fact]
        public async Task ProcessDueAsync_SeveralRows_HandlesEachOne()
        {
            _queue.Claimed = [Item(1, 5), Item(2, 6), Item(3, 7)];
            _source.Batches.Enqueue(OneRow(5));
            _source.Batches.Enqueue(OneRow(6));
            _source.Batches.Enqueue(OneRow(7));

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(3, handled);
            Assert.Equal([1L, 2L, 3L], _queue.Completed.Select(done => done.Id));
        }

        [Fact]
        public async Task ProcessDueAsync_PushThrows_LogsAndStillTriesTheOtherRows()
        {
            _queue.Claimed = [Item(1, 5), Item(2, 6)];
            _source.Batches.Enqueue(OneRow(5));
            _source.Batches.Enqueue(OneRow(6));
            _push.Throws = true;

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(0, handled);
            Assert.Equal(2, _push.BatchCalls);
            Assert.Equal(2, _logger.Entries.Count);
            Assert.Empty(_queue.Completed);
            Assert.Empty(_queue.Failures);
        }

        [Fact]
        public async Task ProcessDueAsync_CompleteThrowsForOneRow_StillTriesTheNextRow()
        {
            _queue.Claimed = [Item(1, 5), Item(2, 6)];
            _source.Batches.Enqueue(OneRow(5));
            _source.Batches.Enqueue(OneRow(6));
            _queue.CompleteThrows = true;

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(0, handled);
            Assert.Equal(2, _queue.Completed.Count);
            Assert.Equal(2, _logger.Entries.Count);
        }

        [Fact]
        public async Task ProcessDueAsync_ClaimThrows_ReturnsZeroAndLogs()
        {
            _queue.Throws = true;

            int handled = await Processor().ProcessDueAsync();

            Assert.Equal(0, handled);
            Assert.Single(_logger.Entries);
        }

        [Fact]
        public async Task ProcessDueAsync_Cancelled_ReturnsZeroWithoutPushingOrEndingAnyRow()
        {
            _queue.Claimed = [Item(1, 5)];
            _source.Batches.Enqueue(OneRow());
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            int handled = await Processor().ProcessDueAsync(source.Token);

            Assert.Equal(0, handled);
            Assert.Equal(0, _push.BatchCalls);
            Assert.Empty(_queue.Completed);
            Assert.Empty(_queue.Failures);
            Assert.Empty(_logger.Entries);
        }

        [Fact]
        public async Task ProcessDueAsync_Token_IsPassedToThePushService()
        {
            _queue.Claimed = [Item(1, 5)];
            _source.Batches.Enqueue(OneRow());
            using var source = new CancellationTokenSource();

            _ = await Processor().ProcessDueAsync(source.Token);

            Assert.Equal(source.Token, _push.BatchToken);
        }

        [Fact]
        public async Task ProcessDueAsync_FailedRow_NeverLogsAPassword()
        {
            _queue.Claimed = [Item(1, 5, 5)];
            var user = CfrSyncRows.ParishUser(70, 5, 2);
            _source.Batches.Enqueue([user]);
            _push.Results = [new CfrSyncRowResult { Status = CfrSyncConstants.StatusFailed }];

            _ = await Processor().ProcessDueAsync();

            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(CfrSyncRows.Password, StringComparison.Ordinal));
            Assert.DoesNotContain(CfrSyncRows.Password, Assert.Single(_queue.Failures).Reason, StringComparison.Ordinal);
        }
    }
}
