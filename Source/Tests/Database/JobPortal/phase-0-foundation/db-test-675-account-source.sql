-- Database test of scripts 674 and 675 (JobPortal.usp_Account_Manage ActionId 1 to 3 as re-created by 675, and JobPortal.fn_AccountCurrent), phase JP0.
-- Replaces db-test-674-account.sql once 675 is applied (674's ActionId 4 no longer exists and every result has SessionStartedAt).
-- Fictional accounts only (e-mails at example.invalid), created in ONE transaction and rolled back: nothing is left behind. Each case prints PASS or raises an
-- error naming the case (sqlcmd -b then exits 1). Needs one parish with a vicariate and one existing parishioner and family (their lookup ids are copied).
-- Run after scripts 672, 674 and 675: sqlcmd -S <server> -d <database> -C -I -b -i db-test-675-account-source.sql (the password in SQLCMDPASSWORD).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @parish int, @diocese int, @vicariate int;
SELECT TOP (1) @parish = p.Id, @diocese = p.DioceseId, @vicariate = p.VicariateId FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.VicariateId IS NOT NULL ORDER BY p.Id;
IF @parish IS NULL THROW 50100, 'Setup: no parish with a vicariate.', 1;

DECLARE @r TABLE (AccountId int, Email nvarchar(255), FirstName nvarchar(100), LastName nvarchar(100), SourceKind tinyint, SourceRoleId int, PortalRole tinyint,
                  DioceseId int, DioceseName nvarchar(400), VicariateId int, VicariateName nvarchar(400), ParishId int, ParishName nvarchar(400),
                  OrganizationId int, OrganizationName nvarchar(200), IsAdult bit, SessionStartedAt datetime2(3));
DECLARE @n int, @id int, @id2 int;

-- Fictional sign-in rows: a parish Admin, a diocese Admin, a parish Staff member, an account that is also an organization user.
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
VALUES (@diocese, @parish, N'jp0-parish-admin@example.invalid', 0x00, N'Test', N'ParishAdmin', 1, 1, 0, 0),
       (@diocese, NULL,    N'jp0-diocese-admin@example.invalid', 0x00, N'Test', N'DioceseAdmin', 1, 1, 0, 0),
       (@diocese, @parish, N'jp0-staff@example.invalid', 0x00, N'Test', N'Staff', 7, 1, 0, 0),
       (@diocese, @parish, N'jp0-two@example.invalid', 0x00, N'Test', N'Two', 7, 1, 0, 0);

-- C1 parish Admin -> Parish Poster (3), place from the parish (diocese, vicariate), adult.
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-parish-admin@example.invalid';
IF NOT EXISTS (SELECT 1 FROM @r WHERE SourceKind = 1 AND PortalRole = 3 AND ParishId = @parish AND VicariateId = @vicariate AND DioceseId = @diocese AND IsAdult = 1) OR (SELECT COUNT(1) FROM @r) <> 1
    THROW 50101, 'C1 parish Admin is not a Parish Poster with the parish place.', 1;
PRINT 'C1 PASS';

-- C2 diocese Admin -> Diocese Poster (2), no parish.
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-diocese-admin@example.invalid';
IF NOT EXISTS (SELECT 1 FROM @r WHERE PortalRole = 2 AND DioceseId = @diocese AND ParishId IS NULL AND VicariateId IS NULL) THROW 50102, 'C2 diocese Admin is not a Diocese Poster.', 1;
PRINT 'C2 PASS';

-- C3 parish Staff (role 7, not in PosterRole) -> Job Seeker (1).
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-staff@example.invalid';
IF NOT EXISTS (SELECT 1 FROM @r WHERE PortalRole = 1 AND ParishId = @parish) THROW 50103, 'C3 Staff is not a Job Seeker.', 1;
PRINT 'C3 PASS';

-- C4 one e-mail, two accounts: the parish Staff row and an organization Admin (Donor role 2) -> Organization Poster (4) first, then the seeker.
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-two@example.invalid',
     @OrganizationUsers = N'[{"SourceId":-900001,"FirstName":"Test","LastName":"Two","RoleId":2,"OrganizationId":-1,"OrganizationName":"Test Organization","IsAdult":true}]';
IF (SELECT COUNT(1) FROM @r) <> 2 OR (SELECT TOP (1) PortalRole FROM @r ORDER BY PortalRole DESC) <> 4
   OR NOT EXISTS (SELECT 1 FROM @r WHERE SourceKind = 3 AND OrganizationId = -1 AND OrganizationName = N'Test Organization' AND DioceseId IS NULL)
    THROW 50104, 'C4 two accounts of one e-mail are not both returned, Organization Poster first.', 1;
SELECT @id = MIN(AccountId), @id2 = MAX(AccountId) FROM @r;
PRINT 'C4 PASS';

-- C5 an organization Donor (role 3) -> Job Seeker; the JSON IsAdult is kept.
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-donor@example.invalid',
     @OrganizationUsers = N'[{"SourceId":-900002,"FirstName":"Test","LastName":"Donor","RoleId":3,"OrganizationId":-1,"OrganizationName":"Test Organization","IsAdult":false}]';
IF NOT EXISTS (SELECT 1 FROM @r WHERE PortalRole = 1 AND SourceKind = 3 AND IsAdult = 0) THROW 50105, 'C5 organization Donor is not a Job Seeker under 18.', 1;
PRINT 'C5 PASS';

-- C6 action 3 lists both accounts of the e-mail from either account; action 2 reads one account.
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 3, @Id = @id;
IF (SELECT COUNT(1) FROM @r) <> 2 THROW 50106, 'C6 action 3 does not list the two accounts of the e-mail.', 1;
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id2;
IF (SELECT COUNT(1) FROM @r) <> 1 THROW 50107, 'C6 action 2 does not return the account.', 1;
PRINT 'C6 PASS';

-- C7 the second sign-in refreshes, never duplicates; a source that is gone (the organization user not passed, the parish user deactivated) becomes inactive.
DELETE FROM @r;
UPDATE dbo.UserDetails SET IsActive = 0 WHERE Email = N'jp0-two@example.invalid';
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-two@example.invalid';
SET @n = (SELECT COUNT(1) FROM JobPortal.Account WHERE Email = N'jp0-two@example.invalid');
IF EXISTS (SELECT 1 FROM @r) OR @n <> 2 OR EXISTS (SELECT 1 FROM JobPortal.Account WHERE Email = N'jp0-two@example.invalid' AND IsActive = 1)
    THROW 50108, 'C7 accounts whose source is gone are not deactivated (or were duplicated).', 1;
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id;
IF EXISTS (SELECT 1 FROM @r) THROW 50109, 'C7 action 2 returns an inactive account.', 1;
PRINT 'C7 PASS';

-- C8 a parishioner with no sign-in row, found as the head of a family with the e-mail; 10 years old -> Job Seeker, not adult. Lookup ids copied from an existing row.
DECLARE @family int, @member int;
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, IsActive, IsDeleted)
SELECT TOP (1) @parish, N'JP0TEST', N'Test Family', N'0000000000', N'jp0-family@example.invalid', N'Test Street', N'Test City', N'00000', f.CountryId, 1, 0 FROM Parish.Family AS f;
SET @family = CAST(SCOPE_IDENTITY() AS int);
IF @family IS NULL THROW 50110, 'Setup: no family to copy the lookup ids from.', 1;
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, IsActive, IsArchived, IsDeleted)
SELECT TOP (1) @parish, @family, N'JP0TEST1', N'Test', N'Child', DATEADD(YEAR, -10, CAST(SYSUTCDATETIME() AS date)), m.Gender, m.EthnicityId, m.RelationshipTypeId, N'0000000000', m.BloodGroupId, 1, 0, 0
FROM Parish.Member AS m;
SET @member = CAST(SCOPE_IDENTITY() AS int);
UPDATE Parish.Family SET HeadMemberId = @member WHERE Id = @family;
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-family@example.invalid';
IF NOT EXISTS (SELECT 1 FROM @r WHERE SourceKind = 2 AND PortalRole = 1 AND IsAdult = 0 AND ParishId = @parish AND VicariateId = @vicariate) THROW 50111, 'C8 the family head is not found as a parishioner seeker under 18.', 1;
PRINT 'C8 PASS';

