-- Database cases of scripts 390 to 401 (phase RC7): the approval CHECKs (script 390); the portal procedures of houses, members (insert with the person, update, transfer and history),
-- formation rows, assignments (Pending for kinds 3 to 5, the reset to Pending on a material change), absences, works and parish proposals (scripts 393 to 399), always in the
-- scope of the token (congregation, province, Local Superior's house); the "current" rule of the Parish view v3 and the presence v6 parish count (scripts 400, 401).
-- The member insert / update, the assignment insert / update and the parish proposal capture the Diocese procedure's answer with INSERT ... EXEC, so they cannot be called with
-- INSERT ... EXEC again (SQL Server does not nest it): their cases assert the effect on the rows (a refused call leaves no row; the code is printed). Lists and multi-set answers are
-- printed with the expected rows in the PRINT line (the API end-to-end script asserts them too).
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences and persons and is rolled back at the end; no row stays. The unknown-ActionId cases run after
-- the rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-390-portal-members.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @one TABLE (Id int);   -- a "not found" answer of a get has one column and no row (a wrongly found row would not fit and fail the run)
DECLARE @v int, @n int, @x int;
DECLARE @t date = CAST(GETDATE() AS date);

-- ===== test data =====
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @d1 int, @d2 int, @d3 int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC7 Diocese One', @country); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC7 Diocese Two', @country); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC7 Diocese Three', @country); SET @d3 = SCOPE_IDENTITY();
DECLARE @c int, @cx int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC7 Men', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC7 Women', 1, 1); SET @cx = SCOPE_IDENTITY();
DECLARE @vA int, @vB int;
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC7 Province A'); SET @vA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC7 Province B'); SET @vB = SCOPE_IDENTITY();
DECLARE @p1 int, @p2 int, @p3 int, @px int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d1, @c, @vA); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d2, @c, @vA); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId) VALUES (@d3, @c, @vB); SET @p3 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d1, @cx); SET @px = SCOPE_IDENTITY();
DECLARE @h1 int, @h2 int, @h3 int, @hx int;
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p1, N'ZZ RC7 House One', 1); SET @h1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p2, N'ZZ RC7 House Two', 1); SET @h2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@p3, N'ZZ RC7 House Three', 1); SET @h3 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@px, N'ZZ RC7 House X', 1); SET @hx = SCOPE_IDENTITY();
DECLARE @pa1 int, @in1 int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d1, N'ZZRC7P1', N'ZZ RC7 Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@pa1, N'ZZRC7I1', N'ZZ RC7 School One', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'zz.rc7.i1@example.org'); SET @in1 = SCOPE_IDENTITY();

DECLARE @rA int, @rB int, @rD int, @mA int, @mB int, @mD int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zza', N'Zzrcseven A', '1970-01-01', @desig, N'0000000000', N'zz.rc7.a@example.org', N'Line', N'Town', N'00001', @country); SET @rA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d1, N'Zzb', N'Zzrcseven B', '1971-01-01', @desig, N'0000000000', N'zz.rc7.b@example.org', N'Line', N'Town', N'00001', @country); SET @rB = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d3, N'Zzd', N'Zzrcseven D', '1972-01-01', @desig, N'0000000000', N'zz.rc7.d@example.org', N'Line', N'Town', N'00001', @country); SET @rD = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@p1, @rA); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@p1, @rB); SET @mB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@p3, @rD); SET @mD = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mA, 1, @h1, 1, '2020-01-01');
DECLARE @purpose int = (SELECT TOP (1) Id FROM dbo.AbsencePurpose WHERE IsActive = 1 ORDER BY Id);
DECLARE @ministryRole int = (SELECT TOP (1) Id FROM dbo.CongregationRole WHERE IsActive = 1 AND AppliesTo = 2 AND Id <> 19 ORDER BY Id);
DECLARE @ministryRole2 int = (SELECT TOP (1) Id FROM dbo.CongregationRole WHERE IsActive = 1 AND AppliesTo = 2 AND Id NOT IN (19, @ministryRole) ORDER BY Id);

