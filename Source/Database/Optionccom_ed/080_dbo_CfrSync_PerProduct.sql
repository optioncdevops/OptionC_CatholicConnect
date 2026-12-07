-- CFR: Enable CFR becomes a choice per product (owner request 2026-12-07). An organisation can enable Donor first and sync it, and enable Event later for the same organisation:
-- the sync then sends to Event only what Event has not accepted yet (the organisation row, the primary administrator and the users not synced to Event); Donor is not sent again.
-- Turning a product off only stops its sync (nothing is removed in CFR), and, as before, is ignored once the organisation row was accepted by that product.
--
-- Objects:
--   dbo.OrganizationCfr     + IsEventEnabled bit, IsDonorEnabled bit (default 0). IsEnabled stays and is kept equal to "either product is enabled", so a reader of the old flag still works.
--                           Existing enabled organisations become enabled for BOTH products (that is what the single flag did).
--   dbo.fn_CfrSyncRow       version 3: the status looks only at the ENABLED products. Per product: Success / Failed / Yet To Sync, or Not Enabled (product off and never pushed).
--                           Status (combined) = Failed when an enabled product failed, Success when every enabled product succeeded (and at least one is enabled), else Yet To Sync.
--   dbo.usp_CfrSync_Manage  version 4 (text of 079):
--     1 = status        + IsEventEnabled, IsDonorEnabled, EventMigrated, DonorMigrated; IsEnabled = either product on; HasBeenMigrated = at least one product on and every enabled
--                       product accepted the Organization row
--     2 = set enabled   + @ProductId (1 Event, 2 Donor, NULL = both so a not-yet-updated service keeps working); turning a product off is ignored once that product accepted the organisation
--     3 = source        users not Success on every enabled product; each user row also carries EventSynced and DonorSynced (the latest push to that product succeeded)
--     4 = audit, 5 = list unchanged (the list shows EventStatus and DonorStatus from the new function)
-- ActionIds stay 1 to 5, no gap, no new one. Plan check: every read is one organisation's rows through the inline functions (a few dozen to a few hundred audit rows), seeks on IX_dbo_CfrSyncAudit_Product.
-- Depends on: 040, 079. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed. No secrets, no personal data.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.OrganizationCfr', N'IsEventEnabled') IS NULL
    ALTER TABLE dbo.OrganizationCfr ADD IsEventEnabled bit NOT NULL CONSTRAINT DF_dbo_OrganizationCfr_IsEventEnabled DEFAULT (0);
GO

IF COL_LENGTH(N'dbo.OrganizationCfr', N'IsDonorEnabled') IS NULL
    ALTER TABLE dbo.OrganizationCfr ADD IsDonorEnabled bit NOT NULL CONSTRAINT DF_dbo_OrganizationCfr_IsDonorEnabled DEFAULT (0);
GO

