-- RC10 copy of phase-6-portal-foundation/db-test-350-congregation-portal.sql with the moved objects renamed (dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage, dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope,
-- dbo.usp_CongregationAuthentication_Manage / dbo.usp_CongregationPasswordReset_Manage -> Congregation.usp_Authentication_Manage / usp_PasswordReset_Manage, scripts 443 to 453);
-- the cases and expected values are unchanged, so a pass shows the moved procedures behave as before. Rolled back like the original.
-- Database cases of scripts 350 to 354 (phase RC6): the CHECKs of dbo.CongregationUser; every ActionId of dbo.usp_CongregationUser_Manage (Acutis scope and portal scope: insert
-- of a Provincial and a Local Superior, e-mail used, province required / of another congregation, house outside the congregation or the province, update, deactivate, reset password
-- with a password and with a token, get, list filters, another congregation / province / role not found), Congregation.usp_Authentication_Manage (sign-in look-up, password match,
-- inactive, record sign-in, change password) and Congregation.usp_PasswordReset_Manage (token, reset, single use, inactive account), Congregation.usp_Portal_Manage (dashboard
-- counts for a Provincial and a Local Superior, presence list / get scope, house options).
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences, persons and accounts and is rolled back at the end; no row stays. The passwords below are fictional
-- test values that exist only inside the rolled-back transaction. The unknown-ActionId cases run after the rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-350-congregation-portal.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @acct TABLE (UserId int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), PasswordMatches bit, IsActive bit, IsLocked bit, Role tinyint, CongregationId int,
                     CongregationName nvarchar(250), CongregationType tinyint, ProvinceId int, ProvinceName nvarchar(150), HouseId int, HouseName nvarchar(200));
DECLARE @usr TABLE (Id int, CongregationId int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), Role tinyint, ProvinceId int, ProvinceName nvarchar(150), HouseId int,
                    HouseName nvarchar(200), PresenceId int, DioceseName nvarchar(250), IsActive bit, LastSignInAt datetime2(3));
DECLARE @cnt TABLE (TotalCount int);
DECLARE @dash TABLE (DioceseCount int, HouseCount int, MemberCount int, InFormationCount int, AwayNowCount int, OverdueCount int, PendingApprovalCount int);
DECLARE @pres TABLE (Id int, DioceseId int, DioceseName nvarchar(250), ProvinceId int, ProvinceName nvarchar(150), ArrivedOn date, Status tinyint, AgreementValidTo date, HouseCount int,
                     MemberCount int, AwayNowCount int, WithdrawnOn date NULL, AgreementSignedOn date NULL, ContactName nvarchar(150) NULL, ContactEmail nvarchar(255) NULL,
                     ContactPhone nvarchar(20) NULL, Notes nvarchar(max) NULL, ParishCount int NULL);
DECLARE @v int, @n int;
DECLARE @t date = CAST(GETDATE() AS date);
DECLARE @hash1 char(64) = REPLICATE('a', 64), @hash2 char(64) = REPLICATE('b', 64), @hash3 char(64) = REPLICATE('c', 64), @hash4 char(64) = REPLICATE('d', 64);

-- ===== test data =====
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @d1 int, @d2 int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC6 Diocese One', @country); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC6 Diocese Two', @country); SET @d2 = SCOPE_IDENTITY();
DECLARE @c int, @cx int, @cn int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC6 Men Provinces', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC6 Women Other', 1, 1); SET @cx = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC6 Women No Provinces', 1, 1); SET @cn = SCOPE_IDENTITY();
DECLARE @vA int, @vB int, @vX int;
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC6 Province A'); SET @vA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC6 Province B'); SET @vB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@cx, N'ZZ RC6 Province X'); SET @vX = SCOPE_IDENTITY();
DECLARE @p1 int, @p2 int, @px int, @pn int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn) VALUES (@d1, @c, @vA, '2001-01-01'); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn) VALUES (@d2, @c, @vB, '2002-01-01'); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d1, @cx, @vX); SET @px = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d2, @cn); SET @pn = SCOPE_IDENTITY();
DECLARE @h1 int, @h1b int, @h2 int, @hx int, @hn int;
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p1, N'ZZ RC6 House One', 1); SET @h1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p1, N'ZZ RC6 House One B', 1); SET @h1b = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p2, N'ZZ RC6 House Two', 1); SET @h2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@px, N'ZZ RC6 House X', 1); SET @hx = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@pn, N'ZZ RC6 House N', 1); SET @hn = SCOPE_IDENTITY();
DECLARE @pa1 int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d1, N'ZZRC6P1', N'ZZ RC6 Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();

