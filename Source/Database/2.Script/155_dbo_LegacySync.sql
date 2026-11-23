-- Owner decision O16 (2026-11-20, Doc/Migration/OptionCDioceseApi/03-implementation-plan.md): when a diocese or a parish is created or deleted in Catholic
-- Connect, the same happens in the legacy OptionC database (optionccom) through new endpoints of the legacy OptionC Diocese API (CatholicConnectSync,
-- legacy repository, BackEnd/Database/DioceseScopeFix/008). No trigger, no synonym, no cross-database write: the APIs call the legacy API after their own
-- save and keep the legacy ids here. The diocese link columns exist since script 152 (dbo.Diocese.LegacyDioceseId / LegacyUserId, both or none).
-- dbo.Parish gains:
--   LegacyParishId int NULL     the legacy parish (Diocese.ParishList.ID of optionccom; those ids are NEGATIVE, identity seed -2, increment -1)
--   CK_Parish_LegacyParishId    NULL or not 0
--   UX_Parish_LegacyParishId    unique (LegacyParishId) WHERE LegacyParishId IS NOT NULL AND IsDeleted = 0: two live parishes never share one legacy parish
--   IX_Parish_LegacyPending     (DioceseId) INCLUDE (Id) WHERE LegacyParishId IS NULL AND MainParishId IS NULL AND IsDeleted = 0: the live main parishes not linked yet
-- Procedures (dbo: called by the ParishAcutis and the Diocese APIs; one purpose each, no ActionId; all seeks on primary keys or the filtered index above):
--   dbo.usp_LegacySync_GetDiocese (@DioceseId)              the values the legacy diocese is created from (name, address, state code, country name, phone,
--                                                          fax, website, administrator name and e-mail from dbo.UserDetails by AdminUserId) and the link;
--                                                          also for a deleted diocese (the delete sync reads it after the soft delete). Never a password.
--   dbo.usp_LegacySync_GetParish (@ParishId)                the values the legacy parish is created from, its MainParishId (a mission parish is not synced),
--                                                          IsDeleted, LegacyParishId and the LegacyDioceseId of its diocese.
--   dbo.usp_LegacySync_GetPendingParishes (@DioceseId, @MaxRows)  ids of the live main parishes of the diocese without LegacyParishId (oldest first,
--                                                          at most @MaxRows): the parishes of an Excel import, or of a diocese linked late.
--   dbo.usp_LegacySync_SetDioceseLink (@DioceseId, @LegacyDioceseId, @LegacyUserId)  stores the link of a live diocese that has none; result
--                                                          LinkResult 1 stored, 0 not stored (no such live diocese, or it is linked already), -1 another
--                                                          live diocese already has this legacy diocese (UX_Diocese_LegacyDioceseId, checked first and
--                                                          caught in CATCH for a concurrent save).
--   dbo.usp_LegacySync_SetParishLink (@ParishId, @LegacyParishId)  the same for a live parish: 1, 0, -1 (UX_Parish_LegacyParishId).
-- The link writes do not stamp UpdatedBy / UpdatedAt: they are made by the system after the user's save, not by a user change.
-- Depends on: 013_dbo_Parish.sql, 028_dbo_Diocese_AdminUser.sql, 152_dbo_Diocese_LegacyLink.sql. Safe to run more than once.
-- Run with sqlcmd -C -I -b (the filtered indexes need QUOTED_IDENTIFIER ON).
-- This header is a batch of its own (the GO below), so the stored text of the procedures does not carry it.
GO

IF COL_LENGTH(N'dbo.Parish', N'LegacyParishId') IS NULL
    ALTER TABLE dbo.Parish ADD LegacyParishId int NULL;
GO

IF OBJECT_ID(N'dbo.CK_Parish_LegacyParishId', N'C') IS NULL
    ALTER TABLE dbo.Parish WITH CHECK ADD CONSTRAINT CK_Parish_LegacyParishId CHECK (LegacyParishId IS NULL OR LegacyParishId <> 0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'UX_Parish_LegacyParishId')
    CREATE UNIQUE INDEX UX_Parish_LegacyParishId ON dbo.Parish (LegacyParishId) WHERE LegacyParishId IS NOT NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'IX_Parish_LegacyPending')
    CREATE INDEX IX_Parish_LegacyPending ON dbo.Parish (DioceseId) WHERE LegacyParishId IS NULL AND MainParishId IS NULL AND IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_GetDiocese
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.Id, d.Name, d.AddressLine1, d.City, s.Code AS StateCode, s.Name AS StateName, d.ZipCode, c.Name AS CountryName,
           COALESCE(NULLIF(d.Phone, N''), d.Mobile) AS Phone, d.Fax, d.Website,
           a.FirstName AS AdminFirstName, a.LastName AS AdminLastName, a.Email AS AdminEmail,
           d.LegacyDioceseId, d.LegacyUserId, d.IsDeleted
    FROM dbo.Diocese AS d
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
           COALESCE(NULLIF(p.Landline, N''), p.Mobile) AS Phone, p.Email, p.Website, p.IsDeleted, p.LegacyParishId, d.LegacyDioceseId
    FROM dbo.Parish AS p
    JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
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
    WHERE p.DioceseId = @DioceseId AND p.LegacyParishId IS NULL AND p.MainParishId IS NULL AND p.IsDeleted = 0
    ORDER BY p.Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_SetDioceseLink
    @DioceseId       int,
    @LegacyDioceseId int,
    @LegacyUserId    int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE LegacyDioceseId = @LegacyDioceseId AND IsDeleted = 0 AND Id <> @DioceseId)
        BEGIN
            SELECT -1 AS LinkResult;
            RETURN;
        END

        UPDATE dbo.Diocese
        SET LegacyDioceseId = @LegacyDioceseId, LegacyUserId = @LegacyUserId
        WHERE Id = @DioceseId AND IsDeleted = 0 AND LegacyDioceseId IS NULL AND LegacyUserId IS NULL;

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

CREATE OR ALTER PROCEDURE dbo.usp_LegacySync_SetParishLink
    @ParishId       int,
    @LegacyParishId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE LegacyParishId = @LegacyParishId AND IsDeleted = 0 AND Id <> @ParishId)
        BEGIN
            SELECT -1 AS LinkResult;
            RETURN;
        END

        UPDATE dbo.Parish
        SET LegacyParishId = @LegacyParishId
        WHERE Id = @ParishId AND IsDeleted = 0 AND LegacyParishId IS NULL;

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
