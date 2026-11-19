-- Check of script 033 (Event Access of an organisation; written as 023 on the Event team's branch, renumbered at the 2026-11-19 merge), Donor.usp_Organization_Manage in optionccom_ed. Everything runs inside one transaction
-- that is rolled back at the end, so no row stays. Run: sqlcmd -C -I -b -d optionccom_ed -i db-test-organization-event-access.sql
-- Every check prints PASS or FAIL; the script ends with the number of FAILs and the rows left behind (both must be 0).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Fails int = 0, @Today date = CAST(GETDATE() AS date), @OrgOn int, @OrgOff int, @Email varchar(50) = 'zz-eventaccess-test-on@example.invalid', @Email2 varchar(50) = 'zz-eventaccess-test-off@example.invalid';
DECLARE @State varchar(50) = (SELECT TOP (1) StateAbbr FROM dbo.States_Full WHERE IsState = 1 ORDER BY ID);
DECLARE @Country varchar(50) = (SELECT TOP (1) Country FROM dbo.Countries WHERE IsEnabled = 1 ORDER BY ID);
DECLARE @Start date = @Today, @End date = DATEADD(YEAR, 1, @Today);
DECLARE @R TABLE (Outcome int, OrganizationId int);

-- 1 create with Event Access on
INSERT INTO @R EXEC Donor.usp_Organization_Manage @ActionId = 1, @UserId = -1, @OrganizationName = 'ZZ Event Access On', @Address = 'x', @City = 'x', @State = @State, @ZipCode = '12345',
    @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000000', @Email = @Email, @IsDMSAccess = 1, @IsEMSAccess = 1, @DMSStartDate = @Start, @DMSEndDate = @End, @Password = N'Zz!Test12345';
SELECT @OrgOn = OrganizationId FROM @R WHERE Outcome = 1; DELETE FROM @R;

IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrgOn AND IsEMSAccess = 1 AND IsDMSAccess = 1) PRINT 'PASS create on: organisation IsEMSAccess = 1'; ELSE BEGIN PRINT 'FAIL create on: organisation'; SET @Fails += 1; END
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE OrgId = @OrgOn AND Email = @Email AND IsEMSAccess = 1 AND EMSRoleId = 2 AND IsDMSAccess = 1 AND DMSRoleId = 2) PRINT 'PASS create on: first Admin has EMS 1 / 2 and DMS 1 / 2'; ELSE BEGIN PRINT 'FAIL create on: admin'; SET @Fails += 1; END

IF EXISTS (SELECT 1 FROM Event.fn_UserMembership((SELECT UserId FROM dbo.UserDetails WHERE Email = @Email), @Today) WHERE OrgId = @OrgOn AND IsActive = 1) PRINT 'PASS create on: the Event app membership (script 104) is active'; ELSE BEGIN PRINT 'FAIL create on: Event membership'; SET @Fails += 1; END

-- 2 create with Event Access off (the default)
INSERT INTO @R EXEC Donor.usp_Organization_Manage @ActionId = 1, @UserId = -1, @OrganizationName = 'ZZ Event Access Off', @Address = 'x', @City = 'x', @State = @State, @ZipCode = '12345',
    @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000000', @Email = @Email2, @IsDMSAccess = 1, @DMSStartDate = @Start, @DMSEndDate = @End, @Password = N'Zz!Test12345';
SELECT @OrgOff = OrganizationId FROM @R WHERE Outcome = 1; DELETE FROM @R;

IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrgOff AND IsEMSAccess = 0) AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE OrgId = @OrgOff AND ISNULL(IsEMSAccess, 0) = 0 AND ISNULL(EMSRoleId, 0) = 0 AND DMSRoleId = 2)
    PRINT 'PASS create off: no Event licence and no Event Manager'; ELSE BEGIN PRINT 'FAIL create off'; SET @Fails += 1; END

-- 3 edit: switch ON gives the Admin EMS 1 / 2
INSERT INTO @R EXEC Donor.usp_Organization_Manage @ActionId = 2, @UserId = -1, @OrganizationId = @OrgOff, @OrganizationName = 'ZZ Event Access Off', @Address = 'x', @City = 'x', @State = @State, @ZipCode = '12345',
    @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000000', @IsDMSAccess = 1, @IsEMSAccess = 1, @DMSStartDate = @Start, @DMSEndDate = @End;