-- members: A (house One resident, away now), B (In Formation, house One resident), C (Active, other house, overdue), D (presence 2), E (left: not counted)
DECLARE @rA int, @rB int, @rC int, @rD int, @rE int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zza', N'Zzrcsix A', '1970-01-01', @desig, N'0000000000', N'zz.rc6.a@example.org', N'Line', N'Town', N'00001', @country); SET @rA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zzb', N'Zzrcsix B', '2000-01-01', @desig, N'0000000000', N'zz.rc6.b@example.org', N'Line', N'Town', N'00001', @country); SET @rB = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zzc', N'Zzrcsix C', '1971-01-01', @desig, N'0000000000', N'zz.rc6.c@example.org', N'Line', N'Town', N'00001', @country); SET @rC = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d2, N'Zzd', N'Zzrcsix D', '1972-01-01', @desig, N'0000000000', N'zz.rc6.d@example.org', N'Line', N'Town', N'00001', @country); SET @rD = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zze', N'Zzrcsix E', '1973-01-01', @desig, N'0000000000', N'zz.rc6.e@example.org', N'Line', N'Town', N'00001', @country); SET @rE = SCOPE_IDENTITY();
DECLARE @mA int, @mB int, @mC int, @mD int, @mE int;
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@p1, @rA, '2000-01-01'); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@p1, @rB, 2); SET @mB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@p1, @rC, '2000-01-01'); SET @mC = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, PerpetualProfessionDate) VALUES (@p2, @rD, '2000-01-01'); SET @mD = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@p1, @rE, 6); SET @mE = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mA, 1, @h1, 1, '2020-01-01');
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mB, 1, @h1, 7, '2020-01-01');
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mC, 1, @h1b, 7, '2020-01-01');
DECLARE @purpose int = (SELECT TOP (1) Id FROM dbo.AbsencePurpose ORDER BY Id);
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate) VALUES (@mA, @purpose, @country, N'Away Town', DATEADD(DAY, -3, @t));
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate) VALUES (@mC, @purpose, @country, N'Away Town', DATEADD(DAY, -30, @t), DATEADD(DAY, -2, @t));

-- ===== CHECK constraints (XACT_ABORT off: a CHECK failure then ends the statement only, not the transaction) =====
SET XACT_ABORT OFF;
BEGIN TRY
    INSERT INTO dbo.CongregationUser (UserId, CongregationId, PortalRole, HouseId) VALUES ((SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id), @c, 1, @h1);
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 a Provincial with a house refused', 0, 547);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 a Provincial with a house refused', ERROR_NUMBER(), 547);
END CATCH
BEGIN TRY
    INSERT INTO dbo.CongregationUser (UserId, CongregationId, PortalRole) VALUES ((SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id), @c, 2);
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 a Local Superior without a house refused', 0, 547);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 a Local Superior without a house refused', ERROR_NUMBER(), 547);
END CATCH

SET XACT_ABORT ON;

-- ===== dbo.usp_CongregationUser_Manage: insert (Acutis: Provincials) =====
DECLARE @uP int, @uP2 int, @uN int, @uL int, @uL2 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 1, @ProvinceId = @vA, @FirstName = N'Zzprov', @LastName = N'Zzrcsix', @Email = N'zz.rc6.prov@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @uP = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'U1 insert Provincial of province A: new id', @uP, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'U2 account: role 8, portal flag, no diocese', COUNT(1), 1 FROM dbo.UserDetails WHERE Id = @uP AND PrimaryRoleId = 8 AND HasCongregationPortalAccess = 1 AND DioceseId IS NULL AND ParishId IS NULL AND HasDiocesePortalAccess = 0;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 1, @ProvinceId = NULL, @FirstName = N'Zzx', @LastName = N'Zzrcsix', @Email = N'zz.rc6.x1@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U3 Provincial without province of a congregation with provinces: -3', @v, -3);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 1, @ProvinceId = @vX, @FirstName = N'Zzx', @LastName = N'Zzrcsix', @Email = N'zz.rc6.x2@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U4 province of another congregation: -3', @v, -3);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 1, @ProvinceId = @vB, @FirstName = N'Zzx', @LastName = N'Zzrcsix', @Email = N'ZZ.RC6.PROV@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U5 e-mail used: -2', @v, -2);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = -5, @PortalRole = 1, @FirstName = N'Zzx', @LastName = N'Zzrcsix', @Email = N'zz.rc6.x3@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U6 unknown congregation: -1', @v, -1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @cn, @PortalRole = 1, @ProvinceId = NULL, @FirstName = N'Zznoprov', @LastName = N'Zzrcsix', @Email = N'zz.rc6.np@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @uN = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'U7 Provincial of a congregation without provinces (no province)', @uN, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'U8 women congregation account: role 9', COUNT(1), 1 FROM dbo.UserDetails WHERE Id = @uN AND PrimaryRoleId = 9;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 1, @ProvinceId = @vB, @FirstName = N'Zzprovb', @LastName = N'Zzrcsix', @Email = N'zz.rc6.provb@example.org', @Password = N'Zz!Rc6Test1', @CreatedBy = 1;
SELECT @uP2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'U9 Provincial of province B', @uP2, 1);

