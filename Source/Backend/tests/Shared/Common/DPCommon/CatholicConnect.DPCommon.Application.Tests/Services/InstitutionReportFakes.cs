namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IInstitutionReportRepository (Institutions phase IN4): fixed answers, a throw switch, the call count and the last query.
    /// </summary>
    public sealed class FakeInstitutionReportRepository: InstitutionRepositoryFake, IInstitutionReportRepository
    {
        /// <summary>Gets or sets the page the report answers.</summary>
        public PagedResult<InstitutionReportRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the counts the summary answers.</summary>
        public InstitutionReportSummaryResult Summary { get; set; } = new();

        /// <summary>Records the call and answers the page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<InstitutionReportRowResult>> GetReportAsync(InstitutionReportQueryDTO query)
        {
            Record(query);
            return Task.FromResult(Page);
        }

        /// <summary>Records the call and answers the counts.</summary>
        /// <returns>The counts.</returns>
        public Task<InstitutionReportSummaryResult> GetSummaryAsync()
        {
            Record(null);
            return Task.FromResult(Summary);
        }
    }
}
