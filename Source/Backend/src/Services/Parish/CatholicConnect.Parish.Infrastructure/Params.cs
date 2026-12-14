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

            /// <summary>The title of a livestream event or a video (nvarchar(200)); two controllers use it.</summary>
            public const string Title = "@Title";

            /// <summary>The description of a row (nvarchar); several controllers use it.</summary>
            public const string Description = "@Description";

            /// <summary>The kind of a row (tinyint): video 1 homily or 2 formation, reading 1 to 5, resource 1 link or 2 parish item; three controllers use it.</summary>
            public const string Kind = "@Kind";

            /// <summary>The first day of a plan or novena (date); two controllers use it.</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The last day of a plan or novena (date); two controllers use it.</summary>
            public const string EndDate = "@EndDate";

            /// <summary>The order among rows of one list (int); two controllers use it.</summary>
            public const string SortOrder = "@SortOrder";

            /// <summary>The schedule text of a livestream event or a rosary gathering (nvarchar(100) or (150)); two controllers use it.</summary>
            public const string WhenText = "@WhenText";

            /// <summary>The tag of a livestream event or a rosary gathering (nvarchar(50) or (30)); two controllers use it.</summary>
            public const string Tag = "@Tag";

            /// <summary>The day (date): the day of adoration to read or add, or the date of a liturgical day; two controllers use it.</summary>
            public const string DayDate = "@DayDate";

            /// <summary>The prayer category (tinyint: 1 Healing, 2 Repose of the soul, 3 Family, 4 Thanksgiving, 5 Guidance, 6 Other) of a prayer request or the category filter of the prayer lists (the member wall and the staff page).</summary>
            public const string Category = "@Category";

            /// <summary>The prayer request audience (tinyint: 1 Prayer wall, 2 Prayer chain only, 3 Clergy only) or the audience filter of the staff list.</summary>
            public const string Audience = "@Audience";

            /// <summary>The prayer request status (tinyint: 1 Active, 2 Closed, 3 Hidden) or the status filter of the staff list.</summary>
            public const string Status = "@Status";

            /// <summary>The category of a Virtual Store item, or the category filter of the item lists (the staff list and the member catalogue).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>The availability filter of the Virtual Store item lists: 1 Available, 2 Low Stock, 3 Out Of Stock, or NULL (the staff list and the member catalogue).</summary>
            public const string AvailabilityId = "@AvailabilityId";

            /// <summary>The Virtual Store photo read, removed or chosen as the main one (the staff actions and the member catalogue).</summary>
            public const string ImageId = "@ImageId";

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

            /// <summary>The kind of person: 6 pastor, 8 religious man, 9 religious woman, 10 member (PersonSearchType; Parish.usp_Person_Search and the ministry members).</summary>
            public const string PersonType = "@PersonType";

            /// <summary>A language (dbo.Language.Id): the language of a document file, or the Documents Center filter; two controllers use it.</summary>
            public const string LanguageId = "@LanguageId";

            /// <summary>A document file (Parish.DocumentFile.Id): the file removed or read, or the file of a recorded activity; two controllers use it.</summary>
            public const string FileId = "@FileId";

            /// <summary>A document activity (tinyint): 1 preview, 2 download; the activity recorded, the purpose of a file lookup, or the who-viewed filter; two controllers use it.</summary>
            public const string ActivityType = "@ActivityType";

            /// <summary>The home phone of a family (nvarchar(20)): the family form, the public registration and the Head of Family's update (FamilyProfile).</summary>
            public const string HomePhone = "@HomePhone";

            /// <summary>1 when the mailing address is the physical address (the mailing columns are then NULL): the family form, the registration and FamilyProfile.</summary>
            public const string IsMailingSameAsPhysical = "@IsMailingSameAsPhysical";

            /// <summary>A household of the parish (Parish.Household.Id, int): the household a formed family joins, or the household an added family joins.</summary>
            public const string HouseholdId = "@HouseholdId";
        }

        /// <summary>
        /// Parameters of the ParishProfileController procedure (Parish.usp_ParishProfile_Manage) that no other controller uses. The place parameters are in Common.
        /// </summary>
        public static class ParishProfile
        {
            /// <summary>The vicariate of the parish (dbo.Vicariate.Id), or NULL.</summary>
            public const string VicariateId = "@VicariateId";

            /// <summary>The parish priest of the parish (dbo.Parish.PastorId, a dbo.UserDetails.Id), or NULL.</summary>
            public const string PastorId = "@PastorId";

            /// <summary>The pastors who are not the parish priest (dbo.ParishClergy role 6) as a JSON array of user ids.</summary>
            public const string PastorIds = "@PastorIds";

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
        /// Parameters of the CertificateTemplateController procedure (Parish.usp_CertificateTemplate_Manage) that no other controller uses. The parish and the updater are in Common.
        /// </summary>
        public static class CertificateTemplate
        {
            /// <summary>The sacrament (tinyint, CertificateSacrament).</summary>
            public const string SacramentType = "@SacramentType";

            /// <summary>The chosen template, or the parish template that is renamed or deleted (int, Parish.CertificateTemplate.Id).</summary>
            public const string TemplateId = "@TemplateId";

            /// <summary>The template a new parish template is copied from (int, Parish.CertificateTemplate.Id), or NULL for a blank template.</summary>
            public const string SourceTemplateId = "@SourceTemplateId";

            /// <summary>The description of a parish template (nvarchar(300), CertificateTemplateLimits.DescriptionMaxLength), or NULL.</summary>
            public const string Description = "@Description";

            /// <summary>The server-chosen banner file name of a parish template (nvarchar(255), CertificateTemplateLimits.BannerFileNameMaxLength).</summary>
            public const string BannerFileName = "@BannerFileName";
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

            /// <summary>1 when the Head of Family may update the family's contact and address (Parish.ParishSetting.AllowFamilyHeadUpdate; NULL keeps the stored value).</summary>
            public const string AllowFamilyHeadUpdate = "@AllowFamilyHeadUpdate";

            /// <summary>1 when a member may update their own contact and photo (Parish.ParishSetting.AllowMemberContactUpdate; NULL keeps the stored value).</summary>
            public const string AllowMemberContactUpdate = "@AllowMemberContactUpdate";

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

            /// <summary>The id of a sign-in-as transfer (dbo.LoginTransfer.Id).</summary>
            public const string TransferId = "@TransferId";

            /// <summary>The portal that consumes the transfer (a LoginTransferPortal value); a transfer made for another portal is neither consumed nor burned.</summary>
            public const string TargetPortal = "@TargetPortal";
        }

        /// <summary>
        /// Parameters of the FamilyController procedures (Parish.usp_Family_Manage, Parish.usp_Family_BulkUpdate) that no other controller uses. The parish, the caller,
        /// the identifier, the code, the name, the e-mail, the address and mailing columns, the status and the audit users are shared.
        /// </summary>
        public static class Family
        {
            /// <summary>The mission parish of the family (dbo.Parish.Id of the parish), or NULL.</summary>
            public const string MissionParishId = "@MissionParishId";

            /// <summary>The members of a new family: a table-valued parameter of the table type Parish.FamilyMemberType.</summary>
            public const string Members = "@Members";

            /// <summary>1 when an added family also becomes a household of its own (script 885).</summary>
            public const string CreateAsHousehold = "@CreateAsHousehold";

            /// <summary>The families of a bulk update: a table-valued parameter of the table type Parish.IdType.</summary>
            public const string Ids = "@Ids";

            /// <summary>1 when a bulk update copies the physical address over the mailing address.</summary>
            public const string CopyPhysicalToMailing = "@CopyPhysicalToMailing";
        }

        /// <summary>
        /// Parameters of the family transfer request procedure (Parish.usp_FamilyTransferRequest_Manage, script 855) that no other controller uses. The parish,
        /// the identifier, the family, the role, the caller (Authentication.UserId) and the paging are shared.
        /// </summary>
        public static class FamilyTransfer
        {
            /// <summary>The destination parish (int).</summary>
            public const string ToParishId = "@ToParishId";

            /// <summary>The reason of a request (nvarchar(500)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The proposed transfer date (date).</summary>
            public const string ProposedOn = "@ProposedOn";

            /// <summary>The remarks of a request (nvarchar(500)).</summary>
            public const string Remarks = "@Remarks";

            /// <summary>The note of a decision (nvarchar(500)).</summary>
            public const string Note = "@Note";

            /// <summary>The box of the staff list (tinyint: 1 outgoing, 2 incoming).</summary>
            public const string Box = "@Box";

            /// <summary>The status filter of the staff list (tinyint, FamilyTransferState).</summary>
            public const string Status = "@Status";
        }
        /// <summary>
        /// Parameters of the family formation procedure (Parish.usp_FamilyFormation_Manage, script 857) that no other controller uses. The parish, the identifier,
        /// the role, the caller (Authentication.UserId), the address, the e-mail, the family and the paging are shared.
        /// </summary>
        public static class FamilyFormation
        {
            /// <summary>The members of the new family (table type Parish.FamilyFormationMemberType: Seq, MemberId, RelationshipTypeId; script 895).</summary>
            public const string Members = "@Members";

            /// <summary>The Head of Family of the new family (int).</summary>
            public const string HeadMemberId = "@HeadMemberId";

            /// <summary>The parish the new family belongs to (int).</summary>
            public const string DestinationParishId = "@DestinationParishId";

            /// <summary>The new family's name (nvarchar(100)).</summary>
            public const string FamilyName = "@FamilyName";

            /// <summary>The new family's home phone (nvarchar(20)).</summary>
            public const string HomePhone = "@HomePhone";

            /// <summary>The proposed effective date (date).</summary>
            public const string ProposedOn = "@ProposedOn";

            /// <summary>The reason or remarks (nvarchar(500)).</summary>
            public const string Remarks = "@Remarks";

            /// <summary>The note of a decision (nvarchar(500)).</summary>
            public const string Note = "@Note";

            /// <summary>The new family's code typed by the destination when it uses manual codes (nvarchar(20)).</summary>
            public const string NewFamilyCode = "@NewFamilyCode";

            /// <summary>The other parish of the request and of its member picker (int).</summary>
            public const string PartnerParishId = "@PartnerParishId";

            /// <summary>The list of the grid (tinyint: 1 awaiting the caller's parish, 2 every request involving it).</summary>
            public const string Box = "@Box";

            /// <summary>The status filter of the grid (tinyint, FamilyFormationState).</summary>
            public const string Status = "@Status";
        }

        /// <summary>
        /// Parameters of the certificate request procedure (Parish.usp_CertificateRequest_Manage, script 853) that no other controller uses. The parish, the
        /// identifier, the role, the caller (Authentication.UserId) and the paging are shared.
        /// </summary>
        public static class CertificateRequest
        {
            /// <summary>The purpose of a new request (nvarchar(200)).</summary>
            public const string Purpose = "@Purpose";

            /// <summary>The remarks of a new request (nvarchar(500)).</summary>
            public const string Remarks = "@Remarks";

            /// <summary>The certificates of a new request: a table-valued parameter of the table type Parish.CertificateItemType.</summary>
            public const string Items = "@Items";

            /// <summary>The note of a decision or the reason of a reissue (nvarchar(500)).</summary>
            public const string Note = "@Note";

            /// <summary>The single-use view ticket (uniqueidentifier).</summary>
            public const string TicketId = "@TicketId";

            /// <summary>The status filter of the lists (tinyint, CertificateItemState).</summary>
            public const string Status = "@Status";
        }

        /// <summary>
        /// Parameters of the HouseholdController procedure (Parish.usp_Household_Manage, script 852) that no other controller uses. The parish, the identifier,
        /// the name, the address, the family, the status, the caller (Authentication.UserId) and the paging are shared.
        /// </summary>
        public static class Household
        {
            /// <summary>The Head of Household (Parish.Member.Id of an eligible member of a current family of the household).</summary>
            public const string HeadMemberId = "@HeadMemberId";

            /// <summary>The families of a new household or of the head candidates: a table-valued parameter of the table type Parish.IdType.</summary>
            public const string FamilyIds = "@FamilyIds";

            /// <summary>The reason a family is removed from a household (nvarchar(500)).</summary>
            public const string Reason = "@Reason";
        }

        /// <summary>
        /// Parameters of the FamilyHeadController procedure (Parish.usp_FamilyHead_Manage) that no other controller uses. The parish, the family, the member, the
        /// paging and the audit user are shared.
        /// </summary>
        public static class FamilyHead
        {
            /// <summary>The date a change of the Head of Family takes effect (date).</summary>
            public const string EffectiveOn = "@EffectiveOn";

            /// <summary>The reason of a change of the Head of Family (nvarchar(500)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The issue filter of the correction report (1 to 5, a FamilyHeadIssueType), or NULL for every issue.</summary>
            public const string IssueType = "@IssueType";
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
        /// Parameters of the CommunicationCenterController procedures (script 698) that no other controller uses.
        /// </summary>
        public static class CommunicationCenter
        {
            /// <summary>The master switch of text messages (bit).</summary>
            public const string SmsOn = "@SmsOn";

            /// <summary>The master switch of emails (bit).</summary>
            public const string EmailOn = "@EmailOn";

            /// <summary>The master switch of in-app notifications (bit).</summary>
            public const string NotificationOn = "@NotificationOn";

            /// <summary>The start of the quiet hours, HH:mm (time(0)).</summary>
            public const string QuietFrom = "@QuietFrom";

            /// <summary>The end of the quiet hours, HH:mm (time(0)).</summary>
            public const string QuietUntil = "@QuietUntil";

            /// <summary>The news category switches as JSON [{CategoryId, Sms, Email, Notification}] (nvarchar(max)).</summary>
            public const string Categories = "@Categories";

            /// <summary>Whom a prayer request is for (nvarchar(100)).</summary>
            public const string PrayFor = "@PrayFor";

            /// <summary>The message a file is attached to (int).</summary>
            public const string MessageId = "@MessageId";

            /// <summary>The server-chosen name of an attached file (nvarchar(60)).</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The client's name of an attached file (nvarchar(255)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The media type of an attached file (nvarchar(100)).</summary>
            public const string ContentType = "@ContentType";

            /// <summary>The size of an attached file in bytes (bigint).</summary>
            public const string FileSize = "@FileSize";

            /// <summary>The kind of a pastor post: 1 letter, 2 bulletin (tinyint).</summary>
            public const string PostType = "@PostType";

            /// <summary>The title of a pastor post (nvarchar(150)).</summary>
            public const string Title = "@Title";

            /// <summary>The short summary of a pastor post (nvarchar(300)).</summary>
            public const string Summary = "@Summary";

            /// <summary>The category of a prayer request (nvarchar(50)).</summary>
            public const string Category = "@Category";

            /// <summary>The intention of a prayer request (nvarchar(400)).</summary>
            public const string Intention = "@Intention";

            /// <summary>Who may see a prayer request: 1 all, 2 wall, 3 prayer chain, 4 clergy (tinyint).</summary>
            public const string Visibility = "@Visibility";

            /// <summary>The last day a prayer request is shown (date).</summary>
            public const string ValidUntil = "@ValidUntil";

            /// <summary>Whether a prayer request is read at Sunday Mass (bit).</summary>
            public const string IncludeAtMass = "@IncludeAtMass";

            /// <summary>Whether a priest is asked to contact the requester (bit).</summary>
            public const string PriestContact = "@PriestContact";

            /// <summary>The subject of a conversation (nvarchar(150)).</summary>
            public const string Subject = "@Subject";

            /// <summary>A message of a conversation (nvarchar(2000)).</summary>
            public const string Body = "@Body";

            /// <summary>The priest a new conversation goes to, or NULL for the parish office (int).</summary>
            public const string RecipientUserId = "@RecipientUserId";

            /// <summary>A newsletter publication (int).</summary>
            public const string PublicationId = "@PublicationId";

            /// <summary>Whether the user receives a newsletter publication (bit).</summary>
            public const string IsSubscribed = "@IsSubscribed";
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
        /// Parameters of the SacramentApplicationController and MySacramentApplicationController procedure (Parish.usp_SacramentApplication_Manage, script 902)
        /// that no other controller uses; the member (Common.MemberId), the notes (Common.Notes) and the application (Common.Id) are shared.
        /// </summary>
        public static class SacramentApplication
        {
            /// <summary>The sacrament (1 baptism, 2 first holy communion, 3 confirmation): the sacrament applied for, or the filter of the lists.</summary>
            public const string Kind = "@Kind";

            /// <summary>The preferred date of the sacrament, or NULL.</summary>
            public const string PreferredDate = "@PreferredDate";

            /// <summary>The status: the filter of the lists, or the decision (2 approve, 3 reject).</summary>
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

            /// <summary>1 when the public member registration link of the parish is enabled (dbo.Parish.IsMemberRegistrationEnabled; Parish.usp_ParishSetting_Manage ActionId 6, script 892).</summary>
            public const string IsMemberRegistrationEnabled = "@IsMemberRegistrationEnabled";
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
        /// Parameters of the activity controllers' procedure (Parish.usp_Activity_Manage).
        /// </summary>
        public static class Activity
        {
            /// <summary>The parent kind (0 church, 1 association, 2 council, 4 community, 6 program).</summary>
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

            /// <summary>The member row whose ministry the edit right (ActionId 7) is read for, instead of the ministry @Id.</summary>
            public const string MinistryMemberId = "@MinistryMemberId";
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
        /// Parameters of MassScheduleController's procedure (Parish.usp_MassSchedule_Manage) that no other controller uses; the place name of MassPlaceController is
        /// `Common.Name`.
        /// </summary>
        public static class MassSchedule
        {
            /// <summary>The church: the parish or one of its mission parishes.</summary>
            public const string ChurchId = "@ChurchId";

            /// <summary>The type (tinyint).</summary>
            public const string TypeId = "@TypeId";

            /// <summary>The date of a feast or special service (date).</summary>
            public const string ScheduleDate = "@ScheduleDate";

            /// <summary>The description (nvarchar(150)).</summary>
            public const string Description = "@Description";

            /// <summary>The days: a table-valued parameter of Parish.MassScheduleDayType.</summary>
            public const string Days = "@Days";

            /// <summary>The times: a table-valued parameter of Parish.MassScheduleTimeType.</summary>
            public const string Times = "@Times";
        }

        /// <summary>
        /// Parameters of the MassRequestController and MassRequestReportController procedure (Parish.usp_MassRequest_Manage) that no other controller uses; the
        /// caller is `Authentication.UserId`, the e-mail, mobile, family and member are `Common.Email`, `Common.Mobile`, `Common.FamilyId`, `Common.MemberId`.
        /// </summary>
        public static class MassRequest
        {
            /// <summary>The church of the mass: the parish or one of its mission parishes (NULL = the parish).</summary>
            public const string ChurchId = "@ChurchId";

            /// <summary>The requester kind (tinyint: 1 Family, 2 Visitor, 3 Member).</summary>
            public const string RequesterKind = "@RequesterKind";

            /// <summary>The visitor's first name (nvarchar(100)).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The visitor's last name (nvarchar(100)).</summary>
            public const string LastName = "@LastName";

            /// <summary>Whom the mass is dedicated to (nvarchar(100)).</summary>
            public const string DedicatedTo = "@DedicatedTo";

            /// <summary>The intention (nvarchar(100)).</summary>
            public const string Intention = "@Intention";

            /// <summary>The first choice date (date).</summary>
            public const string FirstChoiceDate = "@FirstChoiceDate";

            /// <summary>The second choice date (date), or NULL.</summary>
            public const string SecondChoiceDate = "@SecondChoiceDate";

            /// <summary>The additional information (nvarchar(255)).</summary>
            public const string AdditionalInformation = "@AdditionalInformation";

            /// <summary>The status: the filter of the list, or the decision (2 approve, 3 reject).</summary>
            public const string Status = "@Status";

            /// <summary>The amount recorded with an approval (decimal(18,2)).</summary>
            public const string PaymentAmount = "@PaymentAmount";

            /// <summary>The reason of a rejection (nvarchar(500)).</summary>
            public const string DecisionReason = "@DecisionReason";

            /// <summary>The first request date of the list (date), or NULL.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last request date of the list (date), or NULL.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of LiturgyCalendarController's procedure (Parish.usp_LiturgyCalendar_Get).
        /// </summary>
        public static class LiturgyCalendar
        {
            /// <summary>The first day.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of ParishCalendarController's procedure (Parish.usp_ParishCalendar_Manage).
        /// </summary>
        public static class ParishCalendar
        {
            /// <summary>The category.</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>The title.</summary>
            public const string Title = "@Title";

            /// <summary>The description.</summary>
            public const string Description = "@Description";

            /// <summary>The location or venue.</summary>
            public const string Location = "@Location";

            /// <summary>The celebrant or coordinator.</summary>
            public const string Coordinator = "@Coordinator";

            /// <summary>The target audience.</summary>
            public const string TargetAudience = "@TargetAudience";

            /// <summary>Whether the item lasts all day.</summary>
            public const string IsAllDay = "@IsAllDay";

            /// <summary>The start.</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The end.</summary>
            public const string EndsAt = "@EndsAt";

            /// <summary>The recurrence.</summary>
            public const string Recurrence = "@Recurrence";

            /// <summary>The last day of a recurrence.</summary>
            public const string RecursUntil = "@RecursUntil";

            /// <summary>The reminder, in minutes before the start.</summary>
            public const string ReminderMinutes = "@ReminderMinutes";

            /// <summary>The status.</summary>
            public const string Status = "@Status";

            /// <summary>The first day of the range.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day of the range.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of the worship planner controllers' procedures (WorshipServiceController and WorshipTemplateController: Parish.usp_WorshipService_Manage;
        /// WorshipSettingController: Parish.usp_WorshipSetting_Manage; WorshipServiceItemController: Parish.usp_WorshipServiceItem_Manage; RehearsalController:
        /// Parish.usp_Rehearsal_Manage; WorshipTeamController and WorshipServiceTeamController: Parish.usp_WorshipTeam_Manage) that no other controller uses; the
        /// identifier, the team and role names, the sign-in role filter and the audit users are those of <see cref="Common"/>.
        /// </summary>
        public static class WorshipPlanner
        {
            /// <summary>The worship service (Parish.WorshipService) of an item, a rehearsal or a service team; NULL for the parish-level teams.</summary>
            public const string ServiceId = "@ServiceId";

            /// <summary>The title of a service (nvarchar(50)), a schedule item or a rehearsal (nvarchar(100)).</summary>
            public const string Title = "@Title";

            /// <summary>The date of a service (date).</summary>
            public const string ServiceDate = "@ServiceDate";

            /// <summary>The start time of a service or a rehearsal (time(0)).</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The end time of a service or a rehearsal (time(0)).</summary>
            public const string EndsAt = "@EndsAt";

            /// <summary>The place of a service (nvarchar(50)).</summary>
            public const string Place = "@Place";

            /// <summary>The schedule memo of a service (nvarchar(max)).</summary>
            public const string ScheduleMemo = "@ScheduleMemo";

            /// <summary>1 when the service is a template (the update), or 1 to list the templates only (the list).</summary>
            public const string IsTemplate = "@IsTemplate";

            /// <summary>The default start of a weekday mass (time(0)).</summary>
            public const string WeekdayMassStartsAt = "@WeekdayMassStartsAt";

            /// <summary>The default end of a weekday mass (time(0)).</summary>
            public const string WeekdayMassEndsAt = "@WeekdayMassEndsAt";

            /// <summary>The default start of a weekday rehearsal (time(0)).</summary>
            public const string WeekdayRehearsalStartsAt = "@WeekdayRehearsalStartsAt";

            /// <summary>The default end of a weekday rehearsal (time(0)).</summary>
            public const string WeekdayRehearsalEndsAt = "@WeekdayRehearsalEndsAt";

            /// <summary>The default start of a Sunday mass (time(0)).</summary>
            public const string SundayMassStartsAt = "@SundayMassStartsAt";

            /// <summary>The default end of a Sunday mass (time(0)).</summary>
            public const string SundayMassEndsAt = "@SundayMassEndsAt";

            /// <summary>The default start of a Sunday rehearsal (time(0)).</summary>
            public const string SundayRehearsalStartsAt = "@SundayRehearsalStartsAt";

            /// <summary>The default end of a Sunday rehearsal (time(0)).</summary>
            public const string SundayRehearsalEndsAt = "@SundayRehearsalEndsAt";

            /// <summary>The default start of a mass on a special or festival day (time(0)).</summary>
            public const string SpecialMassStartsAt = "@SpecialMassStartsAt";

            /// <summary>The default end of a mass on a special or festival day (time(0)).</summary>
            public const string SpecialMassEndsAt = "@SpecialMassEndsAt";

            /// <summary>The default start of a rehearsal on a special or festival day (time(0)).</summary>
            public const string SpecialRehearsalStartsAt = "@SpecialRehearsalStartsAt";

            /// <summary>The default end of a rehearsal on a special or festival day (time(0)).</summary>
            public const string SpecialRehearsalEndsAt = "@SpecialRehearsalEndsAt";

            /// <summary>The office periods of the parish (Parish.ParishOfficeTimingType, script 887).</summary>
            public const string OfficeTimings = "@OfficeTimings";

            /// <summary>The duration of a schedule item (nvarchar(50)).</summary>
            public const string Duration = "@Duration";

            /// <summary>The order number of a schedule item (smallint).</summary>
            public const string OrderNo = "@OrderNo";

            /// <summary>The team of a schedule item (Parish.WorshipTeam of the service).</summary>
            public const string TeamId = "@TeamId";

            /// <summary>Who leads a schedule item (nvarchar(100)).</summary>
            public const string LedBy = "@LedBy";

            /// <summary>The status of a schedule item or a rehearsal (tinyint).</summary>
            public const string StatusId = "@StatusId";

            /// <summary>The songs of a schedule item: a table-valued parameter of Parish.WorshipItemSongType.</summary>
            public const string Songs = "@Songs";

            /// <summary>The schedule item of a rehearsal (Parish.WorshipServiceItem of the service).</summary>
            public const string ItemId = "@ItemId";

            /// <summary>The date of a rehearsal (date).</summary>
            public const string RehearsalDate = "@RehearsalDate";

            /// <summary>The description of a rehearsal or a team (nvarchar(500)).</summary>
            public const string Description = "@Description";

            /// <summary>The members of a team: a table-valued parameter of Parish.WorshipTeamMemberType.</summary>
            public const string Members = "@Members";
        }

        /// <summary>
        /// Parameters of PastorMessageController's procedure (Parish.usp_PastorMessage_Manage) that no other controller uses; the parish and the updater are those of
        /// <see cref="Common"/>.
        /// </summary>
        public static class PastorMessage
        {
            /// <summary>The message (nvarchar(max)).</summary>
            public const string Message = "@Message";
        }

        /// <summary>
        /// Parameters of AnnouncementController's procedure (Parish.usp_Announcement_Manage) that no other controller uses; the parish, the role, the identifier
        /// and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class Announcement
        {
            /// <summary>The title (nvarchar(200)).</summary>
            public const string Title = "@Title";

            /// <summary>The content (nvarchar(max)).</summary>
            public const string Content = "@Content";

            /// <summary>The first day the announcement is shown (date).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day the announcement is shown (date), or NULL.</summary>
            public const string DateTo = "@DateTo";

            /// <summary>The audience: a table-valued parameter of dbo.AnnouncementAudienceType (empty for the actions that do not use it).</summary>
            public const string Audiences = "@Audiences";

            /// <summary>The first day of the list filter (date), or NULL for the current announcements.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day of the list filter (date), or NULL for the current announcements.</summary>
            public const string ToDate = "@ToDate";
        }

        /// <summary>
        /// Parameters of ConnectCardController's procedure (Parish.usp_ConnectCard_Manage) that no other controller uses; the parish, the role, the identifier,
        /// the name and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class ConnectCard
        {
            /// <summary>The card type (tinyint): the type of an add, or the list filter (NULL for every type).</summary>
            public const string TypeId = "@TypeId";

            /// <summary>The first day the card is shown (date).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day the card is shown (date).</summary>
            public const string DateTo = "@DateTo";

            /// <summary>The link of a Link Card (nvarchar(250)), or NULL.</summary>
            public const string Link = "@Link";

            /// <summary>The content of a Page or Quote Card (nvarchar(max)), or NULL.</summary>
            public const string Content = "@Content";

            /// <summary>The footer of a Quote Card (nvarchar(50)), or NULL.</summary>
            public const string Footer = "@Footer";

            /// <summary>The client's file name of a new background (nvarchar(255)), or NULL.</summary>
            public const string BackgroundOriginalName = "@BackgroundOriginalName";

            /// <summary>The file name the server chose for a new background (nvarchar(100)), or NULL to keep the current one.</summary>
            public const string BackgroundStoredName = "@BackgroundStoredName";

            /// <summary>1 to remove the current background on an update.</summary>
            public const string RemoveBackground = "@RemoveBackground";

            /// <summary>The roles the card is shown to: a table-valued parameter of Parish.ConnectCardAudienceType (empty for the actions that do not use it).</summary>
            public const string Audiences = "@Audiences";

            /// <summary>The gallery image (Parish.ConnectCardImage.Id) read or removed.</summary>
            public const string ImageId = "@ImageId";

            /// <summary>The client's file name of a gallery image (nvarchar(255)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The file name the server chose for a gallery image (nvarchar(100)).</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The size of a gallery image in bytes (int).</summary>
            public const string SizeBytes = "@SizeBytes";
        }

        /// <summary>
        /// Parameters of StoreCategoryController's procedure (Parish.usp_StoreCategory_Manage) that no other controller uses; the parish, the identifier, the name
        /// and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreCategory
        {
            /// <summary>The description of a category (nvarchar(500)), or NULL.</summary>
            public const string Description = "@Description";

            /// <summary>The position of a category on the page (smallint, 1 to 999), or NULL.</summary>
            public const string DisplayOrder = "@DisplayOrder";

            /// <summary>1 when the category is in use (shown to the members).</summary>
            public const string IsInUse = "@IsInUse";
        }

        /// <summary>
        /// Parameters of StoreUnitController's procedure (Parish.usp_StoreUnit_Manage) that no other controller uses; the parish, the identifier, the name and the paging
        /// are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreUnit
        {
            /// <summary>1 when the unit can be chosen on the item form.</summary>
            public const string IsActive = "@IsActive";
        }

        /// <summary>
        /// Parameters of StoreItemController's procedure (Parish.usp_StoreItem_Manage) that the member catalogue does not use; the parish, the identifier, the name,
        /// the item code (Common.Code), the category, the availability, the photo and the paging are those of <see cref="Common"/>, the caller is
        /// <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreItem
        {
            /// <summary>The short description (nvarchar(250)), or NULL.</summary>
            public const string ShortDescription = "@ShortDescription";

            /// <summary>The full description (nvarchar(2000)), or NULL.</summary>
            public const string FullDescription = "@FullDescription";

            /// <summary>The quantity available (int), or the adjustment of a quantity change.</summary>
            public const string Quantity = "@Quantity";

            /// <summary>The unit of an item (int: a system unit or a unit of the parish), or NULL.</summary>
            public const string UnitId = "@UnitId";

            /// <summary>The low stock level (int), or NULL.</summary>
            public const string LowStockLevel = "@LowStockLevel";

            /// <summary>The price (decimal(9, 2)), or NULL.</summary>
            public const string Price = "@Price";

            /// <summary>The note of the price (nvarchar(50)), or NULL.</summary>
            public const string PriceNote = "@PriceNote";

            /// <summary>1 when the item is featured.</summary>
            public const string IsFeatured = "@IsFeatured";

            /// <summary>The last day of the New tag (date), or NULL.</summary>
            public const string NewUntil = "@NewUntil";

            /// <summary>The note for the office (nvarchar(1000)), or NULL.</summary>
            public const string NotesForOffice = "@NotesForOffice";

            /// <summary>The publish status (tinyint): the status of an add (Draft or Published), or the list filter (NULL for every status but Archived).</summary>
            public const string PublishStatus = "@PublishStatus";

            /// <summary>The row version of the item as the form read it (bigint).</summary>
            public const string RowVersion = "@RowVersion";

            /// <summary>The reason written to the history of a quantity change (nvarchar(100)), or NULL.</summary>
            public const string Reason = "@Reason";

            /// <summary>1 when the quantity is an adjustment added to the current one.</summary>
            public const string IsAdjustment = "@IsAdjustment";

            /// <summary>The status operation: 1 Publish, 2 Unpublish, 3 Archive, 4 Restore, 5 Feature, 6 Unfeature (tinyint).</summary>
            public const string Operation = "@Operation";

            /// <summary>The items of a status change: a table-valued parameter of Parish.StoreIdType (empty for the other actions).</summary>
            public const string Ids = "@Ids";

            /// <summary>The rows of the quantity grid: a table-valued parameter of Parish.StoreQuantityType (empty for the other actions).</summary>
            public const string Quantities = "@Quantities";

            /// <summary>The client's file name of a photo (nvarchar(255)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The file name the server chose for a photo (nvarchar(100)).</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The size of a photo in bytes (int).</summary>
            public const string SizeBytes = "@SizeBytes";

            /// <summary>1 to list only the featured items.</summary>
            public const string FeaturedOnly = "@FeaturedOnly";

            /// <summary>1 to list only the items not updated within the store's Stale After days.</summary>
            public const string StaleOnly = "@StaleOnly";
        }

        /// <summary>
        /// Parameters of StoreInventoryController's procedure (Parish.usp_StoreInventory_Manage); the parish, the category (<see cref="Common.CategoryId"/>), the availability
        /// (<see cref="Common.AvailabilityId"/>), the search and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreInventory
        {
            /// <summary>The item of a stock movement, or the item filter (int).</summary>
            public const string ItemId = "@ItemId";

            /// <summary>The quantity of a Stock In or a Stock Out (int, positive).</summary>
            public const string Quantity = "@Quantity";

            /// <summary>The counted quantity of an adjustment (int, 0 to 99,999).</summary>
            public const string CountedQuantity = "@CountedQuantity";

            /// <summary>The source of a Stock In: 1 Purchase, 2 Donation (tinyint).</summary>
            public const string SourceType = "@SourceType";

            /// <summary>The reason code of a Stock Out: 1 Damage, 2 Loss, 3 Internal Use, 4 Free Distribution (tinyint).</summary>
            public const string ReasonCode = "@ReasonCode";

            /// <summary>The reason of an adjustment or a reversal (nvarchar(250)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The reference of a movement (nvarchar(100)).</summary>
            public const string Reference = "@Reference";

            /// <summary>The notes of a movement (nvarchar(500)).</summary>
            public const string Notes = "@Notes";

            /// <summary>The parish-local day of a movement (date), or NULL for today.</summary>
            public const string MovementDate = "@MovementDate";

            /// <summary>The movement a reversal undoes (bigint).</summary>
            public const string LinkedMovementId = "@LinkedMovementId";

            /// <summary>The key of one submission (nvarchar(64)): a repeated key posts nothing twice.</summary>
            public const string IdempotencyKey = "@IdempotencyKey";

            /// <summary>The rows of the Stock In grid: a table-valued parameter of Parish.StoreStockInType.</summary>
            public const string Rows = "@Rows";

            /// <summary>The rows of a bulk adjustment: a table-valued parameter of Parish.StoreAdjustmentType (empty for the other actions).</summary>
            public const string Adjustments = "@Adjustments";

            /// <summary>The movement type filter of the history (tinyint), or NULL.</summary>
            public const string MovementType = "@MovementType";

            /// <summary>The first day of the history or report filter (date), or NULL.</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of the history or report filter (date), or NULL.</summary>
            public const string DateTo = "@DateTo";
        }

        /// <summary>
        /// Parameters of StoreSettingController's procedure (Parish.usp_StoreSetting_Manage) that no other controller uses; the parish is
        /// <see cref="Common.ParishId"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreSetting
        {
            /// <summary>1 when the members see the store.</summary>
            public const string IsEnabled = "@IsEnabled";

            /// <summary>The store name (nvarchar(100)).</summary>
            public const string StoreName = "@StoreName";

            /// <summary>The about text (nvarchar(1000)), or NULL.</summary>
            public const string About = "@About";

            /// <summary>The location (nvarchar(250)), or NULL.</summary>
            public const string Location = "@Location";

            /// <summary>The map link (nvarchar(250)), or NULL.</summary>
            public const string MapLink = "@MapLink";

            /// <summary>The contact phone (nvarchar(30)), or NULL.</summary>
            public const string ContactPhone = "@ContactPhone";

            /// <summary>The contact e-mail address (nvarchar(150)), or NULL.</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>The note under the hours (nvarchar(250)), or NULL.</summary>
            public const string HoursNote = "@HoursNote";

            /// <summary>The temporary notice (nvarchar(250)), or NULL.</summary>
            public const string NoticeText = "@NoticeText";

            /// <summary>The first day of the notice (date), or NULL.</summary>
            public const string NoticeFrom = "@NoticeFrom";

            /// <summary>The last day of the notice (date), or NULL.</summary>
            public const string NoticeTo = "@NoticeTo";

            /// <summary>1 when the members see the prices.</summary>
            public const string ShowPrices = "@ShowPrices";

            /// <summary>The currency code of the prices (nchar(3)), or NULL.</summary>
            public const string Currency = "@Currency";

            /// <summary>1 when the members see the exact quantity.</summary>
            public const string ShowQuantity = "@ShowQuantity";

            /// <summary>The days after which an item not updated gets the stale hint (smallint).</summary>
            public const string StaleAfterDays = "@StaleAfterDays";

            /// <summary>The store's default low stock level (int, 0 to 99,998), or NULL for none.</summary>
            public const string DefaultLowStock = "@DefaultLowStock";

            /// <summary>The opening hours: a table-valued parameter of Parish.StoreHourType (empty for the get).</summary>
            public const string Hours = "@Hours";
        }

        /// <summary>
        /// Parameters of the blog and forum controllers' procedures (Parish.usp_Post_Manage, Parish.usp_PostComment_Manage and Parish.usp_PostReaction_Manage)
        /// that no other controller uses; the parish, the role, the identifier, the status and the paging are those of <see cref="Common"/>, the caller is
        /// <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class Post
        {
            /// <summary>The kind of the post (tinyint): 1 blog, 2 forum; the controller's.</summary>
            public const string Kind = "@Kind";

            /// <summary>The title of a post (nvarchar(100)).</summary>
            public const string Title = "@Title";

            /// <summary>The date of a post (date).</summary>
            public const string PostDate = "@PostDate";

            /// <summary>The content of a post (nvarchar(max)).</summary>
            public const string Content = "@Content";

            /// <summary>The media link of a post (nvarchar(250)), or NULL.</summary>
            public const string MediaLink = "@MediaLink";

            /// <summary>The category of a post (Parish.PostCategory.Id), or the list filter (NULL for every category).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>The client's file name of a new image (nvarchar(255)), or NULL.</summary>
            public const string ImageOriginalName = "@ImageOriginalName";

            /// <summary>The file name the server chose for a new image (nvarchar(100)), or NULL to keep the current one.</summary>
            public const string ImageStoredName = "@ImageStoredName";

            /// <summary>1 to remove the current image on an update.</summary>
            public const string RemoveImage = "@RemoveImage";

            /// <summary>The tags of a post: a table-valued parameter of Parish.PostTagType (sent by the add and the update only).</summary>
            public const string Tags = "@Tags";

            /// <summary>The tag the list is filtered by (Parish.PostTag.Id), or NULL for every tag.</summary>
            public const string TagId = "@TagId";

            /// <summary>The post a comment is added to or a reaction is about (Parish.Post.Id).</summary>
            public const string PostId = "@PostId";

            /// <summary>The text of a comment (nvarchar(500)).</summary>
            public const string Comment = "@Comment";

            /// <summary>1 for a like, 0 for a dislike.</summary>
            public const string IsLike = "@IsLike";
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
        /// Parameters of the SurveyController procedures (Parish.usp_Survey_Manage, Parish.usp_SurveyQuestion_Manage) that no other controller uses.
        /// </summary>
        public static class Survey
        {
            /// <summary>The description of a survey (nvarchar(500)).</summary>
            public const string Description = "@Description";

            /// <summary>The survey a question belongs to (Parish.Survey.Id).</summary>
            public const string SurveyId = "@SurveyId";

            /// <summary>The question text (nvarchar(200)).</summary>
            public const string QuestionText = "@QuestionText";

            /// <summary>The field type (tinyint: 1 Text, 2 Single Choice, 3 Multiple Choice).</summary>
            public const string FieldType = "@FieldType";

            /// <summary>1 when an answer is required.</summary>
            public const string IsRequired = "@IsRequired";

            /// <summary>The order of the question within the survey, or NULL for the next one.</summary>
            public const string SortOrder = "@SortOrder";

            /// <summary>The options of a question: a table-valued parameter of Parish.SurveyOptionType (sent by the add and the update only).</summary>
            public const string Options = "@Options";

            /// <summary>The question whose text answers are read (Parish.SurveyQuestion.Id; Parish.usp_SurveyResponse_Manage ActionId 5).</summary>
            public const string QuestionId = "@QuestionId";
        }

        /// <summary>
        /// Parameters of the AuditReportController procedure (Parish.usp_AuditReport_Yearly) that no other controller uses.
        /// </summary>
        public static class AuditReport
        {
            /// <summary>The first year of the report.</summary>
            public const string FromYear = "@FromYear";

            /// <summary>The last year of the report.</summary>
            public const string ToYear = "@ToYear";

            /// <summary>The category counted (0 all, 1 families, 2 baptisms, 3 confirmations, 4 matrimonies).</summary>
            public const string Category = "@Category";
        }

        /// <summary>
        /// Parameters of the report procedures (Parish.usp_Report_Member, Parish.usp_Report_Directory, Parish.usp_Report_FamilyStatistics,
        /// Parish.usp_Report_Ministry) that no other controller uses; the gender and the marital status are <see cref="Member.Gender"/> and
        /// <see cref="Member.MaritalStatus"/>, the family is <see cref="Common.FamilyId"/>, the ministry kind and the ministry are <see cref="Ministry.Kind"/> and
        /// <see cref="Ministry.MinistryId"/>.
        /// </summary>
        public static class Report
        {
            /// <summary>The first day of the report range (date), or NULL.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day of the report range (date), or NULL.</summary>
            public const string ToDate = "@ToDate";

            /// <summary>The first date of birth of the parish member report, or NULL.</summary>
            public const string BirthFromDate = "@BirthFromDate";

            /// <summary>The last date of birth of the parish member report, or NULL.</summary>
            public const string BirthToDate = "@BirthToDate";

            /// <summary>The directory type: 1 active members, 2 inactive members, 3 religious men, 4 religious women, 5 clergy, 6 families.</summary>
            public const string DirectoryType = "@DirectoryType";

            /// <summary>The year of the family statistics.</summary>
            public const string Year = "@Year";

            /// <summary>The church of the family statistics: NULL all, the parish's own id its families without a mission parish, a mission parish id its families.</summary>
            public const string ChurchId = "@ChurchId";

            /// <summary>Who gets a mailing label: 1 families, 2 members, 3 staff, 4 clergy, 5 religious men, 6 religious women.</summary>
            public const string Target = "@Target";

            /// <summary>What a mailing label says: 1 to 5 (the legacy formats).</summary>
            public const string Format = "@Format";

            /// <summary>The most rows the caller accepts (the procedure answers at most one more).</summary>
            public const string MaxRows = "@MaxRows";
        }

        /// <summary>
        /// Parameters of the custom report procedures.
        /// </summary>
        public static class CustomReport
        {
            /// <summary>The report type: 1 Member, 2 Staff, 3 Family, 6 Religious Men, 7 Religious Women.</summary>
            public const string ReportType = "@ReportType";

            /// <summary>The description of a report.</summary>
            public const string Description = "@Description";

            /// <summary>The chosen columns (table type Parish.CustomReportColumnType).</summary>
            public const string Columns = "@Columns";
        }

        /// <summary>
        /// Parameters of the SurveyResponseController procedure (Parish.usp_SurveyResponse_Manage) that no other controller uses; the survey is
        /// <see cref="Survey.SurveyId"/>.
        /// </summary>
        public static class SurveyResponse
        {
            /// <summary>The answers of one response: a table-valued parameter of Parish.SurveyAnswerType (sent by the save only).</summary>
            public const string Answers = "@Answers";
        }

        /// <summary>
        /// Parameters of the one procedure of the physical sales (Parish.usp_StoreSale_Manage) shared by StoreSaleController, StoreSaleSettingController, StoreReturnController and
        /// StoreSalesReportController (Phase B, script 582). The parish (<see cref="Common.ParishId"/>), the role (<see cref="Common.RoleId"/>), the category (<see cref="Common.CategoryId"/>),
        /// the search and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreSale
        {
            /// <summary>The member of a sale, or the member filter (int).</summary>
            public const string MemberId = "@MemberId";

            /// <summary>The name of a walk-in customer (nvarchar(150)).</summary>
            public const string CustomerName = "@CustomerName";

            /// <summary>The discount type of a sale: 1 percent, 2 amount (tinyint).</summary>
            public const string DiscountType = "@DiscountType";

            /// <summary>The discount value of a sale: the percent or the amount (decimal(18, 2)).</summary>
            public const string DiscountValue = "@DiscountValue";

            /// <summary>The notes of a sale or of a return (nvarchar(500)).</summary>
            public const string Notes = "@Notes";

            /// <summary>The key of the submission of a sale or a return (nvarchar(64)).</summary>
            public const string IdempotencyKey = "@IdempotencyKey";

            /// <summary>The lines of a sale (Parish.StoreSaleLineType).</summary>
            public const string Lines = "@Lines";

            /// <summary>The payments of a sale (Parish.StoreSalePaymentType).</summary>
            public const string Payments = "@Payments";

            /// <summary>The sale to read or to return from (bigint).</summary>
            public const string SaleId = "@SaleId";

            /// <summary>The receipt number to look a sale up by (nvarchar(30)).</summary>
            public const string ReceiptNumber = "@ReceiptNumber";

            /// <summary>The first day of a list or report (date).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of a list or report (date).</summary>
            public const string DateTo = "@DateTo";

            /// <summary>The payment method filter: 1 Cash, 2 Card, 3 Check, 4 Other (tinyint).</summary>
            public const string PaymentMethod = "@PaymentMethod";

            /// <summary>The sale status filter: 1 Completed, 2 Partially Returned, 3 Fully Returned (tinyint).</summary>
            public const string SaleStatus = "@SaleStatus";

            /// <summary>The reason of a return (nvarchar(250)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The refund method of a return: 1 Cash, 2 Card, 3 Check, 4 Other (tinyint).</summary>
            public const string RefundMethod = "@RefundMethod";

            /// <summary>The lines of a return (Parish.StoreReturnLineType).</summary>
            public const string ReturnLines = "@ReturnLines";

            /// <summary>The return to read (bigint).</summary>
            public const string ReturnId = "@ReturnId";

            /// <summary>The tax rate of the store in percent (decimal(5, 2)).</summary>
            public const string TaxRate = "@TaxRate";

            /// <summary>The prefix of the receipt numbers (nvarchar(10)).</summary>
            public const string ReceiptPrefix = "@ReceiptPrefix";

            /// <summary>The footer text of a receipt (nvarchar(250)).</summary>
            public const string ReceiptFooter = "@ReceiptFooter";

            /// <summary>The days after a sale in which a return is accepted, or null for no limit (int).</summary>
            public const string ReturnPeriodDays = "@ReturnPeriodDays";

            /// <summary>The highest discount in percent a user other than Admin and Pastor may give (decimal(5, 2)).</summary>
            public const string StaffMaxDiscountPercent = "@StaffMaxDiscountPercent";
        }

        /// <summary>
        /// Parameters of the two procedures of the Virtual Store orders (Parish.usp_StoreShop_Manage for the member and Parish.usp_StoreOrder_Manage for the parish office, Phase C,
        /// script 585) shared by StoreShopController, StoreOrderController and StoreOrderSettingController. The parish (<see cref="Common.ParishId"/>), the search and the paging are those of
        /// <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>; the notes, the submission key, the reason, the payments, the member, the sale, the receipt number and
        /// the days are those of <see cref="StoreSale"/>.
        /// </summary>
        public static class StoreOrder
        {
            /// <summary>The item of a cart line (int).</summary>
            public const string ItemId = "@ItemId";

            /// <summary>The quantity of a cart line, 0 removes the line (int).</summary>
            public const string Quantity = "@Quantity";

            /// <summary>The order to read, change or cancel (bigint).</summary>
            public const string OrderId = "@OrderId";

            /// <summary>The order status filter: 1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled (tinyint).</summary>
            public const string OrderStatus = "@OrderStatus";

            /// <summary>The status an order is moved to: 2 Confirmed, 3 Packed or 4 Ready For Pickup (tinyint).</summary>
            public const string ToStatus = "@ToStatus";

            /// <summary>The orders that expire within this many hours (int).</summary>
            public const string ExpiringHours = "@ExpiringHours";

            /// <summary>The note written in the status history of an order (nvarchar(250)).</summary>
            public const string Note = "@Note";

            /// <summary>The hours added to the hold of an order (int).</summary>
            public const string Hours = "@Hours";

            /// <summary>Whether members may place orders (bit).</summary>
            public const string OrderingEnabled = "@OrderingEnabled";

            /// <summary>The hours an order is held (int).</summary>
            public const string ReservationHours = "@ReservationHours";

            /// <summary>The most open orders a member may have (int).</summary>
            public const string MaxOpenOrdersPerMember = "@MaxOpenOrdersPerMember";

            /// <summary>The most lines an order may have (int).</summary>
            public const string MaxLinesPerOrder = "@MaxLinesPerOrder";

            /// <summary>The pickup instructions shown to members (nvarchar(500)).</summary>
            public const string PickupInstructions = "@PickupInstructions";

            /// <summary>The most orders the expiry job closes in one call (int).</summary>
            public const string Batch = "@Batch";

            /// <summary>The notifications written to the members after an order change: a JSON array (nvarchar(max)), used with QueryText.StoreOrderNotificationInsert.</summary>
            public const string Notifications = "@Notifications";

            /// <summary>Whether delivery is on (bit; the order procedure takes it with the order settings, Phase E).</summary>
            public const string DeliveryEnabled = "@DeliveryEnabled";

            /// <summary>Whether cash on delivery is allowed (bit).</summary>
            public const string AllowCashOnDelivery = "@AllowCashOnDelivery";

            /// <summary>The note shown to members about delivery (nvarchar(500)).</summary>
            public const string DeliveryNote = "@DeliveryNote";
        }

        /// <summary>
        /// Parameters of the member side of the delivery (Parish.usp_StoreShop_Manage, Phase E, script 591) used by StoreShopController only: the fulfilment type and the delivery
        /// address of an order, and the ZIP code the fee is asked for. The address lines and the city are those of <see cref="Common"/>.
        /// </summary>
        public static class StoreShop
        {
            /// <summary>The fulfilment type of an order: 1 Pickup, 2 Delivery (tinyint).</summary>
            public const string FulfilmentType = "@FulfilmentType";

            /// <summary>The name of the person who receives a delivery (nvarchar(100)).</summary>
            public const string RecipientName = "@RecipientName";

            /// <summary>The phone number of a delivery (nvarchar(30)).</summary>
            public const string Phone = "@Phone";

            /// <summary>The state of a delivery address (nvarchar(50)).</summary>
            public const string State = "@State";

            /// <summary>The ZIP code of a delivery address, or the ZIP code a fee is asked for (nvarchar(10)).</summary>
            public const string Zip = "@Zip";

            /// <summary>The delivery instructions of the member (nvarchar(300)).</summary>
            public const string Instructions = "@Instructions";
        }

        /// <summary>
        /// Parameters of the delivery procedure (Parish.usp_StoreDelivery_Manage, Phase E, script 590) used by StoreDeliveryController only. The parish (<see cref="Common.ParishId"/>),
        /// the zone name (<see cref="Common.Name"/>), the active flag (<see cref="Common.IsActive"/>), the search and the paging are those of <see cref="Common"/>; the order, its status
        /// and the note are those of <see cref="StoreOrder"/>; the days, the reason, the submission key and the payments are those of <see cref="StoreSale"/>; the caller is
        /// <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StoreDelivery
        {
            /// <summary>The delivery zone to read, save or delete, or the zone filter (int).</summary>
            public const string ZoneId = "@ZoneId";

            /// <summary>The comma-separated ZIP prefixes of a zone (nvarchar(200)).</summary>
            public const string ZipPrefixes = "@ZipPrefixes";

            /// <summary>The delivery fee of a zone (decimal(10, 2)).</summary>
            public const string Fee = "@Fee";

            /// <summary>The item subtotal from which a zone delivers free, or null (decimal(10, 2)).</summary>
            public const string FreeAbove = "@FreeAbove";

            /// <summary>The carrier of a shipment (nvarchar(60)).</summary>
            public const string Carrier = "@Carrier";

            /// <summary>The tracking number of a shipment (nvarchar(80)).</summary>
            public const string TrackingNumber = "@TrackingNumber";

            /// <summary>The damaged items of a return to the parish (Parish.StoreDeliveryDamagedType).</summary>
            public const string Damaged = "@Damaged";

            /// <summary>The column name of the table type Parish.StoreDeliveryDamagedType (a table column, not a SQL parameter: no at sign).</summary>
            public const string DamagedItemColumn = "ItemId";
        }

        /// <summary>
        /// Parameters of the online payment procedure (Parish.usp_StorePayment_Manage, Phase D, script 595 and 598) used by the payment controllers and the payment job. The
        /// parish (<see cref="Common.ParishId"/>), the paging and the search are those of <see cref="Common"/>; the order (<see cref="StoreOrder.OrderId"/>), the batch
        /// (<see cref="StoreOrder.Batch"/>), the submission key, the reason, the return and the days are those of <see cref="StoreSale"/>; the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class StorePayment
        {
            /// <summary>The payment attempt (the gateway PaymentId, int).</summary>
            public const string AttemptId = "@AttemptId";

            /// <summary>The refund (bigint).</summary>
            public const string RefundId = "@RefundId";

            /// <summary>Whether online payment is on (bit).</summary>
            public const string OnlinePaymentEnabled = "@OnlinePaymentEnabled";

            /// <summary>Whether pay at pickup is allowed (bit).</summary>
            public const string AllowPayAtPickup = "@AllowPayAtPickup";

            /// <summary>The minutes an unpaid online order is held (int).</summary>
            public const string PaymentHoldMinutes = "@PaymentHoldMinutes";

            /// <summary>The organisation id at the provider (int).</summary>
            public const string ProviderOrganizationId = "@ProviderOrganizationId";

            /// <summary>The merchant key, written once and never read back (nvarchar(200)).</summary>
            public const string OrgKey = "@OrgKey";

            /// <summary>The passphrase the merchant key is encrypted with (nvarchar(200), a secret of the settings, never a request value).</summary>
            public const string EncryptionKey = "@EncryptionKey";

            /// <summary>Whether the provider activated the account (bit).</summary>
            public const string IsCardEnabled = "@IsCardEnabled";

            /// <summary>The Application Key of the parish's store product at MattMoney (write-only).</summary>
            public const string AppKey = "@AppKey";

            /// <summary>Whether the account takes bank accounts (eCheck).</summary>
            public const string IsAchEnabled = "@IsAchEnabled";

            /// <summary>The payment method of an attempt: 1 Card, 2 eCheck (tinyint).</summary>
            public const string MethodType = "@MethodType";

            /// <summary>The card type: 1 American Express, 2 Discover, 3 MasterCard, 4 Visa (tinyint).</summary>
            public const string CardType = "@CardType";

            /// <summary>The last 4 digits of the card or account (char(4)); the full number is never stored.</summary>
            public const string Last4 = "@Last4";

            /// <summary>The card expiry month (tinyint).</summary>
            public const string ExpirationMonth = "@ExpirationMonth";

            /// <summary>The card expiry year (smallint).</summary>
            public const string ExpirationYear = "@ExpirationYear";

            /// <summary>The bank account holder type: 0 Personal, 1 Business (tinyint).</summary>
            public const string AchHolderType = "@AchHolderType";

            /// <summary>The holder's first name (nvarchar(32)).</summary>
            public const string HolderFirstName = "@HolderFirstName";

            /// <summary>The holder's last name (nvarchar(32)).</summary>
            public const string HolderLastName = "@HolderLastName";

            /// <summary>MattMoney's token of the stored account (varchar(25)).</summary>
            public const string Token = "@Token";

            /// <summary>MattMoney's second token (varchar(25)).</summary>
            public const string TokenSf = "@TokenSf";

            /// <summary>MattMoney's fuzeID of the sale (bigint).</summary>
            public const string FuzeId = "@FuzeId";

            /// <summary>Whether the call comes from the provider's settings push (bit).</summary>
            public const string FromProvider = "@FromProvider";

            /// <summary>The time the hosted page stops working (datetime2(3)).</summary>
            public const string PageExpiresAt = "@PageExpiresAt";

            /// <summary>The reference of the payment at the provider (nvarchar(100)).</summary>
            public const string GatewayReference = "@GatewayReference";

            /// <summary>The status of a provider event, 0 to 7 (tinyint).</summary>
            public const string GatewayStatus = "@GatewayStatus";

            /// <summary>The provider's event key, or null (nvarchar(100)).</summary>
            public const string EventKey = "@EventKey";

            /// <summary>The SHA-256 of the raw body of a callback (binary(32)).</summary>
            public const string BodyHash = "@BodyHash";

            /// <summary>The amount a provider event or a refund names (decimal(18, 2)).</summary>
            public const string Amount = "@Amount";

            /// <summary>The fixed failure code (tinyint).</summary>
            public const string FailureCode = "@FailureCode";

            /// <summary>The status a refund result records (tinyint).</summary>
            public const string RefundStatus = "@RefundStatus";

            /// <summary>The reference of a refund at the provider (nvarchar(100)).</summary>
            public const string GatewayRefundReference = "@GatewayRefundReference";

            /// <summary>Whether the refund is created Manual Pending because the gateway has no refund call (bit).</summary>
            public const string ManualOnly = "@ManualOnly";

            /// <summary>The attempt status filter of the queue (tinyint).</summary>
            public const string AttemptStatus = "@AttemptStatus";

            /// <summary>The payment mode of a placed order: 1 Pay At Handover, 2 Pay Online (tinyint).</summary>
            public const string PaymentMode = "@PaymentMode";
        }

        /// <summary>
        /// Parameters of the ClusterDashboardController procedure (Parish.usp_ClusterDashboard_Get, script 856) that no other controller uses.
        /// </summary>
        public static class ClusterDashboard
        {
            /// <summary>The parish the figures are narrowed to, or NULL / 0 for every parish of the cluster.</summary>
            public const string FilterParishId = "@FilterParishId";

            /// <summary>The first day of the period of the sacrament and request counts (date).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of the period of the sacrament and request counts (date).</summary>
            public const string DateTo = "@DateTo";
        }

        /// <summary>
        /// Parameters of the CommunityDirectoryController procedure (Parish.usp_CommunityDirectory_Get, script 860) that no other controller uses.
        /// </summary>
        public static class CommunityDirectory
        {
            /// <summary>The ministry kind of action 4 (1 association, 2 council, 4 community).</summary>
            public const string Kind = "@Kind";

            /// <summary>The first letter of the family names of action 2 (nchar(1)).</summary>
            public const string Letter = "@Letter";

            /// <summary>Whether the household is listed in the member directory (Parish.usp_FamilyDirectoryListing_Manage action 2).</summary>
            public const string IsListed = "@IsListed";

            /// <summary>Whether the first names of the children are shown.</summary>
            public const string ShowChildren = "@ShowChildren";

            /// <summary>Whether the home phone is shown.</summary>
            public const string ShowPhone = "@ShowPhone";

            /// <summary>Whether the family e-mail is shown.</summary>
            public const string ShowEmail = "@ShowEmail";

            /// <summary>Whether the street address is shown.</summary>
            public const string ShowAddress = "@ShowAddress";

            /// <summary>Whether the ministries of the household are shown.</summary>
            public const string ShowMinistries = "@ShowMinistries";

            /// <summary>Whether other users may send the household portal messages.</summary>
            public const string AllowMessages = "@AllowMessages";

            /// <summary>The topic of a "Who to contact for..." row (Parish.usp_DirectoryContact_Manage, script 868).</summary>
            public const string Topic = "@Topic";

            /// <summary>The person, office or ministry to contact for the topic.</summary>
            public const string ContactName = "@ContactName";

            /// <summary>The phone number or extension of the contact.</summary>
            public const string Phone = "@Phone";

            /// <summary>The priest or staff member a Message icon of the topic writes to.</summary>
            public const string MessageUserId = "@MessageUserId";

            /// <summary>The display order of the topic (0 to 999).</summary>
            public const string SortOrder = "@SortOrder";
        }

        /// <summary>
        /// Parameters of the ParishController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class Parish
        {
        }

        /// <summary>
        /// Parameters of the PrayerWallController procedure (Parish.usp_PrayerWall_Manage) that no other controller uses; the caller is `Authentication.UserId`, the
        /// category is `Common.Category`, the audience is `Common.Audience`.
        /// </summary>
        public static class PrayerWall
        {
            /// <summary>Who the prayer is for (nvarchar(150)).</summary>
            public const string PrayFor = "@PrayFor";

            /// <summary>The intention text (nvarchar(400), optional).</summary>
            public const string Intention = "@Intention";

            /// <summary>The name the wall shows for the request (nvarchar(100), optional).</summary>
            public const string PostedAs = "@PostedAs";

            /// <summary>Whether the wall shows the request as anonymous (bit).</summary>
            public const string IsAnonymous = "@IsAnonymous";

            /// <summary>Whether the request is included in the Prayers of the Faithful on Sunday (bit).</summary>
            public const string IncludeInPrayersOfFaithful = "@IncludeInPrayersOfFaithful";
        }

        /// <summary>
        /// Parameters of the NovenaController procedure (Parish.usp_Novena_Manage) that no other controller uses; the novena is `Common.Id`, the caller is `Authentication.UserId`.
        /// </summary>
        public static class Novena
        {
            /// <summary>The day of the novena to check off (int, 1 to the number of days).</summary>
            public const string DayNo = "@DayNo";

            /// <summary>The time of day of the reminder (time(0), optional).</summary>
            public const string ReminderTime = "@ReminderTime";

            /// <summary>The intention of the member for the novena (nvarchar(200)).</summary>
            public const string Intention = "@Intention";
        }

        /// <summary>
        /// Parameters of the ReadingController procedures (Parish.usp_Reading_Get, Parish.usp_Reading_SaveFeed) that no other controller uses; the parish is `Common.ParishId`.
        /// </summary>
        public static class Reading
        {
            /// <summary>The date of the readings (date; NULL = today).</summary>
            public const string ReadingDate = "@ReadingDate";

            /// <summary>The liturgical day of the readings (nvarchar(255)).</summary>
            public const string Title = "@Title";

            /// <summary>The translation of the texts (nvarchar(100)).</summary>
            public const string Translation = "@Translation";

            /// <summary>The address of the USCCB page the day was copied from (nvarchar(300)).</summary>
            public const string SourceUrl = "@SourceUrl";

            /// <summary>The sections of the day as a JSON array of kind, reference, summary and text (nvarchar(max)).</summary>
            public const string SectionsJson = "@SectionsJson";
        }

        /// <summary>
        /// Parameters of the ReadingPlanController procedure (Parish.usp_ReadingPlan_Manage) that no other controller uses; the plan is `Common.Id`, the caller is `Authentication.UserId`.
        /// </summary>
        public static class ReadingPlan
        {
            /// <summary>The position of the passage in the plan (int, 1 to the number of passages).</summary>
            public const string Position = "@Position";
        }

        /// <summary>
        /// Parameters of the CandleController procedure (Parish.usp_Candle_Manage) that no other controller uses; the caller is `Authentication.UserId`.
        /// </summary>
        public static class Candle
        {
            /// <summary>The private intention of the member for the candle (nvarchar(300), optional).</summary>
            public const string Intention = "@Intention";
        }

        /// <summary>
        /// Parameters of the LivestreamEventController procedure (Parish.usp_LivestreamEvent_Manage) that no other controller uses; the paging, the title and the audit user are common.
        /// </summary>
        public static class LivestreamEvent
        {
            /// <summary>The presider (nvarchar(100)).</summary>
            public const string Presider = "@Presider";

            /// <summary>The start of the broadcast (datetime2(0), UTC).</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The end of the broadcast (datetime2(0), UTC).</summary>
            public const string EndsAt = "@EndsAt";

            /// <summary>The address of the live stream (nvarchar(500)).</summary>
            public const string StreamUrl = "@StreamUrl";

            /// <summary>The address of the replay (nvarchar(500)).</summary>
            public const string ReplayUrl = "@ReplayUrl";
        }

        /// <summary>
        /// Parameters of the ParishVideoController procedure (Parish.usp_ParishVideo_Manage) that no other controller uses; the paging, the title and the audit user are common.
        /// </summary>
        public static class ParishVideo
        {
            /// <summary>The line under a homily (nvarchar(200)).</summary>
            public const string Subtitle = "@Subtitle";

            /// <summary>The length in seconds (int).</summary>
            public const string DurationSeconds = "@DurationSeconds";

            /// <summary>The address of the video (nvarchar(500)).</summary>
            public const string VideoUrl = "@VideoUrl";

            /// <summary>The date the video was published (date).</summary>
            public const string PublishedOn = "@PublishedOn";
        }

        /// <summary>
        /// Parameters of the AdorationHourController procedure (Parish.usp_AdorationHour_Manage) that no other controller uses; the day is `Adoration.DayDate`.
        /// </summary>
        public static class AdorationHour
        {
            /// <summary>The first hour of the day the hour or the range starts at (int, 0 to 23).</summary>
            public const string StartHour = "@StartHour";

            /// <summary>The last hour of a range to add (int, 0 to 23, optional).</summary>
            public const string EndHour = "@EndHour";

            /// <summary>The place of the adoration (nvarchar(100)).</summary>
            public const string Location = "@Location";
        }

        /// <summary>
        /// Parameters of the JournalController procedure (Parish.usp_PrayerJournal_Manage) that no other controller uses; the entry is `Common.Id`, the caller is `Authentication.UserId`.
        /// </summary>
        public static class Journal
        {
            /// <summary>The text of the journal entry (nvarchar(1000)).</summary>
            public const string Entry = "@Entry";
        }

        /// <summary>
        /// Parameters of the PrayerRequestController procedures (Parish.usp_PrayerRequest_Manage and Parish.usp_PrayerChain_Manage) that no other controller uses; the
        /// caller is `Authentication.UserId`, the member is `Common.MemberId`, the category, audience and status are `Common.Category`, `Common.Audience` and `Common.Status`.
        /// </summary>
        public static class PrayerRequest
        {
            /// <summary>Whether staff included the request in the Mass intentions (bit).</summary>
            public const string IncludedInMassIntentions = "@IncludedInMassIntentions";
        }

        /// <summary>
        /// Parameters of the ParishDailyReadingController procedure (Parish.usp_ParishDailyReading_Manage) that no other controller uses; the kind is `Common.Kind`.
        /// </summary>
        public static class ParishDailyReading
        {
            /// <summary>The day of the reading (date).</summary>
            public const string ReadingDate = "@ReadingDate";

            /// <summary>The scripture reference (nvarchar(100)).</summary>
            public const string Reference = "@Reference";

            /// <summary>The one-line summary (nvarchar(300)).</summary>
            public const string Summary = "@Summary";

            /// <summary>The text of the reading (nvarchar(4000)).</summary>
            public const string Text = "@Text";

            /// <summary>The translation credit (nvarchar(200)).</summary>
            public const string TextNote = "@TextNote";
        }

        /// <summary>
        /// Parameters of the ParishReadingPlanController procedure (Parish.usp_ParishReadingPlan_Manage) that no other controller uses; the title, description, dates and active flag are common.
        /// </summary>
        public static class ParishReadingPlan
        {
            /// <summary>The passages of the plan as a JSON array of Reference and Title objects (nvarchar(max)); the position is the order.</summary>
            public const string ItemsJson = "@ItemsJson";
        }

        /// <summary>
        /// Parameters of the ParishNovenaController procedure (Parish.usp_ParishNovena_Manage) that no other controller uses; the title, dates and active flag are common.
        /// </summary>
        public static class ParishNovena
        {
            /// <summary>The prayer of the novena (nvarchar(2000)).</summary>
            public const string Prayer = "@Prayer";

            /// <summary>The note under the novena (nvarchar(300)).</summary>
            public const string Note = "@Note";

            /// <summary>The feast note (nvarchar(200)).</summary>
            public const string FeastNote = "@FeastNote";
        }

        /// <summary>
        /// Parameters of the LiturgicalDayController procedure (Parish.usp_LiturgicalDay_Manage) that no other controller uses; the date is `Common.DayDate` and the title is `Common.Title`.
        /// </summary>
        public static class LiturgicalDay
        {
            /// <summary>The short name shown in the page header (nvarchar(100)).</summary>
            public const string ShortName = "@ShortName";

            /// <summary>The season, for example "Advent, Week 2" (nvarchar(100)).</summary>
            public const string Season = "@Season";

            /// <summary>The liturgical colour (nvarchar(30)).</summary>
            public const string Colour = "@Colour";

            /// <summary>The quote of the day (nvarchar(500)).</summary>
            public const string Quote = "@Quote";

            /// <summary>The source of the quote (nvarchar(100)).</summary>
            public const string QuoteSource = "@QuoteSource";

            /// <summary>The details line (nvarchar(500)).</summary>
            public const string Details = "@Details";
        }

        /// <summary>
        /// Parameters of the CatholicResourceController procedure (Parish.usp_CatholicResource_Manage) that no other controller uses; the kind, title, description and order are common.
        /// </summary>
        public static class CatholicResource
        {
            /// <summary>The address of the resource (nvarchar(500)).</summary>
            public const string Url = "@Url";

            /// <summary>The file name a resource file was uploaded under (nvarchar(260)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The name the service stored a resource file under (nvarchar(260)).</summary>
            public const string StoredFileName = "@StoredFileName";
        }

        /// <summary>
        /// Parameters of the LivestreamReminderController procedure (Parish.usp_LivestreamReminder_Manage) that no other controller uses; the caller is `Authentication.UserId`.
        /// </summary>
        public static class LivestreamReminder
        {
            /// <summary>Whether the caller wants the going-live notice (bit).</summary>
            public const string IsOn = "@IsOn";
        }

        /// <summary>
        /// Parameters of the DocumentLibraryController procedures (Parish.usp_DocumentCategory_Manage and Parish.usp_Document_Manage) that no other controller uses;
        /// the parish, the identifier, the name, the title, the description, the order, the status, the category, the active flag, the language, the file and the
        /// paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class DocumentLibrary
        {
            /// <summary>The access mode (tinyint): 1 View Only, 2 View And Download, 3 Link.</summary>
            public const string AccessMode = "@AccessMode";

            /// <summary>The link of a Link document (nvarchar(500)), or NULL.</summary>
            public const string LinkUrl = "@LinkUrl";

            /// <summary>The search keywords (nvarchar(300)), or NULL.</summary>
            public const string Keywords = "@Keywords";

            /// <summary>The tag text (nvarchar(50)), or NULL.</summary>
            public const string TagText = "@TagText";

            /// <summary>The last day the tag is shown (date), or NULL.</summary>
            public const string TagDate = "@TagDate";

            /// <summary>1 when the document is featured (bit), or the list filter.</summary>
            public const string IsFeatured = "@IsFeatured";

            /// <summary>The first day the document is shown (date), or NULL.</summary>
            public const string PublishFrom = "@PublishFrom";

            /// <summary>The last day the document is shown (date), or NULL.</summary>
            public const string ExpireOn = "@ExpireOn";

            /// <summary>1 when the description is shown to parishioners (bit).</summary>
            public const string ShowDescription = "@ShowDescription";

            /// <summary>1 when the file type is shown to parishioners (bit).</summary>
            public const string ShowFileType = "@ShowFileType";

            /// <summary>1 when the file size is shown to parishioners (bit).</summary>
            public const string ShowFileSize = "@ShowFileSize";

            /// <summary>1 when the updated date is shown to parishioners (bit).</summary>
            public const string ShowUpdatedDate = "@ShowUpdatedDate";

            /// <summary>1 when the languages are shown to parishioners (bit).</summary>
            public const string ShowLanguage = "@ShowLanguage";

            /// <summary>1 when the uploader's name is shown to parishioners (bit).</summary>
            public const string ShowUploadedBy = "@ShowUploadedBy";

            /// <summary>1 when the tag is shown to parishioners (bit).</summary>
            public const string ShowTag = "@ShowTag";

            /// <summary>The client's file name of a new file (nvarchar(260)).</summary>
            public const string OriginalFileName = "@OriginalFileName";

            /// <summary>The file name the server chose for a new file (nvarchar(100)), or NULL when no file is sent.</summary>
            public const string StoredFileName = "@StoredFileName";

            /// <summary>The extension of a new file, with its dot (varchar(10)).</summary>
            public const string FileExtension = "@FileExtension";

            /// <summary>The media type of a new file (varchar(100)).</summary>
            public const string ContentType = "@ContentType";

            /// <summary>The size of a new file in bytes (int).</summary>
            public const string SizeBytes = "@SizeBytes";

            /// <summary>1 when the parishioners are reminded before the due date, the tag date (bit; phase DC2).</summary>
            public const string RemindDue = "@RemindDue";

            /// <summary>1 when the parishioners are notified of a publish (bit; phase DC2).</summary>
            public const string NotifyParishioners = "@NotifyParishioners";

            /// <summary>The title of the publish notification (nvarchar(200)), from the API's catalog.</summary>
            public const string NotifyTitle = "@NotifyTitle";

            /// <summary>Who sees the document (tinyint; phase DC3): 1 All Parishioners, 2 Selected Families.</summary>
            public const string Audience = "@Audience";

            /// <summary>The families of a Selected Families document (table type StoredProcedure.IdType; phase DC3).</summary>
            public const string AudienceFamilyIds = "@AudienceFamilyIds";

            /// <summary>1 when the PDF files are pre-filled with the reader's data (bit; phase DC3).</summary>
            public const string IsPersonalised = "@IsPersonalised";

            /// <summary>The field map of one file (table type StoredProcedure.DocumentFieldMapType; phase DC3).</summary>
            public const string FieldMap = "@FieldMap";
        }

        /// <summary>
        /// Parameters of the DocumentCenterController procedure (Parish.usp_DocumentCenter_Manage) that no other controller uses; the parish, the identifier, the
        /// category, the language, the file and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class DocumentCenter
        {
            /// <summary>The file type filter (varchar(10)): pdf, word, excel or image, or NULL for every type.</summary>
            public const string FileType = "@FileType";

            /// <summary>1 to list only the documents the signed-in user saved (bit; phase DC2).</summary>
            public const string SavedOnly = "@SavedOnly";

            /// <summary>The answers of a form submission (table type StoredProcedure.DocumentFormAnswerType; phase DC3).</summary>
            public const string Answers = "@Answers";
        }

        /// <summary>
        /// Parameters of the DocumentFormController procedure (Parish.usp_DocumentForm_Manage, phase DC3) that no other controller uses; the parish, the
        /// identifier, the status and the paging are those of <see cref="Common"/>, the caller is <see cref="Authentication.UserId"/>.
        /// </summary>
        public static class DocumentForm
        {
            /// <summary>The whole form of a save (table type StoredProcedure.DocumentFormFieldType).</summary>
            public const string Fields = "@Fields";
        }

        /// <summary>
        /// Parameters of the due-date reminder job (Parish.usp_DocumentReminder_Send, phase DC2). It belongs to the hosted DocumentReminderWorker, not to an
        /// API controller (the Params.AlertRun precedent of the Job Portal); the notification title is <see cref="Common.Title"/>.
        /// </summary>
        public static class DocumentReminder
        {
            /// <summary>The days before the due date the reminder is sent (int).</summary>
            public const string DaysBefore = "@DaysBefore";

            /// <summary>The most documents one call reminds (int).</summary>
            public const string BatchSize = "@BatchSize";
        }
    }
}
