-- Database cases of script 482 (the Acutis Congregations menus moved to ids 12 / 13). Read only: no row is written.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-482-acutis-menu.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL);

INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'12 Congregations /congregations, top item, Kind 1, active', COUNT(*), 1 FROM ParishAcutis.ModuleFeature
WHERE Id = 12 AND Title = N'Congregations' AND RoutePath = N'/congregations' AND ParentId IS NULL AND Kind = 1 AND IsActive = 1;
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'13 Congregation Requests /congregation-requests, top item, Kind 1, active', COUNT(*), 1 FROM ParishAcutis.ModuleFeature
WHERE Id = 13 AND Title = N'Congregation Requests' AND RoutePath = N'/congregation-requests' AND ParentId IS NULL AND Kind = 1 AND IsActive = 1;
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'each route is on exactly one feature', COUNT(*), 2 FROM ParishAcutis.ModuleFeature WHERE RoutePath IN (N'/congregations', N'/congregation-requests');
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'they sort with Parish (SortOrder of id 4)', COUNT(*), 2 FROM ParishAcutis.ModuleFeature
WHERE Id IN (12, 13) AND SortOrder = (SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 4);
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'Read/Write for role 1 on 12 and 13', COUNT(*), 2 FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId IN (12, 13) AND AccessRight = 1;
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'no other role has a right on 12 or 13 by default', COUNT(*), 0 FROM ParishAcutis.ModuleRight WHERE RoleId <> 1 AND FeatureId IN (12, 13);
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'ids 10 and 11 are not Congregations menus any more (left to CFR Sync)', COUNT(*), 0 FROM ParishAcutis.ModuleFeature
WHERE Id IN (10, 11) AND RoutePath IN (N'/congregations', N'/congregation-requests');

SELECT No, CaseName, Actual, Expected, CASE WHEN ISNULL(Actual, -999) = ISNULL(Expected, -999) THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @log ORDER BY No;
SELECT SUM(CASE WHEN ISNULL(Actual, -999) = ISNULL(Expected, -999) THEN 1 ELSE 0 END) AS Passed, COUNT(*) AS Total FROM @log;
