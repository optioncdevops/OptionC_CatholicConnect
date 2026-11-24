-- Database cases of scripts 302 to 306 (phase RC4): the lookups and constraints of script 302; every ActionId of dbo.usp_CongregationAssignment_Manage and
-- dbo.usp_CongregationAbsence_Manage (success, not found, other diocese, other type, target, role, dates, current residence, kind 2 until RC5, overlap, already ended / returned,
-- derived status, abroad); dbo.usp_CongregationHouse_Manage version 2 (delete refused with current residents, Local Superior and Residents columns);
-- dbo.usp_CongregationMember_Manage version 4 (House, House Role, Away columns, House filter, the unlink ends the open assignments and nothing else);
-- dbo.usp_CongregationPresence_Manage version 4 (AwayNowCount).
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences, persons and parishes and is rolled back at the end; no row stays. Single-result actions are
-- asserted (a Pass / FAIL line per case and a summary); the lists (two result sets) are printed with the expected rows in the PRINT line. The unknown-ActionId cases run after the
-- rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-302-assignment-absence.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @none TABLE (Id int);
DECLARE @ag TABLE (Id int, MemberId int, PresenceId int, FirstName nvarchar(100), LastName nvarchar(100), AssignmentKind tinyint, HouseId int, WorkId int, ParishInstitutionId int,
                   ParishId int, PlaceName nvarchar(200), PlaceCity nvarchar(100), PlaceCountryId int, PlaceCountryName nvarchar(200), TargetName nvarchar(500),
                   TargetDetail nvarchar(500), RoleId int, RoleName nvarchar(100), RoleNote nvarchar(100), IsTemporary bit, ExpectedEndDate date, StartDate date, EndDate date,
                   Notes nvarchar(1000), AssignmentStatus tinyint);
DECLARE @bg TABLE (Id int, MemberId int, PresenceId int, FirstName nvarchar(100), LastName nvarchar(100), AbsencePurposeId int, AbsencePurposeName nvarchar(100), CountryId int,
                   CountryName nvarchar(200), City nvarchar(100), HostInstitution nvarchar(200), AddressAbroad nvarchar(255), ContactPhone nvarchar(20), ContactEmail nvarchar(255),
                   StartDate date, ExpectedReturnDate date, ReturnDate date, Notes nvarchar(1000), AbsenceStatus tinyint, IsAbroad bit);
DECLARE @pg TABLE (c01 nvarchar(max), c02 nvarchar(max), c03 nvarchar(max), c04 nvarchar(max), c05 nvarchar(max), c06 nvarchar(max), c07 nvarchar(max), c08 nvarchar(max),
                   c09 nvarchar(max), c10 nvarchar(max), c11 nvarchar(max), c12 nvarchar(max), c13 nvarchar(max), c14 nvarchar(max), c15 nvarchar(max), c16 nvarchar(max),
                   c17 nvarchar(max), c18 nvarchar(max), c19 nvarchar(max), c20 nvarchar(max), c21 nvarchar(max), c22 nvarchar(max), c23 nvarchar(max), c24 nvarchar(max),
                   c25 nvarchar(max), c26 nvarchar(max), c27 nvarchar(max), c28 nvarchar(max), c29 nvarchar(max), HouseCount int, ParishCount int, DocumentCount int,
                   MemberCount int, AwayNowCount int);
DECLARE @v int, @n int, @s nvarchar(500);
DECLARE @t date = CAST(GETDATE() AS date);

-- ===== lookups =====
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L1 roles seeded (19)', COUNT(1), 19 FROM dbo.CongregationRole;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L2 house roles 1 to 7', COUNT(1), 7 FROM dbo.CongregationRole WHERE AppliesTo = 1 AND Id BETWEEN 1 AND 7;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L3 ministry roles 8 to 19', COUNT(1), 12 FROM dbo.CongregationRole WHERE AppliesTo = 2 AND Id BETWEEN 8 AND 19;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L4 absence purposes (8)', COUNT(1), 8 FROM dbo.AbsencePurpose;

-- ===== test data =====
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @abroad int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> @country ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC4 Test Diocese', @country); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC4 Other Diocese', @country); SET @o = SCOPE_IDENTITY();

