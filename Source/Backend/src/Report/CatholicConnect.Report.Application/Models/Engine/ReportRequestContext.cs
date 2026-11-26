namespace CatholicConnect.Report.Application.Models.Engine
{
    /// <summary>
    /// What a report definition receives to build one report: the scope value from the signed-in user's token, the converted parameter values and
    /// the printing details. Built by ReportService on the server, never from the request as such.
    /// </summary>
    public class ReportRequestContext
    {
        /// <summary>Gets or sets the value of the report's scope claim (diocese, parish or organisation identifier) of the signed-in user; always above 0.</summary>
        public int ScopeId { get; set; }

        /// <summary>Gets or sets the converted parameter values by parameter name (Text: string, Integer: long, Decimal: decimal, Date: DateTime, Boolean: bool, or null).</summary>
        public IReadOnlyDictionary<string, object?> Parameters { get; set; } = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets or sets the name of the signed-in user, printed on the report.</summary>
        public string PrintedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the moment the report is built, in UTC.</summary>
        public DateTime PrintedAtUtc { get; set; }

        /// <summary>Gets or sets the most rows the report may read (Report:MaxRows).</summary>
        public int MaxRows { get; set; }
    }
}
