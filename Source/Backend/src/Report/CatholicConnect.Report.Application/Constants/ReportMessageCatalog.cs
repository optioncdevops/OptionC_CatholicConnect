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
        /// <summary>The report name in the viewer's URL is not known.</summary>
        public const string ReportNotFound = "The Report Was Not Found.";

        /// <summary>The entry id of the Baptism Certificate is missing or is not a positive number.</summary>
        public const string BaptismEntryInvalid = "The Baptism Entry Is Not Valid.";

        /// <summary>The entry id of a Confirmation, First Holy Communion or Holy Matrimony Certificate is missing or is not a positive number.</summary>
        public const string CertificateEntryInvalid = "The Certificate Entry Is Not Valid.";
    }

    /// <summary>
    /// Log templates written by the Report service.
    /// </summary>
    public static class ReportLogMessages
    {
        /// <summary>Reading the Baptism Certificate failed.</summary>
        public const string GetBaptismCertificateReportFailed = "Reading the Baptism Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Baptism Report" feature, asked for a Baptism Certificate.</summary>
        public const string BaptismCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the Baptism Certificate.";

        /// <summary>Reading the Confirmation Certificate failed.</summary>
        public const string GetConfirmationCertificateReportFailed = "Reading the Confirmation Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Confirmation Report" feature, asked for a Confirmation Certificate.</summary>
        public const string ConfirmationCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the Confirmation Certificate.";

        /// <summary>Reading the First Holy Communion Certificate failed.</summary>
        public const string GetHolyCommunionCertificateReportFailed = "Reading the First Holy Communion Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Holy Eucharist Report" feature, asked for a First Holy Communion Certificate.</summary>
        public const string HolyCommunionCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the First Holy Communion Certificate.";

        /// <summary>Reading the Holy Matrimony Certificate failed.</summary>
        public const string GetMatrimonyCertificateReportFailed = "Reading the Holy Matrimony Certificate of entry {Id} failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without the right on the Parish "Matrimony Report" feature, asked for a Holy Matrimony Certificate.</summary>
        public const string MatrimonyCertificateReportDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the Holy Matrimony Certificate.";
    }
}
