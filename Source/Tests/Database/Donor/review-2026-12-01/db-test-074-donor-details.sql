-- Row-level check of script 074 (Donor Details review of 2026-12-01: role on Add Donor, activate / deactivate, inactive members listed, the
-- import country), inside one transaction that is rolled back (nothing stays). Uses organisation 1040 (Admin 1396, demo donor 1638) and
-- fictional e-mails of e2e.catholicconnect.local. Run: sqlcmd -C -I -b -d optionccom_ed -i db-test-074-donor-details.sql
-- Each check returns one row: CHECK <name> PASS or FAIL.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Org int = 1040, @Admin int = 1396, @Donor int = 1638;
DECLARE @Access Donor.DonorAccessList, @Rows Donor.DonorImportRow;
DECLARE @o TABLE (Outcome int, UserId int);
DECLARE @ic TABLE (Outcome int, CreatedCount int, JoinedCount int, SkippedCount int);
DECLARE @NewId int, @Country int = (SELECT TOP (1) ID FROM dbo.Countries WHERE IsEnabled = 1 ORDER BY ID);

BEGIN TRANSACTION;

-- 14: deactivate, list shows the member as inactive, activate again
INSERT @o EXEC Donor.usp_Donor_Manage @ActionId = 14, @OrgId = @Org, @UserId = @Admin, @DonorId = @Donor, @IsActive = 0, @AccessList = @Access;
SELECT 'CHECK deactivate-done ' + CASE WHEN (SELECT Outcome FROM @o) = 1 THEN 'PASS' ELSE 'FAIL' END; DELETE @o;

-- the list (two result sets, so it is not captured here): its first result set has IsActive, and no IsDMSAccess filter is left
SELECT 'CHECK list-has-isactive ' + CASE WHEN EXISTS (SELECT 1 FROM sys.dm_exec_describe_first_result_set_for_object(OBJECT_ID(N'Donor.usp_Donor_Manage'), 0) WHERE name = N'IsActive') OR CHARINDEX(N'AS bit) AS IsActive', OBJECT_DEFINITION(OBJECT_ID(N'Donor.usp_Donor_Manage'))) > 0 THEN 'PASS' ELSE 'FAIL' END;
SELECT 'CHECK list-no-access-filter ' + CASE WHEN CHARINDEX(N'm.IsDMSAccess = 1 AND m.RoleId IN (2, 3)', OBJECT_DEFINITION(OBJECT_ID(N'Donor.usp_Donor_Manage'))) = 0 THEN 'PASS' ELSE 'FAIL' END;

SELECT 'CHECK sign-in-blocked ' + CASE WHEN NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@Org) AS m WHERE m.UserId = @Donor AND m.IsDMSAccess = 1) THEN 'PASS' ELSE 'FAIL' END;

INSERT @o EXEC Donor.usp_Donor_Manage @ActionId = 14, @OrgId = @Org, @UserId = @Admin, @DonorId = @Donor, @IsActive = 1, @AccessList = @Access;
SELECT 'CHECK activate-done ' + CASE WHEN (SELECT Outcome FROM @o) = 1 AND EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@Org) AS m WHERE m.UserId = @Donor AND m.IsDMSAccess = 1) THEN 'PASS' ELSE 'FAIL' END; DELETE @o;

INSERT @o EXEC Donor.usp_Donor_Manage @ActionId = 14, @OrgId = @Org, @UserId = @Admin, @DonorId = @Admin, @IsActive = 0, @AccessList = @Access;
SELECT 'CHECK admin-refused ' + CASE WHEN (SELECT Outcome FROM @o) = 7 THEN 'PASS' ELSE 'FAIL' END; DELETE @o;

INSERT @o EXEC Donor.usp_Donor_Manage @ActionId = 14, @OrgId = @Org, @UserId = @Admin, @DonorId = 2147483000, @IsActive = 0, @AccessList = @Access;
SELECT 'CHECK not-member ' + CASE WHEN (SELECT Outcome FROM @o) = 2 THEN 'PASS' ELSE 'FAIL' END; DELETE @o;

-- 1: the role chosen on Add Donor
INSERT @o EXEC Donor.usp_Donor_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @RoleId = 2, @FirstName = 'Review', @LastName = 'Admin',
     @Email = 'review074-admin@e2e.catholicconnect.local', @PhoneNumber = '5551234567', @Password = N'N3w!Password', @AccessList = @Access;
SELECT @NewId = UserId FROM @o;
SELECT 'CHECK create-admin ' + CASE WHEN (SELECT Outcome FROM @o) = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @NewId AND DMSRoleId = 2 AND IsDMSRoleChanged = 1) THEN 'PASS' ELSE 'FAIL' END; DELETE @o;

INSERT @o EXEC Donor.usp_Donor_Manage @ActionId = 1, @OrgId = @Org, @UserId = @Admin, @FirstName = 'Review', @LastName = 'Donor',
     @Email = 'review074-donor@e2e.catholicconnect.local', @PhoneNumber = '5551234567', @Password = N'N3w!Password', @AccessList = @Access;
SELECT @NewId = UserId FROM @o;
SELECT 'CHECK create-default-donor ' + CASE WHEN (SELECT Outcome FROM @o) = 1 AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @NewId AND DMSRoleId = 3 AND IsDMSRoleChanged = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @o;

-- import commit: the country of the row
INSERT @Rows (FirstName, LastName, Gender, Email, DateOfBirth, PhoneNumber, CountryId)
VALUES ('Review', 'Import', 2, 'review074-import@e2e.catholicconnect.local', '1990-01-02', '5551234567', @Country),
       ('Review', 'NoCountry', 1, 'review074-nocountry@e2e.catholicconnect.local', '1990-01-02', '5551234567', NULL);
INSERT @ic EXEC Donor.usp_DonorImport_Manage @ActionId = 2, @OrgId = @Org, @UserId = @Admin, @Rows = @Rows;
SELECT 'CHECK import-created ' + CASE WHEN (SELECT CreatedCount FROM @ic) = 2 THEN 'PASS' ELSE 'FAIL' END;
SELECT 'CHECK import-country ' + CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = 'review074-import@e2e.catholicconnect.local' AND PhysicalCountry = @Country AND MailingCountry = @Country) THEN 'PASS' ELSE 'FAIL' END;
SELECT 'CHECK import-no-country ' + CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = 'review074-nocountry@e2e.catholicconnect.local' AND PhysicalCountry IS NULL) THEN 'PASS' ELSE 'FAIL' END;

-- unknown ActionId
BEGIN TRY
    EXEC Donor.usp_Donor_Manage @ActionId = 15, @OrgId = @Org, @UserId = @Admin, @AccessList = @Access;
    SELECT 'CHECK unknown-action FAIL';
END TRY
BEGIN CATCH
    SELECT 'CHECK unknown-action ' + CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS' ELSE 'FAIL' END;
END CATCH

IF @@TRANCOUNT > 0
    ROLLBACK TRANSACTION;
