namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// User-visible texts of the Staff, Import Staff, Access tab and Dashboard features of the Institution portal (Institutions phase IN3, items IN3-4 to IN3-7). Title Case
    /// sentences ending with a period (backend 0.27); the file-level import texts are the shared DPCommonMessages ones (the same Excel import pattern).
    /// </summary>
    public static class StaffMessages
    {
        /// <summary>A write only the Institution Admin may do.</summary>
        public const string AdminOnly = "Only The Institution Admin Can Do This.";

        /// <summary>A change to a row kept by a congregation assignment (IN25).</summary>
        public const string CongregationRow = "This Staff Row Is Kept By The Congregation And Cannot Be Changed Here.";

        /// <summary>The job role is not an active role of the institution.</summary>
        public const string JobRoleInvalid = "Select An Active Job Role Of This Institution.";

        /// <summary>The picked person is not in the institution's diocese.</summary>
        public const string PersonNotFound = "The Selected Person Was Not Found In The Diocese.";

        /// <summary>A second current row for a person assigned here by the congregation (IN25).</summary>
        public const string AssignedByCongregation = "This Person Is Already Assigned Here By The Congregation.";

        /// <summary>Another person currently holds the Head role; {0} is the holder's name (script 927).</summary>
        public static readonly CompositeFormat HeadRoleTaken = CompositeFormat.Parse("This Role Is Already Held By {0}. End Their Role First.");

        /// <summary>Another person currently holds the Head role and the name is not known (a race caught by the database).</summary>
        public const string HeadRoleTakenNoName = "This Role Is Already Held By Another Person. End Their Role First.";

        /// <summary>The person already holds the job role here.</summary>
        public const string Duplicate = "This Person Already Holds This Job Role Here.";

        /// <summary>The Date From of a role change is not after the current Date From.</summary>
        public const string RoleChangeDateInvalid = "The Date From Of The New Role Must Be After The Date From Of The Current Role.";

        /// <summary>The Date From of a role change, or of an edit, lies in the future.</summary>
        public const string DateFromFuture = "Date From Must Not Be In The Future.";

        /// <summary>The e-mail of a person who has or had a login here cannot be changed.</summary>
        public const string EmailLocked = "The Email Of A Person Who Has Or Had Sign In Access Here Cannot Be Changed.";

        /// <summary>Another staff person here already has the new e-mail or names.</summary>
        public const string PersonExists = "Another Staff Person Here Already Has This Email Or Name.";

        /// <summary>An import row gives a Head role that someone else holds, here or in an earlier row of the file.</summary>
        public const string ImportHeadRoleTaken = "This Role Already Has A Current Holder. End Their Role First.";

        /// <summary>Too many import rows with Can Sign In Yes.</summary>
        public const string ImportTooManySignIns = "At Most 50 Rows Of One File Can Have Can Sign In Set To Yes.";

        /// <summary>The staff changed while the import was being saved.</summary>
        public const string ImportConflict = "The Staff Changed While Saving. Nothing Was Saved; Check The File Again.";

        /// <summary>The row has ended.</summary>
        public const string Ended = "This Staff Row Has Already Ended.";

        /// <summary>Can Sign In needs an e-mail.</summary>
        public const string EmailMissing = "Add An Email Before Switching Can Sign In On.";

        /// <summary>The last active Admin login would go.</summary>
        public const string LastAdmin = "At Least One Active Admin Must Remain.";

        /// <summary>Date To is before Date From.</summary>
        public const string DateToBeforeDateFrom = "Date To Must Not Be Before Date From.";

        /// <summary>Can Sign In switched on: the invitation (or the access mail) was sent.</summary>
        public const string SignInGiven = "Sign In Access Given. The Invitation Has Been Sent.";

        /// <summary>Can Sign In switched on for a person who can already sign in.</summary>
        public const string AlreadySignedIn = "This Person Can Already Sign In.";

        /// <summary>The invitation could not be created for the row (closed institution, already invited).</summary>
        public const string SignInNotGiven = "Sign In Access Could Not Be Given To This Person.";

        /// <summary>Can Sign In switched off.</summary>
        public const string SignInRemoved = "Sign In Access Removed.";

        /// <summary>The Access tab of an Admin.</summary>
        public const string PersonIsAdmin = "The Admin Has Access To Every Module.";

        /// <summary>The Access tab of a person without a login.</summary>
        public const string NoLogin = "This Person Cannot Sign In Yet. Switch Can Sign In On First.";

        /// <summary>The Role column of an import row is empty.</summary>
        public const string ImportRoleRequired = "Role Is Required.";

        /// <summary>The Role of an import row is not an active job role.</summary>
        public const string ImportRoleUnknown = "The Role Is Not An Active Job Role Of This Institution.";

        /// <summary>The Can Sign In column of an import row holds another value.</summary>
        public const string ImportCanSignInInvalid = "Can Sign In Must Be Yes Or No.";

        /// <summary>The Date From column of an import row is empty.</summary>
        public const string ImportDateFromRequired = "Date From Is Required.";

        /// <summary>The kind of person is not one of the choices.</summary>
        public const string PersonSourceInvalid = "Choose Who The Person Is.";

        /// <summary>A picked person is missing.</summary>
        public const string PersonRequired = "Select A Person.";

        /// <summary>The staff row is missing.</summary>
        public const string StaffRequired = "Staff Is Required.";

        /// <summary>The job role is missing.</summary>
        public const string JobRoleRequired = "Job Role Is Required.";

        /// <summary>Date From is missing.</summary>
        public const string DateFromRequired = "Date From Is Required.";

        /// <summary>Date To is missing.</summary>
        public const string DateToRequired = "Date To Is Required.";

        /// <summary>Date To lies in the future.</summary>
        public const string DateToFuture = "Date To Must Not Be In The Future.";

        /// <summary>The e-mail is too long.</summary>
        public const string EmailTooLong = "Email Must Be At Most 255 Characters.";

        /// <summary>The phone is too long.</summary>
        public const string PhoneTooLong = "Phone Must Be At Most 20 Characters.";

        /// <summary>An address line is too long.</summary>
        public const string AddressLineTooLong = "Address Line Must Be At Most 255 Characters.";

        /// <summary>The city is too long.</summary>
        public const string CityTooLong = "City Must Be At Most 100 Characters.";

        /// <summary>The zip code is too long.</summary>
        public const string ZipCodeTooLong = "Zip Code Must Be At Most 10 Characters.";

        /// <summary>The notes are too long.</summary>
        public const string NotesTooLong = "Notes Must Be At Most 1000 Characters.";

        /// <summary>The status filter is not one of the choices.</summary>
        public const string StatusInvalid = "Status Is Not Valid.";

        /// <summary>The source filter is not one of the choices.</summary>
        public const string SourceInvalid = "Source Is Not Valid.";

        /// <summary>The sort column is not one of the list columns.</summary>
        public const string SortByInvalid = "Sort Column Is Not Valid.";

        /// <summary>The picker search is too short.</summary>
        public const string PersonSearchTooShort = "Type At Least 3 Characters To Search.";

        /// <summary>An access value is not None, View or Manage.</summary>
        public const string AccessLevelInvalid = "Access Must Be None, View Or Manage.";

        /// <summary>A feature of the Access tab is missing.</summary>
        public const string FeatureRequired = "Module Is Required.";
    }

    /// <summary>
    /// Log templates of the Staff, Import Staff, Access tab and Dashboard features of the Institution portal (identifiers only, never personal data).
    /// </summary>
    public static class StaffLogMessages
    {
        /// <summary>A read of the staff failed.</summary>
        public const string StaffReadFailed = "Error while reading the staff of institution {InstitutionId}";

        /// <summary>A write of the staff failed.</summary>
        public const string StaffWriteFailed = "Error while saving staff row {StaffId} of institution {InstitutionId} by user {UserId}";

        /// <summary>A Can Sign In change was made.</summary>
        public const string SignInChanged = "User {UserId} switched Can Sign In of staff row {StaffId} to {CanSignIn} with outcome {Outcome}";

        /// <summary>A read or save of the Access tab failed.</summary>
        public const string AccessFailed = "Error while reading or saving the access of staff row {StaffId} by user {UserId}";

        /// <summary>The template of the import could not be built.</summary>
        public const string ImportTemplateFailed = "Error while building the staff import template of institution {InstitutionId}";

        /// <summary>The check of an import failed.</summary>
        public const string ImportValidateFailed = "Error while checking a staff import of institution {InstitutionId}";

        /// <summary>The confirm of an import failed.</summary>
        public const string ImportCommitFailed = "Error while saving a staff import of institution {InstitutionId} by user {UserId}";

        /// <summary>An import was saved.</summary>
        public const string ImportCommitted = "User {UserId} imported {ImportedRows} staff rows into institution {InstitutionId} and invited {InvitedRows}";

        /// <summary>The dashboard counts could not be read.</summary>
        public const string DashboardFailed = "Error while reading the dashboard of institution {InstitutionId}";
    }
}