-- ===== insert (portal: Local Superiors, scope province A, invite token) =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @ScopeProvinceId = @vA, @PortalRole = 2, @HouseId = @h1, @FirstName = N'Zzlocal', @LastName = N'Zzrcsix', @Email = N'zz.rc6.local@example.org', @Password = N'Zz!Rc6Random1', @TokenHash = @hash1, @ExpiryMinutes = 10080, @CreatedBy = @uP;
SELECT @uL = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'U10 invite Local Superior of house One', @uL, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'U11 Local Superior row: house One, province A copied, invite token', COUNT(1), 1
FROM dbo.CongregationUser AS cu WHERE cu.UserId = @uL AND cu.HouseId = @h1 AND cu.ProvinceId = @vA AND cu.PortalRole = 2
  AND EXISTS (SELECT 1 FROM dbo.CongregationPasswordReset AS r WHERE r.UserId = @uL AND r.TokenHash = @hash1 AND r.UsedAt IS NULL AND r.ExpiresAt > DATEADD(DAY, 6, SYSUTCDATETIME()));
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @ScopeProvinceId = @vA, @PortalRole = 2, @HouseId = @h2, @FirstName = N'Zzx', @LastName = N'Zzrcsix', @Email = N'zz.rc6.x4@example.org', @Password = N'Zz!Rc6Random1', @CreatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U12 house of province B by a Provincial of A: -4', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @ScopeProvinceId = @vA, @PortalRole = 2, @HouseId = @hx, @FirstName = N'Zzx', @LastName = N'Zzrcsix', @Email = N'zz.rc6.x5@example.org', @Password = N'Zz!Rc6Random1', @CreatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U13 house of another congregation: -4', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c, @ScopeProvinceId = NULL, @PortalRole = 2, @HouseId = @h2, @FirstName = N'Zzlocalb', @LastName = N'Zzrcsix', @Email = N'zz.rc6.localb@example.org', @Password = N'Zz!Rc6Random1', @CreatedBy = 1;
SELECT @uL2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'U14 Local Superior of house Two (whole congregation scope)', @uL2, 1);

-- ===== update / deactivate / reset (write scope) =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL, @HouseId = @h1b, @FirstName = N'Zzlocal', @LastName = N'Zzrcsix Two', @Email = N'zz.rc6.local@example.org', @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W1 update Local Superior: move to house One B', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'W2 house and last name changed', COUNT(1), 1 FROM dbo.CongregationUser AS cu INNER JOIN dbo.UserDetails AS u ON u.Id = cu.UserId WHERE cu.UserId = @uL AND cu.HouseId = @h1b AND u.LastName = N'Zzrcsix Two';
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL2, @FirstName = N'Zzx', @LastName = N'Zzx', @Email = N'zz.rc6.localb@example.org', @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W3 Local Superior of province B by a Provincial of A: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uP, @FirstName = N'Zzx', @LastName = N'Zzx', @Email = N'zz.rc6.prov@example.org', @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W4 a Provincial row from the portal (managed role 2): not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @cx, @Id = @uL, @FirstName = N'Zzx', @LastName = N'Zzx', @Email = N'zz.rc6.local@example.org', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W5 another congregation: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL, @FirstName = N'Zzx', @LastName = N'Zzx', @Email = N'zz.rc6.provb@example.org', @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W6 update to a used e-mail: -2', @v, -2);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL, @HouseId = @h2, @FirstName = N'Zzx', @LastName = N'Zzx', @Email = N'zz.rc6.local@example.org', @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W7 move to a house of province B: -4', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @Id = @uP2, @ProvinceId = NULL, @FirstName = N'Zzprovb', @LastName = N'Zzrcsix', @Email = N'zz.rc6.provb@example.org', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W8 Acutis: Provincial without province: -3', @v, -3);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 2, @CongregationId = @c, @Id = @uP2, @ProvinceId = @vB, @FirstName = N'Zzprovb', @LastName = N'Zzrcsix', @Email = N'zz.rc6.provb@example.org', @IsActive = 1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W9 Acutis: update Provincial B', @v, 1);

