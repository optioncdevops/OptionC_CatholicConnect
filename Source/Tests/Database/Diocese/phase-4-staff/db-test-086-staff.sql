-- Database test of script 086 (Diocese.usp_Staff_Manage, actions 1 to 9): every action and every result code, in ONE transaction that is rolled back at the end, with fictional data
-- (a temporary diocese, a second diocese to prove the scope, parishes, mission parishes, roles of both dioceses, a pastor that must not appear in the staff list). Nothing is left behind.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-086-staff.sql      (prints the cases: Seq, CaseName, Expected, Actual, Pass; then the summary and the printed list / options / detail outputs)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(140), Expected nvarchar(80), Actual nvarchar(80), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
CREATE TABLE #f (Result int, PreviousFileName nvarchar(260));
GO

DECLARE @d int, @d2 int, @p1 int, @p2 int, @px int, @m1 int, @m2 int, @roleA int, @roleB int, @roleOther int, @s1 int, @s2 int, @s3 int, @s4 int, @pastor int, @r int, @stateUs int, @stateCa int,
        @roles nvarchar(max), @t nvarchar(80);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Staff Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Staff Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO Diocese.DioceseSetting (DioceseId, IsAutoCode, StaffPrefix) VALUES (@d, 0, N'ST');
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'P1', N'ZZ Parish One', N'St One', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', 1, N'(111) 111-1111', N'zz1@test.local', 0); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'P2', N'ZZ Parish Two', N'St Two', '2000-01-01', '2000-01-01', N'2 Road', N'Town', N'11111', 1, N'(111) 111-1112', N'zz2@test.local', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d2, N'PX', N'ZZ Parish Other', N'St X', '2000-01-01', '2000-01-01', N'3 Road', N'Town', N'11111', 1, N'(111) 111-1113', N'zzx@test.local', 0); SET @px = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p1, N'M1', N'ZZ Mission One', N'St M', '2000-01-01', '2000-01-01', N'4 Road', N'Hamlet', N'11111', 1, N'(111) 111-1114', N'zzm1@test.local', 0); SET @m1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p2, N'M2', N'ZZ Mission Two', N'St N', '2000-01-01', '2000-01-01', N'5 Road', N'Hamlet', N'11111', 1, N'(111) 111-1115', N'zzm2@test.local', 0); SET @m2 = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'ZZ Staff Role A', 1, @d); SET @roleA = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'ZZ Staff Role B', 1, @d); SET @roleB = SCOPE_IDENTITY();
INSERT INTO dbo.Role (Name, RoleType, DioceseId) VALUES (N'ZZ Other Diocese Role', 1, @d2); SET @roleOther = SCOPE_IDENTITY();
SELECT TOP 1 @stateUs = Id FROM dbo.State WHERE CountryId = 1 ORDER BY Id;
SELECT TOP 1 @stateCa = Id FROM dbo.State WHERE CountryId = 2 ORDER BY Id;

-- a pastor of the diocese (must never be listed as staff) and the caller (the first staff member)
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) VALUES (@d, N'pastor@zz.local', 0x01, N'Pastor', N'Zed', 6, 1); SET @pastor = SCOPE_IDENTITY();

