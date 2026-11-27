-- Check of Donor.usp_CfrSync_Manage (script 039) on optionccom_ed. Everything runs in one transaction that is rolled back; nothing is kept.
-- Run: sqlcmd -C -I -b -S <server> -d optionccom_ed -U <login> -i db-test-cfr-sync.sql   (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @Org int = (SELECT TOP (1) u.OrgId FROM dbo.UserDetails AS u
                    WHERE EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = u.OrgId) AND u.DMSRoleId = 2 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL) AND NULLIF(LTRIM(RTRIM(u.Email)), N'') IS NOT NULL
                    ORDER BY u.OrgId);
DECLARE @Run uniqueidentifier = NEWID();
DECLARE @Idr varchar(50) = CAST(@Org AS varchar(50));
DECLARE @r TABLE (Result int);

PRINT 'org under test = ' + CAST(@Org AS varchar(20));

PRINT '1 status before: IsEnabled 0, HasBeenMigrated 0, HasPrimaryAdmin 1 (a Donor Admin), no audit rows';
EXEC Donor.usp_CfrSync_Manage @ActionId = 1, @OrganizationId = @Org;

PRINT '2 set enabled = 1 -> Result 1';
INSERT @r EXEC Donor.usp_CfrSync_Manage @ActionId = 2, @OrganizationId = @Org, @UserId = 1, @IsEnabled = 1;
SELECT * FROM @r; DELETE @r;

PRINT '2 organization that does not exist -> Result -1';
INSERT @r EXEC Donor.usp_CfrSync_Manage @ActionId = 2, @OrganizationId = -5, @UserId = 1, @IsEnabled = 1;
SELECT * FROM @r; DELETE @r;

PRINT '3 source: one organization row and one Admin account row';
EXEC Donor.usp_CfrSync_Manage @ActionId = 3, @OrganizationId = @Org;

PRINT '4 audit: a failed then a successful Organization row';
INSERT @r EXEC Donor.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Idr, @DisplayName = N'Test', @Success = 0, @ErrorMessage = N'HTTP 500';
INSERT @r EXEC Donor.usp_CfrSync_Manage @ActionId = 4, @OrganizationId = @Org, @RunId = @Run, @EntityType = 'Organization', @Identifier = @Idr, @DisplayName = N'Test', @Success = 1, @Outcome = 'Created';
SELECT * FROM @r; DELETE @r;

PRINT '1 status after: HasBeenMigrated 1 and the latest Organization audit row is the success';
EXEC Donor.usp_CfrSync_Manage @ActionId = 1, @OrganizationId = @Org;

PRINT '2 turning it off is ignored once migrated: IsEnabled stays 1';
INSERT @r EXEC Donor.usp_CfrSync_Manage @ActionId = 2, @OrganizationId = @Org, @UserId = 1, @IsEnabled = 0;
SELECT * FROM @r; DELETE @r;
SELECT IsEnabled FROM Donor.OrganizationCfr WHERE OrgId = @Org;

PRINT 'unknown ActionId -> error 50001';
BEGIN TRY
    EXEC Donor.usp_CfrSync_Manage @ActionId = 99;
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS ErrorNumber, ERROR_MESSAGE() AS ErrorMessage;
END CATCH

ROLLBACK TRANSACTION;
