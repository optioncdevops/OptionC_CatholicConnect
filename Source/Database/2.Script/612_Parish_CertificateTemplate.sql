-- Report Settings of the Parish portal (Administration > Report Settings, Parish.ModuleFeature 127): the certificate templates of each sacrament
-- and the one each parish prints with. The layouts themselves are DevExpress reports of the Report API; this script holds the catalog of their
-- template codes (the value the certificate pages send as the "template" URL parameter) and the choice of each parish.
-- Tables:
--   Parish.CertificateTemplate        the catalog, one row per layout: SacramentType 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony;
--                                     Code = the Report API template code (unique per sacrament); IsDefault = the layout a parish without a choice
--                                     prints (exactly one per sacrament, UX_CertificateTemplate_Default). Seeded with the Standard layout of each
--                                     sacrament; a further layout gets its row in the script that adds its report to the Report API.
--   Parish.ParishCertificateTemplate  the choice of a parish, one row per parish and sacrament (no row = the default template).
-- Parish.usp_CertificateTemplate_Manage: @ActionId, in ascending order with no gaps:
--   1 = list (DefaultNumber.One)        every active template with IsSelected for @ParishId (its active choice, else the default), by SacramentType, SortOrder
--   2 = save (Two)                      one row: Result 1 done, 0 the parish does not exist, -1 @TemplateId is not an active template of @SacramentType
--   3 = selected codes (Three)          one row per sacrament: SacramentType and the Code the parish prints with (its active choice, else the default)
-- The parish is always @ParishId and the user @UpdatedBy (the signed-in user's, from the token): an insert stamps CreatedBy, an update UpdatedBy.
-- Menu: Parish.ModuleFeature 127 "Report Settings" under Administration (SortOrder 48: the menu sorts by SortOrder, Id, so it follows General
-- Settings 65); default rights Admin (1) and Pastor (6) Read/Write, Staff (7) Read Only.
-- Depends on: 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: PK_CertificateTemplate (Id), UX_CertificateTemplate_Sacrament_Code, UX_CertificateTemplate_Default (filtered, IsDefault = 1),
-- PK_ParishCertificateTemplate (ParishId, SacramentType: every read of a parish and the save are seeks on it), IX_ParishCertificateTemplate_TemplateId (foreign key).
-- Plan check: the catalog is a handful of rows and the choice at most four rows per parish; ActionId 1 to 3 are seeks on the primary keys.

IF OBJECT_ID(N'Parish.CertificateTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CertificateTemplate
    (
        Id             int            NOT NULL,
        SacramentType  tinyint        NOT NULL,
        Code           varchar(30)    NOT NULL,
        Name           nvarchar(100)  NOT NULL,
        Description    nvarchar(300)  NULL,
        IsDefault      bit            NOT NULL CONSTRAINT DF_CertificateTemplate_IsDefault DEFAULT (0),
        SortOrder      int            NOT NULL,
        IsActive       bit            NOT NULL CONSTRAINT DF_CertificateTemplate_IsActive DEFAULT (1),
        CONSTRAINT PK_CertificateTemplate PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CertificateTemplate_SacramentType CHECK (SacramentType BETWEEN 1 AND 4)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.CertificateTemplate') AND name = N'UX_CertificateTemplate_Sacrament_Code')
    CREATE UNIQUE NONCLUSTERED INDEX UX_CertificateTemplate_Sacrament_Code ON Parish.CertificateTemplate (SacramentType, Code);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.CertificateTemplate') AND name = N'UX_CertificateTemplate_Default')
    CREATE UNIQUE NONCLUSTERED INDEX UX_CertificateTemplate_Default ON Parish.CertificateTemplate (SacramentType) WHERE IsDefault = 1;
GO

IF OBJECT_ID(N'Parish.ParishCertificateTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ParishCertificateTemplate
    (
        ParishId       int           NOT NULL,
        SacramentType  tinyint       NOT NULL,
        TemplateId     int           NOT NULL,
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_ParishCertificateTemplate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_ParishCertificateTemplate PRIMARY KEY CLUSTERED (ParishId, SacramentType),
        CONSTRAINT FK_ParishCertificateTemplate_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ParishCertificateTemplate_Template FOREIGN KEY (TemplateId) REFERENCES Parish.CertificateTemplate (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.ParishCertificateTemplate') AND name = N'IX_ParishCertificateTemplate_TemplateId')
    CREATE NONCLUSTERED INDEX IX_ParishCertificateTemplate_TemplateId ON Parish.ParishCertificateTemplate (TemplateId);
GO

-- ===== the catalog: the Standard layout of each sacrament (Code 'Standard') =====
INSERT INTO Parish.CertificateTemplate (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder, IsActive)
SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault, t.SortOrder, 1
FROM (VALUES
    (1, 1, 'Standard', N'Standard', N'The decorated A4 landscape certificate with the parish seal.', 1, 1),
    (2, 2, 'Standard', N'Standard', N'The decorated A4 portrait certificate.', 1, 1),
    (3, 3, 'Standard', N'Standard', N'The decorated A4 portrait certificate.', 1, 1),
    (4, 4, 'Standard', N'Standard', N'The decorated A4 portrait certificate.', 1, 1)
) AS t (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM Parish.CertificateTemplate AS c WHERE c.Id = t.Id);
GO

CREATE OR ALTER PROCEDURE Parish.usp_CertificateTemplate_Manage
    @ActionId       int,
    @ParishId       int,
    @SacramentType  tinyint = NULL,
    @TemplateId     int     = NULL,
    @UpdatedBy      int     = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, t.IsDefault,
               CAST(CASE WHEN t.Id = COALESCE(pt.Id, d.Id) THEN 1 ELSE 0 END AS bit) AS IsSelected
        FROM Parish.CertificateTemplate AS t
             LEFT JOIN Parish.ParishCertificateTemplate AS p
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1
                  ON p.ParishId = @ParishId AND p.SacramentType = t.SacramentType
             LEFT JOIN Parish.CertificateTemplate AS d ON d.SacramentType = t.SacramentType AND d.IsDefault = 1 AND d.IsActive = 1
        WHERE t.IsActive = 1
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

        IF NOT EXISTS (SELECT 1 FROM Parish.CertificateTemplate WHERE Id = @TemplateId AND SacramentType = @SacramentType AND IsActive = 1)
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
                  INNER JOIN Parish.CertificateTemplate AS pt ON pt.Id = p.TemplateId AND pt.IsActive = 1
                  ON p.ParishId = @ParishId AND p.SacramentType = d.SacramentType
        WHERE d.IsDefault = 1 AND d.IsActive = 1
        ORDER BY d.SacramentType;
        RETURN;
    END
END
GO

-- ===== the menu row 127 and its default rights (the same guard as 119 to 126: stop when the id is used by another row) =====
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 127)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (127, NULL, N'Report Settings', 1, N'/report-settings', N'FileText', 48, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 127 AND Title = N'Report Settings' AND RoutePath = N'/report-settings')
    THROW 50004, 'Parish.ModuleFeature 127 is used by another row: choose the next free id for Report Settings.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 127, 1), (6, 127, 1), (7, 127, 2)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO
