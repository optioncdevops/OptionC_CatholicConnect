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

        /// <summary>The entry id of the Baptism Certificate is missing or is not a positive number.</summary>
        public const string BaptismEntryInvalid = "The Baptism Entry Is Not Valid.";

        /// <summary>The entry id of a Confirmation, First Holy Communion or Holy Matrimony Certificate is missing or is not a positive number.</summary>
        public const string CertificateEntryInvalid = "The Certificate Entry Is Not Valid.";

        /// <summary>The Report Portal sign-in was refused: the e-mail or the password is wrong (one message for both, so neither is confirmed).</summary>
        public const string PortalInvalidCredentials = "The Email Or Password Is Incorrect.";

        /// <summary>The Report Portal sign-in found the account, but it is disabled or locked.</summary>
        public const string PortalAccountUnavailable = "This Account Is Disabled Or Locked.";

        /// <summary>The Report Portal sign-in succeeded.</summary>
        public const string PortalSignedIn = "Signed In Successfully.";

        /// <summary>Too many sign-in attempts from one address in the rate-limit window.</summary>
        public const string PortalTooManyAttempts = "Too Many Sign-In Attempts. Try Again In A Minute.";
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

        /// <summary>Reading the Baptism Certificate failed.</summary>
        public const string GetBaptismCertificateReportFailed = "Reading the Baptism Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Baptism Report" feature, asked for a Baptism Certificate.</summary>
        public const string BaptismCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the Baptism Certificate.";

        /// <summary>Reading the Confirmation Certificate failed.</summary>
        public const string GetConfirmationCertificateReportFailed = "Reading the Confirmation Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Confirmation Report" feature, asked for a Confirmation Certificate.</summary>
        public const string ConfirmationCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the Confirmation Certificate.";

        /// <summary>Reading the First Holy Communion Certificate failed.</summary>
        public const string GetEucharistCertificateReportFailed = "Reading the First Holy Communion Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Holy Eucharist Report" feature, asked for a First Holy Communion Certificate.</summary>
        public const string EucharistCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the First Holy Communion Certificate.";

        /// <summary>Reading the Holy Matrimony Certificate failed.</summary>
        public const string GetMatrimonyCertificateReportFailed = "Reading the Holy Matrimony Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Matrimony Report" feature, asked for a Holy Matrimony Certificate.</summary>
        public const string MatrimonyCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the Holy Matrimony Certificate.";

        /// <summary>A Report Portal sign-in was refused. Nothing typed is logged: users sometimes type the password in the e-mail box.</summary>
        public const string PortalSignInRefused = "A Report Portal sign-in was refused.";

        /// <summary>A Report Portal sign-in succeeded.</summary>
        public const string PortalSignedIn = "Report Portal sign-in for user {UserId} with role {RoleId}.";

        /// <summary>The Report Portal sign-in lookup failed.</summary>
        public const string PortalSignInFailed = "The Report Portal sign-in lookup failed.";
    }
}
