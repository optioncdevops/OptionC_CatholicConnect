namespace CatholicConnect.Diocese.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Diocese microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Diocese for DioceseController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Diocese.Id. Add a class when a controller is added.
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
    /// parameters.Add(Params.Diocese.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Diocese microservice: the action selector and the server-side list parameters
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

            /// <summary>A parish (dbo.Parish.Id): the parish a pastor is posted to when added, or the parish the transfer list is filtered on.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The signed-in user's diocese (UserContextData.DioceseId); every query of this service is limited to it.</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The signed-in user who changes a row (UserContextData.UserId), for the UpdatedBy audit column.</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>A name (diocese, vicariate).</summary>
            public const string Name = "@Name";

            /// <summary>An e-mail address (sign-in, diocese, vicariate).</summary>
            public const string Email = "@Email";

            /// <summary>A mobile number (diocese, vicariate).</summary>
            public const string Mobile = "@Mobile";

            /// <summary>The start date (diocese, vicariate).</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>The establishment date (diocese, vicariate).</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>Free notes (diocese, vicariate).</summary>
            public const string Notes = "@Notes";

            /// <summary>The identifier of the record an action reads, changes or deletes (vicariate, parish, mission parish).</summary>
            public const string Id = "@Id";

            /// <summary>The code of a record (Id on the screens): vicariate, parish, mission parish.</summary>
            public const string Code = "@Code";

            /// <summary>The signed-in user who adds a row (UserContextData.UserId), for the CreatedBy audit column.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>Address line 1.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>Address line 2.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The city.</summary>
            public const string City = "@City";

            /// <summary>The state (dbo.State.Id).</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip code.</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The country (dbo.Country.Id).</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The landline number.</summary>
            public const string Landline = "@Landline";

            /// <summary>The website address.</summary>
            public const string Website = "@Website";

            /// <summary>The history text.</summary>
            public const string History = "@History";

            /// <summary>The patron saint of a parish or mission parish.</summary>
            public const string Patron = "@Patron";

            /// <summary>The role of an account: the role to sign in with or whose access is checked, or the role of a person being added.</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The password typed by the user (sign-in form, or a person's new account); the procedure encrypts or compares it and never returns it.</summary>
            public const string Password = "@Password";

            /// <summary>Whether the row is active (an institute, a person's account).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The first name of the account.</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The last name of the account.</summary>
            public const string LastName = "@LastName";

            /// <summary>The login e-mail of the account.</summary>
            public const string LoginEmail = "@LoginEmail";

            /// <summary>Whether the account is locked out.</summary>
            public const string IsLocked = "@IsLocked";

            /// <summary>The prefix (dbo.Prefix.Id).</summary>
            public const string PrefixId = "@PrefixId";

            /// <summary>The middle name.</summary>
            public const string MiddleName = "@MiddleName";

            /// <summary>The birth date.</summary>
            public const string BirthDate = "@BirthDate";

            /// <summary>The blood group (dbo.BloodGroup.Id).</summary>
            public const string BloodGroupId = "@BloodGroupId";

            /// <summary>The contact e-mail of the person.</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>The mission parish.</summary>
            public const string MissionParishId = "@MissionParishId";

            /// <summary>Whether the mailing address is the physical address.</summary>
            public const string MailingSameAsAddress = "@MailingSameAsAddress";

            /// <summary>Mailing address line 1.</summary>
            public const string MailingAddressLine1 = "@MailingAddressLine1";

            /// <summary>Mailing address line 2.</summary>
            public const string MailingAddressLine2 = "@MailingAddressLine2";

            /// <summary>The mailing city.</summary>
            public const string MailingCity = "@MailingCity";

            /// <summary>The mailing state.</summary>
            public const string MailingStateId = "@MailingStateId";

            /// <summary>The mailing zip code.</summary>
            public const string MailingZipCode = "@MailingZipCode";

            /// <summary>The mailing country.</summary>
            public const string MailingCountryId = "@MailingCountryId";

            /// <summary>The stored file name an upload action records (Diocese.usp_PersonFile_Manage).</summary>
            public const string FileName = "@FileName";

            /// <summary>The description (a ministry body, an association process).</summary>
            public const string Description = "@Description";

            /// <summary>The vision.</summary>
            public const string Vision = "@Vision";

            /// <summary>The mission.</summary>
            public const string Mission = "@Mission";

            /// <summary>The name an uploaded banner had.</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The name the service stored a banner, the logo or the signature under.</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The signed-in user (UserContextData.UserId): a caller cannot lock, disable or delete their own account.</summary>
            public const string CallerId = "@CallerId";

            /// <summary>The start of a date range: the previous-announcements range of the announcement list, or the range of the pastor transfer report; NULL for none.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The end of a date range: the previous-announcements range of the announcement list, or the range of the pastor transfer report; NULL for none.</summary>
            public const string ToDate = "@ToDate";

            /// <summary>The title of the process.</summary>
            public const string Title = "@Title";

            /// <summary>The association the process belongs to (Diocese.Ministry.Id of kind Association).</summary>
            public const string MinistryId = "@MinistryId";

            /// <summary>The status of a program (1 Pending, 2 In Progress, 3 Completed) or of an activity (1 Planned to 6 Cancelled).</summary>
            public const string Status = "@Status";

            /// <summary>The kind of the owner of an activity (1 association, 2 council, 3 commission, 4 community, 6 program) or of a meeting (1 to 4).</summary>
            public const string OwnerKind = "@OwnerKind";

            /// <summary>The owner of an activity or a meeting: the ministry or the program the list, the options or the new row belongs to.</summary>
            public const string OwnerId = "@OwnerId";

            /// <summary>The start of an activity or a meeting (date and time).</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The account identifier (sign-in, profile, password change of the Diocese and the Congregation portal).</summary>
            public const string UserId = "@UserId";

            /// <summary>The current password of a password change, checked by the procedure.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change or a reset, encrypted by the procedure (dbo.usp_Password_Encrypt).</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The SHA-256 hash (lower-case hexadecimal) of a reset or invite token; the token itself is never sent to the database.</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The minutes a reset or invite token stays valid, passed from PasswordResetLimits or CongregationPortalLimits.</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The most reset tokens one account can be sent within the request window.</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The length of the reset request window, in minutes.</summary>
            public const string WindowMinutes = "@WindowMinutes";

            /// <summary>The congregation of the signed-in Congregation portal account (UserContextData.CongregationId), or the congregation an Acutis user manages.</summary>
            public const string CongregationId = "@CongregationId";

            /// <summary>The province of the signed-in Congregation portal account (UserContextData.ProvinceId), NULL for the whole congregation.</summary>
            public const string ProvinceId = "@ProvinceId";

            /// <summary>The house of a Local Superior (from the token for the scope, or the house of an invited Local Superior).</summary>
            public const string HouseId = "@HouseId";

            /// <summary>A presence of a congregation in a diocese (dbo.CongregationPresence.Id): the Congregation portal filters, pickers and targets.</summary>
            public const string PresenceId = "@PresenceId";

            /// <summary>The landline number (a diocese, a congregation house or work).</summary>
            public const string Phone = "@Phone";

            /// <summary>The first day of a period (an announcement, a formation row).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of a period, or NULL for no end (an announcement, a formation row).</summary>
            public const string DateTo = "@DateTo";

            /// <summary>A member of a congregation (dbo.CongregationMember.Id): formation rows, assignments and absences of the Congregation portal.</summary>
            public const string MemberId = "@MemberId";

            /// <summary>An institution of a parish (Parish.Institution.Id): a kind 3 assignment, or where a work is located.</summary>
            public const string ParishInstitutionId = "@ParishInstitutionId";

            /// <summary>The first day of an assignment or an absence.</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The approval status (1 Pending, 2 Approved, 3 Declined; RC19): the list filter of the portal assignments and parish links.</summary>
            public const string ApprovalStatus = "@ApprovalStatus";

            /// <summary>The abroad filter of the away members report (1 abroad, 0 in the diocese's country, NULL both).</summary>
            public const string IsAbroad = "@IsAbroad";

            /// <summary>The window of the assignments ending report, in days from today.</summary>
            public const string Days = "@Days";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures. The account, password and token parameters are in <see cref="Common"/> (the Congregation portal uses them too).
        /// </summary>
        public static class Authentication
        {
            /// <summary>The feature whose access is checked (Diocese.ModuleFeature.Id).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The id of a sign-in-as transfer (dbo.LoginTransfer.Id).</summary>
            public const string TransferId = "@TransferId";

            /// <summary>The portal that consumes the transfer (a LoginTransferPortal value); a transfer made for another portal is neither consumed nor burned.</summary>
            public const string TargetPortal = "@TargetPortal";
        }

        /// <summary>
        /// Parameters of the CongregationReportController procedure (dbo.usp_CongregationReport_Get) that no other controller uses. The scope, presence, status, abroad, active and
        /// window parameters are in <see cref="Common"/> (the PortalReportController uses them too).
        /// </summary>
        public static class CongregationReport
        {
            /// <summary>The congregation type filter (1 Men, 2 Women), or NULL for both.</summary>
            public const string CongregationType = "@CongregationType";
        }

        /// <summary>
        /// Parameters of the PortalHouseController procedure (dbo.usp_CongregationPortalHouse_Manage, script 393) that no other controller uses. The scope, presence, name, address,
        /// audit and paging parameters are in <see cref="Common"/>.
        /// </summary>
        public static class PortalHouse
        {
            /// <summary>The type of the house (dbo.CongregationHouseType.Id).</summary>
            public const string HouseTypeId = "@HouseTypeId";

            /// <summary>The day the bishop consented to the house.</summary>
            public const string BishopConsentOn = "@BishopConsentOn";

            /// <summary>The day the house closed, or NULL.</summary>
            public const string ClosedOn = "@ClosedOn";
        }

        /// <summary>
        /// Parameters of the PortalMemberController procedure (dbo.usp_CongregationPortalMember_Manage, scripts 394 and 402) that no other controller uses.
        /// </summary>
        public static class PortalMember
        {
            /// <summary>The kind of the member: 1 Priest, 2 Brother, 3 Seminarian, 4 Sister (it sets the person's role).</summary>
            public const string MemberKind = "@MemberKind";

            /// <summary>The person's date of birth.</summary>
            public const string DateOfBirth = "@DateOfBirth";

            /// <summary>The day the member entered the congregation.</summary>
            public const string EntryDate = "@EntryDate";

            /// <summary>The day of the first profession.</summary>
            public const string FirstProfessionDate = "@FirstProfessionDate";

            /// <summary>The day of the perpetual profession.</summary>
            public const string PerpetualProfessionDate = "@PerpetualProfessionDate";

            /// <summary>The status of the membership (1 Active to 7), also the list filter.</summary>
            public const string MemberStatus = "@MemberStatus";

            /// <summary>The day the status was set.</summary>
            public const string StatusDate = "@StatusDate";

            /// <summary>The House filter of the list (the current residence); the token's house is the scope parameter HouseId.</summary>
            public const string FilterHouseId = "@FilterHouseId";

            /// <summary>The day of a transfer between presences (RC18).</summary>
            public const string TransferDate = "@TransferDate";
        }

        /// <summary>
        /// Parameters of the PortalFormationController procedure (dbo.usp_CongregationPortalFormation_Manage, script 395) that no other controller uses.
        /// </summary>
        public static class PortalFormation
        {
            /// <summary>The formation stage (dbo.FormationStage.Id): the list filter and the stage of a row.</summary>
            public const string FormationStageId = "@FormationStageId";

            /// <summary>The institution of a formation row.</summary>
            public const string Institution = "@Institution";

            /// <summary>The head of the institution of a formation row.</summary>
            public const string HeadOfInstitution = "@HeadOfInstitution";

            /// <summary>The place of a formation row.</summary>
            public const string Place = "@Place";
        }

        /// <summary>
        /// Parameters of the PortalAssignmentController procedure (dbo.usp_CongregationPortalAssignment_Manage, script 396) that no other controller uses.
        /// </summary>
        public static class PortalAssignment
        {
            /// <summary>The kind of the assignment, 1 to 6 (also the list filter and the kind of the target options).</summary>
            public const string AssignmentKind = "@AssignmentKind";

            /// <summary>The house of a Residence assignment (kind 1); named so it is not taken for the token's house.</summary>
            public const string TargetHouseId = "@TargetHouseId";

            /// <summary>The work of a kind 2 assignment.</summary>
            public const string WorkId = "@WorkId";

            /// <summary>The place name of a kind 5 or 6 assignment.</summary>
            public const string PlaceName = "@PlaceName";

            /// <summary>The city of a kind 5 or 6 assignment.</summary>
            public const string PlaceCity = "@PlaceCity";

            /// <summary>The country of a kind 6 assignment.</summary>
            public const string PlaceCountryId = "@PlaceCountryId";

            /// <summary>The note of the role Other.</summary>
            public const string RoleNote = "@RoleNote";

            /// <summary>1 when the assignment is temporary (it then needs an expected end).</summary>
            public const string IsTemporary = "@IsTemporary";

            /// <summary>The expected end of a temporary assignment.</summary>
            public const string ExpectedEndDate = "@ExpectedEndDate";

            /// <summary>The end of an assignment (EndAssignment).</summary>
            public const string EndDate = "@EndDate";
        }

        /// <summary>
        /// Parameters of the PortalAbsenceController procedure (dbo.usp_CongregationPortalAbsence_Manage, script 397) that no other controller uses.
        /// </summary>
        public static class PortalAbsence
        {
            /// <summary>The purpose of the absence (dbo.AbsencePurpose.Id).</summary>
            public const string AbsencePurposeId = "@AbsencePurposeId";

            /// <summary>The host institution abroad.</summary>
            public const string HostInstitution = "@HostInstitution";

            /// <summary>The address abroad.</summary>
            public const string AddressAbroad = "@AddressAbroad";

            /// <summary>The phone number during the absence.</summary>
            public const string ContactPhone = "@ContactPhone";

            /// <summary>The expected return.</summary>
            public const string ExpectedReturnDate = "@ExpectedReturnDate";

            /// <summary>The return.</summary>
            public const string ReturnDate = "@ReturnDate";
        }

        /// <summary>
        /// Parameters of the PortalWorkController procedure (dbo.usp_CongregationPortalWork_Manage, script 398) that no other controller uses.
        /// </summary>
        public static class PortalWork
        {
            /// <summary>The type of the work (dbo.CongregationWorkType.Id), also the list filter.</summary>
            public const string WorkTypeId = "@WorkTypeId";

            /// <summary>The day the work ended, or NULL.</summary>
            public const string EndedOn = "@EndedOn";
        }

        /// <summary>
        /// Parameters of the PortalParishController procedure (dbo.usp_CongregationPortalParish_Manage, script 399) that no other controller uses.
        /// </summary>
        public static class PortalParish
        {
            /// <summary>The kind of the parish link: 1 Serves In, 2 Entrusted (also the list filter).</summary>
            public const string LinkKind = "@LinkKind";
        }

        /// <summary>
        /// Parameters of the PortalUserController procedure (dbo.usp_CongregationUser_Manage) that no other controller uses. The congregation, province, house, names, e-mail,
        /// password, token and audit parameters are in <see cref="Common"/>.
        /// </summary>
        public static class PortalUser
        {
            /// <summary>The province of the Provincial who manages the accounts (NULL = the whole congregation).</summary>
            public const string ScopeProvinceId = "@ScopeProvinceId";

            /// <summary>The only role the caller may change (2 Local Superior for the portal).</summary>
            public const string ManagedRole = "@ManagedRole";

            /// <summary>The role of a new account (2 Local Superior for the portal).</summary>
            public const string PortalRole = "@PortalRole";

            /// <summary>The role filter of the list (1 Provincial, 2 Local Superior), or NULL.</summary>
            public const string Role = "@Role";
        }

        /// <summary>
        /// Parameters of the UserRightController procedure (Diocese.usp_UserRight_Manage) that no other controller uses. The diocese, the role and the audit columns are in <see cref="Common"/>.
        /// </summary>
        public static class UserRight
        {
            /// <summary>The rights to save, a table-valued parameter of the type Diocese.UserRightType (FeatureId, AccessRight).</summary>
            public const string Rights = "@Rights";
        }

        /// <summary>
        /// Parameters of the SupportDataController procedure (Diocese.usp_SupportData_Manage) that no other controller uses. The diocese, id, name, audit and paging parameters are in <see cref="Common"/>.
        /// </summary>
        public static class SupportData
        {
            /// <summary>The Data Acquisition list (the node of the tree): 1 User Role, 2 Designation, 3 Education Level, 4 Program, 5 Ministries Role.</summary>
            public const string SupportDataId = "@SupportDataId";
        }

        /// <summary>
        /// Parameters of the AnnouncementController procedure (Diocese.usp_Announcement_Manage) that no other controller uses. The diocese, the caller, the id, the title, the audit and
        /// the paging parameters are in <see cref="Common"/>.
        /// </summary>
        public static class Announcement
        {
            /// <summary>The announcement text (plain text).</summary>
            public const string Content = "@Content";

            /// <summary>Who the announcement is posted to, as a JSON array of audience codes.</summary>
            public const string Audiences = "@Audiences";
        }

        /// <summary>
        /// Parameters of the DashboardController procedure (Diocese.usp_Dashboard_Get) that no other controller uses. The diocese and the role of the token are in <see cref="Common"/>.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>The ids of the announcements to read the text of, as a JSON array (the ones the announcement list chose by its visibility rule).</summary>
            public const string AnnouncementIds = "@AnnouncementIds";
        }

        /// <summary>
        /// Parameters of the ReportController procedure (Diocese.usp_Report_Manage) that no other controller uses. The diocese, the parish filter, the date range and the paging parameters are in
        /// <see cref="Common"/>.
        /// </summary>
        public static class Report
        {
            /// <summary>The institute the institute members are listed for, or NULL for every institute of the diocese.</summary>
            public const string InstituteId = "@InstituteId";
        }

        /// <summary>
        /// Parameters of the CustomReportController procedures (Diocese.usp_CustomReport_Manage and Diocese.usp_CustomReport_Run) that no other controller uses. The diocese, the id, the name, the
        /// description, the audit and the paging parameters are in <see cref="Common"/>.
        /// </summary>
        public static class CustomReport
        {
            /// <summary>The report type: 4 Pastor, 5 Staff, 6 Religious Men, 7 Religious Women.</summary>
            public const string TypeId = "@TypeId";

            /// <summary>The ids of the catalogue columns of a report as a JSON array, in display order.</summary>
            public const string Columns = "@Columns";
        }

        /// <summary>
        /// Parameters of the BishopMessageController procedure (Diocese.usp_BishopMessage_Manage) that no other controller uses. The diocese and the audit are in <see cref="Common"/>.
        /// </summary>
        public static class BishopMessage
        {
            /// <summary>The Bishop's message (plain text).</summary>
            public const string Message = "@Message";
        }

        /// <summary>
        /// Parameters of the DioceseController procedures.
        /// </summary>
        public static class Diocese
        {
            /// <summary>The motto.</summary>
            public const string Motto = "@Motto";

            /// <summary>The bishop (dbo.UserDetails.Id).</summary>
            public const string BishopId = "@BishopId";

            /// <summary>The bishop's secretary (dbo.UserDetails.Id).</summary>
            public const string BishopSecretaryId = "@BishopSecretaryId";

            /// <summary>The vicar general (dbo.UserDetails.Id).</summary>
            public const string VicarGeneralId = "@VicarGeneralId";

            /// <summary>The administrator (dbo.UserDetails.Id).</summary>
            public const string AdministratorId = "@AdministratorId";

            /// <summary>The fax number.</summary>
            public const string Fax = "@Fax";

        }

        /// <summary>
        /// Parameters of the VicariateController procedures.
        /// </summary>
        public static class Vicariate
        {
            /// <summary>The vicar (dbo.UserDetails.Id).</summary>
            public const string VicarId = "@VicarId";

        }
        /// <summary>
        /// Parameters of the InstituteController procedure (Diocese.usp_Institute_Manage) that no other controller uses. The code and the name are in <see cref="Common"/>.
        /// </summary>
        public static class Institute
        {
            /// <summary>Who manages the institute: 1 Religious Men, 2 Religious Women.</summary>
            public const string ManageBy = "@ManageBy";
        }

        /// <summary>
        /// Parameters of the activity controllers' procedure (Diocese.usp_Activity_Manage) that no other controller uses.
        /// </summary>
        public static class Activity
        {
            /// <summary>The objective of the activity.</summary>
            public const string Objective = "@Objective";

            /// <summary>Who sponsors the activity.</summary>
            public const string SponsoredBy = "@SponsoredBy";

            /// <summary>The number of men taking part.</summary>
            public const string ParticipantsMen = "@ParticipantsMen";

            /// <summary>The number of women taking part.</summary>
            public const string ParticipantsWomen = "@ParticipantsWomen";

            /// <summary>The number of children taking part.</summary>
            public const string ParticipantsChildren = "@ParticipantsChildren";

            /// <summary>The expenses of the activity (decimal(18,2)).</summary>
            public const string Expenses = "@Expenses";

            /// <summary>The results achieved.</summary>
            public const string ResultsAchieved = "@ResultsAchieved";

            /// <summary>The people heading the activity, as a JSON array of user ids.</summary>
            public const string Organizers = "@Organizers";
        }

        /// <summary>
        /// Parameters of the meeting controllers' procedure (Diocese.usp_Meeting_Manage) that no other controller uses.
        /// </summary>
        public static class Meeting
        {
            /// <summary>The venue of the meeting.</summary>
            public const string Venue = "@Venue";

            /// <summary>The number of attendees.</summary>
            public const string Attendees = "@Attendees";

            /// <summary>The end of the meeting (date and time).</summary>
            public const string EndsAt = "@EndsAt";

            /// <summary>The agenda.</summary>
            public const string Agenda = "@Agenda";

            /// <summary>The proceedings.</summary>
            public const string Proceedings = "@Proceedings";

            /// <summary>The remarks.</summary>
            public const string Remarks = "@Remarks";

            /// <summary>The action items, as a JSON array of { Item, ResponsibleUserId, Deadline }.</summary>
            public const string ActionItems = "@ActionItems";

            /// <summary>The attachment a remove or a file read names.</summary>
            public const string AttachmentId = "@AttachmentId";

            /// <summary>The size of an attachment in bytes.</summary>
            public const string SizeBytes = "@SizeBytes";
        }
        /// <summary>
        /// Parameters of the ParishController procedures.
        /// </summary>
        public static class Parish
        {
            /// <summary>The vicariate of the parish, or the vicariate the list is filtered on.</summary>
            public const string VicariateId = "@VicariateId";

            /// <summary>The pastor of a new parish (dbo.UserDetails.Id).</summary>
            public const string PastorId = "@PastorId";

            /// <summary>The associate pastors of a new parish, as a JSON array of account ids.</summary>
            public const string AssociatePastorIds = "@AssociatePastorIds";

            /// <summary>The assistant pastors of a new parish, as a JSON array of account ids.</summary>
            public const string AssistantPastorIds = "@AssistantPastorIds";

            /// <summary>The landmark of the parish.</summary>
            public const string Landmark = "@Landmark";

            /// <summary>The first name of the parish administrator account.</summary>
            public const string AdminFirstName = "@AdminFirstName";

            /// <summary>The last name of the parish administrator account.</summary>
            public const string AdminLastName = "@AdminLastName";

            /// <summary>The gender of the parish administrator (0 male, 1 female).</summary>
            public const string AdminGender = "@AdminGender";

            /// <summary>The login e-mail of the parish administrator account.</summary>
            public const string AdminEmail = "@AdminEmail";

            /// <summary>The password of the parish administrator account as typed, encrypted by the procedure, or NULL to keep it.</summary>
            public const string AdminPassword = "@AdminPassword";
        }

        /// <summary>
        /// Parameters of the MissionParishController procedures.
        /// </summary>
        public static class MissionParish
        {
            /// <summary>The parish a mission parish belongs to, or the parish the list is filtered on.</summary>
            public const string MainParishId = "@MainParishId";
        }

        /// <summary>
        /// Parameters of the DioceseSettingController procedures (Diocese.usp_DioceseSetting_Manage) that no other controller uses. The diocese and the audit
        /// users are in <see cref="Common"/>.
        /// </summary>
        public static class DioceseSetting
        {
            /// <summary>Whether the ids are generated from the prefixes (1) or typed by hand (0).</summary>
            public const string IsAutoCode = "@IsAutoCode";

            /// <summary>The Vicariate id prefix.</summary>
            public const string VicariatePrefix = "@VicariatePrefix";

            /// <summary>The Parish id prefix.</summary>
            public const string ParishPrefix = "@ParishPrefix";

            /// <summary>The Mission Parish id prefix.</summary>
            public const string MissionParishPrefix = "@MissionParishPrefix";

            /// <summary>The Staff id prefix.</summary>
            public const string StaffPrefix = "@StaffPrefix";

            /// <summary>The Google Calendar id.</summary>
            public const string GoogleCalendarId = "@GoogleCalendarId";

            /// <summary>The Google Calendar url.</summary>
            public const string GoogleCalendarUrl = "@GoogleCalendarUrl";

            /// <summary>The banner a delete or an image answer is for.</summary>
            public const string BannerId = "@BannerId";

        }

        /// <summary>
        /// Parameters of the PriestController procedures (Diocese.usp_Person_Manage and Diocese.usp_PersonFile_Manage) that no other controller uses. The shared ones
        /// (id, names, login, contact, mailing address, address, mobile, notes, audit, paging, role, password, active, stored file name) are in <see cref="Common"/>.
        /// </summary>
        public static class Priest
        {
            /// <summary>Whether the person may sign in to the Diocese portal.</summary>
            public const string HasPortalAccess = "@HasPortalAccess";

            /// <summary>The designation (dbo.Designation.Id).</summary>
            public const string DesignationId = "@DesignationId";

            /// <summary>The consecrators.</summary>
            public const string Consecrators = "@Consecrators";

            /// <summary>The stored photo file name.</summary>
            public const string PhotoFileName = "@PhotoFileName";

            /// <summary>The stored signature file name.</summary>
            public const string SignatureFileName = "@SignatureFileName";

            /// <summary>The sacraments as a JSON object.</summary>
            public const string Sacrament = "@Sacrament";

            /// <summary>The education rows as a JSON array.</summary>
            public const string Education = "@Education";

            /// <summary>The formation rows as a JSON array.</summary>
            public const string Formation = "@Formation";
        }
        /// <summary>
        /// Parameters of the StaffController procedure (Diocese.usp_Staff_Manage) that no other controller uses. The shared ones (id, names, login, contact, addresses, mobile, notes, audit, paging,
        /// role, password, active, stored file name) are in <see cref="Common"/>.
        /// </summary>
        public static class Staff
        {
            /// <summary>The gender of the account (0 Male, 1 Female).</summary>
            public const string Gender = "@Gender";

            /// <summary>The primary role of the account.</summary>
            public const string PrimaryRoleId = "@PrimaryRoleId";

            /// <summary>Every role of the account, as a JSON array of role ids.</summary>
            public const string RoleIds = "@RoleIds";
        }
        /// <summary>
        /// Parameters of the VicariateImportController procedure (Diocese.usp_VicariateImport_Manage) that no other controller uses. The diocese and the creator are in <see cref="Common"/>.
        /// </summary>
        public static class VicariateImport
        {
            /// <summary>The rows of the workbook as a JSON array.</summary>
            public const string Rows = "@Rows";
        }

        /// <summary>
        /// Parameters of the ParishImportController procedure (Diocese.usp_ParishImport_Manage) that no other controller uses. The diocese and the creator are in <see cref="Common"/>.
        /// </summary>
        public static class ParishImport
        {
            /// <summary>The rows of the workbook as a JSON array.</summary>
            public const string Rows = "@Rows";
        }

        /// <summary>
        /// Parameters of the StaffImportController procedure (Diocese.usp_StaffImport_Manage) that no other controller uses. The diocese and the creator are in <see cref="Common"/>.
        /// </summary>
        public static class StaffImport
        {
            /// <summary>The rows of the workbook as a JSON array.</summary>
            public const string Rows = "@Rows";

            /// <summary>The one default password of the imported accounts (never part of the rows).</summary>
            public const string DefaultPassword = "@DefaultPassword";
        }

        /// <summary>
        /// Parameters of the four ministry controllers (Council, Commission, Association, Community), which share one procedure (Diocese.usp_Ministry_Manage) that no other controller
        /// uses. The shared ones (id, name, establishment date, active flag, description, audit, paging) are in <see cref="Common"/>.
        /// </summary>
        public static class Ministry
        {
            /// <summary>The kind of body: 1 association, 2 council, 3 commission, 4 community (a MinistryKind value).</summary>
            public const string Kind = "@Kind";

            /// <summary>Whether an association accepts clergy as members.</summary>
            public const string AllowPriestNun = "@AllowPriestNun";

            /// <summary>Whether an association accepts staff as members.</summary>
            public const string AllowStaff = "@AllowStaff";

            /// <summary>The members of a save as a JSON array of { Id, UserId, ManagementRoleId, DateFrom, DateTo, Status }; NULL leaves the members of an update alone.</summary>
            public const string Members = "@Members";
        }

        /// <summary>
        /// Parameters of the AssociationProcessController procedure (Diocese.usp_AssociationProcess_Manage) that no other controller uses. The id, description and audit are in <see cref="Common"/>.
        /// </summary>
        public static class AssociationProcess
        {
        }

        /// <summary>
        /// Parameters of the PastorTransferController procedure (Diocese.usp_PastorTransfer_Manage) that no other controller uses. The parish filter is in <see cref="Common"/>.
        /// </summary>
        public static class PastorTransfer
        {
            /// <summary>The moves of a transfer, as a JSON array of { UserId, TargetParishId, TargetRoleId }.</summary>
            public const string Moves = "@Moves";

            /// <summary>The signed-in user who transfers (UserContextData.UserId), written on the new posting.</summary>
            public const string TransferredBy = "@TransferredBy";
        }
    }
}