DECLARE @cm int, @cm2 int, @cw int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC4 Men One', 1, 1); SET @cm = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC4 Men Two', 1, 1); SET @cm2 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC4 Women One', 1, 1); SET @cw = SCOPE_IDENTITY();
DECLARE @pm int, @pm2 int, @pw int, @po int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm); SET @pm = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm2); SET @pm2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw); SET @pw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@o, @cm); SET @po = SCOPE_IDENTITY();

DECLARE @hA int, @hB int, @h2 int, @hO int;
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City) VALUES (@pm, N'ZZ RC4 House Alpha', 1, N'Alpha Town'); SET @hA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City) VALUES (@pm, N'ZZ RC4 House Beta', 2, N'Beta Town'); SET @hB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@pm2, N'ZZ RC4 House Two', 1); SET @h2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@po, N'ZZ RC4 House Other', 1); SET @hO = SCOPE_IDENTITY();

DECLARE @pa1 int, @pao int, @in1 int, @ino int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d, N'ZZRC4P1', N'ZZ RC4 Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@o, N'ZZRC4PO', N'ZZ RC4 Parish Other', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Other Town', N'00009', @country, N'0000000000'); SET @pao = SCOPE_IDENTITY();
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@pa1, N'ZZRC4I1', N'ZZ RC4 School', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'zz.rc4.school@example.org'); SET @in1 = SCOPE_IDENTITY();
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@pao, N'ZZRC4IO', N'ZZ RC4 School Other', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'zz.rc4.schoolo@example.org'); SET @ino = SCOPE_IDENTITY();

DECLARE @rA int, @rB int, @rC int, @rS int, @rO int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzadam', N'Zzrcfour Alpha', '1970-01-01', @desig, N'0000000000', N'zz.rc4.a@example.org', N'Line', N'Town', N'00001', @country); SET @rA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (35, @d, N'Zzben', N'Zzrcfour Beta', '2000-01-01', @desig, N'0000000000', N'zz.rc4.b@example.org', N'Line', N'Town', N'00001', @country); SET @rB = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzcarl', N'Zzrcfour Gamma', '1972-01-01', @desig, N'0000000000', N'zz.rc4.c@example.org', N'Line', N'Town', N'00001', @country); SET @rC = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (9, @d, N'Zzsara', N'Zzrcfour Sister', '1980-01-01', @desig, N'0000000000', N'zz.rc4.s@example.org', N'Line', N'Town', N'00001', @country); SET @rS = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @o, N'Zzotto', N'Zzrcfour Other', '1970-01-01', @desig, N'0000000000', N'zz.rc4.o@example.org', N'Line', N'Town', N'00001', @country); SET @rO = SCOPE_IDENTITY();
DECLARE @mA int, @mB int, @mC int, @mS int, @mO int;
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@pm, @rA); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus) VALUES (@pm, @rB, 2); SET @mB = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@pm, @rC); SET @mC = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@pw, @rS); SET @mS = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@po, @rO); SET @mO = SCOPE_IDENTITY();

-- ===== dbo.usp_CongregationAssignment_Manage: insert =====
DECLARE @a1 int, @a5 int, @a7 int, @a11 int, @a12 int, @a20 int, @a21 int, @a22 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 1, @HouseId = @hA,
    @RoleId = 1, @StartDate = '2020-01-01', @Notes = N'Residence', @CreatedBy = 1;
SELECT @a1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A1 insert residence (new id)', @a1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 1, @HouseId = @hB,
    @RoleId = 7, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A2 a second current residence', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mB, @AssignmentKind = 1, @HouseId = @h2,
    @RoleId = 7, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A3 residence in a house of another presence', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mB, @AssignmentKind = 1, @HouseId = @hA,
    @RoleId = 8, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A4 residence with a ministry role', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 8, @StartDate = '2020-02-01', @CreatedBy = 1;
SELECT @a5 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A5 insert parish ministry (new id)', @a5, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 4, @ParishId = @pao,
    @RoleId = 8, @StartDate = '2020-02-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A6 parish of another diocese', @v, -5);
