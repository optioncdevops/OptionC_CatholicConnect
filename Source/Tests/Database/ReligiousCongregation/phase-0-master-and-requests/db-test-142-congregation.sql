-- Database cases of scripts 142 to 146 (phase RC0): every ActionId of dbo.usp_Congregation_Manage, dbo.usp_CongregationProvince_Manage, dbo.usp_CongregationRequest_Manage and
-- dbo.usp_CongregationPresence_Manage (success, not found, duplicate, invalid, other diocese, other type), the approval transaction and the constraints.
-- Everything runs inside ONE transaction on fictional dioceses and is rolled back at the end; no row stays. Single-result actions are asserted (a Pass / FAIL line per case and a
-- summary); the multi-result reads (lists, options, get with similar names) are printed with the expected rows in the PRINT line. The unknown-ActionId cases run after the rollback.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-142-congregation.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @d2 TABLE (Result int, PreviousLogoFileName nvarchar(255));
DECLARE @a TABLE (Result int, CongregationId int, PresenceId int);
DECLARE @v int, @f nvarchar(255);

DECLARE @d int, @o int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Other Diocese'); SET @o = SCOPE_IDENTITY();
DECLARE @country int = (SELECT TOP (1) s.CountryId FROM dbo.State AS s INNER JOIN dbo.Country AS c ON c.Id = s.CountryId WHERE s.IsActive = 1 AND c.IsActive = 1 ORDER BY s.Id);
DECLARE @state int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = @country AND IsActive = 1 ORDER BY Id);
DECLARE @otherCountry int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> @country ORDER BY Id);

-- ===== dbo.usp_Congregation_Manage =====
DECLARE @c1 int, @c2 int, @c3 int, @cw int, @cfree int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ RC0 Society Alpha', @Abbreviation = N'ZZA', @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 1, @HomeDioceseId = @d, @CreatedBy = 1;
SELECT @c1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'C1 insert men congregation (new id)', @c1, 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1b pontifical right stores no home diocese', (SELECT CASE WHEN HomeDioceseId IS NULL THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = @c1), 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ RC0 Society Alpha', @CanonicalRight = 1, @InstituteForm = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 duplicate name in the same type', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 2, @Name = N'ZZ RC0 Society Alpha', @CanonicalRight = 2, @InstituteForm = 1, @IsClerical = 1, @HomeDioceseId = @d, @CreatedBy = 1;
SELECT @cw = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'C3 same name in the other type (women, diocesan right)', @cw, 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C3b women congregation stores no IsClerical', (SELECT CASE WHEN IsClerical IS NULL AND HomeDioceseId = @d THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = @cw), 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ RC0 Bad Home', @CanonicalRight = 2, @InstituteForm = 1, @HomeDioceseId = -1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C4 home diocese not valid', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ RC0 Bad Country', @CanonicalRight = 1, @InstituteForm = 1, @GeneralateCountryId = -1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C5 generalate country not valid', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ RC0 Society Beta', @Abbreviation = N'ZZB', @CanonicalRight = 1, @InstituteForm = 2, @IsClerical = 0, @GeneralateCountryId = @country, @CreatedBy = 1;
SELECT @c2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'C6 insert second men congregation', @c2, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ RC0 Society Free', @CanonicalRight = 1, @InstituteForm = 1, @CreatedBy = 1;
SELECT @cfree = Result FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c1, @CongregationType = 1, @Name = N'ZZ RC0 Society Alpha', @Abbreviation = N'ZZA1', @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 1, @Charism = N'Teaching', @FoundedYear = 1540, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C7 update', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = -1, @CongregationType = 1, @Name = N'ZZ RC0 Nothing', @CanonicalRight = 1, @InstituteForm = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C8 update not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c2, @CongregationType = 1, @Name = N'ZZ RC0 Society Alpha', @CanonicalRight = 1, @InstituteForm = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C9 update to a name used in the type', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c2, @CongregationType = 2, @Name = N'ZZ RC0 Society Beta', @CanonicalRight = 1, @InstituteForm = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C10 type change while not present anywhere is allowed', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c2, @CongregationType = 1, @Name = N'ZZ RC0 Society Beta', @CanonicalRight = 1, @InstituteForm = 2, @IsClerical = 0, @UpdatedBy = 2;
-- logo (actions 7, 8)
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 7, @Id = @c1, @LogoFileName = N'first.png', @UpdatedBy = 2;
SELECT @v = Result, @f = PreviousLogoFileName FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C11 set logo (no previous file)', CASE WHEN @v = 1 AND @f IS NULL THEN 1 ELSE 0 END, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 7, @Id = @c1, @LogoFileName = N'second.png', @UpdatedBy = 2;
SELECT @v = Result, @f = PreviousLogoFileName FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C12 replace logo returns the replaced file', CASE WHEN @v = 1 AND @f = N'first.png' THEN 1 ELSE 0 END, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 7, @Id = -1, @LogoFileName = N'x.png', @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C13 set logo not found', @v, 0);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 8, @Id = @c1, @UpdatedBy = 2;
SELECT @v = Result, @f = PreviousLogoFileName FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C14 clear logo returns the file', CASE WHEN @v = 1 AND @f = N'second.png' THEN 1 ELSE 0 END, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 8, @Id = @c1, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C15 clear logo when there is none', @v, 0);

