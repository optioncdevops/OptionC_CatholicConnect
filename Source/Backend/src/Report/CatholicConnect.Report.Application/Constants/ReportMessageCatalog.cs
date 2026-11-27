namespace CatholicConnect.Report.Application.Constants
{
    /// <summary>
    /// Report-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class ReportErrorCodes
    {
    }

    /// <summary>
    /// Report-specific user-facing messages returned in ResultArgs.StatusMessage (and shown by the report viewer), in addition to the shared ErrorMessages.
    /// </summary>
    public static class ReportMessages
    {
        /// <summary>The list has more rows than one report holds; {0} is ReportLimits.MaxRows.</summary>
        public static readonly System.Text.CompositeFormat TooManyRows = System.Text.CompositeFormat.Parse("The Report Has More Than {0} Rows. Narrow The Search Or The Status And Print Again.");

        /// <summary>The report name in the viewer's URL is not known.</summary>
        public const string ReportNotFound = "The Report Was Not Found.";

        /// <summary>The status filter is not true or false.</summary>
        public const string IsClosedInvalid = "Status Must Be Open Or Closed.";
    }

    /// <summary>
    /// Log templates written by the Report service.
    /// </summary>
    public static class ReportLogMessages
    {
        /// <summary>Reading the Diocese List report failed.</summary>
        public const string GetDioceseListReportFailed = "Reading the Diocese List report failed for user {UserId}.";

        /// <summary>A user without the right on the Acutis "Diocese" feature, or a token of another portal, asked for the Diocese List report.</summary>
        public const string DioceseListReportDenied = "User {UserId} with role {RoleId} was refused the Diocese List report.";
    }
}
