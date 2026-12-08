namespace CatholicConnect.DPCommon.Application.Tests.Services.InstitutionCompliance
{
    /// <summary>
    /// Tests for <see cref="InstitutionComplianceService"/> and InstitutionComplianceRepository.Scope (Safe Environment Compliance report, Institutions phase IN5): the reads
    /// answer the data, a request without a user of a diocese or a congregation is refused without reading, a failure answers 500, and the scope of every call comes from the
    /// token (the rule of the Institutions report, script 831).
    /// </summary>
    public class InstitutionComplianceServiceTests
    {
        private readonly FakeInstitutionComplianceRepository _repository = new();

        private InstitutionComplianceService Service(UserContextData user)
        {
            return new InstitutionComplianceService(_repository, user, NullLogger<InstitutionComplianceService>.Instance);
        }

        [Fact]
        public async Task GetReport_DioceseUser_AnswersThePage()
        {
            var query = new InstitutionComplianceQueryDTO { ComplianceStatus = 3 };

            var result = await Service(new UserContextData { UserId = 7, DioceseId = 1 }).GetReportAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetSummary_CongregationUser_AnswersTheTotals()
        {
            var result = await Service(new UserContextData { UserId = 41, CongregationId = 9 }).GetSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task NoDioceseOrCongregation_IsRefusedWithoutReading()
        {
            var report = await Service(new UserContextData { UserId = 7 }).GetReportAsync(new InstitutionComplianceQueryDTO());
            var summary = await Service(new UserContextData { DioceseId = 1 }).GetSummaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, report.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, summary.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DatabaseFails_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var report = await Service(new UserContextData { UserId = 7, DioceseId = 1 }).GetReportAsync(new InstitutionComplianceQueryDTO());
            var summary = await Service(new UserContextData { UserId = 7, DioceseId = 1 }).GetSummaryAsync();

            Assert.Equal(ErrorCodes.InternalServerError, report.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, summary.StatusCode);
        }

        [Fact]
        public void Scope_ParishUser_PassesTheTokensDioceseAndParishAndNoCongregation()
        {
            var repository = new InstitutionComplianceRepository(null!, new UserContextData { UserId = 7, DioceseId = 1, ParishId = 12 });

            var parameters = repository.Scope(CatholicConnect.Unified.Enums.DefaultNumber.One);

            Assert.Equal(1, parameters.Get<int>("ActionId"));
            Assert.Equal(1, parameters.Get<int?>("DioceseId"));
            Assert.Equal(12, parameters.Get<int?>("ParishId"));
            Assert.Null(parameters.Get<int?>("CongregationId"));
        }

        [Fact]
        public void Scope_CongregationUser_PassesTheTokensCongregationProvinceAndHouse()
        {
            var repository = new InstitutionComplianceRepository(null!, new UserContextData { UserId = 41, CongregationId = 9, ProvinceId = 5, HouseId = 17 });

            var parameters = repository.Scope(CatholicConnect.Unified.Enums.DefaultNumber.Two);

            Assert.Equal(2, parameters.Get<int>("ActionId"));
            Assert.Null(parameters.Get<int?>("DioceseId"));
            Assert.Equal(9, parameters.Get<int?>("CongregationId"));
            Assert.Equal(5, parameters.Get<int?>("ProvinceId"));
            Assert.Equal(17, parameters.Get<int?>("HouseId"));
        }
    }

    /// <summary>
    /// A hand-written fake of IInstitutionComplianceRepository: the page and totals to answer, the last query and a switch that makes every call throw.
    /// </summary>
    public sealed class FakeInstitutionComplianceRepository: IInstitutionComplianceRepository
    {
        /// <summary>Gets the page answered.</summary>
        public PagedResult<InstitutionComplianceRowResult> Page { get; } = new() { Items = [new InstitutionComplianceRowResult { Id = 3, Name = "St Mary School", CurrentStaff = 4, Compliant = 3, Expired = 1, CompliantPercent = 75 }], TotalCount = 1 };

        /// <summary>Gets the totals answered.</summary>
        public InstitutionComplianceSummaryResult Summary { get; } = new() { Institutions = 2, CurrentStaff = 9, Compliant = 7, NotCleared = 2, InstitutionsNeedingAttention = 1 };

        /// <summary>Gets the last query received.</summary>
        public InstitutionComplianceQueryDTO? LastQuery { get; private set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Records the query and answers the page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<InstitutionComplianceRowResult>> GetReportAsync(InstitutionComplianceQueryDTO query)
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            LastQuery = query;
            return Task.FromResult(Page);
        }

        /// <summary>Answers the totals.</summary>
        /// <returns>The totals.</returns>
        public Task<InstitutionComplianceSummaryResult> GetSummaryAsync()
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }

            return Task.FromResult(Summary);
        }
    }
}
