-- Report Settings: a banner image for a parish certificate template (owner request 2026-12-03), the picture its tile shows on the Report Settings page
-- in place of the placeholder (the built-in templates keep the pictures that ship with the app). Only a parish template has one; a built-in row keeps NULL.
-- Column added to Parish.CertificateTemplate:
--   BannerFileName   the server-chosen file name of the banner (a GUID and .png / .jpg), under ApplicationFilePath:Doc_BasePath of the Parish service,
--                    folder CertificateTemplates/Banners (ParishFilePaths.CertificateBannerFolder); NULL when the template has no banner.
-- Parish.usp_CertificateTemplate_Manage is re-created from 642_Parish_CertificateTemplate_Designer.sql with these changes (ActionIds 2 to 7 unchanged;
-- the Report API still calls 5 and 6 as before):
--   1 = list (DefaultNumber.One)          adds HasBanner (bit) to each row
--   8 = delete (Eight)                    also clears BannerFileName and returns it as PreviousBannerFileName, so the service removes the file
--   9 = banner file (Nine)                the BannerFileName of an active template of @ParishId (no row, or NULL: none), for the image answer
--  10 = set banner (Ten)                  Result 1 done / 0 no such active parish template, PreviousBannerFileName (the file the service removes)
--  11 = remove banner (Eleven)            Result 1 done / 0 no such active parish template or no banner, PreviousBannerFileName
-- Full list, in ascending order with no gaps: 1 list, 2 save choice, 3 selected codes (retired, kept), 4 create, 5 layout, 6 save layout,
-- 7 update details, 8 delete, 9 banner file, 10 set banner, 11 remove banner.
-- The parish is always @ParishId and the user @UpdatedBy (the signed-in user's, from the token): a banner change stamps UpdatedBy and UpdatedAt.
-- A copy (ActionId 4) does not copy the banner: two templates never share one file, so removing one banner never removes another's.
-- Depends on: 642_Parish_CertificateTemplate_Designer.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: no new index; ActionId 9, 10 and 11 are seeks on PK_CertificateTemplate (Id) with the parish checked on the row.
-- Plan check: the catalogue is the 12 built-in rows plus each parish's own templates (a handful per sacrament); BannerFileName is a short column read by
-- ActionId 1 only as a NULL test, so the list stays a seek on IX_CertificateTemplate_ParishId plus the built-in rows.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Parish.CertificateTemplate', N'U') IS NULL
    THROW 50001, N'Parish.CertificateTemplate is missing: run 612, 627 and 642 first.', 1;
GO

IF COL_LENGTH(N'Parish.CertificateTemplate', N'BannerFileName') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD BannerFileName nvarchar(255) NULL;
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

    IF @ActionId = 1
    BEGIN
        SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault,
               CAST(CASE WHEN t.Id = COALESCE(pt.Id, d.Id) THEN 1 ELSE 0 END AS bit) AS IsSelected,
               CAST(CASE WHEN t.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS IsCustom,
               CAST(CASE WHEN t.BannerFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner,
               COALESCE(t.UpdatedAt, t.CreatedAt) AS ModifiedAt
        FROM Parish.CertificateTemplate AS t
             LEFT JOIN Parish.ParishCertificateTemplate AS p
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1 AND (pt.ParishId IS NULL OR pt.ParishId = @ParishId)
                  ON p.ParishId = @ParishId AND p.SacramentType = t.SacramentType
             LEFT JOIN Parish.CertificateTemplate AS d ON d.SacramentType = t.SacramentType AND d.IsDefault = 1 AND d.IsActive = 1
        WHERE t.IsActive = 1 AND (t.ParishId IS NULL OR t.ParishId = @ParishId)
        ORDER BY t.SacramentType, t.SortOrder, t.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND SacramentType = @SacramentType AND IsActive = 1 AND (ParishId IS NULL OR ParishId = @ParishId))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.ParishCertificateTemplate WITH (UPDLOCK, SERIALIZABLE)
            SET TemplateId = @TemplateId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE ParishId = @ParishId AND SacramentType = @SacramentType;

            IF @@ROWCOUNT = 0
                INSERT INTO Parish.ParishCertificateTemplate (ParishId, SacramentType, TemplateId, CreatedBy)
                VALUES (@ParishId, @SacramentType, @TemplateId, @UpdatedBy);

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
        SELECT d.SacramentType, COALESCE(pt.Code, d.Code) AS Code
        FROM Parish.CertificateTemplate AS d
             LEFT JOIN Parish.ParishCertificateTemplate AS p
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1 AND (pt.ParishId IS NULL OR pt.ParishId = @ParishId)
                  ON p.ParishId = @ParishId AND p.SacramentType = d.SacramentType
        WHERE d.IsDefault = 1 AND d.IsActive = 1
        ORDER BY d.SacramentType;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code;
            RETURN;
        END

        DECLARE @SourceParishId int, @SourceCode varchar(30), @SourceBaseCode varchar(30), @SourceLayout varbinary(max), @SourceFound bit = 0;
        IF @SourceTemplateId IS NOT NULL
        BEGIN
            SELECT @SourceParishId = ParishId, @SourceCode = Code, @SourceBaseCode = BaseCode, @SourceLayout = Layout, @SourceFound = 1
            FROM Parish.CertificateTemplate
            WHERE Id = @SourceTemplateId AND SacramentType = @SacramentType AND IsActive = 1 AND (ParishId IS NULL OR ParishId = @ParishId);

            IF @SourceFound = 0
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code;
                RETURN;
            END
        END

        IF EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE ParishId = @ParishId AND SacramentType = @SacramentType AND Name = @Name AND IsActive = 1)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS int) AS Id, CAST(NULL AS varchar(30)) AS Code;
            RETURN;
        END

        DECLARE @NewId int = NEXT VALUE FOR Parish.seq_CertificateTemplateId;
        DECLARE @NewCode varchar(30) = CONCAT('Custom', @NewId);

        -- A built-in source starts from its compiled layout (BaseCode); a parish source hands over its saved layout and its own starting point. The banner is not copied.
        INSERT INTO Parish.CertificateTemplate (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder, IsActive, ParishId, BaseCode, Layout, CreatedBy, CreatedAt)
        VALUES (@NewId, @SacramentType, @NewCode, @Name, @Description, 0, 100, 1, @ParishId,
                CASE WHEN @SourceFound = 0 THEN NULL WHEN @SourceParishId IS NULL THEN @SourceCode ELSE @SourceBaseCode END,
                CASE WHEN @SourceFound = 1 AND @SourceParishId IS NOT NULL THEN @SourceLayout END,
                @UpdatedBy, SYSUTCDATETIME());

        SELECT 1 AS Result, @NewId AS Id, @NewCode AS Code;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT Id, Code, BaseCode, Layout
        FROM Parish.CertificateTemplate
        WHERE SacramentType = @SacramentType AND Code = @Code AND ParishId = @ParishId AND IsActive = 1;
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
        WHERE Id = @TemplateId AND ParishId = @ParishId AND IsActive = 1;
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