-- C9 an e-mail with no account anywhere -> no row.
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-nobody@example.invalid';
IF EXISTS (SELECT 1 FROM @r) THROW 50112, 'C9 an unknown e-mail returns an account.', 1;
PRINT 'C9 PASS';

-- C10 ActionId 1 starts the session on the first account (LastSignInAt) and every account of the e-mail carries it as SessionStartedAt.
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-parish-admin@example.invalid';
SELECT @id = AccountId FROM @r;
IF NOT EXISTS (SELECT 1 FROM @r WHERE SessionStartedAt IS NOT NULL AND SessionStartedAt >= DATEADD(MINUTE, -1, SYSUTCDATETIME()))
   OR NOT EXISTS (SELECT 1 FROM JobPortal.Account WHERE Id = @id AND LastSignInAt IS NOT NULL)
    THROW 50113, 'C10 the session start is not stamped.', 1;
PRINT 'C10 PASS';

-- C13 the source user is locked after the sign-in: without a new launch, ActionId 2 and 3 no longer return the account (Job Portal row still IsActive = 1).
UPDATE dbo.UserDetails SET IsLocked = 1 WHERE Email = N'jp0-parish-admin@example.invalid';
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 3, @Id = @id;
IF EXISTS (SELECT 1 FROM @r) OR NOT EXISTS (SELECT 1 FROM JobPortal.Account WHERE Id = @id AND IsActive = 1)
    THROW 50117, 'C13 an account whose source user is locked is still returned.', 1;
