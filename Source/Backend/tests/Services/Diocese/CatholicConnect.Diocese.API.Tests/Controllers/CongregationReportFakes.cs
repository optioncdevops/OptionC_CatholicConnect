namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationReportService: every method answers with the same configured ResultArgs and records its name and query.
    /// </summary>
    public sealed class FakeCongregationReportService: RecordingFake, ICongregationReportService
    {
        /// <summary>Records GetSummaryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            return Record(nameof(GetSummaryListAsync), query);
        }

        /// <summary>Records GetAwayMemberListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            return Record(nameof(GetAwayMemberListAsync), query);
        }

        /// <summary>Records GetAssignmentEndingListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            return Record(nameof(GetAssignmentEndingListAsync), query);
        }

        /// <summary>Records GetHouseListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseListAsync(CongregationPlaceQueryDTO query)
        {
            return Record(nameof(GetHouseListAsync), query);
        }

        /// <summary>Records GetWorkListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetWorkListAsync(CongregationPlaceQueryDTO query)
        {
            return Record(nameof(GetWorkListAsync), query);
        }
    }

    /// <summary>
    /// Hand-written fake of IPortalReportService: every method answers with the same configured ResultArgs and records its name and query.
    /// </summary>
    public sealed class FakePortalReportService: RecordingFake, IPortalReportService
    {
        /// <summary>Records GetSummaryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryListAsync(PortalSummaryQueryDTO query)
        {
            return Record(nameof(GetSummaryListAsync), query);
        }

        /// <summary>Records GetAwayMemberListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAwayMemberListAsync(PortalAwayQueryDTO query)
        {
            return Record(nameof(GetAwayMemberListAsync), query);
        }

        /// <summary>Records GetAssignmentEndingListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAssignmentEndingListAsync(PortalAssignmentEndingQueryDTO query)
        {
            return Record(nameof(GetAssignmentEndingListAsync), query);
        }
    }
}
