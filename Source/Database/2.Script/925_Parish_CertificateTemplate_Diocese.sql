-- Diocese certificate templates (owner request and decisions 2026-12-14): a diocese designs certificate templates on its own Report Settings page (Diocese portal,
-- new menu row 76) and can set a template for all its parishes; each parish then prints with it ("Set By Diocese") until it picks another one. A parish sees
-- the templates of its diocese read-only (it can use or copy them). A copy now also hands over the banner image (the service copies the file).
--
-- Tables:
--   Parish.CertificateTemplate          + DioceseId int NULL (FK dbo.Diocese; a diocese template). A row is built-in (ParishId and DioceseId NULL), of one parish
--                                       or of one diocese, never both (CK_CertificateTemplate_Owner). IX_CertificateTemplate_DioceseId (DioceseId, SacramentType)
--                                       WHERE DioceseId IS NOT NULL; UX_CertificateTemplate_Diocese_Name (DioceseId, SacramentType, Name) WHERE active.
--   Parish.DioceseCertificateTemplate   NEW: the template a diocese set for all its parishes, one per sacrament. PK (DioceseId, SacramentType), TemplateId -> a
--                                       built-in or a template of the diocese, audit columns; IX_DioceseCertificateTemplate_TemplateId. A parish without its own
--                                       choice prints with it; setting it removes the parishes' own choice of that sacrament.
--
-- Parish.usp_CertificateTemplate_Manage v4 (from 673). "Visible to the parish" is now: built-in, the parish's own, or one of the parish's diocese
-- (dbo.Parish.DioceseId). The built-in test is ParishId IS NULL AND DioceseId IS NULL everywhere (ParishId IS NULL alone would now take other dioceses' rows).
--    1 list (DefaultNumber.One)        + IsDiocese, IsSetByDiocese (no own choice and this is the diocese's template for all parishes), BaseCode (the built-in a copy
--                                        started from: its tile shows that picture when it has no banner). IsSelected = own choice, else the diocese's, else the default.
--    2 save choice (Two)               accepts a diocese template too; choosing the template the diocese set removes the own choice (the parish follows the diocese
--                                        again and keeps the "Set By Diocese" badge).
--    3 retired (Three)                 kept, no caller (642); the same fallback as 1.
--    4 create (Four)                   the source may be a diocese template; + SourceBannerFileName (the service copies that file for the new template).
--    5 layout (Five, Report API)       a template of the parish or of its diocese (a parish prints with a diocese template; 6 still saves only its own).
--    6 to 8, 10, 11                    unchanged: only the parish's own templates.
--    9 banner file (Nine)              a template of the parish or of its diocese (the parish shows the diocese tiles' banners).
--
-- Diocese.usp_CertificateTemplate_Manage (NEW; Diocese API and Report API). @DioceseId is always the signed-in user's diocese; "visible to the diocese" is built-in
-- or its own. ActionIds in ascending order with no gaps:
--    1 list (DefaultNumber.One)        every visible active template: Id, SacramentType, Code, Name, Description, IsDefault, IsCustom (the diocese's own),
--                                        IsSetForAllParishes, HasBanner, BaseCode, ModifiedAt.
--    2 create (Two)                    blank or an independent copy of a visible template: Result 1 with Id, Code, SourceBannerFileName; 0 no such diocese; -1 the
--                                        source is not a visible active template of the sacrament; -2 the name is used by an active diocese template of the sacrament.
--    3 layout (Three, Report API)      Id, Code, BaseCode, Layout of an active template of the diocese by @SacramentType and @Code (no row: none).
--    4 save layout (Four, Report API)  @Layout of that template; Result = rows changed (0 or 1).
--    5 update details (Five)           @Name, @Description: Result 1, 0 no such active diocese template, -2 name used.
--    6 delete (Six)                    soft delete; removes the diocese's set-for-all row and every parish's choice of it and clears the banner, in one transaction:
--                                        Result 1 with PreviousBannerFileName, 0 no such active diocese template.
--    7 banner file (Seven)             the BannerFileName of an active template of the diocese (no row or NULL: none).
--    8 set banner (Eight)              Result 1 / 0, PreviousBannerFileName.
--    9 remove banner (Nine)            Result 1 / 0 (no such template or no banner), PreviousBannerFileName.
--   10 set for all parishes (Ten)      @TemplateId (built-in or own, active): its sacrament's row in Parish.DioceseCertificateTemplate is set and every parish of the
--                                        diocese loses its own choice of that sacrament, in one transaction: Result 1, 0 no such diocese, -1 not a visible template.
--   11 clear for all parishes (Eleven) removes the diocese's row for @TemplateId's sacrament when it names @TemplateId: Result 1, 0 it was not set.
--   Any other ActionId: THROW 50001.
--
-- Menu: Diocese.ModuleFeature 76 "Report Settings" /report-settings (Kind 1, Administration section, the SortOrder of 35 General Settings, so it follows it;
-- icon FileText as Parish 127). Read/Write for role 1 Admin in every live diocese and in ParishAcutis.DioceseDefaultRight (scripts 626, 832); other roles on User Rights.
-- Id 76: 75 is the highest Diocese feature on every branch (checked 2026-12-14).
--
-- Depends on: 612, 627, 642, 673 (Parish.CertificateTemplate), 008 and 029 (menu and default rights). Safe to run more than once.
-- Status: written 2026-12-14, NOT applied to any database.
-- Run with sqlcmd -C -I -b (filtered indexes). Check: Source/Tests/Database/Parish/report-settings/db-test-925-diocese-certificate-templates.sql.
-- Plan check: the catalogue is the 12 built-in rows plus a handful per parish or diocese and sacrament: every list is a seek on IX_CertificateTemplate_ParishId or
-- IX_CertificateTemplate_DioceseId plus the built-in rows; "set for all" deletes through PK_ParishCertificateTemplate per parish of the diocese, the parishes
-- found by IX_Parish_List (DioceseId, Name): at most a few hundred rows per diocese.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Parish.CertificateTemplate', N'BannerFileName') IS NULL
    THROW 50001, N'Parish.CertificateTemplate.BannerFileName is missing: run 673 first.', 1;
GO

IF COL_LENGTH(N'Parish.CertificateTemplate', N'DioceseId') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD DioceseId int NULL;
GO

IF OBJECT_ID(N'Parish.FK_CertificateTemplate_Diocese', N'F') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD CONSTRAINT FK_CertificateTemplate_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id);
GO

IF OBJECT_ID(N'Parish.CK_CertificateTemplate_Owner', N'C') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD CONSTRAINT CK_CertificateTemplate_Owner CHECK (ParishId IS NULL OR DioceseId IS NULL);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CertificateTemplate_DioceseId' AND object_id = OBJECT_ID(N'Parish.CertificateTemplate'))
    CREATE INDEX IX_CertificateTemplate_DioceseId ON Parish.CertificateTemplate (DioceseId, SacramentType) WHERE DioceseId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CertificateTemplate_Diocese_Name' AND object_id = OBJECT_ID(N'Parish.CertificateTemplate'))
    CREATE UNIQUE INDEX UX_CertificateTemplate_Diocese_Name ON Parish.CertificateTemplate (DioceseId, SacramentType, Name) WHERE DioceseId IS NOT NULL AND IsActive = 1;
GO

IF OBJECT_ID(N'Parish.DioceseCertificateTemplate', N'U') IS NULL
    CREATE TABLE Parish.DioceseCertificateTemplate
    (
        DioceseId      int           NOT NULL,
        SacramentType  tinyint       NOT NULL,
        TemplateId     int           NOT NULL,
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_DioceseCertificateTemplate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_DioceseCertificateTemplate PRIMARY KEY CLUSTERED (DioceseId, SacramentType),
        CONSTRAINT FK_DioceseCertificateTemplate_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_DioceseCertificateTemplate_Template FOREIGN KEY (TemplateId) REFERENCES Parish.CertificateTemplate (Id)
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DioceseCertificateTemplate_TemplateId' AND object_id = OBJECT_ID(N'Parish.DioceseCertificateTemplate'))
    CREATE INDEX IX_DioceseCertificateTemplate_TemplateId ON Parish.DioceseCertificateTemplate (TemplateId);
GO

CREATE OR ALTER PROCEDURE Parish.usp_CertificateTemplate_Manage
    @ActionId          int,
    @ParishId          int,
    @SacramentType     tinyint        = NULL,
    @TemplateId        int            = NULL,
    @SourceTemplateId  int            = NULL,
    @Name              nvarchar(100)  = NULL,
    @Description       nvarchar(300)  = NULL,
    @Code              varchar(30)    = NULL,
    @Layout            varbinary(max) = NULL,
    @BannerFileName    nvarchar(255)  = NULL,
    @UpdatedBy         int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    -- The diocese of the parish: its templates are visible to the parish (read only).
    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @ActionId = 1
    BEGIN
        SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault,
               CAST(CASE WHEN t.Id = COALESCE(pt.Id, dt.Id, d.Id) THEN 1 ELSE 0 END AS bit) AS IsSelected,
               CAST(CASE WHEN t.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS IsCustom,
               CAST(CASE WHEN t.DioceseId IS NULL THEN 0 ELSE 1 END AS bit) AS IsDiocese,
               CAST(CASE WHEN pt.Id IS NULL AND t.Id = dt.Id THEN 1 ELSE 0 END AS bit) AS IsSetByDiocese,
               CAST(CASE WHEN t.BannerFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner,
               t.BaseCode,
               COALESCE(t.UpdatedAt, t.CreatedAt) AS ModifiedAt
        FROM Parish.CertificateTemplate AS t
             LEFT JOIN Parish.ParishCertificateTemplate AS p
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1
                             AND ((pt.ParishId IS NULL AND pt.DioceseId IS NULL) OR pt.ParishId = @ParishId OR pt.DioceseId = @DioceseId)
                  ON p.ParishId = @ParishId AND p.SacramentType = t.SacramentType
             LEFT JOIN Parish.DioceseCertificateTemplate AS dc
                  INNER JOIN Parish.CertificateTemplate AS dt ON dt.Id = dc.TemplateId AND dt.IsActive = 1
                             AND ((dt.ParishId IS NULL AND dt.DioceseId IS NULL) OR dt.DioceseId = dc.DioceseId)
                  ON dc.DioceseId = @DioceseId AND dc.SacramentType = t.SacramentType
             LEFT JOIN Parish.CertificateTemplate AS d ON d.SacramentType = t.SacramentType AND d.IsDefault = 1 AND d.IsActive = 1
        WHERE t.IsActive = 1 AND ((t.ParishId IS NULL AND t.DioceseId IS NULL) OR t.ParishId = @ParishId OR t.DioceseId = @DioceseId)
        ORDER BY t.SacramentType, t.SortOrder, t.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND SacramentType = @SacramentType AND IsActive = 1
                         AND ((ParishId IS NULL AND DioceseId IS NULL) OR ParishId = @ParishId OR DioceseId = @DioceseId))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Parish.DioceseCertificateTemplate WHERE DioceseId = @DioceseId AND SacramentType = @SacramentType AND TemplateId = @TemplateId)
                -- the template the diocese set for all its parishes: the parish follows the diocese again
                DELETE FROM Parish.ParishCertificateTemplate WHERE ParishId = @ParishId AND SacramentType = @SacramentType;
            ELSE
            BEGIN
                UPDATE Parish.ParishCertificateTemplate WITH (UPDLOCK, SERIALIZABLE)
                SET TemplateId = @TemplateId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE ParishId = @ParishId AND SacramentType = @SacramentType;

                IF @@ROWCOUNT = 0
                    INSERT INTO Parish.ParishCertificateTemplate (ParishId, SacramentType, TemplateId, CreatedBy)
                    VALUES (@ParishId, @SacramentType, @TemplateId, @UpdatedBy);
            END

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT d.SacramentType, COALESCE(pt.Code, dt.Code, d.Code) AS Code
        FROM Parish.CertificateTemplate AS d
             LEFT JOIN Parish.ParishCertificateTemplate AS p
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1
                             AND ((pt.ParishId IS NULL AND pt.DioceseId IS NULL) OR pt.ParishId = @ParishId OR pt.DioceseId = @DioceseId)
                  ON p.ParishId = @ParishId AND p.SacramentType = d.SacramentType
             LEFT JOIN Parish.DioceseCertificateTemplate AS dc
                  INNER JOIN Parish.CertificateTemplate AS dt ON dt.Id = dc.TemplateId AND dt.IsActive = 1
                  ON dc.DioceseId = @DioceseId AND dc.SacramentType = d.SacramentType
        WHERE d.IsDefault = 1 AND d.IsActive = 1
        ORDER BY d.SacramentType;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code, CAST(NULL AS nvarchar(255)) AS SourceBannerFileName;
            RETURN;
        END

        DECLARE @SourceBuiltIn bit, @SourceCode varchar(30), @SourceBaseCode varchar(30), @SourceLayout varbinary(max), @SourceBanner nvarchar(255), @SourceFound bit = 0;
        IF @SourceTemplateId IS NOT NULL
        BEGIN
            SELECT @SourceBuiltIn = CASE WHEN ParishId IS NULL AND DioceseId IS NULL THEN 1 ELSE 0 END, @SourceCode = Code, @SourceBaseCode = BaseCode,
                   @SourceLayout = Layout, @SourceBanner = BannerFileName, @SourceFound = 1
            FROM Parish.CertificateTemplate
            WHERE Id = @SourceTemplateId AND SacramentType = @SacramentType AND IsActive = 1
              AND ((ParishId IS NULL AND DioceseId IS NULL) OR ParishId = @ParishId OR DioceseId = @DioceseId);

            IF @SourceFound = 0
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code, CAST(NULL AS nvarchar(255)) AS SourceBannerFileName;
                RETURN;
            END
        END

        IF EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE ParishId = @ParishId AND SacramentType = @SacramentType AND Name = @Name AND IsActive = 1)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code, CAST(NULL AS nvarchar(255)) AS SourceBannerFileName;
            RETURN;
        END

        DECLARE @NewId int = NEXT VALUE FOR Parish.seq_CertificateTemplateId;
        DECLARE @NewCode varchar(30) = CONCAT('Custom', @NewId);

        -- A built-in source starts from its compiled layout (BaseCode); a parish or diocese source hands over its saved layout and its own starting point. The
        -- banner FILE is copied by the service (two templates never share one file), so only the source's file name is returned.
        INSERT INTO Parish.CertificateTemplate (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder, IsActive, ParishId, BaseCode, Layout, CreatedBy, CreatedAt)
        VALUES (@NewId, @SacramentType, @NewCode, @Name, @Description, 0, 100, 1, @ParishId,
                CASE WHEN @SourceFound = 0 THEN NULL WHEN @SourceBuiltIn = 1 THEN @SourceCode ELSE @SourceBaseCode END,
                CASE WHEN @SourceFound = 1 AND @SourceBuiltIn = 0 THEN @SourceLayout END,
                @UpdatedBy, SYSUTCDATETIME());

        SELECT 1 AS Result, @NewId AS Id, @NewCode AS Code, @SourceBanner AS SourceBannerFileName;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT Id, Code, BaseCode, Layout
        FROM Parish.CertificateTemplate
        WHERE SacramentType = @SacramentType AND Code = @Code AND IsActive = 1 AND (ParishId = @ParishId OR DioceseId = @DioceseId);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        UPDATE Parish.CertificateTemplate
        SET Layout = @Layout, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE SacramentType = @SacramentType AND Code = @Code AND ParishId = @ParishId AND IsActive = 1;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @DetailsSacrament tinyint;
        SELECT @DetailsSacrament = SacramentType FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND ParishId = @ParishId AND IsActive = 1;

        IF @DetailsSacrament IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE ParishId = @ParishId AND SacramentType = @DetailsSacrament AND Name = @Name AND IsActive = 1 AND Id <> @TemplateId)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        UPDATE Parish.CertificateTemplate
        SET Name = @Name, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @TemplateId AND ParishId = @ParishId AND IsActive = 1;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @DeletedBanner nvarchar(255), @DeleteFound bit = 0;
        SELECT @DeletedBanner = BannerFileName, @DeleteFound = 1 FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND ParishId = @ParishId AND IsActive = 1;

        IF @DeleteFound = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousBannerFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.ParishCertificateTemplate WHERE ParishId = @ParishId AND TemplateId = @TemplateId;

            UPDATE Parish.CertificateTemplate
            SET IsActive = 0, BannerFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @TemplateId AND ParishId = @ParishId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @DeletedBanner AS PreviousBannerFileName;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        SELECT BannerFileName
        FROM Parish.CertificateTemplate
        WHERE Id = @TemplateId AND IsActive = 1 AND (ParishId = @ParishId OR DioceseId = @DioceseId);
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @SetPrevious TABLE (BannerFileName nvarchar(255) NULL);

        UPDATE t
        SET BannerFileName = @BannerFileName, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerFileName INTO @SetPrevious (BannerFileName)
        FROM Parish.CertificateTemplate AS t
        WHERE t.Id = @TemplateId AND t.ParishId = @ParishId AND t.IsActive = 1;

        IF NOT EXISTS (SELECT 1 FROM @SetPrevious)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousBannerFileName;
            RETURN;
        END

        SELECT TOP (1) 1 AS Result, BannerFileName AS PreviousBannerFileName FROM @SetPrevious;
        RETURN;
    END

    IF @ActionId = 11
    BEGIN
        DECLARE @RemovePrevious TABLE (BannerFileName nvarchar(255) NULL);

        UPDATE t
        SET BannerFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerFileName INTO @RemovePrevious (BannerFileName)
        FROM Parish.CertificateTemplate AS t
        WHERE t.Id = @TemplateId AND t.ParishId = @ParishId AND t.IsActive = 1 AND t.BannerFileName IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM @RemovePrevious)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousBannerFileName;
            RETURN;
        END

        SELECT TOP (1) 1 AS Result, BannerFileName AS PreviousBannerFileName FROM @RemovePrevious;
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_CertificateTemplate_Manage
    @ActionId          int,
    @DioceseId         int,
    @SacramentType     tinyint        = NULL,
    @TemplateId        int            = NULL,
    @SourceTemplateId  int            = NULL,
    @Name              nvarchar(100)  = NULL,
    @Description       nvarchar(300)  = NULL,
    @Code              varchar(30)    = NULL,
    @Layout            varbinary(max) = NULL,
    @BannerFileName    nvarchar(255)  = NULL,
    @UpdatedBy         int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault,
               CAST(CASE WHEN t.DioceseId IS NULL THEN 0 ELSE 1 END AS bit) AS IsCustom,
               CAST(CASE WHEN dc.TemplateId IS NULL THEN 0 ELSE 1 END AS bit) AS IsSetForAllParishes,
               CAST(CASE WHEN t.BannerFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner,
               t.BaseCode,
               COALESCE(t.UpdatedAt, t.CreatedAt) AS ModifiedAt
        FROM Parish.CertificateTemplate AS t
             LEFT JOIN Parish.DioceseCertificateTemplate AS dc ON dc.DioceseId = @DioceseId AND dc.SacramentType = t.SacramentType AND dc.TemplateId = t.Id
        WHERE t.IsActive = 1 AND ((t.ParishId IS NULL AND t.DioceseId IS NULL) OR t.DioceseId = @DioceseId)
        ORDER BY t.SacramentType, t.SortOrder, t.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code, CAST(NULL AS nvarchar(255)) AS SourceBannerFileName;
            RETURN;
        END

        DECLARE @SourceBuiltIn bit, @SourceCode varchar(30), @SourceBaseCode varchar(30), @SourceLayout varbinary(max), @SourceBanner nvarchar(255), @SourceFound bit = 0;
        IF @SourceTemplateId IS NOT NULL
        BEGIN
            SELECT @SourceBuiltIn = CASE WHEN DioceseId IS NULL THEN 1 ELSE 0 END, @SourceCode = Code, @SourceBaseCode = BaseCode,
                   @SourceLayout = Layout, @SourceBanner = BannerFileName, @SourceFound = 1
            FROM Parish.CertificateTemplate
            WHERE Id = @SourceTemplateId AND SacramentType = @SacramentType AND IsActive = 1
              AND ((ParishId IS NULL AND DioceseId IS NULL) OR DioceseId = @DioceseId);

            IF @SourceFound = 0
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code, CAST(NULL AS nvarchar(255)) AS SourceBannerFileName;
                RETURN;
            END
        END

        IF EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE DioceseId = @DioceseId AND SacramentType = @SacramentType AND Name = @Name AND IsActive = 1)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code, CAST(NULL AS nvarchar(255)) AS SourceBannerFileName;
            RETURN;
        END

        DECLARE @NewId int = NEXT VALUE FOR Parish.seq_CertificateTemplateId;
        DECLARE @NewCode varchar(30) = CONCAT('Custom', @NewId);

        -- SortOrder 50: a diocese template sorts after the built-in rows and before a parish's own (100) on the parish page.
        INSERT INTO Parish.CertificateTemplate (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder, IsActive, DioceseId, BaseCode, Layout, CreatedBy, CreatedAt)
        VALUES (@NewId, @SacramentType, @NewCode, @Name, @Description, 0, 50, 1, @DioceseId,
                CASE WHEN @SourceFound = 0 THEN NULL WHEN @SourceBuiltIn = 1 THEN @SourceCode ELSE @SourceBaseCode END,
                CASE WHEN @SourceFound = 1 AND @SourceBuiltIn = 0 THEN @SourceLayout END,
                @UpdatedBy, SYSUTCDATETIME());

        SELECT 1 AS Result, @NewId AS Id, @NewCode AS Code, @SourceBanner AS SourceBannerFileName;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT Id, Code, BaseCode, Layout
        FROM Parish.CertificateTemplate
        WHERE SacramentType = @SacramentType AND Code = @Code AND DioceseId = @DioceseId AND IsActive = 1;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        UPDATE Parish.CertificateTemplate
        SET Layout = @Layout, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE SacramentType = @SacramentType AND Code = @Code AND DioceseId = @DioceseId AND IsActive = 1;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @DetailsSacrament tinyint;
        SELECT @DetailsSacrament = SacramentType FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND DioceseId = @DioceseId AND IsActive = 1;

        IF @DetailsSacrament IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE DioceseId = @DioceseId AND SacramentType = @DetailsSacrament AND Name = @Name AND IsActive = 1 AND Id <> @TemplateId)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        UPDATE Parish.CertificateTemplate
        SET Name = @Name, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @TemplateId AND DioceseId = @DioceseId AND IsActive = 1;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        DECLARE @DeletedBanner nvarchar(255), @DeleteFound bit = 0;
        SELECT @DeletedBanner = BannerFileName, @DeleteFound = 1 FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND DioceseId = @DioceseId AND IsActive = 1;

        IF @DeleteFound = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousBannerFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.DioceseCertificateTemplate WHERE DioceseId = @DioceseId AND TemplateId = @TemplateId;
            DELETE FROM Parish.ParishCertificateTemplate WHERE TemplateId = @TemplateId;

            UPDATE Parish.CertificateTemplate
            SET IsActive = 0, BannerFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @TemplateId AND DioceseId = @DioceseId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @DeletedBanner AS PreviousBannerFileName;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT BannerFileName
        FROM Parish.CertificateTemplate
        WHERE Id = @TemplateId AND DioceseId = @DioceseId AND IsActive = 1;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @SetPrevious TABLE (BannerFileName nvarchar(255) NULL);

        UPDATE t
        SET BannerFileName = @BannerFileName, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerFileName INTO @SetPrevious (BannerFileName)
        FROM Parish.CertificateTemplate AS t
        WHERE t.Id = @TemplateId AND t.DioceseId = @DioceseId AND t.IsActive = 1;

        IF NOT EXISTS (SELECT 1 FROM @SetPrevious)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousBannerFileName;
            RETURN;
        END

        SELECT TOP (1) 1 AS Result, BannerFileName AS PreviousBannerFileName FROM @SetPrevious;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        DECLARE @RemovePrevious TABLE (BannerFileName nvarchar(255) NULL);

        UPDATE t
        SET BannerFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerFileName INTO @RemovePrevious (BannerFileName)
        FROM Parish.CertificateTemplate AS t
        WHERE t.Id = @TemplateId AND t.DioceseId = @DioceseId AND t.IsActive = 1 AND t.BannerFileName IS NOT NULL;

        IF NOT EXISTS (SELECT 1 FROM @RemovePrevious)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousBannerFileName;
            RETURN;
        END

        SELECT TOP (1) 1 AS Result, BannerFileName AS PreviousBannerFileName FROM @RemovePrevious;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DECLARE @SetSacrament tinyint;
        SELECT @SetSacrament = SacramentType
        FROM Parish.CertificateTemplate
        WHERE Id = @TemplateId AND IsActive = 1 AND ((ParishId IS NULL AND DioceseId IS NULL) OR DioceseId = @DioceseId);

        IF @SetSacrament IS NULL
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.DioceseCertificateTemplate WITH (UPDLOCK, SERIALIZABLE)
            SET TemplateId = @TemplateId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND SacramentType = @SetSacrament;

            IF @@ROWCOUNT = 0
                INSERT INTO Parish.DioceseCertificateTemplate (DioceseId, SacramentType, TemplateId, CreatedBy)
                VALUES (@DioceseId, @SetSacrament, @TemplateId, @UpdatedBy);

            -- every parish of the diocese (mission parishes included) prints with it: their own choice of this sacrament goes
            DELETE pc
            FROM Parish.ParishCertificateTemplate AS pc
                 INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId
            WHERE p.DioceseId = @DioceseId AND pc.SacramentType = @SetSacrament;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 11
    BEGIN
        DELETE dc
        FROM Parish.DioceseCertificateTemplate AS dc
        WHERE dc.DioceseId = @DioceseId AND dc.TemplateId = @TemplateId;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END
END
GO

-- ===== the Diocese menu row 76 and its default rights (scripts 626, 832) =====
DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Diocese.ModuleFeature WHERE Id = 35), 40);

BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (76, N'Report Settings', 1, N'/report-settings', N'FileText')) AS source (Id, Title, Kind, RoutePath, Icon)
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> source.RoutePath
                  OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> @SortOrder OR target.IsActive = 0) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = @SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, @SortOrder);

INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.Id, 1, 76, 1
FROM dbo.Diocese AS d
WHERE d.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = 76);

INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT 1, 76, 1
WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId = 76);

COMMIT TRANSACTION;
GO
