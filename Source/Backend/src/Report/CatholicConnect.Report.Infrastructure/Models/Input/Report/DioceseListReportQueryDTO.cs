namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// Filters of the Diocese List report: the search, status and sort of the Parish Acutis "Diocese Details" list, without paging (the report
    /// prints every matching diocese, up to ReportLimits.MaxRows). Read from the report URL of the DevExpress viewer.
    /// </summary>
    public class DioceseListReportQueryDTO
    {
        /// <summary>Gets or sets the prefix of the diocese code or name, or null for all.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the status filter: true closed, false open, null all.</summary>
        public bool? IsClosed { get; set; }

        /// <summary>Gets or sets the sort column (name, code, startedOn, establishedOn), matched against a whitelist in the procedure; null sorts by name.</summary>
        public string? SortBy { get; set; }

        /// <summary>Gets or sets a value indicating whether the sort is descending.</summary>
        public bool SortDescending { get; set; }
    }
}