-- ===== CHECKs of scripts 390 and 403 (XACT_ABORT off: a CHECK failure then ends the statement only) =====
SET XACT_ABORT OFF;
BEGIN TRY
    UPDATE dbo.CongregationAssignment SET ApprovalStatus = 0 WHERE MemberId = @mA AND AssignmentKind = 1;
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 approval status 0 refused (CHECK v2, script 403)', 0, 547);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 approval status 0 refused (CHECK v2, script 403)', ERROR_NUMBER(), 547);
END CATCH
BEGIN TRY
    INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus) VALUES (@p1, @pa1, 1, '2020-01-01', 4);
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 approval status 4 refused', 0, 547);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 approval status 4 refused', ERROR_NUMBER(), 547);
END CATCH
SET XACT_ABORT ON;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'C3 existing rows keep a NULL status', COUNT(1), 0 FROM dbo.CongregationAssignment WHERE MemberId = @mA AND ApprovalStatus IS NOT NULL;

-- ===== houses (393) =====
DECLARE @hN int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @Name = N'ZZ RC7 House New', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @hN = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'H1 Provincial A adds a house to presence One', @hN, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p3, @Name = N'ZZ RC7 House Bad', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H2 presence of province B: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @PresenceId = @p1, @Name = N'ZZ RC7 House Bad', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H3 Local Superior insert: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @Name = N'ZZ RC7 House New', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H4 same name: -99 (Diocese rule)', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @h1, @Name = N'ZZ RC7 House One Renamed', @HouseTypeId = 1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H5 Local Superior updates own house', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @hN, @Name = N'ZZ RC7 House N2', @HouseTypeId = 1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H6 Local Superior updates another house: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @h1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H7 Local Superior deletes own house: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @h1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H8 house with a current resident: -4', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @hN, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H9 Provincial deletes the new house', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 2, @CongregationId = @c, @Id = @hx, @Name = N'ZZ RC7 Bad', @HouseTypeId = 1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H10 house of another congregation: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @h3, @Name = N'ZZ RC7 Bad', @HouseTypeId = 1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H11 house of province B for province A: 0', @v, 0);

