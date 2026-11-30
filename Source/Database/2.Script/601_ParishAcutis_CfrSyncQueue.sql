-- ParishAcutis CFR sync queue (2026-11-26): a save of a parish (or of one of its users) no longer waits for a manual "Sync now" on the CFR Sync - Parish page. It writes one row of
-- ParishAcutis.CfrSyncQueue and answers at once; a background worker of the ParishAcutis API takes the due rows and pushes the main parish, its missions and the users of both to CFR
-- (the same rows, order and skip rules as the manual run, entity types Parish, Mission and ParishUser), and retries a failure later. The result of every push is still written to
-- ParishAcutis.CfrSyncAudit (script 158). The queue holds only what is still to do: a row that was pushed without a failure is removed.
-- Unit of work: one MAIN parish (dbo.Parish.Id with MainParishId NULL). A mission parish, or a user of a mission, is queued as its main parish.
-- ParishAcutis.CfrSyncQueue:
--   Id bigint IDENTITY, ParishId (the main parish), Status (0 waiting, 1 given up), Attempts, Version (raised by every new request for the same parish, so a change made while the worker
--   runs is not lost), NextAttemptAt, LockedUntil (the claim of a worker), LastError (a short reason, no personal data), RequestedBy (the Acutis user who asked on the page; NULL = queued
--   by a background action: in practice the Acutis user whose save or page action queued the row; the column stays nullable), CreatedAt, UpdatedAt.
--   UX_CfrSyncQueue_Open  (ParishId) WHERE Status = 0: one waiting row per parish
--   IX_CfrSyncQueue_Due   (NextAttemptAt, Id) INCLUDE (ParishId, Version, Attempts, LockedUntil) WHERE Status = 0: the claim
--   IX_CfrSyncQueue_List  (Status, Id) INCLUDE (ParishId, Attempts, NextAttemptAt, LastError, RequestedBy, CreatedAt, UpdatedAt): the page
-- ParishAcutis.usp_CfrSyncQueue_Manage, @ActionId in ascending order with no gap (DefaultNumber members One to Seven):
--   1 (One)   add         @ParishId (any live parish; a mission is resolved to its main parish), @RequestedBy: the waiting row of the main parish gets Version + 1, Attempts 0 and is
--                         due now; otherwise a new row (a given-up row of the parish is removed). Result: RowsAffected (1; 0 when the parish is unknown or deleted)
--   2 (Two)   add pending @RequestedBy: one row for every live main parish of a live diocese that was never accepted by CFR, or that has a live, active, unlocked user with Parish portal access
--                         (of the parish or of one of its missions) who was never accepted by CFR (a user added in the Parish portal is found here), and has no waiting row. Result: RowsAffected
--   3 (Three) claim       @MaxRows, @LockSeconds: takes up to @MaxRows due, unclaimed rows (UPDLOCK, READPAST: two workers never take one row) and claims them; returns Id, ParishId,
--                         Version, Attempts
--   4 (Four)  complete    @Id, @Version: removes a done row when nobody asked again meanwhile; otherwise frees it so it runs again. Result: RowsAffected (1 removed)
--   5 (Five)  fail        @Id, @Version, @Reason, @DelayMinutes, @GiveUp: Attempts + 1, the next try in @DelayMinutes, Status 1 when @GiveUp; a row asked for again meanwhile is only freed
--   6 (Six)   list        one page of the rows with the parish and diocese names, filtered by @StatusId (0 waiting, 1 given up) and @Search (prefix of the parish name, or the exact
--                         parish id); @SortBy (ParishName, DioceseName, Status, Attempts, NextAttemptAt, CreatedAt; any other value = oldest first), @SortDescending, @PageNumber,
--                         @PageSize; second result set = the total count
--   7 (Seven) requeue     @Id, @RequestedBy: a given-up row is waiting again (Attempts 0, due now). Result: RowsAffected (0 when the row is not given up)
-- Plan check: Source/Tests/Database/ParishAcutis/phase-10-cfr-sync/db-test-601-cfr-sync-queue.sql.
-- Depends on: 013_dbo_Parish.sql, 003_dbo_Diocese.sql, 158_ParishAcutis_CfrSync.sql, 020_ParishAcutis_ModuleFeature.sql. Safe to run more than once. No secrets, no personal data.
-- Apply: sqlcmd -C -I -b -i 601_ParishAcutis_CfrSyncQueue.sql (the -I flag is needed for the filtered indexes).
GO

