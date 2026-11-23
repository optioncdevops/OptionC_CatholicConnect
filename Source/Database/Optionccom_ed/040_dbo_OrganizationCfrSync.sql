-- ED (Event + Donor): ONE shared CFR sync store per organisation, in dbo (owner request 2026-11-20). Event and Donor sit on the same optionccom_ed organisations
-- (dbo.Organizations is one row per organisation for both products) and one CFR.Sync client (eventdonor-client) serves both, so the flag "Enable CFR", the audit of
-- every push and the procedure that reads them are common to both services and live in dbo (rule 0.25: an object common to all, here to the two ED services,
-- is created in dbo). The code is in the EDCommon group library (CatholicConnect.EDCommon.*); Donor has the admin screen (Administration > Organizations > Edit
-- > CFR Sync) and both Donor and Event push a newly saved user. It supersedes Donor.OrganizationCfr / Donor.CfrSyncAudit / Donor.usp_CfrSync_Manage (script 039) and
-- Event.OrganizationCfr / Event.CfrSyncAudit (scripts 154, 155): they stay in place, unused, until the owner approves a drop (never edit an applied script).
-- New objects (no legacy table is changed):
--   dbo.OrganizationCfr (OrgId PK, IsEnabled, UpdatedBy, UpdatedAt)             the "Enable CFR" flag of an organisation; no row = off
--   dbo.CfrSyncAudit (Id, RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
--                                                                                one row per push to CFR.Sync; the latest row of an entity is its status
--   dbo.fn_CfrEligibleUser(@OrgId)  inline table function: the staff accounts of the organisation that are sent to CFR (see below)
--   dbo.fn_CfrSyncRow(@OrgId)       inline table function: one row for the organisation and one per eligible user with the status of its latest push
--                                   (Success / Failed / Yet To Sync); the list, the counts and the "users still to sync" all read it
-- Who is sent to CFR (eligible): a dbo.UserDetails row of the organisation (home organisation, OrgId) that is not deleted, has an e-mail address and is staff of
-- a product: a Donor Admin (IsDMSAccess = 1 and DMSRoleId = 2) or an Event Manager (IsEMSAccess = 1 and EMSRoleId = 2). Donors (DMSRoleId 3) and the SuperAdmin (1)
-- are not sent. dbo.UserDetails has no locked-out or login-disabled column. The "primary administrator" is the eligible account with the lowest UserId.
-- No password is read or sent.
-- dbo.usp_CfrSync_Manage, ActionIds 1 to 5 in order, @OrganizationId = dbo.Organizations.OrganizationId, named by the request or by the saved user's organisation:
--   1 = status       result set 1: one row (IsEnabled, HasBeenMigrated = a successful Organization audit row, HasPrimaryAdmin, AdminName, AdminEmail, SyncedCount,
--                    FailedCount, YetToSyncCount over the organisation row and its eligible users), none when the organisation is unknown;
--                    result set 2: the latest audit row of the Organization and of the primary administrator
--   2 = set enabled  @IsEnabled, @UserId (the signed-in SuperAdmin); turning it off is ignored once migrated. Result 1 done, -1 the organisation does not exist
--   3 = source       result set 1: the organisation row to push; result set 2: the users to push: @TargetUserId = that one eligible user, else @PrimaryOnly = 1 = the
--                    primary administrator, else the eligible users whose latest push is not a Success (never sent or Failed), at most @BatchSize, lowest UserId first.
--                    IsPrimaryAdmin marks the primary administrator
--   4 = audit        writes one audit row. Result 1
--   5 = list         one page of dbo.fn_CfrSyncRow (the organisation first, then the users by name), @Search (prefix of the name, of the last name or of the e-mail),
--                    @SortBy (type, name, email, status, processedDate; unknown = the default), @SortDescending, @PageNumber, @PageSize; second result set = the total count
-- Run ONLY against optionccom_ed after 039. Re-runnable (tables guarded, CREATE OR ALTER, the copy of the existing rows is skipped for rows already copied).
-- No secrets, no personal data.
GO

IF OBJECT_ID(N'dbo.OrganizationCfr', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrganizationCfr
    (
        OrgId     int          NOT NULL,
        IsEnabled bit          NOT NULL CONSTRAINT DF_dbo_OrganizationCfr_IsEnabled DEFAULT (0),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NOT NULL CONSTRAINT DF_dbo_OrganizationCfr_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_dbo_OrganizationCfr PRIMARY KEY CLUSTERED (OrgId)
    );
END
GO

IF OBJECT_ID(N'dbo.CfrSyncAudit', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CfrSyncAudit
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
        ProcessedDate datetime2(3)          NOT NULL CONSTRAINT DF_dbo_CfrSyncAudit_ProcessedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_dbo_CfrSyncAudit PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_dbo_CfrSyncAudit_EntityType CHECK (EntityType IN ('Organization', 'User'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CfrSyncAudit') AND name = N'IX_dbo_CfrSyncAudit_Entity')
    CREATE NONCLUSTERED INDEX IX_dbo_CfrSyncAudit_Entity ON dbo.CfrSyncAudit (OrgId, EntityType, Identifier, ProcessedDate DESC) INCLUDE (Success, Outcome, ErrorMessage, DisplayName);
GO

-- Copy what the first two stores already hold (the flags and the audit rows of Donor script 039 and of Event script 154), once: a row is copied only when the shared
-- store does not hold it yet (same run, entity, organisation, identifier and time). The Event objects are read only when they exist.
IF OBJECT_ID(N'Donor.OrganizationCfr', N'U') IS NOT NULL
    INSERT INTO dbo.OrganizationCfr (OrgId, IsEnabled, UpdatedBy, UpdatedAt)
    SELECT d.OrgId, d.IsEnabled, d.UpdatedBy, d.UpdatedAt FROM Donor.OrganizationCfr AS d WHERE NOT EXISTS (SELECT 1 FROM dbo.OrganizationCfr AS s WHERE s.OrgId = d.OrgId);
GO

IF OBJECT_ID(N'Event.OrganizationCfr', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'INSERT INTO dbo.OrganizationCfr (OrgId, IsEnabled, UpdatedBy, UpdatedAt)
        SELECT e.OrgId, e.IsEnabled, e.UpdatedBy, e.UpdatedAt FROM Event.OrganizationCfr AS e WHERE NOT EXISTS (SELECT 1 FROM dbo.OrganizationCfr AS s WHERE s.OrgId = e.OrgId)';
GO

IF OBJECT_ID(N'Donor.CfrSyncAudit', N'U') IS NOT NULL
    INSERT INTO dbo.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
    SELECT d.RunId, d.EntityType, d.OrgId, d.Identifier, d.DisplayName, d.Success, d.Outcome, d.ErrorMessage, d.ProcessedDate
    FROM Donor.CfrSyncAudit AS d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS s WHERE s.RunId = d.RunId AND s.EntityType = d.EntityType AND s.OrgId = d.OrgId AND s.Identifier = d.Identifier AND s.ProcessedDate = d.ProcessedDate)
    ORDER BY d.ProcessedDate, d.Id;
GO

IF OBJECT_ID(N'Event.CfrSyncAudit', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'INSERT INTO dbo.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage, ProcessedDate)
        SELECT e.RunId, e.EntityType, e.OrgId, e.Identifier, e.DisplayName, e.Success, e.Outcome, e.ErrorMessage, e.ProcessedDate
        FROM Event.CfrSyncAudit AS e
        WHERE NOT EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS s WHERE s.RunId = e.RunId AND s.EntityType = e.EntityType AND s.OrgId = e.OrgId AND s.Identifier = e.Identifier AND s.ProcessedDate = e.ProcessedDate)
        ORDER BY e.ProcessedDate, e.Id';
GO

CREATE OR ALTER FUNCTION dbo.fn_CfrEligibleUser (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    SELECT u.UserId, LTRIM(RTRIM(u.FirstName)) AS FirstName, LTRIM(RTRIM(ISNULL(u.LastName, N''))) AS LastName, LTRIM(RTRIM(u.Email)) AS Email
    FROM dbo.UserDetails AS u
    WHERE u.OrgId = @OrgId
      AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
      AND NULLIF(LTRIM(RTRIM(u.Email)), N'') IS NOT NULL
      AND ((u.IsDMSAccess = 1 AND u.DMSRoleId = 2) OR (u.IsEMSAccess = 1 AND u.EMSRoleId = 2))
);
GO

CREATE OR ALTER FUNCTION dbo.fn_CfrSyncRow (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    WITH people AS
    (
        SELECT CAST('Organization' AS varchar(20)) AS EntityType, CAST(o.OrganizationId AS varchar(50)) AS Identifier, CAST(o.OrganizationName AS nvarchar(255)) AS DisplayName,
               CAST(NULLIF(LTRIM(RTRIM(o.SchoolEMail)), N'') AS nvarchar(255)) AS Email, CAST(0 AS int) AS SortGroup
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrgId
        UNION ALL
        SELECT 'User', CAST(e.UserId AS varchar(50)), CAST(LTRIM(RTRIM(CONCAT(e.FirstName, N' ', e.LastName))) AS nvarchar(255)), CAST(e.Email AS nvarchar(255)), 1
        FROM dbo.fn_CfrEligibleUser(@OrgId) AS e
    ),
    latest AS
    (
        SELECT a.EntityType, a.Identifier, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
               ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
        FROM dbo.CfrSyncAudit AS a
        WHERE a.OrgId = @OrgId
    )
    SELECT p.EntityType, p.Identifier, p.DisplayName, p.Email, p.SortGroup,
           CAST(CASE WHEN l.Identifier IS NULL THEN 'Yet To Sync' WHEN l.Success = 1 THEN 'Success' ELSE 'Failed' END AS varchar(20)) AS Status,
           l.Outcome, l.ErrorMessage, l.ProcessedDate
    FROM people AS p
    LEFT JOIN latest AS l ON l.EntityType = p.EntityType AND l.Identifier = p.Identifier AND l.RowNum = 1
);
GO

CREATE OR ALTER PROCEDURE dbo.usp_CfrSync_Manage
    @ActionId       int,
    @OrganizationId int              = NULL,
    @UserId         int              = NULL,
    @TargetUserId   int              = NULL,
    @PrimaryOnly    bit              = NULL,
    @BatchSize      int              = NULL,
    @IsEnabled      bit              = NULL,
    @RunId          uniqueidentifier = NULL,
    @EntityType     varchar(20)      = NULL,
    @Identifier     varchar(50)      = NULL,
    @DisplayName    nvarchar(255)    = NULL,
    @Success        bit              = NULL,
    @Outcome        varchar(20)      = NULL,
    @ErrorMessage   nvarchar(1000)   = NULL,
    @PageNumber     int              = NULL,
    @PageSize       int              = NULL,
    @Search         nvarchar(100)    = NULL,
    @SortBy         varchar(30)      = NULL,
    @SortDescending bit              = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The primary administrator: the eligible account with the lowest UserId (one row or none).
    DECLARE @AdminId int = (SELECT TOP (1) e.UserId FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e ORDER BY e.UserId);

    IF @ActionId = 1        -- status
    BEGIN
        SELECT CAST(ISNULL(c.IsEnabled, 0) AS bit) AS IsEnabled,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = @OrganizationId AND a.EntityType = 'Organization' AND a.Success = 1) THEN 1 ELSE 0 END AS bit) AS HasBeenMigrated,
               CAST(CASE WHEN @AdminId IS NULL THEN 0 ELSE 1 END AS bit) AS HasPrimaryAdmin,
               (SELECT LTRIM(RTRIM(CONCAT(e.FirstName, N' ', e.LastName))) FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminName,
               (SELECT e.Email FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminEmail,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Success') AS SyncedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Failed') AS FailedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Yet To Sync') AS YetToSyncCount
        FROM dbo.Organizations AS o
        LEFT JOIN dbo.OrganizationCfr AS c ON c.OrgId = o.OrganizationId
        WHERE o.OrganizationId = @OrganizationId;

        SELECT l.EntityType, l.Identifier, l.DisplayName, l.Success, l.Outcome, l.ErrorMessage, l.ProcessedDate
        FROM (SELECT a.EntityType, a.Identifier, a.DisplayName, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
                     ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
              FROM dbo.CfrSyncAudit AS a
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
        IF @IsEnabled = 0 AND EXISTS (SELECT 1 FROM dbo.CfrSyncAudit WHERE OrgId = @OrganizationId AND EntityType = 'Organization' AND Success = 1)
        BEGIN
            SELECT 1 AS Result;
            RETURN;
        END

        UPDATE dbo.OrganizationCfr SET IsEnabled = @IsEnabled, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE OrgId = @OrganizationId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.OrganizationCfr (OrgId, IsEnabled, UpdatedBy) VALUES (@OrganizationId, @IsEnabled, @UserId);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- source data of a push
    BEGIN
        SELECT o.OrganizationId AS OrganizationId, o.OrganizationName AS OrganizationName, o.OrgState AS OrgState, o.OrgCountry AS OrgCountry,
               o.OrgAddress AS OrgAddress, o.OrgCity AS OrgCity, o.OrgPostalCode AS OrgPostalCode, o.OrgMainPhone AS OrgMainPhone,
               NULLIF(LTRIM(RTRIM(o.SchoolEMail)), N'') AS OrganizationEmail, CAST(NULL AS nvarchar(255)) AS SiteUrl
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;

        SELECT TOP (ISNULL(@BatchSize, 1)) e.UserId, @OrganizationId AS OrganizationId, e.FirstName, e.LastName, e.Email AS LoginEmail,
               CAST(CASE WHEN e.UserId = @AdminId THEN 1 ELSE 0 END AS bit) AS IsPrimaryAdmin
        FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e
        WHERE (@TargetUserId IS NOT NULL AND e.UserId = @TargetUserId)
           OR (@TargetUserId IS NULL AND @PrimaryOnly = 1 AND e.UserId = @AdminId)
           OR (@TargetUserId IS NULL AND ISNULL(@PrimaryOnly, 0) = 0
               AND NOT EXISTS (SELECT 1 FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.EntityType = 'User' AND r.Identifier = CAST(e.UserId AS varchar(50)) AND r.Status = 'Success'))
        ORDER BY e.UserId;
    END
    ELSE IF @ActionId = 4   -- write one audit row
    BEGIN
        INSERT INTO dbo.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage)
        VALUES (@RunId, @EntityType, @OrganizationId, @Identifier, LEFT(@DisplayName, 255), @Success, LEFT(@Outcome, 20), LEFT(@ErrorMessage, 1000));

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- list: one page of the organisation and its users with the status of each
    BEGIN
        DECLARE @SearchText nvarchar(110) = REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(ISNULL(@Search, N''))), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%';
        DECLARE @HasSearch bit = CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(@Search, N''))), N'') IS NULL THEN 0 ELSE 1 END;
        DECLARE @LastNameText nvarchar(110) = N'% ' + @SearchText;
        DECLARE @Descending bit = ISNULL(@SortDescending, 0);

        SELECT r.EntityType, r.Identifier, r.DisplayName, r.Email, r.Status, r.Outcome, r.ErrorMessage, r.ProcessedDate
        FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r
        WHERE @HasSearch = 0 OR r.DisplayName LIKE @SearchText OR r.DisplayName LIKE @LastNameText OR r.Email LIKE @SearchText
        ORDER BY CASE WHEN @SortBy = 'type'          AND @Descending = 0 THEN r.SortGroup END ASC,
                 CASE WHEN @SortBy = 'type'          AND @Descending = 1 THEN r.SortGroup END DESC,
                 CASE WHEN @SortBy = 'email'         AND @Descending = 0 THEN r.Email END ASC,
                 CASE WHEN @SortBy = 'email'         AND @Descending = 1 THEN r.Email END DESC,
                 CASE WHEN @SortBy = 'status'        AND @Descending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = 'status'        AND @Descending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = 'processedDate' AND @Descending = 0 THEN r.ProcessedDate END ASC,
                 CASE WHEN @SortBy = 'processedDate' AND @Descending = 1 THEN r.ProcessedDate END DESC,
                 CASE WHEN @SortBy = 'name'          AND @Descending = 1 THEN r.DisplayName END DESC,
                 CASE WHEN ISNULL(@SortBy, 'name') <> 'name' OR @Descending = 0 THEN r.SortGroup END ASC,
                 r.DisplayName ASC, r.EntityType ASC, r.Identifier ASC
        OFFSET (ISNULL(@PageNumber, 1) - 1) * ISNULL(@PageSize, 20) ROWS FETCH NEXT ISNULL(@PageSize, 20) ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r
        WHERE @HasSearch = 0 OR r.DisplayName LIKE @SearchText OR r.DisplayName LIKE @LastNameText OR r.Email LIKE @SearchText;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
