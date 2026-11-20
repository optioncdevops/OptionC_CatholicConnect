-- Database test of section 1 of script 151 (the rights of 62 Mass Requests and 75 Mass Requests follow 6 Members), in ONE transaction that is rolled back at
-- the end, with fictional parish rows of Parish.ModuleRight for a temporary parish (the default rows, ParishId NULL, are not touched). The two statements below
-- are a copy of section 1 of 151_Parish_Phase14_ReviewFixes.sql limited to the temporary parish; keep them equal to the script.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-151-rights.sql      (password through SQLCMDPASSWORD; prints CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Rights151 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZR151', N'ZZ Rights151 Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();

-- parish rows: role 1 Read/Write on 62 and 75, Read Only on 6; role 7 Read/Write on 62, no parish row on 6; role 11 Read/Write on 75, Deny on 6;
-- role 12 Read Only on 62 and on 6 (already equal); role 10 Read/Write on 62 and 75, no row on 6 (role 10 is left as it is)
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES
 (@p, 1, 62, 1), (@p, 1, 75, 1), (@p, 1, 6, 2),
 (@p, 7, 62, 1),
 (@p, 11, 75, 1), (@p, 11, 6, 0),
 (@p, 12, 62, 2), (@p, 12, 6, 2),
 (@p, 10, 62, 1), (@p, 10, 75, 1);

-- section 1 of script 151, limited to the temporary parish
UPDATE r
SET AccessRight = m.AccessRight, UpdatedAt = SYSUTCDATETIME()
FROM Parish.ModuleRight AS r
     INNER JOIN Parish.ModuleRight AS m ON m.FeatureId = 6 AND m.RoleId = r.RoleId
                                       AND (m.ParishId = r.ParishId OR (m.ParishId IS NULL AND r.ParishId IS NULL))
WHERE r.FeatureId IN (62, 75) AND r.RoleId <> 10 AND r.AccessRight <> m.AccessRight AND r.ParishId = @p;

DELETE r
FROM Parish.ModuleRight AS r
WHERE r.FeatureId IN (62, 75) AND r.RoleId <> 10 AND r.ParishId = @p
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS m
                  WHERE m.FeatureId = 6 AND m.RoleId = r.RoleId AND (m.ParishId = r.ParishId OR (m.ParishId IS NULL AND r.ParishId IS NULL)));

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(40), Actual nvarchar(40));
INSERT INTO @r (CaseName, Expected, Actual) VALUES
 (N'role 1: 62 and 75 take Read Only from 6', N'2 2',
  CONCAT((SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 1 AND FeatureId = 62), N' ', (SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 1 AND FeatureId = 75))),
 (N'role 7: no parish row on 6, the parish row on 62 is deleted', N'0',
  CAST((SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 7 AND FeatureId IN (62, 75)) AS nvarchar(10))),
 (N'role 11: Deny on 6, 75 becomes Deny', N'0',
  CAST((SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 11 AND FeatureId = 75) AS nvarchar(10))),
 (N'role 12: already equal, unchanged (no UpdatedAt)', N'2 NULL',
  (SELECT CONCAT(AccessRight, N' ', ISNULL(CONVERT(nvarchar(30), UpdatedAt), N'NULL')) FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 12 AND FeatureId = 62)),
 (N'role 10: rows left as they are', N'1 1',
  CONCAT((SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 10 AND FeatureId = 62), N' ', (SELECT AccessRight FROM Parish.ModuleRight WHERE ParishId = @p AND RoleId = 10 AND FeatureId = 75)));

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
SELECT CONCAT(N'Cases: ', COUNT(1), N'  Pass: ', SUM(CASE WHEN Expected = Actual THEN 1 ELSE 0 END), N'  FAIL: ', SUM(CASE WHEN Expected = Actual THEN 0 ELSE 1 END)) AS Summary FROM @r;

ROLLBACK TRANSACTION;
SELECT CONCAT(N'Rows left: ', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'ZZ Rights151 Test Diocese')) AS Cleanup;
