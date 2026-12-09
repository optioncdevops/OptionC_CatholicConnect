-- Moves the six Parish menu rows of phase 16 to ids no other stream uses (owner decision 2026-12-08).
-- Why: the ids 128 to 133 were taken in turn by scripts 848, 852 and 853 of this branch, but on the shared development database another developer's
-- Cluster Dashboard script overwrote row 129 (Family Profile) and `origin/dev` script 833_Parish_ModuleFeature_InstitutionReport.sql claims row 128 by a
-- MERGE. The six rows move to the reserved block 300 to 305, with their default rights; the old rows of this branch are removed, so 128 and 129 are left to
-- the other streams.
--
--   128 My Family             -> 300 (Kind 1 folder of the Parish section, icon House, SortOrder 12)
--   129 Family Profile        -> 301 (child of 300, /family-profile; role 10 Member Read Only)
--   130 Sacramental Records   -> 302 (child of 300, /sacramental-records; role 10 Member Read Only)
--   131 Households            -> 303 (child of 4 People, /households; roles 1, 6, 7, 11, 12 Read/Write)
--   132 Certificate Requests  -> 304 (child of 300, /certificate-requests; role 10 Member Read/Write)
--   133 Certificate Approvals -> 305 (Kind 1 main menu item, /certificate-approvals, icon ClipboardCheck; roles 1, 6, 7, 11, 12 Read/Write)
--
-- Rights: every `Parish.ModuleRight` row of 130 to 133 (defaults and any parish-specific row) moves to the new id. Row 129 now belongs to the Cluster
-- Dashboard on the development database, so only the default Read Only right of role 10 is ours: Family Profile gets its default (role 10 Read Only) and the
-- role 10 row of 129 is removed (a member must not see the Cluster Dashboard); the other rights of 129 are left alone. Row 128 (a folder) has no rights.
-- Old rows: 130, 132 and 133 are deleted when they still carry this branch's route; 131 likewise; 128 only while it is still "My Family" with no child left;
-- 129 only while it is still "Family Profile" (on a database where no other script took it).
-- Since 2026-12-09, 848, 852 and 853 write the rows at 300 to 305 themselves (they stopped on a database where `dev`'s 833 or 856 had taken 128 or 129);
-- this script then only moves the old rows of a database where they ran with 128 to 133, and is a no-op elsewhere.
-- The code reads the new ids: `ParishFeature` MyFamily 300, FamilyProfile 301, SacramentalRecords 302, Households 303, CertificateRequests 304,
-- CertificateApprovals 305. The frontend matches menu entries by route, not by id.
-- Depends on: 054_Parish_ModuleFeature.sql, 848_Parish_MemberPortal.sql, 852_Parish_Household.sql, 853_Parish_CertificateRequest.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Map TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(200) NULL,
                    Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Map (OldId, NewId, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (128, 300, NULL, N'My Family', 1, NULL, N'House', 12),
    (129, 301, 300, N'Family Profile', 2, N'/family-profile', NULL, 12),
    (130, 302, 300, N'Sacramental Records', 2, N'/sacramental-records', NULL, 12),
    (131, 303, 4, N'Households', 2, N'/households', NULL, 14),
    (132, 304, 300, N'Certificate Requests', 2, N'/certificate-requests', NULL, 3),
    (133, 305, NULL, N'Certificate Approvals', 1, N'/certificate-approvals', N'ClipboardCheck', 3);

-- A new id held by another row stops the script (nothing is changed: the transaction is rolled back by the THROW).
IF EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f INNER JOIN @Map AS m ON m.NewId = f.Id WHERE f.Title <> m.Title OR ISNULL(f.RoutePath, N'') <> ISNULL(m.RoutePath, N''))
    THROW 50004, 'A Parish.ModuleFeature id of 300 to 305 is used by another row: choose another free block for the phase 16 menu.', 1;

-- 1. The new rows, parents first.
INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
SELECT m.NewId, m.ParentId, m.Title, m.Kind, m.RoutePath, m.Icon, m.SortOrder, 1
FROM @Map AS m
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = m.NewId)
ORDER BY CASE WHEN m.ParentId = 300 THEN 1 ELSE 0 END, m.NewId;

-- 2. The rights: 130 to 133 move with every row (defaults and parish rows); Family Profile gets its default.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT r.ParishId, r.RoleId, m.NewId, r.AccessRight
FROM Parish.ModuleRight AS r
     INNER JOIN @Map AS m ON m.OldId = r.FeatureId
     INNER JOIN Parish.ModuleFeature AS f ON f.Id = r.FeatureId AND ISNULL(f.RoutePath, N'') = ISNULL(m.RoutePath, N'')
WHERE m.OldId BETWEEN 130 AND 133
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS x WHERE x.FeatureId = m.NewId AND x.RoleId = r.RoleId AND ((x.ParishId IS NULL AND r.ParishId IS NULL) OR x.ParishId = r.ParishId));

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 10, 301, 2
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE FeatureId = 301 AND RoleId = 10 AND ParishId IS NULL);

-- 3. The old rights and rows of this branch.
DELETE r
FROM Parish.ModuleRight AS r
     INNER JOIN @Map AS m ON m.OldId = r.FeatureId
     INNER JOIN Parish.ModuleFeature AS f ON f.Id = r.FeatureId AND ISNULL(f.RoutePath, N'') = ISNULL(m.RoutePath, N'')
WHERE m.OldId BETWEEN 130 AND 133;

-- Row 129: the member right this branch gave it, whoever owns the row now.
DELETE FROM Parish.ModuleRight WHERE FeatureId = 129 AND RoleId = 10 AND ParishId IS NULL AND AccessRight = 2;
DELETE r FROM Parish.ModuleRight AS r INNER JOIN Parish.ModuleFeature AS f ON f.Id = r.FeatureId WHERE r.FeatureId = 129 AND f.RoutePath = N'/family-profile';

DELETE f
FROM Parish.ModuleFeature AS f
     INNER JOIN @Map AS m ON m.OldId = f.Id AND ISNULL(f.RoutePath, N'') = ISNULL(m.RoutePath, N'') AND f.Title = m.Title
WHERE m.OldId BETWEEN 129 AND 133;

DELETE FROM Parish.ModuleFeature
WHERE Id = 128 AND Title = N'My Family' AND RoutePath IS NULL
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS c WHERE c.ParentId = 128)
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS r WHERE r.FeatureId = 128);

COMMIT TRANSACTION;
GO