IF OBJECT_ID(N'ParishAcutis.CfrSyncQueue', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.CfrSyncQueue
    (
        Id            bigint        IDENTITY (1, 1) NOT NULL,
        ParishId      int           NOT NULL,
        Status        tinyint       NOT NULL CONSTRAINT DF_CfrSyncQueue_Status DEFAULT (0),
        Attempts      int           NOT NULL CONSTRAINT DF_CfrSyncQueue_Attempts DEFAULT (0),
        Version       int           NOT NULL CONSTRAINT DF_CfrSyncQueue_Version DEFAULT (1),
        NextAttemptAt datetime2(3)  NOT NULL CONSTRAINT DF_CfrSyncQueue_NextAttemptAt DEFAULT (SYSUTCDATETIME()),
        LockedUntil   datetime2(3)  NULL,
        LastError     nvarchar(200) NULL,
        RequestedBy   int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_CfrSyncQueue_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_CfrSyncQueue PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CfrSyncQueue_Status CHECK (Status IN (0, 1))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'ParishAcutis.CfrSyncQueue') AND name = N'UX_CfrSyncQueue_Open')
    CREATE UNIQUE INDEX UX_CfrSyncQueue_Open ON ParishAcutis.CfrSyncQueue (ParishId) WHERE Status = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'ParishAcutis.CfrSyncQueue') AND name = N'IX_CfrSyncQueue_Due')
    CREATE INDEX IX_CfrSyncQueue_Due ON ParishAcutis.CfrSyncQueue (NextAttemptAt, Id) INCLUDE (ParishId, Version, Attempts, LockedUntil) WHERE Status = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'ParishAcutis.CfrSyncQueue') AND name = N'IX_CfrSyncQueue_List')
    CREATE INDEX IX_CfrSyncQueue_List ON ParishAcutis.CfrSyncQueue (Status, Id) INCLUDE (ParishId, Attempts, NextAttemptAt, LastError, RequestedBy, CreatedAt, UpdatedAt);
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_CfrSyncQueue_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @Id             bigint        = NULL,
    @Version        int           = NULL,
    @RequestedBy    int           = NULL,
    @MaxRows        int           = NULL,
    @LockSeconds    int           = NULL,
    @Reason         nvarchar(200) = NULL,
    @DelayMinutes   int           = NULL,
    @GiveUp         bit           = NULL,
    @StatusId       tinyint       = NULL,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(30)  = NULL,
    @SortDescending bit           = NULL,
    @PageNumber     int           = NULL,
    @PageSize       int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1
    BEGIN
        DECLARE @MainParishId int = (SELECT TOP (1) COALESCE(p.MainParishId, p.Id) FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);

        IF @MainParishId IS NULL
        BEGIN
            SELECT 0 AS RowsAffected;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE ParishAcutis.CfrSyncQueue WITH (UPDLOCK, HOLDLOCK)
            SET Version = Version + 1, Attempts = 0, NextAttemptAt = @Now, LastError = NULL, RequestedBy = ISNULL(@RequestedBy, RequestedBy), UpdatedAt = @Now
            WHERE ParishId = @MainParishId AND Status = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                DELETE FROM ParishAcutis.CfrSyncQueue WHERE ParishId = @MainParishId AND Status = 1;
                INSERT INTO ParishAcutis.CfrSyncQueue (ParishId, NextAttemptAt, RequestedBy, CreatedAt) VALUES (@MainParishId, @Now, @RequestedBy, @Now);
            END

            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2
    BEGIN
        INSERT INTO ParishAcutis.CfrSyncQueue (ParishId, NextAttemptAt, RequestedBy, CreatedAt)
        SELECT p.Id, @Now, @RequestedBy, @Now
        FROM dbo.Parish AS p
        JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0
          AND (NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncAudit AS a WHERE a.EntityType = 'Parish' AND a.EntityId = p.Id AND a.Success = 1 AND a.DryRun = 0)
               OR EXISTS (SELECT 1
                          FROM dbo.UserDetails AS u
                          JOIN dbo.Parish AS up ON up.Id = u.ParishId AND up.IsDeleted = 0
                          WHERE COALESCE(up.MainParishId, up.Id) = p.Id AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasParishPortalAccess = 1
                            AND NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncAudit AS ua WHERE ua.EntityType = 'ParishUser' AND ua.EntityId = u.Id AND ua.Success = 1 AND ua.DryRun = 0)))
          AND NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncQueue AS q WITH (UPDLOCK, HOLDLOCK) WHERE q.ParishId = p.Id AND q.Status = 0);

        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 3
    BEGIN
        WITH due AS
        (
            SELECT TOP (@MaxRows) q.Id, q.ParishId, q.Version, q.Attempts, q.LockedUntil
            FROM ParishAcutis.CfrSyncQueue AS q WITH (UPDLOCK, READPAST, ROWLOCK)
            WHERE q.Status = 0 AND q.NextAttemptAt <= @Now AND (q.LockedUntil IS NULL OR q.LockedUntil < @Now)
            ORDER BY q.NextAttemptAt, q.Id
        )
        UPDATE due
        SET LockedUntil = DATEADD(SECOND, @LockSeconds, @Now)
        OUTPUT inserted.Id, inserted.ParishId, inserted.Version, inserted.Attempts;
    END
    ELSE IF @ActionId = 4
    BEGIN
        DELETE FROM ParishAcutis.CfrSyncQueue WHERE Id = @Id AND Version = @Version AND Status = 0;

        IF @@ROWCOUNT = 0
            UPDATE ParishAcutis.CfrSyncQueue SET LockedUntil = NULL WHERE Id = @Id;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncQueue WHERE Id = @Id) THEN 0 ELSE 1 END AS RowsAffected;
    END
    ELSE IF @ActionId = 5
    BEGIN
        UPDATE ParishAcutis.CfrSyncQueue
        SET Attempts = Attempts + 1, LastError = @Reason, LockedUntil = NULL, UpdatedAt = @Now,
            NextAttemptAt = DATEADD(MINUTE, @DelayMinutes, @Now),
            Status = CASE WHEN @GiveUp = 1 THEN 1 ELSE 0 END
        WHERE Id = @Id AND Version = @Version AND Status = 0;

        DECLARE @Failed int = @@ROWCOUNT;

        IF @Failed = 0
            UPDATE ParishAcutis.CfrSyncQueue SET LockedUntil = NULL WHERE Id = @Id;

        SELECT @Failed AS RowsAffected;
    END
    ELSE IF @ActionId = 6
    BEGIN
        DECLARE @SearchId int = TRY_CONVERT(int, @Search);
        DECLARE @SearchPrefix nvarchar(101) = @Search + N'%';

        SELECT q.Id, q.ParishId, p.Name AS ParishName, p.Code AS ParishCode, d.Name AS DioceseName, q.Status, q.Attempts, q.NextAttemptAt, q.LastError, q.RequestedBy,
               q.CreatedAt, q.UpdatedAt
        FROM ParishAcutis.CfrSyncQueue AS q
        JOIN dbo.Parish AS p ON p.Id = q.ParishId
        LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE (@StatusId IS NULL OR q.Status = @StatusId)
          AND (@Search IS NULL OR q.ParishId = @SearchId OR p.Name LIKE @SearchPrefix)
        ORDER BY
            CASE WHEN @SortBy = N'ParishName' AND ISNULL(@SortDescending, 0) = 0 THEN p.Name END ASC,
            CASE WHEN @SortBy = N'ParishName' AND @SortDescending = 1 THEN p.Name END DESC,
            CASE WHEN @SortBy = N'DioceseName' AND ISNULL(@SortDescending, 0) = 0 THEN d.Name END ASC,
            CASE WHEN @SortBy = N'DioceseName' AND @SortDescending = 1 THEN d.Name END DESC,
            CASE WHEN @SortBy = N'Status' AND ISNULL(@SortDescending, 0) = 0 THEN q.Status END ASC,
            CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN q.Status END DESC,
            CASE WHEN @SortBy = N'Attempts' AND ISNULL(@SortDescending, 0) = 0 THEN q.Attempts END ASC,
            CASE WHEN @SortBy = N'Attempts' AND @SortDescending = 1 THEN q.Attempts END DESC,
            CASE WHEN @SortBy = N'NextAttemptAt' AND ISNULL(@SortDescending, 0) = 0 THEN q.NextAttemptAt END ASC,
            CASE WHEN @SortBy = N'NextAttemptAt' AND @SortDescending = 1 THEN q.NextAttemptAt END DESC,
            CASE WHEN @SortBy = N'CreatedAt' AND ISNULL(@SortDescending, 0) = 0 THEN q.CreatedAt END ASC,
            CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 1 THEN q.CreatedAt END DESC,
            q.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount
        FROM ParishAcutis.CfrSyncQueue AS q
        JOIN dbo.Parish AS p ON p.Id = q.ParishId
        WHERE (@StatusId IS NULL OR q.Status = @StatusId)
          AND (@Search IS NULL OR q.ParishId = @SearchId OR p.Name LIKE @SearchPrefix);
    END
    ELSE IF @ActionId = 7
    BEGIN
        UPDATE g
        SET Status = 0, Attempts = 0, NextAttemptAt = @Now, LockedUntil = NULL, LastError = NULL, RequestedBy = ISNULL(@RequestedBy, g.RequestedBy), UpdatedAt = @Now
        FROM ParishAcutis.CfrSyncQueue AS g
        WHERE g.Id = @Id AND g.Status = 1
          AND NOT EXISTS (SELECT 1 FROM ParishAcutis.CfrSyncQueue AS w WHERE w.ParishId = g.ParishId AND w.Status = 0);

        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- The menu item and the right (feature 16: ids 10 to 13 are taken by CFR Sync - Diocese, CFR Sync - Parish, Congregations and Congregation Requests, ids 14 and 15 by Organizations and Organization Rights).
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (16, NULL, N'CFR Sync Queue', 1, N'/cfr-sync-queue', N'ListChecks', 12);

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
