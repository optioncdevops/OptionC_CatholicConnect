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
        /// @Educations (<see cref="ReligiousEducationType"/>), @Formations (<see cref="ReligiousFormationType"/>), @CreatedBy, @UpdatedBy, the paging parameters.
        /// </summary>
        public const string ReligiousPersonManage = "dbo.usp_ReligiousPerson_Manage";

        /// <summary>The table type of the education grid of a save (RowNo, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes).</summary>
        public const string ReligiousEducationType = "dbo.ReligiousEducationType";

        /// <summary>The table type of the formation grid of a save (RowNo, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, Place).</summary>
        public const string ReligiousFormationType = "dbo.ReligiousFormationType";

        /// <summary>
        /// News operations of the Diocese and Parish portals (script 158), selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the parishes, roles, tags
        /// and files, 5 get list, 6 options, 7 add file, 8 remove file, 9 file info of a visible item, 10 set or remove the banner). Parameters: @ActionId, @DioceseId,
        /// @ParishId, @CallerId, @CanManage, @Id, the item columns, @ParishIds and @RoleIds (<see cref="NewsIdListType"/>), @Tags (<see cref="NewsTagType"/>), @NewsId,
        /// @FileId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, the list filters and the paging parameters.
        /// </summary>
        public const string NewsManage = "dbo.usp_News_Manage";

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
    }
}
