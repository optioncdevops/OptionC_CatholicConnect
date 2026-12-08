namespace CatholicConnect.JobPortal.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Hand-written fake of IDashboardRepository: answers the configured reads or throws.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the answer of GetPosterDashboardAsync.</summary>
        public DashboardReadResult<PosterDashboardResult> Poster { get; set; } = new() { Result = (int)DashboardStatus.Done, Data = new PosterDashboardResult { UnitName = "Unit" } };

        /// <summary>Gets or sets the answer of GetSeekerDashboardAsync.</summary>
        public DashboardReadResult<SeekerDashboardResult> Seeker { get; set; } = new() { Result = (int)DashboardStatus.Done, Data = new SeekerDashboardResult { FirstName = "Ann" } };

        /// <summary>Gets or sets a value indicating whether every read throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Answers the poster read.</summary>
        /// <returns>The configured answer.</returns>
        public Task<DashboardReadResult<PosterDashboardResult>> GetPosterDashboardAsync()
        {
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(Poster);
        }

        /// <summary>Answers the seeker read.</summary>
        /// <returns>The configured answer.</returns>
        public Task<DashboardReadResult<SeekerDashboardResult>> GetSeekerDashboardAsync()
        {
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(Seeker);
        }
    }

    /// <summary>
    /// Tests for <see cref="DashboardService"/> (PHASE.md B1, B2, U9-04): every DashboardStatus mapped to its answer and message; the seeker's completeness worked
    /// out as My Profile does; the exception path answers 500 with one Error log that carries no personal data.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();
        private readonly RecordingLogger<DashboardService> _logger = new();

        /// <summary>Builds the service under test for account 7.</summary>
        /// <returns>The service.</returns>
        private DashboardService Service()
        {
            return new DashboardService(_repository, new UserContextData { UserId = 7 }, _logger);
        }

        [Fact]
        public async Task GetPosterDashboardAsync_Done_ReturnsTheDashboard()
        {
            var result = await Service().GetPosterDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Poster.Data, result.ResultData);
        }

        [Fact]
        public async Task GetPosterDashboardAsync_NotAPoster_ReturnsForbidden()
        {
            _repository.Poster = new DashboardReadResult<PosterDashboardResult> { Result = (int)DashboardStatus.NotAllowed };

            var result = await Service().GetPosterDashboardAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.PosterOnly, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(99, true)]
        [InlineData(1, false)]
        public async Task GetPosterDashboardAsync_UnknownCodeOrNoData_ReturnsInternalServerError(int code, bool withData)
        {
            _repository.Poster = new DashboardReadResult<PosterDashboardResult> { Result = code, Data = withData ? new PosterDashboardResult() : null };

            var result = await Service().GetPosterDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetSeekerDashboardAsync_Done_WorksOutTheCompletenessAsMyProfile()
        {
            _repository.Seeker.Data!.CompletenessItems = [new() { Code = "headline", IsDone = true }, new() { Code = "about", IsDone = false }, new() { Code = "skills", IsDone = true }];

            var result = await Service().GetSeekerDashboardAsync();
            var dashboard = Assert.IsType<SeekerDashboardResult>(result.ResultData);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(66, dashboard.Completeness.Percent);
            Assert.Equal(["about"], dashboard.Completeness.Missing);
            Assert.Equal(ProfileCompletenessCalculator.From(dashboard.CompletenessItems).Percent, dashboard.Completeness.Percent);
        }

        [Fact]
        public async Task GetSeekerDashboardAsync_NotASeeker_ReturnsForbidden()
        {
            _repository.Seeker = new DashboardReadResult<SeekerDashboardResult> { Result = (int)DashboardStatus.NotAllowed };

            var result = await Service().GetSeekerDashboardAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.SeekerOnly, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task Dashboards_RepositoryThrows_ReturnInternalServerErrorAndLogTheAccountOnly()
        {
            _repository.Throws = true;

            var poster = await Service().GetPosterDashboardAsync();
            var seeker = await Service().GetSeekerDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, poster.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, seeker.StatusMessage);
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Level == LogLevel.Error && entry.Exception is not null));
            Assert.All(_logger.Entries, entry => Assert.Equal(string.Format(CultureInfo.InvariantCulture, "Dashboard {0} of account 7 failed.", entry == _logger.Entries[0] ? 1 : 2), entry.Message));
        }
    }
}
