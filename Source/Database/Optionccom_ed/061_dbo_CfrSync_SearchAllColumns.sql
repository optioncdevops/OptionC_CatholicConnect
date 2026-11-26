-- dbo.usp_CfrSync_Manage version 2 (text of 042): the CFR Sync list of the organisation (ActionId 5) is searched on every column it shows, not only the start of the name, of the last name or of the e-mail (owner request,
-- same approach as ../2.Script/168). @Search now matches, anywhere in the text and in any case, the Type (User / Organization), Name, Email, Status (Success, Failed, Yet To Sync), the Last Synced date (MM/DD/YYYY, the UTC date
-- stored) and the Error text. The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate, together with the Status tab filter as before.
-- Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 042.
-- Cost: the list is one organisation's rows (the organisation and its eligible users, a few dozen to a few hundred), read from the inline function dbo.fn_CfrSyncRow(@OrganizationId), so a contains-match is cheap.
-- Depends on: 042_dbo_CfrSync_UserPassword.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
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
    @StatusFilter   int              = NULL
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
        INSERT INTO dbo.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage)
        VALUES (@RunId, @EntityType, @OrganizationId, @Identifier, LEFT(@DisplayName, 255), @Success, LEFT(@Outcome, 20), LEFT(@ErrorMessage, 1000));

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- list: one page of the organisation and its users with the status of each
    BEGIN
        DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                              ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Descending bit = ISNULL(@SortDescending, 0);
        DECLARE @StatusText varchar(20) = CASE @StatusFilter WHEN 1 THEN 'Success' WHEN 2 THEN 'Failed' WHEN 3 THEN 'Yet To Sync' END;

        SELECT r.EntityType, r.Identifier, r.DisplayName, r.Email, r.Status, r.Outcome, r.ErrorMessage, r.ProcessedDate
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