-- ===== members (394, version 2 in 402) =====
DECLARE @mN int, @rN int;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @MemberKind = 2, @FirstName = N'Zzn', @LastName = N'Zzrcseven New', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.new@example.org', @EntryDate = '2010-01-01', @CreatedBy = 1;
SELECT @mN = m.Id, @rN = rp.Id FROM dbo.CongregationMember AS m INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId WHERE rp.LastName = N'Zzrcseven New' AND m.IsDeleted = 0;
INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'M1 Provincial adds a brother: membership created', @mN, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M2 person in diocese One, role 8, country of the diocese, e-mail, empty texts', COUNT(1), 1 FROM dbo.ReligiousPerson WHERE Id = @rN AND DioceseId = @d1 AND RoleId = 8 AND CountryId = @country AND Mobile = N'' AND Email = N'zz.rc7.new@example.org' AND City = N'' AND CreatedBy = 1;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @MemberKind = 4, @FirstName = N'Zzn', @LastName = N'Zzrcseven Sister', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.s@example.org', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M3 a sister on a men''s congregation (-6): no person', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE LastName = N'Zzrcseven Sister';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @MemberKind = 2, @FirstName = N'Zzn', @LastName = N'Zzrcseven Dates', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.dates@example.org', @EntryDate = '2010-01-01', @FirstProfessionDate = '2005-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M4 dates out of order (-7 from the Diocese rule): the person is rolled back', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE LastName = N'Zzrcseven Dates';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @PresenceId = @p1, @MemberKind = 2, @FirstName = N'Zzn', @LastName = N'Zzrcseven Local', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.l@example.org', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M5 Local Superior insert (0): no person', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE LastName = N'Zzrcseven Local';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p3, @MemberKind = 2, @FirstName = N'Zzn', @LastName = N'Zzrcseven Far', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.far@example.org', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M6 presence of province B (0): no person', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE LastName = N'Zzrcseven Far';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @MemberKind = 2, @FirstName = N'Zzn', @LastName = N'Zzrcseven Used', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.a@example.org', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M6b e-mail of another person (-9, script 402): no person', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE LastName = N'Zzrcseven Used';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @MemberKind = 2, @FirstName = N'Zzn', @LastName = N'Zzrcseven NoMail', @DateOfBirth = '1990-05-05', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M6c no e-mail (-9): no person', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE LastName = N'Zzrcseven NoMail';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @mB, @MemberKind = 2, @FirstName = N'Zzb', @LastName = N'Zzrcseven B Used', @DateOfBirth = '1971-01-01', @Email = N'zz.rc7.a@example.org', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M6d update to an e-mail of another person (-9): unchanged', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE Id = @rB AND LastName = N'Zzrcseven B Used';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M7 caller transaction kept after the refusals', @@TRANCOUNT, 1;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN, @MemberKind = 3, @FirstName = N'Zzn', @LastName = N'Zzrcseven New', @DateOfBirth = '1990-05-05', @Email = N'zz.rc7.new@example.org', @City = N'Seminary Town', @MemberStatus = 2, @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M8 update: seminarian (role 35), city, status 2', COUNT(1), 1 FROM dbo.ReligiousPerson AS rp INNER JOIN dbo.CongregationMember AS m ON m.ReligiousPersonId = rp.Id WHERE rp.Id = @rN AND rp.RoleId = 35 AND rp.City = N'Seminary Town' AND m.MemberStatus = 2;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @mB, @MemberKind = 2, @FirstName = N'Zzb', @LastName = N'Zzrcseven Changed', @DateOfBirth = '1971-01-01', @Email = N'zz.rc7.b@example.org', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M9 Local Superior updates a non-resident (0): unchanged', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE Id = @rB AND LastName = N'Zzrcseven Changed';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @mA, @MemberKind = 2, @FirstName = N'Zza', @LastName = N'Zzrcseven A Two', @DateOfBirth = '1970-01-01', @Email = N'zz.rc7.a@example.org', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M10 Local Superior updates a resident', COUNT(1), 1 FROM dbo.ReligiousPerson WHERE Id = @rA AND LastName = N'Zzrcseven A Two';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @mA, @MemberKind = 4, @FirstName = N'Zza', @LastName = N'Zzrcseven A Three', @DateOfBirth = '1970-01-01', @Email = N'zz.rc7.a@example.org', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M11 kind 4 on a men''s congregation (-6): unchanged', COUNT(1), 0 FROM dbo.ReligiousPerson WHERE Id = @rA AND LastName = N'Zzrcseven A Three';
DECLARE @mem TABLE (Id int, PresenceId int, DioceseName nvarchar(250), ReligiousPersonId int, UserId int, MemberKind tinyint, FirstName nvarchar(100), LastName nvarchar(100), MemberStatus tinyint,
                    StatusDate date, EntryDate date, FirstProfessionDate date, PerpetualProfessionDate date, HouseId int, HouseName nvarchar(200), HouseRoleName nvarchar(100), IsAway bit,
                    DateOfBirth date, Email nvarchar(255), Mobile nvarchar(20), AddressLine1 nvarchar(255), AddressLine2 nvarchar(255), City nvarchar(100), ZipCode nvarchar(20),
                    Notes nvarchar(2000), CongregationName nvarchar(250));
DELETE FROM @mem; INSERT INTO @mem EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M12 get: kind 3, diocese One, city, e-mail, no mobile (empty text answers NULL)', COUNT(1), 1 FROM @mem WHERE MemberKind = 3 AND DioceseName = N'ZZ RC7 Diocese One' AND City = N'Seminary Town' AND Email = N'zz.rc7.new@example.org' AND Mobile IS NULL AND CongregationName = N'ZZ RC7 Men';
DELETE FROM @one; INSERT INTO @one EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @Id = @mD;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M13 get a member of province B for province A: none', COUNT(1), 0 FROM @one;
DELETE FROM @mem; INSERT INTO @mem EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @mA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M14 Local Superior gets a resident (house One, Local Superior role)', COUNT(1), 1 FROM @mem WHERE HouseId = @h1;
DELETE FROM @one; INSERT INTO @one EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @mB;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M15 Local Superior gets a non-resident: none', COUNT(1), 0 FROM @one;
DELETE FROM @one; INSERT INTO @one EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 4, @CongregationId = @cx, @Id = @mA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M16 get by another congregation: none', COUNT(1), 0 FROM @one;

