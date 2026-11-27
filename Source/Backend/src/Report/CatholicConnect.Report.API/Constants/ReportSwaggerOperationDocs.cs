namespace CatholicConnect.Report.API.Constants
{
    /// <summary>
    /// Swagger text of the Report microservice. The controller description is used in
    /// <c>[SwaggerTag(ReportSwaggerOperationDocs.ReportControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = ReportSwaggerOperationDocs.GetXxxSummary, Description = ReportSwaggerOperationDocs.GetXxxDescription)]</c> on every action.
    /// Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c>
    /// (one sentence). When the service grows beyond one feature, group them in nested classes per feature.
    /// </summary>
    public static class ReportSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string ReportControllerDescription = "Endpoints for Report operations.";

        /// <summary>Text shown for the DevExpress Web Document Viewer controller (hidden from the Swagger and Scalar pages).</summary>
        public const string ReportViewerControllerDescription = "The DevExpress Web Document Viewer endpoint (DXXRDV) that shows, prints and exports the reports.";
    }
}
