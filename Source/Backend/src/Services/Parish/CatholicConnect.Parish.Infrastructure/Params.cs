namespace CatholicConnect.Parish.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Parish microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Parish for ParishController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Parish.Id. Add a class when a controller is added.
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
    /// parameters.Add(Params.Parish.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Parish microservice: the action selector and the server-side list parameters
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

            /// <summary>The signed-in user's parish (UserContextData.ParishId); every query of this service is limited to it.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The signed-in user who changes a row (UserContextData.UserId), for the UpdatedBy audit column.</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>An e-mail address (the sign-in look-up, the contact e-mail of a parish, family or member).</summary>
            public const string Email = "@Email";

            /// <summary>The signed-in user who creates a row (UserContextData.UserId), for the CreatedBy audit column.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>A role (dbo.Role.Id): the role whose rights are read or saved, or the role of the caller.</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The identifier of the row a procedure reads, updates or deletes.</summary>
            public const string Id = "@Id";

            /// <summary>The code of a mission parish, family or member (typed when the codes are not generated).</summary>
            public const string Code = "@Code";

            /// <summary>The name of a row (a support list entry, a category, a parish, a family).</summary>
            public const string Name = "@Name";

            /// <summary>The patron of a parish or mission parish.</summary>
            public const string Patron = "@Patron";

            /// <summary>The start date of a parish or mission parish.</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>The establishment date of a parish or mission parish.</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>The first address line of a parish, mission parish or family.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The second address line of a parish, mission parish or family.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The city of a parish, mission parish or family.</summary>
            public const string City = "@City";

            /// <summary>The state (dbo.State.Id) of a parish, mission parish or family.</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip code of a parish, mission parish or family.</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The country (dbo.Country.Id) of a parish, mission parish or family.</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The mobile number of a parish, mission parish, profile or member.</summary>
            public const string Mobile = "@Mobile";

            /// <summary>The landline of a parish or mission parish.</summary>
            public const string Landline = "@Landline";

            /// <summary>The website of a parish or mission parish.</summary>
            public const string Website = "@Website";

            /// <summary>The history of a parish or mission parish.</summary>
            public const string History = "@History";

            /// <summary>The notes of a parish, mission parish or member note.</summary>
            public const string Notes = "@Notes";

            /// <summary>A family (Parish.Family.Id): the family of a member or of a transfer.</summary>
            public const string FamilyId = "@FamilyId";

            /// <summary>1 when the row (a family, a member) is active.</summary>
            public const string IsActive = "@IsActive";

            /// <summary>A study level (Parish.StudyLevel.Id): the level of a program or a member, or the Program list filter.</summary>
            public const string StudyLevelId = "@StudyLevelId";

            /// <summary>The name the service stored a photo under (a profile or member photo), or NULL to keep the current one.</summary>
            public const string PhotoFileName = "@PhotoFileName";

            /// <summary>The first line of the mailing address of a profile or family.</summary>
            public const string MailingAddressLine1 = "@MailingAddressLine1";

            /// <summary>The second line of the mailing address of a profile or family.</summary>
            public const string MailingAddressLine2 = "@MailingAddressLine2";

            /// <summary>The city of the mailing address of a profile or family.</summary>
            public const string MailingCity = "@MailingCity";

            /// <summary>The state of the mailing address of a profile or family (dbo.State.Id).</summary>
            public const string MailingStateId = "@MailingStateId";

            /// <summary>The zip code of the mailing address of a profile or family.</summary>
            public const string MailingZipCode = "@MailingZipCode";

            /// <summary>The country of the mailing address of a profile or family (dbo.Country.Id).</summary>
            public const string MailingCountryId = "@MailingCountryId";

            /// <summary>A member of the parish (Parish.Member.Id): the member of a note, of a register entry or of the register member look-up.</summary>
            public const string MemberId = "@MemberId";
        }

        /// <summary>
        /// Parameters of the ParishProfileController procedure (Parish.usp_ParishProfile_Manage) that no other controller uses. The place parameters are in Common.
        /// </summary>
        public static class ParishProfile
        {
            /// <summary>The vicariate of the parish (dbo.Vicariate.Id), or NULL.</summary>
            public const string VicariateId = "@VicariateId";

            /// <summary>The pastor of the parish (dbo.UserDetails.Id), or NULL.</summary>
            public const string PastorId = "@PastorId";

            /// <summary>The associate pastors as a JSON array of user ids.</summary>
            public const string AssociatePastorIds = "@AssociatePastorIds";

            /// <summary>The assistant pastors as a JSON array of user ids.</summary>
            public const string AssistantPastorIds = "@AssistantPastorIds";

            /// <summary>The landmark of the parish.</summary>
            public const string Landmark = "@Landmark";

            /// <summary>The name the service stored a new logo under, or NULL to keep the current one.</summary>
            public const string LogoFileName = "@LogoFileName";

            /// <summary>1 to remove the current logo.</summary>
            public const string RemoveLogo = "@RemoveLogo";
        }

        /// <summary>
        /// Parameters of the SupportDataController procedures (Parish.usp_SupportData_Manage) that no other controller uses. The parish, the identifier, the name, the study
        /// level, the audit users and the paging, search and sort parameters are in Common.
        /// </summary>
        public static class SupportData
        {
            /// <summary>The node of the Data Acquisition tree: 1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation, 6 Blogs and Forums Category, 7 Blogs and Forums Tag (SupportDataNode).</summary>
            public const string SupportDataId = "@SupportDataId";
        }

        /// <summary>
        /// Parameters of the ParishSettingController procedures (Parish.usp_ParishSetting_Manage) that no other controller uses. The parish and the audit users are in Common.
        /// </summary>
        public static class ParishSetting
        {
            /// <summary>1 when the family, member, staff and register codes are generated from the prefixes, 0 when typed by hand.</summary>
            public const string IsAutomaticCode = "@IsAutomaticCode";

            /// <summary>The Family Id prefix (nvarchar(15)).</summary>
            public const string FamilyCodePrefix = "@FamilyCodePrefix";

            /// <summary>The Member Id prefix (nvarchar(15)).</summary>
            public const string MemberCodePrefix = "@MemberCodePrefix";

            /// <summary>The Staff Id prefix (nvarchar(15)).</summary>
            public const string StaffCodePrefix = "@StaffCodePrefix";

            /// <summary>The Baptism register prefix (nvarchar(5)).</summary>
            public const string BaptismCodePrefix = "@BaptismCodePrefix";

            /// <summary>The Eucharist register prefix (nvarchar(5)).</summary>
            public const string EucharistCodePrefix = "@EucharistCodePrefix";

            /// <summary>The Confirmation register prefix (nvarchar(5)).</summary>
            public const string ConfirmationCodePrefix = "@ConfirmationCodePrefix";

            /// <summary>The Matrimony register prefix (nvarchar(5)).</summary>
            public const string MatrimonyCodePrefix = "@MatrimonyCodePrefix";

            /// <summary>The Anointing of the Sick register prefix (nvarchar(5)).</summary>
            public const string AnointingCodePrefix = "@AnointingCodePrefix";

            /// <summary>The Bereavement register prefix (nvarchar(5)).</summary>
            public const string BereavementCodePrefix = "@BereavementCodePrefix";

            /// <summary>1 when the public member registration link of the parish is enabled (dbo.Parish.IsMemberRegistrationEnabled).</summary>
            public const string IsMemberRegistrationEnabled = "@IsMemberRegistrationEnabled";

            /// <summary>The banner (Parish.BannerImage.Id) read or deleted.</summary>
            public const string BannerId = "@BannerId";

            /// <summary>The file name a banner was uploaded under (nvarchar(255)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The name the service stored a banner under (nvarchar(100)).</summary>
            public const string StoredFileName = "@StoredFileName";
        }

        /// <summary>
        /// Parameters of the ProfileController procedure (Parish.usp_Profile_Manage) that no other controller uses. The user (Authentication.UserId), the mobile number,
        /// the mailing address columns, the photo file name and the audit user are shared.
        /// </summary>
        public static class Profile
        {
            /// <summary>1 when the physical address is the mailing address.</summary>
            public const string IsPhysicalSameAsMailing = "@IsPhysicalSameAsMailing";

            /// <summary>The first line of the physical address.</summary>
            public const string PhysicalAddressLine1 = "@PhysicalAddressLine1";

            /// <summary>The second line of the physical address.</summary>
            public const string PhysicalAddressLine2 = "@PhysicalAddressLine2";

            /// <summary>The city of the physical address.</summary>
            public const string PhysicalCity = "@PhysicalCity";

            /// <summary>The state of the physical address (dbo.State.Id).</summary>
            public const string PhysicalStateId = "@PhysicalStateId";

            /// <summary>The country of the physical address (dbo.Country.Id).</summary>
            public const string PhysicalCountryId = "@PhysicalCountryId";

            /// <summary>The zip code of the physical address.</summary>
            public const string PhysicalZipCode = "@PhysicalZipCode";
        }

        /// <summary>
        /// Parameters of the UserRightController procedures (Parish.usp_UserRight_Manage) that no other controller uses. The parish, the role and the audit users are in Common.
        /// </summary>
        public static class UserRight
        {
            /// <summary>The rights to save: a table-valued parameter of the table type Parish.UserRightType (FeatureId, AccessRight).</summary>
            public const string Rights = "@Rights";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures; UserId is also the key of the profile procedure and the caller of the family and member
        /// procedures, and Password is also the sign-in password a member save encrypts.
        /// </summary>
        public static class Authentication
        {
            /// <summary>The account identifier: the signed-in user (the profile key, the caller of the family and member procedures).</summary>
            public const string UserId = "@UserId";

            /// <summary>The feature whose access is checked (Parish.ModuleFeature.Id).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>A password as typed (the sign-in check, or the sign-in password of a member); the procedure encrypts or compares it and never returns it.</summary>
            public const string Password = "@Password";

            /// <summary>The current password of a password change, checked by the procedure.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change, encrypted by the procedure (dbo.usp_Password_Encrypt).</summary>
            public const string NewPassword = "@NewPassword";
        }

        /// <summary>
        /// Parameters of the FamilyController procedures (Parish.usp_Family_Manage, Parish.usp_Family_BulkUpdate) that no other controller uses. The parish, the caller,
        /// the identifier, the code, the name, the e-mail, the address and mailing columns, the status and the audit users are shared.
        /// </summary>
        public static class Family
        {
            /// <summary>The home phone of the family (nvarchar(20)).</summary>
            public const string HomePhone = "@HomePhone";

            /// <summary>The mission parish of the family (dbo.Parish.Id of the parish), or NULL.</summary>
            public const string MissionParishId = "@MissionParishId";

            /// <summary>The base community of the family (Parish.BaseCommunity.Id of the parish), or NULL.</summary>
            public const string BaseCommunityId = "@BaseCommunityId";

            /// <summary>The head of the family (Parish.Member.Id), or NULL to keep the current one.</summary>
            public const string HeadMemberId = "@HeadMemberId";

            /// <summary>1 when the mailing address is the physical address (the mailing columns are then NULL).</summary>
            public const string IsMailingSameAsPhysical = "@IsMailingSameAsPhysical";

            /// <summary>The members of a new family: a table-valued parameter of the table type Parish.FamilyMemberType.</summary>
            public const string Members = "@Members";

            /// <summary>The families of a bulk update: a table-valued parameter of the table type Parish.IdType.</summary>
            public const string Ids = "@Ids";

            /// <summary>1 when a bulk update copies the physical address over the mailing address.</summary>
            public const string CopyPhysicalToMailing = "@CopyPhysicalToMailing";
        }

        /// <summary>
        /// Parameters of the FamilyTransferController procedure (Parish.usp_FamilyTransfer_Manage) that no other controller uses. The parish, the family and the audit
        /// user are shared.
        /// </summary>
        public static class FamilyTransfer
        {
            /// <summary>The target parish of a transfer (a main parish of the diocese).</summary>
            public const string ToParishId = "@ToParishId";

            /// <summary>The target mission parish (one of the target parish), or NULL.</summary>
            public const string ToMissionParishId = "@ToMissionParishId";

            /// <summary>The pastor's feedback of a transfer.</summary>
            public const string PastorFeedback = "@PastorFeedback";
        }

        /// <summary>
        /// Parameters of the MemberController procedure (Parish.usp_Member_Manage) that no other controller uses. The parish, the caller, the identifier, the family,
        /// the code, the contact e-mail, the mobile number, the study level, the status, the photo file name, the password and the audit users are shared.
        /// </summary>
        public static class Member
        {
            /// <summary>The name prefix (dbo.Prefix.Id), or NULL.</summary>
            public const string PrefixId = "@PrefixId";

            /// <summary>The first name (nvarchar(100)).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The middle name (nvarchar(100)), or NULL.</summary>
            public const string MiddleName = "@MiddleName";

            /// <summary>The last name (nvarchar(100)).</summary>
            public const string LastName = "@LastName";

            /// <summary>The date of birth.</summary>
            public const string DateOfBirth = "@DateOfBirth";

            /// <summary>The gender: 0 male, 1 female.</summary>
            public const string Gender = "@Gender";

            /// <summary>1 when the member is Hispanic, or NULL when not stated.</summary>
            public const string IsHispanic = "@IsHispanic";

            /// <summary>The ethnicity (dbo.Ethnicity.Id).</summary>
            public const string EthnicityId = "@EthnicityId";

            /// <summary>The relationship to the head of the family (Parish.RelationshipType.Id).</summary>
            public const string RelationshipTypeId = "@RelationshipTypeId";

            /// <summary>The blood group (dbo.BloodGroup.Id).</summary>
            public const string BloodGroupId = "@BloodGroupId";

            /// <summary>The marital status: 1 Single, 2 Married, or NULL.</summary>
            public const string MaritalStatus = "@MaritalStatus";

            /// <summary>The program (Parish.Program.Id of the parish), or NULL.</summary>
            public const string ProgramId = "@ProgramId";

            /// <summary>The occupation (Parish.Occupation.Id of the parish), or NULL.</summary>
            public const string OccupationId = "@OccupationId";

            /// <summary>The annual income (decimal(18,2)), or NULL.</summary>
            public const string AnnualIncome = "@AnnualIncome";

            /// <summary>1 when the member may sign in to the portal.</summary>
            public const string HasPortalAccess = "@HasPortalAccess";

            /// <summary>The sign-in e-mail of the member's account, or NULL without access.</summary>
            public const string LoginEmail = "@LoginEmail";

            /// <summary>1 to remove the current photo.</summary>
            public const string RemovePhoto = "@RemovePhoto";

            /// <summary>The date of baptism.</summary>
            public const string BaptismDate = "@BaptismDate";

            /// <summary>The godfather of the baptism (nvarchar(50)).</summary>
            public const string BaptismGodfather = "@BaptismGodfather";

            /// <summary>The godmother of the baptism (nvarchar(50)).</summary>
            public const string BaptismGodmother = "@BaptismGodmother";

            /// <summary>The parish of the baptism (nvarchar(150)).</summary>
            public const string BaptismParish = "@BaptismParish";

            /// <summary>The pastor of the baptism (nvarchar(50)).</summary>
            public const string BaptismPastor = "@BaptismPastor";

            /// <summary>The place of the baptism (nvarchar(150)).</summary>
            public const string BaptismPlace = "@BaptismPlace";

            /// <summary>The date of the first eucharist.</summary>
            public const string EucharistDate = "@EucharistDate";

            /// <summary>The parish of the eucharist (nvarchar(150)).</summary>
            public const string EucharistParish = "@EucharistParish";

            /// <summary>The pastor of the eucharist (nvarchar(50)).</summary>
            public const string EucharistPastor = "@EucharistPastor";

            /// <summary>The place of the eucharist (nvarchar(150)).</summary>
            public const string EucharistPlace = "@EucharistPlace";

            /// <summary>The date of confirmation.</summary>
            public const string ConfirmationDate = "@ConfirmationDate";

            /// <summary>The parish of the confirmation (nvarchar(150)).</summary>
            public const string ConfirmationParish = "@ConfirmationParish";

            /// <summary>The pastor of the confirmation (nvarchar(50)).</summary>
            public const string ConfirmationPastor = "@ConfirmationPastor";

            /// <summary>The place of the confirmation (nvarchar(150)).</summary>
            public const string ConfirmationPlace = "@ConfirmationPlace";

            /// <summary>The sponsor of the confirmation (nvarchar(150)).</summary>
            public const string ConfirmationSponsor = "@ConfirmationSponsor";

            /// <summary>The date of marriage.</summary>
            public const string MatrimonyDate = "@MatrimonyDate";

            /// <summary>The husband's name (nvarchar(150)).</summary>
            public const string MatrimonyHusband = "@MatrimonyHusband";

            /// <summary>The wife's name (nvarchar(150)).</summary>
            public const string MatrimonyWife = "@MatrimonyWife";

            /// <summary>The parish of the marriage (nvarchar(150)).</summary>
            public const string MatrimonyParish = "@MatrimonyParish";

            /// <summary>The pastor of the marriage (nvarchar(50)).</summary>
            public const string MatrimonyPastor = "@MatrimonyPastor";

            /// <summary>The place of the marriage (nvarchar(150)).</summary>
            public const string MatrimonyPlace = "@MatrimonyPlace";

            /// <summary>The first witness of the marriage (nvarchar(30)).</summary>
            public const string MatrimonyWitness1 = "@MatrimonyWitness1";

            /// <summary>The second witness of the marriage (nvarchar(30)).</summary>
            public const string MatrimonyWitness2 = "@MatrimonyWitness2";

            /// <summary>The date of the anointing of the sick or last rites.</summary>
            public const string AnointingDate = "@AnointingDate";

            /// <summary>The place of the anointing (nvarchar(100)).</summary>
            public const string AnointingPlace = "@AnointingPlace";

            /// <summary>The parish of the anointing (nvarchar(100)).</summary>
            public const string AnointingParish = "@AnointingParish";

            /// <summary>The pastor of the anointing (nvarchar(50)).</summary>
            public const string AnointingPastor = "@AnointingPastor";

            /// <summary>The place of burial (nvarchar(150)).</summary>
            public const string BurialPlace = "@BurialPlace";

            /// <summary>The rites the member was buried with (nvarchar(150)).</summary>
            public const string BurialRites = "@BurialRites";
        }

        /// <summary>
        /// Parameters of the MemberNoteController procedure (Parish.usp_MemberNote_Manage) that no other controller uses. The parish, the identifier, the text and the
        /// audit users are shared.
        /// </summary>
        public static class MemberNote
        {
            /// <summary>The date of the note.</summary>
            public const string NoteDate = "@NoteDate";

            /// <summary>The title of the note (nvarchar(100)), or NULL.</summary>
            public const string Title = "@Title";
        }

        /// <summary>
        /// Parameters of the StaffController procedure (Parish.usp_Staff_Manage) that no other controller uses; the person columns it shares with the member form are
        /// those of <see cref="Member"/>, the address columns those of <see cref="Common"/> and <see cref="Profile"/>.
        /// </summary>
        public static class Staff
        {
            /// <summary>The primary role of the staff member (dbo.Role.Id).</summary>
            public const string PrimaryRoleId = "@PrimaryRoleId";

            /// <summary>Every role of the staff member (table type Parish.IdType).</summary>
            public const string Roles = "@Roles";

            /// <summary>1 when the account is locked out.</summary>
            public const string IsLocked = "@IsLocked";
        }

        /// <summary>
        /// Parameters of the StaffNoteController procedure (Parish.usp_StaffNote_Manage).
        /// </summary>
        public static class StaffNote
        {
            /// <summary>The staff member the note belongs to (Parish.Staff.UserId).</summary>
            public const string StaffId = "@StaffId";

            /// <summary>The date of the note.</summary>
            public const string NoteDate = "@NoteDate";

            /// <summary>The title of the note (nvarchar(100)), or NULL.</summary>
            public const string Title = "@Title";
        }

        /// <summary>
        /// Parameters of the InstitutionController procedure (Parish.usp_Institution_Manage); the place columns are those of <see cref="Common"/>.
        /// </summary>
        public static class Institution
        {
            /// <summary>1 when the parish manages the institution.</summary>
            public const string IsManagedByParish = "@IsManagedByParish";

            /// <summary>The motto (nvarchar(200)), or NULL.</summary>
            public const string Motto = "@Motto";

            /// <summary>The vision (nvarchar(500)), or NULL.</summary>
            public const string Vision = "@Vision";

            /// <summary>The mission (nvarchar(500)), or NULL.</summary>
            public const string Mission = "@Mission";
        }

        /// <summary>
        /// Parameters of the InstitutionMemberController procedures (Parish.usp_InstitutionMember_Manage, Parish.usp_Person_Search).
        /// </summary>
        public static class InstitutionMember
        {
            /// <summary>The institution of the office bearer (Parish.Institution.Id).</summary>
            public const string InstitutionId = "@InstitutionId";

            /// <summary>The kind of person: 6 pastor, 8 religious man, 9 religious woman, 10 member.</summary>
            public const string PersonType = "@PersonType";

            /// <summary>The person of the kind (Parish.Member.Id, dbo.UserDetails.Id or dbo.ReligiousPerson.Id).</summary>
            public const string PersonId = "@PersonId";

            /// <summary>The office held (dbo.ManagementRole.Id).</summary>
            public const string ManagementRoleId = "@ManagementRoleId";

            /// <summary>The first day of the office.</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of the office, or NULL.</summary>
            public const string DateTo = "@DateTo";
        }

        /// <summary>
        /// Parameters of the StaffImportController procedure (Parish.usp_StaffImport_Manage).
        /// </summary>
        public static class StaffImport
        {
            /// <summary>The pending upload a confirm saves (Parish.ImportBatch.Id).</summary>
            public const string BatchId = "@BatchId";

            /// <summary>The name of the uploaded file (nvarchar(255)).</summary>
            public const string FileName = "@FileName";

            /// <summary>The rows of the Staff sheet (table type Parish.StaffImportRowType).</summary>
            public const string Rows = "@Rows";

            /// <summary>NULL for every pending row, 1 for the rows with an error, 0 for the rows without.</summary>
            public const string HasErrors = "@HasErrors";
        }

        /// <summary>
        /// Parameters of the FamilyImportController procedure (Parish.usp_FamilyImport_Manage).
        /// </summary>
        public static class FamilyImport
        {
            /// <summary>The pending upload a confirm saves (Parish.ImportBatch.Id).</summary>
            public const string BatchId = "@BatchId";

            /// <summary>The name of the uploaded file (nvarchar(255)).</summary>
            public const string FileName = "@FileName";

            /// <summary>The rows of the Families sheet (table type Parish.FamilyImportFamilyType).</summary>
            public const string Families = "@Families";

            /// <summary>The rows of the Members sheet (table type Parish.FamilyImportMemberType).</summary>
            public const string Members = "@Members";

            /// <summary>NULL for every pending row, 1 for the rows with an error, 0 for the rows without.</summary>
            public const string HasErrors = "@HasErrors";
        }

        /// <summary>
        /// Parameters every sacramental register controller shares (Parish.usp_Baptism_Manage and the procedures of the later registers): the place, the minister,
        /// the register book references, the notations and remarks, the parents and the date range of the list. The person names are those of <see cref="Member"/>.
        /// </summary>
        public static class Sacrament
        {
            /// <summary>The place of the sacrament (nvarchar(150)).</summary>
            public const string Place = "@Place";

            /// <summary>The name of the minister (nvarchar(150)).</summary>
            public const string MinisterName = "@MinisterName";

            /// <summary>The register book number (nvarchar(20)), or NULL.</summary>
            public const string BookNumber = "@BookNumber";

            /// <summary>The page of the register book (nvarchar(20)), or NULL.</summary>
            public const string BookPage = "@BookPage";

            /// <summary>The entry number on the page (nvarchar(20)), or NULL.</summary>
            public const string EntryNumber = "@EntryNumber";

            /// <summary>The notations (marginal notes) of the entry (nvarchar(1000)), or NULL.</summary>
            public const string Notations = "@Notations";

            /// <summary>The remarks of the entry (nvarchar(500)), or NULL.</summary>
            public const string Remarks = "@Remarks";

            /// <summary>The father's name (nvarchar(150)).</summary>
            public const string FatherName = "@FatherName";

            /// <summary>The mother's name (nvarchar(150)).</summary>
            public const string MotherName = "@MotherName";

            /// <summary>The first sacrament date of the list filter, or NULL.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last sacrament date of the list filter, or NULL.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of the BaptismController procedure (Parish.usp_Baptism_Manage) that the other registers do not take.
        /// </summary>
        public static class Baptism
        {
            /// <summary>The place of birth (nvarchar(150)), or NULL.</summary>
            public const string PlaceOfBirth = "@PlaceOfBirth";

            /// <summary>The Christian (baptism) name (nvarchar(100)).</summary>
            public const string BaptismName = "@BaptismName";

            /// <summary>The date of the baptism.</summary>
            public const string BaptismDate = "@BaptismDate";

            /// <summary>The godfather's name (nvarchar(150)), or NULL.</summary>
            public const string GodfatherName = "@GodfatherName";

            /// <summary>The godmother's name (nvarchar(150)), or NULL.</summary>
            public const string GodmotherName = "@GodmotherName";
        }

        /// <summary>
        /// Parameters of the EucharistController procedure (Parish.usp_Eucharist_Manage) that the other registers do not take.
        /// </summary>
        public static class Eucharist
        {
            /// <summary>The date of the first holy eucharist.</summary>
            public const string EucharistDate = "@EucharistDate";

            /// <summary>The date of the first reconciliation, or NULL.</summary>
            public const string ReconciliationDate = "@ReconciliationDate";
        }

        /// <summary>
        /// Parameters of the ConfirmationController procedure (Parish.usp_Confirmation_Manage) that the other registers do not take.
        /// </summary>
        public static class Confirmation
        {
            /// <summary>The confirmation name (nvarchar(100)), or NULL.</summary>
            public const string ConfirmationName = "@ConfirmationName";

            /// <summary>The date of the confirmation.</summary>
            public const string ConfirmationDate = "@ConfirmationDate";

            /// <summary>The sponsor's name (nvarchar(150)), or NULL.</summary>
            public const string SponsorName = "@SponsorName";
        }

        /// <summary>
        /// Parameters of the MatrimonyController procedure (Parish.usp_Matrimony_Manage): the two spouses, the date and the witnesses.
        /// </summary>
        public static class Matrimony
        {
            /// <summary>The groom's member of the parish (Parish.Member.Id), or NULL for a non-member.</summary>
            public const string GroomMemberId = "@GroomMemberId";

            /// <summary>The groom's first name (nvarchar(100)).</summary>
            public const string GroomFirstName = "@GroomFirstName";

            /// <summary>The groom's middle name (nvarchar(100)), or NULL.</summary>
            public const string GroomMiddleName = "@GroomMiddleName";

            /// <summary>The groom's last name (nvarchar(100)).</summary>
            public const string GroomLastName = "@GroomLastName";

            /// <summary>The groom's date of birth, or NULL.</summary>
            public const string GroomDateOfBirth = "@GroomDateOfBirth";

            /// <summary>The groom's father's name (nvarchar(150)), or NULL.</summary>
            public const string GroomFatherName = "@GroomFatherName";

            /// <summary>The groom's mother's name (nvarchar(150)), or NULL.</summary>
            public const string GroomMotherName = "@GroomMotherName";

            /// <summary>The bride's member of the parish (Parish.Member.Id), or NULL for a non-member.</summary>
            public const string BrideMemberId = "@BrideMemberId";

            /// <summary>The bride's first name (nvarchar(100)).</summary>
            public const string BrideFirstName = "@BrideFirstName";

            /// <summary>The bride's middle name (nvarchar(100)), or NULL.</summary>
            public const string BrideMiddleName = "@BrideMiddleName";

            /// <summary>The bride's last name (nvarchar(100)).</summary>
            public const string BrideLastName = "@BrideLastName";

            /// <summary>The bride's date of birth, or NULL.</summary>
            public const string BrideDateOfBirth = "@BrideDateOfBirth";

            /// <summary>The bride's father's name (nvarchar(150)), or NULL.</summary>
            public const string BrideFatherName = "@BrideFatherName";

            /// <summary>The bride's mother's name (nvarchar(150)), or NULL.</summary>
            public const string BrideMotherName = "@BrideMotherName";

            /// <summary>The date of the marriage.</summary>
            public const string MarriageDate = "@MarriageDate";

            /// <summary>The first witness's name (nvarchar(150)).</summary>
            public const string FirstWitnessName = "@FirstWitnessName";

            /// <summary>The second witness's name (nvarchar(150)).</summary>
            public const string SecondWitnessName = "@SecondWitnessName";
        }

        /// <summary>
        /// Parameters of the AnointingController procedure (Parish.usp_AnointingOfTheSick_Manage) that the other registers do not take.
        /// </summary>
        public static class Anointing
        {
            /// <summary>The date of the anointing.</summary>
            public const string AnointingDate = "@AnointingDate";

            /// <summary>The parish or the hospital (nvarchar(150)), or NULL.</summary>
            public const string Location = "@Location";

            /// <summary>The date of the Mass, or NULL.</summary>
            public const string MassDate = "@MassDate";
        }

        /// <summary>
        /// Parameters of the FuneralController procedure (Parish.usp_Funeral_Manage) that the other registers do not take.
        /// </summary>
        public static class Funeral
        {
            /// <summary>The date of death.</summary>
            public const string DateOfDeath = "@DateOfDeath";

            /// <summary>The place of death (nvarchar(150)).</summary>
            public const string PlaceOfDeath = "@PlaceOfDeath";

            /// <summary>The cause of death (nvarchar(150)), or NULL.</summary>
            public const string CauseOfDeath = "@CauseOfDeath";

            /// <summary>The spouse's name (nvarchar(150)), or NULL.</summary>
            public const string SpouseName = "@SpouseName";

            /// <summary>The date of burial.</summary>
            public const string BurialDate = "@BurialDate";

            /// <summary>The burial place, a cemetery (nvarchar(150)), or NULL.</summary>
            public const string BurialPlace = "@BurialPlace";
        }

        /// <summary>
        /// Parameters of the register imports procedure (Parish.usp_SacramentImport_Manage) that the other procedures do not take.
        /// </summary>
        public static class SacramentImport
        {
            /// <summary>The register of the import (3 baptism, 4 eucharist, 5 confirmation, 6 matrimony).</summary>
            public const string Kind = "@Kind";

            /// <summary>The pending upload a confirm saves (Parish.ImportBatch.Id).</summary>
            public const string BatchId = "@BatchId";

            /// <summary>The name of the uploaded file (nvarchar(255)).</summary>
            public const string FileName = "@FileName";

            /// <summary>The rows of the sheet (table type Parish.SacramentImportRowType).</summary>
            public const string Rows = "@Rows";

            /// <summary>NULL for every pending row, 1 for the rows with an error, 0 for the rows without.</summary>
            public const string HasErrors = "@HasErrors";
        }

        /// <summary>
        /// Parameters of the NotificationController procedure (Parish.usp_Notification_Manage) that the other procedures do not take.
        /// </summary>
        public static class Notification
        {
            /// <summary>1 to list only the unread notifications.</summary>
            public const string UnreadOnly = "@UnreadOnly";
        }

        /// <summary>
        /// Parameters of the SacramentRequestController procedure (Parish.usp_SacramentRequest_Manage) that the other procedures do not take.
        /// </summary>
        public static class SacramentRequest
        {
            /// <summary>The register (1 baptism, 2 eucharist, 3 confirmation, 4 matrimony, 5 funeral).</summary>
            public const string Kind = "@Kind";

            /// <summary>The identifier of the register entry.</summary>
            public const string EntryId = "@EntryId";

            /// <summary>What is asked for (1 certificate, 2 correction).</summary>
            public const string RequestFor = "@RequestFor";

            /// <summary>The reason of the request (nvarchar(500)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The status: the filter of the list, or the decision (2 approve, 3 reject).</summary>
            public const string Status = "@Status";

            /// <summary>The note of the decision (nvarchar(500)), or NULL.</summary>
            public const string DecisionNote = "@DecisionNote";
        }

        /// <summary>
        /// Parameters of the registration controllers' procedure (Parish.usp_Registration_Manage) that the other procedures do not take.
        /// </summary>
        public static class Registration
        {
            /// <summary>The registration key of the public link (uniqueidentifier).</summary>
            public const string RegistrationKey = "@RegistrationKey";

            /// <summary>The kind: 1 a family, 2 one member.</summary>
            public const string Kind = "@Kind";

            /// <summary>The status filter (1 submitted, 2 approved, 3 rejected).</summary>
            public const string Status = "@Status";

            /// <summary>The people of a submission (the table type StoredProcedure.RegistrationMemberType).</summary>
            public const string Members = "@Members";

            /// <summary>The reason of a rejection (nvarchar(500)).</summary>
            public const string Reason = "@Reason";
        }

        /// <summary>
        /// Parameters of the ministry controllers' procedures (Parish.usp_Ministry_Manage, Parish.usp_MinistryMember_Manage) that the other procedures do not take.
        /// </summary>
        public static class Ministry
        {
            /// <summary>The kind (1 association, 2 council, 4 community).</summary>
            public const string Kind = "@Kind";

            /// <summary>The ministry of a member row.</summary>
            public const string MinistryId = "@MinistryId";

            /// <summary>The vision (nvarchar(500)).</summary>
            public const string Vision = "@Vision";

            /// <summary>The mission (nvarchar(500)).</summary>
            public const string Mission = "@Mission";

            /// <summary>The description (nvarchar(500)).</summary>
            public const string Description = "@Description";

            /// <summary>The kind of person of a member (6, 8, 9, 10).</summary>
            public const string PersonType = "@PersonType";

            /// <summary>The person of that kind.</summary>
            public const string PersonId = "@PersonId";

            /// <summary>The role (dbo.ManagementRole.Id).</summary>
            public const string ManagementRoleId = "@ManagementRoleId";

            /// <summary>The date of joining.</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The exit date.</summary>
            public const string DateTo = "@DateTo";

            /// <summary>The member status (1 Active, 2 Inactive, 3 Exit).</summary>
            public const string Status = "@Status";
        }

        /// <summary>
        /// Parameters of the BaseCommunityController procedure (Parish.usp_BaseCommunity_Manage) that no other controller uses.
        /// </summary>
        public static class BaseCommunity
        {
            /// <summary>The area covered (nvarchar(250)).</summary>
            public const string AreaCovered = "@AreaCovered";

            /// <summary>The president (Parish.Member.Id of the head of a family of the community), or NULL.</summary>
            public const string PresidentMemberId = "@PresidentMemberId";

            /// <summary>The description (nvarchar(500)).</summary>
            public const string Description = "@Description";
        }

        /// <summary>
        /// Parameters of the activity controllers' procedure (Parish.usp_Activity_Manage).
        /// </summary>
        public static class Activity
        {
            /// <summary>The parent kind (0 church, 1 association, 2 council, 4 community, 5 base community, 6 program).</summary>
            public const string ParentKind = "@ParentKind";

            /// <summary>The parent of that kind, or NULL for the church.</summary>
            public const string ParentId = "@ParentId";

            /// <summary>The title (nvarchar(100)).</summary>
            public const string Title = "@Title";

            /// <summary>The date and start time (datetime2(0)).</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The status (1 to 6), or NULL.</summary>
            public const string Status = "@Status";

            /// <summary>The scope or objective (nvarchar(2000)).</summary>
            public const string Scope = "@Scope";

            /// <summary>The sponsor (nvarchar(50)).</summary>
            public const string SponsoredBy = "@SponsoredBy";

            /// <summary>The number of men (smallint).</summary>
            public const string ParticipantsMen = "@ParticipantsMen";

            /// <summary>The number of women (smallint).</summary>
            public const string ParticipantsWomen = "@ParticipantsWomen";

            /// <summary>The number of children (smallint).</summary>
            public const string ParticipantsChildren = "@ParticipantsChildren";

            /// <summary>The expenses (decimal(16,2)).</summary>
            public const string Expenses = "@Expenses";

            /// <summary>The results achieved (nvarchar(2000)).</summary>
            public const string Results = "@Results";

            /// <summary>The organisers: a table-valued parameter of the table type Parish.IdType.</summary>
            public const string Organizers = "@Organizers";

            /// <summary>The first day of the calendar.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day of the calendar.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of the meeting controllers' procedure (Parish.usp_Meeting_Manage) that no other controller uses; the kind and the ministry are those of
        /// <see cref="Ministry"/>.
        /// </summary>
        public static class Meeting
        {
            /// <summary>The venue (nvarchar(100)).</summary>
            public const string Venue = "@Venue";

            /// <summary>The number of attendees (smallint).</summary>
            public const string Attendees = "@Attendees";

            /// <summary>The start (datetime2(0)).</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The end (datetime2(0)).</summary>
            public const string EndsAt = "@EndsAt";

            /// <summary>The agenda (nvarchar(max)).</summary>
            public const string Agenda = "@Agenda";

            /// <summary>The proceedings (nvarchar(max)).</summary>
            public const string Proceedings = "@Proceedings";

            /// <summary>The remarks (nvarchar(max)).</summary>
            public const string Remarks = "@Remarks";

            /// <summary>The action items: a table-valued parameter of the table type Parish.MeetingActionItemType.</summary>
            public const string ActionItems = "@ActionItems";

            /// <summary>The attachment of the meeting.</summary>
            public const string AttachmentId = "@AttachmentId";

            /// <summary>The client's file name of an attachment (nvarchar(255)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The server's file name of an attachment (nvarchar(100)).</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The size of an attachment in bytes (int).</summary>
            public const string SizeBytes = "@SizeBytes";
        }

        /// <summary>
        /// Parameters of MyMinistryController's procedure (Parish.usp_MyMinistry_Get) that no other controller uses; the user is `Authentication.UserId`, the
        /// attachment `Meeting.AttachmentId`.
        /// </summary>
        public static class MyMinistry
        {
            /// <summary>The meeting of the ministry.</summary>
            public const string MeetingId = "@MeetingId";
        }

        /// <summary>
        /// Parameters of DailyReadingController's procedure (Parish.usp_DailyReading_Manage) that no other controller uses.
        /// </summary>
        public static class DailyReading
        {
            /// <summary>The title (nvarchar(50)).</summary>
            public const string Title = "@Title";

            /// <summary>The date of the reading (date).</summary>
            public const string ReadingDate = "@ReadingDate";

            /// <summary>The book name (nvarchar(50)).</summary>
            public const string BookName = "@BookName";

            /// <summary>The Bible verse (nvarchar(15)).</summary>
            public const string BibleVerse = "@BibleVerse";

            /// <summary>The reference (nvarchar(50)).</summary>
            public const string Reference = "@Reference";

            /// <summary>The content (nvarchar(max)).</summary>
            public const string Content = "@Content";
        }

        /// <summary>
        /// Parameters of SongController's procedure (Parish.usp_Song_Manage) that no other controller uses; the category name is `Common.Name`.
        /// </summary>
        public static class Song
        {
            /// <summary>The category (Parish.SongCategory).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>The title (nvarchar(50)).</summary>
            public const string Title = "@Title";

            /// <summary>The link (nvarchar(1000)).</summary>
            public const string Link = "@Link";

            /// <summary>The lyrics (nvarchar(max)).</summary>
            public const string Lyrics = "@Lyrics";
        }

        /// <summary>
        /// Parameters of the ParishProgramController procedure (Parish.usp_ParishProgram_Manage) that no other controller uses.
        /// </summary>
        public static class ParishProgram
        {
            /// <summary>The status (1 Pending, 2 In Progress, 3 Completed).</summary>
            public const string Status = "@Status";

            /// <summary>The vision (nvarchar(500)).</summary>
            public const string Vision = "@Vision";

            /// <summary>The mission (nvarchar(500)).</summary>
            public const string Mission = "@Mission";

            /// <summary>The description (nvarchar(500)).</summary>
            public const string Description = "@Description";
        }

        /// <summary>
        /// Parameters of the ParishController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class Parish
        {
        }
    }
}
