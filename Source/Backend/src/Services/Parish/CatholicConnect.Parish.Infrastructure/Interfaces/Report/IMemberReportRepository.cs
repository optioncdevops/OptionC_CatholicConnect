namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the member reports of the Parish microservice (Parish.usp_Report_Member).
    /// </summary>
    public interface IMemberReportRepository
    {
        /// <summary>
        /// Reads one page of the active members whose birthday falls in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MemberReportRowResult>> GetBirthdaysAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Reads one page of the members added in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MemberListReportResult>> GetRegisteredMembersAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Reads one page of the parish member report.
        /// </summary>
        /// <param name="query">The filters, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MemberListReportResult>> GetParishMembersAsync(ParishMemberReportQueryDTO query);

        /// <summary>
        /// Reads one page of the member notes dated in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MemberNoteReportResult>> GetMemberNotesAsync(ReportRangeQueryDTO query);
    }
}
