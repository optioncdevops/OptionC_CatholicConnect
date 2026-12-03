namespace CatholicConnect.Seminary.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Hand-written fake of IDashboardRepository: answers the configured Dashboard, or throws, and counts the calls.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the Dashboard GetDashboardAsync answers.</summary>
        public DashboardResult Dashboard { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Answers Dashboard, or throws.</summary>
        /// <returns>The configured Dashboard.</returns>
        public Task<DashboardResult> GetDashboardAsync()
        {
            Calls++;
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Dashboard);
        }
    }

    /// <summary>
    /// Tests for <see cref="DashboardService"/>: no seminary answers 401 without a read, a read answers 200 with the Dashboard, a failure answers 500.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();

        private DashboardService Service(UserContextData? user = null)
        {
            return new DashboardService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<DashboardService>.Instance);
        }

        [Fact]
        public async Task GetDashboard_NoSeminaryEntered_Answers401AndReadsNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetDashboardAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDashboard_Read_Answers200WithTheDashboard()
        {
            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Dashboard, result.ResultData);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task GetDashboard_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
