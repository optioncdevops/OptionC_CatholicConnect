-- Database cases of scripts 330 to 335 (phase RC5): the lookup and the foreign key of script 330; every ActionId of dbo.usp_CongregationWork_Manage (success, not found,
-- other diocese, other type, parish and institution rules, type, dates, duplicate name, delete refused with current assignments, head); kind 2 of
-- dbo.usp_CongregationAssignment_Manage version 3 (insert, refusals, names, update, end); dbo.usp_CongregationPresence_Manage version 5 (delete refused with works,
-- WorkCount); dbo.usp_CongregationParishView_Get (the related congregations, the religious serving, the profile, the diocese and parish scope); the menu row of script 335.
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences, persons and parishes and is rolled back at the end; no row stays. Single-result actions are
-- asserted (a Pass / FAIL line per case and a summary); the lists and the profile (several result sets) are printed with the expected rows in the PRINT line. The
-- unknown-ActionId cases run after the rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-330-work-parish-view.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @none TABLE (Id int);
DECLARE @wg TABLE (Id int, PresenceId int, Name nvarchar(200), WorkTypeId int, WorkTypeName nvarchar(100), ParishId int, ParishName nvarchar(250), ParishInstitutionId int,
                   ParishInstitutionName nvarchar(250), City nvarchar(100), StartedOn date, EndedOn date, IsActive bit, HeadName nvarchar(300), AddressLine1 nvarchar(255),
                   AddressLine2 nvarchar(255), StateId int, StateName nvarchar(200), ZipCode nvarchar(10), CountryId int, CountryName nvarchar(200), Phone nvarchar(20),
                   Email nvarchar(255), Website nvarchar(255), Notes nvarchar(1000));
DECLARE @ag TABLE (Id int, MemberId int, PresenceId int, FirstName nvarchar(100), LastName nvarchar(100), AssignmentKind tinyint, HouseId int, WorkId int, ParishInstitutionId int,
                   ParishId int, PlaceName nvarchar(200), PlaceCity nvarchar(100), PlaceCountryId int, PlaceCountryName nvarchar(200), TargetName nvarchar(500),
                   TargetDetail nvarchar(500), RoleId int, RoleName nvarchar(100), RoleNote nvarchar(100), IsTemporary bit, ExpectedEndDate date, StartDate date, EndDate date,
                   Notes nvarchar(1000), AssignmentStatus tinyint);
DECLARE @pg TABLE (c01 nvarchar(max), c02 nvarchar(max), c03 nvarchar(max), c04 nvarchar(max), c05 nvarchar(max), c06 nvarchar(max), c07 nvarchar(max), c08 nvarchar(max),
                   c09 nvarchar(max), c10 nvarchar(max), c11 nvarchar(max), c12 nvarchar(max), c13 nvarchar(max), c14 nvarchar(max), c15 nvarchar(max), c16 nvarchar(max),
                   c17 nvarchar(max), c18 nvarchar(max), c19 nvarchar(max), c20 nvarchar(max), c21 nvarchar(max), c22 nvarchar(max), c23 nvarchar(max), c24 nvarchar(max),
                   c25 nvarchar(max), c26 nvarchar(max), c27 nvarchar(max), c28 nvarchar(max), c29 nvarchar(max), HouseCount int, ParishCount int, DocumentCount int,
                   MemberCount int, AwayNowCount int, WorkCount int);
DECLARE @v int;
DECLARE @t date = CAST(GETDATE() AS date);

-- ===== script 330 and 335 =====
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L1 work types seeded (11)', COUNT(1), 11 FROM dbo.CongregationWorkType WHERE Id BETWEEN 1 AND 11 AND IsActive = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L2 FK_CongregationAssignment_CongregationWork exists and is trusted', COUNT(1), 1 FROM sys.foreign_keys
WHERE name = N'FK_CongregationAssignment_CongregationWork' AND is_not_trusted = 0 AND is_disabled = 0;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'L3 Parish feature 113 /religious-congregations active', COUNT(1), 1 FROM Parish.ModuleFeature
WHERE Id = 113 AND RoutePath = N'/religious-congregations' AND Kind = 1 AND IsActive = 1;
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'L4 feature 113 has the rights of feature 100 (same rows)', (SELECT COUNT(1) FROM Parish.ModuleRight WHERE FeatureId = 113), (SELECT COUNT(1) FROM Parish.ModuleRight WHERE FeatureId = 100);

-- ===== test data =====
DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC5 Test Diocese', @country); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC5 Other Diocese', @country); SET @o = SCOPE_IDENTITY();

DECLARE @cm int, @cw int, @cw2 int;
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC5 Men One', N'ZMO', 1, 1); SET @cm = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC5 Women One', 1, 1); SET @cw = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC5 Women Two', 1, 1); SET @cw2 = SCOPE_IDENTITY();
DECLARE @pm int, @pw int, @pw2 int, @po int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm); SET @pm = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw); SET @pw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw2); SET @pw2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@o, @cm); SET @po = SCOPE_IDENTITY();

