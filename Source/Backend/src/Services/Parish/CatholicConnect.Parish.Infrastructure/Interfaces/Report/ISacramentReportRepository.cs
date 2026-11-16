namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the sacramental reports of the Parish microservice (Parish.usp_Report_Sacrament).
    /// </summary>
    public interface ISacramentReportRepository
    {
        /// <summary>
        /// Reads one page of the live baptism entries of the parish dated in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<BaptismReportResult>> GetBaptismReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Reads one page of the live holy eucharist entries of the parish dated in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<EucharistReportResult>> GetEucharistReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Reads one page of the live confirmation entries of the parish dated in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ConfirmationReportResult>> GetConfirmationReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Reads one page of the live matrimony entries of the parish dated in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MatrimonyReportResult>> GetMatrimonyReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Reads one page of the live bereavement and funeral entries of the parish dated in the range.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FuneralReportResult>> GetFuneralReportAsync(ReportRangeQueryDTO query);
    }
}