-- ===== dbo.usp_CongregationProvince_Manage =====
DECLARE @p1 int, @p2 int, @pw int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @c1, @Name = N'ZZ East Province', @City = N'Town', @CountryId = @country, @StateId = @state, @ProvincialSuperior = N'Fr. Test', @CreatedBy = 1;
SELECT @p1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'P1 insert province', @p1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @c1, @Name = N'ZZ East Province', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P2 duplicate province name in the congregation', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = -1, @Name = N'ZZ Orphan', @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P3 congregation not found', @v, -95);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @c1, @Name = N'ZZ Bad Country', @CountryId = -1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P4 country not valid', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @c1, @Name = N'ZZ Bad State', @CountryId = @otherCountry, @StateId = @state, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P5 state not in the country', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @c1, @Name = N'ZZ West Province', @CreatedBy = 1;
SELECT @p2 = Result FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @cw, @Name = N'ZZ Sisters Province', @CreatedBy = 1;
SELECT @pw = Result FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 2, @Id = @p1, @Name = N'ZZ East Province', @City = N'City', @CountryId = @country, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P6 update province', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 2, @Id = @p2, @Name = N'ZZ East Province', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P7 update to a used province name', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 2, @Id = -1, @Name = N'ZZ Nothing', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P8 update province not found', @v, 0);

-- ===== dbo.usp_CongregationPresence_Manage =====
DECLARE @s1 int, @s2 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @CongregationId = @c1, @ProvinceId = @p1, @ArrivedOn = '1990-05-01', @CreatedBy = 1;
SELECT @s1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S1 add congregation to the diocese (men menu)', @s1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @CongregationId = @c1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S2 add it again', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @CongregationId = @cw, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S3 women congregation through the men menu', @v, -5);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @CongregationId = @c2, @ProvinceId = @p1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S4 province of another congregation', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @CongregationId = @cw, @ProvinceId = @pw, @CreatedBy = 1;
SELECT @s2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S5 add women congregation (women menu)', @s2, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @s1, @ProvinceId = @p2, @ArrivedOn = '1991-01-01', @Status = 1, @ContactName = N'Contact', @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S6 update presence', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 2, @DioceseId = @o, @CongregationType = 1, @Id = @s1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S7 update from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 2, @Id = @s1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S8 update through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @s1, @Status = 2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S9 withdrawn without a date', @v, -7);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @s1, @ProvinceId = @pw, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S10 update with a province of another congregation', @v, -6);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @s1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S11 delete through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @o, @CongregationType = 1, @Id = @s1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S12 delete from another diocese', @v, 0);

