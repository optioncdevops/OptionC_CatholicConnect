namespace CatholicConnect.Diocese.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Diocese microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Diocese schema (Diocese.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Diocese.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Diocese.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example DioceseManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Diocese operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string DioceseManage = "Diocese.usp_Diocese_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;DioceseResult&gt;(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One account (by e-mail or id) with PasswordMatches, its held roles and its menu, three result sets. Parameters: @Email, @UserId, @RoleId, @Password.</summary>
        public const string AuthenticationGetUser = "Diocese.usp_Authentication_GetUser";

        /// <summary>The id of the live account with an e-mail in the diocese CFR named, allowed to use the Diocese portal (script 159). Parameters: @Email, @DioceseId.</summary>
        public const string AuthenticationFindLaunchUser = "Diocese.usp_Authentication_FindLaunchUser";

        /// <summary>Replaces the password when the current one is right (encrypted in SQL). Parameters: @UserId, @CurrentPassword, @NewPassword, @UpdatedBy. Returns RowsAffected.</summary>
        public const string AuthenticationChangePassword = "Diocese.usp_Authentication_ChangePassword";

        /// <summary>The access of the signed-in user to one feature (0 Deny, 1 Read/Write, 2 Read Only). Parameters: @DioceseId, @UserId, @RoleId, @FeatureId.</summary>
        public const string ModuleRightGetAccess = "Diocese.usp_ModuleRight_GetAccess";

        /// <summary>Consumes a sign-in-as transfer made by an Acutis administrator (dbo.usp_LoginTransfer_Manage ActionId 3; script 076, shared by the Acutis, Diocese and Parish APIs).</summary>
        public const string LoginTransferManage = "dbo.usp_LoginTransfer_Manage";

        /// <summary>The diocese row. Parameters: @DioceseId.</summary>
        public const string DioceseGetProfile = "Diocese.usp_Diocese_GetProfile";

        /// <summary>The lists of the diocese form: bishops, priests, countries, states (four result sets). Parameters: @DioceseId.</summary>
        public const string DioceseGetOptions = "Diocese.usp_Diocese_GetOptions";

        /// <summary>Updates the diocese (Result 1 updated, 0 not found, -2 invalid person, -3 state not in country, -4 name exists, -5 a joined on date conflicts with the leadership history). Parameters: @DioceseId, the form fields, the four joined on dates, @UpdatedBy.</summary>
        public const string DioceseUpdateProfile = "Diocese.usp_Diocese_UpdateProfile";

        /// <summary>
        /// Vicariate operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 get list (page + total count),
        /// 6 form lists (vicars + code setting), 7 the parishes that can be added to the vicariate, 8 add parishes to the vicariate (@ParishIds, JSON array).
        /// Parameters: @ActionId, @DioceseId, @Id, the form fields, @ParishIds, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string VicariateManage = "Diocese.usp_Vicariate_Manage";

        /// <summary>
        /// Institute operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 get list (page + total count). Parameters: @ActionId, @DioceseId, @Id,
        /// @Code, @Name, @ManageBy, @IsActive, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string InstituteManage = "Diocese.usp_Institute_Manage";

        /// <summary>
        /// Leadership history operations selected by @ActionId: 1 list, 2 add a past holder, 3 update, 4 delete (a past row). Parameters: @ActionId, @DioceseId, @Id, @RoleKind, @PersonName,
        /// @StartDate, @EndDate, @Notes, @UserId.
        /// </summary>
        public const string DioceseLeadershipManage = "Diocese.usp_DioceseLeadership_Manage";

        /// <summary>
        /// Program operations selected by @ActionId: 1 insert, 2 update, 3 delete (refused while the program has activities), 4 get by id, 5 get list (page + total count).
        /// Parameters: @ActionId, @DioceseId, @Id, @Name, @EstablishedOn, @Status, @Vision, @Mission, @Description, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string ProgramManage = "Diocese.usp_Program_Manage";

        /// <summary>
        /// Activity operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id (activity + organizers), 5 get list (page + total count), 6 options (owner + Headed By choices).
        /// Parameters: @ActionId, @DioceseId, @OwnerKind, @OwnerId, @Id, the activity fields, @Organizers (JSON), @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string ActivityManage = "Diocese.usp_Activity_Manage";

        /// <summary>
        /// Minutes-of-meeting operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get (meeting, action items, attachments), 5 get list, 6 options, 7 add attachment, 8 remove attachment,
        /// 9 attachment file, 10 file names of a meeting. Parameters: @ActionId, @DioceseId, @OwnerKind, @OwnerId, @Id, the meeting fields, @ActionItems (JSON), the attachment fields,
        /// @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string MeetingManage = "Diocese.usp_Meeting_Manage";

        /// <summary>
        /// The Groups pages selected by @ActionId: 1 my groups, 2 header, 3 members, 4 activities, 5 minutes. Parameters: @ActionId, @DioceseId, @CallerId, @MinistryId and the paging parameters.
        /// </summary>
        public const string MinistryGroupManage = "Diocese.usp_MinistryGroup_Manage";

        /// <summary>
        /// Parish operations selected by @ActionId: 1 insert (with the administrator account and clergy), 2 update, 3 delete, 4 get by id (parish,
        /// mission parishes, administrator, clergy), 5 get list, 6 form lists. Parameters: @ActionId, @DioceseId, @Id, the form fields and the paging parameters.
        /// </summary>
        public const string ParishManage = "Diocese.usp_Parish_Manage";

        /// <summary>
        /// The logo of a parish of the diocese (dbo.Parish.LogoFileName, script 694), selected by @ActionId: 1 get the file name, 2 set, 3 clear; limited to a live
        /// parish (not a mission parish) of @DioceseId. Parameters: @ActionId, @DioceseId, @Id, @FileName, @UpdatedBy.
        /// </summary>
        public const string ParishLogoManage = "Diocese.usp_ParishLogo_Manage";

        /// <summary>
        /// Cluster operations selected by @ActionId (script 850, version 2 in script 857 with the parish priest @PastorId): 1 insert, 2 update, 3 delete, 4 get by id (cluster, parishes, clergy), 5 get list, 6 form lists.
        /// Parameters: @ActionId, @DioceseId, @Id, @Code, @Name, @MainParishId, @ParishIds (JSON), @Notes, @ParishId (list filter), the audit users and the paging parameters.
        /// </summary>
        public const string ClusterManage = "Diocese.usp_Cluster_Manage";

        /// <summary>
        /// General Settings operations selected by @ActionId: 1 get (settings and banners), 2 save settings, 3 add banner, 4 delete banner, 5 banner file,
        /// 6 save logo, 7 save signature, 8 logo and signature files. Parameters: @ActionId, @DioceseId, @IsAutoCode, the four @...Prefix values,
        /// @GoogleCalendarId, @GoogleCalendarUrl, @BannerId, @OriginalFileName, @StoredFileName, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string DioceseSettingManage = "Diocese.usp_DioceseSetting_Manage";

        /// <summary>
        /// Import Vicariate operations selected by @ActionId: 1 check the rows without changing anything, 2 commit all rows or none. Parameters: @ActionId, @DioceseId,
        /// @Rows (a JSON array of the rows), @CreatedBy.
        /// </summary>
        public const string VicariateImportManage = "Diocese.usp_VicariateImport_Manage";

        /// <summary>
        /// Import Parish operations selected by @ActionId: 1 check the rows without changing anything, 2 commit all rows (parish, administrator account, pastor link) or none.
        /// Parameters: @ActionId, @DioceseId, @Rows (a JSON array of the rows), @CreatedBy.
        /// </summary>
        public const string ParishImportManage = "Diocese.usp_ParishImport_Manage";

        /// <summary>
        /// Import Staff operations selected by @ActionId: 1 check the rows without changing anything, 2 commit all rows (account, role, profile, staff record) or none.
        /// Parameters: @ActionId, @DioceseId, @Rows (a JSON array of the rows), @DefaultPassword (commit only), @CreatedBy.
        /// </summary>
        public const string StaffImportManage = "Diocese.usp_StaffImport_Manage";

        /// <summary>
        /// Pastor operations selected by @ActionId: 1 insert (account, profile, sacraments, education, formation, posting), 2 update, 3 delete, 4 get by id (five result sets),
        /// 5 get list (page + total count), 6 form lists (eleven result sets), 7 file names. Parameters: @ActionId, @DioceseId, @Id, the person and login fields, the three JSON
        /// parameters (@Sacrament, @Education, @Formation), @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string PersonManage = "Diocese.usp_Person_Manage";

        /// <summary>
        /// Pastor photo and signature operations selected by @ActionId: 1 set photo, 2 set signature, 3 clear photo, 4 clear signature, 5 get file names. Parameters: @ActionId,
        /// @DioceseId, @Id, @FileName, @UpdatedBy.
        /// </summary>
        public const string PersonFileManage = "Diocese.usp_PersonFile_Manage";

        /// <summary>
        /// Staff operations selected by @ActionId: 1 insert (account, roles, profile, staff row), 2 update, 3 delete, 4 get by id (two result sets: the staff member, the role ids), 5 get list
        /// (page + total count), 6 form lists (eight result sets), 7 set photo, 8 clear photo, 9 get photo name. Parameters: @ActionId, @DioceseId, @Id, @CallerId, @Code, the account and profile
        /// fields, @RoleIds (JSON), @FileName, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string StaffManage = "Diocese.usp_Staff_Manage";

        /// <summary>
        /// Pastor Transfer operations selected by @ActionId: 1 transfer people between parishes (all or none), 2 get list (page + total count) of the pastors, associate pastors and
        /// assistant pastors with the parish they serve, 3 options (the parishes). Parameters: @ActionId, @DioceseId, @Moves (a JSON array), @TransferredBy, @ParishId and the paging parameters.
        /// </summary>
        public const string PastorTransferManage = "Diocese.usp_PastorTransfer_Manage";

        /// <summary>
        /// Ministry body operations (council, commissions, communities, associations) selected by @Kind and @ActionId: 1 insert (with the member list), 2 update, 3 delete, 4 get (body and
        /// members), 5 get list (page + total count), 6 options (roles and people), 7 member add, 8 member update, 9 member remove (7 to 9 are not exposed by the API yet).
        /// Parameters: @ActionId, @DioceseId, @Kind, @Id, @Name, @EstablishedOn, @IsActive, @Vision, @Mission, @Description, @AllowPriestNun, @AllowStaff, @Members (JSON), the member
        /// parameters, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string MinistryManage = "Diocese.usp_Ministry_Manage";

        /// <summary>
        /// One page of every ministry body of the diocese, all kinds or one (the "Ministries" page, feature 50). Read only. Parameters: @DioceseId, @Kind (NULL = every kind) and the
        /// paging parameters. Result 1: the page with the kind; result 2: TotalCount.
        /// </summary>
        public const string MinistryListAll = "Diocese.usp_Ministry_ListAll";

        /// <summary>
        /// Association process operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 list, 5 activate, 6 deactivate. Parameters: @ActionId, @DioceseId, @MinistryId, @Id,
        /// @Title, @Description, @CreatedBy, @UpdatedBy.
        /// </summary>
        public const string AssociationProcessManage = "Diocese.usp_AssociationProcess_Manage";

        /// <summary>
        /// User Rights operations selected by @ActionId: 1 roles of the diocese, 2 the rights of a role (header row, then the feature tree), 3 save the rights in one transaction (script 094).
        /// Parameters: @ActionId, @DioceseId, @RoleId, @Rights (the table type <see cref="UserRightType"/>), @UpdatedBy, @CreatedBy.
        /// </summary>
        public const string UserRightManage = "Diocese.usp_UserRight_Manage";

        /// <summary>The table type of the rights to save: FeatureId (primary key) and AccessRight (0 Deny, 1 Read/Write, 2 Read Only), script 094.</summary>
        public const string UserRightType = "Diocese.UserRightType";

        /// <summary>
        /// Data Acquisition operations selected by @ActionId over the node @SupportDataId (1 User Role, 2 Designation, 3 Education Level, 4 Program, 5 Ministries Role, 6 News Category, 7 Event Category, 8 Newsletter Publication, 9 Circular Issuer, 10 Circular Category): 1 insert, 2 update, 3 delete
        /// (nodes 1 and 6 to 10), 4 get by id, 5 get list (page + total count), script 095, latest version script 166. Parameters: @ActionId, @DioceseId, @SupportDataId, @Id, @Name, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string SupportDataManage = "Diocese.usp_SupportData_Manage";

        /// <summary>
        /// My Profile operations selected by @ActionId: 1 get, 2 save the contact details, 3 set the photo, 4 the photo file name and role, 5 country and state options (two result sets),
        /// 6 remove the photo (script 096). Parameters: @ActionId, @DioceseId, @UserId, the contact columns, @FileName, @UpdatedBy.
        /// </summary>
        public const string ProfileManage = "Diocese.usp_Profile_Manage";

        /// <summary>
        /// Forgot / reset password operations selected by @ActionId: 1 create a token for an e-mail, 2 reset the password with a token (script 097). Parameters: @ActionId, @Email, @TokenHash,
        /// @NewPassword, @ExpiryMinutes, @MaxRequests, @WindowMinutes.
        /// </summary>
        public const string PasswordResetManage = "Diocese.usp_PasswordReset_Manage";

        /// <summary>
        /// Announcement operations selected by @ActionId: 1 insert, 2 update (the author only), 3 delete (the author only), 4 get by id (row, then audience), 5 get list (page + total count),
        /// 6 audience options (script 100). Parameters: @ActionId, @DioceseId, @CallerId, @Id, @Title, @Content, @DateFrom, @DateTo, @Audiences (JSON), @FromDate, @ToDate, @CreatedBy, @UpdatedBy and
        /// the paging parameters.
        /// </summary>
        public const string AnnouncementManage = "Diocese.usp_Announcement_Manage";

        /// <summary>
        /// Bishop's message operations selected by @ActionId: 1 get, 2 save, 3 history, 4 version, 5 restore, 6 diocese time zone (scripts 158, 159). The history filter takes UTC instants (@UpdatedFromUtc inclusive, @UpdatedToUtc exclusive); save requires @ExpectedVersionNo.
        /// </summary>
        public const string BishopMessageManage = "Diocese.usp_BishopMessage_Manage";

        /// <summary>
        /// Diocese time zone operations selected by @ActionId (script 159): 1 get, 2 save. Parameters: @ActionId, @DioceseId, @TimeZoneId, @UpdatedBy.
        /// </summary>
        public const string DioceseTimeZoneManage = "Diocese.usp_DioceseTimeZone_Manage";

        /// <summary>
        /// The dashboard read (script 101), six result sets: the counts, the personal-data flag, the birthdays, the jubilees, the Bishop's message and the text of the announcements named by
        /// @AnnouncementIds. Parameters: @DioceseId, @RoleId, @AnnouncementIds (JSON array, optional).
        /// </summary>
        public const string DashboardGet = "Diocese.usp_Dashboard_Get";

        /// <summary>
        /// Report operations selected by @ActionId (script 102): 1 directory parishes, 2 directory mission parishes, 3 directory associations, 4 directory communities, 5 institutes, 6 institute
        /// members, 7 institutions, 8 pastor transfers (all of them: page + total count), 9 the parish filter of the transfer report. Parameters: @ActionId, @DioceseId, @ParishId, @InstituteId,
        /// @FromDate, @ToDate and the paging parameters.
        /// </summary>
        public const string ReportManage = "Diocese.usp_Report_Manage";

        /// <summary>
        /// Custom report operations selected by @ActionId (script 103): 1 insert, 2 update, 3 delete, 4 get by id (row, then column ids), 5 get list (page + total count), 6 the column catalogue of a
        /// type. Parameters: @ActionId, @DioceseId, @Id, @TypeId, @Name, @Description, @Columns (JSON array), @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string CustomReportManage = "Diocese.usp_CustomReport_Manage";

        /// <summary>
        /// Runs a custom report (script 103): the cells of one page of the people of the type and the total count. Parameters: @DioceseId, @TypeId, @Columns (JSON array) and the paging parameters.
        /// </summary>
        public const string CustomReportRun = "Diocese.usp_CustomReport_Run";

        /// <summary>
        /// Parish notification operations selected by @ActionId (script 146): 1 insert and deliver (the header, the target parishes and one Parish.Notification per recipient, in one
        /// transaction), 2 cancel (the bell rows soft-deleted), 3 get list (page + total count), 4 get by id (row, then target parishes), 5 options (vicariates, then parishes).
        /// Parameters: @ActionId, @DioceseId, @Id, @Title, @Content, @ToAdministrators, @ToStaff, @Scope, @VicariateId, @ParishIds (JSON array), @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string ParishNotificationManage = "Diocese.usp_ParishNotification_Manage";

        /// <summary>
        /// The legacy school system link of the signed-in account (script 157, owner decision O17): LegacyDioceseId of its live, not closed, linked diocese, the
        /// account's own LegacySiteLoginId (or NULL), UserSyncDue (version 3, script 157); no row when the diocese is not linked.
        /// Parameters: @DioceseId and @UserId (always UserContextData).
        /// </summary>
        public const string LegacyLinkGet = "Diocese.usp_LegacyLink_Get";

        /// <summary>
        /// The diocese certificate templates selected by @ActionId (script 925): 1 list, 2 create or copy, 3 layout (Report API), 4 save layout (Report API), 5 update
        /// details, 6 delete, 7 banner file, 8 set banner, 9 remove banner, 10 set for all parishes, 11 clear for all parishes. Parameters: @ActionId, @DioceseId,
        /// @SacramentType, @TemplateId, @SourceTemplateId, @Name, @Description, @Code, @Layout, @BannerFileName, @UpdatedBy.
        /// </summary>
        public const string CertificateTemplateManage = "Diocese.usp_CertificateTemplate_Manage";

    }
}
