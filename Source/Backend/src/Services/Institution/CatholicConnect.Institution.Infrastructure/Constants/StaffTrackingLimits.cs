namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, the copy rule, the sort columns and the filter values of the staff tracking (README section 5.5, Institutions phase IN5). The lengths equal the tables
    /// of scripts 738 / 739 and the parameters of the procedures 741 to 746; the validators and the repositories read them and the frontend validators mirror them.
    /// </summary>
    public static class StaffTrackingLimits
    {
        /// <summary>The folder of the copies below ApplicationFilePath:Doc_BasePath.</summary>
        public const string CopyFolder = "StaffTracking";

        /// <summary>The largest copy in bytes: 5 MB (as dbo.InstitutionDocument, CK_*_File).</summary>
        public const int CopyMaxBytes = 5 * 1024 * 1024;

        /// <summary>FileName and OriginalFileName.</summary>
        public const int FileNameMaxLength = 255;

        /// <summary>ContentType.</summary>
        public const int ContentTypeMaxLength = 100;

        /// <summary>Notes of a safe-environment record or a credential; Note of a recognition.</summary>
        public const int NotesMaxLength = 500;

        /// <summary>dbo.InstitutionSafeEnvironment.TrainingProgram.</summary>
        public const int TrainingProgramMaxLength = 200;

        /// <summary>Institution.StaffCredential.Number.</summary>
        public const int NumberMaxLength = 50;

        /// <summary>Institution.StaffCredential.IssuedBy.</summary>
        public const int IssuedByMaxLength = 150;

        /// <summary>Institution.StaffCredential.Level.</summary>
        public const int LevelMaxLength = 50;

        /// <summary>The largest value of Institution.StaffCredential.Hours (decimal(6, 1)).</summary>
        public const decimal HoursMax = 99999.9m;

        /// <summary>The precision of Institution.StaffCredential.Hours (decimal(6, 1)).</summary>
        public const byte HoursPrecision = 6;

        /// <summary>The scale of Institution.StaffCredential.Hours (decimal(6, 1)).</summary>
        public const byte HoursScale = 1;

        /// <summary>Institution.StaffRecognition.Title.</summary>
        public const int TitleMaxLength = 150;

        /// <summary>Institution.StaffRecognition.AwardedBy.</summary>
        public const int AwardedByMaxLength = 150;

        /// <summary>The credential list sort column of the type.</summary>
        public const string SortByType = "type";

        /// <summary>The credential list sort column of the number.</summary>
        public const string SortByNumber = "number";

        /// <summary>The credential list sort column of the issue date.</summary>
        public const string SortByIssuedOn = "issuedOn";

        /// <summary>The credential list sort column of the expiry date (the default).</summary>
        public const string SortByExpiresOn = "expiresOn";

        /// <summary>The recognition list sort column of the title.</summary>
        public const string SortByTitle = "title";

        /// <summary>The recognition list sort column of the award date (the default, newest first).</summary>
        public const string SortByAwardedOn = "awardedOn";

        /// <summary>The Compliance Renewals sort column of the person's name.</summary>
        public const string SortByName = "name";

        /// <summary>The Compliance Renewals sort column of the item name.</summary>
        public const string SortByItem = "item";

        /// <summary>The Compliance Renewals sort column of the kind.</summary>
        public const string SortByKind = "kind";

        /// <summary>The Compliance Renewals sort column of the due date (the default, soonest first).</summary>
        public const string SortByDueOn = "dueOn";

        /// <summary>The Compliance Renewals window "overdue".</summary>
        public const int WindowOverdue = 1;

        /// <summary>The Compliance Renewals window "due within 30 days".</summary>
        public const int Window30 = 30;

        /// <summary>The Compliance Renewals window "due within 60 days".</summary>
        public const int Window60 = 60;

        /// <summary>The Compliance Renewals window "due within 90 days".</summary>
        public const int Window90 = 90;

        /// <summary>The recognition milestone of 5 years.</summary>
        public const int Milestone5 = 5;

        /// <summary>The recognition milestone of 10 years.</summary>
        public const int Milestone10 = 10;

        /// <summary>The recognition milestone of 25 years.</summary>
        public const int Milestone25 = 25;
    }

    /// <summary>
    /// The result of a background check (dbo.InstitutionSafeEnvironment.BackgroundCheckResult). The values are stored and never change.
    /// </summary>
    public enum BackgroundCheckResult
    {
        /// <summary>Cleared.</summary>
        Cleared = 1,

        /// <summary>Pending.</summary>
        Pending = 2,

        /// <summary>Not cleared.</summary>
        NotCleared = 3
    }

    /// <summary>
    /// The kind of a licence or certification (Institution.StaffCredential.CredentialKind). The values are stored and never change.
    /// </summary>
    public enum CredentialKind
    {
        /// <summary>A licence (state teaching, nursing).</summary>
        Licence = 1,

        /// <summary>A certification (CPR / First Aid, food safety).</summary>
        Certification = 2,

        /// <summary>A catechist / religion teacher certification.</summary>
        Catechist = 3
    }

    /// <summary>
    /// The kind of a Compliance Renewals item (Institution.usp_ComplianceRenewal_Manage, script 745): the credential kind + 1 for a credential.
    /// </summary>
    public enum ComplianceItemKind
    {
        /// <summary>A safe-environment renewal.</summary>
        SafeEnvironment = 1,

        /// <summary>A licence.</summary>
        Licence = 2,

        /// <summary>A certification.</summary>
        Certification = 3,

        /// <summary>A catechist certification.</summary>
        Catechist = 4
    }

    /// <summary>
    /// The record kind of a reminder (Institution.ComplianceReminderLog.ItemKind, script 739): which table the item comes from. The values are stored and never change.
    /// </summary>
    public enum ComplianceLogKind
    {
        /// <summary>A safe-environment record (dbo.InstitutionSafeEnvironment).</summary>
        SafeEnvironment = 1,

        /// <summary>A licence or certification (Institution.StaffCredential).</summary>
        Credential = 2
    }

    /// <summary>
    /// The Result of the writes of the staff tracking procedures (741, 742, 743; a positive insert result is the new identifier). Fixed by the procedures.
    /// </summary>
    public enum StaffTrackingOutcome
    {
        /// <summary>The dates do not follow each other (renewal before training, expiry before issue) (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The credential type is unknown, inactive or of another kind (-6).</summary>
        CredentialTypeInvalid = -6,

        /// <summary>The person already has a live award for that milestone (-3).</summary>
        MilestoneAwarded = -3,

        /// <summary>The person already has a safe-environment record (-2).</summary>
        AlreadyRecorded = -2,

        /// <summary>The staff row or record was not found in the institution (0).</summary>
        NotFound = 0,

        /// <summary>Done (1, for an update or a delete).</summary>
        Done = 1
    }

    /// <summary>
    /// The Result of the writes of Institution.usp_StaffExit_Manage (744; a positive insert result is the new exit identifier). Fixed by the procedure; the values of the
    /// staff rules are those of 727.
    /// </summary>
    public enum StaffExitOutcome
    {
        /// <summary>No active Admin login would remain (-11).</summary>
        LastAdmin = -11,

        /// <summary>The person has no current staff row here: already left (-9).</summary>
        AlreadyLeft = -9,

        /// <summary>The exit date is in the future or before the Date From of a current row (-7).</summary>
        DateInvalid = -7,

        /// <summary>The exit reason is unknown or inactive (-4).</summary>
        ReasonInvalid = -4,

        /// <summary>The person has a current row added by a congregation assignment (-2).</summary>
        CongregationRow = -2,

        /// <summary>A current row is marked Admin or has a login and the caller is not the Admin (-1).</summary>
        AdminOnly = -1,

        /// <summary>The staff row or exit was not found in the institution (0).</summary>
        NotFound = 0,

        /// <summary>Done (1, for an update).</summary>
        Done = 1
    }
}