UPDATE dbo.UserDetails SET IsLocked = 0 WHERE Email = N'jp0-parish-admin@example.invalid';
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id;
IF NOT EXISTS (SELECT 1 FROM @r) THROW 50118, 'C13 the unlocked account is not returned again.', 1;
PRINT 'C13 PASS';

-- C14 the source role changes (Admin -> Staff): the Poster account stops until a new launch refreshes it, which then makes it a Job Seeker.
UPDATE dbo.UserDetails SET PrimaryRoleId = 7 WHERE Email = N'jp0-parish-admin@example.invalid';
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id;
IF EXISTS (SELECT 1 FROM @r) THROW 50119, 'C14 a changed role still returns the old Poster account.', 1;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 1, @Email = N'jp0-parish-admin@example.invalid';
IF NOT EXISTS (SELECT 1 FROM @r WHERE AccountId = @id AND PortalRole = 1) THROW 50120, 'C14 the new launch does not refresh the role.', 1;
PRINT 'C14 PASS';

-- C15 the parishioner (C8) is archived: ActionId 2 no longer returns the account.
SELECT @id2 = Id FROM JobPortal.Account WHERE SourceKind = 2 AND SourceId = @member;
UPDATE Parish.Member SET IsArchived = 1 WHERE Id = @member;
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id2;
IF @id2 IS NULL OR EXISTS (SELECT 1 FROM @r) THROW 50121, 'C15 an archived parishioner is still returned.', 1;
PRINT 'C15 PASS';

-- C16 the family e-mail changes: the head member is no longer reachable by it.
UPDATE Parish.Member SET IsArchived = 0 WHERE Id = @member;
UPDATE Parish.Family SET Email = N'jp0-family-new@example.invalid' WHERE Id = @family;
DELETE FROM @r;
INSERT INTO @r EXEC JobPortal.usp_Account_Manage @ActionId = 2, @Id = @id2;
IF EXISTS (SELECT 1 FROM @r) THROW 50122, 'C16 the account of a changed family e-mail is still returned.', 1;
PRINT 'C16 PASS';

-- C11 and C12 last: a THROW dooms the transaction (XACT_ABORT), so nothing may write after them.
-- C11 an unknown ActionId ends in THROW 50001.
BEGIN TRY
    EXEC JobPortal.usp_Account_Manage @ActionId = 99;
    THROW 50114, 'C11 an unknown ActionId did not throw.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 50001 THROW;
END CATCH;
PRINT 'C11 PASS';

-- C12 ActionId 4 of 674 is gone: it ends in THROW 50001.
BEGIN TRY
    EXEC JobPortal.usp_Account_Manage @ActionId = 4, @Id = @id;
    THROW 50116, 'C12 ActionId 4 still exists.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 50001 THROW;
END CATCH;
PRINT 'C12 PASS';

ROLLBACK TRANSACTION;
IF EXISTS (SELECT 1 FROM JobPortal.Account WHERE Email LIKE N'jp0-%@example.invalid') THROW 50199, 'Cleanup: test rows were left behind.', 1;
PRINT 'ALL PASS (rolled back)';
