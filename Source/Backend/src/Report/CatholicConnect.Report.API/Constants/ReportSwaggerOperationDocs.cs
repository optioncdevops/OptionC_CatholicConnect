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

        /// <summary>Text shown for the certificate designer controller (hidden from the Swagger and Scalar pages).</summary>
        public const string CertificateDesignerControllerDescription = "The DevExpress Web Report Designer endpoint (DXXRD) where a parish designs its own certificate templates.";

        /// <summary>Summary of GetDesignerModel.</summary>
        public const string GetDesignerModelSummary = "Get the certificate designer";

        /// <summary>Description of GetDesignerModel.</summary>
        public const string GetDesignerModelDescription = "Returns the designer model of one certificate template of the parish, limited to the controls and fields of a certificate.";
    }
}
