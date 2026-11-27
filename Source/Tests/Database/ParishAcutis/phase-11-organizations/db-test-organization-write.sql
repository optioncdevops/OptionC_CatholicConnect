-- Phase 11 step 3, database checks of the write and option actions of ParishAcutis.usp_Organization_Manage (script Optionccom_ed/063): 1 create, 2 update, 6 access-rights
-- list, 7 save access rights, 8 form options. Everything runs inside ONE transaction that is rolled back at the end: nothing stays. Fictional data only (e-mail domain
-- e2e.catholicconnect.local, a random password made here). Run with sqlcmd -C -I -b -W -h -1 -d optionccom_ed -i db-test-organization-write.sql (password in SQLCMDPASSWORD).
-- Prints one line per case: PASS or FAIL, the case and the values compared.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Out TABLE (Outcome int, OrganizationId int);
DECLARE @Saved TABLE (Outcome int, RowsAffected int);
DECLARE @State varchar(2) = (SELECT TOP (1) StateAbbr FROM dbo.States_Full WHERE IsState = 1 ORDER BY ID);
DECLARE @Country varchar(50) = (SELECT TOP (1) Country FROM dbo.Countries WHERE IsEnabled = 1 AND ID = 1);
DECLARE @Email varchar(50) = 'e2e11-org-' + LEFT(CONVERT(varchar(36), NEWID()), 8) + '@e2e.catholicconnect.local';
DECLARE @Password nvarchar(50) = N'E2e#Org' + LEFT(CONVERT(nvarchar(36), NEWID()), 8) + N'a1';
DECLARE @Start date = CAST(GETDATE() AS date), @End date = DATEADD(YEAR, 1, CAST(GETDATE() AS date));
DECLARE @Id int, @Outcome int, @Rows int, @Text nvarchar(400);
DECLARE @List ParishAcutis.OrganizationAccessRightList;

BEGIN TRANSACTION;

-- W-1 create: outcome 1, a new organisation and its Admin account (encrypted password, Donor role 2, Event role 2), created by -1 as the legacy (script 064)
INSERT INTO @Out EXEC ParishAcutis.usp_Organization_Manage @ActionId = 1, @OrganizationName = 'E2E11 Organization', @Address = '1 Test Street', @City = 'Testville',
    @State = @State, @ZipCode = '12345', @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000001', @Email = @Email, @IsDMSAccess = 1, @IsEMSAccess = 1,
    @DMSStartDate = @Start, @DMSEndDate = @End, @Password = @Password;
SELECT @Outcome = Outcome, @Id = OrganizationId FROM @Out;
SELECT @Text = CONCAT('outcome=', @Outcome, ' id>0=', CASE WHEN @Id > 0 THEN 1 ELSE 0 END, ' org=', COUNT(*)) FROM dbo.Organizations WHERE OrganizationId = @Id AND SchoolEMail = @Email AND Dms_OrgId = @Id;
SELECT CASE WHEN @Text = 'outcome=1 id>0=1 org=1' THEN 'PASS' ELSE 'FAIL' END + '  W-1 create answers 1 and the organisation  ' + @Text;
SELECT @Text = CONCAT('accounts=', COUNT(*), ' dms=', MAX(DMSRoleId), ' ems=', MAX(EMSRoleId), ' by=', MAX(CreatedBy), ' encrypted=', MAX(CASE WHEN PasswordEncrypted IS NOT NULL THEN 1 ELSE 0 END),
                     ' matches=', MAX(CAST(dbo.fn_PasswordMatches(PasswordEncrypted, @Password) AS int)))
FROM dbo.UserDetails WHERE Email = @Email AND OrgId = @Id;
SELECT CASE WHEN @Text = 'accounts=1 dms=2 ems=2 by=-1 encrypted=1 matches=1' THEN 'PASS' ELSE 'FAIL' END + '  W-2 the first Admin: one account, Donor and Event role 2, CreatedBy -1 (legacy EDV Super Admin), password encrypted and matching  ' + @Text;

-- W-3 create again with the same e-mail: outcome 3, nothing added
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_Organization_Manage @ActionId = 1, @OrganizationName = 'E2E11 Duplicate', @Address = '1 Test Street', @City = 'Testville',
    @State = @State, @ZipCode = '12345', @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000001', @Email = @Email, @IsDMSAccess = 1, @IsEMSAccess = 0,
    @DMSStartDate = @Start, @DMSEndDate = @End, @Password = @Password;
SELECT @Text = CONCAT('outcome=', (SELECT Outcome FROM @Out), ' orgs=', COUNT(*)) FROM dbo.Organizations WHERE SchoolEMail = @Email;
SELECT CASE WHEN @Text = 'outcome=3 orgs=1' THEN 'PASS' ELSE 'FAIL' END + '  W-3 duplicate e-mail answers 3 and adds nothing  ' + @Text;

