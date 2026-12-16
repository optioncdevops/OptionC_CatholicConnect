namespace CatholicConnect.ParishAcutis.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the ParishAcutis microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (ParishAcutis for ParishAcutisController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.ParishAcutis.Id. Add a class when a controller is added.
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
    /// parameters.Add(Params.ParishAcutis.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the ParishAcutis microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The id of the diocese or parish a sign-in-as transfer is made for (dbo.usp_LoginTransfer_Manage ActionId 1, 2, 4 and 5).</summary>
            public const string TargetId = "@TargetId";

            /// <summary>The id of the dbo.UserDetails account a sign-in-as transfer is made for (dbo.usp_LoginTransfer_Manage ActionId 4 and 5, script 924).</summary>
            public const string TargetUserId = "@TargetUserId";

            /// <summary>The minutes a reset token or a sign-in-as transfer stays valid, passed from PasswordResetLimits and LoginTransferLimits.</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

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

            /// <summary>The e-mail address (sign-in).</summary>
            public const string Email = "@Email";

            /// <summary>The signed-in user who changes a row (UserContextData.UserId), for the UpdatedBy audit column.</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>The signed-in user who adds a row (UserContextData.UserId), for the CreatedBy audit column.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>The identifier of the row a procedure reads, changes or deletes.</summary>
            public const string Id = "@Id";

            /// <summary>The role identifier (ParishAcutis.Role.Id; dbo.Role.Id for the Diocese portal rights): the role of a user, or the role whose access is checked.</summary>
            public const string RoleId = "@RoleId";

            /// <summary>A password as typed (a new user's, or a new administrator password), or the password of a sign-in; the procedure encrypts or compares it in SQL Server.</summary>
            public const string Password = "@Password";

            /// <summary>The country identifier (dbo.Country.Id): the country of an address, or the country whose states are listed.</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The name of a role, country, state or diocese.</summary>
            public const string Name = "@Name";

            /// <summary>The city of an address (a user or a diocese).</summary>
            public const string City = "@City";

            /// <summary>The state identifier (dbo.State.Id), or NULL for a country without states: the state of an address (a user or a diocese).</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip or postal code of an address (a user, a diocese or a parish).</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The account identifier: the signed-in user, or the account a sign-in reads.</summary>
            public const string UserId = "@UserId";

            /// <summary>The fax number (Diocese, Organization).</summary>
            public const string Fax = "@Fax";

            /// <summary>The code of a diocese or a parish.</summary>
            public const string Code = "@Code";

            /// <summary>The start date of a diocese or a parish.</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>The establishment date of a diocese or a parish.</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The Customers Type of a diocese or a parish: the value of a save, or the optional filter of the list (NULL for all).</summary>
            public const string CustomersType = "@CustomersType";

            /// <summary>The first address line of a diocese or a parish.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The second address line of a diocese or a parish.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The mobile number of a diocese or a parish.</summary>
            public const string Mobile = "@Mobile";

            /// <summary>The website address of a diocese or a parish.</summary>
            public const string Website = "@Website";

            /// <summary>The server-chosen file name of a new logo (a diocese or a parish).</summary>
            public const string LogoFileName = "@LogoFileName";

            /// <summary>1 to remove the current logo (update only; a diocese or a parish).</summary>
            public const string RemoveLogo = "@RemoveLogo";

            /// <summary>The e-mail address of the administrator account of a diocese or a parish (the sign-in of its portal).</summary>
            public const string AdminEmail = "@AdminEmail";

            /// <summary>The first name of the administrator of a diocese or a parish.</summary>
            public const string AdminFirstName = "@AdminFirstName";

            /// <summary>The last name of the administrator of a diocese or a parish.</summary>
            public const string AdminLastName = "@AdminLastName";

            /// <summary>The gender of the administrator of a diocese or a parish: 0 male, 1 female.</summary>
            public const string AdminGender = "@AdminGender";

            /// <summary>The diocese (dbo.Diocese.Id): the diocese of a new parish, the diocese filter of the parish list (NULL for all) and of the clergy lists, or the diocese whose portal rights are read or saved.</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The status: 1 active, 0 inactive (a user, a congregation, a province).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The landline number (a diocese, a congregation province).</summary>
            public const string Phone = "@Phone";

            /// <summary>The congregation type: 1 Men, 2 Women (the master, its options and the request review).</summary>
            public const string CongregationType = "@CongregationType";

            /// <summary>The congregation (dbo.Congregation.Id): the congregation of a province, or the congregation a request is linked to on approval.</summary>
            public const string CongregationId = "@CongregationId";

            /// <summary>The first name (Acutis users, the portal accounts of a congregation).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The last name (Acutis users, the portal accounts of a congregation).</summary>
            public const string LastName = "@LastName";

            /// <summary>The new password of a password change, a reset or a portal account reset, encrypted by the procedure (dbo.usp_Password_Encrypt).</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The abbreviation, or NULL: of a congregation (dbo.usp_Congregation_Manage, nvarchar(20)) or of a seminary (Seminary.usp_AcutisSeminary_Manage, nvarchar(30)).</summary>
            public const string Abbreviation = "@Abbreviation";

            /// <summary>A short reason: the one stored with a failed CFR sync queue row, or the reason of a seminary ownership transfer (Seminary.usp_AcutisSeminary_Manage, nvarchar(500)).</summary>
            public const string Reason = "@Reason";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures.
        /// </summary>
        public static class Authentication
        {
            /// <summary>The feature whose access is checked (ParishAcutis.ModuleFeature.Id).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The current password of a password change, checked by the procedure.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The client address of a successful sign-in, kept in the login history.</summary>
            public const string IpAddress = "@IpAddress";

            /// <summary>The browser (User-Agent) of a successful sign-in, kept in the login history.</summary>
            public const string Browser = "@Browser";

            /// <summary>The SHA-256 hash (lower-case hexadecimal) of a reset token; the token itself is never sent to the database.</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The most reset tokens one account can be sent within the request window.</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The length of the reset request window, in minutes.</summary>
            public const string WindowMinutes = "@WindowMinutes";
        }

        /// <summary>
        /// Parameters of the UserController procedures (ParishAcutis.usp_User_Manage) that no other controller uses.
        /// </summary>
        public static class User
        {
            /// <summary>The middle name.</summary>
            public const string MiddleName = "@MiddleName";

            /// <summary>The gender: 0 male, 1 female.</summary>
            public const string Gender = "@Gender";

            /// <summary>The home phone number.</summary>
            public const string HomePhone = "@HomePhone";

            /// <summary>The mobile phone number.</summary>
            public const string CellPhone = "@CellPhone";

            /// <summary>The work phone number.</summary>
            public const string OfficePhone = "@OfficePhone";

            /// <summary>The first address line.</summary>
            public const string Address1 = "@Address1";

            /// <summary>The second address line.</summary>
            public const string Address2 = "@Address2";

            /// <summary>The server-chosen file name of a new photo.</summary>
            public const string PhotoFileName = "@PhotoFileName";

            /// <summary>1 to remove the current photo (update only).</summary>
            public const string RemovePhoto = "@RemovePhoto";
        }

        /// <summary>
        /// Parameters of the SupportDataController procedures (ParishAcutis.usp_SupportData_Manage) that no other controller uses. The identifier,
        /// the country and the audit users are in Common.
        /// </summary>
        public static class SupportData
        {
            /// <summary>The node of the Data Acquisition tree: 1 Diocese Role, 2 Parish Role, 3 Country, 4 State.</summary>
            public const string SupportDataId = "@SupportDataId";

        }

        /// <summary>
        /// Parameters of the DioceseController procedures (ParishAcutis.usp_Diocese_Manage) that no other controller uses. The identifier, the name, the
        /// address (city, state, zip, country), the e-mail, the code, the dates, the mobile number, the website, the logo, the administrator account, the
        /// password and the audit users are in Common (the ParishController uses them too).
        /// </summary>
        public static class Diocese
        {
            /// <summary>The motto.</summary>
            public const string Motto = "@Motto";

            /// <summary>The closed filter of the list (NULL for all); a save derives the flag from the Customers Type.</summary>
            public const string IsClosed = "@IsClosed";

            /// <summary>The bishop's name.</summary>
            public const string BishopName = "@BishopName";
        }

        /// <summary>
        /// Parameters of the ParishController procedures (ParishAcutis.usp_Parish_Manage) that no other controller uses. The identifier, the name, the code,
        /// the dates, the address, the e-mail, the mobile number, the website, the logo, the administrator account, the password and the audit users
        /// are in Common.
        /// </summary>
        public static class Parish
        {
            /// <summary>The patron saint.</summary>
            public const string Patron = "@Patron";

            /// <summary>The landline number.</summary>
            public const string Landline = "@Landline";

            /// <summary>The name of the parish priest.</summary>
            public const string ParishPriest = "@ParishPriest";

            /// <summary>The member-registration switch of a save.</summary>
            public const string IsMemberRegistrationEnabled = "@IsMemberRegistrationEnabled";

            /// <summary>The parish priest of a new parish (dbo.UserDetails.Id), or NULL.</summary>
            public const string PastorId = "@PastorId";

            /// <summary>The pastors of a new parish who are not the parish priest (dbo.ParishClergy RoleId 6) as a JSON array of account identifiers (script 616).</summary>
            public const string PastorIds = "@PastorIds";

            /// <summary>The associate pastors of a new parish as a JSON array of account identifiers.</summary>
            public const string AssociatePastorIds = "@AssociatePastorIds";

            /// <summary>The assistant pastors of a new parish as a JSON array of account identifiers.</summary>
            public const string AssistantPastorIds = "@AssistantPastorIds";
        }

        /// <summary>
        /// Parameters of the UserRightController procedures (ParishAcutis.usp_UserRight_Manage) that no other controller uses. The role, the audit users
        /// and the search and paging parameters are in Common.
        /// </summary>
        public static class UserRight
        {
            /// <summary>The portal: 1 Acutis, 2 Diocese, 3 Parish (UserRightPortal).</summary>
            public const string PortalId = "@PortalId";

            /// <summary>Apply to all: true for the Diocese and Parish portals (the page is a common place: the rights of a system role are set once and apply to every diocese or parish), false for the Acutis portal (bit; procedure version 5, script 612).</summary>
            public const string ApplyToAll = "@ApplyToAll";

            /// <summary>The rights to save: a table-valued parameter of the table type ParishAcutis.UserRightType (FeatureId, AccessRight).</summary>
            public const string Rights = "@Rights";
        }

        /// <summary>
        /// Parameters of the LiturgyReadingController procedures (ParishAcutis.usp_LiturgyReading_Manage) that no other controller uses. The identifier, the audit users and the
        /// paging, search and sort parameters are in Common.
        /// </summary>
        public static class LiturgyReading
        {
            /// <summary>The day of a reading (a typed date).</summary>
            public const string LiturgyDate = "@LiturgyDate";

            /// <summary>The title of a reading.</summary>
            public const string LiturgyTitle = "@LiturgyTitle";

            /// <summary>The first reading (nvarchar(max)).</summary>
            public const string FirstReading = "@FirstReading";

            /// <summary>The psalms (nvarchar(max)), or NULL.</summary>
            public const string Psalms = "@Psalms";

            /// <summary>The second reading (nvarchar(max)), or NULL.</summary>
            public const string SecondReading = "@SecondReading";

            /// <summary>The alleluia (nvarchar(max)).</summary>
            public const string Alleluia = "@Alleluia";

            /// <summary>The gospel (nvarchar(max)).</summary>
            public const string Gospel = "@Gospel";

            /// <summary>The day of special (nvarchar(max)), or NULL.</summary>
            public const string DayOfSpecial = "@DayOfSpecial";

            /// <summary>The notes (nvarchar(max)), or NULL.</summary>
            public const string Notes = "@Notes";

            /// <summary>The first date of the calendar window, or of the optional date range of the list (inclusive, a typed date).</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last date of the calendar window, or of the optional date range of the list (inclusive, a typed date).</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of the liturgy reading import procedure that no other controller uses (@ActionId and @CreatedBy are in <see cref="Common"/>).
        /// </summary>
        public static class LiturgyReadingImport
        {
            /// <summary>The rows of the import file (a ParishAcutis.LiturgyReadingImportType table-valued parameter).</summary>
            public const string Rows = "@Rows";
        }

        /// <summary>
        /// Parameters of the CongregationController procedure (dbo.usp_Congregation_Manage) that no other controller uses.
        /// </summary>
        public static class Congregation
        {
            /// <summary>The canonical right: 1 Pontifical, 2 Diocesan.</summary>
            public const string CanonicalRight = "@CanonicalRight";

            /// <summary>The form: 1 Religious Institute, 2 Society Of Apostolic Life.</summary>
            public const string InstituteForm = "@InstituteForm";

            /// <summary>Whether a men's congregation is clerical, or NULL.</summary>
            public const string IsClerical = "@IsClerical";

            /// <summary>The home diocese of a congregation of diocesan right, or NULL.</summary>
            public const string HomeDioceseId = "@HomeDioceseId";

            /// <summary>The founder (nvarchar(150)), or NULL.</summary>
            public const string Founder = "@Founder";

            /// <summary>The place of foundation (nvarchar(150)), or NULL.</summary>
            public const string FoundedPlace = "@FoundedPlace";

            /// <summary>The founding year (smallint), or NULL.</summary>
            public const string FoundedYear = "@FoundedYear";

            /// <summary>The charism (nvarchar(1000)), or NULL.</summary>
            public const string Charism = "@Charism";

            /// <summary>The feast day (nvarchar(100)), or NULL.</summary>
            public const string FeastDay = "@FeastDay";

            /// <summary>The address of the generalate (nvarchar(255)), or NULL.</summary>
            public const string GeneralateAddress = "@GeneralateAddress";

            /// <summary>The city of the generalate (nvarchar(100)), or NULL.</summary>
            public const string GeneralateCity = "@GeneralateCity";

            /// <summary>The country of the generalate, or NULL.</summary>
            public const string GeneralateCountryId = "@GeneralateCountryId";
        }

        /// <summary>
        /// Parameters of the CongregationProvinceController procedure (dbo.usp_CongregationProvince_Manage) that no other controller uses.
        /// </summary>
        public static class CongregationProvince
        {
            /// <summary>The provincial superior (nvarchar(150)), or NULL.</summary>
            public const string ProvincialSuperior = "@ProvincialSuperior";
        }

        /// <summary>
        /// Parameters of the CongregationRequestController procedure (dbo.usp_CongregationRequest_Manage) that no other controller uses.
        /// </summary>
        public static class CongregationRequest
        {
            /// <summary>The status filter of the request list: 1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn, or NULL.</summary>
            public const string Status = "@Status";

            /// <summary>The reason of a rejection (nvarchar(500)).</summary>
            public const string ReviewNote = "@ReviewNote";
        }

        /// <summary>
        /// Parameters of the CongregationUserController procedure (dbo.usp_CongregationUser_Manage, script 353) that no other controller uses. The congregation, names, e-mail,
        /// password, status and audit parameters are in <see cref="Common"/>; the portal scope parameters (@ScopeProvinceId, @ManagedRole) are left out: Acutis manages every account.
        /// </summary>
        public static class CongregationUser
        {
            /// <summary>The province of a Provincial (required when the congregation has active provinces).</summary>
            public const string ProvinceId = "@ProvinceId";

            /// <summary>The role of a new account (1 Provincial for the Acutis onboarding).</summary>
            public const string PortalRole = "@PortalRole";

            /// <summary>The role filter of the list (1 Provincial, 2 Local Superior), or NULL.</summary>
            public const string Role = "@Role";
        }

        /// <summary>
        /// Parameters of the CFR sync procedure that no other controller uses (@ActionId and the paging, search and sort parameters are in <see cref="Common"/>).
        /// </summary>
        public static class CfrSync
        {
            /// <summary>The kind of page: 1 Diocese (stages 1 and 4), 2 Parish (stages 2, 3 and 5) (CfrSyncKind).</summary>
            public const string Kind = "@Kind";

            /// <summary>The entity id of the last row of the previous batch (the third part of the cursor), or NULL.</summary>
            public const string AfterEntityId = "@AfterEntityId";

            /// <summary>What a batch pushes: 1 All, 2 One, 3 FailedOnly, 4 Row (CfrSyncScope).</summary>
            public const string Scope = "@Scope";

            /// <summary>The entity type: 1 Diocese, 2 Parish, 3 Mission, 4 DioceseUser, 5 ParishUser (CfrSyncEntityType); a list filter, the entity of a row scope, and the type of an audit row.</summary>
            public const string EntityTypeId = "@EntityTypeId";

            /// <summary>The Catholic Connect id of the entity: the diocese or parish of a scope, the entity of a row scope, a history or an audit row.</summary>
            public const string EntityId = "@EntityId";

            /// <summary>1 to read the administrators too, 0 for dioceses and parishes only.</summary>
            public const string IncludeUsers = "@IncludeUsers";

            /// <summary>1 to read only the users (the organisations are left out), 0 for the normal run.</summary>
            public const string UsersOnly = "@UsersOnly";

            /// <summary>1 to read only the rows whose latest real push did not succeed (script 930, "Sync Again"), 0 for every row of the scope.</summary>
            public const string PendingOnly = "@PendingOnly";

            /// <summary>1 to list only the organizations (the Enable page), 0 for the normal list.</summary>
            public const string OrganizationsOnly = "@OrganizationsOnly";

            /// <summary>The diocese, or the parish with its missions, whose rows the list shows.</summary>
            public const string OrganizationId = "@OrganizationId";

            /// <summary>The most source rows to read.</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The stage of the last row of the previous batch (the cursor), or NULL.</summary>
            public const string AfterStage = "@AfterStage";

            /// <summary>The organisation id of the last row of the previous batch (the cursor), or NULL.</summary>
            public const string AfterOrgId = "@AfterOrgId";

            /// <summary>The status filter of the list: 1 Synced, 2 Failed, 3 Skipped, 4 Not Synced (CfrSyncStatus), or NULL.</summary>
            public const string StatusId = "@StatusId";

            /// <summary>The run an audit row belongs to.</summary>
            public const string RunId = "@RunId";

            /// <summary>The diocese an audit row's entity belongs to.</summary>
            public const string ParentDioceseId = "@ParentDioceseId";

            /// <summary>The identifier of an audit row: the id as text, or diocese:{id} / parish:{id} for an administrator.</summary>
            public const string Identifier = "@Identifier";

            /// <summary>The name shown for an audit row.</summary>
            public const string DisplayName = "@DisplayName";

            /// <summary>1 when CFR accepted the push.</summary>
            public const string Success = "@Success";

            /// <summary>The outcome of an audit row: Created, Updated, NoChange or Skipped.</summary>
            public const string Outcome = "@Outcome";

            /// <summary>The CFR error code of an audit row.</summary>
            public const string ErrorCode = "@ErrorCode";

            /// <summary>The reason of a failed or skipped audit row.</summary>
            public const string ErrorMessage = "@ErrorMessage";

            /// <summary>1 when the audit row records a dry run.</summary>
            public const string DryRun = "@DryRun";

            /// <summary>The Acutis user who triggered the run (UserContextData.UserId).</summary>
            public const string TriggeredBy = "@TriggeredBy";
        }

        /// <summary>
        /// Parameters of the CFR user worker procedure (script 606) that no other class uses (@ActionId is in <see cref="Common"/>).
        /// </summary>
        public static class CfrSyncUser
        {
            /// <summary>1 for the diocese users, 2 for the parish users.</summary>
            public const string Kind = "@Kind";

            /// <summary>The most users to list.</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The failed pushes after which a user waits for a change of its e-mail.</summary>
            public const string MaxAttempts = "@MaxAttempts";

            /// <summary>The type of the user entry: 4 DioceseUser, 5 ParishUser.</summary>
            public const string EntityTypeId = "@EntityTypeId";

            /// <summary>The account id (dbo.UserDetails.Id).</summary>
            public const string EntityId = "@EntityId";

            /// <summary>1 when CFR accepted every row of the user.</summary>
            public const string Success = "@Success";

            /// <summary>The failed pushes before this one.</summary>
            public const string Attempts = "@Attempts";

            /// <summary>The minutes until a failed user is tried again.</summary>
            public const string DelayMinutes = "@DelayMinutes";
        }

        /// <summary>
        /// Parameters of the CFR sync queue procedure (script 601) that no other controller uses (@ActionId and the paging, search and sort parameters are in <see cref="Common"/>).
        /// It is named CfrSyncBacklog for CfrSyncQueueController because rule CA1711 refuses a type name that ends in Queue.
        /// </summary>
        public static class CfrSyncBacklog
        {
            /// <summary>The parish to queue (a mission is resolved to its main parish by the procedure).</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The queue row.</summary>
            public const string Id = "@Id";

            /// <summary>The version of the queue row a worker saw.</summary>
            public const string Version = "@Version";

            /// <summary>The Acutis user who asked on the page, or NULL for an automatic request.</summary>
            public const string RequestedBy = "@RequestedBy";

            /// <summary>The most rows one claim takes.</summary>
            public const string MaxRows = "@MaxRows";

            /// <summary>The seconds a claim holds its rows.</summary>
            public const string LockSeconds = "@LockSeconds";

            /// <summary>The minutes until a failed row is tried again.</summary>
            public const string DelayMinutes = "@DelayMinutes";

            /// <summary>1 when a failed row is given up.</summary>
            public const string GiveUp = "@GiveUp";

            /// <summary>The status filter of the list: 0 waiting, 1 given up, or NULL.</summary>
            public const string StatusId = "@StatusId";
        }

        /// <summary>
        /// Parameters of the legacy sync procedures (dbo.usp_LegacySync_* of script 156 and dbo.usp_LegacySyncQueue_* of script 157, owner decisions O16 to O18) that no controller of this service uses; the diocese
        /// is Common.DioceseId.
        /// </summary>
        public static class LegacySync
        {
            /// <summary>The legacy diocese id (optionccom dbo.Diocese.DioceseID).</summary>
            public const string LegacyDioceseId = "@LegacyDioceseId";

            /// <summary>The legacy login (optionccom Access.SiteLogins.SiteLoginID) of the diocese administrator.</summary>
            public const string LegacySiteLoginId = "@LegacySiteLoginId";

            /// <summary>The legacy user row (optionccom Diocese.Users.ID) of that login; 0 when not known.</summary>
            public const string LegacyUserId = "@LegacyUserId";

            /// <summary>What a queue row asks for (LegacySyncKind, tinyint; script 157, owner decision O18).</summary>
            public const string Kind = "@Kind";

            /// <summary>The diocese or parish a queue row is about.</summary>
            public const string EntityId = "@EntityId";
        }

        /// <summary>
        /// Parameters of the SeminaryController procedure (Seminary.usp_AcutisSeminary_Manage, script 636) that no other controller uses (@ActionId, @UserId, @Id, the
        /// paging parameters and the shared address, contact, Administrator, abbreviation and reason parameters are in <see cref="Common"/>).
        /// </summary>
        public static class Seminary
        {
            /// <summary>The owner type: 1 Diocese, 2 Congregation (tinyint; also the list filter).</summary>
            public const string OwnerType = "@OwnerType";

            /// <summary>The owning diocese when the owner type is 1, or NULL.</summary>
            public const string OwnerDioceseId = "@OwnerDioceseId";

            /// <summary>The owning congregation when the owner type is 2, or NULL.</summary>
            public const string OwnerCongregationId = "@OwnerCongregationId";

            /// <summary>The province of the owning congregation, or NULL.</summary>
            public const string OwnerProvinceId = "@OwnerProvinceId";

            /// <summary>The seminary type: 1 Minor, 2 Major, 3 Religious (tinyint).</summary>
            public const string SeminaryType = "@SeminaryType";

            /// <summary>The stages offered, as a comma list ("1,2,3,4"; nvarchar(50)).</summary>
            public const string StageIds = "@StageIds";

            /// <summary>The diocese where the seminary stands.</summary>
            public const string LocatedInDioceseId = "@LocatedInDioceseId";

            /// <summary>The county, or NULL.</summary>
            public const string County = "@County";

            /// <summary>The mobile number of the first Administrator, or NULL.</summary>
            public const string AdminMobile = "@AdminMobile";

            /// <summary>The first password of the Administrator, encrypted by the procedure (nvarchar(40)).</summary>
            public const string AdminPassword = "@AdminPassword";

            /// <summary>The date an ownership transfer takes effect (date).</summary>
            public const string EffectiveDate = "@EffectiveDate";
        }

        /// <summary>
        /// Parameters of the ParishAcutisController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class ParishAcutis
        {
        }

        /// <summary>
        /// Parameters of the organisation procedure (optionccom_ed) that no other controller uses (@ActionId and the paging, search and sort parameters are in <see cref="Common"/>).
        /// </summary>
        public static class Organization
        {
            /// <summary>The organisation (dbo.Organizations.OrganizationId of optionccom_ed).</summary>
            public const string OrganizationId = "@OrganizationId";

            /// <summary>The stored file name of the organisation logo (dbo.Organizations.Logo, QueryText.OrganizationLogoSet).</summary>
            public const string FileName = "@FileName";

            /// <summary>The organisation name.</summary>
            public const string OrganizationName = "@OrganizationName";

            /// <summary>The street address.</summary>
            public const string Address = "@Address";

            /// <summary>The state abbreviation (dbo.States_Full.StateAbbr).</summary>
            public const string State = "@State";

            /// <summary>The country name (dbo.Countries.Country).</summary>
            public const string Country = "@Country";

            /// <summary>The phone number, 10 digits.</summary>
            public const string PhoneNumber = "@PhoneNumber";

            /// <summary>The Donor access flag (dbo.Organizations.IsDMSAccess).</summary>
            public const string IsDmsAccess = "@IsDMSAccess";

            /// <summary>The Event access flag (dbo.Organizations.IsEMSAccess).</summary>
            public const string IsEventAccess = "@IsEMSAccess";

            /// <summary>The first day of the Donor licence.</summary>
            public const string DmsStartDate = "@DMSStartDate";

            /// <summary>The last day of the Donor licence.</summary>
            public const string DmsEndDate = "@DMSEndDate";
        }

        /// <summary>
        /// Parameters of the organisation procedure that only OrganizationAccessRightController uses (@ActionId and the paging parameters are in <see cref="Common"/>).
        /// </summary>
        public static class OrganizationAccessRight
        {
            /// <summary>The access rights to save: a table-valued parameter of the table type ParishAcutis.OrganizationAccessRightList (OrganizationId, IsDMSAccess, IsEMSAccess).</summary>
            public const string AccessList = "@AccessList";
        }

        /// <summary>
        /// Parameters of dbo.usp_OrganizationPayment_Manage (optionccom_ed) that only OrganizationPaymentController uses (@ActionId is in <see cref="Common"/>, @OrganizationId in
        /// <see cref="Organization"/>).
        /// </summary>
        public static class OrganizationPayment
        {
            /// <summary>The MattMoney organisation id (dbo.OrganizationPayment.ProviderOrganizationId).</summary>
            public const string ProviderOrganizationId = "@ProviderOrganizationId";

            /// <summary>The Organization Key MattMoney issued (nvarchar(200), stored only encrypted; NULL keeps the stored one).</summary>
            public const string OrgKey = "@OrgKey";

            /// <summary>The Application Key of the organisation's product at MattMoney (nvarchar(200), stored only encrypted; NULL keeps the stored one).</summary>
            public const string AppKey = "@AppKey";

            /// <summary>The passphrase the keys are encrypted with (MattMoney:OrgKeyEncryptionKey, nvarchar(128)).</summary>
            public const string EncryptionKey = "@EncryptionKey";

            /// <summary>The Acutis user who saves (UserContextData.UserId).</summary>
            public const string UserId = "@UserId";

            /// <summary>Whether the organisation takes credit cards.</summary>
            public const string IsCardEnabled = "@IsCardEnabled";

            /// <summary>Whether the organisation takes eCheck (ACH).</summary>
            public const string IsAchEnabled = "@IsAchEnabled";
        }

        /// <summary>
        /// Parameters of the InstitutionController procedure (ParishAcutis.usp_Institution_Get, script 835) that no other controller uses (@ActionId, @Id, @DioceseId, @IsActive and the
        /// paging, search and sort parameters are in <see cref="Common"/>).
        /// </summary>
        public static class Institution
        {
            /// <summary>The owner kind filter (tinyint): 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic, or NULL.</summary>
            public const string SponsorKind = "@SponsorKind";

            /// <summary>The institution type filter (dbo.InstitutionType.Id), or NULL.</summary>
            public const string InstitutionTypeId = "@InstitutionTypeId";

            /// <summary>The number of dioceses the summary lists (int, 1 to 50).</summary>
            public const string TopCount = "@TopCount";
        }
    }
}
