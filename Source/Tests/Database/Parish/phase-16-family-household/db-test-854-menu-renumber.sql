-- Check of script 854: the phase 16 menu rows moved to 300 to 305 with their default rights, and none of this branch's rows or member rights left on 128 to 133.
-- Read only. Run on the development database after script 854 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-854-menu-renumber.sql
SET NOCOUNT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);

INSERT INTO @Results (Name, Pass) SELECT N'T01 the six rows 300 to 305 with their parents and routes', CASE WHEN
        EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 300 AND ParentId IS NULL AND Kind = 1 AND Title = N'My Family' AND RoutePath IS NULL AND Icon = N'House')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 301 AND ParentId = 300 AND Kind = 2 AND RoutePath = N'/family-profile')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 302 AND ParentId = 300 AND Kind = 2 AND RoutePath = N'/sacramental-records')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 303 AND ParentId = 4 AND Kind = 2 AND RoutePath = N'/households')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 304 AND ParentId = 300 AND Kind = 2 AND RoutePath = N'/certificate-requests')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 305 AND ParentId IS NULL AND Kind = 1 AND RoutePath = N'/certificate-approvals' AND Icon = N'ClipboardCheck') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 the default rights: role 10 Read Only on 301 and 302, Read/Write on 304; roles 1, 6, 7, 11, 12 Read/Write on 303 and 305', CASE WHEN
        (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId IN (301, 302) AND AccessRight = 2) = 2
    AND EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId = 304 AND AccessRight = 1)
    AND (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId IN (303, 305) AND AccessRight = 1 AND RoleId IN (1, 6, 7, 11, 12)) = 10 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T03 no row of this branch is left on 128 to 133 (by route), and no right on 130 to 133', CASE WHEN
        NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id BETWEEN 128 AND 133 AND (RoutePath IN (N'/family-profile', N'/sacramental-records', N'/households', N'/certificate-requests', N'/certificate-approvals') OR (Title = N'My Family' AND RoutePath IS NULL)))
    AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS r WHERE r.FeatureId BETWEEN 130 AND 133 AND NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = r.FeatureId)) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T04 a member (role 10) holds no default right on 129 (now another stream''s row)', CASE WHEN
        NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE FeatureId = 129 AND RoleId = 10 AND ParishId IS NULL) THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT COUNT(1) AS Total, SUM(CAST(Pass AS int)) AS Passed, COUNT(1) - SUM(CAST(Pass AS int)) AS Failed FROM @Results;
