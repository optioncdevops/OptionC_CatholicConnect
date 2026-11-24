namespace CatholicConnect.Congregation.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/> (Congregation portal, Religious Congregations RC9): each report calls its Portal repository method once (never a Diocese method, so
    /// the scope is the token's congregation, province and house), answers "Data Retrieved Successfully.", refuses a request without a congregation account (a staff user included)
    /// without reading data, and turns a failure into an InternalServerError.
    /// </summary>
    public class ReportServiceTests
    {
        private readonly FakeCongregationReportRepository _repository = new();

        private static UserContextData Account()
        {
            return new UserContextData { UserId = 41, CongregationId = 9, ProvinceId = 5, HouseId = 17, PortalRole = 2 };
        }

        private ReportService Service(UserContextData? user = null)
        {
            return new ReportService(_repository, user ?? Account(), NullLogger<ReportService>.Instance);
        }

        [Fact]
        public async Task GetSummaryListAsync_Success_CallsThePortalMethod()
        {
            var query = new ReportSummaryQueryDTO { PageNumber = 1, PageSize = 10, PresenceId = 3 };

            var result = await Service().GetSummaryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.IsType<PagedResult<CongregationSummaryResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetPortalSummaryListAsync)], _repository.Calls);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetAwayMemberListAsync_Success_CallsThePortalMethod()
        {
            var query = new ReportAwayQueryDTO { Status = 2 };

            var result = await Service().GetAwayMemberListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<CongregationAwayMemberResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetPortalAwayMemberListAsync)], _repository.Calls);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetAssignmentEndingListAsync_Success_CallsThePortalMethod()
        {
            var query = new ReportAssignmentEndingQueryDTO { Days = 60 };

            var result = await Service().GetAssignmentEndingListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<CongregationAssignmentEndingResult>>(result.ResultData);
            Assert.Equal([nameof(ICongregationReportRepository.GetPortalAssignmentEndingListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task EveryReport_StaffUserOrNoUser_IsUnAuthorizedWithoutReadingData()
        {
            foreach (var user in new[] { TestUsers.SignedIn(), TestUsers.Anonymous() })
            {
                var service = Service(user);

                var results = new[]
                {
                    await service.GetSummaryListAsync(new ReportSummaryQueryDTO()),
                    await service.GetAwayMemberListAsync(new ReportAwayQueryDTO()),
                    await service.GetAssignmentEndingListAsync(new ReportAssignmentEndingQueryDTO())
                };

                Assert.All(results, result =>
                {
                    Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                    Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
                });
            }

            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryReport_RepositoryThrows_IsAnInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var results = new[]
            {
                await service.GetSummaryListAsync(new ReportSummaryQueryDTO()),
                await service.GetAwayMemberListAsync(new ReportAwayQueryDTO()),
                await service.GetAssignmentEndingListAsync(new ReportAssignmentEndingQueryDTO())
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