-- in-use rules of the master and the province, and the type lock
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c1, @CongregationType = 2, @Name = N'ZZ RC0 Society Alpha Renamed', @CanonicalRight = 1, @InstituteForm = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C16 type change while present in a diocese', @v, -96);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @c1, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C17 delete a congregation present in a diocese', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = @p2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P9 delete a province a presence uses', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = @p1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P10 delete a free province', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = @p1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P11 delete the deleted province again', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @cfree, @Name = N'ZZ Free Province', @CreatedBy = 1;
DECLARE @pf int; SELECT @pf = Result FROM @r;
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @cfree, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C18 delete a congregation with a province', @v, -4);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = @pf, @UpdatedBy = 2;
EXEC dbo.usp_Congregation_Manage @ActionId = 7, @Id = @cfree, @LogoFileName = N'free.png', @UpdatedBy = 2;
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @cfree, @UpdatedBy = 2;
SELECT @v = Result, @f = PreviousLogoFileName FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C19 delete a free congregation returns its logo file', CASE WHEN @v = 1 AND @f = N'free.png' THEN 1 ELSE 0 END, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @cfree, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C20 delete not found', @v, 0);

-- ===== dbo.usp_CongregationRequest_Manage =====
DECLARE @q1 int, @q2 int, @q3 int, @q4 int, @q5 int;
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @Name = N'ZZ RC0 New Order', @Abbreviation = N'ZNO', @ProvinceName = N'ZZ New Province', @Website = N'https://example.org', @CreatedBy = 5;
SELECT @q1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'R1 send a request (men)', @q1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @Name = N'ZZ RC0 New Order', @CreatedBy = 5;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R2 second pending request with the same name', @v, -99);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @Name = N'ZZ RC0 Society Alpha', @CreatedBy = 5;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R3 request for a congregation already present in the diocese', @v, -98);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 2, @Name = N'ZZ RC0 New Order', @CreatedBy = 5;
SELECT @q2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'R4 same name in the women menu is another request', @q2, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 2, @Id = @q2, @DioceseId = @o, @CongregationType = 2, @UpdatedBy = 5;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R5 withdraw from another diocese', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 2, @Id = @q2, @DioceseId = @d, @CongregationType = 1, @UpdatedBy = 5;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R6 withdraw through the other type', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 2, @Id = @q2, @DioceseId = @d, @CongregationType = 2, @UpdatedBy = 5;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R7 withdraw a pending request', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 2, @Id = @q2, @DioceseId = @d, @CongregationType = 2, @UpdatedBy = 5;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R8 withdraw it again (not pending)', @v, -97);
-- approve as new: master, province, presence and request in one transaction
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @q1, @CongregationId = NULL, @UpdatedBy = 7;
DECLARE @newC int, @newP int; SELECT @v = Result, @newC = CongregationId, @newP = PresenceId FROM @a;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R9 approve as new', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R9b master created from the request (type 1, name, abbreviation, website, pontifical)',
    (SELECT COUNT(1) FROM dbo.Congregation WHERE Id = @newC AND CongregationType = 1 AND Name = N'ZZ RC0 New Order' AND Abbreviation = N'ZNO' AND Website = N'https://example.org' AND CanonicalRight = 1 AND CreatedBy = 7), 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R9c presence created for the requesting diocese with the new province',
    (SELECT COUNT(1) FROM dbo.CongregationPresence AS p INNER JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId WHERE p.Id = @newP AND p.DioceseId = @d AND p.CongregationId = @newC AND v.Name = N'ZZ New Province'), 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R9d request Approved and linked',
    (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE Id = @q1 AND Status = 2 AND CongregationId = @newC AND ReviewedBy = 7 AND ReviewedAt IS NOT NULL), 1);
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @q1, @UpdatedBy = 7;
SELECT @v = Result FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R10 approve again (not pending)', @v, -97);
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = -1, @UpdatedBy = 7;
SELECT @v = Result FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R11 approve not found', @v, 0);
-- link to a congregation of the other type: refused, no row changed
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @Name = N'ZZ RC0 Link Me', @CreatedBy = 6;
SELECT @q3 = Result FROM @r;
DECLARE @countBefore int = (SELECT COUNT(1) FROM dbo.CongregationPresence) + (SELECT COUNT(1) FROM dbo.Congregation) + (SELECT COUNT(1) FROM dbo.CongregationProvince);
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @q3, @CongregationId = @cw, @UpdatedBy = 7;
SELECT @v = Result FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R12 link to a congregation of the other type', @v, -96);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R12b no row changed (request still pending, no master, presence or province added)',
    CASE WHEN (SELECT Status FROM dbo.CongregationRequest WHERE Id = @q3) = 1 AND (SELECT COUNT(1) FROM dbo.CongregationPresence) + (SELECT COUNT(1) FROM dbo.Congregation) + (SELECT COUNT(1) FROM dbo.CongregationProvince) = @countBefore THEN 1 ELSE 0 END, 1);
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @q3, @CongregationId = -1, @UpdatedBy = 7;
SELECT @v = Result FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R13 link to a congregation that does not exist', @v, -95);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @o, @CongregationType = 1, @Name = N'ZZ RC0 Society Beta', @CreatedBy = 6;
SELECT @q4 = Result FROM @r;
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @q4, @CongregationId = NULL, @UpdatedBy = 7;
SELECT @v = Result FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R14 approve as new when the master name exists in the type', @v, -99);
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @q4, @CongregationId = @c2, @UpdatedBy = 7;
SELECT @v = Result, @newP = PresenceId FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R15 approve by linking the existing master', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R15b presence of the other diocese created, no new master',
    (SELECT COUNT(1) FROM dbo.CongregationPresence WHERE Id = @newP AND DioceseId = @o AND CongregationId = @c2) + (SELECT COUNT(1) - 1 FROM dbo.Congregation WHERE Name = N'ZZ RC0 Society Beta' AND IsDeleted = 0), 1);
