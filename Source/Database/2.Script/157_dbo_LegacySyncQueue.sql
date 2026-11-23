-- Owner decision O18 (2026-11-23, Doc/Migration/OptionCDioceseApi/03-implementation-plan.md): the copies to the legacy OptionC database run in the background.
-- A save in any portal only writes a row of dbo.LegacySyncQueue and answers at once; a worker of the Diocese API takes the due rows, calls the legacy API and
-- retries a failure later (1, 5, 30, then 60 minutes; the delays come from the API), and a row that keeps failing stays as Status 1 for the administrator.
-- dbo.LegacySyncQueue:
--   Id bigint IDENTITY, Kind tinyint (LegacySyncKind of CatholicConnect.Unified: 1 diocese create or update, 2 parish create or update, 3 diocese delete,
--   4 parish delete), EntityId (dbo.Diocese.Id or dbo.Parish.Id), Status (0 waiting, 1 given up), Attempts, Version (raised by every new request for the
--   same row, so a change made while the worker runs is not lost), NextAttemptAt, LockedUntil (the claim of a worker), LastError (a short reason, no
--   personal data), CreatedAt, UpdatedAt.
--   UX_LegacySyncQueue_Open    (Kind, EntityId) WHERE Status = 0: one waiting row per kind and row
--   IX_LegacySyncQueue_Due     (NextAttemptAt, Kind, Id) INCLUDE (EntityId, Version, Attempts, LockedUntil) WHERE Status = 0: the claim
-- Procedures (dbo, no ActionId: one purpose each):
--   dbo.usp_LegacySyncQueue_Add (@Kind, @EntityId)             asks for a copy: the waiting row of that kind and row gets Version + 1, Attempts 0 and is due
--                                                             now; otherwise a new row (a given-up row of the same kind and row is removed). RowsAffected.
--   dbo.usp_LegacySyncQueue_AddPendingParishes (@DioceseId)    one Parish row for every live main parish of the diocese without a legacy link and without a
--                                                             waiting row (after an Excel import, or when the diocese is linked). RowsAffected.
--   dbo.usp_LegacySyncQueue_Claim (@MaxRows, @LockSeconds)    takes up to @MaxRows due, unclaimed rows (UPDLOCK, READPAST: two workers never take one row),
--                                                             dioceses before parishes, and claims them for @LockSeconds; returns Id, Kind, EntityId,
--                                                             Version, Attempts.
--   dbo.usp_LegacySyncQueue_Complete (@Id, @Version)          removes a done row when nobody asked again meanwhile; otherwise frees it so it runs again.
--   dbo.usp_LegacySyncQueue_Fail (@Id, @Version, @Reason, @DelayMinutes, @GiveUp)  Attempts + 1, the next try in @DelayMinutes, Status 1 when @GiveUp;
--                                                             a row asked for again meanwhile is only freed.
--   dbo.usp_LegacySync_GetRemovedUsers (@MaxRows)             version 3 (script 156): every diocese (the background sweep), and an account whose diocese is
--                                                             deleted or closed counts as removed.
--   Diocese.usp_LegacyLink_Get (@DioceseId, @UserId)          version 3: as version 2 without HasRemovedUsers (the forwarder no longer disables logins; the
--                                                             sweep does).
-- Depends on: 156_dbo_LegacyXref.sql. Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes need QUOTED_IDENTIFIER ON).
-- This header is a batch of its own (the GO below), so the stored text of the procedures does not carry it.
GO

IF OBJECT_ID(N'dbo.LegacySyncQueue', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegacySyncQueue
    (
        Id            bigint        IDENTITY (1, 1) NOT NULL,
        Kind          tinyint       NOT NULL,
        EntityId      int           NOT NULL,
        Status        tinyint       NOT NULL CONSTRAINT DF_LegacySyncQueue_Status DEFAULT (0),
        Attempts      int           NOT NULL CONSTRAINT DF_LegacySyncQueue_Attempts DEFAULT (0),
        Version       int           NOT NULL CONSTRAINT DF_LegacySyncQueue_Version DEFAULT (1),
        NextAttemptAt datetime2(3)  NOT NULL CONSTRAINT DF_LegacySyncQueue_NextAttemptAt DEFAULT (SYSUTCDATETIME()),
        LockedUntil   datetime2(3)  NULL,
        LastError     nvarchar(200) NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_LegacySyncQueue_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_LegacySyncQueue PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_LegacySyncQueue_Kind CHECK (Kind BETWEEN 1 AND 4),
        CONSTRAINT CK_LegacySyncQueue_Status CHECK (Status IN (0, 1))
    );
    CREATE UNIQUE INDEX UX_LegacySyncQueue_Open ON dbo.LegacySyncQueue (Kind, EntityId) WHERE Status = 0;
    CREATE INDEX IX_LegacySyncQueue_Due ON dbo.LegacySyncQueue (NextAttemptAt, Kind, Id) INCLUDE (EntityId, Version, Attempts, LockedUntil) WHERE Status = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySyncQueue_Add
    @Kind     tinyint,
    @EntityId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.LegacySyncQueue WITH (UPDLOCK, HOLDLOCK)
        SET Version = Version + 1, Attempts = 0, NextAttemptAt = SYSUTCDATETIME(), LastError = NULL, UpdatedAt = SYSUTCDATETIME()
        WHERE Kind = @Kind AND EntityId = @EntityId AND Status = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            DELETE FROM dbo.LegacySyncQueue WHERE Kind = @Kind AND EntityId = @EntityId AND Status = 1;
            INSERT INTO dbo.LegacySyncQueue (Kind, EntityId) VALUES (@Kind, @EntityId);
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
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySyncQueue_AddPendingParishes
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO dbo.LegacySyncQueue (Kind, EntityId)
    SELECT 2, p.Id  -- 2 = LegacySyncKind.Parish
    FROM dbo.Parish AS p
    WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacyParishXref AS x WHERE x.ParishId = p.Id)
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacySyncQueue AS q WITH (UPDLOCK, HOLDLOCK) WHERE q.Kind = 2 AND q.EntityId = p.Id AND q.Status = 0);

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySyncQueue_Claim
    @MaxRows     int,
    @LockSeconds int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    WITH due AS
    (
        SELECT TOP (@MaxRows) q.Id, q.Kind, q.EntityId, q.Version, q.Attempts, q.LockedUntil
        FROM dbo.LegacySyncQueue AS q WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE q.Status = 0 AND q.NextAttemptAt <= @Now AND (q.LockedUntil IS NULL OR q.LockedUntil < @Now)
        ORDER BY q.NextAttemptAt, q.Kind, q.Id
    )
    UPDATE due
    SET LockedUntil = DATEADD(SECOND, @LockSeconds, @Now)
    OUTPUT inserted.Id, CAST(inserted.Kind AS int) AS Kind, inserted.EntityId, inserted.Version, inserted.Attempts;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySyncQueue_Complete
    @Id      bigint,
    @Version int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DELETE FROM dbo.LegacySyncQueue WHERE Id = @Id AND Version = @Version AND Status = 0;

    IF @@ROWCOUNT = 0
        UPDATE dbo.LegacySyncQueue SET LockedUntil = NULL WHERE Id = @Id;

    SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.LegacySyncQueue WHERE Id = @Id) THEN 0 ELSE 1 END AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySyncQueue_Fail
    @Id           bigint,
    @Version      int,
    @Reason       nvarchar(200),
    @DelayMinutes int,
    @GiveUp       bit
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.LegacySyncQueue
    SET Attempts = Attempts + 1, LastError = @Reason, LockedUntil = NULL, UpdatedAt = SYSUTCDATETIME(),
        NextAttemptAt = DATEADD(MINUTE, @DelayMinutes, SYSUTCDATETIME()),
        Status = CASE WHEN @GiveUp = 1 THEN 1 ELSE 0 END
    WHERE Id = @Id AND Version = @Version AND Status = 0;

    IF @@ROWCOUNT = 0
        UPDATE dbo.LegacySyncQueue SET LockedUntil = NULL WHERE Id = @Id;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetRemovedUsers
    @MaxRows int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@MaxRows) ux.UserId, ux.LegacyDioceseId, ux.LegacySiteLoginId
    FROM dbo.LegacyUserXref AS ux
    JOIN dbo.UserDetails AS u ON u.Id = ux.UserId
    LEFT JOIN dbo.Diocese AS d ON d.Id = u.DioceseId
    LEFT JOIN dbo.LegacyDioceseXref AS dx ON dx.DioceseId = u.DioceseId
    WHERE ux.DisabledAt IS NULL
      AND (u.IsDeleted = 1 OR u.IsActive = 0 OR u.IsLocked = 1 OR u.HasDiocesePortalAccess = 0
           OR d.Id IS NULL OR d.IsDeleted = 1 OR d.IsClosed = 1
           OR dx.LegacyDioceseId IS NULL OR dx.LegacyDioceseId <> ux.LegacyDioceseId)
    ORDER BY ux.UserId;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_LegacyLink_Get
    @DioceseId int,
    @UserId    int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT dx.LegacyDioceseId,
           CASE WHEN ux.LegacyDioceseId = dx.LegacyDioceseId AND ux.DisabledAt IS NULL AND u.DioceseId = d.Id AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                     AND u.HasDiocesePortalAccess = 1 THEN ux.LegacySiteLoginId END AS LegacySiteLoginId,
           CAST(CASE WHEN ux.UserId IS NULL OR ux.LegacyDioceseId <> dx.LegacyDioceseId OR ux.DisabledAt IS NOT NULL
                       OR ISNULL(u.UpdatedAt, u.CreatedAt) > ux.SyncedAt THEN 1 ELSE 0 END AS bit) AS UserSyncDue
    FROM dbo.Diocese AS d
    JOIN dbo.LegacyDioceseXref AS dx ON dx.DioceseId = d.Id
    LEFT JOIN dbo.UserDetails AS u ON u.Id = @UserId
    LEFT JOIN dbo.LegacyUserXref AS ux ON ux.UserId = u.Id
    WHERE d.Id = @DioceseId AND d.IsDeleted = 0 AND d.IsClosed = 0;
END
GO
