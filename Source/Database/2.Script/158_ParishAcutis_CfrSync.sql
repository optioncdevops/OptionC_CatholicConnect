-- ParishAcutis CFR data sync (owner decisions of 2026-11-23, revised the same day): an Acutis user pushes the Catholic Connect dioceses, parishes (main and mission) and the users who have
-- portal access to the CFR DataSync API with a manual "Sync now". There are TWO kinds with their own page, rights and CFR identity: the Diocese kind (entity types Diocese and DioceseUser,
-- feature 10 "CFR Sync - Diocese", route /cfr-sync-diocese) and the Parish kind (Parish, Mission and ParishUser, feature 11 "CFR Sync - Parish", route /cfr-sync-parish).
-- Nothing in this script reads or writes CFR: the push is made by the ParishAcutis API.
-- New objects (no existing table is changed):
--   ParishAcutis.CfrSyncAudit        one row per push (or skip) of one entity; the latest non-dry row of an entity is its status. Never holds a password.
--   ParishAcutis.vw_CfrSyncLatest    the latest non-dry audit row of every entity (its status)
--   ParishAcutis.vw_CfrSyncSource    one row per entity to push, in the fixed push order (Stage): 1 dioceses, 2 main parishes, 3 mission parishes, 4 diocese users, 5 parish users.
--                                    A deleted diocese, parish or account is not a row; a closed diocese is a row like any other. NO PASSWORD column.
--   ParishAcutis.usp_CfrSync_Manage  the procedure of the feature (below)
--   ParishAcutis.ModuleFeature rows 10 "CFR Sync - Diocese" (/cfr-sync-diocese) and 11 "CFR Sync - Parish" (/cfr-sync-parish) and the Read/Write right of role 1 "Acutis Admin" on both;
--   the other Acutis roles get them on the User Rights screen.
-- Who is a user row (replaces the administrator-only rule): a dbo.UserDetails row that is live (IsDeleted = 0), active (IsActive = 1) and not locked (IsLocked = 0) with
--   HasDiocesePortalAccess = 1 AND a DioceseId  -> a DioceseUser row (CFR entityType diocese, organisation = that diocese; the diocese must not be deleted);
--   HasParishPortalAccess = 1 AND a ParishId    -> a ParishUser row (CFR entityType parish, organisation = that parish or mission parish; the parish and its diocese must not be deleted).
-- A user with both flags yields both rows (one per kind). A user whose flag is off is not a row. The e-mail, names and password are checked by the API (it skips a row without them).
-- Entity keys. EntityType is Diocese, Parish (a main parish), Mission (a parish with MainParishId), DioceseUser or ParishUser. EntityId is the Catholic Connect id: dbo.Diocese.Id,
-- dbo.Parish.Id or dbo.UserDetails.Id. Identifier is the id as text. The push order is the key (Stage, OrgId, EntityId): OrgId is the diocese or parish id (for a user row the id of the
-- organisation he belongs to), so many users of one organisation are ordered by their id.
-- Status of an entity (from its latest non-dry audit row): 1 Synced (Success = 1), 2 Failed (Success = 0), 3 Skipped (Success = 0 and Outcome = 'Skipped'), 4 Not Synced (no row).
-- @Kind (ActionIds 1 to 3): 1 Diocese kind = Stage 1 and 4, 2 Parish kind = Stage 2, 3 and 5. Status, list and source never mix the kinds.
-- ParishAcutis.usp_CfrSync_Manage, @ActionId in ascending order with no gap (DefaultNumber members One to Five):
--   1 (One)   status      one row per entity type of the kind (Diocese kind: Diocese, DioceseUser; Parish kind: Parish, Mission, ParishUser): Total, Synced, Failed, Skipped, NotSynced,
--                         LastProcessedDate
--   2 (Two)   list        one page of the entities of the kind with the status of the latest push, filtered by @EntityTypeId (1 Diocese, 2 Parish, 3 Mission, 4 DioceseUser,
--                         5 ParishUser) and @StatusId (1 to 4) and @Search (prefix of the name or the exact id); @SortBy (EntityType, DisplayName, Status, LastProcessedDate, EntityId; any
--                         other value = the push order), @SortDescending, @PageNumber, @PageSize; second result set = the total count
--   3 (Three) source      the next batch of at most @BatchSize rows of the kind to push, after the cursor (@AfterStage, @AfterOrgId, @AfterEntityId; NULL = from the start), for @Scope:
--                         1 All, 2 One (@EntityId = the diocese of the Diocese kind: it and its users; the parish of the Parish kind: it, its missions and the users of both), 3 FailedOnly
--                         (the latest push failed or was skipped), 4 Row (@EntityTypeId + @EntityId: one entity). @IncludeUsers = 0 leaves out the users (ignored for scope 4). One result
--                         set: the rows in push order with the payload values (the address lines are not joined), ParentState (the latest push of the parent in the same kind: 1 Synced,
--                         0 not; NULL = never pushed, no parent in the kind or the parent is not part of the scope), Remaining (the rows of the scope after the last row of the batch, the
--                         same value on every row) and Password (the password in clear, ONLY on the user rows and ONLY in this result set)
--   4 (Four)  audit       writes one audit row (@RunId, @EntityTypeId, @EntityId, @ParentDioceseId, @Identifier, @DisplayName, @Success, @Outcome, @ErrorCode, @ErrorMessage, @DryRun,
--                         @TriggeredBy); result: the new Id
--   5 (Five)  history     the latest @PageSize (the cap is set by the caller) audit rows of one entity (@EntityTypeId + @EntityId), newest first. A bounded list, not paged
-- Indexes relied on: IX_CfrSyncAudit_Entity (the latest row of an entity: one seek) and the primary keys / list indexes of dbo.Diocese, dbo.Parish and dbo.UserDetails.
-- Plan check: see Source/Tests/Database/ParishAcutis/phase-10-cfr-sync/db-plan-158-cfr-sync.sql (the rolled-back volume run).
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 006_dbo_Vicariate.sql, 013_dbo_Parish.sql, 020_ParishAcutis_ModuleFeature.sql, 028_dbo_Diocese_AdminUser.sql, 042_dbo_PasswordEncryption.sql
--          (dbo.fn_PasswordDecrypt), 051_ParishAcutis_UserDetails_Role.sql (role 1). Safe to run more than once. No secrets, no personal data.
-- Apply: sqlcmd -C -I -b -i 158_ParishAcutis_CfrSync.sql (the -I flag is needed for the filtered indexes of the tables it reads).
GO