DECLARE @soon date = DATEADD(DAY, 10, @t);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 3, @ParishInstitutionId = @in1,
    @RoleId = 11, @IsTemporary = 1, @ExpectedEndDate = @soon, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @a7 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A7 insert temporary parish institution (new id)', @a7, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 3, @ParishInstitutionId = @ino,
    @RoleId = 11, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A8 institution of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2, @WorkId = 1,
    @RoleId = 11, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A9 kind 2 Congregation Work before RC5', @v, -9);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 5, @PlaceName = N'Chancery',
    @RoleId = 19, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A10 role Other without a note', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 5, @PlaceName = N'Chancery',
    @PlaceCity = N'See City', @RoleId = 19, @RoleNote = N'Archivist', @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @a11 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A11 insert diocesan office, role Other with note (new id)', @a11, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 6, @PlaceName = N'Mission Hospital',
    @PlaceCity = N'Far City', @PlaceCountryId = @abroad, @RoleId = 10, @IsTemporary = 1, @ExpectedEndDate = '2021-01-01', @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @a12 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A12 insert external temporary, expected end passed (new id)', @a12, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 6, @PlaceName = N'X',
    @PlaceCountryId = 999999, @RoleId = 10, @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A13 unknown country', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 9, @IsTemporary = 1, @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A14 temporary without an expected end', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 9, @IsTemporary = 1, @ExpectedEndDate = '2019-01-01', @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A15 expected end before start', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mB, @AssignmentKind = 1, @HouseId = @hA,
    @ParishId = @pa1, @RoleId = 7, @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A16 a column of another kind', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mS, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 8, @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A17 member of the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mO, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 8, @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A18 member of another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 1, @StartDate = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A19 ministry with a house role', @v, -6);
DECLARE @in20 date = DATEADD(DAY, 20, @t);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 9, @IsTemporary = 1, @ExpectedEndDate = @in20, @StartDate = '2023-01-01', @CreatedBy = 1;
SELECT @a20 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A20 insert temporary ending in 20 days (new id)', @a20, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mB, @AssignmentKind = 1, @HouseId = @hB,
    @RoleId = 1, @StartDate = '2023-01-01', @CreatedBy = 1;
SELECT @a21 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A21 insert residence Local Superior of Beta (new id)', @a21, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mB, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 17, @StartDate = '2023-02-01', @CreatedBy = 1;
SELECT @a22 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'A22 insert ministry of B (new id)', @a22, 1);

-- ===== update, end, get, delete =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @a1, @AssignmentKind = 1, @HouseId = @hB,
    @RoleId = 2, @StartDate = '2020-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U1 update residence to Beta, Assistant Superior', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'U2 update stored', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @a1 AND HouseId = @hB AND RoleId = 2 AND UpdatedBy = 1;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @a5, @AssignmentKind = 1, @HouseId = @hA,
    @RoleId = 7, @StartDate = '2020-02-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U3 update a ministry into a second residence', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @a5, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 8, @StartDate = '2020-02-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U4 update from the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @a5, @AssignmentKind = 6, @PlaceName = N'Retreat Center',
    @PlaceCity = N'Hill', @PlaceCountryId = @abroad, @RoleId = 10, @IsTemporary = 0, @ExpectedEndDate = '2030-01-01', @StartDate = '2020-02-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U5 update kind 4 -> 6 (not temporary: expected end dropped)', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'U6 kind 6 stored, parish cleared, expected end null', COUNT(1), 1 FROM dbo.CongregationAssignment
WHERE Id = @a5 AND AssignmentKind = 6 AND ParishId IS NULL AND PlaceCountryId = @abroad AND ExpectedEndDate IS NULL;

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @a7, @EndDate = '2021-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'E1 end before start', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @a7, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'E2 end without a date', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @a7, @EndDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'E3 end today', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @a7, @EndDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'E4 end again', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @a12, @EndDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'E5 end from another diocese', @v, 0);

DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @a1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G1 get residence: Beta, Assistant Superior, Beta Town, status 1 Current', COUNT(1), 1 FROM @ag
WHERE Id = @a1 AND PresenceId = @pm AND TargetName = N'ZZ RC4 House Beta' AND TargetDetail = N'Beta Town' AND RoleName = N'Assistant Superior' AND AssignmentStatus = 1 AND LastName = N'Zzrcfour Alpha';
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @a12;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G2 get external: status 3 Overdue, country name, place', COUNT(1), 1 FROM @ag
WHERE AssignmentStatus = 3 AND PlaceCountryName IS NOT NULL AND TargetName = N'Mission Hospital' AND TargetDetail = N'Far City';
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @a7;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G3 get ended institution: status 4, Detail the parish', COUNT(1), 1 FROM @ag
WHERE AssignmentStatus = 4 AND TargetName = N'ZZ RC4 School' AND TargetDetail = N'ZZ RC4 Parish One' AND EndDate = @t;
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @a20;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G4 get temporary ending in 20 days: status 2 Ending Soon', COUNT(1), 1 FROM @ag WHERE AssignmentStatus = 2;
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @a11;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G5 get diocesan office: role Other with its note', COUNT(1), 1 FROM @ag WHERE RoleId = 19 AND RoleNote = N'Archivist' AND TargetName = N'Chancery';
DELETE FROM @none; INSERT INTO @none EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @o, @CongregationType = 1, @Id = @a1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G6 get from another diocese: no row', COUNT(1), 0 FROM @none;
DELETE FROM @none; INSERT INTO @none EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 2, @Id = @a1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G7 get from the other type: no row', COUNT(1), 0 FROM @none;

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @a11, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D1 delete', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @a11, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D2 delete again: not found', @v, 0);

