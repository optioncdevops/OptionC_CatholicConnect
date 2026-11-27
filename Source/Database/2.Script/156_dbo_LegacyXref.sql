-- Owner decision O17 (2026-11-23, Doc/Migration/OptionCDioceseApi/03-implementation-plan.md): the links between Catholic Connect and the legacy OptionC
-- database (optionccom) leave the master tables and live in three cross-reference tables, and every diocese account gets its OWN legacy login (until now
-- every account of a diocese acted as one shared legacy login kept as dbo.Diocese.LegacyUserId).
-- New tables (dbo: shared by the ParishAcutis, Diocese and Parish APIs; ON DELETE CASCADE, so removing a Catholic Connect row removes only its mapping):
--   dbo.LegacyDioceseXref (DioceseId PK -> dbo.Diocese, LegacyDioceseId > 0, LinkedAt)
--       UX_LegacyDioceseXref_LegacyDioceseId   one legacy diocese belongs to one Catholic Connect diocese (a deleted diocese keeps its row)
--   dbo.LegacyParishXref  (ParishId PK -> dbo.Parish, LegacyParishId <> 0 (legacy parish ids are negative), LinkedAt)
--       UX_LegacyParishXref_LegacyParishId
--   dbo.LegacyUserXref    (UserId PK -> dbo.UserDetails, LegacyDioceseId > 0, LegacySiteLoginId > 0 (Access.SiteLogins.SiteLoginID: the value the
--                          legacy token's UserId and SiteLoginID claims carry), LegacyUserId (Diocese.Users.ID, NULL when not known), LinkedAt,
--                          SyncedAt (the last time the legacy login was written from this account), DisabledAt (set when the legacy login was disabled
--                          because the account was deleted, deactivated, lost the Diocese portal or moved to another diocese; NULL = in use))
--       UX_LegacyUserXref_LegacySiteLoginId    one legacy login belongs to one account
--       IX_LegacyUserXref_LegacyDioceseId      (LegacyDioceseId) INCLUDE (LegacySiteLoginId) WHERE DisabledAt IS NULL: the logins in use of a legacy diocese
-- Moved (once, when the old columns still exist; dynamic SQL so the script compiles after they are gone):
--   dbo.Diocese.LegacyDioceseId -> dbo.LegacyDioceseXref (a live row wins when two rows shared one legacy diocese);
--   dbo.Diocese.LegacyUserId    -> dbo.LegacyUserXref of the diocese's AdminUserId (that login was created for the administrator by CreateDiocese, O16);
--   dbo.Parish.LegacyParishId   -> dbo.LegacyParishXref (a live row wins).
-- Then dropped: CK_Diocese_LegacyLink, UX_Diocese_LegacyDioceseId, dbo.Diocese.LegacyDioceseId / LegacyUserId (script 152); CK_Parish_LegacyParishId,
-- UX_Parish_LegacyParishId, IX_Parish_LegacyPending, dbo.Parish.LegacyParishId (script 155).
-- Procedures (no ActionId: one purpose each; every read is a seek on a primary key or the indexes named):
--   dbo.usp_LegacySync_GetDiocese (@DioceseId)          version 2: as script 155 without LegacyUserId, plus IsClosed; the link from dbo.LegacyDioceseXref.
--   dbo.usp_LegacySync_GetParish (@ParishId)            version 2: the links from dbo.LegacyParishXref and dbo.LegacyDioceseXref.
--   dbo.usp_LegacySync_GetPendingParishes (@DioceseId, @MaxRows)  version 2: the live main parishes of the diocese without a dbo.LegacyParishXref row
--                                                       (IX_Parish_List seek on DioceseId, anti-join on PK_LegacyParishXref).
--   dbo.usp_LegacySync_SetDioceseLink (@DioceseId, @LegacyDioceseId, @LegacySiteLoginId, @LegacyUserId)  version 2: stores the link of a live diocese
--                                                       that has none and, when @LegacySiteLoginId > 0 and the diocese has an administrator, the
--                                                       administrator's own legacy login (dbo.LegacyUserXref), in one transaction. LinkResult 1 stored,
--                                                       0 not stored (no such live diocese, or linked already), -1 the legacy diocese or the legacy login
--                                                       belongs to another row already.
--   dbo.usp_LegacySync_SetParishLink (@ParishId, @LegacyParishId)  version 2: the same for a live parish: 1, 0, -1.
--   dbo.usp_LegacySync_GetUser (@UserId)                new: the account (e-mail, names, IsUsable = live, active, not locked, with Diocese portal access), the legacy
--                                                       diocese of its diocese (live, not closed, linked) and its own legacy login, if any. Never a password.
--   dbo.usp_LegacySync_SetUserLink (@UserId, @LegacyDioceseId, @LegacySiteLoginId, @LegacyUserId)  new: stores or replaces the account's legacy login,
--                                                       SyncedAt = now, DisabledAt = NULL. LinkResult 1 stored, 0 no such live account, -1 the legacy
--                                                       login belongs to another account.
--   dbo.usp_LegacySync_GetRemovedUsers (@LegacyDioceseId, @MaxRows)  new: the logins in use of a legacy diocese whose account is deleted, inactive,
--                                                       locked, without Diocese portal access or now in a diocese linked to another legacy diocese
--                                                       (by UserId: covered by IX_LegacyUserXref_LegacyDioceseId, whose key carries the clustered UserId).
--   dbo.usp_LegacySync_SetUserDisabled (@UserId, @LegacySiteLoginId)  new: DisabledAt = now for that login of the account. RowsAffected.
--   Diocese.usp_LegacyLink_Get (@DioceseId, @UserId)    version 2 (the guard of the legacy forwarder): no row when the diocese is not live, closed or not
--                                                       linked; otherwise LegacyDioceseId, LegacySiteLoginId (the signed-in account's own login in use for
--                                                       this legacy diocese, only while the account is usable and in this diocese; NULL otherwise), UserSyncDue (1 when the account has no login in use
--                                                       for this legacy diocese or was changed after SyncedAt) and HasRemovedUsers (1 when a login in use of
--                                                       this legacy diocese belongs to an account that may no longer use it).
-- The link writes do not stamp UpdatedBy / UpdatedAt of the master rows: they are made by the system after the user's save.
-- Depends on: 005_dbo_UserDetails.sql, 012_dbo_UserDetails_PortalAccess.sql, 013_dbo_Parish.sql, 028_dbo_Diocese_AdminUser.sql, 152_dbo_Diocese_LegacyLink.sql,
-- 155_dbo_LegacySync.sql. Safe to run more than once. Run with sqlcmd -C -I -b (the filtered index needs QUOTED_IDENTIFIER ON).
-- This header is a batch of its own (the GO below), so the stored text of the procedures does not carry it.
GO

IF OBJECT_ID(N'dbo.LegacyDioceseXref', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegacyDioceseXref
    (
        DioceseId       int          NOT NULL,
        LegacyDioceseId int          NOT NULL,
        LinkedAt        datetime2(3) NOT NULL CONSTRAINT DF_LegacyDioceseXref_LinkedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_LegacyDioceseXref PRIMARY KEY CLUSTERED (DioceseId),
        CONSTRAINT FK_LegacyDioceseXref_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LegacyDioceseXref_LegacyDioceseId CHECK (LegacyDioceseId > 0)
    );
    CREATE UNIQUE INDEX UX_LegacyDioceseXref_LegacyDioceseId ON dbo.LegacyDioceseXref (LegacyDioceseId);
END
GO

IF OBJECT_ID(N'dbo.LegacyParishXref', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegacyParishXref
    (
        ParishId       int          NOT NULL,
        LegacyParishId int          NOT NULL,
        LinkedAt       datetime2(3) NOT NULL CONSTRAINT DF_LegacyParishXref_LinkedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_LegacyParishXref PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_LegacyParishXref_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LegacyParishXref_LegacyParishId CHECK (LegacyParishId <> 0)
    );
    CREATE UNIQUE INDEX UX_LegacyParishXref_LegacyParishId ON dbo.LegacyParishXref (LegacyParishId);
END
GO

IF OBJECT_ID(N'dbo.LegacyUserXref', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegacyUserXref
    (
        UserId            int          NOT NULL,
        LegacyDioceseId   int          NOT NULL,
        LegacySiteLoginId int          NOT NULL,
        LegacyUserId      int          NULL,
        LinkedAt          datetime2(3) NOT NULL CONSTRAINT DF_LegacyUserXref_LinkedAt DEFAULT (SYSUTCDATETIME()),
        SyncedAt          datetime2(3) NOT NULL CONSTRAINT DF_LegacyUserXref_SyncedAt DEFAULT (SYSUTCDATETIME()),
        DisabledAt        datetime2(3) NULL,
        CONSTRAINT PK_LegacyUserXref PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_LegacyUserXref_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id) ON DELETE CASCADE,
        CONSTRAINT CK_LegacyUserXref_Ids CHECK (LegacyDioceseId > 0 AND LegacySiteLoginId > 0 AND (LegacyUserId IS NULL OR LegacyUserId > 0))
    );
    CREATE UNIQUE INDEX UX_LegacyUserXref_LegacySiteLoginId ON dbo.LegacyUserXref (LegacySiteLoginId);
    CREATE INDEX IX_LegacyUserXref_LegacyDioceseId ON dbo.LegacyUserXref (LegacyDioceseId) INCLUDE (LegacySiteLoginId) WHERE DisabledAt IS NULL;
END
GO

-- ===== move the links of scripts 152 and 155 (only while the old columns exist) =====
IF COL_LENGTH(N'dbo.Diocese', N'LegacyDioceseId') IS NOT NULL AND COL_LENGTH(N'dbo.Diocese', N'LegacyUserId') IS NOT NULL
BEGIN
    EXEC (N'
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;

        INSERT INTO dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId)
        SELECT r.Id, r.LegacyDioceseId
        FROM (SELECT d.Id, d.LegacyDioceseId, ROW_NUMBER() OVER (PARTITION BY d.LegacyDioceseId ORDER BY d.IsDeleted, d.Id) AS RowNo
              FROM dbo.Diocese AS d
              WHERE d.LegacyDioceseId IS NOT NULL) AS r
        WHERE r.RowNo = 1
          AND NOT EXISTS (SELECT 1 FROM dbo.LegacyDioceseXref AS x WHERE x.DioceseId = r.Id OR x.LegacyDioceseId = r.LegacyDioceseId);

        INSERT INTO dbo.LegacyUserXref (UserId, LegacyDioceseId, LegacySiteLoginId)
        SELECT r.AdminUserId, r.LegacyDioceseId, r.LegacyUserId
        FROM (SELECT d.AdminUserId, d.LegacyDioceseId, d.LegacyUserId, ROW_NUMBER() OVER (PARTITION BY d.LegacyUserId ORDER BY d.IsDeleted, d.Id) AS RowNo
              FROM dbo.Diocese AS d
              JOIN dbo.LegacyDioceseXref AS x ON x.DioceseId = d.Id AND x.LegacyDioceseId = d.LegacyDioceseId
              WHERE d.AdminUserId IS NOT NULL AND d.LegacyUserId IS NOT NULL) AS r
        WHERE r.RowNo = 1
          AND NOT EXISTS (SELECT 1 FROM dbo.LegacyUserXref AS u WHERE u.UserId = r.AdminUserId OR u.LegacySiteLoginId = r.LegacyUserId);

        COMMIT TRANSACTION;');
END
GO

IF COL_LENGTH(N'dbo.Parish', N'LegacyParishId') IS NOT NULL
BEGIN
    EXEC (N'
        INSERT INTO dbo.LegacyParishXref (ParishId, LegacyParishId)
        SELECT r.Id, r.LegacyParishId
        FROM (SELECT p.Id, p.LegacyParishId, ROW_NUMBER() OVER (PARTITION BY p.LegacyParishId ORDER BY p.IsDeleted, p.Id) AS RowNo
              FROM dbo.Parish AS p
              WHERE p.LegacyParishId IS NOT NULL) AS r
        WHERE r.RowNo = 1
          AND NOT EXISTS (SELECT 1 FROM dbo.LegacyParishXref AS x WHERE x.ParishId = r.Id OR x.LegacyParishId = r.LegacyParishId);');
END
GO

-- ===== drop the old columns and their constraints and indexes =====
IF OBJECT_ID(N'dbo.CK_Diocese_LegacyLink', N'C') IS NOT NULL
    ALTER TABLE dbo.Diocese DROP CONSTRAINT CK_Diocese_LegacyLink;
GO

DROP INDEX IF EXISTS UX_Diocese_LegacyDioceseId ON dbo.Diocese;
GO

IF COL_LENGTH(N'dbo.Diocese', N'LegacyDioceseId') IS NOT NULL
    ALTER TABLE dbo.Diocese DROP COLUMN LegacyDioceseId;
GO

IF COL_LENGTH(N'dbo.Diocese', N'LegacyUserId') IS NOT NULL
    ALTER TABLE dbo.Diocese DROP COLUMN LegacyUserId;
GO

IF OBJECT_ID(N'dbo.CK_Parish_LegacyParishId', N'C') IS NOT NULL
    ALTER TABLE dbo.Parish DROP CONSTRAINT CK_Parish_LegacyParishId;
GO

DROP INDEX IF EXISTS UX_Parish_LegacyParishId ON dbo.Parish;
GO

DROP INDEX IF EXISTS IX_Parish_LegacyPending ON dbo.Parish;
GO

IF COL_LENGTH(N'dbo.Parish', N'LegacyParishId') IS NOT NULL
    ALTER TABLE dbo.Parish DROP COLUMN LegacyParishId;
GO

-- ===== procedures =====
CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetDiocese
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.Id, d.Name, d.AddressLine1, d.City, s.Code AS StateCode, s.Name AS StateName, d.ZipCode, c.Name AS CountryName,
           COALESCE(NULLIF(d.Phone, N''), d.Mobile) AS Phone, d.Fax, d.Website,
           a.FirstName AS AdminFirstName, a.LastName AS AdminLastName, a.Email AS AdminEmail,
           x.LegacyDioceseId, d.IsClosed, d.IsDeleted
    FROM dbo.Diocese AS d
    LEFT JOIN dbo.LegacyDioceseXref AS x ON x.DioceseId = d.Id
    LEFT JOIN dbo.State AS s ON s.Id = d.StateId
    LEFT JOIN dbo.Country AS c ON c.Id = d.CountryId
    LEFT JOIN dbo.UserDetails AS a ON a.Id = d.AdminUserId
    WHERE d.Id = @DioceseId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetParish
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.Id, p.DioceseId, p.MainParishId, p.Code, p.Name, p.AddressLine1, p.City, s.Code AS StateCode, p.ZipCode,
           COALESCE(NULLIF(p.Landline, N''), p.Mobile) AS Phone, p.Email, p.Website, p.IsDeleted, px.LegacyParishId, dx.LegacyDioceseId
    FROM dbo.Parish AS p
    LEFT JOIN dbo.LegacyParishXref AS px ON px.ParishId = p.Id
    LEFT JOIN dbo.LegacyDioceseXref AS dx ON dx.DioceseId = p.DioceseId
    LEFT JOIN dbo.State AS s ON s.Id = p.StateId
    WHERE p.Id = @ParishId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetPendingParishes
    @DioceseId int,
    @MaxRows   int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@MaxRows) p.Id
    FROM dbo.Parish AS p
    WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacyParishXref AS x WHERE x.ParishId = p.Id)
    ORDER BY p.Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_SetDioceseLink
    @DioceseId         int,
    @LegacyDioceseId   int,
    @LegacySiteLoginId int = NULL,
    @LegacyUserId      int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdminUserId int, @IsLinkable bit = 0;

    -- The refusals are decided before the transaction (no ROLLBACK on a normal path, so a caller's own transaction is never ended here); a concurrent save
    -- that slips between the checks and the inserts hits PK_LegacyDioceseXref, UX_LegacyDioceseXref_LegacyDioceseId or UX_LegacyUserXref_LegacySiteLoginId
    -- and is answered -1 by the CATCH.
    SELECT @AdminUserId = d.AdminUserId, @IsLinkable = 1
    FROM dbo.Diocese AS d
    WHERE d.Id = @DioceseId AND d.IsDeleted = 0
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacyDioceseXref AS x WHERE x.DioceseId = d.Id);

    IF EXISTS (SELECT 1 FROM dbo.LegacyDioceseXref WHERE LegacyDioceseId = @LegacyDioceseId AND DioceseId <> @DioceseId)
       OR (@LegacySiteLoginId > 0 AND EXISTS (SELECT 1 FROM dbo.LegacyUserXref WHERE LegacySiteLoginId = @LegacySiteLoginId AND UserId <> ISNULL(@AdminUserId, 0)))
    BEGIN
        SELECT -1 AS LinkResult;
        RETURN;
    END

    IF @IsLinkable = 0
    BEGIN
        SELECT 0 AS LinkResult;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId) VALUES (@DioceseId, @LegacyDioceseId);

        IF @LegacySiteLoginId > 0 AND @AdminUserId IS NOT NULL
        BEGIN
            DELETE FROM dbo.LegacyUserXref WHERE UserId = @AdminUserId;
            INSERT INTO dbo.LegacyUserXref (UserId, LegacyDioceseId, LegacySiteLoginId, LegacyUserId) VALUES (@AdminUserId, @LegacyDioceseId, @LegacySiteLoginId, NULLIF(@LegacyUserId, 0));
        END

        COMMIT TRANSACTION;
        SELECT 1 AS LinkResult;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -1 AS LinkResult;
            RETURN;
        END;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_SetParishLink
    @ParishId       int,
    @LegacyParishId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF EXISTS (SELECT 1 FROM dbo.LegacyParishXref WHERE LegacyParishId = @LegacyParishId AND ParishId <> @ParishId)
        BEGIN
            SELECT -1 AS LinkResult;
            RETURN;
        END

        INSERT INTO dbo.LegacyParishXref (ParishId, LegacyParishId)
        SELECT p.Id, @LegacyParishId
        FROM dbo.Parish AS p
        WHERE p.Id = @ParishId AND p.IsDeleted = 0
          AND NOT EXISTS (SELECT 1 FROM dbo.LegacyParishXref AS x WHERE x.ParishId = p.Id);

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS LinkResult;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -1 AS LinkResult;
            RETURN;
        END;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetUser
    @UserId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.Id, u.DioceseId, u.Email, u.FirstName, u.LastName,
           CAST(CASE WHEN u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1 THEN 1 ELSE 0 END AS bit) AS IsUsable,
           dx.LegacyDioceseId,
           ux.LegacyDioceseId AS LinkedLegacyDioceseId, ux.LegacySiteLoginId, CAST(CASE WHEN ux.DisabledAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsDisabled
    FROM dbo.UserDetails AS u
    LEFT JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0 AND d.IsClosed = 0
    LEFT JOIN dbo.LegacyDioceseXref AS dx ON dx.DioceseId = d.Id
    LEFT JOIN dbo.LegacyUserXref AS ux ON ux.UserId = u.Id
    WHERE u.Id = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_SetUserLink
    @UserId            int,
    @LegacyDioceseId   int,
    @LegacySiteLoginId int,
    @LegacyUserId      int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Refusals before the transaction (see usp_LegacySync_SetDioceseLink); a concurrent save hits UX_LegacyUserXref_LegacySiteLoginId or PK_LegacyUserXref.
    IF EXISTS (SELECT 1 FROM dbo.LegacyUserXref WHERE LegacySiteLoginId = @LegacySiteLoginId AND UserId <> @UserId)
    BEGIN
        SELECT -1 AS LinkResult;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND IsDeleted = 0)
    BEGIN
        SELECT 0 AS LinkResult;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.LegacyUserXref WITH (UPDLOCK, HOLDLOCK)
        SET LegacyDioceseId = @LegacyDioceseId, LegacySiteLoginId = @LegacySiteLoginId, LegacyUserId = NULLIF(@LegacyUserId, 0),
            SyncedAt = SYSUTCDATETIME(), DisabledAt = NULL,
            LinkedAt = CASE WHEN LegacySiteLoginId = @LegacySiteLoginId THEN LinkedAt ELSE SYSUTCDATETIME() END
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.LegacyUserXref (UserId, LegacyDioceseId, LegacySiteLoginId, LegacyUserId)
            VALUES (@UserId, @LegacyDioceseId, @LegacySiteLoginId, NULLIF(@LegacyUserId, 0));

        COMMIT TRANSACTION;
        SELECT 1 AS LinkResult;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -1 AS LinkResult;
            RETURN;
        END;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetRemovedUsers
    @LegacyDioceseId int,
    @MaxRows         int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@MaxRows) ux.UserId, ux.LegacyDioceseId, ux.LegacySiteLoginId
    FROM dbo.LegacyUserXref AS ux
    JOIN dbo.UserDetails AS u ON u.Id = ux.UserId
    LEFT JOIN dbo.LegacyDioceseXref AS dx ON dx.DioceseId = u.DioceseId
    WHERE ux.LegacyDioceseId = @LegacyDioceseId AND ux.DisabledAt IS NULL
      AND (u.IsDeleted = 1 OR u.IsActive = 0 OR u.IsLocked = 1 OR u.HasDiocesePortalAccess = 0 OR dx.LegacyDioceseId IS NULL OR dx.LegacyDioceseId <> ux.LegacyDioceseId)
    ORDER BY ux.UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_SetUserDisabled
    @UserId            int,
    @LegacySiteLoginId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.LegacyUserXref
    SET DisabledAt = SYSUTCDATETIME()
    WHERE UserId = @UserId AND LegacySiteLoginId = @LegacySiteLoginId AND DisabledAt IS NULL;

    SELECT @@ROWCOUNT AS RowsAffected;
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
                       OR ISNULL(u.UpdatedAt, u.CreatedAt) > ux.SyncedAt THEN 1 ELSE 0 END AS bit) AS UserSyncDue,
           CAST(CASE WHEN EXISTS (SELECT 1
                                  FROM dbo.LegacyUserXref AS r
                                  JOIN dbo.UserDetails AS ru ON ru.Id = r.UserId
                                  LEFT JOIN dbo.LegacyDioceseXref AS rx ON rx.DioceseId = ru.DioceseId
                                  WHERE r.LegacyDioceseId = dx.LegacyDioceseId AND r.DisabledAt IS NULL
                                    AND (ru.IsDeleted = 1 OR ru.IsActive = 0 OR ru.IsLocked = 1 OR ru.HasDiocesePortalAccess = 0 OR rx.LegacyDioceseId IS NULL
                                         OR rx.LegacyDioceseId <> r.LegacyDioceseId)) THEN 1 ELSE 0 END AS bit) AS HasRemovedUsers
    FROM dbo.Diocese AS d
    JOIN dbo.LegacyDioceseXref AS dx ON dx.DioceseId = d.Id
    LEFT JOIN dbo.UserDetails AS u ON u.Id = @UserId
    LEFT JOIN dbo.LegacyUserXref AS ux ON ux.UserId = u.Id
    WHERE d.Id = @DioceseId AND d.IsDeleted = 0 AND d.IsClosed = 0;
END
GO
