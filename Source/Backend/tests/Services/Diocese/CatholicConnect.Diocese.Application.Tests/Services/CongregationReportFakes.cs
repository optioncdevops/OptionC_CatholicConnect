namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationReportRepository (Religious Congregations RC9): every list answers an empty page with the query's paging, records its method name and query,
    /// and can throw.
    /// </summary>
    public sealed class FakeCongregationReportRepository: ICongregationReportRepository
    {
        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public object? LastQuery { get; private set; }

        /// <summary>Records a call, throws when configured and returns an empty page with the query's paging.</summary>
        /// <typeparam name="T">The row type of the page.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<T>> Page<T>(string name, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls.Add(name);
            LastQuery = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<T> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationSummaryResult>> GetSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            return Page<CongregationSummaryResult>(nameof(GetSummaryListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAwayMemberResult>> GetAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            return Page<CongregationAwayMemberResult>(nameof(GetAwayMemberListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAssignmentEndingResult>> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            return Page<CongregationAssignmentEndingResult>(nameof(GetAssignmentEndingListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationHouseReportResult>> GetHouseListAsync(CongregationPlaceQueryDTO query)
        {
            return Page<CongregationHouseReportResult>(nameof(GetHouseListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationWorkReportResult>> GetWorkListAsync(CongregationPlaceQueryDTO query)
        {
            return Page<CongregationWorkReportResult>(nameof(GetWorkListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationSummaryResult>> GetPortalSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            return Page<CongregationSummaryResult>(nameof(GetPortalSummaryListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAwayMemberResult>> GetPortalAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            return Page<CongregationAwayMemberResult>(nameof(GetPortalAwayMemberListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAssignmentEndingResult>> GetPortalAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            return Page<CongregationAssignmentEndingResult>(nameof(GetPortalAssignmentEndingListAsync), query);
        }
    }
}
