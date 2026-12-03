namespace CatholicConnect.Diocese.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/>: each report list calls its repository method once with the query as given and answers the page with "Data retrieved successfully.", the parish filter
    /// is returned whole, a request without a user is UnAuthorized without reading data, and a failure is an InternalServerError.
    /// </summary>
    public class ReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        private ReportService Service(UserContextData? user = null)
        {
            return new ReportService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ReportService>.Instance);
        }

        [Fact]
        public async Task GetDirectoryParishListAsync_Success_ReturnsThePage()
        {
            var query = new ReportQueryDTO { PageNumber = 2, PageSize = 25, Search = "St", SortBy = "city", SortDescending = true };

            var result = await Service().GetDirectoryParishListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<DirectoryParishResult>>(result.ResultData);
            Assert.Equal(2, page.PageNumber);
            Assert.Equal(25, page.PageSize);
            Assert.Equal([nameof(IReportRepository.GetDirectoryParishListAsync)], _repository.Calls);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetDirectoryMissionParishListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetDirectoryMissionParishListAsync(new ReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<DirectoryMissionParishResult>>(result.ResultData);
            Assert.Equal([nameof(IReportRepository.GetDirectoryMissionParishListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetDirectoryAssociationListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetDirectoryAssociationListAsync(new ReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<DirectoryAssociationResult>>(result.ResultData);
            Assert.Equal([nameof(IReportRepository.GetDirectoryAssociationListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetDirectoryCommunityListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetDirectoryCommunityListAsync(new ReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<DirectoryCommunityResult>>(result.ResultData);
            Assert.Equal([nameof(IReportRepository.GetDirectoryCommunityListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetInstituteReportListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetInstituteReportListAsync(new ReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<InstituteReportResult>>(result.ResultData);
            Assert.Equal([nameof(IReportRepository.GetInstituteReportListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetInstituteMemberReportListAsync_PassesTheInstituteFilterOn()
        {
            var query = new InstituteMemberReportQueryDTO { InstituteId = 4 };

            var result = await Service().GetInstituteMemberReportListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<InstituteMemberReportResult>>(result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetInstitutionReportListAsync_Success_ReturnsThePage()
        {
            var result = await Service().GetInstitutionReportListAsync(new ReportQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<InstitutionReportResult>>(result.ResultData);
            Assert.Equal([nameof(IReportRepository.GetInstitutionReportListAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetPastorTransferReportListAsync_PassesTheFiltersOn()
        {
            var query = new PastorTransferReportQueryDTO { ParishId = 3, FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) };

            var result = await Service().GetPastorTransferReportListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<PastorTransferReportResult>>(result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetPastorTransferReportOptionsAsync_Success_ReturnsTheParishesWhole()
        {
            var result = await Service().GetPastorTransferReportOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<List<ReportParishOptionResult>>(result.ResultData).Count);
        }

        [Fact]
        public async Task EveryReport_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var service = Service(TestUsers.Anonymous());

            var results = new[]
            {
                await service.GetDirectoryParishListAsync(new ReportQueryDTO()),
                await service.GetDirectoryMissionParishListAsync(new ReportQueryDTO()),
                await service.GetDirectoryAssociationListAsync(new ReportQueryDTO()),
                await service.GetDirectoryCommunityListAsync(new ReportQueryDTO()),
                await service.GetInstituteReportListAsync(new ReportQueryDTO()),
                await service.GetInstituteMemberReportListAsync(new InstituteMemberReportQueryDTO()),
                await service.GetInstitutionReportListAsync(new ReportQueryDTO()),
                await service.GetPastorTransferReportListAsync(new PastorTransferReportQueryDTO()),
                await service.GetPastorTransferReportOptionsAsync()
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryReport_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var results = new[]
            {
                await service.GetDirectoryParishListAsync(new ReportQueryDTO()),
                await service.GetDirectoryMissionParishListAsync(new ReportQueryDTO()),
                await service.GetDirectoryAssociationListAsync(new ReportQueryDTO()),
                await service.GetDirectoryCommunityListAsync(new ReportQueryDTO()),
                await service.GetInstituteReportListAsync(new ReportQueryDTO()),
                await service.GetInstituteMemberReportListAsync(new InstituteMemberReportQueryDTO()),
                await service.GetInstitutionReportListAsync(new ReportQueryDTO()),
                await service.GetPastorTransferReportListAsync(new PastorTransferReportQueryDTO()),
                await service.GetPastorTransferReportOptionsAsync()
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