-- reject
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 4, @Id = @q3, @ReviewNote = N'  ', @UpdatedBy = 7;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R16 reject without a note', @v, -94);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 4, @Id = @q3, @ReviewNote = N'Not a religious congregation.', @UpdatedBy = 7;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R17 reject with a note', @v, 1);
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R17b status Rejected with the note', (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE Id = @q3 AND Status = 3 AND ReviewNote = N'Not a religious congregation.'), 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 4, @Id = @q3, @ReviewNote = N'Again.', @UpdatedBy = 7;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R18 reject again (not pending)', @v, -97);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 4, @Id = -1, @ReviewNote = N'x', @UpdatedBy = 7;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R19 reject not found', @v, 0);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @Name = N'ZZ RC0 Society Gamma', @Abbreviation = N'ZZA1', @CreatedBy = 5;
SELECT @q5 = Result FROM @r;

-- the presence delete after the in-use checks
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @s2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S13 delete presence', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 2, @Id = @s2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S14 delete it again', @v, 0);

-- constraints (XACT_ABORT off for the one statement, so the refused INSERT does not doom the test transaction)
SET XACT_ABORT OFF;
BEGIN TRY
    INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm, IsClerical) VALUES (2, N'ZZ CK Women Clerical', 1, 1, 1);
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K1 CHECK refuses IsClerical for women', 0, 1);
END TRY
BEGIN CATCH
    INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'K1 CHECK refuses IsClerical for women', 1, 1);
END CATCH
SET XACT_ABORT ON;