-- W-4 create with an unknown state: outcome 12
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_Organization_Manage @ActionId = 1, @OrganizationName = 'E2E11 Bad State', @Address = '1 Test Street', @City = 'Testville',
    @State = 'Q9', @ZipCode = '12345', @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000001', @Email = 'e2e11-other@e2e.catholicconnect.local', @IsDMSAccess = 1,
    @IsEMSAccess = 0, @DMSStartDate = @Start, @DMSEndDate = @End, @Password = @Password;
SELECT CASE WHEN (SELECT Outcome FROM @Out) = 12 THEN 'PASS' ELSE 'FAIL' END + '  W-4 unknown state answers 12  outcome=' + CAST((SELECT Outcome FROM @Out) AS varchar(10));

-- W-5 update: outcome 1, the columns change, the e-mail stays
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_Organization_Manage @ActionId = 2, @OrganizationId = @Id, @OrganizationName = 'E2E11 Renamed', @Address = '2 Test Street',
    @City = 'Newtown', @State = @State, @ZipCode = '54321', @Country = @Country, @PhoneNumber = '5550000002', @Fax = '5550000003', @IsDMSAccess = 1, @IsEMSAccess = 1,
    @DMSStartDate = @Start, @DMSEndDate = @End;
SELECT @Text = CONCAT('outcome=', (SELECT Outcome FROM @Out), ' ', OrganizationName, '|', OrgCity, '|', OrgPostalCode, '|', SchoolEMail) FROM dbo.Organizations WHERE OrganizationId = @Id;
SELECT CASE WHEN @Text = CONCAT('outcome=1 E2E11 Renamed|Newtown|54321|', @Email) THEN 'PASS' ELSE 'FAIL' END + '  W-5 update answers 1, changes the columns, keeps the e-mail  ' + @Text;

-- W-6 update an unknown organisation: outcome 2
DELETE FROM @Out;
INSERT INTO @Out EXEC ParishAcutis.usp_Organization_Manage @ActionId = 2, @OrganizationId = -5, @OrganizationName = 'X', @Address = 'X', @City = 'X', @State = @State,
    @ZipCode = '12345', @Country = @Country, @PhoneNumber = '5550000000', @Fax = '5550000000', @IsDMSAccess = 0, @IsEMSAccess = 0, @DMSStartDate = @Start, @DMSEndDate = @End;
SELECT CASE WHEN (SELECT Outcome FROM @Out) = 2 THEN 'PASS' ELSE 'FAIL' END + '  W-6 unknown organisation answers 2  outcome=' + CAST((SELECT Outcome FROM @Out) AS varchar(10));

-- W-7 save access rights: Donor off, Event off for the test organisation; RowsAffected 1
INSERT INTO @List (OrganizationId, IsDMSAccess, IsEMSAccess) VALUES (@Id, 0, 0);
INSERT INTO @Saved EXEC ParishAcutis.usp_Organization_Manage @ActionId = 7, @AccessList = @List;
SELECT @Text = CONCAT('outcome=', (SELECT Outcome FROM @Saved), ' rows=', (SELECT RowsAffected FROM @Saved), ' dms=', CAST(IsDMSAccess AS int), ' ems=', CAST(IsEMSAccess AS int))
FROM dbo.Organizations WHERE OrganizationId = @Id;
SELECT CASE WHEN @Text = 'outcome=1 rows=1 dms=0 ems=0' THEN 'PASS' ELSE 'FAIL' END + '  W-7 save access rights answers 1 with RowsAffected 1 and stores both flags  ' + @Text;

-- W-8 access-rights list: the test organisation is in it (licence not ended); a search on its name finds exactly it
SELECT 'W-8 access-rights list searched on the test name: expect one row E2E11 Renamed, TotalCount 1';
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 6, @PageNumber = 1, @PageSize = 5, @Search = N'E2E11 Renamed';

-- W-9 form options: states then countries, United States first
SELECT 'W-9 form options: expect states (Code = 2 letters), then countries with United States first';
EXEC ParishAcutis.usp_Organization_Manage @ActionId = 8;