IF OBJECT_ID(N'ParishAcutis.CfrSyncAudit', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.CfrSyncAudit
    (
        Id              bigint IDENTITY(1, 1) NOT NULL,
        RunId           uniqueidentifier      NOT NULL,
        EntityType      varchar(20)           NOT NULL,
        EntityId        int                   NOT NULL,
        ParentDioceseId int                   NULL,
        Identifier      varchar(50)           NOT NULL,
        DisplayName     nvarchar(255)         NULL,
        Success         bit                   NOT NULL,
        Outcome         varchar(20)           NULL,
        ErrorCode       varchar(50)           NULL,
        ErrorMessage    nvarchar(1000)        NULL,
        ProcessedDate   datetime2(3)          NOT NULL CONSTRAINT DF_CfrSyncAudit_ProcessedDate DEFAULT (SYSUTCDATETIME()),
        TriggeredBy     int                   NULL,
        DryRun          bit                   NOT NULL CONSTRAINT DF_CfrSyncAudit_DryRun DEFAULT (0),
        CONSTRAINT PK_CfrSyncAudit PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CfrSyncAudit_EntityType CHECK (EntityType IN ('Diocese', 'Parish', 'Mission', 'DioceseUser', 'ParishUser'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'ParishAcutis.CfrSyncAudit') AND name = N'IX_CfrSyncAudit_Entity')
    CREATE NONCLUSTERED INDEX IX_CfrSyncAudit_Entity ON ParishAcutis.CfrSyncAudit (EntityType, EntityId, ProcessedDate DESC) INCLUDE (Identifier, Success, Outcome, ErrorCode, DryRun, RunId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'ParishAcutis.CfrSyncAudit') AND name = N'IX_CfrSyncAudit_RunId')
    CREATE NONCLUSTERED INDEX IX_CfrSyncAudit_RunId ON ParishAcutis.CfrSyncAudit (RunId);
GO

-- The latest non-dry audit row of every entity: its status. One scan of the audit table with a window function (cheaper than one seek per entity when a whole list is read).
CREATE OR ALTER VIEW ParishAcutis.vw_CfrSyncLatest
AS
SELECT x.EntityType, x.EntityId, x.Identifier, x.Success, x.Outcome, x.ErrorCode, x.ErrorMessage, x.ProcessedDate
FROM (SELECT a.EntityType, a.EntityId, a.Identifier, a.Success, a.Outcome, a.ErrorCode, a.ErrorMessage, a.ProcessedDate,
             ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.EntityId, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
      FROM ParishAcutis.CfrSyncAudit AS a
      WHERE a.DryRun = 0) AS x
WHERE x.RowNum = 1;
GO

-- The rows to push. The password is deliberately not a column of this view: only ParishAcutis.usp_CfrSync_Manage ActionId 3 reads it, for a batch of user rows.
CREATE OR ALTER VIEW ParishAcutis.vw_CfrSyncSource
AS
SELECT CAST(1 AS tinyint) AS Stage, CAST('Diocese' AS varchar(20)) AS EntityType, d.Id AS EntityId, d.Id AS OrgId, d.Id AS DioceseId, CAST(NULL AS int) AS MainParishId,
       CAST(d.Id AS varchar(50)) AS Identifier, CAST(d.Name AS nvarchar(255)) AS DisplayName,
       CAST(d.Name AS nvarchar(250)) AS Name, CAST(d.Code AS nvarchar(20)) AS Code, CAST(d.AddressLine1 AS nvarchar(255)) AS AddressLine1, CAST(d.AddressLine2 AS nvarchar(255)) AS AddressLine2,
       CAST(d.City AS nvarchar(100)) AS City, CAST(st.Name AS nvarchar(60)) AS StateName, CAST(d.ZipCode AS nvarchar(10)) AS ZipCode, CAST(c.Name AS nvarchar(60)) AS CountryName,
       CAST(d.Email AS nvarchar(255)) AS Email, CAST(COALESCE(NULLIF(LTRIM(RTRIM(d.Mobile)), N''), NULLIF(LTRIM(RTRIM(d.Phone)), N'')) AS nvarchar(20)) AS Phone,
       CAST(d.Website AS nvarchar(255)) AS Website, CAST(NULL AS nvarchar(100)) AS VicariateName,
       CAST(NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), N'') AS nvarchar(201)) AS ContactPerson,
       CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(100)) AS LastName, CAST(NULL AS bit) AS IsActive, CAST(NULL AS bit) AS IsLocked
