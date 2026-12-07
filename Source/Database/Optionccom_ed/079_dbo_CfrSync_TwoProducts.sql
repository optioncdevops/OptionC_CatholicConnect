-- CFR: Event and Donor become TWO products in CFR (owner request 2026-12-03). They still share this database and one sync: Enable CFR and Sync Users (CHMS
-- organisation form, CFR Sync tab) and the automatic push of a saved user send the organisation and the same users to BOTH products, each with its own CFR
-- client (settings CfrSync:Event and CfrSync:Donor), so CFR shows them as two products. Every push is audited per product.
--
-- Objects:
--   dbo.CfrSyncAudit        + ProductId tinyint NULL (1 = Event, 2 = Donor, the EDApp values of EDCommon; CK_dbo_CfrSyncAudit_ProductId). Rows written before this
--                           script keep NULL: they went to the former single product "EventDonor" and are ignored by the status below, so every organisation shows
--                           "Yet To Sync" until it is synced to the two products.
--                           + IX_dbo_CfrSyncAudit_Product (OrgId, EntityType, Identifier, ProductId, ProcessedDate DESC) INCLUDE (Success, Outcome, ErrorMessage, DisplayName)
--   dbo.fn_CfrSyncRow       version 2: per row also EventStatus and DonorStatus (the latest push to that product: Success / Failed / Yet To Sync); Status is the
--                           combined one: Failed when either product failed, Success when both succeeded, else Yet To Sync. Outcome is the latest product's, the
--                           ErrorMessage joins the failed products' messages ("Event: ... | Donor: ..."), ProcessedDate is the latest push of either product.
--   dbo.usp_CfrSync_Manage  version 3 (text of 061) with @ProductId tinyint:
--     1 = status        HasBeenMigrated = the Organization row succeeded in BOTH products; result set 2 = the latest Organization and primary-admin row PER PRODUCT
--                       (column ProductId), Organization first, then by product
--     2 = set enabled   unchanged (turning it off is still ignored once any Organization push succeeded)
--     3 = source        unchanged (the users whose combined status is not Success)
--     4 = audit         + @ProductId (1 or 2; any other value THROW 50002; NULL still accepted so a not-yet-updated service keeps auditing, its row never counts)
--     5 = list          + EventStatus, DonorStatus; search, the Status tab filter (on the combined Status), sorting and paging unchanged
-- Plan check: every read is one organisation's rows through the inline functions (a few dozen to a few hundred audit rows), seeks on IX_dbo_CfrSyncAudit_Product.
-- Depends on: 040, 042, 061. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed. No secrets, no personal data.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.CfrSyncAudit', N'ProductId') IS NULL
    ALTER TABLE dbo.CfrSyncAudit ADD ProductId tinyint NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.CfrSyncAudit') AND name = N'CK_dbo_CfrSyncAudit_ProductId')
    ALTER TABLE dbo.CfrSyncAudit ADD CONSTRAINT CK_dbo_CfrSyncAudit_ProductId CHECK (ProductId IS NULL OR ProductId IN (1, 2));
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CfrSyncAudit') AND name = N'IX_dbo_CfrSyncAudit_Product')
    CREATE NONCLUSTERED INDEX IX_dbo_CfrSyncAudit_Product ON dbo.CfrSyncAudit (OrgId, EntityType, Identifier, ProductId, ProcessedDate DESC) INCLUDE (Success, Outcome, ErrorMessage, DisplayName);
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
           CAST(CASE WHEN s.EventStatus = 'Failed' OR s.DonorStatus = 'Failed' THEN 'Failed'
                     WHEN s.EventStatus = 'Success' AND s.DonorStatus = 'Success' THEN 'Success'
                     ELSE 'Yet To Sync' END AS varchar(20)) AS Status,
           s.EventStatus, s.DonorStatus,
           CASE WHEN dn.ProcessedDate IS NULL OR ev.ProcessedDate >= dn.ProcessedDate THEN ev.Outcome ELSE dn.Outcome END AS Outcome,
           CAST(NULLIF(CONCAT_WS(N' | ', CASE WHEN ev.Success = 0 THEN N'Event: ' + ISNULL(ev.ErrorMessage, N'') END,
                                         CASE WHEN dn.Success = 0 THEN N'Donor: ' + ISNULL(dn.ErrorMessage, N'') END), N'') AS nvarchar(2100)) AS ErrorMessage,
           CASE WHEN dn.ProcessedDate IS NULL OR ev.ProcessedDate >= dn.ProcessedDate THEN ev.ProcessedDate ELSE dn.ProcessedDate END AS ProcessedDate
    FROM people AS p
    LEFT JOIN latest AS ev ON ev.EntityType = p.EntityType AND ev.Identifier = p.Identifier AND ev.ProductId = 1 AND ev.RowNum = 1
    LEFT JOIN latest AS dn ON dn.EntityType = p.EntityType AND dn.Identifier = p.Identifier AND dn.ProductId = 2 AND dn.RowNum = 1
    CROSS APPLY (SELECT CAST(CASE WHEN ev.Identifier IS NULL THEN 'Yet To Sync' WHEN ev.Success = 1 THEN 'Success' ELSE 'Failed' END AS varchar(20)) AS EventStatus,
                        CAST(CASE WHEN dn.Identifier IS NULL THEN 'Yet To Sync' WHEN dn.Success = 1 THEN 'Success' ELSE 'Failed' END AS varchar(20)) AS DonorStatus) AS s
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
        SELECT CAST(ISNULL(c.IsEnabled, 0) AS bit) AS IsEnabled,
               -- Migrated = the organisation was accepted by BOTH products (Event 1 and Donor 2); a push of the former single product (ProductId NULL) does not count.
               CAST(CASE WHEN (SELECT COUNT(DISTINCT a.ProductId) FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = @OrganizationId AND a.EntityType = 'Organization' AND a.Success = 1 AND a.ProductId IN (1, 2)) = 2 THEN 1 ELSE 0 END AS bit) AS HasBeenMigrated,
               CAST(CASE WHEN @AdminId IS NULL THEN 0 ELSE 1 END AS bit) AS HasPrimaryAdmin,
               (SELECT LTRIM(RTRIM(CONCAT(e.FirstName, N' ', e.LastName))) FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminName,
               (SELECT e.Email FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminEmail,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Success') AS SyncedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Failed') AS FailedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Yet To Sync') AS YetToSyncCount
        FROM dbo.Organizations AS o
        LEFT JOIN dbo.OrganizationCfr AS c ON c.OrgId = o.OrganizationId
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
               CAST(CASE WHEN e.UserId = @AdminId THEN 1 ELSE 0 END AS bit) AS IsPrimaryAdmin,
               dbo.fn_PasswordDecrypt(u.PasswordEncrypted) AS Password
        FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e
        INNER JOIN dbo.UserDetails AS u ON u.UserId = e.UserId
        WHERE (@TargetUserId IS NOT NULL AND e.UserId = @TargetUserId)
           OR (@TargetUserId IS NULL AND @PrimaryOnly = 1 AND e.UserId = @AdminId)
           OR (@TargetUserId IS NULL AND ISNULL(@PrimaryOnly, 0) = 0
               AND NOT EXISTS (SELECT 1 FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.EntityType = 'User' AND r.Identifier = CAST(e.UserId AS varchar(50)) AND r.Status = 'Success'))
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