-- ===== constraints (XACT_ABORT off around the expected errors) =====
SET XACT_ABORT OFF;
BEGIN TRY INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, ParishId, RoleId, StartDate) VALUES (@mC, 1, @hA, @pa1, 7, '2020-01-01'); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 CHECK target: kind 1 with a parish (547)', @v, 547);
BEGIN TRY INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, IsTemporary, StartDate) VALUES (@mC, 4, @pa1, 8, 1, '2020-01-01'); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 CHECK temporary without expected end (547)', @v, 547);
BEGIN TRY INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate, EndDate) VALUES (@mC, 4, @pa1, 8, '2020-01-01', '2019-01-01'); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C3 CHECK end before start (547)', @v, 547);
BEGIN TRY INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate) VALUES (@mA, 1, @hA, 7, '2020-01-01'); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C4 unique current residence (2601)', @v, 2601);
BEGIN TRY INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ReturnDate) VALUES (@mC, 1, @country, N'X', '2020-01-01', '2019-01-01'); SET @v = 0; END TRY BEGIN CATCH SET @v = ERROR_NUMBER(); END CATCH
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C5 CHECK absence return before start (547)', @v, 547);
SET XACT_ABORT ON;

-- ===== dbo.usp_CongregationAbsence_Manage =====
DECLARE @b1 int, @b3 int, @b4 int, @b10 int, @b11 int, @b12 int;
DECLARE @m10 date = DATEADD(DAY, -10, @t), @p20 date = DATEADD(DAY, 20, @t), @p30 date = DATEADD(DAY, 30, @t), @p40 date = DATEADD(DAY, 40, @t), @p35 date = DATEADD(DAY, 35, @t),
        @p15 date = DATEADD(DAY, 15, @t), @p25 date = DATEADD(DAY, 25, @t), @m60 date = DATEADD(DAY, -60, @t), @m5 date = DATEADD(DAY, -5, @t), @m30 date = DATEADD(DAY, -30, @t),
        @m1 date = DATEADD(DAY, -1, @t);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AbsencePurposeId = 1, @CountryId = @abroad,
    @City = N'Rome', @HostInstitution = N'University', @ContactEmail = N'zz.rc4.host@example.org', @StartDate = @m10, @ExpectedReturnDate = @p20, @CreatedBy = 1;
SELECT @b1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B1 insert absence abroad, away now (new id)', @b1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AbsencePurposeId = 6, @CountryId = @country,
    @City = N'Home', @StartDate = @t, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B2 overlapping absence', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AbsencePurposeId = 7, @CountryId = @country,
    @City = N'Retreat', @StartDate = @p30, @ExpectedReturnDate = @p40, @CreatedBy = 1;
SELECT @b3 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B3 insert planned absence after B1 (new id)', @b3, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AbsencePurposeId = 4, @CountryId = @abroad,
    @City = N'Old', @StartDate = '2020-01-01', @ExpectedReturnDate = '2020-01-31', @ReturnDate = '2020-02-01', @CreatedBy = 1;
