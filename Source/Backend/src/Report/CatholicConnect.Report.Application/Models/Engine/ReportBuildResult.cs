namespace CatholicConnect.Report.Application.Models.Engine
{
    /// <summary>
    /// The outcome of building a report: the report ready to export, or the refusal because its query returned too many rows. The caller disposes the report.
    /// </summary>
    public class ReportBuildResult
    {
        /// <summary>Gets or sets the built report; null when RowLimitExceeded is true.</summary>
        public XtraReport? Report { get; set; }

        /// <summary>Gets or sets a value indicating whether the query returned more rows than ReportRequestContext.MaxRows (nothing was rendered).</summary>
        public bool RowLimitExceeded { get; set; }

        /// <summary>Gets or sets the number of rows the query returned.</summary>
        public int RowCount { get; set; }
    }
}
