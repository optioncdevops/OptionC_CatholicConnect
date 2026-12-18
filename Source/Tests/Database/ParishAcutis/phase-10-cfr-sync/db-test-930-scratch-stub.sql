-- Stub tables and views (audit table, latest view, a two-diocese source view, a user table and password function) for db-test-930-cfr-sync-history.sql: a scratch database only.
CREATE SCHEMA ParishAcutis;
GO
CREATE TABLE ParishAcutis.CfrSyncAudit (
 Id bigint IDENTITY(1,1) NOT NULL, RunId uniqueidentifier NOT NULL, EntityType varchar(20) NOT NULL, EntityId int NOT NULL, ParentDioceseId int NULL, Identifier varchar(50) NOT NULL,
 DisplayName nvarchar(255) NULL, Success bit NOT NULL, Outcome varchar(20) NULL, ErrorCode varchar(50) NULL, ErrorMessage nvarchar(1000) NULL,
 ProcessedDate datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()), TriggeredBy int NULL, DryRun bit NOT NULL DEFAULT (0),
 CONSTRAINT PK_CfrSyncAudit PRIMARY KEY CLUSTERED (Id));
GO
CREATE VIEW ParishAcutis.vw_CfrSyncLatest AS
SELECT x.EntityType, x.EntityId, x.Identifier, x.Success, x.Outcome, x.ErrorCode, x.ErrorMessage, x.ProcessedDate
FROM (SELECT a.EntityType, a.EntityId, a.Identifier, a.Success, a.Outcome, a.ErrorCode, a.ErrorMessage, a.ProcessedDate,
 ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.EntityId, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum FROM ParishAcutis.CfrSyncAudit AS a WHERE a.DryRun = 0) AS x WHERE x.RowNum = 1;
GO
-- stub source: diocese 1 (stage 1) with 3 users (stage 4), diocese 2 with 1 user
CREATE VIEW ParishAcutis.vw_CfrSyncSource AS
SELECT CAST(1 AS tinyint) AS Stage, CAST('Diocese' AS varchar(20)) AS EntityType, v.Id AS EntityId, v.Id AS OrgId, v.Id AS DioceseId, CAST(NULL AS int) AS MainParishId, CAST(v.Id AS varchar(50)) AS Identifier, CAST(v.N AS nvarchar(255)) AS DisplayName,
 CAST(v.N AS nvarchar(250)) AS Name, CAST(NULL AS nvarchar(20)) AS Code, CAST(NULL AS nvarchar(255)) AS AddressLine1, CAST(NULL AS nvarchar(255)) AS AddressLine2, CAST(NULL AS nvarchar(100)) AS City, CAST(NULL AS nvarchar(60)) AS StateName, CAST(NULL AS nvarchar(10)) AS ZipCode, CAST(NULL AS nvarchar(60)) AS CountryName,
 CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(20)) AS Phone, CAST(NULL AS nvarchar(255)) AS Website, CAST(NULL AS nvarchar(100)) AS VicariateName, CAST(NULL AS nvarchar(201)) AS ContactPerson, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(100)) AS LastName, CAST(NULL AS bit) AS IsActive, CAST(NULL AS bit) AS IsLocked
FROM (VALUES (1, N'Diocese One'), (2, N'Diocese Two')) AS v (Id, N)
UNION ALL
SELECT CAST(4 AS tinyint), 'DioceseUser', u.Id, u.OrgId, u.OrgId, NULL, CAST(u.Id AS varchar(50)), N'User ' + CAST(u.Id AS nvarchar(10)), NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, N'u' + CAST(u.Id AS nvarchar(10)) + N'@x.org', NULL, NULL, NULL, NULL, N'F', N'L', CAST(1 AS bit), CAST(0 AS bit)
FROM (VALUES (101, 1), (102, 1), (103, 1), (201, 2)) AS u (Id, OrgId);

