-- Event: CFR sync of the organization (ported from the AI Lesson Plan "Enable CFR To School / Sync School With CFR", reduced to the organization and its primary administrator).
-- New tables (no legacy dbo table is changed):
--   Event.OrganizationCfr (OrgId PK, IsEnabled, UpdatedBy, UpdatedAt)         the "Enable CFR" flag of an organization; no row = off
--   Event.CfrSyncAudit (Id, RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
--                                                                              one row per push to CFR.Sync; the latest row of an entity is its status
-- Event.usp_CfrSync_Manage, ActionIds 1, 2, 3, 4 (no gap), @ParishId = the signed-in user's OrgId (dbo.Organizations.OrganizationId):
--   1 = status   result set 1: one row (IsEnabled, HasBeenMigrated = a successful Organization audit row, HasPrimaryAdmin, AdminName, AdminEmail);
--                result set 2: the latest audit row of the Organization and of the primary administrator (EntityType, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
--   2 = set enabled   @IsEnabled; turning it off is ignored once the organization has been migrated. Result 1 done, -1 the organization does not exist
--   3 = source   result set 1: the organization row to push (the saved Event.OrganizationProfile first, dbo.Organizations as the fallback); result set 2: the primary administrator
--   4 = audit    writes one audit row. Result 1
-- The primary administrator is the organiser account of the organization: the lowest dbo.UserDetails.UserId with OrgId = @ParishId, IsEMSAccess = 1, EMSRoleId = 2,
-- not deleted and with an e-mail. No password is read or sent. Run ONLY against optionccom_ed after 153. Re-runnable. No secrets, no personal data.
GO

IF OBJECT_ID(N'Event.OrganizationCfr', N'U') IS NULL
BEGIN
    CREATE TABLE Event.OrganizationCfr
    (
        OrgId     int          NOT NULL,
        IsEnabled bit          NOT NULL CONSTRAINT DF_OrganizationCfr_IsEnabled DEFAULT (0),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NOT NULL CONSTRAINT DF_OrganizationCfr_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_OrganizationCfr PRIMARY KEY CLUSTERED (OrgId)
    );
END
GO

IF OBJECT_ID(N'Event.CfrSyncAudit', N'U') IS NULL
BEGIN
    CREATE TABLE Event.CfrSyncAudit
    (
        Id            bigint IDENTITY(1, 1) NOT NULL,
        RunId         uniqueidentifier      NOT NULL,
        EntityType    varchar(20)           NOT NULL,
        OrgId         int                   NOT NULL,
        Identifier    varchar(50)           NOT NULL,
        DisplayName   nvarchar(255)         NULL,
        Success       bit                   NOT NULL,
        Outcome       varchar(20)           NULL,
        ErrorMessage  nvarchar(1000)        NULL,
        ProcessedDate datetime2(3)          NOT NULL CONSTRAINT DF_CfrSyncAudit_ProcessedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_CfrSyncAudit PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CfrSyncAudit_EntityType CHECK (EntityType IN ('Organization', 'User'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Event.CfrSyncAudit') AND name = N'IX_CfrSyncAudit_Entity')
    CREATE NONCLUSTERED INDEX IX_CfrSyncAudit_Entity ON Event.CfrSyncAudit (OrgId, EntityType, Identifier, ProcessedDate DESC) INCLUDE (Success);
GO

CREATE OR ALTER PROCEDURE Event.usp_CfrSync_Manage
    @ActionId     int,
    @ParishId     int              = NULL,
    @UserId       int              = NULL,
    @IsEnabled    bit              = NULL,
    @RunId        uniqueidentifier = NULL,
    @EntityType   varchar(20)      = NULL,
    @Identifier   varchar(50)      = NULL,
    @DisplayName  nvarchar(255)    = NULL,
    @Success      bit              = NULL,
    @Outcome      varchar(20)      = NULL,
    @ErrorMessage nvarchar(1000)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The primary administrator of the organization (one row or none).
    DECLARE @AdminId int = (SELECT TOP (1) u.UserId
                            FROM dbo.UserDetails AS u
                            WHERE u.OrgId = @ParishId AND u.IsEMSAccess = 1 AND u.EMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND NULLIF(LTRIM(RTRIM(u.Email)), N'') IS NOT NULL
                            ORDER BY u.UserId);

    IF @ActionId = 1        -- status
    BEGIN
        SELECT CAST(ISNULL(c.IsEnabled, 0) AS bit) AS IsEnabled,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Event.CfrSyncAudit AS a WHERE a.OrgId = @ParishId AND a.EntityType = 'Organization' AND a.Success = 1) THEN 1 ELSE 0 END AS bit) AS HasBeenMigrated,
               CAST(CASE WHEN @AdminId IS NULL THEN 0 ELSE 1 END AS bit) AS HasPrimaryAdmin,
               (SELECT LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) FROM dbo.UserDetails AS u WHERE u.UserId = @AdminId) AS AdminName,
               (SELECT LTRIM(RTRIM(u.Email)) FROM dbo.UserDetails AS u WHERE u.UserId = @AdminId) AS AdminEmail
        FROM dbo.Organizations AS o
        LEFT JOIN Event.OrganizationCfr AS c ON c.OrgId = o.OrganizationId
        WHERE o.OrganizationId = @ParishId;

        SELECT l.EntityType, l.Identifier, l.DisplayName, l.Success, l.Outcome, l.ErrorMessage, l.ProcessedDate
        FROM (SELECT a.EntityType, a.Identifier, a.DisplayName, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
                     ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
              FROM Event.CfrSyncAudit AS a
              WHERE a.OrgId = @ParishId
                AND ((a.EntityType = 'Organization' AND a.Identifier = CAST(@ParishId AS varchar(50))) OR (a.EntityType = 'User' AND a.Identifier = CAST(@AdminId AS varchar(50))))) AS l
        WHERE l.RowNum = 1
        ORDER BY CASE WHEN l.EntityType = 'Organization' THEN 0 ELSE 1 END;
    END
    ELSE IF @ActionId = 2   -- set enabled
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @ParishId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        -- Turning it off is ignored once the organization has been migrated.
        IF @IsEnabled = 0 AND EXISTS (SELECT 1 FROM Event.CfrSyncAudit WHERE OrgId = @ParishId AND EntityType = 'Organization' AND Success = 1)
        BEGIN
            SELECT 1 AS Result;
            RETURN;
        END

        UPDATE Event.OrganizationCfr SET IsEnabled = @IsEnabled, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE OrgId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Event.OrganizationCfr (OrgId, IsEnabled, UpdatedBy) VALUES (@ParishId, @IsEnabled, @UserId);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- source data of a push
    BEGIN
        SELECT o.OrganizationId AS OrganizationId,
               COALESCE(NULLIF(p.OrganizationName, N''), o.OrganizationName) AS OrganizationName,
               COALESCE(NULLIF(st.Code, N''), o.OrgState) AS OrgState,
               COALESCE(NULLIF(c.Name, N''), o.OrgCountry) AS OrgCountry,
               COALESCE(NULLIF(p.AddressLine1, N''), o.OrgAddress) AS OrgAddress,
               COALESCE(NULLIF(p.City, N''), o.OrgCity) AS OrgCity,
               COALESCE(NULLIF(p.ZipCode, N''), o.OrgPostalCode) AS OrgPostalCode,
               COALESCE(NULLIF(p.Phone, N''), o.OrgMainPhone) AS OrgMainPhone,
               COALESCE(NULLIF(p.Email, N''), NULLIF(LTRIM(RTRIM(o.SchoolEMail)), N'')) AS OrganizationEmail,
               p.WebAddress AS SiteUrl
        FROM dbo.Organizations AS o
        LEFT JOIN Event.OrganizationProfile AS p ON p.OrgId = o.OrganizationId
        LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
        LEFT JOIN dbo.State AS st ON st.Id = p.StateId
        WHERE o.OrganizationId = @ParishId;

        SELECT u.UserId, u.OrgId AS OrganizationId, LTRIM(RTRIM(u.FirstName)) AS FirstName, LTRIM(RTRIM(ISNULL(u.LastName, N''))) AS LastName, LTRIM(RTRIM(u.Email)) AS LoginEmail
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @AdminId;
    END
    ELSE IF @ActionId = 4   -- write one audit row
    BEGIN
        INSERT INTO Event.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage)
        VALUES (@RunId, @EntityType, @ParishId, @Identifier, LEFT(@DisplayName, 255), @Success, LEFT(@Outcome, 20), LEFT(@ErrorMessage, 1000));

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