DELETE FROM @R;
IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrgOff AND IsEMSAccess = 1) AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE OrgId = @OrgOff AND IsEMSAccess = 1 AND EMSRoleId = 2 AND DMSRoleId = 2)
    PRINT 'PASS edit on: organisation flag and Admin EMS 1 / 2'; ELSE BEGIN PRINT 'FAIL edit on'; SET @Fails += 1; END

-- 4 edit: switch OFF clears only the organisation flag
INSERT INTO @R EXEC Donor.usp_Organization_Manage @ActionId = 2, @UserId = -1, @OrganizationId = @OrgOff, @OrganizationName = 'ZZ Event Access Off', @Address = 'x', @City = 'x', @State = @State, @ZipCode = '12345',
    @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000000', @IsDMSAccess = 1, @IsEMSAccess = 0, @DMSStartDate = @Start, @DMSEndDate = @End;
DELETE FROM @R;
IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrgOff AND IsEMSAccess = 0) AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE OrgId = @OrgOff AND IsEMSAccess = 1 AND EMSRoleId = 2)
    PRINT 'PASS edit off: organisation flag cleared, the Admin flags are kept'; ELSE BEGIN PRINT 'FAIL edit off'; SET @Fails += 1; END

-- 5 get returns the flag
DECLARE @Get TABLE (OrganizationId int, OrganizationName varchar(250), Address varchar(300), City varchar(100), State varchar(50), ZipCode varchar(20), Country varchar(50), PhoneNumber varchar(20), Fax varchar(20), Email varchar(50), IsDmsAccess bit, IsEventAccess bit, DmsStartDate datetime, DmsEndDate datetime, HasLogo bit, FileName varchar(100));
INSERT INTO @Get EXEC Donor.usp_Organization_Manage @ActionId = 4, @OrganizationId = @OrgOn;
IF EXISTS (SELECT 1 FROM @Get WHERE IsEventAccess = 1) PRINT 'PASS get returns IsEventAccess'; ELSE BEGIN PRINT 'FAIL get'; SET @Fails += 1; END

-- 6 access rights: ON for OrgOff through ActionId 7 turns the Admin on again after the test flags are cleared
UPDATE dbo.UserDetails SET IsEMSAccess = 0, EMSRoleId = 0 WHERE OrgId = @OrgOff;
DECLARE @List Donor.OrganizationAccessRightList;
INSERT INTO @List (OrganizationId, IsDMSAccess, IsEMSAccess) VALUES (@OrgOff, 1, 1);
DECLARE @Save TABLE (Outcome int, RowsAffected int);
INSERT INTO @Save EXEC Donor.usp_Organization_Manage @ActionId = 7, @AccessList = @List;
IF EXISTS (SELECT 1 FROM @Save WHERE Outcome = 1 AND RowsAffected = 1) AND EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrgOff AND IsEMSAccess = 1)
   AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE OrgId = @OrgOff AND IsEMSAccess = 1 AND EMSRoleId = 2)
    PRINT 'PASS access rights: Event switch saved and Admin turned on'; ELSE BEGIN PRINT 'FAIL access rights on'; SET @Fails += 1; END

DELETE FROM @List; INSERT INTO @List (OrganizationId, IsDMSAccess, IsEMSAccess) VALUES (@OrgOff, 1, 0);
DELETE FROM @Save; INSERT INTO @Save EXEC Donor.usp_Organization_Manage @ActionId = 7, @AccessList = @List;
IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrgOff AND IsEMSAccess = 0) AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE OrgId = @OrgOff AND IsEMSAccess = 1)
    PRINT 'PASS access rights: switching off clears only the organisation flag'; ELSE BEGIN PRINT 'FAIL access rights off'; SET @Fails += 1; END

SELECT @Fails AS Fails;
ROLLBACK TRANSACTION;
SELECT COUNT(*) AS LeftOrganizations FROM dbo.Organizations WHERE OrganizationName LIKE 'ZZ Event Access%' OR SchoolEMail LIKE 'zz-eventaccess-test-%';
SELECT COUNT(*) AS LeftUsers FROM dbo.UserDetails WHERE Email LIKE 'zz-eventaccess-test-%';
