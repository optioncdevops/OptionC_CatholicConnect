-- Donor: CFR sync of an organisation (ported from the AI Lesson Plan "Enable CFR To School / Sync School With CFR", reduced to the organisation and its Admin account).
-- It is the CFR Sync tab of the organisation page of the SuperAdmin (Administration > Organizations > Edit). It replaces the first version that was built in the Event
-- service (script 2.Script/154, removed by 2.Script/155): the screen is the Donor one and the SuperAdmin picks any organisation.
-- New tables (no legacy dbo table is changed):
--   Donor.OrganizationCfr (OrgId PK, IsEnabled, UpdatedBy, UpdatedAt)          the "Enable CFR" flag of an organisation; no row = off
--   Donor.CfrSyncAudit (Id, RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
--                                                                               one row per push to CFR.Sync; the latest row of an entity is its status
-- Donor.usp_CfrSync_Manage, ActionIds 1, 2, 3, 4 (no gap), @OrganizationId = dbo.Organizations.OrganizationId, named by the request:
--   1 = status   result set 1: one row (IsEnabled, HasBeenMigrated = a successful Organization audit row, HasPrimaryAdmin, AdminName, AdminEmail), no row when the organisation is unknown;
--                result set 2: the latest audit row of the Organization and of the Admin account (EntityType, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
--   2 = set enabled   @IsEnabled, @UserId (the signed-in SuperAdmin); turning it off is ignored once the organisation has been migrated. Result 1 done, -1 the organisation does not exist
--   3 = source   result set 1: the organisation row to push (dbo.Organizations); result set 2: the Admin account
--   4 = audit    writes one audit row. Result 1
-- The Admin account is the Donor Admin of the organisation, the account that Add Organization creates ("Admin Admin", script 009) or any later Admin: the lowest
-- dbo.UserDetails.UserId with OrgId = @OrganizationId, DMSRoleId = 2 (Donor Admin), not deleted and with an e-mail. No password is read or sent.
-- Run ONLY against optionccom_ed after 038. Re-runnable. No secrets, no personal data.
GO

IF OBJECT_ID(N'Donor.OrganizationCfr', N'U') IS NULL
BEGIN
    CREATE TABLE Donor.OrganizationCfr
    (
        OrgId     int          NOT NULL,
        IsEnabled bit          NOT NULL CONSTRAINT DF_OrganizationCfr_IsEnabled DEFAULT (0),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NOT NULL CONSTRAINT DF_OrganizationCfr_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_OrganizationCfr PRIMARY KEY CLUSTERED (OrgId)
    );
END
GO

IF OBJECT_ID(N'Donor.CfrSyncAudit', N'U') IS NULL
BEGIN
    CREATE TABLE Donor.CfrSyncAudit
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

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Donor.CfrSyncAudit') AND name = N'IX_CfrSyncAudit_Entity')
    CREATE NONCLUSTERED INDEX IX_CfrSyncAudit_Entity ON Donor.CfrSyncAudit (OrgId, EntityType, Identifier, ProcessedDate DESC) INCLUDE (Success);
GO

CREATE OR ALTER PROCEDURE Donor.usp_CfrSync_Manage
    @ActionId       int,
    @OrganizationId int              = NULL,
    @UserId         int              = NULL,
    @IsEnabled      bit              = NULL,
    @RunId          uniqueidentifier = NULL,
    @EntityType     varchar(20)      = NULL,
    @Identifier     varchar(50)      = NULL,
    @DisplayName    nvarchar(255)    = NULL,
    @Success        bit              = NULL,
    @Outcome        varchar(20)      = NULL,
    @ErrorMessage   nvarchar(1000)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The Admin account of the organisation (one row or none): the lowest UserId of its Donor Admins with an e-mail.
    DECLARE @AdminId int = (SELECT TOP (1) u.UserId
                            FROM dbo.UserDetails AS u
                            WHERE u.OrgId = @OrganizationId AND u.DMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND NULLIF(LTRIM(RTRIM(u.Email)), N'') IS NOT NULL
                            ORDER BY u.UserId);

    IF @ActionId = 1        -- status
    BEGIN
        SELECT CAST(ISNULL(c.IsEnabled, 0) AS bit) AS IsEnabled,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.CfrSyncAudit AS a WHERE a.OrgId = @OrganizationId AND a.EntityType = 'Organization' AND a.Success = 1) THEN 1 ELSE 0 END AS bit) AS HasBeenMigrated,
               CAST(CASE WHEN @AdminId IS NULL THEN 0 ELSE 1 END AS bit) AS HasPrimaryAdmin,
               (SELECT LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) FROM dbo.UserDetails AS u WHERE u.UserId = @AdminId) AS AdminName,
               (SELECT LTRIM(RTRIM(u.Email)) FROM dbo.UserDetails AS u WHERE u.UserId = @AdminId) AS AdminEmail
        FROM dbo.Organizations AS o
        LEFT JOIN Donor.OrganizationCfr AS c ON c.OrgId = o.OrganizationId
        WHERE o.OrganizationId = @OrganizationId;

        SELECT l.EntityType, l.Identifier, l.DisplayName, l.Success, l.Outcome, l.ErrorMessage, l.ProcessedDate
        FROM (SELECT a.EntityType, a.Identifier, a.DisplayName, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
                     ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
              FROM Donor.CfrSyncAudit AS a
              WHERE a.OrgId = @OrganizationId
                AND ((a.EntityType = 'Organization' AND a.Identifier = CAST(@OrganizationId AS varchar(50))) OR (a.EntityType = 'User' AND a.Identifier = CAST(@AdminId AS varchar(50))))) AS l
        WHERE l.RowNum = 1
        ORDER BY CASE WHEN l.EntityType = 'Organization' THEN 0 ELSE 1 END;
    END
    ELSE IF @ActionId = 2   -- set enabled
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrganizationId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        -- Turning it off is ignored once the organisation has been migrated.
        IF @IsEnabled = 0 AND EXISTS (SELECT 1 FROM Donor.CfrSyncAudit WHERE OrgId = @OrganizationId AND EntityType = 'Organization' AND Success = 1)
        BEGIN
            SELECT 1 AS Result;
            RETURN;
        END

        UPDATE Donor.OrganizationCfr SET IsEnabled = @IsEnabled, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE OrgId = @OrganizationId;

        IF @@ROWCOUNT = 0
            INSERT INTO Donor.OrganizationCfr (OrgId, IsEnabled, UpdatedBy) VALUES (@OrganizationId, @IsEnabled, @UserId);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- source data of a push
    BEGIN
        SELECT o.OrganizationId AS OrganizationId, o.OrganizationName AS OrganizationName, o.OrgState AS OrgState, o.OrgCountry AS OrgCountry,
               o.OrgAddress AS OrgAddress, o.OrgCity AS OrgCity, o.OrgPostalCode AS OrgPostalCode, o.OrgMainPhone AS OrgMainPhone,
               NULLIF(LTRIM(RTRIM(o.SchoolEMail)), N'') AS OrganizationEmail, CAST(NULL AS nvarchar(255)) AS SiteUrl
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;

        SELECT u.UserId, u.OrgId AS OrganizationId, LTRIM(RTRIM(u.FirstName)) AS FirstName, LTRIM(RTRIM(ISNULL(u.LastName, N''))) AS LastName, LTRIM(RTRIM(u.Email)) AS LoginEmail
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @AdminId;
    END
    ELSE IF @ActionId = 4   -- write one audit row
    BEGIN
        INSERT INTO Donor.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage)
        VALUES (@RunId, @EntityType, @OrganizationId, @Identifier, LEFT(@DisplayName, 255), @Success, LEFT(@Outcome, 20), LEFT(@ErrorMessage, 1000));

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
