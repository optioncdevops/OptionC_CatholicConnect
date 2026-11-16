namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// Query of a paged report list (the directory tabs, the institutes, the institutions): the shared paging, search (prefix of the name) and sort columns. Bound from the query string of
    /// ReportController.
    /// </summary>
    public class ReportQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the institute members report: the shared paging, search (prefix of the first or last name) and sort, and the optional institute filter. Bound from the query string of
    /// ReportController.GetInstituteMemberReport.
    /// </summary>
    public class InstituteMemberReportQueryDTO: ReportQueryDTO
    {
        /// <summary>
        /// Gets or sets the institute the members are listed for, or null for every institute of the diocese.
        /// </summary>
        public int? InstituteId { get; set; }
    }

    /// <summary>
    /// Query of the pastor transfer report: the shared paging and sort (the search text is not used: the filters are the parish and the dates), the optional parish and the date range. Both dates or
    /// neither: with neither, the last 12 months. Bound from the query string of ReportController.GetPastorTransferReport.
    /// </summary>
    public class PastorTransferReportQueryDTO: ReportQueryDTO
    {
        /// <summary>
        /// Gets or sets the parish the postings are listed for, or null for every parish of the diocese.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the start of the range: a posting is listed when its period overlaps the range. Null (with a null end) means the last 12 months.
        /// </summary>
        public DateTime? FromDate { get; set; }

        /// <summary>
        /// Gets or sets the end of the range, not before the start. Null (with a null start) means the last 12 months.
        /// </summary>
        public DateTime? ToDate { get; set; }
    }
}