SELECT @b4 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B4 insert a past absence with its return (new id)', @b4, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AbsencePurposeId = 4, @CountryId = @abroad,
    @City = N'Old', @StartDate = '2020-01-15', @ReturnDate = '2020-01-20', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B5 overlapping the past absence', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC, @AbsencePurposeId = 1, @CountryId = 999999,
    @City = N'X', @StartDate = '2019-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B6 unknown country', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC, @AbsencePurposeId = 99, @CountryId = @country,
    @City = N'X', @StartDate = '2019-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B7 unknown purpose', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC, @AbsencePurposeId = 1, @CountryId = @country,
    @City = N'X', @StartDate = '2019-01-01', @ExpectedReturnDate = '2018-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B8 expected return before start', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mS, @AbsencePurposeId = 1, @CountryId = @country,
    @City = N'X', @StartDate = '2019-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'B9 member of the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mB, @AbsencePurposeId = 5, @CountryId = @country,
    @City = N'Clinic Town', @StartDate = @m60, @ExpectedReturnDate = @m5, @CreatedBy = 1;
SELECT @b10 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B10 insert absence of B, expected return passed (new id)', @b10, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC, @AbsencePurposeId = 2, @CountryId = @country,
    @City = N'Inland', @StartDate = '2019-01-01', @ReturnDate = '2019-02-01', @CreatedBy = 1;
SELECT @b11 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B11 insert absence in the diocese''s country (new id)', @b11, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC, @AbsencePurposeId = 3, @CountryId = @abroad,
    @City = N'Late City', @StartDate = @m30, @ExpectedReturnDate = @m1, @CreatedBy = 1;
SELECT @b12 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'B12 insert overdue absence of C (new id)', @b12, 1);

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @b1, @ReturnDate = '2019-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R1 return before start', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @b1, @ReturnDate = @p35, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R2 a return that overlaps the planned absence', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @b10, @ReturnDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R3 record return', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @b10, @ReturnDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R4 record return again', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @b1, @ReturnDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R5 record return from another diocese', @v, 0);

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @b3, @AbsencePurposeId = 7, @CountryId = @country,
    @City = N'Retreat', @StartDate = @p15, @ExpectedReturnDate = @p25, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U7 update the planned absence into B1', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @b3, @AbsencePurposeId = 7, @CountryId = @country,
    @City = N'Retreat House', @HostInstitution = N'Abbey', @StartDate = @p30, @ExpectedReturnDate = @p40, @Notes = N'Annual', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U8 update the planned absence', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @b3, @AbsencePurposeId = 7, @CountryId = @country,
    @City = N'Retreat House', @StartDate = @p30, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U9 update from the other type', @v, 0);

DELETE FROM @bg; INSERT INTO @bg EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @b1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G8 get B1: status 2 Away, abroad', COUNT(1), 1 FROM @bg WHERE AbsenceStatus = 2 AND IsAbroad = 1 AND City = N'Rome' AND PresenceId = @pm;
DELETE FROM @bg; INSERT INTO @bg EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @b3;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G9 get B3: status 1 Planned, not abroad, updated', COUNT(1), 1 FROM @bg WHERE AbsenceStatus = 1 AND IsAbroad = 0 AND HostInstitution = N'Abbey';
DELETE FROM @bg; INSERT INTO @bg EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @b4;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G10 get B4: status 4 Returned', COUNT(1), 1 FROM @bg WHERE AbsenceStatus = 4;
DELETE FROM @bg; INSERT INTO @bg EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @b12;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G11 get B12: status 3 Overdue', COUNT(1), 1 FROM @bg WHERE AbsenceStatus = 3;
DELETE FROM @none; INSERT INTO @none EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 5, @DioceseId = @o, @CongregationType = 1, @Id = @b1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G12 get from another diocese: no row', COUNT(1), 0 FROM @none;

-- ===== house version 2, presence version 4, member version 4 =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @hB, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H1 delete a house with current residents', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @hB, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H2 delete it from another diocese: not found', @v, 0);
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate, EndDate) VALUES (@mC, 1, @hA, 7, '2015-01-01', '2016-01-01');
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @hA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H3 delete a house with ended residences only', @v, 1);

DELETE FROM @pg; INSERT INTO @pg EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @pm;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P1 presence AwayNowCount (A away, C overdue; B returned)', AwayNowCount, 2 FROM @pg;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P2 presence MemberCount unchanged', MemberCount, 3 FROM @pg;

PRINT '--- PL1 presence list (search ZZ RC4 Men): Men One AwayNowCount 2 MemberCount 3 HouseCount 1; Men Two 0 0 1';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ RC4 Men';
PRINT '--- HL1 house list of Men One: Beta, Local Superior Zzben Zzrcfour Beta, ResidentCount 2 (Alpha deleted)';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm;
PRINT '--- ML1 member list of Men One: Alpha (Beta, Assistant Superior, IsAway 1), Beta (Beta, Local Superior, IsAway 0), Gamma (no house, IsAway 1)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm;
PRINT '--- ML2 member list, House filter Beta, sort house: Alpha, Beta (2 rows)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @HouseId = @hB, @SortBy = N'house';

