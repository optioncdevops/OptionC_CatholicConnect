-- Report Settings of the Parish portal (Administration > Report Settings, Parish.ModuleFeature 127): the custom certificate templates of a parish.
-- A parish adds its own templates next to the catalog layouts of script 612: a name, a short description and a preview image (PNG or JPEG, required),
-- shown on the template tiles of the page. The image file lives under the Parish service file root (ApplicationFilePath:Doc_BasePath, folder
-- Parishes/CertificateTemplates); the row keeps only the stored and the original file name. The Report API still prints the layout of the code it
-- knows, so a custom code (Custom{Id}) prints the standard layout until the Report API chooses a layout by template (Report backend note, open item).
-- Columns added to Parish.CertificateTemplate (NULL on the catalog rows of script 612):
--   ParishId          the parish that owns a custom template; NULL = a catalog layout every parish sees
--   OriginalFileName  the name the preview image was uploaded under
--   StoredFileName    the server-chosen name of the preview image in the folder (a GUID plus the extension)
--   CreatedBy, CreatedAt  the audit of a custom template (the signed-in user, from the token)
-- Ids: the catalog keeps the ids below 1001 (a further catalog layout gets its fixed id in its own script); a custom template takes the next id above 1000.
-- Parish.usp_CertificateTemplate_Manage (replaces the version of script 612): @ActionId, in ascending order with no gaps:
--   1 = list (DefaultNumber.One)          the catalog and the parish's own active templates with IsSelected (its active choice, else the default), IsCustom and
--                                         HasImage, by SacramentType, catalog first, SortOrder, Id
--   2 = save (Two)                        one row: Result 1 done, 0 the parish does not exist, -1 @TemplateId is not an active template of @SacramentType the parish may use
--   3 = selected codes (Three)            one row per sacrament: SacramentType and the Code the parish prints with (its active choice, else the default)
--   4 = add custom (Four)                 one row: Result = the new id, 0 the parish does not exist, -2 the parish already has a template of that name for the sacrament
--   5 = image file (Five)                 the StoredFileName and OriginalFileName of a template the parish may use, or no row (a catalog layout has no image)
--   6 = delete custom (Six)               one row: Result 1 with the StoredFileName the service removes, 0 no such custom template in the parish; a parish that
--                                         printed with it falls back to the default
-- The parish is always @ParishId and the user @CreatedBy / @UpdatedBy (the signed-in user's, from the token).
-- Depends on: 612_Parish_CertificateTemplate.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: IX_CertificateTemplate_Parish (ParishId, SacramentType, filtered ParishId IS NOT NULL: the parish's own rows of the list, the add and the delete),
-- UX_CertificateTemplate_Parish_Name (ParishId, SacramentType, Name, filtered: one name per parish and sacrament).
-- Plan check: the catalog is a handful of rows and a parish has a few custom templates; ActionId 1 to 6 are seeks on PK_CertificateTemplate,
-- PK_ParishCertificateTemplate or IX_CertificateTemplate_Parish.

IF COL_LENGTH(N'Parish.CertificateTemplate', N'ParishId') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD ParishId int NULL CONSTRAINT FK_CertificateTemplate_Parish FOREIGN KEY REFERENCES dbo.Parish (Id);
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'OriginalFileName') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD OriginalFileName nvarchar(255) NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'StoredFileName') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD StoredFileName nvarchar(100) NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'CreatedBy') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD CreatedBy int NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'CreatedAt') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD CreatedAt datetime2(3) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.CertificateTemplate') AND name = N'IX_CertificateTemplate_Parish')
    CREATE NONCLUSTERED INDEX IX_CertificateTemplate_Parish ON Parish.CertificateTemplate (ParishId, SacramentType) INCLUDE (Name, IsActive) WHERE ParishId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.CertificateTemplate') AND name = N'UX_CertificateTemplate_Parish_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_CertificateTemplate_Parish_Name ON Parish.CertificateTemplate (ParishId, SacramentType, Name) WHERE ParishId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Parish.usp_CertificateTemplate_Manage
    @ActionId          int,
    @ParishId          int,
    @SacramentType     tinyint        = NULL,
    @TemplateId        int            = NULL,
    @Name              nvarchar(100)  = NULL,
    @Description       nvarchar(300)  = NULL,
    @OriginalFileName  nvarchar(255)  = NULL,
    @StoredFileName    nvarchar(100)  = NULL,
    @CreatedBy         int            = NULL,
    @UpdatedBy         int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2, 3, 4, 5, 6)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault,
               CAST(CASE WHEN t.Id = COALESCE(pt.Id, d.Id) THEN 1 ELSE 0 END AS bit) AS IsSelected,
               CAST(CASE WHEN t.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS IsCustom,
               CAST(CASE WHEN t.StoredFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Parish.CertificateTemplate AS t
             LEFT JOIN Parish.ParishCertificateTemplate AS p
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1
                  ON p.ParishId = @ParishId AND p.SacramentType = t.SacramentType
             LEFT JOIN Parish.CertificateTemplate AS d ON d.SacramentType = t.SacramentType AND d.IsDefault = 1 AND d.IsActive = 1
        WHERE t.IsActive = 1 AND (t.ParishId IS NULL OR t.ParishId = @ParishId)
        ORDER BY t.SacramentType, CASE WHEN t.ParishId IS NULL THEN 0 ELSE 1 END, t.SortOrder, t.Id;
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
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1 AND (pt.ParishId IS NULL OR pt.ParishId = p.ParishId)
                  ON p.ParishId = @ParishId AND p.SacramentType = d.SacramentType
        WHERE d.IsDefault = 1 AND d.IsActive = 1
        ORDER BY d.SacramentType;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DECLARE @NewId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Parish.CertificateTemplate WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND SacramentType = @SacramentType AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            SELECT @NewId = COALESCE(MAX(Id), 1000) + 1 FROM Parish.CertificateTemplate WITH (UPDLOCK, HOLDLOCK) WHERE Id > 1000;

            INSERT INTO Parish.CertificateTemplate (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder, IsActive, ParishId, OriginalFileName, StoredFileName, CreatedBy, CreatedAt)
            VALUES (@NewId, @SacramentType, CONCAT('Custom', @NewId), @Name, @Description, 0, @NewId, 1, @ParishId, @OriginalFileName, @StoredFileName, @CreatedBy, SYSUTCDATETIME());

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT StoredFileName, OriginalFileName
        FROM Parish.CertificateTemplate
        WHERE Id = @TemplateId AND IsActive = 1 AND StoredFileName IS NOT NULL AND (ParishId IS NULL OR ParishId = @ParishId);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        DECLARE @Stored nvarchar(100);

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Stored = StoredFileName
            FROM Parish.CertificateTemplate WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @TemplateId AND ParishId = @ParishId;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredFileName;
                RETURN;
            END

            DELETE FROM Parish.ParishCertificateTemplate WHERE ParishId = @ParishId AND TemplateId = @TemplateId;
            DELETE FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND ParishId = @ParishId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @Stored AS StoredFileName;
        RETURN;
    END
END
GO
