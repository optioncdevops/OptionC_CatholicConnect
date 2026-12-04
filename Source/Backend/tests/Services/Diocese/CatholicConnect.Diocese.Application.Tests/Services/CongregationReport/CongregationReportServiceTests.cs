namespace CatholicConnect.Diocese.Application.Tests.Services.CongregationReport
{
    /// <summary>
    /// Tests for <see cref="CongregationReportService"/> (Religious Congregations RC9): each report calls its Diocese repository method once with the query as given (never a Portal
    /// method) and answers the page with "Data retrieved successfully.", a request without a user is UnAuthorized without reading data, and a failure is an InternalServerError.
    /// </summary>
    public class CongregationReportServiceTests
    {
        private readonly FakeCongregationReportRepository _repository = new();

        private CongregationReportService Service(UserContextData? user = null)
        {
            return new CongregationReportService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationReportService>.Instance);
        }

        [Fact]
        public async Task GetSummaryListAsync_Success_ReturnsThePageOfTheDioceseMethod()
        {
            var query = new CongregationSummaryQueryDTO { PageNumber = 2, PageSize = 25, CongregationType = 1, Status = 1, SortBy = "members", SortDescending = true };

            var result = await Service().GetSummaryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<CongregationSummaryResult>>(result.ResultData);
            Assert.Equal(2, page.PageNumber);
            Assert.Equal(25, page.PageSize);
            Assert.Equal([nameof(ICongregationReportRepository.GetSummaryListAsync)], _repository.Calls);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetAwayMemberListAsync_Success_ReturnsThePage()
        {
            var query = new CongregationAwayQueryDTO { Status = 2, IsAbroad = true };

            var result = await Service().GetAwayMemberListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.IsType<PagedResult<CongregationAwayMemberResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetAwayMemberListAsync)], _repository.Calls);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetAssignmentEndingListAsync_Success_ReturnsThePage()
        {
            var query = new CongregationAssignmentEndingQueryDTO { Days = 90 };

            var result = await Service().GetAssignmentEndingListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<CongregationAssignmentEndingResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetAssignmentEndingListAsync)], _repository.Calls);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetHouseListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetHouseListAsync(new CongregationPlaceQueryDTO { IsActive = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<CongregationHouseReportResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetHouseListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetWorkListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetWorkListAsync(new CongregationPlaceQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<CongregationWorkReportResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetWorkListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task EveryReport_NoUser_IsUnAuthorizedWithoutReadingData()
        {
            var service = Service(TestUsers.Anonymous());

            var results = new[]
            {
                await service.GetSummaryListAsync(new CongregationSummaryQueryDTO()),
                await service.GetAwayMemberListAsync(new CongregationAwayQueryDTO()),
                await service.GetAssignmentEndingListAsync(new CongregationAssignmentEndingQueryDTO()),
                await service.GetHouseListAsync(new CongregationPlaceQueryDTO()),
                await service.GetWorkListAsync(new CongregationPlaceQueryDTO())
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
                Assert.Null(result.ResultData);
            });
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryReport_RepositoryThrows_IsAnInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var results = new[]
            {
                await service.GetSummaryListAsync(new CongregationSummaryQueryDTO()),
                await service.GetAwayMemberListAsync(new CongregationAwayQueryDTO()),
                await service.GetAssignmentEndingListAsync(new CongregationAssignmentEndingQueryDTO()),
                await service.GetHouseListAsync(new CongregationPlaceQueryDTO()),
                await service.GetWorkListAsync(new CongregationPlaceQueryDTO())
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(5, _repository.Calls.Count);
        }

        [Fact]
        public async Task GetSummaryListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSummaryListAsync(null!));
        }
    }
}
