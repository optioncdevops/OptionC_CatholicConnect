namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One entry of the report list (GetReports): a report the signed-in user may run, with its formats and parameters.
    /// </summary>
    public class ReportCatalogResult
    {
        /// <summary>Gets or sets the key the export request names.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the Title Case title of the report.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the tenant the report is limited to.</summary>
        public ReportScope Scope { get; set; } = ReportScope.Diocese;

        /// <summary>Gets or sets the formats the report can be exported to.</summary>
        public List<ReportFormat> Formats { get; set; } = [];

        /// <summary>Gets or sets the parameters of the report, in the order of the filter form.</summary>
        public List<ReportParameterResult> Parameters { get; set; } = [];
    }
}