-- ===== assignments (396): kinds 3 to 5 Pending, the reset to Pending =====
DECLARE @aP int, @aI int, @aO int;
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mN, @AssignmentKind = 1, @TargetHouseId = @h1, @RoleId = 7, @StartDate = '2021-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 residence: no approval status', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE MemberId = @mN AND AssignmentKind = 1 AND ApprovalStatus IS NULL AND EndDate IS NULL;
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mN, @AssignmentKind = 4, @ParishId = @pa1, @RoleId = @ministryRole, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @aP = Id FROM dbo.CongregationAssignment WHERE MemberId = @mN AND AssignmentKind = 4;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 parish ministry from the portal: Pending', ApprovalStatus, 1 FROM dbo.CongregationAssignment WHERE Id = @aP;
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mN, @AssignmentKind = 3, @ParishInstitutionId = @in1, @RoleId = @ministryRole, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @aI = Id FROM dbo.CongregationAssignment WHERE MemberId = @mN AND AssignmentKind = 3;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A3 parish institution from the portal: Pending', ApprovalStatus, 1 FROM dbo.CongregationAssignment WHERE Id = @aI;
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mB, @AssignmentKind = 6, @PlaceName = N'ZZ RC7 Abroad', @RoleId = @ministryRole, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @aO = Id FROM dbo.CongregationAssignment WHERE MemberId = @mB AND AssignmentKind = 6;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A4 other / external: no approval status', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @aO AND ApprovalStatus IS NULL;
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @MemberId = @mA, @AssignmentKind = 6, @PlaceName = N'ZZ RC7 Local', @RoleId = @ministryRole, @StartDate = '2021-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A5 Local Superior insert (0): no row', COUNT(1), 0 FROM dbo.CongregationAssignment WHERE PlaceName = N'ZZ RC7 Local';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mD, @AssignmentKind = 6, @PlaceName = N'ZZ RC7 Far', @RoleId = @ministryRole, @StartDate = '2021-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A6 member of province B (0): no row', COUNT(1), 0 FROM dbo.CongregationAssignment WHERE PlaceName = N'ZZ RC7 Far';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mB, @AssignmentKind = 4, @ParishId = @pa1, @RoleId = 1, @StartDate = '2021-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A7 a house role on a ministry (-6, Diocese rule): no row', COUNT(1), 0 FROM dbo.CongregationAssignment WHERE MemberId = @mB AND AssignmentKind = 4;
UPDATE dbo.CongregationAssignment SET ApprovalStatus = 2, ApprovalNote = N'ok', ApprovedBy = 1, ApprovedAt = SYSUTCDATETIME() WHERE Id = @aP;   -- what RC8's approval will do
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @aP, @AssignmentKind = 4, @ParishId = @pa1, @RoleId = @ministryRole, @StartDate = '2021-01-01', @Notes = N'note only', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A8 approved row, notes changed: stays Approved with its note', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @aP AND ApprovalStatus = 2 AND ApprovalNote = N'ok' AND Notes = N'note only';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @aP, @AssignmentKind = 4, @ParishId = @pa1, @RoleId = @ministryRole2, @StartDate = '2021-01-01', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A9 role changed: back to Pending, decision cleared', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @aP AND ApprovalStatus = 1 AND ApprovalNote IS NULL AND ApprovedBy IS NULL AND ApprovedAt IS NULL;
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @Id = @aI, @AssignmentKind = 6, @PlaceName = N'ZZ RC7 Moved', @RoleId = @ministryRole, @StartDate = '2021-01-01', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A10 kind changed to 6: status cleared', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @aI AND AssignmentKind = 6 AND ApprovalStatus IS NULL;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @aO, @EndDate = '2022-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A11 Local Superior ends an assignment: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @aO, @EndDate = '2022-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A12 Provincial ends an assignment', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @aO, @EndDate = '2022-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A13 ended twice: -97 (Diocese rule)', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vB, @Id = @aO, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A14 province B deletes a row of province A: 0', @v, 0);
DECLARE @asg TABLE (Id int, MemberId int, PresenceId int, DioceseName nvarchar(250), FirstName nvarchar(100), LastName nvarchar(100), AssignmentKind tinyint, HouseId int, WorkId int,
                    ParishInstitutionId int, ParishId int, PlaceName nvarchar(200), PlaceCity nvarchar(100), PlaceCountryId int, PlaceCountryName nvarchar(200), TargetName nvarchar(500),
                    TargetDetail nvarchar(500), RoleId int, RoleName nvarchar(100), RoleNote nvarchar(100), IsTemporary bit, ExpectedEndDate date, StartDate date, EndDate date,
                    Notes nvarchar(1000), AssignmentStatus tinyint, ApprovalStatus tinyint, ApprovalNote nvarchar(1000));
DELETE FROM @asg; INSERT INTO @asg EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @Id = @aP;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A15 get: Pending, parish name, diocese One', COUNT(1), 1 FROM @asg WHERE ApprovalStatus = 1 AND TargetName = N'ZZ RC7 Parish One' AND DioceseName = N'ZZ RC7 Diocese One';
DELETE FROM @asg; INSERT INTO @asg EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @aO;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A16 Local Superior gets a non-resident''s assignment: none', COUNT(1), 0 FROM @asg;

-- ===== the "current" rule (scripts 400, 401) =====
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn) VALUES (@p1, @pa1, 1, '2020-01-01');
PRINT '--- V1 Parish view of parish One, action 2 (religious serving): only the member of the approved rows; the Pending kind 4 row of Zzrcseven New is NOT listed';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d1, @ParishId = @pa1;
UPDATE dbo.CongregationAssignment SET ApprovalStatus = 2 WHERE Id = @aP;
PRINT '--- V2 the same after the approval: Zzrcseven New is listed (Parish Ministry)';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d1, @ParishId = @pa1;

-- ===== absences (397) =====
DECLARE @bA int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @MemberId = @mA, @AbsencePurposeId = @purpose, @CountryId = @country, @City = N'Away Town', @StartDate = '2022-01-01', @ExpectedReturnDate = '2022-02-01', @CreatedBy = 1;
SELECT @bA = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B1 Local Superior records an absence of a resident', @bA, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @MemberId = @mB, @AbsencePurposeId = @purpose, @CountryId = @country, @City = N'Away Town', @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B2 Local Superior, non-resident: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mA, @AbsencePurposeId = @purpose, @CountryId = @country, @City = N'Away Town', @StartDate = '2022-01-15', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B3 overlapping absence: -98 (Diocese rule)', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @bA, @ReturnDate = '2022-01-20', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B4 Local Superior records the return', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vB, @Id = @bA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B5 province B deletes it: 0', @v, 0);

-- ===== formation rows (395) =====
DECLARE @fR int, @menStage int = (SELECT TOP (1) Id FROM dbo.FormationStage WHERE IsActive = 1 AND IsForWomen = 0 ORDER BY Id), @womenStage int = (SELECT TOP (1) Id FROM dbo.FormationStage WHERE IsActive = 1 AND IsForWomen = 1 ORDER BY Id);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @MemberId = @mA, @FormationStageId = @menStage, @Institution = N'ZZ RC7 Novitiate', @HeadOfInstitution = N'Head', @DateFrom = '2000-01-01', @DateTo = '2001-01-01';
SELECT @fR = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'F1 Local Superior adds a formation row of a resident', @fR, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mA, @FormationStageId = @womenStage, @Institution = N'X', @HeadOfInstitution = N'X', @DateFrom = '2000-01-01', @DateTo = '2001-01-01';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'F2 a women''s stage on a men''s congregation: -6', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mA, @FormationStageId = @menStage, @Institution = N'X', @HeadOfInstitution = N'X', @DateFrom = '2001-01-01', @DateTo = '2000-01-01';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'F3 DateTo before DateFrom: -7', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mA, @Id = @fR, @FormationStageId = @menStage, @Institution = N'ZZ RC7 Novitiate Two', @HeadOfInstitution = N'Head', @DateFrom = '2000-01-01', @DateTo = '2001-06-01';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'F4 edit the row: its id', @v, @fR);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 4, @CongregationId = @c, @ProvinceId = @vA, @MemberId = @mB, @Id = @fR, @FormationStageId = @menStage, @Institution = N'X', @HeadOfInstitution = N'X', @DateFrom = '2000-01-01', @DateTo = '2001-01-01';
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'F5 a row of another member''s person: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vB, @Id = @fR;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'F6 province B deletes the row: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @Id = @fR;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'F7 Provincial A deletes the row', @v, 1);
DECLARE @stages TABLE (Id int, Name nvarchar(100));
INSERT INTO @stages EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 3, @CongregationId = @cx;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'F8 stage options of a women''s congregation: women''s stages only', COUNT(1), (SELECT COUNT(1) FROM dbo.FormationStage WHERE IsActive = 1 AND IsForWomen = 1) FROM @stages;

