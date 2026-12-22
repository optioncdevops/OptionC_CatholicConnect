namespace CatholicConnect.DPCommon.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the DPCommon library (SQL Server), shared by the Diocese and Parish services. A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name; never the sp_ prefix. The objects of this library are in dbo (owner decision 2026-11-12).
    /// - The read/write procedure of a feature is {Schema}.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is {Schema}.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose}, with the feature's XML doc that lists the ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    public static class StoredProcedure
    {
        /// <summary>
        /// Religious person operations (religious women 9, religious men 8, seminarians 35) of the signed-in user's diocese, or of the signed-in user's parish for
        /// the Parish portal, selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the sacraments and the two grids, 5 get list, 6 options,
        /// 7 photo file name, 8 set photo, 9 remove photo). Parameters: @ActionId, @DioceseId, @ParishId, @PersonType, @Id, @TargetParishId, @MissionParishId,
        /// the profile, contact and address columns, @Notes, @HasPortalAccess, @LoginEmail, @Password, @IsActive, @IsLocked, @PhotoFileName, the sacrament columns,
        /// @Educations (<see cref="ReligiousEducationType"/>), @Formations (<see cref="ReligiousFormationType"/>), @CreatedBy, @UpdatedBy, the paging parameters (scripts 072, 157:
        /// the list rows also carry the congregation of the person's membership).
        /// </summary>
        public const string ReligiousPersonManage = "dbo.usp_ReligiousPerson_Manage";

        /// <summary>The table type of the education grid of a save (RowNo, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes).</summary>
        public const string ReligiousEducationType = "dbo.ReligiousEducationType";

        /// <summary>The table type of the formation grid of a save (RowNo, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, Place).</summary>
        public const string ReligiousFormationType = "dbo.ReligiousFormationType";

        /// <summary>
        /// The congregations present in the signed-in user's diocese for one type (Religious Men / Women Congregations), selected by @ActionId (1 insert, 2 update,
        /// 3 delete, 4 get by id, 5 get list, 6 options, 7 master options, 8 province options). Parameters: @ActionId, @DioceseId, @CongregationType, @Id,
        /// @CongregationId, @ProvinceId, @ArrivedOn, @Status, the agreement and contact columns, @Notes, @CreatedBy, @UpdatedBy, the paging parameters (scripts 144, 151, 155).
        /// </summary>
        public const string CongregationPresenceManage = "dbo.usp_CongregationPresence_Manage";

        /// <summary>
        /// The requests for a new congregation, selected by @ActionId; the diocese uses 1 insert, 2 withdraw and 5 get list with its own @DioceseId and
        /// @CongregationType (3 approve and 4 reject belong to the Acutis review, 6 get by id). Parameters: @ActionId, @Id, @DioceseId, @CongregationType, @Name,
        /// @Abbreviation, @ProvinceName, @Website, @Notes, @Status, @CongregationId, @ReviewNote, @CreatedBy, @UpdatedBy, the paging parameters (scripts 144, 147).
        /// </summary>
        public const string CongregationRequestManage = "dbo.usp_CongregationRequest_Manage";

        /// <summary>
        /// The houses of a congregation present in the signed-in user's diocese, selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 options:
        /// the house types and the active houses). Parameters: @ActionId, @DioceseId, @CongregationType, @Id, @PresenceId, the house columns, @IsActive, @CreatedBy,
        /// @UpdatedBy, the paging parameters (script 150).
        /// </summary>
        public const string CongregationHouseManage = "dbo.usp_CongregationHouse_Manage";

        /// <summary>
        /// The parish links of a congregation present in the signed-in user's diocese (RC13), selected by @ActionId (1 insert, 2 update, 3 end, 4 delete, 5 get list,
        /// 6 parish options). Parameters: @ActionId, @DioceseId, @CongregationType, @Id, @PresenceId, @ParishId, @LinkKind, @StartedOn, @AgreementValidTo, @EndedOn, @Notes,
        /// @Status, @CreatedBy, @UpdatedBy, the paging parameters (script 150).
        /// </summary>
        public const string CongregationParishManage = "dbo.usp_CongregationParish_Manage";

        /// <summary>
        /// The documents of a congregation present in the signed-in user's diocese, selected by @ActionId (1 insert, 2 delete, 3 get by id, 4 get list, 5 type options).
        /// Parameters: @ActionId, @DioceseId, @CongregationType, @Id, @PresenceId, @HouseId, @DocumentTypeId, @Title, @DocumentDate, @ValidTo, @FileName,
        /// @OriginalFileName, @ContentType, @SizeBytes, @CreatedBy, @UpdatedBy, the paging parameters (script 150).
        /// </summary>
        public const string CongregationDocumentManage = "dbo.usp_CongregationDocument_Manage";

        /// <summary>
        /// The members of a congregation present in the signed-in user's diocese, selected by @ActionId (1 insert, 2 update, 3 delete (unlink), 4 get by id, 5 get list,
        /// 6 person options: the persons of the diocese and type who are not yet members). Parameters: @ActionId, @DioceseId, @CongregationType, @Id, @PresenceId,
        /// @ReligiousPersonId, @UserId, @EntryDate, @FirstProfessionDate, @PerpetualProfessionDate, @MemberStatus, @StatusDate, @Notes, @CreatedBy, @UpdatedBy, the paging
        /// parameters (scripts 154, 159, 160).
        /// </summary>
        public const string CongregationMemberManage = "dbo.usp_CongregationMember_Manage";

        /// <summary>
        /// The formation of the members of a congregation present in the signed-in user's diocese, read only, selected by @ActionId (1 formation list of a presence, 2 member
        /// history, 3 stage options of the type). Parameters: @ActionId, @DioceseId, @CongregationType, @Id, @PresenceId, @FormationStageId, the paging parameters
        /// (script 301).
        /// </summary>
        public const string CongregationFormationManage = "dbo.usp_CongregationFormation_Manage";

        /// <summary>
        /// The assignments of the members of a congregation present in the signed-in user's diocese (RC7), selected by @ActionId (1 insert, 2 update, 3 end, 4 delete,
        /// 5 get by id, 6 get list of a presence or a member, 7 target options of a kind with the roles and, for kind 6, the countries, 8 the job roles of an institution).
        /// Parameters: @ActionId, @DioceseId, @CongregationType, @Id, @PresenceId, @MemberId, @AssignmentKind, @HouseId, @InstitutionId, @InstitutionJobRoleId, @ParishId,
        /// @PlaceName, @PlaceCity, @PlaceCountryId, @RoleId, @RoleNote, @IsTemporary, @ExpectedEndDate, @StartDate, @EndDate, @Notes, @Status, @CreatedBy, @UpdatedBy, the
        /// paging parameters (scripts 303, 307, 333, 376; version 5 in script 801: kind 2 Institution, the staff row of IN25).
        /// </summary>
        public const string CongregationAssignmentManage = "dbo.usp_CongregationAssignment_Manage";

        /// <summary>
        /// The absences of the members of a congregation present in the signed-in user's diocese (RC8), selected by @ActionId (1 insert, 2 update, 3 record return,
        /// 4 delete, 5 get by id, 6 get list of a presence or a member, 7 options: purposes, countries, the diocese's country). Parameters: @ActionId, @DioceseId,
        /// @CongregationType, @Id, @PresenceId, @MemberId, @AbsencePurposeId, @CountryId, @City, @HostInstitution, @AddressAbroad, @ContactPhone, @ContactEmail, @StartDate,
        /// @ExpectedReturnDate, @ReturnDate, @Notes, @Status, @CreatedBy, @UpdatedBy, the paging parameters (script 303).
        /// </summary>
        public const string CongregationAbsenceManage = "dbo.usp_CongregationAbsence_Manage";

        /// <summary>
        /// The institution register of the Diocese portal (phase IN0, script 623): insert, update, delete, get, list, options, similar names, close, reopen and
        /// administrators (ActionIds 1 to 10); @DioceseId is the signed-in user's.
        /// </summary>
        public const string InstitutionManage = "dbo.usp_Institution_Manage";

        /// <summary>
        /// The supporting parishes of an institution (script 624): insert, end, delete and list (ActionIds 1 to 4).
        /// </summary>
        public const string InstitutionParishManage = "dbo.usp_InstitutionParish_Manage";

        /// <summary>
        /// The Institutions import (script 625): check and commit of a JSON array of rows (ActionIds 1 and 2).
        /// </summary>
        public const string InstitutionImportManage = "dbo.usp_InstitutionImport_Manage";

        /// <summary>
        /// The account and the Institution portal access of an institution's Admin (Institutions phase IN2, script 822; a procedure of the Institution schema called by the owner
        /// portals right after they create an institution): ActionId 1 invite.
        /// </summary>
        public const string InstitutionInvitationManage = "Institution.usp_Invitation_Manage";

        /// <summary>
        /// The read-only congregation view of the Parish portal (decision RC12), selected by @ActionId (1 congregations related to the parish, 2 religious serving in the
        /// parish, 3 one congregation with its houses and works in the parish). Parameters: @ActionId, @DioceseId, @ParishId, @Id, @CongregationType, the paging
        /// parameters (scripts 334, 336).
        /// </summary>
        public const string CongregationParishViewGet = "dbo.usp_CongregationParishView_Get";

        /// <summary>
        /// The Diocese Approvals inbox (phase RC8, decision RC19): the assignments of kinds 3 to 5 and the parish links proposed from the Congregation portal, of the
        /// signed-in user's diocese and one type, selected by @ActionId (1 list, 2 get, 3 approve, 4 decline, 5 pending counts per presence). Parameters: @ActionId,
        /// @DioceseId, @CongregationType, @ItemKind, @Id, @PresenceId, @ApprovalStatus, @AssignmentKind, @ApprovalNote, @UpdatedBy, the paging parameters (scripts 370,
        /// 373, 374).
        /// </summary>
        public const string CongregationApprovalManage = "dbo.usp_CongregationApproval_Manage";

        /// <summary>
        /// The read-only switch (phase RC8, decision RC20): whether an active portal user of the congregation covers the presence of a presence, house, member,
        /// assignment, absence or work of the signed-in user's diocese and one type. Parameters: @DioceseId, @CongregationType, @ItemKind, @Id (script 371).
        /// </summary>
        public const string CongregationPresencePortalManaged = "dbo.usp_CongregationPresence_PortalManaged";

        /// <summary>
        /// The congregation reports (dbo, Religious Congregations RC9, scripts 420 and 423) selected by @ActionId: 1 summary, 2 away members, 3 assignments ending, 4 houses, 5 works
        /// (each a page, then the total count). Scope from the token: @DioceseId (the Diocese CongregationReportController) or @CongregationId, @ProvinceId, @HouseId (the Congregation ReportController).
        /// </summary>
        public const string CongregationReportGet = "dbo.usp_CongregationReport_Get";

        /// <summary>
        /// The Institutions report of the owner portals (dbo, Institutions phase IN4, script 831) selected by @ActionId: 1 the report (a page, then the total count), 2 the dashboard
        /// counts (one row, then the types). Scope from the token: @DioceseId, @ParishId, @CongregationId, @ProvinceId, @HouseId (the rule of dbo.usp_Institution_Manage v3).
        /// </summary>
        public const string InstitutionReportGet = "dbo.usp_InstitutionReport_Get";

        /// <summary>
        /// The Safe Environment Compliance report of the owner portals (dbo, Institutions phase IN5, script 847) selected by @ActionId: 1 the report (a page, then the total
        /// count), 2 the totals. Counts only. Scope from the token, the rule of dbo.usp_InstitutionReport_Get (831).
        /// </summary>
        public const string InstitutionComplianceGet = "dbo.usp_InstitutionCompliance_Get";

        /// <summary>
        /// News operations of the Diocese and Parish portals (script 158), selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the parishes, roles, tags
        /// and files, 5 get list, 6 options, 7 add file, 8 remove file, 9 file info of a visible item, 10 set or remove the banner). Parameters: @ActionId, @DioceseId,
        /// @ParishId, @CallerId, @CanManage, @Id, the item columns, @ParishIds and @RoleIds (<see cref="NewsIdListType"/>), @Tags (<see cref="NewsTagType"/>), @NewsId,
        /// @FileId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, the list filters and the paging parameters.
        /// </summary>
        public const string NewsManage = "dbo.usp_News_Manage";

        /// <summary>
        /// The news category alert of the Communication Center (script 698): for a published, live news item @NewsId it adds a Parish.Notification for every user of the
        /// parishes it reaches whose category and master Notification switches are on, and returns the users whose Email switches are on (Email, FirstName).
        /// </summary>
        public const string NewsCategoryAlertSend = "Parish.usp_NewsCategoryAlert_Send";

        /// <summary>
        /// The reach of the diocese news items (script 928), selected by @ActionId (1 record that the Parish portal caller @CallerId opened the diocese item @NewsId, once
        /// per user; 2 for the diocese items @NewsIds (<see cref="NewsIdListType"/>) one row NewsId, AudienceCount, ViewedCount). Parameters: @ActionId, @DioceseId,
        /// @CallerId, @NewsId, @NewsIds.
        /// </summary>
        public const string NewsViewManage = "dbo.usp_NewsView_Manage";

        /// <summary>
        /// Converting a finished event into a news item of the Diocese and Parish portals (script 489), selected by @ActionId (1 convert: one row Result and NewsId; 2 the
        /// banner and files of the event a converted news item came from, for the service to copy). Parameters: @ActionId, @DioceseId, @ParishId, @CallerId, @CanManage,
        /// @EventId, @CategoryId, @NewsId.
        /// </summary>
        public const string NewsConversionManage = "dbo.usp_NewsConversion_Manage";

        /// <summary>
        /// Events operations of the Diocese and Parish portals (script 161), selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the parishes, roles, files
        /// and related events, 5 get list, 6 options, 7 add file (a flyer replaces the previous one), 8 remove file, 9 file info of a visible event, 10 set or remove the
        /// banner, 11 calendar occurrences). Parameters: @ActionId, @DioceseId, @ParishId, @CallerId, @CanManage, @Id, the event columns, @ParishIds and @RoleIds
        /// (<see cref="NewsIdListType"/>), @EventId, @FileId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, the list filters (@When among them), @FromDate,
        /// @ToDate and the paging parameters.
        /// </summary>
        public const string ChurchEventManage = "dbo.usp_ChurchEvent_Manage";

        /// <summary>
        /// Newsletter operations of the Diocese and Parish portals (script 163), selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the parishes, roles and
        /// issue file, 5 get list, 6 options, 7 add the issue file (it replaces the previous one), 8 remove the issue file, 9 file info of a visible newsletter (@Kind NULL the
        /// cover, 2 the issue file), 10 set or remove the cover, 11 set current). Parameters: @ActionId, @DioceseId, @ParishId, @CallerId, @CanManage, @Id, the newsletter
        /// columns, @ParishIds and @RoleIds (<see cref="NewsIdListType"/>), @NewsletterId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, the list filters (@Year
        /// among them) and the paging parameters.
        /// </summary>
        public const string NewsletterManage = "dbo.usp_Newsletter_Manage";

        /// <summary>
        /// Circulars operations of the Diocese and Parish portals (script 165), selected by @ActionId (1 insert (an empty number is assigned), 2 update, 3 delete, 4 get by id with
        /// the parishes, roles, files and the acknowledgment, 5 get list, 6 options, 7 add a file (the circular file replaces the previous one; at most 10 attachments), 8 remove a
        /// file, 9 file info of a visible circular, 10 withdraw or republish, 11 acknowledge (Parish portal), 12 acknowledgment report (Diocese portal), 13 supersede options).
        /// Parameters: @ActionId, @DioceseId, @ParishId, @CallerId, @CanManage, @Id, the circular columns, @ParishIds and @RoleIds (<see cref="NewsIdListType"/>), @CircularId,
        /// @FileId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, the list filters (@Year, @PendingAcknowledgment among them), @ExcludeId and the paging parameters.
        /// </summary>
        public const string CircularManage = "dbo.usp_Circular_Manage";

        /// <summary>The table type of the parishes or the roles of a news, event, newsletter or circular save (Id).</summary>
        public const string NewsIdListType = "dbo.NewsIdListType";

        /// <summary>The table type of the tags of a news save (Tag).</summary>
        public const string NewsTagType = "dbo.NewsTagType";

        /// <summary>The right of the signed-in Diocese portal user to a Diocese menu feature (@DioceseId, @UserId, @RoleId, @FeatureId): 1 Read/Write, 2 Read Only, 0 Deny.</summary>
        public const string DioceseModuleRightGetAccess = "Diocese.usp_ModuleRight_GetAccess";

        /// <summary>The right of the signed-in Parish portal user to a Parish menu feature (@ParishId, @UserId, @RoleId, @FeatureId): 1 Read/Write, 2 Read Only, 0 Deny.</summary>
        public const string ParishModuleRightGetAccess = "Parish.usp_ModuleRight_GetAccess";

        /// <summary>Legacy sync (script 156, owner decisions O16 to O18): a diocese with its administrator and its legacy link (@DioceseId), also a deleted one.</summary>
        public const string LegacySyncGetDiocese = "dbo.usp_LegacySync_GetDiocese";

        /// <summary>Legacy sync: a parish with its legacy link and its diocese's legacy id (@ParishId), also a deleted one.</summary>
        public const string LegacySyncGetParish = "dbo.usp_LegacySync_GetParish";

        /// <summary>Legacy sync: stores the link of a live, unlinked diocese and its administrator's legacy login (@DioceseId, @LegacyDioceseId, @LegacySiteLoginId, @LegacyUserId); LinkResult 1, 0 or -1.</summary>
        public const string LegacySyncSetDioceseLink = "dbo.usp_LegacySync_SetDioceseLink";

        /// <summary>Legacy sync: stores the link of a live, unlinked parish (@ParishId, @LegacyParishId); LinkResult 1, 0 or -1.</summary>
        public const string LegacySyncSetParishLink = "dbo.usp_LegacySync_SetParishLink";

        /// <summary>Legacy sync: an account, the legacy diocese of its diocese and its own legacy login (@UserId).</summary>
        public const string LegacySyncGetUser = "dbo.usp_LegacySync_GetUser";

        /// <summary>Legacy sync: stores or replaces the own legacy login of a live account (@UserId, @LegacyDioceseId, @LegacySiteLoginId, @LegacyUserId); LinkResult 1, 0 or -1.</summary>
        public const string LegacySyncSetUserLink = "dbo.usp_LegacySync_SetUserLink";

        /// <summary>Legacy sync (version 3, script 157): the legacy logins in use, of every legacy diocese, whose account may no longer use them (@MaxRows).</summary>
        public const string LegacySyncGetRemovedUsers = "dbo.usp_LegacySync_GetRemovedUsers";

        /// <summary>Legacy sync: marks the legacy login of an account as disabled (@UserId, @LegacySiteLoginId); RowsAffected.</summary>
        public const string LegacySyncSetUserDisabled = "dbo.usp_LegacySync_SetUserDisabled";

        /// <summary>Legacy sync queue (script 157, owner decision O18): asks for a copy (@Kind, @EntityId); RowsAffected.</summary>
        public const string LegacySyncQueueAdd = "dbo.usp_LegacySyncQueue_Add";

        /// <summary>Legacy sync queue: a parish row for every live main parish of a diocese without a link and without a waiting row (@DioceseId); RowsAffected.</summary>
        public const string LegacySyncQueueAddPendingParishes = "dbo.usp_LegacySyncQueue_AddPendingParishes";

        /// <summary>Legacy sync queue: takes and claims due rows (@MaxRows, @LockSeconds); Id, Kind, EntityId, Version, Attempts.</summary>
        public const string LegacySyncQueueClaim = "dbo.usp_LegacySyncQueue_Claim";

        /// <summary>Legacy sync queue: ends a done row (@Id, @Version); RowsAffected 1 removed, 0 kept for another run.</summary>
        public const string LegacySyncQueueComplete = "dbo.usp_LegacySyncQueue_Complete";

        /// <summary>Legacy sync queue: records a failed attempt (@Id, @Version, @Reason, @DelayMinutes, @GiveUp); RowsAffected.</summary>
        public const string LegacySyncQueueFail = "dbo.usp_LegacySyncQueue_Fail";

        /// <summary>
        /// The Seminaries page of the Diocese and Congregation portals (script 625, Seminary schema), selected by @ActionId: 1 add (with the first Administrator), 2 update,
        /// 3 set status, 4 get, 5 list (paged, total count in a second result set).
        /// </summary>
        public const string OwnerSeminaryManage = "Seminary.usp_OwnerSeminary_Manage";

        /// <summary>
        /// The signature of one sign-in account (dbo.UserDetails.SignatureFileName, script 691), selected by @ActionId (1 get the file name, 2 set, 3 clear), limited to a
        /// live account that is not a Member and to the scope the API passes: @ParishId (the account belongs to the parish), else @DioceseId (the account belongs to the
        /// diocese), else the account @UserId itself (My Profile). Parameters: @ActionId, @UserId, @DioceseId, @ParishId, @FileName, @UpdatedBy.
        /// </summary>
        public const string UserSignatureManage = "dbo.usp_UserSignature_Manage";
    }
}