-- W-12 logo (no script: the existing column dbo.Organizations.Logo, written by QueryText.OrganizationLogoSet / OrganizationLogoClear and read by OrganizationLogoGet of
-- the ParishAcutis Infrastructure project; the texts below are copied from QueryText.cs and run through sp_executesql, as Dapper sends them; copy them again when
-- QueryText.cs changes): set on the test organisation, read it back, replace it (the old name comes back to delete), remove it, remove again (outcome 2), unknown
-- organisation (outcome 2)
DECLARE @Logo TABLE (Outcome int, PreviousFileName varchar(100));
DECLARE @L1 nvarchar(200), @L2 nvarchar(200), @L3 nvarchar(200), @L4 nvarchar(200), @L5 nvarchar(200), @Read varchar(100);
DECLARE @SetLogo nvarchar(max) = N'SET NOCOUNT ON; DECLARE @Changed TABLE (PreviousFileName varchar(100) NULL); UPDATE dbo.Organizations SET Logo = @FileName, LastUpdatedDate = CAST(GETDATE() AS date) OUTPUT NULLIF(deleted.Logo, '''') INTO @Changed WHERE OrganizationId = @OrganizationId; SELECT CASE WHEN EXISTS (SELECT 1 FROM @Changed) THEN 1 ELSE 2 END AS Outcome, (SELECT TOP (1) c.PreviousFileName FROM @Changed AS c) AS PreviousFileName;';
DECLARE @ClearLogo nvarchar(max) = N'SET NOCOUNT ON; DECLARE @Changed TABLE (PreviousFileName varchar(100) NULL); UPDATE dbo.Organizations SET Logo = NULL, LastUpdatedDate = CAST(GETDATE() AS date) OUTPUT deleted.Logo INTO @Changed WHERE OrganizationId = @OrganizationId AND Logo IS NOT NULL AND Logo <> ''''; SELECT CASE WHEN EXISTS (SELECT 1 FROM @Changed) THEN 1 ELSE 2 END AS Outcome, (SELECT TOP (1) c.PreviousFileName FROM @Changed AS c) AS PreviousFileName;';
DECLARE @GetLogo nvarchar(max) = N'SELECT NULLIF(o.Logo, '''') AS Logo FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId;';
INSERT INTO @Logo EXEC sp_executesql @SetLogo, N'@OrganizationId int, @FileName varchar(100)', @Id, 'first.png';
SELECT @L1 = CONCAT(Outcome, '|', ISNULL(PreviousFileName, 'null')) FROM @Logo; DELETE FROM @Logo;
DECLARE @R TABLE (Logo varchar(100)); INSERT INTO @R EXEC sp_executesql @GetLogo, N'@OrganizationId int, @FileName varchar(100)', @Id, NULL; SELECT @Read = Logo FROM @R;
INSERT INTO @Logo EXEC sp_executesql @SetLogo, N'@OrganizationId int, @FileName varchar(100)', @Id, 'second.png';
SELECT @L2 = CONCAT(Outcome, '|', ISNULL(PreviousFileName, 'null')) FROM @Logo; DELETE FROM @Logo;
INSERT INTO @Logo EXEC sp_executesql @ClearLogo, N'@OrganizationId int, @FileName varchar(100)', @Id, NULL;
SELECT @L3 = CONCAT(Outcome, '|', ISNULL(PreviousFileName, 'null')) FROM @Logo; DELETE FROM @Logo;
INSERT INTO @Logo EXEC sp_executesql @ClearLogo, N'@OrganizationId int, @FileName varchar(100)', @Id, NULL;
SELECT @L4 = CONCAT(Outcome, '|', ISNULL(PreviousFileName, 'null')) FROM @Logo; DELETE FROM @Logo;
INSERT INTO @Logo EXEC sp_executesql @SetLogo, N'@OrganizationId int, @FileName varchar(100)', -5, 'x.png';
SELECT @L5 = CONCAT(Outcome, '|', ISNULL(PreviousFileName, 'null')) FROM @Logo;
SELECT @Text = CONCAT('set=', @L1, ' read=', @Read, ' replace=', @L2, ' remove=', @L3, ' again=', @L4, ' unknown=', @L5);
SELECT CASE WHEN @Text = 'set=1|null read=first.png replace=1|first.png remove=1|second.png again=2|null unknown=2|null' THEN 'PASS' ELSE 'FAIL' END + '  W-12 logo: set, read, replace (old name back), remove, remove again, unknown organisation  ' + @Text;

-- W-10 ActionId 3 is not used (last: a caught error dooms the transaction under XACT_ABORT, so no write may follow)
BEGIN TRY
    EXEC ParishAcutis.usp_Organization_Manage @ActionId = 3;
    SELECT 'FAIL  W-10 ActionId 3 raised nothing';
END TRY
BEGIN CATCH
    SELECT CASE WHEN ERROR_NUMBER() = 50001 THEN 'PASS' ELSE 'FAIL' END + '  W-10 ActionId 3 raises 50001  number=' + CAST(ERROR_NUMBER() AS varchar(10));
END CATCH;

IF @@TRANCOUNT > 0
    ROLLBACK TRANSACTION;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE SchoolEMail = @Email) AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @Email)
            THEN 'PASS' ELSE 'FAIL' END + '  W-11 rolled back: no test organisation or account is left';
