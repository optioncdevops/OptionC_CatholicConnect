-- Report Settings: certificate templates a parish designs itself in the DevExpress web report designer (owner request 2026-12-01), beside the
-- built-in Standard, Classic and Modern layouts of 612_Parish_CertificateTemplate.sql and 627_Parish_CertificateTemplate_ClassicModern.sql.
-- A parish creates a template blank or as a copy of a template it can see (a built-in one or one of its own), designs it in the Report API's designer
-- and may then choose it as the one it prints, or pick it when it prints one certificate.
-- Columns added to Parish.CertificateTemplate (the built-in rows keep NULL in each, so nothing changes for them):
--   ParishId     the parish that owns the template; NULL for a built-in template every parish sees.
--   BaseCode     for a copy of a built-in template that was not saved from the designer yet: the code of the built-in layout it starts from
--                (the Report API shows that compiled layout until the first save). NULL for a blank template and for a built-in row.
--   Layout       the saved DevExpress layout (REPX XML) of a parish template; NULL until the first save and always NULL for a built-in row.
--   CreatedBy, CreatedAt, UpdatedBy, UpdatedAt   the audit columns of a parish template (from the token's user, never the request).
-- A parish template takes its Id from Parish.seq_CertificateTemplateId (100001 up: the built-in Ids stay small and hand-numbered) and the Code
-- 'Custom' + Id (PrintCatalog.CustomTemplatePrefix of the Report API), unique like every code. IsDefault 0 and SortOrder 100 (after the built-in ones).
-- A copy is independent of its source: the Layout bytes are copied, and a built-in source is referenced by its code only (built-in layouts are not
-- editable). A deleted template is soft deleted (IsActive 0) and any parish choice of it is removed, so the parish prints its default again.
-- Parish.usp_CertificateTemplate_Manage: @ActionId, in ascending order with no gaps (1 to 3 unchanged in meaning, now limited to the built-in rows
-- and the rows of @ParishId):
--   1 = list (DefaultNumber.One)          every active template the parish sees, with IsSelected, IsCustom and ModifiedAt, by SacramentType, SortOrder, Id
--   2 = save choice (Two)                 Result 1 done, 0 the parish does not exist, -1 @TemplateId is not an active template of @SacramentType it sees
--   3 = selected codes (Three)            one row per sacrament: SacramentType and the Code the parish prints with (retired: no caller since this script,
--                                         the certificate pages read ActionId 1 through GetCertificateTemplateOptions; kept, never reused)
--   4 = create (Four)                     a parish template, blank (@SourceTemplateId NULL) or a copy: Result 1 with Id and Code, 0 the parish does not
--                                         exist, -1 @SourceTemplateId is not an active template of @SacramentType the parish sees, -2 the name is used
--   5 = layout (Five)                     the Report API: Id, Code, BaseCode, Layout of the active parish template @Code of @SacramentType (no row: none)
--   6 = save layout (Six)                 the Report API designer: Result 1 saved, 0 no such active parish template
--   7 = update details (Seven)            the name and description of a parish template: Result 1 done, 0 no such active parish template, -2 the name is used
--   8 = delete (Eight)                    soft delete of a parish template and of the parish's choice of it: Result 1 done, 0 no such active parish template
-- The parish is always @ParishId and the user @UpdatedBy (the signed-in user's, from the token): an insert stamps CreatedBy, an update UpdatedBy.
-- Depends on: 612_Parish_CertificateTemplate.sql, 627_Parish_CertificateTemplate_ClassicModern.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: PK_CertificateTemplate (Id), UX_CertificateTemplate_Sacrament_Code (SacramentType, Code: ActionId 5 and 6 are seeks on it),
-- IX_CertificateTemplate_ParishId (foreign key, and the parish's rows of ActionId 1), UX_CertificateTemplate_Parish_Name (filtered: the active name
-- of a parish template is unique per sacrament).
-- Plan check: the catalogue is the 12 built-in rows plus each parish's own templates (a handful per sacrament); every action is a seek on the primary
-- key, UX_CertificateTemplate_Sacrament_Code or IX_CertificateTemplate_ParishId. The Layout column is read only by ActionId 5 (one row).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'Parish.CertificateTemplate', N'ParishId') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD ParishId int NULL CONSTRAINT FK_CertificateTemplate_Parish REFERENCES dbo.Parish (Id);
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'BaseCode') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD BaseCode varchar(30) NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'Layout') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD Layout varbinary(max) NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'CreatedBy') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD CreatedBy int NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'CreatedAt') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD CreatedAt datetime2(3) NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'UpdatedBy') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD UpdatedBy int NULL;
GO
IF COL_LENGTH(N'Parish.CertificateTemplate', N'UpdatedAt') IS NULL
    ALTER TABLE Parish.CertificateTemplate ADD UpdatedAt datetime2(3) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.CertificateTemplate') AND name = N'IX_CertificateTemplate_ParishId')
    CREATE NONCLUSTERED INDEX IX_CertificateTemplate_ParishId ON Parish.CertificateTemplate (ParishId, SacramentType) WHERE ParishId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.CertificateTemplate') AND name = N'UX_CertificateTemplate_Parish_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_CertificateTemplate_Parish_Name ON Parish.CertificateTemplate (ParishId, SacramentType, Name) WHERE ParishId IS NOT NULL AND IsActive = 1;
GO

IF OBJECT_ID(N'Parish.seq_CertificateTemplateId', N'SO') IS NULL
    CREATE SEQUENCE Parish.seq_CertificateTemplateId AS int START WITH 100001 INCREMENT BY 1 NO CYCLE;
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
    @UpdatedBy         int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 8
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault,
               CAST(CASE WHEN t.Id = COALESCE(pt.Id, d.Id) THEN 1 ELSE 0 END AS bit) AS IsSelected,
               CAST(CASE WHEN t.ParishId IS NULL THEN 0 ELSE 1 END AS bit) AS IsCustom,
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

        -- A built-in source starts from its compiled layout (BaseCode); a parish source hands over its saved layout and its own starting point.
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
        IF NOT EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND ParishId = @ParishId AND IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Parish.ParishCertificateTemplate WHERE ParishId = @ParishId AND TemplateId = @TemplateId;

            UPDATE Parish.CertificateTemplate
            SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @TemplateId AND ParishId = @ParishId;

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
END
GO