-- ===== authentication =====
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @Email = N'zz.rc6.prov@example.org', @Password = N'Zz!Rc6Test1';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 sign-in look-up: password matches, active, Provincial of A', COUNT(1), 1 FROM @acct
WHERE UserId = @uP AND PasswordMatches = 1 AND IsActive = 1 AND IsLocked = 0 AND Role = 1 AND CongregationId = @c AND CongregationType = 1 AND ProvinceId = @vA AND ProvinceName = N'ZZ RC6 Province A' AND HouseId IS NULL;
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @Email = N'zz.rc6.prov@example.org', @Password = N'zz!rc6test1';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 wrong case password: no match', COUNT(1), 1 FROM @acct WHERE PasswordMatches = 0;
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @UserId = @uL;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A3 by id: Local Superior, house One B, no password match', COUNT(1), 1 FROM @acct WHERE Role = 2 AND HouseId = @h1b AND HouseName = N'ZZ RC6 House One B' AND PasswordMatches = 0;
DECLARE @staff int = (SELECT TOP (1) Id FROM dbo.UserDetails WHERE HasCongregationPortalAccess = 0 AND IsDeleted = 0 ORDER BY Id);
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @UserId = @staff;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A4 a staff account is not a congregation account', COUNT(1), 0 FROM @acct;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_Authentication_Manage @ActionId = 2, @UserId = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A5 record sign-in', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A6 LastSignInAt written', COUNT(1), 1 FROM dbo.CongregationUser WHERE UserId = @uP AND LastSignInAt IS NOT NULL;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_Authentication_Manage @ActionId = 3, @UserId = @uP, @CurrentPassword = N'Wrong!Pass1', @NewPassword = N'Zz!Rc6Test2';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A7 change password with a wrong current one: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_Authentication_Manage @ActionId = 3, @UserId = @uP, @CurrentPassword = N'Zz!Rc6Test1', @NewPassword = N'Zz!Rc6Test2';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A8 change password', @v, 1);
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @Email = N'zz.rc6.prov@example.org', @Password = N'Zz!Rc6Test2';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A9 the new password matches', COUNT(1), 1 FROM @acct WHERE PasswordMatches = 1;

-- ===== password reset =====
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @hash1, @NewPassword = N'Zz!Rc6Local1';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R1 invite token sets the password', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @hash1, @NewPassword = N'Zz!Rc6Local2';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R2 the same token again: 0', @v, 0);
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @Email = N'zz.rc6.local@example.org', @Password = N'Zz!Rc6Local1';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R3 Local Superior signs in with the invite password', COUNT(1), 1 FROM @acct WHERE PasswordMatches = 1;
DECLARE @tok TABLE (UserId int, FirstName nvarchar(100), Email nvarchar(255));
INSERT INTO @tok EXEC Congregation.usp_PasswordReset_Manage @ActionId = 1, @Email = N'zz.rc6.local@example.org', @TokenHash = @hash2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R4 forgot password: token for the account', COUNT(1), 1 FROM @tok WHERE UserId = @uL;
DELETE FROM @tok; INSERT INTO @tok EXEC Congregation.usp_PasswordReset_Manage @ActionId = 1, @Email = N'nobody.rc6@example.org', @TokenHash = @hash3;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'R5 forgot password of an unknown e-mail: no row', COUNT(1), 0 FROM @tok;
DELETE FROM @tok; INSERT INTO @tok EXEC Congregation.usp_PasswordReset_Manage @ActionId = 1, @Email = N'zz.rc6.local@example.org', @TokenHash = @hash3;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @hash2, @NewPassword = N'Zz!Rc6Local3';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R6 an earlier token is spent by a newer request: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 6, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL, @TokenHash = @hash4, @ExpiryMinutes = 10080, @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W10 portal reset: new token', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'W11 only the new token is usable', COUNT(1), 1 FROM dbo.CongregationPasswordReset WHERE UserId = @uL AND UsedAt IS NULL AND TokenHash = @hash4;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 6, @CongregationId = @c, @Id = @uP2, @Password = N'Zz!Rc6Acutis1', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W12 Acutis reset with a typed password', @v, 1);
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @Email = N'zz.rc6.provb@example.org', @Password = N'Zz!Rc6Acutis1';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'W13 the typed password matches', COUNT(1), 1 FROM @acct WHERE PasswordMatches = 1;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 6, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL2, @TokenHash = @hash3, @ExpiryMinutes = 10080, @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W14 portal reset outside the province: not found', @v, 0);

