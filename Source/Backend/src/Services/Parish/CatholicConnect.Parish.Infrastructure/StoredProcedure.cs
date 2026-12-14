namespace CatholicConnect.Parish.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Parish microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Parish schema (Parish.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Parish.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Parish.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example ParishManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Parish operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string ParishManage = "Parish.usp_Parish_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;ParishResult&gt;(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One account (by e-mail or id) with PasswordMatches, its held roles and its menu, three result sets. Parameters: @Email, @UserId, @RoleId, @Password.</summary>
        public const string AuthenticationGetUser = "Parish.usp_Authentication_GetUser";

        /// <summary>The id of the live account with an e-mail in the parish CFR named, allowed to use the Parish portal (script 159). Parameters: @Email, @ParishId.</summary>
        public const string AuthenticationFindLaunchUser = "Parish.usp_Authentication_FindLaunchUser";

        /// <summary>Replaces the password when the current one is right (encrypted in SQL). Parameters: @UserId, @CurrentPassword, @NewPassword, @UpdatedBy. Returns RowsAffected.</summary>
        public const string AuthenticationChangePassword = "Parish.usp_Authentication_ChangePassword";

        /// <summary>The access of the signed-in user to one feature (0 Deny, 1 Read/Write, 2 Read Only). Parameters: @ParishId, @UserId, @RoleId, @FeatureId.</summary>
        public const string ModuleRightGetAccess = "Parish.usp_ModuleRight_GetAccess";

        /// <summary>Consumes a sign-in-as transfer made by an Acutis administrator (dbo.usp_LoginTransfer_Manage ActionId 3; script 076, shared by the Acutis, Diocese and Parish APIs).</summary>
        public const string LoginTransferManage = "dbo.usp_LoginTransfer_Manage";

        /// <summary>
        /// User Rights operations of the signed-in user's parish selected by @ActionId (1 roles of the parish, 2 get the rights of a role, 3 save the rights of a role).
        /// Parameters: @ActionId, @ParishId, @RoleId, @Rights (table type <see cref="UserRightType"/>), @UpdatedBy, @CreatedBy.
        /// </summary>
        public const string UserRightManage = "Parish.usp_UserRight_Manage";

        /// <summary>The table type of the @Rights parameter of <see cref="UserRightManage"/>: one row per feature (FeatureId int, AccessRight tinyint). A table type is named here because only a procedure call uses it.</summary>
        public const string UserRightType = "Parish.UserRightType";

        /// <summary>
        /// Data Acquisition operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 study level options) over the
        /// node @SupportDataId (1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation, 6 Blogs and Forums Category, 7 Blogs and Forums Tag, 8 Newsletter Category).
        /// Parameters: @ActionId, @ParishId, @SupportDataId, @Id, @Name, @StudyLevelId, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string SupportDataManage = "Parish.usp_SupportData_Manage";

        /// <summary>
        /// General Settings operations of the signed-in user's parish selected by @ActionId (1 get: the settings then the banners, 2 save the settings (a NULL
        /// @IsMemberRegistrationEnabled keeps the switch, a blank prefix is stored as NULL; script 892), 3 add a banner row, 4 delete a banner row returning its stored
        /// file name, 5 the file names of one banner, 6 set the registration switch of New Registrations (RegistrationRepository, script 892)).
        /// Parameters: @ActionId, @ParishId, @IsAutomaticCode, the nine @...CodePrefix values, @IsMemberRegistrationEnabled, @AllowFamilyHeadUpdate and
        /// @AllowMemberContactUpdate (script 885), @BannerId, @OriginalFileName, @StoredFileName,
        /// @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string ParishSettingManage = "Parish.usp_ParishSetting_Manage";

        /// <summary>
        /// Report Settings operations of the signed-in user's parish selected by @ActionId (1 list the certificate templates the parish sees with its choice,
        /// 2 save the template of one sacrament, 3 the template code of each sacrament (retired, no caller since script 642), 4 create a parish template blank or
        /// as a copy, 5 and 6 the layout read and save of the Report API, 7 rename a parish template, 8 delete a parish template). Parameters: @ActionId,
        /// @ParishId, @SacramentType, @TemplateId, @SourceTemplateId, @Name, @Description, @Code, @Layout, @UpdatedBy (scripts 612 and 642).
        /// </summary>
        public const string CertificateTemplateManage = "Parish.usp_CertificateTemplate_Manage";

        /// <summary>
        /// My Profile operations of the signed-in user selected by @ActionId (1 get, 2 save the contact details, 3 set the photo returning the previous file name,
        /// 4 the photo file name, 5 the country and state options, 6 remove the photo returning its file name).
        /// Parameters: @ActionId, @UserId, @Mobile, the mailing and physical address columns, @IsPhysicalSameAsMailing, @PhotoFileName, @UpdatedBy.
        /// </summary>
        public const string ProfileManage = "Parish.usp_Profile_Manage";

        /// <summary>
        /// The signed-in user's change of their own sign-in e-mail, the current password checked in SQL Server (script 699).
        /// </summary>
        public const string ProfileChangeEmail = "Parish.usp_Profile_ChangeEmail";

        /// <summary>
        /// The signed-in user's change of their own mobile number only (script 700).
        /// </summary>
        public const string ProfileUpdateMobile = "Parish.usp_Profile_UpdateMobile";

        /// <summary>
        /// The diocese (ActionId 1) and the vicariate (2) of the signed-in user's parish, read only. Parameters: @ActionId, @ParishId.
        /// </summary>
        public const string ChurchProfileGet = "Parish.usp_ChurchProfile_Get";

        /// <summary>
        /// Parish profile operations of the signed-in user's parish selected by @ActionId (1 get with the clergy, mission parishes, office periods (script 888), mass schedule, ministries and staff (script 890), 2 update in one transaction returning
        /// the previous logo file name, 3 options, 4 logo file name, 5 pastors).
        /// Parameters: @ActionId, @ParishId, @Name, @Patron, @VicariateId, @PastorId, @AssociatePastorIds, @AssistantPastorIds, @StartedOn, @EstablishedOn, the address and
        /// contact columns, @Landmark, @History, @Notes, @LogoFileName, @RemoveLogo, @UpdatedBy.
        /// </summary>
        public const string ParishProfileManage = "Parish.usp_ParishProfile_Manage";

        /// <summary>
        /// The read-only Cluster card of the Parish page: the parish's cluster, its parishes and its clergy (script 855).
        /// </summary>
        public const string ParishClusterGet = "Parish.usp_ParishCluster_Get";

        /// <summary>
        /// The Cluster Dashboard: the cluster of the parish, its parishes, the figures of the selected parishes for a period with their totals, the upcoming events and
        /// the open approvals (script 856).
        /// </summary>
        public const string ClusterDashboardGet = "Parish.usp_ClusterDashboard_Get";

        /// <summary>
        /// One page of the pastor history of a parish (dbo.PriestHistory, the postings written by the Diocese portal), newest first by default (script 850).
        /// Parameters: @ParishId, @PageNumber, @PageSize, @Search, @SortBy ('pastor', 'role', 'dateTo'; otherwise the start date), @SortDescending. Result sets: the page, the total count.
        /// </summary>
        public const string ParishProfilePastorHistory = "Parish.usp_ParishProfile_PastorHistory";

        /// <summary>
        /// Mission parish operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 options).
        /// Parameters: @ActionId, @ParishId, @Id, @Code, @Name, @Patron, @StartedOn, @EstablishedOn, the address and contact columns, @History, @Notes, @CreatedBy, @UpdatedBy,
        /// @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string MissionParishManage = "Parish.usp_MissionParish_Manage";

        /// <summary>
        /// Family operations of the signed-in user's parish selected by @ActionId (1 insert with the members in one transaction, 2 update with the status cascade, 3 delete,
        /// 4 get by id with the members, 5 get list scoped to the own family for a Member, 6 options).
        /// Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Code, @Name, @HomePhone, @Email, @HeadMemberId, @MissionParishId, the physical and mailing address columns,
        /// @IsMailingSameAsPhysical, @IsActive, @Members (table type <see cref="FamilyMemberType"/>), @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string FamilyManage = "Parish.usp_Family_Manage";

        /// <summary>The table type of the @Members parameter of <see cref="FamilyManage"/>: one row per member of a new family (RowNo, the profile, IsHead, HasPortalAccess, LoginEmail, Password).</summary>
        public const string FamilyMemberType = "Parish.FamilyMemberType";

        /// <summary>The table type of a list of identifiers (Id int): the @Ids parameter of <see cref="FamilyBulkUpdate"/>.</summary>
        public const string IdType = "Parish.IdType";

        /// <summary>The table type of the @FieldMap parameter of <see cref="DocumentManage"/> (script 918): FieldName, DataKey.</summary>
        public const string DocumentFieldMapType = "Parish.DocumentFieldMapType";

        /// <summary>The table type of the @Fields parameter of <see cref="DocumentFormManage"/> (script 918): RowNo, Id, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive.</summary>
        public const string DocumentFormFieldType = "Parish.DocumentFormFieldType";

        /// <summary>The table type of the @Answers parameter of <see cref="DocumentCenterManage"/> (script 918): FieldId, Value.</summary>
        public const string DocumentFormAnswerType = "Parish.DocumentFormAnswerType";

        /// <summary>
        /// Changes the filled fields of several families of the signed-in user's parish. Parameters: @ParishId, @Ids (table type <see cref="IdType"/>), @HomePhone,
        /// @MissionParishId, @IsActive, @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId, @CopyPhysicalToMailing, @UpdatedBy. Returns Result = the count changed.
        /// </summary>
        public const string FamilyBulkUpdate = "Parish.usp_Family_BulkUpdate";

        /// <summary>
        /// Head of Family operations of the signed-in user's parish selected by @ActionId (1 the eligible members of a family, 2 change the head in one transaction,
        /// 3 the head history of a family, 4 the correction report of the families without a valid head, paged). Parameters: @ActionId, @ParishId, @FamilyId,
        /// @MemberId, @EffectiveOn, @Reason, @UpdatedBy, @IssueType, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending. Script 748.
        /// </summary>
        public const string FamilyHeadManage = "Parish.usp_FamilyHead_Manage";

        /// <summary>
        /// The Family Profile of the Member Portal: the family of the member linked to the signed-in account (result set 1 the family with its addresses and
        /// CanEditFamily, result set 2 the members with HasPhoto, another member's private columns blanked). One job, no ActionId. Parameters: @ParishId, @UserId.
        /// Script 848, re-created by 885.
        /// </summary>
        public const string FamilyProfileGet = "Parish.usp_FamilyProfile_Get";

        /// <summary>
        /// The Head of Family's update of the family's home phone, e-mail and addresses from the Family Profile, allowed while General Settings allows it
        /// (AllowFamilyHeadUpdate). One job, no ActionId; returns Result (1 done, 0 no member, -1 not allowed, -2 not the head, -3 state not in its country,
        /// -4 state required, -5 e-mail not allowed: another family's or another user's sign-in e-mail, one result for both). Parameters: @ParishId, @UserId,
        /// @HomePhone, @Email, the physical address columns, @IsMailingSameAsPhysical and the mailing address columns. Script 885, the e-mail rule by 886.
        /// </summary>
        public const string FamilyProfileUpdate = "Parish.usp_FamilyProfile_Update";

        /// <summary>
        /// My Profile of a member, selected by @ActionId (1 the member linked to the signed-in account and the family's members, 2 the member's own mobile and
        /// e-mail, 3 the photo file name of the member or of a member of the family, 4 set or remove the member's own photo). 2 and 4 are allowed while General
        /// Settings allows it (AllowMemberContactUpdate). Parameters: @ActionId, @ParishId, @UserId, @Mobile, @Email, @MemberId, @PhotoFileName. Script 885.
        /// </summary>
        public const string MemberProfileManage = "Parish.usp_MemberProfile_Manage";

        /// <summary>
        /// The Sacramental Records of the Member Portal selected by @ActionId (1 the members whose records the caller may see, 2 their register entries in every
        /// parish, 3 whether each of them has received Baptism, First Communion, Confirmation and Marriage). Parameters: @ActionId, @ParishId, @UserId, @MemberId.
        /// Script 848, ActionId 3 by 885.
        /// </summary>
        public const string SacramentalRecordManage = "Parish.usp_SacramentalRecord_Manage";

        /// <summary>
        /// Household operations of the signed-in user's parish selected by @ActionId (1 add, 2 update, 3 delete, 4 details, 5 list, 6 options, 7 family choices,
        /// 8 head candidates, 9 associate family, 10 remove family, 11 change head, 12 set status). Parameters: @ActionId, @ParishId, @Id, @Name, the address
        /// columns, @HeadMemberId, @FamilyId, @FamilyIds (table type <see cref="IdType"/>), @Reason, @IsActive, @UserId, @PageNumber, @PageSize, @Search, @SortBy,
        /// @SortDescending. Script 852.
        /// </summary>
        public const string HouseholdManage = "Parish.usp_Household_Manage";

        /// <summary>
        /// Certificate request operations selected by @ActionId (1 add, 2 cancel, 3 eligible entries, 4 history, 5 my items, 6 parish items, 7 approve, 8 reject,
        /// 9 reissue, 10 issue view ticket, 11 claim view ticket, 12 release view ticket). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Purpose,
        /// @Remarks, @Items (table type <see cref="CertificateItemType"/>), @Note, @TicketId, @Status, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// Script 853.
        /// </summary>
        public const string CertificateRequestManage = "Parish.usp_CertificateRequest_Manage";

        /// <summary>
        /// The table type of the certificates of a new request (Kind tinyint, EntryId int; primary key on both). Script 853.
        /// </summary>
        public const string CertificateItemType = "Parish.CertificateItemType";

        /// <summary>
        /// Family transfer request operations selected by @ActionId (1 add, 2 update (resubmit), 3 cancel, 4 details, 5 staff list, 6 my family's requests, 7 approve,
        /// 8 return, 9 reject, 10 accept (the family moves), 11 destinations, 12 family transfer history). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id,
        /// @FamilyId, @ToParishId, @Reason, @ProposedOn, @Remarks, @Note, @Box, @Status, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending. Script 855.
        /// </summary>
        public const string FamilyTransferRequestManage = "Parish.usp_FamilyTransferRequest_Manage";
        /// <summary>
        /// Family formation requests of the signed-in user's parish selected by @ActionId (1 add, 2 cancel, 3 own-parish candidates, 4 details (3 result sets), 5
        /// list (keys first), 6 approve (the partner parish, or the destination, which completes the formation), 7 reject, 8 retired (the partner lookup,
        /// script 896), 9 parishes, 10 households, 11 the formations of a family, 12 options, 13 the partner parish's members). Parameters: @ActionId,
        /// @ParishId, @UserId, @RoleId, @Id, @Members (table type <see cref="FamilyFormationMemberType"/>), @HeadMemberId, @DestinationParishId, @FamilyName,
        /// @HomePhone, @Email, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @ProposedOn, @Remarks, @Note, @NewFamilyCode, @HouseholdId,
        /// @PartnerParishId, @FamilyId, @Box, @Status, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending. Scripts 857, 895 and 896.
        /// </summary>
        public const string FamilyFormationManage = "Parish.usp_FamilyFormation_Manage";

        /// <summary>
        /// The members of a family formation request (Seq, MemberId, RelationshipTypeId), the @Members parameter of <see cref="FamilyFormationManage"/>. Script 895.
        /// </summary>
        public const string FamilyFormationMemberType = "Parish.FamilyFormationMemberType";

        /// <summary>
        /// Member operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update returning the previous photo file name, 3 delete, 4 get by id with the
        /// sacraments, 5 get list, 6 options, 7 archive, 8 restore, 9 archived list, 10 photo file name).
        /// Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @FamilyId, @Code, the profile columns, @IsActive, @HasPortalAccess, @LoginEmail, @Password, @PhotoFileName,
        /// @RemovePhoto, the sacrament columns, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string MemberManage = "Parish.usp_Member_Manage";

        /// <summary>
        /// Member note operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 the notes of a member).
        /// Parameters: @ActionId, @ParishId, @MemberId, @Id, @NoteDate, @Title, @Notes, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string MemberNoteManage = "Parish.usp_MemberNote_Manage";

        /// <summary>
        /// Staff operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update returning the previous photo file name, 3 delete returning the photo
        /// file name, 4 get by id with the role ids, 5 get list, 6 options with the roles the caller may give, 7 archive, 8 restore, 9 archived list, 10 photo file name).
        /// Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Code, the profile columns, @PrimaryRoleId, @Roles (table type <see cref="IdType"/>), @Mobile, @Email,
        /// the mailing and physical address columns, @LoginEmail, @Password, @IsActive, @IsLocked, @PhotoFileName, @RemovePhoto, @CreatedBy, @UpdatedBy, @PageNumber,
        /// @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StaffManage = "Parish.usp_Staff_Manage";

        /// <summary>
        /// Staff note operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 the notes of a staff member).
        /// Parameters: @ActionId, @ParishId, @StaffId, @Id, @NoteDate, @Title, @Notes, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string StaffNoteManage = "Parish.usp_StaffNote_Manage";

        /// <summary>
        /// One page of the people of one type the signed-in user's parish may choose (10 members, 8 and 9 religious people of the parish, 6 pastors of the diocese),
        /// searched by the prefix of the last or first name, then the count. Parameters: @ParishId, @PersonType, @Search, @PageNumber, @PageSize.
        /// </summary>
        public const string PersonSearch = "Parish.usp_Person_Search";

        /// <summary>
        /// The staff Excel import of the signed-in user's parish selected by @ActionId (1 stage the rows of an upload and check them, answering the summary; 2 confirm
        /// the pending upload; 3 discard it; 4 the summary of the pending upload; 5 one page of its rows; 6 the lists of the template).
        /// Parameters: @ActionId, @ParishId, @UserId, @BatchId, @FileName, @Rows (table type <see cref="StaffImportRowType"/>), @HasErrors, @PageNumber, @PageSize,
        /// @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StaffImportManage = "Parish.usp_StaffImport_Manage";

        /// <summary>The table type of the @Rows parameter of <see cref="StaffImportManage"/>: one row of the Staff sheet, every cell as text (RowNo, the columns, Password).</summary>
        public const string StaffImportRowType = "Parish.StaffImportRowType";

        /// <summary>
        /// The families and members Excel import of the signed-in user's parish selected by @ActionId (1 stage, 2 confirm, 3 discard, 4 summary, 5 one page of the
        /// family rows, 6 the lists of the template, 7 one page of the member rows).
        /// Parameters: @ActionId, @ParishId, @UserId, @BatchId, @FileName, @Families (table type <see cref="FamilyImportFamilyType"/>), @Members (table type
        /// <see cref="FamilyImportMemberType"/>), @HasErrors, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string FamilyImportManage = "Parish.usp_FamilyImport_Manage";

        /// <summary>The table type of the @Families parameter of <see cref="FamilyImportManage"/>: one row of the Families sheet, every cell as text.</summary>
        public const string FamilyImportFamilyType = "Parish.FamilyImportFamilyType";

        /// <summary>The table type of the @Members parameter of <see cref="FamilyImportManage"/>: one row of the Members sheet, every cell as text.</summary>
        public const string FamilyImportMemberType = "Parish.FamilyImportMemberType";

        /// <summary>
        /// The baptism register of the signed-in user's parish selected by @ActionId (1 insert with the code from the counter, 2 update, 3 delete, 4 get by id, 5 one page
        /// of the list then the count, 6 the form defaults, 7 the certificate: the entry then the parish header). A caller of role 10 sees the own family's entries only.
        /// A baptism whose member has a live eucharist, confirmation or matrimony entry is neither deleted nor moved to another person (-95, scripts 077 and 078).
        /// Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Code, @MemberId, the person columns, @FatherName, @MotherName, @BaptismName, @BaptismDate,
        /// @Place, @MinisterName, @GodfatherName, @GodmotherName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy, @UpdatedBy, @FromDate,
        /// @ToDate, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string BaptismManage = "Parish.usp_Baptism_Manage";

        /// <summary>
        /// One live member of the signed-in user's parish for the register forms: the names, gender, date of birth, family and the baptism data (the live baptism
        /// entry, else the date of the sacrament summary). Parameters: @ParishId, @MemberId.
        /// </summary>
        public const string SacramentMemberGet = "Parish.usp_SacramentMember_Get";

        /// <summary>
        /// The holy eucharist register of the signed-in user's parish selected by @ActionId (1 insert with the code from the counter, 2 update, 3 delete, 4 get by id,
        /// 5 one page of the list then the count, 6 the form defaults, 7 the certificate: the entry then the parish header); a linked member needs a baptism (-96).
        /// Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Code, @MemberId, the person columns, @FatherName, @MotherName, @EucharistDate,
        /// @ReconciliationDate, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy, @UpdatedBy, @FromDate, @ToDate,
        /// @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string EucharistManage = "Parish.usp_Eucharist_Manage";

        /// <summary>
        /// The confirmation register of the signed-in user's parish selected by @ActionId (1 insert with the code from the counter, 2 update, 3 delete, 4 get by id with
        /// the member's baptism, 5 one page of the list then the count, 6 the form defaults, 7 the certificate: the entry then the parish header); a linked member needs
        /// a baptism (-96). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Code, @MemberId, the person columns, @FatherName, @MotherName,
        /// @ConfirmationName, @ConfirmationDate, @SponsorName, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy,
        /// @UpdatedBy, @FromDate, @ToDate, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string ConfirmationManage = "Parish.usp_Confirmation_Manage";

        /// <summary>
        /// The matrimony register of the signed-in user's parish selected by @ActionId (1 insert with the code from the counter, 2 update, 3 delete, 4 get by id with
        /// the member code and family of each linked spouse, 5 one page of the list then the count, 6 the form defaults, 7 the certificate: the entry then the parish
        /// header); a linked spouse needs a baptism (-96), the groom and the bride are not the same member (-4), a member has one live entry per marriage date (-97).
        /// Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Code, the groom and bride columns (@GroomMemberId ... @BrideMotherName), @MarriageDate,
        /// @FirstWitnessName, @SecondWitnessName, @Place, @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy, @UpdatedBy,
        /// @FromDate, @ToDate, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string MatrimonyManage = "Parish.usp_Matrimony_Manage";

        /// <summary>
        /// The anointing of the sick register of the signed-in user's parish selected by @ActionId (1 insert with the code from the counter, 2 update, 3 delete, 4 get
        /// by id, 5 one page of the list then the count, 6 the form defaults; no certificate); a member is anointed once per date (-97). Parameters: @ActionId,
        /// @ParishId, @UserId, @RoleId, @Id, @Code, @MemberId, the person columns, @AnointingDate, @Location, @Place, @MinisterName, @MassDate, @BookNumber,
        /// @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy, @UpdatedBy, @FromDate, @ToDate, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string AnointingOfTheSickManage = "Parish.usp_AnointingOfTheSick_Manage";

        /// <summary>
        /// The bereavement and funerals register of the signed-in user's parish selected by @ActionId (1 insert with the code from the counter, 2 update, 3 delete, 4 get
        /// by id, 5 one page of the list then the count, 6 the form defaults, 7 the certificate: the entry then the parish header); one live funeral per member
        /// (-97); a member's funeral marks the member and the sign-in account inactive, and a delete or a move restores them. Parameters: @ActionId, @ParishId,
        /// @UserId, @RoleId, @Id, @Code, @MemberId, the person columns, @DateOfDeath, @PlaceOfDeath, @CauseOfDeath, @SpouseName, @Place, @BurialDate, @BurialPlace,
        /// @MinisterName, @BookNumber, @BookPage, @EntryNumber, @Notations, @Remarks, @CreatedBy, @UpdatedBy, @FromDate, @ToDate, @PageNumber, @PageSize, @Search,
        /// @SortBy, @SortDescending.
        /// </summary>
        public const string FuneralManage = "Parish.usp_Funeral_Manage";

        /// <summary>
        /// The four register imports of the signed-in user's parish selected by @ActionId (1 stage the rows of an upload and check them, 2 confirm: save the rows
        /// without an error as register entries, 3 discard, 4 the pending upload, 5 one page of its rows then the count) and @Kind (3 baptism, 4
        /// eucharist, 5 confirmation, 6 matrimony). Parameters: @ActionId, @Kind, @ParishId, @UserId, @BatchId, @FileName, @Rows (table type
        /// <see cref="SacramentImportRowType"/>), @HasErrors, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string SacramentImportManage = "Parish.usp_SacramentImport_Manage";

        /// <summary>The table type of the @Rows parameter of <see cref="SacramentImportManage"/>: one row of a register sheet, every cell as text.</summary>
        public const string SacramentImportRowType = "Parish.SacramentImportRowType";

        /// <summary>
        /// The in-app notifications of the signed-in user selected by @ActionId (1 mark one or all read, 2 delete one, 3 the unread count and the five newest unread,
        /// 4 one page then the count). Parameters: @ActionId, @ParishId, @UserId, @Id, @UnreadOnly, @PageNumber, @PageSize.
        /// </summary>
        public const string NotificationManage = "Parish.usp_Notification_Manage";

        /// <summary>
        /// The alert preferences of the signed-in user selected by @ActionId (1 get the preferences then the news categories of the diocese, 2 save them and the
        /// category switches of @Categories). Parameters: @ActionId, @ParishId, @UserId, @SmsOn, @EmailOn, @NotificationOn, @QuietFrom, @QuietUntil, @Categories.
        /// </summary>
        public const string CommunicationPreferenceManage = "Parish.usp_CommunicationPreference_Manage";

        /// <summary>
        /// The prayer requests selected by @ActionId (1 insert, 2 toggle I prayed, 3 the live wall page, 4 the user's own page, 5 the clergy page; each page then the
        /// count). Parameters: @ActionId, @ParishId, @UserId, @Id, @PrayFor, @Category, @Intention, @Visibility, @ValidUntil, @IncludeAtMass, @PriestContact, paging.
        /// </summary>
        public const string PrayerRequestManage = "Parish.usp_CommunityPrayer_Manage";

        /// <summary>
        /// The conversations with the parish office selected by @ActionId (1 start, 2 reply, 3 mark read, 4 the list page, 5 the messages page; each page then the
        /// count; script 701: 6 recipients). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Subject, @Body, @PageNumber, @PageSize, @Search,
        /// @RecipientUserId (null the parish office; a priest, or since script 865 any person of the Community Directory with an active account).
        /// </summary>
        public const string ConversationManage = "Parish.usp_Conversation_Manage";

        /// <summary>Adds and reads the files attached to a Communication Center message (script 860).</summary>
        public const string ConversationAttachmentManage = "Parish.usp_ConversationAttachment_Manage";

        /// <summary>The pastor letters and parish bulletins of the Communication Center (script 861).</summary>
        public const string PastorPostManage = "Parish.usp_PastorPost_Manage";

        /// <summary>
        /// The newsletter subscriptions of the signed-in user selected by @ActionId (1 list, 2 save one, 3 unsubscribe all). Parameters: @ActionId, @ParishId,
        /// @UserId, @PublicationId, @IsSubscribed.
        /// </summary>
        public const string NewsletterSubscriptionManage = "Parish.usp_NewsletterSubscription_Manage";

        /// <summary>
        /// The register requests of the parish selected by @ActionId (1 a request about an entry, with a notification to the pastor; 2 approve or reject, with a
        /// notification to the requester; 3 one page then the count). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Kind, @EntryId, @RequestFor,
        /// @Reason, @Status, @DecisionNote, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string SacramentRequestManage = "Parish.usp_SacramentRequest_Manage";

        /// <summary>
        /// The sacrament applications selected by @ActionId (1 the Head of Family applies for Baptism, First Holy Communion or Confirmation of a member of the
        /// family, with a notification to the parish Admins and Pastors; 2 approve or reject, with a notification to the head; 3 one page of the parish then the
        /// count; 4 one page of the caller's family (the own for a member who is not the head) then the count; 5 whether the caller heads the family, then the
        /// members the head may apply for). Parameters: @ActionId, @ParishId, @UserId, @Id, @MemberId, @Kind, @PreferredDate, @Notes, @Status, @DecisionNote,
        /// @PageNumber, @PageSize, @Search, @SortBy, @SortDescending. Script 902.
        /// </summary>
        public const string SacramentApplicationManage = "Parish.usp_SacramentApplication_Manage";

        /// <summary>
        /// The household reads of the Member Portal selected by @ActionId (1 the household of the caller's family with IsHead, no row when the family is in no
        /// household; 2 a one-row IsHead flag, then for the Head of Household only the current families of the household and the live members of those families).
        /// Parameters: @ActionId, @ParishId, @UserId. Script 906.
        /// </summary>
        public const string MyHouseholdManage = "Parish.usp_MyHousehold_Manage";

        /// <summary>
        /// The online registration and its approval selected by @ActionId (1 a public submission by the registration key, with a notification to the pastor;
        /// 2 approve; 3 reject; 4 one registration then its people; 5 one page then the count; 6 the public form by the key; 7 the key of the parish; 8 a page of
        /// the families of the parish then the count). Parameters: @ActionId, @ParishId, @UserId, @RegistrationKey, @Id, @Kind, @Status, the family columns,
        /// @Members, @FamilyId, @Reason, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string RegistrationManage = "Parish.usp_Registration_Manage";

        /// <summary>
        /// The table type of the people of one online registration (RowNo, the profile columns of the Add Member dialog, IsHead).
        /// </summary>
        public const string RegistrationMemberType = "Parish.RegistrationMemberType";

        /// <summary>
        /// The councils, associations and communities selected by @ActionId (1 insert, 2 update, 3 delete with the members, 4 get by id, 5 one page then the count,
        /// 6 options). Parameters: @ActionId, @ParishId, @Kind, @Id, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @CreatedBy, @UpdatedBy,
        /// @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string MinistryManage = "Parish.usp_Ministry_Manage";

        /// <summary>
        /// The members of a ministry selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 the members of one ministry). Parameters: @ActionId,
        /// @ParishId, @Kind, @MinistryId, @Id, @PersonType, @PersonId, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string MinistryMemberManage = "Parish.usp_MinistryMember_Manage";

        /// <summary>
        /// The programs selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 one page then the count). Parameters: @ActionId, @ParishId, @Id, @Name,
        /// @EstablishedOn, @Status, @Vision, @Mission, @Description, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string ParishProgramManage = "Parish.usp_ParishProgram_Manage";

        /// <summary>
        /// The activities selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the organisers, 5 one page of one parent then the count, 6 the parent
        /// and the Headed By choices, 7 the calendar of a date range). Parameters: @ActionId, @ParishId, @ParentKind, @ParentId, @Id, @Title, @StartsAt, @Status,
        /// @Scope, @SponsoredBy, @ParticipantsMen, @ParticipantsWomen, @ParticipantsChildren, @Expenses, @Results, @Organizers (Parish.IdType), @FromDate, @ToDate,
        /// @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string ActivityManage = "Parish.usp_Activity_Manage";

        /// <summary>
        /// The minutes of meeting of the councils, associations and communities selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the action items
        /// and attachments, 5 one page of one ministry then the count, 6 the ministry and the responsible person choices, 7 add attachment, 8 remove attachment
        /// returning its file name, 9 the file of one attachment). Parameters: @ActionId, @ParishId, @Kind, @MinistryId, @Id, @Name, @Venue, @Attendees, @StartsAt,
        /// @EndsAt, @Agenda, @Proceedings, @Remarks, @ActionItems (table type <see cref="MeetingActionItemType"/>), @AttachmentId, @OriginalFileName, @StoredFileName,
        /// @SizeBytes, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string MeetingManage = "Parish.usp_Meeting_Manage";

        /// <summary>The table type of the action items of a meeting (RowNo, Item, ResponsibleMinistryMemberId, Deadline): the @ActionItems parameter of <see cref="MeetingManage"/>.</summary>
        public const string MeetingActionItemType = "Parish.MeetingActionItemType";

        /// <summary>
        /// The signed-in user's ministries, reads only, selected by @ActionId (1 the cards, 2 one ministry with its members, 3 one page of its activities then the
        /// count, 4 one page of its meetings then the count, 5 one meeting with its action items and attachments, 6 the file of one attachment, 7 the edit right:
        /// MinistryId and Kind of the ministry @Id or of the member row @MinistryMemberId when the caller is an active office bearer of it, P64); every read of one
        /// ministry only for a caller who holds an active member row of it; 1 and 2 also return CanEdit. Parameters: @ActionId, @ParishId, @UserId, @Id, @MeetingId,
        /// @AttachmentId, @MinistryMemberId, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string MyMinistryGet = "Parish.usp_MyMinistry_Get";

        /// <summary>
        /// The daily readings of the parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 one page then the count). Parameters: @ActionId,
        /// @ParishId, @Id, @Title, @ReadingDate, @BookName, @BibleVerse, @Reference, @Content, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy,
        /// @SortDescending.
        /// </summary>
        public const string DailyReadingManage = "Parish.usp_DailyReading_Manage";

        /// <summary>
        /// The song library of the parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 one page then the count, 6 the categories, 7 add a
        /// category). Parameters: @ActionId, @ParishId, @Id, @CategoryId, @Title, @Link, @Lyrics, @Name, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search,
        /// @SortBy, @SortDescending.
        /// </summary>
        public const string SongManage = "Parish.usp_Song_Manage";

        /// <summary>
        /// The mass schedules of the parish and its mission parishes selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the days and times, 5 the
        /// churches with their schedule counts, 6 the schedule of one church, 7 options). Parameters: @ActionId, @ParishId, @ChurchId, @Id, @TypeId, @ScheduleDate,
        /// @Description, @Days (<see cref="MassScheduleDayType"/>), @Times (<see cref="MassScheduleTimeType"/>), @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string MassScheduleManage = "Parish.usp_MassSchedule_Manage";

        /// <summary>
        /// The mass requests of the parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list with the count (also report 75), 6 decide,
        /// 7 options, 8 member lookup); a caller of role 10 acts on the own member's requests only. Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id,
        /// @ChurchId, @RequesterKind, @FamilyId, @MemberId, @FirstName, @LastName, @Email, @Mobile, @DedicatedTo, @Intention, @FirstChoiceDate, @SecondChoiceDate,
        /// @AdditionalInformation, @Status, @PaymentAmount, @DecisionReason, @FromDate, @ToDate, the paging parameters.
        /// </summary>
        public const string MassRequestManage = "Parish.usp_MassRequest_Manage";

        /// <summary>
        /// The member prayer wall selected by @ActionId (1 insert a request, 2 close the caller's request, 3 "I prayed", 4 wall list with the count, 5 the caller's
        /// requests with the count, 6 summary). Parameters: @ActionId, @ParishId, @UserId, @Id, @PrayFor, @Category, @Intention, @Audience, @IsAnonymous,
        /// @IncludeInPrayersOfFaithful, @PageNumber, @PageSize.
        /// </summary>
        public const string PrayerWallManage = "Parish.usp_PrayerWall_Manage";

        /// <summary>
        /// The staff prayer requests selected by @ActionId (1 get by id, 2 list with the count, 3 set the status, 4 set the Mass intention flag, 5 delete).
        /// Parameters: @ActionId, @ParishId, @UserId, @Id, @Audience, @Category, @Status, @IncludedInMassIntentions, the paging parameters.
        /// </summary>
        public const string PrayerAdminRequestManage = "Parish.usp_PrayerRequest_Manage";

        /// <summary>
        /// The prayer chain members selected by @ActionId (1 add, 2 remove, 3 list with the count). Parameters: @ActionId, @ParishId, @UserId, @Id, @MemberId,
        /// @PageNumber, @PageSize, @Search.
        /// </summary>
        public const string PrayerChainManage = "Parish.usp_PrayerChain_Manage";

        /// <summary>
        /// The mysteries and the prayers of the Rosary (two result sets, no parameters).
        /// </summary>
        public const string RosaryGet = "Parish.usp_Rosary_Get";

        /// <summary>
        /// The member novenas selected by @ActionId (1 list with the checked days and the count, 2 join, 3 update the join, 4 leave, 5 check a day). Parameters: @ActionId,
        /// @ParishId, @UserId, @Id, @DayNo, @ReminderTime, @Intention, @PageNumber, @PageSize.
        /// </summary>
        public const string NovenaManage = "Parish.usp_Novena_Manage";

        /// <summary>
        /// The Mass readings of today (two result sets: the date with the USCCB page, then the readings). Parameter: @ParishId.
        /// </summary>
        public const string ReadingGet = "Parish.usp_Reading_Get";

        /// <summary>
        /// Saves one day of church-wide readings copied from the USCCB page (fills the text, adds the missing kinds and the day row). Parameters: @ReadingDate, @Title, @Translation, @SourceUrl, @SectionsJson.
        /// </summary>
        public const string ReadingSaveFeed = "Parish.usp_Reading_SaveFeed";

        /// <summary>
        /// The member reading plan selected by @ActionId (1 get the plan of today with the caller's progress, 2 toggle a passage). Parameters: @ActionId, @ParishId, @UserId, @Id, @Position.
        /// </summary>
        public const string ReadingPlanManage = "Parish.usp_ReadingPlan_Manage";

        /// <summary>
        /// The Today tab of the member Prayer page (five result sets: the date, the liturgical day, the candles, the caller's novena in progress, the Angelus). Parameters: @ParishId, @UserId.
        /// </summary>
        public const string PrayerTodayGet = "Parish.usp_PrayerToday_Get";

        /// <summary>
        /// The votive candles selected by @ActionId (1 light a candle). Parameters: @ActionId, @ParishId, @UserId, @Intention.
        /// </summary>
        public const string CandleManage = "Parish.usp_Candle_Manage";

        /// <summary>
        /// The member prayer journal selected by @ActionId (1 list with the count, 2 add, 3 delete). Parameters: @ActionId, @ParishId, @UserId, @Id, @Entry, @PageNumber, @PageSize.
        /// </summary>
        public const string PrayerJournalManage = "Parish.usp_PrayerJournal_Manage";

        /// <summary>
        /// The Catholic resources (two result sets: the links, then the parish items). Parameter: @ParishId.
        /// </summary>
        public const string ResourceGet = "Parish.usp_Resource_Get";

        /// <summary>
        /// The stored file of one resource of the parish (one row OriginalFileName, StoredFileName, or none when the resource is not the parish's or has no file). Parameters: @ParishId, @Id.
        /// </summary>
        public const string ResourceGetFile = "Parish.usp_Resource_GetFile";

        /// <summary>
        /// The Livestream tab (four result sets: the featured event, the upcoming events, the recorded homilies, the formation videos with the caller progress). Parameters: @ParishId, @UserId.
        /// </summary>
        public const string LivestreamGet = "Parish.usp_Livestream_Get";

        /// <summary>
        /// The video progress of a member selected by @ActionId (1 save the progress). Parameters: @ActionId, @ParishId, @UserId, @Id, @Status.
        /// </summary>
        public const string VideoManage = "Parish.usp_Video_Manage";

        /// <summary>
        /// The adoration hours selected by @ActionId (1 get a day with its hours, 2 sign up, 3 cancel). Parameters: @ActionId, @ParishId, @UserId, @Id, @DayDate.
        /// </summary>
        public const string AdorationManage = "Parish.usp_Adoration_Manage";

        /// <summary>
        /// The staff livestream events selected by @ActionId (1 list, 2 save, 3 delete). Parameters: @ActionId, @ParishId, @UserId, @Id, @Title, @Presider, @StartsAt, @EndsAt, @WhenText, @Tag,
        /// @StreamUrl, @ReplayUrl and the paging parameters.
        /// </summary>
        public const string LivestreamEventManage = "Parish.usp_LivestreamEvent_Manage";

        /// <summary>
        /// The staff videos selected by @ActionId (1 list, 2 save, 3 delete). Parameters: @ActionId, @ParishId, @UserId, @Id, @Kind, @Title, @Subtitle, @Category, @DurationSeconds, @VideoUrl,
        /// @PublishedOn, @SortOrder and the paging parameters.
        /// </summary>
        public const string ParishVideoManage = "Parish.usp_ParishVideo_Manage";

        /// <summary>
        /// The staff adoration hours selected by @ActionId (1 list, 2 save, 3 delete). Parameters: @ActionId, @ParishId, @UserId, @Id, @DayDate, @StartHour, @EndHour, @Location and the paging parameters.
        /// </summary>
        public const string AdorationHourManage = "Parish.usp_AdorationHour_Manage";

        /// <summary>
        /// The staff daily readings selected by @ActionId (1 list, 2 save, 3 delete).
        /// </summary>
        public const string ParishDailyReadingManage = "Parish.usp_ParishDailyReading_Manage";

        /// <summary>
        /// The staff reading plans selected by @ActionId (1 list, 2 save with passages, 3 delete, 4 get one with passages).
        /// </summary>
        public const string ParishReadingPlanManage = "Parish.usp_ParishReadingPlan_Manage";

        /// <summary>
        /// The staff novenas selected by @ActionId (1 list, 2 save, 3 delete).
        /// </summary>
        public const string ParishNovenaManage = "Parish.usp_ParishNovena_Manage";

        /// <summary>
        /// The staff liturgical days selected by @ActionId (1 list, 2 save, 3 delete).
        /// </summary>
        public const string LiturgicalDayManage = "Parish.usp_LiturgicalDay_Manage";

        /// <summary>
        /// The staff resources selected by @ActionId (1 list, 2 save, 3 delete, 4 set the file, 5 clear the file).
        /// </summary>
        public const string CatholicResourceManage = "Parish.usp_CatholicResource_Manage";

        /// <summary>
        /// The staff rosary gatherings selected by @ActionId (1 list, 2 save, 3 delete).
        /// </summary>
        public const string RosaryGatheringManage = "Parish.usp_RosaryGathering_Manage";

        /// <summary>
        /// The rosary gatherings of the parish for the member page (no ActionId).
        /// </summary>
        public const string RosaryGatheringGet = "Parish.usp_RosaryGathering_Get";

        /// <summary>
        /// The member's going-live notice selected by @ActionId (1 get, 2 set).
        /// </summary>
        public const string LivestreamReminderManage = "Parish.usp_LivestreamReminder_Manage";

        /// <summary>
        /// The staff Go Live action of a livestream event (no ActionId).
        /// </summary>
        public const string LivestreamEventGoLive = "Parish.usp_LivestreamEvent_GoLive";

        /// <summary>
        /// The staff list of the members of a novena (no ActionId, paged).
        /// </summary>
        public const string NovenaMemberList = "Parish.usp_NovenaMember_List";

        /// <summary>
        /// The staff list of the adorers of an adoration hour (no ActionId, paged).
        /// </summary>
        public const string AdorationAdorerList = "Parish.usp_AdorationAdorer_List";

        /// <summary>The table type of the days of a mass schedule (DayId).</summary>
        public const string MassScheduleDayType = "Parish.MassScheduleDayType";

        /// <summary>The table type of the times of a mass schedule (RowNo, StartsAt, PlaceId, LanguageId, Note).</summary>
        public const string MassScheduleTimeType = "Parish.MassScheduleTimeType";

        /// <summary>
        /// The places of the mass schedule selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list with InUse). Parameters: @ActionId, @ParishId,
        /// @Id, @Name, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string MassPlaceManage = "Parish.usp_MassPlace_Manage";

        /// <summary>The readings of the liturgy calendar (ParishAcutis.LiturgyReading) between two dates. Parameters: @FromDate, @ToDate.</summary>
        public const string LiturgyCalendarGet = "Parish.usp_LiturgyCalendar_Get";

        /// <summary>
        /// The Parish Calendar (script 851) selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 the entries of a date range, 6 the active
        /// categories). Parameters: @ActionId, @ParishId, @Id, the item columns, @FromDate, @ToDate, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string ParishCalendarManage = "Parish.usp_ParishCalendar_Manage";

        /// <summary>
        /// The worship settings of the parish (the twelve default times and the office periods, script 887) selected by @ActionId (1 save: insert or update the row
        /// of the parish and replace its office periods in one transaction, 2 get: the row, then the office periods). Parameters: @ActionId, @ParishId, the twelve
        /// @...StartsAt / @...EndsAt times, @OfficeTimings (<see cref="ParishOfficeTimingType"/>), @UpdatedBy.
        /// </summary>
        public const string WorshipSettingManage = "Parish.usp_WorshipSetting_Manage";

        /// <summary>The table type of the office periods of a parish (RowNo, DayId, OpensAt, ClosesAt), script 887.</summary>
        public const string ParishOfficeTimingType = "Parish.ParishOfficeTimingType";

        /// <summary>
        /// The worship services and templates of the parish selected by @ActionId (1 insert, 2 update with @IsTemplate, 3 delete, 4 get by id, 5 one page then the
        /// count (@IsTemplate 1 the templates only), 6 clone @Id with its teams, members, items, songs and rehearsals in one transaction, 7 remove the template flag).
        /// Parameters: @ActionId, @ParishId, @Id, @Title, @ServiceDate, @StartsAt, @EndsAt, @Place, @ScheduleMemo, @IsTemplate, @CreatedBy, @UpdatedBy,
        /// @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string WorshipServiceManage = "Parish.usp_WorshipService_Manage";

        /// <summary>
        /// The schedule items of a worship service selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the song ids, 5 the items of a service,
        /// 6 options: the teams of the service and the songs of the parish). Parameters: @ActionId, @ParishId, @ServiceId, @Id, @Title, @Duration, @OrderNo,
        /// @TeamId, @LedBy, @StatusId, @Songs (<see cref="WorshipItemSongType"/>), @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string WorshipServiceItemManage = "Parish.usp_WorshipServiceItem_Manage";

        /// <summary>The table type of the songs of a schedule item (SongId).</summary>
        public const string WorshipItemSongType = "Parish.WorshipItemSongType";

        /// <summary>
        /// The rehearsals of a worship service selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 the rehearsals of a service, 6 the items of the
        /// service). Parameters: @ActionId, @ParishId, @ServiceId, @Id, @ItemId, @Title, @RehearsalDate, @StartsAt, @EndsAt, @StatusId, @Description, @CreatedBy,
        /// @UpdatedBy.
        /// </summary>
        public const string RehearsalManage = "Parish.usp_Rehearsal_Manage";

        /// <summary>
        /// The worship teams of the parish (@ServiceId NULL) or of one service selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the members,
        /// 5 the teams of the scope, 6 options: the worship roles and the sign-in roles, 7 the active users of the parish, filtered by @RoleId). Parameters:
        /// @ActionId, @ParishId, @ServiceId, @Id, @Name, @Description, @RoleId, @Members (<see cref="WorshipTeamMemberType"/>), @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string WorshipTeamManage = "Parish.usp_WorshipTeam_Manage";

        /// <summary>The table type of the members of a worship team (UserId, RoleId, IsActive).</summary>
        public const string WorshipTeamMemberType = "Parish.WorshipTeamMemberType";

        /// <summary>
        /// The worship roles of the parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list with InUse). Parameters: @ActionId, @ParishId,
        /// @Id, @Name, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string WorshipRoleManage = "Parish.usp_WorshipRole_Manage";

        /// <summary>
        /// The pastor message of the parish selected by @ActionId (1 save: insert or update the row of the parish, 2 get the message with its last change).
        /// Parameters: @ActionId, @ParishId, @Message, @UpdatedBy.
        /// </summary>
        public const string PastorMessageManage = "Parish.usp_PastorMessage_Manage";

        /// <summary>
        /// The announcements of the parish and the diocese announcements addressed to it, selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with
        /// the audience, 5 one page then the count, 6 the audiences a parish may address). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Title,
        /// @Content, @DateFrom, @DateTo, @Audiences (<see cref="AnnouncementAudienceType"/>), @FromDate, @ToDate, @PageNumber, @PageSize, @Search, @SortBy,
        /// @SortDescending.
        /// </summary>
        public const string AnnouncementManage = "Parish.usp_Announcement_Manage";

        /// <summary>The table type of the audience of an announcement (AudienceId).</summary>
        public const string AnnouncementAudienceType = "dbo.AnnouncementAudienceType";

        /// <summary>
        /// The connect cards of the parish selected by @ActionId (1 insert, 2 update: Result and PreviousFileName, 3 delete, 4 get by id: the card, its audience,
        /// its gallery images, 5 one page of the cards the caller may see then the count, 6 options: the card types and the roles, 7 add a gallery image, 8 remove
        /// a gallery image: Result and StoredFileName, 9 the file of one gallery image, 10 the file of the background). Parameters: @ActionId, @ParishId,
        /// @UserId, @RoleId, @Id, @TypeId, @Name, @DateFrom, @DateTo, @Link, @Content, @Footer, @BackgroundOriginalName, @BackgroundStoredName,
        /// @RemoveBackground, @Audiences (<see cref="ConnectCardAudienceType"/>), @ImageId, @OriginalFileName, @StoredFileName, @SizeBytes, @PageNumber,
        /// @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string ConnectCardManage = "Parish.usp_ConnectCard_Manage";

        /// <summary>The table type of the roles a connect card is shown to (RoleId).</summary>
        public const string ConnectCardAudienceType = "Parish.ConnectCardAudienceType";

        /// <summary>
        /// The categories of the Virtual Store of the parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 one page then the count, 6 the
        /// categories in use). Parameters: @ActionId, @ParishId, @UserId, @Id, @Name, @Description, @DisplayOrder, @IsInUse, @PageNumber, @PageSize, @Search,
        /// @SortBy, @SortDescending.
        /// </summary>
        public const string StoreCategoryManage = "Parish.usp_StoreCategory_Manage";

        /// <summary>
        /// The units of the Virtual Store (the system units and the units of the parish) selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 one page
        /// then the count). Parameters: @ActionId, @ParishId, @UserId, @Id, @Name, @IsActive, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreUnitManage = "Parish.usp_StoreUnit_Manage";

        /// <summary>
        /// The items of the Virtual Store of the parish (the staff side) selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id: the item then its photos,
        /// 5 one page then the count, 6 options: four lists, 7 status of one or many items, 8 quantity, 9 quantity grid, 10 add a photo, 11 remove a photo: Result and
        /// StoredFileName, 12 main photo, 13 the file of one photo, 14 the last 20 changes). Parameters: @ActionId, @ParishId, @UserId, @Id, @CategoryId, @Name,
        /// @Code, @ShortDescription, @FullDescription, @Quantity, @UnitId, @LowStockLevel, @Price, @PriceNote, @IsFeatured, @NewUntil, @NotesForOffice,
        /// @PublishStatus, @RowVersion, @Reason, @IsAdjustment, @Operation, @Ids (<see cref="StoreIdType"/>), @Quantities (<see cref="StoreQuantityType"/>),
        /// @ImageId, @OriginalFileName, @StoredFileName, @SizeBytes, @AvailabilityId, @FeaturedOnly, @StaleOnly, @PageNumber, @PageSize, @Search, @SortBy,
        /// @SortDescending.
        /// </summary>
        public const string StoreItemManage = "Parish.usp_StoreItem_Manage";

        /// <summary>
        /// The dashboard of the Virtual Store for the staff of the parish (one job, so no @ActionId): four result sets, the counts of the items, the price flags of the
        /// store, the items by category and the recently updated items. Parameter: @ParishId.
        /// </summary>
        public const string StoreItemOverview = "Parish.usp_StoreItem_GetOverview";

        /// <summary>
        /// The Virtual Store as the members see it, selected by @ActionId (1 banner then the hours, 2 one page of the published items then the count, 3 one item then
        /// its photos, 4 the featured items then the new arrivals, 5 the categories with published items, 6 the file of one photo). Parameters: @ActionId,
        /// @ParishId, @Id, @CategoryId, @AvailabilityId, @ImageId, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreCatalogManage = "Parish.usp_StoreCatalog_Manage";

        /// <summary>
        /// The store settings of the parish selected by @ActionId (1 get then the hours, 2 save). Parameters: @ActionId, @ParishId, @UserId, @IsEnabled, @StoreName,
        /// @About, @Location, @MapLink, @ContactPhone, @ContactEmail, @HoursNote, @NoticeText, @NoticeFrom, @NoticeTo, @ShowPrices, @Currency, @ShowQuantity,
        /// @StaleAfterDays, @DefaultLowStock, @Hours (<see cref="StoreHourType"/>).
        /// </summary>
        public const string StoreSettingManage = "Parish.usp_StoreSetting_Manage";

        /// <summary>
        /// The stock ledger of the Virtual Store of the parish (the staff side) selected by @ActionId (1 stock in, 2 stock out, 3 adjustment, 4 reversal: one outcome row
        /// each; 5 the history, 6 the stock balance, 8 the movement report and 9 the low stock list: one page then the count (the report then its totals); 7 the summary
        /// cards; 10 the bulk adjustment; 11 the item options). Parameters: @ActionId, @ParishId, @UserId, @ItemId, @Quantity, @CountedQuantity, @SourceType,
        /// @ReasonCode, @Reason, @Reference, @Notes, @MovementDate, @LinkedMovementId, @IdempotencyKey, @Adjustments (<see cref="StoreAdjustmentType"/>), @CategoryId,
        /// @AvailabilityId, @MovementType, @DateFrom, @DateTo, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreInventoryManage = "Parish.usp_StoreInventory_Manage";

        /// <summary>
        /// The Stock In grid of the Virtual Store: many items received together in one transaction. Parameters: @ParishId, @UserId, @SourceType, @Reference, @Notes, @MovementDate,
        /// @IdempotencyKey, @Rows (<see cref="StoreStockInType"/>). Answers one outcome row: the number of items stocked in, or a StoreSaveStatus.
        /// </summary>
        public const string StoreInventoryStockInBulk = "Parish.usp_StoreInventory_StockInBulk";

        /// <summary>The table type of the Stock In grid (ItemId, Quantity).</summary>
        public const string StoreStockInType = "Parish.StoreStockInType";

        /// <summary>The table type of a bulk adjustment (ItemId, CountedQuantity, Reason).</summary>
        public const string StoreAdjustmentType = "Parish.StoreAdjustmentType";

        /// <summary>
        /// The physical sales, returns, sales settings and sales reports of the Virtual Store (Phase B) selected by @ActionId (1 create a sale, 2 get a sale, 3 sales history, 4 sales
        /// summary, 5 items for a sale, 6 members for a sale, 7 create a return, 8 returns list, 9 get a return, 10 get the sales settings, 11 save the sales settings, 12 daily sales,
        /// 13 item sales, 14 payment summary, 15 sale options). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @MemberId, @CustomerName, @DiscountType, @DiscountValue, @Notes,
        /// @IdempotencyKey, @Lines (<see cref="StoreSaleLineType"/>), @Payments (<see cref="StoreSalePaymentType"/>), @SaleId, @ReceiptNumber, @DateFrom, @DateTo, @PaymentMethod,
        /// @SaleStatus, @CategoryId, @Reason, @RefundMethod, @ReturnLines (<see cref="StoreReturnLineType"/>), @ReturnId, @TaxRate, @ReceiptPrefix, @ReceiptFooter, @ReturnPeriodDays,
        /// @StaffMaxDiscountPercent, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreSaleManage = "Parish.usp_StoreSale_Manage";

        /// <summary>The table type of the lines of a sale (ItemId, Quantity).</summary>
        public const string StoreSaleLineType = "Parish.StoreSaleLineType";

        /// <summary>The table type of the payments of a sale (Method, Amount, Reference).</summary>
        public const string StoreSalePaymentType = "Parish.StoreSalePaymentType";

        /// <summary>The table type of the lines of a return (SaleLineId, Quantity, Restock).</summary>
        public const string StoreReturnLineType = "Parish.StoreReturnLineType";

        /// <summary>
        /// The member shopping of the Virtual Store (Phase C, script 585) selected by @ActionId (1 shop options, 2 get the cart, 3 save a cart line, 4 clear the cart, 5 place the order,
        /// 6 my orders, 7 my order, 8 cancel my order, 9 my receipts, 10 my receipt, 11 my returns). Parameters: @ActionId, @ParishId, @UserId, @ItemId, @Quantity, @Notes,
        /// @IdempotencyKey, @OrderId, @Reason, @OrderStatus, @SaleId, @ReceiptNumber, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreShopManage = "Parish.usp_StoreShop_Manage";

        /// <summary>
        /// The order queue, order settings and the expiry job of the Virtual Store (Phase C, script 585) selected by @ActionId (1 orders list, 2 get an order, 3 order cards, 4 change the
        /// status, 5 complete an order, 6 cancel an order, 7 extend the hold, 8 get the order settings, 9 save the order settings, 10 expire the orders). Parameters: @ActionId, @ParishId,
        /// @UserId, @OrderId, @OrderStatus, @ToStatus, @MemberId, @DateFrom, @DateTo, @ExpiringHours, @Note, @Reason, @Hours, @Notes, @IdempotencyKey, @Payments
        /// (<see cref="StoreSalePaymentType"/>), @OrderingEnabled, @ReservationHours, @MaxOpenOrdersPerMember, @MaxLinesPerOrder, @PickupInstructions, @Batch, @PageNumber, @PageSize,
        /// @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreOrderManage = "Parish.usp_StoreOrder_Manage";

        /// <summary>
        /// The delivery of the Virtual Store (Phase E, script 590) selected by @ActionId (1 zones list, 2 get a zone, 3 save a zone, 4 delete a zone, 5 delivery queue, 6 get a delivery,
        /// 7 pack, 8 ship, 9 out for delivery, 10 delivered, 11 delivery failed, 12 return to the parish). Parameters: @ActionId, @ParishId, @UserId, @OrderId, @ZoneId, @Name,
        /// @ZipPrefixes, @Fee, @FreeAbove, @IsActive, @OrderStatus, @DateFrom, @DateTo, @Note, @Reason, @Carrier, @TrackingNumber, @Payments (<see cref="StoreSalePaymentType"/>),
        /// @Damaged (<see cref="StoreDeliveryDamagedType"/>), @IdempotencyKey, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StoreDeliveryManage = "Parish.usp_StoreDelivery_Manage";

        /// <summary>The delivery report of the Virtual Store (script 599): the delivery orders placed in a range by status, zone and carrier. Parameters: @ParishId, @DateFrom, @DateTo.</summary>
        public const string StoreDeliveryReport = "Parish.usp_StoreDelivery_Report";

        /// <summary>The table type of the damaged items of a return to the parish (ItemId).</summary>
        public const string StoreDeliveryDamagedType = "Parish.StoreDeliveryDamagedType";

        /// <summary>
        /// The online card payment of the Virtual Store (Phase D, scripts 595 and 598) selected by @ActionId (1 settings and account status, 2 save settings, 3 save the account,
        /// 4 start an attempt, 5 record the gateway answer of the start, 6 apply a gateway event (the callback), 7 payment status of an order, 8 payments queue, 9 one payment,
        /// 10 expire stale attempts and list the refunds due (the job), 11 request a refund, 12 record a refund result, 13 payments report, 14 mark a manual refund done, 15 refunds
        /// waiting to be sent). Parameters: @ActionId, @ParishId, @UserId, @OrderId, @AttemptId, @RefundId, @ReturnId, @OnlinePaymentEnabled, @AllowPayAtPickup, @PaymentHoldMinutes,
        /// @ProviderOrganizationId, @OrgKey, @EncryptionKey, @IsActive, @IsCardEnabled, @FromProvider, @IdempotencyKey, @PageExpiresAt, @GatewayReference, @GatewayStatus, @EventKey,
        /// @BodyHash, @Amount, @FailureCode, @RefundStatus, @GatewayRefundReference, @Reason, @ManualOnly, @AttemptStatus, @DateFrom, @DateTo, @Batch, @PageNumber, @PageSize,
        /// @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string StorePaymentManage = "Parish.usp_StorePayment_Manage";

        /// <summary>MattMoney keys and methods of a parish selected by @ActionId (1 the keys for a provider call, 2 the settings for the Admin, 3 save). Parameters: @ActionId, @ParishId, @UserId, @ProviderOrganizationId, @OrgKey, @AppKey, @EncryptionKey, @IsCardEnabled, @IsAchEnabled.</summary>
        public const string StorePaymentAccountManage = "Parish.usp_StorePaymentAccount_Manage";

        /// <summary>The payment attempts that carry a MattMoney transaction reference (the lookup of the webhook). Parameter: @GatewayReference.</summary>
        public const string StorePaymentFindByReference = "Parish.usp_StorePayment_FindByReference";

        /// <summary>Writes the payment method and MattMoney's fuzeID on a payment attempt (script 670 (former 640)). Parameters: @ParishId, @AttemptId, @MethodType, @CardType, @Last4, @ExpirationMonth, @ExpirationYear, @AchHolderType, @HolderFirstName, @HolderLastName, @Token, @TokenSf, @FuzeId.</summary>
        public const string StorePaymentMethodRecord = "Parish.usp_StorePaymentMethod_Record";

        /// <summary>The table type of the items of a status change (Id).</summary>
        public const string StoreIdType = "Parish.StoreIdType";

        /// <summary>The table type of the quantity grid (ItemId, Quantity).</summary>
        public const string StoreQuantityType = "Parish.StoreQuantityType";

        /// <summary>The table type of the opening hours of the store (DayOfWeek, IsOpen, OpenTime, CloseTime).</summary>
        public const string StoreHourType = "Parish.StoreHourType";

        /// <summary>
        /// The blog (@Kind 1) and forum (@Kind 2) posts of the parish selected by @ActionId (1 insert, 2 update: Result and PreviousFileName, the image changes
        /// only when @ImageStoredName is given or @RemoveImage is set, 3 delete, 4 get by id: the post, its tags, its live comments, 5 one page then the count,
        /// 6 options: the categories and the tags with their post counts, 7 the image file of one post). Parameters: @ActionId, @ParishId, @Kind, @UserId,
        /// @RoleId, @Id, @Title, @PostDate, @Content, @MediaLink, @CategoryId, @IsActive, @ImageOriginalName, @ImageStoredName, @RemoveImage, @Tags
        /// (<see cref="PostTagType"/>), @TagId, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string PostManage = "Parish.usp_Post_Manage";

        /// <summary>
        /// The comments of a blog or forum post selected by @ActionId (1 insert, 2 update by the author, 3 delete by the author, the Admin or the Pastor).
        /// Parameters: @ActionId, @ParishId, @Kind, @UserId, @RoleId, @PostId, @Id, @Comment.
        /// </summary>
        public const string PostCommentManage = "Parish.usp_PostComment_Manage";

        /// <summary>
        /// The caller's like or dislike of a blog or forum post selected by @ActionId (1 set, 2 clear). Parameters: @ActionId, @ParishId, @Kind, @UserId, @PostId,
        /// @IsLike.
        /// </summary>
        public const string PostReactionManage = "Parish.usp_PostReaction_Manage";

        /// <summary>The table type of the tags of a post (TagId).</summary>
        public const string PostTagType = "Parish.PostTagType";

        /// <summary>
        /// The surveys of the parish selected by @ActionId (1 insert, 2 update, 3 delete with its questions, 4 get by id with the question count, 5 one page then
        /// the count). Parameters: @ActionId, @ParishId, @UserId, @Id, @Name, @Description, @IsActive, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string SurveyManage = "Parish.usp_Survey_Manage";

        /// <summary>
        /// The questions of a survey of the parish selected by @ActionId (1 insert, 2 update with the options matched by text, 3 delete, 4 get by id: the question
        /// then its options, 5 the questions of one survey). Parameters: @ActionId, @ParishId, @UserId, @SurveyId, @Id, @QuestionText, @FieldType, @IsRequired,
        /// @SortOrder, @Options (<see cref="SurveyOptionType"/>).
        /// </summary>
        public const string SurveyQuestionManage = "Parish.usp_SurveyQuestion_Manage";

        /// <summary>The table type of the options of a survey question (SortOrder, OptionText).</summary>
        public const string SurveyOptionType = "Parish.SurveyOptionType";

        /// <summary>
        /// The answers to the surveys of the parish selected by @ActionId (1 one page of the open surveys with the caller's answered flag then the count, 2 the
        /// form of one open survey: the survey, its questions, their options, 3 save the caller's answers once, 4 the results of a survey: the survey with its
        /// response count, its questions with their answer counts, the options with their counts, 5 one page of the text answers of a question then the count).
        /// Parameters: @ActionId, @ParishId, @UserId, @SurveyId, @QuestionId, @PageNumber, @PageSize, @Search, @Answers (<see cref="SurveyAnswerType"/>).
        /// </summary>
        public const string SurveyResponseManage = "Parish.usp_SurveyResponse_Manage";

        /// <summary>The table type of the answers of one response (QuestionId, OptionId, AnswerText).</summary>
        public const string SurveyAnswerType = "Parish.SurveyAnswerType";

        /// <summary>
        /// The audit report of the parish: one row per year with the families registered, the baptisms, the confirmations and the matrimonies (a category not
        /// asked is NULL; a wrong range answers no row). Parameters: @ParishId, @FromYear, @ToYear, @Category.
        /// </summary>
        public const string AuditReportYearly = "Parish.usp_AuditReport_Yearly";

        /// <summary>
        /// The dashboard of the parish, gated by the role's rights: seven result sets (the parish header, the access row, the figures, the banners, the current
        /// connect cards, the councils and associations with their member counts, the institutions), each empty when the parish is gone or the role may not
        /// read it. Parameters: @ParishId, @UserId, @RoleId.
        /// </summary>
        public const string DashboardGet = "Parish.usp_Dashboard_Get";

        /// <summary>
        /// The Parish 360 View of the parish (owner decision O5): seven result sets (the parish header, the access row, the counts of Parish.fn_ParishCounts, the
        /// clergy, the mission parishes, the latest entries of each register the role may read (a role 10 caller only those of the own family), the upcoming
        /// activities), each empty when the parish is gone or the role may not read it. Parameters: @ParishId, @UserId, @RoleId.
        /// </summary>
        public const string Parish360Get = "Parish.usp_Parish360_Get";

        /// <summary>
        /// The letterhead of a printed or exported report: the parish name and address, the diocese, the pastor, the logo file name and the caller's name
        /// (PrintedBy); no row when the parish is gone. Parameters: @ParishId, @UserId.
        /// </summary>
        public const string ReportHeader = "Parish.usp_Report_Header";

        /// <summary>
        /// The member reports of the parish, selected by @ActionId (1 birthdays, 2 registered members, 3 parish members, 4 member notes): one page of rows, then
        /// the total count. Parameters: @ActionId, @ParishId, @FromDate, @ToDate, @BirthFromDate, @BirthToDate, @Gender, @MaritalStatus, the paging parameters.
        /// </summary>
        public const string ReportMember = "Parish.usp_Report_Member";

        /// <summary>
        /// The member directory of the parish, selected by @ActionId (1 one page of a directory type, then the total count; 2 a family and its members).
        /// Parameters: @ActionId, @ParishId, @DirectoryType, @FamilyId, the paging parameters.
        /// </summary>
        public const string ReportDirectory = "Parish.usp_Report_Directory";

        /// <summary>
        /// The family statistics of the parish, selected by @ActionId (1 the options: the years, then the parish and its mission parishes; 2 the church row, then
        /// one row per month of @Year that has started). Parameters: @ActionId, @ParishId, @Year, @ChurchId.
        /// </summary>
        public const string ReportFamilyStatistics = "Parish.usp_Report_FamilyStatistics";

        /// <summary>
        /// The ministry reports of the parish, selected by @ActionId (1 the ministries of a kind; 2 one page of ministry members, then the total count; 3 one page
        /// of ministries with their heads, then the total count). Parameters: @ActionId, @ParishId, @Kind, @MinistryId, the paging parameters.
        /// </summary>
        public const string ReportMinistry = "Parish.usp_Report_Ministry";

        /// <summary>
        /// The sacramental reports of the parish, selected by @ActionId (1 baptism, 2 holy eucharist, 3 confirmation, 4 matrimony, 5 bereavement and funeral):
        /// one page of the live entries dated in the range, then the total count. Parameters: @ActionId, @ParishId, @FromDate, @ToDate, the paging parameters.
        /// </summary>
        public const string ReportSacrament = "Parish.usp_Report_Sacrament";

        /// <summary>
        /// The mailing labels of the parish (no @ActionId): the labels of a target (1 families, 2 members, 3 staff, 4 clergy, 5 religious men, 6 religious women)
        /// in a format (1 to 5), sorted by the name, at most @MaxRows + 1. Parameters: @ParishId, @Target, @Format, @MaxRows.
        /// </summary>
        public const string ReportMailingLabel = "Parish.usp_Report_MailingLabel";

        /// <summary>
        /// The custom reports of the parish, selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the columns, 5 list, 6 the catalogue of a type).
        /// Parameters: @ActionId, @ParishId, @Id, @ReportType, @Name, @Description, @Columns (table type <see cref="CustomReportColumnType"/>), @UserId, the paging.
        /// </summary>
        public const string CustomReportManage = "Parish.usp_CustomReport_Manage";

        /// <summary>
        /// Runs a custom report (decision P73): the chosen columns that are catalogue columns of the type, one page of rows and the count. Parameters: @ParishId,
        /// @ReportType, @Columns, @PageNumber, @PageSize.
        /// </summary>
        public const string CustomReportRun = "Parish.usp_CustomReport_Run";

        /// <summary>The table type of the chosen columns of a custom report (ColumnId, SortOrder).</summary>
        public const string CustomReportColumnType = "Parish.CustomReportColumnType";

        /// <summary>
        /// The read-only Community Directory of a parish (script 860), selected by @ActionId (1 counts, 2 families page, 3 staff page, 4 ministries page of a kind;
        /// script 863: 5 parish, 6 councils, 7 council meetings, 8 schools (staff class and leadership flag since script 864, the signed-in user's children in each class since script 867), 9 search, 10 family letters). Parameters: @ActionId, @ParishId, @Kind (action 4),
        /// @Letter (action 2), the paging, @UserId (script 865: the signed-in user, left out of MessageUserId of actions 3, 5, 6 and 8).
        /// </summary>
        public const string CommunityDirectoryGet = "Parish.usp_CommunityDirectory_Get";

        /// <summary>
        /// The directory listing choices of the signed-in user's household (script 866), selected by @ActionId (1 get, with the defaults when the family has no
        /// row; 2 save, Result 1 saved or 0 the user belongs to no family of the parish). Parameters: @ActionId, @ParishId, @UserId, @IsListed, @ShowChildren,
        /// @ShowPhone, @ShowEmail, @ShowAddress, @ShowMinistries, @AllowMessages.
        /// </summary>
        public const string FamilyDirectoryListingManage = "Parish.usp_FamilyDirectoryListing_Manage";

        /// <summary>
        /// The "Who to contact for..." list of the Community Directory (script 868), selected by @ActionId (1 insert: the new id, -1 the topic exists, -2 the
        /// parish has 50 rows, -3 the message person is not a priest or staff member of the parish with an active sign-in; 2 update: 1, 0 not found, -1, -3;
        /// 3 delete (soft): 1 or 0; 4 get one row; 5 the list by order and topic with MessageUserName and CanMessage; 6 the people a topic may write to).
        /// Parameters: @ActionId, @ParishId, @UserId, @Id, @Topic, @ContactName, @Phone, @Email, @MessageUserId, @SortOrder.
        /// </summary>
        public const string DirectoryContactManage = "Parish.usp_DirectoryContact_Manage";

        /// <summary>
        /// The document categories of the Document Library (script 910), selected by @ActionId (1 insert: the new id, 0 the parish is gone, -99 the name exists;
        /// 2 update: 1, 0 not found, -99; 3 delete (soft): 1, 0, -4 the category holds documents; 4 get by id; 5 one page of the categories with their document
        /// counts, then the count; the six default categories are added first when the parish has none). Parameters: @ActionId, @ParishId, @UserId, @Id, @Name,
        /// @Description, @SortOrder, @IsActive, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string DocumentCategoryManage = "Parish.usp_DocumentCategory_Manage";

        /// <summary>
        /// The documents of the Document Library (script 911), selected by @ActionId (1 insert: the new id or a refusal; 2 update: 1 or a refusal; 3 delete
        /// (soft); 4 get by id: the document, then its current files; 5 one page of the documents, then the count; 6 options: the active categories, the active
        /// languages, the access modes, the statuses; 7 remove the current file of a language; 8 set the status; 9 the stored file of one file row, for the staff
        /// preview; DC2, script 915: 10 who previewed or downloaded one document, then the count; 11 the portal pages a Link document may open; 12 the activity
        /// report of a period, then the count; 13 the published documents expiring in the next 30 days, then the count). Actions 1 and 8 answer Result and
        /// NotifiedCount (the publish notification of section 9). Refusals: 0 not found, -2 category, -3 language, -5 featured limit, -6 files and access mode,
        /// -7 last file, -8 a portal link that is not a parishioner's page, -99 title exists. Parameters: @ActionId, @ParishId, @UserId, @Id, @CategoryId, @Title,
        /// @Description, @AccessMode, @LinkUrl, @Keywords, @TagText, @TagDate, @IsFeatured, @PublishFrom, @ExpireOn, @Status, @ShowDescription, @ShowFileType,
        /// @ShowFileSize, @ShowUpdatedDate, @ShowLanguage, @ShowUploadedBy, @ShowTag, @RemindDue, @NotifyParishioners, @NotifyTitle, @FileId, @LanguageId,
        /// @OriginalFileName, @StoredFileName, @FileExtension, @ContentType, @SizeBytes, @ActivityType, @StartDate, @EndDate, @PageNumber, @PageSize, @Search,
        /// @SortBy, @SortDescending. DC3, script 919: mode 4 Online Form; @Audience, @AudienceFamilyIds (table type <see cref="IdType"/>), @IsPersonalised,
        /// @FieldMap (table type <see cref="DocumentFieldMapType"/>); 4 also the audience families and the field maps; 5 also Audience, IsPersonalised,
        /// SubmissionCount; 6 also the audiences and the form field types; 14 one page of the families of the parish for the audience picker, then the count;
        /// 15 replace the field map of one current PDF file of a personalised document. Refusals -9 audience, -10 personalisation, -11 an online form
        /// without an active field.
        /// </summary>
        public const string DocumentManage = "Parish.usp_Document_Manage";

        /// <summary>
        /// The Documents Center of the parishioners (script 912), selected by @ActionId (1 summary: the active categories with their live document counts, the
        /// featured live documents, their languages; 2 one page of the live documents, their languages, then the count; 3 the file of a live document for a
        /// preview or a download: Result 1, 0 not found, -6 a Link document, -7 a View Only document asked for as a download; 4 record a preview or download;
        /// DC2, script 916: 1 also the IsSaved flag and the saved and download counts; 2 also the Saved filter and the office phone of an empty page; 5 save a
        /// live document: 1 or 0; 6 unsave: 1; 7 the user's downloads of the last 90 days, then the count). Every hidden detail is answered NULL. Parameters:
        /// @ActionId, @ParishId, @UserId, @Id, @CategoryId, @LanguageId, @FileType, @ActivityType, @SavedOnly, @FileId, @PageNumber, @PageSize, @Search, @SortBy,
        /// @SortDescending. DC3, script 920: every action sees only the documents visible to the user (All Parishioners, or a Selected Families document of
        /// the user's family); 1 and 2 also IsPersonalised; 3 also IsPersonalised and -8 an Online Form; 8 an online form with its active fields; 9 submit a
        /// form (@Answers, table type <see cref="DocumentFormAnswerType"/>, @NotifyTitle): Result, SubmissionId, NotifiedCount; 10 the user's form
        /// submissions, then the count; 11 the field map of a file and the user's own data for a personalised PDF.
        /// </summary>
        public const string DocumentCenterManage = "Parish.usp_DocumentCenter_Manage";

        /// <summary>
        /// The online forms of the Document Library (script 921, phase DC3), selected by @ActionId (1 save the whole form from @Fields, table type
        /// <see cref="DocumentFormFieldType"/>: 1, 0 not an online form, -2 a field of another form, -3 the type of an answered field, -4 more than 40 active
        /// fields, -11 a published form without an active field; 2 mark a submission reviewed: 1 or 0; 3 the form and every field with HasAnswers; 4 one
        /// submission and its answers; 5 one page of the submissions of a form, then the count; 6 the export rows: the form, the columns, the rows, the count,
        /// the answers). Parameters: @ActionId, @ParishId, @UserId, @Id, @Status, @Fields, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string DocumentFormManage = "Parish.usp_DocumentForm_Manage";

        /// <summary>
        /// The due-date reminder of the documents (script 917, phase DC2; no ActionId, called only by DocumentReminderWorker): at most @BatchSize live documents
        /// with the reminder ticked whose tag date is within @DaysBefore days get one portal notification per parishioner, once per tag date. One row: Documents,
        /// Notifications. Parameters: @DaysBefore, @BatchSize, @Title.
        /// </summary>
        public const string DocumentReminderSend = "Parish.usp_DocumentReminder_Send";
    }
}