FROM dbo.Diocese AS d
LEFT JOIN dbo.State AS st ON st.Id = d.StateId
LEFT JOIN dbo.Country AS c ON c.Id = d.CountryId
LEFT JOIN dbo.UserDetails AS a ON a.Id = d.AdminUserId AND a.IsDeleted = 0
WHERE d.IsDeleted = 0
UNION ALL
SELECT CASE WHEN p.MainParishId IS NULL THEN CAST(2 AS tinyint) ELSE CAST(3 AS tinyint) END, CASE WHEN p.MainParishId IS NULL THEN 'Parish' ELSE 'Mission' END, p.Id, p.Id, p.DioceseId, p.MainParishId,
       CAST(p.Id AS varchar(50)), CAST(p.Name AS nvarchar(255)),
       p.Name, p.Code, p.AddressLine1, p.AddressLine2, p.City, st.Name, p.ZipCode, c.Name,
       p.Email, COALESCE(NULLIF(LTRIM(RTRIM(p.Mobile)), N''), NULLIF(LTRIM(RTRIM(p.Landline)), N'')),
       p.Website, v.Name,
       NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), N''),
       NULL, NULL, NULL, NULL
FROM dbo.Parish AS p
JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
LEFT JOIN dbo.Parish AS m ON m.Id = p.MainParishId
LEFT JOIN dbo.State AS st ON st.Id = p.StateId
LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
LEFT JOIN dbo.UserDetails AS a ON a.Id = p.AdminUserId AND a.IsDeleted = 0
WHERE p.IsDeleted = 0 AND (p.MainParishId IS NULL OR m.IsDeleted = 0)
UNION ALL
SELECT CAST(4 AS tinyint), 'DioceseUser', u.Id, d.Id, d.Id, NULL,
       CAST(u.Id AS varchar(50)), CAST(COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), u.Email) AS nvarchar(255)),
       NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
       CAST(u.Email AS nvarchar(255)), NULL, NULL, NULL, NULL,
       CAST(u.FirstName AS nvarchar(100)), CAST(u.LastName AS nvarchar(100)), u.IsActive, u.IsLocked
