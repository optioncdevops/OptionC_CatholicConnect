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

        /// <summary>The parish has no active certificate template with the code of the report URL for the sacrament (deleted, of another parish, or a built-in one).</summary>
        public const string CertificateTemplateNotFound = "The Certificate Template Was Not Found.";

        /// <summary>The designer offered "Save As": a new certificate template is created on the Report Settings page, not in the designer.</summary>
        public const string CertificateSaveAsNotSupported = "Create A New Certificate Template On The Report Settings Page.";

        /// <summary>The saved design is larger than CertificateLayoutLimits.LayoutMaxBytes.</summary>
        public const string CertificateDesignTooLarge = "The Certificate Design Is Too Large. Use Smaller Pictures.";

        /// <summary>The design does not use the certificate's own data, or adds another data source.</summary>
        public const string CertificateDataSourceInvalid = "The Certificate Design Must Use Only The Certificate Fields.";

        /// <summary>The design contains a control the certificate designer does not support; {0} is the control's name.</summary>
        public static readonly System.Text.CompositeFormat CertificateControlNotSupported = System.Text.CompositeFormat.Parse("The Control {0} Is Not Supported On A Certificate.");

        /// <summary>The design contains report scripts.</summary>
        public const string CertificateScriptsNotAllowed = "The Certificate Design Must Not Contain Scripts.";

        /// <summary>The design contains report parameters or calculated fields.</summary>
        public const string CertificateParametersNotAllowed = "The Certificate Design Must Not Contain Parameters Or Calculated Fields.";

        /// <summary>The design loads a picture or opens a link from an address.</summary>
        public const string CertificateExternalContentNotAllowed = "The Certificate Design Must Not Load Pictures Or Links From An Address.";

        /// <summary>An expression of the design cannot be read; {0} is the control's name.</summary>
        public static readonly System.Text.CompositeFormat CertificateExpressionInvalid = System.Text.CompositeFormat.Parse("The Expression Of {0} Is Not Valid.");

        /// <summary>An expression of the design uses a field the certificate does not have; {0} is the field, {1} the control's name.</summary>
        public static readonly System.Text.CompositeFormat CertificateFieldUnknown = System.Text.CompositeFormat.Parse("The Field {0} Used By {1} Is Not A Field Of This Certificate.");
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

        /// <summary>A token without a parish asked for the layout of a parish certificate template (to print with it or to design it).</summary>
        public const string CertificateTemplateLayoutDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused a certificate template layout.";

        /// <summary>Reading the layout of a parish certificate template failed.</summary>
        public const string GetCertificateTemplateLayoutFailed = "Reading certificate template {Code} of sacrament {SacramentType} failed for user {UserId} of parish {ParishId}.";

        /// <summary>Checking the right to design certificate templates failed.</summary>
        public const string GetCertificateDesignerAccessFailed = "Checking the certificate designer right failed for user {UserId} of parish {ParishId}.";

        /// <summary>A token without a parish, or a role without Read/Write on the Parish "Report Settings" feature, asked to design or save a certificate template.</summary>
        public const string CertificateDesignerDenied = "User {UserId} with role {RoleId} of parish {ParishId} was refused the certificate designer.";

        /// <summary>Saving the layout of a parish certificate template failed.</summary>
        public const string SaveCertificateTemplateLayoutFailed = "Saving certificate template {Code} of sacrament {SacramentType} failed for user {UserId} of parish {ParishId}.";
    }
}
