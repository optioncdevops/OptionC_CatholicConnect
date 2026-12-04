-- Checks of Optionccom_ed/079_dbo_CfrSync_TwoProducts.sql (CFR: Event and Donor as two products). Everything runs in one transaction that is rolled back.
-- Run with sqlcmd -C -I -b -d optionccom_ed (password through SQLCMDPASSWORD). Expected lines are in the comments.
SET NOCOUNT ON;
BEGIN TRAN;

DECLARE @Org int = (SELECT TOP (1) o.OrganizationId FROM dbo.Organizations AS o WHERE EXISTS (SELECT 1 FROM dbo.fn_CfrEligibleUser(o.OrganizationId)) ORDER BY o.OrganizationId);
DECLARE @Run uniqueidentifier = NEWID(), @Id varchar(50) = CAST(@Org AS varchar(50));
DECLARE @Check TABLE (Step int IDENTITY(1, 1), Name varchar(40), Actual nvarchar(400));

-- 1. No push to either product yet in this transaction: the status reflects only real rows (an organisation not synced to both shows Yet To Sync or Failed).
INSERT @Check (Name, Actual) SELECT 'before', Status + '/' + EventStatus + '/' + DonorStatus FROM dbo.fn_CfrSyncRow(@Org) WHERE EntityType = 'Organization';

-- 2. Event accepted, Donor not pushed: combined Yet To Sync, Event Success.            expected: Yet To Sync/Success/<Donor before>
EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Id, @Success = 1, @ProductId = 1;
INSERT @Check (Name, Actual) SELECT 'event ok', Status + '/' + EventStatus + '/' + DonorStatus FROM dbo.fn_CfrSyncRow(@Org) WHERE EntityType = 'Organization';

-- 3. Donor refused: combined Failed, message names the product.                      expected: Failed/Success/Failed Donor: HTTP 500
EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Id, @Success = 0, @ErrorMessage = N'HTTP 500', @ProductId = 2;
INSERT @Check (Name, Actual) SELECT 'donor failed', Status + '/' + EventStatus + '/' + DonorStatus + ' ' + ISNULL(ErrorMessage, N'') FROM dbo.fn_CfrSyncRow(@Org) WHERE EntityType = 'Organization';

-- 4. Donor retried and accepted: combined Success, no message.                       expected: Success/Success/Success (none)
EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Id, @Success = 1, @ProductId = 2;
INSERT @Check (Name, Actual) SELECT 'both ok', Status + '/' + EventStatus + '/' + DonorStatus + ' ' + ISNULL(ErrorMessage, N'(none)') FROM dbo.fn_CfrSyncRow(@Org) WHERE EntityType = 'Organization';

-- 5. ActionId 1's HasBeenMigrated rule (ActionId 1 returns two result sets, so INSERT ... EXEC cannot read it): both products accepted the organisation.   expected: 2
INSERT @Check (Name, Actual)
SELECT 'products migrated', CAST(COUNT(DISTINCT a.ProductId) AS nvarchar(10)) FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = @Org AND a.EntityType = 'Organization' AND a.Success = 1 AND a.ProductId IN (1, 2);

-- 6. A row without a product (a service not updated yet) is accepted and ignored by the status.   expected: accepted, status unchanged Success
EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Id, @Success = 0, @ErrorMessage = N'old product';
INSERT @Check (Name, Actual) SELECT 'null product ignored', Status FROM dbo.fn_CfrSyncRow(@Org) WHERE EntityType = 'Organization';

-- 7. An unknown product is refused.                                                  expected: 50002
BEGIN TRY
    EXEC dbo.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Id, @Success = 1, @ProductId = 3;
    INSERT @Check (Name, Actual) VALUES ('product 3', N'accepted (WRONG)');
END TRY
BEGIN CATCH
    INSERT @Check (Name, Actual) VALUES ('product 3', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH

-- 8. The list returns the product columns.                                           expected: 1
INSERT @Check (Name, Actual)
SELECT 'list has product columns', CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CfrSync_Manage')) LIKE N'%r.EventStatus, r.DonorStatus%' THEN N'1' ELSE N'0' END;

SELECT Step, Name, Actual FROM @Check ORDER BY Step;
ROLLBACK;
