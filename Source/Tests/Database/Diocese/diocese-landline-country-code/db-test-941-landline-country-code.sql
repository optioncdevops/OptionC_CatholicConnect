-- Database test of script 941 (US landline with country code, Diocese Details).
-- Proves: the column dbo.Diocese.LandlineCountryCode exists as nvarchar(5) NULL; Diocese.usp_Diocese_GetProfile returns it (NULL for a record saved before the
-- script, so an existing record still reads); Diocese.usp_Diocese_UpdateProfile saves the code with the number (insert-like first save, change of code, a number
-- without a code as an old caller sends it, clearing both) and GetProfile reads each of them back; the other result codes still hold (0 no such diocese).
-- Uses the first live diocese of the database and its own values. Everything runs inside one transaction that is rolled back at the end, so no data changes.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-941-landline-country-code.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE TABLE #o (Result int);
CREATE TABLE #p (Id int, Code nvarchar(50), Name nvarchar(250), Motto nvarchar(50), BishopId int, BishopSecretaryId int, VicarGeneralId int, AdministratorId int,
                 StartedOn date, EstablishedOn date, AddressLine1 nvarchar(255), AddressLine2 nvarchar(255), City nvarchar(50), StateId int, ZipCode nvarchar(10),
                 CountryId int, Email nvarchar(255), Mobile nvarchar(20), LandlineCountryCode nvarchar(5), Phone nvarchar(20), Fax nvarchar(15), Website nvarchar(255),
                 History nvarchar(max), Notes nvarchar(max));
GO

DECLARE @res TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(400), Actual nvarchar(400));
BEGIN TRANSACTION;

DECLARE @d int, @name nvarchar(250), @motto nvarchar(50), @b int, @sec int, @vg int, @adm int, @s date, @e date, @a1 nvarchar(255), @a2 nvarchar(255), @city nvarchar(50),
        @st int, @zip nvarchar(10), @co int, @mail nvarchar(255), @mob nvarchar(20), @fax nvarchar(15), @web nvarchar(255), @hist nvarchar(max), @notes nvarchar(max),
        @code nvarchar(5), @phone nvarchar(20), @r int;

INSERT INTO @res (CaseName, Expected, Actual)
SELECT N'column LandlineCountryCode is nvarchar(5) NULL', N'nvarchar|5|1', CONCAT(t.name, N'|', c.max_length / 2, N'|', c.is_nullable)
FROM sys.columns AS c INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
WHERE c.object_id = OBJECT_ID(N'dbo.Diocese') AND c.name = N'LandlineCountryCode';

SELECT TOP (1) @d = Id FROM dbo.Diocese WHERE IsDeleted = 0 AND Name IS NOT NULL ORDER BY Id;
-- A record saved before the script has no code: make sure the first read is of that kind, whatever an earlier run left.
UPDATE dbo.Diocese SET LandlineCountryCode = NULL WHERE Id = @d;

DELETE FROM #p; INSERT INTO #p EXEC Diocese.usp_Diocese_GetProfile @DioceseId = @d;
SELECT @name = Name, @motto = Motto, @b = BishopId, @sec = BishopSecretaryId, @vg = VicarGeneralId, @adm = AdministratorId, @s = StartedOn, @e = EstablishedOn,
       @a1 = AddressLine1, @a2 = AddressLine2, @city = City, @st = StateId, @zip = ZipCode, @co = CountryId, @mail = Email, @mob = Mobile, @fax = Fax, @web = Website,
       @hist = History, @notes = Notes, @code = LandlineCountryCode, @phone = Phone
FROM #p;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'GetProfile of an old record: code is NULL, number still read', N'1|NULL', CONCAT(COUNT(*), N'|', ISNULL(MAX(LandlineCountryCode), N'NULL')) FROM #p;

-- 1. first save with a code and national digits
DELETE FROM #o; INSERT INTO #o EXEC Diocese.usp_Diocese_UpdateProfile @DioceseId = @d, @Name = @name, @Motto = @motto, @BishopId = @b, @BishopSecretaryId = @sec, @VicarGeneralId = @vg,
    @AdministratorId = @adm, @StartedOn = @s, @EstablishedOn = @e, @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @st, @ZipCode = @zip, @CountryId = @co,
    @Email = @mail, @Mobile = @mob, @LandlineCountryCode = N'+1', @Phone = N'2025550123', @Fax = @fax, @Website = @web, @History = @hist, @Notes = @notes, @UpdatedBy = 1;