FROM dbo.UserDetails AS u
JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1
UNION ALL
SELECT CAST(5 AS tinyint), 'ParishUser', u.Id, p.Id, p.DioceseId, p.MainParishId,
       CAST(u.Id AS varchar(50)), CAST(COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), N''), u.Email) AS nvarchar(255)),
       NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
       CAST(u.Email AS nvarchar(255)), NULL, NULL, NULL, NULL,
       CAST(u.FirstName AS nvarchar(100)), CAST(u.LastName AS nvarchar(100)), u.IsActive, u.IsLocked
FROM dbo.UserDetails AS u
JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
LEFT JOIN dbo.Parish AS m ON m.Id = p.MainParishId
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasParishPortalAccess = 1 AND (p.MainParishId IS NULL OR m.IsDeleted = 0);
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
        SELECT s.Stage, s.OrgId, s.EntityType, s.EntityId, s.DioceseId, s.Identifier, s.DisplayName,
               CASE WHEN l.Success IS NULL THEN 4 WHEN l.Success = 1 THEN 1 WHEN l.Outcome = 'Skipped' THEN 3 ELSE 2 END AS StatusId,
               l.Outcome AS LastOutcome, l.ErrorCode AS LastErrorCode, l.ErrorMessage AS LastErrorMessage, l.ProcessedDate AS LastProcessedDate
        INTO #List
        FROM ParishAcutis.vw_CfrSyncSource AS s
        LEFT JOIN ParishAcutis.vw_CfrSyncLatest AS l ON l.EntityType = s.EntityType AND l.EntityId = s.EntityId AND l.Identifier = s.Identifier
        WHERE ((@Kind = 1 AND s.Stage IN (1, 4)) OR (@Kind = 2 AND s.Stage IN (2, 3, 5)))
          AND (@TypeName IS NULL OR s.EntityType = @TypeName)
          AND (@Search IS NULL OR s.DisplayName LIKE @Search + N'%' OR s.Identifier = @Search)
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

-- The menu items and the rights (the Acutis portal menu is script 020; role 1 Acutis Admin has Read/Write on every item, as script 051 gives it).
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (10, NULL, N'CFR Sync - Diocese', 1, N'/cfr-sync-diocese', N'RefreshCw', 10),
    (11, NULL, N'CFR Sync - Parish',  1, N'/cfr-sync-parish',  N'RefreshCw', 11);

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, 0) <> ISNULL(source.ParentId, 0) OR target.Title <> source.Title OR target.Kind <> source.Kind
                  OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
                  OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);
GO