-- printed reads
PRINT '--- L1 congregation list, men, search ZZ RC0, sort name: Society Alpha (DioceseCount 1, InUse 1), Society Beta (1, 1), New Order (1, 1); total 3';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @CongregationType = 1, @Search = N'ZZ RC0', @PageNumber = 1, @PageSize = 10;
PRINT '--- L2 congregation list, both types, sort dioceses descending, page size 2: two rows, total 4 (Alpha men, Alpha women, Beta, New Order)';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @Search = N'ZZ RC0', @SortBy = N'dioceses', @SortDescending = 1, @PageNumber = 1, @PageSize = 2;
PRINT '--- L3 get Society Alpha (men): Abbreviation ZZA1, Charism Teaching, FoundedYear 1540, HasLogo 0, DioceseCount 1, ProvinceCount 1';
EXEC dbo.usp_Congregation_Manage @ActionId = 4, @Id = @c1;
PRINT '--- L4 options, men, search ZZ RC0 S: Society Alpha, Society Beta; then the live dioceses (including the two ZZ RC0 dioceses)';
EXEC dbo.usp_Congregation_Manage @ActionId = 6, @CongregationType = 1, @Search = N'ZZ RC0 S', @PageSize = 20;
PRINT '--- L5 provinces of Society Alpha: ZZ West Province (InUse 1); options: ZZ West Province';
EXEC dbo.usp_CongregationProvince_Manage @ActionId = 5, @CongregationId = @c1;
EXEC dbo.usp_CongregationProvince_Manage @ActionId = 6, @CongregationId = @c1;
EXEC dbo.usp_CongregationProvince_Manage @ActionId = 4, @Id = @p2;
PRINT '--- L6 Acutis request list, all dioceses, search ZZ RC0: pending first (Society Gamma), then Society Beta (approved), Link Me (rejected), New Order women (withdrawn), New Order men (approved)';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 5, @Search = N'ZZ RC0';
PRINT '--- L7 diocese request list, test diocese, men: Society Gamma (pending), New Order (approved); the women request and the other diocese rows are not listed';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1;
PRINT '--- L8 get Society Gamma request: similar masters = Society Alpha (same abbreviation ZZA1) first, then ZZ RC0 names starting with "ZZ"';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 6, @Id = @q5;
PRINT '--- L9 get Society Gamma request as the other diocese: no row, no similar names';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 6, @Id = @q5, @DioceseId = @o, @CongregationType = 1;
PRINT '--- L10 presence list, test diocese, men: New Order (ZZ New Province), Society Alpha (ZZ West Province, arrived 1991-01-01); total 2';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ';
PRINT '--- L11 presence get Society Alpha (men menu): ContactName Contact; the same id through the women menu: no row';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @s1;
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 2, @Id = @s1;
PRINT '--- L12 presence options, men: New Order, Society Alpha. Master options, men, search ZZ RC0: Society Beta only (Alpha and New Order are present)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1;
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @Search = N'ZZ RC0', @PageSize = 20;
PRINT '--- L13 province options of Society Alpha through the men menu: ZZ West Province; through the women menu: none';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 8, @DioceseId = @d, @CongregationType = 1, @CongregationId = @c1;
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 8, @DioceseId = @d, @CongregationType = 2, @CongregationId = @c1;

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

-- unknown ActionId (after the rollback: nothing to undo)
DECLARE @msg nvarchar(200);
BEGIN TRY EXEC dbo.usp_Congregation_Manage @ActionId = 99; PRINT 'U1 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U1 Pass: usp_Congregation_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationProvince_Manage @ActionId = 99; PRINT 'U2 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U2 Pass: usp_CongregationProvince_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationRequest_Manage @ActionId = 99; PRINT 'U3 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U3 Pass: usp_CongregationRequest_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
BEGIN TRY EXEC dbo.usp_CongregationPresence_Manage @ActionId = 99, @DioceseId = 0, @CongregationType = 1; PRINT 'U4 FAIL'; END TRY BEGIN CATCH PRINT CONCAT('U4 Pass: usp_CongregationPresence_Manage 99 -> ', ERROR_MESSAGE()); END CATCH
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC0%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC0%') AS LeftoverDioceses;
GO
