namespace CatholicConnect.DPCommon.Application.Tests.Services.InstitutionReport
{
    /// <summary>
    /// Tests for <see cref="InstitutionReportService"/> (Institutions phase IN4): the reads answer Success with the repository data and "Data Retrieved Successfully.", a request
    /// without a user or without a diocese and a congregation is refused before any data is read, a congregation-only user is accepted, the options keep only the types and the
    /// parishes of the register options, and an exception answers InternalServerError.
    /// </summary>
    public class InstitutionReportServiceTests
    {
        private readonly FakeInstitutionReportRepository _repository = new();
        private readonly FakeInstitutionRepository _institutions = new();

        private InstitutionReportService Service(UserContextData? user = null)
        {
            return new InstitutionReportService(_repository, _institutions, user ?? TestUsers.SignedIn(), NullLogger<InstitutionReportService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user with neither a diocese nor a congregation.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(InstitutionReportService service)
        {
            return [await service.GetReportAsync(new InstitutionReportQueryDTO()), await service.GetSummaryAsync(), await service.GetOptionsAsync()];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoScope_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(0, _institutions.Calls);
        }

        [Fact]
        public async Task EveryMethod_CongregationOnlyUser_IsAccepted()
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = 7, CongregationId = 3 }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.Equal(2, _repository.Calls);
            Assert.Equal(1, _institutions.Calls);
        }

        [Fact]
        public async Task GetReport_ReturnsThePageAndPassesTheQuery()
        {
            var query = new InstitutionReportQueryDTO { SponsorKind = 2, InstitutionTypeId = 3, LocatedInParishId = 12, IsActive = false, ParishRelation = 2, Search = "St" };
            _repository.Page = new PagedResult<InstitutionReportRowResult> { Items = [new InstitutionReportRowResult { Id = 4, Name = "St Mary School", HeadName = "Anna Joseph" }], TotalCount = 1 };

            var result = await Service().GetReportAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSummary_ReturnsTheCounts()
        {
            _repository.Summary = new InstitutionReportSummaryResult { Total = 5, Active = 4, Closed = 1, Types = [new InstitutionReportTypeCountResult { InstitutionTypeId = 1, InstitutionTypeName = "School", InstitutionCount = 5 }] };

            var result = await Service().GetSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task GetOptions_KeepsTheTypesAndParishesOnly()
        {
            _institutions.Options = new InstitutionOptionsResult
            {
                Types = [new InstitutionLookupResult { Id = 1, Name = "School" }],
                Parishes = [new InstitutionParishOptionResult { Id = 12, Name = "St Mary", DioceseId = 1 }],
                RoleCategories = [new InstitutionLookupResult { Id = 1, Name = "Head" }]
            };

            var result = await Service().GetOptionsAsync();

            var options = Assert.IsType<InstitutionReportOptionsResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("School", Assert.Single(options.Types).Name);
            Assert.Equal(12, Assert.Single(options.Parishes).Id);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            _institutions.Throws = true;

            var results = await CallEveryMethodAsync(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task GetReport_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetReportAsync(null!));
        }
    }
}
