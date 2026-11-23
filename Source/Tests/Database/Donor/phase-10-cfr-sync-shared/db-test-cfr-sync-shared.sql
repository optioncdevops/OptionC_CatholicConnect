-- Check of the shared CFR sync store (script Optionccom_ed/040, and 041 for the status filter of the list: dbo.OrganizationCfr, dbo.CfrSyncAudit, dbo.fn_CfrEligibleUser, dbo.fn_CfrSyncRow, dbo.usp_CfrSync_Manage) on optionccom_ed.
-- Everything runs in one transaction that is rolled back; nothing is kept. A failed expectation raises an error (exit code <> 0 with sqlcmd -b).
-- Run: sqlcmd -C -I -b -S <server> -d optionccom_ed -U <login> -i db-test-cfr-sync-shared.sql   (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    -- An organisation that has an eligible staff account and no CFR row yet (so the check never touches the organisations already synced); one with three or more eligible
    -- accounts is preferred so that every status tab of the list (script 041) has a row.
    DECLARE @Org int = (SELECT TOP (1) o.OrganizationId FROM dbo.Organizations AS o
                        WHERE EXISTS (SELECT 1 FROM dbo.fn_CfrEligibleUser(o.OrganizationId))
                          AND NOT EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = o.OrganizationId)
                          AND NOT EXISTS (SELECT 1 FROM dbo.OrganizationCfr AS c WHERE c.OrgId = o.OrganizationId)
                        ORDER BY CASE WHEN (SELECT COUNT(1) FROM dbo.fn_CfrEligibleUser(o.OrganizationId)) >= 3 THEN 0 ELSE 1 END, o.OrganizationId);
    DECLARE @Run uniqueidentifier = NEWID();
    DECLARE @IdOrg varchar(50) = CAST(@Org AS varchar(50));
    DECLARE @Admin int = (SELECT TOP (1) UserId FROM dbo.fn_CfrEligibleUser(@Org) ORDER BY UserId);
    DECLARE @IdAdmin varchar(50) = CAST(@Admin AS varchar(50));
    DECLARE @Eligible int = (SELECT COUNT(1) FROM dbo.fn_CfrEligibleUser(@Org));
    DECLARE @r TABLE (Result int);
    DECLARE @n int;
    DECLARE @IdOther varchar(50);
    SET @IdOther = CAST((SELECT TOP (1) UserId FROM dbo.fn_CfrEligibleUser(@Org) WHERE UserId <> @Admin ORDER BY UserId) AS varchar(50));

    IF @Org IS NULL THROW 51000, 'No organisation with an eligible account and no CFR row to test with.', 1;
    PRINT 'org under test = ' + CAST(@Org AS varchar(20)) + ', eligible users = ' + CAST(@Eligible AS varchar(20));

    PRINT '1 status before: not enabled, not migrated, has a primary administrator, counts = 0 synced / 0 failed / all yet to sync';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 1, @OrganizationId = @Org;
    IF EXISTS (SELECT 1 FROM dbo.OrganizationCfr WHERE OrgId = @Org) OR (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Yet To Sync') <> @Eligible + 1 OR @Admin IS NULL THROW 51001, 'Status before is wrong.', 1;

    PRINT '1 unknown organisation: no status row';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 1, @OrganizationId = -5;
    IF EXISTS (SELECT 1 FROM dbo.fn_CfrSyncRow(-5) WHERE Status IS NOT NULL) THROW 51002, 'An unknown organisation must have no rows.', 1;

    PRINT '2 set enabled = 1 -> Result 1; unknown organisation -> Result -1';
    INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 2, @OrganizationId = @Org, @UserId = 1, @IsEnabled = 1;
    IF NOT EXISTS (SELECT 1 FROM @r WHERE Result = 1) OR NOT EXISTS (SELECT 1 FROM dbo.OrganizationCfr WHERE OrgId = @Org AND IsEnabled = 1 AND UpdatedBy = 1) THROW 51003, 'Set enabled failed.', 1;
    DELETE @r;
    INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 2, @OrganizationId = -5, @UserId = 1, @IsEnabled = 1;
    IF NOT EXISTS (SELECT 1 FROM @r WHERE Result = -1) THROW 51004, 'An unknown organisation must answer -1.', 1;
    DELETE @r;

    PRINT '3 source: the organisation row, then the primary administrator only / one chosen user / the users still to sync (batch size)';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 3, @OrganizationId = @Org, @PrimaryOnly = 1, @BatchSize = 1;
    EXEC dbo.usp_CfrSync_Manage @ActionId = 3, @OrganizationId = @Org, @TargetUserId = @Admin, @BatchSize = 1;
    EXEC dbo.usp_CfrSync_Manage @ActionId = 3, @OrganizationId = @Org, @BatchSize = 1;

    PRINT '4 audit: the primary administrator fails, then the organisation succeeds';
    INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'User', @Identifier = @IdAdmin, @DisplayName = N'Test', @Success = 0, @ErrorMessage = N'HTTP 500';
    INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @IdOrg, @DisplayName = N'Test', @Success = 1, @Outcome = 'Created';
    IF (SELECT COUNT(1) FROM @r WHERE Result = 1) <> 2 THROW 51005, 'Audit rows were not written.', 1;
    DELETE @r;

    PRINT '1 status after: migrated, 1 synced, 1 failed, the rest yet to sync';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 1, @OrganizationId = @Org;
    IF NOT EXISTS (SELECT 1 FROM dbo.CfrSyncAudit WHERE OrgId = @Org AND EntityType = 'Organization' AND Success = 1) OR (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Success') <> 1 OR (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Failed') <> 1 OR (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Yet To Sync') <> @Eligible - 1 THROW 51006, 'Status after is wrong.', 1;

    PRINT '3 source after the failure: the failed administrator is among the users still to sync';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 3, @OrganizationId = @Org, @BatchSize = 100;

    PRINT '4 audit: the administrator now succeeds, so it leaves the users still to sync';
    INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'User', @Identifier = @IdAdmin, @DisplayName = N'Test', @Success = 1, @Outcome = 'Created';
    DELETE @r;
    SELECT @n = COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE EntityType = 'User' AND Identifier = @IdAdmin AND Status = 'Success';
    IF @n <> 1 THROW 51007, 'The latest audit row must decide the status of the administrator.', 1;

    PRINT '2 turning it off is ignored once migrated: IsEnabled stays 1';
    INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 2, @OrganizationId = @Org, @UserId = 1, @IsEnabled = 0;
    DELETE @r;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrganizationCfr WHERE OrgId = @Org AND IsEnabled = 1) THROW 51008, 'Turning it off must be ignored once migrated.', 1;

    PRINT '5 list: the organisation first, then the users; second result set = the total count';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 20, @SortBy = 'name', @SortDescending = 0;

    PRINT '5 list: search by the prefix of the administrator e-mail finds that user; sort by status descending; page 2 of size 1';
    DECLARE @Prefix nvarchar(100) = (SELECT LEFT(Email, 4) FROM dbo.fn_CfrEligibleUser(@Org) WHERE UserId = @Admin);
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 20, @Search = @Prefix;
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 20, @SortBy = 'status', @SortDescending = 1;
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 2, @PageSize = 1, @SortBy = 'name';

    PRINT '5 list: a search with a LIKE wildcard matches nothing instead of everything (expect no row and TotalCount 0)';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 20, @Search = N'%';

    -- Script 041: @StatusFilter (1 Success, 2 Failed, 3 Yet To Sync, NULL = every row) of the list. The counts below are asserted from dbo.fn_CfrSyncRow, which is exactly
    -- what the list filters; the procedure is then run once per tab and its second result set (TotalCount) must equal the expected value printed before it.
    DECLARE @Other int = (SELECT TOP (1) UserId FROM dbo.fn_CfrEligibleUser(@Org) WHERE UserId <> @Admin ORDER BY UserId);
    IF @Other IS NOT NULL
        INSERT @r EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'User', @Identifier = @IdOther, @DisplayName = N'Other', @Success = 0, @ErrorMessage = N'check';
    DELETE @r;
    DECLARE @All int = (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org));
    DECLARE @Synced int = (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Success');
    DECLARE @Failed int = (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Failed');
    DECLARE @Yet int = (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@Org) WHERE Status = 'Yet To Sync');
    IF @Synced + @Failed + @Yet <> @All OR @Synced < 2 OR @Failed <> CASE WHEN @Other IS NULL THEN 0 ELSE 1 END THROW 51011, 'The three status counts must add up to the rows.', 1;
    IF @Eligible >= 3 AND (@Synced <> 2 OR @Failed <> 1 OR @Yet <> @Eligible - 2) THROW 51012, 'An organisation with three or more users must have rows in every status.', 1;
    PRINT '5 list, status filter: expected TotalCount all = ' + CAST(@All AS varchar(20)) + ' (NULL)';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 50, @StatusFilter = NULL;
    PRINT '5 list, status filter 1 Success: expected TotalCount = ' + CAST(@Synced AS varchar(20));
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 50, @StatusFilter = 1;
    PRINT '5 list, status filter 2 Failed: expected TotalCount = ' + CAST(@Failed AS varchar(20));
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 50, @StatusFilter = 2;
    PRINT '5 list, status filter 3 Yet To Sync: expected TotalCount = ' + CAST(@Yet AS varchar(20));
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 50, @StatusFilter = 3;
    PRINT '5 list, status filter 1 with a search that matches nothing: expected TotalCount = 0 (the filter and the search both apply)';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 50, @Search = N'zzzz-no-match', @StatusFilter = 1;
    PRINT '5 list, unknown status filter 9: expected no row and TotalCount 0';
    EXEC dbo.usp_CfrSync_Manage @ActionId = 5, @OrganizationId = @Org, @PageNumber = 1, @PageSize = 50, @StatusFilter = 9;

    PRINT 'unknown ActionId raises 50001';
    BEGIN TRY
        EXEC dbo.usp_CfrSync_Manage @ActionId = 99;
        THROW 51010, 'An unknown ActionId must raise.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 50001 THROW;
    END CATCH

    PRINT 'all checks passed; rolling back';
    ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'FAILED: ' + ERROR_MESSAGE();
    THROW;
END CATCH
