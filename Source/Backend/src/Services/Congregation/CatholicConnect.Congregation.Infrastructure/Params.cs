namespace CatholicConnect.Congregation.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Congregation microservice, used by the stored procedures (StoredProcedure.cs). Only parameter names live here.
    /// - Common: ActionId, the paging parameters and every parameter two or more controllers of this service use.
    /// - One class per API controller, named like the controller without the Controller suffix, for the parameters only that controller's procedures take.
    /// The value is the parameter name exactly as written in SQL Server, with the leading @; ActionId is always a DefaultNumber member.
    /// </summary>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by two or more controllers of the Congregation microservice: the action selector, the paging parameters and the scope of the token.
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>Address line 1.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>Address line 2.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The approval status (1 Pending, 2 Approved, 3 Declined; RC19): the list filter of the portal assignments and parish links.</summary>
            public const string ApprovalStatus = "@ApprovalStatus";

            /// <summary>The city.</summary>
            public const string City = "@City";

            /// <summary>The congregation of the signed-in Congregation portal account (UserContextData.CongregationId), or the congregation an Acutis user manages.</summary>
            public const string CongregationId = "@CongregationId";

            /// <summary>The contact e-mail of the person.</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>The country (dbo.Country.Id).</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The signed-in user who adds a row (UserContextData.UserId), for the CreatedBy audit column.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>The current password of a password change, checked by the procedure.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The first day of a period (an announcement, a formation row).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of a period, or NULL for no end (an announcement, a formation row).</summary>
            public const string DateTo = "@DateTo";

            /// <summary>An e-mail address (sign-in, diocese, vicariate).</summary>
            public const string Email = "@Email";

            /// <summary>The establishment date (diocese, vicariate).</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The minutes a reset or invite token stays valid, passed from PasswordResetLimits or CongregationPortalLimits.</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The menu feature whose right is read (Congregation.ModuleFeature.Id, CongregationFeature).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The first name of the account.</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The house of a Local Superior (from the token for the scope, or the house of an invited Local Superior).</summary>
            public const string HouseId = "@HouseId";

            /// <summary>The identifier of the record an action reads, changes or deletes (vicariate, parish, mission parish).</summary>
            public const string Id = "@Id";

            /// <summary>Whether the row is active (an institute, a person's account).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The last name of the account.</summary>
            public const string LastName = "@LastName";

            /// <summary>The most reset tokens one account can be sent within the request window.</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>A member of a congregation (dbo.CongregationMember.Id): formation rows, assignments and absences of the Congregation portal.</summary>
            public const string MemberId = "@MemberId";

            /// <summary>A mobile number (diocese, vicariate).</summary>
            public const string Mobile = "@Mobile";

            /// <summary>A name (diocese, vicariate).</summary>
            public const string Name = "@Name";

            /// <summary>The new password of a password change or a reset, encrypted by the procedure (dbo.usp_Password_Encrypt).</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>Free notes (diocese, vicariate).</summary>
            public const string Notes = "@Notes";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>A parish (dbo.Parish.Id): the parish a pastor is posted to when added, or the parish the transfer list is filtered on.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>An institution of a parish (Parish.Institution.Id): a kind 3 assignment, or where a work is located.</summary>
            public const string ParishInstitutionId = "@ParishInstitutionId";

            /// <summary>The password typed by the user (sign-in form, or a person's new account); the procedure encrypts or compares it and never returns it.</summary>
            public const string Password = "@Password";

            /// <summary>The landline number (a diocese, a congregation house or work).</summary>
            public const string Phone = "@Phone";

            /// <summary>The role of a new account (2 Local Superior for the portal).</summary>
            public const string PortalRole = "@PortalRole";

            /// <summary>A presence of a congregation in a diocese (dbo.CongregationPresence.Id): the Congregation portal filters, pickers and targets.</summary>
            public const string PresenceId = "@PresenceId";

            /// <summary>The province of the signed-in Congregation portal account (UserContextData.ProvinceId), NULL for the whole congregation.</summary>
            public const string ProvinceId = "@ProvinceId";

            /// <summary>The role of an account: the role to sign in with or whose access is checked, or the role of a person being added.</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The first day of an assignment or an absence.</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The start date (diocese, vicariate).</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>The state (dbo.State.Id).</summary>
            public const string StateId = "@StateId";

            /// <summary>The status of a program (1 Pending, 2 In Progress, 3 Completed) or of an activity (1 Planned to 6 Cancelled).</summary>
            public const string Status = "@Status";

            /// <summary>The SHA-256 hash (lower-case hexadecimal) of a reset or invite token; the token itself is never sent to the database.</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The signed-in user who changes a row (UserContextData.UserId), for the UpdatedBy audit column.</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>The account identifier (sign-in, profile, password change of the Diocese and the Congregation portal).</summary>
            public const string UserId = "@UserId";

            /// <summary>The website address.</summary>
            public const string Website = "@Website";

            /// <summary>The length of the reset request window, in minutes.</summary>
            public const string WindowMinutes = "@WindowMinutes";

            /// <summary>The zip code.</summary>
            public const string ZipCode = "@ZipCode";
        }

        /// <summary>
        /// Parameters of the HouseController procedure (Congregation.usp_House_Manage, script 393) that no other controller uses. The scope, presence, name, address,
        /// audit and paging parameters are in <see cref="Common"/>.
        /// </summary>
        public static class House
        {
            /// <summary>The type of the house (dbo.CongregationHouseType.Id).</summary>
            public const string HouseTypeId = "@HouseTypeId";

            /// <summary>The day the bishop consented to the house.</summary>
            public const string BishopConsentOn = "@BishopConsentOn";

            /// <summary>The day the house closed, or NULL.</summary>
            public const string ClosedOn = "@ClosedOn";
        }

        /// <summary>
        /// Parameters of the MemberController procedure (Congregation.usp_Member_Manage, scripts 394 and 402) that no other controller uses.
        /// </summary>
        public static class Member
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
        /// Parameters of the FormationController procedure (Congregation.usp_Formation_Manage, script 395) that no other controller uses.
        /// </summary>
        public static class Formation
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
        /// Parameters of the AssignmentController procedure (Congregation.usp_Assignment_Manage, script 396) that no other controller uses.
        /// </summary>
        public static class Assignment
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
        /// Parameters of the AbsenceController procedure (Congregation.usp_Absence_Manage, script 397) that no other controller uses.
        /// </summary>
        public static class Absence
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
        /// Parameters of the WorkController procedure (Congregation.usp_Work_Manage, script 398) that no other controller uses.
        /// </summary>
        public static class Work
        {
            /// <summary>The type of the work (dbo.CongregationWorkType.Id), also the list filter.</summary>
            public const string WorkTypeId = "@WorkTypeId";

            /// <summary>The day the work ended, or NULL.</summary>
            public const string EndedOn = "@EndedOn";
        }

        /// <summary>
        /// Parameters of the ParishController procedure (Congregation.usp_Parish_Manage, script 399) that no other controller uses.
        /// </summary>
        public static class Parish
        {
            /// <summary>The kind of the parish link: 1 Serves In, 2 Entrusted (also the list filter).</summary>
            public const string LinkKind = "@LinkKind";
        }

        /// <summary>
        /// Parameters of the UserController procedure (dbo.usp_CongregationUser_Manage) that no other controller uses. The congregation, province, house, names, e-mail,
        /// password, token and audit parameters are in <see cref="Common"/>.
        /// </summary>
        public static class User
        {
            /// <summary>The province of the Provincial who manages the accounts (NULL = the whole congregation).</summary>
            public const string ScopeProvinceId = "@ScopeProvinceId";

            /// <summary>The only role the caller may change (2 Local Superior for the portal).</summary>
            public const string ManagedRole = "@ManagedRole";

            /// <summary>The role filter of the list (1 Provincial, 2 Local Superior), or NULL.</summary>
            public const string Role = "@Role";
        }
    }
}