DECLARE @pa1 int, @pa2 int, @pao int, @in1 int, @in2 int, @ino int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d, N'ZZRC5P1', N'ZZ RC5 Parish One', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d, N'ZZRC5P2', N'ZZ RC5 Parish Two', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Parish Town', N'00002', @country, N'0000000000'); SET @pa2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@o, N'ZZRC5PO', N'ZZ RC5 Parish Other', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Other Town', N'00009', @country, N'0000000000'); SET @pao = SCOPE_IDENTITY();
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@pa1, N'ZZRC5I1', N'ZZ RC5 School One', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', N'zz.rc5.i1@example.org'); SET @in1 = SCOPE_IDENTITY();
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@pa2, N'ZZRC5I2', N'ZZ RC5 School Two', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00002', @country, N'0000000000', N'zz.rc5.i2@example.org'); SET @in2 = SCOPE_IDENTITY();
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@pao, N'ZZRC5IO', N'ZZ RC5 School Other', 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00009', @country, N'0000000000', N'zz.rc5.io@example.org'); SET @ino = SCOPE_IDENTITY();

DECLARE @rA int, @rS int, @rO int, @mA int, @mS int, @mO int;
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @d, N'Zzadam', N'Zzrcfive Alpha', '1970-01-01', @desig, N'0000000000', N'zz.rc5.a@example.org', N'Line', N'Town', N'00001', @country); SET @rA = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (9, @d, N'Zzsara', N'Zzrcfive Sister', '1980-01-01', @desig, N'0000000000', N'zz.rc5.s@example.org', N'Line', N'Town', N'00001', @country); SET @rS = SCOPE_IDENTITY();
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
VALUES (8, @o, N'Zzotto', N'Zzrcfive Other', '1970-01-01', @desig, N'0000000000', N'zz.rc5.o@example.org', N'Line', N'Town', N'00001', @country); SET @rO = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@pm, @rA); SET @mA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@pw, @rS); SET @mS = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId) VALUES (@po, @rO); SET @mO = SCOPE_IDENTITY();

-- ===== dbo.usp_CongregationWork_Manage: insert =====
DECLARE @wA int, @wB int, @wW int, @wO int, @wP int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work Alpha', @WorkTypeId = 2,
    @ParishId = @pa1, @StartedOn = '1990-01-01', @City = N'Alpha City', @Website = N'https://alpha.example.org', @CreatedBy = 1;
SELECT @wA = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'W1 insert a work located in a parish (new id)', @wA, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work Alpha', @WorkTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W2 a second live work with the name', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work X', @WorkTypeId = 1, @ParishId = @pao, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W3 parish of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work X', @WorkTypeId = 1, @ParishInstitutionId = @ino, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W4 institution of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work X', @WorkTypeId = 1, @ParishId = @pa1,
    @ParishInstitutionId = @in2, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W5 institution of another parish than the one given', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work Beta', @WorkTypeId = 1, @ParishInstitutionId = @in1, @CreatedBy = 1;
SELECT @wB = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'W6 insert a work that is a parish institution (new id)', @wB, 1);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'W7 its parish is set to the institution''s parish', COUNT(1), 1 FROM dbo.CongregationWork WHERE Id = @wB AND ParishId = @pa1 AND ParishInstitutionId = @in1;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work X', @WorkTypeId = 99, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W8 unknown work type', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @Name = N'ZZ RC5 Work X', @WorkTypeId = 1,
    @StartedOn = '2001-01-02', @EndedOn = '2001-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W9 ended before started', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pw, @Name = N'ZZ RC5 Work X', @WorkTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W10 a presence of the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @po, @Name = N'ZZ RC5 Work X', @WorkTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'W11 a presence of another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw, @Name = N'ZZ RC5 Work Women', @WorkTypeId = 4, @ParishId = @pa2, @CreatedBy = 1;
SELECT @wW = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'W12 insert a women''s work (new id)', @wW, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @PresenceId = @po, @Name = N'ZZ RC5 Work Other', @WorkTypeId = 1, @CreatedBy = 1;
SELECT @wO = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'W13 insert a work in the other diocese (new id)', @wO, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw2, @Name = N'ZZ RC5 Work Only', @WorkTypeId = 11, @CreatedBy = 1;
SELECT @wP = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'W14 insert the only row of presence Women Two (new id)', @wP, 1);

