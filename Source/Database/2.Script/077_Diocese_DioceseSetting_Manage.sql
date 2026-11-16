-- The General Settings page of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 2.2 and 2.3, phase 2): the automatic code prefixes, the Google
-- Calendar fields (kept and shown, inert: integration deferred, decision D4), the diocese logo, the digital signature and the banner images, managed by
-- Diocese.usp_DioceseSetting_Manage. Replaces the legacy [Diocese].[GetDioceseSettingDetails] and [SaveDioceseSettingDetails] (anonymous controller, ids and
-- formats as VARCHAR(max), banners deleted and re-inserted from position-matched strings, the logo and signature saved by actions the legacy screen never
-- reached, files in the public wwwroot).
-- Tables:
--   Diocese.DioceseSetting  exists since script 007: one row per diocese (DioceseId is the key). A diocese without a row types its codes by hand.
--   Diocese.BannerImage     the banner images of the diocese (OriginalFileName as uploaded, StoredFileName chosen by the server under
--                           ApplicationFilePath:Doc_BasePath/Dioceses/Banners, SortOrder); at most 10 per diocese (@MaxBanners).
-- Diocese.usp_DioceseSetting_Manage: @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)             two result sets: the settings of the diocese (defaults when there is no row; HasLogo, HasSignature) then its banners
--   2 = save settings (Two)                 one row: Result 1 done, 0 the diocese does not exist; upsert of the row (prefixes kept only for automatic codes)
--   3 = add banner (Three)                  one row: Result = the new banner id, 0 diocese not found, -3 the diocese already has @MaxBanners banners
--   4 = delete banner (Four)                one row: Result 1 done / 0 not found in the diocese, StoredFileName (the file the service removes)
--   5 = banner file (Five)                  the StoredFileName and OriginalFileName of one banner of the diocese, for the image answer
--   6 = save logo (Six)                     one row: Result 1 done / 0 diocese not found, StoredFileName = the previous logo file (the service removes it)
--   7 = save signature (Seven)              as 6 for the digital signature
--   8 = logo and signature files (Eight)    one row: LogoFileName and SignatureFileName of the diocese, for the image answers
-- The diocese is always @DioceseId (the signed-in user's, from the token).
-- Depends on: 003_dbo_Diocese.sql, 007_Diocese_Setting.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: PK_DioceseSetting (DioceseId), IX_BannerImage_DioceseId (DioceseId, SortOrder) INCLUDE the names (the list and the count), UX_BannerImage_StoredFileName.
-- Plan check: not run (written 2026-11-13 without access to the development database; every access is a primary key or an index seek on DioceseId).

IF OBJECT_ID(N'Diocese.BannerImage', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.BannerImage
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        DioceseId        int           NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        SortOrder        int           NOT NULL,
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_BannerImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_BannerImage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BannerImage_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id)
    );
    CREATE INDEX IX_BannerImage_DioceseId ON Diocese.BannerImage (DioceseId, SortOrder) INCLUDE (OriginalFileName, StoredFileName);
    CREATE UNIQUE INDEX UX_BannerImage_StoredFileName ON Diocese.BannerImage (StoredFileName);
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
               CAST(CASE WHEN s.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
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

    IF @ActionId = 6 OR @ActionId = 7
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS StoredFileName;
            RETURN;
        END

        DECLARE @Previous nvarchar(255);

        BEGIN TRANSACTION;

        SELECT @Previous = CASE WHEN @ActionId = 6 THEN LogoFileName ELSE SignatureFileName END
        FROM Diocese.DioceseSetting WITH (UPDLOCK, HOLDLOCK)
        WHERE DioceseId = @DioceseId;

        UPDATE Diocese.DioceseSetting
        SET LogoFileName = CASE WHEN @ActionId = 6 THEN @StoredFileName ELSE LogoFileName END,
            SignatureFileName = CASE WHEN @ActionId = 7 THEN @StoredFileName ELSE SignatureFileName END,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE DioceseId = @DioceseId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Diocese.DioceseSetting (DioceseId, LogoFileName, SignatureFileName, CreatedBy)
            VALUES (@DioceseId,
                    CASE WHEN @ActionId = 6 THEN @StoredFileName END,
                    CASE WHEN @ActionId = 7 THEN @StoredFileName END,
                    @UpdatedBy);
        END

        COMMIT TRANSACTION;
        SELECT 1 AS Result, @Previous AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        SELECT s.LogoFileName, s.SignatureFileName
        FROM Diocese.DioceseSetting AS s
        WHERE s.DioceseId = @DioceseId;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
