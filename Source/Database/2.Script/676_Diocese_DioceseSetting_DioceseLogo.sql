-- One logo per diocese (owner decision 2026-12-02): the logo of the Diocese portal's General Settings page is dbo.Diocese.LogoFileName, the column the Parish Acutis
-- Diocese form writes, instead of Diocese.DioceseSetting.LogoFileName (script 007). Both forms keep the file in Dioceses/Logos under the Diocese/Parish shared file folder
-- (Parish Acutis writes there too since this change; scripts/migrate-logo-signature-files.ps1 moves the files Acutis had stored under its own folder).
-- 1. Migration: a diocese whose General Settings had a logo takes it as dbo.Diocese.LogoFileName (the diocese's own choice wins over an Acutis upload; the replaced Acutis file
--    is left on disk, unreferenced); Diocese.DioceseSetting.LogoFileName is then cleared and retired (kept, no longer read or written).
-- 2. Diocese.usp_DioceseSetting_Manage version 2 (base: 077_Diocese_DioceseSetting_Manage.sql), same parameters and ActionIds:
--   1 = get          HasLogo reads dbo.Diocese.LogoFileName.
--   6 = save logo    updates dbo.Diocese.LogoFileName; one row Result 1 done / 0 diocese not found, StoredFileName = the previous logo file (the service removes it).
--   7 = save signature  unchanged (the diocese's digital signature stays on Diocese.DioceseSetting).
--   8 = files        LogoFileName from dbo.Diocese, SignatureFileName from Diocese.DioceseSetting (no row when the diocese does not exist).
--   2 to 5 are unchanged.
-- Depends on: 003_dbo_Diocese.sql, 077_Diocese_DioceseSetting_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'Diocese.DioceseSetting', N'LogoFileName') IS NOT NULL
BEGIN
    UPDATE d
    SET d.LogoFileName = s.LogoFileName
    FROM dbo.Diocese AS d
         INNER JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.Id
    WHERE s.LogoFileName IS NOT NULL;

    UPDATE Diocese.DioceseSetting SET LogoFileName = NULL WHERE LogoFileName IS NOT NULL;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_DioceseSetting_Manage
    @ActionId            int,
    @DioceseId           int,
    @IsAutoCode          bit           = NULL,
    @VicariatePrefix     nvarchar(15)  = NULL,
    @ParishPrefix        nvarchar(15)  = NULL,
    @MissionParishPrefix nvarchar(15)  = NULL,
    @StaffPrefix         nvarchar(15)  = NULL,
    @GoogleCalendarId    nvarchar(255) = NULL,
    @GoogleCalendarUrl   nvarchar(500) = NULL,
    @BannerId            int           = NULL,
    @OriginalFileName    nvarchar(255) = NULL,
    @StoredFileName      nvarchar(100) = NULL,
    @CreatedBy           int           = NULL,
    @UpdatedBy           int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxBanners int = 10;

    IF @ActionId = 1
    BEGIN
        -- The settings of the diocese (a diocese without a row types its codes by hand and has no prefix), then its banners.
        SELECT d.Id AS DioceseId,
               d.Code AS DioceseCode,
               d.Name AS DioceseName,
               ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode,
               s.VicariatePrefix,
               s.ParishPrefix,
               s.MissionParishPrefix,
               s.StaffPrefix,
               s.GoogleCalendarId,
               s.GoogleCalendarUrl,
               CAST(CASE WHEN d.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               CAST(CASE WHEN s.SignatureFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasSignature
        FROM dbo.Diocese AS d
             LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.Id
        WHERE d.Id = @DioceseId AND d.IsDeleted = 0;

        SELECT b.Id, b.OriginalFileName, b.SortOrder
        FROM Diocese.BannerImage AS b
        WHERE b.DioceseId = @DioceseId
        ORDER BY b.SortOrder, b.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        -- The prefixes are kept only for automatic codes (a diocese that types its codes has none to apply).
        UPDATE Diocese.DioceseSetting
        SET IsAutoCode = @IsAutoCode,
            VicariatePrefix = CASE WHEN @IsAutoCode = 1 THEN @VicariatePrefix END,
            ParishPrefix = CASE WHEN @IsAutoCode = 1 THEN @ParishPrefix END,
            MissionParishPrefix = CASE WHEN @IsAutoCode = 1 THEN @MissionParishPrefix END,
            StaffPrefix = CASE WHEN @IsAutoCode = 1 THEN @StaffPrefix END,
            GoogleCalendarId = @GoogleCalendarId,
            GoogleCalendarUrl = @GoogleCalendarUrl,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE DioceseId = @DioceseId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, VicariatePrefix, ParishPrefix, MissionParishPrefix, StaffPrefix, GoogleCalendarId, GoogleCalendarUrl, CreatedBy)
            SELECT @DioceseId, @IsAutoCode,
                   CASE WHEN @IsAutoCode = 1 THEN @VicariatePrefix END,
                   CASE WHEN @IsAutoCode = 1 THEN @ParishPrefix END,
                   CASE WHEN @IsAutoCode = 1 THEN @MissionParishPrefix END,
                   CASE WHEN @IsAutoCode = 1 THEN @StaffPrefix END,
                   @GoogleCalendarId, @GoogleCalendarUrl, @UpdatedBy;
        END

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF (SELECT COUNT(*) FROM Diocese.BannerImage WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId) >= @MaxBanners
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Diocese.BannerImage (DioceseId, OriginalFileName, StoredFileName, SortOrder, CreatedBy)
        SELECT @DioceseId, @OriginalFileName, @StoredFileName, ISNULL(MAX(SortOrder), 0) + 1, @CreatedBy
        FROM Diocese.BannerImage
        WHERE DioceseId = @DioceseId;

        COMMIT TRANSACTION;
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);

        DELETE FROM Diocese.BannerImage
        OUTPUT DELETED.StoredFileName INTO @Removed (StoredFileName)
        WHERE Id = @BannerId AND DioceseId = @DioceseId;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result,
               (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT b.StoredFileName, b.OriginalFileName
        FROM Diocese.BannerImage AS b
        WHERE b.Id = @BannerId AND b.DioceseId = @DioceseId;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        -- The one logo of the diocese (dbo.Diocese.LogoFileName, also written by the Parish Acutis Diocese form).
        DECLARE @PreviousLogo nvarchar(255), @LogoRows int;

        UPDATE dbo.Diocese
        SET @PreviousLogo = LogoFileName, LogoFileName = @StoredFileName, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @DioceseId AND IsDeleted = 0;
        SET @LogoRows = @@ROWCOUNT;

        SELECT @LogoRows AS Result, CASE WHEN @LogoRows = 0 THEN NULL ELSE @PreviousLogo END AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS StoredFileName;
            RETURN;
        END

        DECLARE @Previous nvarchar(255);

        BEGIN TRANSACTION;

        SELECT @Previous = SignatureFileName
        FROM Diocese.DioceseSetting WITH (UPDLOCK, HOLDLOCK)
        WHERE DioceseId = @DioceseId;

        UPDATE Diocese.DioceseSetting
        SET SignatureFileName = @StoredFileName,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE DioceseId = @DioceseId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Diocese.DioceseSetting (DioceseId, SignatureFileName, CreatedBy)
            VALUES (@DioceseId, @StoredFileName, @UpdatedBy);
        END

        COMMIT TRANSACTION;
        SELECT 1 AS Result, @Previous AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        SELECT d.LogoFileName, s.SignatureFileName
        FROM dbo.Diocese AS d
             LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.Id
        WHERE d.Id = @DioceseId AND d.IsDeleted = 0;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