-- ===== update, get =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @wA, @Name = N'ZZ RC5 Work Alpha', @WorkTypeId = 2,
    @ParishId = @pa1, @StartedOn = '1990-01-01', @City = N'Alpha City', @Phone = N'5550001', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U1 update', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @wA, @Name = N'ZZ RC5 Work Alpha', @WorkTypeId = 2, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U2 update from the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @wA, @Name = N'ZZ RC5 Work Beta', @WorkTypeId = 2, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U3 rename to another work''s name', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 2, @DioceseId = @o, @CongregationType = 1, @Id = @wA, @Name = N'ZZ RC5 Work Alpha', @WorkTypeId = 2, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'U4 update from another diocese', @v, 0);
DELETE FROM @wg; INSERT INTO @wg EXEC dbo.usp_CongregationWork_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @wA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G1 get: type High School, parish, phone, website', COUNT(1), 1 FROM @wg
WHERE WorkTypeName = N'High School' AND ParishName = N'ZZ RC5 Parish One' AND Phone = N'5550001' AND Website IS NULL AND HeadName IS NULL;
DELETE FROM @wg; INSERT INTO @wg EXEC dbo.usp_CongregationWork_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @wB;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G2 get: the institution name', COUNT(1), 1 FROM @wg WHERE ParishInstitutionName = N'ZZ RC5 School One';
DELETE FROM @none; INSERT INTO @none EXEC dbo.usp_CongregationWork_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 2, @Id = @wA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'G3 get from the other type: no row', COUNT(1), 0 FROM @none;

-- ===== assignment version 3: kind 2 =====
DECLARE @k1 int, @k2 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2, @WorkId = @wW,
    @RoleId = 12, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @k1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'K1 kind 2 to a work of another congregation of the diocese (new id)', @k1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2, @WorkId = @wO,
    @RoleId = 12, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K2 kind 2 to a work of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2, @WorkId = @wA, @ParishId = @pa1,
    @RoleId = 12, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K3 kind 2 with a column of another kind', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2, @WorkId = @wA,
    @RoleId = 1, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K4 kind 2 with a house role', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2, @WorkId = 2147483647,
    @RoleId = 12, @StartDate = '2022-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K5 kind 2 to an unknown work', @v, -5);
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @k1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'K6 get: the work name and its congregation', COUNT(1), 1 FROM @ag
WHERE WorkId = @wW AND TargetName = N'ZZ RC5 Work Women' AND TargetDetail = N'ZZ RC5 Women One' AND AssignmentKind = 2;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @k1, @AssignmentKind = 2, @WorkId = @wA,
    @RoleId = 11, @StartDate = '2022-01-01', @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K7 update to the own work Alpha as Principal', @v, 1);
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @k1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'K8 get after the update: Alpha, abbreviation ZMO', COUNT(1), 1 FROM @ag WHERE TargetName = N'ZZ RC5 Work Alpha' AND TargetDetail = N'ZMO';
DELETE FROM @wg; INSERT INTO @wg EXEC dbo.usp_CongregationWork_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @wA;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'H1 the head of Alpha is the Principal', COUNT(1), 1 FROM @wg WHERE HeadName = N'Zzadam Zzrcfive Alpha';
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @MemberId = @mS, @AssignmentKind = 2, @WorkId = @wW,
    @RoleId = 14, @IsTemporary = 1, @ExpectedEndDate = '2000-01-01', @StartDate = '1999-01-01', @CreatedBy = 1;
SELECT @k2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'K9 the sister to her own work (temporary, overdue) (new id)', @k2, 1);

-- ===== work delete guard =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @wA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D1 delete a work with a current assignment', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @k1, @EndDate = @t, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D2 end that assignment today', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @wA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D3 delete from the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @wA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D4 delete with ended assignments only', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @wA, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D5 delete again', @v, 0);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D6 the ended assignment keeps its WorkId', COUNT(1), 1 FROM dbo.CongregationAssignment WHERE Id = @k1 AND WorkId = @wA AND EndDate = @t;
DELETE FROM @ag; INSERT INTO @ag EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @k1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'D7 the history still names the deleted work', COUNT(1), 1 FROM @ag WHERE TargetName = N'ZZ RC5 Work Alpha' AND AssignmentStatus = 4;

-- ===== presence version 5 =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @pw2, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P1 delete a presence with a work only', @v, -4);
DELETE FROM @pg; INSERT INTO @pg EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @pm;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'P2 WorkCount of Men One (Beta; Alpha deleted)', WorkCount, 1 FROM @pg;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationWork_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @wP, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P3 delete that work', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @pw2, @UpdatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P4 then the presence delete', @v, 1);

-- ===== lists and options (printed) =====
PRINT '--- WL1 work list of Men One: ZZ RC5 Work Beta (Elementary School, Parish One, School One, head NULL), total 1';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm;
PRINT '--- WL2 work list of Men One from the other type and from another diocese: empty, 0; type filter 4: empty, 0';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm;
EXEC dbo.usp_CongregationWork_Manage @ActionId = 5, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm;
EXEC dbo.usp_CongregationWork_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @WorkTypeId = 4;
PRINT '--- WO1 work options of the diocese, search ZZ RC5: 11 types; works Beta (ZMO), Women (ZZ RC5 Women One); not Other, not the deleted ones';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PageSize = 20, @Search = N'ZZ RC5';
PRINT '--- AO1 assignment target options kind 2, search ZZ RC5: the same two works; the 12 ministry roles; no country';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm, @AssignmentKind = 2, @PageSize = 20, @Search = N'ZZ RC5';
PRINT '--- AL1 assignments of Alpha, kind 2: the ended Alpha row (place ZZ RC5 Work Alpha, status 4)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 2;

-- ===== dbo.usp_CongregationParishView_Get =====
-- Parish One: Women One linked Serves In (and its sister teaches at School One, kind 3), Men One has work Beta located there (and Alpha serves the parish, kind 4);
-- Parish Two: Women One's work; Men One's house. Rows that must NOT show: an ended kind 4, the other diocese's member, a withdrawn link.
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn) VALUES (@pw, @pa1, 1, '2015-05-01');
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, EndedOn) VALUES (@pm, @pa2, 2, '2010-01-01', '2012-01-01');
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, ParishId, City) VALUES (@pm, N'ZZ RC5 House Two', 2, @pa2, N'Two Town');
DECLARE @s1 int, @s2 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @mA, @AssignmentKind = 4, @ParishId = @pa1,
    @RoleId = 9, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @s1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'V0a Alpha serves Parish One (new id)', @s1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @MemberId = @mS, @AssignmentKind = 3, @ParishInstitutionId = @in1,
    @RoleId = 12, @IsTemporary = 1, @ExpectedEndDate = @t, @StartDate = '2021-01-01', @CreatedBy = 1;
SELECT @s2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'V0b the sister teaches at School One, ending today (new id)', @s2, 1);
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate, EndDate) VALUES (@mA, 4, @pa1, 10, '2000-01-01', '2001-01-01');
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate) VALUES (@mO, 4, @pa1, 10, '2000-01-01');
PRINT '--- V1 congregations of Parish One: Men One (link NULL, houses 0, works 1, serving 1), Women One (link 1 since 2015-05-01, houses 0, works 0, serving 1); total 2';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @d, @ParishId = @pa1;
PRINT '--- V2 the same, type 2, sort link desc: Women One only; search ZMO: Men One only';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @d, @ParishId = @pa1, @CongregationType = 2, @SortBy = N'link', @SortDescending = 1;
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @d, @ParishId = @pa1, @Search = N'ZMO';
PRINT '--- V3 congregations of Parish Two: Men One (house 1, the ended Entrusted link not shown: link NULL), Women One (work 1, serving 1: the sister''s overdue kind 2); total 2';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @d, @ParishId = @pa2;
PRINT '--- V4 Parish One with the other diocese''s id: empty, 0';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @o, @ParishId = @pa1;
PRINT '--- V5 religious serving in Parish One: Zzadam Alpha (Men One, Parish One, Associate Pastor, status 1), Zzsara Sister (Women One, School One, Teacher, temporary, status 2); total 2';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa1;
PRINT '--- V6 the same, sort role desc: Teacher, Associate Pastor; search Zzsara: the sister only; type 1: Alpha only';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa1, @SortBy = N'role', @SortDescending = 1;
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa1, @Search = N'Zzsara';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa1, @CongregationType = 1;
PRINT '--- V7 religious serving in Parish Two: the sister at ZZ RC5 Work Women (kind 2, Nurse, temporary, status 3); total 1';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa2;
PRINT '--- V8 profile of Women One from Parish One: link 1 since 2015-05-01; no house; no work';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 3, @DioceseId = @d, @ParishId = @pa1, @Id = @pw;
PRINT '--- V9 profile of Men One from Parish Two: abbreviation ZMO, link NULL; house ZZ RC5 House Two (Friary); no work';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 3, @DioceseId = @d, @ParishId = @pa2, @Id = @pm;
PRINT '--- V10 profile of the other diocese''s presence, and of Women One from Parish One with the other diocese: no rows in the three sets';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 3, @DioceseId = @d, @ParishId = @pa1, @Id = @po;
EXEC dbo.usp_CongregationParishView_Get @ActionId = 3, @DioceseId = @o, @ParishId = @pa1, @Id = @pw;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationWork_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'X1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X1 Pass: usp_CongregationWork_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationParishView_Get @ActionId = 99, @DioceseId = 0, @ParishId = 0; PRINT 'X2 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('X2 Pass: usp_CongregationParishView_Get 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC5%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC5%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzrcfive%') AS LeftoverPersons, (SELECT COUNT(1) FROM dbo.CongregationWork) AS Works,
       (SELECT COUNT(1) FROM dbo.CongregationAssignment) AS Assignments;
GO
