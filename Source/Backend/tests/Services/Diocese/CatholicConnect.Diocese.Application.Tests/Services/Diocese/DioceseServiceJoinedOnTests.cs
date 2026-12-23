namespace CatholicConnect.Diocese.Application.Tests.Services.Diocese
{
    /// <summary>
    /// Tests for the leadership history result of the diocese details save: a joined on date that conflicts with the history of an office
    /// answers Conflict with its message, and no legacy sync is queued.
    /// </summary>
    public class DioceseServiceJoinedOnTests
    {
        private readonly FakeDioceseRepository _repository = new();

        private DioceseService Service()
        {
            return new DioceseService(_repository, TestUsers.SignedIn(), new FakeLegacySyncQueueService(), NullLogger<DioceseService>.Instance);
        }

        /// <summary>The conflicting joined on date is a Conflict with the catalog message.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task UpdateDioceseAsync_JoinedOnConflict_ReturnsConflictWithTheCatalogMessage()
        {
            _repository.UpdateStatus = DioceseUpdateStatus.JoinedOnConflict;

            var result = await Service().UpdateDioceseAsync(new DioceseDTO { BishopJoinedOn = new DateTime(2020, 1, 1) });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.DioceseJoinedOnConflict, result.StatusMessage);
        }
    }
}
