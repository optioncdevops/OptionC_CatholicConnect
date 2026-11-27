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

        /// <summary>Text shown for the Report Portal pages (MVC views, hidden from the Swagger and Scalar pages).</summary>
        public const string ReportPortalControllerDescription = "The Report Portal pages: sign in with an Acutis account, list the reports and open one in the viewer with its filters.";

        /// <summary>Summary of the Report Portal list page.</summary>
        public const string PortalIndexSummary = "Report List";

        /// <summary>Description of the Report Portal list page.</summary>
        public const string PortalIndexDescription = "Shows the reports that can be printed; each opens its viewer page. Redirects to the sign-in page when not signed in.";

        /// <summary>Summary of the Report Portal viewer page.</summary>
        public const string PortalViewerSummary = "Report Viewer";

        /// <summary>Description of the Report Portal viewer page.</summary>
        public const string PortalViewerDescription = "Shows the filters of one report and the DevExpress viewer; Print loads the report with the values typed.";

        /// <summary>Summary of the Report Portal sign-in page.</summary>
        public const string PortalLoginSummary = "Sign-In Page";

        /// <summary>Description of the Report Portal sign-in page.</summary>
        public const string PortalLoginDescription = "Shows the sign-in form of the Report Portal (an Acutis account's e-mail and password).";

        /// <summary>Summary of the Report Portal sign-in form post.</summary>
        public const string PortalSignInSummary = "Sign In";

        /// <summary>Description of the Report Portal sign-in form post.</summary>
        public const string PortalSignInDescription = "Checks the credentials in SQL Server and sets the HttpOnly token cookie; rate limited per client address.";

        /// <summary>Summary of the Report Portal sign-out form post.</summary>
        public const string PortalSignOutSummary = "Sign Out";

        /// <summary>Description of the Report Portal sign-out form post.</summary>
        public const string PortalSignOutDescription = "Removes the token cookie and returns to the sign-in page.";
    }
}
