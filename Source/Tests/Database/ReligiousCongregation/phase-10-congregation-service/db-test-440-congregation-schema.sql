-- Database cases of scripts 440 to 454 (phase RC10, the Congregation service): the Congregation schema and its objects, the dbo copies dropped, the menu and default rights
-- (Congregation.ModuleFeature / ModuleRight), every ActionId of Congregation.usp_ModuleRight_Manage (right of each role, congregation override, menu per role) and the
-- unknown ActionId. The override row (on a fictional congregation) is written inside a transaction and rolled back; no row stays. The behaviour of the moved procedures is covered by the RC6 / RC7 / RC8
-- database tests re-run against the Congregation names (copies in this folder).
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-440-congregation-schema.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL);
DECLARE @r TABLE (Result int);
DECLARE @menu TABLE (FeatureId int, ParentId int NULL, Title nvarchar(100), Kind tinyint, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL, SortOrder int, AccessRight tinyint);

-- ===== objects =====
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'schema Congregation exists', COUNT(*), 1 FROM sys.schemas WHERE name = N'Congregation';
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'11 procedures and 1 function in the Congregation schema', COUNT(*), 12
FROM sys.objects WHERE schema_id = SCHEMA_ID(N'Congregation') AND type IN ('P', 'IF');
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'2 tables in the Congregation schema', COUNT(*), 2 FROM sys.tables WHERE schema_id = SCHEMA_ID(N'Congregation');
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'dbo portal copies dropped', COUNT(*), 0 FROM sys.objects
WHERE schema_id = SCHEMA_ID(N'dbo') AND (name LIKE N'usp[_]CongregationPortal%' OR name IN (N'usp_CongregationAuthentication_Manage', N'usp_CongregationPasswordReset_Manage', N'fn_CongregationPortalScope'));
INSERT INTO @log (CaseName, Actual, Expected)
SELECT N'shared dbo procedures kept (CongregationUser, CongregationReport)', COUNT(*), 2 FROM sys.objects
WHERE schema_id = SCHEMA_ID(N'dbo') AND name IN (N'usp_CongregationUser_Manage', N'usp_CongregationReport_Get');
INSERT INTO @log (CaseName, Actual, Expected)
-- Real references only (sys.sql_expression_dependencies ignores comments and still lists a reference to a dropped object): the moved procedures
-- name their dbo origin in their header comments, which a text search on sys.sql_modules would count.
SELECT N'no object references a dropped dbo name', COUNT(*), 0 FROM sys.sql_expression_dependencies AS d
WHERE d.referenced_schema_name = N'dbo'
  AND (d.referenced_entity_name LIKE N'usp[_]CongregationPortal%'
       OR d.referenced_entity_name IN (N'fn_CongregationPortalScope', N'usp_CongregationAuthentication_Manage', N'usp_CongregationPasswordReset_Manage'));

-- ===== seed =====
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'14 menu features', COUNT(*), 14 FROM Congregation.ModuleFeature;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'13 active menu features (Reports inactive)', COUNT(*), 13 FROM Congregation.ModuleFeature WHERE IsActive = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'14 default rights of the Provincial', COUNT(*), 14 FROM Congregation.ModuleRight WHERE CongregationId IS NULL AND PortalRole = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'10 default rights of the Local Superior', COUNT(*), 10 FROM Congregation.ModuleRight WHERE CongregationId IS NULL AND PortalRole = 2;

-- ===== action 1: rights =====
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @PortalRole = 1, @FeatureId = 10;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 Provincial Users Read/Write', Result, 1 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @PortalRole = 1, @FeatureId = 2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 Provincial Dioceses Read Only', Result, 2 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @PortalRole = 2, @FeatureId = 10;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 Local Superior Users Deny', Result, 0 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @PortalRole = 2, @FeatureId = 6;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 Local Superior Assignments Read Only', Result, 2 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @PortalRole = 2, @FeatureId = 14;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 inactive Reports still answers its right', Result, 2 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @PortalRole = 2, @FeatureId = 999;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 unknown feature Deny', Result, 0 FROM @r;

BEGIN TRANSACTION;
DECLARE @c int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC10 Rights Override', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO Congregation.ModuleRight (CongregationId, PortalRole, FeatureId, AccessRight) VALUES (@c, 2, 6, 1);
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @CongregationId = @c, @PortalRole = 2, @FeatureId = 6;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 congregation row wins over the default', Result, 1 FROM @r;
DELETE FROM @r; INSERT INTO @r EXEC Congregation.usp_ModuleRight_Manage @ActionId = 1, @CongregationId = -1, @PortalRole = 2, @FeatureId = 6;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A1 another congregation keeps the default', Result, 2 FROM @r;
ROLLBACK TRANSACTION;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'override and fictional congregation rolled back', (SELECT COUNT(*) FROM Congregation.ModuleRight WHERE CongregationId IS NOT NULL) + (SELECT COUNT(*) FROM dbo.Congregation WHERE Name = N'ZZ RC10 Rights Override'), 0;

-- ===== action 2: menu =====
INSERT INTO @menu EXEC Congregation.usp_ModuleRight_Manage @ActionId = 2, @PortalRole = 1;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 Provincial menu has 13 entries', COUNT(*), 13 FROM @menu;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 Provincial menu without Reports', COUNT(*), 0 FROM @menu WHERE FeatureId = 14;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 Provincial menu starts with Dashboard', FeatureId, 1 FROM @menu WHERE SortOrder = (SELECT MIN(SortOrder) FROM @menu);
DELETE FROM @menu;
INSERT INTO @menu EXEC Congregation.usp_ModuleRight_Manage @ActionId = 2, @PortalRole = 2;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 Local Superior menu has 9 entries', COUNT(*), 9 FROM @menu;
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 Local Superior menu has no Dioceses, Works, Parishes, Users', COUNT(*), 0 FROM @menu WHERE FeatureId IN (2, 8, 9, 10);
INSERT INTO @log (CaseName, Actual, Expected) SELECT N'A2 Local Superior Assignments Read Only', AccessRight, 2 FROM @menu WHERE FeatureId = 6;

-- ===== unknown ActionId =====
DECLARE @err int = 0;
BEGIN TRY EXEC Congregation.usp_ModuleRight_Manage @ActionId = 3; END TRY BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'unknown ActionId throws 50001', @err, 50001);

SELECT No, CaseName, Actual, Expected, CASE WHEN ISNULL(Actual, -999) = ISNULL(Expected, -999) THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @log ORDER BY No;
SELECT SUM(CASE WHEN ISNULL(Actual, -999) = ISNULL(Expected, -999) THEN 1 ELSE 0 END) AS Passed, COUNT(*) AS Total FROM @log;