PRINT '--- AL1 assignment list of Men One, all: A1 (Alpha, Beta residence, 1), A5 (Alpha, Retreat Center, 1), A12 (Alpha, Mission Hospital, 3), A7 (Alpha, School, 4), A21, A22 (Beta), A20 (Gamma, 2), the ended Alpha residence of Gamma (4, inserted for H3); 8 rows';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @PageSize = 50;
PRINT '--- AL2 status 1 Current: 6 rows (not A7)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 1, @PageSize = 50;
PRINT '--- AL3 status 2 Ending In 30 Days: A20 only';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 2;
PRINT '--- AL4 status 3 Overdue: A12 only';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 3;
PRINT '--- AL5 status 4 Ended: A7 and the ended Alpha residence of Gamma';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 4;
PRINT '--- AL6 member Alpha, kind 6: A5, A12; search Mission: A12; sort startDate desc page 1 size 2 of member Alpha: A7, A5';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 6;
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Search = N'Mission';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @SortBy = N'startDate', @SortDescending = 1, @PageSize = 2;
PRINT '--- AL7 another diocese / the other type / a member of the other type: empty pages';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm;
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm;
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @MemberId = @mS;
PRINT '--- AO1 target options kind 1: house Beta (Alpha deleted); roles 1 to 7; no country';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @AssignmentKind = 1, @PresenceId = @pm;
PRINT '--- AO2 kind 3 search ZZ RC4: ZZ RC4 School (Parish One) only; roles 8 to 19';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @AssignmentKind = 3, @PresenceId = @pm, @Search = N'ZZ RC4', @PageSize = 20;
PRINT '--- AO3 kind 4 search ZZ RC4: ZZ RC4 Parish One only';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @AssignmentKind = 4, @PresenceId = @pm, @Search = N'ZZ RC4', @PageSize = 20;
PRINT '--- AO4 kind 6 (first 3 countries shown by count only), presence of the other type: no target';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 2, @AssignmentKind = 1, @PresenceId = @pm;

PRINT '--- BL1 absence list of Men One, all: Alpha B1 (2), B3 (1), B4 (4); Beta B10 (4); Gamma B11 (4), B12 (3); 6 rows';
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @PageSize = 50;
PRINT '--- BL2 status 1 Planned: B3; status 2 Away Now: B1, B12; status 3 Overdue: B12; status 4 Returned: B4, B10, B11';
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 1;
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 2;
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 3;
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Status = 4;
PRINT '--- BL3 member Gamma: B12, B11; search Rome: B1; another diocese: empty';
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @MemberId = @mC;
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Search = N'Rome';
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm;

-- ===== member version 4: unlink ends open assignments only =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @mB, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M1 unlink member B', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M2 its open residence and ministry ended today', COUNT(1), 2 FROM dbo.CongregationAssignment WHERE MemberId = @mB AND EndDate = @t AND UpdatedBy = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M3 its absence untouched', COUNT(1), 1 FROM dbo.CongregationAbsence WHERE MemberId = @mB AND IsDeleted = 0 AND ReturnDate = @t;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M4 the other members'' assignments untouched (A1, A5, A12 open)', COUNT(1), 3 FROM dbo.CongregationAssignment WHERE MemberId = @mA AND EndDate IS NULL AND IsDeleted = 0;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @mB, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M5 unlink again: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @a21, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'M6 an assignment of an unlinked member: not found', @v, 0);
DELETE FROM @pg; INSERT INTO @pg EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @pm;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'M7 presence MemberCount after the unlink', MemberCount, 2 FROM @pg;
PRINT '--- HL2 house list of Men One after the unlink: Beta, Local Superior NULL, ResidentCount 1';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'X1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X1 Pass: usp_CongregationAssignment_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'X2 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X2 Pass: usp_CongregationAbsence_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC4%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC4%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzrcfour%') AS LeftoverPersons, (SELECT COUNT(1) FROM dbo.CongregationAssignment) AS Assignments,
       (SELECT COUNT(1) FROM dbo.CongregationAbsence) AS Absences;
GO