-- ===== get / list =====
DELETE FROM @usr; INSERT INTO @usr EXEC dbo.usp_CongregationUser_Manage @ActionId = 4, @CongregationId = @c, @ScopeProvinceId = @vA, @Id = @uL;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G1 get Local Superior: house, diocese, role', COUNT(1), 1 FROM @usr WHERE Id = @uL AND Role = 2 AND HouseName = N'ZZ RC6 House One B' AND DioceseName = N'ZZ RC6 Diocese One' AND PresenceId = @p1;
DELETE FROM @usr; INSERT INTO @usr EXEC dbo.usp_CongregationUser_Manage @ActionId = 4, @CongregationId = @c, @ScopeProvinceId = @vA, @Id = @uL2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G2 get outside the province: no row', COUNT(1), 0 FROM @usr;
DELETE FROM @usr; INSERT INTO @usr EXEC dbo.usp_CongregationUser_Manage @ActionId = 4, @CongregationId = @cx, @Id = @uL;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G3 get from another congregation: no row', COUNT(1), 0 FROM @usr;
PRINT '--- G4 Acutis list of the congregation: 4 accounts (Local Superior One B, Local Superior B, Provincial A, Provincial B by last name), total 4';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @PageNumber = 1, @PageSize = 50;
PRINT '--- G5 portal list of province A: Provincial A and Local Superior One B, total 2';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @ScopeProvinceId = @vA, @PageNumber = 1, @PageSize = 50;
PRINT '--- G6 role filter 2: the two Local Superiors, total 2';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @Role = 2, @PageNumber = 1, @PageSize = 50;
PRINT '--- G7 search by e-mail prefix zz.rc6.prov: the two Provincials, total 2';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @Search = N'zz.rc6.prov', @PageNumber = 1, @PageSize = 50;
PRINT '--- G8 sort e-mail descending, page size 1: zz.rc6.provb only, total 4';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @SortBy = N'email', @SortDescending = 1, @PageNumber = 1, @PageSize = 1;

-- ===== deactivate =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 3, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uL, @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D1 deactivate Local Superior', @v, 1);
DELETE FROM @acct; INSERT INTO @acct EXEC Congregation.usp_Authentication_Manage @ActionId = 1, @Email = N'zz.rc6.local@example.org', @Password = N'Zz!Rc6Local1';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D2 deactivated account: IsActive 0', COUNT(1), 1 FROM @acct WHERE IsActive = 0 AND PasswordMatches = 1;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @hash4, @NewPassword = N'Zz!Rc6Local4';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D3 token of a deactivated account refused', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 3, @CongregationId = @c, @ScopeProvinceId = @vA, @ManagedRole = 2, @Id = @uP, @UpdatedBy = @uP;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D4 a Provincial cannot be deactivated from the portal: not found', @v, 0);
PRINT '--- D5 status filter inactive: Local Superior One B only, total 1';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @IsActive = 0, @PageNumber = 1, @PageSize = 50;

