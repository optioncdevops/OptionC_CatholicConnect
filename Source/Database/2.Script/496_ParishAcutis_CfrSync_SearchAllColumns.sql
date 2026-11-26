-- ParishAcutis.usp_CfrSync_Manage version 2: the CFR Sync list (Diocese and Parish) is searched on every column it shows, not only the start of the name and the exact identifier.
-- ActionId 2 (paged list): @Search matches, anywhere in the text and in any case, the Type text (Diocese, Parish, Mission, Diocese User, Parish User), the name, the identifier, the Status
-- text (Synced, Failed, Skipped, Not Synced), the last outcome and the error as the grid shows it (code and message joined with ": "). The wildcards of the typed text are escaped (a typed
-- % _ [ is an ordinary character) and the text is trimmed. The count uses the rows kept by the same predicate (the temporary table), so the total always matches the rows. Nothing else
-- changes: the same parameters, result sets, sorting, paging, status filter and every other ActionId as in script 158 (no password is read).
-- The Last Synced column is searched as MM/DD/YYYY h:mm AM/PM of the stored UTC time (the audit time is kept in UTC). The grid shows it in the time zone of the browser, so for a user whose zone is not UTC
-- the typed time can differ from the shown time by the zone offset; the database cannot know the browser zone.
-- Cost: the list already reads the whole source view and the latest audit row of every entity into a temporary table before it pages (script 158); the contains-match adds only string
-- comparisons on those rows. It is the biggest list of the ParishAcutis service (every diocese, parish, mission and portal user: about 200,000 rows at the volume of script 158's check).
-- Depends on: 158_ParishAcutis_CfrSync.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_CfrSync_Manage
    @ActionId        int,
    @Kind            tinyint          = NULL,
    @Scope           tinyint          = NULL,
    @EntityTypeId    tinyint          = NULL,
    @EntityId        int              = NULL,
    @IncludeUsers    bit              = 1,
    @BatchSize       int              = NULL,
    @AfterStage      tinyint          = NULL,
    @AfterOrgId      int              = NULL,
    @AfterEntityId   int              = NULL,
    @StatusId        tinyint          = NULL,
    @RunId           uniqueidentifier = NULL,
    @ParentDioceseId int              = NULL,
    @Identifier      varchar(50)      = NULL,
    @DisplayName     nvarchar(255)    = NULL,
    @Success         bit              = NULL,
    @Outcome         varchar(20)      = NULL,
    @ErrorCode       varchar(50)      = NULL,
    @ErrorMessage    nvarchar(1000)   = NULL,
    @DryRun          bit              = 0,
    @TriggeredBy     int              = NULL,
    @PageNumber      int              = 1,
    @PageSize        int              = 10,
    @Search          nvarchar(100)    = NULL,
    @SortBy          nvarchar(50)     = NULL,
    @SortDescending  bit              = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TypeName varchar(20) = CASE @EntityTypeId WHEN 1 THEN 'Diocese' WHEN 2 THEN 'Parish' WHEN 3 THEN 'Mission' WHEN 4 THEN 'DioceseUser' WHEN 5 THEN 'ParishUser' END;

    IF @ActionId IN (1, 2, 3) AND (@Kind IS NULL OR @Kind NOT IN (1, 2))
        THROW 50158, 'Kind is not valid.', 1;

    IF @ActionId = 1        -- status counts per entity type of the kind
    BEGIN
        WITH rowset AS
        (
            SELECT s.EntityType, l.ProcessedDate,
                   CASE WHEN l.Success IS NULL THEN 4 WHEN l.Success = 1 THEN 1 WHEN l.Outcome = 'Skipped' THEN 3 ELSE 2 END AS StatusId
            FROM ParishAcutis.vw_CfrSyncSource AS s
            LEFT JOIN ParishAcutis.vw_CfrSyncLatest AS l ON l.EntityType = s.EntityType AND l.EntityId = s.EntityId AND l.Identifier = s.Identifier
            WHERE (@Kind = 1 AND s.Stage IN (1, 4)) OR (@Kind = 2 AND s.Stage IN (2, 3, 5))
        )
        SELECT t.EntityType,
               COUNT(r.EntityType) AS Total,
               COUNT(CASE WHEN r.StatusId = 1 THEN 1 END) AS Synced,
               COUNT(CASE WHEN r.StatusId = 2 THEN 1 END) AS Failed,
               COUNT(CASE WHEN r.StatusId = 3 THEN 1 END) AS Skipped,
               COUNT(CASE WHEN r.StatusId = 4 THEN 1 END) AS NotSynced,
               MAX(r.ProcessedDate) AS LastProcessedDate
        FROM (VALUES (1, 'Diocese', 1), (1, 'DioceseUser', 2), (2, 'Parish', 1), (2, 'Mission', 2), (2, 'ParishUser', 3)) AS t (Kind, EntityType, SortOrder)
        LEFT JOIN rowset AS r ON r.EntityType = t.EntityType
        WHERE t.Kind = @Kind
        GROUP BY t.EntityType, t.SortOrder
        ORDER BY t.SortOrder;
    END
    ELSE IF @ActionId = 2   -- paged list with the latest status
    BEGIN
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        SELECT s.Stage, s.OrgId, s.EntityType, s.EntityId, s.DioceseId, s.Identifier, s.DisplayName,
               CASE WHEN l.Success IS NULL THEN 4 WHEN l.Success = 1 THEN 1 WHEN l.Outcome = 'Skipped' THEN 3 ELSE 2 END AS StatusId,
               l.Outcome AS LastOutcome, l.ErrorCode AS LastErrorCode, l.ErrorMessage AS LastErrorMessage, l.ProcessedDate AS LastProcessedDate
        INTO #List
        FROM ParishAcutis.vw_CfrSyncSource AS s
        LEFT JOIN ParishAcutis.vw_CfrSyncLatest AS l ON l.EntityType = s.EntityType AND l.EntityId = s.EntityId AND l.Identifier = s.Identifier
        WHERE ((@Kind = 1 AND s.Stage IN (1, 4)) OR (@Kind = 2 AND s.Stage IN (2, 3, 5)))
          AND (@TypeName IS NULL OR s.EntityType = @TypeName)
          AND (@Pattern IS NULL
               OR CASE s.EntityType WHEN 'DioceseUser' THEN N'Diocese User' WHEN 'ParishUser' THEN N'Parish User' ELSE s.EntityType END LIKE @Pattern
               OR COALESCE(NULLIF(LTRIM(RTRIM(s.DisplayName)), N''), s.Identifier) LIKE @Pattern
               OR s.Identifier LIKE @Pattern
               OR CASE WHEN l.Success IS NULL THEN N'Not Synced' WHEN l.Success = 1 THEN N'Synced' WHEN l.Outcome = 'Skipped' THEN N'Skipped' ELSE N'Failed' END LIKE @Pattern
               OR l.Outcome LIKE @Pattern
               OR CONCAT_WS(N': ', NULLIF(l.ErrorCode, N''), NULLIF(l.ErrorMessage, N'')) LIKE @Pattern
               OR CONCAT(CONVERT(varchar(10), l.ProcessedDate, 101), N' ', CASE WHEN DATEPART(HOUR, l.ProcessedDate) % 12 = 0 THEN 12 ELSE DATEPART(HOUR, l.ProcessedDate) % 12 END, N':', RIGHT(N'0' + CAST(DATEPART(MINUTE, l.ProcessedDate) AS nvarchar(2)), 2), CASE WHEN DATEPART(HOUR, l.ProcessedDate) < 12 THEN N' AM' ELSE N' PM' END) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT Stage, OrgId, EntityType, EntityId, DioceseId AS ParentDioceseId, Identifier, DisplayName,
               CASE StatusId WHEN 1 THEN 'Synced' WHEN 2 THEN 'Failed' WHEN 3 THEN 'Skipped' ELSE 'Not Synced' END AS Status,
               LastOutcome, LastErrorCode, LastErrorMessage, LastProcessedDate
        FROM #List
        WHERE @StatusId IS NULL OR StatusId = @StatusId
        ORDER BY CASE WHEN @SortBy = N'DisplayName' AND @SortDescending = 1 THEN DisplayName END DESC,
                 CASE WHEN @SortBy = N'DisplayName' AND @SortDescending = 0 THEN DisplayName END ASC,
                 CASE WHEN @SortBy = N'EntityType' AND @SortDescending = 1 THEN EntityType END DESC,
                 CASE WHEN @SortBy = N'EntityType' AND @SortDescending = 0 THEN EntityType END ASC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN StatusId END DESC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 0 THEN StatusId END ASC,
                 CASE WHEN @SortBy = N'LastProcessedDate' AND @SortDescending = 1 THEN LastProcessedDate END DESC,
                 CASE WHEN @SortBy = N'LastProcessedDate' AND @SortDescending = 0 THEN LastProcessedDate END ASC,
                 CASE WHEN @SortBy = N'EntityId' AND @SortDescending = 1 THEN EntityId END DESC,
                 CASE WHEN @SortBy = N'EntityId' AND @SortDescending = 0 THEN EntityId END ASC,
                 Stage, OrgId, EntityId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #List WHERE @StatusId IS NULL OR StatusId = @StatusId;
    END
    ELSE IF @ActionId = 3   -- next batch of source rows (the only place a password is read)
    BEGIN
        IF @Scope IS NULL OR @Scope NOT BETWEEN 1 AND 4 OR @BatchSize IS NULL OR @BatchSize < 1
            THROW 50158, 'Scope or batch size is not valid.', 1;
        IF (@Scope = 2 AND @EntityId IS NULL) OR (@Scope = 4 AND (@EntityId IS NULL OR @TypeName IS NULL))
            THROW 50158, 'The scope needs an entity.', 1;

        CREATE TABLE #Keys (Stage tinyint NOT NULL, OrgId int NOT NULL, EntityId int NOT NULL, PRIMARY KEY CLUSTERED (Stage, OrgId, EntityId));

        INSERT INTO #Keys (Stage, OrgId, EntityId)
        SELECT s.Stage, s.OrgId, s.EntityId
        FROM ParishAcutis.vw_CfrSyncSource AS s
        LEFT JOIN ParishAcutis.vw_CfrSyncLatest AS l ON @Scope = 3 AND l.EntityType = s.EntityType AND l.EntityId = s.EntityId AND l.Identifier = s.Identifier
        WHERE ((@Kind = 1 AND s.Stage IN (1, 4)) OR (@Kind = 2 AND s.Stage IN (2, 3, 5)))
          AND (@IncludeUsers = 1 OR s.Stage NOT IN (4, 5) OR @Scope = 4)
          AND (   @Scope = 1
               OR (@Scope = 2 AND @Kind = 1 AND s.DioceseId = @EntityId)
               OR (@Scope = 2 AND @Kind = 2 AND (s.OrgId = @EntityId OR s.MainParishId = @EntityId))
               OR (@Scope = 3 AND l.Success = 0)
               OR (@Scope = 4 AND s.EntityType = @TypeName AND s.EntityId = @EntityId))
        OPTION (RECOMPILE);

        SELECT TOP (@BatchSize) k.Stage, k.OrgId, k.EntityId
        INTO #Batch
        FROM #Keys AS k
        WHERE @AfterStage IS NULL
           OR k.Stage > @AfterStage
           OR (k.Stage = @AfterStage AND k.OrgId > @AfterOrgId)
           OR (k.Stage = @AfterStage AND k.OrgId = @AfterOrgId AND k.EntityId > @AfterEntityId)
        ORDER BY k.Stage, k.OrgId, k.EntityId;

        DECLARE @LastStage tinyint, @LastOrgId int, @LastEntityId int;
        SELECT TOP (1) @LastStage = Stage, @LastOrgId = OrgId, @LastEntityId = EntityId FROM #Batch ORDER BY Stage DESC, OrgId DESC, EntityId DESC;

        SELECT s.Stage, s.EntityType, s.EntityId, s.OrgId, s.DioceseId, s.MainParishId, s.Identifier, s.DisplayName,
               s.Name, s.Code, s.AddressLine1, s.AddressLine2, s.City, s.StateName, s.ZipCode, s.CountryName, s.Email, s.Phone, s.Website, s.VicariateName, s.ContactPerson,
               s.FirstName, s.LastName, s.IsActive, s.IsLocked,
               CASE WHEN s.Stage IN (4, 5) THEN dbo.fn_PasswordDecrypt(u.PasswordEncrypted) END AS Password,
               CAST(CASE WHEN @Scope = 4 OR s.Stage IN (1, 2) OR (@Scope = 2 AND s.Stage = 3 AND s.OrgId = @EntityId) THEN NULL ELSE pl.Success END AS tinyint) AS ParentState,
               (SELECT COUNT(1) FROM #Keys AS k
                WHERE k.Stage > @LastStage OR (k.Stage = @LastStage AND k.OrgId > @LastOrgId) OR (k.Stage = @LastStage AND k.OrgId = @LastOrgId AND k.EntityId > @LastEntityId)) AS Remaining
        FROM #Batch AS b
        JOIN ParishAcutis.vw_CfrSyncSource AS s ON s.Stage = b.Stage AND s.OrgId = b.OrgId AND s.EntityId = b.EntityId
        LEFT JOIN dbo.UserDetails AS u ON s.Stage IN (4, 5) AND u.Id = s.EntityId
        CROSS APPLY (VALUES (CASE s.Stage WHEN 3 THEN 'Parish' WHEN 4 THEN 'Diocese' WHEN 5 THEN CASE WHEN s.MainParishId IS NULL THEN 'Parish' ELSE 'Mission' END END,
                            CASE s.Stage WHEN 3 THEN s.MainParishId WHEN 4 THEN s.OrgId WHEN 5 THEN s.OrgId END)) AS pr (ParentType, ParentId)
        OUTER APPLY (SELECT TOP (1) pa.Success FROM ParishAcutis.CfrSyncAudit AS pa
                     WHERE pa.EntityType = pr.ParentType AND pa.EntityId = pr.ParentId AND pa.Identifier = CAST(pr.ParentId AS varchar(50)) AND pa.DryRun = 0
                     ORDER BY pa.ProcessedDate DESC, pa.Id DESC) AS pl
        ORDER BY s.Stage, s.OrgId, s.EntityId;
    END
    ELSE IF @ActionId = 4   -- write one audit row
    BEGIN
        IF @RunId IS NULL OR @TypeName IS NULL OR @EntityId IS NULL OR @Identifier IS NULL OR @Success IS NULL
            THROW 50158, 'The audit row is incomplete.', 1;

        INSERT INTO ParishAcutis.CfrSyncAudit (RunId, EntityType, EntityId, ParentDioceseId, Identifier, DisplayName, Success, Outcome, ErrorCode, ErrorMessage, TriggeredBy, DryRun)
        VALUES (@RunId, @TypeName, @EntityId, @ParentDioceseId, @Identifier, @DisplayName, @Success, @Outcome, @ErrorCode, @ErrorMessage, @TriggeredBy, ISNULL(@DryRun, 0));

        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 5   -- audit history of one entity, newest first, at most @PageSize rows
    BEGIN
        SELECT TOP (@PageSize) a.Id, a.RunId, a.EntityType, a.EntityId, a.ParentDioceseId, a.Identifier, a.DisplayName, a.Success, a.Outcome, a.ErrorCode, a.ErrorMessage,
               a.ProcessedDate, a.TriggeredBy, a.DryRun
        FROM ParishAcutis.CfrSyncAudit AS a
        WHERE a.EntityType = @TypeName AND a.EntityId = @EntityId
        ORDER BY a.ProcessedDate DESC, a.Id DESC;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
