namespace CatholicConnect.DPCommon.Application.Tests.Services.LegacySync
{
    /// <summary>
    /// Tests for <see cref="LegacySyncQueueService"/> (owner decision O18): a request is stored as a queue row, the pending parishes of a diocese are queued in
    /// one call, and a failure is logged and answered without throwing (the user's save stands).
    /// </summary>
    public class LegacySyncQueueServiceTests
    {
        private readonly FakeLegacySyncRepository _repository = new();

        private LegacySyncQueueService Service()
        {
            return new LegacySyncQueueService(_repository, NullLogger<LegacySyncQueueService>.Instance);
        }

        [Theory]
        [InlineData(LegacySyncKind.Diocese, 7, "Diocese:7")]
        [InlineData(LegacySyncKind.Parish, 11, "Parish:11")]
        [InlineData(LegacySyncKind.DioceseDelete, 7, "DioceseDelete:7")]
        [InlineData(LegacySyncKind.ParishDelete, 11, "ParishDelete:11")]
        public async Task EnqueueAsync_StoresTheRequest(LegacySyncKind kind, int entityId, string expected)
        {
            Assert.True(await Service().EnqueueAsync(kind, entityId));
            Assert.Equal(expected, Assert.Single(_repository.Enqueued));
        }

        [Fact]
        public async Task EnqueuePendingParishesAsync_QueuesThePendingParishesOfTheDiocese()
        {
            Assert.Equal(2, await Service().EnqueuePendingParishesAsync(7));
            Assert.Equal(7, Assert.Single(_repository.PendingParishDioceses));
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersWithoutThrowing()
        {
            _repository.Throw = true;

            Assert.False(await Service().EnqueueAsync(LegacySyncKind.Parish, 11));
            Assert.Equal(0, await Service().EnqueuePendingParishesAsync(7));
        }
    }
}
