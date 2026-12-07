namespace CatholicConnect.Institution.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Institution microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Institution for InstitutionController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Institution.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.Institution.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Institution microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The account (dbo.UserDetails.Id): the signed-in account from UserContextData, or the account a sign-in has just proved.</summary>
            public const string UserId = "@UserId";

            /// <summary>The institution (dbo.Institution.Id): the institution of the token, or the one chosen on Choose Your Institution / named by a CFR launch.</summary>
            public const string InstitutionId = "@InstitutionId";

            /// <summary>The row a write, a read by id or a delete acts on (Institution.JobRole.Id, dbo.InstitutionDocument.Id, ...), always of the token's institution.</summary>
            public const string Id = "@Id";

            /// <summary>An e-mail address: of a sign-in, a forgot-password request or a CFR launch (Authentication), or of the institution itself (Institution Profile).</summary>
            public const string Email = "@Email";

            /// <summary>The active-status flag of a row, or of a list filter (NULL for all).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>A first name: of the signed-in account (Profile) or of a staff person (Staff).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>A last name: of the signed-in account (Profile) or of a staff person (Staff).</summary>
            public const string LastName = "@LastName";

            /// <summary>A phone number: of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string Phone = "@Phone";

            /// <summary>The first address line: of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The second address line: of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The city: of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string City = "@City";

            /// <summary>The state (dbo.State.Id): of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip code: of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The country (dbo.Country.Id): of the institution (Institution Profile) or of a staff person (Staff).</summary>
            public const string CountryId = "@CountryId";

            /// <summary>Notes: of a document (Documents) or of a staff row (Staff).</summary>
            public const string Notes = "@Notes";

            /// <summary>1 to remove the stored copy of a staff tracking record (Safe Environment, Licences And Certifications).</summary>
            public const string RemoveFile = "@RemoveFile";
        }

        /// <summary>
        /// Parameters of the InstitutionController procedure (Institution.usp_InstitutionProfile_Manage, Institution Profile, phase IN3) that no other controller uses.
        /// </summary>
        public static class Institution
        {
            /// <summary>The website of the institution.</summary>
            public const string Website = "@Website";

            /// <summary>The motto of the institution.</summary>
            public const string Motto = "@Motto";

            /// <summary>The vision statement of the institution.</summary>
            public const string Vision = "@Vision";

            /// <summary>The mission statement of the institution.</summary>
            public const string Mission = "@Mission";

            /// <summary>The server-chosen name of a newly stored logo.</summary>
            public const string LogoFileName = "@LogoFileName";

            /// <summary>1 to remove the present logo.</summary>
            public const string RemoveLogo = "@RemoveLogo";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures (Institution.usp_Authentication_Manage and Institution.usp_PasswordReset_Manage).
        /// </summary>
        public static class Authentication
        {
            /// <summary>The typed password of a sign-in (compared in SQL Server, never stored or logged).</summary>
            public const string Password = "@Password";

            /// <summary>The present password of a password change.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change or of the Set Password page (encrypted in SQL Server).</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The SHA-256 hash (64 lower-case hexadecimal characters) of a one-time token.</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The minutes a new forgot-password token stays valid.</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The most tokens an account may be sent within the window.</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The length of the request window, in minutes.</summary>
            public const string WindowMinutes = "@WindowMinutes";
        }

        /// <summary>
        /// Parameters of the MenuController procedure (Institution.usp_ModuleRight_Manage).
        /// </summary>
        public static class Menu
        {
            /// <summary>The Institution.InstitutionUser row of the account in the institution (the access the Admin gave, IN9).</summary>
            public const string InstitutionUserId = "@InstitutionUserId";

            /// <summary>The role of the account in the institution (1 Institution Admin, 2 Staff).</summary>
            public const string PortalRole = "@PortalRole";

            /// <summary>The menu feature (Institution.ModuleFeature.Id, InstitutionFeature) whose right is asked.</summary>
            public const string FeatureId = "@FeatureId";
        }

        /// <summary>
        /// Parameters of the JobRoleController procedure (Institution.usp_JobRole_Manage, Job Roles, phase IN3).
        /// </summary>
        public static class JobRole
        {
            /// <summary>The name of the job role.</summary>
            public const string Name = "@Name";

            /// <summary>The category (dbo.InstitutionRoleCategory.Id) of the job role.</summary>
            public const string RoleCategoryId = "@RoleCategoryId";

            /// <summary>The display order of the job role.</summary>
            public const string DisplayOrder = "@DisplayOrder";
        }

        /// <summary>
        /// Parameters of the InstitutionDocumentController procedure (Institution.usp_InstitutionDocument_Manage, Documents, phase IN3).
        /// </summary>
        public static class InstitutionDocument
        {
            /// <summary>The document type (dbo.InstitutionDocumentType.Id), or the type filter of the list.</summary>
            public const string DocumentTypeId = "@DocumentTypeId";

            /// <summary>The title of the document.</summary>
            public const string Title = "@Title";

            /// <summary>The issue date of the document.</summary>
            public const string DocumentDate = "@DocumentDate";

            /// <summary>The expiry date of the document.</summary>
            public const string ValidTo = "@ValidTo";

            /// <summary>The server-chosen stored file name.</summary>
            public const string FileName = "@FileName";

            /// <summary>The client's file name.</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The content type the server found.</summary>
            public const string ContentType = "@ContentType";

            /// <summary>The size of the file in bytes.</summary>
            public const string SizeBytes = "@SizeBytes";
        }

        /// <summary>
        /// Parameters of the StaffController procedure (Institution.usp_Staff_Manage, script 666) that no other controller uses. The person's names, e-mail, phone, address
        /// and notes are in Common (shared with the Profile, Institution Profile and Documents controllers).
        /// </summary>
        public static class Staff
        {
            /// <summary>The kind of person: 1 entered, 3 parish member, 4 pastor, 5 religious.</summary>
            public const string PersonSource = "@PersonSource";

            /// <summary>The picked person (Parish.Member, dbo.UserDetails or dbo.ReligiousPerson id).</summary>
            public const string PersonId = "@PersonId";

            /// <summary>The job role of the staff row (Institution.JobRole.Id).</summary>
            public const string JobRoleId = "@JobRoleId";

            /// <summary>The first day in the role.</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day in the role.</summary>
            public const string DateTo = "@DateTo";

            /// <summary>Whether the row is marked Admin.</summary>
            public const string IsPortalAdmin = "@IsPortalAdmin";

            /// <summary>The status filter of the list (1 current, 2 past).</summary>
            public const string Status = "@Status";

            /// <summary>The source filter of the list (1 to 5).</summary>
            public const string Source = "@Source";
        }

        /// <summary>
        /// Parameters of the StaffAccessController procedure (Institution.usp_StaffAccess_Manage, script 667).
        /// </summary>
        public static class StaffAccess
        {
            /// <summary>The staff row whose access is read or saved.</summary>
            public const string StaffId = "@StaffId";

            /// <summary>The JSON array of { FeatureId, AccessLevel }.</summary>
            public const string Access = "@Access";
        }

        /// <summary>
        /// Parameters of the StaffImportController procedure (Institution.usp_StaffImport_Manage, script 668).
        /// </summary>
        public static class StaffImport
        {
            /// <summary>The JSON array of the import rows.</summary>
            public const string Rows = "@Rows";
        }

        /// <summary>
        /// Parameters of the SafeEnvironmentController procedure (Institution.usp_SafeEnvironment_Manage, script 686, phase IN5) that no other controller uses. The staff row
        /// is Params.StaffAccess.StaffId and the copy columns are Params.InstitutionDocument.FileName / OriginalFileName / ContentType / SizeBytes (declared once, rule 0.4).
        /// </summary>
        public static class SafeEnvironment
        {
            /// <summary>The date of the background check.</summary>
            public const string BackgroundCheckOn = "@BackgroundCheckOn";

            /// <summary>The result of the background check (1 Cleared, 2 Pending, 3 Not Cleared).</summary>
            public const string BackgroundCheckResult = "@BackgroundCheckResult";

            /// <summary>The training programme.</summary>
            public const string TrainingProgram = "@TrainingProgram";

            /// <summary>The date the training was completed.</summary>
            public const string TrainingCompletedOn = "@TrainingCompletedOn";

            /// <summary>The date the record must be renewed.</summary>
            public const string RenewalDueOn = "@RenewalDueOn";
        }

        /// <summary>
        /// Parameters of the StaffCredentialController procedure (Institution.usp_StaffCredential_Manage, script 687, phase IN5) that no other controller uses.
        /// </summary>
        public static class StaffCredential
        {
            /// <summary>The kind: 1 Licence, 2 Certification, 3 Catechist / Religion Teacher Certification (or the list filter).</summary>
            public const string CredentialKind = "@CredentialKind";

            /// <summary>The credential type (Institution.CredentialType.Id).</summary>
            public const string CredentialTypeId = "@CredentialTypeId";

            /// <summary>The licence or certificate number.</summary>
            public const string Number = "@Number";

            /// <summary>The issuing authority or state.</summary>
            public const string IssuedBy = "@IssuedBy";

            /// <summary>The catechist level.</summary>
            public const string Level = "@Level";

            /// <summary>The catechist hours.</summary>
            public const string Hours = "@Hours";

            /// <summary>The issue date.</summary>
            public const string IssuedOn = "@IssuedOn";

            /// <summary>The expiry date (NULL = does not expire).</summary>
            public const string ExpiresOn = "@ExpiresOn";
        }

        /// <summary>
        /// Parameters of the StaffRecognitionController procedure (Institution.usp_StaffRecognition_Manage, script 688, phase IN5) that no other controller uses. The title
        /// is Params.InstitutionDocument.Title (declared once).
        /// </summary>
        public static class StaffRecognition
        {
            /// <summary>Who gave the award.</summary>
            public const string AwardedBy = "@AwardedBy";

            /// <summary>The date of the award.</summary>
            public const string AwardedOn = "@AwardedOn";

            /// <summary>The milestone the award confirms (5, 10, 25) or NULL.</summary>
            public const string MilestoneYears = "@MilestoneYears";

            /// <summary>The note of the award.</summary>
            public const string Note = "@Note";
        }

        /// <summary>
        /// Parameters of the ComplianceRenewalController procedure (Institution.usp_ComplianceRenewal_Manage, script 690, phase IN5).
        /// </summary>
        public static class ComplianceRenewal
        {
            /// <summary>The window filter: 1 overdue, 30 / 60 / 90 days, NULL overdue and the next 90 days.</summary>
            public const string Window = "@Window";

            /// <summary>The kind filter: 1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist.</summary>
            public const string ItemKind = "@ItemKind";
        }

        /// <summary>
        /// Parameters of the reminder job's procedure (Institution.usp_ComplianceReminder_Manage, script 691, phase IN5; no controller).
        /// </summary>
        public static class ComplianceReminder
        {
            /// <summary>The JSON array of the institution ids whose recipients are read.</summary>
            public const string InstitutionIds = "@InstitutionIds";

            /// <summary>The JSON array of the reminders sent ({ InstitutionId, LogKind, ItemId, DueOn, Threshold }).</summary>
            public const string Items = "@Items";
        }

        /// <summary>
        /// Parameters of the StaffExitController procedure (Institution.usp_StaffExit_Manage, script 689, phase IN5). The note is Params.StaffRecognition.Note.
        /// </summary>
        public static class StaffExit
        {
            /// <summary>The date the person left.</summary>
            public const string ExitOn = "@ExitOn";

            /// <summary>The exit reason (Institution.ExitReason.Id).</summary>
            public const string ExitReasonId = "@ExitReasonId";

            /// <summary>Whether the person may be hired again.</summary>
            public const string EligibleToRehire = "@EligibleToRehire";
        }
    }
}