-- An organisation enabled before this script was enabled for both products (the single flag sent to both).
UPDATE dbo.OrganizationCfr SET IsEventEnabled = 1, IsDonorEnabled = 1 WHERE IsEnabled = 1 AND IsEventEnabled = 0 AND IsDonorEnabled = 0;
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
        SELECT a.EntityType, a.Identifier, a.ProductId, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
               ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier, a.ProductId ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
        FROM dbo.CfrSyncAudit AS a
        WHERE a.OrgId = @OrgId AND a.ProductId IN (1, 2)
    )
    SELECT p.EntityType, p.Identifier, p.DisplayName, p.Email, p.SortGroup,
           CAST(CASE WHEN (f.EventOn = 1 AND s.EventStatus = 'Failed') OR (f.DonorOn = 1 AND s.DonorStatus = 'Failed') THEN 'Failed'
                     WHEN (f.EventOn = 1 OR f.DonorOn = 1) AND (f.EventOn = 0 OR s.EventStatus = 'Success') AND (f.DonorOn = 0 OR s.DonorStatus = 'Success') THEN 'Success'
                     ELSE 'Yet To Sync' END AS varchar(20)) AS Status,
           s.EventStatus, s.DonorStatus,
           CASE WHEN dn.ProcessedDate IS NULL OR ev.ProcessedDate >= dn.ProcessedDate THEN ev.Outcome ELSE dn.Outcome END AS Outcome,
           CAST(NULLIF(CONCAT_WS(N' | ', CASE WHEN ev.Success = 0 AND f.EventOn = 1 THEN N'Event: ' + ISNULL(ev.ErrorMessage, N'') END,
                                         CASE WHEN dn.Success = 0 AND f.DonorOn = 1 THEN N'Donor: ' + ISNULL(dn.ErrorMessage, N'') END), N'') AS nvarchar(2100)) AS ErrorMessage,
           CASE WHEN dn.ProcessedDate IS NULL OR ev.ProcessedDate >= dn.ProcessedDate THEN ev.ProcessedDate ELSE dn.ProcessedDate END AS ProcessedDate
    FROM people AS p
    LEFT JOIN latest AS ev ON ev.EntityType = p.EntityType AND ev.Identifier = p.Identifier AND ev.ProductId = 1 AND ev.RowNum = 1
    LEFT JOIN latest AS dn ON dn.EntityType = p.EntityType AND dn.Identifier = p.Identifier AND dn.ProductId = 2 AND dn.RowNum = 1
    CROSS APPLY (SELECT CAST(ISNULL((SELECT c.IsEventEnabled FROM dbo.OrganizationCfr AS c WHERE c.OrgId = @OrgId), 0) AS bit) AS EventOn,
                        CAST(ISNULL((SELECT c.IsDonorEnabled FROM dbo.OrganizationCfr AS c WHERE c.OrgId = @OrgId), 0) AS bit) AS DonorOn) AS f
    CROSS APPLY (SELECT CAST(CASE WHEN ev.Identifier IS NULL THEN CASE WHEN f.EventOn = 1 THEN 'Yet To Sync' ELSE 'Not Enabled' END WHEN ev.Success = 1 THEN 'Success' ELSE 'Failed' END AS varchar(20)) AS EventStatus,
                        CAST(CASE WHEN dn.Identifier IS NULL THEN CASE WHEN f.DonorOn = 1 THEN 'Yet To Sync' ELSE 'Not Enabled' END WHEN dn.Success = 1 THEN 'Success' ELSE 'Failed' END AS varchar(20)) AS DonorStatus) AS s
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
    @SortDescending bit              = NULL,
    @StatusFilter   int              = NULL,
    @ProductId      tinyint          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The primary administrator: the eligible account with the lowest UserId (one row or none).
    DECLARE @AdminId int = (SELECT TOP (1) e.UserId FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e ORDER BY e.UserId);

    IF @ActionId = 1        -- status
    BEGIN
        SELECT CAST(CASE WHEN ISNULL(c.IsEventEnabled, 0) = 1 OR ISNULL(c.IsDonorEnabled, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsEnabled,
               CAST(ISNULL(c.IsEventEnabled, 0) AS bit) AS IsEventEnabled,
               CAST(ISNULL(c.IsDonorEnabled, 0) AS bit) AS IsDonorEnabled,
               m.EventMigrated,
               m.DonorMigrated,
               -- Migrated = at least one product is enabled and every enabled product accepted the organisation row; a push of the former single product (ProductId NULL) does not count.
               CAST(CASE WHEN (ISNULL(c.IsEventEnabled, 0) = 1 OR ISNULL(c.IsDonorEnabled, 0) = 1)
                          AND (ISNULL(c.IsEventEnabled, 0) = 0 OR m.EventMigrated = 1)
                          AND (ISNULL(c.IsDonorEnabled, 0) = 0 OR m.DonorMigrated = 1) THEN 1 ELSE 0 END AS bit) AS HasBeenMigrated,
               CAST(CASE WHEN @AdminId IS NULL THEN 0 ELSE 1 END AS bit) AS HasPrimaryAdmin,
               (SELECT LTRIM(RTRIM(CONCAT(e.FirstName, N' ', e.LastName))) FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminName,
               (SELECT e.Email FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminEmail,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Success') AS SyncedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Failed') AS FailedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Yet To Sync') AS YetToSyncCount
        FROM dbo.Organizations AS o
        LEFT JOIN dbo.OrganizationCfr AS c ON c.OrgId = o.OrganizationId
        CROSS APPLY (SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = @OrganizationId AND a.EntityType = 'Organization' AND a.Success = 1 AND a.ProductId = 1) THEN 1 ELSE 0 END AS bit) AS EventMigrated,
                            CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = @OrganizationId AND a.EntityType = 'Organization' AND a.Success = 1 AND a.ProductId = 2) THEN 1 ELSE 0 END AS bit) AS DonorMigrated) AS m
        WHERE o.OrganizationId = @OrganizationId;

        SELECT l.EntityType, l.Identifier, l.ProductId, l.DisplayName, l.Success, l.Outcome, l.ErrorMessage, l.ProcessedDate
        FROM (SELECT a.EntityType, a.Identifier, a.ProductId, a.DisplayName, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
                     ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier, a.ProductId ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
              FROM dbo.CfrSyncAudit AS a
              WHERE a.OrgId = @OrganizationId AND a.ProductId IN (1, 2)
                AND ((a.EntityType = 'Organization' AND a.Identifier = CAST(@OrganizationId AS varchar(50))) OR (a.EntityType = 'User' AND a.Identifier = CAST(@AdminId AS varchar(50))))) AS l
        WHERE l.RowNum = 1
        ORDER BY CASE WHEN l.EntityType = 'Organization' THEN 0 ELSE 1 END, l.ProductId;
    END
    ELSE IF @ActionId = 2   -- set enabled (one product, or both when @ProductId is NULL)
    BEGIN
        IF @ProductId IS NOT NULL AND @ProductId NOT IN (1, 2)
            THROW 50002, 'Unknown ProductId.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrganizationId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @Event bit = ISNULL((SELECT c.IsEventEnabled FROM dbo.OrganizationCfr AS c WHERE c.OrgId = @OrganizationId), 0);
        DECLARE @Donor bit = ISNULL((SELECT c.IsDonorEnabled FROM dbo.OrganizationCfr AS c WHERE c.OrgId = @OrganizationId), 0);

        -- Turning a product off is ignored once that product accepted the organisation row.
        IF (@ProductId IS NULL OR @ProductId = 1)
           AND NOT (@IsEnabled = 0 AND EXISTS (SELECT 1 FROM dbo.CfrSyncAudit WHERE OrgId = @OrganizationId AND EntityType = 'Organization' AND Success = 1 AND ProductId = 1))
            SET @Event = @IsEnabled;

        IF (@ProductId IS NULL OR @ProductId = 2)
           AND NOT (@IsEnabled = 0 AND EXISTS (SELECT 1 FROM dbo.CfrSyncAudit WHERE OrgId = @OrganizationId AND EntityType = 'Organization' AND Success = 1 AND ProductId = 2))
            SET @Donor = @IsEnabled;

        DECLARE @Any bit = CASE WHEN @Event = 1 OR @Donor = 1 THEN 1 ELSE 0 END;

        UPDATE dbo.OrganizationCfr SET IsEnabled = @Any, IsEventEnabled = @Event, IsDonorEnabled = @Donor, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE OrgId = @OrganizationId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.OrganizationCfr (OrgId, IsEnabled, IsEventEnabled, IsDonorEnabled, UpdatedBy) VALUES (@OrganizationId, @Any, @Event, @Donor, @UserId);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- source data of a push
    BEGIN
        SELECT o.OrganizationId AS OrganizationId, o.OrganizationName AS OrganizationName, o.OrgState AS OrgState, o.OrgCountry AS OrgCountry,
               o.OrgAddress AS OrgAddress, o.OrgCity AS OrgCity, o.OrgPostalCode AS OrgPostalCode, o.OrgMainPhone AS OrgMainPhone,
               NULLIF(LTRIM(RTRIM(o.SchoolEMail)), N'') AS OrganizationEmail, CAST(NULL AS nvarchar(255)) AS SiteUrl
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;

        -- The status of every user once (enabled products only decide Status), so the batch below reads it by key.
        SELECT r.Identifier, r.Status, r.EventStatus, r.DonorStatus
        INTO #UserStatus
        FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r
        WHERE r.EntityType = 'User';

        SELECT TOP (ISNULL(@BatchSize, 1)) e.UserId, @OrganizationId AS OrganizationId, e.FirstName, e.LastName, e.Email AS LoginEmail,
               CAST(CASE WHEN e.UserId = @AdminId THEN 1 ELSE 0 END AS bit) AS IsPrimaryAdmin,
               dbo.fn_PasswordDecrypt(u.PasswordEncrypted) AS Password,
               CAST(CASE WHEN s.EventStatus = 'Success' THEN 1 ELSE 0 END AS bit) AS EventSynced,
               CAST(CASE WHEN s.DonorStatus = 'Success' THEN 1 ELSE 0 END AS bit) AS DonorSynced
        FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e
        INNER JOIN dbo.UserDetails AS u ON u.UserId = e.UserId
        LEFT JOIN #UserStatus AS s ON s.Identifier = CAST(e.UserId AS varchar(50))
        WHERE (@TargetUserId IS NOT NULL AND e.UserId = @TargetUserId)
           OR (@TargetUserId IS NULL AND @PrimaryOnly = 1 AND e.UserId = @AdminId)
           OR (@TargetUserId IS NULL AND ISNULL(@PrimaryOnly, 0) = 0 AND ISNULL(s.Status, 'Yet To Sync') <> 'Success')
        ORDER BY e.UserId;
    END
    ELSE IF @ActionId = 4   -- write one audit row
    BEGIN
        -- NULL is still accepted so a service that is not yet updated keeps writing its (single-product) audit; such a row never counts for the status.
        IF @ProductId IS NOT NULL AND @ProductId NOT IN (1, 2)
            THROW 50002, 'Unknown ProductId.', 1;

        INSERT INTO dbo.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, ProductId, DisplayName, Success, Outcome, ErrorMessage)
        VALUES (@RunId, @EntityType, @OrganizationId, @Identifier, @ProductId, LEFT(@DisplayName, 255), @Success, LEFT(@Outcome, 20), LEFT(@ErrorMessage, 1000));

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- list: one page of the organisation and its users with the status of each
    BEGIN
        DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                              ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Descending bit = ISNULL(@SortDescending, 0);
        DECLARE @StatusText varchar(20) = CASE @StatusFilter WHEN 1 THEN 'Success' WHEN 2 THEN 'Failed' WHEN 3 THEN 'Yet To Sync' END;

        SELECT r.EntityType, r.Identifier, r.DisplayName, r.Email, r.Status, r.EventStatus, r.DonorStatus, r.Outcome, r.ErrorMessage, r.ProcessedDate
        FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r
        WHERE (@Pattern IS NULL OR r.EntityType LIKE @Pattern OR r.DisplayName LIKE @Pattern OR r.Email LIKE @Pattern OR r.Status LIKE @Pattern OR CONVERT(nvarchar(10), r.ProcessedDate, 101) LIKE @Pattern OR r.ErrorMessage LIKE @Pattern) AND (@StatusFilter IS NULL OR r.Status = @StatusText)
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
        WHERE (@Pattern IS NULL OR r.EntityType LIKE @Pattern OR r.DisplayName LIKE @Pattern OR r.Email LIKE @Pattern OR r.Status LIKE @Pattern OR CONVERT(nvarchar(10), r.ProcessedDate, 101) LIKE @Pattern OR r.ErrorMessage LIKE @Pattern) AND (@StatusFilter IS NULL OR r.Status = @StatusText);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
