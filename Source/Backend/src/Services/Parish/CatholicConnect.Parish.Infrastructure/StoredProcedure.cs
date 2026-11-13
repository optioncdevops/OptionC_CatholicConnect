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

        /// <summary>Replaces the password when the current one is right (encrypted in SQL). Parameters: @UserId, @CurrentPassword, @NewPassword, @UpdatedBy. Returns RowsAffected.</summary>
        public const string AuthenticationChangePassword = "Parish.usp_Authentication_ChangePassword";

        /// <summary>The access of the signed-in user to one feature (0 Deny, 1 Read/Write, 2 Read Only). Parameters: @ParishId, @UserId, @RoleId, @FeatureId.</summary>
        public const string ModuleRightGetAccess = "Parish.usp_ModuleRight_GetAccess";

        /// <summary>
        /// User Rights operations of the signed-in user's parish selected by @ActionId (1 roles of the parish, 2 get the rights of a role, 3 save the rights of a role).
        /// Parameters: @ActionId, @ParishId, @RoleId, @Rights (table type <see cref="UserRightType"/>), @UpdatedBy, @CreatedBy.
        /// </summary>
        public const string UserRightManage = "Parish.usp_UserRight_Manage";

        /// <summary>The table type of the @Rights parameter of <see cref="UserRightManage"/>: one row per feature (FeatureId int, AccessRight tinyint). A table type is named here because only a procedure call uses it.</summary>
        public const string UserRightType = "Parish.UserRightType";

        /// <summary>
        /// Data Acquisition operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 study level options) over the
        /// node @SupportDataId (1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation, 6 Blogs and Forums Category, 7 Blogs and Forums Tag).
        /// Parameters: @ActionId, @ParishId, @SupportDataId, @Id, @Name, @StudyLevelId, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string SupportDataManage = "Parish.usp_SupportData_Manage";

        /// <summary>
        /// General Settings operations of the signed-in user's parish selected by @ActionId (1 get: the settings then the banners, 2 save the settings, 3 add a banner row,
        /// 4 delete a banner row returning its stored file name, 5 the file names of one banner).
        /// Parameters: @ActionId, @ParishId, @IsAutomaticCode, the nine @...CodePrefix values, @IsMemberRegistrationEnabled, @BannerId, @OriginalFileName, @StoredFileName,
        /// @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string ParishSettingManage = "Parish.usp_ParishSetting_Manage";

        /// <summary>
        /// My Profile operations of the signed-in user selected by @ActionId (1 get, 2 save the contact details, 3 set the photo returning the previous file name,
        /// 4 the photo file name, 5 the country and state options, 6 remove the photo returning its file name).
        /// Parameters: @ActionId, @UserId, @Mobile, the mailing and physical address columns, @IsPhysicalSameAsMailing, @PhotoFileName, @UpdatedBy.
        /// </summary>
        public const string ProfileManage = "Parish.usp_Profile_Manage";

        /// <summary>
        /// The diocese (ActionId 1) and the vicariate (2) of the signed-in user's parish, read only. Parameters: @ActionId, @ParishId.
        /// </summary>
        public const string ChurchProfileGet = "Parish.usp_ChurchProfile_Get";

        /// <summary>
        /// Parish profile operations of the signed-in user's parish selected by @ActionId (1 get with the clergy and mission parishes, 2 update in one transaction returning
        /// the previous logo file name, 3 options, 4 logo file name, 5 pastors).
        /// Parameters: @ActionId, @ParishId, @Name, @Patron, @VicariateId, @PastorId, @AssociatePastorIds, @AssistantPastorIds, @StartedOn, @EstablishedOn, the address and
        /// contact columns, @Landmark, @History, @Notes, @LogoFileName, @RemoveLogo, @UpdatedBy.
        /// </summary>
        public const string ParishProfileManage = "Parish.usp_ParishProfile_Manage";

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

        /// <summary>
        /// Changes the filled fields of several families of the signed-in user's parish. Parameters: @ParishId, @Ids (table type <see cref="IdType"/>), @HomePhone,
        /// @MissionParishId, @IsActive, @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId, @CopyPhysicalToMailing, @UpdatedBy. Returns Result = the count changed.
        /// </summary>
        public const string FamilyBulkUpdate = "Parish.usp_Family_BulkUpdate";

        /// <summary>
        /// Family transfer operations of the signed-in user's parish selected by @ActionId (1 transfer in one transaction, 2 the parishes and mission parishes of the diocese,
        /// 3 the history of a family). Parameters: @ActionId, @ParishId, @FamilyId, @ToParishId, @ToMissionParishId, @PastorFeedback, @CreatedBy.
        /// </summary>
        public const string FamilyTransferManage = "Parish.usp_FamilyTransfer_Manage";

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
        /// Institution operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete with the office bearers, 4 get by id, 5 get list,
        /// 6 options: countries, states, management roles, person types, the parish's country and state).
        /// Parameters: @ActionId, @ParishId, @Id, @Code, @Name, @IsManagedByParish, @StartedOn, @EstablishedOn, @Motto, @Vision, @Mission, the place columns, @Notes,
        /// @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string InstitutionManage = "Parish.usp_Institution_Manage";

        /// <summary>
        /// Institution office bearer operations of the signed-in user's parish selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 the office bearers of an
        /// institution). Parameters: @ActionId, @ParishId, @InstitutionId, @Id, @PersonType, @PersonId, @ManagementRoleId, @DateFrom, @DateTo, @IsActive, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string InstitutionMemberManage = "Parish.usp_InstitutionMember_Manage";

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
        /// The register requests of the parish selected by @ActionId (1 a request about an entry, with a notification to the pastor; 2 approve or reject, with a
        /// notification to the requester; 3 one page then the count). Parameters: @ActionId, @ParishId, @UserId, @RoleId, @Id, @Kind, @EntryId, @RequestFor,
        /// @Reason, @Status, @DecisionNote, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string SacramentRequestManage = "Parish.usp_SacramentRequest_Manage";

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
        /// The base communities selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 one page then the count, 6 the families of one, 7 one page of its
        /// members then the count, 8 the heads of its families). Parameters: @ActionId, @ParishId, @Id, @Name, @AreaCovered, @PresidentMemberId, @EstablishedOn,
        /// @IsActive, @Description, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string BaseCommunityManage = "Parish.usp_BaseCommunity_Manage";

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
        /// count, 4 one page of its meetings then the count, 5 one meeting with its action items and attachments, 6 the file of one attachment); every read of one
        /// ministry only for a caller who holds an active member row of it. Parameters: @ActionId, @ParishId, @UserId, @Id, @MeetingId, @AttachmentId, @PageNumber,
        /// @PageSize, @Search, @SortBy, @SortDescending.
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
    }
}