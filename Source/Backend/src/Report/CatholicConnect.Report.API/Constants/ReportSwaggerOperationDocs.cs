namespace CatholicConnect.Report.API.Constants
{
    /// <summary>
    /// Swagger text of the Report microservice. The controller description is used in
    /// <c>[SwaggerTag(ReportSwaggerOperationDocs.ReportControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = ReportSwaggerOperationDocs.GetReportsSummary, Description = ReportSwaggerOperationDocs.GetReportsDescription)]</c> on every action.
    /// </summary>
    public static class ReportSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string ReportControllerDescription = "Lists the reports available to the signed-in user and exports them as PDF, Excel, CSV or Word files, always limited to the user's own diocese, parish or organisation.";

        /// <summary>Summary of GetReports.</summary>
        public const string GetReportsSummary = "List available reports";

        /// <summary>Description of GetReports.</summary>
        public const string GetReportsDescription = "Returns the reports the signed-in user may run, with the formats each one offers and the parameters of its filter form.";

        /// <summary>Summary of ExportReport.</summary>
        public const string ExportReportSummary = "Export a report";

        /// <summary>Description of ExportReport.</summary>
        public const string ExportReportDescription = "Runs one report for the signed-in user's diocese, parish or organisation and returns the file; with Inline set, the file is returned without a name so the browser shows it for printing.";
    }
}
