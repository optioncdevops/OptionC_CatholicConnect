-- The General Settings page of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 1.2, phase 1): the code prefixes of the parish, the
-- public registration switch and the banner images, managed by Parish.usp_ParishSetting_Manage. Replaces the legacy [Parish].[GetParishSettingDetails]
-- and [SaveParishSettingDetails] (anonymous controller, @ParishId VARCHAR(max), formats as VARCHAR(max), banners deleted and re-inserted from three
-- position-matched strings, the per-user dashboard switches that controlled nothing, files in the public wwwroot).
-- Tables:
--   Parish.ParishSetting  one row per parish (ParishId is the key): IsAutomaticCode (the legacy IsManual, which was true for "Automated Format":
--                         named for what it means), the three profile prefixes (nvarchar(15)) and the six sacramental register prefixes (nvarchar(5)).
--                         A parish without a row has automatic codes and no prefix. The registration switch stays in dbo.Parish.IsMemberRegistrationEnabled
--                         (script 033, shared with the Acutis portal).
--   Parish.BannerImage    the banner images of the parish (OriginalFileName as uploaded, StoredFileName chosen by the server under
--                         ApplicationFilePath:Doc_BasePath/Parishes/Banners, SortOrder); at most 10 per parish (@MaxBanners).
-- Parish.usp_ParishSetting_Manage: @ActionId, in ascending order with no gaps:
--   1 = get (DefaultNumber.One)        two result sets: the settings of the parish (defaults when there is no row) then its banners by SortOrder
--   2 = save settings (Two)            one row: Result 1 done, 0 the parish does not exist; upsert of the row and the registration switch in one transaction
--   3 = add banner (Three)             one row: Result = the new banner id, 0 parish not found, -3 the parish already has @MaxBanners banners
--   4 = delete banner (Four)           one row: Result 1 done / 0 not found in the parish, StoredFileName (the file the service removes)
--   5 = banner file (Five)             the StoredFileName and OriginalFileName of one banner of the parish, for the image answer
-- The parish is always @ParishId (the signed-in user's, from the token). The registration link itself is composed by the public registration of phase 6.
-- Depends on: 013_dbo_Parish.sql, 033_dbo_Parish_AcutisAdmin.sql (IsMemberRegistrationEnabled). Safe to run more than once. Run with sqlcmd -I.
-- Indexes: PK_ParishSetting (ParishId), IX_BannerImage_ParishId (ParishId, SortOrder) INCLUDE the names (the list and the count), UX_BannerImage_StoredFileName.
-- Plan check: see .claude/phases/Parish/phase-1-administration/TEST.md.

IF OBJECT_ID(N'Parish.ParishSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ParishSetting
    (
        ParishId               int          NOT NULL,
        IsAutomaticCode        bit          NOT NULL CONSTRAINT DF_ParishSetting_IsAutomaticCode DEFAULT (1),
        FamilyCodePrefix       nvarchar(15) NULL,
        MemberCodePrefix       nvarchar(15) NULL,
        StaffCodePrefix        nvarchar(15) NULL,
        BaptismCodePrefix      nvarchar(5)  NULL,
        EucharistCodePrefix    nvarchar(5)  NULL,
        ConfirmationCodePrefix nvarchar(5)  NULL,
        MatrimonyCodePrefix    nvarchar(5)  NULL,
        AnointingCodePrefix    nvarchar(5)  NULL,
        BereavementCodePrefix  nvarchar(5)  NULL,
        CreatedBy              int          NULL,
        CreatedAt              datetime2(3) NOT NULL CONSTRAINT DF_ParishSetting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy              int          NULL,
        UpdatedAt              datetime2(3) NULL,
        CONSTRAINT PK_ParishSetting PRIMARY KEY CLUSTERED (ParishId),
        CONSTRAINT FK_ParishSetting_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.BannerImage', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.BannerImage
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        ParishId         int           NOT NULL,
        OriginalFileName nvarchar(255) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        SortOrder        int           NOT NULL,
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_BannerImage_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_BannerImage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BannerImage_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE INDEX IX_BannerImage_ParishId ON Parish.BannerImage (ParishId, SortOrder) INCLUDE (OriginalFileName, StoredFileName);
    CREATE UNIQUE INDEX UX_BannerImage_StoredFileName ON Parish.BannerImage (StoredFileName);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishSetting_Manage
    @ActionId                    int,
    @ParishId                    int,
    @IsAutomaticCode             bit          = NULL,
    @FamilyCodePrefix            nvarchar(15) = NULL,
    @MemberCodePrefix            nvarchar(15) = NULL,
    @StaffCodePrefix             nvarchar(15) = NULL,
    @BaptismCodePrefix           nvarchar(5)  = NULL,
    @EucharistCodePrefix         nvarchar(5)  = NULL,
    @ConfirmationCodePrefix      nvarchar(5)  = NULL,
    @MatrimonyCodePrefix         nvarchar(5)  = NULL,
    @AnointingCodePrefix         nvarchar(5)  = NULL,
    @BereavementCodePrefix       nvarchar(5)  = NULL,
    @IsMemberRegistrationEnabled bit          = NULL,
    @BannerId                    int          = NULL,
    @OriginalFileName            nvarchar(255) = NULL,
    @StoredFileName              nvarchar(100) = NULL,
    @CreatedBy                   int          = NULL,
    @UpdatedBy                   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxBanners int = 10;

    IF @ActionId = 1
    BEGIN
        -- The settings of the parish (a parish without a row has automatic codes and no prefix), then its banners.
        SELECT p.Id AS ParishId,
               p.Code AS ParishCode,
               p.Name AS ParishName,
               ISNULL(s.IsAutomaticCode, CAST(1 AS bit)) AS IsAutomaticCode,
               s.FamilyCodePrefix,
               s.MemberCodePrefix,
               s.StaffCodePrefix,
               s.BaptismCodePrefix,
               s.EucharistCodePrefix,
               s.ConfirmationCodePrefix,
               s.MatrimonyCodePrefix,
               s.AnointingCodePrefix,
               s.BereavementCodePrefix,
               p.IsMemberRegistrationEnabled
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS s ON s.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.IsDeleted = 0;

        SELECT b.Id, b.OriginalFileName, b.SortOrder
        FROM Parish.BannerImage AS b
        WHERE b.ParishId = @ParishId
        ORDER BY b.SortOrder, b.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        -- The prefixes are kept only for automatic codes (a manual parish has none to apply).
        UPDATE Parish.ParishSetting
        SET IsAutomaticCode = @IsAutomaticCode,
            FamilyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @FamilyCodePrefix END,
            MemberCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @MemberCodePrefix END,
            StaffCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @StaffCodePrefix END,
            BaptismCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @BaptismCodePrefix END,
            EucharistCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @EucharistCodePrefix END,
            ConfirmationCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @ConfirmationCodePrefix END,
            MatrimonyCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @MatrimonyCodePrefix END,
            AnointingCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @AnointingCodePrefix END,
            BereavementCodePrefix = CASE WHEN @IsAutomaticCode = 1 THEN @BereavementCodePrefix END,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO Parish.ParishSetting (ParishId, IsAutomaticCode, FamilyCodePrefix, MemberCodePrefix, StaffCodePrefix, BaptismCodePrefix, EucharistCodePrefix,
                                              ConfirmationCodePrefix, MatrimonyCodePrefix, AnointingCodePrefix, BereavementCodePrefix, CreatedBy)
            SELECT @ParishId, @IsAutomaticCode,
                   CASE WHEN @IsAutomaticCode = 1 THEN @FamilyCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @MemberCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @StaffCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @BaptismCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @EucharistCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @ConfirmationCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @MatrimonyCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @AnointingCodePrefix END,
                   CASE WHEN @IsAutomaticCode = 1 THEN @BereavementCodePrefix END,
                   @UpdatedBy;
        END

        UPDATE dbo.Parish
        SET IsMemberRegistrationEnabled = @IsMemberRegistrationEnabled,
            UpdatedBy = @UpdatedBy,
            UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @ParishId;

        COMMIT TRANSACTION;
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        IF (SELECT COUNT(*) FROM Parish.BannerImage WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId) >= @MaxBanners
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -3 AS Result;
            RETURN;
        END

        INSERT INTO Parish.BannerImage (ParishId, OriginalFileName, StoredFileName, SortOrder, CreatedBy)
        SELECT @ParishId, @OriginalFileName, @StoredFileName, ISNULL(MAX(SortOrder), 0) + 1, @CreatedBy
        FROM Parish.BannerImage
        WHERE ParishId = @ParishId;

        COMMIT TRANSACTION;
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @Removed TABLE (StoredFileName nvarchar(100) NOT NULL);

        DELETE FROM Parish.BannerImage
        OUTPUT DELETED.StoredFileName INTO @Removed (StoredFileName)
        WHERE Id = @BannerId AND ParishId = @ParishId;

        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result,
               (SELECT TOP (1) StoredFileName FROM @Removed) AS StoredFileName;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT b.StoredFileName, b.OriginalFileName
        FROM Parish.BannerImage AS b
        WHERE b.Id = @BannerId AND b.ParishId = @ParishId;
        RETURN;
    END
END
GO
