namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// What ParishAcutis.usp_Diocese_Manage (ActionId 5) answers for the Diocese List report in one call: the rows (one page of
    /// ReportLimits.MaxRows) and the number of all matching rows.
    /// </summary>
    public class DioceseListReportDataResult
    {
        /// <summary>Gets or sets the rows of the report.</summary>
        public List<DioceseListReportResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the number of all matching dioceses (not only the rows read).</summary>
        public int TotalCount { get; set; }
    }
}
