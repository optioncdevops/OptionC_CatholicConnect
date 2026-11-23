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
