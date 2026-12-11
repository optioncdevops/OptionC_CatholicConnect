namespace CatholicConnect.Parish.Application.Tests.Services.ClusterDashboard
{
    /// <summary>
    /// Tests for <see cref="ClusterDashboardService"/>: the exact status code and message of every outcome, and the query passed on unchanged.
    /// </summary>
    public class ClusterDashboardServiceTests
    {
        private readonly FakeClusterDashboardRepository _repository = new();

        private static readonly ClusterDashboardQueryDTO _query = new() { DateFrom = new DateTime(2026, 1, 1), DateTo = new DateTime(2026, 12, 8) };

        private ClusterDashboardService Service(UserContextData? user = null)
        {
            return new ClusterDashboardService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ClusterDashboardService>.Instance);
        }

        /// <summary>A request without a user is refused before the database is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetClusterDashboardAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetClusterDashboardAsync(_query);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.LastQuery);
        }

        /// <summary>A parish in no live cluster answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetClusterDashboardAsync_NoCluster_ReturnsNotFound()
        {
            var result = await Service().GetClusterDashboardAsync(_query);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A parish of a cluster answers the dashboard as the procedure read it, and the query is passed on unchanged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetClusterDashboardAsync_Cluster_ReturnsTheDashboard()
        {
            _repository.Dashboard = new ClusterDashboardResult
            {
                Cluster = new ClusterDashboardClusterResult { Id = 3, Code = "CL1", Name = "North", MainParishId = 12, MainParishName = "St. Mary" },
                Parishes = [new ClusterDashboardParishResult { ParishId = 12, ParishName = "St. Mary", IsMainParish = true, IsCurrent = true, IsHome = true }],
                Figures = [new ClusterDashboardFigureResult { ParishId = 12, ParishName = "St. Mary", Families = 850 }],
                Totals = new ClusterDashboardFigureBaseResult { Families = 850 }
            };

            var result = await Service().GetClusterDashboardAsync(_query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Dashboard, result.ResultData);
            Assert.Same(_query, _repository.LastQuery);
        }

        /// <summary>A database failure answers InternalServerError.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetClusterDashboardAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetClusterDashboardAsync(_query);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