-- ===== works (398) =====
DECLARE @wN int, @wX int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalWork_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @Name = N'ZZ RC7 Work', @WorkTypeId = 1, @CreatedBy = 1;
SELECT @wN = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'W1 Provincial adds a work', @wN, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalWork_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @PresenceId = @p1, @Name = N'ZZ RC7 Work L', @WorkTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W2 Local Superior adds a work: 0', @v, 0);
INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name) VALUES (@px, 1, N'ZZ RC7 Work X'); SET @wX = SCOPE_IDENTITY();
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalWork_Manage @ActionId = 2, @CongregationId = @c, @Id = @wX, @Name = N'ZZ RC7 Bad', @WorkTypeId = 1, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W3 work of another congregation: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalWork_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @wN, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W4 Provincial deletes the work', @v, 1);

-- ===== parish proposals (399) =====
DECLARE @pa2 int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d1, N'ZZRC7P2', N'ZZ RC7 Parish Two', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00002', @country, N'0000000000'); SET @pa2 = SCOPE_IDENTITY();
EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @ParishId = @pa2, @LinkKind = 2, @StartedOn = '2023-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P1 proposed Entrusted link: Pending', ApprovalStatus, 1 FROM dbo.CongregationParish WHERE PresenceId = @p1 AND ParishId = @pa2;
EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p1, @ParishId = @pa2, @LinkKind = 1, @StartedOn = '2023-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P2 the same parish again (-99): one row', COUNT(1), 1 FROM dbo.CongregationParish WHERE PresenceId = @p1 AND ParishId = @pa2;
EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 2, @CongregationId = @cx, @PresenceId = @px, @ParishId = @pa2, @LinkKind = 2, @StartedOn = '2023-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P3 Entrusted on a women''s congregation (-8): no row', COUNT(1), 0 FROM dbo.CongregationParish WHERE PresenceId = @px;
EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 2, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @PresenceId = @p1, @ParishId = @pa1, @LinkKind = 1, @StartedOn = '2023-01-01', @CreatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P4 Local Superior proposes (0): only the diocese''s link to parish One', COUNT(1), 1 FROM dbo.CongregationParish WHERE PresenceId = @p1 AND ParishId = @pa1;
PRINT '--- V3 Diocese presence get (v6) of presence One: ParishCount 1 (the diocese''s Serves In link; the Pending Entrusted proposal is not counted)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @Id = @p1;

