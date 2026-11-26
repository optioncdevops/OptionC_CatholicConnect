namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One parameter of a report: declared by the report definition, listed to the client by GetReports so it can draw the filter form, and used by
    /// the server to accept and convert the value sent with an export.
    /// </summary>
    public class ReportParameterResult
    {
        /// <summary>Gets or sets the parameter name, also the stored procedure parameter without the @ (letters and digits, for example FromDate).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the Title Case label shown on the filter form and used in messages (for example "From Date").</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the type the value is converted to.</summary>
        public ReportParameterType Type { get; set; } = ReportParameterType.Text;

        /// <summary>Gets or sets a value indicating whether a value must be sent.</summary>
        public bool Required { get; set; }

        /// <summary>Gets or sets the longest text accepted for a Text parameter; ignored for the other types.</summary>
        public int MaxLength { get; set; } = ReportLimits.ParameterTextDefaultMaxLength;
    }
}
