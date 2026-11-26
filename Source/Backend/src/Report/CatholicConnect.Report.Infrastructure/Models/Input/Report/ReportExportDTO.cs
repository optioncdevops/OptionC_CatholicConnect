namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// Input model of an export: which report, in which format, shown or downloaded, with which parameter values. It carries no scope and no user:
    /// the diocese, parish or organisation always comes from the signed-in user's token.
    /// </summary>
    public class ReportExportDTO
    {
        /// <summary>Gets or sets the key of the report, as listed by GetReports.</summary>
        public string ReportKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the format of the file; it must be one of the report's formats.</summary>
        public ReportFormat Format { get; set; } = ReportFormat.Pdf;

        /// <summary>Gets or sets a value indicating whether the file is shown in the browser (print preview) instead of downloaded with a file name.</summary>
        public bool Inline { get; set; }

        /// <summary>
        /// Gets or sets the parameter values by parameter name, as text (dates yyyy-MM-dd, decimals with a "."); only the report's declared parameters
        /// are accepted, and each value is converted to the parameter's type on the server.
        /// </summary>
        public Dictionary<string, string?> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