-- ===== transfer (394 actions 6, 7) =====
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 6, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @mN, @PresenceId = @p2, @TransferDate = '2024-01-01', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T1 Local Superior transfers (0): unchanged', COUNT(1), 1 FROM dbo.CongregationMember WHERE Id = @mN AND PresenceId = @p1;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 6, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN, @PresenceId = @p3, @TransferDate = '2024-01-01', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T2 to a presence of province B (-5): unchanged', COUNT(1), 1 FROM dbo.CongregationMember WHERE Id = @mN AND PresenceId = @p1;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 6, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN, @PresenceId = @p1, @TransferDate = '2024-01-01', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T3 to its own presence (-8): no history', COUNT(1), 0 FROM dbo.CongregationMemberTransfer WHERE MemberId = @mN;
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 6, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN, @PresenceId = @p2, @TransferDate = '2024-01-01', @Notes = N'Moved', @UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T4 transfer: membership in presence Two', COUNT(1), 1 FROM dbo.CongregationMember WHERE Id = @mN AND PresenceId = @p2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T5 the same person row moved to diocese Two', COUNT(1), 1 FROM dbo.ReligiousPerson WHERE Id = @rN AND DioceseId = @d2 AND ParishId IS NULL;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T6 open assignments of kinds 1 to 5 ended on the transfer date', COUNT(1), 0 FROM dbo.CongregationAssignment WHERE MemberId = @mN AND AssignmentKind BETWEEN 1 AND 5 AND EndDate IS NULL AND IsDeleted = 0;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T7 the residence ended on 2024-01-01', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE MemberId = @mN AND AssignmentKind = 1 AND EndDate = '2024-01-01';
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T8 kind 6 stays open', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @aI AND EndDate IS NULL;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T9 one history row', COUNT(1), 1 FROM dbo.CongregationMemberTransfer WHERE MemberId = @mN AND FromPresenceId = @p1 AND ToPresenceId = @p2 AND FromDioceseId = @d1 AND ToDioceseId = @d2 AND Notes = N'Moved';
DECLARE @hist TABLE (Id int, MemberId int, FromPresenceId int, FromDioceseName nvarchar(250), ToPresenceId int, ToDioceseName nvarchar(250), TransferDate date, Notes nvarchar(1000), TransferredByName nvarchar(250));
INSERT INTO @hist EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 7, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T10 history: Diocese One to Diocese Two', COUNT(1), 1 FROM @hist WHERE FromDioceseName = N'ZZ RC7 Diocese One' AND ToDioceseName = N'ZZ RC7 Diocese Two';
DELETE FROM @one; INSERT INTO @one EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 7, @CongregationId = @c, @ProvinceId = @vB, @Id = @mN;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'T11 history for province B: none', COUNT(1), 0 FROM @one;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @Id = @mA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D1 Local Superior deletes a member: 0', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 3, @CongregationId = @c, @ProvinceId = @vA, @Id = @mN, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D2 Provincial unlinks the transferred member', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D3 the person row stays', COUNT(1), 1 FROM dbo.ReligiousPerson WHERE Id = @rN AND IsDeleted = 0;

-- ===== printed lists =====
PRINT '--- L1 member list, whole congregation: A, B (diocese One), D (diocese Three); 3 rows';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 5, @CongregationId = @c, @PageSize = 50;
PRINT '--- L2 member list, Local Superior of house One: A only';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1, @PageSize = 50;
PRINT '--- L3 assignment list of province A, approval Pending: none (the kind 4 row was approved, the kind 3 row became kind 6, both ended by the transfer)';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 6, @CongregationId = @c, @ProvinceId = @vA, @ApprovalStatus = 1;
PRINT '--- L4 parish list of province A: Parish One (Serves In, NULL status), Parish Two (Entrusted, Pending)';
EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA;
PRINT '--- L5 house list of a Local Superior of house One: House One Renamed only';
EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @h1;
PRINT '--- L6 absence options of presence Three for province A: purposes, countries, DioceseCountryId NULL';
EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 7, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @p3;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X1 Pass: usp_CongregationPortalHouse_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X2 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X2 Pass: usp_CongregationPortalMember_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X3 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X3 Pass: usp_CongregationPortalFormation_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X4 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X4 Pass: usp_CongregationPortalAssignment_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X5 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X5 Pass: usp_CongregationPortalAbsence_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPortalWork_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X6 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X6 Pass: usp_CongregationPortalWork_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 99, @CongregationId = 0; PRINT 'X7 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X7 Pass: usp_CongregationPortalParish_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC7%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC7%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzrcseven%') AS LeftoverPersons, (SELECT COUNT(1) FROM dbo.CongregationMemberTransfer) AS TransferRows;
GO
