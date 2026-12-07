namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// The user-facing messages of the staff tracking (Safe Environment, Licences And Certifications, Catechist Certification, Recognition, Compliance Renewals; Institutions
    /// phase IN5): the service answers and the validator messages. Title Case, ending with a period. The copy messages are those of the Documents page
    /// (InstitutionDocumentMessages), the same rule.
    /// </summary>
    public static class StaffTrackingMessages
    {
        /// <summary>The person already has a safe-environment record.</summary>
        public const string AlreadyRecorded = "This Person Already Has A Safe Environment Record.";

        /// <summary>The renewal date is before the training date.</summary>
        public const string RenewalBeforeTraining = "Renewal Due On Must Not Be Before Training Completed On.";

        /// <summary>The credential type is unknown, inactive or of another kind.</summary>
        public const string CredentialTypeInvalid = "Select A Valid Credential Type.";

        /// <summary>The expiry date is before the issue date.</summary>
        public const string ExpiresBeforeIssued = "Expires On Must Not Be Before Issued On.";

        /// <summary>The milestone was already awarded to the person.</summary>
        public const string MilestoneAwarded = "This Milestone Has Already Been Awarded To This Person.";

        /// <summary>Validation: the staff row is not positive.</summary>
        public const string StaffRequired = "Staff Is Required.";

        /// <summary>Validation: the record identifier is not positive.</summary>
        public const string RecordRequired = "Record Is Required.";

        /// <summary>Validation: the background check result is not 1, 2 or 3.</summary>
        public const string BackgroundCheckResultInvalid = "Select A Valid Background Check Result.";

        /// <summary>Validation: the background check date is in the future.</summary>
        public const string BackgroundCheckOnFuture = "Background Check On Must Not Be In The Future.";

        /// <summary>Validation: the training date is in the future.</summary>
        public const string TrainingCompletedOnFuture = "Training Completed On Must Not Be In The Future.";

        /// <summary>Validation: the training programme is too long.</summary>
        public const string TrainingProgramTooLong = "Training Program Must Be At Most 200 Characters.";

        /// <summary>Validation: the notes are too long.</summary>
        public const string NotesTooLong = "Notes Must Be At Most 500 Characters.";

        /// <summary>Validation: the kind is not 1, 2 or 3.</summary>
        public const string CredentialKindInvalid = "Select A Valid Kind.";

        /// <summary>Validation: no credential type.</summary>
        public const string CredentialTypeRequired = "Credential Type Is Required.";

        /// <summary>Validation: the number is too long.</summary>
        public const string NumberTooLong = "Number Must Be At Most 50 Characters.";

        /// <summary>Validation: the issuer is too long.</summary>
        public const string IssuedByTooLong = "Issued By Must Be At Most 150 Characters.";

        /// <summary>Validation: the level is too long.</summary>
        public const string LevelTooLong = "Level Must Be At Most 50 Characters.";

        /// <summary>Validation: the hours are out of range.</summary>
        public const string HoursInvalid = "Hours Must Be Between 0 And 99999.9.";

        /// <summary>Validation: the issue date is in the future.</summary>
        public const string IssuedOnFuture = "Issued On Must Not Be In The Future.";

        /// <summary>Validation: the recognition title is missing.</summary>
        public const string TitleRequired = "Title Is Required.";

        /// <summary>Validation: the recognition title is too long.</summary>
        public const string TitleTooLong = "Title Must Be At Most 150 Characters.";

        /// <summary>Validation: who gave the award is too long.</summary>
        public const string AwardedByTooLong = "Awarded By Must Be At Most 150 Characters.";

        /// <summary>Validation: no award date.</summary>
        public const string AwardedOnRequired = "Awarded On Is Required.";

        /// <summary>Validation: the award date is in the future.</summary>
        public const string AwardedOnFuture = "Awarded On Must Not Be In The Future.";

        /// <summary>Validation: the milestone is not 5, 10 or 25.</summary>
        public const string MilestoneInvalid = "Milestone Must Be 5, 10 Or 25 Years.";

        /// <summary>Validation: the note is too long.</summary>
        public const string NoteTooLong = "Note Must Be At Most 500 Characters.";

        /// <summary>Validation: the Compliance Renewals window is not 1, 30, 60 or 90.</summary>
        public const string WindowInvalid = "Select A Valid Window.";

        /// <summary>Validation: the Compliance Renewals kind is not 1 to 4.</summary>
        public const string ItemKindInvalid = "Select A Valid Item Kind.";

        /// <summary>The person has no current staff row here (already left).</summary>
        public const string AlreadyLeft = "This Person Has No Current Role Here.";

        /// <summary>The exit date is in the future or before the Date From of a current role.</summary>
        public const string ExitOnInvalid = "Exit On Must Not Be In The Future Or Before The Date From Of A Current Role.";

        /// <summary>The exit reason is unknown or inactive.</summary>
        public const string ExitReasonInvalid = "Select A Valid Exit Reason.";

        /// <summary>Validation: no exit date.</summary>
        public const string ExitOnRequired = "Exit On Is Required.";

        /// <summary>Validation: the exit date is in the future.</summary>
        public const string ExitOnFuture = "Exit On Must Not Be In The Future.";

        /// <summary>Validation: no exit reason.</summary>
        public const string ExitReasonRequired = "Exit Reason Is Required.";
    }

    /// <summary>
    /// Log templates of the staff tracking and the reminder job. Identifiers only, no personal data.
    /// </summary>
    public static class StaffTrackingLogMessages
    {
        /// <summary>An exception while reading staff tracking records.</summary>
        public const string GetRecordsFailed = "Error while reading the staff tracking records of staff {StaffId} of institution {InstitutionId}";

        /// <summary>An exception while reading a copy.</summary>
        public const string GetCopyFailed = "Error while reading the copy of record {RecordId} of institution {InstitutionId}";

        /// <summary>The row names a copy that is not in the folder.</summary>
        public const string CopyMissing = "The copy of record {RecordId} of institution {InstitutionId} is missing";

        /// <summary>An exception while saving a record.</summary>
        public const string SaveRecordFailed = "Error while saving record {RecordId} of institution {InstitutionId} by user {UserId}";

        /// <summary>An exception while deleting a record.</summary>
        public const string DeleteRecordFailed = "Error while deleting record {RecordId} of institution {InstitutionId} by user {UserId}";

        /// <summary>A replaced, refused or deleted copy could not be removed.</summary>
        public const string CopyCleanupFailed = "The staff tracking copy {FileName} could not be deleted";

        /// <summary>An exception while reading the Compliance Renewals list or counts.</summary>
        public const string GetComplianceFailed = "Error while reading the compliance renewals of institution {InstitutionId}";

        /// <summary>The counts of one reminder run.</summary>
        public const string ReminderRunDone = "Compliance reminders: {Items} items, {Mails} mails sent, {Failed} mails not sent, {Recorded} thresholds recorded";

        /// <summary>An exception of one reminder run.</summary>
        public const string ReminderRunFailed = "Error while sending the compliance reminders";

        /// <summary>The Sign In link of the reminder is not configured.</summary>
        public const string ReminderSignInUrlMissing = "InstitutionPortal:SignInUrl is empty: the compliance reminders are sent without a link";
    }
}