SELECT @r = Result FROM #o;
DELETE FROM #p; INSERT INTO #p EXEC Diocese.usp_Diocese_GetProfile @DioceseId = @d;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'save +1 and 2025550123, read back', N'1|+1|2025550123', CONCAT(@r, N'|', LandlineCountryCode, N'|', Phone) FROM #p;

-- 2. change the code and the number
DELETE FROM #o; INSERT INTO #o EXEC Diocese.usp_Diocese_UpdateProfile @DioceseId = @d, @Name = @name, @Motto = @motto, @BishopId = @b, @BishopSecretaryId = @sec, @VicarGeneralId = @vg,
    @AdministratorId = @adm, @StartedOn = @s, @EstablishedOn = @e, @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @st, @ZipCode = @zip, @CountryId = @co,
    @Email = @mail, @Mobile = @mob, @LandlineCountryCode = N'+91', @Phone = N'9876543210', @Fax = @fax, @Website = @web, @History = @hist, @Notes = @notes, @UpdatedBy = 1;
SELECT @r = Result FROM #o;
DELETE FROM #p; INSERT INTO #p EXEC Diocese.usp_Diocese_GetProfile @DioceseId = @d;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'change code to +91 and the number', N'1|+91|9876543210', CONCAT(@r, N'|', LandlineCountryCode, N'|', Phone) FROM #p;

-- 3. a caller that sends no code (the parameter has a default): the number is saved and the code is NULL
DELETE FROM #o; INSERT INTO #o EXEC Diocese.usp_Diocese_UpdateProfile @DioceseId = @d, @Name = @name, @Motto = @motto, @BishopId = @b, @BishopSecretaryId = @sec, @VicarGeneralId = @vg,
    @AdministratorId = @adm, @StartedOn = @s, @EstablishedOn = @e, @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @st, @ZipCode = @zip, @CountryId = @co,
    @Email = @mail, @Mobile = @mob, @Phone = N'(202) 555-0123', @Fax = @fax, @Website = @web, @History = @hist, @Notes = @notes, @UpdatedBy = 1;
SELECT @r = Result FROM #o;
DELETE FROM #p; INSERT INTO #p EXEC Diocese.usp_Diocese_GetProfile @DioceseId = @d;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'no code sent: legacy number kept, code NULL', N'1|NULL|(202) 555-0123', CONCAT(@r, N'|', ISNULL(LandlineCountryCode, N'NULL'), N'|', Phone) FROM #p;

-- 4. clear both
DELETE FROM #o; INSERT INTO #o EXEC Diocese.usp_Diocese_UpdateProfile @DioceseId = @d, @Name = @name, @Motto = @motto, @BishopId = @b, @BishopSecretaryId = @sec, @VicarGeneralId = @vg,
    @AdministratorId = @adm, @StartedOn = @s, @EstablishedOn = @e, @AddressLine1 = @a1, @AddressLine2 = @a2, @City = @city, @StateId = @st, @ZipCode = @zip, @CountryId = @co,
    @Email = @mail, @Mobile = @mob, @LandlineCountryCode = NULL, @Phone = NULL, @Fax = @fax, @Website = @web, @History = @hist, @Notes = @notes, @UpdatedBy = 1;
SELECT @r = Result FROM #o;
DELETE FROM #p; INSERT INTO #p EXEC Diocese.usp_Diocese_GetProfile @DioceseId = @d;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'clear the landline: both NULL', N'1|NULL|NULL', CONCAT(@r, N'|', ISNULL(LandlineCountryCode, N'NULL'), N'|', ISNULL(Phone, N'NULL')) FROM #p;

-- 5. no such diocese still answers 0
DELETE FROM #o; INSERT INTO #o EXEC Diocese.usp_Diocese_UpdateProfile @DioceseId = -1, @Name = @name, @StartedOn = @s, @EstablishedOn = @e, @AddressLine1 = @a1, @City = @city, @StateId = @st,
    @ZipCode = @zip, @CountryId = @co, @Email = @mail, @Mobile = @mob, @LandlineCountryCode = N'+1', @Phone = N'2025550123', @UpdatedBy = 1;
INSERT INTO @res (CaseName, Expected, Actual) SELECT N'no such diocese answers 0', N'0', CONVERT(nvarchar(10), Result) FROM #o;

ROLLBACK TRANSACTION;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Pass FROM @res ORDER BY Seq;
SELECT SUM(CASE WHEN Expected = Actual THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Expected <> Actual THEN 1 ELSE 0 END) AS Failed FROM @res;
GO

DROP TABLE #o;
DROP TABLE #p;
GO