-- ===== portal: dashboard =====
DELETE FROM @dash; INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @c;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P1 dashboard whole congregation: dioceses', DioceseCount, 2 FROM @dash;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P2 houses', HouseCount, 3 FROM @dash;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P3 members (status 6 not counted)', MemberCount, 4 FROM @dash;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P4 in formation', InFormationCount, 1 FROM @dash;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P5 away now (A and C)', AwayNowCount, 2 FROM @dash;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P6 overdue (C)', OverdueCount, 1 FROM @dash;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P7 pending approvals 0 until RC8', PendingApprovalCount, 0 FROM @dash;
DELETE FROM @dash; INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vB;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P8 province B: 1 diocese, 1 house, 1 member', DioceseCount * 100 + HouseCount * 10 + MemberCount, 111 FROM @dash;
DELETE FROM @dash; INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P9 Local Superior of house One: 1 house, residents A and B, away 1, overdue 0', HouseCount * 1000 + MemberCount * 100 + AwayNowCount * 10 + OverdueCount, 1210 FROM @dash;
DELETE FROM @dash; INSERT INTO @dash EXEC Congregation.usp_Portal_Manage @ActionId = 1, @CongregationId = @cx;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P10 another congregation: no members of ours', MemberCount, 0 FROM @dash;

-- ===== portal: presences =====
PRINT '--- Q1/Q2 presence list: Diocese One (2 houses, 4 members, 2 away), Diocese Two (1 house, 1 member, 0 away), total 2';
EXEC Congregation.usp_Portal_Manage @ActionId = 2, @CongregationId = @c, @PageNumber = 1, @PageSize = 100;
PRINT '--- Q3 sort diocese descending, page size 1: Diocese Two, total 2';
EXEC Congregation.usp_Portal_Manage @ActionId = 2, @CongregationId = @c, @SortBy = N'diocese', @SortDescending = 1, @PageNumber = 1, @PageSize = 1;
PRINT '--- Q4 province A: Diocese One only, total 1';
EXEC Congregation.usp_Portal_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @PageNumber = 1, @PageSize = 100;
PRINT '--- Q5 status filter withdrawn: none, total 0';
EXEC Congregation.usp_Portal_Manage @ActionId = 2, @CongregationId = @c, @Status = 2, @PageNumber = 1, @PageSize = 100;
DELETE FROM @pres; INSERT INTO @pres EXEC Congregation.usp_Portal_Manage @ActionId = 3, @CongregationId = @c, @Id = @p2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'Q6 presence get: Diocese Two, province B, parish count 0', COUNT(1), 1 FROM @pres WHERE DioceseName = N'ZZ RC6 Diocese Two' AND ProvinceId = @vB AND ParishCount = 0;
DELETE FROM @pres; INSERT INTO @pres EXEC Congregation.usp_Portal_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @p2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'Q7 presence of province B for province A: not found', COUNT(1), 0 FROM @pres;
DELETE FROM @pres; INSERT INTO @pres EXEC Congregation.usp_Portal_Manage @ActionId = 3, @CongregationId = @c, @Id = @px;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'Q8 presence of another congregation: not found', COUNT(1), 0 FROM @pres;
DELETE FROM @pres; INSERT INTO @pres EXEC Congregation.usp_Portal_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @p1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'Q9 Local Superior: the presence of the house', COUNT(1), 1 FROM @pres;
DELETE FROM @pres; INSERT INTO @pres EXEC Congregation.usp_Portal_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @p2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'Q10 Local Superior: another presence not found', COUNT(1), 0 FROM @pres;

PRINT '--- O1 house options, whole congregation: house types; houses One, One B, Two; no parishes';
EXEC Congregation.usp_Portal_Manage @ActionId = 4, @CongregationId = @c;
PRINT '--- O2 house options of presence One with search ZZ RC6: houses One, One B; parish ZZ RC6 Parish One';
EXEC Congregation.usp_Portal_Manage @ActionId = 4, @CongregationId = @c, @PresenceId = @p1, @Search = N'ZZ RC6';
PRINT '--- O3 house options of a Local Superior of house One: house One only; no parishes';
EXEC Congregation.usp_Portal_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1;
PRINT '--- O4 house options of a presence of province B for province A: no houses, no parishes';
EXEC Congregation.usp_Portal_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p2;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationUser_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X1 Pass: usp_CongregationUser_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC Congregation.usp_Authentication_Manage @ActionId = 99; PRINT 'X2 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X2 Pass: usp_CongregationAuthentication_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC Congregation.usp_PasswordReset_Manage @ActionId = 99; PRINT 'X3 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X3 Pass: usp_CongregationPasswordReset_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC Congregation.usp_Portal_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X4 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X4 Pass: usp_CongregationPortal_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC6%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC6%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.rc6.%') AS LeftoverAccounts, (SELECT COUNT(1) FROM dbo.CongregationUser) AS CongregationUsers;
GO