-- ===== INSERT: success paths =====
SET @roles = CONCAT(N'[7,', @roleA, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S001', @FirstName = N'Ann', @LastName = N'Alpha', @Gender = 1, @LoginEmail = N'ann@zz.local', @Password = N'Passw0rd!x',
    @PrimaryRoleId = 7, @RoleIds = @roles, @ParishId = @p1, @MissionParishId = @m1, @PrefixId = 1, @MiddleName = N'M', @BirthDate = '1990-04-05', @BloodGroupId = 1, @ContactEmail = N'ann.contact@zz.local',
    @Mobile = N'(222) 222-2222', @AddressLine1 = N'9 Street', @City = N'Town', @StateId = @stateUs, @ZipCode = N'12345', @CountryId = 1, @MailingSameAsAddress = 1, @Notes = N'<p>note</p>', @CreatedBy = NULL;
SELECT @s1 = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('insert staff with a typed code returns an id', '1', CASE WHEN @s1 > 0 THEN '1' ELSE CAST(@s1 AS varchar) END);
INSERT #r (CaseName, Expected, Actual) VALUES ('account: role, gender, diocese access, no parish, active, unlocked', '7|1|1|NULL|1|0', (SELECT CAST(PrimaryRoleId AS varchar) + '|' + CAST(Gender AS varchar) + '|' + CAST(HasDiocesePortalAccess AS varchar) + '|' + ISNULL(CAST(ParishId AS varchar), 'NULL') + '|' + CAST(IsActive AS varchar) + '|' + CAST(IsLocked AS varchar) FROM dbo.UserDetails WHERE Id = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('account: password stored and matches', '1', (SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'Passw0rd!x') AS varchar) FROM dbo.UserDetails WHERE Id = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('two UserRole rows (7 and the diocese role)', '2', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.UserRole WHERE UserId = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('staff row: code, parish', 'S001|' + CAST(@p1 AS varchar), (SELECT Code + '|' + CAST(ParishId AS varchar) FROM Diocese.Staff WHERE UserId = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('person row: contact e-mail, mobile, mission parish, notes', 'ann.contact@zz.local|(222) 222-2222|' + CAST(@m1 AS varchar) + '|<p>note</p>', (SELECT ContactEmail + '|' + Mobile + '|' + CAST(MissionParishId AS varchar) + '|' + Notes FROM Diocese.Person WHERE UserId = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('state and country are saved in their own columns (not swapped)', CAST(@stateUs AS varchar) + '|1', (SELECT CAST(StateId AS varchar) + '|' + CAST(CountryId AS varchar) FROM Diocese.Person WHERE UserId = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('mailing same as physical keeps the mailing columns empty', '1|NULL', (SELECT CAST(MailingSameAsAddress AS varchar) + '|' + ISNULL(MailingAddressLine1, 'NULL') FROM Diocese.Person WHERE UserId = @s1));

-- a second staff member with the code generated (automatic codes)
UPDATE Diocese.DioceseSetting SET IsAutoCode = 1 WHERE DioceseId = @d;
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'IGNORED', @FirstName = N'Bob', @LastName = N'Beta', @Gender = 0, @LoginEmail = N'bob@zz.local', @Password = N'Passw0rd!y',
    @PrimaryRoleId = @roleA, @RoleIds = @roles, @ContactEmail = N'bob.contact@zz.local', @MailingSameAsAddress = 0, @MailingAddressLine1 = N'Mail 1', @MailingCity = N'MTown', @MailingStateId = @stateCa, @MailingCountryId = 2,
    @CreatedBy = NULL;
SELECT @s2 = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('automatic code: STn from the counter, a typed code is ignored', 'ST1', (SELECT Code FROM Diocese.Staff WHERE UserId = @s2));
INSERT #r (CaseName, Expected, Actual) VALUES ('mailing address saved when not the same', '0|Mail 1|MTown|2', (SELECT CAST(MailingSameAsAddress AS varchar) + '|' + MailingAddressLine1 + '|' + MailingCity + '|' + CAST(MailingCountryId AS varchar) FROM Diocese.Person WHERE UserId = @s2));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @FirstName = N'Cat', @LastName = N'Gamma', @LoginEmail = N'cat@zz.local', @Password = N'Passw0rd!z', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @s3 = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('automatic code: the next number ST2 (never reused)', 'ST2', (SELECT Code FROM Diocese.Staff WHERE UserId = @s3));
INSERT #r (CaseName, Expected, Actual) VALUES ('a staff member needs no contact e-mail or profile details', '1', (SELECT CAST(COUNT(*) AS varchar) FROM Diocese.Person WHERE UserId = @s3 AND ContactEmail IS NULL));
UPDATE Diocese.DioceseSetting SET IsAutoCode = 0 WHERE DioceseId = @d;

-- ===== INSERT: result codes =====
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @FirstName = N'X', @LoginEmail = N'x1@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('typed codes: code required -3', '-3', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S001', @FirstName = N'X', @LoginEmail = N'x2@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('code already used in the diocese -98', '-98', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d2, @Code = N'S001', @FirstName = N'Other', @LoginEmail = N'other@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @s4 = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('the same code in another diocese is allowed', '1', CASE WHEN @s4 > 0 THEN '1' ELSE CAST(@s4 AS varchar) END);
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'ann@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('login e-mail already used -99', '-99', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'pastor@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('login e-mail of a pastor account is also used -99', '-99', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x3@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @ContactEmail = N'ann.contact@zz.local', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('contact e-mail already used in the diocese -97', '-97', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d2, @Code = N'S9', @FirstName = N'X', @LoginEmail = N'x4@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @ContactEmail = N'ann.contact@zz.local', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('the same contact e-mail in another diocese is allowed', '1', CASE WHEN @r > 0 THEN '1' ELSE CAST(@r AS varchar) END);
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('no login e-mail -10', '-10', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x5@zz.local', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('no password on insert -11', '-11', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x6@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 1, @RoleIds = N'[1]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('role 1 (Admin) is never given -6', '-6', CAST(@r AS varchar));
SET @roles = CONCAT(N'[7,', @roleOther, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x7@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = @roles, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a role of another diocese -6', '-6', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x8@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 6, @RoleIds = N'[6]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a global role that is not Staff (Pastor 6) -6', '-6', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x9@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('no role at all -6', '-6', CAST(@r AS varchar));
SET @roles = CONCAT(N'[', @roleA, N',', @roleB, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x10@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = @roles, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('primary role not among the selected roles -6', '-6', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x11@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7,7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('the same role twice -6', '-6', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x12@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @ParishId = @px, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('parish of another diocese -5', '-5', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x13@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @ParishId = @m1, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a mission parish given as the parish -5', '-5', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x14@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @ParishId = @p1, @MissionParishId = @m2, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('mission parish that belongs to another parish -5', '-5', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S002', @FirstName = N'X', @LoginEmail = N'x15@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @MissionParishId = @m2, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('mission parish alone (no parish chosen) is allowed', '1', CASE WHEN @r > 0 THEN '1' ELSE CAST(@r AS varchar) END);
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S003', @FirstName = N'X', @LoginEmail = N'x16@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @StateId = @stateCa, @CountryId = 1, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('state of another country -7', '-7', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S003', @FirstName = N'X', @LoginEmail = N'x17@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'[7]', @MailingSameAsAddress = 0, @MailingStateId = @stateUs, @MailingCountryId = 2, @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('mailing state of another country -7', '-7', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('a refused insert saves nothing (only the two allowed X accounts exist)', '0', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.UserDetails WHERE Email LIKE N'x%@zz.local' AND Email NOT IN (N'x4@zz.local', N'x15@zz.local')));

-- ===== UPDATE =====
SET @roles = CONCAT(N'[', @roleA, N',', @roleB, N']');
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s1, @CallerId = @s3, @Code = N'CHANGED', @FirstName = N'Anna', @LastName = N'Alpha2', @Gender = 1, @LoginEmail = N'ann@zz.local',
    @PrimaryRoleId = @roleB, @RoleIds = @roles, @ParishId = @p2, @MissionParishId = @m2, @PrefixId = 2, @ContactEmail = N'ann.contact@zz.local', @Mobile = N'(333) 333-3333', @IsActive = 1, @IsLocked = 0, @UpdatedBy = @s3;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update returns 1', '1', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: name, primary role', 'Anna|Alpha2|' + CAST(@roleB AS varchar), (SELECT FirstName + '|' + LastName + '|' + CAST(PrimaryRoleId AS varchar) FROM dbo.UserDetails WHERE Id = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: roles replaced (the staff role 7 removed)', CAST(@roleA AS varchar) + ',' + CAST(@roleB AS varchar), (SELECT STRING_AGG(CAST(RoleId AS varchar), ',') WITHIN GROUP (ORDER BY RoleId) FROM dbo.UserRole WHERE UserId = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: the code never changes; the parish changes', 'S001|' + CAST(@p2 AS varchar), (SELECT Code + '|' + CAST(ParishId AS varchar) FROM Diocese.Staff WHERE UserId = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('update with a NULL password keeps the password', '1', (SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'Passw0rd!x') AS varchar) FROM dbo.UserDetails WHERE Id = @s1));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: profile mobile and audit user', '(333) 333-3333|' + CAST(@s3 AS varchar), (SELECT pe.Mobile + '|' + CAST(pe.UpdatedBy AS varchar) FROM Diocese.Person AS pe WHERE pe.UserId = @s1));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s1, @CallerId = @s3, @FirstName = N'Anna', @LastName = N'Alpha2', @LoginEmail = N'ann@zz.local', @Password = N'NewPassw0rd!x',
    @PrimaryRoleId = @roleA, @RoleIds = @roles, @ContactEmail = N'ann.contact@zz.local', @UpdatedBy = @s3;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update with a new password changes it', '1|1', CAST(@r AS varchar) + '|' + (SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'NewPassw0rd!x') AS varchar) FROM dbo.UserDetails WHERE Id = @s1));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = 0, @CallerId = @s3, @LoginEmail = N'z@zz.local', @PrimaryRoleId = 7, @RoleIds = N'[7]';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update of a missing staff member 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d2, @Id = @s1, @CallerId = @s4, @LoginEmail = N'ann@zz.local', @PrimaryRoleId = 7, @RoleIds = N'[7]';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update through another diocese 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @pastor, @CallerId = @s3, @LoginEmail = N'pastor@zz.local', @PrimaryRoleId = 7, @RoleIds = N'[7]';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update of an account that is not staff (a pastor) 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s1, @CallerId = @s1, @LoginEmail = N'ann@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @IsActive = 0;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a caller cannot disable their own account -2', '-2', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s1, @CallerId = @s1, @LoginEmail = N'ann@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @IsLocked = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a caller cannot lock their own account -2', '-2', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s1, @CallerId = @s1, @FirstName = N'Anna', @LoginEmail = N'ann@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @ContactEmail = N'ann.contact@zz.local', @IsActive = 1, @IsLocked = 0, @UpdatedBy = @s1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a caller can update their own account without disabling it', '1', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s2, @CallerId = @s1, @LoginEmail = N'ann@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update: login e-mail of another account -99', '-99', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s2, @CallerId = @s1, @LoginEmail = N'bob@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @ContactEmail = N'ann.contact@zz.local';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update: contact e-mail of another person -97', '-97', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s2, @CallerId = @s1, @LoginEmail = N'bob@zz.local', @PrimaryRoleId = 1, @RoleIds = N'[1]';
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update: role 1 refused -6', '-6', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s2, @CallerId = @s1, @LoginEmail = N'bob@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @StateId = @stateCa, @CountryId = 1;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update: state / country mismatch -7', '-7', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s2, @CallerId = @s1, @LoginEmail = N'bob@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @ParishId = @px;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update: parish of another diocese -5', '-5', CAST(@r AS varchar));

-- ===== PHOTO (actions 7, 8, 9) =====
DELETE #f; INSERT #f EXEC Diocese.usp_Staff_Manage @ActionId = 7, @DioceseId = @d, @Id = @s1, @FileName = N'photo-1.png', @UpdatedBy = @s3;
INSERT #r (CaseName, Expected, Actual) VALUES ('set photo: 1 and no previous file', '1|NULL', (SELECT CAST(Result AS varchar) + '|' + ISNULL(PreviousFileName, 'NULL') FROM #f));
DELETE #f; INSERT #f EXEC Diocese.usp_Staff_Manage @ActionId = 7, @DioceseId = @d, @Id = @s1, @FileName = N'photo-2.png', @UpdatedBy = @s3;
INSERT #r (CaseName, Expected, Actual) VALUES ('replace photo: 1 and the previous file', '1|photo-1.png', (SELECT CAST(Result AS varchar) + '|' + ISNULL(PreviousFileName, 'NULL') FROM #f));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 2, @DioceseId = @d, @Id = @s1, @CallerId = @s3, @FirstName = N'Anna', @LastName = N'Alpha3', @LoginEmail = N'ann@zz.local', @PrimaryRoleId = @roleA, @RoleIds = @roles, @UpdatedBy = @s3;
INSERT #r (CaseName, Expected, Actual) VALUES ('an update keeps the photo (the legacy erased it)', 'photo-2.png', (SELECT PhotoFileName FROM Diocese.Person WHERE UserId = @s1));
DELETE #f; INSERT #f EXEC Diocese.usp_Staff_Manage @ActionId = 7, @DioceseId = @d2, @Id = @s1, @FileName = N'x.png';
INSERT #r (CaseName, Expected, Actual) VALUES ('set photo through another diocese: 0', '0|NULL', (SELECT CAST(Result AS varchar) + '|' + ISNULL(PreviousFileName, 'NULL') FROM #f));
DELETE #f; INSERT #f EXEC Diocese.usp_Staff_Manage @ActionId = 7, @DioceseId = @d, @Id = @pastor, @FileName = N'x.png';
INSERT #r (CaseName, Expected, Actual) VALUES ('set photo for an account that is not staff (a pastor): 0', '0|NULL', (SELECT CAST(Result AS varchar) + '|' + ISNULL(PreviousFileName, 'NULL') FROM #f));
DELETE #f; INSERT #f EXEC Diocese.usp_Staff_Manage @ActionId = 8, @DioceseId = @d, @Id = @s1, @UpdatedBy = @s3;
INSERT #r (CaseName, Expected, Actual) VALUES ('clear photo: 1 and the removed file', '1|photo-2.png', (SELECT CAST(Result AS varchar) + '|' + ISNULL(PreviousFileName, 'NULL') FROM #f));
INSERT #r (CaseName, Expected, Actual) VALUES ('cleared photo is NULL', 'NULL', (SELECT ISNULL(PhotoFileName, 'NULL') FROM Diocese.Person WHERE UserId = @s1));

-- ===== DELETE =====
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = @s1, @CallerId = @s1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete own account -2', '-2', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = 0, @CallerId = @s1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete a missing staff member 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d2, @Id = @s2, @CallerId = @s4; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete through another diocese 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = @pastor, @CallerId = @s1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete an account that is not staff (a pastor) 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = @s2, @CallerId = @s1, @UpdatedBy = @s1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete another staff member 1', '1', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('deleted: account soft deleted and inactive, person and staff rows deleted', '1|0|1|1', (SELECT CAST(u.IsDeleted AS varchar) + '|' + CAST(u.IsActive AS varchar) + '|' + CAST(pe.IsDeleted AS varchar) + '|' + CAST(s.IsDeleted AS varchar) FROM dbo.UserDetails AS u INNER JOIN Diocese.Person AS pe ON pe.UserId = u.Id INNER JOIN Diocese.Staff AS s ON s.UserId = u.Id WHERE u.Id = @s2));
INSERT #r (CaseName, Expected, Actual) VALUES ('deleted: audit user stamped', CAST(@s1 AS varchar), (SELECT CAST(UpdatedBy AS varchar) FROM dbo.UserDetails WHERE Id = @s2));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 3, @DioceseId = @d, @Id = @s2, @CallerId = @s1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete again 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'S100', @FirstName = N'Bob', @LastName = N'Again', @LoginEmail = N'bob@zz.local', @Password = N'Passw0rd!w', @PrimaryRoleId = 7, @RoleIds = N'[7]', @ContactEmail = N'bob.contact@zz.local', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a deleted staff member frees the login and the contact e-mail', '1', CASE WHEN @r > 0 THEN '1' ELSE CAST(@r AS varchar) END);
DELETE #x; INSERT #x EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = @d, @Code = N'ST1', @FirstName = N'Reuse', @LoginEmail = N'reuse@zz.local', @Password = N'Passw0rd!w', @PrimaryRoleId = 7, @RoleIds = N'[7]', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('the code of a deleted staff member can be typed again (ST1)', '1', CASE WHEN @r > 0 THEN '1' ELSE CAST(@r AS varchar) END);

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;

-- ===== GET BY ID, LIST, OPTIONS: printed (multi result set procedures cannot be captured with INSERT ... EXEC) =====
PRINT '--- get by id (S1: expect Code S001, role A as primary, two result sets, role ids A and B) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 4, @DioceseId = @d, @Id = @s1;
PRINT '--- get by id through another diocese (expect two empty result sets) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 4, @DioceseId = @d2, @Id = @s1;
PRINT '--- get by id of a pastor (expect two empty result sets) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 4, @DioceseId = @d, @Id = @pastor;
PRINT '--- list of the diocese, default sort (expect Anna, Bob Again, Cat, Reuse and the allowed X account; no pastor, no deleted, no other diocese; TotalCount 5) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d;
PRINT '--- list search Bo (expect Bob Again only, TotalCount 1) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @Search = N'Bo';
PRINT '--- list sort code descending, page size 2, page 1 (expect the two highest codes, TotalCount 5) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'code', @SortDescending = 1, @PageSize = 2;
PRINT '--- list sort lastName, page 2 of size 2 (expect the 3rd and 4th by last name) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'lastName', @PageNumber = 2, @PageSize = 2;
PRINT '--- options (expect 8 result sets; roles = Staff, ZZ Staff Role A, ZZ Staff Role B and NOT Admin / ZZ Other Diocese Role; last set IsAutoCode 0, Prefix ST) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 6, @DioceseId = @d;
PRINT '--- photo name (expect no row after the clear; then a row) ---';
EXEC Diocese.usp_Staff_Manage @ActionId = 9, @DioceseId = @d, @Id = @s1;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ Staff%') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@zz.local') AS LeftOverUsers,
       (SELECT COUNT(*) FROM dbo.Role WHERE Name LIKE N'ZZ %Role%') AS LeftOverRoles;

-- ===== UNKNOWN ACTION / INVALID JSON (a THROW dooms the open transaction, so these run after the rollback, on rows that do not exist) =====
BEGIN TRY EXEC Diocese.usp_Staff_Manage @ActionId = 10, @DioceseId = 0; END TRY BEGIN CATCH SELECT 'unknown ActionId throws 50001' AS CaseName, '50001' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH
BEGIN TRY EXEC Diocese.usp_Staff_Manage @ActionId = 1, @DioceseId = 0, @FirstName = N'J', @LoginEmail = N'j@zz.local', @Password = N'Passw0rd!x', @PrimaryRoleId = 7, @RoleIds = N'not json'; END TRY BEGIN CATCH SELECT 'invalid JSON throws 50003' AS CaseName, '50003' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50003 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH
