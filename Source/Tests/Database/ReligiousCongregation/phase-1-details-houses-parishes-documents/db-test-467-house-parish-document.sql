-- Database cases of scripts 467 to 469 (phase RC1): every ActionId of dbo.usp_CongregationHouse_Manage (1 to 6), dbo.usp_CongregationParish_Manage (1 to 6),
-- dbo.usp_CongregationDocument_Manage (1 to 5) and the changed actions 3, 4, 5 of dbo.usp_CongregationPresence_Manage version 2 (success, not found, other diocese, other type,
-- duplicate and every refusal code of the script headers), and the constraints of the new tables.
-- Everything runs inside ONE transaction on fictional dioceses, masters, presences and parishes and is rolled back at the end; no row stays. Single-result actions are asserted
-- (a Pass / FAIL line per case and a summary); the paged lists (two result sets) are printed with the expected rows in the PRINT line. The unknown-ActionId cases run after the
-- rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-467-house-parish-document.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @opt TABLE (Id int, Name nvarchar(500));
DECLARE @popt TABLE (Id int, Name nvarchar(500), City nvarchar(200));
DECLARE @del TABLE (Result int, FileName nvarchar(255));
DECLARE @dfile TABLE (Id int, PresenceId int, Title nvarchar(200), FileName nvarchar(255), OriginalFileName nvarchar(255), ContentType nvarchar(100));
DECLARE @hget TABLE (Id int, PresenceId int, Name nvarchar(200), HouseTypeId int, HouseTypeName nvarchar(100), ParishId int, ParishName nvarchar(500), City nvarchar(100),
                     EstablishedOn date, ClosedOn date, IsActive bit, BishopConsentOn date, AddressLine1 nvarchar(255), AddressLine2 nvarchar(255), StateId int, StateName nvarchar(200),
                     ZipCode nvarchar(10), CountryId int, CountryName nvarchar(200), Phone nvarchar(20), Email nvarchar(255), Notes nvarchar(1000));
DECLARE @pget TABLE (Id int, CongregationId int, CongregationName nvarchar(250), Abbreviation nvarchar(20), CongregationType tinyint, ProvinceId int, ProvinceName nvarchar(150),
                     ArrivedOn date, Status tinyint, WithdrawnOn date, AgreementSignedOn date, AgreementValidTo date, ContactName nvarchar(150), ContactEmail nvarchar(255),
                     ContactPhone nvarchar(20), Notes nvarchar(max), CanonicalRight tinyint, InstituteForm tinyint, IsClerical bit, HomeDioceseName nvarchar(500),
                     Founder nvarchar(150), FoundedPlace nvarchar(150), FoundedYear smallint, Charism nvarchar(1000), FeastDay nvarchar(100), GeneralateAddress nvarchar(255),
                     GeneralateCity nvarchar(100), GeneralateCountryName nvarchar(200), Website nvarchar(255), HouseCount int, ParishCount int, DocumentCount int);
DECLARE @v int, @f nvarchar(255), @n int;

-- ===== test data: two dioceses, masters, presences, parishes =====
DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC1 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC1 Other Diocese'); SET @o = SCOPE_IDENTITY();
DECLARE @country int = (SELECT TOP (1) s.CountryId FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId WHERE s.IsActive = 1 AND c.IsActive = 1 ORDER BY s.Id);
DECLARE @state int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = @country AND IsActive = 1 ORDER BY Id);

DECLARE @cm1 int, @cm2 int, @cm3 int, @cm4 int, @cm5 int, @cm6 int, @cw int, @cw2 int;
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsClerical, Founder, FoundedYear, Charism, Website, HomeDioceseId, GeneralateCountryId)
VALUES (1, N'ZZ RC1 Men One', N'ZM1', 2, 1, 1, N'Founder One', 1600, N'Teaching', N'https://example.org', @o, @country);
SET @cm1 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC1 Men Two', 1, 1); SET @cm2 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC1 Men Three', 1, 1); SET @cm3 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC1 Men Four', 1, 1); SET @cm4 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC1 Men Five', 1, 1); SET @cm5 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC1 Men Six', 1, 1); SET @cm6 = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC1 Women One', 1, 1); SET @cw = SCOPE_IDENTITY();
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC1 Women Two', 1, 1); SET @cw2 = SCOPE_IDENTITY();

DECLARE @pm1 int, @pm2 int, @pH int, @pL int, @pD int, @pX int, @pw int, @pE int, @po int;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ArrivedOn, ContactName) VALUES (@d, @cm1, '1990-05-01', N'Contact One'); SET @pm1 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm2); SET @pm2 = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm3); SET @pH = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm4); SET @pL = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm5); SET @pD = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cm6); SET @pX = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw); SET @pw = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @cw2); SET @pE = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@o, @cm1); SET @po = SCOPE_IDENTITY();

DECLARE @pa1 int, @pa2 int, @pa3 int, @pao int;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d, N'ZZRC1P1', N'ZZ RC1 Parish 1', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town One', N'00001', @country, N'0000000000'); SET @pa1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d, N'ZZRC1P2', N'ZZ RC1 Parish 2', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town Two', N'00002', @country, N'0000000000'); SET @pa2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@d, N'ZZRC1P3', N'ZZ RC1 Parish 3', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town Three', N'00003', @country, N'0000000000'); SET @pa3 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@o, N'ZZRC1PO', N'ZZ RC1 Parish Other', N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town O', N'00009', @country, N'0000000000'); SET @pao = SCOPE_IDENTITY();

-- ===== dbo.usp_CongregationHouse_Manage =====
DECLARE @hA int, @hB int, @h2 int, @hO int, @hX int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House Alpha', @HouseTypeId = 1,
    @ParishId = @pa1, @EstablishedOn = '2001-01-01', @City = N'Town One', @StateId = @state, @CountryId = @country, @Email = N'house@example.org', @CreatedBy = 1;
SELECT @hA = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'H1 insert house (new id)', @hA, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House Alpha', @HouseTypeId = 2, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H2 duplicate name in the presence', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House P', @HouseTypeId = 1, @ParishId = @pao, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H3 parish of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House T', @HouseTypeId = 99, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H4 house type not valid', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House D', @HouseTypeId = 1, @EstablishedOn = '2010-01-01', @ClosedOn = '2009-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H5 closed before established', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House X', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H6 insert into a presence of another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm1, @Name = N'ZZ House X', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H7 insert through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Name = N'ZZ House Beta', @HouseTypeId = 4, @IsActive = 0, @CreatedBy = 1;
SELECT @hB = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'H8 insert inactive house', @hB, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @Name = N'ZZ House Alpha', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @h2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'H9 same name in another presence', @h2, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @hA, @Name = N'ZZ House Alpha', @HouseTypeId = 2, @ParishId = @pa2,
    @EstablishedOn = '2001-01-01', @ClosedOn = '2020-01-01', @Phone = N'555', @StateId = @state, @CountryId = @country, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H10 update', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @hA, @Name = N'ZZ House Beta', @HouseTypeId = 2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H11 update to a used name', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @o, @CongregationType = 1, @Id = @hA, @Name = N'ZZ House Alpha', @HouseTypeId = 2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H12 update from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @hA, @Name = N'ZZ House Alpha', @HouseTypeId = 2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H13 update through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @hA, @Name = N'ZZ House Alpha', @HouseTypeId = 2, @ParishId = @pao, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H14 update with a parish of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @hA, @Name = N'ZZ House Alpha', @HouseTypeId = 0, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H15 update with a house type not valid', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @hA, @Name = N'ZZ House Alpha', @HouseTypeId = 2, @EstablishedOn = '2010-01-01', @ClosedOn = '2000-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H16 update closed before established', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = -1, @Name = N'ZZ Nothing', @HouseTypeId = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H17 update not found', @v, 0);
-- get by id (action 4)
DELETE FROM @hget; INSERT INTO @hget EXEC dbo.usp_CongregationHouse_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @hA;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H18 get: type 2 Friary, parish 2, closed 2020, phone, state and country names',
    (SELECT COUNT(1) FROM @hget WHERE HouseTypeName = N'Friary' AND ParishName = N'ZZ RC1 Parish 2' AND ClosedOn = '2020-01-01' AND Phone = N'555' AND StateName IS NOT NULL AND CountryName IS NOT NULL AND PresenceId = @pm1), 1);
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 4, @DioceseId = @o, @CongregationType = 1, @Id = @hA; SET @n = @@ROWCOUNT;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H19 get from another diocese: no row', @n, 0);
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 2, @Id = @hA; SET @n = @@ROWCOUNT;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H20 get through the other type: no row', @n, 0);
-- options (action 6): 9 house types, then the active houses of the presence (Alpha; Beta is inactive)
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationHouse_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H21 options: 9 types + 1 active house', (SELECT COUNT(1) FROM @opt), 10);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H21b options: the house is Alpha', (SELECT COUNT(1) FROM @opt WHERE Id = @hA AND Name = N'ZZ House Alpha'), 1);
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationHouse_Manage @ActionId = 6, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H22 options from another diocese: types only', (SELECT COUNT(1) FROM @opt), 9);
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationHouse_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H23 options through the other type: types only', (SELECT COUNT(1) FROM @opt), 9);
-- delete (action 3)
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @h2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H24 delete through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @h2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H25 delete from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @h2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H26 delete', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @h2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'H27 delete again', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationHouse_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @Name = N'ZZ House Alpha', @HouseTypeId = 1, @CreatedBy = 1;
SELECT @h2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'H28 the name of a deleted house can be used again', @h2, 1);

-- ===== dbo.usp_CongregationParish_Manage =====
DECLARE @l1 int, @l2 int, @l3 int, @l4 int, @lw int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa1, @LinkKind = 1, @StartedOn = '2010-01-01', @Notes = N'Serves', @CreatedBy = 1;
SELECT @l1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L1 Serves In link (new id)', @l1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa1, @LinkKind = 1, @StartedOn = '2011-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L2 second open link to the same parish', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pao, @LinkKind = 1, @StartedOn = '2010-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L3 parish of another diocese', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw, @ParishId = @pa3, @LinkKind = 2, @StartedOn = '2010-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L4 Entrusted on a women congregation', @v, -8);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa3, @LinkKind = 1, @StartedOn = '2010-01-01', @AgreementValidTo = '2020-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L5 agreement date on a Serves In link', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa2, @LinkKind = 2, @StartedOn = '2010-01-01', @AgreementValidTo = '2009-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L6 agreement before the start', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa2, @LinkKind = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L6b no start date', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa2, @LinkKind = 2, @StartedOn = '2010-01-01', @AgreementValidTo = '2030-01-01', @CreatedBy = 1;
SELECT @l2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L7 Entrusted link (men)', @l2, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @ParishId = @pa2, @LinkKind = 2, @StartedOn = '2012-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L8 a second congregation entrusted with the same parish', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @ParishId = @pa2, @LinkKind = 1, @StartedOn = '2012-01-01', @CreatedBy = 1;
SELECT @l3 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L9 another congregation serves in the entrusted parish', @l3, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @l3, @LinkKind = 2, @StartedOn = '2012-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L10 update to Entrusted while another congregation holds it', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa3, @LinkKind = 1, @StartedOn = '2010-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L11 insert into a presence of another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm1, @ParishId = @pa3, @LinkKind = 1, @StartedOn = '2010-01-01', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L11b insert through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @l1, @LinkKind = 1, @StartedOn = '2009-06-01', @Notes = N'Serves since 2009', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L12 update', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @o, @CongregationType = 1, @Id = @l1, @LinkKind = 1, @StartedOn = '2009-06-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L13 update from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @l1, @LinkKind = 1, @StartedOn = '2009-06-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L14 update through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @l1, @EndedOn = '2009-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L15 end before the start', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @l1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L15b end without a date', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @l1, @EndedOn = '2015-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L16 end from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @l1, @EndedOn = '2015-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L17 end', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @l1, @EndedOn = '2016-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L18 end again', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @l1, @LinkKind = 1, @StartedOn = '2016-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L19 update an ended link to start after its end', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @ParishId = @pa1, @LinkKind = 1, @StartedOn = '2018-01-01', @CreatedBy = 1;
SELECT @l4 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L20 a new open link after the old one ended', @l4, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pw, @ParishId = @pa3, @LinkKind = 1, @StartedOn = '2010-01-01', @CreatedBy = 1;
SELECT @lw = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L21 Serves In link (women)', @lw, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @lw, @LinkKind = 2, @StartedOn = '2010-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L22 update a women link to Entrusted', @v, -8);
-- parish options (action 6): pm1 has open links to pa1 (L20) and pa2 (L7) -> only pa3; without a presence every parish of the diocese; another diocese's presence -> none
DELETE FROM @popt; INSERT INTO @popt EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @Search = N'ZZ RC1 Parish', @PageSize = 20;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L23 parish options leave out the linked parishes', (SELECT COUNT(1) FROM @popt), 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L23b the option is Parish 3 with its city', (SELECT COUNT(1) FROM @popt WHERE Id = @pa3 AND City = N'Town Three'), 1);
DELETE FROM @popt; INSERT INTO @popt EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ RC1 Parish', @PageSize = 20;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L24 parish options without a presence: the 3 parishes of the diocese only', (SELECT COUNT(1) FROM @popt), 3);
DELETE FROM @popt; INSERT INTO @popt EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ RC1 Parish', @PageSize = 2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L25 parish options bounded by the page size', (SELECT COUNT(1) FROM @popt), 2);
DELETE FROM @popt; INSERT INTO @popt EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @po, @Search = N'ZZ RC1 Parish', @PageSize = 20;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L26 parish options for a presence of another diocese: none', (SELECT COUNT(1) FROM @popt), 0);
DELETE FROM @popt; INSERT INTO @popt EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm1, @Search = N'ZZ RC1 Parish', @PageSize = 20;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L27 parish options for a presence of the other type: none', (SELECT COUNT(1) FROM @popt), 0);
-- delete (action 4)
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 2, @Id = @l4, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L28 delete through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 4, @DioceseId = @o, @CongregationType = 1, @Id = @l4, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L29 delete from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @l4, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L30 delete', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @l4, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L31 delete again', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @l2, @EndedOn = '2020-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L32 end the Entrusted link', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationParish_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @l3, @LinkKind = 2, @StartedOn = '2012-01-01', @AgreementValidTo = '2032-01-01', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L33 then the other congregation can be entrusted with the parish', @v, 1);

-- ===== dbo.usp_CongregationDocument_Manage =====
DECLARE @doc1 int, @doc2 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @HouseId = @hA, @DocumentTypeId = 2, @Title = N'ZZ Consent',
    @DocumentDate = '2001-01-01', @ValidTo = '2030-01-01', @FileName = N'zz-stored-1.pdf', @OriginalFileName = N'consent.pdf', @ContentType = N'application/pdf', @SizeBytes = 1234, @CreatedBy = 1;
SELECT @doc1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'D1 insert document with a house (new id)', @doc1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @HouseId = @h2, @DocumentTypeId = 2, @Title = N'ZZ Wrong House',
    @FileName = N'zz-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D2 house of another presence', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @DocumentTypeId = 99, @Title = N'ZZ Bad Type',
    @FileName = N'zz-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D3 document type not valid', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @DocumentTypeId = 1, @Title = N'ZZ Bad Dates',
    @DocumentDate = '2020-01-01', @ValidTo = '2019-01-01', @FileName = N'zz-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D4 valid to before the document date', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm1, @DocumentTypeId = 1, @Title = N'ZZ Other',
    @FileName = N'zz-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D5 insert into a presence of another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @PresenceId = @pm1, @DocumentTypeId = 1, @Title = N'ZZ Other',
    @FileName = N'zz-x.pdf', @OriginalFileName = N'x.pdf', @ContentType = N'application/pdf', @SizeBytes = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D6 insert through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationDocument_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @DocumentTypeId = 1, @Title = N'ZZ Agreement',
    @DocumentDate = '2005-01-01', @FileName = N'zz-stored-2.png', @OriginalFileName = N'agreement.png', @ContentType = N'image/png', @SizeBytes = 99, @CreatedBy = 1;
SELECT @doc2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'D7 insert document without a house', @doc2, 1);
DELETE FROM @dfile; INSERT INTO @dfile EXEC dbo.usp_CongregationDocument_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @doc1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D8 get: stored and original file names, content type', (SELECT COUNT(1) FROM @dfile WHERE FileName = N'zz-stored-1.pdf' AND OriginalFileName = N'consent.pdf' AND ContentType = N'application/pdf'), 1);
EXEC dbo.usp_CongregationDocument_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @doc1; SET @n = @@ROWCOUNT;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D9 get from another diocese: no row', @n, 0);
EXEC dbo.usp_CongregationDocument_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @doc1; SET @n = @@ROWCOUNT;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D10 get through the other type: no row', @n, 0);
DELETE FROM @opt; INSERT INTO @opt EXEC dbo.usp_CongregationDocument_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D11 type options: 5 types', (SELECT COUNT(1) FROM @opt), 5);
DELETE FROM @del; INSERT INTO @del EXEC dbo.usp_CongregationDocument_Manage @ActionId = 2, @DioceseId = @o, @CongregationType = 1, @Id = @doc2, @UpdatedBy = 2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D12 delete from another diocese: 0 and no file name', (SELECT COUNT(1) FROM @del WHERE Result = 0 AND FileName IS NULL), 1);
DELETE FROM @del; INSERT INTO @del EXEC dbo.usp_CongregationDocument_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @doc2, @UpdatedBy = 2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D13 delete through the other type: 0', (SELECT COUNT(1) FROM @del WHERE Result = 0 AND FileName IS NULL), 1);
DELETE FROM @del; INSERT INTO @del EXEC dbo.usp_CongregationDocument_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @doc2, @UpdatedBy = 2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D14 delete returns 1 and the stored file name', (SELECT COUNT(1) FROM @del WHERE Result = 1 AND FileName = N'zz-stored-2.png'), 1);
DELETE FROM @del; INSERT INTO @del EXEC dbo.usp_CongregationDocument_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @doc2, @UpdatedBy = 2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'D15 delete again: 0', (SELECT COUNT(1) FROM @del WHERE Result = 0), 1);

-- ===== dbo.usp_CongregationPresence_Manage version 2 (actions 3, 4, 5) =====
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@pH, N'ZZ Only House', 1);
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, EndedOn) VALUES (@pL, @pa3, 1, '2000-01-01', '2001-01-01');
INSERT INTO dbo.CongregationDocument (PresenceId, DocumentTypeId, Title, FileName, OriginalFileName, ContentType, SizeBytes) VALUES (@pD, 5, N'ZZ Only Doc', N'zz-o.pdf', N'o.pdf', N'application/pdf', 1);
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, IsDeleted) VALUES (@pX, N'ZZ Deleted House', 1, 1);
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId) VALUES (@po, N'ZZ Other Diocese House', 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @pm1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S1 delete a presence with houses, links and documents', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @pH, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S2 delete a presence with only a house', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @pL, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S3 delete a presence with only an ended parish link', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @pD, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S4 delete a presence with only a document', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @po, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S5 delete another diocese''s presence that has a house: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @pH, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S6 delete a presence with a house through the other type: not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @pX, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S7 a deleted house does not block the delete', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @pE, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S8 delete a presence without children (women)', @v, 1);
-- get by id (action 4): master card and counts; pm1 has 2 live houses (Alpha, Beta), 0 current links (L20 deleted, L7 ended, L1 ended), 1 document (D1)
DELETE FROM @pget; INSERT INTO @pget EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @pm1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S9 get: master card (diocesan right, home diocese, founder, year, charism, website, generalate country)',
    (SELECT COUNT(1) FROM @pget WHERE CanonicalRight = 2 AND InstituteForm = 1 AND IsClerical = 1 AND HomeDioceseName = N'ZZ RC1 Other Diocese' AND Founder = N'Founder One' AND FoundedYear = 1600
                                  AND Charism = N'Teaching' AND Website = N'https://example.org' AND GeneralateCountryName IS NOT NULL AND ContactName = N'Contact One' AND CongregationType = 1), 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S10 get: HouseCount 2', (SELECT HouseCount FROM @pget), 2);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S11 get: ParishCount 0 (current links only)', (SELECT ParishCount FROM @pget), 0);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S12 get: DocumentCount 1', (SELECT DocumentCount FROM @pget), 1);
DELETE FROM @pget; INSERT INTO @pget EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @pm2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S13 get pm2: ParishCount 1 (the Entrusted link of L33)', (SELECT ParishCount FROM @pget), 1);
DELETE FROM @pget; INSERT INTO @pget EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @o, @CongregationType = 1, @Id = @pm1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S14 get from another diocese: no row', (SELECT COUNT(1) FROM @pget), 0);
DELETE FROM @pget; INSERT INTO @pget EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 2, @Id = @pm1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S15 get through the other type: no row', (SELECT COUNT(1) FROM @pget), 0);

-- constraints (XACT_ABORT off for the one statement, so the refused INSERT does not doom the test transaction)
SET XACT_ABORT OFF;
BEGIN TRY
    INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, AgreementValidTo) VALUES (@pm2, @pa3, 1, '2010-01-01', '2020-01-01');
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K1 CHECK refuses an agreement date on Serves In', 0, 1);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K1 CHECK refuses an agreement date on Serves In', 1, 1);
END CATCH
BEGIN TRY
    INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn) VALUES (@pm1, @pa2, 2, '2021-01-01');
    INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn) VALUES (@pH, @pa2, 2, '2021-01-01');
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K2 unique index refuses a second open Entrusted link', 0, 1);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K2 unique index refuses a second open Entrusted link', 1, 1);
END CATCH
BEGIN TRY
    INSERT INTO dbo.CongregationDocument (PresenceId, DocumentTypeId, Title, FileName, OriginalFileName, ContentType, SizeBytes) VALUES (@pm1, 1, N'ZZ Empty', N'e', N'e', N'e', 0);
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K3 CHECK refuses an empty file', 0, 1);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K3 CHECK refuses an empty file', 1, 1);
END CATCH
SET XACT_ABORT ON;

-- printed reads (two result sets each)
PRINT '--- R1 house list of pm1, sort name: ZZ House Alpha (Friary, ZZ RC1 Parish 2, closed 2020-01-01, active), ZZ House Beta (Residence, inactive); total 2';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1;
PRINT '--- R2 house list of pm1, active only, search "ZZ House B": no row, total 0; then inactive only: Beta, total 1';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @IsActive = 1, @Search = N'ZZ House B';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @IsActive = 0;
PRINT '--- R3 house list of pm1, sort type descending, page size 1, page 2: ZZ House Alpha (Friary after Residence), total 2';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @SortBy = N'type', @SortDescending = 1, @PageNumber = 2, @PageSize = 1;
PRINT '--- R4 house list of pm1 from the other diocese: no row, total 0';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @o, @CongregationType = 1, @PresenceId = @pm1;
PRINT '--- R5 parish links of pm1, all: Parish 1 (Serves In, 2009-06-01 to 2015-01-01), Parish 2 (Entrusted, agreement 2030-01-01, ended 2020-01-01); total 2 (L20 deleted)';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1;
PRINT '--- R6 parish links of pm2, current, Entrusted: Parish 2 (Entrusted since 2012-01-01, agreement 2032-01-01); total 1. Ended filter of pm2: none, total 0';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @Status = 1, @LinkKind = 2;
EXEC dbo.usp_CongregationParish_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm2, @Status = 2;
PRINT '--- R7 parish links of pm1 sorted by startedOn descending, search "ZZ RC1 Parish 2": Parish 2 only, total 1';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @SortBy = N'startedOn', @SortDescending = 1, @Search = N'ZZ RC1 Parish 2';
PRINT '--- R8 documents of pm1: ZZ Consent (Bishop''s Consent For A House, house ZZ House Alpha, 1234 bytes); total 1 (ZZ Agreement deleted). Type filter 1: none, total 0';
EXEC dbo.usp_CongregationDocument_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1;
EXEC dbo.usp_CongregationDocument_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @PresenceId = @pm1, @DocumentTypeId = 1;
PRINT '--- R9 presence list, test diocese, men, search ZZ RC1: Men Five (HouseCount 0), Men Four (0), Men One (2), Men Three (1), Men Two (1) - Men Six deleted; total 5';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ RC1';

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
BEGIN TRY EXEC dbo.usp_CongregationHouse_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'U1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U1 Pass: usp_CongregationHouse_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationParish_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'U2 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U2 Pass: usp_CongregationParish_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationDocument_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'U3 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U3 Pass: usp_CongregationDocument_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC1%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC1%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.Parish WHERE Name LIKE N'ZZ RC1%') AS LeftoverParishes, (SELECT COUNT(1) FROM dbo.CongregationHouse) AS Houses,
       (SELECT COUNT(1) FROM dbo.CongregationParish) AS ParishLinks, (SELECT COUNT(1) FROM dbo.CongregationDocument) AS Documents;
GO
